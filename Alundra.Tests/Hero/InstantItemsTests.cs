#nullable enable
using System;
using System.Collections.Generic;
using System.Linq;
using Alundra.Audio;
using Alundra.Entities;
using Alundra.Hero;
using Alundra.Rendering.Effects;
using Alundra.Rng;
using Alundra.Session;
using Alundra.Tests.Rng;
using Alundra.UI.Hud;
using Xunit;

namespace Alundra.Tests.Hero;

/// <summary>
/// E20.h1 T1 (docs/plan-e20-heros.md section 1.30.5): the starts of the five instant items, called DIRECTLY (never by the table of h0a) on the real world of map 14 (<see cref="InstantItemsBench"/>). Each "without effect" is next to a positive. The amounts are computed
/// by hand from the facts of the annex (<c>disc/report.md</c> section 1): the herb <c>min(max, hp + max(5, max / 4))</c>, the small potion <c>min(max, hp + max(10, max / 2))</c>, the large potion the maximum; the extract the magic to its maximum; the brew both. A
/// success is: the heal, then the sound (the herb 49, the large potion 50, the extract 48, the brew 48, the small potion 49), then one item less; the item is never in use and stays equipped at zero copies. A refusal is the sound 3 alone, nothing consumed.
/// (r-nu) the life is read on the ENTITY with no fall back on the stats (D-H1-2); (r-hud) the HUD is not snapped; (r-ordre) the sound is heard after the heal and before the count drops (the critique C-7); (e1) and (e2) the effects; (g1) the draws.
/// The (r) tests observe neither the effects nor the generator.
/// </summary>
[Collection(RandomStaticStateCollection.Name)]
public sealed class InstantItemsTests : IDisposable
{
    private const int Herb = InstantItemsBench.HerbItem;
    private const int LargePotion = InstantItemsBench.LargePotionItem;
    private const int LargeCrystal = InstantItemsBench.LargeCrystalItem;
    private const int Brew = InstantItemsBench.BrewItem;
    private const int SmallPotion = InstantItemsBench.SmallPotionItem;

    private const int RefusalSound = 3;

    public InstantItemsTests()
    {
        GameRandom.Reset();
        GameState.Instance.ResetForTests();
    }

    public void Dispose()
    {
        GameRandom.Reset();
        GameState.Instance.ResetForTests();
    }

    private static int SoundOf(int item) => item switch
    {
        Herb => 49,
        LargePotion => 50,
        LargeCrystal => 48,
        Brew => 48,
        SmallPotion => 49,
        _ => throw new ArgumentOutOfRangeException(nameof(item)),
    };

    /// <summary>Poses the item (<paramref name="count"/> copies, equipped) and the life of the entity and magic of the stats, clears the sounds, and returns the answer of the start.</summary>
    private static int Drink(InstantItemsBench bench, int item, int hp, int hpMax, int mp, int mpMax, int count = 1)
    {
        bench.Pose(hp, hpMax, mp, mpMax);
        InstantItemsBench.SetCount(item, count);
        PlayerManager.SetCurrentItemId(GameState.Instance, (uint)item);
        bench.Sounds.Requests.Clear();
        var answer = bench.Start(item);
        Assert.Equal(1, answer);
        return answer;
    }

    private static void AssertSuccess(InstantItemsBench bench, int item, int count, string at)
    {
        Assert.True(bench.Sounds.Requests.SequenceEqual(new[] { SoundOf(item) }), $"{at}: sounds [{string.Join(",", bench.Sounds.Requests)}] want [{SoundOf(item)}]");
        Assert.True(InstantItemsBench.CountOf(item) == count - 1, $"{at}: count {InstantItemsBench.CountOf(item)} want {count - 1}");
        Assert.Equal(0u, bench.Hero.ItemInUse);
        Assert.Equal(0, bench.Hero.ItemUsePhase);
        Assert.Equal(0, bench.Hero.ItemUseCounter);
        Assert.Equal((short)item, InstantItemsBench.Stats.ItemId);
    }

