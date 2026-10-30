#nullable enable
using System;
using System.Collections.Generic;
using System.Linq;
using Xunit;
using Alundra.Entities;
using Alundra.Hero;
using Alundra.Rendering.Effects;
using Alundra.Rng;
using Alundra.Session;
using Alundra.Tests.Rng;
using Alundra.Tests.Support;

namespace Alundra.Tests.Hero;

/// <summary>
/// E20.e2 T1 (docs/plan-e20-heros.md section 1.27c): the steps and the dust of the hero through the REAL tick of <see cref="PlayerManager.MovePlayer"/> on the montage of the run oracle (<see cref="RunMontage"/>: the hero rig of E20.b on a field painted from the
/// layout of the trace, an effect stage over the bank of the map 163, one tick per frame unless a test says two), against the oracle of E20.d/E20.i (the journal of the real code of <c>ALUN_CD.EXE</c> (France)) and of T0
/// (<c>docs/plan-e20-annexe/e20-e2/t0/replay/run1</c>, one line per tick with the generator word): (m1) the dust (the effects 6 and 7) and the sounds 11, 12 and 21 on every key of the groups G1 to G10 and W1 to W10, the exclusions of the montage lifted;
/// (f1) the facing at the head of the tick in a frame of two ticks; (g1) the dedicated seam; (w3) the locked mode; (w5) the sand by a forced state. Against the T1 skeleton (the bodies are stubs) the tests that expect an effect or a sound are red.
/// </summary>
[Collection(RandomStaticStateCollection.Name)]
public sealed class HeroStepEffectsTests : IDisposable
{
    private readonly string _previousProjectPath = CasaEngine.Engine.Environment.EngineEnvironment.ProjectPath;

    private const uint Seed = 0x12345678u;

    public HeroStepEffectsTests()
    {
        GameRandom.Reset();
        GameState.Instance.ResetForTests();
    }

    public void Dispose()
    {
        NativeEffects.CreatedForTests = null;
        NativeEffects.StepDustCreatedForTests = null;
        CasaEngine.Engine.Environment.EngineEnvironment.ProjectPath = _previousProjectPath;
        GameRandom.Reset();
        GameState.Instance.ResetForTests();
    }

    // ---------------------------------------------------------------------------------------------------------------------------------------------------------------
    // (m1) every key of the oracle: the dust and the sounds of the steps
    // ---------------------------------------------------------------------------------------------------------------------------------------------------------------

    /// <summary>G1 to G9 and W1 to W10, the tackle sweep of G7 included, but the key <c>g2/R2-mapedge</c> (the edge of the map clamps the hero in the world, not in the montage: the clamp has its own tests). G10 (the 48 starts and the 15 resumes) is not here: its oracle overrides the nibble of the dash (<c>rworld.py</c>, "dash-nibble override"), which the montage does not do; E20.d1 proves that group by the rule of the nibble alone.</summary>
    public static IEnumerable<object[]> AllKeys()
        => Enumerable.Range(1, 9).SelectMany(i => RunOracleTrace.NamesOf("g" + i))
            .Concat(RunOracleTrace.NamesOf("g7/tackle"))
            .Concat(Enumerable.Range(1, 10).SelectMany(i => RunOracleTrace.NamesOf("w" + i)))
            .Where(n => n != "g2/R2-mapedge")
            .Select(n => new object[] { n });

    /// <summary>The last tick the montage can follow: the hurt of the hero comes from the hit pass of the world, which the montage does not have (the tests of the hurt pose its access point).</summary>
    private static int LastTickBeforeTheHurt(RunOracleTrace trace)
    {
        var land = trace.FirstTick("anim_target", 0x31);
        var water = trace.FirstTick("anim_target", 0x3A);
        var first = land > 0 && water > 0 ? Math.Min(land, water) : Math.Max(land, water);
        return first > 0 ? first - 1 : trace.Ticks;
    }

    /// <summary>The positions X and Y are compared within the float units of the mover (16 units of 1/65536 px, as the swim tests; the keys against a wall differ by 1): the identifier, the order and Z are exact.</summary>
    /// <summary>
    /// The keys that end against the east wall of the binary (O-E19-42, D-E19-58, as <c>HeroRunTests</c> and <c>HeroDeepWaterWallTests</c> have them): the DLL stops at the contact, one tick before the binary, and its counter <c>+0x1C</c> is one behind the oracle's
    /// from the tick 85 on, so the cadences of the sounds and of the dust would not meet again. Compared up to the tick 85 (included), where the two still agree; the clouds and the sounds after it are the business of the bounce.
    /// </summary>
    private static int LastTickToCompare(string name, RunOracleTrace trace)
    {
        var wall = name is "g5/R5-wall-E" or "g5/R5-wall-E-release" or "g5/R5-wall-E-releaseT" or "g5/R5-wall-E-square" or "g5/R5-step-16px" or "g5/R5-step-32px" or "g9/R9-deepwater-noboots" or "w1/W1-run-L0" or "w1/W1-run-L1";
        return wall ? Math.Min(85, LastTickBeforeTheHurt(trace)) : LastTickBeforeTheHurt(trace);
    }

