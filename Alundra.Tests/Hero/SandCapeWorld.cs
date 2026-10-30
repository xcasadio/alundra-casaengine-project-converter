#nullable enable
using System;
using System.Collections.Generic;
using System.Linq;
using CasaEngine.Framework.Assets.Animations;
using CasaEngine.Framework.AI.Navigation;
using CasaEngine.Framework.Scene.Entities.Components;
using Alundra.Entities;
using Alundra.Entities.Spawning;
using Alundra.Events;
using Alundra.Hero;
using Alundra.Items;
using Alundra.Maps;
using Alundra.Physics;
using Alundra.Rendering.Effects;
using Alundra.Session;
using Alundra.Tests.Support;
using World = CasaEngine.Framework.Scene.World.World;

namespace Alundra.Tests.Hero;

/// <summary>
/// E20.h2 T2 (docs/plan-e20-heros.md section 1.30.6, phase B): the montage of the world tests of the sand cape. <see cref="JumpHeroRig"/> (the real <see cref="World"/>, the real controller of the hero with the settings of the export, the free pad, the mask <c>0x41</c> of the real hero)
/// on a field of synthetic cells painted as the oracle's fields (<c>docs/plan-e20-annexe/e20-h2-disc/oracle/cape_terrain.py</c>: F1 a patch of sand in plain ground, F2 a step down of 16 px, F3 a step up, F4 sand then plain), the item tables, the cape (<c>0x20</c>) owned and equipped on the
/// Circle, the animation sets and chains of the five states (the hero record of the export: <c>0x20</c> 72 ticks then <c>0x22</c>, <c>0x21</c> 72 ticks then Idle, <c>0x22</c> a loop, <c>0x23</c> 32 ticks chained to itself with the sound 11, <c>0x24</c> 16 ticks then <c>0x22</c> with the sound 17; the
/// byte <c>0xD0</c>, <c>0xD4</c> or <c>0xD1</c>), a recorder of the sounds. One <see cref="Step"/> is one tick (50 Hz) and records a <see cref="Row"/>; the row 0 is the state before the first tick. No seam of h0a is installed: the entries of the cape in <see cref="PlayerManager"/> alone run.
/// </summary>
internal sealed class SandCapeWorld
{
    internal const uint Cape = 0x20;

    /// <summary>The pseudo-bit of the walkability mask of the hero (T0 P0: <c>0x20000</c>, free: the bits in use are <c>0x01</c>, <c>0x40</c>, <c>0x1000</c> and <c>0x10000</c>).</summary>
    internal const uint Bit = 0x20000;

    internal const uint Circle = PadState.Circle;
    internal const uint Right = PadState.Right;
    internal const uint Left = PadState.Left;
    internal const uint Up = PadState.Up;
    internal const uint Down = PadState.Down;
    internal const uint Cross = PadState.Cross;

    internal const int RefusalSound = 3;
    internal const int Px = 65536;

    /// <summary>A field of the oracle: walkability, height (in cells of 16 px) and ground property by cell, the slope byte (null: flat), the height of the hero (pixels).</summary>
    internal sealed record Field(string Name, Func<int, int, int> Wk, Func<int, int, int> Hb, Func<int, int, int> Gp, Func<int, int, int>? Slope, float Z);

    private static int Sw(int c, int r) => 0x18;

    private static int Gp6(int c, int r) => 6;

    private static int Zero(int c, int r) => 0;

    internal static readonly Field Sand = new("sand everywhere", Sw, Zero, Gp6, null, 0f);

    /// <summary>F1: a patch of sand (columns 2 to 9, rows 3 to 10) in plain ground of the same height.</summary>
    internal static readonly Field F1 = new("F1", (c, r) => c is >= 2 and <= 9 && r is >= 3 and <= 10 ? 0x18 : 0, Zero, (c, r) => c is >= 2 and <= 9 && r is >= 3 and <= 10 ? 6 : 0, null, 0f);

    /// <summary>F2: sand everywhere, a step down of 16 px to the east of the column 6.</summary>
    internal static readonly Field F2 = new("F2", Sw, (c, _) => c <= 6 ? 1 : 0, Gp6, null, 16f);

