#nullable enable
using System;
using System.Collections.Generic;
using System.Linq;
using Xunit;
using Alundra.Ai.Items;
using Alundra.Entities;
using Alundra.Hero;
using Alundra.Rendering.Effects;
using Alundra.Rng;
using Alundra.Session;
using Alundra.Tests.Audio;
using Alundra.Tests.Rendering.Effects;
using Alundra.Tests.Support;

namespace Alundra.Tests.Ai.Items;

/// <summary>
/// E20.h4f1 T1 bis, phase A2 (docs/plan-e20-heros.md section 1.31.9, tests (d1) to (d7)): the pilot <c>0x80035790</c> of the water tome 1 (<see cref="WaterTome1Ai.Drive(EntityScriptProxy)"/>), on a hero and entities made by hand and a world host (<see cref="BombHandsBench"/>). The expected values of (d1) are the 4 120 vectors of the real code of the binary (<c>e20-h4f1/disc/vec/vec_water1_driver_80035790.json</c>:
/// the guard, the general cancellation, the cancellation of the water, the heal <c>0x80032F84</c> and <c>DestroyEntityNoFx</c> are the real code, the birth, the creation of an effect and the sound journalling stubs), the 2 452 of the item <c>0x2D</c> (h4f1's; the 1 668 of <c>0x2E</c> are h4f2's) less the 140 flagged <c>binary_only</c>, replayed word by word through the adapter of T0 (b): a pointer is a
/// slot, the Z of the DLL is the binary's minus 1, the guard reaches the cancellation by <see cref="PlayerManager.ItemCancelForTests"/> (the DLL's <see cref="WaterTome1Ai.Cancel(EntityScriptProxy, IReadOnlyList{EntityScriptProxy}, int)"/> at the count of the vector, for the item in use <c>0x2D</c> or <c>0x2E</c> only: the dispatcher <c>0x800350C0</c>, its indices 14 and 15), each case
/// listed by the vector becomes a proxy at its slot with its status (<c>Destroyed</c> 0, <c>Normal</c> 2, <c>Deactivated</c> 3, <c>FlagToDestroy</c> 4), up to the count plus two, and the word <c>[0x80134360]</c> passes as the count. The masks of the effects: <c>effect_mask</c> has one bit per creation tried (1 created, 0 refused): a mask of the form "k created then refused" is posed on a real reservoir full but k cells
/// (all created, <c>0</c> and <c>0b0001</c> included), every other mask is <c>binary_only</c> (a real reservoir refuses no creation and then accepts another) and counted; the effects of the heal are read in the reservoir once the stage plays its file (<c>CreateHealSpark</c> has no hook, D-H4F1-12 (3)), the effect 26 of the cancellation at <see cref="NativeEffects.CreatedForTests"/>.
/// </summary>
[Collection(MusicPlayerSingletonCollection.Name)]
public sealed class WaterTome1DriverTests : IDisposable
{
    private static readonly EffectBank Bank = EffectGolden.BankOf(SaveGameDirectorTestSupport.FindProjectRoot(), 476);

    private static readonly IReadOnlyDictionary<int, int[][]> Cells = WaterTome1Vectors.DriverCells();

    private const uint Tome = 0x2D;
    private const uint Hold = PlayerManager.TomeHoldAnimationId;
    private const uint Cast = PlayerManager.TomeCastAnimationId;
    private const uint End = PlayerManager.TomeEndAnimationId;
    private const int Orb = 19;
    private const long HealWord = 0x80127118;
    private const ulong SentinelSeed = 0x5EED5EEDu;
    private const int Pixel = 1 << 16;

    public WaterTome1DriverTests() => Reset();

    public void Dispose() => Reset();

    private static void Reset()
    {
        PlayerManager.ItemStartForTests = null;
        PlayerManager.ItemDriverForTests = null;
        PlayerManager.ItemCancelForTests = null;
        NativeEffects.CreatedForTests = null;
        GameState.Instance.ResetForTests();
        GameRandom.Reset();
    }

    /// <summary>The cancellation of h0a for the tests: the one of the water only when the item in use is <c>0x2D</c> or <c>0x2E</c>, neutral otherwise, as the dispatcher of the binary (<c>0x800350C0</c>).</summary>
    private static void SeamCancel(Action<EntityScriptProxy> cancel)
    {
        PlayerManager.ItemCancelForTests = (hero, item) =>
        {
            if (item is 0x2D or 0x2E)
            {
                cancel(hero);
            }
        };
    }

    /// <summary>A newborn of the bench is an entity of the table (the world gives it a slot and a status of the living; the bare proxy of the host has neither).</summary>
    private static Action<EntityScriptProxy> Alive(int slot) => born =>
    {
        born.Slot = slot;
        born.Status = EntityStatus.Normal;
    };

