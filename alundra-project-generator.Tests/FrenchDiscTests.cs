using System.Security.Cryptography;
using System.Text;
using Xunit;

namespace AlundraProjectGenerator.Tests;

public class FrenchDiscTests
{
    private const string Boot = @"cdrom:\SLES_011.98;1";

    private static readonly DiscFileRole[] Roles = Enum.GetValues<DiscFileRole>();

    private static readonly string[] Paths =
    [
        "DATA/DATAS.BIN", "DATA/BALANCE.BIN", "DATA/SOUND.BIN", "DATA/ETC_RES.R", "ALUN_CD.EXE",
        "CLOSING.EXE", "TAKI/SCREEN/FONT3.TIM", "TAKI/SCREEN/WIND.CL", "TAKI/SCREEN/WIND.TX",
    ];

    /// <summary>Synthetic content of the nine files, each different (index and length distinguish them).</summary>
    private static Dictionary<string, byte[]> SyntheticFiles()
    {
        Dictionary<string, byte[]> files = new();
        for (int i = 0; i < Paths.Length; i++)
        {
            byte[] data = new byte[10 + i];
            Array.Fill(data, (byte)(i + 1));
            files[Paths[i]] = data;
        }

        return files;
    }

    private static DiscReference ReferenceOf(Dictionary<string, byte[]> files, string boot = Boot) =>
        new(boot, Paths.Select((p, i) => new DiscFileReference(Roles[i], p,
            Convert.ToHexString(SHA1.HashData(files[p])).ToLowerInvariant())).ToList());

    private static byte[] Cnf(string text) => Encoding.ASCII.GetBytes(text);

    private static Func<string, byte[]?> Disc(string? cnf, Dictionary<string, byte[]> files) => path =>
    {
        if (path == "SYSTEM.CNF")
        {
            return cnf is null ? null : Cnf(cnf);
        }

        return files.TryGetValue(path, out byte[]? data) ? data : null;
    };

    private const string Standard = "BOOT = cdrom:\\SLES_011.98;1\r\nTCB = 4\r\nEVENT = 16\r\nSTACK = 801FFFF0\r\n";

    [Theory]
    [InlineData("BOOT = cdrom:\\SLES_011.98;1\r\nTCB = 4\r\n")]
    [InlineData("BOOT=cdrom:\\SLES_011.98;1\r\n")]
    [InlineData("boot = cdrom:\\SLES_011.98;1\n")]
    [InlineData("Boot   =   cdrom:\\SLES_011.98;1   \n")]
    [InlineData("TCB = 4\nEVENT = 16\nBOOT = cdrom:\\SLES_011.98;1\nSTACK = 801FFFF0\n")]
    [InlineData("\r\n  BOOT = cdrom:\\SLES_011.98;1")]
    public void ParseBoot_reads_the_value_whatever_the_spacing_case_and_line_ends(string cnf)
    {
        Assert.Equal(Boot, FrenchDisc.ParseBoot(Cnf(cnf)));
    }

    [Theory]
    [InlineData("")]
    [InlineData("TCB = 4\r\nEVENT = 16\r\n")]
    [InlineData("NOBOOT = x\r\n")]
    [InlineData("BOOT2 = cdrom:\\SLES_011.98;1\r\n")]
    public void ParseBoot_returns_null_without_a_BOOT_line(string cnf)
    {
        Assert.Null(FrenchDisc.ParseBoot(Cnf(cnf)));
    }

    [Fact]
    public void Identify_accepts_the_reference_disc_and_keeps_the_bytes_of_each_file()
    {
        var files = SyntheticFiles();

        DiscIdentification result = FrenchDisc.Identify(Disc(Standard, files), ReferenceOf(files));

        Assert.True(result.IsAccepted);
        Assert.Null(result.Message);
        FrenchDiscFiles f = result.Files!;
        Assert.Equal(Boot, f.Boot);
        Assert.Equal(files["DATA/DATAS.BIN"], f.DatasBin);
        Assert.Equal(files["DATA/BALANCE.BIN"], f.BalanceBin);
        Assert.Equal(files["DATA/SOUND.BIN"], f.SoundBin);
        Assert.Equal(files["DATA/ETC_RES.R"], f.EtcResR);
        Assert.Equal(files["ALUN_CD.EXE"], f.AlunCdExe);
        Assert.Equal(files["CLOSING.EXE"], f.ClosingExe);
        Assert.Equal(files["TAKI/SCREEN/FONT3.TIM"], f.Font3Tim);
        Assert.Equal(files["TAKI/SCREEN/WIND.CL"], f.WindCl);
        Assert.Equal(files["TAKI/SCREEN/WIND.TX"], f.WindTx);
    }

    [Fact]
    public void Identify_refuses_a_disc_without_SYSTEM_CNF()
    {
        var files = SyntheticFiles();

        DiscIdentification result = FrenchDisc.Identify(Disc(null, files), ReferenceOf(files));

        Assert.False(result.IsAccepted);
        Assert.Equal(
            @"SYSTEM.CNF not found: this is not a PlayStation game disc with a SYSTEM.CNF; only the French Alundra disc (BOOT cdrom:\SLES_011.98;1) is supported.",
            result.Message);
    }

