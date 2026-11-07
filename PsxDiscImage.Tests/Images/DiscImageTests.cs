using System.Text;
using PsxDiscImage.Cue;
using PsxDiscImage.Images;
using PsxDiscImage.Sectors;
using PsxDiscImage.Tests.Fixtures;
using Xunit;

namespace PsxDiscImage.Tests.Images;

public class DiscImageTests
{
    private const int Raw = SectorSizes.Raw;

    // 20 raw Mode 2 sectors: Form 1 everywhere except Form 2 at lba 3.
    private static byte[] Mode2Disc(int sectors = 20)
    {
        var list = new List<byte[]>();
        for (int lba = 0; lba < sectors; lba++)
        {
            list.Add(lba == 3 ? SectorBuilder.Mode2Form2Raw(lba, lba) : SectorBuilder.Mode2Form1Raw(lba, lba));
        }

        return SectorBuilder.Concat(list);
    }

    private static byte[] Mode1Disc(int sectors = 20)
    {
        var list = new List<byte[]>();
        for (int lba = 0; lba < sectors; lba++)
        {
            list.Add(SectorBuilder.Mode1Raw(lba, lba));
        }

        return SectorBuilder.Concat(list);
    }

    private static byte[] AudioDisc(int sectors, int seed = 100)
    {
        var list = new List<byte[]>();
        for (int i = 0; i < sectors; i++)
        {
            list.Add(SectorBuilder.AudioRaw(seed + i));
        }

        return SectorBuilder.Concat(list);
    }

    // ---- lone .bin ----

    [Fact]
    public void Lone_Bin_Mode2_Is_Detected_By_Content_And_Read_At_Offset_24()
    {
        using var temp = new TempFolder();
        byte[] image = Mode2Disc();
        string path = temp.Write("disc.bin", image);

        using DiscImage disc = DiscImage.Open(path);

        Assert.Equal(DiscImageFormat.RawBin, disc.Format);
        Assert.Equal(20, disc.TotalSectors);
        DiscTrack track = Assert.Single(disc.Tracks);
        Assert.Equal(1, track.Number);
        Assert.Equal(CueTrackMode.Mode2Raw2352, track.Mode);
        Assert.False(track.IsAudio);
        Assert.Equal(Raw, track.SectorSize);
        Assert.Equal(0, track.StartLba);
        Assert.Equal(20, track.Length);
        Assert.Equal(new[] { 0, 0 }, track.Indices);

        var buffer = new byte[Raw];
        UserDataRead form1 = disc.ReadUserData(5, buffer);
        Assert.Equal(DataSectorStatus.Ok, form1.Status);
        Assert.Equal(SectorKind.Mode2Form1, form1.Kind);
        Assert.False(form1.Info!.Value.HeaderMsfMismatch);
        Assert.Equal(2048, form1.Length);
        Assert.Equal(SectorBuilder.UserData(5, 2048), buffer[..2048]);

        UserDataRead form2 = disc.ReadUserData(3, buffer);
        Assert.Equal(DataSectorStatus.Ok, form2.Status);
        Assert.Equal(SectorKind.Mode2Form2, form2.Kind);
        Assert.Equal(2324, form2.Length);
        Assert.Equal(SectorBuilder.UserData(3, 2324), buffer[..2324]);
    }

    [Fact]
    public void Raw_Sector_Is_Returned_Whole()
    {
        using var temp = new TempFolder();
        byte[] image = Mode2Disc();
        using DiscImage disc = DiscImage.Open(temp.Write("disc.bin", image));

        var buffer = new byte[Raw];
        Assert.True(disc.ReadRawSector(7, buffer));
        Assert.Equal(image[(7 * Raw)..(8 * Raw)], buffer);
    }

    [Fact]
    public void Lone_Mode1_Raw_Bin_Is_Recognised_By_The_Header_Mode_Byte()
    {
        using var temp = new TempFolder();
        using DiscImage disc = DiscImage.Open(temp.Write("disc.img", Mode1Disc()));

        Assert.Equal(DiscImageFormat.RawBin, disc.Format);
        DiscTrack track = Assert.Single(disc.Tracks);
        Assert.Equal(CueTrackMode.Mode1Raw2352, track.Mode);

        var buffer = new byte[Raw];
        UserDataRead read = disc.ReadUserData(9, buffer);
        Assert.Equal(SectorKind.Mode1, read.Kind);
        Assert.Equal(2048, read.Length);
        Assert.Equal(SectorBuilder.UserData(9, 2048), buffer[..2048]);
    }

