#nullable enable
using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Reflection;
using System.Runtime.InteropServices;
using CasaEngine.Engine.Environment;
using CasaEngine.Engine.Geometry;
using CasaEngine.Engine.Physics;
using CasaEngine.Framework.Application;
using CasaEngine.Framework.Application.Components.Physics;
using CasaEngine.Framework.Assets;
using CasaEngine.Framework.Assets.Animations;
using CasaEngine.Framework.Configuration.Project;
using CasaEngine.Framework.UI.MGUI;
using CasaEngine.Framework.Assets.TileMap;
using CasaEngine.Framework.Gameplay;
using CasaEngine.Framework.Scene.Entities;
using CasaEngine.Framework.Scene.Entities.Components;
using Microsoft.Xna.Framework.Graphics;
using Newtonsoft.Json.Linq;
using Xunit;
using Xunit.Sdk;
using static Alundra.Tests.Support.SaveGameDirectorTestSupport;
using World = CasaEngine.Framework.Scene.World.World;
using Alundra.Maps;
using Alundra.Session;
using Alundra.Entities;
using Alundra.Events;
using Alundra.Ai.Objects;
using Alundra.Hero;
using Alundra.Physics;
using Alundra.Items;
using Alundra.Rng;
using Alundra.Rendering.Backdrops;
using Alundra.Transitions;
using Alundra.Dialogues;
using Alundra.Tests.Maps;
using Alundra.Tests.Ai.Objects;
using Alundra.Tests.UI.Saving;

namespace Alundra.Tests.Support;

/// <summary>
/// E19.a T5 (docs/plan-e19-opcodes.md §0.2.6, §1.2 T5): the shared support of the chain arcs, built on the montage
/// of <see cref="SaveBookEndToEndTests"/> - the real <see cref="WorldProxy.InitializeWithWorld"/>
/// over a real exported map, a hero possessed by a real <see cref="HeroController"/> with a pad seam, a
/// real dialogue presenter over a recording UI view, one logic tick per <c>Update(0.02f)</c>. On top of it:
/// <list type="bullet">
/// <item><description>the world is built from the map's folder path (zone and name) with all its layers;</description></item>
/// <item><description>the map's dialogue asset, the shared one and the ETC one are injected (the headless game has no
/// asset manager, so no Yarn node would play otherwise);</description></item>
/// <item><description>flags set, then the hero's <c>Pos*</c> and <c>Tile*</c> set together before the first frame;</description></item>
/// <item><description>a trace collector on every instruction, for the end signal, the last pc of every program and
/// the skipped or exceeded lists;</description></item>
/// <item><description>a frame loop with a numbered budget: past it the arc fails, naming for every program that ran the last
/// (slot, pc, opcode) executed - a stuck arc never hangs the run.</description></item>
/// </list>
/// A missing export FAILS the test naming it, never skips it. The session singletons are reset at the start and at
/// the end, as the E16.e montage does; a class using this support carries
/// <c>[Collection(MusicPlayerSingletonCollection.Name)]</c>.
/// </summary>
internal sealed class ArcRun : IDisposable
{
    private readonly List<ArcInstruction> _trace = new();
    private readonly Dictionary<(int Slot, int Pc, int Opcode), int> _firstIndex = new();
    private readonly Dictionary<(int Slot, int ProgramStart), ArcInstruction> _lastByProgram = new();
    private readonly string _previousProjectPath;
    private uint _hold;
    private uint _held;
    private uint _heldPreviousFrame;
    private bool _dialogueHold;
    private bool _dialogueHoldPreviousFrame;
    private readonly World? _realWorld;

    public ArcSpec Spec { get; }

    /// <summary>E20.e0b2 (Q-B1): the word of the shared stream right after <c>InitializeWithWorld</c>, read just before the second re-seed of the constructor (the seed itself when the load rolled nothing).</summary>
    public ulong SeedAfterTheLoad { get; }

    /// <summary>E20.e0b2: the tile of the hero right after <c>InitializeWithWorld</c>, before the arc writes the tile of its <see cref="ArcSpec"/>: the tile the spawn-zone gate of the load loop read (the New Game tile, or the arrival record's).</summary>
    public (int X, int Y) HeroTileAtLoad { get; }

    public WorldProxy Proxy { get; }

    public EntityScriptProxy Hero { get; }

    /// <summary>The entity that carries <see cref="Hero"/>.</summary>
    public Entity HeroEntity { get; }