    [Theory]
    [MemberData(nameof(AllKeys))]
    public void M1_TheDustAndTheStepSounds_AreTheOracle_OnEveryKey(string name)
    {
        var trace = RunOracleTrace.Load(name);
        var montage = RunMontage.Start(trace);
        var last = LastTickToCompare(name, trace);

        // Only the new columns: the dust (effects 6 and 7: identifier, position, order) and the sounds 11, 12 and 21 (the landing, the run, the water). Every other column is the business of the tests of the run and of the swim.
        var diffs = montage.Compare(last, 1, null, (tick, field) => field is not ("dust" or "sounds"), 16, 0, 0, (tick, id) => id is not (11 or 12 or 21));

        RunMontage.AssertEqualToOracle(diffs);
    }

    // ---------------------------------------------------------------------------------------------------------------------------------------------------------------
    // (f1) the facing at the head of the tick, in a frame of two ticks
    // ---------------------------------------------------------------------------------------------------------------------------------------------------------------

    [Fact]
    public void F1_InAFrameOfTwoTicks_TheForcesOfThePreparationCloud_FollowTheFacingOfTheTick_NotTheFacingOfTheEndOfThePreviousFrame()
    {
        // X9 of the oracle (docs/plan-e20-annexe/e20-e2/t1/oracle-x9): Triangle + Up + Right to the tick 32, Triangle + Up + Left from the tick 33, +0x1C put back to 32 before the tick 34: the cloud of the tick 33 is born with the facing 3 (words 1 to 3 of the
        // generator), the one of the tick 34 with the facing 2 (words 4 to 6), which the first tick of the frame has just turned. The DLL writes the facing of the animation at the END of the frame (FrameSyncPasses.SyncAnimation): at the second tick
        // PlayerManager.TickFacing is 2 and AnimationDirection still 3 (probe P3 of T0). A cloud that followed AnimationDirection would have the forces (-6242, 10169, 13437), the control line of the oracle.
        var up = RunOracleTrace.Load("g1/R1-T+UR");
        var montage = RunMontage.Start(up);
        var right = (uint)up.Hold[1];
        var left = (uint)RunOracleTrace.Load("g1/R1-T+UL").Hold[1];
        var forces = new List<(int X, int Y, int Z)>();
        var inner = NativeEffects.StepDustCreatedForTests;
        NativeEffects.StepDustCreatedForTests = slot =>
        {
            inner?.Invoke(slot);
            forces.Add((slot.ForceX, slot.ForceY, slot.ForceZ));
        };

        for (var frame = 1; frame <= 16; frame++)
        {
            montage.Tick(right, ticks: 2);
        }

        Assert.Equal(32, montage.Hero.FrameCounter);
        Assert.Equal(PlayerManager.PrepareSprintAnimationId, montage.Hero.TargetAnimationId);
        montage.Hero.AnimCompleteCounter = 1; // the context of the oracle's call: +0x1C = 32, +0xB0 = 1 (the montage's clock of 2 ticks per frame only approximates the end of the first animation, D-E20-28).
        forces.Clear();
        GameRandom.RandomSeed = Seed;

        montage.Tick(left, ticks: 2);

        Assert.Equal(new[] { (-3061, 9370, 11179), (42910, -16953, 13437) }, forces);
        Assert.Equal(0xA3E4185Eu, (uint)GameRandom.RandomSeed); // six numbers.
    }

    // ---------------------------------------------------------------------------------------------------------------------------------------------------------------
    // (g1) the dedicated seam
    // ---------------------------------------------------------------------------------------------------------------------------------------------------------------

