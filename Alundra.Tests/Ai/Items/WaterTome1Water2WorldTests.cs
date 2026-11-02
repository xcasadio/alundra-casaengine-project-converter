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
/// E20.h4f2 T1, phase A (docs/plan-e20-heros.md section 1.31.10, the world tests (w1) to (w10); rule R-EL-4): the water tome 2 in the real world of map 14 (<see cref="WaterTome1Run"/> made generic on the object: <see cref="WaterTome1Run.ForWater2Key"/>), the Circle pressed at the tick 1 with the tome 46 given and equipped, the magic and the life of the key, the generator at the seed of the key,
/// the blocks of the sprite 25 born by the interface at the first free cells (class A, <c>Hp</c> 5000). The tome is cast by the three seams of h0a (the start of the tomes of h4a, <see cref="WaterTome1Ai.Drive(EntityScriptProxy, uint)"/>, <see cref="WaterTome1Ai.Cancel(EntityScriptProxy)"/>); C75 is the test handler of the bench, with the three settings of the key's row of the plan's table (D-H4F1-11).
/// The expected values are the 85 keys of the discovery and the 11 retained of the 12 of the critic (the real code of the binary with the slot index words written and the generator stepped after each frame, R-EL-1, R-EL-2). EVERY KEY IS A NAMED CASE of its test. What is compared, and when: <see cref="WaterTome1Compare"/> (the columns of h4f1, R-EL-8: <c>FinalForceX/Y</c> against <c>dc</c>/<c>e0</c>; the family 7 of
/// the effects read at the line t + 1, D-H4F2-11; the eight rings of the full heal as a set, D-H4F2-9, which is the one line of difference the heal keys have with the DLL's reading). <b>Which bench the tests observe</b>: the orbs and the blocks are born by the interface (<c>HasLogicalZ</c>), as the game births the orbs; the hero is the real hero of <see cref="HitArena"/>, born from the map, NOT marked (the game's too,
/// O-E19-17), but for the second pass of <c>walk_west_to_edge</c> (D-H4F2-10); a block born from the load of a map is not clamped and the bench does not claim it.
/// </summary>
[Collection(MusicPlayerSingletonCollection.Name)]
public sealed class WaterTome1Water2WorldTests : IDisposable
{
    public WaterTome1Water2WorldTests() => Reset();

    public void Dispose() => Reset();

    private static void Reset()
    {
        PlayerManager.ItemStartForTests = null;
        PlayerManager.ItemDriverForTests = null;
        PlayerManager.ItemCancelForTests = null;
        NativeEffects.CreatedForTests = null;
        GameState.Instance.ResetForTests();
        GameState.Instance.PlayerControlFlags = 0;
        GameState.Instance.LowHpAlarmCounter = 0;
        WarpDirector.Instance.ResetForTests();
    }

    private static void AssertEqual(List<string> wrong) => Assert.True(wrong.Count == 0, WaterTome1Compare.Show(wrong));

    /// <summary>The options of every key of the water tome 2: the rings of the full heal read as a set (D-H4F2-9).</summary>
    private static WaterTome1Compare.Options Opts(int? last = null, int? hurt = null, int? orbsSkippedAt = null, bool releasedOnce = false, int? heroSkippedAt = null, int animSkipUntil = 0)
        => new(last, hurt, orbsSkippedAt, releasedOnce, heroSkippedAt, animSkipUntil, Rings: true);

    /// <summary>Plays the key <paramref name="name"/>: the whole comparison (the options say what of it), then the claims of the test.</summary>
    private static void Play(string name, WaterTome1Compare.Options? options = null, Action<WaterTome1Key, WaterTome1Run>? claims = null, bool heroLogicalZ = false)
    {
        var key = WaterTome1Key.LoadWater2(name);
        using var run = WaterTome1Run.ForWater2Key(name, key, heroLogicalZ: heroLogicalZ);

        run.Go();

        AssertEqual(WaterTome1Compare.Everything(key, run, options ?? Opts()));
        claims?.Invoke(key, run);
    }

    private static int Freed(WaterTome1Run run) => Enumerable.Range(1, run.LastTick).FirstOrDefault(t => run.Hero[t].ItemInUse == 0);

    private static int Freed(WaterTome1Key key) => Enumerable.Range(1, key.LastTick).FirstOrDefault(t => key.At(t).Item.InUse == 0);

    private static int Draws(WaterTome1Run run, int ticksPerFrame = 1)
        => Enumerable.Range(0, (run.LastTick + ticksPerFrame - 1) / ticksPerFrame).Sum(f => run.FrameSteps[Math.Min((f + 1) * ticksPerFrame, run.LastTick)]) - run.LastTick;

    private static int DrawsAt(WaterTome1Run run, int tick) => run.FrameSteps[tick] - 1;

    private static List<WaterTome1Run.EntityRow> OrbsAt(WaterTome1Run run, int tick) => run.Entities[tick].Values.Where(r => r.SpriteType == WaterTome1Run.Orb).OrderBy(r => r.Slot).ToList();

    private static int Fx26(WaterTome1Run run, int tick) => run.Created[tick].Count(e => e.StartsWith("fx(26,", StringComparison.Ordinal));

    // ------------------------------------------------------------------------------------------------------------------------------------------------------------------------
    // (w1) the whole cast: two seeds, the magic, the five lives. The heal of the phase 1 is at the tick 172 whatever the life (D-H4F2-5).
    // ------------------------------------------------------------------------------------------------------------------------------------------------------------------------

