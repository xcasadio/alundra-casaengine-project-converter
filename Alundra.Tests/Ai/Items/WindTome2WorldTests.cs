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
using Alundra.Transitions;

namespace Alundra.Tests.Ai.Items;

/// <summary>
/// E20.h4e2 T1 bis, phase A2 (docs/plan-e20-heros.md section 1.31.8, the world tests (w1) to (w11); rule R-EL-4): the wind tome 2 in the real world of map 14 (<see cref="WindTome2Run"/>), the Circle pressed at the tick 1 with the tome 50 given and equipped, the magic 4/4, the generator at the seed of the key, the blocks of the sprite 25 of the key born by
/// the interface at the first free cells (class A, <c>Hp</c> 5000, unless the key says otherwise). The tome is cast by the three seams of h0a (the start of the tomes of h4a, <see cref="WindTome2Ai.Drive"/>, <see cref="WindTome2Ai.Cancel(EntityScriptProxy)"/> when the item in use is <c>0x32</c>); C65 is the test handler of the bench, which calls the internal overload of
/// <see cref="WindTome2Ai.TornadoTick(EntityScriptProxy, IReadOnlyList{EntityScriptProxy}, int, bool, int)"/> with the settings of the key's row of the plan's table (D-H4E2-8). The expected values are the 69 keys of the real code of the binary with the slot index words written and the generator stepped after each frame (R-EL-1, R-EL-2) in <c>disc/keys/</c>
/// (<c>topslot_bin_pf</c> is not played: the exclusive bound, h4b1b abandoned, D-E20-54). EVERY KEY IS A NAMED CASE of its test. EVERY KEY IS COMPARED BY ITS CLASS of D-H4E2-12 (<see cref="WindTome2Key.Classes"/>, <see cref="WindTome2Compare"/>), and <c>tcD</c>, read on the DLL's own <c>LastTickDeltaX/Y</c> against its
/// <c>FinalForceX/Y</c>, must equal the key's <c>tc</c> (a key out of its class, or <c>tcD</c> different from <c>tc</c>, is a stop of the slice). The entities are born by the interface, so they are marked <c>HasLogicalZ</c> (the clamp of the edges of the map acts on them, i2d); the game's blocks born from the load of a map are not, and the hero's tornado is: this bench is the game's for the tornado, not for a block of the map.
/// </summary>
[Collection(MusicPlayerSingletonCollection.Name)]
public sealed class WindTome2WorldTests : IDisposable
{
    public WindTome2WorldTests() => Reset();

    public void Dispose() => Reset();

    private static void Reset()
    {
        PlayerManager.ItemStartForTests = null;
        PlayerManager.ItemDriverForTests = null;
        PlayerManager.ItemCancelForTests = null;
        NativeEffects.CreatedForTests = null;
        GameState.Instance.ResetForTests();
        WarpDirector.Instance.ResetForTests();
    }

    private static void AssertEqual(List<string> wrong) => Assert.True(wrong.Count == 0, WindTome2Compare.Show(wrong));

    /// <summary>Plays the key <paramref name="name"/> by its class: the whole comparison, then <c>tcD</c> against the key's <c>tc</c>, then the claims of the test.</summary>
    private static void Play(string name, Action<WindTome2Key, WindTome2Run>? claims = null)
    {
        var key = WindTome2Key.Load(name);
        var cls = WindTome2Key.Classes[name];
        using var run = WindTome2Run.ForKey(name, key, WindTome2Run.SettingsOf(name));

        run.Go();

        AssertEqual(WindTome2Compare.Everything(key, run, cls));
        Assert.Equal(cls.Tc, run.ContactTick()); // tcD equals tc (D-H4E2-12), on every key.
        claims?.Invoke(key, run);
    }

    private static int Freed(WindTome2Run run) => Enumerable.Range(1, run.LastTick).First(t => run.Hero[t].ItemInUse == 0);

    private static int Draws(WindTome2Run run, int ticksPerFrame = 1)
        => Enumerable.Range(0, (run.LastTick + ticksPerFrame - 1) / ticksPerFrame).Sum(f => run.FrameSteps[Math.Min((f + 1) * ticksPerFrame, run.LastTick)]) - run.LastTick;

