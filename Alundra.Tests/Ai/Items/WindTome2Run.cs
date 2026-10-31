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
/// E20.h4e2 T1 bis (docs/plan-e20-heros.md section 1.31.8, rule R-EL-4): the bench of the world tests of the wind tome 2. The REAL world of map 14 (<see cref="HitArena"/>: real prefabs, the real controller of the hero), the flat field of 52 x 60 cells of the scenario (<see cref="SyntheticField"/>, or the relief of the key: the wall of the column 5,
/// the step, the water of the columns 6 to 8), every entity of the map but the hero removed, the blocks of the sprite 25 of the key put at their pixels in the first free cells BY THE INTERFACE (<see cref="IEntityWorldContext.SpawnEntityBySpriteIndex"/>: the entities are marked <c>HasLogicalZ</c>, as the tornado: a block born from the load of a map is not, and is not clamped to the edge of the
/// map, i2d, Q-I2-5), class A with <c>Hp</c> 5000 unless the key says otherwise, the blocks that fill the table (<c>extra_blocks</c>, not class A), the generator at the seed of the key at the head of the tick 1, the tome 50 (<c>0x32</c>) given and equipped, the magic 4/4, <c>ticksPerFrame</c> ticks per frame, the Circle pressed at the tick 1.
/// The three seams of h0a are those of the phase A (D-H-4): the start is the start of the tomes of h4a, the driver is <see cref="WindTome2Ai.Drive"/>, the cancellation is <see cref="WindTome2Ai.Cancel(EntityScriptProxy)"/> when the item in use is <c>0x32</c> and neutral otherwise (the dispatcher of the binary).
/// The registry of the runner is REPLACED by an empty one (the precedent <c>FireTome1Run</c>) holding a test handler for <c>(C, 65)</c> and the type 24 alone, which calls the internal overload of <see cref="WindTome2Ai.TornadoTick(EntityScriptProxy, IReadOnlyList{EntityScriptProxy}, int, bool, int)"/> with the settings
/// of the key's row of the plan's table (D-H4E2-8: parameters, nothing is made mutable) and notes the pushes it wrote at its return, before the physics. Everything the tests compare is recorded here, tick by tick, at the end of the tick, as the oracle's keys are.
/// </summary>
internal sealed class WindTome2Run : IDisposable
{
    internal const int Tornado = 24;
    internal const int Block = 25;
    internal const uint Item = 0x32;

    /// <summary>The settings of the plan's table of the keys: <c>InclusiveBound</c> and <c>SortThreshold</c> of the query. A <c>_dec_</c> key sorts from 3 results (the binary's), the others from 2 (production); the bound is inclusive everywhere (the tornado holds the highest case).</summary>
    internal readonly record struct Settings(bool InclusiveBound, int SortThreshold);

    internal static Settings SettingsOf(string name) => name.Contains("_dec_", StringComparison.Ordinal) ? new Settings(true, 3) : new Settings(true, 2);

    private readonly WindTome2Key.Meta _meta;
    private readonly Settings _settings;
    private int _tick;
    private uint _stateBefore;
    private readonly List<(int Tick, string Event)> _events = new();
    private readonly List<(int Tick, int X, int Y, int Z)> _forces = new();
    private readonly Dictionary<EntityScriptProxy, int> _lastSlot = new(ReferenceEqualityComparer.Instance);
    private readonly List<IDisposable> _registrations = new();

    internal readonly HitArena Arena;
    internal readonly Sounds Heard = new();

    /// <summary>One entity as the end of the tick saw it (the tornado and the blocks).</summary>
    internal sealed record EntityRow(int Tick, int Slot, EntityStatus Status, int SpriteType, uint Flags, int PosX, int PosY, int PosZ, int ForceX, int ForceY, int ForceZ, int FinalX, int FinalY, int FinalZ, int TickForceZ, int Adjusted, int Ground, int DamagedCounter, int CollisionCounter,
        int AttackAttribute, int AttackPower, int AnimationEnd, int[] Box, int DeltaX, int DeltaY, EntityScriptProxy Entity);