    [Theory]
    [InlineData("cast", 4, 12, 3)]
    [InlineData("cast_seedB", 4, 12, 3)]
    [InlineData("cast_hpfull", 12, 12, 3)]
    [InlineData("cast_hpover", 13, 12, 3)]
    [InlineData("cast_hpcap", 11, 12, 3)]
    [InlineData("cast_hpbig", 1, 40, 3)]
    [InlineData("cast_pm1", 4, 12, 0)]
    [InlineData("crit2_cast_hp1of1", 1, 1, 3)]
    public void W1_TheWaterTome2_EqualsTheKey_EveryTickEveryColumn_SixOrbsAreBornAt42To142_TheFullHealIsAt172_ThePoseAt202_TheReleasesAt352And392_TheItemIsFreedAt393(string name, int hpBefore, int hpAfter, int mpAfter)
    {
        Play(name, null, (key, run) =>
        {
            var lives = run.Lives(WaterTome1Run.Orb);
            Assert.Equal(new[] { 42, 62, 82, 102, 122, 142 }, lives.Select(l => l[0].Tick));
            Assert.Equal(new[] { 1, 2, 3, 4, 5, 6 }, lives.Select(l => l[0].Slot));
            Assert.All(lives, l => Assert.Equal(EntityStatus.Normal, l[0].Status)); // the status 2 at the end of the tick of the birth.
            Assert.All(lives, l => Assert.Equal((6553600, 6553600), (l[0].PosX, l[0].PosY))); // born at the hero's feet (100, 100) px, 8 px above him.

            // The heal: the life to the maximum at the tick 172 (even full, even above it, 13/12 -> 12), the sound 48 once and never the 49, no number drawn; the magic spent once.
            Assert.Equal(hpBefore, run.Hero[171].Hp);
            Assert.Equal(hpAfter, run.Hero[172].Hp);
            Assert.Equal(new[] { (172, 48) }, run.Heard.Played.Where(p => p.Sfx is 48 or 49).ToArray());
            Assert.Equal(0, DrawsAt(run, 172));
            Assert.Equal(8, run.NewSlots[173].Count(f => f.Effect == 14));
            Assert.Equal(0x33u, run.Hero[201].TargetAnimation);
            Assert.Equal(0x34u, run.Hero[202].TargetAnimation);
            Assert.Equal(0u, run.Hero[228].TargetAnimation); // Alundra is free from the tick 228 while the item stays in use.
            Assert.Equal(393, Freed(run));
            Assert.Equal(393, Freed(key));
            Assert.Equal(mpAfter, run.Hero[393].Mp);

            // The releases at 352 and 392: the flags 0x32134 and the Z force 622 592 at the end of the tick, three numbers drawn each (no target), the groups landing at 392 and 432.
            Assert.All(OrbsAt(run, 352).Where(o => o.Slot <= 3), o => Assert.Equal((0x32134u, 622592), (o.Flags, o.ForceZ)));
            Assert.All(OrbsAt(run, 392).Where(o => o.Slot >= 4), o => Assert.Equal((0x32134u, 622592), (o.Flags, o.ForceZ)));
            Assert.Equal((3, 3), (DrawsAt(run, 352), DrawsAt(run, 392)));
            Assert.Equal(6, Draws(run));
            Assert.Equal(new[] { 392, 392, 392, 432, 432, 432 }, Enumerable.Range(1, 6).Select(slot => Enumerable.Range(353, 100).First(t => run.Entities[t].TryGetValue(slot, out var o) && o.SpriteType == WaterTome1Run.Orb && o.Status == EntityStatus.FlagToDestroy)));
            Assert.Equal(6, run.Counts[352]);
            Assert.Equal(6, run.Counts[392]);
        });
    }

    [Fact]
    public void W1_TheBirthWordsOfTheSixOrbs_AndTheFirstPassOfTheOrbs_AreThoseOfTheKey_TheBigOnesAtTheAngles64_53_42_TheSmallOnesAtTheNegativeAngles()
    {
        Play("cast", null, (_, run) =>
        {
            var lives = run.Lives(WaterTome1Run.Orb);
            var words = lives.Select(l => (l[0].Plus274, l[0].Plus27C, l[0].Word280, l[0].Word284, l[0].Word288, l[0].Word28C, l[0].Word290)).ToArray();
            var want = new[] { (3584, 0, 8, 1, 0, 64, 310), (3584, 0, 8, 1, 0, 53, 290), (3584, 0, 8, 1, 0, 42, 270), (2048, 32, -6, 1, 0, -216, 290), (2048, 32, -6, 1, 0, -251, 270), (2048, 32, -6, 1, 0, -30, 250) };
            Assert.Equal(want, words);
            Assert.All(lives, l => Assert.Equal((0x32034u, 524289), (l[0].Flags, l[0].PosZ))); // the DLL's Z is the binary's minus 1.
            Assert.Equal((64, 72, 309, 6601792, 6547328), (run.Entities[43][1].Word288, run.Entities[43][1].Word28C, run.Entities[43][1].Word290, run.Entities[43][1].PosX, run.Entities[43][1].PosY));
            Assert.Equal(new[] { 34, 255, 220 }, new[] { run.Entities[103][4].Word28C, run.Entities[123][5].Word28C, run.Entities[143][6].Word28C });
            Assert.Equal((96, 34, 289), (run.Entities[103][4].Word288, run.Entities[103][4].Word28C, run.Entities[103][4].Word290));
            Assert.Equal((-56736, 31104), (run.Entities[143][6].FinalX, run.Entities[143][6].FinalY));
        });
    }

    [Fact]
    public void W1_TheAlarmOfTheLowLife_HeardAtTheTicks1_47_93_139_AndNoOther_TheHealOf1To40At172PlaysTheSound48_AllSessionLong()
    {
        Play("cast_hpbig", null, (_, run) =>
        {
            Assert.Equal(new[] { 1, 47, 93, 139 }, run.Heard.Played.Where(p => p.Sfx == 400).Select(p => p.Tick));
            Assert.Equal(40, run.Hero[172].Hp);
            Assert.Equal(new[] { 172 }, run.Heard.Played.Where(p => p.Sfx == 48).Select(p => p.Tick));
        });
    }

    // ------------------------------------------------------------------------------------------------------------------------------------------------------------------------
    // (w2) the targets in the binary mode, (w2c) the four _qfix at the settings of production.
    // ------------------------------------------------------------------------------------------------------------------------------------------------------------------------

