using System.Globalization;
using System.Text;
using System.Text.RegularExpressions;
using PsxDiscImage.Cue;
using Xunit;

namespace PsxDiscImage.Tests.Cue;

/// <summary>
/// Runs the 55 sheets of cueparser's test corpus (MIT, copied in TestData/cueparser-corpus, see its README.md) through
/// <see cref="CueSheetParser" /> and <see cref="DiscLayout" />, end to end: the stage where an error occurs is not
/// imposed. The expected result of a sheet is its .gold file, which is what cueparser's tests/cuedump.c prints:
/// <code>
/// error ...                      the sheet is rejected
/// tracks N                       then, per track:
/// track NN DATA|AUDIO [compressed] file "name" refs R
///   fileOffset F size S postgap P indexCount C
///   index JJ ABS MM:SS:FF        for J = 0..C
///   redux start MSF pregap P byteOffset B length L     (pregap = index 1 - index 0; length = size)
/// exit 0
/// </code>
/// The sizes of the files come from the .sizes file ("&lt;bytes&gt; &lt;name&gt;" per line, a FILE not listed does not
/// exist). Ignored: refs (a reference count internal to cueparser), compressed, catalog, isrc and flags lines (parser
/// outputs, covered by CueSheetParserTests), the redux start (derived from index 1).
/// </summary>
public partial class CueparserCorpusTests
{
    private sealed record ExpectedTrack(
        int Number,
        string Type,
        string File,
        int FileOffset,
        uint Size,
        uint Postgap,
        uint[] Indices,
        uint Pregap,
        long ByteOffset,
        uint Length);

    // The only deviations from the .gold files allowed by plan P3, each with its reason. The key is the sheet name
    // without extension. The sheet must exist, and its .gold must be an error (otherwise it is no deviation).
    private static readonly Dictionary<string, ExpectedTrack[]> Deviations = new()
    {
        // cueparser rejects TRACK MODE1/2048 ("not supported at the moment"); this library accepts it (plan D5/P3).
        // a.iso is 2 048 000 bytes (bad-mode1-2048.sizes), stored in 2048-byte sectors: 1000 sectors. With a
        // 2352-byte sector the count would be 871 (ceil(2048000 / 2352)), so the value below proves the stored sector
        // size. One track, INDEX 01 at 00:00:00: no cut, no pregap, file offset 0, byte offset 0.
        ["bad-mode1-2048"] =
        [
            new ExpectedTrack(1, "DATA", "a.iso", 0, 1000, 0, [0, 0], 0, 0, 1000),
        ],
    };

    private static string CorpusDirectory => Path.Combine(AppContext.BaseDirectory, "TestData", "cueparser-corpus");

    private static string[] SheetNames() =>
        Directory.GetFiles(CorpusDirectory, "*.cue")
            .Select(p => Path.GetFileNameWithoutExtension(p)!)
            .Order(StringComparer.Ordinal)
            .ToArray();

    [Fact]
    public void Corpus_Has_55_Sheets_Each_With_A_Gold_File_And_38_Of_Them_Bad()
    {
        string[] names = SheetNames();

        Assert.Equal(55, names.Length);
        Assert.Equal(38, names.Count(n => n.StartsWith("bad-", StringComparison.Ordinal)));
        var withoutGold = names.Where(n => !File.Exists(Path.Combine(CorpusDirectory, n + ".gold"))).ToList();
        Assert.True(withoutGold.Count == 0, "Sheets without a .gold file: " + string.Join(", ", withoutGold));
        Assert.Equal(55, Directory.GetFiles(CorpusDirectory, "*.gold").Length);
        Assert.Equal(45, Directory.GetFiles(CorpusDirectory, "*.sizes").Length);
    }

    [Fact]
    public void Deviation_Table_Names_Only_Existing_Sheets_Whose_Gold_Is_An_Error()
    {
        string[] names = SheetNames();

        foreach (string deviation in Deviations.Keys)
        {
            Assert.True(names.Contains(deviation), $"Deviation \"{deviation}\" names no sheet of the corpus");
            string gold = File.ReadAllText(Path.Combine(CorpusDirectory, deviation + ".gold"));
            Assert.StartsWith("error", gold, StringComparison.Ordinal);
        }
    }

