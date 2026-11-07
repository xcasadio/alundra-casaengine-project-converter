using System.Security.Cryptography;
using System.Text;
using AlundraCasaEngineProjectConverter.Readers;
using AlundraExtraction;
using AlundraEngine.Sound;
using Xunit;

namespace AlundraProjectGenerator.Tests;

/// <summary>
/// Plan task T5.1b (P8), opt-in like the end-to-end test: the French disc is loaded (DefaultExtraction.Load), the audio family
/// is computed from the analyser objects (AudioData.Create: sound effects, then the 45-track music render, PAL tick profile),
/// and the WAV files the writer puts in the project (Sounds/*.wav, Musics/*.wav, byte for byte the encoders' output) are hashed
/// and compared with the reference manifest (project A, made by the old chain). It fails, never skips, when a variable or file
/// is missing. The two project manifests (bgm-manifest.json, sfx-manifest.json) are covered by the end-to-end test, which
/// compares the whole project.
/// </summary>
[Trait("Category", "Generator")]
public class AudioRealDiscTests
{
    [Fact]
    public void Audio_files_written_from_the_analyser_objects_equal_project_A_byte_for_byte()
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

        var stopwatch = System.Diagnostics.Stopwatch.StartNew();
        var audio = AudioData.Create(context, SequencerTickProfile.PalBinary, _ => { });
        stopwatch.Stop();

        // The measured shape of the family (mapping.md, section 4, and T0.2).
        Assert.Equal(45, audio.BgmTracks.Count);
        Assert.Equal(961, audio.Sfx.Records.Count);
        Assert.Equal(91, audio.Sfx.Records.Values.Count(record => record.SkipReason != null));
        Assert.Equal(996, audio.Sfx.Tones.Count);

        var differences = new List<string>();
        var compared = 0;
        void Compare(string projectPath, byte[] bytes)
        {
            compared++;
            if (!reference.TryGetValue(projectPath, out var expected))
            {
                differences.Add("NOT IN REFERENCE " + projectPath);
            }
            else if (Convert.ToHexString(SHA1.HashData(bytes)).ToLowerInvariant() != expected)
            {
                differences.Add("CHANGED " + projectPath);
            }
        }

        foreach (var track in audio.BgmTracks)
        {
            Compare("Musics/" + track.FileName, AudioData.EncodeBgmWav(track));
        }

        foreach (var tone in audio.Sfx.Tones)
        {
            Compare("Sounds/" + tone.FileName, AudioData.EncodeSfxWav(tone));
        }

        Assert.True(
            differences.Count == 0,
            $"{differences.Count} audio file(s) differ from the reference manifest:{Environment.NewLine}" +
            string.Join(Environment.NewLine, differences.Take(20)));
        Assert.Equal(1041, compared); // 45 music + 996 sound-effect WAVs (Audio.WavCopied of project A)
        Console.WriteLine($"AudioRealDiscTests: audio computed and compared in {stopwatch.Elapsed.TotalSeconds:F1} s (computation only: see the run log for the total).");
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
