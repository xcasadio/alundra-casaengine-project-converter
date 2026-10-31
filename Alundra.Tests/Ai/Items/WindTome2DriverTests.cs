#nullable enable
using System;
using System.Collections.Generic;
using System.Linq;
using Xunit;
using CasaEngine.Framework.Scene.Entities;
using Alundra.Ai.Items;
using Alundra.Entities;
using Alundra.Events;
using Alundra.Hero;
using Alundra.Rendering.Effects;
using Alundra.Rng;
using Alundra.Session;
using Alundra.Tests.Audio;
using Alundra.Tests.Support;

namespace Alundra.Tests.Ai.Items;

/// <summary>
/// E20.h4e2 T1 bis, phase A2 (docs/plan-e20-heros.md section 1.31.8, tests (d1) to (d5)): the pilot <c>0x80036218</c> of the wind tome 2 (<see cref="WindTome2Ai.Drive"/>), on a hero and entities made by hand and a world host (<see cref="BombHandsBench"/>). The expected values are the 2 000 vectors of the real code of the binary (the guard,
/// the general cancellation and the cancellation of the wind tome 2 are the real code, the birth and the creation of the effects journalling stubs; 989 comparable, 1 011 skipped: their item in use is another tome's, whose guard calls a cancellation the game never reaches, critique C3), replayed word by word through the adapter of T0 (b): a pointer is a
/// slot, an identity read different from the identity stored is a dead reference (a proxy <c>Destroyed</c> or off the table), the Z of the DLL is the binary's minus 1, the guard reaches the cancellation by <see cref="PlayerManager.ItemCancelForTests"/> (the DLL's <see cref="WindTome2Ai.Cancel(EntityScriptProxy, IReadOnlyList{EntityScriptProxy}, int, Func{bool, int, int, int, int, int, EffectSlot?})"/>
/// at the count of the vector and the creator of the effects injected), and hand cases next to them.
/// </summary>
[Collection(MusicPlayerSingletonCollection.Name)]
public sealed class WindTome2DriverTests : IDisposable
{
    private const uint Tome = 0x32;
    private const uint Hold = PlayerManager.TomeHoldAnimationId;
    private const uint Cast = PlayerManager.TomeCastAnimationId;
    private const uint End = PlayerManager.TomeEndAnimationId;
    private const int Tornado = 24;
    private const ulong SentinelSeed = 0x5EED5EEDu;

    public WindTome2DriverTests() => Reset();

    public void Dispose() => Reset();

    private static void Reset()
    {
        PlayerManager.ItemStartForTests = null;
        PlayerManager.ItemDriverForTests = null;
        PlayerManager.ItemCancelForTests = null;
        PlayerManager.ItemStubCallsForTests = null;
        NativeEffects.CreatedForTests = null;
        GameState.Instance.ResetForTests();
    }

    /// <summary>The cancellation of h0a for the tests: the one of the wind tome 2 only when the item in use is <c>0x32</c>, neutral otherwise, as the dispatcher of the binary (<c>0x800350C0</c>).</summary>
    private static void SeamCancel(Action<EntityScriptProxy> cancel)
    {
        PlayerManager.ItemCancelForTests = (hero, item) =>
        {
            if (item == Tome)
            {
                cancel(hero);
            }
        };
    }

    /// <summary>A newborn of the bench is an entity of the table (the world gives it a slot and a status of the living; the bare proxy of the host has neither).</summary>
    private static void Alive(EntityScriptProxy born)
    {
        born.Slot = 5;
        born.Status = EntityStatus.Normal;
    }

    private static BombHandsBench Hero(int phase, uint animation, int slope = 0, uint item = Tome, bool stage = false)
    {
        var bench = BombHandsBench.Create(effectStage: stage);
        var hero = bench.Hero;
        hero.PosX = 100 << 16;
        hero.PosY = 100 << 16;
        hero.PosZ = 0;
        hero.TargetAnimationId = animation;
        hero.Slope_18c = slope;
        hero.ItemInUse = item;
        hero.ItemUsePhase = phase;
        hero.ItemUseCounter = 0;
        bench.Host.OnBirth = Alive;
        return bench;
    }