    private static BombHandsBench Hero(int phase, uint animation, int slope = 0, uint item = Tome, int counter = 0, bool stage = true)
    {
        var bench = BombHandsBench.Create(effectStage: stage);
        if (stage)
        {
            bench.Host.EffectStage!.Load(Bank);
        }

        var hero = bench.Hero;
        hero.PosX = 100 << 16;
        hero.PosY = 100 << 16;
        hero.PosZ = 0;
        hero.TargetAnimationId = animation;
        hero.Slope_18c = slope;
        hero.ItemInUse = item;
        hero.ItemUsePhase = phase;
        hero.ItemUseCounter = counter;
        hero.ItemHealCounter = 0;
        hero.Hp = 4;
        hero.HpMax = 12;
        bench.Host.OnBirth = Alive(13);
        return bench;
    }

    private static EntityScriptProxy Make(BombHandsBench bench, int slot, int type, EntityStatus status, int duration = 0, int x = 100 * Pixel, int y = 90 * Pixel)
    {
        var entity = bench.AddOther(type);
        entity.Slot = slot;
        entity.Status = status;
        entity.PosX = x;
        entity.PosY = y;
        entity.PosZ = 5;
        TomeWords.WriteAiWord(entity, 4, duration);
        return entity;
    }

    private sealed record Made(int Effect, bool MapTable, int Animation, int X, int Y, int Z);

    private static List<Made> RecordEffects()
    {
        var made = new List<Made>();
        NativeEffects.CreatedForTests = slot => made.Add(new Made(slot.TargetEffect, slot.TargetMapTable, slot.TargetAnimation, slot.X, slot.Y, slot.Z));
        return made;
    }

    // ------------------------------------------------------------------------------------------------------------------------------------------------------------------------
    // (d1) the pilot against the comparable vectors of the oracle.
    // ------------------------------------------------------------------------------------------------------------------------------------------------------------------------

    private sealed class Tally
    {
        internal int Compared, SkippedMask, Births, Refused, Guard, ItemFreed, Neutral, Cancelled, Healed, Ended, Waiting, TableLoop, PhaseTwoZero, PhaseTwoOne, Other;
        internal int Created26, Created14, ReservoirFull, SweepFirstDead;
    }

    /// <summary>The effects of the vector the mask lets through: the number of the cells the reservoir leaves free (the tries when all are created), null when the mask is not of the form a real reservoir reproduces; the tries (the creations the code attempted).</summary>
    private static (int Tries, int? Free) FreeCells(WaterTome1Vectors.Vector v)
    {
        var tries = v.Journal.Count(j => j.Name == "effect_3BDD8");
        if (tries == 0 || v.EffectMask is not { } mask)
        {
            return (tries, tries);
        }

        var low = mask & ((1L << tries) - 1);
        var created = 0;
        while (created < tries && ((low >> created) & 1) == 1)
        {
            created++;
        }

        return (tries, low == (1L << created) - 1 ? created : null);
    }

    private static void PoseReservoir(EffectReservoir reservoir, int free)
    {
        foreach (var slot in reservoir.ActiveSlots.ToList())
        {
            reservoir.Free(slot);
        }

        while (reservoir.ActiveCount < EffectReservoir.SlotCount - free)
        {
            Assert.NotNull(reservoir.Create(false, 14, 0, 0, 0, 0));
        }
    }

