#nullable enable
using System;
using System.Collections.Generic;
using System.Linq;
using Xunit;
using Alundra.Ai.Items;
using Alundra.Entities;
using Alundra.Hero;
using Alundra.Rendering.Effects;
using Alundra.Session;
using Alundra.Tests.Audio;
using Alundra.Tests.Support;

namespace Alundra.Tests.Ai.Items;

/// <summary>
/// E20.h4e1 T1, phase A (docs/plan-e20-heros.md section 1.31.7, the world tests (w1) to (w10); rule R-EL-4): the wind tome 1 in the real world of the map 14 (<see cref="WindTome1Run"/>), the Circle pressed at the tick 1 with the tome 49 given and equipped, the magic 4/4, the generator at the seed of the key, the blocks of the sprite 25
/// of the key at the first free cells. The tome is cast by the three seams of h0a (the start of the tomes of h4a, <see cref="WindTome1Ai.Drive(EntityScriptProxy, int, bool, bool, int)"/> with the settings of the plan's table, <see cref="WindTome1Ai.Cancel"/> when the item in use is <c>0x31</c>); the strike of the sprite 22 runs its own
/// programs (E1 in line, no key of registry). The expected values are the keys of the real code of the binary with the slot index words written and the generator stepped after each frame (R-EL-1, R-EL-2): the 42 keys of <c>disc/keys/</c> (the two <c>_bin</c> keys are not played before h4b1b) and the 12 of <c>critic/critic_keys/</c>.
/// EVERY KEY IS A NAMED CASE of its test (one row of theory per key). Every column of the plan is compared at every tick, with no tolerance (R-EL-5 is without object: the strikes fall on the ground and meet no wall); R-EL-6 for the interruptions (the hero is not compared after the poke).
/// The settings of each key are the row of the plan's table (D-H4E1-7): <c>StrikeDuringPose</c>, <c>InclusiveBound</c> and <c>SortThreshold</c>, given as parameters.
/// </summary>
[Collection(MusicPlayerSingletonCollection.Name)]
public sealed class WindTome1WorldTests : IDisposable
{
    private const string Critic = "critic/critic_keys";

    public WindTome1WorldTests() => Reset();

    public void Dispose() => Reset();

    private static void Reset()
    {
        PlayerManager.ItemStartForTests = null;
        PlayerManager.ItemDriverForTests = null;
        PlayerManager.ItemCancelForTests = null;
        NativeEffects.CreatedForTests = null;
        GameState.Instance.ResetForTests();
    }

    private static void AssertEqual(List<string> wrong) => Assert.True(wrong.Count == 0, WindTome1Compare.Show(wrong));

    private static WindTome1Run.Settings Faithful => WindTome1Run.NoTarget(false);

    private static WindTome1Run.Settings GateOff => WindTome1Run.NoTarget(true);

    /// <summary>A key of the plan's table: <c>_dec</c> (the binary's sort from 3 results, the decoy makes the bound of no effect), <c>_dec_gateoff</c>, <c>_fix</c> (the sort from 2) and <c>_fixgate</c> (the production).</summary>
    private static WindTome1Run.Settings Of(string family) => family switch
    {
        "dec" => new WindTome1Run.Settings(false, true, 3),
        "dec_gateoff" => new WindTome1Run.Settings(true, true, 3),
        "fix" => new WindTome1Run.Settings(false, true, 2),
        "fixgate" => new WindTome1Run.Settings(true, true, 2),
        _ => throw new ArgumentOutOfRangeException(nameof(family), family, null),
    };

    /// <summary>The relief of the keys, in height bytes of 16 px on the cells of the flat field: <c>plateau_h64</c> the height 4 on the columns 1 and 2 of the rows 3 to 8 (<c>disc/wind1_key.py:305</c>).</summary>
    private static Func<int, int, CutBench.Cell> Plateau64() => (column, row) => column is >= 1 and <= 2 && row is >= 3 and <= 8 ? new CutBench.Cell(0, 4) : default;

    /// <summary>The relief of <c>cliff_hb&lt;N&gt;</c>: the height N on every column from the 5th on, x from 120 px (<c>critic/work/cliff_scen.py:16</c>).</summary>
    private static Func<int, int, CutBench.Cell> Cliff(int height) => (column, _) => column >= 5 ? new CutBench.Cell(0, height) : default;