    [Theory]
    [InlineData("tgt_orbit_touch")]
    [InlineData("tgt_orbit_touch_south")]
    [InlineData("tgt_orbit_touch_far")]
    [InlineData("tgt_drop_near")]
    [InlineData("tgt_drop_far")]
    [InlineData("tgt_drop_edge119")]
    [InlineData("tgt_drop_edge121")]
    [InlineData("tgt_three")]
    [InlineData("tgt_two_wrong_order")]
    [InlineData("tgt_topslot")]
    [InlineData("tgt_vanish_before_release1")]
    [InlineData("tgt_vanish_before_release2")]
    public void W2_TheTargetsInTheBinaryMode_EqualTheKey_TheQueryAsksTheBinarysBoundAndSort_TheFirstResultAimsTheDrop(string name)
    {
        Assert.Equal(new WaterTome1Run.Settings(false, 3, false), WaterTome1Run.SettingsOf(name));
        Play(name, null, (key, run) =>
        {
            Assert.Equal(Freed(key), Freed(run));
            Assert.Equal(key.Rows.Sum(r => r.Draws), Draws(run));
            if (name is "tgt_drop_near" or "tgt_three" or "tgt_topslot")
            {
                Assert.All(new[] { 351, 352, 353, 391, 392, 393 }, t => Assert.Equal(key.At(t).Count, run.Counts[t])); // P17 (D-H4F1-12 (5)): the stored count at the ticks of the two releases.
            }
        });
    }

    [Theory]
    [InlineData("tgt_two_wrong_order_qfix")]
    [InlineData("tgt_topslot_qfix")]
    [InlineData("tgt_drop_near_qfix")]
    [InlineData("tgt_three_qfix")]
    public void W2c_TheFourCorrectedQueries_EqualTheirKeys_AtTheSettingsOfProduction_InclusiveBoundAndSortFromTwo(string name)
    {
        Assert.Equal(new WaterTome1Run.Settings(true, 2, false), WaterTome1Run.SettingsOf(name));
        Play(name, null, (key, run) => Assert.Equal(key.Rows.Sum(r => r.Draws), Draws(run)));
    }

    [Fact]
    public void W2_TheOrbTouchesTheBlockAtTheTicks68_93_118_143_168_193_TheCounterOfTheTouchIs25_NineNumbersAreDrawn_TheOrbDiesAtTheTickAfter_TheItemIsFreedAt229_NextToTheDropsThatAimOrDrawThree()
    {
        Play("tgt_orbit_touch", null, (_, run) =>
        {
            var hits = Enumerable.Range(1, run.LastTick).Where(t => run.Hits[t].Count > 0).ToList();
            Assert.Equal(new[] { 68, 93, 118, 143, 168, 193 }, hits);
            Assert.All(hits, t => Assert.Equal(9, DrawsAt(run, t)));
            Assert.Equal(25, run.Entities[68][1].CollisionCounter); // the block is the case 1, the orbs 2 to 4.
            Assert.Equal(EntityStatus.Normal, run.Entities[68][2].Status);
            Assert.Equal(EntityStatus.FlagToDestroy, run.Entities[69][2].Status);
            Assert.Equal(229, Freed(run));
        });
        Play("tgt_drop_near", null, (key, run) => Assert.Equal(22, Draws(run))); // the key's 22: the touches and the releases, the near target aimed at.
        Play("tgt_drop_far", null, (key, run) => Assert.Equal(6, Draws(run))); // out of the 120 px: three random directions at each release.
    }

    // ------------------------------------------------------------------------------------------------------------------------------------------------------------------------
    // (w3) the walks and the jump.
    // ------------------------------------------------------------------------------------------------------------------------------------------------------------------------

    [Fact]
    public void W3_TheHeroWalksEast_TheOrbsFollowHimByThePushOfThePreviousTick_EqualsTheKey()
    {
        Play("walk_east", null, (_, run) =>
        {
            Assert.True(run.Hero[310].PosX > run.Hero[234].PosX);
            Assert.All(Enumerable.Range(236, 74), t => Assert.All(OrbsAt(run, t), o => Assert.Equal(EntityStatus.Normal, o.Status)));
        });
    }

    [Fact]
    public void W3_TheHeroWalksSouthWest_TheOrbsFollowHim_EqualsTheKey()
    {
        Play("walk_south_west", null, (_, run) =>
        {
            Assert.True(run.Hero[275].PosY > run.Hero[234].PosY);
            Assert.True(run.Hero[275].PosX < run.Hero[234].PosX);
        });
    }

    [Fact]
    public void W3_TheHeroJumpsAt240_TheLandingOfTheHeroCreatesThreeEffects7ReadAtTheLine262_TheKeyListsThemAtTheLine261_EqualsTheKey()
    {
        Play("jump240", null, (key, run) =>
        {
            // D-H4F2-11: the family 7 is read as the new slots of the reservoir at t + 1, the places equal to the key's; the draws of the landing are the key's (ADR-0117).
            var keyEffects = key.At(261).Events.Where(e => e.StartsWith("fx(id=7,", StringComparison.Ordinal)).ToList();
            Assert.Equal(3, keyEffects.Count);
            Assert.Equal(new[] { "fx(7,0,6553600,6553600,1)", "fx(7,0,6553600,6553600,1)", "fx(7,0,6553600,6553600,1)" }, run.NewSlots[262].Where(f => f.Effect == 7).Select(f => f.Text).ToArray());
            Assert.Contains(run.Hero.Values, h => h.PosZ > 0 && h.Tick is >= 240 and <= 261); // the hero did jump.
            Assert.Equal(12, Draws(run)); // the key's: 6 of the two releases and 6 of the landing and the jump.
        });
    }

    // ------------------------------------------------------------------------------------------------------------------------------------------------------------------------
    // (w3) and (w8): an orb against the scenery (R-EL-9, Q-ORBE-MUR answer B, D-E20-99): the columns of the key to the line min(tc, tcD) - 1, then the four invariants of the DLL.
    // ------------------------------------------------------------------------------------------------------------------------------------------------------------------------

