using System.Security.Cryptography;
using System.Text.Json;
using PsxDiscImage.Images;
using PsxDiscImage.Iso9660;
using PsxDiscImage.Sectors;
using Xunit;

namespace PsxDiscImage.Tests.RealDisc;

internal static class FileFacts
{
    public static string Hex(byte[] hash) => Convert.ToHexString(hash).ToLowerInvariant();

    public static string Sha1(Stream stream) => Hex(SHA1.HashData(stream));

    /// <summary>Oracle entry of a file, matched to the library entry by path, version and LBA.</summary>
    public static IEnumerable<(JsonElement Oracle, IsoEntry? Entry)> Pair(JsonElement iso, Iso9660FileSystem fs)
    {
        Dictionary<string, IsoEntry> byKey = new(StringComparer.Ordinal);
        foreach (IsoEntry e in fs.Files)
        {
            byKey[$"{e.Path}|{e.Version?.ToString() ?? "-"}|{e.Lba}"] = e;
        }

        foreach (JsonElement o in iso.GetProperty("files").EnumerateArray())
        {
            string? version = o.GetProperty("version").ValueKind == JsonValueKind.Null ? "-" : o.Long("version").ToString();
            byKey.TryGetValue($"{o.GetProperty("path").GetString()}|{version}|{o.Long("lba")}", out IsoEntry? entry);
            yield return (o, entry);
        }
    }

    /// <summary>The six classification counts and the MSF mismatches of the oracle for a file or a whole track.</summary>
    public static void CompareCounts(Mismatches m, string where, JsonElement oracle, int[] counts, int msf)
    {
        m.Eq($"{where} no_sync", oracle.Long("no_sync"), counts[(int)SectorKind.NoSync]);
        m.Eq($"{where} mode1", oracle.Long("mode1"), counts[(int)SectorKind.Mode1]);
        m.Eq($"{where} mode2_form1", oracle.Long("mode2_form1"), counts[(int)SectorKind.Mode2Form1]);
        m.Eq($"{where} mode2_form2", oracle.Long("mode2_form2"), counts[(int)SectorKind.Mode2Form2]);
        m.Eq($"{where} mode2_undetermined", oracle.Long("mode2_undetermined"), counts[(int)SectorKind.Mode2FormUndetermined]);
        m.Eq($"{where} unknown_mode", oracle.Long("unknown_mode"), counts[(int)SectorKind.UnknownMode]);
        m.Eq($"{where} header_msf_mismatch", oracle.Long("header_msf_mismatch"), msf);
    }

    public static int[] Count(Iso9660FileSystem fs, IsoEntry entry, out int msf)
    {
        int[] counts = new int[Enum.GetValues<SectorKind>().Length];
        msf = 0;
        foreach (IsoFileSector s in fs.EnumerateSectors(entry))
        {
            counts[(int)s.Info.Kind]++;
            if (s.Info.HeaderMsfMismatch)
            {
                msf++;
            }
        }

        return counts;
    }
}

/// <summary>Every file of every real image: classification counts and stream hashes against the oracle.</summary>
[Trait("Category", "RealDisc")]
public class RealDiscFileTests
{
    public static IEnumerable<object[]> Ids() => RealDiscOracle.ImageIds();

    [Theory]
    [MemberData(nameof(Ids))]
    public void Every_File_Has_The_Oracle_Counts_And_Hashes(string id)
    {
        JsonElement iso = RealDiscOracle.Image(id).GetProperty("iso9660");
        using DiscImage image = DiscImage.Open(RealDiscPaths.Resolve(id));
        Iso9660FileSystem fs = Iso9660FileSystem.Read(image);
        Mismatches m = new();

        foreach ((JsonElement o, IsoEntry? entry) in FileFacts.Pair(iso, fs))
        {
            string path = o.GetProperty("path").GetString()!;
            string w = $"{id}: file \"{path}\"";
            if (entry is null)
            {
                m.Add($"{w}: not found in the library file list (the file-system test names the details)");
                continue;
            }

            if (o.GetProperty("user_sha1").ValueKind == JsonValueKind.Null)
            {
                // The oracle recorded a reason: the extent lies outside the data track (the CDDA .DA files of the
                // Programmer Tools discs, whose extents are in the audio tracks). The oracle has no sector counts for
                // them (classification of the audio tracks is not defined there), so only the library behaviour is
                // checked: reading the user data must throw an IOException.
                try
                {
                    using Stream s = fs.OpenUserData(entry);
                    FileFacts.Sha1(s);
                    m.Add($"{w}: oracle says the user data cannot be read ({o.GetProperty("user_sha1_error").GetString()}), " +
                          "but the library stream read to the end without an IOException");
                }
                catch (IOException)
                {
                }

                continue;
            }

            int[] counts = FileFacts.Count(fs, entry, out int msf);
            FileFacts.CompareCounts(m, $"{w} classification", o, counts, msf);

            using (Stream user = fs.OpenUserData(entry))
            {
                m.Eq($"{w} user stream length", entry.Size, user.Length);
                m.Eq($"{w} user_sha1", o.GetProperty("user_sha1").GetString(), FileFacts.Sha1(user));
            }

            // raw_sha1 is null only where user_sha1 is null (the audio-track extents handled above); there the raw
            // stream is not compared because the oracle hashes nothing outside the data track.
            if (o.GetProperty("raw_sha1").ValueKind != JsonValueKind.Null)
            {
                using Stream raw = fs.OpenRawSectors(entry);
                m.Eq($"{w} raw stream length", (long)entry.SectorCount * SectorSizes.Raw, raw.Length);
                m.Eq($"{w} raw_sha1", o.GetProperty("raw_sha1").GetString(), FileFacts.Sha1(raw));
            }
        }

        m.AssertNone();
    }
}