    private static IEnumerable<int> Births(WindTome1Run run) => run.Lives(WindTome1Run.Strike).Select(life => life[0].Tick);

    // ------------------------------------------------------------------------------------------------------------------------------------------------------------------------
    // (w1) the whole cast, two seeds; (w1b) the pose strike; (w2) the other direction.
    // ------------------------------------------------------------------------------------------------------------------------------------------------------------------------

    [Fact]
    public void W1_TheWindTome1_EqualsTheKey_EveryTickEveryColumn_SevenStrikesFrom42ByTen_TheHeroIn0x34At102_TheItemFreedAt129_TheMagic3()
    {
        var key = WindTome1Key.Load("cast_pf");
        using var run = WindTome1Run.ForKey("w1", key, Faithful);

        run.Go();

        AssertEqual(WindTome1Compare.Everything(key, run, 1, key.LastTick));

        // The claims of the plan, read on the DLL next to the key.
        var strikes = run.Lives(WindTome1Run.Strike);
        Assert.Equal(new[] { 42, 52, 62, 72, 82, 92, 102 }, strikes.Select(life => life[0].Tick));
        Assert.Equal(new[] { 1, 2, 3, 4, 1, 2, 3 }, strikes.Select(life => life[0].Slot));
        Assert.All(strikes, life => Assert.Equal(life[0].Tick + 37, life[^1].Tick)); // alive from S to S+37 (the status 4 at S+37, the case free at S+38).
        Assert.All(strikes, life => Assert.Equal(-557056, life[0].ForceZ)); // the force of the strike, 0xFFF80000, after the gravity of the birth tick.
        Assert.Equal(0x34u, run.Hero[102].TargetAnimation);
        Assert.Equal(0x33u, run.Hero[101].TargetAnimation);
        Assert.Equal(129, Enumerable.Range(1, run.LastTick).First(t => run.Hero[t].ItemInUse == 0)); // the object freed at the tick 129.
        Assert.All(Enumerable.Range(1, run.LastTick), t => Assert.Equal(3, run.Hero[t].Mp));
        Assert.Empty(run.Heard.Played); // no sound at all.
    }

    [Fact]
    public void W1_TheWindTome1_WithTheOtherSeed_EqualsItsKey_EveryTickEveryColumn_TheRandomPointsAreOtherOnes()
    {
        var key = WindTome1Key.Load("cast_pf_seed2", Critic);
        using var run = WindTome1Run.ForKey("w1-seed2", key, Faithful);

        run.Go();

        AssertEqual(WindTome1Compare.Everything(key, run, 1, key.LastTick));
        Assert.Equal(7, run.Lives(WindTome1Run.Strike).Count);
        var first = WindTome1Key.Load("cast_pf");
        Assert.NotEqual(first.At(42).Ents.Values.Single(e => e.Type == WindTome1Run.Strike).X, key.At(42).Ents.Values.Single(e => e.Type == WindTome1Run.Strike).X);
    }

    [Fact]
    public void W1b_TheStrikeInThePose_GateOff_EqualsItsKey_EightStrikesTheFirstAtTheTick32_TheObjectStillFreedAt129()
    {
        var key = WindTome1Key.Load("cast_pf_gateoff");
        using var run = WindTome1Run.ForKey("w1b", key, GateOff);

        run.Go();

        AssertEqual(WindTome1Compare.Everything(key, run, 1, key.LastTick));
        Assert.Equal(new[] { 32, 42, 52, 62, 72, 82, 92, 102 }, Births(run));
        Assert.Equal(0x32u, run.Hero[32].TargetAnimation); // the first strike falls in the pose, the gate removed.
        Assert.Equal(129, Enumerable.Range(1, run.LastTick).First(t => run.Hero[t].ItemInUse == 0));
    }

    [Fact]
    public void W2_TheHeroFacingSouth_EqualsItsKey_AndTheStrikesAreThoseOfTheEastKey_TheDirectionDoesNotMatter()
    {
        var key = WindTome1Key.Load("cast_pf_south");
        var east = WindTome1Key.Load("cast_pf");
        using var run = WindTome1Run.ForKey("w2", key, Faithful);

        run.Go();

        AssertEqual(WindTome1Compare.Everything(key, run, 1, key.LastTick));
        AssertEqual(WindTome1Compare.Entities(east, run, 1, east.LastTick)); // the same positions as when facing east.
        AssertEqual(WindTome1Compare.Generator(east, run, 1, east.LastTick));
    }

