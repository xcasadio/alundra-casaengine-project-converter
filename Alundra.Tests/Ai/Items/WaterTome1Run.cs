#nullable enable
using System;
using System.Collections.Generic;
using System.Linq;
using System.Reflection;
using Xunit;
using Alundra.Ai;
using Alundra.Ai.Items;
using Alundra.Audio;
using Alundra.Combat;
using Alundra.Entities;
using Alundra.Events;
using Alundra.Hero;
using Alundra.Maps;
using Alundra.Rendering.Effects;
using Alundra.Rng;
using Alundra.Session;
using Alundra.Tests.Support;

namespace Alundra.Tests.Ai.Items;

/// <summary>
/// E20.h4f1 T1 bis (docs/plan-e20-heros.md section 1.31.9, rule R-EL-4): the bench of the world tests of the water tome 1. The REAL world of map 14 (<see cref="HitArena"/>: real prefabs, the real controller of the hero), the flat field of 52 x 60 cells of the scenario (<see cref="SyntheticField"/>, or the relief of the key: the wall of the column 5, the step, the water), every entity of the map but the hero removed,
/// the blocks of the sprite 25 of the key put at their pixels in the first free cells BY THE INTERFACE (<see cref="IEntityWorldContext.SpawnEntityBySpriteIndex"/>: the entities are marked <c>HasLogicalZ</c>, as the orbs the pilot births by the interface; a block born from the load of a map is not, and is not clamped to the edge of the map, i2d, Q-I2-5: this bench is the game's for the ORBS,
/// not for a block of the map), class A with <c>Hp</c> 5000, the generator at the seed of the key at the head of the tick 1, the tome 45 (<c>0x2D</c>) given and equipped, the life and the magic of the key, <c>ticksPerFrame</c> ticks per frame, the Circle pressed at the tick 1 (and the pad of the key's name for the walks and the Circle held).
/// The three seams of h0a are those of the phase A (D-H-4): the start is the start of the tomes of h4a, the driver is <see cref="WaterTome1Ai.Drive(EntityScriptProxy)"/>, the cancellation is <see cref="WaterTome1Ai.Cancel(EntityScriptProxy)"/> when the item in use is <c>0x2D</c> or <c>0x2E</c> (the indices 14 and 15 of the dispatcher <c>0x800350C0</c>) and neutral otherwise.
/// The registry of the runner is REPLACED by an empty one (the precedent <see cref="FireTome1Run"/>) holding a test handler for <c>(C, 75)</c> and the type 19 alone, which calls the internal overload of <see cref="WaterTome1Ai.OrbTick(EntityScriptProxy, EntityScriptProxy, IReadOnlyList{EntityScriptProxy}, int, bool, int, bool, bool)"/> with the three settings of the key's row of the plan's table
/// (D-H4F1-11: parameters, nothing is made mutable) and notes nothing (no key carries the push, revision 3.1). Everything the tests compare is recorded here, tick by tick, at the inventory pass of the tick, as the oracle's keys are; the animations of the entities and the hero are read at the END of the frame (the DLL validates the switch of animation there, D-H4C1-3, D-H4F1-12 (2)).
/// The events: the effect 26 reaches <see cref="NativeEffects.CreatedForTests"/> at the tick of its creation; the effects 5, 8, 9 and 14 do not (<c>CreateHealSpark</c> has no hook; the others are those of the hit pass and of <c>DestroyEntity</c>): they are the NEW slots of <see cref="EffectReservoir.ActiveSlots"/> read at the hook of the tick t + 1 for the line t of the key (D-H4F1-12 (3), revision 4.3),
/// so a run goes one tick past the last line of the key.
/// </summary>
internal sealed class WaterTome1Run : IDisposable
{
    internal const int Orb = 19;
    internal const int Block = 25;
    internal const uint Item = 0x2D;
    internal const uint Seed = 0x12345678;

    private const uint Up = 0x1000, Right = 0x2000, Down = 0x4000, Left = 0x8000;

    /// <summary>The three settings of the plan's table of the keys: <c>InclusiveBound</c> and <c>SortThreshold</c> of the query, and <c>ReleaseOnce</c> (the corrected release of Q-H4F1-1, D-H4F1-9).</summary>
    internal readonly record struct Settings(bool InclusiveBound, int SortThreshold, bool ReleaseOnce);