    /// <summary>F3: sand everywhere, a step up of 16 px to the east of the column 6.</summary>
    internal static readonly Field F3 = new("F3", Sw, (c, _) => c <= 6 ? 0 : 1, Gp6, null, 0f);

    /// <summary>F4: sand up to the column 6, plain ground after.</summary>
    internal static readonly Field F4 = new("F4", (c, _) => c <= 6 ? 0x18 : 0, Zero, (c, _) => c <= 6 ? 6 : 0, null, 0f);

    /// <summary>F2': sand everywhere at 16 px, but a lower block (0 px) to the south-east (east of the column 6 AND south of the row 6): the leading corners of a walk east straddle the rows 6 and 7.</summary>
    internal static readonly Field F2Partial = new("F2'", Sw, (c, r) => c <= 6 || r <= 6 ? 1 : 0, Gp6, null, 16f);

    /// <summary>Plain ground everywhere (no sand): the cape cannot start.</summary>
    internal static readonly Field Grass = new("grass", Zero, Zero, Zero, null, 0f);

    /// <summary>The mixed corner of the oracle's X1: the hero at (100, 100) has its corners on the cells (3, 5), (4, 5), (3, 6), (4, 6). Variant A: one deep corner (4, 6) among sand; variant B: one sand corner (3, 5) among deep water. The slope byte is 4 (flat).</summary>
    internal static Field MixedCorner(string variant)
    {
        bool IsDeep(int c, int r) => variant == "A" ? c == 4 && r == 6 : !(c == 3 && r == 5);
        return new Field("mixed " + variant, (c, r) => IsDeep(c, r) ? 0 : 0x18, Zero, (c, r) => IsDeep(c, r) ? 8 : 6, (_, _) => 4, 0f);
    }

    /// <summary>One tick as the end of the tick saw it.</summary>
    internal readonly record struct Row(int Tick, uint State, uint Item, int Counter, int ForceX, int FinalForceX, int PosX, int PosY, int PosZ, uint Mask, uint HitAnimByte);

    internal JumpHeroRig Rig { get; }

    internal RecordingSoundPlayer Sounds { get; } = new();

    internal List<Row> Rows { get; } = new();

    /// <summary>The sounds heard, with the tick that asked them.</summary>
    internal List<(int Tick, int Sfx)> Heard { get; } = new();

    internal int Tick { get; private set; }

    /// <summary>E20.e2 (w5): the effect stage of the montage, when a test attaches one (<see cref="AttachEffectStage"/>); run once at the end of every tick, as the world does.</summary>
    internal EffectStage? Stage { get; private set; }

    internal EntityScriptProxy Hero => Rig.Hero;

    internal GameState State => Rig.Host.GameState;

    internal float X => Hero.PosX / (float)Px;

    internal float Y => Hero.PosY / (float)Px;

    internal uint Mask => Hero.Controller!.Settings.WalkabilityMask;

    internal bool HasBit => (Mask & Bit) != 0;

    private SandCapeWorld(JumpHeroRig rig)
    {
        Rig = rig;
        rig.Host.SoundPlayer = Sounds;
        Rows.Add(Snapshot());
    }

    /// <summary>The host of the montage: the script host of the montage that is also the world context of the loop of the exit (the entities it lists), like <see cref="CarryHost"/>.</summary>
    private sealed class Host : ContactHost, IEntityWorldContext
    {
        public Host(uint playerControlFlags, HeroController controller)
            : base(playerControlFlags: playerControlFlags, playerController: controller)
        {
        }

        IReadOnlyList<EntityScriptProxy> IEntityWorldContext.SpawnedEntities => All;

        EntityScriptProxy? IEntityWorldContext.PlayerEntity => All.Find(proxy => proxy.IsPlayer);

        public EntityScriptProxy? EntityFollowedByCamera { get; set; }

        public void SetForcedCameraLookAt(int x, int y, int z) => EntityFollowedByCamera = null;

        public EntityScriptProxy? SpawnEntityByRecordId(EntityScriptProxy logicEntity, int entityRecordId) => null;

        void IEntityWorldContext.DestroyEntity(EntityScriptProxy entity) => entity.Status = EntityStatus.FlagToDestroy;

        NavigationGrid2D? IEntityWorldContext.NavigationGrid => null;
    }