    // ------------------------------------------------------------------------------------------------------------------------------------------------------------------------
    // (d1) the pilot against the 989 comparable vectors of the oracle.
    // ------------------------------------------------------------------------------------------------------------------------------------------------------------------------

    private sealed class Tally
    {
        internal int Births, Refused, Cancels, EffectsCreated, EffectsRefused, Deactivated, Ended, Waiting, PhaseTwoZero, PhaseTwoOne, Other, ItemFreed, Neutral;
    }

    private static void ReplayPilot(WindTome2Vectors.Vector v, Tally tally)
    {
        var label = $"pilot vector {v.Id}";
        var phase = v.ReadInt(WindTome2Vectors.Phase);
        var bench = BombHandsBench.Create(effectStage: false);
        var hero = bench.Hero;
        hero.PosX = v.ReadInt(FireTome1Vectors.Word(0, 0x114), 100 << 16);
        hero.PosY = v.ReadInt(FireTome1Vectors.Word(0, 0x118), 100 << 16);
        hero.PosZ = v.ReadInt(FireTome1Vectors.Word(0, 0x11C), 1) - 1; // the DLL's Z is the binary's minus 1.
        var animationWord = FireTome1Vectors.Word(0, 0x88);
        hero.TargetAnimationId = (uint)v.ReadInt(animationWord);
        hero.Slope_18c = v.ReadInt(FireTome1Vectors.Word(0, 0x18C));
        var itemBefore = v.Read(WindTome2Vectors.ItemInUse) ? (uint)v.ReadInt(WindTome2Vectors.ItemInUse) : (uint)v.CaseItem;
        hero.ItemInUse = itemBefore;
        hero.ItemUsePhase = phase;
        hero.ItemUseCounter = 7;

        // The tornado the pilot kept (the phase 1): the pointer read is a slot, the identity read in it is the one stored or not; a changed identity is a dead reference, once off the table, once recycled.
        EntityScriptProxy? keptBefore = null;
        if (v.Read(WindTome2Vectors.Pointer))
        {
            var pointerSlot = FireTome1Vectors.SlotOf(v.ReadWord(WindTome2Vectors.Pointer));
            keptBefore = new EntityScriptProxy { Slot = pointerSlot, Status = EntityStatus.Normal, SpriteType = Tornado };
            if (v.ReadWord(FireTome1Vectors.Word(pointerSlot, 4)) != v.ReadWord(WindTome2Vectors.Identity))
            {
                if (v.Id % 2 == 0)
                {
                    keptBefore.Slot = -1;
                }
                else
                {
                    keptBefore.Status = EntityStatus.Destroyed;
                }
            }

            hero.ItemSpawnedEntity = keptBefore;
        }

        // The table the cancellation walks: every entity the code read, by its slot, the status read for the type 24 alone; every one is blocked by an entity (+0x20 non-zero).
        var count = v.ReadInt(FireTome1Vectors.CountWord);
        var blocker = new Entity { Name = "blocker" };
        var entities = new SortedDictionary<int, EntityScriptProxy>();
        foreach (var slot in v.Reads.Keys.Where(FireTome1Vectors.IsEntityWord).Select(FireTome1Vectors.SlotOf).Distinct().OrderBy(s => s).Where(s => v.Read(FireTome1Vectors.Word(s, 0x68))))
        {
            entities[slot] = new EntityScriptProxy
            {
                Slot = slot,
                SpriteType = v.ReadInt(FireTome1Vectors.Word(slot, 0x68)),
                Status = v.Read(FireTome1Vectors.Word(slot, 0x10)) ? (EntityStatus)v.ReadInt(FireTome1Vectors.Word(slot, 0x10)) : EntityStatus.Normal,
                PosX = v.ReadInt(FireTome1Vectors.Word(slot, 0x114)),
                PosY = v.ReadInt(FireTome1Vectors.Word(slot, 0x118)),
                PosZ = v.ReadInt(FireTome1Vectors.Word(slot, 0x11C), 1) - 1,
                BlockedByEntity = blocker,
            };
        }

        GameRandom.RandomSeed = v.Read(FireTome1Vectors.GeneratorWord) ? (ulong)(uint)v.ReadWord(FireTome1Vectors.GeneratorWord) : SentinelSeed;
        var calls = new List<(bool MapTable, int Effect, int Animation, int X, int Y, int Z)>();
        var slots = new List<EffectSlot>();
        EffectSlot? Create(bool mapTable, int effect, int animation, int x, int y, int z)
        {
            calls.Add((mapTable, effect, animation, x, y, z));
            var index = calls.Count - 1;
            if (index < v.StubEffectReturns.Count && v.StubEffectReturns[index] == 0)
            {
                return null;
            }

            var slot = new EffectSlot(slots.Count);
            slots.Add(slot);
            return slot;
        }

        SeamCancel(h => WindTome2Ai.Cancel(h, entities.Values.ToList(), count, Create));
        var refuse = v.Wrote(WindTome2Vectors.Pointer) && v.Writes[WindTome2Vectors.Pointer].Value == 0;
        bench.Host.RefuseCall = call => call == 0 && refuse;
        bench.Host.OnBirth = Alive;

        var answer = WindTome2Ai.Drive(hero);

        Assert.True(v.Return == answer, $"{label}: answer {answer}, vector {v.Return}");
        Assert.True((v.Wrote(WindTome2Vectors.Phase) ? v.WroteInt(WindTome2Vectors.Phase) : phase) == hero.ItemUsePhase, $"{label}: phase {hero.ItemUsePhase}");
        Assert.True((v.Wrote(animationWord) ? (uint)v.WroteInt(animationWord) : (uint)v.ReadInt(animationWord)) == hero.TargetAnimationId, $"{label}: animation {hero.TargetAnimationId:X}");
        Assert.True((v.Wrote(WindTome2Vectors.ItemInUse) ? (uint)v.WroteInt(WindTome2Vectors.ItemInUse) : itemBefore) == hero.ItemInUse, $"{label}: item {hero.ItemInUse:X}");
        Assert.Equal(7, hero.ItemUseCounter); // the wrapper increments it, not the pilot.

        // The births asked: SpawnWarpEntity(hero, global page, 24, x, y, z, 0), refused or not; the Z of the vector is the binary's.
        var spawns = v.Journal.Where(j => j.Name == "spawn_39F58").Select(j => j.Arguments).ToList();
        Assert.Equal(spawns.Count, bench.Host.SpawnCalls.Count);
        for (var k = 0; k < spawns.Count; k++)
        {
            var c = spawns[k];
            Assert.True((hero, false, (int)c[2], unchecked((int)c[3]), unchecked((int)c[4]), unchecked((int)c[5]) - 1, (int)c[6]) == bench.Host.SpawnCalls[k], $"{label}: birth {k} is {bench.Host.SpawnCalls[k]}");
        }

        // The pointer kept: written before the test of nullity (null for a refused birth), the entity the world gave otherwise; untouched when the code did not write it.
        var born = bench.Host.Born.Where(b => b.SpriteType == Tornado).ToList();
        if (v.Wrote(WindTome2Vectors.Pointer))
        {
            if (v.Writes[WindTome2Vectors.Pointer].Value == 0)
            {
                Assert.Null(hero.ItemSpawnedEntity);
                Assert.Empty(born);
                tally.Refused++;
            }
            else
            {
                Assert.Same(born.Single(), hero.ItemSpawnedEntity);
                tally.Births++;
            }
        }
        else
        {
            Assert.Same(keptBefore, hero.ItemSpawnedEntity);
        }

        // The cancellation: the statuses and the blockers of the table, the effects with their creation arguments, the forces of the last one, the generator.
        foreach (var (slot, entity) in entities)
        {
            var statusWord = FireTome1Vectors.Word(slot, 0x10);
            var wroteStatus = v.Wrote(statusWord);
            var expectedStatus = wroteStatus ? v.WroteInt(statusWord) : v.ReadInt(statusWord, (int)EntityStatus.Normal);
            Assert.True(expectedStatus == (int)entity.Status, $"{label}: entity {slot} status {entity.Status}, vector {expectedStatus}");
            Assert.True(v.Wrote(FireTome1Vectors.Word(slot, 0x20)) == (entity.BlockedByEntity is null), $"{label}: entity {slot} blocker {(entity.BlockedByEntity is null ? "cleared" : "kept")}");
            tally.Deactivated += wroteStatus ? 1 : 0;
        }

        var effectCalls = v.Journal.Where(j => j.Name == "effect_3BDD8").Select(j => j.Arguments).ToList();
        Assert.Equal(effectCalls.Count, calls.Count);
        for (var k = 0; k < effectCalls.Count; k++)
        {
            var a = effectCalls[k];
            Assert.True((a[0] != 0, (int)a[1], (int)a[2], unchecked((int)a[3]), unchecked((int)a[4]), unchecked((int)a[5])) == calls[k], $"{label}: effect call {k} is {calls[k]}");
        }

        tally.EffectsCreated += slots.Count;
        tally.EffectsRefused += calls.Count - slots.Count;
        Assert.True(v.Wrote(WindTome2Vectors.EffectForceX) == (slots.Count > 0), $"{label}: forces written iff an effect was created");
        if (slots.Count > 0)
        {
            var last = slots[^1];
            Assert.True(v.WroteInt(WindTome2Vectors.EffectForceX) == last.ForceX && v.WroteInt(WindTome2Vectors.EffectForceY) == last.ForceY && v.WroteInt(WindTome2Vectors.EffectForceZ) == last.ForceZ, $"{label}: the forces of the last effect are ({last.ForceX}, {last.ForceY}, {last.ForceZ})");
        }

        var expectedSeed = v.Wrote(FireTome1Vectors.GeneratorWord) ? (uint)v.WroteWord(FireTome1Vectors.GeneratorWord) : v.Read(FireTome1Vectors.GeneratorWord) ? (uint)v.ReadWord(FireTome1Vectors.GeneratorWord) : (uint)SentinelSeed;
        Assert.True(expectedSeed == unchecked((uint)GameRandom.RandomSeed), $"{label}: generator {unchecked((uint)GameRandom.RandomSeed):X}, vector {expectedSeed:X}");

        // Nothing was destroyed by the pilot.
        Assert.Empty(bench.Host.Destroyed);
        Assert.Empty(bench.Host.DestroyedAlone);

        // The fronts reached (for the counts below).
        tally.Cancels += v.Reads.ContainsKey(WindTome2Vectors.ItemInUse) ? 1 : 0;
        tally.ItemFreed += v.Wrote(WindTome2Vectors.ItemInUse) ? 1 : 0;
        tally.Neutral += v.Read(WindTome2Vectors.ItemInUse) && !v.Wrote(WindTome2Vectors.ItemInUse) ? 1 : 0;
        if (v.Wrote(animationWord))
        {
            tally.Ended++;
        }

        if (phase == 1 && v.Return == 0 && !v.Wrote(animationWord))
        {
            tally.Waiting++;
        }

        if (phase == 2)
        {
            tally.PhaseTwoZero += v.Return == 0 ? 1 : 0;
            tally.PhaseTwoOne += v.Return == 1 ? 1 : 0;
        }

        if (phase is not (0 or 1 or 2))
        {
            tally.Other++;
        }
    }