    [Fact]
    public void Mode1_2352_Track_In_A_Cue_Has_Its_User_Data_At_Offset_16()
    {
        using var temp = new TempFolder();
        temp.Write("m1.bin", Mode1Disc());
        string cue = temp.WriteText("m1.cue", "FILE \"m1.bin\" BINARY\r\n  TRACK 01 MODE1/2352\r\n    INDEX 01 00:00:00\r\n");
        using DiscImage disc = DiscImage.Open(cue);

        Assert.Equal(DiscImageFormat.Cue, disc.Format);
        Assert.Equal(CueTrackMode.Mode1Raw2352, Assert.Single(disc.Tracks).Mode);

        var buffer = new byte[Raw];
        UserDataRead read = disc.ReadUserData(4, buffer);
        Assert.Equal(DataSectorStatus.Ok, read.Status);
        Assert.Equal(2048, read.Length);
        Assert.Equal(SectorBuilder.UserData(4, 2048), buffer[..2048]);
    }

    [Fact]
    public void Mode1_2048_Track_In_A_Cue_Is_Stored_In_2048_Byte_Sectors()
    {
        using var temp = new TempFolder();
        byte[] image = SectorBuilder.CookedImage(20);
        temp.Write("data.iso", image);
        string cue = temp.WriteText("data.cue", "FILE \"data.iso\" BINARY\n  TRACK 01 MODE1/2048\n    INDEX 01 00:00:00\n");
        using DiscImage disc = DiscImage.Open(cue);

        DiscTrack track = Assert.Single(disc.Tracks);
        Assert.Equal(CueTrackMode.Mode1Cooked2048, track.Mode);
        Assert.Equal(2048, track.SectorSize);
        Assert.Equal(20, disc.TotalSectors);

        var buffer = new byte[Raw];
        UserDataRead read = disc.ReadUserData(13, buffer);
        Assert.Equal(DataSectorStatus.Ok, read.Status);
        Assert.Null(read.Info);
        Assert.Equal(2048, read.Length);
        Assert.Equal(SectorBuilder.CookedUserData(13), buffer[..2048]);

        Assert.Throws<NotSupportedException>(() => disc.ReadRawSector(13, new byte[Raw]));
    }

    // ---- .iso ----

    [Fact]
    public void Iso_Is_Cooked_And_Read_Whole()
    {
        using var temp = new TempFolder();
        using DiscImage disc = DiscImage.Open(temp.Write("disc.iso", SectorBuilder.CookedImage(40)));

        Assert.Equal(DiscImageFormat.CookedIso, disc.Format);
        Assert.Equal(40, disc.TotalSectors);
        DiscTrack track = Assert.Single(disc.Tracks);
        Assert.Equal(CueTrackMode.Mode1Cooked2048, track.Mode);
        Assert.Equal(2048, track.SectorSize);

        var buffer = new byte[Raw];
        UserDataRead read = disc.ReadUserData(30, buffer);
        Assert.Equal(2048, read.Length);
        Assert.Equal(SectorBuilder.CookedUserData(30), buffer[..2048]);

        UserDataRead pvd = disc.ReadUserData(16, buffer);
        Assert.Equal("CD001", Encoding.ASCII.GetString(buffer, 1, 5));
        Assert.Equal(2048, pvd.Length);

        Assert.Throws<NotSupportedException>(() => disc.ReadRawSector(0, new byte[Raw]));
    }

    [Theory]
    [InlineData(1)]
    [InlineData(2)]
    public void A_Cooked_Image_Of_301056_Times_K_Bytes_Is_Cooked_Not_Raw(int k)
    {
        // 301 056 = 2048 * 147 = 2352 * 128: ambiguous for a reader that picks the sector size by size.
        using var temp = new TempFolder();
        byte[] image = SectorBuilder.CookedImage(147 * k);
        Assert.Equal(301056 * k, image.Length);
        using DiscImage disc = DiscImage.Open(temp.Write("ambiguous.iso", image));

        Assert.Equal(DiscImageFormat.CookedIso, disc.Format);
        Assert.Equal(147 * k, disc.TotalSectors);
        var buffer = new byte[Raw];
        disc.ReadUserData(146 * k, buffer);
        Assert.Equal(SectorBuilder.CookedUserData(146 * k), buffer[..2048]);
    }

    // ---- .cue ----