    private static void ReplayPilot(WaterTome1Vectors.Vector v, Tally tally)
    {
        var label = $"pilot vector {v.Id}";
        var (tries, freeOrNull) = FreeCells(v);
        if (freeOrNull is not { } free)
        {
            tally.SkippedMask++;
            return;
        }

        tally.Compared++;
        var phase = v.ReadInt(FireTome1Vectors.Phase);
        var bench = Hero(phase, 0, stage: true);
        var hero = bench.Hero;
        var heroWord = (int offset) => FireTome1Vectors.Word(0, offset);
        hero.PosX = v.ReadInt(heroWord(0x114), 100 << 16);
        hero.PosY = v.ReadInt(heroWord(0x118), 100 << 16);
        hero.PosZ = v.ReadInt(heroWord(0x11C), 1) - 1; // the DLL's Z is the binary's minus 1.
        hero.TargetAnimationId = (uint)v.ReadInt(heroWord(0x88));
        hero.Slope_18c = v.ReadInt(heroWord(0x18C));
        var hpBefore = v.ReadInt(heroWord(0x14), 5);
        hero.Hp = hpBefore;
        hero.HpMax = v.ReadInt(heroWord(0x18), 12);
        var itemBefore = v.Read(FireTome1Vectors.ItemInUse) ? (uint)v.ReadInt(FireTome1Vectors.ItemInUse) : Tome;
        hero.ItemInUse = itemBefore;
        var counterBefore = v.ReadInt(FireTome1Vectors.Counter, 7);
        hero.ItemUseCounter = counterBefore;
        var healBefore = v.ReadInt(HealWord, 0);
        hero.ItemHealCounter = healBefore;
        var animationBefore = hero.TargetAnimationId;

        // The table: every case the oracle poked (the slots 1 to the count plus two) becomes a proxy at its slot with its type, status and duration (+0x290) and the place the code read; a word the code read is the vector's, a word it did not read (the status in the sweep of the phase 2) is the poke's.
        var count = v.ReadInt(FireTome1Vectors.CountWord);
        var entities = new SortedDictionary<int, EntityScriptProxy>();
        foreach (var cell in Cells[v.Id])
        {
            var slot = cell[0];
            var entity = bench.AddOther(v.Read(FireTome1Vectors.Word(slot, 0x68)) ? v.ReadInt(FireTome1Vectors.Word(slot, 0x68)) : cell[2]);
            entity.Slot = slot;
            entity.Status = (EntityStatus)(v.Read(FireTome1Vectors.Word(slot, 0x10)) ? v.ReadInt(FireTome1Vectors.Word(slot, 0x10)) : cell[1]);
            entity.PosX = v.ReadInt(FireTome1Vectors.Word(slot, 0x114));
            entity.PosY = v.ReadInt(FireTome1Vectors.Word(slot, 0x118));
            entity.PosZ = v.ReadInt(FireTome1Vectors.Word(slot, 0x11C), 1) - 1;
            TomeWords.WriteAiWord(entity, 4, v.Read(FireTome1Vectors.Word(slot, 0x290)) ? v.ReadInt(FireTome1Vectors.Word(slot, 0x290)) : cell[3]);
            entities[slot] = entity;
        }

        GameRandom.RandomSeed = v.Read(FireTome1Vectors.GeneratorWord) ? (ulong)(uint)v.ReadWord(FireTome1Vectors.GeneratorWord) : SentinelSeed;
        var made = RecordEffects();
        var list = entities.Values.ToList();
        SeamCancel(h => WaterTome1Ai.Cancel(h, list, count));
        var refused = v.Journal.Any(j => j.Name == "spawn_39F58") && (v.SpawnReturns is null || !v.SpawnReturns.TryGetValue(Orb, out var pointer) || pointer == 0);
        bench.Host.RefuseCall = call => call == 0 && refused;
        var bornSlot = v.SpawnReturns is not null && v.SpawnReturns.TryGetValue(Orb, out var spawned) && spawned != 0 ? FireTome1Vectors.SlotOf(spawned) : 13;
        bench.Host.OnBirth = Alive(bornSlot);
        var reservoir = bench.Host.EffectStage!.Reservoir;
        if (tries > 0)
        {
            PoseReservoir(reservoir, free);
        }

        var before = reservoir.ActiveSlots.Select(s => s.Index).ToHashSet();

        var answer = WaterTome1Ai.Drive(hero, list, count);
        bench.Host.EffectStage.RunFrame(0, Array.Empty<bool>());

        Assert.True(v.Return == answer, $"{label}: answer {answer}, vector {v.Return}");
        Assert.True((v.Wrote(FireTome1Vectors.Phase) ? v.WroteInt(FireTome1Vectors.Phase) : phase) == hero.ItemUsePhase, $"{label}: phase {hero.ItemUsePhase}");
        Assert.True((v.Wrote(heroWord(0x88)) ? (uint)v.WroteInt(heroWord(0x88)) : animationBefore) == hero.TargetAnimationId, $"{label}: animation {hero.TargetAnimationId:X}");
        Assert.True((v.Wrote(FireTome1Vectors.ItemInUse) ? (uint)v.WroteInt(FireTome1Vectors.ItemInUse) : itemBefore) == hero.ItemInUse, $"{label}: item {hero.ItemInUse:X}");
        Assert.True((v.Wrote(HealWord) ? v.WroteInt(HealWord) : healBefore) == hero.ItemHealCounter, $"{label}: heal counter {hero.ItemHealCounter}");
        Assert.True((v.Wrote(heroWord(0x14)) ? v.WroteInt(heroWord(0x14)) : hpBefore) == hero.Hp, $"{label}: life {hero.Hp}");
        Assert.True(counterBefore == hero.ItemUseCounter, $"{label}: counter {hero.ItemUseCounter}"); // the wrapper increments it, not the pilot.

        // The births asked: SpawnWarpEntity(hero, global page, 19, x, y, z, 0), refused or not; the Z of the vector is the binary's.
        var spawns = v.Journal.Where(j => j.Name == "spawn_39F58").Select(j => j.Arguments).ToList();
        Assert.Equal(spawns.Count, bench.Host.SpawnCalls.Count);
        for (var k = 0; k < spawns.Count; k++)
        {
            var c = spawns[k];
            Assert.True((hero, false, (int)c[2], unchecked((int)c[3]), unchecked((int)c[4]), unchecked((int)c[5]) - 1, (int)c[6]) == bench.Host.SpawnCalls[k], $"{label}: birth {k} is {bench.Host.SpawnCalls[k]}");
        }

        // The eight words of the newborn (the stub's slot) and nothing else written; a refused birth writes nothing.
        var born = bench.Host.Born.Where(b => b.SpriteType == Orb && !entities.Values.Contains(b)).ToList();
        if (spawns.Count > 0 && !refused)
        {
            var orb = Assert.Single(born);
            var words = new (int Offset, int Value)[]
            {
                (0x274, TomeWords.Read274(orb)), (0x278, orb.DelayOrAngleOrEntityId), (0x27C, orb.ItemState),
                (0x280, TomeWords.ReadAiWord(orb, 0)), (0x284, TomeWords.ReadAiWord(orb, 1)), (0x288, TomeWords.ReadAiWord(orb, 2)), (0x28C, TomeWords.ReadAiWord(orb, 3)), (0x290, TomeWords.ReadAiWord(orb, 4)),
            };
            foreach (var (offset, value) in words)
            {
                Assert.True(v.Wrote(FireTome1Vectors.Word(bornSlot, offset)) && v.WroteInt(FireTome1Vectors.Word(bornSlot, offset)) == value, $"{label}: newborn word +0x{offset:X} is {value}");
            }

            tally.Births++;
        }
        else
        {
            Assert.Empty(born);
            tally.Refused += spawns.Count;
        }

        // The cancellation: the effect 26 at the raw place of each orb, then its destruction without a break effect (the writes of DestroyEntityNoFx go together).
        var cancelEffects = v.Journal.Where(j => j.Name == "effect_3BDD8" && j.Arguments[1] == 26).Select(j => j.Arguments).Take(free).ToList();
        Assert.Equal(cancelEffects.Count, made.Count);
        for (var k = 0; k < cancelEffects.Count; k++)
        {
            var a = cancelEffects[k];
            Assert.True(new Made((int)a[1], a[0] != 0, (int)a[2], unchecked((int)a[3]), unchecked((int)a[4]), unchecked((int)a[5])) == made[k], $"{label}: effect {k} is {made[k]}");
        }

        foreach (var (slot, entity) in entities)
        {
            var status = FireTome1Vectors.Word(slot, 0x10);
            var destroyed = v.Wrote(status) && v.WroteInt(status) == 4;
            Assert.True(destroyed == v.Wrote(FireTome1Vectors.Word(slot, 0x228)), $"{label}: entity {slot} the two writes of the destruction go together");
            Assert.True(destroyed == bench.Host.DestroyedAlone.Contains(entity), $"{label}: entity {slot} destroyed {destroyed}");
            tally.Cancelled += destroyed ? 1 : 0;
        }

        Assert.Empty(bench.Host.Destroyed); // never the destruction with a break effect.

        // The heal: the four sparks the mask lets through, in the order of the journal, and the forces of the last; the sound 0x31 once, at the counter 30.
        var sparks = v.Journal.Where(j => j.Name == "effect_3BDD8" && j.Arguments[1] == 14).Select(j => j.Arguments).Take(free).ToList();
        var fresh = reservoir.ActiveSlots.Where(s => !before.Contains(s.Index) && s.TargetEffect == 14).OrderBy(s => s.Index).ToList();
        Assert.Equal(sparks.Count, fresh.Count);
        for (var k = 0; k < sparks.Count; k++)
        {
            var a = sparks[k];
            Assert.True(new[] { (int)a[1], (int)a[2], unchecked((int)a[3]), unchecked((int)a[4]), unchecked((int)a[5]) }.SequenceEqual(new[] { fresh[k].TargetEffect, fresh[k].TargetAnimation, fresh[k].X, fresh[k].Y, fresh[k].Z }), $"{label}: spark {k}");
        }

        if (sparks.Count > 0)
        {
            var last = fresh[^1];
            Assert.True((v.WroteInt(WaterTome1Vectors.EffectForceX), v.WroteInt(WaterTome1Vectors.EffectForceY), v.WroteInt(WaterTome1Vectors.EffectForceZ)) == (last.ForceX, last.ForceY, last.ForceZ), $"{label}: the forces of the last spark");
        }

        var sounds = v.Journal.Where(j => j.Name == "sound").Select(j => (int)j.Arguments[0]).ToList();
        Assert.True(sounds.SequenceEqual(bench.Sounds), $"{label}: sounds [{string.Join(",", bench.Sounds)}] (vector [{string.Join(",", sounds)}])");
        var expectedSeed = v.Wrote(FireTome1Vectors.GeneratorWord) ? (uint)v.WroteWord(FireTome1Vectors.GeneratorWord) : v.Read(FireTome1Vectors.GeneratorWord) ? (uint)v.ReadWord(FireTome1Vectors.GeneratorWord) : (uint)SentinelSeed;
        Assert.True(expectedSeed == unchecked((uint)GameRandom.RandomSeed), $"{label}: generator {unchecked((uint)GameRandom.RandomSeed):X}, vector {expectedSeed:X}");

        // The fronts reached (counted below).
        tally.Created26 += cancelEffects.Count;
        tally.Created14 += sparks.Count;
        tally.ReservoirFull += tries > 0 && free < tries ? 1 : 0;
        tally.Guard += v.Read(FireTome1Vectors.ItemInUse) ? 1 : 0;
        tally.ItemFreed += v.Wrote(FireTome1Vectors.ItemInUse) ? 1 : 0;
        tally.Neutral += v.Read(FireTome1Vectors.ItemInUse) && !v.Wrote(FireTome1Vectors.ItemInUse) ? 1 : 0;
        tally.Healed += sounds.Count;
        tally.Ended += v.Wrote(heroWord(0x88)) ? 1 : 0;
        if (phase == 0 && v.Wrote(FireTome1Vectors.Phase))
        {
            tally.TableLoop++;
        }

        if (phase == 1 && v.Return == 0 && v.Wrote(HealWord) && !v.Wrote(heroWord(0x88)))
        {
            tally.Waiting++;
        }

        if (phase == 2)
        {
            tally.PhaseTwoZero += v.Return == 0 ? 1 : 0;
            tally.PhaseTwoOne += v.Return == 1 ? 1 : 0;

            // The sweep finds, as its first orb, one at the status 0 or 4 (not tested by the binary): the item is still held (answer 0), the orb being dead or about to be recycled.
            var first = entities.Values.FirstOrDefault(e => e.Slot >= 1 && e.Slot <= count && e.SpriteType == Orb && TomeWords.ReadAiWord(e, 4) > 0);
            if (v.Return == 0 && first is { Status: EntityStatus.Destroyed or EntityStatus.FlagToDestroy } && animationBefore != End)
            {
                tally.SweepFirstDead++;
            }
        }

        if (phase is not (0 or 1 or 2))
        {
            tally.Other++;
        }
    }

