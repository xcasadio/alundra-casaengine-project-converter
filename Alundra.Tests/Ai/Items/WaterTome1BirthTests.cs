#nullable enable
using System;
using System.Collections.Generic;
using System.Linq;
using System.Reflection;
using Xunit;
using Alundra.Ai;
using Alundra.Ai.Items;
using Alundra.Audio;
using Alundra.Entities;
using Alundra.Events;
using Alundra.Maps;
using Alundra.Rendering.Effects;
using Alundra.Session;
using Alundra.Tests.Audio;
using Alundra.Tests.Support;

namespace Alundra.Tests.Ai.Items;

/// <summary>
/// E20.h4f1 T1, phase A1, test (e1) (docs/plan-e20-heros.md section 1.31.9): an orb born by <c>SpawnEntityBySpriteIndex</c> called by the test, with no <c>Drive</c> (it is the phase A2's), the eight words of the pilot written by the test (the first record of the table, the counter 40), on the REAL world of map 14
/// (<see cref="HitArena"/>: real prefabs, the real controller of the hero, the real physics that consumes the push) with the flat field of the keys and a registry of its own holding the key of C75 (the native switch of D-F4-7 is on for the type 19 alone: C75 runs natively, the programs of the sprite are the runner's own, E0 in line).
/// This bench is the one of the probes of T0, which observed <b>an orb born by the interface</b> (<c>HasLogicalZ</c>), as the game births it, and a block born by the interface too (a block born by the load of a map is not: the bench does not claim it). The expected values are the key <c>tgt_orbit_touch</c> (<c>e20-h4f1/disc/keys/</c>, read by T0): the orb is born at S = 42 at the hero's pixel, the first C75 runs at S + 1 (the
/// positions of the key, in the DLL's frame of Z), the target at (128, 100) px is touched at the tick 49 (S + 7: the counter of the touch 25, nine numbers drawn for the sparks), the orb dies at the tick 50 by the in-line E0 (<c>DestroyEntity(self, -1)</c>) and its break effect 8 is created at the tick 51.
/// </summary>
[Collection(MusicPlayerSingletonCollection.Name)]
public sealed class WaterTome1BirthTests : IDisposable
{
    private const int BirthTick = 42;
    private const int Block = 25;
    private const int Orb = 19;

    private readonly List<IDisposable> _registrations = new();
    private readonly HitArena _arena;
    private readonly Sounds _heard = new();

    private sealed class Sounds : ISoundPlayer
    {
        internal readonly List<int> Played = new();

        public void PlaySfx(int sfxId) => Played.Add(sfxId);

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

    private sealed record Row(EntityStatus Status, int Slot, int PosX, int PosY, int PosZ);

    private readonly Dictionary<int, Row> _orb = new();
    private readonly Dictionary<int, Row> _target = new();
    private readonly Dictionary<int, int> _touch = new();
    private readonly Dictionary<int, int> _breakEffects = new();
    private readonly HashSet<int> _seen = new();
    private int _tick;
    private EntityScriptProxy? _born;

    public WaterTome1BirthTests()
    {
        GameState.Instance.ResetForTests();
        _arena = new HitArena("h4f1-birth", 100, 100, new List<int[]>(), 24, 0);
        try
        {
            SyntheticField.Install(_arena.Arc, null);
            var keep = new HashSet<EntityScriptProxy> { _arena.Hero };
            foreach (var other in _arena.Arc.Entities.Where(e => !keep.Contains(e)).ToList())
            {
                other.Status = EntityStatus.FlagToDestroy;
            }

            _arena.Arc.Proxy.RecycleDestroyedEntities();
            typeof(WorldProxy).GetField("<SoundPlayer>k__BackingField", BindingFlags.Instance | BindingFlags.NonPublic)!.SetValue(_arena.Arc.Proxy, _heard);
            _arena.Hero.FrameCollisionTickCounter = 0;
            _arena.Hero.DamagedTickCounter = 0;
            _arena.Hero.HitCounter = 0;
            _arena.Hero.TouchingEntity = null;
            EventProgramRunner.NativeSpriteTypeFilterForTests = new HashSet<int> { Orb };
            _arena.Arc.Runner.NativeHandlersEnabled = false;
            typeof(EventProgramRunner).GetField("<NativeSprites>k__BackingField", BindingFlags.Instance | BindingFlags.NonPublic)!.SetValue(_arena.Arc.Runner, new NativeSpriteRegistry());
            _registrations.Add(WaterTome1Ai.Register(_arena.Arc.Runner.NativeSprites));
        }
        catch
        {
            Dispose();
            throw;
        }
    }