    /// <summary>The entity that carries <paramref name="proxy"/> (its protected <c>Owner</c>), whether bare or a prefab.</summary>
    public static Entity? EntityOf(EntityScriptProxy proxy) =>
        (Entity?)typeof(CasaEngine.Framework.Scripting.GameplayProxy)
            .GetProperty("Owner", BindingFlags.Instance | BindingFlags.NonPublic | BindingFlags.Public)!.GetValue(proxy);

    public EventProgramRunner Runner { get; }

    public void ConfigureImmediateDialogueDispatch(bool native)
    {
        Assert.True(Runner.ImmediateLocalDialoguesEnabled);
        if (native)
        {
            return;
        }

        // The real world constructs its runner; use the existing init-only switch before its first tick.
        var family = typeof(EventProgramRunner).GetProperty(nameof(EventProgramRunner.ImmediateLocalDialoguesEnabled),
            BindingFlags.Instance | BindingFlags.NonPublic)
            ?? throw new InvalidOperationException("The legacy comparison requires the existing family switch.");
        family.SetValue(Runner, false);
        Assert.False(Runner.ImmediateLocalDialoguesEnabled);
    }

    /// <summary>Frames run so far.</summary>
    public int Frame { get; private set; }

    public IReadOnlyList<ArcInstruction> Trace => _trace;

    /// <summary>Called right after every instruction is recorded (so its effects are already applied): the seam
    /// to sample positions at an exact pc.</summary>
    public Action<ArcInstruction>? OnInstruction { get; set; }

    /// <summary>E19.d: called at the end of every frame (<see cref="Frame"/> already incremented), the seam of the per-frame
    /// invariants (a position that must not change between two pcs).</summary>
    public Action? OnFrame { get; set; }

    public static GameState State => GameState.Instance;

    /// <summary>E20.f0 T4: the item tables of the world, which the hero's inventory setters need (non-null in an arc with <see cref="ArcSpec.Prefabs"/>).</summary>
    private ItemTables InventoryTables
        => ((IScriptHost)Proxy).ItemTables
           ?? throw new InvalidOperationException($"Arc '{Spec.Name}': the world has no item tables (the inventory helpers need an arc with Prefabs).");

    /// <summary>E20.f0 T4: gives one of each item through the real giver (<see cref="PlayerManager.AddOneItemIfUnlocked"/>, the one of the item opcode 0x82), so a weapon is
    /// owned at its maximum count of one. An arc with an arrival starts with an empty inventory (the new-game kit only runs without one).</summary>
    public void Give(params int[] items)
    {
        var tables = InventoryTables;
        foreach (var item in items)
        {
            PlayerManager.AddOneItemIfUnlocked(State, tables, item);
        }
    }

    /// <summary>E20.f0 T4: equips the weapon SLOT (1 to 6, or -1 for none) through <see cref="PlayerManager.SetPlayerWeaponId"/>; the item it resolves to is the best one owned in that slot.</summary>
    public void Equip(int slot) => PlayerManager.SetPlayerWeaponId(State, InventoryTables, slot);

    /// <summary>E20.f0 T4: the magic maximum then the magic, through the real setters (so the ceiling 4 and the clamp of the magic to its maximum apply).</summary>
    public void SetMp(int max, int mp)
    {
        PlayerManager.SetPlayerMpMax(State, (short)max);
        PlayerManager.SetPlayerMp(State, (short)mp);
    }

    /// <summary>E20.f0 T4: the Circle item, through <see cref="PlayerManager.SetCurrentItemId"/>.</summary>
    public void SetItem(int item) => PlayerManager.SetCurrentItemId(State, (uint)item);