    internal sealed record HeroRow(int Tick, uint TargetAnimation, uint AnimationAtEnd, int PosX, int PosY, int PosZ, uint ItemInUse, int Phase, int Counter, int Mp, int? PointerSlot);

    /// <summary>The entities by tick, then by slot; a freed slot has no row.</summary>
    internal readonly Dictionary<int, Dictionary<int, EntityRow>> Entities = new();

    internal readonly Dictionary<int, HeroRow> Hero = new();

    /// <summary>The blocks put on the bench: the hits (their cooldown at 25) by tick, as the indices in <see cref="HitArena.Targets"/>.</summary>
    internal readonly Dictionary<int, List<int>> Hits = new();

    /// <summary>The pushes C65 wrote at each tick, noted at the return of its handler (before the physics): the case and the two words.</summary>
    internal readonly Dictionary<int, List<(int Slot, int X, int Y)>> Pushes = new();

    /// <summary>The generator at the head of each tick (after the seed of the tick 1).</summary>
    internal readonly Dictionary<int, uint> StateAtHead = new();

    /// <summary>The steps of the generator between the head and the end of each frame, indexed by the LAST tick of the frame.</summary>
    internal readonly Dictionary<int, int> FrameSteps = new();

    /// <summary>The events of each tick in the normal form of the keys (<c>fx(effect,animation,x,y,z)</c>, <c>snd(n)</c>), sorted.</summary>
    internal readonly Dictionary<int, List<string>> Events = new();

    /// <summary>The forces of the effects created in each tick (the effects 18 of the cancellation), in the order of their creation.</summary>
    internal readonly Dictionary<int, List<(int X, int Y, int Z)>> EffectForces = new();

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

    /// <summary>The bench of a key: the scenario is the key's own <c>meta</c> (the hero's pixel and direction, the blocks, the blocks that fill the table, the removals, the seed, the interruption), the relief is the key's by its name.</summary>
    internal static WindTome2Run ForKey(string name, WindTome2Key key, Settings settings)
        => new(name, key.Info, settings, FieldOf(name, key.Info.Cells), production: false);

    /// <summary>
    /// The bench of a key through the PRODUCTION path (E20.h4e2 T2): the scenario and the relief are the key's, the three seams of h0a are NOT installed, so the three entries <c>0x32</c> of <see cref="PlayerManager"/> alone start, drive and cancel the tome, and C65 is the handler that <see cref="NativeSpriteRegistry.CreateForProduction"/>
    /// registered in the registry of the runner (looked up before the registry is replaced; wrapped only to note the pushes at its return, like the test handler); a registry without the key leaves the code a no-op, as the game would. The settings are those of production (the row of the key's name).
    /// </summary>
    internal static WindTome2Run ForKeyInProduction(string name, WindTome2Key key)
        => new(name, key.Info, SettingsOf(name), FieldOf(name, key.Info.Cells), production: true);

    private IEntityWorldContext World => (IEntityWorldContext)Arena.Arc.Proxy;

    /// <summary>The relief of the keys with a field of their own: the wall of the column 5 (<c>0x40</c>), the step of the column 5 (height byte 1) and the deep water of the columns 6 to 8 (the cell bit <c>0x08</c>).</summary>
    internal static Func<int, int, CutBench.Cell>? FieldOf(string name, string cells)
    {
        if (cells == "flat")
        {
            return null;
        }

        static Func<int, int, CutBench.Cell> Cols(int a, int b, CutBench.Cell v) => (col, _) => col >= a && col <= b ? v : default;
        if (name.Contains("wall_col5", StringComparison.Ordinal))
        {
            return Cols(5, 5, new CutBench.Cell(0x40, 0));
        }

        if (name.Contains("step_col5", StringComparison.Ordinal))
        {
            return Cols(5, 5, new CutBench.Cell(0, 1));
        }

        if (name.Contains("water_cols6_8", StringComparison.Ordinal))
        {
            return Cols(6, 8, new CutBench.Cell(0, 0, null, 0x08));
        }

        throw new InvalidOperationException("no field for " + name);
    }

