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
/// E20.h4f1 T1 bis, phase A2 (docs/plan-e20-heros.md section 1.31.9, the world tests (w1) to (w10); rule R-EL-4): the water tome 1 in the real world of map 14 (<see cref="WaterTome1Run"/>), the Circle pressed at the tick 1 with the tome 45 given and equipped, the magic 4/4, the life of the key, the generator at the seed of the key, the blocks of the sprite 25 of the key born by the interface at the first free cells
/// (class A, <c>Hp</c> 5000). The tome is cast by the three seams of h0a (the start of the tomes of h4a, <see cref="WaterTome1Ai.Drive(EntityScriptProxy)"/>, <see cref="WaterTome1Ai.Cancel(EntityScriptProxy)"/> when the item in use is <c>0x2D</c> or <c>0x2E</c>); C75 is the test handler of the bench, which calls the internal overload of
/// <see cref="WaterTome1Ai.OrbTick(EntityScriptProxy, EntityScriptProxy, IReadOnlyList{EntityScriptProxy}, int, bool, int, bool, bool)"/> with the three settings of the key's row of the plan's table (D-H4F1-11). The expected values are the 50 keys of the real code of the binary with the slot index words written and the generator stepped after each frame (R-EL-1, R-EL-2) in <c>disc/keys/</c>
/// and the five of the critic in <c>critic/</c>. EVERY KEY IS A NAMED CASE of its test. The entities are born by the interface, so they are marked <c>HasLogicalZ</c> (the clamp of the edges of the map acts on them, i2d): the game's orbs are born so, and so are the blocks of this bench; a block born from the load of a map is not (the bench does not claim it).
/// What is compared, and when (D-H4F1-12): <see cref="WaterTome1Compare"/>. The three keys of a contact with the scenery (R-EL-9) are compared to the line <c>min(tc, tcD) - 1</c> and then by their four invariants; the F-column of the vertical force of a placed entity is not compared (no orb rests: <see cref="EntityScriptProxy.TickForceZ"/> is not involved).
/// </summary>
[Collection(MusicPlayerSingletonCollection.Name)]
public sealed class WaterTome1WorldTests : IDisposable
{
    public WaterTome1WorldTests() => Reset();

    public void Dispose() => Reset();

    private static void Reset()
    {
        PlayerManager.ItemStartForTests = null;
        PlayerManager.ItemDriverForTests = null;
        PlayerManager.ItemCancelForTests = null;
        NativeEffects.CreatedForTests = null;
        GameState.Instance.ResetForTests();
        GameState.Instance.PlayerControlFlags = 0;
        WarpDirector.Instance.ResetForTests();
    }

    private static void AssertEqual(List<string> wrong) => Assert.True(wrong.Count == 0, WaterTome1Compare.Show(wrong));

    /// <summary>Plays the key <paramref name="name"/>: the whole comparison (the options say what of it), then the claims of the test.</summary>
    private static void Play(string name, WaterTome1Compare.Options? options = null, Action<WaterTome1Key, WaterTome1Run>? claims = null)
    {
        var key = WaterTome1Key.Load(name);
        using var run = WaterTome1Run.ForKey(name, key);

        run.Go();

        AssertEqual(WaterTome1Compare.Everything(key, run, options));
        claims?.Invoke(key, run);
    }

    /// <summary>The first line where the item is freed (0 when it never is in the run).</summary>
    private static int Freed(WaterTome1Run run) => Enumerable.Range(1, run.LastTick).FirstOrDefault(t => run.Hero[t].ItemInUse == 0);

    private static int Freed(WaterTome1Key key) => Enumerable.Range(1, key.LastTick).FirstOrDefault(t => key.At(t).Item.InUse == 0);

    private static int Draws(WaterTome1Run run, int ticksPerFrame = 1)
        => Enumerable.Range(0, (run.LastTick + ticksPerFrame - 1) / ticksPerFrame).Sum(f => run.FrameSteps[Math.Min((f + 1) * ticksPerFrame, run.LastTick)]) - run.LastTick;

    private static int DrawsAt(WaterTome1Run run, int tick) => run.FrameSteps[tick] - 1;

    private static List<WaterTome1Run.EntityRow> OrbsAt(WaterTome1Run run, int tick) => run.Entities[tick].Values.Where(r => r.SpriteType == WaterTome1Run.Orb).OrderBy(r => r.Slot).ToList();

    // ------------------------------------------------------------------------------------------------------------------------------------------------------------------------
    // (w1) the whole cast, two seeds and the two lives.
    // ------------------------------------------------------------------------------------------------------------------------------------------------------------------------

