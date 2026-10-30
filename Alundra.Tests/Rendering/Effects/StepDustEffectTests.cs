#nullable enable
using System;
using System.Collections.Generic;
using System.Linq;
using Xunit;
using Alundra.Rendering.Effects;
using Alundra.Rng;
using Alundra.Tests.Rng;

namespace Alundra.Tests.Rendering.Effects;

/// <summary>
/// E20.e2 T1 (docs/plan-e20-heros.md section 1.27c, (c1) and (c2) of the creators, D-E2-3, D-E2-8): the five creators of the dust of the steps of the hero (<see cref="NativeEffects.CreateSprintPrepareDust"/>, <see cref="NativeEffects.CreateRunDust"/>,
/// <see cref="NativeEffects.CreateSwimDashSplash"/>, <see cref="NativeEffects.CreateSandDust"/>, <see cref="NativeEffects.CreateLandingDust"/>) on a BARE reservoir with a fixed seed, against the rows of the oracle of T0 (the real code of ALUN_CD.EXE (France) in the
/// emulator with the pool of effect slots, <c>docs/plan-e20-annexe/e20-e2/t0/replay/run1/outx</c>: one line per tick, <c>FX&lt;id&gt;#&lt;slot&gt;@(x,y,z)[forces] ctx(...)</c>, the generator word before and after). The inputs of a row are its <c>ctx</c> (the hero at the call:
/// state, <c>+0x1C</c>, <c>+0xB0</c>, facing, slope, forces) and the position of the slot; the expected string is the effect the log shows, written <c>id@x,y,z[forceX,forceY,forceZ]</c>, and the generator word after the call (so the number of draws, and their order, are checked).
/// The rows are generated from the logs (<c>docs/plan-e20-annexe/e20-e2/t1/gen.py</c>), never computed. Against the T1 skeleton every creator does nothing: every row is red.
/// </summary>
[Collection(RandomStaticStateCollection.Name)]
public sealed class StepDustEffectTests : IDisposable
{
    private const int HeroX = 40894464;
    private const int HeroY = 31457280;
    private const int HeroZ = 1;
    private const int Dust = 7;

    private const uint Seed = 0x12345678u;

    public StepDustEffectTests()
    {
        GameRandom.Reset();
        NativeEffects.StepDustCreatedForTests = null;
        NativeEffects.CreatedForTests = null;
    }

    public void Dispose()
    {
        GameRandom.Reset();
        NativeEffects.StepDustCreatedForTests = null;
        NativeEffects.CreatedForTests = null;
    }

    /// <summary>What a call left: the effects it created (in slot order, as <c>id@x,y,z[fx,fy,fz]</c>), the generator word after it and the effects the dedicated seam was told (as the same strings, taken when it was told).</summary>
    private sealed record Outcome(string Effects, uint SeedAfter, IReadOnlyList<string> Told, IReadOnlyList<int> Ids);

    private static string Describe(EffectSlot s) => $"{s.TargetEffect}@{s.X},{s.Y},{s.Z}[{s.ForceX},{s.ForceY},{s.ForceZ}]";

    private static EffectReservoir Reservoir(int freeSlots = EffectReservoir.SlotCount)
    {
        var reservoir = new EffectReservoir(EffectBank.Empty);
        for (var i = 0; i < EffectReservoir.SlotCount - freeSlots; i++)
        {
            Assert.NotNull(reservoir.Create(false, 1, 0, 0, 0, 0)); // an occupant of the pool: the creators see a reservoir with `freeSlots` free slots.
        }

        return reservoir;
    }

    private static Outcome Play(uint seed, Action<EffectReservoir> create, int freeSlots = EffectReservoir.SlotCount)
    {
        var reservoir = Reservoir(freeSlots);
        return Continue(reservoir, EffectReservoir.SlotCount - freeSlots, seed, create);
    }

    /// <summary>One more call on <paramref name="reservoir"/> (whose first <paramref name="occupied"/> slots are the pool's occupants): the effects of this call alone are the active slots created since <paramref name="alreadyCreated"/>.</summary>
    private static Outcome Continue(EffectReservoir reservoir, int occupied, uint seed, Action<EffectReservoir> create, int alreadyCreated = 0)
    {
        var told = new List<string>();
        NativeEffects.StepDustCreatedForTests = slot => told.Add(Describe(slot));
        GameRandom.RandomSeed = seed;
        try
        {
            create(reservoir);
        }
        finally
        {
            NativeEffects.StepDustCreatedForTests = null;
        }

        var made = reservoir.Slots.Skip(occupied + alreadyCreated).Where(s => s.Active).ToList();
        return new Outcome(string.Join(";", made.Select(Describe)), (uint)GameRandom.RandomSeed, told, made.Select(s => s.TargetEffect).ToList());
    }

