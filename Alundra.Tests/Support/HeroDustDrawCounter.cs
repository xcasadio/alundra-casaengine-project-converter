#nullable enable
using System;
using System.Collections.Generic;
using Alundra.Hero;
using Alundra.Rng;
using Alundra.Rendering.Effects;

namespace Alundra.Tests.Support;

/// <summary>
/// E20.e2: counts the numbers of the generator that the dust of the steps of the hero draws, for the arcs whose script reads the generator after the hero has run, landed or dived (the ship's roll of the map 392). It listens to the dedicated
/// seam of the dust (<see cref="NativeEffects.StepDustCreatedForTests"/>) and to the stub journal (<see cref="PlayerAnimationEffects.StubCallsForTests"/>), and counts by the step part that queued the cloud, never by what the code drew:
/// the preparation of the run three numbers, the run, the charge and the slide one, the sand three, the landing two for each of its three clouds (the splash of the dive draws none; the landing on a water slope, one splash without a number, is not told apart: no arc that uses this counter lands there). Per thread; the seams are put back on disposal.
/// </summary>
internal sealed class HeroDustDrawCounter : IDisposable
{
    /// <summary>The numbers drawn so far by the clouds created while the counter lives.</summary>
    internal int Draws { get; private set; }

    internal HeroDustDrawCounter()
    {
        PlayerAnimationEffects.StubCallsForTests = new List<(int Mode, string Stub, uint State)>();
        NativeEffects.StepDustCreatedForTests = _ => Draws += DrawsOfTheLastCloud();
    }

    public void Dispose()
    {
        PlayerAnimationEffects.StubCallsForTests = null;
        NativeEffects.StepDustCreatedForTests = null;
    }

    /// <summary>The number of steps of the stream (<c>x -> x * 0x7D2B89DD + 0xE06A02E7</c>, mod 2^32) from the word of the executable (<c>0xB017C93D</c>) to <paramref name="word"/>; -1 if it is not within 4096 steps.</summary>
    internal static int StepsOfTheStream(uint word)
    {
        var x = (uint)GameRandom.InitialSeed;
        for (var n = 0; n < 4096; n++)
        {
            if (x == word)
            {
                return n;
            }

            x = unchecked(x * 0x7D2B89DDu + 0xE06A02E7u);
        }

        return -1;
    }

    /// <summary>The numbers drawn by the cloud being created, by the last of the three step parts in the journal (the one that queued it).</summary>
    private static int DrawsOfTheLastCloud()
    {
        var journal = PlayerAnimationEffects.StubCallsForTests!;
        for (var i = journal.Count - 1; i >= 0; i--)
        {
            var (_, stub, state) = journal[i];
            if (stub == PlayerAnimationEffects.RunStepStubName)
            {
                return 3;
            }

            if (stub == PlayerAnimationEffects.LandingStubName)
            {
                return 2;
            }

            if (stub == PlayerAnimationEffects.WalkStepStubName)
            {
                return state is 0x23 or 0x24 ? 3 : state == 0x28 ? 0 : 1;
            }
        }

        throw new InvalidOperationException("a cloud of the steps without a step part in the journal");
    }
}