    /// <summary>The row of the plan's table for a key: the cases with a target in the binary mode (false, 3, false); the four <c>_qfix</c> (true, 2, false, the production's); <c>circfix</c> (indifferent, indifferent, true); every other key indifferent (false, 3, false).</summary>
    internal static Settings SettingsOf(string name)
        => name.Contains("qfix", StringComparison.Ordinal) ? new Settings(true, 2, false) : name.Contains("circfix", StringComparison.Ordinal) ? new Settings(false, 3, true) : new Settings(false, 3, false);

    /// <summary>A scenario: the key's own <c>meta</c> (the hero's pixel and life, the blocks, the removals, the seed, the interruption), the relief and the pad of the key's name, or a critic's.</summary>
    internal sealed record Scenario(string Name, int Ticks, uint Seed, int HeroX, int HeroY, int Hp, int HpMax, int? Hurt, IReadOnlyList<(int X, int Y)> Targets, IReadOnlyDictionary<int, int[]> Remove, Func<int, int, CutBench.Cell>? Field, Func<int, uint> Pad, int? Lock, int Mp = 4, uint ItemId = Item, bool HeroLogicalZ = false);

    private readonly Scenario _scenario;
    private readonly Settings _settings;
    private int _tick;
    private uint _stateBefore;
    private readonly List<(int Tick, string Event)> _events = new();
    private readonly List<IDisposable> _registrations = new();
    private HashSet<int> _seen = new();

    internal readonly HitArena Arena;
    internal readonly Sounds Heard = new();

    /// <summary>One entity as the inventory pass of the tick saw it (the evaluated box included) and as the END of the frame saw its animation.</summary>
    internal sealed record EntityRow(int Tick, int Slot, EntityStatus Status, int SpriteType, uint Flags, int PosX, int PosY, int PosZ, int ForceX, int ForceY, int ForceZ, uint TargetAnimation, uint TargetDirection, int AnimationEnd, int Plus274, int Plus27C, int Word280, int Word284, int Word288, int Word28C, int Word290,
        int Push0, int Push1, int FinalX, int FinalY, int Adjusted, int Ground, int Slope, int DamagedCounter, int CollisionCounter, bool Blocked, int? TouchedBy, int[] Box, int? Attribute, int? Power, int DeltaX, int DeltaY, uint AnimationAtEnd, uint DirectionAtEnd, int RowAtEnd, EntityScriptProxy Entity);

    internal sealed record HeroRow(int Tick, uint TargetAnimation, uint AnimationAtEnd, int PosX, int PosY, int PosZ, int ForceX, int ForceY, int Hp, uint ItemInUse, int Phase, int Counter, int HealCounter, int Mp);

    /// <summary>The entities (the orbs, the blocks) by tick, then by slot; a freed slot has no row.</summary>
    internal readonly Dictionary<int, Dictionary<int, EntityRow>> Entities = new();

    internal readonly Dictionary<int, HeroRow> Hero = new();

    /// <summary>The blocks put on the bench: the hits (their cooldown at 25) by tick, as the indices in <see cref="HitArena.Targets"/>.</summary>
    internal readonly Dictionary<int, List<int>> Hits = new();

    /// <summary>The generator at the head of each tick (after the seed of the tick 1).</summary>
    internal readonly Dictionary<int, uint> StateAtHead = new();

    /// <summary>The generator after each frame, indexed by the LAST tick of the frame.</summary>
    internal readonly Dictionary<int, uint> StateAfter = new();

    /// <summary>The steps of the generator between the head and the end of each frame, indexed by the LAST tick of the frame.</summary>
    internal readonly Dictionary<int, int> FrameSteps = new();

    /// <summary>The count of the query (<see cref="TargetQuery.StoredCount"/>) at the end of each tick.</summary>
    internal readonly Dictionary<int, int> Counts = new();

    /// <summary>The events of each tick in the normal form of the keys (<c>fx(26,0,x,y,z)</c> from <see cref="NativeEffects.CreatedForTests"/>, <c>snd(n)</c>), sorted.</summary>
    internal readonly Dictionary<int, List<string>> Events = new();

    /// <summary>The effects that reached <see cref="NativeEffects.CreatedForTests"/> at each tick, in the order of their creation (the order of the cases for the cancellation).</summary>
    internal readonly Dictionary<int, List<string>> Created = new();

