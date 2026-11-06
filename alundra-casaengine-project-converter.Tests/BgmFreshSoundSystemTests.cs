using System.Globalization;
using System.Security.Cryptography;
using System.Text.Json;
using Xunit;
using Xunit.Abstractions;

namespace AlundraCasaEngineProjectConverter.Tests;

/// <summary>
/// Guards the BGM batch extraction rendered from one fresh sound system per track
/// (docs/plan-e19-opcodes.md section 1.2v, X2, D-E19-69). Before X2 every track started with what the
/// previous one left sounding (the "ding" at the start of track 25, the map 389 music), and track 44 was
/// the tail of track 43. Since docs/plan-bgm-tick-pal.md the music is rendered on the PAL tick of the binary
/// (49.761 Hz, rate 50, start(n) = floor(n * 44100 / 49.761)); the expected values are BgmPalOracle: the predicted
/// oracle docs/plan-bgm-tick-pal-annexe/oracle-pal.tsv, and the capture oracle_sha256_pal.tsv for the SHA-256 of each
/// file and the Frames of the one-shot tracks. The former guard against the X2 render of track 1
/// (Track1_StartsWithTheX2RenderByteForByte) is gone: that render is a 60 Hz render with no PAL counterpart.
/// Runs on real data-extracted content; returns early (rather than failing) when data-extracted/ or the needed annex
/// is not present next to the built test binaries - same convention as SpriteBankReaderAnimSetsTests. Each executed
/// case writes "executed" to the test output.
/// </summary>
public class BgmFreshSoundSystemTests
{
    private readonly ITestOutputHelper _output;

    public BgmFreshSoundSystemTests(ITestOutputHelper output)
    {
        _output = output;
    }

    private const int BytesPerStereoFrame = 4;
    private const int WavHeaderBytes = 44;

    // (soundIndex, first tick at which the sequence driver plays a note, start of that tick in samples), tracks 1-43.
    public static TheoryData<int, int, int> DriverFirstNoteFrames
    {
        get
        {
            var data = new TheoryData<int, int, int>();
            foreach (var note in BgmPalOracle.FirstNotes)
            {
                data.Add(note.SoundIndex, note.FirstNoteTick, note.FirstNoteSample);
            }

            return data;
        }
    }

    public static TheoryData<int> WrittenTracks
    {
        get
        {
            var data = new TheoryData<int>();
            for (var index = 1; index <= 46; index++)
            {
                if (index != 44)
                {
                    data.Add(index);
                }
            }

            return data;
        }
    }

    // T-A: the "ding" of track 25 is gone, the samples before its first note are silent (start(29) = 25700).
    [Fact]
    public void Track25_IsSilentBeforeItsFirstNote()
    {
        var bgmDirectory = FindBgmDirectory();
        if (bgmDirectory is null)
        {
            return;
        }

        _output.WriteLine("executed");
        var firstNoteSample = BgmPalOracle.FirstNotes.Single(note => note.SoundIndex == 25).FirstNoteSample;
        var samples = ReadLeadingSamples(Path.Combine(bgmDirectory, "bgm_025.wav"), firstNoteSample);
        Assert.Equal(firstNoteSample * 2, samples.Length);
        Assert.Equal(0, samples.Max(sample => Math.Abs((int)sample)));
    }

    // T-B (a): FirstAudibleFrame in bgm.json, a tick, is not before the driver's first note tick.
    [Theory]
    [MemberData(nameof(DriverFirstNoteFrames))]
    public void FirstAudibleFrame_IsNotBeforeTheDriversFirstNote(int soundIndex, int driverFirstNoteTick, int driverFirstNoteSample)
    {
        var bgmJson = FindFile("sound", "bgm.json");
        if (bgmJson is null)
        {
            return;
        }

        _output.WriteLine("executed");
        var entry = ReadEntries(bgmJson).Single(e => e.GetProperty("SoundIndex").GetInt32() == soundIndex);
        Assert.True(entry.GetProperty("FirstAudibleFrame").GetInt32() >= driverFirstNoteTick,
            $"FirstAudibleFrame {entry.GetProperty("FirstAudibleFrame").GetInt32()} is before the first note tick {driverFirstNoteTick} (sample {driverFirstNoteSample}).");
    }

    // T-B (b): every sample before the driver's first note is 0; the first note starts at start(tick) on the grid of
    // the track's own bgm.json entry.
    [Theory]
    [MemberData(nameof(DriverFirstNoteFrames))]
    public void Samples_BeforeTheDriversFirstNote_AreAllZero(int soundIndex, int driverFirstNoteTick, int driverFirstNoteSample)
    {
        var bgmJson = FindFile("sound", "bgm.json");
        var bgmDirectory = FindBgmDirectory();
        if (bgmJson is null || bgmDirectory is null)
        {
            return;
        }

        _output.WriteLine("executed");
        var entry = ReadEntries(bgmJson).Single(e => e.GetProperty("SoundIndex").GetInt32() == soundIndex);
        Assert.Equal(driverFirstNoteSample, BgmPalOracle.StartSample(driverFirstNoteTick, BgmPalOracle.ReadTickRate(entry)));
        var samples = ReadLeadingSamples(Path.Combine(bgmDirectory, $"bgm_{soundIndex:D3}.wav"), driverFirstNoteSample);
        Assert.Equal(driverFirstNoteSample * 2, samples.Length);
        Assert.Equal(0, samples.Max(sample => Math.Abs((int)sample)));
    }

