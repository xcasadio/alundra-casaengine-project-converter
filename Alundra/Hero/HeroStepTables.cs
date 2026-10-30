#nullable enable

namespace Alundra.Hero;

/// <summary>
/// E20.e2 (docs/plan-e20-heros.md section 1.27c, D-E2-2): the five halfword tables of <c>CreatePlayerAnimationEffects</c> (<c>0x8002FB14</c>) of ALUN_CD.EXE (France): the sounds of the walk, of the landing and of the run by slope, and the two
/// tables of the dust (the ground and the water). The file offset of an address is <c>0x800 + address - 0x80020000</c>; the tests compare each table word by word with the executable.
/// <para>
/// T1 SKELETON: the tables are zero-filled (the right lengths); T2a fills them with the words of the executable, which turns the tests of T1 green.
/// </para>
/// </summary>
internal static class HeroStepTables
{
    /// <summary>The sound of the walk by slope (<c>0x800227F4</c>, 8 halfwords): played every 16 ticks in the states <c>0x01</c> and <c>0x07</c>; 0 plays nothing.</summary>
    internal static readonly short[] WalkSoundBySlope = new short[8];

    /// <summary>The sound of the landing by slope (<c>0x80022804</c>, 8 halfwords).</summary>
    internal static readonly short[] LandingSoundBySlope = new short[8];

    /// <summary>The sound of the run by slope (<c>0x80022814</c>, 8 halfwords): played every 8 ticks in the states <c>0x03</c> and <c>0x29</c>.</summary>
    internal static readonly short[] RunSoundBySlope = new short[8];

    /// <summary>The parameters of the dust of the ground (<c>0x80022824</c>, 32 halfwords): the four masks of the preparation, the four scales, the eight force pairs of the four facings, the cadence mask, the factors of the run and of the slide, the range and the base of the lift.</summary>
    internal static readonly short[] GroundDust = new short[32];

    /// <summary>The parameters of the dust on the slopes 1, 2 and 4 (<c>0x80022864</c>, 32 halfwords), the same layout as <see cref="GroundDust"/>.</summary>
    internal static readonly short[] WaterDust = new short[32];
}