    /// <summary>The slots new on the reservoir at the end of each tick (other than the effects 0 and 26): the effect, the animation and the place taken back by the force (the slot has been updated once; the Z of an effect 9 in the binary's frame, plus one), as <c>fx(effect,animation,x,y,z)</c>.</summary>
    internal readonly Dictionary<int, List<(int Effect, string Text)>> NewSlots = new();

    internal int LastTick;

    internal sealed class Sounds : ISoundPlayer
    {
        internal int Tick;
        internal readonly List<(int Tick, int Sfx)> Played = new();

        public void PlaySfx(int sfxId) => Played.Add((Tick, sfxId));

        public void RemixVoice(int sfxId, int left, int right)
        {
        }

        public void FlushFrameSounds()
        {
        }

        public void StopAllSfx()
        {
        }
    }

    private static Func<int, uint> Spans(params (int A, int B, uint Bits)[] spans) => t =>
    {
        var v = t == 1 ? PadState.Circle : 0u;
        foreach (var (a, b, bits) in spans)
        {
            if (t >= a && t <= b)
            {
                v |= bits;
            }
        }

        return v;
    };

    /// <summary>The pad of a key's name: the Circle at the tick 1 for all; the walks and the Circle held of the key's name.</summary>
    internal static Func<int, uint> PadOf(string name) => name switch
    {
        "walk_east" => Spans((175, 250, Right)),
        "walk_south_west" => Spans((175, 215, Down | Left)),
        "walk_north_into_wall" => Spans((175, 260, Up)),
        "circle_tap_200" => Spans((200, 204, PadState.Circle)),
        "circle_hold_330_360" => Spans((330, 360, PadState.Circle)),
        "circle_hold_343_350" or "circle_hold_343_350_circfix" => Spans((343, 350, PadState.Circle)),
        "circle_hold_342_346" => Spans((342, 346, PadState.Circle)),
        _ => Spans(),
    };

    /// <summary>
    /// E20.h4f2 T1: the pad of a key of the water tome 2 (the make-keys scripts of h4f2 and of the critic): the Circle at the tick 1 for all; the walks, the jump and the Circle windows of the key's name (the walks and the jump start at the tick 235 and 240, after the last birth and the heal: the keys of the water tome 1 start at 175).
    /// </summary>
    internal static Func<int, uint> Pad2Of(string name) => name switch
    {
        "walk_east" => Spans((235, 310, Right)),
        "walk_south_west" => Spans((235, 275, Down | Left)),
        "walk_north_into_wall" => Spans((235, 320, Up)),
        "walk_west_to_edge" => Spans((235, 330, Left)),
        "jump240" => Spans((240, 242, 0x40u)),
        "circle_tap_200" => Spans((200, 204, PadState.Circle)),
        "circle_hold_330_360" => Spans((330, 360, PadState.Circle)),
        "circle_hold_352_356" => Spans((352, 356, PadState.Circle)),
        "circle_hold_353_360" or "circle_hold_353_360_circfix" => Spans((353, 360, PadState.Circle)),
        "circle_hold_392_396" => Spans((392, 396, PadState.Circle)),
        "circle_hold_393_400" or "circle_hold_393_400_circfix" => Spans((393, 400, PadState.Circle)),
        "crit2_recast394" or "crit2_recast394_hurt400" or "crit2_recast394_lock400" => Spans((394, 395, PadState.Circle)),
        "crit2_recast_late" => Spans((440, 441, PadState.Circle)),
        "crit2_hold_375_400" or "crit2_hold_375_400_circfix" => Spans((375, 400, PadState.Circle)),
        "crit2_hold_1_300" or "crit2_hold_1_300_circfix" => Spans((1, 300, PadState.Circle)),
        _ => Spans(),
    };

    /// <summary>E20.h4f2 T1: the tick of the lock of the controls of a lock key of the water tome 2 (the digits of its name; <c>lock100_one_free</c>: 100), null for the others.</summary>
    internal static int? LockOf(string name)
        => name == "lock100_one_free" ? 100 : name.Contains("lock", StringComparison.Ordinal) && System.Text.RegularExpressions.Regex.Match(name, @"(\d+)$") is { Success: true } m ? int.Parse(m.Value, System.Globalization.CultureInfo.InvariantCulture) : null;