    public void Dispose()
    {
        EventProgramRunner.NativeSpriteTypeFilterForTests = null;
        NativeEffects.CreatedForTests = null;
        foreach (var registration in _registrations)
        {
            registration.Dispose();
        }

        _arena.Dispose();
        GameState.Instance.ResetForTests();
    }

    /// <summary>Runs the ticks 1 to <paramref name="last"/>, one per frame: the orb is born at the head of the tick 42, at the hero's pixel and 8 px above him, with the words of the first record of the table; the block of the sprite 25 (class A, <c>Hp</c> 5000) is put at (128, 100) when <paramref name="withTarget"/>.</summary>
    private void Run(int last, bool withTarget)
    {
        EntityScriptProxy? block = null;
        if (withTarget)
        {
            block = ((IEntityWorldContext)_arena.Arc.Proxy).SpawnEntityBySpriteIndex(_arena.Hero, false, Block, 128 << 16, 100 << 16, 0, 0);
            Assert.NotNull(block);
            block!.PosZ = 0; // the keys' blocks rest at the binary's height 1: the DLL's 0.
            block.Flags |= EntityFlags.ClassA;
            block.Hp = 5000;
            _arena.Targets.Add(block);
        }

        var stage = ((IEntityWorldContext)_arena.Arc.Proxy).EffectStage;
        _arena.BeforeTick = tick =>
        {
            _tick = tick;
            if (tick == BirthTick)
            {
                _born = ((IEntityWorldContext)_arena.Arc.Proxy).SpawnEntityBySpriteIndex(_arena.Hero, false, Orb, _arena.Hero.PosX, _arena.Hero.PosY, _arena.Hero.PosZ + 0x80000, 0);
                Assert.NotNull(_born);
                var table = WaterTome1Ai.Table[0]; // the counter is 40 for the first record: the pilot writes these eight words.
                TomeWords.Write274(_born!, table.P0);
                _born!.DelayOrAngleOrEntityId = table.P1;
                _born.ItemState = table.P2;
                TomeWords.WriteAiWord(_born, 0, table.P3);
                TomeWords.WriteAiWord(_born, 1, 1);
                TomeWords.WriteAiWord(_born, 2, 0);
                TomeWords.WriteAiWord(_born, 3, (table.Base + table.P3 * table.Tick) % 256);
                TomeWords.WriteAiWord(_born, 4, table.Duration - table.Tick);
            }
        };
        _arena.AfterTick = tick =>
        {
            if (_born is not null)
            {
                _orb[tick] = new Row(_born.Status, _born.Slot, _born.PosX, _born.PosY, _born.PosZ);
            }

            if (block is not null)
            {
                _target[tick] = new Row(block.Status, block.Slot, block.PosX, block.PosY, block.PosZ);
                _touch[tick] = block.FrameCollisionTickCounter;
            }

            // The break effect 8 is read in the reservoir (it has no hook): a case that was not there before.
            var fresh = stage?.Reservoir.ActiveSlots.Where(s => s.TargetEffect == 8 && _seen.Add(s.Index)).Count() ?? 0;
            _breakEffects[tick] = fresh;
        };

        _arena.Begin();
        for (var tick = 1; tick <= last; tick++)
        {
            _arena.Frame(0, 1);
        }
    }

