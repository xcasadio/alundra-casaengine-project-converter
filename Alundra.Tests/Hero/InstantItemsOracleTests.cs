#nullable enable
using System;
using System.Linq;
using Alundra.Hero;
using Alundra.Tests.Audio;
using Alundra.Tests.Support;
using Xunit;

namespace Alundra.Tests.Hero;

/// <summary>
/// E20.h1 T2 (docs/plan-e20-heros.md section 1.30.5, (o1)): the five traces of the swim oracle where the hero floats in deep water with one of the five instant items equipped (<c>W9-item24</c>, <c>-25</c>, <c>-26</c>, <c>-27</c>, <c>-29</c>: the Circle at the
/// tick 10, the life and the magic of the harness at their maximum). The prediction written before (docs/plan-e20-annexe/e20-h1/t0/predictions.md (h)): five refusals, the sound 3 at the tick 10 and nothing else. The start is the entry of the table of
/// production (no seam), as (o1) of h0a and of h4a compare the others.
/// </summary>
[Collection(MusicPlayerSingletonCollection.Name)]
public sealed class InstantItemsOracleTests : IDisposable
{
    public InstantItemsOracleTests() => Reset();

    public void Dispose() => Reset();

    private static void Reset()
    {
        PlayerManager.ItemStartForTests = null;
        PlayerManager.ItemDriverForTests = null;
        PlayerManager.ItemCancelForTests = null;
        PlayerManager.ItemStubCallsForTests = null;
    }

    [Theory]
    [InlineData("w9/W9-item24")]
    [InlineData("w9/W9-item25")]
    [InlineData("w9/W9-item26")]
    [InlineData("w9/W9-item27")]
    [InlineData("w9/W9-item29")]
    public void O1_TheInstantItemAtFullLifeAndMagic_InDeepWater_IsRefusedWithTheSound3_AsTheOracle(string name)
    {
        var trace = RunOracleTrace.Load(name);
        var montage = RunMontage.Start(trace);
        montage.Play();

        RunMontage.AssertEqualToOracle(montage.CompareRows(int.MaxValue, 1, null, null, 16, 0, 0, null, compareEndCounter: true));

        Assert.Contains(montage.Rows, r => r.Tick == 10 && r.Sounds.Contains(3));
        Assert.Equal(1, montage.Rows.Sum(r => r.Sounds.Count(s => s == 3)));
        Assert.All(montage.Rows.Skip(1), r => Assert.Equal(0x1Du, r.AnimTarget));
    }
}