    [Fact]
    public void D1_ThePilotAndItsGuard_The989ComparableVectorsOfTheOracle_AreReplayed_AnswerPhaseAnimationItemPointerBirthsEffectsDrawsAndStatuses()
    {
        var vectors = WindTome2Vectors.Pilot();
        Assert.Equal(2000, vectors.Count);
        var comparable = vectors.Where(v => v.CaseItem is 0 or 50).ToList();
        Assert.Equal(989, comparable.Count);
        Assert.Equal(1011, vectors.Count - comparable.Count);

        var tally = new Tally();
        foreach (var v in comparable)
        {
            Reset();
            ReplayPilot(v, tally);
        }

        // Both sides of every front are in the sample (counted on the files): the births and the refused ones, the guard that cancels (the item freed) and the item none (neutral), the tornadoes cancelled and the effects created and refused, the end of the wait (the animation 0x34), the phase 2 answering 0 and 1, the other phases.
        Assert.True(tally.Births > 0 && tally.Refused > 0, $"births {tally.Births}, refused {tally.Refused}");
        Assert.True(tally.ItemFreed > 0 && tally.Neutral > 0, $"freed {tally.ItemFreed}, neutral {tally.Neutral}");
        Assert.True(tally.Deactivated > 0, "no tornado cancelled");
        Assert.True(tally.EffectsCreated > 0 && tally.EffectsRefused > 0, $"effects created {tally.EffectsCreated}, refused {tally.EffectsRefused}");
        Assert.True(tally.Ended > 0 && tally.Waiting > 0, $"ended {tally.Ended}, waiting {tally.Waiting}");
        Assert.True(tally.PhaseTwoZero > 0 && tally.PhaseTwoOne > 0, $"phase 2: {tally.PhaseTwoZero} zero, {tally.PhaseTwoOne} one");
        Assert.True(tally.Other > 0, "no phase outside 0 to 2");
        Assert.Contains(comparable, v => v.ReadInt(WindTome2Vectors.Phase) < 0);
    }