    [Fact]
    public void Multi_File_Multi_Track_Cue_With_An_Audio_Track()
    {
        using var temp = new TempFolder();
        byte[] data = Mode2Disc(20);
        byte[] audio = AudioDisc(30);
        temp.Write("data.bin", data);
        temp.Write("audio.bin", audio);
        string cue = temp.WriteText("game.cue",
            "FILE \"data.bin\" BINARY\n  TRACK 01 MODE2/2352\n    INDEX 01 00:00:00\n" +
            "FILE \"audio.bin\" BINARY\n  TRACK 02 AUDIO\n    INDEX 00 00:00:00\n    INDEX 01 00:00:10\n");
        using DiscImage disc = DiscImage.Open(cue);

        Assert.Equal(50, disc.TotalSectors);
        Assert.Equal(2, disc.Tracks.Count);

        DiscTrack t1 = disc.Tracks[0];
        Assert.Equal(CueTrackMode.Mode2Raw2352, t1.Mode);
        Assert.Equal(0, t1.StartLba);
        Assert.Equal(20, t1.Length);

        DiscTrack t2 = disc.Tracks[1];
        Assert.True(t2.IsAudio);
        Assert.Equal(20, t2.PregapStartLba);
        Assert.Equal(30, t2.StartLba);
        Assert.Equal(new[] { 20, 30 }, t2.Indices);
        Assert.Equal(30, t2.Length);
        Assert.True(t2.PregapStored);
        Assert.Equal(Raw, t2.SectorSize);
        Assert.Same(t2, disc.TrackAt(49));
        Assert.Same(t1, disc.TrackAt(19));

        var buffer = new byte[Raw];
        Assert.True(disc.ReadRawSector(5, buffer));
        Assert.Equal(data[(5 * Raw)..(6 * Raw)], buffer);

        // Absolute sector 25 is sector 5 of the audio file; its pregap is stored.
        Assert.True(disc.ReadRawSector(25, buffer));
        Assert.Equal(audio[(5 * Raw)..(6 * Raw)], buffer);

        UserDataRead read = disc.ReadUserData(25, buffer);
        Assert.Equal(DataSectorStatus.AudioTrack, read.Status);
        Assert.Equal(0, read.Length);

        // User data of the data track still reads through the multi-file layout.
        read = disc.ReadUserData(11, buffer);
        Assert.Equal(DataSectorStatus.Ok, read.Status);
        Assert.Equal(SectorBuilder.UserData(11, 2048), buffer[..2048]);
    }

    [Fact]
    public void A_Pregap_Command_Pregap_Is_Reported_As_Not_Stored_And_Writes_Nothing()
    {
        using var temp = new TempFolder();
        byte[] audio = AudioDisc(10);
        temp.Write("data.bin", Mode2Disc(20));
        temp.Write("audio.bin", audio);
        string cue = temp.WriteText("game.cue",
            "FILE \"data.bin\" BINARY\n  TRACK 01 MODE2/2352\n    INDEX 01 00:00:00\n" +
            "FILE \"audio.bin\" BINARY\n  TRACK 02 AUDIO\n    PREGAP 00:00:05\n    INDEX 01 00:00:00\n");
        using DiscImage disc = DiscImage.Open(cue);

        Assert.Equal(35, disc.TotalSectors);
        DiscTrack t2 = disc.Tracks[1];
        Assert.False(t2.PregapStored);
        Assert.Equal(20, t2.PregapStartLba);
        Assert.Equal(25, t2.StartLba);

        var buffer = new byte[Raw];
        Array.Fill(buffer, (byte)0xAA);
        for (int lba = 20; lba < 25; lba++)
        {
            Assert.False(disc.IsStored(lba));
            Assert.False(disc.ReadRawSector(lba, buffer));
            UserDataRead read = disc.ReadUserData(lba, buffer);
            Assert.Equal(DataSectorStatus.NotStored, read.Status);
            Assert.Equal(0, read.Length);
            Assert.All(buffer, b => Assert.Equal(0xAA, b));
        }

        Assert.True(disc.IsStored(25));
        Assert.True(disc.ReadRawSector(25, buffer));
        Assert.Equal(audio[..Raw], buffer);
        Assert.True(disc.IsStored(19));
    }

    [Fact]
    public void A_Cue_With_A_Utf8_Bom_Opens()
    {
        using var temp = new TempFolder();
        temp.Write("disc.bin", Mode2Disc());
        byte[] text = Encoding.UTF8.GetBytes("FILE \"disc.bin\" BINARY\r\n  TRACK 01 MODE2/2352\r\n    INDEX 01 00:00:00\r\n");
        string path = temp.Write("disc.cue", [0xEF, 0xBB, 0xBF, .. text]);

        using DiscImage disc = DiscImage.Open(path);

        Assert.Equal(DiscImageFormat.Cue, disc.Format);
        Assert.Equal(20, disc.TotalSectors);
    }