    [Fact]
    public void D1_ThePilot_TheComparableVectorsOfTheOracleOfTheItem0x2D_AreReplayed_AnswerPhaseAnimationItemCounterLifeBirthsWordsEffectsSoundsAndGenerator()
    {
        var all = WaterTome1Vectors.Driver();
        Assert.Equal(4120, all.Count);
        var ours = all.Where(v => v.Argument == Tome).ToList();
        Assert.Equal(2452, ours.Count); // the item 0x2D; the 1 668 of 0x2E are h4f2's.
        var comparable = ours.Where(v => !v.BinaryOnly).ToList();
        Assert.Equal(2312, comparable.Count);

        var tally = new Tally();
        foreach (var v in comparable)
        {
            Reset();
            ReplayPilot(v, tally);
        }

        // The masks: 43 vectors of the other masks are skipped (a real reservoir does not reproduce them), the 2 269 others are compared.
        Assert.Equal(43, tally.SkippedMask);
        Assert.Equal(2269, tally.Compared);

        // Both sides of every front are in the sample (counted on the files): the births and the refused ones, the guard that cancels (the item freed) and the item none (neutral), the orbs cancelled, the effects 26 and the sparks created and refused by a full reservoir, the heal,
        // the end of the heal (the animation 0x34), the loop of the table of the phase 0, the phase 2 answering 0 and 1, the other phases (3, 2 147 483 647 and the negative).
        Assert.True(tally.Births > 0 && tally.Refused > 0, $"births {tally.Births}, refused {tally.Refused}");
        Assert.True(tally.ItemFreed > 0 && tally.Neutral > 0, $"freed {tally.ItemFreed}, neutral {tally.Neutral}");
        Assert.True(tally.Cancelled > 0 && tally.Created26 > 0, $"cancelled {tally.Cancelled}, effects 26 {tally.Created26}");
        Assert.True(tally.Created14 > 0 && tally.Healed > 0, $"sparks {tally.Created14}, heals {tally.Healed}");
        Assert.True(tally.ReservoirFull > 0, "no full reservoir");
        Assert.True(tally.Ended > 0 && tally.Waiting > 0, $"ended {tally.Ended}, waiting {tally.Waiting}");
        Assert.True(tally.TableLoop > 0, "no sentinel");
        Assert.True(tally.PhaseTwoZero > 0 && tally.PhaseTwoOne > 0, $"phase 2: {tally.PhaseTwoZero} zero, {tally.PhaseTwoOne} one");
        Assert.Equal(35, tally.SweepFirstDead); // T0 (a): the vectors of the item 0x2D whose first orb found by the sweep is at the status 0 or 4.
        Assert.True(tally.Other > 0, "no phase outside 0 to 2");
        Assert.Contains(comparable, v => v.ReadInt(FireTome1Vectors.Phase) < 0);
        Assert.Contains(comparable, v => v.ReadInt(FireTome1Vectors.Phase) > 2);
    }

