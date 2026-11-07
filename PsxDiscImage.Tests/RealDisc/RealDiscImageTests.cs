using System.Text.Json;
using PsxDiscImage.Images;
using PsxDiscImage.Iso9660;
using Xunit;

namespace PsxDiscImage.Tests.RealDisc;

/// <summary>Layout and data-track facts of every real image against the Python oracle (plan T5.2, P5, P9).</summary>
[Trait("Category", "RealDisc")]
public class RealDiscLayoutTests
{
    public static IEnumerable<object[]> Ids() => RealDiscOracle.ImageIds();

    [Theory]
    [MemberData(nameof(Ids))]
    public void Total_Sectors_And_Track_Table_Equal_The_Oracle(string id)
    {
        JsonElement oracle = RealDiscOracle.Image(id);
        using DiscImage image = DiscImage.Open(RealDiscPaths.Resolve(id));
        Mismatches m = new();

        m.Eq($"{id}: total sectors (layout_total_sectors)", oracle.Long("layout_total_sectors"), image.TotalSectors);
        JsonElement[] tracks = oracle.GetProperty("tracks").EnumerateArray().ToArray();
        JsonElement[] files = oracle.GetProperty("image_files").EnumerateArray().ToArray();
        m.Eq($"{id}: track count", tracks.Length, image.Tracks.Count);
        for (int i = 0; i < Math.Min(tracks.Length, image.Tracks.Count); i++)
        {
            JsonElement t = tracks[i];
            DiscTrack lib = image.Tracks[i];
            string w = $"{id}: track[{i}] (number {t.Long("number")})";
            m.Eq($"{w} number", t.Long("number"), lib.Number);
            m.Eq($"{w} mode", t.GetProperty("mode").GetString(), RealDiscNames.Mode(lib.Mode));
            m.Eq($"{w} index 00 sector", t.Long("index0"), lib.PregapStartLba);
            m.Eq($"{w} index 01 sector", t.Long("index1"), lib.StartLba);
            m.Eq($"{w} length", t.Long("length"), lib.Length);
            m.Eq($"{w} stored sector size", t.Long("stored_sector_size"), lib.SectorSize);
            m.Eq($"{w} pregap stored", t.GetProperty("pregap_stored").GetBoolean() ? 1 : 0, lib.PregapStored ? 1 : 0);
            int fileIndex = (int)t.Long("file");
            string expectedFile = fileIndex < files.Length ? files[fileIndex].GetProperty("name").GetString()! : "<no such file>";
            m.Eq($"{w} image file name", expectedFile, Path.GetFileName(lib.FilePath));
        }

        m.AssertNone();
    }
}

/// <summary>Per-sector classification and EDC/ECC counts over the data track against the oracle (equality, not zero).</summary>
[Trait("Category", "RealDisc")]
public class RealDiscSectorCountTests
{
    public static IEnumerable<object[]> Ids() => RealDiscOracle.ImageIds();

    [Theory]
    [MemberData(nameof(Ids))]
    public void Data_Track_Classification_And_Edc_Ecc_Counts_Equal_The_Oracle(string id)
    {
        JsonElement oracle = RealDiscOracle.Image(id);
        JsonElement data = oracle.GetProperty("data_track");
        JsonElement cls = data.GetProperty("classification");
        JsonElement check = data.GetProperty("check");
        TrackScan s = TrackScan.Of(id);
        Mismatches m = new();
        string w = $"{id}: data_track";

        m.Eq($"{w}.sectors (classified total)", data.Long("sectors"),
            s.NoSync + s.UnknownMode + s.Mode1 + s.Undetermined + s.Form1 + s.Form2);
        m.Eq($"{w}.classification.no_sync", cls.Long("no_sync"), s.NoSync);
        m.Eq($"{w}.classification.unknown_mode", cls.Long("unknown_mode"), s.UnknownMode);
        m.Eq($"{w}.classification.mode1", cls.Long("mode1"), s.Mode1);
        m.Eq($"{w}.classification.mode2_undetermined", cls.Long("mode2_undetermined"), s.Undetermined);
        m.Eq($"{w}.classification.mode2_form1", cls.Long("mode2_form1"), s.Form1);
        m.Eq($"{w}.classification.mode2_form2", cls.Long("mode2_form2"), s.Form2);
        m.Eq($"{w}.classification.header_msf_mismatch", cls.Long("header_msf_mismatch"), s.MsfMismatch);

        JsonElement f1 = check.GetProperty("form1");
        m.Eq($"{w}.check.form1.edc.good", f1.GetProperty("edc").Long("good"), s.Form1EdcGood);
        m.Eq($"{w}.check.form1.edc.bad", f1.GetProperty("edc").Long("bad"), s.Form1EdcBad);
        m.Eq($"{w}.check.form1.edc.absent", f1.GetProperty("edc").Long("absent"), s.Form1EdcAbsent);
        m.Eq($"{w}.check.form1.ecc.good", f1.GetProperty("ecc").Long("good"), s.EccGood);
        m.Eq($"{w}.check.form1.ecc.bad", f1.GetProperty("ecc").Long("bad"), s.EccBad);
        JsonElement f2 = check.GetProperty("form2");
        m.Eq($"{w}.check.form2.edc.good", f2.GetProperty("edc").Long("good"), s.Form2EdcGood);
        m.Eq($"{w}.check.form2.edc.bad", f2.GetProperty("edc").Long("bad"), s.Form2EdcBad);
        m.Eq($"{w}.check.form2.edc.absent", f2.GetProperty("edc").Long("absent"), s.Form2EdcAbsent);
        m.Eq($"{w}.check.form2.ecc_not_applicable", f2.Long("ecc_not_applicable"), s.EccNotApplicable);
        m.Eq($"{w}.check.not_checked", check.Long("not_checked"), s.EdcNotChecked);

        JsonElement edc = check.GetProperty("edc_totals");
        m.Eq($"{w}.check.edc_totals.good", edc.Long("good"), s.EdcGood);
        m.Eq($"{w}.check.edc_totals.bad", edc.Long("bad"), s.EdcBad);
        m.Eq($"{w}.check.edc_totals.absent", edc.Long("absent"), s.EdcAbsent);
        m.Eq($"{w}.check.edc_totals.not_checked", edc.Long("not_checked"), s.EdcNotChecked);
        JsonElement ecc = check.GetProperty("ecc_totals");
        m.Eq($"{w}.check.ecc_totals.good", ecc.Long("good"), s.EccGood);
        m.Eq($"{w}.check.ecc_totals.bad", ecc.Long("bad"), s.EccBad);
        m.Eq($"{w}.check.ecc_totals.not_applicable", ecc.Long("not_applicable"), s.EccNotApplicable);
        m.Eq($"{w}.check.ecc_totals.not_checked", ecc.Long("not_checked"), s.EccNotChecked);

        m.AssertNone();
    }
}