    // ------------------------------------------------------------------------------------------------------------------------------------------------------------------------
    // (d2) the refused birth; (d3) the guard; (d4) the wait; (d5) the phase 2 and the others.
    // ------------------------------------------------------------------------------------------------------------------------------------------------------------------------

    [Fact]
    public void D2_ARefusedBirth_KeepsTheNullPointer_AnswersOne_AndDoesNothingElse_NextToABirthThatSucceeds()
    {
        var refused = Hero(0, Hold);
        refused.Host.RefuseCall = call => call == 0;
        Assert.Equal(1, WindTome2Ai.Drive(refused.Hero));
        Assert.Null(refused.Hero.ItemSpawnedEntity);
        Assert.Equal(0, refused.Hero.ItemUsePhase); // the phase does not advance.
        Assert.Equal(Hold, refused.Hero.TargetAnimationId);
        Assert.Single(refused.Host.SpawnCalls);
        Assert.Empty(refused.Host.Born.Where(b => b.SpriteType == Tornado));
        Assert.Equal(Tome, refused.Hero.ItemInUse); // freed by the wrapper on the answer 1, not by the pilot.

        // The pointer is written BEFORE the test of nullity: a stale pointer is replaced by null.
        var stale = Hero(0, Hold);
        stale.Hero.ItemSpawnedEntity = new EntityScriptProxy { Slot = 9, Status = EntityStatus.Normal };
        stale.Host.RefuseCall = call => call == 0;
        Assert.Equal(1, WindTome2Ai.Drive(stale.Hero));
        Assert.Null(stale.Hero.ItemSpawnedEntity);

        var born = Hero(0, Hold);
        Assert.Equal(0, WindTome2Ai.Drive(born.Hero));
        var tornado = Assert.Single(born.Host.Born, b => b.SpriteType == Tornado);
        Assert.Same(tornado, born.Hero.ItemSpawnedEntity);
        Assert.Equal(1, born.Hero.ItemUsePhase);
        Assert.Equal(Hold, born.Hero.TargetAnimationId); // the birth changes neither the animation nor the pose.
        var call = Assert.Single(born.Host.SpawnCalls);
        Assert.Equal((born.Hero, false, Tornado, 100 << 16, 100 << 16, 0, 0), call); // at the hero's feet, the global page, the direction 0.
    }

