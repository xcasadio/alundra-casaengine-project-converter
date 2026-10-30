#nullable enable
using System;
using System.Collections.Generic;
using System.Linq;
using Alundra.Entities;
using Alundra.Hero;
using Alundra.Rendering.Effects;
using Alundra.Rng;
using Alundra.Session;
using Alundra.Tests.Rendering.Effects;
using Alundra.Tests.Rng;
using Alundra.Tests.Support;
using Xunit;

namespace Alundra.Tests.Hero;

/// <summary>
/// E20.h1 T1 (docs/plan-e20-heros.md section 1.30.5, D-H1-7): the vectors of the real code of <c>ALUN_CD.EXE</c> (France), replayed on the DLL by the adapter addresses to members of the annex README. (v1) one test per heal (six: the herb, the water 1, the small
/// potion, the large potion, the extract, the brew): <see cref="HeroHeals"/> exists since E20.e0c, so these are GUARDS, green before and after the code of h1, each killed by a mutant of T3. (v2) one test per start (five): <see cref="InstantItems"/>, red on the
/// skeleton. Both replay "the vectors minus the binary-only ones" (<see cref="InstantItemsVectors"/>: the size of the inventory table, another entity than the hero) in full, and the pool_nonprefix ones (a pool that answers a creation after a refusal, unreachable by a reservoir) on what does not depend on the pool (life, magic, count, sounds, answer; not the effects nor the generator), and pin both numbers, so that a classification
/// that drifts cannot empty a test. What is compared, from the vector's own <c>writes</c>: the life of the entity, the magic of the stats, the count of the item, the low 32 bits of the generator, the effects created (animation, position, forces) and, for a start, the
/// sounds in order and the answer 1.
/// </summary>
[Collection(RandomStaticStateCollection.Name)]
public sealed class InstantItemsVectorTests : IDisposable
{
    private static readonly EffectBank Bank = EffectGolden.BankOf(SaveGameDirectorTestSupport.FindProjectRoot(), 476);

    public InstantItemsVectorTests()
    {
        GameRandom.Reset();
        GameState.Instance.ResetForTests();
    }

    public void Dispose()
    {
        GameRandom.Reset();
        GameState.Instance.ResetForTests();
    }

    private static long Hp(long v) => unchecked((int)v);

    private static long[] Wanted(InstantItemsVectors.Vector v, int index)
    {
        var call = v.ObtainedCalls[index];
        var pointer = v.ObtainedPointers[index];
        long Field(int offset, long fallback) => v.Written(pointer + offset, 4, fallback);
        return new[] { call[2], Field(0x3C, call[3]), Field(0x40, call[4]), Field(0x44, call[5]), Field(0x54, 0), Field(0x58, 0), Field(0x5C, 0) };
    }

    private static List<string> CompareEffects(InstantItemsVectors.Vector v, IReadOnlyList<EffectSlot> made)
    {
        var problems = new List<string>();
        var count = v.ObtainedCalls.Count;
        if (made.Count != count)
        {
            problems.Add($"created {made.Count} want {count}");
            return problems;
        }

        for (var i = 0; i < count; i++)
        {
            var want = Wanted(v, i).Select(x => unchecked((int)x)).ToArray();
            var got = new[] { made[i].TargetAnimation, made[i].X, made[i].Y, made[i].Z, made[i].ForceX, made[i].ForceY, made[i].ForceZ };
            if (!want.SequenceEqual(got))
            {
                problems.Add($"effect {i} got ({string.Join(",", got)}) want ({string.Join(",", want)})");
                break;
            }
        }

        return problems;
    }

    /// <summary>The pool of the vector: the binary's hook answered a prefix of creations, so only as many creations succeed as it obtained; the reservoir is filled up to leave that many.</summary>
    private static void PosePool(EffectReservoir reservoir, InstantItemsVectors.Vector v)
    {
        foreach (var slot in reservoir.ActiveSlots.ToList())
        {
            reservoir.Free(slot);
        }

        if (v.CreateStub.Length == 0)
        {
            return;
        }

        var free = v.Obtained.Count(x => x);
        while (reservoir.ActiveCount < EffectReservoir.SlotCount - free)
        {
            Assert.NotNull(reservoir.Create(false, 14, 0, 0, 0, 0));
        }
    }

