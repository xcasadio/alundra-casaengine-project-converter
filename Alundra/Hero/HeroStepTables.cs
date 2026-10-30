#nullable enable

namespace Alundra.Hero;

/// <summary>
/// E20.e2 (docs/plan-e20-heros.md section 1.27c, D-E2-2): the five halfword tables of <c>CreatePlayerAnimationEffects</c> (<c>0x8002FB14</c>) of ALUN_CD.EXE (France): the sounds of the walk, of the landing and of the run by slope, and the two
/// tables of the dust (the ground and the water). The file offset of an address is <c>0x800 + address - 0x80020000</c>; the tests compare each table word by word with the executable.
/// <para>
/// The two dust tables share one layout (32 halfwords): [0..3] the masks of the preparation by rank, [4..7] its scales by rank, [8..15] the range and the base of X by facing (pairs), [18..25] those of Y (the facing 3 reads the words 24 and 25, which are also the Z's), [24] and [25] the range and the base
/// of Z of the preparation, [26] the cadence mask of the run, [27] and [28] the factors of the run and of the slide (shift 8), [29] and [30] the range and the base of the lift of the run, [31] unused.
/// </para>
/// </summary>
internal static class HeroStepTables
{
    /// <summary>The sound of the walk by slope (<c>0x800227F4</c>, 8 halfwords): played every 16 ticks in the states <c>0x01</c> and <c>0x07</c>; 0 plays nothing.</summary>
    internal static readonly short[] WalkSoundBySlope = { 0, 20, 18, 16, 0, 0, 0, 0 };

    /// <summary>The sound of the landing by slope (<c>0x80022804</c>, 8 halfwords).</summary>
    internal static readonly short[] LandingSoundBySlope = { 11, 21, 19, 17, 21, 0, 11, 0 };

    /// <summary>The sound of the run by slope (<c>0x80022814</c>, 8 halfwords): played every 8 ticks in the states <c>0x03</c> and <c>0x29</c>.</summary>
    internal static readonly short[] RunSoundBySlope = { 12, 21, 19, 16, 21, 0, 12, 0 };

    /// <summary>The parameters of the dust of the ground (<c>0x80022824</c>, 32 halfwords): the masks and the scales of the preparation, the force ranges and bases by facing, the cadence mask, the factors of the run and of the slide, the range and the base of the lift of the run.</summary>
    internal static readonly short[] GroundDust = { 7, 7, 3, 3, 256, 384, 512, 640, 384, -192, 384, -192, 384, -96, 384, -288, 256, -192, 256, -64, 256, -128, 256, -128, 32, 32, 3, -128, 32, 32767, 16384, 0 };

    /// <summary>The parameters of the dust on the slopes 1, 2 and 4 (<c>0x80022864</c>, 32 halfwords), the same layout as <see cref="GroundDust"/>.</summary>
    internal static readonly short[] WaterDust = { 15, 15, 7, 7, 256, 320, 384, 448, 192, -96, 192, -96, 192, 0, 192, -192, 128, -128, 128, 0, 128, -64, 128, -64, 0, 0, 7, -64, 0, 0, 0, 0 };
}
