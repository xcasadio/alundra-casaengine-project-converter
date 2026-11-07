using PsxDiscImage.Sectors;
using Xunit;

namespace PsxDiscImage.Tests.Sectors;

public class RawSectorTests
{
    private static byte[] BuildSector(int lba, byte mode, byte[]? subHeader = null, byte[]? subHeaderCopy = null, int? headerLba = null)
    {
        var sector = new byte[SectorSizes.Raw];
        sector[0] = 0x00;
        for (int i = 1; i < 11; i++)
        {
            sector[i] = 0xFF;
        }

        sector[11] = 0x00;
        Msf.FromLba(headerLba ?? lba).ToBcd(sector.AsSpan(SectorSizes.HeaderMsfOffset, 3));
        sector[SectorSizes.HeaderModeOffset] = mode;
        if (subHeader is not null)
        {
            subHeader.CopyTo(sector, SectorSizes.SubHeaderOffset);
            (subHeaderCopy ?? subHeader).CopyTo(sector, SectorSizes.SubHeaderCopyOffset);
        }

        return sector;
    }

    [Fact]
    public void Sync_Pattern_Is_Detected()
    {
        Assert.True(RawSector.HasSync(BuildSector(0, 1)));
    }

    [Theory]
    [InlineData(0, 0x01)]
    [InlineData(1, 0x00)]
    [InlineData(5, 0xFE)]
    [InlineData(10, 0xFE)]
    [InlineData(11, 0x01)]
    public void Corrupted_Sync_Byte_Is_Not_Sync(int index, byte value)
    {
        byte[] sector = BuildSector(0, 1);
        sector[index] = value;
        Assert.False(RawSector.HasSync(sector));
    }

    [Fact]
    public void Audio_Like_Sector_Without_Sync()
    {
        var sector = new byte[SectorSizes.Raw];
        new Random(1).NextBytes(sector);
        sector[0] = 0x12;
        SectorInfo info = RawSector.Classify(sector, 100);
        Assert.Equal(SectorKind.NoSync, info.Kind);
        Assert.False(info.HeaderMsfMismatch);
    }

    [Fact]
    public void Header_Bcd_And_Mode_Are_Read()
    {
        byte[] sector = BuildSector(16, 1);
        SectorInfo info = RawSector.Classify(sector, 16);
        Assert.Equal(SectorKind.Mode1, info.Kind);
        Assert.Equal(1, info.ModeByte);
        // LBA 16 = absolute 166 frames = 00:02:16
        Assert.Equal(new HeaderMsfBytes(0x00, 0x02, 0x16), info.HeaderMsf);
        Assert.True(info.HeaderMsf.TryDecode(out Msf msf));
        Assert.Equal(new Msf(0, 2, 16), msf);
        Assert.False(info.HeaderMsfMismatch);
    }

    [Fact]
    public void Header_Bcd_With_Minutes_Above_Nine()
    {
        int lba = (74 * 60 + 59) * 75 + 74 - 150;
        SectorInfo info = RawSector.Classify(BuildSector(lba, 2, [0, 0, 0x08, 0]), lba);
        Assert.Equal(new HeaderMsfBytes(0x74, 0x59, 0x74), info.HeaderMsf);
        Assert.False(info.HeaderMsfMismatch);
    }

    [Fact]
    public void Mode2_Form1()
    {
        byte[] sub = [1, 2, (byte)(XaSubmode.Data | XaSubmode.EndOfRecord), 0];
        SectorInfo info = RawSector.Classify(BuildSector(20, 2, sub), 20);
        Assert.Equal(SectorKind.Mode2Form1, info.Kind);
        Assert.Equal(new XaSubHeader(1, 2, XaSubmode.Data | XaSubmode.EndOfRecord, 0), info.SubHeader);
        Assert.Equal(info.SubHeader, info.SubHeaderCopy);
    }

    [Fact]
    public void Mode2_Form2()
    {
        byte[] sub = [1, 3, (byte)(XaSubmode.Audio | XaSubmode.Form2 | XaSubmode.RealTime), 0x01];
        SectorInfo info = RawSector.Classify(BuildSector(21, 2, sub), 21);
        Assert.Equal(SectorKind.Mode2Form2, info.Kind);
        Assert.Equal(3, info.SubHeader.Channel);
        Assert.Equal(1, info.SubHeader.CodingInfo);
    }