    // ------------------------------------------------------------------------------------------------------------------------------------------------------------------------
    // (w3) the interruptions, R-EL-6: the faithful ones, then the gate-off ones.
    // ------------------------------------------------------------------------------------------------------------------------------------------------------------------------

    [Theory]
    [InlineData("hurt20", "disc/keys", false)]
    [InlineData("hurt20", "disc/keys", true)]
    [InlineData("hurt31", "disc/keys", false)]
    [InlineData("hurt31", "disc/keys", true)]
    [InlineData("hurt33", "disc/keys", false)]
    [InlineData("hurt41", "disc/keys", false)]
    [InlineData("hurt42", "disc/keys", false)]
    [InlineData("hurt60", "disc/keys", false)]
    [InlineData("hurt102", "disc/keys", false)]
    [InlineData("hurt103", "disc/keys", false)]
    [InlineData("hurt33_gateoff", Critic, true)]
    [InlineData("hurt41_gateoff", Critic, true)]
    [InlineData("hurt42_gateoff", Critic, true)]
    [InlineData("hurt60_gateoff", Critic, true)]
    [InlineData("hurt102_gateoff", Critic, true)]
    [InlineData("hurt103_gateoff", Critic, true)]
    public void W3_AnInterruptionAtTheTickT_EqualsTheKey_TheItemFreed_NoMoreBirth_TheStrikesAlreadyBornGoOn_TheHeroOfTheKeyBeforeT(string name, string folder, bool strikeDuringPose)
    {
        var key = WindTome1Key.Load(name, folder);
        var t = key.Info.Hurt!.Value;
        using var run = WindTome1Run.ForKey("w3-" + name + (strikeDuringPose ? "-gateoff" : string.Empty), key, WindTome1Run.NoTarget(strikeDuringPose));

        run.Go();

        // The hero is the injury's after the poke (R-EL-6): compared up to the tick before it; the sound 23 of the DLL's state 0x31 is the hero's, not the spell's.
        AssertEqual(WindTome1Compare.Everything(key, run, 1, key.LastTick, heroTo: t - 1, heroSoundFrom: t));
        Assert.Equal(0u, run.Hero[t].ItemInUse); // the guard cancels at the tick T.
        Assert.All(Enumerable.Range(t, run.LastTick - t + 1), tick => Assert.Equal(0u, run.Hero[tick].ItemInUse));
        Assert.True(Births(run).All(birth => birth < t), $"a strike is born at or after the interruption at {t}");
    }

    // ------------------------------------------------------------------------------------------------------------------------------------------------------------------------
    // (w4) the edges of the map, the plateau, the table full.
    // ------------------------------------------------------------------------------------------------------------------------------------------------------------------------

    [Fact]
    public void W4_ThePointsOutsideTheGridToTheWest_AreBroughtToTheEdgeAtTheFirstStep_EqualsTheKey()
    {
        var key = WindTome1Key.Load("edge_west_x20");
        using var run = WindTome1Run.ForKey("w4-west", key, Faithful);

        run.Go();

        AssertEqual(WindTome1Compare.Everything(key, run, 1, key.LastTick));
        var all = run.Lives(WindTome1Run.Strike);
        var edge = all.Where(life => life[0].PosX == 196608).ToList(); // X 3.0 px at the birth tick (P5).
        Assert.NotEmpty(edge);
        Assert.All(edge, life => Assert.Equal(1, life[0].Adjusted));
        Assert.All(all.Except(edge), life => Assert.Equal(0, life[0].Adjusted));
    }

    [Fact]
    public void W4_ThePointsOutsideTheGridToTheNorth_AreBroughtToTheEdgeAtTheFirstStep_EqualsTheKey()
    {
        var key = WindTome1Key.Load("edge_north_y10");
        using var run = WindTome1Run.ForKey("w4-north", key, Faithful);

        run.Go();

        AssertEqual(WindTome1Compare.Everything(key, run, 1, key.LastTick));
        var all = run.Lives(WindTome1Run.Strike);
        var edge = all.Where(life => life[0].PosY == 131072).ToList(); // Y 2.0 px at the birth tick (P5).
        Assert.NotEmpty(edge);
        Assert.All(edge, life => Assert.Equal(1, life[0].Adjusted));
        Assert.All(all.Except(edge), life => Assert.Equal(0, life[0].Adjusted));
    }