    /// <param name="spec">What the arc loads and runs.</param>
    /// <param name="beforeInitialize">E19.t: called on the world right before <c>InitializeWithWorld</c> (the montage of the map-load tests: a game with audio, a record edited).</param>
    /// <param name="exportRoot">The read-only export to load, if the test uses an explicit resolver.</param>
    public ArcRun(ArcSpec spec, Action<World>? beforeInitialize = null, string? exportRoot = null)
    {
        Spec = spec;

        // Saved BEFORE anything that can fail: a failing constructor never reaches Dispose by itself (the catch
        // below calls it), and Dispose restores this value - saved after FindProjectRoot, it would put a null back.
        _previousProjectPath = EngineEnvironment.ProjectPath;

        try
        {
            if (spec.Prefabs && !spec.RealController)
            {
                throw new ArgumentException($"arc {spec.Name}: Prefabs requires RealController (the prefabs' controllers need the world's own Update).");
            }

            ResetAll();
            if (spec.Prefabs)
            {
                Log = LogCapture.Install();
            }

            WorldProxy.SetDebugCameraPanEnabledOverrideForTests(true);

            var root = exportRoot ?? FindProjectRoot();
            EngineEnvironment.ProjectPath = root; // the sprite record catalog is resolved when the proxy is built.

            foreach (var flag in spec.Flags)
            {
                State.AddFlag((uint)flag, 1u << (flag & 0x1f));
            }

            var uiView = new SaveBookTests.RecordingUIViewRuntime();
            var world = BuildWorld(root, spec, uiView);
            Entity heroEntity;
            if (spec.Prefabs)
            {
                ArcPrefabAssets.Install(world, root);
            }

            if (spec.RealController)
            {
                // The game's execution policy (without it World.Update does not run the entities' scripts) and a
                // physics world (the controller needs one), both before InitializeWithWorld.
                world.Game!.ExecutionPolicy = GameplayExecutionPolicies.Runtime;
                HeroWorldFixture.SetProperty(world, nameof(World.PhysicsWorld), new PhysicsWorld(false, new TopDownElevationSimulationSpacePolicy()));
                // E19.d (TH1): in Prefabs mode the hero is the export's prefab, spawned by the production call, with its animated
                // sprite on the logical clock; otherwise a box and a controller built by hand.
                heroEntity = spec.Prefabs
                    ? AddPrefabHeroPawn(world, root)
                    : AddControllerHeroPawn(world, HeroWorldFixture.LoadHeroControllerSettings(root));
                _realWorld = world;
            }
            else
            {
                heroEntity = AddHeroPawn(world);
            }

            var controller = world.PlayerControllers.OfType<HeroController>().Single();
            controller.PadStateProviderForTests = () => new PadState
            {
                ButtonsHold = _hold | _held | (_dialogueHold ? PadState.Square : 0),
                ButtonsJustPressed = _hold | (_held & ~_heldPreviousFrame) | (_dialogueHold && !_dialogueHoldPreviousFrame ? PadState.Square : 0),
            };

            if (spec.Arrival is { } arrival)
            {
                // E19.d2a S3: production integrates the pawn (World.InternalAddEntities, which sets Entity.World) in
                // World.InitializePlayerControllers, BEFORE the world's gameplay proxy runs InitializeWithWorld and
                // AdoptPlayerPawn - whose ClampToGround reads Owner.World.CollisionField. The montage left the pawn queued, so
                // the adoption saw no world and raised nothing; an arrival is only measurable with the pawn integrated first.
                typeof(World).GetMethod("InternalAddEntities", BindingFlags.Instance | BindingFlags.NonPublic)!.Invoke(world, null);

                Assert.True(BackdropLoader.TryParseMapIndex(spec.WorldName, out var arrivalMap), $"arc {spec.Name}: no map id in '{spec.WorldName}'");
                WarpDirector.Instance.SetPendingArrivalForTests(
                    (uint)arrivalMap, arrival.PosX, arrival.PosY, arrival.PosZ, arrival.AnimationId, arrival.DirectionId);
            }

            Proxy = new WorldProxy();
            beforeInitialize?.Invoke(world);
            Proxy.InitializeWithWorld(world);

            // E20.e0b2 (Q-B1, docs/plan-e20-heros.md section 1.17): the load loop of the world rolls the loot of every creation, so the shared stream is re-seeded AFTER the load as well as before it
            // (ResetAll, at the head of this constructor): an arc starts from the same word whatever the map rolled while loading. What the test may read is kept first: the tile the hero occupied DURING the load
            // loop (AdoptPlayerPawn places it before the loop; the tile of the ArcSpec is written below, after the load) and the word of the stream right after the load, just before this second re-seed.
            HeroTileAtLoad = Proxy.PlayerEntity is { } loadedHero ? (loadedHero.TileX, loadedHero.TileY) : (-1, -1);
            SeedAfterTheLoad = GameRandom.RandomSeed;
            GameRandom.Reset();

            typeof(BackdropStage).GetField("_clearColorApplied", BindingFlags.Instance | BindingFlags.NonPublic)!
                .SetValue(Proxy._backdropStage, true); // the headless montage has no view for the clear colour.

            Runner = Assert.IsType<EventProgramRunner>(Proxy.EventProgramRunner);
            Runner.TraceSink = Record;

            // The headless game has no asset manager: the map's dialogues, the shared ones and the ETC texts come from
            // the export on disk.
            var mapFolder = Path.Combine(root, "Maps", spec.Zone, spec.WorldName);
            Runner.MapDialogueAsset = DialogueTestAssets.LoadFromDisk(Path.Combine(mapFolder, "dialogues", spec.WorldName + ".dialogue"));
            Runner.SharedDialogueAsset = DialogueTestAssets.LoadFromDisk(Path.Combine(root, "Dialogues", "Shared.dialogue"));
            EtcStringTable.SetEtcDialogueAssetForTests(DialogueTestAssets.LoadFromDisk(Path.Combine(root, "Dialogues", "Etc.dialogue")));
            Assert.True(DialogueDirector.Instance.HasPresenter);

            HeroEntity = heroEntity;
            Hero = Assert.IsType<EntityScriptProxy>(heroEntity.GameplayProxy);

            // The hero's sprite header (flags, programs, body box): AdoptPlayerPawn resolves it through the asset
            // catalog, empty in the test process - the same block, from the export's own catalog file.
            Assert.True(Proxy.SpriteRecordCatalog.TryGet(HeroPrefabId(root), out var heroHeader));
            WorldProxy.ApplyHeroSpriteHeader(Hero, heroHeader);
            // E20.c1a C1: the balance record of the hero (record 0), which AdoptPlayerPawn gives it in production once the header resolves (here the header comes after the adoption).
            Hero.InitializeBalance(Proxy.BalanceTables, Proxy.BalanceThreshold);
            Proxy.PullHeroLifeFromStats(Hero); // E20.c2a T1: in the game the pull comes right after InitializeBalance (the headless montage runs the balance part after the adoption, which would put the life back to 10/10).
            if (spec.RealController)
            {
                // In this process AdoptPlayerPawn derived the walkability mask BEFORE the header (empty catalog):
                // the controller is re-synced from the flags now. ClassB gives 0x41.
                Hero.ResyncControllerFromFlags();
                // E20.i2a: plus the wall of the deep water (CellsCollisionField.DeepWaterWallMaskBit) while the hero has no boots of level 2: the adoption gave it, the resync above keeps it.
                var wall = PlayerManager.BootsLevelOf(State) < 2 ? CellsCollisionField.DeepWaterWallMaskBit : 0u;
                Assert.Equal(0x41u | wall, Hero.Controller!.Settings.WalkabilityMask);
            }

            uint arrivalAnimation = spec.Arrival?.AnimationId ?? GameState.ResetAnimationId;
            Assert.Equal(arrivalAnimation, Hero.TargetAnimationId);
            // The headless montage skips the reset chain (0x36 -> Idle), not an animation carried by a scripted warp.
            if (arrivalAnimation == GameState.ResetAnimationId)
            {
                Hero.TargetAnimationId = 0;
            }

            // Position and tile together, before the first frame: AdoptPlayerPawn puts the hero on the New Game tile
            // and computes its Tile* once, and the zone tests (0x3B) read TileX/Y/Z.
            // E19.d2a S3 (U3): an arc with an arrival writes neither: AdoptPlayerPawn placed the hero from the arrival record.
            if (spec.Arrival is null)
            {
                Hero.PosX = (spec.HeroTileX * 24 + 12) << 16;
                Hero.PosY = (spec.HeroTileY * 16 + 8) << 16;
                Hero.PosZ = spec.HeroTileZ << 20;
                Hero.TileX = spec.HeroTileX;
                Hero.TileY = spec.HeroTileY;
                Hero.TileZ = Hero.PosZ >> 20;
                if (spec.RealController)
                {
                    Hero.PushLogicalPositionToRoot(); // the controller moves the root: it starts where the hero was placed.
                }
            }
        }
        catch
        {
            // Dispose is never called on a constructor that throws: the global state is restored here, or a failing
            // arc would dirty the tests that follow.
            Dispose();
            throw;
        }
    }

