#nullable enable
using System.Collections.Generic;
using Xunit;
using Alundra.Entities;
using Alundra.Hero;
using Alundra.Tests.Audio;

namespace Alundra.Tests.Hero;

/// <summary>
/// E20.h2 T1 (docs/plan-e20-heros.md section 1.30.6, phase A): the start of the sand cape, <c>0x80034320</c> (<see cref="SandCape.Start(EntityScriptProxy)"/>), and its driver, <c>0x80035260</c> (<see cref="SandCape.Drive"/>), called DIRECTLY on a bare hero (the table of
/// h0a is not touched in this phase). The expectations are the unit script of the oracle, replayed twice at T0 (<c>docs/plan-e20-annexe/e20-h2-disc/oracle/cape_units.py</c>, output <c>docs/plan-e20-annexe/e20-h2/t0/replay/run1/cape_units.stdout.txt</c>): the first branch
/// (nothing in use) wants the slope 3 and a state under 2, otherwise the sound 3 and the answer 1; the second (the cape in use) wants the state <c>0x22</c>, both final forces nil, the ground and no entity on the box, the slope is NOT tested; the driver answers 1 outside
/// the five states and cancels in the air and in deep water.
/// </summary>
[Collection(MusicPlayerSingletonCollection.Name)]
public sealed class SandCapeTests
{
    public static IEnumerable<object[]> StartGrid()
    {
        foreach (var slope in new[] { 0, 1, 2, 3, 4, 5, 6, 7 })
        {
            foreach (var state in new uint[] { 0, 1, 2, 0x2B })
            {
                yield return new object[] { slope, state, slope == 3 && state < 2 };
            }
        }
    }

    // -----------------------------------------------------------------------------------------
    // The first branch: nothing in use.
    // -----------------------------------------------------------------------------------------

    /// <summary>The grid of the oracle, slope 0 to 7 by state 0, 1, 2 and <c>0x2B</c>: only (3, 0) and (3, 1) start the plunge (answer 0, state <c>0x20</c>, no sound); the 30 others are the sound 3, answer 1, state unchanged.</summary>
    [Theory]
    [MemberData(nameof(StartGrid))]
    public void S1_TheFirstUse_StartsOnlyOnTheSlope3_FromTheIdleOrTheMoving_ElseTheSound3(int slope, uint state, bool starts)
    {
        var rig = new SandCapeRig(state, itemInUse: 0, slope: slope);

        var answer = SandCape.Start(rig.Hero);

        if (starts)
        {
            Assert.Equal(0, answer);
            Assert.Equal(0x20u, rig.Hero.TargetAnimationId);
            Assert.Empty(rig.Sounds.Requests);
        }
        else
        {
            Assert.Equal(1, answer);
            Assert.Equal(state, rig.Hero.TargetAnimationId);
            Assert.Equal(new[] { SandCapeRig.RefusalSound }, rig.Sounds.Requests);
        }
    }

    // -----------------------------------------------------------------------------------------
    // The second branch: the cape in use (the exit).
    // -----------------------------------------------------------------------------------------

    /// <summary>The ten lines of state and of force of the oracle's second use (the entity loop is empty): the state <c>0x22</c> on the ground with nil forces exits (answer 0, state <c>0x21</c>, no sound); the four other sand states,
    /// a non-nil final force on either axis (in both signs on X), the air and the state 0 are the sound 3, answer 1, state unchanged. With the two slope lines of <see cref="S3_TheSecondUse_DoesNotTestTheSlope"/> they are the twelve lines.</summary>
    [Theory]
    [InlineData(0x22u, 0, 0, 1, 3, true)]
    [InlineData(0x23u, 0, 0, 1, 3, false)]
    [InlineData(0x20u, 0, 0, 1, 3, false)]
    [InlineData(0x21u, 0, 0, 1, 3, false)]
    [InlineData(0x24u, 0, 0, 1, 3, false)]
    [InlineData(0x22u, 1, 0, 1, 3, false)]
    [InlineData(0x22u, 0, 1, 1, 3, false)]
    [InlineData(0x22u, -1, 0, 1, 3, false)]
    [InlineData(0x22u, 0, 0, 0, 3, false)]
    [InlineData(0x0u, 0, 0, 1, 3, false)]
    public void S2_TheSecondUse_ExitsOnlyFromTheRestState_OnTheGround_WithNilFinalForces_ElseTheSound3(uint state, int finalX, int finalY, int onGround, int slope, bool exits)
    {
        var rig = new SandCapeRig(state, slope: slope, onGround: onGround);
        rig.Hero.FinalForceX = finalX;
        rig.Hero.FinalForceY = finalY;

        var answer = rig.Exit();

        AssertExit(rig, state, answer, exits);
    }