    // ------------------------------------------------------------------------------------------------------------------------------------------------------------------------
    // (d2) the refused birth; (d3) the guard; (d4) the phase 0; (d5) the phase 1; (d6) the phase 2; (d7) the words of the birth.
    // ------------------------------------------------------------------------------------------------------------------------------------------------------------------------

    [Fact]
    public void D2_ARefusedBirth_WritesNothing_TheLoopGoesOn_NextToABirthThatSucceeds()
    {
        var refused = Hero(0, Hold, counter: 40);
        refused.Host.RefuseCall = call => call == 0;
        Assert.Equal(0, WaterTome1Ai.Drive(refused.Hero));
        Assert.Single(refused.Host.SpawnCalls);
        Assert.DoesNotContain(refused.Host.Born, b => b.SpriteType == Orb);
        Assert.Equal(0, refused.Hero.ItemUsePhase); // the phase does not advance at the counter 40.
        Assert.Equal(Tome, refused.Hero.ItemInUse); // the pilot frees nothing: the wrapper does on an answer 1.

        // The loop goes on after the refusal: at the counter 80 the third record is refused too and the sentinel is reached all the same.
        var third = Hero(0, Hold, counter: 80);
        third.Host.RefuseCall = call => call == 0;
        third.Hero.ItemHealCounter = 99;
        Assert.Equal(0, WaterTome1Ai.Drive(third.Hero));
        Assert.Single(third.Host.SpawnCalls);
        Assert.Equal((1, 0), (third.Hero.ItemUsePhase, third.Hero.ItemHealCounter));

        var born = Hero(0, Hold, counter: 40);
        Assert.Equal(0, WaterTome1Ai.Drive(born.Hero));
        var orb = Assert.Single(born.Host.Born, b => b.SpriteType == Orb);
        Assert.Equal(13, orb.Slot);
        var call = Assert.Single(born.Host.SpawnCalls);
        Assert.Equal((born.Hero, false, Orb, 100 << 16, 100 << 16, 0x80000, 0), call); // at the hero's X and Y, 8 px above his Z, the global page, the direction 0.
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
        var world = Hero(phase, animation, slope, counter: 40);
        var cancelled = 0;
        SeamCancel(_ => cancelled++);

        var answer = WaterTome1Ai.Drive(world.Hero);

        Assert.Equal(1, answer);
        Assert.Equal(1, cancelled); // the cancellation of the water ran once (the item in use is 0x2D).
        Assert.Equal(0u, world.Hero.ItemInUse); // freed by the general cancellation.
        Assert.Empty(world.Host.SpawnCalls); // no birth: the guard comes first.
        Assert.Equal(0, world.Hero.ItemHealCounter); // no step of the heal.
    }