    [Theory]
    [InlineData(0, 0x33u, 4)] // deep water in the hold animation.
    [InlineData(0, 0x32u, 4)] // deep water in the cast pose.
    [InlineData(0, 0x31u, 0)] // the animation of an injury.
    [InlineData(0, 0x34u, 0)] // the animation of the end.
    [InlineData(0, 0u, 0)]
    [InlineData(1, 0x33u, 4)] // deep water in the phase 1.
    [InlineData(1, 0x32u, 4)]
    [InlineData(1, 0x31u, 0)]
    [InlineData(1, 0x34u, 0)]
    [InlineData(1, 0u, 0)]
    public void D3_TheGuard_ADeepWaterSlopeOrAnAnimationOutside0x32And0x33_CancelsTheItemAndAnswersOne_InThePhases0And1(int phase, uint animation, int slope)
    {
        var world = Hero(phase, animation, slope);
        var cancelled = 0;
        SeamCancel(_ => cancelled++);

        var answer = WindTome2Ai.Drive(world.Hero);

        Assert.Equal(1, answer);
        Assert.Equal(1, cancelled); // the cancellation of the wind tome 2 ran once (the item in use is 0x32).
        Assert.Equal(0u, world.Hero.ItemInUse); // freed by the general cancellation.
        Assert.Empty(world.Host.SpawnCalls); // no birth: the guard comes first.
    }