    private static void PlayContact(string name, int tc, int tm, int rel, int contactOfTheDll)
    {
        var key = WaterTome1Key.LoadWater2(name);
        using var run = WaterTome1Run.ForWater2Key(name, key);

        run.Go();

        // tc (the key) and tcD (the DLL) are within one tick (R-EL-5): a key out of the rule, or a tcD absent or farther, is a stop of the slice.
        var keyContact = key.ContactTick();
        var dllContact = run.ContactTick();
        Assert.Equal(tc, keyContact);
        Assert.NotNull(dllContact);
        Assert.True(Math.Abs(dllContact!.Value - keyContact!.Value) <= 1, $"tc {keyContact}, tcD {dllContact}");
        Assert.Equal(contactOfTheDll, dllContact.Value);

        // Every column of the key, exactly, to the line min(tc, tcD) - 1 (R-EL-8: FinalForceX/Y against dc/e0 included).
        AssertEqual(WaterTome1Compare.Everything(key, run, Opts(last: Math.Min(keyContact.Value, dllContact.Value) - 1)));

        // (a) no orb lives at the line tm + 2 (tm is the last line of a living orb in the key, its death is at tm + 1; R-EL-5 allows one tick).
        Assert.Equal(tm, Enumerable.Range(1, key.LastTick).Last(t => key.At(t).Ents.Values.Any(e => e.Type == WaterTome1Run.Orb && e.Status == 2)));
        Assert.DoesNotContain(OrbsAt(run, tm + 2), o => o.Status == EntityStatus.Normal);

        // (b) the item is freed at the line rel + 1 at the latest and not before the floor of the table without an orb (229: the heal call 60 of the phase 1 at 202 and the 26 ticks of the pose).
        Assert.Equal(rel, Freed(key));
        Assert.InRange(Freed(run), 229, rel + 1);

        // (c) the last line: the life and the magic equal the key's (the heal of the line 172, the magic spent).
        Assert.Equal((key.At(key.LastTick).Hero.Hp, key.At(key.LastTick).Item.Mp), (run.Hero[key.LastTick].Hp, run.Hero[key.LastTick].Mp));
    }

    [Fact]
    public void W8_AnOrbAgainstTheWallOfTheColumn5_EqualsTheKeyToTheLineBeforeTheContact_ThenDiesEarlier_TheItemIsFreedAt229_TheLifeAndTheMagicEndAsTheKeys()
        => PlayContact("wall_col5", tc: 69, tm: 163, rel: 229, contactOfTheDll: 69);

    [Fact]
    public void W8_AnOrbAgainstTheStepOf16PixelsOfTheColumn5_EqualsTheKeyToTheLineBeforeTheContact_ThenDiesEarlier()
        => PlayContact("step_hb1_col5_9", tc: 69, tm: 163, rel: 229, contactOfTheDll: 69);

    [Fact]
    public void W8_AnOrbAgainstTheWallOfTheColumn3_WhereTheBoxOfTheBirthAlreadyTouches_EqualsTheKeyToTheLineBeforeTheContact_ThenDiesEarlier()
        => PlayContact("wall_col3", tc: 43, tm: 143, rel: 229, contactOfTheDll: 43);

    [Fact]
    public void W3_TheHeroWalksNorthIntoTheWall_TheOrbsGoAgainstIt_EqualsTheKeyToTheLineBeforeTheContact_TheItemIsFreedBetween229And260()
        => PlayContact("walk_north_into_wall", tc: 79, tm: 257, rel: 259, contactOfTheDll: 79);

    [Fact]
    public void W8_TheDeepWaterOfTheColumns5To12_ChangesNothingBut_TheSlope4OfTheOrbsThatLandThere_EqualsTheKey()
    {
        Play("water_cols5_12", null, (key, run) =>
        {
            var inWater = key.Rows.SelectMany(r => r.Ents.Values.Where(e => e.Type == WaterTome1Run.Orb && e.Slope == 4)).Count();
            Assert.Equal(8, inWater);
            Assert.Equal(inWater, Enumerable.Range(1, run.LastTick).Sum(t => OrbsAt(run, t).Count(o => o.Slope == 4)));
            Assert.Equal(393, Freed(run));
        });
    }

    [Fact]
    public void W8_TheHeroInTheDeepWater_FreesTheItemAtTheTick2ByTheGuardOfThePilot_TheMagicIsSpent_NoOrbIsEverBorn()
    {
        Play("hero_in_water_cols3_5", null, (_, run) =>
        {
            Assert.Equal(2, Freed(run));
            Assert.Equal(3, run.Hero[2].Mp);
            Assert.Contains(Enumerable.Range(1, 10), t => run.Hero[t].TargetAnimation == 0x1Du); // the animation of the water, the key's.
            Assert.Empty(run.Lives(WaterTome1Run.Orb));
            Assert.Equal(0, Draws(run));
        });
    }

    // ------------------------------------------------------------------------------------------------------------------------------------------------------------------------
    // (w4) the Circle held: the defect D-W1 at ReleaseOnce false, the corrected release at true; the new tome.
    // ------------------------------------------------------------------------------------------------------------------------------------------------------------------------

    [Theory]
    [InlineData("circle_tap_200", 398, 6)]
    [InlineData("circle_hold_330_360", 424, 6)]
    [InlineData("circle_hold_352_356", 398, 6)]
    [InlineData("circle_hold_392_396", 398, 6)]
    [InlineData("crit2_hold_375_400", 419, 6)]
    [InlineData("crit2_hold_375_400_circfix", 419, 6)]
    public void W4_ACircleHeld_FreezesTheDurations_TheReleasesAreLaterByTheTicksHeld_TheItemIsFreedLater(string name, int freed, int draws)
    {
        Play(name, null, (key, run) =>
        {
            Assert.Equal(freed, Freed(run));
            Assert.Equal(freed, Freed(key));
            Assert.Equal(draws, Draws(run));
            Assert.Equal(new WaterTome1Run.Settings(false, 3, name.EndsWith("circfix", StringComparison.Ordinal)), WaterTome1Run.SettingsOf(name));
        });
    }

    [Fact]
    public void W4_ACircleHeldFrom375To400_TheFirstGroupIsDeadOnLandingAt392_TheSecondIsReleasedAt418_TheItemIsFreedAt419()
    {
        Play("crit2_hold_375_400", null, (_, run) =>
        {
            Assert.Equal(392, Enumerable.Range(353, 100).First(t => run.Entities[t].Values.Any(o => o.SpriteType == WaterTome1Run.Orb && o.Slot <= 3 && o.Status == EntityStatus.FlagToDestroy)));
            Assert.Equal(418, Enumerable.Range(395, 60).First(t => OrbsAt(run, t).Any(o => o.Slot >= 4 && o.Flags == 0x32134u)));
            Assert.Equal(419, Freed(run));
        });
    }

