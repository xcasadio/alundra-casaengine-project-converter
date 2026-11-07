using PsxDiscImage.Cue;
using PsxDiscImage.Sectors;
using Xunit;

namespace PsxDiscImage.Tests.Cue;

public class CueSheetParserTests
{
    // Lines 1 to 3 of most sheets below.
    private const string File1 = "FILE \"a.bin\" BINARY\n";
    private const string Track1 = "TRACK 01 MODE2/2352\n";
    private const string Index1 = "INDEX 01 00:00:00\n";
    private const string Header = File1 + Track1;
    private const string Valid = File1 + Track1 + Index1;

    private static CueParseException Fails(string text, int line, string reasonFragment)
    {
        CueParseException ex = Assert.Throws<CueParseException>(() => CueSheetParser.Parse(text));
        Assert.Equal(line, ex.Line);
        Assert.Contains(reasonFragment, ex.Reason);
        Assert.Contains($"line {line}", ex.Message);
        return ex;
    }

    // ---- model ----

    [Fact]
    public void Minimal_Sheet_Gives_One_File_One_Track_One_Index()
    {
        CueSheet sheet = CueSheetParser.Parse(Valid);

        CueFile file = Assert.Single(sheet.Files);
        Assert.Equal("a.bin", file.Name);
        Assert.Equal(CueFileType.Binary, file.Type);
        CueTrack track = Assert.Single(sheet.Tracks);
        Assert.Same(track, Assert.Single(file.Tracks));
        Assert.Same(file, track.File);
        Assert.Equal(1, track.Number);
        Assert.Equal(CueTrackMode.Mode2Raw2352, track.Mode);
        Assert.True(track.StartsFile);
        Assert.False(track.HasExplicitIndex0);
        Assert.Equal(new CueIndex(1, 0), Assert.Single(track.Indices));
        Assert.Equal(0, track.PregapFrames);
        Assert.Equal(0, track.PostgapFrames);
        Assert.Equal(CueTrackFlags.None, track.Flags);
        Assert.Null(track.Isrc);
        Assert.Null(sheet.Catalog);
        Assert.Null(sheet.Isrc);
    }

    [Fact]
    public void Multi_File_Sheet_Assigns_Tracks_To_Their_File_And_Marks_File_Starts()
    {
        const string text =
            "FILE \"t1.bin\" BINARY\n TRACK 01 MODE2/2352\n  INDEX 01 00:00:00\n" +
            "FILE \"t2.wav\" WAVE\n TRACK 02 AUDIO\n  INDEX 00 00:00:00\n  INDEX 01 00:02:00\n" +
            " TRACK 03 AUDIO\n  INDEX 01 03:00:00\n";
        CueSheet sheet = CueSheetParser.Parse(text);

        Assert.Equal(2, sheet.Files.Count);
        Assert.Equal(CueFileType.Wave, sheet.Files[1].Type);
        Assert.Equal(new[] { 1 }, sheet.Files[0].Tracks.Select(t => t.Number));
        Assert.Equal(new[] { 2, 3 }, sheet.Files[1].Tracks.Select(t => t.Number));
        Assert.Equal(new[] { 1, 2, 3 }, sheet.Tracks.Select(t => t.Number));
        Assert.Equal(new[] { true, true, false }, sheet.Tracks.Select(t => t.StartsFile));
        Assert.True(sheet.Tracks[1].HasExplicitIndex0);
        Assert.Equal(new[] { new CueIndex(0, 0), new CueIndex(1, 150) }, sheet.Tracks[1].Indices);
        Assert.Equal(new CueIndex(1, 3 * 60 * 75), sheet.Tracks[2].Indices[0]);
        Assert.Equal(new Msf(3, 0, 0), sheet.Tracks[2].Indices[0].Position);
    }