    [Fact]
    public void D3_TheGuard_InThePhase1_WithTheTornadoAtTheStatusNormal_CancelsItsSixteenEffectsAnd48Draws_AndTheNonGuardedPhasesCancelNothing()
    {
        var bench = Hero(1, 0x31, stage: true);
        var made = new List<(int Effect, int X, int Y)>();
        NativeEffects.CreatedForTests = slot => made.Add((slot.TargetEffect, slot.X, slot.Y));
        var tornado = bench.AddOther(Tornado);
        tornado.Slot = 1;
        tornado.Status = EntityStatus.Normal;
        tornado.PosX = 100 << 16;
        tornado.PosY = 90 << 16;
        tornado.BlockedByEntity = bench.Hero.LogicContextEntity;
        bench.Hero.ItemSpawnedEntity = tornado;
        SeamCancel(h => WindTome2Ai.Cancel(h));
        const uint seed = 0x12345678;
        GameRandom.RandomSeed = seed;

        var answer = WindTome2Ai.Drive(bench.Hero);

        Assert.Equal(1, answer);
        Assert.Equal(16, made.Count);
        Assert.All(made, m => Assert.Equal(18, m.Effect));
        Assert.Equal((EntityStatus.Deactivated, true), (tornado.Status, tornado.BlockedByEntity is null));
        Assert.Equal(0u, bench.Hero.ItemInUse);
        var s = seed;
        var steps = 0;
        while (s != unchecked((uint)GameRandom.RandomSeed) && steps < 200)
        {
            s = unchecked(s * 0x7D2B89DDu + 0xE06A02E7u);
            steps++;
        }

        Assert.Equal(48, steps);

        // The animation 0x32 in the phase 0 passes the guard and answers 0 with no birth (the cast pose goes on): next to the animation 0x33 that makes the birth.
        var pose = Hero(0, Cast);
        Assert.Equal(0, WindTome2Ai.Drive(pose.Hero));
        Assert.Empty(pose.Host.SpawnCalls);
        Assert.Null(pose.Hero.ItemSpawnedEntity);
        Assert.Equal(Tome, pose.Hero.ItemInUse);
        var hold = Hero(0, Hold);
        Assert.Equal(0, WindTome2Ai.Drive(hold.Hero));
        Assert.Single(hold.Host.SpawnCalls);
    }