    private static void AssertRefusal(InstantItemsBench bench, int item, int count, int hp, int hpMax, int mp, string at)
    {
        Assert.True(bench.Sounds.Requests.SequenceEqual(new[] { RefusalSound }), $"{at}: sounds [{string.Join(",", bench.Sounds.Requests)}] want [{RefusalSound}]");
        Assert.True(InstantItemsBench.CountOf(item) == count, $"{at}: count {InstantItemsBench.CountOf(item)} want {count}");
        Assert.True(bench.Hero.Hp == hp && bench.Hero.HpMax == hpMax, $"{at}: life {bench.Hero.Hp}/{bench.Hero.HpMax} want {hp}/{hpMax}");
        Assert.True(InstantItemsBench.Stats.Mp == mp, $"{at}: magic {InstantItemsBench.Stats.Mp} want {mp}");
        Assert.Equal(0u, bench.Hero.ItemInUse);
    }

    // ---- (r-X+) the positives, amounts computed by hand ----

    [Fact]
    public void RHerbPlus_HealsMaxOfFiveAndAQuarter_UpToTheMaximum_PlaysTheSound49_AndConsumesOne()
    {
        using var bench = new InstantItemsBench("r-herb-plus");
        // (max, from, expected): max(5, max / 4) is 5 for 10, 19, 20, 23, then 6 for 24 and 25, 10 for 40, 12 for 50.
        var rows = new (int Max, int From, int Expected)[]
        {
            (10, 9, 10), (10, 3, 8), (19, 18, 19), (19, 3, 8), (20, 19, 20), (20, 3, 8), (23, 22, 23), (23, 3, 8), (24, 23, 24), (24, 3, 9), (25, 24, 25), (25, 3, 9), (40, 39, 40), (40, 3, 13), (50, 49, 50), (50, 3, 15),
        };
        foreach (var (max, from, expected) in rows)
        {
            Drink(bench, Herb, from, max, 4, 4, count: 3);
            Assert.True(bench.Hero.Hp == expected, $"herb {from}/{max}: life {bench.Hero.Hp} want {expected}");
            Assert.Equal(max, bench.Hero.HpMax);
            Assert.Equal(4, InstantItemsBench.Stats.Mp);
            AssertSuccess(bench, Herb, 3, $"herb {from}/{max}");
        }
    }

    [Fact]
    public void RLargePotionPlus_FillsTheLife_PlaysTheSound50_AndConsumesOne()
    {
        using var bench = new InstantItemsBench("r-lpotion-plus");
        foreach (var (max, from) in new[] { (10, 3), (10, 9), (19, 3), (24, 1), (30, 29) })
        {
            Drink(bench, LargePotion, from, max, 4, 4);
            Assert.True(bench.Hero.Hp == max, $"large potion {from}/{max}: life {bench.Hero.Hp}");
            Assert.Equal(4, InstantItemsBench.Stats.Mp);
            AssertSuccess(bench, LargePotion, 1, $"large potion {from}/{max}");
        }
    }

    [Fact]
    public void RExtractPlus_FillsTheMagic_PlaysTheSound48_AndConsumesOne()
    {
        using var bench = new InstantItemsBench("r-extract-plus");
        foreach (var (mpMax, from) in new[] { (4, 0), (4, 1), (4, 3), (3, 1), (3, 2) })
        {
            Drink(bench, LargeCrystal, 3, 10, from, mpMax);
            Assert.True(InstantItemsBench.Stats.Mp == mpMax, $"extract {from}/{mpMax}: magic {InstantItemsBench.Stats.Mp}");
            Assert.Equal(3, bench.Hero.Hp);
            AssertSuccess(bench, LargeCrystal, 1, $"extract {from}/{mpMax}");
        }
    }

    [Fact]
    public void RBrewPlus_FillsWhatIsLow_TheThreeCombinationsThatHeal_PlaysTheSound48_AndConsumesOne()
    {
        using var bench = new InstantItemsBench("r-brew-plus");
        // (hp, mp) before: life and magic low; life low only; magic low only. The result is full each time.
        foreach (var (hp, mp) in new[] { (3, 1), (3, 4), (10, 1) })
        {
            Drink(bench, Brew, hp, 10, mp, 4);
            Assert.True(bench.Hero.Hp == 10 && InstantItemsBench.Stats.Mp == 4, $"brew {hp}/10 {mp}/4: life {bench.Hero.Hp} magic {InstantItemsBench.Stats.Mp}");
            AssertSuccess(bench, Brew, 1, $"brew {hp}/10 {mp}/4");
        }
    }