    [Theory]
    [InlineData("cast")]
    [InlineData("cast_seedB")]
    [InlineData("cast_hpcap")]
    [InlineData("cast_hpbig")]
    public void W1_TheWaterTome1_EqualsTheKey_EveryTickEveryColumn_ThreeOrbsAreBornAt42_62_82_TheHealIsAt112_TheEndPoseAt142_TheReleaseAt342_TheItemIsFreedAt343(string name)
    {
        Play(name, null, (key, run) =>
        {
            var m = key.Info;
            var lives = run.Lives(WaterTome1Run.Orb);
            Assert.Equal(new[] { 42, 62, 82 }, lives.Select(l => l[0].Tick));
            Assert.Equal(new[] { 1, 2, 3 }, lives.Select(l => l[0].Slot));
            Assert.All(lives, l => Assert.Equal(EntityStatus.Normal, l[0].Status)); // the status 2 at the end of the tick of the birth.
            Assert.All(lives, l => Assert.Equal(6553600, l[0].PosX)); // born at the hero's feet (100, 100) px, then 8 px above him.
            Assert.All(lives, l => Assert.Equal(6553600, l[0].PosY));

            // The heal: max(5, HpMax / 2) at the counter 30, the sound 0x31 once, 8 draws (four sparks); 0x34 at 142; the item freed at 343; the magic spent once.
            var healed = Math.Min(m.HpMax, m.Hp + Math.Max(5, m.HpMax / 2));
            Assert.Equal(m.Hp, run.Hero[111].Hp);
            Assert.Equal(healed, run.Hero[112].Hp);
            Assert.Equal(new[] { (112, 0x31) }, run.Heard.Played.Where(p => p.Sfx == 0x31).ToArray());
            Assert.Equal(8, DrawsAt(run, 112));
            Assert.Equal(0x33u, run.Hero[141].TargetAnimation);
            Assert.Equal(0x34u, run.Hero[142].TargetAnimation);
            Assert.Equal(343, Freed(run));
            Assert.Equal(3, run.Hero[343].Mp);

            // The release at 342: the flags 0x32134, the Z force 622 592 at the end of the tick (0xA0000 less the gravity 0x8000), three numbers drawn (no target), then the item freed at 343, the orbs outliving it.
            Assert.All(OrbsAt(run, 342), o => Assert.Equal((0x32134u, 622592), (o.Flags, o.ForceZ)));
            Assert.Equal(3, DrawsAt(run, 342));
            Assert.Equal(11, Draws(run));
            Assert.All(OrbsAt(run, 343), o => Assert.Equal(EntityStatus.Normal, o.Status));
            Assert.Empty(OrbsAt(run, run.LastTick));
            Assert.Equal(1, run.Hero[110].Counter - run.Hero[109].Counter);
        });
    }

    [Fact]
    public void W1_TheCastOfTheKeyCast_LandsTheOrbs1And3At381_AndTheOrb2StrikesTheWestEdgeAt380_DiesAt381_TheBreakEffectsComeAfter_TheCasesAreFreeAt383()
    {
        Play("cast", null, (_, run) =>
        {
            Assert.Equal((0, 1), (run.Entities[381][1].PosZ, run.Entities[381][1].Ground));
            Assert.Equal((0, 1), (run.Entities[381][3].PosZ, run.Entities[381][3].Ground));
            Assert.Equal((1, 589824), (run.Entities[380][2].Adjusted, run.Entities[380][2].PosX));
            Assert.Equal(EntityStatus.FlagToDestroy, run.Entities[381][2].Status);
            Assert.Empty(OrbsAt(run, 383));
            Assert.Equal(new[] { 8, 8, 8 }, Enumerable.Range(380, 6).SelectMany(t => run.NewSlots[t].Where(f => f.Effect == 8).Select(f => f.Effect)).ToArray());
        });
    }

    // ------------------------------------------------------------------------------------------------------------------------------------------------------------------------
    // (w2) the targets in the binary mode, (w2c) the four _qfix at the settings of production.
    // ------------------------------------------------------------------------------------------------------------------------------------------------------------------------