    [Fact]
    public void D4_ThePhase1_TheIdentityUnchanged_Answers0_TheDeadTornado_PutsTheEndAnimation0x34InPhase2_AndAnswers0_TheStatus4NotYetRecycledIsStillTheTornado()
    {
        var alive = Hero(1, Hold);
        var tornado = new EntityScriptProxy { Slot = 3, Status = EntityStatus.Normal, SpriteType = Tornado };
        alive.Hero.ItemSpawnedEntity = tornado;
        Assert.Equal(0, WindTome2Ai.Drive(alive.Hero));
        Assert.Equal((1, Hold), (alive.Hero.ItemUsePhase, alive.Hero.TargetAnimationId));

        // The status 4 of the tick of the death: not recycled yet, it is still the tornado.
        tornado.Status = EntityStatus.FlagToDestroy;
        Assert.Equal(0, WindTome2Ai.Drive(alive.Hero));
        Assert.Equal((1, Hold), (alive.Hero.ItemUsePhase, alive.Hero.TargetAnimationId));

        // No pointer at all (the binary never has one in the phase 1: a refused birth answers 1): a missing pointer is no tornado, as the other tomes' pilots decide.
        var none = Hero(1, Hold);
        Assert.Equal(0, WindTome2Ai.Drive(none.Hero));
        Assert.Equal((2, End), (none.Hero.ItemUsePhase, none.Hero.TargetAnimationId));

        // Recycled (D-H4E2-7): the status Destroyed with the case still named, OR the case left the table (a negative slot): both change the identity, and the test is never the slot alone.
        foreach (var dead in new[] { new EntityScriptProxy { Slot = 3, Status = EntityStatus.Destroyed }, new EntityScriptProxy { Slot = -1, Status = EntityStatus.Normal }, new EntityScriptProxy { Slot = -1, Status = EntityStatus.Destroyed } })
        {
            var world = Hero(1, Hold);
            world.Hero.ItemSpawnedEntity = dead;
            Assert.Equal(0, WindTome2Ai.Drive(world.Hero));
            Assert.Equal((2, End), (world.Hero.ItemUsePhase, world.Hero.TargetAnimationId));
            Assert.Equal(Tome, world.Hero.ItemInUse); // the answer is 0: the item goes on until the phase 2 ends.
        }
    }

    [Fact]
    public void D5_ThePhase2_HasNoGuard_Answers0WhileTheAnimationIs0x34_AndOneOtherwise_APhase3OrANegativeOneAnswers0AndWritesNothing()
    {
        var waiting = Hero(2, End);
        Assert.Equal(0, WindTome2Ai.Drive(waiting.Hero));
        Assert.Equal((2, End, Tome), (waiting.Hero.ItemUsePhase, waiting.Hero.TargetAnimationId, waiting.Hero.ItemInUse));

        var finished = Hero(2, 0);
        Assert.Equal(1, WindTome2Ai.Drive(finished.Hero));

        // No guard in the phase 2: a deep water slope does not cancel (next to the phase 1 that does).
        var water = Hero(2, End, slope: 4);
        var cancelled = 0;
        SeamCancel(_ => cancelled++);
        Assert.Equal(0, WindTome2Ai.Drive(water.Hero));
        Assert.Equal(0, cancelled);
        Assert.Equal(Tome, water.Hero.ItemInUse);
        var guarded = Hero(1, Hold, slope: 4);
        SeamCancel(_ => cancelled++);
        Assert.Equal(1, WindTome2Ai.Drive(guarded.Hero));
        Assert.Equal(1, cancelled);

        foreach (var phase in new[] { 3, 4, -1, int.MinValue, int.MaxValue })
        {
            var other = Hero(phase, 0x31, slope: 4);
            var before = (other.Hero.TargetAnimationId, other.Hero.ItemInUse, other.Hero.ItemSpawnedEntity);
            Assert.Equal(0, WindTome2Ai.Drive(other.Hero));
            Assert.Equal(phase, other.Hero.ItemUsePhase);
            Assert.Equal(before, (other.Hero.TargetAnimationId, other.Hero.ItemInUse, other.Hero.ItemSpawnedEntity));
            Assert.Empty(other.Host.SpawnCalls);
        }
    }
}