    /// <summary>
    /// E19.d2b B6 (T-REG-0): the arcs whose pins were measured before entities blocked movement. Their positions, frames and flags have no reason to move
    /// under the entity contacts, and the proof is that no entity shortened or cancelled a single controller step of theirs: <see cref="TotalEntityBlockCount"/>
    /// is 0 when they end. Checked when the arc is disposed (the end of its <c>using</c>), after the global state is restored, and only when the
    /// test is not already failing (an exception in flight: the guard would replace the original failure with its own).
    /// </summary>
    private static readonly HashSet<string> ArcsWithoutEntityContact = new() { "A1c", "A3", "A4p", "A5", "A5r", "A6", "A7", "A8", "A9", "A10", "A10J", "A20" };

    /// <summary>The controller steps that an entity shortened or cancelled, summed over every entity of the world (the hero's included).</summary>
    public int TotalEntityBlockCount => Proxy == null ? 0 : Entities.Concat(new[] { Hero }).Distinct().Sum(e => e.EntityBlockCount);

    /// <summary>
    /// E19.h4 (docs/plan-e19-opcodes.md §1.2n.4, H4-1): the guard <c>ArcsWithoutSlide</c>. Every arc of the real controller made exactly the second steps along a wall this table
    /// gives (0 for an arc absent from it) when it ends. The arcs that slide are the hero, without <c>NoObstacleSlide</c>, against a cell corner, as the binary does: A10J at (47827968 ; 51838976) going north (corner [0] alone),
    /// A14 going south (direction 0, corner [2]) twice since E20.a; A18 slid once at (62312448 ; 9895936) before E20.a and no longer does.
    /// </summary>
    private static readonly Dictionary<string, int> ArcsThatSlide = new()
    {
        ["A10J"] = 1, ["A14"] = 2, ["Inoa221-Gate"] = 3, ["Inoa221-GateExit"] = 3,
        // E20.g4a T1 (docs/plan-e20-annexe/e20-g3/g4a-route/README.md (d)): the calage against the north wall of the door of the map 392 is a run of second steps of half a pixel (the law 295 + ((y0 - 295) mod 0.5)),
        // one name per cadence (1, 2, 3 ticks per image); the arc a3 has no calage (absent: 0).
        ["A5j-a1-k1"] = 10, ["A5j-a1-k2"] = 9, ["A5j-a1-k3"] = 12,
        ["A5j-a2-k1"] = 10, ["A5j-a2-k2"] = 9, ["A5j-a2-k3"] = 12,
        // E20.g4b T1 (docs/plan-e20-annexe/e20-g3/g4b-route/README.md (d)): the lift route (b1) makes the calage of g4a plus the mouth of the corridor (1, 4, 0 second steps at k = 1, 2, 3); (b5) and (b6) lift against the
        // north wall of the door (1, 1, 5 second steps against the east face of the crates); (b2), (b3), (b4) and the gap QG3c do not slide (absent: 0).
        ["A5l-b1-k1"] = 11, ["A5l-b1-k2"] = 13, ["A5l-b1-k3"] = 12,
        ["A5l-b5-k1"] = 1, ["A5l-b5-k2"] = 1, ["A5l-b5-k3"] = 5,
        ["A5l-b6-k1"] = 1, ["A5l-b6-k2"] = 1, ["A5l-b6-k3"] = 5,
    };
    // E20.a (D-E20-11): A14 makes 2 second steps (the hero walks one tick earlier against the map programs: a second corner contact, measured, a0-mesure.md) and A18 none (a map event
    // spawns an entity at frame 278 that the lists, now refreshed before the physics of the tick, already count as an obstacle: no second step along the wall).

