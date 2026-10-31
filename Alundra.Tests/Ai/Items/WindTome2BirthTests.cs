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
/// E20.h4e2 T1, phase A1, test (e1) (docs/plan-e20-heros.md section 1.31.8): a tornado born by <c>SpawnEntityBySpriteIndex</c> called by the test, with no <c>Drive</c> (it is the phase A2's), on the REAL world of map 14 (<see cref="HitArena"/>: real prefabs, the real controller of the hero) with the flat field of the keys
/// and a registry of its own holding the key of C65 (the native switch of D-F4-7 is on for the type 24 alone: C65 runs natively, the programs of the sprite are the runner's own, E1 in line). The expected values are the keys' (<c>e20-h4e2/disc/keys/</c>, read by T0): the first C65 at the tick S + 1 (the target at (160, 100) px is pulled from
/// (157.8789, 101.4141) at the tick 35 for a tornado born at S = 34), the death of the tornado by the in-line E1 at S + 180 (the status 4 at the tick 214), with no effect and no sound.
/// </summary>
[Collection(MusicPlayerSingletonCollection.Name)]
public sealed class WindTome2BirthTests : IDisposable
{
    private const int BirthTick = 34;
    private const int Block = 25;
    private const int Tornado = 24;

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

    private readonly Dictionary<int, Row> _tornado = new();
    private readonly Dictionary<int, Row> _target = new();
    private readonly List<(int Tick, int Effect)> _effects = new();
    private int _tick;
    private EntityScriptProxy? _born;

    public WindTome2BirthTests()
    {
        GameState.Instance.ResetForTests();
        _arena = new HitArena("h4e2-birth", 100, 100, new List<int[]>(), 24, 0);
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
            EventProgramRunner.NativeSpriteTypeFilterForTests = new HashSet<int> { Tornado };
            _arena.Arc.Runner.NativeHandlersEnabled = false;
            typeof(EventProgramRunner).GetField("<NativeSprites>k__BackingField", BindingFlags.Instance | BindingFlags.NonPublic)!.SetValue(_arena.Arc.Runner, new NativeSpriteRegistry());
            _registrations.Add(WindTome2Ai.Register(_arena.Arc.Runner.NativeSprites));
            NativeEffects.CreatedForTests = slot => _effects.Add((_tick, slot.TargetEffect));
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

    /// <summary>Runs the ticks 1 to <paramref name="last"/>, one per frame: the tornado is born at the head of the tick 34, at the hero's pixel; the block of the sprite 25 (class A, <c>Hp</c> 5000) is put at (160, 100) from the start when <paramref name="withTarget"/>.</summary>
    private void Run(int last, bool withTarget)
    {
        EntityScriptProxy? block = null;
        if (withTarget)
        {
            block = ((IEntityWorldContext)_arena.Arc.Proxy).SpawnEntityBySpriteIndex(_arena.Hero, false, Block, 160 << 16, 100 << 16, 0, 0);
            Assert.NotNull(block);
            block!.PosZ = 0; // the keys' blocks rest at the binary's height 1: the DLL's 0.
            block.Flags |= EntityFlags.ClassA;
            block.Hp = 5000;
            _arena.Targets.Add(block);
        }

        _arena.BeforeTick = tick =>
        {
            _tick = tick;
            if (tick == BirthTick)
            {
                _born = ((IEntityWorldContext)_arena.Arc.Proxy).SpawnEntityBySpriteIndex(_arena.Hero, false, Tornado, _arena.Hero.PosX, _arena.Hero.PosY, _arena.Hero.PosZ, 0);
                Assert.NotNull(_born);
            }
        };
        _arena.AfterTick = tick =>
        {
            if (_born is not null)
            {
                _tornado[tick] = new Row(_born.Status, _born.Slot, _born.PosX, _born.PosY, _born.PosZ);
            }

            if (block is not null)
            {
                _target[tick] = new Row(block.Status, block.Slot, block.PosX, block.PosY, block.PosZ);
            }
        };

        _arena.Begin();
        for (var tick = 1; tick <= last; tick++)
        {
            _arena.Frame(0, 1);
        }
    }

    [Fact]
    public void E1_ATornadoBornByTheTest_ThePlacedTargetIsPulledFromTheTickSPlus1_NotBefore_ByTheExactPushOfTheKey()
    {
        Run(BirthTick + 3, withTarget: true);

        // Born at S: the tornado is in the world at the end of the tick S and the target has not moved (the first C65 is at S + 1, the load program of the tick S is empty).
        Assert.True(_tornado.ContainsKey(BirthTick));
        Assert.True(_tornado[BirthTick].Slot >= 1); // in the table (the block put first holds the slot 1).
        Assert.Equal((160 << 16, 100 << 16), (_target[BirthTick - 1].PosX, _target[BirthTick - 1].PosY));
        Assert.Equal((160 << 16, 100 << 16), (_target[BirthTick].PosX, _target[BirthTick].PosY));

        // S + 1: the push (-139 008, +92 672) of the east, consumed at the same tick (E20.i2b): (157.8789, 101.4141) exactly, then (155.7578, 102.8281) one tick later.
        Assert.Equal((10346752, 6646272), (_target[BirthTick + 1].PosX, _target[BirthTick + 1].PosY));
        Assert.Equal((10207744, 6738944), (_target[BirthTick + 2].PosX, _target[BirthTick + 2].PosY));
        Assert.Equal((10068736, 6831616), (_target[BirthTick + 3].PosX, _target[BirthTick + 3].PosY));

        // The hero is never pulled.
        Assert.Equal((100 << 16, 100 << 16), (_arena.Hero.PosX, _arena.Hero.PosY));
    }

    [Fact]
    public void E1_ATornadoBornByTheTest_DiesAtSPlus180ByTheInLineE1_NoEffectAndNoSound_AndTheSlotIsFreedTheTickAfter()
    {
        Run(BirthTick + 182, withTarget: false);

        var death = BirthTick + 180; // 214 in the keys.
        Assert.Equal(EntityStatus.Normal, _tornado[death - 1].Status);
        Assert.Equal(EntityStatus.FlagToDestroy, _tornado[death].Status);
        Assert.All(Enumerable.Range(BirthTick + 1, 178), t => Assert.Equal(EntityStatus.Normal, _tornado[t].Status));

        // The in-line E1 is DestroyEntity(self, -1) with the break effect 0: nothing is created and nothing is heard; the tornado never moved.
        Assert.Empty(_effects);
        Assert.Empty(_heard.Played);
        Assert.Equal((100 << 16, 100 << 16), (_tornado[BirthTick].PosX, _tornado[BirthTick].PosY));
        Assert.Equal((_tornado[BirthTick].PosX, _tornado[BirthTick].PosY), (_tornado[death - 1].PosX, _tornado[death - 1].PosY));

        // The slot is freed by the recycling of the tick after.
        Assert.True(_born!.Status == EntityStatus.Destroyed || _born.Slot < 0);
    }
}
