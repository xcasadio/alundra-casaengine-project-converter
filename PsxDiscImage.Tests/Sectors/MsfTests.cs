using PsxDiscImage.Sectors;
using Xunit;

namespace PsxDiscImage.Tests.Sectors;

public class MsfTests
{
    [Fact]
    public void Lba0_Is_Absolute_00_02_00()
    {
        Assert.Equal(new Msf(0, 2, 0), Msf.FromLba(0));
    }

    [Fact]
    public void Absolute_00_02_00_Is_Lba0_And_150_Frames()
    {
        var msf = new Msf(0, 2, 0);
        Assert.Equal(150, msf.ToFrames());
        Assert.Equal(0, msf.ToLba());
    }

    [Fact]
    public void Maximum_Address_74_59_74()
    {
        var msf = new Msf(74, 59, 74);
        Assert.Equal((74 * 60 + 59) * 75 + 74, msf.ToFrames());
        Assert.Equal(337_499, msf.ToFrames());
        Assert.Equal(337_499 - 150, msf.ToLba());
        Assert.Equal(msf, Msf.FromLba(msf.ToLba()));
    }

    [Theory]
    [InlineData(0)]
    [InlineData(1)]
    [InlineData(74)]
    [InlineData(75)]
    [InlineData(257_740)]
    public void Lba_Round_Trips(int lba)
    {
        Assert.Equal(lba, Msf.FromLba(lba).ToLba());
    }

    [Fact]
    public void Lba_Out_Of_Range_Is_Rejected()
    {
        Assert.False(Msf.TryFromLba(-151, out _));
        Assert.False(Msf.TryFromLba(Msf.MaxFrames - 149, out _));
        Assert.True(Msf.TryFromLba(-150, out Msf start));
        Assert.Equal(new Msf(0, 0, 0), start);
    }

    [Fact]
    public void Bcd_Encodes_And_Decodes()
    {
        Span<byte> bcd = stackalloc byte[3];
        new Msf(74, 59, 74).ToBcd(bcd);
        Assert.Equal(new byte[] { 0x74, 0x59, 0x74 }, bcd.ToArray());
        Assert.True(Msf.TryFromBcd(bcd, out Msf back));
        Assert.Equal(new Msf(74, 59, 74), back);
    }

    [Theory]
    [InlineData(0x0A, 0x00, 0x00)]
    [InlineData(0x00, 0x60, 0x00)]
    [InlineData(0x00, 0x00, 0x75)]
    [InlineData(0x00, 0x00, 0x1F)]
    public void Invalid_Bcd_Is_Rejected(byte m, byte s, byte f)
    {
        Assert.False(Msf.TryFromBcd([m, s, f], out _));
    }
}