    [Fact]
    public void W4_TheCircleHeldFromTheTick1To300_FreezesTheDurationsOfTheOrbsFromTheirBirths_TheItemIsNeverFreedInTheRun_NoLandingNoRelease()
    {
        Play("crit2_hold_1_300", null, (key, run) =>
        {
            Assert.Equal(0, Freed(run));
            Assert.Equal(0, Freed(key));
            Assert.Equal(0, Draws(run));
            Assert.DoesNotContain(Enumerable.Range(1, run.LastTick), t => OrbsAt(run, t).Any(o => o.Status == EntityStatus.FlagToDestroy));
        });
        Play("crit2_hold_1_300_circfix", null, (key, run) => Assert.Equal(0, Freed(run)));
    }

    [Fact]
    public void W4_TheCircleHeldFrom353_TheDefectOfTheBinary_ReleasesTheFirstGroupAgainAtEveryTick_ThreeDrawsEach_TheLandingIsAt407AndNotAt392_TheItemIsFreedAt401()
    {
        Assert.False(WaterTome1Run.SettingsOf("circle_hold_353_360").ReleaseOnce);
        Play("circle_hold_353_360", null, (key, run) =>
        {
            Assert.All(Enumerable.Range(352, 9), t => Assert.Equal(3, DrawsAt(run, t)));
            Assert.Equal(407, Enumerable.Range(353, 100).First(t => OrbsAt(run, t).Any(o => o.Slot <= 3 && o.Status == EntityStatus.FlagToDestroy)));
            Assert.Equal(401, Freed(run));
            Assert.Equal(30, Draws(run));
        });
    }

    [Fact]
    public void W4_TheCorrectedRelease_TheCircleHeldFrom353_ReleasesOnce_TheLandingIsAt392_TheItemIsFreedAt401()
    {
        Assert.True(WaterTome1Run.SettingsOf("circle_hold_353_360_circfix").ReleaseOnce);
        Play("circle_hold_353_360_circfix", null, (_, run) =>
        {
            Assert.Equal(392, Enumerable.Range(353, 100).First(t => OrbsAt(run, t).Any(o => o.Slot <= 3 && o.Status == EntityStatus.FlagToDestroy)));
            Assert.Equal(401, Freed(run));
            Assert.Equal(6, Draws(run));
        });
    }

    [Fact]
    public void W4_TheCircleHeldFrom393_TheDefect_ReleasesTheSmallOrbsAgain_AndTheSamePressStartsTheNewTome_PM3To2_TheLandingsAreAt442And443()
    {
        Assert.False(WaterTome1Run.SettingsOf("circle_hold_393_400").ReleaseOnce);
        Play("circle_hold_393_400", null, (_, run) =>
        {
            AssertNewTome(run, 393);
            Assert.Equal(2, run.Hero[460].Mp);
            Assert.Equal(30, Draws(run));
            Assert.Equal((432, 443, 442), (DeathOf(run, 5, 393), DeathOf(run, 4, 393), DeathOf(run, 6, 393))); // the small orbs released again land late (the key's deaths 5@432, 6@442, 4@443).
        });
    }

    [Fact]
    public void W4_TheCorrectedRelease_TheCircleHeldFrom393_ReleasesOnce_TheNewTomeStarts_TheSmallOrbsLandAt432()
    {
        Assert.True(WaterTome1Run.SettingsOf("circle_hold_393_400_circfix").ReleaseOnce);
        Play("circle_hold_393_400_circfix", null, (_, run) =>
        {
            AssertNewTome(run, 393);
            Assert.Equal(2, run.Hero[460].Mp);
            Assert.Equal(6, Draws(run));
            Assert.Equal((432, 432, 432), (DeathOf(run, 4, 393), DeathOf(run, 5, 393), DeathOf(run, 6, 393)));
        });
    }

    /// <summary>The first line from <paramref name="from"/> where the orb of the case <paramref name="slot"/> is at the status 4.</summary>
    private static int DeathOf(WaterTome1Run run, int slot, int from)
        => Enumerable.Range(from, run.LastTick - from + 1).First(t => run.Entities[t].TryGetValue(slot, out var o) && o.SpriteType == WaterTome1Run.Orb && o.Status == EntityStatus.FlagToDestroy);

    private static void AssertNewTome(WaterTome1Run run, int tick)
    {
        // The same press starts a new tome at the tick that frees the old one: the item 0x2E again, the phase 0, the counter 0, the magic 3 to 2, the animation 0x32.
        var at = run.Hero[tick];
        Assert.Equal((0x2Eu, 0, 0, 2, 0x32u), (at.ItemInUse, at.Phase, at.Counter, at.Mp, at.TargetAnimation));
    }

    [Theory]
    [InlineData("crit2_recast394", 435, 455)]
    [InlineData("crit2_recast_late", 481, 501)]
    public void W4_ANewCastAfterTheFreeing_Tick394Or440_BirthsTwoOrbs_TheMagicGoesTo2_TheFirstCastIsIntact(string name, int firstBirth, int secondBirth)
    {
        Play(name, null, (key, run) =>
        {
            Assert.Equal(393, Freed(run));
            Assert.Equal(2, run.Hero[run.LastTick].Mp);
            Assert.Equal(new[] { firstBirth, secondBirth }, run.Lives(WaterTome1Run.Orb).Where(l => l[0].Tick > 400 && l[0].Tick <= key.LastTick).Select(l => l[0].Tick));
            Assert.Equal(6, Draws(run));
        });
    }

    [Fact]
    public void W4_TheNewCastOf394_InTheFlightOfTheSmallOrbs_BirthsItsFirstOrbInTheCase1_TheOldOnesLandAt432()
    {
        Play("crit2_recast394", null, (_, run) =>
        {
            Assert.Equal(new[] { 1 }, run.Lives(WaterTome1Run.Orb).Where(l => l[0].Tick == 435).Select(l => l[0].Slot));
            Assert.Equal(432, Enumerable.Range(393, 60).First(t => OrbsAt(run, t).Any(o => o.Slot >= 4 && o.Status == EntityStatus.FlagToDestroy)));
        });
    }

    // ------------------------------------------------------------------------------------------------------------------------------------------------------------------------
    // (w5) an interruption (R-EL-6): the animation 0x31 posed before the tick T, the 24 hurt keys, the new tome interrupted; the eight locks of D-H4F2-8.
    // ------------------------------------------------------------------------------------------------------------------------------------------------------------------------

