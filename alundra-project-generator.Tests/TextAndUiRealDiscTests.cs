using System.Security.Cryptography;
using System.Text;
using AlundraCasaEngineProjectConverter.Readers;
using AlundraCasaEngineProjectConverter.Writers;
using AlundraExtraction;
using Xunit;

namespace AlundraProjectGenerator.Tests;

/// <summary>
/// Plan task T4.1b (P8), opt-in like the end-to-end test: the French disc is loaded (DefaultExtraction.Load), the text and
/// interface family is computed from the analyser objects (TextAndUiData), and the project files it is written to without
/// further processing are hashed and compared with the reference manifest (project A, made by the old chain): the 19 PNGs
/// of UI/Textures that come from this family and Data/balance.json. It fails, never skips, when a variable or file is missing.
/// The files the converter code derives from the family (font3.fnt, the wind sprites, the boxes, the Etc yarn) are covered by
/// the end-to-end test, which compares the whole project.
/// </summary>
[Trait("Category", "Generator")]
public class TextAndUiRealDiscTests
{
    [Fact]
    public void Family_files_written_from_the_analyser_objects_equal_project_A_byte_for_byte()
    {
        var imagePath = RequireFile(GeneratorEndToEndTests.ImageVariable, "the French disc image (.cue)");
        var referencePath = RequireFile(GeneratorEndToEndTests.ReferenceManifestVariable, "the reference manifest (manifest.py format)");
        var reference = new Dictionary<string, string>(StringComparer.Ordinal);
        foreach (var line in File.ReadLines(referencePath, Encoding.UTF8).Where(line => line.Length > 0))
        {
            var separator = line.IndexOf("  ", StringComparison.Ordinal);
            Assert.True(separator > 0, $"Malformed manifest line in \"{referencePath}\": \"{line}\".");
            reference[line[(separator + 2)..]] = line[..separator];
        }

        var disc = FrenchDisc.Read(imagePath);
        Assert.True(disc.IsAccepted, disc.Message);
        var files = disc.Files!;
        var context = DefaultExtraction.Load(new DefaultExtractionInputs(
            files.DatasBin, files.BalanceBin, "BALANCE.BIN", files.SoundBin, files.EtcResR, "ETC_RES.R",
            files.AlunCdExe, files.ClosingExe, files.Font3Tim, files.WindCl, files.WindTx));
        using var data = TextAndUiData.Create(context);

        // The measured shape of the family (mapping.md, section 4, and T0.2).
        Assert.Equal(256, data.Font3Records.Count);
        Assert.Equal(277, data.WindTiles.Count);
        Assert.Equal(916, data.EtcStrings.Count);
        Assert.Equal(562, data.EtcStrings.Values.Count(value => value is null));
        Assert.Equal(3, data.MemoryCardPngs.Count);
        Assert.Equal(13, data.ClosingPngs.Count);

        var produced = new Dictionary<string, byte[]>(StringComparer.Ordinal)
        {
            ["UI/Textures/font3.png"] = data.Font3Png,
            ["UI/Textures/wind.png"] = data.WindPng,
            ["UI/Textures/loading_screen.png"] = data.LoadingScreenPng,
            ["Data/balance.json"] = UiWriter.SerializeBalance(data.Balance),
        };
        foreach (var png in data.MemoryCardPngs.Concat(data.ClosingPngs))
        {
            produced["UI/Textures/" + png.FileName] = png.Bytes;
        }

        var differences = new List<string>();
        foreach (var (path, bytes) in produced.OrderBy(pair => pair.Key, StringComparer.Ordinal))
        {
            if (!reference.TryGetValue(path, out var expected))
            {
                differences.Add("NOT IN REFERENCE " + path);
            }
            else if (Convert.ToHexString(SHA1.HashData(bytes)).ToLowerInvariant() != expected)
            {
                differences.Add("CHANGED " + path);
            }
        }

        Assert.True(
            differences.Count == 0,
            $"{differences.Count} family file(s) differ from the reference manifest:{Environment.NewLine}" +
            string.Join(Environment.NewLine, differences));
        Assert.Equal(20, produced.Count); // font3, wind, loading screen, balance, 3 memory card frames, 13 closing images
    }

    private static string RequireFile(string variable, string what)
    {
        var value = Environment.GetEnvironmentVariable(variable);
        if (string.IsNullOrWhiteSpace(value))
        {
            Assert.Fail($"The environment variable {variable} is not set; set it to {what}.");
        }

        if (!File.Exists(value))
        {
            Assert.Fail($"{variable} names \"{value}\", which does not exist ({what}).");
        }

        return value;
    }
}