    private static int PushCount(WindTome2Run run) => run.Pushes.Values.Sum(l => l.Count);

    // ------------------------------------------------------------------------------------------------------------------------------------------------------------------------
    // (w1) the whole cast, two seeds and the other direction.
    // ------------------------------------------------------------------------------------------------------------------------------------------------------------------------

    [Theory]
    [InlineData("cast_pf")]
    [InlineData("cast_pf_seedB")]
    [InlineData("cast_pf_south")]
    public void W1_TheWindTome2_EqualsTheKey_EveryTickEveryColumn_TheTornadoIsBornAt34_DiesAt214_TheItemIsFreedAt242_NoDrawNoSoundNoEffect_TheMagic3(string name)
    {
        Play(name, (key, run) =>
        {
            var tornadoes = run.Lives(WindTome2Run.Tornado);
            var life = Assert.Single(tornadoes);
            Assert.Equal(34, life[0].Tick);
            Assert.Equal(1, life[0].Slot);
            Assert.Equal(EntityStatus.Normal, life[0].Status);
            Assert.Equal(6553600, life[0].PosX); // at the hero's feet, (100, 100) px.
            Assert.Equal(6553600, life[0].PosY);
            Assert.Equal(214, life[^1].Tick);
            Assert.Equal(EntityStatus.FlagToDestroy, life[^1].Status); // the status 4 at the tick 214, the case recycled at the 215.
            Assert.Equal(0x34u, run.Hero[215].TargetAnimation);
            Assert.Equal(0x33u, run.Hero[214].TargetAnimation);
            Assert.Equal(242, Freed(run));
            Assert.Equal(0, Draws(run));
            Assert.Empty(run.Heard.Played);
            Assert.All(run.Events.Values, e => Assert.Empty(e));
            Assert.All(Enumerable.Range(1, run.LastTick), t => Assert.Equal(3, run.Hero[t].Mp));
            Assert.Equal(0, PushCount(run)); // no target: C65 writes nothing.
            Assert.Equal(1, run.Hero[34].PointerSlot);
            Assert.Equal(1, run.Hero[242].PointerSlot); // the pointer still names the case after the recycling.
        });
    }

    // ------------------------------------------------------------------------------------------------------------------------------------------------------------------------
    // (w2) the 15 families of targets, each a dec case (the binary's sort from 3 results) and a fix case (the production's).
    // ------------------------------------------------------------------------------------------------------------------------------------------------------------------------

    [Theory]
    [InlineData("in_box_dec_pf")]
    [InlineData("in_box_fix_pf")]
    [InlineData("one_far_dec_pf")]
    [InlineData("one_far_fix_pf")]
    [InlineData("one_far_south_dec_pf")]
    [InlineData("one_far_south_fix_pf")]
    [InlineData("three_dec_pf")]
    [InlineData("three_fix_pf")]
    [InlineData("ring8_dec_pf")]
    [InlineData("ring8_fix_pf")]
    [InlineData("ring8_ties_dec_pf")]
    [InlineData("ring8_ties_fix_pf")]
    [InlineData("two_wrong_order_dec_pf")]
    [InlineData("two_wrong_order_fix_pf")]
    [InlineData("tie2_dec_pf")]
    [InlineData("tie2_fix_pf")]
    [InlineData("dx320_dec_pf")]
    [InlineData("dx320_fix_pf")]
    [InlineData("dx321_dec_pf")]
    [InlineData("dx321_fix_pf")]
    [InlineData("dy240_dec_pf")]
    [InlineData("dy240_fix_pf")]
    [InlineData("dy241_dec_pf")]
    [InlineData("dy241_fix_pf")]
    [InlineData("skip_then_pick_dec_pf")]
    [InlineData("skip_then_pick_fix_pf")]
    [InlineData("skip_then_pick_rev_dec_pf")]
    [InlineData("skip_then_pick_rev_fix_pf")]
    [InlineData("vanish60_dec_pf")]
    [InlineData("vanish60_fix_pf")]
    public void W2_TheTargets_EqualTheKeyByItsClass_TheTornadoPullsOneTargetATick_FromTheTick35_TheWindowIs320By240Px(string name)
    {
        Play(name, (key, run) =>
        {
            var cls = WindTome2Key.Classes[name];
            var keyPushes = key.Rows.Sum(r => r.Push.Count);

            // The pushes begin at the tick 35, never at the birth (the first C65 is at S + 1), and their tick and case are the key's (the ring changes the target after its contact).
            var firstPush = run.Pushes.Where(p => p.Value.Count > 0).Select(p => p.Key).DefaultIfEmpty(0).Min();
            if (keyPushes > 0)
            {
                Assert.True(firstPush >= 35, $"first push at {firstPush}");
                Assert.Equal(key.Rows.First(r => r.Push.Count > 0).Tick, firstPush);
            }

            if (cls.Class != WindTome2Key.KeyClass.R)
            {
                Assert.Equal(keyPushes, PushCount(run));
            }

            // One target at most a tick.
            Assert.All(run.Pushes.Values, l => Assert.True(l.Count <= 1));
            Assert.Equal(242, Freed(run));
            Assert.Equal(34, run.Lives(WindTome2Run.Tornado).Single()[0].Tick);
        });
    }