    [Fact]
    public void RSmallPotionPlus_HealsMaxOfTenAndAHalf_UpToTheMaximum_PlaysTheSound49_AndConsumesOne()
    {
        using var bench = new InstantItemsBench("r-spotion-plus");
        // (max, from, expected): max(10, max / 2) is 10 for 10 and 19 (9), 12 for 25, 15 for 30.
        var rows = new (int Max, int From, int Expected)[] { (10, 9, 10), (10, 3, 10), (19, 18, 19), (19, 3, 13), (25, 24, 25), (25, 3, 15), (30, 29, 30), (30, 3, 18) };
        foreach (var (max, from, expected) in rows)
        {
            Drink(bench, SmallPotion, from, max, 4, 4);
            Assert.True(bench.Hero.Hp == expected, $"small potion {from}/{max}: life {bench.Hero.Hp} want {expected}");
            Assert.Equal(4, InstantItemsBench.Stats.Mp);
            AssertSuccess(bench, SmallPotion, 1, $"small potion {from}/{max}");
        }
    }

    // ---- (r-X-) the refusals, each next to its positive above ----

    [Fact]
    public void RHerbMinus_AtFullLife_PlaysTheSound3_AndConsumesNothing()
    {
        using var bench = new InstantItemsBench("r-herb-minus");
        Drink(bench, Herb, 10, 10, 4, 4, count: 3);
        AssertRefusal(bench, Herb, 3, 10, 10, 4, "herb 10/10");
        Drink(bench, Herb, 24, 24, 0, 4, count: 3); // the magic does not matter to the herb
        AssertRefusal(bench, Herb, 3, 24, 24, 0, "herb 24/24 magic 0");
    }

    [Fact]
    public void RLargePotionMinus_AtFullLife_PlaysTheSound3_AndConsumesNothing()
    {
        using var bench = new InstantItemsBench("r-lpotion-minus");
        Drink(bench, LargePotion, 10, 10, 4, 4);
        AssertRefusal(bench, LargePotion, 1, 10, 10, 4, "large potion 10/10");
        Drink(bench, LargePotion, 30, 30, 1, 4);
        AssertRefusal(bench, LargePotion, 1, 30, 30, 1, "large potion 30/30 magic 1");
    }

    [Fact]
    public void RExtractMinus_AtFullMagic_PlaysTheSound3_AndConsumesNothing()
    {
        using var bench = new InstantItemsBench("r-extract-minus");
        Drink(bench, LargeCrystal, 3, 10, 4, 4);
        AssertRefusal(bench, LargeCrystal, 1, 3, 10, 4, "extract 4/4 life 3");
        Drink(bench, LargeCrystal, 10, 10, 3, 3);
        AssertRefusal(bench, LargeCrystal, 1, 10, 10, 3, "extract 3/3");
    }

    [Fact]
    public void RBrewMinus_AtFullLifeAndMagic_PlaysTheSound3_AndConsumesNothing()
    {
        using var bench = new InstantItemsBench("r-brew-minus");
        Drink(bench, Brew, 10, 10, 4, 4);
        AssertRefusal(bench, Brew, 1, 10, 10, 4, "brew 10/10 4/4");
        Drink(bench, Brew, 24, 24, 3, 3);
        AssertRefusal(bench, Brew, 1, 24, 24, 3, "brew 24/24 3/3");
    }

    [Fact]
    public void RSmallPotionMinus_AtFullLife_PlaysTheSound3_AndConsumesNothing()
    {
        using var bench = new InstantItemsBench("r-spotion-minus");
        Drink(bench, SmallPotion, 10, 10, 4, 4);
        AssertRefusal(bench, SmallPotion, 1, 10, 10, 4, "small potion 10/10");
        Drink(bench, SmallPotion, 30, 30, 0, 4);
        AssertRefusal(bench, SmallPotion, 1, 30, 30, 0, "small potion 30/30 magic 0");
    }

    // ---- (r-nu) the life is the entity's, with no fall back on the stats (D-H1-2) ----

