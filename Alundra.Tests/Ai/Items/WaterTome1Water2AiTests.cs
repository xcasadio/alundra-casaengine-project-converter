#nullable enable
using System;
using System.Collections.Generic;
using System.Linq;
using Xunit;
using Alundra.Ai.Items;
using Alundra.Combat;
using Alundra.Entities;
using Alundra.Rendering.Effects;
using Alundra.Rng;
using Alundra.Session;
using Alundra.Tests.Audio;
using Alundra.Tests.Rendering.Effects;
using Alundra.Tests.Support;

namespace Alundra.Tests.Ai.Items;

/// <summary>
/// E20.h4f2 T1, phase A (docs/plan-e20-heros.md section 1.31.10, tests (c1) and (k1)): the cancellation <c>0x80034C54</c> of the items <c>0x2D</c> and <c>0x2E</c> against the vectors of the slice (<c>e20-h4f2/disc/vec/vec_water2_cancel_80034C54.json</c>), and C75 (<c>0x8007BD8C</c>, the orb) on the six lines of the table of the water tome 2
/// against the key <c>water2_cast_pf.json</c>. Neither changes in this slice: both are the code of h4f1 (<see cref="WaterTome1Ai.Cancel(EntityScriptProxy, IReadOnlyList{EntityScriptProxy}, int)"/>, <see cref="WaterTome1Ai.OrbTick(EntityScriptProxy, EntityScriptProxy, IReadOnlyList{EntityScriptProxy}, int, bool, int, bool, bool)"/>), and these tests are the witness that the new
/// table's orbs (the radii 3 584 and 2 048 to 3 072, the steps 8 and -6, the durations 350 and 390) orbit as the binary's.
/// </summary>
[Collection(MusicPlayerSingletonCollection.Name)]
public sealed class WaterTome1Water2AiTests : IDisposable
{
    private static readonly EffectBank Bank = EffectGolden.BankOf(SaveGameDirectorTestSupport.FindProjectRoot(), 476);

    private const int Orb = 19;

    public WaterTome1Water2AiTests() => Reset();

    public void Dispose() => Reset();

    private static void Reset()
    {
        NativeEffects.CreatedForTests = null;
        GameState.Instance.ResetForTests();
        GameRandom.Reset();
    }

    private sealed record Made(int Effect, bool MapTable, int Animation, int X, int Y, int Z);

    private static List<Made> RecordEffects()
    {
        var made = new List<Made>();
        NativeEffects.CreatedForTests = slot => made.Add(new Made(slot.TargetEffect, slot.TargetMapTable, slot.TargetAnimation, slot.X, slot.Y, slot.Z));
        return made;
    }

    // ------------------------------------------------------------------------------------------------------------------------------------------------------------------------
    // (c1) the cancellation against the comparable vectors of the water-2 file.
    // ------------------------------------------------------------------------------------------------------------------------------------------------------------------------