    [Fact]
    public void W4_ThePlateauOf64Pixels_EqualsTheKey_TheStrikesOnItLandAtS6At64PixelsExactly_TheOthersAtS11AtZero()
    {
        var key = WindTome1Key.Load("plateau_h64");
        using var run = WindTome1Run.ForKey("w4-plateau", key, Faithful, Plateau64());

        run.Go();

        AssertEqual(WindTome1Compare.Everything(key, run, 1, key.LastTick));
        var landings = run.Lives(WindTome1Run.Strike).Select(life => (Tick: life.First(r => r.Ground == 1).Tick - life[0].Tick, Z: life.First(r => r.Ground == 1).PosZ)).ToList();
        Assert.Equal(5, landings.Count(l => l.Tick == 6 && l.Z == 4194304)); // 64 px exactly (the key's 4 194 305 minus 1).
        Assert.Equal(2, landings.Count(l => l.Tick == 11 && l.Z == 0));
    }

    [Fact]
    public void W4_TheTableOfTheEntitiesFull_EqualsTheKey_EveryBirthRefused_TheDrawsMade_TheObjectFreedAt129()
    {
        var key = WindTome1Key.Load("full_table");
        using var run = WindTome1Run.ForKey("w4-full", key, Faithful);

        run.Go();

        AssertEqual(WindTome1Compare.Everything(key, run, 1, key.LastTick));
        Assert.Empty(run.Lives(WindTome1Run.Strike));
        Assert.Equal(129, Enumerable.Range(1, run.LastTick).First(t => run.Hero[t].ItemInUse == 0));
    }

    [Fact]
    public void W4_TheTableOfTheEntitiesFull_WithTheStrikeInThePose_EqualsItsKey()
    {
        var key = WindTome1Key.Load("full_table_gateoff", Critic);
        using var run = WindTome1Run.ForKey("w4-full-gateoff", key, GateOff);

        run.Go();

        AssertEqual(WindTome1Compare.Everything(key, run, 1, key.LastTick));
        Assert.Empty(run.Lives(WindTome1Run.Strike));
    }

    // ------------------------------------------------------------------------------------------------------------------------------------------------------------------------
    // (w5) one target, (w6) six targets (the exact order of the sort on the ties).
    // ------------------------------------------------------------------------------------------------------------------------------------------------------------------------

    [Theory]
    [InlineData("one_near_dec", "dec")]
    [InlineData("one_near_dec_gateoff", "dec_gateoff")]
    [InlineData("one_near_fix", "fix")]
    [InlineData("one_near_fixgate", "fixgate")]
    public void W5_OneTargetNear_EqualsTheKey_TheStrikeFallsOnIt_TheTouchesAtTheTicksS9AndTwentyFiveLater_NineDrawsAtATouch(string name, string family)
    {
        var key = WindTome1Key.Load(name);
        using var run = WindTome1Run.ForKey("w5-" + name, key, Of(family));

        run.Go();

        AssertEqual(WindTome1Compare.Everything(key, run, 1, key.LastTick));
        var first = run.Lives(WindTome1Run.Strike)[0];
        Assert.Equal((140 << 16, 100 << 16), (first[0].PosX, first[0].PosY)); // the first strike is on the target.
        var touches = Enumerable.Range(1, run.LastTick).Where(t => run.Hits[t].Contains(0)).ToList();
        Assert.Equal(first[0].Tick + 9, touches[0]);
        Assert.All(touches, t => Assert.Equal(10, run.FrameSteps[t])); // the nine draws of the three sparks and the step of the frame.
        Assert.Equal(1, run.Hero[first[0].Tick].LastTargetSlot);
    }

    [Theory]
    [InlineData("six_dec", "dec")]
    [InlineData("six_dec_gateoff", "dec_gateoff")]
    [InlineData("six_fix", "fix")]
    [InlineData("six_fixgate", "fixgate")]
    public void W6_SixTargets_WithTiesAtTheSameDistance_EqualTheKey_TheExactOrderOfTheSort(string name, string family)
    {
        var key = WindTome1Key.Load(name);
        using var run = WindTome1Run.ForKey("w6-" + name, key, Of(family));

        run.Go();

        AssertEqual(WindTome1Compare.Everything(key, run, 1, key.LastTick));
        Assert.NotEmpty(run.Lives(WindTome1Run.Strike));
    }

