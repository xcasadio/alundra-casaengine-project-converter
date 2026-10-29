#nullable enable
using System;
using System.Collections.Generic;
using System.Linq;
using System.Reflection;
using Alundra.Audio;
using Alundra.Entities;
using Alundra.Hero;
using Alundra.Maps;
using Alundra.Rendering.Effects;
using Alundra.Rng;
using Alundra.Session;
using Alundra.Tests.Support;
using Alundra.UI.Hud;
using Xunit;

namespace Alundra.Tests.Hero;

/// <summary>
/// E20.h1 T1 (docs/plan-e20-heros.md section 1.31, rule R-EL-4): the bench of the world tests of the five instant items, one run per key. The REAL world of map 14 (<see cref="HitArena"/>: real prefabs, the real controller of the hero), the flat field of 52 x 60 cells
/// (<see cref="SyntheticField"/>; the whole field in deep water for the two keys of the water), every entity of the map but the hero removed, the hero at the pixel (100, 100) facing east, the generator at the seed of the key at the head of the tick 1, the item
/// given by the real giver and equipped, the life posed on the ENTITY (<c>Hero.Hp</c>, after the reprise of the life: a lowering in the stats alone would be overwritten by the mirror of <c>MovePlayer</c>), the magic by the real setters, ONE tick per frame, the pad of the key.
/// The sound player is a recorder; the alarm of the low life is reset (a session global: the key lists the sound 400 before the heal only if the counter is 0 at the head of the run). The start of the item is installed by the seam of h0a
/// (<see cref="PlayerManager.ItemStartForTests"/>, D-H-4) unless <c>production</c> asks for the entries of the table alone (phase B).
/// What a test compares is recorded tick by tick at the END of the frame, as the keys' rows are. The effects are read after the frame as (e1) says: a game frame applies the queue and updates the reservoir once, so a created effect is seen
/// with its position advanced by its forces (<see cref="InstantItemsKey.Effect.AfterOneUpdate"/>, P2 of T0).
/// </summary>
internal sealed class InstantItemsRun : IDisposable
{
    internal sealed record Row(int Tick, int HeroHp, int HeroHpMax, int StatsHp, int StatsHpMax, int Mp, int MpMax, int Count, uint InUse, int Phase, int Counter, uint StateAfter, int Steps, IReadOnlyList<int> Sounds, IReadOnlyList<InstantItemsKey.Effect> Effects);

    internal sealed class Sounds : ISoundPlayer
    {
        internal readonly List<int> Played = new();

        public void PlaySfx(int sfxId)
        {
            if (sfxId != 0)
            {
                Played.Add(sfxId);
            }
        }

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

    private const int BootsLevel2Item = 0x1B;

    private readonly InstantItemsKey _key;
    private readonly HitArena _arena;
    private readonly Sounds _heard = new();
    private readonly List<Row> _rows = new();

    /// <summary>The start of the item as the seam installs it: the five starts of <see cref="InstantItems"/> by item.</summary>
    internal static Func<EntityScriptProxy, uint, int> Seam { get; } = (player, item) => item switch
    {
        0x24 => InstantItems.StartHerb(player, item),
        0x25 => InstantItems.StartLargePotion(player, item),
        0x26 => InstantItems.StartLargeCrystal(player, item),
        0x27 => InstantItems.StartBrew(player, item),
        0x29 => InstantItems.StartSmallPotion(player, item),
        _ => 1,
    };

    internal InstantItemsRun(InstantItemsKey key, bool production = false)
    {
        _key = key;
        GameState.Instance.ResetForTests();
        GameState.Instance.LowHpAlarmCounter = 0;
        GameRandom.Reset();
        HudDirector.Instance.ResetForTests();
        _arena = new HitArena("h1-" + key.Name, 100, 100, new List<int[]>(), 24, 0);
        try
        {
            var water = key.Name.Contains("deepwater", StringComparison.Ordinal);
            SyntheticField.Install(_arena.Arc, water ? (_, _) => new CutBench.Cell(0, 0, null, 8) : null);
            var keep = new HashSet<EntityScriptProxy> { _arena.Hero };
            foreach (var other in _arena.Arc.Entities.Where(e => !keep.Contains(e)).ToList())
            {
                other.Status = EntityStatus.FlagToDestroy;
            }

            _arena.Arc.Proxy.RecycleDestroyedEntities();
            typeof(WorldProxy).GetField("<SoundPlayer>k__BackingField", BindingFlags.Instance | BindingFlags.NonPublic)!.SetValue(_arena.Arc.Proxy, _heard);
            for (var i = 0; i < key.Count; i++)
            {
                _arena.Arc.Give(key.Item);
            }

            if (water)
            {
                _arena.Arc.Give(BootsLevel2Item);
            }

            _arena.Arc.SetMp(key.MpMax, key.Mp);
            PlayerManager.SetCurrentItemId(GameState.Instance, (uint)key.Item);
            _arena.Hero.HpMax = key.HpMax;
            _arena.Hero.Hp = key.Hp;
            if (!production)
            {
                PlayerManager.ItemStartForTests = Seam;
            }
        }
        catch
        {
            Dispose();
            throw;
        }
    }