    private static void AssertNothing(Outcome outcome, uint seed)
    {
        Assert.Equal(string.Empty, outcome.Effects);
        Assert.Equal(seed, outcome.SeedAfter);
    }

    // ---------------------------------------------------------------------------------------------------------------------------------------------------------------
    // The run, the charge and the slide
    // ---------------------------------------------------------------------------------------------------------------------------------------------------------------

    [Theory]
    [InlineData(0x03u, 0, 28, 193536, 0, 6940672, 6553600, 1, 0x12345678u, "7@6940672,6553600,1[-96768,0,39939]", 0xB806E07Fu)] // p/P-sprint tick 29
    [InlineData(0x03u, 0, 32, 258048, 0, 7972864, 6553600, 1, 0xB806E07Fu, "7@7972864,6553600,1[-129024,0,21097]", 0x24D2C78Au)] // p/P-sprint tick 33
    [InlineData(0x03u, 0, 36, 258048, 0, 9005056, 6553600, 1, 0x24D2C78Au, "7@9005056,6553600,1[-129024,0,28331]", 0x5D571F09u)] // p/P-sprint tick 37
    [InlineData(0x03u, 1, 32, 258048, 0, 7972864, 6553600, 1, 0x12345678u, "6@7972864,6553600,1[-64512,0,0]", 0xB806E07Fu)] // p/P-s1run tick 33
    [InlineData(0x03u, 2, 32, 258048, 0, 7972864, 6553600, 1, 0x12345678u, "6@7972864,6553600,1[-64512,0,0]", 0xB806E07Fu)] // p/P-s2run tick 33
    [InlineData(0x03u, 3, 32, 258048, 0, 7972864, 6553600, 1, 0xB806E07Fu, "7@7972864,6553600,1[-129024,0,21097]", 0x24D2C78Au)] // p/P-s3run tick 33
    [InlineData(0x2Au, 0, 64, 225792, 0, 16149760, 6553600, 1, 0xECCE7F87u, "7@16149760,6553600,1[28224,0,21453]", 0x279A5972u)] // p/P-stop tick 65
    [InlineData(0x04u, 0, 40, 254016, 0, 10033216, 6553600, 1, 0x5D571F09u, "7@10033216,6553600,1[31752,0,38879]", 0xAFBE9EACu)] // p/P-tackle tick 41
    [InlineData(0x2Au, 2, 72, 241920, 0, 18270592, 6553600, 1, 0x3DC70963u, "6@18270592,6553600,1[0,0,0]", 0xA3E4185Eu)] // p/P-s2run tick 73
    [InlineData(0x03u, 0, 28, 0, 129024, 40894464, 31715328, 1, 0x12345678u, "7@40894464,31715328,1[0,-64512,39939]", 0xB806E07Fu)] // x7/X7-run-down tick 29
    [InlineData(0x03u, 0, 28, -193536, 0, 40507392, 31457280, 1, 0x12345678u, "7@40507392,31457280,1[96768,0,39939]", 0xB806E07Fu)] // x7/X7-run-left tick 29
    [InlineData(0x03u, 0, 28, 0, -129024, 40894464, 31199232, 1, 0x12345678u, "7@40894464,31199232,1[0,64512,39939]", 0xB806E07Fu)] // x7/X7-run-up tick 29
    public void RunDust_TheCloudOrTheSplash_IsTheRowOfTheOracle(uint state, int slope, int frameCounter, int forceX, int forceY, int x, int y, int z, uint seed, string expected, uint seedAfter)
    {
        var outcome = Play(seed, r => NativeEffects.CreateRunDust(r, Dust, state, slope, frameCounter, forceX, forceY, x, y, z));

        Assert.Equal(expected, outcome.Effects);
        Assert.Equal(seedAfter, outcome.SeedAfter);
    }

