#nullable enable
using System;
using System.IO;
using Xunit;
using Alundra.Hero;

namespace Alundra.Tests.Hero;

/// <summary>
/// E20.e2 T1 (docs/plan-e20-heros.md section 1.27c, (t1), D-E2-2): the five halfword tables of <c>CreatePlayerAnimationEffects</c> are compared word by word with the executable (<c>ALUN_CD.EXE</c>, France; file offset
/// <c>0x800 + address - 0x80020000</c>, as <see cref="HeroRunTablesTests"/>); the path is the oracle's unless the variable <c>ALUNDRA_EXE</c> names another one, and the test fails naming it when the file is absent. Against the T1 skeleton
/// (zero-filled tables) every test is red.
/// </summary>
public sealed class HeroStepTablesTests
{
    private const string DefaultExecutable = @"D:\development\repo\Alundra Remake\Alundra (France)\Alundra (France)_extracted\ALUN_CD.EXE";

    private static byte[] Executable()
    {
        var path = Environment.GetEnvironmentVariable("ALUNDRA_EXE") is { Length: > 0 } custom ? custom : DefaultExecutable;
        if (!File.Exists(path))
        {
            throw new FileNotFoundException("the executable of the France version is missing: this test compares the step tables with it (set ALUNDRA_EXE to its path)", path);
        }

        return File.ReadAllBytes(path);
    }

    private static short[] Halfwords(byte[] executable, uint address, int count)
    {
        var offset = 0x800 + (int)(address - 0x80020000);
        var words = new short[count];
        for (var i = 0; i < count; i++)
        {
            words[i] = BitConverter.ToInt16(executable, offset + 2 * i);
        }

        return words;
    }

    [Fact]
    public void T1a_TheWalkSounds_AreTheTableOfTheExecutable_0x800227F4()
    {
        Assert.Equal(Halfwords(Executable(), 0x800227F4, 8), HeroStepTables.WalkSoundBySlope);
        Assert.Equal(new short[] { 0, 20, 18, 16, 0, 0, 0, 0 }, HeroStepTables.WalkSoundBySlope); // nothing on a flat ground, then 20, 18 and 16 on the slopes 1, 2 and 3.
    }

    [Fact]
    public void T1b_TheLandingSounds_AreTheTableOfTheExecutable_0x80022804()
    {
        Assert.Equal(Halfwords(Executable(), 0x80022804, 8), HeroStepTables.LandingSoundBySlope);
        Assert.Equal(new short[] { 11, 21, 19, 17, 21, 0, 11, 0 }, HeroStepTables.LandingSoundBySlope);
    }

    [Fact]
    public void T1c_TheRunSounds_AreTheTableOfTheExecutable_0x80022814()
    {
        Assert.Equal(Halfwords(Executable(), 0x80022814, 8), HeroStepTables.RunSoundBySlope);
        Assert.Equal(new short[] { 12, 21, 19, 16, 21, 0, 12, 0 }, HeroStepTables.RunSoundBySlope);
    }

    [Fact]
    public void T1d_TheGroundDust_IsTheTableOfTheExecutable_0x80022824()
    {
        Assert.Equal(32, HeroStepTables.GroundDust.Length);
        Assert.Equal(Halfwords(Executable(), 0x80022824, 32), HeroStepTables.GroundDust);
        Assert.Equal(7, HeroStepTables.GroundDust[0]); // the first mask of the preparation.
    }

    [Fact]
    public void T1e_TheWaterDust_IsTheTableOfTheExecutable_0x80022864()
    {
        Assert.Equal(32, HeroStepTables.WaterDust.Length);
        Assert.Equal(Halfwords(Executable(), 0x80022864, 32), HeroStepTables.WaterDust);
        Assert.Equal(15, HeroStepTables.WaterDust[0]);
    }
}
