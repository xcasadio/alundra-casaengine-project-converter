#nullable enable

namespace Alundra.Ai.Items;

/// <summary>
/// E20.h4e2 (docs/plan-e20-heros.md section 1.31.8, D-H4E2-2): the 256-entry sine and cosine tables of the tomes, the ones C65 (<c>0x8007AF20</c>) of the wind tome 2 reads (<c>0x800204F0</c> and <c>0x800206F0</c> of <c>ALUN_CD.EXE</c> (France), 256 signed halfwords each). The sine is
/// <c>trunc(256 sin(2 pi i / 256))</c> (towards zero), written as literals read from the executable by <c>docs/plan-e20-annexe/e20-h4e2/t1/dump_tables.py</c> and never computed with <c>Math.Sin</c> (the result must not depend on the platform); the cosine is the sine a quarter turn on,
/// <c>Cos[i] = Sin[(i + 64) &amp; 255]</c>, which the executable's cosine table equals word for word (test <c>SpellSineTableTests</c>). The tables belong to the tomes (as <see cref="TomeWords"/>): the water tome 1 takes them again (D-E20-89).
/// </summary>
internal static class SpellSineTable
{
    /// <summary>The sine table <c>0x800204F0</c>: 256 halfwords, the amplitude 256.</summary>
    internal static readonly short[] Sin =
    {
        0, 6, 12, 18, 25, 31, 37, 43, 49, 56, 62, 68, 74, 80, 86, 92,
        97, 103, 109, 115, 120, 126, 131, 136, 142, 147, 152, 157, 162, 167, 171, 176,
        181, 185, 189, 193, 197, 201, 205, 209, 212, 216, 219, 222, 225, 228, 231, 234,
        236, 238, 241, 243, 244, 246, 248, 249, 251, 252, 253, 254, 254, 255, 255, 255,
        256, 255, 255, 255, 254, 254, 253, 252, 251, 249, 248, 246, 244, 243, 241, 238,
        236, 234, 231, 228, 225, 222, 219, 216, 212, 209, 205, 201, 197, 193, 189, 185,
        181, 176, 171, 167, 162, 157, 152, 147, 142, 136, 131, 126, 120, 115, 109, 103,
        97, 92, 86, 80, 74, 68, 62, 56, 49, 43, 37, 31, 25, 18, 12, 6,
        0, -6, -12, -18, -25, -31, -37, -43, -49, -56, -62, -68, -74, -80, -86, -92,
        -97, -103, -109, -115, -120, -126, -131, -136, -142, -147, -152, -157, -162, -167, -171, -176,
        -181, -185, -189, -193, -197, -201, -205, -209, -212, -216, -219, -222, -225, -228, -231, -234,
        -236, -238, -241, -243, -244, -246, -248, -249, -251, -252, -253, -254, -254, -255, -255, -255,
        -256, -255, -255, -255, -254, -254, -253, -252, -251, -249, -248, -246, -244, -243, -241, -238,
        -236, -234, -231, -228, -225, -222, -219, -216, -212, -209, -205, -201, -197, -193, -189, -185,
        -181, -176, -171, -167, -162, -157, -152, -147, -142, -136, -131, -126, -120, -115, -109, -103,
        -97, -92, -86, -80, -74, -68, -62, -56, -49, -43, -37, -31, -25, -18, -12, -6,
    };

    /// <summary>The cosine table <c>0x800206F0</c>: the sine a quarter turn (64 entries) on.</summary>
    internal static readonly short[] Cos = BuildCosine();

    private static short[] BuildCosine()
    {
        var cos = new short[256];
        for (var i = 0; i < 256; i++)
        {
            cos[i] = Sin[(i + 64) & 255];
        }

        return cos;
    }
}