    [Theory]
    [InlineData(0x03u, 0, 27, 43, new[] { 28, 32, 36, 40 })] // P-sprint: the run on the ground, a cloud every 4 ticks (the call of tick t has +0x1C = t - 1).
    [InlineData(0x03u, 1, 27, 59, new[] { 32, 40, 48, 56 })] // P-s1run: the run on the slope 1 (the water), every 8 ticks.
    [InlineData(0x03u, 2, 27, 59, new[] { 32, 40, 48, 56 })] // P-s2run: the slope 2, every 8.
    [InlineData(0x04u, 0, 40, 55, new[] { 40, 44, 48, 52 })] // P-tackle: the charge, every 4.
    [InlineData(0x2Au, 0, 61, 76, new[] { 64, 68, 72, 76 })] // P-stop: the slide, every 4.
    [InlineData(0x2Au, 2, 72, 85, new[] { 72, 80 })] // P-s2run: the slide on the slope 2, a splash every 8.
    public void RunDust_TheCadence_IsEveryFourTicksOnTheGround_AndEveryEightOnTheWater(uint state, int slope, int firstCounter, int lastCounter, int[] createdAt)
    {
        for (var counter = firstCounter; counter <= lastCounter; counter++)
        {
            var outcome = Play(Seed, r => NativeEffects.CreateRunDust(r, Dust, state, slope, counter, 258048, 0, HeroX, HeroY, HeroZ));

            if (createdAt.Contains(counter))
            {
                Assert.Single(outcome.Ids);
                Assert.NotEqual(Seed, outcome.SeedAfter); // one number is drawn for a created cloud (the water included).
            }
            else
            {
                AssertNothing(outcome, Seed);
            }
        }
    }

    // ---------------------------------------------------------------------------------------------------------------------------------------------------------------
    // The preparation of the run
    // ---------------------------------------------------------------------------------------------------------------------------------------------------------------

    [Theory]
    [InlineData(0, 32, 1, 3, 40894464, 31457280, 1, 0x12345678u, "7@40894464,31457280,1[-3061,9370,11179]", 0x5D571F09u)] // x1/X1-prep-face3 tick 33
    [InlineData(0, 40, 1, 3, 40894464, 31457280, 1, 0x5D571F09u, "7@40894464,31457280,1[-6242,10169,13437]", 0xA3E4185Eu)] // x1/X1-prep-face3 tick 41
    [InlineData(0, 48, 1, 3, 40894464, 31457280, 1, 0xA3E4185Eu, "7@40894464,31457280,1[-32581,15673,15770]", 0xECCE7F87u)] // x1/X1-prep-face3 tick 49
    [InlineData(0, 56, 2, 3, 40894464, 31457280, 1, 0xECCE7F87u, "7@40894464,31457280,1[-87781,16640,19001]", 0x8BD96DD4u)] // x1/X1-prep-face3 tick 57
    [InlineData(0, 76, 3, 3, 40894464, 31457280, 1, 0x6091BC5Au, "7@40894464,31457280,1[13164,26770,26774]", 0xA2571973u)] // x1/X1-prep-face3 tick 77
    [InlineData(0, 32, 1, 0, 40894464, 31457280, 1, 0x12345678u, "7@40894464,31457280,1[21515,-6958,11179]", 0x5D571F09u)] // x1/X1-prep-face0 tick 33
    [InlineData(0, 76, 3, 0, 40894464, 31457280, 1, 0x6091BC5Au, "7@40894464,31457280,1[62316,50319,26774]", 0xA2571973u)] // x1/X1-prep-face0 tick 77
    [InlineData(0, 32, 1, 1, 40894464, 31457280, 1, 0x12345678u, "7@40894464,31457280,1[21515,-23342,11179]", 0x5D571F09u)] // x1/X1-prep-face1 tick 33
    [InlineData(0, 32, 1, 2, 40894464, 31457280, 1, 0x12345678u, "7@40894464,31457280,1[46091,-23342,11179]", 0x5D571F09u)] // x1/X1-prep-face2 tick 33
    [InlineData(1, 32, 1, 3, 40894464, 31457280, 1, 0x12345678u, "6@40894464,31457280,1[-13819,0,0]", 0x5D571F09u)] // x2/X2-prep-slope1 tick 33
    [InlineData(1, 88, 3, 3, 40894464, 31457280, 1, 0x8BD96DD4u, "6@40894464,31457280,1[-5327,0,0]", 0xAAC6E9D5u)] // x2/X2-prep-slope1 tick 89
    [InlineData(2, 32, 1, 3, 40894464, 31457280, 1, 0x12345678u, "6@40894464,31457280,1[-13819,0,0]", 0x5D571F09u)] // x2/X2-prep-slope2 tick 33
    [InlineData(3, 32, 1, 3, 40894464, 31457280, 1, 0x12345678u, "7@40894464,31457280,1[-3061,9370,11179]", 0x5D571F09u)] // x2/X2-prep-slope3 tick 33
    public void PrepareDust_TheCloudOrTheSplash_IsTheRowOfTheOracle(int slope, int frameCounter, int endCounter, int facing, int x, int y, int z, uint seed, string expected, uint seedAfter)
    {
        var outcome = Play(seed, r => NativeEffects.CreateSprintPrepareDust(r, Dust, slope, frameCounter, endCounter, facing, x, y, z));

        Assert.Equal(expected, outcome.Effects);
        Assert.Equal(seedAfter, outcome.SeedAfter);
    }