    [Theory]
    [InlineData(10)]
    [InlineData(33)]
    [InlineData(34)]
    [InlineData(41)]
    [InlineData(42)]
    [InlineData(43)]
    [InlineData(62)]
    [InlineData(82)]
    [InlineData(83)]
    [InlineData(101)]
    [InlineData(102)]
    [InlineData(103)]
    [InlineData(122)]
    [InlineData(142)]
    [InlineData(143)]
    [InlineData(172)]
    [InlineData(173)]
    [InlineData(202)]
    [InlineData(203)]
    [InlineData(300)]
    [InlineData(352)]
    [InlineData(353)]
    [InlineData(392)]
    [InlineData(393)]
    public void W5_AnInterruptionAtTheTickT_CancelsTheTomeInThePhases0And1_EveryOrbAtTheStatus2GivesTheEffect26ThenIsDestroyed_TheItemIsFreedAtT_NoHealBefore173_TheOrbsOfThePhase2GoOn(int tick)
    {
        var name = "hurt" + tick;
        Play(name, Opts(hurt: tick), (key, run) =>
        {
            Assert.Equal(tick, key.Info.Hurt);
            Assert.Equal(Freed(key), Freed(run));
            var alive = key.At(tick - 1).Ents.Values.Count(e => e.Type == WaterTome1Run.Orb && e.Status == 2);
            if (tick <= 202)
            {
                // The guard of the phases 0 and 1: the item is freed at T, every orb alive gives its effect 26 (the cancellation of the water), no birth at T, and no heal when T is before it.
                Assert.Equal(tick, Freed(run));
                Assert.Equal(alive, Fx26(run, tick));
                Assert.Equal(alive, Enumerable.Range(1, run.LastTick).Sum(t => Fx26(run, t)));
                Assert.All(OrbsAt(run, tick), o => Assert.Equal(EntityStatus.FlagToDestroy, o.Status));
                Assert.Empty(OrbsAt(run, tick + 1));
            }
            else
            {
                // The phase 2 has no guard: the orbs go on, nothing is cancelled.
                Assert.Equal(0, Enumerable.Range(1, run.LastTick).Sum(t => Fx26(run, t)));
                Assert.Equal(key.At(tick + 1).Ents.Values.Count(e => e.Type == WaterTome1Run.Orb), OrbsAt(run, tick + 1).Count);
            }

            // The heal of the phase 1 is at 172: an interruption AT 172 cancels before it, from 173 the heal has taken place.
            Assert.Equal(tick <= 172 ? 0 : 1, run.Heard.Played.Count(p => p.Sfx == 48));
            if (tick == 202)
            {
                Assert.Equal(59, run.Hero[202].HealCounter); // annulled: no pose 0x34.
                Assert.NotEqual(0x34u, run.Hero[202].TargetAnimation);
            }
        });
    }

    /// <summary>The first line from which the hero's animation (target and current) equals the key's to the end of the key, after the line <paramref name="lockAt"/>: k of D-H4F2-8 is that line less T.</summary>
    private static int KOf(WaterTome1Key key, WaterTome1Run run, int lockAt)
    {
        var k = key.LastTick + 1;
        for (var t = key.LastTick; t > lockAt; t--)
        {
            var h = run.Hero[t];
            var kh = key.At(t).Hero;
            if (h.TargetAnimation != kh.AnimT || h.AnimationAtEnd != kh.AnimC)
            {
                break;
            }

            k = t;
        }

        return k - lockAt;
    }

    [Theory]
    [InlineData("lock200", 6, 4)]
    [InlineData("lock250", 6, 4)]
    [InlineData("lock352", 6, 4)]
    [InlineData("lock360", 6, 4)]
    [InlineData("lock100_one_free", 1, 4)]
    [InlineData("crit2_lock380", 6, 4)]
    [InlineData("crit2_lock392", 6, 4)]
    [InlineData("crit2_recast394_lock400", 3, 4)]
    public void W5_TheControlsLockedAtTheHeadOfTheTickT_CallTheCancellationInAnyPhase_TheOrbsGiveTheirEffect26InTheOrderOfTheCases_AreAtTheStatus4AtT_NoneAfter_TheItemIsFreed_TheLineTIsTheItemTheDrawsAndTheEffectsOnly(string name, int orbs, int status)
    {
        var lockAt = WaterTome1Run.LockOf(name)!.Value;
        var key = WaterTome1Key.LoadWater2(name);
        using var run = WaterTome1Run.ForWater2Key(name, key);

        run.Go();

        // D-H4F2-8: the line T of the key is the state of the critic's lock hook (an inference on the site): at T the item, the draws and the effects 26 are compared and no column of the hero; the animation of the hero from T + k, k measured on this key (1 on the eight); the orbs and the hero's X, Y and Z from T + 1.
        var k = KOf(key, run, lockAt);
        Assert.Equal(1, k);
        AssertEqual(WaterTome1Compare.Everything(key, run, Opts(orbsSkippedAt: lockAt, heroSkippedAt: lockAt, animSkipUntil: lockAt + k)));

        // The orbs that were Normal at T - 1 are at the status 4 at T in the DLL (an assertion without a key: the branch of the locked controls runs in MovePlayer and the orbs are destroyed there), none at T + 1.
        var normal = OrbsAt(run, lockAt - 1).Where(o => o.Status == EntityStatus.Normal).Select(o => o.Slot).ToList();
        Assert.Equal(orbs, normal.Count);
        Assert.Equal(normal, OrbsAt(run, lockAt).Select(o => o.Slot).ToList());
        Assert.All(OrbsAt(run, lockAt), o => Assert.Equal((EntityStatus)status, o.Status));
        Assert.Empty(OrbsAt(run, lockAt + 1));
        Assert.Equal(orbs, Fx26(run, lockAt));
        Assert.Equal(Freed(key), Freed(run));
        Assert.Equal(lockAt == 400 ? 393 : lockAt, Freed(run));
        Assert.Equal(key.At(lockAt).Draws, DrawsAt(run, lockAt));
    }