    /// <summary>The relief of the keys with a field of their own: the wall of the column 5 (<c>0x40</c>), the step of 16 px of the columns 5 to 9 (height byte 1), the deep water of the columns 5 to 12 (the cell bit <c>0x08</c>) or 3 to 5, and the wall of the row 4.</summary>
    internal static Func<int, int, CutBench.Cell>? FieldOf(string name)
    {
        static Func<int, int, CutBench.Cell> Cols(int a, int b, CutBench.Cell v) => (col, _) => col >= a && col <= b ? v : default;
        return name switch
        {
            "wall_col5" => Cols(5, 5, new CutBench.Cell(0x40, 0)),
            "wall_col3" => Cols(3, 3, new CutBench.Cell(0x40, 0)),
            "step_hb1_col5_9" => Cols(5, 9, new CutBench.Cell(0, 1)),
            "water_cols5_12" => Cols(5, 12, new CutBench.Cell(0, 0, null, 0x08)),
            "hero_in_water_cols3_5" => Cols(3, 5, new CutBench.Cell(0, 0, null, 0x08)),
            "walk_north_into_wall" => (_, row) => row == 4 ? new CutBench.Cell(0x40, 0) : default,
            _ => null,
        };
    }

    /// <summary>The bench of a key: the scenario is the key's own <c>meta</c>, the relief, the pad and the settings the key's name.</summary>
    internal static WaterTome1Run ForKey(string name, WaterTome1Key key, Settings? settings = null)
    {
        var m = key.Info;
        return new WaterTome1Run(new Scenario(name, m.Ticks, m.Seed, m.HeroX, m.HeroY, m.Hp, m.HpMax, m.Hurt, m.Targets, m.Remove, FieldOf(name), PadOf(name), null), settings ?? SettingsOf(name), production: false);
    }

    /// <summary>
    /// E20.h4f2 T1: the bench of a key of the water tome 2 (the item <c>0x2E</c>, the tome 46 given and equipped): the scenario is the key's own <c>meta</c> (the magic included), the relief, the pad (<see cref="Pad2Of"/>), the lock (<see cref="LockOf"/>) and the settings the key's name. The three seams of h0a are those of the phase A: the driver is
    /// <see cref="WaterTome1Ai.Drive(EntityScriptProxy, uint)"/> with the item in use. <paramref name="heroLogicalZ"/> (D-H4F2-10) marks the hero <c>HasLogicalZ</c> as an entity born by the interface, so that the step of the hero is clamped to the edge of the map as the binary's is: the real hero of the game is NOT marked (O-E19-17, D-E19-25),
    /// the option is taken by the second pass of <c>walk_west_to_edge</c> alone.
    /// </summary>
    internal static WaterTome1Run ForWater2Key(string name, WaterTome1Key key, Settings? settings = null, bool heroLogicalZ = false)
    {
        var m = key.Info;
        return new WaterTome1Run(new Scenario(name, m.Ticks, m.Seed, m.HeroX, m.HeroY, m.Hp, m.HpMax, m.Hurt, m.Targets, m.Remove, FieldOf(name), Pad2Of(name), LockOf(name), m.Mp, 0x2E, heroLogicalZ), settings ?? SettingsOf(name), production: false);
    }

    /// <summary>
    /// The bench of a key through the PRODUCTION path (E20.h4f1 T2): the scenario, the relief and the pad are the key's, the three seams of h0a are NOT installed, so the three entries <c>0x2D</c> of <see cref="PlayerManager"/> alone start, drive and cancel the tome, and C75 is the handler that <see cref="NativeSpriteRegistry.CreateForProduction"/> registered in the registry of the runner
    /// (looked up before the registry is replaced; a registry without the key leaves the code a no-op, as the game would). The settings of the query and the release are those of production, whatever the key's name says.
    /// </summary>
    internal static WaterTome1Run ForKeyInProduction(string name, WaterTome1Key key)
    {
        var m = key.Info;
        return new WaterTome1Run(new Scenario(name, m.Ticks, m.Seed, m.HeroX, m.HeroY, m.Hp, m.HpMax, m.Hurt, m.Targets, m.Remove, FieldOf(name), PadOf(name), null), SettingsOf(name), production: true);
    }