    [Theory]
    [InlineData(0, 0, 4, false)] // x1/X1-prep-face3 tick 5
    [InlineData(0, 0, 8, false)] // x1/X1-prep-face3 tick 9
    [InlineData(0, 0, 12, false)] // x1/X1-prep-face3 tick 13
    [InlineData(0, 0, 16, false)] // x1/X1-prep-face3 tick 17
    [InlineData(0, 0, 20, false)] // x1/X1-prep-face3 tick 21
    [InlineData(0, 0, 24, false)] // x1/X1-prep-face3 tick 25
    [InlineData(0, 1, 28, false)] // x1/X1-prep-face3 tick 29
    [InlineData(0, 1, 32, true)] // x1/X1-prep-face3 tick 33
    [InlineData(0, 1, 33, false)] // x1/X1-prep-face3 tick 34
    [InlineData(0, 1, 35, false)] // x1/X1-prep-face3 tick 36
    [InlineData(0, 1, 36, false)] // x1/X1-prep-face3 tick 37
    [InlineData(0, 1, 40, true)] // x1/X1-prep-face3 tick 41
    [InlineData(0, 1, 44, false)] // x1/X1-prep-face3 tick 45
    [InlineData(0, 1, 48, true)] // x1/X1-prep-face3 tick 49
    [InlineData(0, 2, 52, false)] // x1/X1-prep-face3 tick 53
    [InlineData(0, 2, 56, true)] // x1/X1-prep-face3 tick 57
    [InlineData(0, 2, 60, false)] // x1/X1-prep-face3 tick 61
    [InlineData(0, 2, 64, true)] // x1/X1-prep-face3 tick 65
    [InlineData(0, 2, 68, false)] // x1/X1-prep-face3 tick 69
    [InlineData(0, 2, 72, true)] // x1/X1-prep-face3 tick 73
    [InlineData(0, 3, 76, true)] // x1/X1-prep-face3 tick 77
    [InlineData(0, 3, 77, false)] // x1/X1-prep-face3 tick 78
    [InlineData(0, 3, 78, false)] // x1/X1-prep-face3 tick 79
    [InlineData(0, 3, 79, false)] // x1/X1-prep-face3 tick 80
    [InlineData(0, 3, 80, true)] // x1/X1-prep-face3 tick 81
    [InlineData(0, 3, 84, true)] // x1/X1-prep-face3 tick 85
    [InlineData(0, 3, 88, true)] // x1/X1-prep-face3 tick 89
    [InlineData(0, 3, 92, true)] // x1/X1-prep-face3 tick 93
    [InlineData(0, 3, 96, true)] // x1/X1-prep-face3 tick 97
    [InlineData(0, 4, 100, true)] // x1/X1-prep-face3 tick 101
    [InlineData(0, 4, 104, true)] // x1/X1-prep-face3 tick 105
    [InlineData(0, 4, 108, true)] // x1/X1-prep-face3 tick 109
    [InlineData(0, 4, 112, true)] // x1/X1-prep-face3 tick 113
    [InlineData(0, 4, 116, true)] // x1/X1-prep-face3 tick 117
    [InlineData(0, 4, 120, true)] // x1/X1-prep-face3 tick 121
    [InlineData(1, 0, 4, false)] // x2/X2-prep-slope1 tick 5
    [InlineData(1, 0, 8, false)] // x2/X2-prep-slope1 tick 9
    [InlineData(1, 0, 12, false)] // x2/X2-prep-slope1 tick 13
    [InlineData(1, 0, 16, false)] // x2/X2-prep-slope1 tick 17
    [InlineData(1, 0, 20, false)] // x2/X2-prep-slope1 tick 21
    [InlineData(1, 0, 24, false)] // x2/X2-prep-slope1 tick 25
    [InlineData(1, 1, 28, false)] // x2/X2-prep-slope1 tick 29
    [InlineData(1, 1, 32, true)] // x2/X2-prep-slope1 tick 33
    [InlineData(1, 1, 33, false)] // x2/X2-prep-slope1 tick 34
    [InlineData(1, 1, 35, false)] // x2/X2-prep-slope1 tick 36
    [InlineData(1, 1, 36, false)] // x2/X2-prep-slope1 tick 37
    [InlineData(1, 1, 40, false)] // x2/X2-prep-slope1 tick 41
    [InlineData(1, 1, 44, false)] // x2/X2-prep-slope1 tick 45
    [InlineData(1, 1, 48, true)] // x2/X2-prep-slope1 tick 49
    [InlineData(1, 2, 52, false)] // x2/X2-prep-slope1 tick 53
    [InlineData(1, 2, 56, false)] // x2/X2-prep-slope1 tick 57
    [InlineData(1, 2, 60, false)] // x2/X2-prep-slope1 tick 61
    [InlineData(1, 2, 64, true)] // x2/X2-prep-slope1 tick 65
    [InlineData(1, 2, 68, false)] // x2/X2-prep-slope1 tick 69
    [InlineData(1, 2, 72, false)] // x2/X2-prep-slope1 tick 73
    [InlineData(1, 3, 76, false)] // x2/X2-prep-slope1 tick 77
    [InlineData(1, 3, 77, false)] // x2/X2-prep-slope1 tick 78
    [InlineData(1, 3, 78, false)] // x2/X2-prep-slope1 tick 79
    [InlineData(1, 3, 79, false)] // x2/X2-prep-slope1 tick 80
    [InlineData(1, 3, 80, true)] // x2/X2-prep-slope1 tick 81
    [InlineData(1, 3, 84, false)] // x2/X2-prep-slope1 tick 85
    [InlineData(1, 3, 88, true)] // x2/X2-prep-slope1 tick 89
    [InlineData(1, 3, 92, false)] // x2/X2-prep-slope1 tick 93
    [InlineData(1, 3, 96, true)] // x2/X2-prep-slope1 tick 97
    [InlineData(1, 4, 100, false)] // x2/X2-prep-slope1 tick 101
    [InlineData(1, 4, 104, true)] // x2/X2-prep-slope1 tick 105
    [InlineData(1, 4, 108, false)] // x2/X2-prep-slope1 tick 109
    [InlineData(1, 4, 112, true)] // x2/X2-prep-slope1 tick 113
    [InlineData(1, 4, 116, false)] // x2/X2-prep-slope1 tick 117
    [InlineData(1, 4, 120, true)] // x2/X2-prep-slope1 tick 121
    public void PrepareDust_TheGate_IsTheMaskOfTheRankMinusOne_AndNothingBeforeTheFirstEnd(int slope, int endCounter, int frameCounter, bool created)
    {
        var outcome = Play(Seed, r => NativeEffects.CreateSprintPrepareDust(r, Dust, slope, frameCounter, endCounter, 3, HeroX, HeroY, HeroZ));

        if (created)
        {
            Assert.Single(outcome.Ids);
            Assert.NotEqual(Seed, outcome.SeedAfter);
            Assert.Equal(slope == 1 ? 6 : 7, outcome.Ids[0]);
        }
        else
        {
            AssertNothing(outcome, Seed);
        }
    }