    [Fact]
    public void Single_File_With_Three_Tracks()
    {
        const string text =
            "FILE \"d.bin\" BINARY\n" +
            "TRACK 01 MODE2/2352\nINDEX 01 00:00:00\n" +
            "TRACK 02 AUDIO\nINDEX 00 10:00:00\nINDEX 01 10:02:00\n" +
            "TRACK 03 AUDIO\nINDEX 01 20:00:00\n";
        CueSheet sheet = CueSheetParser.Parse(text);

        CueFile file = Assert.Single(sheet.Files);
        Assert.Equal(3, file.Tracks.Count);
        Assert.Equal(new[] { CueTrackMode.Mode2Raw2352, CueTrackMode.Audio, CueTrackMode.Audio }, sheet.Tracks.Select(t => t.Mode));
        Assert.Equal(new[] { true, false, false }, sheet.Tracks.Select(t => t.StartsFile));
    }

    // ---- keywords ----

    [Fact]
    public void Keywords_Are_Case_Insensitive()
    {
        foreach (string text in new[]
                 {
                     "file \"a.bin\" binary\ntrack 01 mode2/2352\nindex 01 00:00:00\n",
                     "FiLe \"a.bin\" BiNaRy\nTrAcK 01 MoDe2/2352\nInDeX 01 00:00:00\n",
                 })
        {
            CueSheet sheet = CueSheetParser.Parse(text);
            Assert.Equal(CueFileType.Binary, sheet.Files[0].Type);
            Assert.Equal(CueTrackMode.Mode2Raw2352, sheet.Tracks[0].Mode);
        }
    }

    [Fact]
    public void Argument_Case_Is_Kept()
    {
        CueSheet sheet = CueSheetParser.Parse("file \"MiXeD Case.BIN\" binary\ntrack 1 audio\nindex 1 00:00:00\n");

        Assert.Equal("MiXeD Case.BIN", sheet.Files[0].Name);
    }

    [Theory]
    [InlineData("\r\n")]
    [InlineData("\n")]
    [InlineData("\r")]
    public void Line_Endings_Crlf_Lf_And_Lone_Cr(string eol)
    {
        string text = string.Join(eol, "FILE \"a.bin\" BINARY", "TRACK 01 MODE2/2352", "INDEX 01 00:00:00", string.Empty);
        CueSheet sheet = CueSheetParser.Parse(text);

        Assert.Equal(new CueIndex(1, 0), sheet.Tracks[0].Indices[0]);
    }

    [Fact]
    public void Tabs_Blank_Lines_And_Indentation_Are_Ignored()
    {
        const string text = "\r\n\t\r\n  FILE\t\"a.bin\"\t\tBINARY \r\n\r\n\tTRACK\t01\tMODE2/2352\r\n\t\tINDEX 01\t00:00:00\t\r\n\r\n";
        CueSheet sheet = CueSheetParser.Parse(text);

        Assert.Equal("a.bin", sheet.Files[0].Name);
        Assert.Equal(new CueIndex(1, 0), sheet.Tracks[0].Indices[0]);
    }

    [Fact]
    public void Last_Line_May_Have_No_Line_Terminator()
    {
        CueSheet sheet = CueSheetParser.Parse("FILE \"a.bin\" BINARY\nTRACK 01 MODE2/2352\nINDEX 01 00:02:00");

        Assert.Equal(new CueIndex(1, 150), sheet.Tracks[0].Indices[0]);
    }

    [Fact]
    public void Rem_Lines_Are_Ignored_Including_Quotes_And_Unknown_Words()
    {
        const string text =
            "REM GENRE \"Game\r\nREM COMMENT \"ImgBurn v2.5\" extra\r\nREM\r\n" + Valid + "REM trailing without newline";
        CueSheet sheet = CueSheetParser.Parse(text);

        Assert.Single(sheet.Tracks);
    }

    // Deliberate deviation from cueparser (open point O3, author's decision of 2026-11-07): cueparser.c:292-293 sets
    // inRem after the LF that ends a bare REM has been consumed, so it swallows the next line. Here it does not.
    [Fact]
    public void Bare_Rem_Ended_By_A_Lone_Lf_Does_Not_Swallow_The_Next_Line()
    {
        CueSheet sheet = CueSheetParser.Parse("REM\n" + Valid);

        Assert.Single(sheet.Tracks);
    }