    [Theory]
    [InlineData("g1/R1-T+R", 40, 3)] // the clouds of the run at the ticks 29, 33 and 37 (the journal of the oracle).
    [InlineData("g1/R1-cross-with-T", 30, 3)] // the landing of the tick 22: three clouds.
    public void G1_TheDustOfAHeroWhoRunsThenLands_IsToldToTheDedicatedSeam_AndNeverToTheSharedOne(string name, int ticks, int expectedClouds)
    {
        var trace = RunOracleTrace.Load(name);
        var montage = RunMontage.Start(trace);
        var dust = new List<(int Id, int X, int Y, int Z)>();
        var shared = new List<(int Id, int X, int Y, int Z)>();

        for (var tick = 1; tick <= ticks; tick++)
        {
            montage.Tick((uint)trace.Hold[tick]);
            dust.AddRange(montage.Dust);
            shared.AddRange(montage.Created);
        }

        Assert.Equal(expectedClouds, dust.Count);
        Assert.All(dust, d => Assert.Equal(7, d.Id));
        Assert.DoesNotContain(shared, c => c.Id is 6 or 7); // fourteen benches read the shared seam without a filter on the identifier (D-E2-8): the clouds are not for it.
    }

    // ---------------------------------------------------------------------------------------------------------------------------------------------------------------
    // (w3) the locked mode: the steps and the landing
    // ---------------------------------------------------------------------------------------------------------------------------------------------------------------

    [Fact]
    public void W3_TheRunUnderTheLock_KeepsItsSoundsAndItsClouds_X5LockRun()
    {
        // X5-lock-run: the run of the key R1-T+R with the lock (0x04 of [0x800DC4B8]) from the tick 40 to 59: the function is called in the locked mode and keeps its sounds (12 at the ticks 41, 49, 57) and its clouds (41, 45, 49, 53, 57).
        var trace = RunOracleTrace.Load("g1/R1-T+R");
        var montage = RunMontage.Start(trace);
        var state = montage.Rig.Host.GameState;

        var rows = montage.Play(70, 0, 0, tick => state.PlayerControlFlags = tick is >= 40 and <= 59 ? GameState.PlayerControlBits.ControlLocked : 0u);

        var locked = Enumerable.Range(40, 20).ToList();
        Assert.Equal(new[] { 41, 45, 49, 53, 57 }, locked.Where(t => rows[t].Dust.Count > 0).ToArray());
        Assert.Equal(new[] { 41, 49, 57 }, locked.Where(t => rows[t].Sounds.Contains(12)).ToArray());
        Assert.All(locked.Where(t => rows[t].Dust.Count > 0).Select(t => rows[t].Dust), d => Assert.Equal(new[] { 7 }, d.Select(x => x.Id)));
    }

    [Fact]
    public void W3_ALandingStateUnderTheLock_AsksItsSoundAndItsCloudsOnce_ThenAgainAtTheUnlock_X5LockLanding()
    {
        // X5-lock-landing-2C: the state 0x2C posed on the ground, the lock from the tick 1 to 6, free from the tick 7, 14 ticks: the sound 11 and the three clouds at the tick 1 and again at the tick 7 (the latch 0x80098F30: once under the lock, once in the free mode).
        var trace = RunOracleTrace.Load("g1/R1-T+R");
        var montage = RunMontage.Start(trace);
        var state = montage.Rig.Host.GameState;
        montage.Hero.TargetAnimationId = 0x2C;

        var soundTicks = new List<int>();
        var dustTicks = new List<(int Tick, int Count)>();
        for (var tick = 1; tick <= 14; tick++)
        {
            state.PlayerControlFlags = tick <= 6 ? GameState.PlayerControlBits.ControlLocked : 0u;
            montage.Tick(0);
            if (montage.Sounds.Requests.Contains(11))
            {
                soundTicks.Add(tick);
            }

            if (montage.Dust.Count > 0)
            {
                dustTicks.Add((tick, montage.Dust.Count));
            }
        }

        Assert.Equal(new[] { 1, 7 }, soundTicks);
        Assert.Equal(new[] { (1, 3), (7, 3) }, dustTicks);
    }

    // ---------------------------------------------------------------------------------------------------------------------------------------------------------------
    // (w4) the dive
    // ---------------------------------------------------------------------------------------------------------------------------------------------------------------

    [Fact]
    public void W4_TheSwimDash_CreatesTheSplashEveryEightTicks_AndDrawsNoNumber()
    {
        // The key W10-dive-LR (the swim dash 0x28 in the deep water): the effect 6 at the ticks of the journal, the generator never moved (the oracle's "d=0" on every line of X7-dive and P-deep).
        var trace = RunOracleTrace.Load("w10/W10-dive-LR");
        var montage = RunMontage.Start(trace);
        GameRandom.RandomSeed = Seed;
        var dustTicks = new List<int>();

        for (var tick = 1; tick <= LastTickBeforeTheHurt(trace); tick++)
        {
            montage.Tick((uint)trace.Hold[tick]);
            Assert.All(montage.Dust, d => Assert.Equal(6, d.Id));
            if (montage.Dust.Count > 0)
            {
                dustTicks.Add(tick);
            }
        }

        var expected = Enumerable.Range(1, trace.Ticks).Where(t => trace.Journal(t).Any(j => j.Kind == "effect" && j.Id == 6)).ToList();
        Assert.NotEmpty(expected);
        Assert.Equal(expected.Where(t => t <= LastTickBeforeTheHurt(trace)), dustTicks);
        Assert.Equal(Seed, (uint)GameRandom.RandomSeed); // the splash of the dive draws nothing.
    }