    /// <summary>The slope is NOT tested on the way out (the oracle: <c>+0x18C</c> at 0 and at 4, deep water, the exit still succeeds): the two lines that complete the twelve.</summary>
    [Theory]
    [InlineData(0)]
    [InlineData(4)]
    public void S3_TheSecondUse_DoesNotTestTheSlope(int slope)
    {
        var rig = new SandCapeRig(0x22, slope: slope);

        var answer = rig.Exit();

        AssertExit(rig, 0x22, answer, true);
    }

    /// <summary>The second branch is taken because the cape is in use, whatever the state the first branch would have wanted: a hero in the state 0 with the cape in use does not start the plunge (the first branch is not tried).</summary>
    [Fact]
    public void S4_WithTheCapeInUse_TheStateZeroOnTheSlope3_DoesNotStartAPlunge()
    {
        var rig = new SandCapeRig(0, itemInUse: 0x20, slope: 3);

        var answer = rig.Exit();

        AssertExit(rig, 0, answer, false);
    }

    /// <summary>A hero whose host has no world (the production overload) has no entity to cover the box: the exit goes through, like the loop of an empty table.</summary>
    [Fact]
    public void S5_TheProductionOverload_OnAHostWithNoWorld_ExitsLikeAnEmptyTable()
    {
        var rig = new SandCapeRig(0x22);

        var answer = SandCape.Start(rig.Hero);

        AssertExit(rig, 0x22, answer, true);
    }

    private static void AssertExit(SandCapeRig rig, uint state, int answer, bool exits)
    {
        if (exits)
        {
            Assert.Equal(0, answer);
            Assert.Equal(0x21u, rig.Hero.TargetAnimationId);
            Assert.Empty(rig.Sounds.Requests);
        }
        else
        {
            Assert.Equal(1, answer);
            Assert.Equal(state, rig.Hero.TargetAnimationId);
            Assert.Equal(new[] { SandCapeRig.RefusalSound }, rig.Sounds.Requests);
        }
    }

    // -----------------------------------------------------------------------------------------
    // The driver 0x80035260.
    // -----------------------------------------------------------------------------------------

    /// <summary>The thirteen lines of the oracle's driver: outside <c>0x20</c> to <c>0x24</c> (unsigned, so <c>0x1F</c> and <c>0x25</c>, and the state 0 in the air or not) the answer is 1 and the cape stays in use (the wrapper frees it); in the air, or on the slope 4,
    /// the cape is cancelled (freed) and the answer is 1; otherwise 0, whatever the slope (3 is not tested: the slope 0 answers 0).</summary>
    [Theory]
    [InlineData(0x1Fu, 1, 3, 1, 0x20u)]
    [InlineData(0x20u, 1, 3, 0, 0x20u)]
    [InlineData(0x21u, 1, 3, 0, 0x20u)]
    [InlineData(0x22u, 1, 3, 0, 0x20u)]
    [InlineData(0x23u, 1, 3, 0, 0x20u)]
    [InlineData(0x24u, 1, 3, 0, 0x20u)]
    [InlineData(0x25u, 1, 3, 1, 0x20u)]
    [InlineData(0x22u, 0, 3, 1, 0u)]
    [InlineData(0x22u, 1, 4, 1, 0u)]
    [InlineData(0x22u, 0, 4, 1, 0u)]
    [InlineData(0x22u, 1, 0, 0, 0x20u)]
    [InlineData(0x0u, 1, 3, 1, 0x20u)]
    [InlineData(0x0u, 0, 3, 1, 0x20u)]
    public void D1_TheDriver_AnswersByTheStateTheGroundAndTheDeepWater(uint state, int onGround, int slope, int expected, uint itemAfter)
    {
        var rig = new SandCapeRig(state, slope: slope, onGround: onGround);

        var answer = SandCape.Drive(rig.Hero);

        Assert.Equal(expected, answer);
        Assert.Equal(itemAfter, rig.Hero.ItemInUse);
        Assert.Equal(state, rig.Hero.TargetAnimationId); // the cancellation by default writes no state.
    }

    /// <summary>The cancellation of the driver is the default one (the item freed, the state and the forces kept): the state <c>0x22</c> in the air stays <c>0x22</c> and the forces are not touched.</summary>
    [Fact]
    public void D2_TheCancellationOfTheDriver_KeepsTheForcesAndTheCarried()
    {
        var rig = new SandCapeRig(0x22, onGround: 0);
        rig.Hero.ForceX = 77;
        rig.Hero.ForceY = -5;

        var answer = SandCape.Drive(rig.Hero);

        Assert.Equal(1, answer);
        Assert.Equal(0u, rig.Hero.ItemInUse);
        Assert.Equal(77, rig.Hero.ForceX);
        Assert.Equal(-5, rig.Hero.ForceY);
        Assert.Null(rig.Hero.CarriedEntity);
    }
}