    // ---------------------------------------------------------------------------------------------------------------------------------------------------------------
    // The swim dash
    // ---------------------------------------------------------------------------------------------------------------------------------------------------------------

    [Theory]
    [InlineData(24, 135168, 0, 42731520, 31457280, 1, 0x12345678u, "6@42731520,31457280,1[-33792,0,0]", 0x12345678u)] // p/P-deep tick 25
    [InlineData(32, 135168, 0, 43812864, 31457280, 1, 0x12345678u, "6@43812864,31457280,1[-33792,0,0]", 0x12345678u)] // p/P-deep tick 33
    [InlineData(24, 0, 90112, 40894464, 32681984, 1, 0x12345678u, "6@40894464,32681984,1[0,-22528,0]", 0x12345678u)] // x7/X7-dive-down tick 25
    [InlineData(24, -135168, 0, 39057408, 31457280, 1, 0x12345678u, "6@39057408,31457280,1[33792,0,0]", 0x12345678u)] // x7/X7-dive-left tick 25
    [InlineData(24, 0, -90112, 40894464, 30232576, 1, 0x12345678u, "6@40894464,30232576,1[0,22528,0]", 0x12345678u)] // x7/X7-dive-up tick 25
    public void SwimDashSplash_IsTheRowOfTheOracle_AndDrawsNothing(int frameCounter, int forceX, int forceY, int x, int y, int z, uint seed, string expected, uint seedAfter)
    {
        var outcome = Play(seed, r => NativeEffects.CreateSwimDashSplash(r, frameCounter, forceX, forceY, x, y, z));

        Assert.Equal(expected, outcome.Effects);
        Assert.Equal(seedAfter, outcome.SeedAfter);
        Assert.Equal(seed, outcome.SeedAfter);
    }