    // ---------------------------------------------------------------------------------------------------------------------------------------------------------------
    // (a1) the axes of the forces, from the body to the creator: a hero pushed on Y alone throws its clouds on Y alone
    // ---------------------------------------------------------------------------------------------------------------------------------------------------------------

    /// <summary>
    /// The run (state 0x03) Down throws its clouds along Y only (the force of the hero is on Y, the oracle's row <c>x7/X7-run-down</c> is [0, -64512, z]) and the dive (0x28) Down its splashes opposite to the push (<c>-force / 4</c>, <c>x7/X7-dive-down</c> is [0, -22528, 0]): the creators are tested with a force on Y at their own level, this
    /// is the call of the body (it passes the force X where the creator reads X, and the Y where it reads Y).
    /// </summary>
    [Theory]
    [InlineData("g1/R1-T+D", 0x03u, 7)]
    [InlineData("w3/W3-dive-dir-D", 0x28u, 6)]
    public void A1_AHeroPushedOnYAlone_ThrowsItsDustOnYAlone_FromTheBodyToTheCreator(string name, uint state, int effect)
    {
        var trace = RunOracleTrace.Load(name);
        var montage = RunMontage.Start(trace);
        var forces = new List<(int X, int Y)>();
        var inner = NativeEffects.StepDustCreatedForTests;
        NativeEffects.StepDustCreatedForTests = slot =>
        {
            inner?.Invoke(slot);
            if (montage.Hero.TargetAnimationId == state && slot.TargetEffect == effect)
            {
                forces.Add((slot.ForceX, slot.ForceY));
            }
        };

        for (var tick = 1; tick <= LastTickBeforeTheHurt(trace); tick++)
        {
            montage.Tick((uint)trace.Hold[tick]);
        }

        Assert.NotEmpty(forces);
        Assert.All(forces, f =>
        {
            Assert.Equal(0, f.X);
            Assert.True(f.Y < 0, $"the force on Y is {f.Y}");
        });
    }

    // ---------------------------------------------------------------------------------------------------------------------------------------------------------------
    // (w5) the sand, by a forced state (X3 of the oracle poked the state and a force at every tick)
    // ---------------------------------------------------------------------------------------------------------------------------------------------------------------

    [Theory]
    [InlineData(0x23u, new[] { 1, 9, 17, 25, 33, 41 }, new[] { 0x5D571F09u, 0xA3E4185Eu, 0xECCE7F87u, 0x8BD96DD4u, 0xAAC6E9D5u, 0x6091BC5Au })]
    [InlineData(0x24u, new[] { 1, 5, 9, 13, 17, 21, 25, 29, 33, 37, 41, 45 }, new[] { 0x5D571F09u, 0xA3E4185Eu, 0xECCE7F87u, 0x8BD96DD4u, 0xAAC6E9D5u, 0x6091BC5Au, 0xA2571973u, 0x2F116D70u, 0x4252DDE1u, 0x3F904E96u, 0x9918FA9Fu, 0x0EAEF14Cu })]
    public void W5_TheSandStates_CreateTheirDustAtTheTicksOfTheOracle_ThreeNumbersEach(uint state, int[] createdAt, uint[] seedsAfter)
    {
        var trace = RunOracleTrace.Load("g1/R1-T+R");
        var montage = RunMontage.Start(trace);
        GameRandom.RandomSeed = Seed;
        var ticks = new List<int>();
        var seeds = new List<uint>();

        for (var tick = 1; tick <= 48; tick++)
        {
            montage.Hero.TargetAnimationId = state; // X3: the state and a force of 100000 on X poked at the head of every tick, nothing held.
            montage.Hero.ForceX = 100000;
            montage.Tick(0);
            if (montage.Dust.Count > 0)
            {
                Assert.Equal(new[] { 7 }, montage.Dust.Select(d => d.Id));
                ticks.Add(tick);
                seeds.Add((uint)GameRandom.RandomSeed);
            }
        }

        Assert.Equal(createdAt, ticks);
        Assert.Equal(seedsAfter, seeds);
    }
}