    /// <summary>
    /// E20.h4f2 T2: the bench of a key of the water tome 2 through the PRODUCTION path: the scenario, the relief, the pad and the lock are those of <see cref="ForWater2Key"/> (the item <c>0x2E</c>, the tome 46 given and equipped, the magic of the key), the three seams of h0a are NOT installed, so the three entries <c>0x2E</c> of <see cref="PlayerManager"/> alone start, drive and cancel the tome,
    /// and C75 is the handler that <see cref="NativeSpriteRegistry.CreateForProduction"/> registered (the one of the water tome 1, shared by the two tomes). The settings of the query and the release are those of production, whatever the key's name says.
    /// </summary>
    internal static WaterTome1Run ForWater2KeyInProduction(string name, WaterTome1Key key)
    {
        var m = key.Info;
        return new WaterTome1Run(new Scenario(name, m.Ticks, m.Seed, m.HeroX, m.HeroY, m.Hp, m.HpMax, m.Hurt, m.Targets, m.Remove, FieldOf(name), Pad2Of(name), LockOf(name), m.Mp, 0x2E), SettingsOf(name), production: true);
    }

    /// <summary>The scenarios of the five keys of the critic: the hero at (40, 100) (the edge), the lock of the player's controls in the head of the tick T (the locked branch of <see cref="PlayerManager"/>, which calls the cancellation), 62 blocks (the one-free table), the Cross at the ticks 200 to 202 (the hero jumps).</summary>
    internal static WaterTome1Run ForCritic(string name) => new(CriticScenario(name), new Settings(false, 3, false), production: false);

    internal static Scenario CriticScenario(string name)
    {
        var none = new Dictionary<int, int[]>();
        return name switch
        {
            "crit_edge_west_x40" => new Scenario(name, 420, Seed, 40, 100, 4, 12, null, new List<(int, int)>(), none, null, Spans(), null),
            "crit_lock200" => new Scenario(name, 240, Seed, 100, 100, 4, 12, null, new List<(int, int)>(), none, null, Spans(), 200),
            "crit_lock342" => new Scenario(name, 382, Seed, 100, 100, 4, 12, null, new List<(int, int)>(), none, null, Spans(), 342),
            "crit_lock100_one_free" => new Scenario(name, 130, Seed, 100, 100, 4, 12, null, Enumerable.Repeat((1100, 900), 62).ToList(), none, null, Spans(), 100),
            "crit_jump200" => new Scenario(name, 280, Seed, 100, 100, 4, 12, null, new List<(int, int)>(), none, null, Spans((200, 202, 0x40u)), null),
            _ => throw new InvalidOperationException(name),
        };
    }

    private IEntityWorldContext World => (IEntityWorldContext)Arena.Arc.Proxy;