    // ---- (v1) the six heals ----

    private static void ReplayHeal(string tag, int expectedReplayed, int expectedPartial, Action<PickupHost, GameState, EntityScriptProxy> body)
    {
        var failures = new List<string>();
        var played = 0;
        var partial = 0;
        foreach (var v in InstantItemsVectors.Load(tag))
        {
            var cls = v.ClassOf(heal: true);
            if (cls != InstantItemsVectors.Replayable && cls != InstantItemsVectors.PoolNonPrefix)
            {
                continue;
            }

            // A pool_nonprefix vector (a creation answered after a refusal, unreachable by a reservoir) is compared on what does not depend on the pool: life and magic (D-H1-7 amendment F1).
            var poolFree = cls == InstantItemsVectors.PoolNonPrefix;
            if (poolFree)
            {
                partial++;
            }
            else
            {
                played++;
            }

            var host = new PickupHost { Stage = new EffectStage() };
            host.Stage.Load(Bank);
            var state = new GameState();
            var hp = unchecked((int)v.Read(InstantItemsVectors.HeroBase + 0x14, 4));
            var hero = new EntityScriptProxy
            {
                Hp = hp,
                HpMax = unchecked((int)v.Read(InstantItemsVectors.HeroBase + 0x18, 4)),
                PosX = unchecked((int)v.Read(InstantItemsVectors.HeroBase + 0x114, 4)),
                PosY = unchecked((int)v.Read(InstantItemsVectors.HeroBase + 0x118, 4)),
                PosZ = unchecked((int)v.Read(InstantItemsVectors.HeroBase + 0x11C, 4) - 1),
                LifePulledFromStats = true,
            };
            state.PlayerStats.Mp = (short)v.Read(InstantItemsVectors.StatsBase + 4, 2);
            state.PlayerStats.MpMax = (short)v.Read(InstantItemsVectors.StatsBase + 6, 2);
            host.Hero = hero;
            PosePool(host.Stage.Reservoir, v);
            var before = host.Stage.Reservoir.ActiveSlots.Select(s => s.Index).ToHashSet();
            GameRandom.RandomSeed = unchecked((uint)v.Read(InstantItemsVectors.GeneratorWord, 4));

            body(host, state, hero);
            host.Stage.RunFrame(0, Array.Empty<bool>());

            var made = host.Stage.Reservoir.ActiveSlots.Where(s => !before.Contains(s.Index)).OrderBy(s => s.Index).ToList();
            var problems = new List<string>();
            var wantHp = unchecked((int)v.Written(InstantItemsVectors.HeroBase + 0x14, 4, hp));
            if (hero.Hp != wantHp)
            {
                problems.Add($"hp {hero.Hp} want {wantHp}");
            }

            var wantMp = (short)v.Written(InstantItemsVectors.StatsBase + 4, 2, v.Read(InstantItemsVectors.StatsBase + 4, 2));
            if (state.PlayerStats.Mp != wantMp)
            {
                problems.Add($"mp {state.PlayerStats.Mp} want {wantMp}");
            }

            if (!poolFree)
            {
                var wantSeed = unchecked((uint)v.Written(InstantItemsVectors.GeneratorWord, 4, v.Read(InstantItemsVectors.GeneratorWord, 4)));
                if (unchecked((uint)GameRandom.RandomSeed) != wantSeed)
                {
                    problems.Add($"seed {unchecked((uint)GameRandom.RandomSeed)} want {wantSeed}");
                }

                problems.AddRange(CompareEffects(v, made));
            }

            if (problems.Count > 0)
            {
                failures.Add($"vector {v.Id} ({v.Label}): {string.Join("; ", problems)}");
            }
        }

        Assert.Equal(expectedReplayed, played);
        Assert.Equal(expectedPartial, partial);
        Assert.True(failures.Count == 0, failures.Count + " vector(s) differ:\n" + string.Join("\n", failures.Take(10)));
    }

    [Fact]
    public void V1_Herb_ReplaysTheVectorsOfTheBinary()
        => ReplayHeal("80032E50", 298, 0, (h, s, e) => HeroHeals.Herb(h, s, e));