    [Fact]
    public void E1_AnOrbBornByTheTest_MovesByItsPushFromTheTickSPlus1_NotBefore_ThePositionsAreTheKeys()
    {
        Run(BirthTick + 7, withTarget: true);

        // Born at S: the orb is in the world at the end of the tick S, at the hero's pixel and one raw unit above the lift (the key's 524 290 is the binary's: the DLL's frame is one less), and nothing has moved it (the first C75 is at S + 1).
        Assert.True(_orb.ContainsKey(BirthTick));
        Assert.True(_orb[BirthTick].Slot >= 1);
        Assert.Equal((EntityStatus.Normal, 100 << 16, 100 << 16, 524289), (_orb[BirthTick].Status, _orb[BirthTick].PosX, _orb[BirthTick].PosY, _orb[BirthTick].PosZ));
        Assert.False(_orb.ContainsKey(BirthTick - 1));

        // S + 1: the push (42 240, 29 600) of the first orbit tick (radius 80, angle 31), consumed at the same tick (E20.i2b); then the following ticks of the key.
        Assert.Equal((6595840, 6583200, 524288), (_orb[BirthTick + 1].PosX, _orb[BirthTick + 1].PosY, _orb[BirthTick + 1].PosZ));
        Assert.Equal((6652000, 6602240), (_orb[BirthTick + 2].PosX, _orb[BirthTick + 2].PosY));
        Assert.Equal((6920800, 6542080), (_orb[BirthTick + 6].PosX, _orb[BirthTick + 6].PosY));
        Assert.Equal((6971920, 6490880), (_orb[BirthTick + 7].PosX, _orb[BirthTick + 7].PosY));

        // The hero is never pulled, the target is not pushed by the orb.
        Assert.Equal((100 << 16, 100 << 16), (_arena.Hero.PosX, _arena.Hero.PosY));
        Assert.Equal((128 << 16, 100 << 16), (_target[BirthTick + 7].PosX, _target[BirthTick + 7].PosY));
    }

    [Fact]
    public void E1_AnOrbBornByTheTest_DiesAtItsFirstTouchOfAClassAEntityByTheInLineE0_WithTheBreakEffect8_TheTouchAtSPlus7_TheDeathAtSPlus8_TheEffectAtSPlus9()
    {
        Run(BirthTick + 12, withTarget: true);

        var touch = BirthTick + 7; // 49 in the key.
        Assert.Equal(EntityStatus.Normal, _orb[touch - 1].Status);
        Assert.All(Enumerable.Range(BirthTick, 7), t => Assert.Equal(EntityStatus.Normal, _orb[t].Status));
        Assert.Equal((EntityStatus.Normal, 25), (_orb[touch].Status, _touch[touch])); // touched: the counter of the touch of the target is 25.
        Assert.Equal(0, _touch[touch - 1]);
        Assert.Equal(EntityStatus.FlagToDestroy, _orb[touch + 1].Status); // dead at 50, by the in-line E0, at its first touch.
        Assert.Equal((6971920, 6490880), (_orb[touch + 1].PosX, _orb[touch + 1].PosY)); // where it touched.

        // The break effect 8 of the sprite: created once, the tick after the death, never before.
        Assert.All(Enumerable.Range(1, touch + 1), t => Assert.Equal(0, _breakEffects[t]));
        Assert.Equal(1, _breakEffects[touch + 2]);
        Assert.Equal(1, _breakEffects.Values.Sum());

        // The slot is freed by the recycling that follows.
        Assert.True(_born!.Status == EntityStatus.Destroyed || _born.Slot < 0);
    }

    [Fact]
    public void E1_AnOrbBornByTheTest_WithoutATarget_KeepsOrbitingAroundTheHero_TheRadiusGrowsBy80_NothingIsCreatedAndNoSoundIsHeard()
    {
        Run(BirthTick + 14, withTarget: false);

        // The radius grows by 80 per tick up to 1 040 at S + 13: the orb stays on the 3:2 ellipse around the hero (the key's cast_pf).
        var radius = TomeWords.ReadAiWord(_born!, 2);
        Assert.Equal(EntityStatus.Normal, _orb[BirthTick + 14].Status);
        Assert.Equal(1056, radius); // 1 040 at S + 13, then 16 per tick.
        Assert.Equal(1, _orb.Values.Count(r => r.Status == EntityStatus.Normal && r.PosX == 100 << 16 && r.PosY == 100 << 16)); // only the birth tick is at the hero's pixel.
        Assert.Equal(0, _breakEffects.Values.Sum());
        Assert.Empty(_heard.Played);
    }
}