    private WaterTome1Run(Scenario scenario, Settings settings, bool production)
    {
        _scenario = scenario;
        _settings = settings;
        var startY = scenario.HeroY > 800 ? 100 : scenario.HeroY; // the real map 14 has relief at y 940: the hero is born in a free place and put at his pixel once the flat field is installed.
        Arena = new HitArena("h4f1-" + scenario.Name, scenario.HeroX, startY, new List<int[]>(), 24, 0);
        try
        {
            SyntheticField.Install(Arena.Arc, scenario.Field);
            if (startY != scenario.HeroY)
            {
                Arena.Arc.PlaceHero(scenario.HeroX, scenario.HeroY, 0);
            }

            var keep = new HashSet<EntityScriptProxy>(Arena.Targets) { Arena.Hero };
            foreach (var other in Arena.Arc.Entities.Where(e => !keep.Contains(e)).ToList())
            {
                other.Status = EntityStatus.FlagToDestroy;
            }

            Arena.Arc.Proxy.RecycleDestroyedEntities();
            typeof(WorldProxy).GetField("<SoundPlayer>k__BackingField", BindingFlags.Instance | BindingFlags.NonPublic)!.SetValue(Arena.Arc.Proxy, Heard);
            Arena.Arc.Give((int)scenario.ItemId);
            Arena.Arc.SetMp(scenario.Mp, 4);
            PlayerManager.SetCurrentItemId(GameState.Instance, scenario.ItemId);
            if (scenario.HeroLogicalZ)
            {
                Arena.Hero.HasLogicalZ = true;
            }

            Arena.Hero.Hp = scenario.Hp;
            Arena.Hero.HpMax = scenario.HpMax;
            Arena.Hero.FrameCollisionTickCounter = 0;
            Arena.Hero.DamagedTickCounter = 0;
            Arena.Hero.HitCounter = 0;
            Arena.Hero.TouchingEntity = null;
            foreach (var (x, y) in scenario.Targets)
            {
                Arena.Targets.Add(PutBlock(x, y));
            }

            if (!production)
            {
                PlayerManager.ItemStartForTests = PlayerManager.TomeStart;
                PlayerManager.ItemDriverForTests = scenario.ItemId == Item ? (hero, _) => WaterTome1Ai.Drive(hero) : (hero, item) => WaterTome1Ai.Drive(hero, item);
                PlayerManager.ItemCancelForTests = (hero, item) =>
                {
                    if (item is Item or 0x2E)
                    {
                        WaterTome1Ai.Cancel(hero);
                    }
                };
            }

            // The registry of the runner is replaced by an empty one holding the handler of C75 for the type 19 alone: the sprite 25 and the others run their own programs (the precedent FireTome1Run, D-H4D2-10). In production the handler is the one the registry of production held (looked up BEFORE the replacement).
            var runner = Arena.Arc.Runner;
            runner.NativeHandlersEnabled = false;
            EventProgramRunner.NativeSpriteTypeFilterForTests = new HashSet<int> { Orb };
            NativeSpriteHandler? production75 = null;
            if (production)
            {
                runner.NativeSprites.TryGet(ScriptHelper.ProgramCTick, WaterTome1Ai.OrbCode, Orb, out production75);
            }

            typeof(EventProgramRunner).GetField("<NativeSprites>k__BackingField", BindingFlags.Instance | BindingFlags.NonPublic)!.SetValue(runner, new NativeSpriteRegistry());
            if (!production)
            {
                _registrations.Add(runner.NativeSprites.Register(ScriptHelper.ProgramCTick, WaterTome1Ai.OrbCode, new[] { Orb }, (entity, context, state) =>
                    WaterTome1Ai.OrbTick(entity, Arena.Hero, context.SpawnedEntities, TargetQuery.StoredCount(context.SpawnedEntities), _settings.InclusiveBound, _settings.SortThreshold, (state.TickPad.ButtonsHold & PadState.Circle) != 0, _settings.ReleaseOnce)));
            }
            else if (production75 is not null)
            {
                _registrations.Add(runner.NativeSprites.Register(ScriptHelper.ProgramCTick, WaterTome1Ai.OrbCode, new[] { Orb }, production75));
            }

            NativeEffects.CreatedForTests = slot => _events.Add((_tick, $"fx({slot.TargetEffect},{slot.TargetAnimation},{slot.X},{slot.Y},{slot.Z})"));
        }
        catch
        {
            Dispose();
            throw;
        }
    }

    /// <summary>A block of the sprite 25 at the pixel (X, Y), born by the interface, on the ground (the key's blocks rest at the binary's height 1: the DLL's 0), class A with 5000 hit points.</summary>
    internal EntityScriptProxy PutBlock(int x, int y)
    {
        var block = World.SpawnEntityBySpriteIndex(Arena.Hero, false, Block, x << 16, y << 16, 0, 0);
        Assert.NotNull(block);
        block!.PosZ = 0;
        block.Flags |= EntityFlags.ClassA;
        block.Hp = 5000;
        return block;
    }

    private static uint State() => unchecked((uint)GameRandom.RandomSeed);

