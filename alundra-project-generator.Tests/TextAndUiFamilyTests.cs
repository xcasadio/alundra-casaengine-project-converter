using System.Drawing;
using System.Text;
using AlundraCasaEngineProjectConverter.Readers;
using AlundraCasaEngineProjectConverter.Writers;
using AlundraDataExtractor;
using AlundraEngine.Balance;
using AlundraExtraction;
using Xunit;

namespace AlundraProjectGenerator.Tests;

/// <summary>
/// Plan task T4.1b (P8): the text and interface family read from the analyser objects, and its paths gone from the store.
/// Synthetic objects only, no disc; the byte-for-byte comparison with project A is TextAndUiRealDiscTests and the
/// end-to-end test.
/// </summary>
public class TextAndUiFamilyTests
{
    private static readonly string Root = Path.GetFullPath(@"C:\virtual-input\Alundra.cue");

    private static string Under(string relative) => Path.Combine(Root, relative.Replace('/', Path.DirectorySeparatorChar));

    [Fact]
    public void UiSpriteReader_numbers_the_tiles_by_position_and_keeps_every_field()
    {
        var tiles = new List<SpriteSheetTile>
        {
            new(16, 32, 8, 16, 5),
            new(0, 0, 24, 32, 0),
            new(16, 32, 8, 16, 5), // the same rectangle twice: two entries, the index is the identity
        };

        var entries = UiSpriteReader.Read(tiles);

        Assert.Equal(3, entries.Count);
        Assert.Equal([0, 1, 2], entries.Select(entry => entry.Index));
        Assert.Equal((16, 32, 8, 16, 5), (entries[0].U0, entries[0].V0, entries[0].Width, entries[0].Height, entries[0].PaletteIndex));
        Assert.Equal((0, 0, 24, 32, 0), (entries[1].U0, entries[1].V0, entries[1].Width, entries[1].Height, entries[1].PaletteIndex));
        Assert.Equal((16, 32, 8, 16, 5), (entries[2].U0, entries[2].V0, entries[2].Width, entries[2].Height, entries[2].PaletteIndex));
    }

    [Fact]
    public void ReadGlobalTable_sorts_by_numeric_offset_keeps_null_slots_and_spells_keys_in_invariant_decimal()
    {
        var etc = new Dictionary<int, string?>
        {
            [10240] = "Dix mille",
            [2049] = null,
            [0] = "Zero  ",
            [77] = "Accentu\u00E9",
        };

        var entries = StringTableReader.ReadGlobalTable(etc);

        Assert.Equal(["0", "77", "2049", "10240"], entries.Select(entry => entry.Key));
        Assert.Equal([0, 77, 2049, 10240], entries.Select(entry => entry.Offset));
        Assert.Equal(["Zero  ", "Accentu\u00E9", null, "Dix mille"], entries.Select(entry => entry.Value));
    }

    [Fact]
    public void DroppedPaths_cover_listed_files_and_folders_with_their_content_but_nothing_near_them()
    {
        var dropped = MemorySink.TextAndUiFamily;

        Assert.True(dropped.Covers("ui"));
        Assert.True(dropped.Covers("UI/Wind.json"));
        Assert.True(dropped.Covers("memorycard/memorycardframe1.png"));
        Assert.True(dropped.Covers("closing"));
        Assert.True(dropped.Covers("closing/closing_12.png"));
        Assert.True(dropped.Covers("data/loading_screen.png"));
        Assert.True(dropped.Covers("data/BALANCE.BIN.json"));
        Assert.True(dropped.Covers("data/ETC_RES.R.json"));

        Assert.False(dropped.Covers(string.Empty));
        Assert.False(dropped.Covers("data"));
        Assert.False(dropped.Covers("data/map_0.json"));
        Assert.False(dropped.Covers("ui2/other.png"));
        Assert.False(dropped.Covers("sound/bgm.json"));
    }

    [Fact]
    public void MemorySink_skips_the_writes_of_dropped_paths_and_counts_them()
    {
        var sink = new MemorySink(MemorySink.TextAndUiFamily);

        sink.WriteBytes("ui/font3.png", [1]);
        sink.WriteBytes("closing/closing_00.png", [2]);
        sink.WriteBytes("data/BALANCE.BIN.json", [3]);
        sink.WriteBytes("data/map_0.json", [4]);

        Assert.Equal(1, sink.Count);
        Assert.Equal(3, sink.DroppedCount);
        Assert.True(sink.ContainsFile("data/map_0.json"));
        Assert.False(sink.ContainsFile("ui/font3.png"));
        Assert.False(sink.ContainsDirectory("ui"));
        Assert.False(sink.ContainsDirectory("closing"));
        Assert.True(sink.ContainsDirectory("data"));
    }

    [Fact]
    public void MemorySink_without_a_drop_list_stores_everything()
    {
        var sink = new MemorySink();

        sink.WriteBytes("ui/font3.png", [1]);

        Assert.Equal(1, sink.Count);
        Assert.Equal(0, sink.DroppedCount);
    }

