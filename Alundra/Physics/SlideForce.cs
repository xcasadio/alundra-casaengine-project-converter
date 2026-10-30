#nullable enable

namespace Alundra.Physics;

/// <summary>
/// E20.i2b (docs/plan-e20-heros.md section 1.14.3, D-I2B-1, D-I2B-2): the function of the forces of the binary (<c>0x800366FC</c>, called by the forces pass <c>0x80036B9C</c>) WITHOUT its clamp to the map, which stays <see cref="ScriptedMotion.ClampStepToMapEdge"/> (E20.i2d):
/// <c>adjusted = ((force + table[index]) &gt;&gt; shift) + push</c>, per axis, with <c>index = (+0x188) &amp; 0xF</c> (the tile attributes: the current of the cell, 0 until E20.i2c), <c>shift</c> = the SIGNED byte <c>SlideEffectId</c> of the header of the map
/// (<c>[[0x800E4334] + 8]</c>, 1 on the maps 159 and 160 and 0 elsewhere) taken with <c>&amp; 31</c> (<c>srav</c>), and <c>push</c> = the word written in <c>+0xCC</c>/<c>+0xD0</c> (the orbs and the tornado of the tomes), which is NOT shifted, is read once and is left at 0.
/// The additions wrap at 32 bits as the binary's (<c>addu</c>). The 16 words of each table are read in <c>ALUN_CD.EXE</c> (France) by T0 (docs/plan-e20-annexe/e20-i2b/t0/out/b_tables_vectors.txt) and checked word by word by the tests.
/// </summary>
public static class SlideForce
{
    /// <summary>The 16 words of the table of the X axis (<c>0x80028B94</c>), 16.16 raw units: the indices 4 to 6 push west (-61 440), 8 to 10 east (+61 440), 7 and 11 by 983 040.</summary>
    internal static readonly int[] TableX =
    {
        0, 0, 0, 0, -61440, -61440, -61440, -983040, 61440, 61440, 61440, 983040, 0, 0, 0, 0,
    };

    /// <summary>The 16 words of the table of the Y axis (<c>0x80028BD4</c>), 16.16 raw units: the indices 1, 5, 9 and 13 push north (-40 960), 2, 6, 10 and 14 south (+40 960).</summary>
    internal static readonly int[] TableY =
    {
        0, -40960, 40960, 0, 0, -40960, 40960, 0, 0, -40960, 40960, 0, 0, -40960, 40960, 0,
    };

    /// <summary>
    /// The adjusted force of a tick. <paramref name="forceX"/>/<paramref name="forceY"/> are <c>+0xC4</c>/<c>+0xC8</c> (the force after the increment), <paramref name="pushX"/>/<paramref name="pushY"/> are <c>+0xCC</c>/<c>+0xD0</c>,
    /// <paramref name="tableIndex"/> is <c>+0x188</c> (only its low 4 bits count), <paramref name="slideEffectId"/> the signed byte of the header of the map. The result carries the push left behind (0 and 0: it is consumed).
    /// </summary>
    public static SlideForceResult Compute(int forceX, int forceY, int pushX, int pushY, int tableIndex, sbyte slideEffectId)
    {
        var index = tableIndex & 0xF;
        var shift = slideEffectId & 31;
        unchecked
        {
            var adjustedX = ((forceX + TableX[index]) >> shift) + pushX;
            var adjustedY = ((forceY + TableY[index]) >> shift) + pushY;
            return new SlideForceResult(adjustedX, adjustedY, 0, 0);
        }
    }
}