    /// <summary>
    /// Runs the ticks 1 to <paramref name="last"/> (default: one past the key's, the reservoir of the tick t + 1 giving the effects of the line t), <paramref name="ticksPerFrame"/> per frame. The scenario's interruption (R-EL-6: the animation 0x31 posed on the hero before the tick, as the oracle's poke), the lock of the controls
    /// (the critic's: the bit at the head of the tick T, off at T + 1) and the removals (the blocks taken off at the head of the tick) are those of the scenario.
    /// </summary>
    internal void Go(int? last = null, int ticksPerFrame = 1)
    {
        var end = last ?? _scenario.Ticks + 1;
        Arena.BeforeTick = tick =>
        {
            _tick = tick;
            Heard.Tick = tick;
            if (tick == 1)
            {
                GameRandom.RandomSeed = _scenario.Seed;
            }

            StateAtHead[tick] = State();
            if ((tick - 1) % ticksPerFrame == 0)
            {
                _stateBefore = State();
            }

            if (_scenario.Hurt == tick)
            {
                Arena.Hero.TargetAnimationId = 0x31;
            }

            if (_scenario.Lock == tick)
            {
                GameState.Instance.PlayerControlFlags |= GameState.PlayerControlBits.ControlLocked;
            }
            else if (_scenario.Lock == tick - 1)
            {
                GameState.Instance.PlayerControlFlags &= ~GameState.PlayerControlBits.ControlLocked;
            }

            if (_scenario.Remove.TryGetValue(tick, out var gone))
            {
                foreach (var index in gone)
                {
                    Arena.Targets[index].Status = EntityStatus.FlagToDestroy;
                }
            }
        };
        Arena.AfterTick = tick =>
        {
            var rows = new Dictionary<int, EntityRow>();
            foreach (var e in Arena.Arc.Entities.Where(e => e != Arena.Hero && e.Status != EntityStatus.Destroyed && e.Slot >= 1).OrderBy(e => e.Slot))
            {
                e.EvaluateFrameBox();
                rows[e.Slot] = new EntityRow(tick, e.Slot, e.Status, e.SpriteType, e.Flags, e.PosX, e.PosY, e.PosZ, e.ForceX, e.ForceY, e.ForceZ, e.TargetAnimationId, e.TargetDirection, e.ForceResetAnimationFlag, TomeWords.Read274(e), e.ItemState,
                    TomeWords.ReadAiWord(e, 0), TomeWords.ReadAiWord(e, 1), TomeWords.ReadAiWord(e, 2), TomeWords.ReadAiWord(e, 3), TomeWords.ReadAiWord(e, 4), e.PreviousAdjustedForceX, e.PreviousAdjustedForceY, e.FinalForceX, e.FinalForceY, e.ForceAdjusted, e.IsOnGround, e.Slope_18c,
                    e.DamagedTickCounter, e.FrameCollisionTickCounter, e.BlockedByEntity != null, e.TouchingEntity?.GameplayProxy is EntityScriptProxy toucher ? toucher.Slot : null,
                    new[] { e.HitBoxX, e.HitBoxY, e.HitBoxZ, e.CollisionWidth, e.CollisionDepth, e.CollisionHeight }, e.CurrentAttack?.Attribute, e.CurrentAttack?.Power, e.LastTickDeltaX, e.LastTickDeltaY, 0, 0, 0, e);
            }

            Entities[tick] = rows;
            var hero = Arena.Hero;
            Hero[tick] = new HeroRow(tick, hero.TargetAnimationId, 0, hero.PosX, hero.PosY, hero.PosZ, hero.ForceX, hero.ForceY, hero.Hp, hero.ItemInUse, hero.ItemUsePhase, hero.ItemUseCounter, hero.ItemHealCounter, GameState.Instance.PlayerStats.Mp);
            Hits[tick] = Arena.Targets.Select((t, index) => (t, index)).Where(p => p.t.Status != EntityStatus.Destroyed && p.t.FrameCollisionTickCounter == 25).Select(p => p.index).ToList();
            Counts[tick] = TargetQuery.StoredCount(World.SpawnedEntities);

            // The slots new on the reservoir since the tick before (the effect 0 is the one the world holds at the tick 1, foreign to the spell; the effect 26 reaches the hook of the cancellation).
            var active = (World.EffectStage?.Reservoir.ActiveSlots ?? Enumerable.Empty<EffectSlot>()).ToList();
            var fresh = new List<(int, string)>();
            foreach (var f in active.Where(f => !_seen.Contains(f.Index) && f.TargetEffect is not (0 or 26)))
            {
                fresh.Add((f.TargetEffect, $"fx({f.TargetEffect},{f.TargetAnimation},{f.X - f.ForceX},{f.Y - f.ForceY},{unchecked(f.Z - f.ForceZ + (f.TargetEffect == 9 ? 1 : 0))})"));
            }

            _seen = active.Select(f => f.Index).ToHashSet();
            NewSlots[tick] = fresh;
        };

        Arena.Begin();
        for (var tick = 1; tick <= end; tick += ticksPerFrame)
        {
            var ticks = Math.Min(ticksPerFrame, end - tick + 1);
            Arena.Frame(_scenario.Pad(tick), ticks);
            StateAfter[tick + ticks - 1] = State();
            FrameSteps[tick + ticks - 1] = Steps(_stateBefore, State());
            LastTick = tick + ticks - 1;

            // The END of the frame: the DLL validates the switch of animation there (D-H4C1-3); the animation, the direction and the row are read now.
            for (var t = tick; t <= LastTick; t++)
            {
                foreach (var (slotNumber, row) in Entities[t].ToList())
                {
                    var entity = row.Entity;
                    Entities[t][slotNumber] = row with { AnimationAtEnd = entity.CurrentAnimationId, DirectionAtEnd = entity.CurrentDirection, RowAtEnd = entity.AnimationDirection };
                }

                Hero[t] = Hero[t] with { AnimationAtEnd = Arena.Hero.CurrentAnimationId };
            }
        }

        foreach (var tick in Enumerable.Range(1, LastTick))
        {
            var list = _events.Where(e => e.Tick == tick).Select(e => e.Event).ToList();
            Created[tick] = list.ToList();
            list.AddRange(Heard.Played.Where(p => p.Tick == tick && p.Sfx != 0).Select(p => $"snd({p.Sfx})"));
            list.Sort(StringComparer.Ordinal);
            Events[tick] = list;
        }
    }

