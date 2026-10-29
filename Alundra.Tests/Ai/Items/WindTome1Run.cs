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
/// E20.h4e1 T1 (docs/plan-e20-heros.md section 1.31.7, rule R-EL-4): the bench of the world tests of the wind tome 1. The REAL world of map 14 (<see cref="HitArena"/>: real prefabs, the real controller of the hero), the flat field of 52 x 60 cells of the scenario (<see cref="SyntheticField"/>, or the field asked, the
/// relief of the key), every entity of the map but the hero removed, the blocks of the sprite 25 of the key put at their pixels in the first free cells (class A, <c>Hp</c> 5000, unless the key says otherwise), the decoy (a block that is not class A), the generator at the seed of the key at the head of the tick 1, the tome 49 (<c>0x31</c>) given
/// and equipped, the magic 4/4, <c>ticksPerFrame</c> ticks per frame, the Circle pressed at the tick 1. The native handlers of the arena are OFF: the strike of the sprite 22 runs its own programs (E1 in line, no registry key). The three seams of h0a are those of the phase A (D-H-4): the start is the start of the tomes of h4a, the driver is
/// <see cref="WindTome1Ai.Drive(EntityScriptProxy, int, bool, bool, int)"/> with the settings of the key's row of the plan's table (D-H4E1-7: passed as parameters, nothing is made mutable), the cancellation is <see cref="WindTome1Ai.Cancel"/> when the item in use is <c>0x31</c> and neutral otherwise (the dispatcher of the binary).
/// Everything the tests compare is recorded here, tick by tick, at the inventory pass of the tick, as the oracle's keys are.
/// </summary>
internal sealed class WindTome1Run : IDisposable
{
    internal const uint Seed = 0x12345678;
    internal const int Strike = 22;
    internal const int Block = 25;
    internal const uint Item = 0x31;

    /// <summary>The settings of the plan's table of the keys: <c>StrikeDuringPose</c> (the gate <c>0x33</c> removed), <c>InclusiveBound</c> and <c>SortThreshold</c> of the query.</summary>
    internal readonly record struct Settings(bool StrikeDuringPose, bool InclusiveBound, int SortThreshold);

    /// <summary>The settings of the keys without a target (the query finds nobody: the bound and the sort do not matter).</summary>
    internal static Settings NoTarget(bool strikeDuringPose = false) => new(strikeDuringPose, true, 2);

    private readonly WindTome1Key.Meta? _meta;
    private readonly Settings _settings;
    private int _tick;
    private uint _stateBefore;
    private readonly List<(int Tick, string Event)> _events = new();

    internal readonly HitArena Arena;
    internal readonly Sounds Heard = new();

    /// <summary>One entity as the inventory pass of the tick saw it.</summary>
    internal sealed record EntityRow(int Tick, int Slot, EntityStatus Status, int SpriteType, uint Flags, int PosX, int PosY, int PosZ, int ForceX, int ForceY, int ForceZ, uint TargetAnimation, int AnimationEnd, int DamagedCounter, int CollisionCounter,
        int TouchedBy, int Ground, int Adjusted, int Floor, EntityScriptProxy Entity);

    internal sealed record HeroRow(int Tick, uint TargetAnimation, uint AnimationAtEnd, int PosX, int PosY, int PosZ, uint ItemInUse, int Phase, int Counter, int Mp, int LastTargetSlot);

    /// <summary>The entities (the strikes, the blocks) by tick, then by slot; a freed slot has no row.</summary>
    internal readonly Dictionary<int, Dictionary<int, EntityRow>> Entities = new();

    internal readonly Dictionary<int, HeroRow> Hero = new();

    /// <summary>The blocks put on the bench: the hits (their cooldown at 25) by tick, as the indices in <see cref="HitArena.Targets"/>.</summary>
    internal readonly Dictionary<int, List<int>> Hits = new();

    /// <summary>The generator at the head of each tick (after the seed of the tick 1).</summary>
    internal readonly Dictionary<int, uint> StateAtHead = new();

    /// <summary>The steps of the generator between the head and the end of each frame, indexed by the LAST tick of the frame.</summary>
    internal readonly Dictionary<int, int> FrameSteps = new();