    [Fact]
    public void The_Line_After_A_Bare_Rem_Ended_By_A_Lone_Lf_Is_Parsed()
    {
        Fails("REM\nFOO unknown keyword\n" + Valid, 2, "unknown keyword");
    }

    [Fact]
    public void Bare_Rem_Ended_By_Crlf_Or_Lone_Cr_Does_Not_Swallow_The_Next_Line()
    {
        Assert.Single(CueSheetParser.Parse("REM\r\n" + Valid).Tracks);
        Assert.Single(CueSheetParser.Parse("REM\r" + Valid).Tracks);
    }

    [Fact]
    public void Quoted_Filename_May_Contain_Spaces()
    {
        CueSheet sheet = CueSheetParser.Parse("FILE \"My Game (Track 1).bin\" BINARY\nTRACK 01 MODE2/2352\nINDEX 01 00:00:00\n");

        Assert.Equal("My Game (Track 1).bin", sheet.Files[0].Name);
    }

    [Fact]
    public void Unquoted_Filename_Is_Accepted()
    {
        CueSheet sheet = CueSheetParser.Parse("FILE disc.bin BINARY\nTRACK 01 MODE2/2352\nINDEX 01 00:00:00\n");

        Assert.Equal("disc.bin", sheet.Files[0].Name);
    }

    [Fact]
    public void Quoted_Argument_May_Span_A_Line_Break()
    {
        CueSheet sheet = CueSheetParser.Parse("FILE \"a\nb.bin\" BINARY\nTRACK 01 MODE2/2352\nINDEX 01 00:00:00\n");

        Assert.Equal("a\nb.bin", sheet.Files[0].Name);
    }

    [Fact]
    public void Empty_Quoted_Filename_Parses()
    {
        // Whether the file exists is decided later by the disc layout.
        CueSheet sheet = CueSheetParser.Parse("FILE \"\" BINARY\nTRACK 01 MODE2/2352\nINDEX 01 00:00:00\n");

        Assert.Equal(string.Empty, sheet.Files[0].Name);
    }

    [Fact]
    public void Title_Performer_Songwriter_And_Cdtextfile_Are_Accepted_And_Ignored()
    {
        const string text =
            "TITLE \"Disc title\"\nPERFORMER \"Someone\"\nSONGWRITER writer\nCDTEXTFILE \"disc.cdt\"\n" + File1 + Track1 +
            "TITLE Song\nPERFORMER \"A B\"\nSONGWRITER \"C\"\n" + Index1;
        CueSheet sheet = CueSheetParser.Parse(text);

        Assert.Single(sheet.Tracks);
    }

    [Fact]
    public void Catalog_And_Isrc_Before_Any_Track_Are_Disc_Level()
    {
        CueSheet sheet = CueSheetParser.Parse("CATALOG 0123456789012\nISRC USRC17607839\n" + Valid);

        Assert.Equal("0123456789012", sheet.Catalog);
        Assert.Equal("USRC17607839", sheet.Isrc);
        Assert.Null(sheet.Tracks[0].Isrc);
    }

    [Fact]
    public void Isrc_After_A_Track_Belongs_To_That_Track_Only()
    {
        const string text =
            File1 + "TRACK 01 AUDIO\nISRC GBBPW0100150\nINDEX 01 00:00:00\n" +
            "TRACK 02 AUDIO\nISRC \"GBBPW0100151\"\nINDEX 01 00:10:00\nTRACK 03 AUDIO\nINDEX 01 00:20:00\n";
        CueSheet sheet = CueSheetParser.Parse(text);

        Assert.Null(sheet.Isrc);
        Assert.Equal("GBBPW0100150", sheet.Tracks[0].Isrc);
        Assert.Equal("GBBPW0100151", sheet.Tracks[1].Isrc);
        Assert.Null(sheet.Tracks[2].Isrc);
    }