    /// <summary>The second steps along a wall that the entities of the world made (the hero's included).</summary>
    public int TotalSlideCount => Proxy == null || Hero == null ? 0 : Entities.Concat(new[] { Hero }).Distinct().Sum(e => e.SlideCount);

    public void Dispose()
    {
        // A non-zero value means an exception is propagating through this Dispose (the test, or the constructor, has already failed).
        var alreadyFailing = Marshal.GetExceptionPointers() != IntPtr.Zero;
        var blocked = !alreadyFailing && Frame > 0 && ArcsWithoutEntityContact.Contains(Spec.Name) ? TotalEntityBlockCount : 0;
        var expectedSlides = ArcsThatSlide.GetValueOrDefault(Spec.Name);
        var slides = TotalSlideCount;
        var slid = !alreadyFailing && Frame > 0 && Spec.RealController && slides != expectedSlides ? slides : -1;
        Log?.Dispose();
        EngineEnvironment.ProjectPath = _previousProjectPath;
        WorldProxy.SetDebugCameraPanEnabledOverrideForTests(null);
        ResetAll();
        if (blocked != 0)
        {
            throw new XunitException($"arc {Spec.Name}: {blocked} controller step(s) were shortened or cancelled by an entity (T-REG-0 expects none: its pins have no reason to move)");
        }

        if (slid >= 0)
        {
            throw new XunitException($"arc {Spec.Name}: {slid} second step(s) along a wall (ArcsWithoutSlide expects {expectedSlides})");
        }
    }

    /// <summary>The log lines of the run, in <see cref="ArcSpec.Prefabs"/> mode only (null otherwise).</summary>
    public LogCapture? Log { get; private set; }

    /// <summary>The world of the arc in <see cref="ArcSpec.RealController"/> mode (null in bare mode).</summary>
    public World? RealWorld => _realWorld;