    [Fact]
    public void Every_Sheet_Gives_The_Result_Of_Its_Gold_File_Except_The_Documented_Deviations()
    {
        var failures = new List<string>();
        foreach (string name in SheetNames())
        {
            try
            {
                CheckSheet(name);
            }
            catch (Exception ex) when (ex is Xunit.Sdk.XunitException or InvalidDataException)
            {
                failures.Add($"{name}: {ex.Message}");
            }
        }

        Assert.True(failures.Count == 0, string.Join(Environment.NewLine, failures));
    }

    private static void CheckSheet(string name)
    {
        string cueText = File.ReadAllText(Path.Combine(CorpusDirectory, name + ".cue"), new UTF8Encoding(false));
        string[] goldLines = ReadLines(Path.Combine(CorpusDirectory, name + ".gold"));
        Dictionary<string, long> sizes = ReadSizes(Path.Combine(CorpusDirectory, name + ".sizes"));
        Assert.Equal("exit 0", goldLines[^1]);

        bool failed = false;
        string failure = "";
        DiscLayout? layout = null;
        try
        {
            CueSheet sheet = CueSheetParser.Parse(cueText);
            layout = DiscLayout.Compute(sheet, file => sizes.TryGetValue(file, out long size) ? size : null);
        }
        catch (Exception ex) when (ex is CueParseException or DiscLayoutException)
        {
            failed = true;
            failure = ex.Message;
        }

        bool goldIsError = goldLines[0].StartsWith("error", StringComparison.Ordinal);

        if (Deviations.TryGetValue(name, out ExpectedTrack[]? deviation))
        {
            Assert.True(goldIsError, "a deviation must be a sheet whose .gold is an error");
            Assert.False(failed, $"deviation expects success but got: {failure}");
            Compare(deviation, layout!);
            return;
        }

        if (goldIsError)
        {
            Assert.True(failed, $"expected \"{goldLines[0]}\" but the sheet was accepted");
            return;
        }

        Assert.False(failed, $"expected success but got: {failure}");
        Compare(ParseGold(goldLines), layout!);
    }

    private static void Compare(ExpectedTrack[] expected, DiscLayout layout)
    {
        Assert.Equal(expected.Length, layout.Tracks.Count);
        for (int i = 0; i < expected.Length; i++)
        {
            ExpectedTrack e = expected[i];
            TrackLayout t = layout.Tracks[i];
            string at = $"track {e.Number}: ";

            Assert.True(e.Number == t.Number, at + $"number {t.Number}");
            Assert.True(e.Type == (t.IsAudio ? "AUDIO" : "DATA"), at + $"type {(t.IsAudio ? "AUDIO" : "DATA")}");
            Assert.True(e.File == t.File.Name, at + $"file \"{t.File.Name}\"");
            Assert.True(e.FileOffset == t.FileOffset, at + $"fileOffset {t.FileOffset}, expected {e.FileOffset}");
            Assert.True(e.Size == t.Length, at + $"size {t.Length}, expected {e.Size}");
            Assert.True(e.Postgap == t.Postgap, at + $"postgap {t.Postgap}, expected {e.Postgap}");
            Assert.True(
                e.Indices.SequenceEqual(t.Indices),
                at + $"indices [{string.Join(",", t.Indices)}], expected [{string.Join(",", e.Indices)}]");
            Assert.True(e.Pregap == t.Pregap, at + $"pregap {t.Pregap}, expected {e.Pregap}");
            Assert.True(e.ByteOffset == t.ByteOffset, at + $"byteOffset {t.ByteOffset}, expected {e.ByteOffset}");
            Assert.True(e.Length == t.Length, at + $"length {t.Length}, expected {e.Length}");
        }
    }

    // ---- reading the corpus ----

    // Lines are split on LF only, as cuedump does for .sizes; the corpus files are stored with LF.
    private static string[] ReadLines(string path)
    {
        string text = File.ReadAllText(path, new UTF8Encoding(false));
        string[] lines = text.Split('\n');
        return lines.Length > 0 && lines[^1].Length == 0 ? lines[..^1] : lines;
    }

    // cuedump's lookup(): "<digits> <name>" per line; anything else is skipped. No .sizes file: nothing exists.
    private static Dictionary<string, long> ReadSizes(string path)
    {
        var sizes = new Dictionary<string, long>(StringComparer.Ordinal);
        if (!File.Exists(path))
        {
            return sizes;
        }

        foreach (string line in ReadLines(path))
        {
            Match m = SizeLine().Match(line);
            if (m.Success)
            {
                sizes[m.Groups[2].Value] = long.Parse(m.Groups[1].Value, CultureInfo.InvariantCulture);
            }
        }

        return sizes;
    }