    [Fact]
    public void Flags_Accumulate_And_May_Be_Empty()
    {
        const string text =
            File1 + "TRACK 01 AUDIO\nFLAGS DCP 4CH PRE SCMS\nINDEX 01 00:00:00\n" +
            "TRACK 02 AUDIO\nflags pre\nFLAGS dcp\nINDEX 01 00:10:00\n" +
            "TRACK 03 AUDIO\nFLAGS\nINDEX 01 00:20:00\n";
        CueSheet sheet = CueSheetParser.Parse(text);

        Assert.Equal(
            CueTrackFlags.DigitalCopyPermitted | CueTrackFlags.FourChannelAudio | CueTrackFlags.PreEmphasis |
            CueTrackFlags.SerialCopyManagementSystem,
            sheet.Tracks[0].Flags);
        Assert.Equal(CueTrackFlags.PreEmphasis | CueTrackFlags.DigitalCopyPermitted, sheet.Tracks[1].Flags);
        Assert.Equal(CueTrackFlags.None, sheet.Tracks[2].Flags);
    }

    [Fact]
    public void Index_00_And_01_Record_Numbers_And_Frames()
    {
        CueSheet sheet = CueSheetParser.Parse(File1 + "TRACK 01 AUDIO\nINDEX 00 01:02:03\nINDEX 01 01:04:05\nINDEX 02 02:00:00\n");

        CueTrack track = sheet.Tracks[0];
        Assert.True(track.HasExplicitIndex0);
        Assert.Equal(
            new[] { new CueIndex(0, (60 + 2) * 75 + 3), new CueIndex(1, (60 + 4) * 75 + 5), new CueIndex(2, 120 * 75) },
            track.Indices);
        Assert.Equal(new Msf(1, 2, 3), track.Indices[0].Position);
    }

    [Fact]
    public void Index_01_Without_Index_00_Is_Reported_As_Implicit_Index_0()
    {
        CueSheet sheet = CueSheetParser.Parse(File1 + "TRACK 01 AUDIO\nPREGAP 00:02:00\nINDEX 01 00:00:00\n");

        CueTrack track = sheet.Tracks[0];
        Assert.False(track.HasExplicitIndex0);
        Assert.Equal(150, track.PregapFrames);
        Assert.Equal(new CueIndex(1, 0), Assert.Single(track.Indices));
    }

    [Fact]
    public void Pregap_Before_Index_00_Is_Kept_And_The_Last_Pregap_Wins()
    {
        CueSheet sheet = CueSheetParser.Parse(File1 + "TRACK 01 AUDIO\nPREGAP 00:01:00\nPREGAP 00:03:00\nINDEX 00 00:00:00\nINDEX 01 00:03:00\n");

        Assert.Equal(225, sheet.Tracks[0].PregapFrames);
    }

    [Fact]
    public void Pregap_Is_Per_Track()
    {
        CueSheet sheet = CueSheetParser.Parse(
            File1 + "TRACK 01 AUDIO\nPREGAP 00:02:00\nINDEX 01 00:00:00\nTRACK 02 AUDIO\nINDEX 01 00:10:00\n");

        Assert.Equal(150, sheet.Tracks[0].PregapFrames);
        Assert.Equal(0, sheet.Tracks[1].PregapFrames);
    }

    [Fact]
    public void Postgap_After_Index_Is_Recorded_Per_Track()
    {
        CueSheet sheet = CueSheetParser.Parse(
            File1 + "TRACK 01 AUDIO\nINDEX 01 00:00:00\nPOSTGAP 00:02:00\nTRACK 02 AUDIO\nINDEX 01 00:10:00\nPOSTGAP 00:00:00\n");

        Assert.Equal(150, sheet.Tracks[0].PostgapFrames);
        Assert.Equal(0, sheet.Tracks[1].PostgapFrames);
    }

    [Theory]
    [InlineData("AUDIO", CueTrackMode.Audio)]
    [InlineData("MODE1/2048", CueTrackMode.Mode1Cooked2048)]
    [InlineData("MODE1/2352", CueTrackMode.Mode1Raw2352)]
    [InlineData("MODE2/2352", CueTrackMode.Mode2Raw2352)]
    [InlineData("mode1/2048", CueTrackMode.Mode1Cooked2048)]
    public void Track_Modes(string keyword, CueTrackMode expected)
    {
        CueSheet sheet = CueSheetParser.Parse($"{File1}TRACK 01 {keyword}\n{Index1}");

        Assert.Equal(expected, sheet.Tracks[0].Mode);
    }