    /// <summary>The number of steps of the generator from <paramref name="from"/> to <paramref name="to"/> (at most 64), -1 when it is not reached.</summary>
    internal static int Steps(uint from, uint to)
    {
        var s = from;
        for (var k = 0; k <= 64; k++)
        {
            if (s == to)
            {
                return k;
            }

            s = unchecked(s * 0x7D2B89DDu + 0xE06A02E7u);
        }

        return -1;
    }

    /// <summary>
    /// <c>tcD</c> of R-EL-9: the first line where an orb that was at the status 2 at the line before realises another step than its final force (<c>LastTickDeltaX/Y</c> against <c>FinalForceX/Y</c>, read at the end of the tick); null when none does.
    /// </summary>
    internal int? ContactTick()
    {
        int? first = null;
        for (var tick = 2; tick <= LastTick; tick++)
        {
            foreach (var (slot, row) in Entities[tick])
            {
                if (row.SpriteType != Orb || !Entities[tick - 1].TryGetValue(slot, out var before) || before.SpriteType != Orb || before.Status != EntityStatus.Normal)
                {
                    continue;
                }

                if ((row.DeltaX, row.DeltaY) != (row.FinalX, row.FinalY))
                {
                    first = first is null ? tick : Math.Min(first.Value, tick);
                }
            }
        }

        return first;
    }

    /// <summary>The lives of the entities of a sprite type, by the order of their births (tick, slot): the rows of a slot from the first tick it is present until it is absent (or until another object holds the slot).</summary>
    internal List<List<EntityRow>> Lives(int spriteType)
    {
        var lives = new List<List<EntityRow>>();
        var open = new Dictionary<int, List<EntityRow>>();
        for (var tick = 1; tick <= LastTick; tick++)
        {
            foreach (var (slot, row) in Entities[tick].Where(e => e.Value.SpriteType == spriteType).OrderBy(r => r.Key))
            {
                if (!open.TryGetValue(slot, out var life) || !ReferenceEquals(life[^1].Entity, row.Entity))
                {
                    life = new List<EntityRow>();
                    open[slot] = life;
                    lives.Add(life);
                }

                life.Add(row);
            }
        }

        return lives.OrderBy(l => l[0].Tick).ThenBy(l => l[0].Slot).ToList();
    }

    public void Dispose()
    {
        foreach (var registration in _registrations)
        {
            registration.Dispose();
        }

        PlayerManager.ItemStartForTests = null;
        PlayerManager.ItemDriverForTests = null;
        PlayerManager.ItemCancelForTests = null;
        EventProgramRunner.NativeSpriteTypeFilterForTests = null;
        NativeEffects.CreatedForTests = null;
        GameState.Instance.PlayerControlFlags = 0;
        Arena.Dispose();
    }
}