    [Fact]
    public void D3_TheGuard_WithAnOrbAtTheStatusNormal_GivesItsEffect26AtOnce_ThenDestroysIt_NoBreakEffect_TheOtherCasesAreLeftAlone_AccoledToTheGuardThatPasses()
    {
        var bench = Hero(1, 0x31);
        var made = RecordEffects();
        var orb = Make(bench, 1, Orb, EntityStatus.Normal, duration: 200, x: 40 * Pixel, y: 50 * Pixel);
        var dead = Make(bench, 2, Orb, EntityStatus.FlagToDestroy, duration: 200);
        var other = Make(bench, 3, 20, EntityStatus.Normal);
        SeamCancel(h => WaterTome1Ai.Cancel(h));

        var answer = WaterTome1Ai.Drive(bench.Hero);

        Assert.Equal(1, answer);
        Assert.Equal(new[] { new Made(26, false, 0, 40 * Pixel, 50 * Pixel, 6) }, made); // the raw place, the Z in the binary's frame (5 + 1).
        Assert.Equal(new[] { orb }, bench.Host.DestroyedAlone);
        Assert.Empty(bench.Host.Destroyed);
        Assert.DoesNotContain(dead, bench.Host.DestroyedAlone);
        Assert.DoesNotContain(other, bench.Host.DestroyedAlone);
        Assert.Equal(0u, bench.Hero.ItemInUse);

        // The animation 0x32 in the phase 0 passes the guard: no cancellation, no birth before the table says (the counter 0), the answer 0.
        var pose = Hero(0, Cast);
        var cancelled = 0;
        SeamCancel(_ => cancelled++);
        Assert.Equal(0, WaterTome1Ai.Drive(pose.Hero));
        Assert.Equal(0, cancelled);
        Assert.Empty(pose.Host.SpawnCalls);
        Assert.Equal(Tome, pose.Hero.ItemInUse);
    }

    [Fact]
    public void D3_NoGuardInThePhase2_ADeepWaterSlopeDoesNotCancel_NextToThePhase1ThatDoes()
    {
        var water = Hero(2, End, slope: 4);
        var cancelled = 0;
        SeamCancel(_ => cancelled++);
        Assert.Equal(0, WaterTome1Ai.Drive(water.Hero));
        Assert.Equal(0, cancelled);
        Assert.Equal(Tome, water.Hero.ItemInUse);
        var guarded = Hero(1, Hold, slope: 4);
        SeamCancel(_ => cancelled++);
        Assert.Equal(1, WaterTome1Ai.Drive(guarded.Hero));
        Assert.Equal(1, cancelled);
    }

    [Theory]
    [InlineData(-40, -1)]
    [InlineData(-1, -1)]
    [InlineData(0, -1)]
    [InlineData(39, -1)]
    [InlineData(40, 0)]
    [InlineData(41, -1)]
    [InlineData(59, -1)]
    [InlineData(60, 1)]
    [InlineData(61, -1)]
    [InlineData(79, -1)]
    [InlineData(80, 2)]
    [InlineData(81, -1)]
    [InlineData(100, -1)]
    [InlineData(65534, -1)]
    public void D4_ThePhase0_ABirthAtTheEqualityOfTheCounterAndTheTickOfARecordOnly_TheSentinelAfterTheTickOf80_GivesThePhase1AndTheHealCounterZero_WithoutAChain(int counter, int record)
    {
        var bench = Hero(0, Hold, counter: counter);
        bench.Hero.ItemHealCounter = 99;

        var answer = WaterTome1Ai.Drive(bench.Hero);

        Assert.Equal(0, answer);
        var orbs = bench.Host.Born.Where(b => b.SpriteType == Orb).ToList();
        Assert.Equal(record >= 0 ? 1 : 0, orbs.Count);
        Assert.Equal(record >= 0 ? 1 : 0, bench.Host.SpawnCalls.Count);
        if (record >= 0)
        {
            var entry = WaterTome1Ai.Table[record];
            Assert.Equal(counter, entry.Tick);
            Assert.Equal((entry.P0, entry.P1, entry.P2), (TomeWords.Read274(orbs[0]), orbs[0].DelayOrAngleOrEntityId, orbs[0].ItemState));
        }

        // The sentinel is reached when the counter is 80 or more (the third record included): the heal counter at zero, the phase 1, the answer 0; the phase 1 does NOT run in the same call (the heal counter is 0, not 1).
        var sentinel = counter >= 80;
        Assert.Equal(sentinel ? 1 : 0, bench.Hero.ItemUsePhase);
        Assert.Equal(sentinel ? 0 : 99, bench.Hero.ItemHealCounter);
        Assert.Equal(Tome, bench.Hero.ItemInUse);
        Assert.Equal(Hold, bench.Hero.TargetAnimationId);
        Assert.Empty(bench.Sounds);
    }

