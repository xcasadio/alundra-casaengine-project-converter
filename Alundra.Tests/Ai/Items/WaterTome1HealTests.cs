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
/// E20.h4f1 T1, phase A1, test (h1) (docs/plan-e20-heros.md section 1.31.9, D-H4F1-6, D-H4F1-12 (3)): the heal of the water tome 1, <c>0x80032F84</c>, which is <see cref="HeroHeals.LargeHeart"/> since E20.e0c (it is not rewritten here), against the 504 vectors of the oracle of the slice
/// (<c>e20-h4f1/disc/vec/vec_heal_water_80032F84.json</c>: 336 not flagged <c>binary_only</c>, 168 of them with a mask of creations that a real reservoir reproduces). The reservoir is prepared by the mask of the vector (the bit i is for the i-th creation tried): all created (the ordinary reservoir), or k created then refused (a reservoir full but k cells,
/// <c>0</c> and <c>0b0001</c> included); every other mask (<c>0b0101</c>, <c>0b1010</c>, <c>0b1000</c>: a creation refused, then one accepted) is <c>binary_only</c>, a real reservoir not doing that. The file of <c>EffectStage</c> is played before the comparison (<c>LargeHeart</c> passes through <c>Emit</c>) and the sparks are read in
/// <see cref="EffectReservoir.ActiveSlots"/> (<c>CreateHealSpark</c> has no hook). What is compared, from the vector's own <c>writes</c>: the life of the hero, the effects created (animation, position, and the forces of the last one: the vectors keep the last value written at the stub's words), the low 32 bits of the generator. The heal plays no sound (P24).
/// A difference here would be a defect of E20.e0c: stop and question.
/// </summary>
[Collection(RandomStaticStateCollection.Name)]
public sealed class WaterTome1HealTests : IDisposable
{
    private static readonly EffectBank Bank = EffectGolden.BankOf(SaveGameDirectorTestSupport.FindProjectRoot(), 476);

    private const ulong SentinelSeed = 0x5EED5EEDu;

    public WaterTome1HealTests()
    {
        GameRandom.Reset();
        GameState.Instance.ResetForTests();
    }

    public void Dispose()
    {
        GameRandom.Reset();
        GameState.Instance.ResetForTests();
    }

    /// <summary>The cells of the reservoir the mask leaves free: 4 for all created, k for "k created then refused", null for a mask a real reservoir does not reproduce. The number of tries is the vector's journal.</summary>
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

    [Fact]
    public void H1_TheHeal_FiveHundredAndFourVectorsOfTheOracle_TheOnesAMaskOfARealReservoirReproduces_AreReplayed_TheLifeTheFourSparksTheirForcesAndTheGenerator()
    {
        var all = WaterTome1Vectors.Heal();
        var vectors = all.Where(v => !v.BinaryOnly).ToList();
        Assert.Equal(504, all.Count);
        Assert.Equal(336, vectors.Count);
        Assert.All(vectors, v => Assert.True(v.A0IsHero));
        Assert.All(vectors, v => Assert.Equal(4, v.Journal.Count)); // four sparks tried, whatever the mask.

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

            HeroHeals.LargeHeart(host, state, hero);
            host.Stage.RunFrame(0, Array.Empty<bool>());

            var made = host.Stage.Reservoir.ActiveSlots.Where(s => !before.Contains(s.Index)).OrderBy(s => s.Index).ToList();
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

            // The creations the mask lets through are the first `free` of the journal, in order.
            if (made.Count != free)
            {
                problems.Add($"created {made.Count} want {free}");
            }
            else
            {
                for (var i = 0; i < free; i++)
                {
                    var a = v.Journal[i].Arguments; // CreateEffectEntity(0, 14, animation, X, Y, Z): the global table, the effect 14, the raw position in the binary's frame.
                    var want = new[] { (int)a[1], (int)a[2], unchecked((int)a[3]), unchecked((int)a[4]), unchecked((int)a[5]) };
                    var got = new[] { made[i].TargetEffect, made[i].TargetAnimation, made[i].X, made[i].Y, made[i].Z };
                    if (!want.SequenceEqual(got) || made[i].TargetMapTable != (a[0] != 0))
                    {
                        problems.Add($"effect {i} got ({string.Join(",", got)}) want ({string.Join(",", want)})");
                        break;
                    }
                }

                if (free > 0)
                {
                    var last = made[^1];
                    var forces = (last.ForceX, last.ForceY, last.ForceZ);
                    var wantForces = (v.WroteInt(WaterTome1Vectors.EffectForceX), v.WroteInt(WaterTome1Vectors.EffectForceY), v.WroteInt(WaterTome1Vectors.EffectForceZ));
                    if (forces != wantForces)
                    {
                        problems.Add($"forces of the last {forces} want {wantForces}");
                    }
                }
            }

            if (problems.Count > 0)
            {
                failures.Add($"vector {v.Id}: {string.Join("; ", problems)}");
            }
        }

