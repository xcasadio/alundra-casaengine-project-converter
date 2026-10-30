#nullable enable
using System;

namespace Alundra.Physics;

/// <summary>
/// E20.i2b T1 (docs/plan-e20-heros.md section 1.14.3, D-I2B-1): SKELETON, replaced by the function in the code commit.
/// </summary>
public static class SlideForce
{
    /// <summary>The 16 words of the table of the X axis (<c>0x80028B94</c>).</summary>
    internal static readonly int[] TableX = new int[16];

    /// <summary>The 16 words of the table of the Y axis (<c>0x80028BD4</c>).</summary>
    internal static readonly int[] TableY = new int[16];

    public static SlideForceResult Compute(int forceX, int forceY, int pushX, int pushY, int tableIndex, sbyte slideEffectId)
        => throw new NotImplementedException("E20.i2b: the function of the forces is not written yet.");
}