    [Theory]
    [InlineData("dx320_dec_pf", true)]
    [InlineData("dx321_dec_pf", false)]
    [InlineData("dy240_dec_pf", true)]
    [InlineData("dy241_dec_pf", false)]
    public void W2_TheWindowEdges_320PixelsEastWestAnd240NorthSouthArePulled_OnePixelMoreIsNot(string name, bool pulled)
    {
        Play(name, (_, run) =>
        {
            Assert.Equal(pulled, PushCount(run) > 0);
            Assert.Equal(pulled, run.Pushes.Values.Any(l => l.Any(p => p.Slot == 1)));
        });
    }

    [Fact]
    public void W2_TheOneTargetAtTheTick35_IsAtTheFirstPush_TheNumbersOfTheFacts_AndTheSecondTargetOfSkipThenPickIsTheOnePulled()
    {
        Play("one_far_fix_pf", (key, run) =>
        {
            // The first C65 pulls a target at (160, 100) px with (-139 008, +92 672); the key's pushes are those of the DLL up to the contact.
            Assert.Equal((1, -139008, 92672), run.Pushes[35].Single());
        });
        Play("skip_then_pick_fix_pf", (_, run) => Assert.Equal(2, run.Pushes[35].Single().Slot)); // the first (100, 360) is out of the window, the second (400, 100) too: the first inside is pulled (the slot 2 holds (400, 100) at 300 px).
        Play("skip_then_pick_rev_fix_pf", (_, run) => Assert.Equal(1, run.Pushes[35].Single().Slot));
    }

    // ------------------------------------------------------------------------------------------------------------------------------------------------------------------------
    // (w3) the highest case: the bound of the query is inclusive in production, the tornado holds the highest case.
    // ------------------------------------------------------------------------------------------------------------------------------------------------------------------------

    [Theory]
    [InlineData("topslot_fix_pf")]
    [InlineData("topslot_qfix_pf")]
    public void W3_ATargetBornAfterTheTornadoInAHigherCase_IsPulledFromTheTick35_TheInclusiveBoundOfProduction(string name)
    {
        Play(name, (key, run) =>
        {
            Assert.Equal(12, run.Pushes[35].Single().Slot);
            Assert.Equal(key.At(35).Push.Keys.Single(), run.Pushes[35].Single().Slot);
        });
    }

    // ------------------------------------------------------------------------------------------------------------------------------------------------------------------------
    // (w4) the wall and the step of the column 5: the comparison of D-H4E2-11 (P17): X exact from the contact, Y bounded.
    // ------------------------------------------------------------------------------------------------------------------------------------------------------------------------