    [Fact]
    public void V1_LargeHeart_TheWater1_ReplaysTheVectorsOfTheBinary()
        => ReplayHeal("80032F84", 159, 139, (h, s, e) => HeroHeals.LargeHeart(h, s, e));

    [Fact]
    public void V1_SmallPotion_ReplaysTheVectorsOfTheBinary()
        => ReplayHeal("800330FC", 163, 135, (h, s, e) => HeroHeals.SmallPotion(h, s, e));

    [Fact]
    public void V1_LargePotion_ReplaysTheVectorsOfTheBinary()
        => ReplayHeal("80033274", 138, 160, (h, s, e) => HeroHeals.LargePotion(h, s, e));

    [Fact]
    public void V1_LargeCrystal_TheExtract_ReplaysTheVectorsOfTheBinary()
        => ReplayHeal("800336F0", 137, 161, (h, s, e) => HeroHeals.LargeCrystal(h, s, e));

    [Fact]
    public void V1_Brew_ReplaysTheVectorsOfTheBinary()
        => ReplayHeal("80033A2C", 137, 161, (h, s, e) => HeroHeals.Brew(h, s, e));

    // ---- (v2) the five starts ----

    private static void ReplayStart(string tag, int expectedReplayed, int expectedPartial, Func<EntityScriptProxy, uint, int> start)
    {
        using var bench = new InstantItemsBench("v2-" + tag);
        var failures = new List<string>();
        var played = 0;
        var partial = 0;
        var stats = InstantItemsBench.Stats;
        var hero = bench.Hero;
        foreach (var v in InstantItemsVectors.Load(tag))
        {
            var cls = v.ClassOf(heal: false);
            if (cls != InstantItemsVectors.Replayable && cls != InstantItemsVectors.PoolNonPrefix)
            {
                continue;
            }

            // A pool_nonprefix vector is compared on what does not depend on the pool: answer, life, magic, count, sounds (D-H1-7 amendment F1).
            var poolFree = cls == InstantItemsVectors.PoolNonPrefix;
            if (poolFree)
            {
                partial++;
            }
            else
            {
                played++;
            }

            var item = unchecked((int)(uint)v.Args[0]);
            var inTable = item >= 0 && item < PlayerManager.ItemsCount;
            var count0 = (short)v.Read(InstantItemsVectors.InventoryBase + (4L * item) + 2, 2);
            var hp = unchecked((int)v.Read(InstantItemsVectors.HeroBase + 0x14, 4));
            hero.Hp = hp;
            hero.HpMax = unchecked((int)v.Read(InstantItemsVectors.HeroBase + 0x18, 4));
            hero.PosX = unchecked((int)v.Read(InstantItemsVectors.HeroBase + 0x114, 4));
            hero.PosY = unchecked((int)v.Read(InstantItemsVectors.HeroBase + 0x118, 4));
            hero.PosZ = unchecked((int)v.Read(InstantItemsVectors.HeroBase + 0x11C, 4) - 1);
            stats.Mp = (short)v.Read(InstantItemsVectors.StatsBase + 4, 2);
            stats.MpMax = (short)v.Read(InstantItemsVectors.StatsBase + 6, 2);
            if (inTable)
            {
                InstantItemsBench.State.NumberOfItems[(item * 2) + 1] = count0;
            }

            PosePool(bench.Reservoir, v);
            var before = bench.Snapshot();
            bench.Sounds.Requests.Clear();
            GameRandom.RandomSeed = unchecked((uint)v.Read(InstantItemsVectors.GeneratorWord, 4));

            var answer = start(hero, unchecked((uint)item));
            bench.Apply();

            var problems = new List<string>();
            if (answer != 1)
            {
                problems.Add($"answer {answer}");
            }

            var wantHp = unchecked((int)v.Written(InstantItemsVectors.HeroBase + 0x14, 4, hp));
            if (hero.Hp != wantHp)
            {
                problems.Add($"hp {hero.Hp} want {wantHp}");
            }

            var wantMp = (short)v.Written(InstantItemsVectors.StatsBase + 4, 2, v.Read(InstantItemsVectors.StatsBase + 4, 2));
            if (stats.Mp != wantMp)
            {
                problems.Add($"mp {stats.Mp} want {wantMp}");
            }

            if (inTable)
            {
                var wantCount = (short)v.Written(InstantItemsVectors.InventoryBase + (4L * item) + 2, 2, count0);
                var gotCount = InstantItemsBench.State.NumberOfItems[(item * 2) + 1];
                if (gotCount != wantCount)
                {
                    problems.Add($"count {gotCount} want {wantCount}");
                }
            }

            if (!poolFree)
            {
                var wantSeed = unchecked((uint)v.Written(InstantItemsVectors.GeneratorWord, 4, v.Read(InstantItemsVectors.GeneratorWord, 4)));
                if (unchecked((uint)GameRandom.RandomSeed) != wantSeed)
                {
                    problems.Add($"seed {unchecked((uint)GameRandom.RandomSeed)} want {wantSeed}");
                }
            }

            if (!bench.Sounds.Requests.SequenceEqual(v.Sounds))
            {
                problems.Add($"sounds [{string.Join(",", bench.Sounds.Requests)}] want [{string.Join(",", v.Sounds)}]");
            }

            if (!poolFree)
            {
                problems.AddRange(CompareEffects(v, bench.Created(before)));
            }

            if (problems.Count > 0)
            {
                failures.Add($"vector {v.Id} ({v.Label}): {string.Join("; ", problems)}");
            }
        }

        Assert.Equal(expectedReplayed, played);
        Assert.True(failures.Count == 0, failures.Count + " vector(s) differ:\n" + string.Join("\n", failures.Take(10)));
    }