    [Theory]
    [InlineData("tgt_orbit_touch")]
    [InlineData("tgt_drop_near")]
    [InlineData("tgt_drop_far")]
    [InlineData("tgt_drop_edge119")]
    [InlineData("tgt_drop_edge121")]
    [InlineData("tgt_three")]
    [InlineData("tgt_two_wrong_order")]
    [InlineData("tgt_topslot")]
    [InlineData("tgt_vanish_before_release")]
    public void W2_TheTargetsInTheBinaryMode_EqualTheKey_TheQueryAsksTheBinarysBoundAndSort_TheFirstResultAimsTheDrop(string name)
    {
        Assert.Equal(new WaterTome1Run.Settings(false, 3, false), WaterTome1Run.SettingsOf(name));
        Play(name, null, (key, run) =>
        {
            Assert.Equal(Freed(key), Freed(run));
            Assert.Equal(key.Rows.Sum(r => r.Draws), Draws(run));

            // P17 (D-H4F1-12 (5): the count is compared nowhere else): the count of the query equals the stored word at the ticks of the release, where the word is live in the binary.
            if (name is "tgt_drop_near" or "tgt_three" or "tgt_topslot")
            {
                Assert.All(new[] { 341, 342, 343 }, t => Assert.Equal(key.At(t).Count, run.Counts[t]));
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
    public void W2_TheOrbTouchesTheBlockAtTheTick49_TheCounterOfTheTouchIs25_NineNumbersAreDrawn_TheOrbDiesAt50ByTheInLineE0_NextToTheDropsThatAimOrDrawThree()
    {
        Play("tgt_orbit_touch", null, (_, run) =>
        {
            Assert.Equal(new[] { 0 }, run.Hits[49]);
            Assert.Equal(25, run.Entities[49][1].CollisionCounter); // the block is the case 1, the orbs 2 to 4.
            Assert.Equal(2, run.Entities[49][1].TouchedBy);
            Assert.Equal(9, DrawsAt(run, 49));
            Assert.Equal(EntityStatus.Normal, run.Entities[49][2].Status);
            Assert.Equal(EntityStatus.FlagToDestroy, run.Entities[50][2].Status);
            Assert.Equal(169, Freed(run)); // two other orbs touch it too (74, 99): the table holds no orb at 169.
        });
        Play("tgt_drop_near", null, (_, run) => Assert.Equal(0, DrawsAt(run, 342))); // the target at 100 px is aimed at: no draw.
        Play("tgt_drop_far", null, (_, run) => Assert.Equal(3, DrawsAt(run, 342))); // the target at 230 px is out of the 120 px: three random directions.
    }

    // ------------------------------------------------------------------------------------------------------------------------------------------------------------------------
    // (w3) the walks.
    // ------------------------------------------------------------------------------------------------------------------------------------------------------------------------

    [Fact]
    public void W3_TheHeroWalksEast_TheOrbsFollowHimByThePushOfThePreviousTick_EqualsTheKey()
    {
        Play("walk_east", null, (_, run) =>
        {
            Assert.True(run.Hero[250].PosX > run.Hero[174].PosX);
            Assert.All(Enumerable.Range(176, 74), t => Assert.All(OrbsAt(run, t), o => Assert.Equal(EntityStatus.Normal, o.Status)));
        });
    }

    [Fact]
    public void W3_TheHeroWalksSouthWest_TheOrbsFollowHim_EqualsTheKey()
    {
        Play("walk_south_west", null, (_, run) =>
        {
            Assert.True(run.Hero[215].PosY > run.Hero[174].PosY);
            Assert.True(run.Hero[215].PosX < run.Hero[174].PosX);
        });
    }

    // ------------------------------------------------------------------------------------------------------------------------------------------------------------------------
    // (w3) and (w8): an orb against the scenery (R-EL-9, Q-ORBE-MUR answer B, D-E20-99): the columns of the key to the line min(tc, tcD) - 1, then the four invariants of the DLL.
    // ------------------------------------------------------------------------------------------------------------------------------------------------------------------------

    private static void PlayContact(string name, int tc, int tm, int rel, int contactOfTheDll)
    {
        var key = WaterTome1Key.Load(name);
        using var run = WaterTome1Run.ForKey(name, key);

        run.Go();

        // tc (the key) and tcD (the DLL) are within one tick (R-EL-5): a key out of the rule, or a tcD absent or farther, is a stop of the slice.
        var keyContact = key.ContactTick();
        var dllContact = run.ContactTick();
        Assert.Equal(tc, keyContact);
        Assert.NotNull(dllContact);
        Assert.True(Math.Abs(dllContact!.Value - keyContact!.Value) <= 1, $"tc {keyContact}, tcD {dllContact}");
        Assert.Equal(contactOfTheDll, dllContact.Value);

        // Every column of the key, exactly, to the line min(tc, tcD) - 1.
        AssertEqual(WaterTome1Compare.Everything(key, run, new WaterTome1Compare.Options(Last: Math.Min(keyContact.Value, dllContact.Value) - 1)));

        // (a) no orb lives at the line tm + 2 (tm is the last line of a living orb in the key, its death is at tm + 1; R-EL-5 allows one tick).
        Assert.Equal(tm, Enumerable.Range(1, key.LastTick).Last(t => key.At(t).Ents.Values.Any(e => e.Type == WaterTome1Run.Orb && e.Status == 2)));
        Assert.DoesNotContain(OrbsAt(run, tm + 2), o => o.Status == EntityStatus.Normal);

        // (b) the item is freed at the line rel + 1 at the latest and not before the floor of the table without an orb (169).
        Assert.Equal(rel, Freed(key));
        Assert.InRange(Freed(run), 169, rel + 1);

        // (c) the last line: the life and the magic equal the key's.
        Assert.Equal((key.At(key.LastTick).Hero.Hp, key.At(key.LastTick).Item.Mp), (run.Hero[key.LastTick].Hp, run.Hero[key.LastTick].Mp));
    }

    [Fact]
    public void W8_AnOrbAgainstTheWallOfTheColumn5_EqualsTheKeyToTheLineBeforeTheContact_ThenDiesEarlier_TheItemIsFreedAt169_TheLifeAndTheMagicEndAsTheKeys()
        => PlayContact("wall_col5", tc: 73, tm: 130, rel: 169, contactOfTheDll: 73);

    [Fact]
    public void W8_AnOrbAgainstTheStepOf16PixelsOfTheColumn5_EqualsTheKeyToTheLineBeforeTheContact_ThenDiesEarlier()
        => PlayContact("step_hb1_col5_9", tc: 73, tm: 130, rel: 169, contactOfTheDll: 73);

    [Fact]
    public void W3_TheHeroWalksNorthIntoTheWall_TheOrbsGoAgainstIt_EqualsTheKeyToTheLineBeforeTheContact_TheItemIsFreedBeforeThe197()
        => PlayContact("walk_north_into_wall", tc: 127, tm: 195, rel: 197, contactOfTheDll: 127);

    [Fact]
    public void W8_TheDeepWaterOfTheColumns5To12_ChangesNothingBut_TheSlope4OfTheTwoOrbsThatLandThere_EqualsTheKey()
    {
        Play("water_cols5_12", null, (key, run) =>
        {
            var inWater = key.Rows.SelectMany(r => r.Ents.Values.Where(e => e.Type == WaterTome1Run.Orb && e.Slope == 4)).Count();
            Assert.Equal(4, inWater);
            Assert.Equal(inWater, Enumerable.Range(1, run.LastTick).Sum(t => OrbsAt(run, t).Count(o => o.Slope == 4)));
            Assert.Equal(343, Freed(run));
        });
    }

    [Fact]
    public void W8_TheHeroInTheDeepWater_FreesTheItemAtTheTick2ByTheGuardOfThePilot_TheMagicIsSpent_NoOrbIsEverBorn()
    {
        Play("hero_in_water_cols3_5", null, (_, run) =>
        {
            Assert.Equal(2, Freed(run));
            Assert.Equal(3, run.Hero[2].Mp);
            Assert.Empty(run.Lives(WaterTome1Run.Orb));
            Assert.Equal(0, Draws(run));
        });
    }

    // ------------------------------------------------------------------------------------------------------------------------------------------------------------------------
    // (w4) the Circle held.
    // ------------------------------------------------------------------------------------------------------------------------------------------------------------------------

    [Fact]
    public void W4_ACircleTapAt200to204_DelaysTheReleaseBy5Ticks_TheDepartureIsRefusedWithTheSound3_TheItemIsFreedAt348()
    {
        Play("circle_tap_200", null, (_, run) =>
        {
            Assert.Contains("snd(3)", run.Events[200]);
            Assert.Equal(348, Freed(run));
            Assert.Equal(3, DrawsAt(run, 347));
        });
    }

    [Fact]
    public void W4_ACircleHeldFrom330To360_FreezesTheDuration_TheReleaseIsAt373_TheItemIsFreedAt374()
    {
        Play("circle_hold_330_360", null, (_, run) =>
        {
            Assert.Equal(374, Freed(run));
            Assert.Equal(3, DrawsAt(run, 373));
        });
    }

    [Fact]
    public void W4_ACircleHeldFrom342To346_ReleasesAt347_TheItemIsFreedAt348()
    {
        Play("circle_hold_342_346", null, (_, run) =>
        {
            Assert.Equal(348, Freed(run));
            Assert.Equal(3, DrawsAt(run, 347));
        });
    }

    [Fact]
    public void W4_TheCircleHeldFromTheTick343_ReleasesTheOrbsAgainAtEveryTick_TheBinarysDefect_TheNewCastOf343Starts_TheLandingIsAt396AndTheDeathAt397()
    {
        Assert.False(WaterTome1Run.SettingsOf("circle_hold_343_350").ReleaseOnce);
        Play("circle_hold_343_350", null, (key, run) =>
        {
            Assert.All(Enumerable.Range(342, 9), t =>
            {
                Assert.All(OrbsAt(run, t), o => Assert.Equal(622592, o.ForceZ));
                Assert.Equal(3, DrawsAt(run, t));
            });
            AssertNewCast(run);
            Assert.Equal(397, Enumerable.Range(344, 100).First(t => OrbsAt(run, t).Any(o => o.Status == EntityStatus.FlagToDestroy)));
            Assert.Equal(396, Enumerable.Range(344, 100).First(t => OrbsAt(run, t).Any(o => o.Ground == 1)));
            Assert.Equal(2, run.Hero[400].Mp);
        });
    }

    [Fact]
    public void W4_TheCorrectedRelease_TheOrbsAreReleasedOnce_TheCircleHeldFrom343StartsOnlyTheNewCast_TheLandingsAre381And382()
    {
        Assert.True(WaterTome1Run.SettingsOf("circle_hold_343_350_circfix").ReleaseOnce);
        Play("circle_hold_343_350_circfix", null, (_, run) =>
        {
            AssertNewCast(run);
            Assert.Equal(new[] { 381 }, Enumerable.Range(344, 100).Where(t => OrbsAt(run, t).Any(o => o.Ground == 1)).Take(1));
            Assert.Equal(382, Enumerable.Range(382, 10).First(t => OrbsAt(run, t).Any(o => o.Ground == 1)));
            Assert.Equal(2, run.Hero[400].Mp);
        });
    }

    private static void AssertNewCast(WaterTome1Run run)
    {
        // The same press starts a new tome at the tick that frees the old one (critique C5): the item 0x2D again, the phase 0, the counter 0, the magic 3 to 2, the animation 0x32.
        Assert.Equal((0x2Du, 0, 0, 2, 0x32u), (run.Hero[343].ItemInUse, run.Hero[343].Phase, run.Hero[343].Counter, run.Hero[343].Mp, run.Hero[343].TargetAnimation));
    }

    // ------------------------------------------------------------------------------------------------------------------------------------------------------------------------
    // (w5) an interruption (R-EL-6): the animation 0x31 posed before the tick T, the 14 hurt keys; the three locks of the critic.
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
    [InlineData(112)]
    [InlineData(142)]
    [InlineData(143)]
    [InlineData(200)]
    [InlineData(300)]
    public void W5_AnInterruptionAtTheTickT_CancelsTheTomeInThePhases0And1_EveryOrbAtTheStatus2GivesTheEffect26ThenIsDestroyed_TheItemIsFreedAtT_TheOrbsOfThePhase2GoOn(int tick)
    {
        var name = "hurt" + tick;
        Play(name, new WaterTome1Compare.Options(Hurt: tick), (key, run) =>
        {
            Assert.Equal(tick, key.Info.Hurt);
            Assert.Equal(Freed(key), Freed(run));
            var alive = key.At(tick - 1).Ents.Values.Count(e => e.Type == WaterTome1Run.Orb && e.Status == 2);
            if (tick <= 142)
            {
                // The guard of the phases 0 and 1: the item is freed at T, every orb alive gives its effect 26 (the cancellation of the water), no birth at T, and no heal when T is before it.
                Assert.Equal(tick, Freed(run));
                Assert.Equal(alive, run.Created[tick].Count(e => e.StartsWith("fx(26,", StringComparison.Ordinal)));
                Assert.All(OrbsAt(run, tick), o => Assert.Equal(EntityStatus.FlagToDestroy, o.Status));
                Assert.Empty(OrbsAt(run, tick + 1));
            }
            else
            {
                // The phase 2 has no guard: the orbs go on.
                Assert.DoesNotContain(run.Created.Values.SelectMany(l => l), e => e.StartsWith("fx(26,", StringComparison.Ordinal));
                Assert.Equal(3, OrbsAt(run, tick + 1).Count);
            }

            if (tick <= 112)
            {
                Assert.DoesNotContain(run.Heard.Played, p => p.Sfx == 0x31);
            }
        });
    }

    /// <summary>
    /// The lines of a key of the critic against the run: the item (in use, phase) and the draws at every line, the effects 26 in the order of the cases at the line T, and per orb its columns. At the line T of a lock key the orbs are not compared (D-H4F1-12 (4)): the critic's emulation destroys at the head of the tick and recycles at once, the
    /// binary destroys in <c>MovePlayer</c> after the passes of the slots and the DLL's locked branch likewise; the DLL's orbs at T are the destroyed ones of T - 1 (the status 4), asserted without a key.
    /// </summary>
    private static void PlayCritic(string name, string file, int? lockAt, Action<IReadOnlyList<WaterTome1Key.CriticRow>, WaterTome1Run, List<string>>? more = null)
    {
        var rows = WaterTome1Key.LoadCritic(file);
        using var run = WaterTome1Run.ForCritic(name);

        run.Go(rows.Count + 1);

        var wrong = new List<string>();
        foreach (var k in rows)
        {
            var t = k.Tick;
            var h = run.Hero[t];
            if (k.InUse is { } inUse && (int)h.ItemInUse != inUse)
            {
                wrong.Add($"t{t}: item in use {h.ItemInUse} (key {inUse})");
            }

            if (k.Phase is { } phase && h.Phase != phase)
            {
                wrong.Add($"t{t}: phase {h.Phase} (key {phase})");
            }

            if (k.Draws is { } draws && run.FrameSteps[t] - 1 != draws)
            {
                wrong.Add($"t{t}: {run.FrameSteps[t] - 1} draws (key {draws})");
            }

            if (k.HeroZ is { } hz && h.PosZ + 1 != hz)
            {
                wrong.Add($"t{t}: hero Z {h.PosZ + 1} (key {hz})");
            }

            if (k.HeroAnim is { } anim && h.TargetAnimation != anim)
            {
                wrong.Add($"t{t}: hero animation {h.TargetAnimation} (key {anim})");
            }

            if (k.HasEvents)
            {
                var effects = WaterTome1Key.CriticEffects(k, 26);
                if (!effects.SequenceEqual(run.Created[t]))
                {
                    wrong.Add($"t{t}: effects [{string.Join("; ", run.Created[t])}] (key [{string.Join("; ", effects)}])");
                }

                // The four sparks of the heal (effect 14) are the new slots of the reservoir at the line t + 1.
                var sparks = WaterTome1Key.CriticEffects(k, 14);
                var fresh = run.NewSlots[t + 1].Where(f => f.Effect == 14).Select(f => f.Text).ToList();
                if (!sparks.Order(StringComparer.Ordinal).SequenceEqual(fresh.Order(StringComparer.Ordinal)))
                {
                    wrong.Add($"t{t}: sparks [{string.Join("; ", fresh)}] (key [{string.Join("; ", sparks)}])");
                }
            }

            if (lockAt == t)
            {
                continue;
            }

            var actual = OrbsAt(run, t).ToDictionary(o => o.Slot);
            if (!k.Orbs.Keys.Order().SequenceEqual(actual.Keys.Order()))
            {
                wrong.Add($"t{t}: orbs in the cases {string.Join(",", actual.Keys.Order())} (key {string.Join(",", k.Orbs.Keys.Order())})");
                continue;
            }

            foreach (var (slot, o) in k.Orbs)
            {
                var r = actual[slot];
                var got = new List<int> { (int)r.Status };
                var want = new List<int> { o[0] };
                if (name.Contains("jump", StringComparison.Ordinal))
                {
                    got.AddRange(new[] { r.PosZ + 1, r.ForceZ, r.Word290 });
                    want.AddRange(o.Skip(1));
                }
                else
                {
                    got.Add(r.Word290);
                    want.Add(o[1]);
                    if (o.Length > 2)
                    {
                        got.AddRange(new[] { r.PosX, r.PosY });
                        want.AddRange(o.Skip(2).Take(2));
                    }

                    if (o.Length > 4)
                    {
                        got.Add(r.PosZ + 1);
                        want.Add(o[4]);
                    }
                }

                if (!got.SequenceEqual(want))
                {
                    wrong.Add($"t{t} case {slot}: orb [{string.Join(",", got)}] (key [{string.Join(",", want)}])");
                }
            }
        }

        if (lockAt is { } at)
        {
            // The DLL's orbs at T: the destroyed ones of T - 1 (status 4), in the same cases.
            var before = OrbsAt(run, at - 1).Select(o => o.Slot).ToList();
            var now = OrbsAt(run, at);
            if (!now.Select(o => o.Slot).SequenceEqual(before) || now.Any(o => o.Status != EntityStatus.FlagToDestroy))
            {
                wrong.Add($"t{at}: the orbs [{string.Join(",", now.Select(o => $"{o.Slot}/{o.Status}"))}] are not the destroyed ones [{string.Join(",", before)}] of the line before");
            }
        }

        more?.Invoke(rows, run, wrong);
        AssertEqual(wrong);
    }

    [Theory]
    [InlineData("crit_lock200", "clock/lock200.json", 200)]
    [InlineData("crit_lock342", "clock/lock342.json", 342)]
    public void W5_TheControlsLockedAtTheHeadOfTheTickT_CallTheCancellationInThePhase2_TheThreeOrbsGiveTheirEffect26InTheOrderOfTheCases_AreDestroyed_TheItemIsFreedAtT_NoDraw(string name, string file, int tick)
    {
        PlayCritic(name, file, tick, (_, run, _) =>
        {
            Assert.Equal(tick, Freed(run));
            Assert.Equal(3, run.Created[tick].Count);
            Assert.All(run.Created[tick], e => Assert.StartsWith("fx(26,0,", e));
            Assert.Equal(0, Draws(run) - (tick > 112 ? 8 : 0));
            Assert.Empty(OrbsAt(run, tick + 1));
        });
    }

    [Fact]
    public void W5_TheControlsLockedAtTheTick100With62Blocks_CancelTheOrbOfTheCase63_TheCountIncluded_TheCountGoesFrom63To62_TheItemIsFreedAt100()
    {
        PlayCritic("crit_lock100_one_free", "clock/lockfull100.json", 100, (rows, run, wrong) =>
        {
            Assert.Equal(100, Freed(run));
            Assert.Equal(63, run.Counts[99]);
            Assert.Equal(62, run.Counts[100]); // the count does not hold the cases at the status 4: the destroyed orb of the case 63 is not counted from its tick of destruction (D-H4D2-5), as the key's.
            Assert.Equal(62, run.Counts[101]);
            Assert.Equal(new[] { 63 }, OrbsAt(run, 99).Select(o => o.Slot));
            Assert.Single(run.Created[100]);
            Assert.All(rows.Where(r => r.Count is not null), r =>
            {
                if (run.Counts[r.Tick] != r.Count)
                {
                    wrong.Add($"t{r.Tick}: count {run.Counts[r.Tick]} (key {r.Count})");
                }
            });
        });
    }

    // ------------------------------------------------------------------------------------------------------------------------------------------------------------------------
    // (w6) the four edges of the map, and the critic's west edge.
    // ------------------------------------------------------------------------------------------------------------------------------------------------------------------------

    [Theory]
    [InlineData("edge_west_x20", 64, true, 589824)]
    [InlineData("edge_north_y10", 53, false, 393216)]
    [InlineData("edge_east_x1235", 47, true, 81133568)]
    [InlineData("edge_south_y950", 69, false, 62455808)]
    public void W6_AnOrbAtTheEdgeOfTheMap_IsClampedByTheStep_DiesWithForceAdjusted1_AtTheTickOfTheKey_TheItemIsFreedAt169(string name, int death, bool xAxis, int clamped)
    {
        Play(name, null, (_, run) =>
        {
            var first = Enumerable.Range(1, run.LastTick).First(t => OrbsAt(run, t).Any(o => o.Status == EntityStatus.FlagToDestroy));
            Assert.Equal(death, first);
            var dead = OrbsAt(run, first).First(o => o.Status == EntityStatus.FlagToDestroy);
            Assert.Equal(clamped, xAxis ? dead.PosX : dead.PosY);
            Assert.Equal(1, dead.Adjusted);
            Assert.Equal(169, Freed(run));
        });
    }

    [Fact]
    public void W6_TheCriticsWestEdgeAtX40_TheOrbsDieAt175_199_223AtX9px_TheItemIsFreedAt224_NotAt223OrAt225()
    {
        PlayCritic("crit_edge_west_x40", "ckeys/edge_w40.json", null, (_, run, _) =>
        {
            var deaths = new[] { 1, 2, 3 }.Select(slot => Enumerable.Range(1, run.LastTick).First(t => run.Entities[t].TryGetValue(slot, out var r) && r.SpriteType == WaterTome1Run.Orb && r.Status == EntityStatus.FlagToDestroy)).ToArray();
            Assert.Equal(new[] { 175, 199, 223 }, deaths);
            Assert.All(deaths.Zip(new[] { 1, 2, 3 }), p => Assert.Equal(589824, run.Entities[p.First][p.Second].PosX));
            Assert.Equal(0x2Du, run.Hero[223].ItemInUse);
            Assert.Equal(224, Freed(run));
            Assert.Equal(0u, run.Hero[225].ItemInUse);
        });
    }

    // ------------------------------------------------------------------------------------------------------------------------------------------------------------------------
    // (w7) the table of the entities.
    // ------------------------------------------------------------------------------------------------------------------------------------------------------------------------

    [Fact]
    public void W7_TheTableFull_BirthsNoOrb_NoException_TheHealIsAt112AllTheSame_TheItemIsFreedAt169_TheFloorWithoutAnOrb()
    {
        Play("table_full", null, (_, run) =>
        {
            Assert.Empty(run.Lives(WaterTome1Run.Orb));
            Assert.Equal(169, Freed(run));
            Assert.Equal(10, run.Hero[112].Hp);
            Assert.Contains("snd(49)", run.Events[112]);
            Assert.Equal(0x34u, run.Hero[142].TargetAnimation);
        });
    }

    [Fact]
    public void W7_TheTableWithOneFreeCase_BirthsOneOrbInTheCase63_TheOthersAreRefused_TheReleaseDrawsOnce()
    {
        Play("table_one_free", null, (_, run) =>
        {
            var life = Assert.Single(run.Lives(WaterTome1Run.Orb));
            Assert.Equal(63, life[0].Slot);
            Assert.Equal(1, DrawsAt(run, 342));
            Assert.Equal(343, Freed(run));
        });
    }

    [Fact]
    public void W7_TheTableWithTwoFreeCases_BirthsTwoOrbs_InTheCases62And63_TheReleaseDrawsTwice()
    {
        Play("table_two_free", null, (_, run) =>
        {
            Assert.Equal(new[] { 62, 63 }, run.Lives(WaterTome1Run.Orb).Select(l => l[0].Slot).Order());
            Assert.Equal(2, DrawsAt(run, 342));
            Assert.Equal(343, Freed(run));
        });
    }

    // ------------------------------------------------------------------------------------------------------------------------------------------------------------------------
    // (w9) the hero jumps (the critic's).
    // ------------------------------------------------------------------------------------------------------------------------------------------------------------------------

    [Fact]
    public void W9_TheHeroJumpsAtTheTick200_TheZForceOfTheOrbsFollowsTheZOfTheHeroOfTheTickBeforePlusEightPixels_EqualsTheCriticsKey()
    {
        PlayCritic("crit_jump200", "cjump/jump200.json", null, (_, run, _) =>
        {
            // Z(t) = Z of the hero at the end of t - 1 plus 0x80000, on the orbit ticks (the key's own relation, the DLL's frame of Z).
            var checkedTicks = 0;
            for (var t = 44; t <= 280; t++)
            {
                foreach (var o in OrbsAt(run, t).Where(o => o.Status == EntityStatus.Normal && run.Entities[t - 1].ContainsKey(o.Slot)))
                {
                    Assert.Equal(run.Hero[t - 1].PosZ + 0x80000, o.PosZ);
                    checkedTicks++;
                }
            }

            Assert.True(checkedTicks > 600, $"{checkedTicks} orbit ticks");
            Assert.Contains(Enumerable.Range(200, 20), t => run.Hero[t].PosZ > 0); // the hero did jump.
        });
    }

    // ------------------------------------------------------------------------------------------------------------------------------------------------------------------------
    // (w10) two and three ticks a frame: ADR-0066, the ticks and the counts, never the positions.
    // ------------------------------------------------------------------------------------------------------------------------------------------------------------------------

    [Theory]
    [InlineData(1)]
    [InlineData(2)]
    [InlineData(3)]
    public void W10_TheCastAt2And3TicksAFrame_HasTheTicksOfTheThreeBirths_TheHeal_TheEndPose_TheRelease_TheFreeing_AndElevenDraws(int ticksPerFrame)
    {
        var key = WaterTome1Key.Load("cast");
        using var run = WaterTome1Run.ForKey("w10-" + ticksPerFrame, key, WaterTome1Run.SettingsOf("cast"));

        run.Go(null, ticksPerFrame);

        Assert.Equal(new[] { 42, 62, 82 }, run.Lives(WaterTome1Run.Orb).Select(l => l[0].Tick));
        Assert.Equal(10, run.Hero[112].Hp);
        Assert.Equal(4, run.Hero[111].Hp);
        Assert.Contains("snd(49)", run.Events[112]);
        Assert.Equal(0x34u, run.Hero[142].TargetAnimation);
        Assert.Equal(0x33u, run.Hero[141].TargetAnimation);
        Assert.All(OrbsAt(run, 342), o => Assert.Equal(0x32134u, o.Flags));
        Assert.Equal(343, Freed(run));
        Assert.Equal(3, run.Hero[343].Mp);
        Assert.Equal(11, Draws(run, ticksPerFrame)); // the heal's eight and the release's three.
    }
}