    [Fact]
    public void Identify_refuses_a_SYSTEM_CNF_without_BOOT()
    {
        var files = SyntheticFiles();

        DiscIdentification result = FrenchDisc.Identify(Disc("TCB = 4\r\n", files), ReferenceOf(files));

        Assert.False(result.IsAccepted);
        Assert.Equal(
            @"SYSTEM.CNF has no BOOT line; only the French Alundra disc (BOOT cdrom:\SLES_011.98;1) is supported.",
            result.Message);
    }

    [Fact]
    public void Identify_refuses_another_BOOT_naming_the_found_and_the_expected_values()
    {
        var files = SyntheticFiles();

        DiscIdentification result = FrenchDisc.Identify(
            Disc("BOOT = cdrom:\\SLES_012.58;1\r\n", files), ReferenceOf(files));

        Assert.False(result.IsAccepted);
        Assert.Equal(
            @"Unsupported disc: BOOT is 'cdrom:\SLES_012.58;1' but 'cdrom:\SLES_011.98;1' is expected; only the French Alundra disc is supported.",
            result.Message);
    }

    [Fact]
    public void Identify_compares_the_BOOT_value_exactly()
    {
        var files = SyntheticFiles();

        DiscIdentification result = FrenchDisc.Identify(
            Disc("BOOT = cdrom:\\sles_011.98;1\r\n", files), ReferenceOf(files));

        Assert.False(result.IsAccepted);
        Assert.Contains("BOOT is 'cdrom:\\sles_011.98;1'", result.Message);
    }

    [Theory]
    [MemberData(nameof(EachPath))]
    public void Identify_refuses_a_missing_file_naming_it(string missing)
    {
        var files = SyntheticFiles();
        DiscReference reference = ReferenceOf(files);
        files.Remove(missing);

        DiscIdentification result = FrenchDisc.Identify(Disc(Standard, files), reference);

        Assert.False(result.IsAccepted);
        Assert.Equal($"Required file '{missing}' is not on the disc.", result.Message);
    }

    [Theory]
    [MemberData(nameof(EachPath))]
    public void Identify_refuses_a_file_with_another_SHA1_naming_it_and_both_hashes(string altered)
    {
        var files = SyntheticFiles();
        DiscReference reference = ReferenceOf(files);
        string expected = Convert.ToHexString(SHA1.HashData(files[altered])).ToLowerInvariant();
        files[altered] = [.. files[altered], 0];
        string found = Convert.ToHexString(SHA1.HashData(files[altered])).ToLowerInvariant();

        DiscIdentification result = FrenchDisc.Identify(Disc(Standard, files), reference);

        Assert.False(result.IsAccepted);
        Assert.Equal(
            $"File '{altered}' is not the French original: SHA-1 is {found} but {expected} is expected.",
            result.Message);
    }

    [Fact]
    public void Identify_reports_the_first_problem_in_the_fixed_file_order()
    {
        var files = SyntheticFiles();
        DiscReference reference = ReferenceOf(files);
        files.Remove("CLOSING.EXE");
        files["DATA/SOUND.BIN"] = [9];

        DiscIdentification result = FrenchDisc.Identify(Disc(Standard, files), reference);

        Assert.StartsWith("File 'DATA/SOUND.BIN' is not the French original", result.Message);
    }

    [Fact]
    public void Identify_messages_are_one_line()
    {
        var files = SyntheticFiles();
        DiscReference reference = ReferenceOf(files);

        foreach (DiscIdentification r in new[]
                 {
                     FrenchDisc.Identify(Disc(null, files), reference),
                     FrenchDisc.Identify(Disc("TCB = 4\r\n", files), reference),
                     FrenchDisc.Identify(Disc("BOOT = x\r\n", files), reference),
                 })
        {
            Assert.DoesNotContain('\n', r.Message);
        }
    }

    [Fact]
    public void The_default_reference_is_the_French_one()
    {
        DiscReference r = DiscReference.French;

        Assert.Equal(Boot, r.Boot);
        Assert.Equal(9, r.Files.Count);
        Assert.Equal(Roles, r.Files.Select(f => f.Role));
        Assert.All(r.Files, f => Assert.Matches("^[0-9a-f]{40}$", f.Sha1));
    }

    [Fact]
    public void A_reference_missing_a_role_is_rejected()
    {
        var files = SyntheticFiles();
        DiscReference full = ReferenceOf(files);

        Assert.Throws<ArgumentException>(() => new DiscReference(Boot, full.Files.Skip(1).ToList()));
    }

    [Fact]
    public void Read_refuses_a_file_that_is_not_a_disc_image_instead_of_throwing()
    {
        string path = Path.Combine(Path.GetTempPath(), "fr-disc-test-" + Guid.NewGuid().ToString("N") + ".iso");
        File.WriteAllBytes(path, new byte[100]);
        try
        {
            DiscIdentification result = FrenchDisc.Read(path);

            Assert.False(result.IsAccepted);
            Assert.StartsWith("Cannot read the disc image: ", result.Message);
        }
        finally
        {
            File.Delete(path);
        }
    }

    public static IEnumerable<object[]> EachPath() => Paths.Select(p => new object[] { p });
}
