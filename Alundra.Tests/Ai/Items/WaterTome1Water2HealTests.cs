#nullable enable
using System;
using System.Collections.Generic;
using System.Linq;
using Xunit;
using Alundra.Audio;
using Alundra.Entities;
using Alundra.Hero;
using Alundra.Rendering.Effects;
using Alundra.Rng;
using Alundra.Session;
using Alundra.Tests.Rendering.Effects;
using Alundra.Tests.Rng;
using Alundra.Tests.Support;

namespace Alundra.Tests.Ai.Items;

/// <summary>
/// E20.h4f2 T1, phase A, test (h1) (docs/plan-e20-heros.md section 1.31.10, D-H4F2-3, D-H4F2-9): the full heal of the water tome 2, <c>0x80033274</c>, which is <see cref="HeroHeals.LargePotion"/> since E20.e0c (it is not rewritten here), against the vectors of the oracle of the slice
/// (<c>e20-h4f2/disc/vec/vec_water2_heal_full_80033274.json</c>: 1 785, 1 190 not flagged <c>binary_only</c>, 910 of them with a mask of creations that a real reservoir reproduces: all created, or k created then refused for k from 0 to 7). The reservoir is prepared by the mask of the vector; the file of <c>EffectStage</c> is played before the comparison (<c>LargePotion</c> passes through <c>Emit</c>) and the eight rings
/// are read in <see cref="EffectReservoir.ActiveSlots"/> as a SET (the cells of the reservoir are not in the order of the creations), each at its place shifted by <c>BurstTableX[4i] &lt;&lt; 11</c> (the journal of the vector lists the place of the creation, D-H4F2-9) with its forces. What is compared, from the vector's own <c>writes</c>: the life of the hero, the rings (animation, place, forces), the forces
/// of the LAST ring created (the vectors keep the last value written at the stub's words), the low 32 bits of the generator. The heal plays no sound and draws no number (P20). A difference here would be a defect of E20.e0c: stop and question.
/// </summary>
[Collection(RandomStaticStateCollection.Name)]
public sealed class WaterTome1Water2HealTests : IDisposable
{
    private static readonly EffectBank Bank = EffectGolden.BankOf(SaveGameDirectorTestSupport.FindProjectRoot(), 476);

    private const ulong SentinelSeed = 0x5EED5EEDu;

    /// <summary>The entries 0, 4, ..., 28 of the two 32-direction tables of the executable (<c>0x80023654</c> and <c>0x80023694</c>, read by T0 in the binary).</summary>
    private static readonly int[] Tx = { 0, -543, -768, -543, 0, 543, 768, 543 };

    private static readonly int[] Ty = { 512, 362, 0, -362, -512, -362, 0, 362 };

    public WaterTome1Water2HealTests()
    {
        GameRandom.Reset();
        GameState.Instance.ResetForTests();
    }

    public void Dispose()
    {
        GameRandom.Reset();
        GameState.Instance.ResetForTests();
    }