    /// <summary>The events of each tick in the normal form of <see cref="WindTome1Key.NormalEvents"/>, sorted.</summary>
    internal readonly Dictionary<int, List<string>> Events = new();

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

    /// <summary>The bench of a key: the scenario is the key's own <c>meta</c> (the hero's pixel and direction, the blocks, the decoy, the kill, the seed, the interruption).</summary>
    internal static WindTome1Run ForKey(string name, WindTome1Key key, Settings settings, Func<int, int, CutBench.Cell>? cell = null)
        => new(name, key.Info, settings, cell, install: true);

    /// <summary>The bench of a key through the PRODUCTION path (E20.h4e1 T2): the scenario is the key's, the three seams of h0a are NOT installed, so the three entries of the item <c>0x31</c> in <see cref="PlayerManager"/> alone run the tome, with the settings of production.</summary>
    internal static WindTome1Run ForKeyInProduction(string name, WindTome1Key key, Func<int, int, CutBench.Cell>? cell = null)
        => new(name, key.Info, new Settings(WindTome1Ai.ProductionStrikeDuringPose, TargetQuery.InclusiveBound, TargetQuery.SortThreshold), cell, install: false);

    /// <summary>The bench with no scenario of a key and no seam (the tests that spawn what they need themselves).</summary>
    internal static WindTome1Run Bare(string name, int heroX = 100, int heroY = 100)
        => new(name, null, NoTarget(), null, install: false, heroX, heroY);

    private WindTome1Run(string name, WindTome1Key.Meta? meta, Settings settings, Func<int, int, CutBench.Cell>? cell, bool install, int heroX = 100, int heroY = 100)
    {
        _meta = meta;
        _settings = settings;
        Arena = new HitArena("h4e1-" + name, meta?.HeroX ?? heroX, meta?.HeroY ?? heroY, new List<int[]>(), meta?.HeroDirection ?? 24, 0);
        try
        {
            SyntheticField.Install(Arena.Arc, cell);
            var keep = new HashSet<EntityScriptProxy> { Arena.Hero };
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
            foreach (var block in meta?.Targets ?? Array.Empty<WindTome1Key.Block>())
            {
                Arena.Targets.Add(PutBlock(block.X, block.Y, block.ClassA, block.ZRaw, block.XRaw));
            }

            if (meta?.Decoy is { } decoy)
            {
                Arena.Targets.Add(PutBlock(decoy[0], decoy[1], classA: false, null, null));
            }

            Arena.Arc.Runner.NativeHandlersEnabled = false;
            if (install)
            {
                PlayerManager.ItemStartForTests = PlayerManager.TomeStart;
                PlayerManager.ItemDriverForTests = (hero, _) => WindTome1Ai.Drive(hero, TargetQuery.StoredCount(((IEntityWorldContext)Arena.Arc.Proxy).SpawnedEntities), _settings.StrikeDuringPose, _settings.InclusiveBound, _settings.SortThreshold);
                PlayerManager.ItemCancelForTests = (hero, item) =>
                {
                    if (item == Item)
                    {
                        WindTome1Ai.Cancel(hero);
                    }
                };
            }

            NativeEffects.CreatedForTests = slot => _events.Add((_tick, $"fx({slot.TargetEffect},{slot.TargetAnimation},{slot.X},{slot.Y},{slot.Z})"));
        }
        catch
        {
            Dispose();
            throw;
        }
    }

    /// <summary>A block of the sprite 25 at the pixel (X, Y), on the ground (the key's blocks rest at the binary's height 1: the DLL's 0), with the overrides of the key's raw Z (the binary's frame) and raw X.</summary>
    internal EntityScriptProxy PutBlock(int x, int y, bool classA, int? zRaw, int? xRaw)
    {
        // The raw X of the key is the pixel it floors to: the engine pulls the position of an entity from its float root at each tick (the whole pixel), so the block is born AT that pixel (its fraction is the compare's, see WindTome1Compare).
        var block = ((IEntityWorldContext)Arena.Arc.Proxy).SpawnEntityBySpriteIndex(Arena.Hero, false, Block, (xRaw.HasValue ? xRaw.Value >> 16 : x) << 16, y << 16, 0, 0);
        Assert.NotNull(block);
        block!.PosZ = zRaw.HasValue ? zRaw.Value - 1 : 0;

        if (classA)
        {
            block.Flags |= EntityFlags.ClassA;
            block.Hp = 5000;
        }

        return block;
    }