    // ------------------------------------------------------------------------------------------------------------------------------------------------------------------------
    // (w7) D8, the 160 pixel edge, the gate of the height.
    // ------------------------------------------------------------------------------------------------------------------------------------------------------------------------

    [Theory]
    [InlineData("d8_far_first_dec", "dec")]
    [InlineData("d8_near_first_dec", "dec")]
    [InlineData("d8_three_sorted_dec", "dec")]
    [InlineData("d8_far_first_fix", "fix")]
    [InlineData("d8_far_first_fixgate", "fixgate")]
    public void W7_D8_TheFirstCandidateNotSkippedDecides_AFarOneInFrontStopsTheSearchUnderTheSortFromThree_EqualsTheKey(string name, string family)
    {
        var key = WindTome1Key.Load(name);
        using var run = WindTome1Run.ForKey("w7-" + name, key, Of(family));

        run.Go();

        AssertEqual(WindTome1Compare.Everything(key, run, 1, key.LastTick));
    }

    [Theory]
    [InlineData("edge_east160_dec")]
    [InlineData("edge_east160_frac_dec")]
    [InlineData("edge_east161_dec")]
    [InlineData("edge_east161_frac_dec")]
    [InlineData("edge_south160_dec")]
    [InlineData("edge_south161_dec")]
    [InlineData("edge_west160_h200_dec")]
    [InlineData("edge_west161_h200_dec")]
    public void W7_TheEdgeOf160Pixels_TheKey25600Passes_25601AndMoreStop_EqualsTheKey_InTheFourDirections(string name)
    {
        var key = WindTome1Key.Load(name);
        using var run = WindTome1Run.ForKey("w7-" + name, key, Of("dec"));

        run.Go();

        var fractions = key.Info.Targets.Where(block => block.XRaw is { } raw && (raw & 0xFFFF) != 0).ToDictionary(block => block.XRaw!.Value, block => block.XRaw!.Value & 0xFFFF);
        AssertEqual(WindTome1Compare.Everything(key, run, 1, key.LastTick, blockXFraction: fractions));
        var onTarget = run.Hero.Values.Any(h => h.LastTargetSlot == 1);
        Assert.Equal(name.Contains("160"), onTarget); // the 160 px cases fall on the target, the 161 px cases do not.
    }

    [Theory]
    [InlineData("zgate_pass_dec", true)]
    [InlineData("zgate_skip_dec", false)]
    public void W7_TheGateOfTheHeight_ATargetExactly80PixelsAboveThePlayerPasses_OneRawUnitHigherIsSkipped_EqualsTheKey(string name, bool passes)
    {
        var key = WindTome1Key.Load(name);
        using var run = WindTome1Run.ForKey("w7-" + name, key, Of("dec"));

        run.Go();

        AssertEqual(WindTome1Compare.Everything(key, run, 1, key.LastTick));
        Assert.Equal(passes, run.Hero.Values.Any(h => h.LastTargetSlot == 1));
    }

    // ------------------------------------------------------------------------------------------------------------------------------------------------------------------------
    // (w8) the last target by case: the slot reused.
    // ------------------------------------------------------------------------------------------------------------------------------------------------------------------------

    [Theory]
    [InlineData("slot_control_dec")]
    [InlineData("slot_reuse_dec")]
    public void W8_TheLastTargetIsAPointerOfTheBinary_ABlockBornInTheCaseOfTheOldTargetIsSkippedAsTheOldOneIs_EqualsTheKey(string name)
    {
        var key = WindTome1Key.Load(name);
        using var run = WindTome1Run.ForKey("w8-" + name, key, Of("dec"));

        run.Go();

        AssertEqual(WindTome1Compare.Everything(key, run, 1, key.LastTick));

        // Both cases send the second strike to the second block (150, 150): the first block is out by its hit counter in the control, and by the case of the last target in the reuse, where the new block of the case 1 is a candidate otherwise.
        var second = run.Lives(WindTome1Run.Strike)[1];
        Assert.Equal((150 << 16, 150 << 16), (second[0].PosX, second[0].PosY));
        Assert.Equal(2, run.Hero[second[0].Tick].LastTargetSlot);
    }