    [Fact]
    public void Files_Of_A_Cue_Are_Resolved_Relative_To_The_Cue_Folder_Not_The_Current_Directory()
    {
        using var temp = new TempFolder();
        temp.Write("sub/disc.bin", Mode2Disc());
        string cue = temp.WriteText("sub/disc.cue", "FILE \"disc.bin\" BINARY\n  TRACK 01 MODE2/2352\n    INDEX 01 00:00:00\n");

        Assert.NotEqual(Path.GetDirectoryName(cue), Directory.GetCurrentDirectory());
        using DiscImage disc = DiscImage.Open(cue);
        Assert.Equal(20, disc.TotalSectors);
    }

    [Fact]
    public void A_Non_Binary_File_Type_Makes_Open_Fail_With_A_Clear_Message()
    {
        using var temp = new TempFolder();
        string cue = temp.WriteText("audio.cue", "FILE \"track.wav\" WAVE\n  TRACK 01 AUDIO\n    INDEX 01 00:00:00\n");

        var ex = Assert.Throws<DiscImageFormatException>(() => DiscImage.Open(cue));
        Assert.Contains("track.wav", ex.Message);
        Assert.Contains("WAVE", ex.Message);
    }

    [Fact]
    public void A_Missing_File_Is_A_Clear_Error()
    {
        using var temp = new TempFolder();
        string cue = temp.WriteText("game.cue", "FILE \"gone.bin\" BINARY\n  TRACK 01 MODE2/2352\n    INDEX 01 00:00:00\n");

        var ex = Assert.Throws<FileNotFoundException>(() => DiscImage.Open(cue));
        Assert.Contains("gone.bin", ex.Message);
        Assert.Throws<FileNotFoundException>(() => DiscImage.Open(temp.File("nothing.bin")));
    }

    [Fact]
    public void A_Malformed_Cue_Fails_With_The_Parser_Error()
    {
        using var temp = new TempFolder();
        string cue = temp.WriteText("bad.cue", "TRACK 01 MODE2/2352\n");

        Assert.ThrowsAny<FormatException>(() => DiscImage.Open(cue));
    }

    // ---- lba range, sector reporting ----

    [Theory]
    [InlineData(-1)]
    [InlineData(20)]
    [InlineData(int.MaxValue)]
    public void An_Lba_Outside_The_Disc_Is_An_Error(int lba)
    {
        using var temp = new TempFolder();
        using DiscImage disc = DiscImage.Open(temp.Write("disc.bin", Mode2Disc()));

        var buffer = new byte[Raw];
        Assert.Throws<ArgumentOutOfRangeException>(() => disc.ReadRawSector(lba, buffer));
        Assert.Throws<ArgumentOutOfRangeException>(() => disc.ReadUserData(lba, buffer));
        Assert.Throws<ArgumentOutOfRangeException>(() => disc.IsStored(lba));
        Assert.Throws<ArgumentOutOfRangeException>(() => disc.TrackAt(lba));
    }

    [Fact]
    public void Undetermined_Form_And_No_Sync_Sectors_In_A_Data_Track_Are_Reported_Not_Guessed()
    {
        using var temp = new TempFolder();
        var sectors = new List<byte[]>();
        for (int lba = 0; lba < 20; lba++)
        {
            sectors.Add(lba switch
            {
                7 => SectorBuilder.Mode2UndeterminedRaw(lba, lba),
                9 => SectorBuilder.AudioRaw(lba),
                _ => SectorBuilder.Mode2Form1Raw(lba, lba),
            });
        }

        using DiscImage disc = DiscImage.Open(temp.Write("disc.bin", SectorBuilder.Concat(sectors)));
        var buffer = new byte[Raw];
        Array.Fill(buffer, (byte)0xAA);

        UserDataRead undetermined = disc.ReadUserData(7, buffer);
        Assert.Equal(DataSectorStatus.FormUndetermined, undetermined.Status);
        Assert.Equal(SectorKind.Mode2FormUndetermined, undetermined.Kind);
        Assert.Equal(0, undetermined.Length);

        UserDataRead noSync = disc.ReadUserData(9, buffer);
        Assert.Equal(DataSectorStatus.NoSync, noSync.Status);
        Assert.Equal(SectorKind.NoSync, noSync.Kind);
        Assert.Equal(0, noSync.Length);

        Assert.All(buffer, b => Assert.Equal(0xAA, b));
    }