    private static uint State() => unchecked((uint)GameRandom.RandomSeed);

    /// <summary>
    /// Runs the ticks 1 to <paramref name="last"/> (default: the key's), <paramref name="ticksPerFrame"/> per frame. The scenario's interruption (R-EL-6: the animation 0x31 posed on the hero before the tick, as the oracle's poke) and kill (the block taken off at the head of the tick, a new class A block put in its case at the head of the next)
    /// are those of the key's <c>meta</c>. <paramref name="atHead"/>: a hook told the tick before it runs (for the tests that spawn what they need themselves); <paramref name="press"/>: the Circle pressed at the tick 1.
    /// </summary>
    internal void Go(int? last = null, int ticksPerFrame = 1, Action<int>? atHead = null, bool press = true)
    {
        var end = last ?? _meta!.Ticks;
        var seed = _meta?.Seed ?? Seed;
        Arena.BeforeTick = tick =>
        {
            _tick = tick;
            Heard.Tick = tick;
            if (tick == 1)
            {
                GameRandom.RandomSeed = seed;
            }

            StateAtHead[tick] = State();
            if ((tick - 1) % ticksPerFrame == 0)
            {
                _stateBefore = State();
            }

            if (_meta?.Hurt == tick)
            {
                Arena.Hero.TargetAnimationId = 0x31;
            }

            if (_meta?.Kill is { } kill)
            {
                if (tick == kill.Tick)
                {
                    Arena.Targets[kill.Target].Status = EntityStatus.FlagToDestroy;
                }
            }

            atHead?.Invoke(tick);
        };
        Arena.AfterTick = tick =>
        {
            // The oracle's kill: the block of the case is recycled in the tick (the pass of the destroyed entities follows the map events), and a new class A block is born in the case right AFTER that tick, seen by the key's row of the tick still in the status 1 (not yet run).
            if (_meta?.Kill is { } kill && tick == kill.Tick)
            {
                Arena.Targets[kill.Target] = PutBlock(kill.X, kill.Y, classA: true, null, null);
            }

            var rows = new Dictionary<int, EntityRow>();
            foreach (var entity in Arena.Arc.Entities.Where(e => e != Arena.Hero && e.Status != EntityStatus.Destroyed && e.Slot >= 1).OrderBy(e => e.Slot))
            {
                rows[entity.Slot] = new EntityRow(tick, entity.Slot, entity.Status, entity.SpriteType, entity.Flags, entity.PosX, entity.PosY, entity.PosZ, entity.ForceX, entity.ForceY, entity.ForceZ, entity.TargetAnimationId, entity.ForceResetAnimationFlag,
                    entity.DamagedTickCounter, entity.FrameCollisionTickCounter, entity.TouchingEntity?.GameplayProxy is EntityScriptProxy toucher ? toucher.Slot : 0, entity.IsOnGround, entity.ForceAdjusted, entity.FloorHeight, entity);
            }

            Entities[tick] = rows;
            var hero = Arena.Hero;
            Hero[tick] = new HeroRow(tick, hero.TargetAnimationId, 0, hero.PosX, hero.PosY, hero.PosZ, hero.ItemInUse, hero.ItemUsePhase, hero.ItemUseCounter, GameState.Instance.PlayerStats.Mp, hero.ItemLastTargetSlot);
            Hits[tick] = Arena.Targets.Select((t, index) => (t, index)).Where(p => p.t.Status != EntityStatus.Destroyed && p.t.FrameCollisionTickCounter == 25).Select(p => p.index).ToList();

            // The sparks of the hit pass of this tick: three effects 9 at the centre of each (the stage updates them at once; their place is the centre the hit pass wrote).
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
            Arena.Frame(press && tick == 1 ? PadState.Circle : 0, ticks);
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
        PlayerManager.ItemStartForTests = null;
        PlayerManager.ItemDriverForTests = null;
        PlayerManager.ItemCancelForTests = null;
        EventProgramRunner.NativeSpriteTypeFilterForTests = null;
        NativeEffects.CreatedForTests = null;
        Arena.Dispose();
    }
}
