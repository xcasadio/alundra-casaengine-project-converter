using System.Collections.Concurrent;
using System.Text.Json;
using PsxDiscImage.Cue;
using PsxDiscImage.Images;
using PsxDiscImage.Sectors;
using Xunit;

namespace PsxDiscImage.Tests.RealDisc;

/// <summary>
/// The expected facts of the real disc images, written by the independent Python oracle
/// (ai-agent/tasks/psx-disc-image/oracle_real_discs.py) into TestData/real-discs.json. Only numbers, names and hashes.
/// </summary>
internal static class RealDiscOracle
{
    public const string UnavailableId = "<oracle-unavailable>";

    private static readonly Lazy<JsonDocument> Document = new(() =>
    {
        string path = Path.Combine(AppContext.BaseDirectory, "TestData", "real-discs.json");
        if (!File.Exists(path))
        {
            throw new Xunit.Sdk.XunitException($"The oracle file \"{path}\" (TestData/real-discs.json) is missing from the test output.");
        }

        return JsonDocument.Parse(File.ReadAllBytes(path));
    });

    /// <summary>Theory data: every image id present in real-discs.json.</summary>
    public static IEnumerable<object[]> ImageIds()
    {
        List<object[]> ids = new();
        try
        {
            foreach (JsonProperty p in Document.Value.RootElement.GetProperty("images").EnumerateObject())
            {
                ids.Add([p.Name]);
            }
        }
        catch (Exception)
        {
            // Reported by the test itself, with a message, when it asks for the image.
            ids.Add([UnavailableId]);
        }

        return ids;
    }

    public static JsonElement Image(string id)
    {
        if (!Document.Value.RootElement.GetProperty("images").TryGetProperty(id, out JsonElement image))
        {
            Assert.Fail($"Image id \"{id}\" is not in the oracle file real-discs.json.");
        }

        return image;
    }

    public static JsonElement Folder(string id)
    {
        if (!Document.Value.RootElement.GetProperty("folders").TryGetProperty(id, out JsonElement folder))
        {
            Assert.Fail($"Folder id \"{id}\" is not in the oracle file real-discs.json.");
        }

        return folder;
    }
}

/// <summary>Resolves image identifiers to paths through the JSON file named by PSXDISCIMAGE_REALDISC_PATHS (plan P5).</summary>
internal static class RealDiscPaths
{
    public const string VariableName = "PSXDISCIMAGE_REALDISC_PATHS";

    /// <summary>Fails the test, naming what is missing, when the variable, the file, the id or the path is absent.</summary>
    public static string Resolve(string id)
    {
        string? file = Environment.GetEnvironmentVariable(VariableName);
        if (string.IsNullOrWhiteSpace(file))
        {
            Assert.Fail($"The environment variable {VariableName} is not set (needed for image \"{id}\"). " +
                        "Set it to the JSON file mapping image ids to paths, e.g. TestData/real-disc-paths.example.json.");
        }

        if (!File.Exists(file))
        {
            Assert.Fail($"{VariableName} names \"{file}\", which does not exist (needed for image \"{id}\").");
        }

        JsonElement root;
        try
        {
            root = JsonDocument.Parse(File.ReadAllBytes(file)).RootElement;
        }
        catch (JsonException e)
        {
            Assert.Fail($"{VariableName} names \"{file}\", which is not valid JSON: {e.Message}");
            throw;
        }

        JsonElement entry = default;
        if (root.ValueKind != JsonValueKind.Object || !root.TryGetProperty(id, out entry)
            || entry.ValueKind != JsonValueKind.String)
        {
            Assert.Fail($"The id \"{id}\" is missing from the paths file \"{file}\" ({VariableName}).");
        }

        string path = entry.GetString()!;
        if (!File.Exists(path) && !Directory.Exists(path))
        {
            Assert.Fail($"The path of \"{id}\" in \"{file}\" does not exist: \"{path}\".");
        }

        return path;
    }
}

/// <summary>Collects mismatches between the library and the oracle so that one failure lists the image, file and field.</summary>
internal sealed class Mismatches
{
    private const int MaxListed = 60;
    private readonly List<string> _list = new();

    public void Eq(string where, long expected, long actual)
    {
        if (expected != actual)
        {
            _list.Add($"{where}: oracle {expected}, library {actual}");
        }
    }