    [Fact]
    public void A_Header_Msf_Mismatch_Is_Flagged_But_The_Sector_Is_Still_Read()
    {
        using var temp = new TempFolder();
        var sectors = new List<byte[]>();
        for (int lba = 0; lba < 20; lba++)
        {
            sectors.Add(SectorBuilder.Mode2Form1Raw(lba, lba, headerLba: lba == 12 ? 99 : lba));
        }

        using DiscImage disc = DiscImage.Open(temp.Write("disc.bin", SectorBuilder.Concat(sectors)));
        var buffer = new byte[Raw];
        UserDataRead read = disc.ReadUserData(12, buffer);

        Assert.Equal(DataSectorStatus.Ok, read.Status);
        Assert.True(read.Info!.Value.HeaderMsfMismatch);
        Assert.Equal(SectorBuilder.UserData(12, 2048), buffer[..2048]);
    }

    // ---- detection failures and misuse ----

    [Fact]
    public void An_Image_Matching_Neither_Format_Fails_Clearly()
    {
        using var temp = new TempFolder();
        // 301 056 zero bytes: a multiple of both sector sizes, no sync pattern and no CD001 signature.
        string path = temp.Write("zeros.bin", new byte[301056]);

        var ex = Assert.Throws<DiscImageFormatException>(() => DiscImage.Open(path));
        Assert.Contains("zeros.bin", ex.Message);
    }

    [Fact]
    public void A_Too_Small_Image_Fails_Clearly()
    {
        using var temp = new TempFolder();
        Assert.Throws<DiscImageFormatException>(() => DiscImage.Open(temp.Write("tiny.bin", new byte[100])));
    }

    [Fact]
    public void A_Raw_Image_Whose_Size_Is_Not_A_Whole_Number_Of_Sectors_Fails()
    {
        using var temp = new TempFolder();
        byte[] image = [.. Mode2Disc(), 0x01];
        Assert.Throws<DiscImageFormatException>(() => DiscImage.Open(temp.Write("odd.bin", image)));
    }

    [Fact]
    public void Raw_Sectors_0_And_16_With_Different_Modes_Fail()
    {
        using var temp = new TempFolder();
        var sectors = new List<byte[]>();
        for (int lba = 0; lba < 20; lba++)
        {
            sectors.Add(lba == 16 ? SectorBuilder.Mode1Raw(lba, lba) : SectorBuilder.Mode2Form1Raw(lba, lba));
        }

        Assert.Throws<DiscImageFormatException>(() => DiscImage.Open(temp.Write("mixed.bin", SectorBuilder.Concat(sectors))));
    }

    [Fact]
    public void A_Cue_Data_File_Shorter_Than_Its_Layout_Fails_On_The_Truncated_Sector()
    {
        using var temp = new TempFolder();
        byte[] image = Mode2Disc();
        temp.Write("disc.bin", image[..(19 * Raw + 100)]);
        string cue = temp.WriteText("disc.cue", "FILE \"disc.bin\" BINARY\n  TRACK 01 MODE2/2352\n    INDEX 01 00:00:00\n");
        using DiscImage disc = DiscImage.Open(cue);

        Assert.Equal(20, disc.TotalSectors);
        var buffer = new byte[Raw];
        Assert.True(disc.ReadRawSector(18, buffer));
        Assert.Throws<DiscImageFormatException>(() => disc.ReadRawSector(19, buffer));
    }

    [Fact]
    public void A_Destination_That_Is_Too_Small_Is_Rejected()
    {
        using var temp = new TempFolder();
        using DiscImage disc = DiscImage.Open(temp.Write("disc.bin", Mode2Disc()));

        Assert.Throws<ArgumentException>(() => disc.ReadRawSector(0, new byte[Raw - 1]));
        Assert.Throws<ArgumentException>(() => disc.ReadUserData(0, new byte[2323]));
    }

    [Fact]
    public void Using_A_Disposed_Image_Throws_And_Dispose_Is_Idempotent()
    {
        using var temp = new TempFolder();
        DiscImage disc = DiscImage.Open(temp.Write("disc.bin", Mode2Disc()));
        disc.Dispose();
        disc.Dispose();

        Assert.Throws<ObjectDisposedException>(() => disc.ReadRawSector(0, new byte[Raw]));
    }
}