    [Theory]
    [InlineData("BINARY", CueFileType.Binary)]
    [InlineData("WAVE", CueFileType.Wave)]
    [InlineData("MP3", CueFileType.Mp3)]
    [InlineData("OGG", CueFileType.Ogg)]
    [InlineData("OPUS", CueFileType.Opus)]
    [InlineData("FLAC", CueFileType.Flac)]
    public void File_Types(string keyword, CueFileType expected)
    {
        CueSheet sheet = CueSheetParser.Parse($"FILE \"a\" {keyword}\n{Track1}{Index1}");

        Assert.Equal(expected, sheet.Files[0].Type);
    }

    [Theory]
    [InlineData("00:00:00", 0)]
    [InlineData("00:00:74", 74)]
    [InlineData("00:01:00", 75)]
    [InlineData("00:59:74", 59 * 75 + 74)]
    [InlineData("99:59:74", (99 * 60 + 59) * 75 + 74)]
    [InlineData("1:2:3", 75 * 62 + 3)]
    [InlineData("000:00:00", 0)]
    public void Valid_Timecodes(string timecode, int frames)
    {
        CueSheet sheet = CueSheetParser.Parse($"{File1}{Track1}INDEX 01 {timecode}\n");

        Assert.Equal(frames, sheet.Tracks[0].Indices[0].Frames);
    }

    // ---- errors: text level ----

    [Fact]
    public void Unknown_Keyword()
    {
        Fails("FOO\n", 1, "unknown keyword");
        Fails(Header + "BAR 1\n", 3, "unknown keyword");
        Fails("CD_ROM_XA\r\n\r\nTRACK MODE2_RAW\r\n", 1, "unknown keyword");
    }

    [Fact]
    public void Unknown_Keyword_At_End_Of_Text_Without_Line_Terminator()
    {
        Fails(Valid + "FOO", 4, "unknown keyword");
    }

    [Fact]
    public void A_Quoted_Keyword_Is_Not_A_Keyword()
    {
        Fails("\"FILE\" \"a.bin\" BINARY\n", 1, "unknown keyword");
    }

    [Fact]
    public void Unterminated_Quote_Reports_The_Line_Where_It_Opened()
    {
        Fails("FILE \"a.bin BINARY\n" + Track1 + Index1, 1, "unterminated");
        Fails(Valid + "TITLE \"never closed", 4, "unterminated");
    }

    [Fact]
    public void Characters_After_A_Closing_Quote()
    {
        Fails("FILE \"a.bin\"x BINARY\n" + Track1 + Index1, 1, "after quotes");
        Fails(Valid + "TITLE \"x\"\"y\"\n", 4, "after quotes");
    }

    [Fact]
    public void Quote_In_The_Middle_Of_An_Argument()
    {
        Fails("FILE a\"b.bin\" BINARY\n", 1, "middle of an argument");
    }

    [Fact]
    public void Quotes_Are_Not_Argument_Delimiters_Outside_Argument_Positions()
    {
        Fails("FILE \"a.bin\" \"BINARY\"\n", 1, "unknown FILE filetype");
        Fails(Header + "FLAGS \"DCP\"\n", 3, "FLAGS argument unknown");
    }

    [Fact]
    public void Argument_Longer_Than_255_Bytes()
    {
        CueSheet ok = CueSheetParser.Parse($"FILE \"{new string('a', 255)}\" BINARY\n{Track1}{Index1}");
        Assert.Equal(255, ok.Files[0].Name.Length);

        Fails($"{Valid}FILE \"{new string('a', 256)}\" BINARY\n", 4, "argument too long");
        Fails($"FILE {new string('a', 256)} BINARY\n", 1, "argument too long");
        Fails($"FILE \"{new string('é', 128)}\" BINARY\n", 1, "argument too long");
    }