    [Theory]
    [InlineData("wall_col5_block_dec_pf")]
    [InlineData("wall_col5_block_fix_pf")]
    [InlineData("wall_col5_enemylike_dec_pf")]
    [InlineData("wall_col5_enemylike_fix_pf")]
    [InlineData("step_col5_dec_pf")]
    [InlineData("step_col5_fix_pf")]
    public void W4_APulledTargetAgainstAWallOrAStep_StopsOnXAsTheKeyDoes_YStaysWithin8RawUnitsPlusThePushes_TheContactIsAtTheTick36(string name)
    {
        Play(name, (key, run) =>
        {
            Assert.True(WindTome2Key.Classes[name].Strict);
            Assert.Equal(36, key.ContactTick());

            // X is held at 156.000 px (10 223 616) from the arrival, ForceAdjusted from the tick after (R-EL-5), in the DLL as in the key.
            var x = run.Entities[40][1].PosX;
            Assert.Equal(10223616, x);
            Assert.Equal(1, run.Entities[40][1].Adjusted);
        });
    }

    // ------------------------------------------------------------------------------------------------------------------------------------------------------------------------
    // (w5) the four edges of the map: west and south exact, east and north in the class B (P16).
    // ------------------------------------------------------------------------------------------------------------------------------------------------------------------------

    [Theory]
    [InlineData("edge_west_dec_pf", 786432, null)]
    [InlineData("edge_west_fix_pf", 786432, null)]
    [InlineData("edge_east_dec_pf", 81002496, null)]
    [InlineData("edge_east_fix_pf", 81002496, null)]
    [InlineData("edge_south_dec_pf", null, 62390272)]
    [InlineData("edge_south_fix_pf", null, 62390272)]
    [InlineData("edge_north_dec_pf", null, null)]
    [InlineData("edge_north_fix_pf", null, null)]
    public void W5_TheEdgesOfTheMap_ClampTheTargetsPulledOutside_AsTheKeyDoes_WestAndSouthExactToTheLastLine(string name, int? x, int? y)
    {
        Play(name, (key, run) =>
        {
            var cls = WindTome2Key.Classes[name];
            Assert.Equal(name.Contains("west", StringComparison.Ordinal) || name.Contains("south", StringComparison.Ordinal) ? WindTome2Key.KeyClass.E : WindTome2Key.KeyClass.B, cls.Class);

            // The clamp of the edge, read on the DLL next to the key: the block born by the interface is marked HasLogicalZ and is clamped (12.000 px west, 1 236.000 px east, 952.000 px south).
            if (x is { } wantX)
            {
                Assert.Contains(run.Entities.Values, rows => rows.TryGetValue(1, out var row) && row.PosX == wantX);
            }

            if (y is { } wantY)
            {
                Assert.Contains(run.Entities.Values, rows => rows.TryGetValue(1, out var row) && row.PosY == wantY);
            }
        });
    }

    // ------------------------------------------------------------------------------------------------------------------------------------------------------------------------
    // (w6) the deep water under the target: without effect.
    // ------------------------------------------------------------------------------------------------------------------------------------------------------------------------

    [Theory]
    [InlineData("water_cols6_8_dec_pf")]
    [InlineData("water_cols6_8_fix_pf")]
    public void W6_TheDeepWaterUnderTheTarget_IsWithoutEffectOnTheTornadoAndItsPull_ClassB(string name)
    {
        Play(name, (key, run) =>
        {
            Assert.Equal(WindTome2Key.KeyClass.B, WindTome2Key.Classes[name].Class);
            Assert.True(PushCount(run) > 0);
            Assert.Equal(key.Rows.Sum(r => r.Push.Count), PushCount(run));
        });
    }

    // ------------------------------------------------------------------------------------------------------------------------------------------------------------------------
    // (w7) the 13 interruptions (R-EL-6): the animation 0x31 posed on the hero before the tick T.
    // ------------------------------------------------------------------------------------------------------------------------------------------------------------------------