    private WindTome2Run(string name, WindTome2Key.Meta meta, Settings settings, Func<int, int, CutBench.Cell>? field, bool production)
    {
        _meta = meta;
        _settings = settings;
        var startY = meta.HeroY > 800 ? 100 : meta.HeroY; // the real map 14 has relief at y 940: the hero is born in a free place and put at his pixel once the flat field is installed.
        Arena = new HitArena("h4e2-" + name, meta.HeroX, startY, new List<int[]>(), meta.HeroDirection, 0);
        try
        {
            SyntheticField.Install(Arena.Arc, field);
            if (startY != meta.HeroY)
            {
                Arena.Arc.PlaceHero(meta.HeroX, meta.HeroY, 0);
            }

            var keep = new HashSet<EntityScriptProxy>(Arena.Targets) { Arena.Hero };
            foreach (var other in Arena.Arc.Entities.Where(e => !keep.Contains(e)).ToList())
            {
                other.Status = EntityStatus.FlagToDestroy;
            }

            Arena.Arc.Proxy.RecycleDestroyedEntities();
            typeof(WorldProxy).GetField("<SoundPlayer>k__BackingField", BindingFlags.Instance | BindingFlags.NonPublic)!.SetValue(Arena.Arc.Proxy, Heard);
            Arena.Arc.Give((int)Item);
            Arena.Arc.SetMp(4, 4);
            PlayerManager.SetCurrentItemId(GameState.Instance, Item);
            Arena.Hero.FrameCollisionTickCounter = 0;
            Arena.Hero.DamagedTickCounter = 0;
            Arena.Hero.HitCounter = 0;
            Arena.Hero.TouchingEntity = null;
            foreach (var target in meta.Targets)
            {
                Arena.Targets.Add(PutBlock(target.X, target.Y, target.ClassA, target.Set, target.Clear));
            }

            for (var i = 0; i < meta.ExtraBlocks; i++)
            {
                PutBlock(500 + (i % 10) * 10, 300 + (i / 10) * 10, classA: false, 0, 0);
            }

            if (!production)
            {
                PlayerManager.ItemStartForTests = PlayerManager.TomeStart;
                PlayerManager.ItemDriverForTests = (hero, _) => WindTome2Ai.Drive(hero);
                PlayerManager.ItemCancelForTests = (hero, item) =>
                {
                    if (item == Item)
                    {
                        WindTome2Ai.Cancel(hero);
                    }
                };
            }

            // The registry of the runner is replaced by an empty one holding the test handler of C65 for the type 24 alone: the sprite 25 and the others run their own programs (the precedent FireTome1Run).
            var runner = Arena.Arc.Runner;
            runner.NativeHandlersEnabled = false;
            EventProgramRunner.NativeSpriteTypeFilterForTests = new HashSet<int> { Tornado };
            NativeSpriteHandler? production65 = null;
            if (production)
            {
                // The registry of the runner is the registry of production: C65 is looked up there BEFORE it is replaced (absent = the code stays a no-op, a red test where the key matters).
                runner.NativeSprites.TryGet(ScriptHelper.ProgramCTick, WindTome2Ai.TornadoCode, Tornado, out production65);
            }

            typeof(EventProgramRunner).GetField("<NativeSprites>k__BackingField", BindingFlags.Instance | BindingFlags.NonPublic)!.SetValue(runner, new NativeSpriteRegistry());
            if (!production)
            {
                _registrations.Add(runner.NativeSprites.Register(ScriptHelper.ProgramCTick, WindTome2Ai.TornadoCode, new[] { Tornado }, (entity, context, state) => TestHandler(entity, context, () => WindTome2Ai.TornadoTick(entity, context.SpawnedEntities, TargetQuery.StoredCount(context.SpawnedEntities), _settings.InclusiveBound, _settings.SortThreshold))));
            }
            else if (production65 is not null)
            {
                _registrations.Add(runner.NativeSprites.Register(ScriptHelper.ProgramCTick, WindTome2Ai.TornadoCode, new[] { Tornado }, (entity, context, state) => TestHandler(entity, context, () => production65(entity, context, state))));
            }

            NativeEffects.CreatedForTests = slot =>
            {
                _events.Add((_tick, $"fx({slot.TargetEffect},{slot.TargetAnimation},{slot.X},{slot.Y},{slot.Z})"));
                _forces.Add((_tick, slot.ForceX, slot.ForceY, slot.ForceZ));
            };
        }
        catch
        {
            Dispose();
            throw;
        }
    }