    /// <summary>The cells of the reservoir the mask leaves free: the tries when all are created, k for "k created then refused", null for a mask a real reservoir does not reproduce.</summary>
    private static int? FreeCells(WaterTome1Vectors.Vector v)
    {
        var tries = v.Journal.Count(j => j.Name == "effect_3BDD8");
        if (tries == 0 || v.EffectMask is not { } mask)
        {
            return tries;
        }

        var low = mask & ((1L << tries) - 1);
        var created = 0;
        while (created < tries && ((low >> created) & 1) == 1)
        {
            created++;
        }

        return low == (1L << created) - 1 ? created : null;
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

    [Fact]
    public void C1_TheCancellation_TheVectorsOfTheOracleOfTheWater2File_AreReplayed_TheOrbAtTheStatus2GivesTheEffect26ThenIsDestroyed_TheOthersAreLeftAlone_AFullReservoirCreatesNoEffectButTheOrbIsDestroyed()
    {
        var all = WaterTome1Vectors.Water2Cancel();
        var vectors = all.Where(v => !v.BinaryOnly).ToList();
        Assert.Equal(700, all.Count);
        Assert.Equal(517, vectors.Count); // T0 (a): 183 binary_only.

        var destroyedOrbs = 0;
        var effects = 0;
        var left = 0;
        var skipped = 0;
        var refusedByAFullReservoir = 0;
        foreach (var v in vectors)
        {
            if (FreeCells(v) is not { } free)
            {
                skipped++;
                continue;
            }

            Reset();
            var bench = BombHandsBench.Create(effectStage: true);
            bench.Host.EffectStage!.Load(Bank);
            var made = RecordEffects();
            var entities = new Dictionary<int, EntityScriptProxy>();
            foreach (var slot in v.Reads.Keys.Where(FireTome1Vectors.IsEntityWord).Select(FireTome1Vectors.SlotOf).Distinct().OrderBy(s => s))
            {
                var entity = bench.AddOther(v.ReadInt(FireTome1Vectors.Word(slot, 0x68)));
                entity.Slot = slot;
                entity.Status = (EntityStatus)v.ReadInt(FireTome1Vectors.Word(slot, 0x10));
                entity.PosX = v.ReadInt(FireTome1Vectors.Word(slot, 0x114));
                entity.PosY = v.ReadInt(FireTome1Vectors.Word(slot, 0x118));
                entity.PosZ = v.ReadInt(FireTome1Vectors.Word(slot, 0x11C), 1) - 1; // the DLL's Z is the binary's minus 1.
                entity.BlockedByEntity = bench.Hero.LogicContextEntity;
                entities[slot] = entity;
            }

            if (v.Journal.Count > 0)
            {
                PoseReservoir(bench.Host.EffectStage!.Reservoir, free);
            }

            WaterTome1Ai.Cancel(bench.Hero, bench.Host.SpawnedEntities, v.ReadInt(FireTome1Vectors.CountWord));

            // The effect is created at once (before the stage runs a frame): the effects of the hook are the first `free` of the journal, in order (a reservoir full but k cells refuses the others).
            var label = $"cancellation vector {v.Id}";
            Assert.Equal(Math.Min(v.Journal.Count, free), made.Count);
            for (var k = 0; k < made.Count; k++)
            {
                Assert.Equal("effect_3BDD8", v.Journal[k].Name);
                var a = v.Journal[k].Arguments; // CreateEffectEntity(0, 26, 0, X, Y, Z): the bank, the effect, the animation, the raw position in the binary's frame.
                Assert.True(new Made((int)a[1], a[0] != 0, (int)a[2], unchecked((int)a[3]), unchecked((int)a[4]), unchecked((int)a[5])) == made[k], $"{label}: effect {k} is {made[k]}");
            }

            foreach (var (slot, entity) in entities)
            {
                var status = FireTome1Vectors.Word(slot, 0x10);
                var destroyed = v.Wrote(status) && v.WroteInt(status) == 4; // DestroyEntityNoFx writes the status 4 and +0x228 = -1.
                Assert.True(destroyed == v.Wrote(FireTome1Vectors.Word(slot, 0x228)), $"{label}: entity {slot} the two writes of the destruction go together");
                Assert.True(destroyed == bench.Host.DestroyedAlone.Contains(entity), $"{label}: entity {slot} destroyed {destroyed}");
                destroyedOrbs += destroyed ? 1 : 0;
                left += destroyed ? 0 : 1;
            }

            Assert.Equal(v.Journal.Count, bench.Host.DestroyedAlone.Count); // each orb of the journal is destroyed, whether or not its effect found a cell.
            Assert.Empty(bench.Host.Destroyed); // the one-argument destruction: no break effect.
            effects += made.Count;
            refusedByAFullReservoir += v.Journal.Count - made.Count;
        }

        // Both sides of every front are in the sample (the file's counts, T0 (a)): the masks of a refused-then-accepted creation are skipped (1), the orbs cancelled each with its effect or refused by a full reservoir, the entities left alone.
        Assert.Equal(1, skipped);
        Assert.Equal(destroyedOrbs, effects + refusedByAFullReservoir);
        Assert.True(effects > 0 && refusedByAFullReservoir > 0, $"effects {effects}, refused {refusedByAFullReservoir}");
        Assert.True(left > 0, "no entity left alone");
        Assert.Contains(vectors, v => v.Journal.Count == 0 && v.Writes.Count == 0);
    }

    // ------------------------------------------------------------------------------------------------------------------------------------------------------------------------
    // (k1) C75 on the six lines of the table against the key cast_pf, tick by tick.
    // ------------------------------------------------------------------------------------------------------------------------------------------------------------------------

    [Fact]
    public void K1_C75_OnTheSixLinesOfTheTable_EqualsTheKeyCastPf_EveryOrbitTickOfTheSixOrbs_TheWordsOfTheModeTheRadiusTheAngleAndTheDuration_AndThePushAgainstDcAndE0()
    {
        var key = WaterTome1Key.LoadWater2("cast");
        var checkedTicks = 0;
        var perOrb = new SortedDictionary<int, int>();
        var firstAngles = new List<int>();
        var wrong = new List<string>();
        for (var tick = 2; tick <= key.LastTick; tick++)
        {
            foreach (var (slot, e) in key.At(tick).Ents.Where(p => p.Value.Type == Orb && p.Value.Status == 2))
            {
                // The input of the call is the end of the line t - 1 of the key: the orb as the pilot or the pass before left it. No pass at the tick of the birth (the orb is not in the line before) and none at the release (the duration reaches 0).
                if (!key.At(tick - 1).Ents.TryGetValue(slot, out var before) || before.Id != e.Id || before.Type != Orb || before.Status != 2 || e.W290 <= 0)
                {
                    continue;
                }

                var born = Enumerable.Range(1, tick - 1).First(t => key.At(t).Ents.TryGetValue(slot, out var o) && o.Id == e.Id);
                var record = WaterTome1Ai.Table2.Single(r => r.Tick == born - 2); // the counter of the birth is the tick less two (the pilot runs at the counter 40 on the world tick 42).
                var orb = new EntityScriptProxy
                {
                    Slot = slot,
                    Status = EntityStatus.Normal,
                    SpriteType = Orb,
                    PosX = before.X,
                    PosY = before.Y,
                    PosZ = before.Z - 1, // the DLL's Z is the binary's minus 1.
                    CurrentAttack = new BalanceAttack(9, 64),
                };
                TomeWords.Write274(orb, before.B274);
                orb.DelayOrAngleOrEntityId = record.P1; // +0x278 is not a column of the keys: the second target of the record of the table.
                orb.ItemState = before.B27C;
                TomeWords.WriteAiWord(orb, 0, before.W280);
                TomeWords.WriteAiWord(orb, 1, before.W284);
                TomeWords.WriteAiWord(orb, 2, before.W288);
                TomeWords.WriteAiWord(orb, 3, before.W28C);
                TomeWords.WriteAiWord(orb, 4, before.W290);
                var h = key.At(tick - 1).Hero;
                var hero = new EntityScriptProxy { Slot = 0, Status = EntityStatus.Normal, PosX = h.X, PosY = h.Y, PosZ = h.Z - 1, ForceX = h.Fx, ForceY = h.Fy };

                WaterTome1Ai.OrbTick(orb, hero, new List<EntityScriptProxy> { hero, orb }, 2, false, 3, held: false, releaseOnce: false);

                var got = new[] { TomeWords.ReadAiWord(orb, 1), TomeWords.ReadAiWord(orb, 2), TomeWords.ReadAiWord(orb, 3), TomeWords.ReadAiWord(orb, 4), orb.PreviousAdjustedForceX, orb.PreviousAdjustedForceY };
                var want = new[] { e.W284, e.W288, e.W28C, e.W290, e.Dc, e.E0 };
                if (!got.SequenceEqual(want))
                {
                    wrong.Add($"t{tick} case {slot}: mode/radius/angle/duration/push [{string.Join(",", got)}] (key [{string.Join(",", want)}])");
                }

                if (tick == born + 1 && record.P3 < 0)
                {
                    firstAngles.Add(e.W28C); // the first pass of a small orb: the angle word of the birth (negative) comes back normalised.
                    Assert.True(before.W28C < 0, $"the birth word of the angle of the case {slot} is negative");
                }

                checkedTicks++;
                perOrb[slot] = perOrb.GetValueOrDefault(slot) + 1;
            }
        }

        Assert.True(wrong.Count == 0, wrong.Count + " differences:\n" + string.Join("\n", wrong.Take(10)));
        Assert.Equal(1674, checkedTicks); // 309 + 289 + 269 + 289 + 269 + 249: every orbit pass of the six orbs (the durations 310, 290, 270, 290, 270, 250 at the birth, less the pass of the release).
        Assert.Equal(new[] { 309, 289, 269, 289, 269, 249 }, perOrb.Values.ToArray());
        Assert.Equal(new[] { 34, 255, 220 }, firstAngles); // P12: the angle words -216, -251, -30 of the births at 102, 122, 142 come back as 34, 255, 220 at the first pass.
    }
}