        Assert.True(failures.Count == 0, failures.Count + " vector(s) differ:\n" + string.Join("\n", failures.Take(10)));

        // Both sides of every front are in the sample (counted on the files, T0): all created, one cell, none; the masks of a refused-then-accepted creation are skipped.
        Assert.Equal(new[] { 0, 1, 4 }, perFree.Keys.ToArray());
        Assert.All(perFree.Values, n => Assert.Equal(56, n));
        Assert.Equal(168, skipped);
    }

    [Theory]
    [InlineData(4, 12, 10)] // the key: 4 + max(5, 6).
    [InlineData(11, 12, 12)] // capped by the maximum.
    [InlineData(1, 40, 21)] // 1 + max(5, 20).
    [InlineData(1, 8, 6)] // 1 + max(5, 4): the floor of 5.
    public void H1_TheLife_IsRaisedByMax5AndHalfTheMaximum_CappedByTheMaximum(int hp, int hpMax, int expected)
    {
        var host = NewHost();
        var hero = new EntityScriptProxy { Hp = hp, HpMax = hpMax, LifePulledFromStats = true };
        host.Hero = hero;

        HeroHeals.LargeHeart(host, new GameState(), hero);

        Assert.Equal(expected, hero.Hp);
    }

    [Fact]
    public void H1_TheHeal_QueuesFourSparksOfTheEffect14AtTheHeroAndPlaysNoSound_TheGeneratorMovesEightTimes_OnceTheStagePlaysItsFile()
    {
        var host = NewHost();
        var sounds = new Sounds();
        host.Sound = sounds;
        var hero = new EntityScriptProxy { Hp = 4, HpMax = 12, PosX = 100 << 16, PosY = 90 << 16, PosZ = 5, LifePulledFromStats = true };
        host.Hero = hero;
        const ulong seed = 0x13579BDF;
        GameRandom.RandomSeed = seed;
        var before = host.Stage!.Reservoir.ActiveSlots.Select(s => s.Index).ToHashSet();

        HeroHeals.LargeHeart(host, new GameState(), hero);
        Assert.Equal(unchecked((uint)seed), unchecked((uint)GameRandom.RandomSeed)); // nothing is drawn before the stage plays its file.
        host.Stage.RunFrame(0, Array.Empty<bool>());

        var made = host.Stage.Reservoir.ActiveSlots.Where(s => !before.Contains(s.Index)).ToList();
        Assert.Equal(4, made.Count);
        Assert.All(made, s => Assert.Equal((14, 0, 100 << 16, 90 << 16, 6 + 0x100000), (s.TargetEffect, s.TargetAnimation, s.X, s.Y, s.Z)));
        Assert.Empty(sounds.Played); // the sound 0x31 is played by the pilot (D-H4F1-6), not by the heal.
        var after = unchecked((uint)GameRandom.RandomSeed);
        GameRandom.RandomSeed = seed;
        var steps = 0;
        while (steps < 100 && unchecked((uint)GameRandom.RandomSeed) != after)
        {
            steps++;
            GameRandom.Next();
        }

        Assert.Equal(8, steps); // two numbers per spark created.
    }
}