    [Fact]
    public void W5_TheLocksReadTheZOfTheEffects26InTheBinarysFrame_TheFlyingOrbsAtTheZ4587521And5570561_TheOnesOnTheGroundAt1_TheOnesOfTheOrbitAt524289()
    {
        static List<int> Zs(WaterTome1Run run, int tick) => run.Created[tick].Where(e => e.StartsWith("fx(26,", StringComparison.Ordinal)).Select(e => int.Parse(e.TrimEnd(')').Split(',')[^1], System.Globalization.CultureInfo.InvariantCulture)).ToList();
        Play("lock200", Opts(orbsSkippedAt: 200, heroSkippedAt: 200, animSkipUntil: 201), (_, run) => Assert.Equal(6, Zs(run, 200).Count(z => z == 524289)));
        Play("lock360", Opts(orbsSkippedAt: 360, heroSkippedAt: 360, animSkipUntil: 361), (_, run) => Assert.Equal(3, Zs(run, 360).Count(z => z == 4587521))); // the three big orbs in flight (impossible in the water 1).
        Play("crit2_lock380", Opts(orbsSkippedAt: 380, heroSkippedAt: 380, animSkipUntil: 381), (_, run) => Assert.Equal(3, Zs(run, 380).Count(z => z == 5570561)));
        Play("crit2_lock392", Opts(orbsSkippedAt: 392, heroSkippedAt: 392, animSkipUntil: 393), (_, run) => Assert.Equal((3, 3), (Zs(run, 392).Count(z => z == 1), Zs(run, 392).Count(z => z == 524289))));
        Play("crit2_recast394_lock400", Opts(orbsSkippedAt: 400, heroSkippedAt: 400, animSkipUntil: 401), (_, run) => Assert.Equal(3, Zs(run, 400).Count(z => z == 4587521)));
    }

    [Fact]
    public void W5_TheControlsLockedAtTheTick100With62Blocks_CancelTheOrbOfTheCase63_TheCountIncluded_TheCountGoesFrom63To62_TheItemIsFreedAt100()
    {
        Play("lock100_one_free", Opts(orbsSkippedAt: 100, heroSkippedAt: 100, animSkipUntil: 101), (key, run) =>
        {
            Assert.Equal(100, Freed(run));
            Assert.Equal(63, run.Counts[99]);
            Assert.Equal(62, run.Counts[100]); // the count does not hold the cases at the status 4 (D-H4D2-5), as the key's.
            Assert.Equal(62, run.Counts[101]);
            Assert.Equal(new[] { 63 }, OrbsAt(run, 99).Select(o => o.Slot));
            Assert.Single(run.Created[100]);
            Assert.All(Enumerable.Range(1, key.LastTick), t => Assert.Equal(key.At(t).Count, run.Counts[t]));
        });
    }

    [Fact]
    public void W5_TheNewTomeInterruptedAt400_DestroysTheThreeOrbsInFlightOfTheFirstCast_ThreeEffects26_TheHealCounterStaysAt60_TheHeroIsFreeAt415()
    {
        Play("crit2_recast394_hurt400", Opts(hurt: 400), (key, run) =>
        {
            Assert.Equal((0x2Eu, 0, 2), (run.Hero[394].ItemInUse, run.Hero[394].Phase, run.Hero[394].Mp)); // the new tome of the same press.
            Assert.Equal(3, Fx26(run, 400));
            Assert.All(run.Created[400].Where(e => e.StartsWith("fx(26,", StringComparison.Ordinal)), e => Assert.EndsWith(",4587521)", e)); // the three small orbs in flight, in the binary's frame of Z.
            Assert.Contains(run.Heard.Played, p => p.Tick == 400 && p.Sfx == 23);
            Assert.Equal(60, run.Hero[400].HealCounter); // D-H4F1-3: the heal counter of the first cast stays until the sentinel of the new cast.
            Assert.Equal(0x31u, run.Hero[400].TargetAnimation);
            Assert.Equal(0u, run.Hero[415].TargetAnimation);
            Assert.Equal(Freed(key), Freed(run));
        });
    }

    // ------------------------------------------------------------------------------------------------------------------------------------------------------------------------
    // (w6) the seven edges of the map, and the hero against the edge.
    // ------------------------------------------------------------------------------------------------------------------------------------------------------------------------

    [Theory]
    [InlineData("edge_west_x20", 58, true, 589824)]
    [InlineData("edge_north_y10", 52, false, 393216)]
    [InlineData("edge_east_x1235", 68, true, 81133568)]
    [InlineData("edge_south_y950", 61, false, 62455808)]
    public void W6_AnOrbAtTheEdgeOfTheMap_IsClampedByTheStep_DiesWithForceAdjusted1_AtTheTickOfTheKey_TheSixOrbsAreDead_TheItemIsFreedAt229(string name, int death, bool xAxis, int clamped)
    {
        Play(name, null, (_, run) =>
        {
            var first = Enumerable.Range(1, run.LastTick).First(t => OrbsAt(run, t).Any(o => o.Status == EntityStatus.FlagToDestroy));
            Assert.Equal(death, first);
            var dead = OrbsAt(run, first).First(o => o.Status == EntityStatus.FlagToDestroy);
            Assert.Equal(clamped, xAxis ? dead.PosX : dead.PosY);
            Assert.Equal(1, dead.Adjusted);
            Assert.Equal(229, Freed(run));
        });
    }

    [Fact]
    public void W6_TheFinalForceOfAnOrbAtTheWestEdge_IsTheClampedStep_MinusTheBrokenOnes_AtTheLines57And58_EqualsDcOfTheKey_R_EL_8()
    {
        Play("edge_west_x20", null, (key, run) =>
        {
            Assert.Equal(-86528, run.Entities[57][1].FinalX);
            Assert.Equal(-86528, run.Entities[58][1].FinalX);
            Assert.Equal(EntityStatus.FlagToDestroy, run.Entities[58][1].Status);
            Assert.Equal(1, run.Entities[57][1].Adjusted);
            Assert.Equal(-86528, key.At(57).Ents[1].Dc);
        });
    }

    [Theory]
    [InlineData("edge_west_x50")]
    [InlineData("edge_west_x60")]
    [InlineData("edge_north_y40")]
    public void W6_AnOrbFarFromTheEdge_IsNotClamped_TheItemIsFreedAt393_EqualsTheKey(string name)
    {
        Play(name, null, (key, run) =>
        {
            Assert.Equal(393, Freed(run));
            Assert.Equal(393, Freed(key));
        });
    }