    [GeneratedRegex(@"^(\d+) (.*)$")]
    private static partial Regex SizeLine();

    [GeneratedRegex(@"^track (\d+) (AUDIO|DATA)( compressed)? file ""(.*)"" refs \d+$")]
    private static partial Regex TrackLine();

    [GeneratedRegex(@"^  fileOffset (-?\d+) size (\d+) postgap (\d+) indexCount (\d+)$")]
    private static partial Regex OffsetLine();

    [GeneratedRegex(@"^  index (\d+) (\d+) \d\d:\d\d:\d\d$")]
    private static partial Regex IndexLine();

    [GeneratedRegex(@"^  redux start \d\d:\d\d:\d\d pregap (\d+) byteOffset (-?\d+) length (\d+)$")]
    private static partial Regex ReduxLine();

    [GeneratedRegex(@"^(tracks (\d+)|catalog .+|isrc .+|  isrc .+|  flags( DCP| 4CH| PRE| SCMS)+|exit 0)$")]
    private static partial Regex IgnoredLine();

    private sealed class TrackBuilder
    {
        public int Number;
        public string Type = "";
        public string File = "";
        public int FileOffset;
        public uint Size;
        public uint Postgap;
        public int IndexCount = -1;
        public List<uint> Indices = [];
        public uint Pregap;
        public long ByteOffset;
        public uint Length;
        public bool HasOffsets;
        public bool HasRedux;
    }

    private static ExpectedTrack[] ParseGold(string[] lines)
    {
        int declared = -1;
        var tracks = new List<TrackBuilder>();
        foreach (string line in lines)
        {
            Match m;
            if ((m = TrackLine().Match(line)).Success)
            {
                tracks.Add(new TrackBuilder
                {
                    Number = int.Parse(m.Groups[1].Value, CultureInfo.InvariantCulture),
                    Type = m.Groups[2].Value,
                    File = m.Groups[4].Value,
                });
            }
            else if ((m = OffsetLine().Match(line)).Success)
            {
                TrackBuilder t = Last(tracks, line);
                t.FileOffset = int.Parse(m.Groups[1].Value, CultureInfo.InvariantCulture);
                t.Size = uint.Parse(m.Groups[2].Value, CultureInfo.InvariantCulture);
                t.Postgap = uint.Parse(m.Groups[3].Value, CultureInfo.InvariantCulture);
                t.IndexCount = int.Parse(m.Groups[4].Value, CultureInfo.InvariantCulture);
                t.HasOffsets = true;
            }
            else if ((m = IndexLine().Match(line)).Success)
            {
                TrackBuilder t = Last(tracks, line);
                if (int.Parse(m.Groups[1].Value, CultureInfo.InvariantCulture) != t.Indices.Count)
                {
                    throw new InvalidDataException($"index out of order in gold: {line}");
                }

                t.Indices.Add(uint.Parse(m.Groups[2].Value, CultureInfo.InvariantCulture));
            }
            else if ((m = ReduxLine().Match(line)).Success)
            {
                TrackBuilder t = Last(tracks, line);
                t.Pregap = uint.Parse(m.Groups[1].Value, CultureInfo.InvariantCulture);
                t.ByteOffset = long.Parse(m.Groups[2].Value, CultureInfo.InvariantCulture);
                t.Length = uint.Parse(m.Groups[3].Value, CultureInfo.InvariantCulture);
                t.HasRedux = true;
            }
            else if ((m = IgnoredLine().Match(line)).Success)
            {
                if (m.Groups[2].Success)
                {
                    declared = int.Parse(m.Groups[2].Value, CultureInfo.InvariantCulture);
                }
            }
            else
            {
                throw new InvalidDataException($"unrecognised gold line: {line}");
            }
        }

        if (declared != tracks.Count)
        {
            throw new InvalidDataException($"gold declares {declared} tracks but lists {tracks.Count}");
        }

        return tracks.Select(t =>
        {
            if (!t.HasOffsets || !t.HasRedux || t.Indices.Count != t.IndexCount + 1)
            {
                throw new InvalidDataException($"incomplete gold for track {t.Number}");
            }

            return new ExpectedTrack(
                t.Number, t.Type, t.File, t.FileOffset, t.Size, t.Postgap, t.Indices.ToArray(), t.Pregap, t.ByteOffset, t.Length);
        }).ToArray();
    }

    private static TrackBuilder Last(List<TrackBuilder> tracks, string line) =>
        tracks.Count > 0 ? tracks[^1] : throw new InvalidDataException($"gold line before any track: {line}");
}