    [Theory]
    [InlineData(0)]
    [InlineData(1)]
    [InlineData(2)]
    [InlineData(3)]
    public void Differing_Subheader_Copies_Are_Undetermined_Never_Defaulted(int differingByte)
    {
        // First copy says Form 2, second says Form 1 when the sub-mode byte differs; otherwise another byte differs.
        byte[] first = [1, 2, (byte)(XaSubmode.Form2 | XaSubmode.Audio), 0];
        byte[] copy = (byte[])first.Clone();
        copy[differingByte] ^= differingByte == 2 ? (byte)XaSubmode.Form2 : (byte)0x01;
        SectorInfo info = RawSector.Classify(BuildSector(30, 2, first, copy), 30);
        Assert.Equal(SectorKind.Mode2FormUndetermined, info.Kind);
        Assert.NotEqual(info.SubHeader, info.SubHeaderCopy);
    }

    [Fact]
    public void Unknown_Mode_Byte()
    {
        SectorInfo info = RawSector.Classify(BuildSector(0, 0), 0);
        Assert.Equal(SectorKind.UnknownMode, info.Kind);
        info = RawSector.Classify(BuildSector(0, 3), 0);
        Assert.Equal(SectorKind.UnknownMode, info.Kind);
    }

    [Fact]
    public void Wrong_Header_Msf_Is_Flagged_Not_Reclassified()
    {
        byte[] sub = [0, 0, (byte)XaSubmode.Data, 0];
        SectorInfo info = RawSector.Classify(BuildSector(40, 2, sub, headerLba: 41), 40);
        Assert.True(info.HeaderMsfMismatch);
        Assert.Equal(SectorKind.Mode2Form1, info.Kind);

        info = RawSector.Classify(BuildSector(40, 1, headerLba: 39), 40);
        Assert.True(info.HeaderMsfMismatch);
        Assert.Equal(SectorKind.Mode1, info.Kind);
    }

    [Fact]
    public void Lba_Outside_Msf_Range_Is_A_Mismatch()
    {
        SectorInfo info = RawSector.Classify(BuildSector(0, 1), -151);
        Assert.True(info.HeaderMsfMismatch);
    }

    [Fact]
    public void Short_Span_Is_Rejected()
    {
        Assert.Throws<ArgumentException>(() => RawSector.Classify(new byte[2048], 0));
    }

    [Theory]
    [InlineData(XaSubmode.EndOfRecord, 0x01)]
    [InlineData(XaSubmode.Video, 0x02)]
    [InlineData(XaSubmode.Audio, 0x04)]
    [InlineData(XaSubmode.Data, 0x08)]
    [InlineData(XaSubmode.Trigger, 0x10)]
    [InlineData(XaSubmode.Form2, 0x20)]
    [InlineData(XaSubmode.RealTime, 0x40)]
    [InlineData(XaSubmode.EndOfFile, 0x80)]
    public void Each_Submode_Bit_Has_The_Documented_Value_And_Is_Isolated(XaSubmode flag, int value)
    {
        Assert.Equal(value, (int)flag);
        var sub = XaSubHeader.Parse([7, 9, (byte)value, 0x55]);
        Assert.Equal(7, sub.FileNumber);
        Assert.Equal(9, sub.Channel);
        Assert.Equal(0x55, sub.CodingInfo);
        Assert.True(sub.Has(flag));
        foreach (XaSubmode other in Enum.GetValues<XaSubmode>().Where(f => f != XaSubmode.None && f != flag))
        {
            Assert.False(sub.Has(other));
        }

        Assert.Equal(flag == XaSubmode.Form2, sub.IsForm2);
    }

    [Fact]
    public void Constants_Match_The_Format()
    {
        Assert.Equal(2352, SectorSizes.Raw);
        Assert.Equal(2048, SectorSizes.UserData);
        Assert.Equal(2324, SectorSizes.Form2UserData);
        Assert.Equal(2336, SectorSizes.Mode2NoHeader);
    }
}