    /// <summary>
    /// The montage on <paramref name="field"/>, the hero at (<paramref name="x"/>, <paramref name="y"/>) pixels at the height of the field. <paramref name="boots"/> 0 to 3: the boots #26 to #28 ("to walk in the sand", the object <c>0x19 + boots</c>) owned.
    /// </summary>
    internal static SandCapeWorld Build(Field field, float x = 100f, float y = 100f, int boots = 0, Action<World, ContactHost>? configure = null, bool obstacleProbe = false)
    {
        var cells = FlatCells.Create(52, 60, cell: (c, r) => (field.Wk(c, r), field.Hb(c, r)), groundProperty: field.Gp, slope: field.Slope);
        var rig = JumpHeroRig.Build(
            cells,
            probeFactory: obstacleProbe ? host => new MovementObstacleProbe(host) : null,
            configure: configure,
            x: x,
            y: y,
            z: field.Z,
            freePad: true,
            attackClock: true,
            hostFactory: (flags, controller) => new Host(flags, controller) { ItemTables = ItemTables.GetOrCreate(ProjectRootFinder.Find()) });
        rig.Controller.Settings.WalkabilityMask = CellsCollisionField.BaseWalkabilityMask;
        rig.Hero.Flags |= EntityFlags.ClassB; // the real hero's mask is 0x41 (PrefabArcSupportTests)
        rig.Controller.Settings.WalkabilityMask = CellsCollisionField.WalkabilityMaskFor(rig.Hero.Flags);
        var state = rig.Host.GameState;
        state.NumberOfItems[(int)Cape * 2 + 1] = 1;
        state.PlayerStats.ItemId = (short)Cape;
        if (boots > 0)
        {
            state.NumberOfItems[(0x19 + boots) * 2 + 1] = 1;
        }

        PlayerManager.RefreshHeroWalkabilityMask(rig.Hero, state);
        InstallAnimations(rig);
        return new SandCapeWorld(rig);
    }

    // The five states of the cape (the hero record of the export): id, speed, acceleration byte, sound, chain target (-1: loops), ticks.
    private static readonly (int Id, int Speed, int Acceleration, int Sfx, int ChainTo, int Ticks)[] CapeStates =
    {
        (0x20, 0, 0xD0, 15, 0x22, 72), (0x21, 0, 0xD0, 15, 0, 72), (0x22, 0, 0xD4, 0, -1, 32), (0x23, 128, 0xD1, 11, 0x23, 32), (0x24, 288, 0xD0, 17, 0x22, 16),
    };

    private static void InstallAnimations(JumpHeroRig rig)
    {
        var sprite = rig.HeroEntity.GetComponent<AnimatedSpriteComponent>()!;
        var sets = new Dictionary<int, AnimSetEntry>(rig.Hero.AnimSetsByAnim!);
        var ends = new Dictionary<int, AnimationEndInfo>(rig.Hero.AnimationEndByAnimDirection!);
        foreach (var (id, speed, acceleration, sfx, chainTo, ticks) in CapeStates)
        {
            sets[id] = new AnimSetEntry { Anim = id, Speed = speed, Acceleration = acceleration, Sfx = sfx };
            for (var direction = 0; direction < AnimationTables.DirectionNames.Length; direction++)
            {
                var once = chainTo >= 0;
                sprite.AddAnimation(MakeAnimation(id, AnimationTables.DirectionNames[direction], ticks * 0.02f, once ? AnimationType.Once : AnimationType.Loop));
                if (once)
                {
                    ends[id * EntitySpawnFactory.IdsvDirectionStride + direction] = new AnimationEndInfo { Kind = AnimationEndKind.Chain, ChainTargetAnimationId = chainTo };
                }
            }
        }

        rig.Hero.AnimSetsByAnim = sets;
        rig.Hero.AnimationEndByAnimDirection = ends;
    }

