#nullable enable
using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Text.Json;
using Xunit;
using Alundra.Ai.Items;
using Alundra.Audio;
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
/// E20.h4f2 T1, phase A (docs/plan-e20-heros.md section 1.31.10, tests (t1), (d1), (d2) and (s1)): the water tome 2, the item <c>0x2E</c>: the table of its births (<see cref="WaterTome1Ai.Table2"/>, <c>0x8002357C</c>) and the pilot <c>0x80035790</c> it shares with the water tome 1
/// (<see cref="WaterTome1Ai.Drive(EntityScriptProxy, uint, IReadOnlyList{EntityScriptProxy}, int)"/>: the item in use is the argument <c>a0</c>), on a hero and entities made by hand and a world host (<see cref="BombHandsBench"/>), as <see cref="WaterTome1DriverTests"/> does for <c>0x2D</c> (which stays as it is).
/// The expected values of (d1) are the vectors of the real code of the binary: the 8 603 of <c>e20-h4f2/disc/vec/vec_water2_driver_80035790.json</c> and the 1 668 of the argument <c>0x2E</c> of the file of h4f1 (one test each), less the <c>binary_only</c> ones, replayed word by word through the adapter of T0 (b): a pointer is a slot, the Z of the DLL is the binary's minus 1, the guard
/// reaches the cancellation by <see cref="PlayerManager.ItemCancelForTests"/> (the DLL's <see cref="WaterTome1Ai.Cancel(EntityScriptProxy, IReadOnlyList{EntityScriptProxy}, int)"/> at the count of the vector, for the item in use <c>0x2D</c> or <c>0x2E</c> only: the dispatcher <c>0x800350C0</c>), each case listed by the vector becomes a proxy at its slot with its status
/// (the vector's own <c>slot_status</c> for the water-2 file, <c>t1/driver_cells.json</c> by <c>t1/make_cells.py</c>; the cells of h4f1's file are those of h4f1) up to the count plus two, and the word <c>[0x80134360]</c> passes as the count. The masks of the effects are those of h4f1's test: <c>effect_mask</c> has one bit per creation tried, a mask of the form
/// "k created then refused" is posed on a real reservoir full but k cells, every other mask is not reproducible and counted. The eight rings of the full heal are read in the reservoir once the stage plays its file, as a SET with their forces (D-H4F2-9: <c>CreateHealRing</c> shifts them after their creation by <c>BurstTableX[4i] &lt;&lt; 11</c>, which the journal of the vector does not).
/// </summary>
[Collection(MusicPlayerSingletonCollection.Name)]
public sealed class WaterTome1Water2DriverTests : IDisposable
{
    private static readonly EffectBank Bank = EffectGolden.BankOf(SaveGameDirectorTestSupport.FindProjectRoot(), 476);

    private const uint Water1 = 0x2D;
    private const uint Water2 = 0x2E;
    private const uint Hold = PlayerManager.TomeHoldAnimationId;
    private const uint Cast = PlayerManager.TomeCastAnimationId;
    private const uint End = PlayerManager.TomeEndAnimationId;
    private const int Orb = 19;
    private const long HealWord = 0x80127118;
    private const ulong SentinelSeed = 0x5EED5EEDu;
    private const int Pixel = 1 << 16;

    /// <summary>The entries 0, 4, ..., 28 of the two 32-direction tables of the executable (<c>0x80023654</c> and <c>0x80023694</c>, read by T0 in the binary; <c>BurstTableX/Y</c> is private): the shift of the ring i, and its fly direction <c>(2 + i) &amp; 7</c>.</summary>
    private static readonly int[] Tx = { 0, -543, -768, -543, 0, 543, 768, 543 };

    private static readonly int[] Ty = { 512, 362, 0, -362, -512, -362, 0, 362 };

    public WaterTome1Water2DriverTests() => Reset();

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

    private static void SeamCancel(Action<EntityScriptProxy> cancel)
    {
        PlayerManager.ItemCancelForTests = (hero, item) =>
        {
            if (item is Water1 or Water2)
            {
                cancel(hero);
            }
        };
    }