    public static TheoryData<string> DroppedPathsToRead() =>
    [
        "ui/wind.json",
        "ui/font3.png",
        "ui",
        "memorycard/memorycardframe2.png",
        "memorycard",
        "closing/closing_03.png",
        "closing",
        "data/loading_screen.png",
        "data/BALANCE.BIN.json",
        "data/ETC_RES.R.json",
    ];

    [Theory]
    [MemberData(nameof(DroppedPathsToRead))]
    public void Every_read_of_a_dropped_path_through_InputFiles_fails_naming_the_path_and_the_slice(string relative)
    {
        var sink = new MemorySink(MemorySink.TextAndUiFamily);
        sink.WriteBytes(relative, [1, 2, 3]); // skipped by the sink
        var store = new MemoryInputStore(sink, Root);
        var path = Under(relative);

        Action[] reads =
        [
            () => store.FileExists(path),
            () => store.DirectoryExists(path),
            () => store.EnumerateFiles(path, "*.png"),
            () => store.OpenRead(path),
            () => store.ReadAllText(path),
            () => store.ReadAllBytes(path),
            () => store.TryReadAllBytes(path),
            () => store.CopyToFile(path, Path.Combine(Path.GetTempPath(), "never-written.bin")),
            () => store.OpenBitmap(path),
        ];

        foreach (var read in reads)
        {
            var exception = Assert.Throws<InvalidOperationException>(read);
            Assert.Contains(path, exception.Message);
            Assert.Contains(MemorySink.TextAndUiSlice, exception.Message);
        }
    }

    [Fact]
    public void Other_paths_are_still_served_by_the_store()
    {
        var sink = new MemorySink(MemorySink.TextAndUiFamily);
        sink.WriteBytes("data/map_1.json", Encoding.UTF8.GetBytes("{}"));
        sink.WriteBytes("ui/wind.json", [1]);
        var store = new MemoryInputStore(sink, Root);

        Assert.True(store.FileExists(Under("data/map_1.json")));
        Assert.Equal("{}", store.ReadAllText(Under("data/map_1.json")));
        Assert.Equal([Under("data/map_1.json")], store.EnumerateFiles(Under("data"), "map_*.json"));
        Assert.False(store.FileExists(Under("data/map_2.json")));
        Assert.True(store.IsUnderRoot(Under("ui/wind.json"))); // the question is allowed, the read is not
    }

    /// <summary>One level-255 record, so the chain of next levels stops at once: offset table [2], then the 15 bytes of the record.</summary>
    private static BalanceBin SyntheticBalance()
    {
        var bytes = new List<byte> { 0x02, 0x00, 0xFF, 15, 7 };
        bytes.AddRange(Enumerable.Range(1, 11).Select(i => (byte)i));
        bytes.Add(0); // AttackCount
        return new BalanceBin(bytes.ToArray(), "BALANCE.BIN");
    }

    [Fact]
    public void SerializeBalance_is_the_extractor_serialization_without_the_FileName_member()
    {
        var balance = SyntheticBalance();

        var extractor = Encoding.UTF8.GetString(ExtractionJson.Serialize(balance));
        var expected = extractor.Replace("  \"FileName\": \"BALANCE.BIN\"," + Environment.NewLine, string.Empty);
        Assert.NotEqual(extractor, expected); // the member was there, and on its own line

        var actual = UiWriter.SerializeBalance(balance);

        Assert.Equal(expected, Encoding.UTF8.GetString(actual));
        Assert.DoesNotContain("FileName", Encoding.UTF8.GetString(actual));
        Assert.Contains("\"EntriesBySpriteIndex\"", Encoding.UTF8.GetString(actual));
        Assert.NotEqual(0xEF, actual[0]); // no byte order mark
        Assert.NotEqual((byte)'\n', actual[^1]); // no trailing newline
    }

    [Fact]
    public void SerializeBalance_leaves_the_options_of_the_extractor_untouched()
    {
        var balance = SyntheticBalance();

        _ = UiWriter.SerializeBalance(balance);

        Assert.Contains("\"FileName\"", Encoding.UTF8.GetString(ExtractionJson.Serialize(balance)));
    }

    [Fact]
    public void TextAndUiData_exposes_what_it_was_given_and_disposes_the_wind_image()
    {
        var wind = new Bitmap(2, 2);
        var data = new TextAndUiData(
            [new FontCharTile { Code = 65 }], [1], wind, [2], [new SpriteSheetTile(1, 2, 3, 4, 5)],
            [new NamedPng("a.png", [3])], [new NamedPng("b.png", [4])], [5], SyntheticBalance(),
            new Dictionary<int, string?> { [1] = null });

        Assert.Equal(65, data.Font3Records[0].Code);
        Assert.Same(wind, data.WindImage);
        Assert.Equal("a.png", data.MemoryCardPngs[0].FileName);
        Assert.Null(data.EtcStrings[1]);

        data.Dispose();

        Assert.ThrowsAny<Exception>(() => wind.GetPixel(0, 0));
    }
}