    [Fact]
    public void W6_TheHeroWalksWestToTheEdgeOfTheMap_PassOne_TheRealHero_IsEqualToTheKeyToTheLine255_AtTheLine256TheDllHeroIsNotClampedToTheEdge_O_E19_17_D_H4F2_10()
    {
        var key = WaterTome1Key.LoadWater2("walk_west_to_edge");
        using var run = WaterTome1Run.ForWater2Key("walk_west_to_edge", key);

        run.Go();

        // Pass (1): the hero of the game, not marked: every column of the key to the line 255, the heal of the line 172 read by D-H4F2-9.
        AssertEqual(WaterTome1Compare.Everything(key, run, Opts(last: 255)));

        // The pin: at the line 256 the binary clamps the step of the hero to the grid of the map (X stays at 655 360 = 10 px), the DLL does not (O-E19-17, D-E19-25): X is 497 664. The difference belongs to D-E20-86 (4), theme 3; when the hero is clamped this line turns red and the option of pass (2) falls.
        Assert.Equal(655360, key.At(256).Hero.X);
        Assert.Equal((657408, 657408), (key.At(255).Hero.X, run.Hero[255].PosX)); // the last line where the two agree: the step -159 744 is already cut to -2 048 in the key, not in the DLL, from the line 256.
        Assert.Equal(497664, run.Hero[256].PosX);
        Assert.True(run.Hero[262].PosX < 0, "the hero walks on past the edge");
    }

    [Fact]
    public void W6_TheHeroWalksWestToTheEdgeOfTheMap_PassTwo_TheBenchHeroMarkedHasLogicalZ_IsEqualToTheWholeKey_SixOrbsDieAt240To266_TheItemIsFreedAt267()
    {
        Play("walk_west_to_edge", null, (key, run) =>
        {
            Assert.Equal(267, Freed(run));
            Assert.Equal(267, Freed(key));
            Assert.Equal(655360, run.Hero[300].PosX); // clamped to the edge as the binary's.
            var deaths = new List<int>();
            for (var t = 1; t <= run.LastTick; t++)
            {
                deaths.AddRange(OrbsAt(run, t).Where(o => o.Status == EntityStatus.FlagToDestroy && (t == 1 || !run.Entities[t - 1].TryGetValue(o.Slot, out var b) || !ReferenceEquals(b.Entity, o.Entity) || b.Status != EntityStatus.FlagToDestroy)).Select(_ => t));
            }

            Assert.Equal(new[] { 240, 247, 247, 254, 255, 266 }, deaths.Order());
        }, heroLogicalZ: true);
    }

    // ------------------------------------------------------------------------------------------------------------------------------------------------------------------------
    // (w7) the table of the entities.
    // ------------------------------------------------------------------------------------------------------------------------------------------------------------------------

    [Fact]
    public void W7_TheTableFull_BirthsNoOrb_NoException_TheFullHealIsAt172AllTheSame_TheItemIsFreedAt229_TheFloorWithoutAnOrb()
    {
        Play("table_full", null, (_, run) =>
        {
            Assert.Empty(run.Lives(WaterTome1Run.Orb));
            Assert.Equal(229, Freed(run));
            Assert.Equal(4, run.Hero[171].Hp);
            Assert.Equal(12, run.Hero[172].Hp);
            Assert.Contains("snd(48)", run.Events[172]);
            Assert.Equal(0x34u, run.Hero[202].TargetAnimation);
        });
    }

    [Theory]
    [InlineData("table_1_free", 1, 353)]
    [InlineData("table_2_free", 2, 353)]
    [InlineData("table_3_free", 3, 353)]
    [InlineData("table_4_free", 4, 393)]
    [InlineData("table_5_free", 5, 393)]
    [InlineData("table_6_free", 6, 393)]
    public void W7_TheTableWithKFreeCases_BirthsTheFirstKOrbs_InTheCases64MinusKTo63_TheOthersAreRefused_TheReleasesDrawOncePerOrb_TheItemIsFreedAt353Or393(string name, int free, int freed)
    {
        Play(name, null, (_, run) =>
        {
            Assert.Equal(Enumerable.Range(64 - free, free), run.Lives(WaterTome1Run.Orb).Select(l => l[0].Slot).Order());
            Assert.Equal(free, Draws(run)); // one number a orb at the two releases: three then at most three.
            Assert.Equal(freed, Freed(run));
        });
    }

    // ------------------------------------------------------------------------------------------------------------------------------------------------------------------------
    // (w10) two and three ticks a frame: ADR-0066, the ticks and the counts, never the positions.
    // ------------------------------------------------------------------------------------------------------------------------------------------------------------------------

    [Theory]
    [InlineData(1)]
    [InlineData(2)]
    [InlineData(3)]
    public void W10_TheCastAt2And3TicksAFrame_HasTheTicksOfTheSixBirths_TheFullHeal_TheEndPose_TheTwoReleases_TheFreeing_AndSixDraws(int ticksPerFrame)
    {
        var key = WaterTome1Key.LoadWater2("cast");
        using var run = WaterTome1Run.ForWater2Key("w10-" + ticksPerFrame, key, WaterTome1Run.SettingsOf("cast"));

        run.Go(null, ticksPerFrame);

        Assert.Equal(new[] { 42, 62, 82, 102, 122, 142 }, run.Lives(WaterTome1Run.Orb).Select(l => l[0].Tick));
        Assert.Equal(4, run.Hero[171].Hp);
        Assert.Equal(12, run.Hero[172].Hp); // the rise of the life and the sound 48, both compared (the heal is observed by both).
        Assert.Contains("snd(48)", run.Events[172]);
        Assert.Equal(0x33u, run.Hero[201].TargetAnimation);
        Assert.Equal(0x34u, run.Hero[202].TargetAnimation);
        Assert.All(OrbsAt(run, 352).Where(o => o.Slot <= 3), o => Assert.Equal(0x32134u, o.Flags));
        Assert.All(OrbsAt(run, 392).Where(o => o.Slot >= 4), o => Assert.Equal(0x32134u, o.Flags));
        Assert.Equal(393, Freed(run));
        Assert.Equal(3, run.Hero[393].Mp);
        Assert.Equal(6, Draws(run, ticksPerFrame)); // the releases' six: the full heal draws none.
    }
}