    [Theory]
    [InlineData(0, 1, false, false)]
    [InlineData(28, 29, false, false)]
    [InlineData(29, 30, true, false)] // the heal and the sound 0x31 at the 30th call.
    [InlineData(30, 31, false, false)] // not again.
    [InlineData(58, 59, false, false)]
    [InlineData(59, 60, false, true)] // the end pose 0x34 and the phase 2 at the 60th.
    [InlineData(60, 61, false, true)] // and from then on, as long as the pilot runs in the phase 1.
    public void D5_ThePhase1_TheHealCounterGoesUp_AtTheThirtiethCallTheHealAndTheSound0x31OnceAtTheSixtiethTheEndPoseAndThePhase2(int before, int after, bool heals, bool ends)
    {
        var bench = Hero(1, Hold);
        bench.Hero.ItemHealCounter = before;
        const ulong seed = 0x13579BDF;
        GameRandom.RandomSeed = seed;

        var answer = WaterTome1Ai.Drive(bench.Hero);
        bench.Host.EffectStage!.RunFrame(0, Array.Empty<bool>());

        Assert.Equal(0, answer);
        Assert.Equal(after, bench.Hero.ItemHealCounter);
        Assert.Equal(heals ? 10 : 4, bench.Hero.Hp); // 4 + max(5, 12 / 2).
        Assert.Equal(heals ? new[] { 0x31 } : Array.Empty<int>(), bench.Sounds);
        Assert.Equal(heals ? 4 : 0, bench.Host.EffectStage.Reservoir.ActiveSlots.Count(s => s.TargetEffect == 14));
        Assert.Equal(ends ? (2, End) : (1, Hold), (bench.Hero.ItemUsePhase, bench.Hero.TargetAnimationId));
        Assert.Equal(Tome, bench.Hero.ItemInUse);
        Assert.Equal(heals, unchecked((uint)GameRandom.RandomSeed) != unchecked((uint)seed)); // the sparks draw (eight numbers), nothing else does.
        Assert.Empty(bench.Host.SpawnCalls);
    }

    [Fact]
    public void D5_TheHeal_HappensOnceAcrossTheWholePhase1_AndTheSignedCounterWrapsWithoutAHeal()
    {
        var bench = Hero(1, Hold);
        for (var i = 0; i < 60; i++)
        {
            Assert.Equal(0, WaterTome1Ai.Drive(bench.Hero));
        }

        Assert.Equal(new[] { 0x31 }, bench.Sounds);
        Assert.Equal((2, End, 60), (bench.Hero.ItemUsePhase, bench.Hero.TargetAnimationId, bench.Hero.ItemHealCounter));

        // A counter at 0x7FFFFFFF goes to the negative: neither the 30th nor the 60th call.
        var wrap = Hero(1, Hold);
        wrap.Hero.ItemHealCounter = int.MaxValue;
        Assert.Equal(0, WaterTome1Ai.Drive(wrap.Hero));
        Assert.Equal(int.MinValue, wrap.Hero.ItemHealCounter);
        Assert.Equal((1, Hold), (wrap.Hero.ItemUsePhase, wrap.Hero.TargetAnimationId));
        Assert.Empty(wrap.Sounds);
    }

    [Fact]
    public void D6_ThePhase2_AnswersZeroWhileTheAnimationIs0x34_NoOrb_AnswersOne_AnOrbOfTheType19WithADurationAboveZero_AnswersZero_EvenWhenItIsDeactivatedOrDead_TheStatusIsNotTested()
    {
        var waiting = Hero(2, End);
        Make(waiting, 1, Orb, EntityStatus.Normal, duration: 50);
        Assert.Equal(0, WaterTome1Ai.Drive(waiting.Hero));

        var nobody = Hero(2, 0);
        Assert.Equal(1, WaterTome1Ai.Drive(nobody.Hero)); // no case at all: the count is 0 or less.

        // The count is the word of the binary, given (the status 0 and 4 are not counted by the world's own count, which is the production's: D-H4D2-5).
        foreach (var status in new[] { EntityStatus.Normal, EntityStatus.Deactivated, EntityStatus.FlagToDestroy, EntityStatus.Destroyed })
        {
            var one = Hero(2, 0);
            var orb = Make(one, 1, Orb, status, duration: 1);
            Assert.True(WaterTome1Ai.Drive(one.Hero, new[] { orb }, 1) == 0, $"an orb at the status {status} with a duration above zero keeps the item");
        }

        // The accolades: a duration of zero or below, another type, an orb above the count.
        var zero = Hero(2, 0);
        Make(zero, 1, Orb, EntityStatus.Normal, duration: 0);
        Assert.Equal(1, WaterTome1Ai.Drive(zero.Hero));
        var flight = Hero(2, 0);
        Make(flight, 1, Orb, EntityStatus.Normal, duration: -1);
        Assert.Equal(1, WaterTome1Ai.Drive(flight.Hero));
        var wrongType = Hero(2, 0);
        Make(wrongType, 1, 18, EntityStatus.Normal, duration: 50);
        Make(wrongType, 2, 20, EntityStatus.Normal, duration: 50);
        Assert.Equal(1, WaterTome1Ai.Drive(wrongType.Hero));
    }