    [Fact]
    public void RNu_AHeroWhoHasNotPulledItsLife_IsRefusedTheLifeHeals_AndTheBrewHealsTheMagicAlone()
    {
        using var bench = new InstantItemsBench("r-nu");
        var stats = InstantItemsBench.Stats;
        foreach (var item in new[] { Herb, LargePotion, SmallPotion })
        {
            bench.Hero.LifePulledFromStats = false;
            stats.Hp = 3; // the stats hold a life below their maximum: a fall back on them would drink
            stats.HpMax = 10;
            Drink(bench, item, 0, 0, 4, 4);
            Assert.True(bench.Hero.Hp == 0 && bench.Hero.HpMax == 0, $"item {item:X2}: the entity {bench.Hero.Hp}/{bench.Hero.HpMax} must stay 0/0");
            Assert.True(stats.Hp == 3 && stats.HpMax == 10, $"item {item:X2}: the stats {stats.Hp}/{stats.HpMax} must stay 3/10");
        }

        // the brew with the magic below its maximum heals the magic alone, the life (0/0 on the entity) stays
        bench.Hero.LifePulledFromStats = false;
        stats.Hp = 3;
        stats.HpMax = 10;
        Drink(bench, Brew, 0, 0, 1, 4);
        Assert.True(stats.Mp == 4, $"brew: magic {stats.Mp}");
        Assert.True(bench.Hero.Hp == 0 && bench.Hero.HpMax == 0, $"brew: the entity {bench.Hero.Hp}/{bench.Hero.HpMax} must stay 0/0");
        Assert.True(stats.Hp == 3 && stats.HpMax == 10, $"brew: the stats {stats.Hp}/{stats.HpMax} must stay 3/10");
    }

    /// <summary>E20.h1 T3 (the mutant "fall back on the stats" survived (r-nu)): the heal of a life capped at 0 changes nothing visible, so the refusal itself is pinned - the sound 3, no item consumed - for the four items that test the life.</summary>
    [Fact]
    public void RNuRefusal_AHeroWhoHasNotPulledItsLife_PlaysTheSound3_AndConsumesNothing_ForTheFourItemsThatTestTheLife()
    {
        using var bench = new InstantItemsBench("r-nu-refusal");
        var stats = InstantItemsBench.Stats;
        foreach (var item in new[] { Herb, LargePotion, SmallPotion, Brew })
        {
            bench.Hero.LifePulledFromStats = false;
            stats.Hp = 3; // the stats hold a life below their maximum: a fall back on them would drink
            stats.HpMax = 10;
            Drink(bench, item, 0, 0, 4, 4, count: 2); // the magic is full: the brew has nothing else to heal
            AssertRefusal(bench, item, 2, 0, 0, 4, $"item {item:X2} on an entity 0/0");
        }
    }

    /// <summary>E20.h1 T3 (the mutant "a hero with no host answers 0" survived): a bare entity, with no host, has nothing to test and nothing to consume; every start answers 1 and does not throw.</summary>
    [Fact]
    public void ABareEntityWithNoHost_IsAnsweredOne_ByEveryStart()
    {
        var bare = new EntityScriptProxy();
        Assert.Equal(1, InstantItems.StartHerb(bare, Herb));
        Assert.Equal(1, InstantItems.StartLargePotion(bare, LargePotion));
        Assert.Equal(1, InstantItems.StartLargeCrystal(bare, LargeCrystal));
        Assert.Equal(1, InstantItems.StartBrew(bare, Brew));
        Assert.Equal(1, InstantItems.StartSmallPotion(bare, SmallPotion));
    }

    /// <summary>The start drank: the life of the entity or the magic of the stats is no longer what the test posed (the guard of the tests that watch something else than the heal itself).</summary>
    private static void AssertDrank(InstantItemsBench bench, int hp, int mp)
    {
        Assert.True(bench.Hero.Hp != hp || InstantItemsBench.Stats.Mp != mp, "it did not drink");
    }

    // ---- (r-hud) no snap of the displayed life and magic ----

    [Fact]
    public void RHud_NoStartSnapsTheDisplayedLifeAndMagic()
    {
        using var bench = new InstantItemsBench("r-hud");
        foreach (var item in new[] { Herb, LargePotion, LargeCrystal, Brew, SmallPotion })
        {
            HudDirector.Instance.ResetForTests(); // 10 / 10 life, 0 / 0 magic: a snap would raise the magic to the stats' 4 / 4
            Drink(bench, item, 3, 10, 1, 4);
            AssertDrank(bench, 3, 1); // it did drink: the life or the magic moved (no sound is asked here: the proof of removal of the sound leaves this test green)
            var hud = HudDirector.Instance;
            Assert.True(hud.Hp == 10 && hud.HpMax == 10 && hud.Mp == 0 && hud.MpMax == 0, $"item {item:X2}: the HUD shows {hud.Hp}/{hud.HpMax} {hud.Mp}/{hud.MpMax}");
        }
    }