    private static Animation2d MakeAnimation(int id, string direction, float seconds, AnimationType type)
    {
        var spriteId = Guid.Parse("bbbbbbbb-0000-0000-0000-000000000001");
        var data = new Animation2dData { Name = $"bank_anim{id}_{direction}", AnimationType = type };
        data.Parts.Add(new Animation2dPartData { Id = "sprite", DefaultSpriteId = spriteId });
        var track = new Animation2dTrackData { TargetPartId = "sprite", Property = Animation2dTrackProperty.Sprite };
        track.SpriteKeyframes.Add(new Animation2dGuidKeyframeData(0f, spriteId));
        track.SpriteKeyframes.Add(new Animation2dGuidKeyframeData(seconds, spriteId));
        data.Tracks.Add(track);
        return new Animation2d(data);
    }

    private Row Snapshot() => new(Tick, Hero.TargetAnimationId, Hero.ItemInUse, Hero.ItemUseCounter, Hero.ForceX, Hero.FinalForceX, Hero.PosX, Hero.PosY, Hero.PosZ, Mask, (uint)Hero.HitAnimByte);

    /// <summary>One tick with the buttons <paramref name="hold"/> held and <paramref name="pressed"/> pressed (their rising edge).</summary>
    internal Row Step(uint hold = 0, uint pressed = 0)
    {
        Tick++;
        Sounds.Requests.Clear();
        Rig.Step(hold, pressed);
        if (Stage != null)
        {
            Stage.RunFrame(1, new[] { false });
            Hero.FrameCounter += 1; // the frame counter (+0x1C) of the world's loop, which the sand cadences read: 0 at the first tick (as the montage of the run)
        }
        foreach (var sfx in Sounds.Requests)
        {
            Heard.Add((Tick, sfx));
        }

        var row = Snapshot();
        Rows.Add(row);
        return row;
    }

    /// <summary>Ticks until the tick <paramref name="tick"/> included with nothing held.</summary>
    internal void IdleUntil(int tick)
    {
        while (Tick < tick)
        {
            Step();
        }
    }

    /// <summary>The Circle at the first tick, then nothing until the tick 73 (the plunge is the ticks 1 to 72, the state <c>0x22</c> from the 73).</summary>
    internal SandCapeWorld Dive()
    {
        Step(Circle, Circle);
        IdleUntil(73);
        return this;
    }

    /// <summary>Gives the host an effect stage over <paramref name="bank"/> (the dust of the steps is queued on it by the hero and created by its frame).</summary>
    internal EffectStage AttachEffectStage(string bankRoot, int map)
    {
        var stage = new EffectStage();
        stage.Load(Alundra.Tests.Rendering.Effects.EffectGolden.BankOf(bankRoot, map));
        Rig.Host.EffectStage = stage;
        Stage = stage;
        return stage;
    }

    /// <summary>Puts the hero at (<paramref name="x"/>, <paramref name="y"/>) pixels, at its height (a warp: the root of the entity and the position of the proxy).</summary>
    internal void Teleport(float x, float y)
    {
        var root = Rig.HeroEntity.RootComponent!.LocalTransform;
        root.Position = new Microsoft.Xna.Framework.Vector3(x, y, root.Position.Z);
        Hero.PosX = (int)(x * Px);
        Hero.PosY = (int)(y * Px);
    }

    /// <summary>The sounds heard at <paramref name="tick"/>.</summary>
    internal int[] SoundsAt(int tick) => Heard.Where(h => h.Tick == tick).Select(h => h.Sfx).ToArray();

    /// <summary>The ticks at which the sound <paramref name="sfx"/> was heard.</summary>
    internal int[] TicksOf(int sfx) => Heard.Where(h => h.Sfx == sfx).Select(h => h.Tick).ToArray();

    /// <summary>Holds <paramref name="hold"/> for <paramref name="ticks"/> ticks.</summary>
    internal void Hold(uint hold, int ticks)
    {
        for (var i = 0; i < ticks; i++)
        {
            Step(hold);
        }
    }

    /// <summary>Whether every row from the tick <paramref name="from"/> to <paramref name="to"/> included is in the state <paramref name="state"/>.</summary>
    internal bool StateIs(uint state, int from, int to) => Enumerable.Range(from, to - from + 1).All(t => Rows[t].State == state);

    /// <summary>Whether the item in use is <paramref name="item"/> at every tick from <paramref name="from"/> to <paramref name="to"/> included.</summary>
    internal bool ItemIs(uint item, int from, int to) => Enumerable.Range(from, to - from + 1).All(t => Rows[t].Item == item);
}