/// <summary>The France image (acceptance criterion): extracted folder, Form 2 files, no Form 1 failure.</summary>
[Trait("Category", "RealDisc")]
public class RealDiscFranceTests
{
    private const string Id = "alundra-fr";
    private const string ExtractedId = "alundra-fr-extracted";

    private static readonly string[] Form2Files =
    [
        "/ARAN_XA.XA", "/ENDING.XA", "/MOVIE/ARAN_END.MOV", "/MOVIE/ARAN_OP.MOV", "/MOVIE/EURO_OP.MOV", "/MOVIE/MATRIX.MOV",
    ];

    [Fact]
    public void The_Twenty_Files_Equal_The_Extracted_Folder()
    {
        string folder = RealDiscPaths.Resolve(ExtractedId);
        using DiscImage image = DiscImage.Open(RealDiscPaths.Resolve(Id));
        Iso9660FileSystem fs = Iso9660FileSystem.Read(image);
        Mismatches m = new();

        IsoEntry[] files = fs.Files.ToArray();
        m.Eq($"{Id}: file count", 20, files.Length);
        Dictionary<string, string> onDisk = new(StringComparer.OrdinalIgnoreCase);
        foreach (string full in Directory.EnumerateFiles(folder, "*", SearchOption.AllDirectories))
        {
            onDisk["/" + Path.GetRelativePath(folder, full).Replace('\\', '/')] = full;
        }

        // The folder also holds by-products of the extractor (PNG, JSON, .idx, .STR): only the 20 ISO files are compared.
        foreach (IsoEntry e in files)
        {
            string w = $"{Id}: file \"{e.Path}\" against {ExtractedId}";
            if (!onDisk.TryGetValue(e.Path, out string? full))
            {
                m.Add($"{w}: no such file in the folder");
                continue;
            }

            using FileStream expected = File.OpenRead(full);
            using Stream actual = fs.OpenUserData(e);
            m.Eq($"{w} length", expected.Length, actual.Length);
            m.Eq($"{w} bytes (SHA-1)", FileFacts.Sha1(expected), FileFacts.Sha1(actual));
        }

        m.AssertNone();
    }

    [Fact]
    public void The_Six_Form2_Files_Are_Read_Whole_As_Raw_Sectors_With_The_Oracle_Counts()
    {
        JsonElement iso = RealDiscOracle.Image(Id).GetProperty("iso9660");
        using DiscImage image = DiscImage.Open(RealDiscPaths.Resolve(Id));
        Iso9660FileSystem fs = Iso9660FileSystem.Read(image);
        Mismatches m = new();

        List<string> withForm2 = new();
        byte[] sector = new byte[SectorSizes.Raw];
        foreach ((JsonElement o, IsoEntry? entry) in FileFacts.Pair(iso, fs))
        {
            string path = o.GetProperty("path").GetString()!;
            if (o.Long("mode2_form2") > 0)
            {
                withForm2.Add(path);
            }

            if (!Form2Files.Contains(path))
            {
                continue;
            }

            string w = $"{Id}: file \"{path}\"";
            if (entry is null)
            {
                m.Add($"{w}: not found in the library file list");
                continue;
            }

            // Read the whole file as raw sectors and classify each sector of the stream itself.
            int[] counts = new int[Enum.GetValues<SectorKind>().Length];
            int msf = 0;
            long total = 0;
            using (Stream raw = fs.OpenRawSectors(entry))
            {
                m.Eq($"{w} raw stream length", (long)entry.SectorCount * SectorSizes.Raw, raw.Length);
                int read;
                int lba = fs.ImageLba(entry.Lba);
                while ((read = raw.Read(sector, 0, sector.Length)) == sector.Length)
                {
                    SectorInfo info = RawSector.Classify(sector, lba++);
                    counts[(int)info.Kind]++;
                    msf += info.HeaderMsfMismatch ? 1 : 0;
                    total += read;
                }

                total += read;
            }

            m.Eq($"{w} raw bytes read", (long)entry.SectorCount * SectorSizes.Raw, total);
            FileFacts.CompareCounts(m, $"{w} raw-stream classification", o, counts, msf);
            m.Eq($"{w} Form 2 sectors present", 1, counts[(int)SectorKind.Mode2Form2] > 0 ? 1 : 0);
            int[] viaEnumeration = FileFacts.Count(fs, entry, out int msf2);
            FileFacts.CompareCounts(m, $"{w} EnumerateSectors classification", o, viaEnumeration, msf2);
        }

        withForm2.Sort(StringComparer.Ordinal);
        m.Eq($"{Id}: files with Form 2 sectors", string.Join(",", Form2Files.OrderBy(x => x, StringComparer.Ordinal)),
            string.Join(",", withForm2));
        m.AssertNone();
    }

    [Fact]
    public void No_Form1_Sector_Fails_The_Edc_Or_Ecc_Check()
    {
        TrackScan s = TrackScan.Of(Id);
        Assert.True(s.Form1 > 0, $"{Id}: no Form 1 sector was seen at all");
        Mismatches m = new();
        m.Eq($"{Id}: Form 1 sectors with a bad EDC", 0, s.Form1EdcBad);
        m.Eq($"{Id}: Form 1 sectors with a bad ECC", 0, s.EccBad);
        m.Eq($"{Id}: Form 1 sectors with EDC good", s.Form1, s.Form1EdcGood);
        m.Eq($"{Id}: Form 1 sectors with ECC good", s.Form1, s.EccGood);
        m.AssertNone();
    }
}