    [Fact]
    public void Missing_Arguments()
    {
        Fails("FILE\n", 1, "FILE missing its filename");
        Fails("FILE \"a.bin\"\n", 1, "FILE missing its filetype");
        Fails("CDTEXTFILE\n", 1, "CDTEXTFILE missing");
        Fails("TITLE\n", 1, "TITLE missing");
        Fails("PERFORMER\n", 1, "PERFORMER missing");
        Fails("SONGWRITER\n", 1, "SONGWRITER missing");
        Fails(Header + "INDEX\n", 3, "INDEX missing index number");
        Fails(Header + "INDEX 01\n", 3, "INDEX missing timecode");
        Fails(Header + "PREGAP\n", 3, "PREGAP missing");
        Fails(Header + "INDEX 01 00:00:00\nPOSTGAP\n", 4, "POSTGAP missing");
        Fails(File1 + "TRACK\n", 2, "TRACK missing its track number");
        Fails(File1 + "TRACK 01\n", 2, "unknown or missing datatype");
    }

    [Fact]
    public void Missing_Argument_At_End_Of_Text_Without_Line_Terminator()
    {
        Fails(Valid + "TITLE", 4, "TITLE missing");
        Fails(Header + "INDEX 01", 3, "INDEX missing timecode");
    }

    [Fact]
    public void An_Argument_Does_Not_Continue_On_The_Next_Line()
    {
        Fails("TITLE\nSomething\n", 1, "TITLE missing");
    }

    [Fact]
    public void Extra_Word_After_A_Complete_Statement_Is_A_Keyword()
    {
        Fails("TITLE My Game\n", 1, "unknown keyword");
    }

    [Fact]
    public void Line_Numbers_Count_Crlf_Lf_And_Lone_Cr_Once_Each()
    {
        Fails("\r\n\r\nFOO\r\n", 3, "unknown keyword");
        Fails("\n\n\nFOO\n", 4, "unknown keyword");
        Fails("\rFOO\r", 2, "unknown keyword");
        Fails("\r\n\nREM x\rFOO", 4, "unknown keyword");
    }

    // ---- errors: structure ----

    [Fact]
    public void Empty_Text_And_Text_Without_Track()
    {
        Fails(string.Empty, 1, "no track");
        Fails("REM only a comment\n", 1, "no track");
        Fails("CATALOG 0123456789012\n\n", 2, "no track");
    }

    [Fact]
    public void File_Without_Track()
    {
        Fails(File1, 1, "too many FILE without TRACK");
        Fails(File1 + "FILE \"b.bin\" BINARY\n", 2, "too many FILE without TRACK");
        Fails(Valid + "FILE \"b.bin\" BINARY\n", 4, "too many FILE without TRACK");
    }

    [Fact]
    public void Track_Without_File()
    {
        Fails("TRACK 01 MODE2/2352\n", 1, "TRACK without a FILE first");
    }

    [Theory]
    [InlineData("TRACK 02 AUDIO\n")]
    [InlineData("TRACK 00 AUDIO\n")]
    public void Track_Number_Must_Follow_The_Previous_One(string line)
    {
        Fails(File1 + line, 2, "TRACK");
    }

    [Fact]
    public void Track_Numbers_Must_Be_Consecutive()
    {
        Fails(File1 + "TRACK 02 AUDIO\n", 2, "TRACK not consecutive");
        Fails(Valid + "TRACK 03 AUDIO\n", 4, "TRACK not consecutive");
        Fails(Valid + "TRACK 01 AUDIO\n", 4, "TRACK not consecutive");
    }

    [Theory]
    [InlineData("0")]
    [InlineData("100")]
    [InlineData("-1")]
    [InlineData("x")]
    [InlineData("1x")]
    [InlineData("99999999999999999999")]
    public void Track_Number_Out_Of_Range_Or_Not_A_Number(string number)
    {
        Fails($"{File1}TRACK {number} AUDIO\n", 2, "TRACK number invalid");
    }

    [Fact]
    public void Track_Number_99_Is_The_Last_Accepted()
    {
        var text = new System.Text.StringBuilder(File1);
        for (int i = 1; i <= 99; i++)
        {
            text.Append($"TRACK {i:00} AUDIO\nINDEX 01 00:{i % 60:00}:00\n");
        }

        Assert.Equal(99, CueSheetParser.Parse(text.ToString()).Tracks.Count);
        text.Append("TRACK 100 AUDIO\n");
        Fails(text.ToString(), 2 + 99 * 2, "TRACK number invalid");
    }