    [Fact]
    public void SwimDashSplash_TheCadence_IsEveryEightTicks()
    {
        for (var counter = 24; counter <= 47; counter++)
        {
            var outcome = Play(Seed, r => NativeEffects.CreateSwimDashSplash(r, counter, 135168, 0, HeroX, HeroY, HeroZ)); // P-deep: the effect 6 at the calls of +0x1C = 24, 32, 40.

            if (counter is 24 or 32 or 40)
            {
                Assert.Equal(new[] { 6 }, outcome.Ids);
            }
            else
            {
                AssertNothing(outcome, Seed);
            }
        }
    }

    // ---------------------------------------------------------------------------------------------------------------------------------------------------------------
    // The sand
    // ---------------------------------------------------------------------------------------------------------------------------------------------------------------

    [Theory]
    [InlineData(0x23u, 0, 0x12345678u, "7@41238693,31083820,1[0,0,89431]", 0x5D571F09u)] // x3/X3-sand-23 tick 1
    [InlineData(0x24u, 0, 0x12345678u, "7@41238693,31083820,1[0,0,89431]", 0x5D571F09u)] // x3/X3-sand-24 tick 1
    public void SandDust_IsTheRowOfTheOracle_ThePositionMovedAndTheLiftForced(uint state, int frameCounter, uint seed, string expected, uint seedAfter)
    {
        var outcome = Play(seed, r => NativeEffects.CreateSandDust(r, Dust, state, frameCounter, HeroX, HeroY, HeroZ));

        Assert.Equal(expected, outcome.Effects);
        Assert.Equal(seedAfter, outcome.SeedAfter);
    }

    [Theory]
    [InlineData(0x23u, 0, 47, new[] { 0, 8, 16, 24, 32, 40 })] // X3-sand-23: the state poked at every tick, one effect every 8 ticks, no test of zero on the effect.
    [InlineData(0x24u, 0, 47, new[] { 0, 4, 8, 12, 16, 20, 24, 28, 32, 36, 40, 44 })] // X3-sand-24: every 4.
    public void SandDust_TheCadence_IsEveryEightTicksIn0x23_AndEveryFourIn0x24(uint state, int firstCounter, int lastCounter, int[] createdAt)
    {
        for (var counter = firstCounter; counter <= lastCounter; counter++)
        {
            var outcome = Play(Seed, r => NativeEffects.CreateSandDust(r, Dust, state, counter, HeroX, HeroY, HeroZ));

            if (createdAt.Contains(counter))
            {
                Assert.Equal(new[] { Dust }, outcome.Ids);
                Assert.NotEqual(Seed, outcome.SeedAfter);
            }
            else
            {
                AssertNothing(outcome, Seed);
            }
        }
    }

    // ---------------------------------------------------------------------------------------------------------------------------------------------------------------
    // The landing
    // ---------------------------------------------------------------------------------------------------------------------------------------------------------------

