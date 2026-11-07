using PsxDiscImage.Cue;
using Xunit;

namespace PsxDiscImage.Tests.Cue;

public class DiscLayoutTests
{
    private const int Raw = 2352;

    private static Func<string, long?> Sizes(params (string Name, long Bytes)[] files)
    {
        var map = files.ToDictionary(f => f.Name, f => f.Bytes);
        return name => map.TryGetValue(name, out long size) ? size : null;
    }

    private static DiscLayout Layout(string text, params (string Name, long Bytes)[] files) =>
        DiscLayout.Compute(CueSheetParser.Parse(text), Sizes(files));

    // ---- MODE1/2048 (plan P3: accepted here, rejected by cueparser) ----

    [Fact]
    public void Mode1_2048_Track_Is_Stored_In_2048_Byte_Sectors()
    {
        // 3 072 000 bytes = 1500 sectors of 2048 (cueparser would count 1306.1 sectors of 2352).
        DiscLayout layout = Layout(
            "FILE \"a.iso\" BINARY\n  TRACK 01 MODE1/2048\n    INDEX 01 00:00:00\n",
            ("a.iso", 1500 * 2048));

        TrackLayout track = Assert.Single(layout.Tracks);
        Assert.Equal(2048, track.SectorSize);
        Assert.False(track.IsAudio);
        Assert.Equal(CueTrackMode.Mode1Cooked2048, track.Mode);
        Assert.Equal(0, track.FileOffset);
        Assert.Equal(new uint[] { 0, 0 }, track.Indices);
        Assert.Equal(1500u, track.Length);
        Assert.Equal(1500u, layout.TotalSectors);
        Assert.Equal(0L, track.ByteOffset);
        Assert.False(track.PregapStored);
        Assert.Equal(0u, track.Pregap);
    }

    [Fact]
    public void Mode1_2048_Rounds_A_Partial_Last_Sector_Up_And_Cuts_In_2048_Byte_Units()
    {
        // 1500 sectors + 1 byte = 1501 sectors; INDEX 01 at 00:02:00 (150 sectors) cuts 150 * 2048 bytes.
        DiscLayout layout = Layout(
            "FILE \"a.iso\" BINARY\n  TRACK 01 MODE1/2048\n    INDEX 01 00:02:00\n",
            ("a.iso", 1500 * 2048 + 1));

        TrackLayout track = Assert.Single(layout.Tracks);
        Assert.Equal(-150, track.FileOffset);
        Assert.Equal(new uint[] { 0, 0 }, track.Indices);
        Assert.Equal(150L * 2048, track.ByteOffset);
        Assert.Equal(1351u, track.Length);
        Assert.Equal(1351u, layout.TotalSectors);
    }

    [Fact]
    public void A_File_Mixing_Stored_Sector_Sizes_Is_Rejected()
    {
        string text = "FILE \"a.bin\" BINARY\n  TRACK 01 MODE1/2048\n    INDEX 01 00:00:00\n  TRACK 02 AUDIO\n    INDEX 01 00:10:00\n";

        var ex = Assert.Throws<DiscLayoutException>(() => Layout(text, ("a.bin", 4000 * 2048)));
        Assert.Contains("different stored sector sizes", ex.Message);
    }

    // ---- one .bin with three tracks ----

    [Fact]
    public void One_Bin_With_Three_Tracks_Gives_Absolute_Indices_And_A_Pregap_That_Is_Not_Stored()
    {
        // 4000 sectors in one file. Track 3 uses a PREGAP command: 150 virtual sectors, not stored in the file.
        DiscLayout layout = Layout(
            """
            FILE "one.bin" BINARY
              TRACK 01 MODE2/2352
                INDEX 01 00:00:00
              TRACK 02 AUDIO
                INDEX 00 00:20:00
                INDEX 01 00:22:00
              TRACK 03 AUDIO
                PREGAP 00:02:00
                INDEX 01 00:40:00

            """,
            ("one.bin", 4000L * Raw));

        Assert.Equal(3, layout.Tracks.Count);
        Assert.Equal(4150u, layout.TotalSectors);

        TrackLayout t1 = layout.Tracks[0];
        Assert.False(t1.IsAudio);
        Assert.Equal(0, t1.FileOffset);
        Assert.Equal(new uint[] { 0, 0 }, t1.Indices);
        Assert.Equal(1500u, t1.Length);
        Assert.Equal(0L, t1.ByteOffset);

        TrackLayout t2 = layout.Tracks[1];
        Assert.True(t2.IsAudio);
        Assert.Equal(0, t2.FileOffset);
        Assert.Equal(new uint[] { 1500, 1650 }, t2.Indices);
        Assert.True(t2.PregapStored);
        Assert.Equal(150u, t2.Pregap);
        Assert.Equal(1500u, t2.Length);
        Assert.Equal(1650L * Raw, t2.ByteOffset);
        Assert.Equal(1500L * Raw, t2.StoredStartByteOffset);

        TrackLayout t3 = layout.Tracks[2];
        Assert.Equal(150, t3.FileOffset);
        Assert.Equal(new uint[] { 3000, 3150 }, t3.Indices);
        Assert.False(t3.PregapStored);
        Assert.Equal(150u, t3.Pregap);
        Assert.Equal(1150u, t3.Length);
        Assert.Equal(3000L * Raw, t3.ByteOffset);
        Assert.Equal(3000L * Raw, t3.StoredStartByteOffset);
    }