    // T-C: the silent track 44 (the tail of track 43 before X2) is neither written nor listed.
    [Fact]
    public void SilentTrack44_IsNeitherWrittenNorListed()
    {
        var bgmJson = FindFile("sound", "bgm.json");
        if (bgmJson is null)
        {
            return;
        }

        _output.WriteLine("executed");
        var entries = ReadEntries(bgmJson);
        Assert.Equal(45, entries.Count);
        Assert.DoesNotContain(entries, e => e.GetProperty("SoundIndex").GetInt32() == 44);
        Assert.False(File.Exists(Path.Combine(Path.GetDirectoryName(bgmJson)!, "bgm", "bgm_044.wav")));
    }

    // T-D: the number of ticks per track: J2 for a looping track (predicted), the captured Frames for a one-shot track.
    [Theory]
    [MemberData(nameof(WrittenTracks))]
    public void Frames_PerTrack_MatchTheAnnex(int soundIndex)
    {
        var bgmJson = FindFile("sound", "bgm.json");
        if (bgmJson is null)
        {
            return;
        }

        int expectedFrames;
        var looping = BgmPalOracle.LoopingTracks.Where(track => track.SoundIndex == soundIndex).ToList();
        if (looping.Count == 1)
        {
            expectedFrames = looping[0].Frames;
        }
        else
        {
            var capture = BgmPalOracle.ReadCapture();
            if (capture is null)
            {
                return;
            }

            expectedFrames = int.Parse(BgmPalOracle.CaptureRow(capture, soundIndex)["Frames"], CultureInfo.InvariantCulture);
        }

        _output.WriteLine("executed");
        var entry = ReadEntries(bgmJson).Single(e => e.GetProperty("SoundIndex").GetInt32() == soundIndex);
        Assert.Equal(expectedFrames, entry.GetProperty("Frames").GetInt32());
    }

    // Golden theory: each of the 45 written tracks equals the captured render (oracle_sha256_pal.tsv).
    [Theory]
    [MemberData(nameof(WrittenTracks))]
    public void Track_IsByteIdenticalToTheFreshSoundSystemRender(int soundIndex)
    {
        var bgmDirectory = FindBgmDirectory();
        var capture = BgmPalOracle.ReadCapture();
        if (bgmDirectory is null || capture is null)
        {
            return;
        }

        _output.WriteLine("executed");
        var row = BgmPalOracle.CaptureRow(capture, soundIndex);
        Assert.Equal(row["SHA256"], Sha256Of(Path.Combine(bgmDirectory, row["File"])));
    }

    private static string Sha256Of(string path)
    {
        using var stream = File.OpenRead(path);
        return Convert.ToHexString(SHA256.HashData(stream)).ToLowerInvariant();
    }

    // Reads up to 'stereoFrames' stereo samples after the 44-byte header, as interleaved 16-bit samples.
    private static short[] ReadLeadingSamples(string path, int stereoFrames)
    {
        using var stream = File.OpenRead(path);
        stream.Seek(WavHeaderBytes, SeekOrigin.Begin);
        var buffer = new byte[stereoFrames * BytesPerStereoFrame];
        var read = stream.ReadAtLeast(buffer, buffer.Length, throwOnEndOfStream: false);
        var samples = new short[read / 2];
        Buffer.BlockCopy(buffer, 0, samples, 0, samples.Length * 2);
        return samples;
    }

    private static List<JsonElement> ReadEntries(string bgmJsonPath)
    {
        using var document = JsonDocument.Parse(File.ReadAllText(bgmJsonPath));
        return document.RootElement.EnumerateArray().Select(e => e.Clone()).ToList();
    }

    private static string? FindBgmDirectory()
    {
        var json = FindFile("sound", "bgm.json");
        return json is null ? null : Path.Combine(Path.GetDirectoryName(json)!, "bgm");
    }

    private static string? FindFile(params string[] relativeUnderDataExtracted)
    {
        return FindUpwards(Path.Combine(new[] { "data-extracted" }.Concat(relativeUnderDataExtracted).ToArray()));
    }

    private static string? FindUpwards(string relativePath)
    {
        var directory = new DirectoryInfo(AppContext.BaseDirectory);
        while (directory is not null)
        {
            var candidate = Path.Combine(directory.FullName, relativePath);
            if (File.Exists(candidate))
            {
                return candidate;
            }

            directory = directory.Parent;
        }

        return null;
    }
}