    /// <summary>C65 for the bench: the call (the internal overload with the settings of the key, or the handler of production), then the pushes it wrote (the entities whose pair of words changed) noted for the tick.</summary>
    private void TestHandler(EntityScriptProxy tornado, IEntityWorldContext context, Action call)
    {
        var before = context.SpawnedEntities.Select(e => (Entity: e, X: e.PreviousAdjustedForceX, Y: e.PreviousAdjustedForceY)).ToList();
        call();
        foreach (var (entity, x, y) in before)
        {
            if (entity.PreviousAdjustedForceX != x || entity.PreviousAdjustedForceY != y)
            {
                if (!Pushes.TryGetValue(_tick, out var list))
                {
                    Pushes[_tick] = list = new List<(int, int, int)>();
                }

                list.Add((entity.Slot, entity.PreviousAdjustedForceX, entity.PreviousAdjustedForceY));
            }
        }
    }

    /// <summary>A block of the sprite 25 at the pixel (X, Y), born by the interface, on the ground (the key's blocks rest at the binary's height 1: the DLL's 0), class A with 5000 hit points unless the key says not, with the raw flags of the key set and cleared.</summary>
    internal EntityScriptProxy PutBlock(int x, int y, bool classA, uint set, uint clear)
    {
        var block = World.SpawnEntityBySpriteIndex(Arena.Hero, false, Block, x << 16, y << 16, 0, 0);
        Assert.NotNull(block);
        block!.PosZ = 0;
        if (classA)
        {
            block.Flags |= EntityFlags.ClassA;
            block.Hp = 5000;
        }

        block.Flags = (block.Flags | set) & ~clear;
        return block;
    }

    private static uint State() => unchecked((uint)GameRandom.RandomSeed);