    [Theory]
    [InlineData(10)]
    [InlineData(33)]
    [InlineData(34)]
    [InlineData(35)]
    [InlineData(36)]
    [InlineData(100)]
    [InlineData(190)]
    [InlineData(212)]
    [InlineData(213)]
    [InlineData(214)]
    [InlineData(215)]
    [InlineData(216)]
    [InlineData(230)]
    public void W7_AnInterruptionAtTheTickT_EqualsTheKey_TheItemFreedAtT_NoTornadoBeforeThe35_TheSixteenEffectsAndTheirForcesAndTheDrawsFrom35To214_TheHeroAndTheSound23OfTheKey(int tick)
    {
        Play($"hurt{tick}_pf", (key, run) =>
        {
            Assert.Equal(tick, key.Info.Hurt);
            Assert.Equal(0u, run.Hero[tick].ItemInUse); // the guard cancels at the tick T.
            Assert.Equal(tick, Freed(run));
            Assert.Contains("snd(23)", run.Events[tick]); // the injury's sound, at the tick of the poke.

            var tornadoes = run.Lives(WindTome2Run.Tornado);
            var effects = run.Events[tick].Count(e => e.StartsWith("fx(18,0,", StringComparison.Ordinal));
            if (tick <= 34)
            {
                Assert.Empty(tornadoes); // the poke at 34 precedes the birth.
                Assert.Equal(0, effects);
            }
            else if (tick <= 214)
            {
                // The annulation: the tornado is destroyed at the tick T, 16 effects 18 with their forces and 48 draws (plus the step of the end of the frame).
                var life = Assert.Single(tornadoes);
                Assert.Equal(tick, life[^1].Tick);
                Assert.Equal(EntityStatus.FlagToDestroy, life[^1].Status);
                Assert.Equal(16, effects);
                Assert.Equal(16, run.EffectForces[tick].Count);
                Assert.Equal(49, run.FrameSteps[tick]);
                Assert.Equal(48, Draws(run));
            }
            else
            {
                // T >= 215: the tornado is dead, nothing to cancel, the phase 2 answers 1 outside 0x34 (the hero was thrown out of it by the injury).
                Assert.Equal(0, effects);
                Assert.Equal(0, Draws(run));
            }
        });
    }

    // ------------------------------------------------------------------------------------------------------------------------------------------------------------------------
    // (w8) the table of the entities full, and one case free.
    // ------------------------------------------------------------------------------------------------------------------------------------------------------------------------

    [Fact]
    public void W8_TheTableFull_RefusesTheBirth_ThePointerIsNull_TheItemIsFreedAtTheTick34_NoDraw()
    {
        Play("full_table_pf", (_, run) =>
        {
            Assert.Empty(run.Lives(WindTome2Run.Tornado));
            Assert.Equal(34, Freed(run));
            Assert.Equal(0, Draws(run));
            Assert.Null(run.Hero[34].PointerSlot);
            Assert.Equal(3, run.Hero[34].Mp);
        });
    }

    [Fact]
    public void W8_OneFreeCase_HoldsTheTornadoInTheCase63_TheCountIs63()
    {
        Play("one_free_slot_pf", (_, run) =>
        {
            var life = Assert.Single(run.Lives(WindTome2Run.Tornado));
            Assert.Equal(63, life[0].Slot);
            Assert.Equal(34, life[0].Tick);
            Assert.Equal(63, run.Hero[34].PointerSlot);
            Assert.Equal(242, Freed(run));
        });
    }

    // ------------------------------------------------------------------------------------------------------------------------------------------------------------------------
    // (w9) a block that is not class A is neither pulled nor touched.
    // ------------------------------------------------------------------------------------------------------------------------------------------------------------------------

    [Fact]
    public void W9_ABlockThatIsNotClassA_IsNeitherPulledNorTouched()
    {
        Play("not_class_a_pf", (_, run) =>
        {
            Assert.Equal(0, PushCount(run));
            Assert.All(run.Hits.Values, h => Assert.Empty(h));
            Assert.Equal(242, Freed(run));
        });
    }

    [Fact]
    public void W9_ANotClassABlockNextToAClassAOne_TheClassAIsPulledAndTouched_TheOtherNever_ClassB()
    {
        Play("not_class_a_plus_class_a_pf", (_, run) =>
        {
            Assert.True(PushCount(run) > 0);
            Assert.All(run.Pushes.Values.SelectMany(l => l), p => Assert.Equal(2, p.Slot));
            Assert.All(run.Hits.Values.SelectMany(h => h), index => Assert.Equal(1, index)); // the index in the targets of the scenario: the second.
            Assert.NotEmpty(run.Hits.Values.SelectMany(h => h));
        });
    }