    [Theory]
    [InlineData(0, 0x12345678u, "7@40894464,31457280,1[43029,-46683,0];7@40894464,31457280,1[-26619,24445,0];7@40894464,31457280,1[-50859,18376,0]", 0xA3E4185Eu)] // p/P-jump tick 22
    [InlineData(1, 0x12345678u, "6@40894464,31457280,1[0,0,0]", 0x12345678u)] // p/P-s1jump tick 22
    [InlineData(3, 0x12345678u, "7@40894464,31457280,1[43029,-46683,0];7@40894464,31457280,1[-26619,24445,0];7@40894464,31457280,1[-50859,18376,0]", 0xA3E4185Eu)] // p/P-s3jump tick 22
    [InlineData(2, 0x12345678u, "6@40894464,31457280,1[0,0,0]", 0x12345678u)] // x4/X4-land-s2-2C tick 1
    [InlineData(4, 0x12345678u, "6@40894464,31457280,1[0,0,0]", 0x12345678u)] // x4/X4-land-s4-2C tick 1
    [InlineData(5, 0x12345678u, "7@40894464,31457280,1[43029,-46683,0];7@40894464,31457280,1[-26619,24445,0];7@40894464,31457280,1[-50859,18376,0]", 0xA3E4185Eu)] // x4/X4-land-s5-2C tick 1
    [InlineData(6, 0x12345678u, "7@40894464,31457280,1[43029,-46683,0];7@40894464,31457280,1[-26619,24445,0];7@40894464,31457280,1[-50859,18376,0]", 0xA3E4185Eu)] // x4/X4-land-s6-2C tick 1
    [InlineData(7, 0x12345678u, "7@40894464,31457280,1[43029,-46683,0];7@40894464,31457280,1[-26619,24445,0];7@40894464,31457280,1[-50859,18376,0]", 0xA3E4185Eu)] // x4/X4-land-s7-2C tick 1
    public void LandingDust_ThreeCloudsOrOneSplash_IsTheRowOfTheOracle(int slope, uint seed, string expected, uint seedAfter)
    {
        var outcome = Play(seed, r => NativeEffects.CreateLandingDust(r, Dust, slope, HeroX, HeroY, HeroZ));

        Assert.Equal(expected, outcome.Effects);
        Assert.Equal(seedAfter, outcome.SeedAfter);
    }

    // ---------------------------------------------------------------------------------------------------------------------------------------------------------------
    // The full reservoir (X6 of the oracle)
    // ---------------------------------------------------------------------------------------------------------------------------------------------------------------

    [Fact]
    public void FullReservoir_NoCreator_CreatesAnythingOrDrawsANumber_WhateverItsGates()
    {
        var calls = new (string Name, Action<EffectReservoir> Call)[]
        {
            ("the run on the ground", r => NativeEffects.CreateRunDust(r, Dust, 0x03u, 0, 28, 193536, 0, HeroX, HeroY, HeroZ)), // X6-full-sprint
            ("the run on the water", r => NativeEffects.CreateRunDust(r, Dust, 0x03u, 1, 32, 258048, 0, HeroX, HeroY, HeroZ)), // X6-two-s1run
            ("the slide", r => NativeEffects.CreateRunDust(r, Dust, 0x2Au, 0, 64, 225792, 0, HeroX, HeroY, HeroZ)), // X6-full-stop
            ("the preparation", r => NativeEffects.CreateSprintPrepareDust(r, Dust, 0, 32, 1, 3, HeroX, HeroY, HeroZ)), // X6-full-prep
            ("the dive", r => NativeEffects.CreateSwimDashSplash(r, 24, 135168, 0, HeroX, HeroY, HeroZ)), // X6-full-dive
            ("the sand", r => NativeEffects.CreateSandDust(r, Dust, 0x23u, 0, HeroX, HeroY, HeroZ)), // X6-full-sand
            ("the landing", r => NativeEffects.CreateLandingDust(r, Dust, 0, HeroX, HeroY, HeroZ)), // X6-full-jump
            ("the splash of the landing", r => NativeEffects.CreateLandingDust(r, Dust, 1, HeroX, HeroY, HeroZ)),
        };

        foreach (var (name, call) in calls)
        {
            var outcome = Play(Seed, call, freeSlots: 0);

            Assert.True(outcome.Effects.Length == 0 && outcome.SeedAfter == Seed && outcome.Told.Count == 0, $"{name}: a full reservoir creates nothing and draws nothing (effects '{outcome.Effects}', word {outcome.SeedAfter:X8})");
        }
    }

    [Fact]
    public void TwoFreeSlots_TheLanding_CreatesTwoClouds_AndDrawsFourNumbers_NotSix()
    {
        // X6-two-jump tick 22: "rng 12345678>AFBE9EAC d=4 ... REFUSED(id=7) FX7#0 ... FX7#1".
        var outcome = Play(Seed, r => NativeEffects.CreateLandingDust(r, Dust, 0, HeroX, HeroY, HeroZ), freeSlots: 2);

        Assert.Equal("7@40894464,31457280,1[43029,-46683,0];7@40894464,31457280,1[-26619,24445,0]", outcome.Effects);
        Assert.Equal(0xAFBE9EACu, outcome.SeedAfter);
    }