    [Fact]
    public void V2_StartHerb_ReplaysTheVectorsOfTheBinary()
        => ReplayStart("80034680", 72, 0, InstantItems.StartHerb);

    [Fact]
    public void V2_StartLargePotion_ReplaysTheVectorsOfTheBinary()
        => ReplayStart("800346F0", 58, 14, InstantItems.StartLargePotion);

    [Fact]
    public void V2_StartLargeCrystal_TheExtract_ReplaysTheVectorsOfTheBinary()
        => ReplayStart("80034760", 37, 7, InstantItems.StartLargeCrystal);

    [Fact]
    public void V2_StartBrew_ReplaysTheVectorsOfTheBinary()
        => ReplayStart("800347D4", 114, 72, InstantItems.StartBrew);

    [Fact]
    public void V2_StartSmallPotion_ReplaysTheVectorsOfTheBinary()
        => ReplayStart("80034870", 56, 16, InstantItems.StartSmallPotion);

    /// <summary>The classes of the binary-only vectors are the ones T0 counted (the annex <c>t0/vector_classes.tsv</c>), so that a drift of the classification shows.</summary>
    [Fact]
    public void TheBinaryOnlyVectors_AreTheOnesOfT0_ByClass()
    {
        var expected = new (string Tag, bool Heal, int Table, int A0, int Pool, int Total)[]
        {
            ("80034680", false, 3, 0, 0, 75), ("800346F0", false, 3, 0, 14, 75), ("80034760", false, 3, 0, 7, 47), ("800347D4", false, 3, 0, 72, 189), ("80034870", false, 3, 0, 16, 75),
            ("80032E50", true, 0, 3, 0, 301), ("80032F84", true, 0, 3, 139, 301), ("800330FC", true, 0, 3, 135, 301), ("80033274", true, 0, 3, 160, 301), ("800336F0", true, 0, 3, 161, 301), ("80033A2C", true, 0, 3, 161, 301),
        };
        foreach (var (tag, heal, table, a0, pool, total) in expected)
        {
            var vectors = InstantItemsVectors.Load(tag);
            Assert.Equal(total, vectors.Count);
            Assert.Equal(table, vectors.Count(v => v.ClassOf(heal) == InstantItemsVectors.TableSize));
            Assert.Equal(a0, vectors.Count(v => v.ClassOf(heal) == InstantItemsVectors.A0NotHero));
            Assert.Equal(pool, vectors.Count(v => v.ClassOf(heal) == InstantItemsVectors.PoolNonPrefix));
        }
    }
}