    [Theory]
    [InlineData("MODE2/2336")]
    [InlineData("CDI/2336")]
    [InlineData("CDI/2352")]
    [InlineData("CDG")]
    public void Track_Modes_Outside_The_Supported_Set_Are_Rejected(string mode)
    {
        Fails($"{File1}TRACK 01 {mode}\n", 2, "not supported");
    }

    [Theory]
    [InlineData("FOO")]
    [InlineData("MODE1")]
    [InlineData("MODE2")]
    [InlineData("MODE2/2048")]
    [InlineData("MODE2/2352x")]
    public void Unknown_Track_Mode(string mode)
    {
        Fails($"{File1}TRACK 01 {mode}\n", 2, "unknown or missing datatype");
    }

    [Theory]
    [InlineData("MOTOROLA", "MOTOROLA not supported")]
    [InlineData("AIFF", "AIFF not supported")]
    [InlineData("FOO", "unknown FILE filetype")]
    [InlineData("BIN", "unknown FILE filetype")]
    public void Unsupported_Or_Unknown_File_Types(string type, string reason)
    {
        Fails($"FILE \"a\" {type}\n{Track1}{Index1}", 1, reason);
    }

    [Fact]
    public void Index_Before_Any_Track()
    {
        Fails("INDEX 01 00:00:00\n", 1, "INDEX before any TRACK");
        Fails(File1 + "INDEX 01 00:00:00\n", 2, "INDEX before any TRACK");
    }

    [Fact]
    public void Flags_Before_Any_Track()
    {
        Fails("FLAGS DCP\n", 1, "FLAGS before any TRACK");
    }

    [Fact]
    public void Unknown_Flag()
    {
        Fails(Header + "FLAGS DCP FOO\n", 3, "FLAGS argument unknown");
    }

    [Fact]
    public void Pregap_And_Postgap_Placement()
    {
        Fails("PREGAP 00:02:00\n", 1, "PREGAP before any TRACK");
        Fails("POSTGAP 00:02:00\n", 1, "POSTGAP before any TRACK");
        Fails(Header + "POSTGAP 00:02:00\n", 3, "POSTGAP before an INDEX");
        Fails(Valid + "PREGAP 00:02:00\n", 4, "PREGAP after an INDEX");
        Fails(Header + "INDEX 00 00:00:00\nPREGAP 00:02:00\n", 4, "PREGAP after an INDEX");
        Fails(Valid + "POSTGAP 00:02:00\nPOSTGAP 00:01:00\n", 5, "too many POSTGAP");
        Fails(Valid + "POSTGAP 00:00:00\nPOSTGAP 00:00:00\n", 5, "too many POSTGAP");
    }

    [Fact]
    public void Index_After_Postgap()
    {
        Fails(Header + "INDEX 00 00:00:00\nPOSTGAP 00:02:00\nINDEX 01 00:02:00\n", 5, "INDEX after a POSTGAP");
    }

    [Fact]
    public void Postgap_Flag_Resets_On_The_Next_Track()
    {
        CueSheet sheet = CueSheetParser.Parse(Valid + "POSTGAP 00:02:00\nTRACK 02 AUDIO\nINDEX 01 00:10:00\n");

        Assert.Equal(2, sheet.Tracks.Count);
    }

    [Theory]
    [InlineData("INDEX 02 00:00:00\n", 3)]
    [InlineData("INDEX 00 00:00:00\nINDEX 02 00:00:00\n", 4)]
    [InlineData("INDEX 01 00:00:00\nINDEX 03 00:00:00\n", 4)]
    [InlineData("INDEX 01 00:00:00\nINDEX 01 00:00:00\n", 4)]
    [InlineData("INDEX 00 00:00:00\nINDEX 00 00:00:00\n", 4)]
    [InlineData("INDEX 01 00:00:00\nINDEX 00 00:00:00\n", 4)]
    public void Indices_Must_Be_Consecutive(string lines, int line)
    {
        Fails(Header + lines, line, "INDEX not consecutive");
    }