    private static void ResetAll()
    {
        // E19.d (TH2): the shared random stream of the arcs starts from its seed (in game its position depends on the draws made before).
        GameRandom.Reset();
        ResetSingletons();
        EtcStringTable.ResetForTests();
        SaveBook.Instance.ResetForTests();
    }

    public IReadOnlyList<EntityScriptProxy> Entities => ((IEntityWorldContext)Proxy).SpawnedEntities;

    /// <summary>The entity of an "Entities" record of the map (its <c>Index</c>), or null when it never spawned.</summary>
    public EntityScriptProxy? EntityByRecord(int record) => Entities.FirstOrDefault(e => e.EntityRefId == record);

    /// <summary>The index in the trace of the first execution of (slot, pc, opcode), or -1.</summary>
    public int FirstIndexOf(int slot, int pc, int opcode) => _firstIndex.TryGetValue((slot, pc, opcode), out var index) ? index : -1;

    public bool Has(int slot, int pc, int opcode) => FirstIndexOf(slot, pc, opcode) >= 0;

    /// <summary>Whether (slot, pc, opcode) ran after the trace index <paramref name="afterIndex"/>.</summary>
    public bool HasAfter(int afterIndex, int slot, int pc, int opcode)
    {
        for (var i = afterIndex + 1; i < _trace.Count; i++)
        {
            var t = _trace[i];
            if (t.Slot == slot && t.Pc == pc && t.Opcode == opcode)
            {
                return true;
            }
        }

        return false;
    }

    /// <summary>Every instruction the interpreter skipped by its size, terminated for want of a size, or cut off by
    /// the loop guard.</summary>
    public IEnumerable<ArcInstruction> SkippedOrExceeded => _trace.Where(t =>
        t.Kind is EventTraceKind.UnknownSkipped or EventTraceKind.UnknownNoSizeTerminated or EventTraceKind.LoopBudgetExceeded);

    private void Record(EventTraceRecord record)
    {
        var instruction = new ArcInstruction(
            Frame, record.ProgramSlot, record.State.Parameters[0], record.CodeIndex, record.Opcode, record.Kind);
        _firstIndex.TryAdd((instruction.Slot, instruction.Pc, instruction.Opcode), _trace.Count);
        _trace.Add(instruction);
        _lastByProgram[(instruction.Slot, instruction.ProgramStart)] = instruction;
        OnInstruction?.Invoke(instruction);
    }

    /// <summary>One frame the engine's way: every spawned entity's own <c>Update</c> - the hero's included, whose
    /// controller samples the pad - then the world's. In <see cref="ArcSpec.RealController"/> mode the world's own
    /// <c>Update</c> runs instead of the entity loop.</summary>
    public void OneFrame(float elapsed = 0.02f)
    {
        if (_realWorld is not null)
        {
            // The world already updates every entity added with AddEntity, the spawned ones included: the loop below
            // would update them twice.
            _realWorld.Update(elapsed);
        }
        else
        {
            foreach (var entity in Entities.ToList())
            {
                entity.Update(elapsed);
            }
        }

        Proxy.Update(elapsed);
        Frame++;
        _heldPreviousFrame = _held;
        _dialogueHoldPreviousFrame = _dialogueHold;
        OnFrame?.Invoke();
    }

    /// <summary>One frame with a pad button held (and just pressed) during it.</summary>
    public void Press(uint button, float elapsed = 0.02f)
    {
        _hold = button;
        OneFrame(elapsed);
        _hold = 0;
    }

    /// <summary>E19.d: holds <paramref name="directions"/> (pad bits) on every following frame until <see cref="ReleaseDirections"/>;
    /// only the first frame reports them as just pressed. <see cref="Press"/> keeps its meaning (one frame, pressed and held).</summary>
    public void HoldDirections(uint directions) => _held = directions;

    /// <summary>E19.d: lets go of the directions held by <see cref="HoldDirections"/>.</summary>
    public void ReleaseDirections() => _held = 0;

    /// <summary>E19.d: places the hero at a pixel position of the map during an arc: <c>Pos*</c> and <c>Tile*</c> together
    /// (<c>TileZ = PosZ &gt;&gt; 20</c>), then the root, like the placement of the constructor.</summary>
    public void PlaceHero(int pixelX, int pixelY, int pixelZ)
    {
        Hero.PosX = pixelX << 16;
        Hero.PosY = pixelY << 16;
        Hero.PosZ = pixelZ << 16;
        Hero.TileX = pixelX / 24;
        Hero.TileY = pixelY / 16;
        Hero.TileZ = Hero.PosZ >> 20;
        Hero.PushLogicalPositionToRoot();
    }