    // ------------------------------------------------------------------------------------------------------------------------------------------------------------------------
    // (w10) two and three ticks a frame: ADR-0066, only the ticks and the counts, never the positions.
    // ------------------------------------------------------------------------------------------------------------------------------------------------------------------------

    [Theory]
    [InlineData(2)]
    [InlineData(3)]
    public void W10_TheCastAt2And3TicksAFrame_HasTheTickOfTheBirth34_TheDeath214_TheRelease242_AndZeroDraws(int ticksPerFrame)
    {
        var key = WindTome2Key.Load("cast_pf");
        using var run = WindTome2Run.ForKey("w10-" + ticksPerFrame, key, WindTome2Run.SettingsOf("cast_pf"));

        run.Go(ticksPerFrame: ticksPerFrame);

        var life = Assert.Single(run.Lives(WindTome2Run.Tornado));
        Assert.Equal(34, life[0].Tick);
        Assert.Equal(214, life[^1].Tick);
        Assert.Equal(242, Freed(run));
        Assert.Equal(0, Draws(run, ticksPerFrame));
        Assert.Empty(run.Heard.Played);
    }

    // ------------------------------------------------------------------------------------------------------------------------------------------------------------------------
    // (w11) the table of the classes: the tc read in each key is the one of D-H4E2-12, and tcD equals it (checked on every played key by Play).
    // ------------------------------------------------------------------------------------------------------------------------------------------------------------------------

    [Fact]
    public void W11_TheTcReadInEveryKey_IsTheOneOfTheTable_ThePlayedKeysAre68_29E_35B_4R_43HaveATc_TopslotBinIsNotCompared()
    {
        var files = System.IO.Directory.GetFiles(System.IO.Path.GetDirectoryName(Alundra.Tests.Support.AnnexFiles.WindTome2Annex("disc/keys/manifest.txt"))!, "wind2_*.json");
        Assert.Equal(69, files.Length);
        var names = files.Select(f => System.IO.Path.GetFileNameWithoutExtension(f)["wind2_".Length..]).Order(StringComparer.Ordinal).ToList();
        Assert.Equal(WindTome2Key.Classes.Keys.Append("topslot_bin_pf").Order(StringComparer.Ordinal), names);

        foreach (var (name, cls) in WindTome2Key.Classes)
        {
            Assert.True(WindTome2Key.Load(name).ContactTick() == cls.Tc, $"{name}: tc {WindTome2Key.Load(name).ContactTick()?.ToString() ?? "none"} (table {cls.Tc?.ToString() ?? "none"})");
        }

        Assert.Null(WindTome2Key.Load("topslot_bin_pf").ContactTick());
        Assert.Equal(68, WindTome2Key.Classes.Count);
        Assert.Equal(29, WindTome2Key.Classes.Values.Count(c => c.Class == WindTome2Key.KeyClass.E));
        Assert.Equal(35, WindTome2Key.Classes.Values.Count(c => c.Class == WindTome2Key.KeyClass.B));
        Assert.Equal(4, WindTome2Key.Classes.Values.Count(c => c.Class == WindTome2Key.KeyClass.R));
        Assert.Equal(43, WindTome2Key.Classes.Values.Count(c => c.Tc is not null));
        Assert.Equal(6, WindTome2Key.Classes.Values.Count(c => c.Strict));
        Assert.Equal(204, WindTome2Key.Classes["edge_west_fix_pf"].Tc);
        Assert.Equal(200, WindTome2Key.Classes["edge_south_fix_pf"].Tc);
    }

    [Theory]
    [InlineData("three_dec_pf", 203)]
    [InlineData("three_fix_pf", 196)]
    [InlineData("tie2_dec_pf", 191)]
    [InlineData("tie2_fix_pf", 192)]
    [InlineData("two_wrong_order_dec_pf", 199)]
    [InlineData("two_wrong_order_fix_pf", 184)]
    public void W11_TheKeysWhoseTcDiffersBetweenTheDecAndTheFixCase_HaveEachTheirOwn(string name, int tc)
    {
        Assert.Equal(tc, WindTome2Key.Load(name).ContactTick());
        Assert.Equal(tc, WindTome2Key.Classes[name].Tc);
    }
}