    [Fact]
    public void TwoFreeSlots_TheRun_CreatesTwoClouds_ThenRefusesWithoutDrawing()
    {
        // X6-two-sprint ticks 29, 33 and 37: two clouds (one number each), then "REFUSED(id=7)" with the word unchanged.
        var reservoir = Reservoir(freeSlots: 2);
        var occupied = EffectReservoir.SlotCount - 2;

        var first = Continue(reservoir, occupied, Seed, r => NativeEffects.CreateRunDust(r, Dust, 0x03u, 0, 28, 193536, 0, 6940672, 6553600, 1));
        var second = Continue(reservoir, occupied, 0xB806E07Fu, r => NativeEffects.CreateRunDust(r, Dust, 0x03u, 0, 32, 258048, 0, 7972864, 6553600, 1), alreadyCreated: 1);
        var third = Continue(reservoir, occupied, 0x24D2C78Au, r => NativeEffects.CreateRunDust(r, Dust, 0x03u, 0, 36, 258048, 0, 9005056, 6553600, 1), alreadyCreated: 2);

        Assert.Equal("7@6940672,6553600,1[-96768,0,39939]", first.Effects);
        Assert.Equal(0xB806E07Fu, first.SeedAfter);
        Assert.Equal("7@7972864,6553600,1[-129024,0,21097]", second.Effects);
        Assert.Equal(0x24D2C78Au, second.SeedAfter);
        Assert.Equal(string.Empty, third.Effects); // the gate passes (+0x1C = 36) but the pool is full: no creation and no number.
        Assert.Equal(0x24D2C78Au, third.SeedAfter);
    }

    // ---------------------------------------------------------------------------------------------------------------------------------------------------------------
    // The effect of the map and the test seam
    // ---------------------------------------------------------------------------------------------------------------------------------------------------------------

    [Fact]
    public void TheEffectOfTheMap_IsTheOneTheCreatorsMake_TheSplashOfTheWaterSlopesIsAlwaysSix()
    {
        const int Other = 9;
        Assert.Equal(new[] { Other }, Play(Seed, r => NativeEffects.CreateRunDust(r, Other, 0x03u, 0, 28, 193536, 0, HeroX, HeroY, HeroZ)).Ids);
        Assert.Equal(new[] { 6 }, Play(Seed, r => NativeEffects.CreateRunDust(r, Other, 0x03u, 1, 32, 258048, 0, HeroX, HeroY, HeroZ)).Ids);
        Assert.Equal(new[] { Other }, Play(Seed, r => NativeEffects.CreateSprintPrepareDust(r, Other, 0, 32, 1, 3, HeroX, HeroY, HeroZ)).Ids);
        Assert.Equal(new[] { 6 }, Play(Seed, r => NativeEffects.CreateSprintPrepareDust(r, Other, 2, 32, 1, 3, HeroX, HeroY, HeroZ)).Ids);
        Assert.Equal(new[] { Other }, Play(Seed, r => NativeEffects.CreateSandDust(r, Other, 0x23u, 0, HeroX, HeroY, HeroZ)).Ids);
        Assert.Equal(new[] { Other, Other, Other }, Play(Seed, r => NativeEffects.CreateLandingDust(r, Other, 0, HeroX, HeroY, HeroZ)).Ids);
        Assert.Equal(new[] { 6 }, Play(Seed, r => NativeEffects.CreateLandingDust(r, Other, 4, HeroX, HeroY, HeroZ)).Ids);
    }

    [Fact]
    public void TheDedicatedSeam_IsToldEachEffectOnceItsFieldsAreWritten_AndTheSharedSeamNone()
    {
        var shared = new List<EffectSlot>();
        NativeEffects.CreatedForTests = shared.Add; // fourteen benches read it without a filter on the identifier (D-E2-8).

        var outcome = Play(Seed, r => NativeEffects.CreateLandingDust(r, Dust, 0, HeroX, HeroY, HeroZ));

        Assert.Equal(3, outcome.Told.Count);
        Assert.Equal(outcome.Effects, string.Join(";", outcome.Told)); // told once the forces are written, in order.
        Assert.Empty(shared);
    }
}