    /// <summary>Frames until <paramref name="done"/> holds, or fails at the arc's frame limit naming the last
    /// instruction of every program that ran and the signal that never came.</summary>
    public void RunUntil(Func<bool> done, string signal)
    {
        while (!done())
        {
            if (Frame >= Spec.FrameLimit)
            {
                throw new XunitException(StuckMessage(signal));
            }

            OneFrame();
        }
    }

    /// <summary>The text of a stuck arc: for every program that ran, the last (slot, pc, opcode) executed.</summary>
    public string StuckMessage(string signal)
    {
        var programs = _lastByProgram
            .OrderBy(p => p.Value.Frame)
            .Select(p => $"slot {p.Key.Slot} program @{p.Key.ProgramStart}: last 0x{p.Value.Opcode:X2} @{p.Value.Pc} ({p.Value.Kind}, frame {p.Value.Frame})");
        var skipped = SkippedOrExceeded.Select(t => $"0x{t.Opcode:X2} @{t.Pc} ({t.Kind})").Distinct().Take(20);
        return $"arc {Spec.Name} did not reach its end signal ({signal}) within {Spec.FrameLimit} frames. "
            + $"Last instruction of each program: [{string.Join("; ", programs)}]. "
            + $"Skipped or exceeded: [{string.Join("; ", skipped)}].";
    }

    /// <summary>Presses Square, the dialogue button, while a dialogue is open, until it closes, like the player.
    /// Fails at the arc's frame limit.</summary>
    public void CloseDialogueWithTheButton(string signal)
    {
        RunUntil(() =>
        {
            if (!DialogueDirector.Instance.IsOpen)
            {
                return true;
            }

            Press(PadState.Square);
            return !DialogueDirector.Instance.IsOpen;
        }, signal);
    }

    /// <summary>E19.d, rule of E19.f2a (docs/plan-e19-opcodes.md, "Manette des arcs"): frames until <paramref name="done"/> holds, with Square held on
    /// every frame that starts with a dialogue open and not waiting for a press - the typing is as fast as it goes, like a player who never lets go of
    /// the button - and, when the box waits for a press (the cursor of <c>\A</c>, or the typing done with the close mode's button bit), released for one
    /// frame and then pressed again (a rising edge): Square is held at the frame f if a box is open and not (the box waits for a press and Square was
    /// held at f - 1). <see cref="CloseDialogueWithTheButton"/> alternates a press and a frame without the button and stays as it is for the arcs that
    /// pinned it. Fails at the arc's frame limit; the button is let go when the helper returns.</summary>
    public void RunUntilPressingTheButtonOnEveryDialogueFrame(Func<bool> done, string signal)
    {
        try
        {
            while (!done())
            {
                if (Frame >= Spec.FrameLimit)
                {
                    throw new XunitException(StuckMessage(signal));
                }

                OneFrameWithTheDialogueButton();
            }
        }
        finally
        {
            LetGoOfTheDialogueButton();
        }
    }

    /// <summary>One frame under the rule of <see cref="RunUntilPressingTheButtonOnEveryDialogueFrame"/>, for the arcs whose own loop must also pick a choice:
    /// Square is held during it when a dialogue is open and not (the box waits for a press and Square was held during the frame before). The button stays
    /// as it is after the frame; <see cref="LetGoOfTheDialogueButton"/> lets go of it when the loop ends. E20.A362: <paramref name="elapsed"/> is the time of the frame (<c>k / 50f</c> for k ticks, as <see cref="OneFrame"/>).</summary>
    public void OneFrameWithTheDialogueButton(float elapsed = 0.02f)
    {
        var director = DialogueDirector.Instance;
        _dialogueHold = director.IsOpen && !(director.Box.IsWaitingForPress && _dialogueHoldPreviousFrame);
        OneFrame(elapsed);
    }

    /// <summary>Lets go of the button of <see cref="OneFrameWithTheDialogueButton"/>.</summary>
    public void LetGoOfTheDialogueButton() => _dialogueHold = false;