    [Fact]
    public void Postgap_Is_Kept_Apart_From_The_Length()
    {
        DiscLayout layout = Layout(
            "FILE \"a.bin\" BINARY\n  TRACK 01 MODE2/2352\n    INDEX 01 00:00:00\n    POSTGAP 00:02:00\n  TRACK 02 AUDIO\n    INDEX 01 00:10:00\n",
            ("a.bin", 1000L * Raw));

        Assert.Equal(150u, layout.Tracks[0].Postgap);
        Assert.Equal(750u, layout.Tracks[0].Length);
        Assert.Equal(0u, layout.Tracks[1].Postgap);
        Assert.Equal(250u, layout.Tracks[1].Length);
        Assert.Equal(1000u, layout.TotalSectors);
    }

    // ---- Redump style: one FILE per track ----

    [Fact]
    public void Redump_Style_Multi_File_Sheet_Places_Each_File_After_The_Previous_One()
    {
        DiscLayout layout = Layout(
            """
            FILE "Game (Track 1).bin" BINARY
              TRACK 01 MODE2/2352
                INDEX 01 00:00:00
            FILE "Game (Track 2).bin" BINARY
              TRACK 02 AUDIO
                INDEX 00 00:00:00
                INDEX 01 00:02:00
            FILE "Game (Track 3).bin" BINARY
              TRACK 03 AUDIO
                INDEX 00 00:00:00
                INDEX 01 00:02:00

            """,
            ("Game (Track 1).bin", 1000L * Raw),
            ("Game (Track 2).bin", 600L * Raw),
            ("Game (Track 3).bin", 300L * Raw));

        Assert.Equal(1900u, layout.TotalSectors);

        TrackLayout t1 = layout.Tracks[0];
        Assert.Equal(0, t1.FileOffset);
        Assert.Equal(new uint[] { 0, 0 }, t1.Indices);
        Assert.Equal(1000u, t1.Length);

        TrackLayout t2 = layout.Tracks[1];
        Assert.Equal(1000, t2.FileOffset);
        Assert.Equal(new uint[] { 1000, 1150 }, t2.Indices);
        Assert.True(t2.PregapStored);
        Assert.Equal(600u, t2.Length);
        Assert.Equal(150L * Raw, t2.ByteOffset);
        Assert.Equal(0L, t2.StoredStartByteOffset);
        Assert.Equal("Game (Track 2).bin", t2.File.Name);

        TrackLayout t3 = layout.Tracks[2];
        Assert.Equal(1600, t3.FileOffset);
        Assert.Equal(new uint[] { 1600, 1750 }, t3.Indices);
        Assert.Equal(300u, t3.Length);
        Assert.Equal(150L * Raw, t3.ByteOffset);
    }

    // ---- size-dependent errors ----

    [Fact]
    public void A_Missing_File_Is_An_Error()
    {
        string text = "FILE \"a.bin\" BINARY\n  TRACK 01 MODE2/2352\n    INDEX 01 00:00:00\n";

        var ex = Assert.Throws<DiscLayoutException>(() => Layout(text));
        Assert.Contains("a.bin", ex.Message);
        Assert.Contains("can't be found", ex.Message);
    }

    [Fact]
    public void A_First_Index_Past_The_End_Of_Its_File_Is_An_Error_But_The_Exact_End_Is_Not()
    {
        // 100 sectors; 00:01:25 is sector 100, the end of the file: allowed (it cuts the whole file).
        string atEnd = "FILE \"a.bin\" BINARY\n  TRACK 01 MODE2/2352\n    INDEX 01 00:01:25\n";
        string pastEnd = "FILE \"a.bin\" BINARY\n  TRACK 01 MODE2/2352\n    INDEX 01 00:01:26\n";

        DiscLayout ok = Layout(atEnd, ("a.bin", 100L * Raw));
        Assert.Equal(0u, ok.Tracks[0].Length);

        var ex = Assert.Throws<DiscLayoutException>(() => Layout(pastEnd, ("a.bin", 100L * Raw)));
        Assert.Contains("past the end", ex.Message);
    }

    [Fact]
    public void A_Disc_Of_0x40000000_Sectors_Is_Too_Large_And_One_Sector_Less_Is_Not()
    {
        string text = "FILE \"a.bin\" BINARY\n  TRACK 01 MODE2/2352\n    INDEX 01 00:00:00\n";

        DiscLayout ok = Layout(text, ("a.bin", (DiscLayout.MaxSectors - 1) * Raw));
        Assert.Equal(0x3FFFFFFFu, ok.TotalSectors);

        var ex = Assert.Throws<DiscLayoutException>(() => Layout(text, ("a.bin", DiscLayout.MaxSectors * Raw)));
        Assert.Contains("too large", ex.Message);
    }

    [Fact]
    public void A_Pregap_Command_Before_An_Explicit_Index_0_Is_Ignored()
    {
        // cueparser only applies PREGAP when the first INDEX is INDEX 01.
        DiscLayout layout = Layout(
            "FILE \"a.bin\" BINARY\n  TRACK 01 AUDIO\n    PREGAP 00:02:00\n    INDEX 00 00:00:00\n    INDEX 01 00:01:00\n",
            ("a.bin", 500L * Raw));

        TrackLayout track = Assert.Single(layout.Tracks);
        Assert.Equal(new uint[] { 0, 75 }, track.Indices);
        Assert.True(track.PregapStored);
        Assert.Equal(500u, layout.TotalSectors);
    }
}
