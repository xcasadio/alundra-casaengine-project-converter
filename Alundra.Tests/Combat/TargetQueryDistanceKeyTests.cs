#nullable enable
using System.Collections.Generic;
using System.Linq;
using Xunit;
using Alundra.Combat;
using Alundra.Entities;

namespace Alundra.Tests.Combat;

/// <summary>
/// E20.h4e1 T1 (docs/plan-e20-heros.md section 1.31.7, test (q1), D-H4E1-3): <see cref="TargetQuery.DistanceKey"/>, the key the query writes in its array of keys (<c>0x800CC158</c>, read by the pilot of the wind tome 1), as the signed 32-bit word the pilot compares. The expected values are the keys the real
/// code wrote in the 130 vectors of the query (h4b), not computed by the code under test; the corner (dx = dy = -32 768 px, the key 2^31, negative as an <c>int</c>) and the wrap of the 32-bit difference are by hand next to their ordinary opposites.
/// </summary>
public sealed class TargetQueryDistanceKeyTests
{
    private static EntityScriptProxy At(int x, int y) => new() { PosX = x, PosY = y };

    [Fact]
    public void Q1_DistanceKey_EqualsTheKeyTheRealQueryWroteForEveryResultOfTheVectorsOfH4b()
    {
        var vectors = TargetQueryVectorAdapter.LoadAll();
        Assert.Equal(130, vectors.Count);
        var compared = 0;
        var wrong = new List<string>();
        foreach (var v in vectors)
        {
            for (var k = 0; k < v.RealSlots.Count; k++)
            {
                var entity = v.Entities.Single(e => e.Slot == v.RealSlots[k]);
                var key = TargetQuery.DistanceKey(v.Caller, entity);
                compared++;
                if (key != v.RealKeys[k])
                {
                    wrong.Add($"{v.File} #{v.Index} result {k} (slot {entity.Slot}): {key} (real code {v.RealKeys[k]})");
                }
            }
        }

        Assert.Empty(wrong);
        Assert.True(compared > 100, $"{compared} keys compared"); // the empty lists alone could not tell the key from nothing.
        Assert.Contains(vectors, v => v.RealKeys.Any(k => k > 0x6400)); // both sides of the bound the pilot compares are in the sample.
        Assert.Contains(vectors, v => v.RealKeys.Any(k => k is > 0 and <= 0x6400));
    }

    [Fact]
    public void Q1_DistanceKey_AtTheCornerOfMinus32768Pixels_IsTheNegativeInteger2Pow31_AndTheOrdinaryKeysAreTheSquaredDistance()
    {
        // The corner: dx = dy = -32 768 px, 2 * 2^30 = 2^31, the sign bit of the 32-bit word (the pilot keeps such a target, (int) key < 0x6401).
        var corner = TargetQuery.DistanceKey(At(0, 0), At(int.MinValue, int.MinValue));
        Assert.Equal(int.MinValue, corner);
        Assert.True(corner < 0x6401);

        // Next to it: an ordinary key, and the same distance on the other side of the caller (the sign of the difference does not matter).
        Assert.Equal(25, TargetQuery.DistanceKey(At(0, 0), At(3 << 16, 4 << 16)));
        Assert.Equal(25, TargetQuery.DistanceKey(At(0, 0), At(-3 << 16, -4 << 16)));
        Assert.Equal(0x6400, TargetQuery.DistanceKey(At(100 << 16, 100 << 16), At(260 << 16, 100 << 16)));
        Assert.Equal(0x6401, TargetQuery.DistanceKey(At(100 << 16, 100 << 16), At(260 << 16, 101 << 16)));
        Assert.False(TargetQuery.DistanceKey(At(100 << 16, 100 << 16), At(261 << 16, 100 << 16)) < 0x6401);
    }

    [Fact]
    public void Q1_DistanceKey_TakesTheDifferenceOn32Bits_ThenShiftsIt_AsTheQueryDoes()
    {
        // The difference wraps on 32 bits before the shift: 0x7FFFFFFF - int.MinValue = 0xFFFFFFFF = -1, so dx = -1 and the key is 1 (a 64-bit difference would give 32 767).
        Assert.Equal(1, TargetQuery.DistanceKey(At(int.MinValue, 0), At(int.MaxValue, 0)));

        // The shift floors the difference: 1.5 px east is 1, 1.5 px west is -2 (key 4).
        Assert.Equal(1, TargetQuery.DistanceKey(At(0, 0), At(0x18000, 0)));
        Assert.Equal(4, TargetQuery.DistanceKey(At(0, 0), At(-0x18000, 0)));
    }
}