    // ---- (r-ordre-X) the sound is heard after the heal and before the count drops ----

    private sealed class OrderProbe : ISoundPlayer
    {
        internal readonly List<(int Sfx, int Hp, int Mp, int Count)> Heard = new();
        internal Func<(int Hp, int Mp, int Count)> Read = () => (0, 0, 0);

        public void PlaySfx(int sfxId)
        {
            var (hp, mp, count) = Read();
            Heard.Add((sfxId, hp, mp, count));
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

    private static void AssertOrder(int item, int hp, int hpMax, int mp, int mpMax, int count, int wantHp, int wantMp)
    {
        using var bench = new InstantItemsBench("r-ordre-" + item);
        var probe = new OrderProbe { Read = () => (bench.Hero.Hp, InstantItemsBench.Stats.Mp, InstantItemsBench.CountOf(item)) };
        bench.ReplaceSounds(probe);
        bench.Pose(hp, hpMax, mp, mpMax);
        InstantItemsBench.SetCount(item, count);
        PlayerManager.SetCurrentItemId(GameState.Instance, (uint)item);
        Assert.Equal(1, bench.Start(item));
        var heard = Assert.Single(probe.Heard);
        Assert.Equal(SoundOf(item), heard.Sfx);
        Assert.True(heard.Hp == wantHp && heard.Mp == wantMp, $"item {item:X2}: at the sound the life is {heard.Hp} and the magic {heard.Mp}, want {wantHp} and {wantMp} (the heal is done first)");
        Assert.True(heard.Count == count, $"item {item:X2}: at the sound the count is {heard.Count}, want {count} (not yet consumed)");
        Assert.True(InstantItemsBench.CountOf(item) == count - 1, $"item {item:X2}: the count at the return is {InstantItemsBench.CountOf(item)}, want {count - 1}");
    }

    [Fact]
    public void ROrderHerb_TheLifeIsHealed_TheCountNotYetDropped_AtTheSound() => AssertOrder(Herb, 3, 10, 4, 4, 3, 8, 4);

    [Fact]
    public void ROrderLargePotion_TheLifeIsHealed_TheCountNotYetDropped_AtTheSound() => AssertOrder(LargePotion, 3, 10, 4, 4, 1, 10, 4);

    [Fact]
    public void ROrderLargeCrystal_TheMagicIsHealed_TheCountNotYetDropped_AtTheSound() => AssertOrder(LargeCrystal, 3, 10, 1, 4, 1, 3, 4);

    [Fact]
    public void ROrderBrew_BothAreHealed_TheCountNotYetDropped_AtTheSound() => AssertOrder(Brew, 3, 10, 1, 4, 1, 10, 4);

    [Fact]
    public void ROrderSmallPotion_TheLifeIsHealed_TheCountNotYetDropped_AtTheSound() => AssertOrder(SmallPotion, 3, 10, 4, 4, 1, 10, 4);

    // ---- (e1) the effects of each item, from the two tables of the binary copied as literals ----

    // The tables 0x80023654 (x) and 0x80023694 (y), halfwords, at the entries 4 i of the rings (i = 0 to 7), read in the vectors of the binary: the ring i is moved by tab[4 i] << 11 and flies along tab[(8 + 4 i) & 31] * 448.
    private static readonly int[] TableX = { 0, -543, -768, -543, 0, 543, 768, 543 };
    private static readonly int[] TableY = { 512, 362, 0, -362, -512, -362, 0, 362 };

    private const int HeroX = (100 << 16) + 0x1234;
    private const int HeroY = (60 << 16) + 0x0777;
    private const int HeroZ = 0x2345; // the binary's Z is this + 1

    private static InstantItemsKey.Effect Ring(int i, int animation)
        => new(animation, HeroX + (TableX[i] << 11), HeroY + (TableY[i] << 11), HeroZ + 1 + 0x80000, TableX[(i + 2) & 7] * 448, TableY[(i + 2) & 7] * 448, 0x30000);

    private static (uint R1, uint R2, uint Next) TwoDraws(uint state)
    {
        var r1 = unchecked(state * 0x7D2B89DDu + 0xE06A02E7u);
        var r2 = unchecked(r1 * 0x7D2B89DDu + 0xE06A02E7u);
        return (r1, r2, r2);
    }

    /// <summary>The spark: its position at the hero's, Z + 1 + 0x100000; the forces drawn in this order: <c>hi(r1 * 0x20001) - 0x10000</c>, <c>hi(r2 * 0x30001) - 0x18000</c>, and the Z force given.</summary>
    private static InstantItemsKey.Effect Spark(ref uint state, int animation, int forceZ)
    {
        var (r1, r2, next) = TwoDraws(state);
        state = next;
        return new InstantItemsKey.Effect(animation, HeroX, HeroY, HeroZ + 1 + 0x100000, (int)(((ulong)r1 * 0x20001) >> 32) - 0x10000, (int)(((ulong)r2 * 0x30001) >> 32) - 0x18000, forceZ);
    }

    private static List<InstantItemsKey.Effect> Expected(int item, uint seed)
    {
        var list = new List<InstantItemsKey.Effect>();
        var state = seed;
        switch (item)
        {
            case Herb:
                list.Add(new InstantItemsKey.Effect(0, HeroX, HeroY, HeroZ + 1 + 0x100000, 0, 0, 0x20000));
                break;
            case LargePotion:
                list.AddRange(Enumerable.Range(0, 8).Select(i => Ring(i, 0)));
                break;
            case LargeCrystal:
                list.AddRange(Enumerable.Range(0, 8).Select(i => Ring(i, 2)));
                break;
            case Brew:
                list.AddRange(Enumerable.Range(0, 8).Select(i => Ring(i, i % 2 == 0 ? 2 : 0)));
                for (var i = 0; i < 4; i++)
                {
                    list.Add(Spark(ref state, 0, 0x40000));
                    list.Add(Spark(ref state, 2, 0x20000));
                }

                break;
            case SmallPotion:
                for (var i = 0; i < 4; i++)
                {
                    list.Add(Spark(ref state, 0, 0x20000));
                }

                break;
        }

        return list;
    }

    private static List<InstantItemsKey.Effect> Fields(IEnumerable<EffectSlot> slots)
        => slots.Select(s => new InstantItemsKey.Effect(s.TargetAnimation, s.X, s.Y, s.Z, s.ForceX, s.ForceY, s.ForceZ)).ToList();

    private static void PlaceHero(InstantItemsBench bench)
    {
        bench.Hero.PosX = HeroX;
        bench.Hero.PosY = HeroY;
        bench.Hero.PosZ = HeroZ;
    }

    private static void AssertEffects(int item)
    {
        using var bench = new InstantItemsBench("e1-" + item);
        PlaceHero(bench);
        const uint Seed = 0x12345678;
        GameRandom.RandomSeed = Seed;
        var before = bench.Snapshot();
        Drink(bench, item, 3, 10, 1, 4);
        Assert.Empty(bench.Created(before)); // queued, not yet created (D-H1-3)
        bench.Apply();
        var made = Fields(bench.Created(before));
        var want = Expected(item, Seed);
        Assert.True(made.SequenceEqual(want), $"item {item:X2}: effects\n got {string.Join(" ", made)}\nwant {string.Join(" ", want)}");
    }

    [Fact]
    public void E1Herb_OneGlowOfTheAnimation0_AtTheHero_ZPlusTheFirstBand_ForceZ0x20000() => AssertEffects(Herb);

    [Fact]
    public void E1LargePotion_EightRingsOfTheAnimation0_OnTheEllipse_TheTablesOfTheBinary() => AssertEffects(LargePotion);

    [Fact]
    public void E1LargeCrystal_EightRingsOfTheAnimation2() => AssertEffects(LargeCrystal);

    [Fact]
    public void E1Brew_EightRingsAlternating2And0_ThenEightSparksAlternating0And2() => AssertEffects(Brew);

    [Fact]
    public void E1SmallPotion_FourSparksOfTheAnimation0_TwoDrawsEach() => AssertEffects(SmallPotion);

    /// <summary>A refusal creates nothing and draws nothing, and a success after it does (the two sides of the same start).</summary>
    [Fact]
    public void E1_ARefusalQueuesNoEffectAndDrawsNothing_WhileTheSuccessQueuesThem()
    {
        using var bench = new InstantItemsBench("e1-refusal");
        const uint Seed = 0x12345678;
        foreach (var item in new[] { Herb, LargePotion, LargeCrystal, Brew, SmallPotion })
        {
            GameRandom.RandomSeed = Seed;
            var before = bench.Snapshot();
            Drink(bench, item, 10, 10, 4, 4); // full: refused
            bench.Apply();
            Assert.Empty(bench.Created(before));
            Assert.Equal(Seed, unchecked((uint)GameRandom.RandomSeed));

            Drink(bench, item, 3, 10, 1, 4); // low: drunk
            bench.Apply();
            Assert.NotEmpty(bench.Created(before));
        }
    }

    // ---- (e2) a reservoir with K free slots: K creations, two draws per spark obtained ----

    private static (int Created, int Draws) Pool(int item, int free)
    {
        using var bench = new InstantItemsBench("e2-" + item + "-" + free);
        PlaceHero(bench);
        bench.LeaveFree(free);
        const uint Seed = 0x12345678;
        GameRandom.RandomSeed = Seed;
        var before = bench.Snapshot();
        Drink(bench, item, 3, 10, 1, 4);
        AssertDrank(bench, 3, 1); // it drank: the pool only limits the effects
        bench.Apply();
        var created = bench.Created(before);
        var state = Seed;
        var draws = 0;
        while (unchecked((uint)GameRandom.RandomSeed) != state && draws < 64)
        {
            state = unchecked(state * 0x7D2B89DDu + 0xE06A02E7u);
            draws++;
        }

        Assert.True(unchecked((uint)GameRandom.RandomSeed) == state, "the generator is not on the stream from the seed");
        Assert.True(Fields(created).SequenceEqual(Expected(item, Seed).Take(created.Count)), $"item {item:X2} with {free} free: the effects created are not the first of the list");
        return (created.Count, draws);
    }

    [Fact]
    public void E2_AFullReservoir_CreatesNothing_AndTheSparksDrawNothing()
    {
        foreach (var item in new[] { Herb, LargePotion, LargeCrystal, Brew, SmallPotion })
        {
            Assert.Equal((0, 0), Pool(item, 0));
        }
    }

    [Fact]
    public void E2_KFreeSlots_GiveKCreations_AndTwoDrawsPerSparkObtained()
    {
        Assert.Equal((1, 0), Pool(Herb, 1));
        Assert.Equal((3, 0), Pool(LargePotion, 3));
        Assert.Equal((5, 0), Pool(Brew, 5)); // five of the eight rings, no spark
        Assert.Equal((10, 4), Pool(Brew, 10)); // the eight rings and two sparks: four draws
        Assert.Equal((16, 16), Pool(Brew, 16));
        Assert.Equal((2, 4), Pool(SmallPotion, 2));
        Assert.Equal((4, 8), Pool(SmallPotion, 4));
        Assert.Equal((4, 8), Pool(SmallPotion, 9)); // more room than there are effects
    }

    // ---- (g1) the draws of each item and the state the generator ends in, against the keys ----

    private static void AssertDraws(string keyName, int wantDraws)
    {
        var key = InstantItemsKey.Load(keyName);
        using var bench = new InstantItemsBench("g1-" + keyName);
        GameRandom.RandomSeed = key.Seed;
        Drink(bench, key.Item, key.Hp, key.HpMax, key.Mp, key.MpMax, key.Count);
        AssertDrank(bench, key.Hp, key.Mp); // it drank
        bench.Apply();
        var row = key.At(1);
        Assert.Equal(wantDraws, row.Draws);
        Assert.Equal(row.Rng1, unchecked((uint)GameRandom.RandomSeed));
        var state = key.Seed;
        for (var i = 0; i < wantDraws; i++)
        {
            state = unchecked(state * 0x7D2B89DDu + 0xE06A02E7u);
        }

        Assert.Equal(state, unchecked((uint)GameRandom.RandomSeed));
    }

    [Fact]
    public void G1Herb_DrawsNothing_AndLeavesTheGeneratorOfTheKey() => AssertDraws("herb_hp3of10", 0);

    [Fact]
    public void G1LargePotion_DrawsNothing_AndLeavesTheGeneratorOfTheKey() => AssertDraws("lpotion_hp3of10", 0);

    [Fact]
    public void G1LargeCrystal_DrawsNothing_AndLeavesTheGeneratorOfTheKey() => AssertDraws("elixir_mp1of4", 0);

    [Fact]
    public void G1Brew_Draws16_AndLeavesTheGeneratorOfTheKey() => AssertDraws("cureale_hp3_mp1", 16);

    [Fact]
    public void G1SmallPotion_Draws8_AndLeavesTheGeneratorOfTheKey() => AssertDraws("spotion_hp3of10", 8);
}