    // ------------------------------------------------------------------------------------------------------------------------------------------------------------------------
    // (w9) two and three ticks a frame: ADR-0066, only the ticks and the counts.
    // ------------------------------------------------------------------------------------------------------------------------------------------------------------------------

    [Theory]
    [InlineData("cast_pf", false, 2)]
    [InlineData("cast_pf", false, 3)]
    [InlineData("cast_pf_gateoff", true, 2)]
    [InlineData("cast_pf_gateoff", true, 3)]
    public void W9_TheCastAt2And3TicksAFrame_HasTheTicksOfTheBirths_TheEndOfTheStrikes_TheRelease_TheNumberOfStrikes_AndTheNumberOfDraws(string name, bool strikeDuringPose, int ticksPerFrame)
    {
        var key = WindTome1Key.Load(name);
        using var run = WindTome1Run.ForKey("w9-" + name + "-" + ticksPerFrame, key, WindTome1Run.NoTarget(strikeDuringPose));

        run.Go(ticksPerFrame: ticksPerFrame);

        var keyBirths = key.Rows.SelectMany(r => r.Ents.Values.Where(e => e.Type == WindTome1Run.Strike).Select(e => e.Id).Distinct().Select(id => (r.Tick, id))).GroupBy(p => p.id).Select(g => g.Min(p => p.Tick)).Order().ToList();
        var strikes = run.Lives(WindTome1Run.Strike);
        Assert.Equal(keyBirths, strikes.Select(life => life[0].Tick)); // the same ticks of birth (the positions are not compared: the cadence changes the state of the generator at each birth).
        Assert.Equal(keyBirths.Count, strikes.Count);
        Assert.All(strikes, life => Assert.Equal(life[0].Tick + 36, life.First(r => r.AnimationEnd == 1).Tick)); // +0xAC at S+36.
        Assert.All(strikes, life => Assert.Equal(life[0].Tick + 37, life[^1].Tick)); // the status 4 at S+37.
        Assert.Equal(129, Enumerable.Range(1, run.LastTick).First(t => run.Hero[t].ItemInUse == 0)); // the object freed at the tick 129.

        // The draws: the generator steps once at the end of every tick (140 steps over the 140 ticks); what is left of the steps of the frames are the two draws of each strike at random.
        var draws = Enumerable.Range(0, (run.LastTick + ticksPerFrame - 1) / ticksPerFrame).Sum(f => run.FrameSteps[Math.Min((f + 1) * ticksPerFrame, run.LastTick)]) - run.LastTick;
        Assert.Equal(2 * keyBirths.Count, draws);
        Assert.Equal(key.Rows.Sum(r => r.Draws), draws);
    }

    // ------------------------------------------------------------------------------------------------------------------------------------------------------------------------
    // (w10) the cliffs: a newborn at random whose floor is not below it is destroyed at its birth.
    // ------------------------------------------------------------------------------------------------------------------------------------------------------------------------

    [Theory]
    [InlineData("cliff_hb2", 2, false, new int[0])]
    [InlineData("cliff_hb8", 8, false, new int[0])]
    [InlineData("cliff_hb9", 9, false, new[] { 72, 102 })]
    [InlineData("cliff_hb9_gateoff", 9, true, new[] { 42, 82, 92 })]
    public void W10_TheCliffs_ADestroyedNewbornIsTheOneWhoseFloorIsNotBelowIt_EqualsTheKey(string name, int height, bool strikeDuringPose, int[] destroyedAt)
    {
        var key = WindTome1Key.Load(name, Critic);
        using var run = WindTome1Run.ForKey("w10-" + name, key, WindTome1Run.NoTarget(strikeDuringPose), Cliff(height));

        run.Go();

        AssertEqual(WindTome1Compare.Everything(key, run, 1, key.LastTick));

        // The newborns destroyed at their birth: the status 4 in the row of their birth tick (P10); the 144 px cliff only, not the 128 px one.
        var destroyed = run.Lives(WindTome1Run.Strike).Where(life => life[0].Status == EntityStatus.FlagToDestroy).Select(life => life[0].Tick);
        Assert.Equal(destroyedAt, destroyed);
        Assert.Equal(destroyedAt.Length, run.Lives(WindTome1Run.Strike).Count(life => life.Count == 1));
        Assert.Equal(129, Enumerable.Range(1, run.LastTick).First(t => run.Hero[t].ItemInUse == 0));
    }
}