    [Theory]
    [InlineData("100")]
    [InlineData("-1")]
    [InlineData("x")]
    [InlineData("1x")]
    public void Index_Number_Invalid(string number)
    {
        Fails($"{Header}INDEX {number} 00:00:00\n", 3, "INDEX number invalid");
    }

    [Theory]
    [InlineData("00:00:75")]
    [InlineData("00:60:00")]
    [InlineData("100:00:00")]
    [InlineData("00:00")]
    [InlineData("00")]
    [InlineData("00:00:00:00")]
    [InlineData("a:b:c")]
    [InlineData("00:00:00x")]
    [InlineData("-1:00:00")]
    [InlineData("00:-1:00")]
    [InlineData("00:00:-1")]
    public void Index_Timecode_Invalid(string timecode)
    {
        Fails($"{Header}INDEX 01 {timecode}\n", 3, "INDEX timecode invalid");
    }

    [Fact]
    public void Pregap_And_Postgap_Timecode_Invalid()
    {
        Fails(Header + "PREGAP 00:99:00\n", 3, "PREGAP length invalid");
        Fails(Valid + "POSTGAP 00:00:99\n", 4, "POSTGAP length invalid");
    }

    [Fact]
    public void Catalog_Must_Have_13_Characters_And_Appear_Once()
    {
        Fails("CATALOG 123456789012\n", 1, "CATALOG argument isn't 13 characters");
        Fails("CATALOG 12345678901234\n", 1, "CATALOG argument isn't 13 characters");
        Fails("CATALOG\n", 1, "CATALOG argument isn't 13 characters");
        Fails("CATALOG 0123456789012\nCATALOG 0123456789012\n", 2, "too many CATALOG");
    }

    [Fact]
    public void Catalog_Accepts_A_Quoted_Argument()
    {
        Assert.Equal("0123456789012", CueSheetParser.Parse("CATALOG \"0123456789012\"\n" + Valid).Catalog);
    }

    [Fact]
    public void Isrc_Must_Have_12_Characters_And_Appear_Once_Per_Level()
    {
        Fails("ISRC ABC\n", 1, "ISRC doesn't have 12 characters");
        Fails("ISRC\n", 1, "ISRC doesn't have 12 characters");
        Fails("ISRC USRC17607839\nISRC USRC17607839\n", 2, "too many ISRC");
        Fails(File1 + "TRACK 01 AUDIO\nISRC GBBPW0100150\nISRC GBBPW0100151\n", 4, "too many ISRC");
    }

    [Fact]
    public void Disc_Level_And_Track_Level_Isrc_Can_Both_Be_Given()
    {
        CueSheet sheet = CueSheetParser.Parse("ISRC USRC17607839\n" + File1 + "TRACK 01 AUDIO\nISRC GBBPW0100150\n" + Index1);

        Assert.Equal("USRC17607839", sheet.Isrc);
        Assert.Equal("GBBPW0100150", sheet.Tracks[0].Isrc);
    }

    [Fact]
    public void Track_Without_Enough_Indices_Reports_The_Last_Line()
    {
        Fails(Header, 2, "doesn't have enough indices");
        Fails(Header + "INDEX 00 00:00:00\n", 3, "doesn't have enough indices");
        Fails(Valid + "TRACK 02 AUDIO\n", 4, "doesn't have enough indices");
        Fails(Header + "TRACK 02 AUDIO\nINDEX 01 00:10:00\n", 4, "doesn't have enough indices");
    }

    [Fact]
    public void Empty_Last_Timecode_Field_Reads_As_Zero_Like_Strtol()
    {
        // cueparser.c:212-215 reads the frames with strtol and only checks *endptr: an empty field is 0.
        Assert.Equal(75, CueSheetParser.Parse(Header + "INDEX 01 00:01:\n").Tracks[0].Indices[0].Frames);
    }

    [Fact]
    public void Null_Text_Throws_ArgumentNullException()
    {
        Assert.Throws<ArgumentNullException>(() => CueSheetParser.Parse(null!));
    }
}
