using System.Security.Cryptography;
using System.Text.Json;
using Xunit;

namespace AlundraProjectGenerator.Tests;

/// <summary>Resolves image identifiers to paths through the JSON file named by PSXDISCIMAGE_REALDISC_PATHS (same convention as PsxDiscImage.Tests).</summary>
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
                        "Set it to the JSON file mapping image ids to paths, e.g. PsxDiscImage.Tests/TestData/real-disc-paths.example.json.");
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
        if (!File.Exists(path))
        {
            Assert.Fail($"The path of \"{id}\" in \"{file}\" does not exist: \"{path}\".");
        }

        return path;
    }
}

/// <summary>The nine local images of plan task T3.2: the French one is accepted, the eight others refused.</summary>
[Trait("Category", "RealDisc")]
public class FrenchDiscRealDiscTests
{
    private static readonly Lazy<DiscIdentification> French =
        new(() => FrenchDisc.Read(RealDiscPaths.Resolve("alundra-fr")));

    [Fact]
    public void The_French_disc_is_accepted_and_its_nine_files_hash_to_the_reference()
    {
        DiscIdentification result = French.Value;

        Assert.True(result.IsAccepted, result.Message);
        FrenchDiscFiles f = result.Files!;
        Assert.Equal(DiscReference.French.Boot, f.Boot);
        Dictionary<DiscFileRole, byte[]> bytes = new()
        {
            [DiscFileRole.DatasBin] = f.DatasBin,
            [DiscFileRole.BalanceBin] = f.BalanceBin,
            [DiscFileRole.SoundBin] = f.SoundBin,
            [DiscFileRole.EtcResR] = f.EtcResR,
            [DiscFileRole.AlunCdExe] = f.AlunCdExe,
            [DiscFileRole.ClosingExe] = f.ClosingExe,
            [DiscFileRole.Font3Tim] = f.Font3Tim,
            [DiscFileRole.WindCl] = f.WindCl,
            [DiscFileRole.WindTx] = f.WindTx,
        };
        foreach (DiscFileReference expected in DiscReference.French.Files)
        {
            Assert.Equal(expected.Sha1, Convert.ToHexString(SHA1.HashData(bytes[expected.Role])).ToLowerInvariant());
        }

        Assert.Equal(109103104, f.DatasBin.Length);
        Assert.Equal(12185600, f.SoundBin.Length);
    }

    [Theory]
    [InlineData("alundra-es", @"BOOT is 'cdrom:\SLES_012.58;1'")]
    [InlineData("alundra-jp", @"BOOT is 'cdrom:\SCPS_100.35;1'")]
    [InlineData("alundra-us-v11", @"BOOT is 'cdrom:\SLUS_005.53;1'")]
    [InlineData("alundra-v11", @"BOOT is 'cdrom:\SLUS_005.53;1'")]
    [InlineData("ff7-us-d1", @"BOOT is 'cdrom:\SCUS_941.63;1'")]
    [InlineData("pe-us-d1", @"BOOT is 'cdrom:\SLUS_006.62;1'")]
    [InlineData("psx-runtime-44", "SYSTEM.CNF not found")]
    [InlineData("psx-tools-35", "SYSTEM.CNF not found")]
    public void The_other_discs_are_refused_with_the_expected_message(string id, string expectedPart)
    {
        DiscIdentification result = FrenchDisc.Read(RealDiscPaths.Resolve(id));

        Assert.False(result.IsAccepted);
        Assert.Contains(expectedPart, result.Message);
        if (expectedPart.StartsWith("BOOT is", StringComparison.Ordinal))
        {
            Assert.Contains(@"but 'cdrom:\SLES_011.98;1' is expected", result.Message);
        }
    }
}