    /// <summary>The cells of the reservoir the mask leaves free: 8 for all created, k for "k created then refused", null for a mask a real reservoir does not reproduce. The number of tries is the vector's journal.</summary>
    private static int? FreeCells(WaterTome1Vectors.Vector v)
    {
        var tries = v.Journal.Count;
        if (v.EffectMask is not { } mask)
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

    private static PickupHost NewHost()
    {
        var host = new PickupHost { Stage = new EffectStage() };
        host.Stage.Load(Bank);
        return host;
    }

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

    private static string Show(EffectSlot s) => $"{s.TargetMapTable}|{s.TargetEffect}|{s.TargetAnimation}|{s.X}|{s.Y}|{s.Z}|{s.ForceX}|{s.ForceY}|{s.ForceZ}";

    [Fact]
    public void H1_TheFullHeal_TheVectorsOfTheOracleAReservoirReproduces_AreReplayed_TheLifeTheRingsAsASetTheirForcesAndTheGenerator()
    {
        var all = WaterTome1Vectors.HealFull();
        var vectors = all.Where(v => !v.BinaryOnly).ToList();
        Assert.Equal(1785, all.Count);
        Assert.Equal(1190, vectors.Count);
        Assert.All(vectors, v => Assert.True(v.A0IsHero));
        Assert.All(vectors, v => Assert.Equal(8, v.Journal.Count)); // eight rings tried, whatever the mask.

        var failures = new List<string>();
        var perFree = new SortedDictionary<int, int>();
        var skipped = 0;
        foreach (var v in vectors)
        {
            if (FreeCells(v) is not { } free)
            {
                skipped++;
                continue;
            }

            perFree[free] = perFree.GetValueOrDefault(free) + 1;
            var host = NewHost();
            var played = new Sounds();
            host.Sound = played;
            var state = new GameState();
            var hp = v.ReadInt(FireTome1Vectors.EntityBase + 0x14);
            var hero = new EntityScriptProxy
            {
                Hp = hp,
                HpMax = v.ReadInt(FireTome1Vectors.EntityBase + 0x18),
                PosX = v.ReadInt(FireTome1Vectors.EntityBase + 0x114),
                PosY = v.ReadInt(FireTome1Vectors.EntityBase + 0x118),
                PosZ = v.ReadInt(FireTome1Vectors.EntityBase + 0x11C) - 1, // the DLL's Z is the binary's minus 1.
                LifePulledFromStats = true,
            };
            host.Hero = hero;
            PoseReservoir(host.Stage!.Reservoir, free);
            var before = host.Stage.Reservoir.ActiveSlots.Select(s => s.Index).ToHashSet();
            var seed = v.Read(FireTome1Vectors.GeneratorWord) ? (ulong)(uint)v.ReadWord(FireTome1Vectors.GeneratorWord) : SentinelSeed;
            GameRandom.RandomSeed = seed;

            HeroHeals.LargePotion(host, state, hero);
            host.Stage.RunFrame(0, Array.Empty<bool>());

            var made = host.Stage.Reservoir.ActiveSlots.Where(s => !before.Contains(s.Index)).ToList();
            var problems = new List<string>();
            var hpWord = FireTome1Vectors.EntityBase + 0x14;
            var wantHp = v.Wrote(hpWord) ? v.WroteInt(hpWord) : hp;
            if (hero.Hp != wantHp)
            {
                problems.Add($"hp {hero.Hp} want {wantHp}");
            }

            var wantSeed = v.Wrote(FireTome1Vectors.GeneratorWord) ? (uint)v.WroteWord(FireTome1Vectors.GeneratorWord) : (uint)seed;
            if (unchecked((uint)GameRandom.RandomSeed) != wantSeed)
            {
                problems.Add($"seed {unchecked((uint)GameRandom.RandomSeed):X} want {wantSeed:X}");
            }

            if (played.Played.Count > 0)
            {
                problems.Add($"sounds [{string.Join(",", played.Played)}]");
            }

            // The creations the mask lets through are the first `free` of the journal; the ring i is shifted by the table at 4i and flies in the direction (8 + 4i) & 31.
            if (made.Count != free)
            {
                problems.Add($"created {made.Count} want {free}");
            }
            else
            {
                var want = new List<string>();
                for (var i = 0; i < free; i++)
                {
                    var a = v.Journal[i].Arguments; // CreateEffectEntity(0, 14, animation, X, Y, Z): the global table, the effect 14, the raw position in the binary's frame.
                    var fly = (2 + i) & 7;
                    want.Add($"{a[0] != 0}|{a[1]}|{a[2]}|{unchecked((int)a[3]) + (Tx[i] << 11)}|{unchecked((int)a[4]) + (Ty[i] << 11)}|{unchecked((int)a[5])}|{Tx[fly] * 448}|{Ty[fly] * 448}|{0x30000}");
                }

                var got = made.Select(Show).Order(StringComparer.Ordinal).ToList();
                if (!want.Order(StringComparer.Ordinal).SequenceEqual(got))
                {
                    problems.Add($"rings got [{string.Join(" ; ", got.Take(3))}...] want [{string.Join(" ; ", want.Order(StringComparer.Ordinal).Take(3))}...]");
                }

                if (free > 0)
                {
                    var last = free - 1;
                    var fly = (2 + last) & 7;
                    var forces = (v.WroteInt(WaterTome1Vectors.EffectForceX), v.WroteInt(WaterTome1Vectors.EffectForceY), v.WroteInt(WaterTome1Vectors.EffectForceZ));
                    if (forces != (Tx[fly] * 448, Ty[fly] * 448, 0x30000))
                    {
                        problems.Add($"forces of the last ring written by the vector {forces}");
                    }
                }
            }

            if (problems.Count > 0)
            {
                failures.Add($"vector {v.Id}: {string.Join("; ", problems)}");
            }
        }

        Assert.True(failures.Count == 0, failures.Count + " vector(s) differ:\n" + string.Join("\n", failures.Take(10)));

        // Both sides of every front are in the sample (counted on the files, T0 P13): all created, and 0 to 7 cells, 70 each; the masks of a refused-then-accepted creation are skipped (280).
        Assert.Equal(Enumerable.Range(0, 9).ToArray(), perFree.Keys.ToArray());
        Assert.All(perFree.Where(p => p.Key < 8), p => Assert.Equal(70, p.Value));
        Assert.Equal(350, perFree[8]);
        Assert.Equal(910, perFree.Values.Sum());
        Assert.Equal(280, skipped);
    }

    [Theory]
    [InlineData(4, 12)]
    [InlineData(12, 12)]
    [InlineData(1, 1)]
    [InlineData(13, 12)]
    [InlineData(1, 40)]
    [InlineData(11, 12)]
    public void H1_TheLife_GoesToTheMaximum_EvenFullAndEvenAboveIt_NotByAnAmount(int hp, int hpMax)
    {
        var host = NewHost();
        var hero = new EntityScriptProxy { Hp = hp, HpMax = hpMax, LifePulledFromStats = true };
        host.Hero = hero;

        HeroHeals.LargePotion(host, new GameState(), hero);

        Assert.Equal(hpMax, hero.Hp); // 13/12 becomes 12: PV = PV max, not max(PV, PV max).
    }

    [Fact]
    public void H1_TheFullHeal_QueuesEightRingsOfTheEffect14AtTheHerosFeetShiftedByTheTable_PlaysNoSound_DrawsNoNumber_OnceTheStagePlaysItsFile()
    {
        var host = NewHost();
        var played = new Sounds();
        host.Sound = played;
        var hero = new EntityScriptProxy { Hp = 4, HpMax = 12, PosX = 100 << 16, PosY = 90 << 16, PosZ = 5, LifePulledFromStats = true };
        host.Hero = hero;
        const ulong seed = 0x13579BDF;
        GameRandom.RandomSeed = seed;
        var before = host.Stage!.Reservoir.ActiveSlots.Select(s => s.Index).ToHashSet();

        HeroHeals.LargePotion(host, new GameState(), hero);
        Assert.Equal(unchecked((uint)seed), unchecked((uint)GameRandom.RandomSeed)); // nothing is drawn before the stage plays its file.
        host.Stage.RunFrame(0, Array.Empty<bool>());

        var made = host.Stage.Reservoir.ActiveSlots.Where(s => !before.Contains(s.Index)).ToList();
        Assert.Equal(8, made.Count);
        Assert.All(made, s => Assert.Equal((14, 0), (s.TargetEffect, s.TargetAnimation))); // the animation 0, not the 2 of the crystal.
        var places = made.Select(s => (s.X, s.Y, s.Z)).Order().ToList();
        var wanted = Enumerable.Range(0, 8).Select(i => ((100 << 16) + (Tx[i] << 11), (90 << 16) + (Ty[i] << 11), 6 + 0x80000)).Order().ToList();
        Assert.Equal(wanted, places);
        Assert.Equal(8, made.Select(s => (s.ForceX, s.ForceY)).Distinct().Count());
        Assert.All(made, s => Assert.Equal(0x30000, s.ForceZ));
        Assert.Empty(played.Played);
        Assert.Equal(unchecked((uint)seed), unchecked((uint)GameRandom.RandomSeed)); // the stage played its file: the rings draw nothing.
    }
}