    private static Action<EntityScriptProxy> Alive(int slot) => born =>
    {
        born.Slot = slot;
        born.Status = EntityStatus.Normal;
    };

    private static BombHandsBench Hero(int phase, uint animation, int slope = 0, uint item = Water2, int counter = 0)
    {
        var bench = BombHandsBench.Create(effectStage: true);
        bench.Host.EffectStage!.Load(Bank);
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

    private sealed record Made(int Effect, bool MapTable, int Animation, int X, int Y, int Z);

    private static List<Made> RecordEffects()
    {
        var made = new List<Made>();
        NativeEffects.CreatedForTests = slot => made.Add(new Made(slot.TargetEffect, slot.TargetMapTable, slot.TargetAnimation, slot.X, slot.Y, slot.Z));
        return made;
    }

    // ------------------------------------------------------------------------------------------------------------------------------------------------------------------------
    // (t1) the table of the water tome 2 against the executable.
    // ------------------------------------------------------------------------------------------------------------------------------------------------------------------------

    [Fact]
    public void T1_TheTable2_IsTheExecutables_SixRecordsOfFourteenBytesAndTheSentinel_FortyThreeHalfWords_MeasuredWordForWord()
    {
        using var document = JsonDocument.Parse(File.ReadAllText(AnnexFiles.WaterTome2Annex("t1/table_exe.json")));
        var root = document.RootElement;
        Assert.Equal("a705f8dab665645af5dfaf8fb348c7926b5caa58", root.GetProperty("exe_sha1").GetString()); // ALUN_CD.EXE (France).
        Assert.Equal("0x8002357C", root.GetProperty("address").GetString());
        var records = root.GetProperty("records").EnumerateArray().Select(r => r.EnumerateArray().Select(x => x.GetInt32()).ToArray()).ToList();
        Assert.Equal(7, records.Count);

        Assert.Equal(6, WaterTome1Ai.Table2.Count);
        for (var i = 0; i < 6; i++)
        {
            var e = WaterTome1Ai.Table2[i];
            Assert.Equal(records[i], new[] { e.Tick, e.P0, e.P1, e.P2, e.P3, e.Base, e.Duration });
        }

        // The seventh record is the sentinel (0x800235D0): its tick is 0xFFFF, read signed; 6 x 7 + 1 = 43 half-words.
        Assert.Equal(WaterTome1Ai.TableSentinel, records[6][0]);
        Assert.Equal(6 * 7 + 1, WaterTome1Ai.Table2.Count * 7 + 1);
    }

    [Fact]
    public void T1_TheTable2_HoldsTheTicks40To140_ThreeBigOrbsThenThreeSmallOnes_NextToTheTableOfTheWater1ThatIsNotTouched()
    {
        Assert.Equal(new[] { 40, 60, 80, 100, 120, 140 }, WaterTome1Ai.Table2.Select(e => e.Tick).ToArray());
        Assert.All(WaterTome1Ai.Table2.Take(3), e => Assert.Equal((3584, 3584, 0, 8, 350), (e.P0, e.P1, e.P2, e.P3, e.Duration)));
        Assert.All(WaterTome1Ai.Table2.Skip(3), e => Assert.Equal((2048, 3072, 32, -6, 390), (e.P0, e.P1, e.P2, e.P3, e.Duration)));
        Assert.Equal(new[] { 0, 85, 170, 128, 213, 42 }, WaterTome1Ai.Table2.Select(e => e.Base).ToArray());

        // The table of the water tome 1 is the same three records as before (h4f1).
        Assert.Equal(new[] { 40, 60, 80 }, WaterTome1Ai.Table.Select(e => e.Tick).ToArray());
        Assert.All(WaterTome1Ai.Table, e => Assert.Equal((1024, 3072, 16, 7, 340), (e.P0, e.P1, e.P2, e.P3, e.Duration)));
    }

    // ------------------------------------------------------------------------------------------------------------------------------------------------------------------------
    // (d1) the pilot against the comparable vectors of the oracle.
    // ------------------------------------------------------------------------------------------------------------------------------------------------------------------------

    private sealed class Tally
    {
        internal int Compared, SkippedMask, Births, Refused, Guard, ItemFreed, Neutral, Cancelled, Healed, Ended, Waiting, TableLoop, PhaseTwoZero, PhaseTwoOne, Other, Created26, Created14, ReservoirFull, SweepFirstDead;
    }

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

    /// <summary>The ring i of a journalled creation <paramref name="a"/> as the reservoir shows it before any update: the place shifted by the ring (D-H4F2-9), the forces of its fly direction.</summary>
    private static string Ring(IReadOnlyList<long> a, int i)
        => $"{a[0] != 0}|{a[1]}|{a[2]}|{unchecked((int)a[3]) + (Tx[i] << 11)}|{unchecked((int)a[4]) + (Ty[i] << 11)}|{unchecked((int)a[5])}|{Tx[(2 + i) & 7] * 448}|{Ty[(2 + i) & 7] * 448}|{0x30000}";

    private static void ReplayPilot(WaterTome1Vectors.Vector v, IReadOnlyDictionary<int, int[][]> cells, Tally tally)
    {
        var label = $"pilot vector {v.Id}";
        var (tries, freeOrNull) = FreeCells(v);
        if (freeOrNull is not { } free)
        {
            tally.SkippedMask++;
            return;
        }

        tally.Compared++;
        var item = (uint)v.Argument;
        Assert.Equal(Water2, item);
        var phase = v.ReadInt(FireTome1Vectors.Phase);
        var bench = Hero(phase, 0);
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
        var itemBefore = v.Read(FireTome1Vectors.ItemInUse) ? (uint)v.ReadInt(FireTome1Vectors.ItemInUse) : Water2;
        hero.ItemInUse = itemBefore;
        var counterBefore = v.ReadInt(FireTome1Vectors.Counter, 7);
        hero.ItemUseCounter = counterBefore;
        var healBefore = v.ReadInt(HealWord, 0);
        hero.ItemHealCounter = healBefore;
        var animationBefore = hero.TargetAnimationId;

        // The table: every case the oracle poked (the slots 1 to the count plus two) becomes a proxy at its slot with its type, status and duration (+0x290) and the place the code read; a word the code read is the vector's, a word it did not read is the poke's.
        var count = v.ReadInt(FireTome1Vectors.CountWord);
        var entities = new SortedDictionary<int, EntityScriptProxy>();
        foreach (var cell in cells[v.Id])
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

        var answer = WaterTome1Ai.Drive(hero, item, list, count);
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

        // The full heal: the rings the mask lets through (the first `free` of the journal), a SET with their places shifted by the ring and their forces; the forces of the LAST ring created are the words the vector kept; the sound 0x30 once, at the counter 30.
        var ringsAsked = v.Journal.Where(j => j.Name == "effect_3BDD8" && j.Arguments[1] == 14).Select(j => j.Arguments).Take(free).ToList();
        var fresh = reservoir.ActiveSlots.Where(s => !before.Contains(s.Index) && s.TargetEffect == 14).ToList();
        Assert.Equal(ringsAsked.Count, fresh.Count);
        var wantRings = ringsAsked.Select((a, i) => Ring(a, i)).Order(StringComparer.Ordinal).ToList();
        var gotRings = fresh.Select(s => $"{s.TargetMapTable}|{s.TargetEffect}|{s.TargetAnimation}|{s.X}|{s.Y}|{s.Z}|{s.ForceX}|{s.ForceY}|{s.ForceZ}").Order(StringComparer.Ordinal).ToList();
        Assert.True(wantRings.SequenceEqual(gotRings), $"{label}: rings [{string.Join(" ; ", gotRings.Take(3))}...] (vector [{string.Join(" ; ", wantRings.Take(3))}...])");
        if (ringsAsked.Count > 0)
        {
            var last = ringsAsked.Count - 1;
            Assert.True((v.WroteInt(WaterTome1Vectors.EffectForceX), v.WroteInt(WaterTome1Vectors.EffectForceY), v.WroteInt(WaterTome1Vectors.EffectForceZ)) == (Tx[(2 + last) & 7] * 448, Ty[(2 + last) & 7] * 448, 0x30000), $"{label}: the forces of the last ring");
        }

        var sounds = v.Journal.Where(j => j.Name == "sound").Select(j => (int)j.Arguments[0]).ToList();
        Assert.True(sounds.SequenceEqual(bench.Sounds), $"{label}: sounds [{string.Join(",", bench.Sounds)}] (vector [{string.Join(",", sounds)}])");
        var expectedSeed = v.Wrote(FireTome1Vectors.GeneratorWord) ? (uint)v.WroteWord(FireTome1Vectors.GeneratorWord) : v.Read(FireTome1Vectors.GeneratorWord) ? (uint)v.ReadWord(FireTome1Vectors.GeneratorWord) : (uint)SentinelSeed;
        Assert.True(expectedSeed == unchecked((uint)GameRandom.RandomSeed), $"{label}: generator {unchecked((uint)GameRandom.RandomSeed):X}, vector {expectedSeed:X}");

        // The fronts reached (counted by the callers).
        tally.Created26 += cancelEffects.Count;
        tally.Created14 += ringsAsked.Count;
        tally.ReservoirFull += tries > 0 && free < tries ? 1 : 0;
        tally.Guard += v.Read(FireTome1Vectors.ItemInUse) ? 1 : 0;
        tally.ItemFreed += v.Wrote(FireTome1Vectors.ItemInUse) ? 1 : 0;
        tally.Neutral += v.Read(FireTome1Vectors.ItemInUse) && (itemBefore is 0u or 0x2Bu) && (phase is 0 or 1) ? 1 : 0;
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

    private static void AssertBothSides(Tally tally, IReadOnlyList<WaterTome1Vectors.Vector> comparable)
    {
        // Both sides of every front are in the sample (counted on the files): the births and the refused ones, the guard that cancels (the item freed) and the item none (neutral), the orbs cancelled, the effects 26 and the rings created and refused by a full reservoir, the heal,
        // the end of the heal (the animation 0x34), the loop of the table of the phase 0, the phase 2 answering 0 and 1, the other phases (3, 2 147 483 647 and the negative).
        Assert.True(tally.Births > 0 && tally.Refused > 0, $"births {tally.Births}, refused {tally.Refused}");
        Assert.True(tally.ItemFreed > 0 && tally.Neutral > 0, $"freed {tally.ItemFreed}, neutral {tally.Neutral}");
        Assert.True(tally.Cancelled > 0 && tally.Created26 > 0, $"cancelled {tally.Cancelled}, effects 26 {tally.Created26}");
        Assert.True(tally.Created14 > 0 && tally.Healed > 0, $"rings {tally.Created14}, heals {tally.Healed}");
        Assert.True(tally.ReservoirFull > 0, "no full reservoir");
        Assert.True(tally.Ended > 0 && tally.Waiting > 0, $"ended {tally.Ended}, waiting {tally.Waiting}");
        Assert.True(tally.TableLoop > 0, "no sentinel");
        Assert.True(tally.PhaseTwoZero > 0 && tally.PhaseTwoOne > 0, $"phase 2: {tally.PhaseTwoZero} zero, {tally.PhaseTwoOne} one");
        Assert.True(tally.Other > 0, "no phase outside 0 to 2");
        Assert.Contains(comparable, v => v.ReadInt(FireTome1Vectors.Phase) < 0);
        Assert.Contains(comparable, v => v.ReadInt(FireTome1Vectors.Phase) > 2);
    }

    [Fact]
    public void D1_ThePilot_TheComparableVectorsOfTheOracleOfTheItem0x2E_AreReplayed_EightThousandSixHundredAndThree_AnswerPhaseAnimationItemCounterLifeBirthsWordsEffectsRingsSoundsAndGenerator()
    {
        var all = WaterTome1Vectors.Water2Driver();
        Assert.Equal(8603, all.Count);
        Assert.All(all, v => Assert.Equal(Water2, (uint)v.Argument));
        var comparable = all.Where(v => !v.BinaryOnly).ToList();
        Assert.Equal(8117, comparable.Count); // T0 (a): 486 binary_only.

        var cells = WaterTome1Vectors.Water2DriverCells();
        var tally = new Tally();
        foreach (var v in comparable)
        {
            Reset();
            ReplayPilot(v, cells, tally);
        }

        // The masks: 114 vectors of the other masks are skipped (a real reservoir does not reproduce them: 112 at the tick of the heal, 2 in its cancellations), the 8 003 others are compared.
        Assert.Equal(114, tally.SkippedMask);
        Assert.Equal(8003, tally.Compared);
        AssertBothSides(tally, comparable);
        Assert.Equal(2213, tally.Neutral); // T0 (a): the guard failed with the item in use 0x2B or 0 (neutral, nothing cancelled).
        Assert.Equal(123, tally.SweepFirstDead); // T0 (a): the phase 2 whose first orb found by the sweep is at the status 0 or 4.
    }

    [Fact]
    public void D1_ThePilot_TheComparableVectorsOfTheH4f1FileWhoseArgumentIs0x2E_AreReplayed_NextToTheOnesOfTheFileOfTheItem()
    {
        var all = WaterTome1Vectors.Driver();
        Assert.Equal(4120, all.Count);
        var ours = all.Where(v => v.Argument == Water2).ToList();
        Assert.Equal(1668, ours.Count); // the argument 0x2E; the 2 452 of 0x2D are h4f1's.
        var comparable = ours.Where(v => !v.BinaryOnly).ToList();
        Assert.Equal(1573, comparable.Count);

        var cells = WaterTome1Vectors.DriverCells();
        var tally = new Tally();
        foreach (var v in comparable)
        {
            Reset();
            ReplayPilot(v, cells, tally);
        }

        Assert.Equal(37, tally.SkippedMask);
        Assert.Equal(1536, tally.Compared);
        AssertBothSides(tally, comparable);
        Assert.Equal(400, tally.Neutral); // e20-h4f1/t0/counts.txt: the guard failed with 0x2B or 0 (194 + 206).
        Assert.Equal(17, tally.SweepFirstDead); // 9 + 8.
    }

    // ------------------------------------------------------------------------------------------------------------------------------------------------------------------------
    // (d2) the two comparisons of the pilot on the object: 0x2D takes the table of the water 1, the heart and the sound 0x31; 0x2E the table of the water 2, the potion and the sound 0x30.
    // ------------------------------------------------------------------------------------------------------------------------------------------------------------------------

    [Theory]
    [InlineData(Water1, 40, 1024, 3072, 16, 7, 340)]
    [InlineData(Water1, 60, 1024, 3072, 16, 7, 340)]
    [InlineData(Water2, 40, 3584, 3584, 0, 8, 350)]
    [InlineData(Water2, 60, 3584, 3584, 0, 8, 350)]
    [InlineData(Water2, 80, 3584, 3584, 0, 8, 350)]
    [InlineData(Water2, 100, 2048, 3072, 32, -6, 390)]
    [InlineData(Water2, 120, 2048, 3072, 32, -6, 390)]
    [InlineData(Water2, 140, 2048, 3072, 32, -6, 390)]
    public void D2_TheObjectPicksTheTable_ABirthAtTheTickOfARecord_TheWordsAreTheRecordsOfThatItem(uint item, int counter, int p0, int p1, int p2, int p3, int duration)
    {
        var bench = Hero(0, Hold, item: item, counter: counter);

        Assert.Equal(0, WaterTome1Ai.Drive(bench.Hero, item));

        var orb = Assert.Single(bench.Host.Born, b => b.SpriteType == Orb);
        Assert.Equal((p0, p1, p2), (TomeWords.Read274(orb), orb.DelayOrAngleOrEntityId, orb.ItemState));
        Assert.Equal(p3, TomeWords.ReadAiWord(orb, 0));
        Assert.Equal(1, TomeWords.ReadAiWord(orb, 1));
        Assert.Equal(0, TomeWords.ReadAiWord(orb, 2));
        Assert.Equal(duration - counter, TomeWords.ReadAiWord(orb, 4));
    }

    [Theory]
    [InlineData(Water1, 100, 1)]
    [InlineData(Water1, 120, 1)]
    [InlineData(Water1, 140, 1)]
    [InlineData(Water2, 41, 0)]
    [InlineData(Water2, 99, 0)]
    [InlineData(Water2, 101, 0)]
    public void D2_TheTickOfARecordOfTheOtherTable_BirthsNothing_NextToTheBirthsOfTheTable(uint item, int counter, int phase)
    {
        var bench = Hero(0, Hold, item: item, counter: counter);

        Assert.Equal(0, WaterTome1Ai.Drive(bench.Hero, item));

        Assert.DoesNotContain(bench.Host.Born, b => b.SpriteType == Orb);
        Assert.Empty(bench.Host.SpawnCalls);
        Assert.Equal(phase, bench.Hero.ItemUsePhase); // the water 1 is past its last record (80): the sentinel, the phase 1; the water 2 is between two records: still the phase 0.
    }

    [Fact]
    public void D2_TheSentinelOfTheTable2_IsAtTheCounter140OrMore_TheTable1AtTheCounter80OrMore_TheHealCounterIsZeroed()
    {
        foreach (var (item, counter, phase) in new[] { (Water2, 139, 0), (Water2, 140, 1), (Water2, 141, 1), (Water1, 79, 0), (Water1, 80, 1) })
        {
            var bench = Hero(0, Hold, item: item, counter: counter);
            bench.Hero.ItemHealCounter = 99;

            Assert.Equal(0, WaterTome1Ai.Drive(bench.Hero, item));

            Assert.Equal(phase, bench.Hero.ItemUsePhase);
            Assert.Equal(phase == 1 ? 0 : 99, bench.Hero.ItemHealCounter);
        }
    }

    [Fact]
    public void D2_TheHeal_TheWater1HealsByTheHeartAndPlaysTheSound0x31_TheWater2ByThePotionAndPlaysTheSound0x30_AtTheCounter30()
    {
        var one = Hero(1, Hold, item: Water1);
        one.Hero.ItemHealCounter = 29;
        Assert.Equal(0, WaterTome1Ai.Drive(one.Hero, Water1));
        one.Host.EffectStage!.RunFrame(0, Array.Empty<bool>());
        Assert.Equal(10, one.Hero.Hp); // 4 + max(5, 12 / 2).
        Assert.Equal(new[] { 0x31 }, one.Sounds);
        Assert.Equal(4, one.Host.EffectStage.Reservoir.ActiveSlots.Count(s => s.TargetEffect == 14));

        var two = Hero(1, Hold, item: Water2);
        two.Hero.ItemHealCounter = 29;
        Assert.Equal(0, WaterTome1Ai.Drive(two.Hero, Water2));
        two.Host.EffectStage!.RunFrame(0, Array.Empty<bool>());
        Assert.Equal(12, two.Hero.Hp); // the life to the maximum.
        Assert.Equal(new[] { 0x30 }, two.Sounds);
        Assert.Equal(8, two.Host.EffectStage.Reservoir.ActiveSlots.Count(s => s.TargetEffect == 14));
    }

    [Fact]
    public void D2_TheItemIsTheArgument_NotTheItemInUse_AHeroHoldingTheWater1DrivenAsTheWater2_TakesTheTable2()
    {
        // D-H4F2-2: the vectors of 0x2E are those whose ARGUMENT is 0x2E, whatever the item in use.
        var bench = Hero(0, Hold, item: Water1, counter: 100);

        Assert.Equal(0, WaterTome1Ai.Drive(bench.Hero, Water2));

        var orb = Assert.Single(bench.Host.Born, b => b.SpriteType == Orb);
        Assert.Equal((2048, 3072, 32), (TomeWords.Read274(orb), orb.DelayOrAngleOrEntityId, orb.ItemState));
    }

    [Fact]
    public void D2_TheEntriesOfH4f1_KeepTheBehaviourOfTheWater1_TheOneArgumentDriveAndTheCountedOne_NextToTheObjectOverloadThatTakesTheTable2()
    {
        // (d0), the second half of P19: Drive(hero) and Drive(hero, entities, count) are the item 0x2D whatever the item in use.
        var bench = Hero(0, Hold, item: Water2, counter: 40);
        Assert.Equal(0, WaterTome1Ai.Drive(bench.Hero));
        var orb = Assert.Single(bench.Host.Born, b => b.SpriteType == Orb);
        Assert.Equal((1024, 3072, 16), (TomeWords.Read274(orb), orb.DelayOrAngleOrEntityId, orb.ItemState));

        var counted = Hero(0, Hold, item: Water2, counter: 100);
        Assert.Equal(0, WaterTome1Ai.Drive(counted.Hero, Array.Empty<EntityScriptProxy>(), 0));
        Assert.Empty(counted.Host.Born.Where(b => b.SpriteType == Orb)); // the table 1 has no record at 100.
        Assert.Equal(1, counted.Hero.ItemUsePhase);

        var heal = Hero(1, Hold, item: Water2);
        heal.Hero.ItemHealCounter = 29;
        Assert.Equal(0, WaterTome1Ai.Drive(heal.Hero));
        Assert.Equal(10, heal.Hero.Hp); // the heart of the water 1 even with the tome 2 in the hands: the entry is the water 1's.
        Assert.Equal(new[] { 0x31 }, heal.Sounds);
    }

    // ------------------------------------------------------------------------------------------------------------------------------------------------------------------------
    // (s1) the sound 0x30: once at the heal, after the heal, at full life too, never 0x31.
    // ------------------------------------------------------------------------------------------------------------------------------------------------------------------------

    private sealed class OrderedSounds : ISoundPlayer
    {
        internal readonly List<(int Sfx, int Life)> Played = new();
        internal EntityScriptProxy? Hero;

        public void PlaySfx(int sfxId) => Played.Add((sfxId, Hero!.Hp));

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

    [Theory]
    [InlineData(4, 12)]
    [InlineData(12, 12)]
    [InlineData(1, 1)]
    [InlineData(13, 12)]
    [InlineData(1, 40)]
    public void S1_TheSound0x30_IsPlayedOnceAtTheHeal_AfterTheLifeIsRaised_AtFullLifeToo_NeverThe0x31(int hp, int hpMax)
    {
        Assert.Equal(0x30, NativeEffects.FullHealSfx);
        var bench = Hero(1, Hold);
        bench.Hero.Hp = hp;
        bench.Hero.HpMax = hpMax;
        bench.Hero.ItemHealCounter = 29;
        var sounds = new OrderedSounds { Hero = bench.Hero };
        bench.Host.SoundPlayer = sounds;

        Assert.Equal(0, WaterTome1Ai.Drive(bench.Hero, Water2));

        Assert.Equal(new[] { (0x30, hpMax) }, sounds.Played.ToArray()); // once, and the life was already at its maximum when the sound was played.
        Assert.Equal(hpMax, bench.Hero.Hp);

        // Not at the calls around the 30th, whatever the object.
        foreach (var call in new[] { 0, 27, 28, 30, 31, 58, 59 })
        {
            var other = Hero(1, Hold);
            other.Hero.ItemHealCounter = call;
            var quiet = new OrderedSounds { Hero = other.Hero };
            other.Host.SoundPlayer = quiet;
            Assert.Equal(0, WaterTome1Ai.Drive(other.Hero, Water2));
            Assert.Empty(quiet.Played);
            Assert.Equal(4, other.Hero.Hp);
        }
    }

    [Fact]
    public void S1_TheHealCallsOfTheWholePhase1_PlayTheSound0x30OnceAndTheEndPoseAtTheSixtieth_TheWater2LikeTheWater1()
    {
        var bench = Hero(1, Hold);
        for (var i = 0; i < 60; i++)
        {
            Assert.Equal(0, WaterTome1Ai.Drive(bench.Hero, Water2));
        }

        Assert.Equal(new[] { 0x30 }, bench.Sounds);
        Assert.Equal((2, End, 60), (bench.Hero.ItemUsePhase, bench.Hero.TargetAnimationId, bench.Hero.ItemHealCounter));
        Assert.Equal(12, bench.Hero.Hp);
        Assert.Equal((uint)Water2, bench.Hero.ItemInUse);
        Assert.Empty(bench.Host.SpawnCalls);
        _ = Cast;
    }
}
