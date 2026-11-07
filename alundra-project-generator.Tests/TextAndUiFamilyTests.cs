using System.Drawing;
using System.Text;
using System.Text.Json;
using AlundraCasaEngineProjectConverter.Readers;
using AlundraCasaEngineProjectConverter.Writers;
using AlundraDataExtractor;
using AlundraEngine.Balance;
using AlundraExtraction;
using Xunit;

namespace AlundraProjectGenerator.Tests;

/// <summary>
/// Plan task T4.1b (P8): the text and interface family read from the analyser objects.
/// Synthetic objects only, no disc; the byte-for-byte comparison with project A is TextAndUiRealDiscTests and the
/// end-to-end test.
/// </summary>
public class TextAndUiFamilyTests
{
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
    public void CountBalanceRecords_counts_the_EntriesBySpriteIndex_array_the_converter_counts()
    {
        var balance = SyntheticBalance();

        // The converter counts the "EntriesBySpriteIndex" array of the extracted BALANCE.BIN.json (its UiWriter.ConvertBalance).
        using var document = JsonDocument.Parse(ExtractionJson.Serialize(balance));
        var converterCount = document.RootElement.GetProperty("EntriesBySpriteIndex").GetArrayLength();

        Assert.True(converterCount > 0);
        Assert.Equal(converterCount, UiWriter.CountBalanceRecords(balance));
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