    public void Eq(string where, string? expected, string? actual)
    {
        if (!string.Equals(expected, actual, StringComparison.Ordinal))
        {
            _list.Add($"{where}: oracle {expected ?? "null"}, library {actual ?? "null"}");
        }
    }

    public void Add(string message) => _list.Add(message);

    public void AssertNone()
    {
        if (_list.Count > 0)
        {
            string shown = string.Join(Environment.NewLine, _list.Take(MaxListed));
            string more = _list.Count > MaxListed ? $"{Environment.NewLine}... and {_list.Count - MaxListed} more" : string.Empty;
            Assert.Fail($"{_list.Count} mismatch(es) between the library and the oracle:{Environment.NewLine}{shown}{more}");
        }
    }
}

/// <summary>Counts over the whole data track (track 1) of an image, from RawSector.Classify and EdcEcc.Check.</summary>
internal sealed class TrackScan
{
    public int NoSync, UnknownMode, Mode1, Undetermined, Form1, Form2, MsfMismatch;
    public int Form1EdcGood, Form1EdcBad, Form1EdcAbsent;
    public int Form2EdcGood, Form2EdcBad, Form2EdcAbsent;
    public int EccGood, EccBad, EccNotApplicable, EccNotChecked;
    public int EdcGood, EdcBad, EdcAbsent, EdcNotChecked;

    private static readonly ConcurrentDictionary<string, Lazy<TrackScan>> Cache = new();

    /// <summary>Scans the data track once per image id and test run (shared between test classes).</summary>
    public static TrackScan Of(string id) => Cache.GetOrAdd(id, key => new Lazy<TrackScan>(() => Run(key))).Value;

    private static TrackScan Run(string id)
    {
        using DiscImage image = DiscImage.Open(RealDiscPaths.Resolve(id));
        DiscTrack track = image.Tracks[0];
        TrackScan s = new();
        byte[] buffer = new byte[SectorSizes.Raw];
        for (int lba = track.PregapStartLba; lba < track.PregapStartLba + track.Length; lba++)
        {
            if (!image.ReadRawSector(lba, buffer))
            {
                throw new InvalidOperationException($"{id}: LBA {lba} of the data track is not stored.");
            }

            SectorInfo info = RawSector.Classify(buffer, lba);
            SectorCheck check = EdcEcc.Check(buffer);
            if (info.HeaderMsfMismatch)
            {
                s.MsfMismatch++;
            }

            switch (info.Kind)
            {
                case SectorKind.NoSync: s.NoSync++; break;
                case SectorKind.UnknownMode: s.UnknownMode++; break;
                case SectorKind.Mode1: s.Mode1++; break;
                case SectorKind.Mode2FormUndetermined: s.Undetermined++; break;
                case SectorKind.Mode2Form1: s.Form1++; break;
                case SectorKind.Mode2Form2: s.Form2++; break;
            }

            bool form1 = info.Kind == SectorKind.Mode2Form1;
            bool form2 = info.Kind == SectorKind.Mode2Form2;
            switch (check.Edc)
            {
                case EdcResult.Good: s.EdcGood++; if (form1) s.Form1EdcGood++; if (form2) s.Form2EdcGood++; break;
                case EdcResult.Bad: s.EdcBad++; if (form1) s.Form1EdcBad++; if (form2) s.Form2EdcBad++; break;
                case EdcResult.Absent: s.EdcAbsent++; if (form1) s.Form1EdcAbsent++; if (form2) s.Form2EdcAbsent++; break;
                default: s.EdcNotChecked++; break;
            }

            switch (check.Ecc)
            {
                case EccResult.Good: s.EccGood++; break;
                case EccResult.Bad: s.EccBad++; break;
                case EccResult.NotApplicable: s.EccNotApplicable++; break;
                default: s.EccNotChecked++; break;
            }
        }

        return s;
    }
}

internal static class RealDiscNames
{
    /// <summary>The track mode as written in a cue sheet and in the oracle.</summary>
    public static string Mode(CueTrackMode mode) => mode switch
    {
        CueTrackMode.Audio => "AUDIO",
        CueTrackMode.Mode1Cooked2048 => "MODE1/2048",
        CueTrackMode.Mode1Raw2352 => "MODE1/2352",
        CueTrackMode.Mode2Raw2352 => "MODE2/2352",
        _ => mode.ToString(),
    };

    public static long Long(this JsonElement e, string name) => e.GetProperty(name).GetInt64();
}