    [Fact]
    public void D6_ThePhase2_SweepsFromTheCase1ToTheCountIncluded_TheLastCaseIsCounted_TheCasesAboveItAreNot()
    {
        var last = Hero(2, 0);
        Make(last, 1, 20, EntityStatus.Normal);
        Make(last, 2, 20, EntityStatus.Normal);
        Make(last, 3, Orb, EntityStatus.Normal, duration: 7); // the highest case: the count is 3.
        Assert.Equal(0, WaterTome1Ai.Drive(last.Hero));

        // The explicit count: 2 does not reach the case 3, 3 does.
        var bench = Hero(2, 0);
        Make(bench, 3, Orb, EntityStatus.Normal, duration: 7);
        var list = bench.Host.Born.Where(b => b.SpriteType == Orb).ToList();
        Assert.Equal(1, WaterTome1Ai.Drive(bench.Hero, list, 2));
        Assert.Equal(0, WaterTome1Ai.Drive(bench.Hero, list, 3));
        Assert.Equal(1, WaterTome1Ai.Drive(bench.Hero, list, 0));
        Assert.Equal(1, WaterTome1Ai.Drive(bench.Hero, list, -1));

        // The sweep begins at the case 1: an orb in the case 0 (the hero's) is not looked at.
        var zero = Hero(2, 0);
        var first = Make(zero, 0, Orb, EntityStatus.Normal, duration: 7);
        Assert.Equal(1, WaterTome1Ai.Drive(zero.Hero, new[] { first }, 2));
        Make(zero, 2, Orb, EntityStatus.Normal, duration: 7);
        Assert.Equal(0, WaterTome1Ai.Drive(zero.Hero, new[] { first, zero.Host.Born[^1] }, 2));
    }

    [Theory]
    [InlineData(3)]
    [InlineData(4)]
    [InlineData(-1)]
    [InlineData(int.MinValue)]
    [InlineData(int.MaxValue)]
    public void D6_AnyOtherPhase_Answers0_WritesNothing_AndCancelsNothing_EvenInDeepWater(int phase)
    {
        var other = Hero(phase, 0x31, slope: 4, counter: 40);
        var cancelled = 0;
        SeamCancel(_ => cancelled++);
        var before = (other.Hero.TargetAnimationId, other.Hero.ItemInUse, other.Hero.ItemHealCounter, other.Hero.Hp);

        Assert.Equal(0, WaterTome1Ai.Drive(other.Hero));

        Assert.Equal(phase, other.Hero.ItemUsePhase);
        Assert.Equal(before, (other.Hero.TargetAnimationId, other.Hero.ItemInUse, other.Hero.ItemHealCounter, other.Hero.Hp));
        Assert.Equal(0, cancelled);
        Assert.Empty(other.Host.SpawnCalls);
        Assert.Empty(other.Sounds);
    }

    [Theory]
    [InlineData(40, 0, 24, 300)]
    [InlineData(60, 1, 249, 280)]
    [InlineData(80, 2, 218, 260)]
    public void D7_TheWordsOfTheBirth_TheStepIsP3Alone_TheModeIs1_TheRadiusIs0_TheAngleIsTheBasePlusP3TimesTheCounterByTheRemainderOfTheC_TheDurationIsTheRecordsLessTheCounter(int counter, int record, int angle, int duration)
    {
        var bench = Hero(0, Hold, counter: counter);

        WaterTome1Ai.Drive(bench.Hero);

        // The orbs of the key cast_pf: (angle, duration) = (24, 300), (249, 280), (218, 260); p0 = 1024, p1 = 3072, p2 = 16, p3 = 7, the mode 1, the radius 0.
        var orb = Assert.Single(bench.Host.Born, b => b.SpriteType == Orb);
        Assert.Equal((1024, 3072, 16), (TomeWords.Read274(orb), orb.DelayOrAngleOrEntityId, orb.ItemState));
        Assert.Equal(new[] { 7, 1, 0, angle, duration }, Enumerable.Range(0, 5).Select(i => TomeWords.ReadAiWord(orb, i)).ToArray());
        Assert.Equal(angle, (WaterTome1Ai.Table[record].Base + WaterTome1Ai.Table[record].P3 * counter) % 256);
    }
}