/// <summary>The ISO 9660 volume, directories and file list of every real image against the oracle.</summary>
[Trait("Category", "RealDisc")]
public class RealDiscFileSystemTests
{
    public static IEnumerable<object[]> Ids() => RealDiscOracle.ImageIds();

    [Theory]
    [MemberData(nameof(Ids))]
    public void Volume_Directories_And_File_List_Equal_The_Oracle(string id)
    {
        JsonElement oracle = RealDiscOracle.Image(id).GetProperty("iso9660");
        Assert.True(oracle.GetProperty("error").ValueKind == JsonValueKind.Null,
            $"{id}: the oracle recorded an ISO 9660 error: {oracle.GetProperty("error")}");
        using DiscImage image = DiscImage.Open(RealDiscPaths.Resolve(id));
        Iso9660FileSystem fs = Iso9660FileSystem.Read(image);
        Mismatches m = new();

        JsonElement v = oracle.GetProperty("volume");
        m.Eq($"{id}: volume.lba", v.Long("lba"), fs.Volume.Lba);
        m.Eq($"{id}: volume.system_id", v.GetProperty("system_id").GetString(), fs.Volume.SystemIdentifier);
        m.Eq($"{id}: volume.volume_id", v.GetProperty("volume_id").GetString(), fs.Volume.VolumeIdentifier);
        m.Eq($"{id}: volume.volume_space_size", v.Long("volume_space_size"), fs.Volume.VolumeSpaceSize);
        m.Eq($"{id}: volume.block_size", v.Long("block_size"), fs.Volume.LogicalBlockSize);
        m.Eq($"{id}: volume.has_xa_marker", v.GetProperty("has_xa_marker").GetBoolean() ? 1 : 0, fs.Volume.HasXaMarker ? 1 : 0);

        Compare(m, id, "directories", oracle.GetProperty("directories").EnumerateArray().ToArray(),
            fs.Entries.Where(e => e.IsDirectory).ToArray(), hasVersion: false);
        Compare(m, id, "files", oracle.GetProperty("files").EnumerateArray().ToArray(),
            fs.Files.ToArray(), hasVersion: true);
        m.AssertNone();
    }

    private static string Key(string path, int? version, long lba) => $"{path}|{version?.ToString() ?? "-"}|{lba}";

    private static void Compare(Mismatches m, string id, string what, JsonElement[] expected, IsoEntry[] actual, bool hasVersion)
    {
        m.Eq($"{id}: {what} count", expected.Length, actual.Length);
        Dictionary<string, IsoEntry> byKey = new(StringComparer.Ordinal);
        foreach (IsoEntry e in actual)
        {
            byKey[Key(e.Path, hasVersion ? e.Version : null, e.Lba)] = e;
        }

        HashSet<string> seen = new(StringComparer.Ordinal);
        foreach (JsonElement o in expected)
        {
            string path = o.GetProperty("path").GetString()!;
            int? version = hasVersion && o.GetProperty("version").ValueKind != JsonValueKind.Null
                ? (int)o.Long("version") : null;
            string key = Key(path, version, o.Long("lba"));
            string w = $"{id}: {what} \"{path}\"";
            if (!byKey.TryGetValue(key, out IsoEntry? e))
            {
                m.Add($"{w}: oracle entry (version {version?.ToString() ?? "none"}, LBA {o.Long("lba")}) not found in the library list");
                continue;
            }

            seen.Add(key);
            m.Eq($"{w} size", o.Long("size"), e.Size);
            JsonElement xa = o.GetProperty("xa");
            if (xa.ValueKind == JsonValueKind.Null)
            {
                m.Eq($"{w} xa", "none", e.Xa.HasValue ? "present" : "none");
            }
            else if (!e.Xa.HasValue)
            {
                m.Eq($"{w} xa", "present", "none");
            }
            else
            {
                m.Eq($"{w} xa.attributes", xa.Long("attributes"), e.Xa.Value.Attributes);
                m.Eq($"{w} xa.file_number", xa.Long("file_number"), e.Xa.Value.FileNumber);
                m.Eq($"{w} xa.group", xa.Long("group"), e.Xa.Value.GroupId);
                m.Eq($"{w} xa.user", xa.Long("user"), e.Xa.Value.UserId);
            }
        }

        foreach (KeyValuePair<string, IsoEntry> kv in byKey)
        {
            if (!seen.Contains(kv.Key))
            {
                m.Add($"{id}: {what} \"{kv.Value.Path}\" (LBA {kv.Value.Lba}) is in the library list but not in the oracle");
            }
        }
    }
}