    /// <summary>The hero pawn of <see cref="ArcSpec.RealController"/> mode: the box of the export's hero (21x15x32, local
    /// (0.5, 0.5, 16)) and a <see cref="CharacterControllerComponent"/> with the export's settings, added to the world
    /// (which registers it with the motion system), then possessed by a real player controller.</summary>
    private static Entity AddControllerHeroPawn(World world, CharacterControllerSettings settings)
    {
        var root = new TransformComponent();
        var collisionComponent = new CollisionComponent();
        collisionComponent.Fixtures.Add(new ColliderFixture
        {
            Shape = new Box { Size = new Microsoft.Xna.Framework.Vector3(21f, 15f, 32f) },
            LocalPosition = new Microsoft.Xna.Framework.Vector3(0.5f, 0.5f, 16f),
            LocalRotation = Microsoft.Xna.Framework.Quaternion.Identity,
        });
        root.AddChildComponent(collisionComponent);

        var entity = new Entity
        {
            Name = "AlundraHeroTestPawn",
            RootComponent = root,
            GameplayProxyClassName = typeof(EntityScriptProxy).FullName!,
        };
        entity.AddComponent(new CharacterControllerComponent { Settings = settings });
        entity.Initialize();
        world.AddEntity(entity);

        PossessWithAPlayerController(world, entity);
        return entity;
    }

    /// <summary>E19.d (TH1): the hero of the <see cref="ArcSpec.Prefabs"/> mode - the export's prefab <c>Alundra.entity</c>, created by the call
    /// production makes for the default pawn (<c>World.SpawnEntity</c>, <c>World.InitializePlayerControllers</c>), initialised (its script
    /// proxy exists, as <c>AdoptPlayerPawn</c> needs) and possessed by a real player controller.</summary>
    private static Entity AddPrefabHeroPawn(World world, string root)
    {
        var pawn = world.SpawnEntity<Entity>(HeroPrefabId(root));
        pawn.Initialize();
        PossessWithAPlayerController(world, pawn);
        return pawn;
    }

    private static void PossessWithAPlayerController(World world, Entity pawn)
    {
        var controller = new HeroController();
        controller.Possess(pawn);
        var field = typeof(World).GetField("_playerControllers", BindingFlags.Instance | BindingFlags.NonPublic)!;
        ((List<PlayerController>)field.GetValue(world)!).Add(controller);
    }

    private static Guid HeroPrefabId(string root)
    {
        var assetInfos = JObject.Parse(File.ReadAllText(Path.Combine(root, "AssetInfos.json")));
        var entry = ((JArray)assetInfos["asset_infos"]!).Single(e => (string?)e["name"] == "Alundra" && (string?)e["asset_type"] == "entity");
        return Guid.Parse((string)entry["id"]!);
    }

    /// <summary>The headless real-map montage of <see cref="SaveBookEndToEndTests"/>, generalised to a map's folder
    /// path: all the layers of its tile map, a game whose active render view carries <paramref name="uiView"/>.</summary>
    private static World BuildWorld(string root, ArcSpec spec, SaveBookTests.RecordingUIViewRuntime uiView)
    {
        var tileMapPath = Path.Combine(root, "Maps", spec.Zone, spec.WorldName, "tilemap", spec.WorldName + ".tileMap");
        Assert.True(File.Exists(tileMapPath), $"the real export of map '{spec.WorldName}' is missing: '{tileMapPath}'");
        var tileMapData = new TileMapData();
        tileMapData.Load(JObject.Parse(File.ReadAllText(tileMapPath)));
        var tileSetData = WorldProxyGlobalFreezeTests.LoadRealVisualTileSet(root, tileMapData);

        var world = SaveScreenTestWorlds.WorldWithUIView(spec.WorldName, uiView);

        var tileMapEntity = new Entity { Name = "tileMap" };
        WorldProxyGlobalFreezeTests.SetProperty(tileMapEntity, nameof(Entity.World), world);

        var component = new TileMapComponent();
        tileMapEntity.RootComponent = component;
        component.TileMapData = tileMapData;
        component.TileSetData = tileSetData;

        WorldProxyGlobalFreezeTests.GetPrivateList<TileSetData>(component, "_tileSets").Add(tileSetData);
        WorldProxyGlobalFreezeTests.GetPrivateList<Texture2D>(component, "_tileSetTextures").Add(null!);

        var runtimeLayers = WorldProxyGlobalFreezeTests.GetLayers(component);
        for (var layerIndex = 0; layerIndex < tileMapData.Layers.Count; layerIndex++)
        {
            var layer = new TileMapLayer(tileMapData.Layers[layerIndex]);
            var cellCount = tileMapData.MapSize.Width * tileMapData.MapSize.Height;
            for (var i = 0; i < cellCount; i++)
            {
                layer.Tiles.Add(new WorldProxyGlobalFreezeTests.StubTile());
                layer.CollisionObjects.Add(null);
            }

            runtimeLayers.Add(layer);
            WorldProxyGlobalFreezeTests.InvokeBuildChunks(component, layer, layerIndex);
        }

        world.Entities.Add(tileMapEntity);
        return world;
    }
}