    /// <summary>Runs the ticks 1 to <paramref name="last"/> (default: the key's), <paramref name="ticksPerFrame"/> per frame. The scenario's interruption (R-EL-6: the animation 0x31 posed on the hero before the tick, as the oracle's poke) and removals (the blocks taken off at the head of the tick) are those of the key's <c>meta</c>.</summary>
    internal void Go(int? last = null, int ticksPerFrame = 1)
    {
        var end = last ?? _meta.Ticks;
        Arena.BeforeTick = tick =>
        {
            _tick = tick;
            Heard.Tick = tick;
            if (tick == 1)
            {
                GameRandom.RandomSeed = _meta.Seed;
            }

            StateAtHead[tick] = State();
            if ((tick - 1) % ticksPerFrame == 0)
            {
                _stateBefore = State();
            }

            if (_meta.Hurt == tick)
            {
                Arena.Hero.TargetAnimationId = 0x31;
            }

            if (_meta.Remove.TryGetValue(tick, out var gone))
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
                rows[e.Slot] = new EntityRow(tick, e.Slot, e.Status, e.SpriteType, e.Flags, e.PosX, e.PosY, e.PosZ, e.ForceX, e.ForceY, e.ForceZ, e.FinalForceX, e.FinalForceY, e.FinalForceZ, e.TickForceZ, e.ForceAdjusted, e.IsOnGround, e.DamagedTickCounter, e.FrameCollisionTickCounter,
                    e.CurrentAttack?.Attribute ?? -1, e.CurrentAttack?.Power ?? -1, e.ForceResetAnimationFlag, new[] { e.HitBoxX, e.HitBoxY, e.HitBoxZ, e.CollisionWidth, e.CollisionDepth, e.CollisionHeight }, e.LastTickDeltaX, e.LastTickDeltaY, e);
            }

            Entities[tick] = rows;
            var hero = Arena.Hero;
            var kept = hero.ItemSpawnedEntity;
            int? pointerSlot = null;
            if (kept is not null)
            {
                // The key's word is the CASE the pointer designates: a recycled entity has left the table (its Slot is negative) but the pointer still names the case it held.
                if (kept.Slot >= 0)
                {
                    _lastSlot[kept] = kept.Slot;
                }

                pointerSlot = _lastSlot.TryGetValue(kept, out var slot) ? slot : kept.Slot;
            }

            Hero[tick] = new HeroRow(tick, hero.TargetAnimationId, 0, hero.PosX, hero.PosY, hero.PosZ, hero.ItemInUse, hero.ItemUsePhase, hero.ItemUseCounter, GameState.Instance.PlayerStats.Mp, pointerSlot);
            Hits[tick] = Arena.Targets.Select((t, index) => (t, index)).Where(p => p.t.Status != EntityStatus.Destroyed && p.t.FrameCollisionTickCounter == 25).Select(p => p.index).ToList();

            // The sparks of the hit pass of this tick: three effects 9 at the centre of each hit (the stage updates them at once; their place is the centre the hit pass wrote).
            foreach (var (x, y, z) in Arena.Samples[^1].Sparks)
            {
                for (var k = 0; k < NativeEffects.HitSparkCount; k++)
                {
                    _events.Add((tick, $"fx(9,0,{x},{y},{z + 1})"));
                }
            }
        };

        Arena.Begin();
        for (var tick = 1; tick <= end; tick += ticksPerFrame)
        {
            var ticks = Math.Min(ticksPerFrame, end - tick + 1);
            Arena.Frame(tick == 1 ? PadState.Circle : 0, ticks);
            FrameSteps[tick + ticks - 1] = Steps(_stateBefore, State());
            LastTick = tick + ticks - 1;

            // The END of the frame: the DLL validates the switch of animation there (D-H4C1-3); the current animation of the hero is read now.
            for (var t = tick; t <= LastTick; t++)
            {
                Hero[t] = Hero[t] with { AnimationAtEnd = Arena.Hero.CurrentAnimationId };
            }
        }

        foreach (var tick in Enumerable.Range(1, LastTick))
        {
            var list = _events.Where(e => e.Tick == tick).Select(e => e.Event).ToList();
            list.AddRange(Heard.Played.Where(p => p.Tick == tick && p.Sfx != 0).Select(p => $"snd({p.Sfx})"));
            list.Sort(StringComparer.Ordinal);
            Events[tick] = list;
            EffectForces[tick] = _forces.Where(f => f.Tick == tick).Select(f => (f.X, f.Y, f.Z)).ToList();
            if (!Pushes.ContainsKey(tick))
            {
                Pushes[tick] = new List<(int, int, int)>();
            }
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

    /// <summary>The first line where a target (not the tornado) at the status 2 realises another step than its final force (<c>LastTickDeltaX/Y</c> against <c>FinalForceX/Y</c>, read at the end of the tick; D-H4E2-12 <c>tcD</c>), for an entity that was in the table at the tick before; null when none does.</summary>
    internal int? ContactTick()
    {
        int? first = null;
        for (var tick = 2; tick <= LastTick; tick++)
        {
            foreach (var (slot, row) in Entities[tick])
            {
                if (row.SpriteType == Tornado || row.Status != EntityStatus.Normal || !Entities[tick - 1].ContainsKey(slot))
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
        Arena.Dispose();
    }
}