    internal HitArena Arena => _arena;

    internal IReadOnlyList<Row> Rows => _rows;

    /// <summary>The pad of a tick: the Circle at the ticks the key presses it, and the moves of the four keys that walk, jump or swim (the scripts of <c>keys_h1_t0.py</c>).</summary>
    internal static uint PadOf(InstantItemsKey key, int tick) => key.Name switch
    {
        "herb_walk_east" or "herb_deepwater_swim" => tick == (key.Name == "herb_walk_east" ? 30 : 20) ? PadState.Right | PadState.Circle : PadState.Right,
        "herb_jump" => tick == 6 ? PadState.Cross | PadState.Circle : tick == 1 ? PadState.Cross : 0,
        "herb_deepwater_rest" => tick == 10 ? PadState.Circle : 0,
        _ => key.Presses.Contains(tick) ? PadState.Circle : 0,
    };

    private static uint State() => unchecked((uint)GameRandom.RandomSeed);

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

    /// <summary>Runs the ticks of the key, one per frame, and records a row at the end of each.</summary>
    internal void Go()
    {
        var hero = _arena.Hero;
        var stage = _arena.Arc.Proxy.EffectStage!;
        if (_key.FreeSlots is { } free)
        {
            while (stage.Reservoir.ActiveCount < EffectReservoir.SlotCount - free)
            {
                Assert.NotNull(stage.Reservoir.Create(false, 14, 0, 0, 0, 0));
            }
        }

        var known = stage.Reservoir.ActiveSlots.Select(s => (s.Index, s.Generation)).ToHashSet();
        var stateBefore = 0u;
        _arena.BeforeTick = tick =>
        {
            if (tick == 1)
            {
                GameRandom.RandomSeed = _key.Seed;
            }

            if (_key.Relower.TryGetValue(tick, out var lower))
            {
                hero.Hp = lower.Hp;
                PlayerManager.SetPlayerMp(GameState.Instance, (short)lower.Mp);
            }

            _heard.Played.Clear();
            stateBefore = State();
        };
        _arena.Begin();
        for (var tick = 1; tick <= _key.Ticks; tick++)
        {
            _arena.Frame(PadOf(_key, tick), 1);
            var created = stage.Reservoir.ActiveSlots.Where(s => !known.Contains((s.Index, s.Generation))).OrderBy(s => s.Index).ToList();
            foreach (var slot in created)
            {
                known.Add((slot.Index, slot.Generation));
            }

            var stats = GameState.Instance.PlayerStats;
            _rows.Add(new Row(tick, hero.Hp, hero.HpMax, stats.Hp, stats.HpMax, stats.Mp, stats.MpMax, GameState.Instance.NumberOfItems[_key.Item * 2 + 1], hero.ItemInUse, hero.ItemUsePhase, hero.ItemUseCounter, State(), Steps(stateBefore, State()),
                _heard.Played.ToList(), created.Select(s => new InstantItemsKey.Effect(s.TargetAnimation, s.X, s.Y, s.Z, s.ForceX, s.ForceY, s.ForceZ)).ToList()));
        }
    }

    public void Dispose()
    {
        PlayerManager.ItemStartForTests = null;
        PlayerManager.ItemDriverForTests = null;
        PlayerManager.ItemCancelForTests = null;
        _arena.Dispose();
        GameRandom.Reset();
        GameState.Instance.ResetForTests();
        HudDirector.Instance.ResetForTests();
    }
}
