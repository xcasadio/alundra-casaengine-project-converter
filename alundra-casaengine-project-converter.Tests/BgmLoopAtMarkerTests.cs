using System.Globalization;
using System.Security.Cryptography;
using System.Text.Json;
using Xunit;
using Xunit.Abstractions;

namespace AlundraCasaEngineProjectConverter.Tests;

/// <summary>
/// Guards the BGM extraction rendered to the second loop jump (docs/plan-e19-opcodes.md section 1.2w.2, E19.L-b1,
/// D-E19-73, D-E19-76) on the PAL tick of the binary (docs/plan-bgm-tick-pal.md): a looping track is written as
/// [0, start(J2)) with its loop start J1 recorded in bgm.json (Looping, LoopStartFrame, LoopStartSample = start(J1),
/// TickRate) and a one-tick linear crossfade at its end; a track without a loop keeps its release tail. Ticks run at
/// 49.761 Hz and start(n) = floor(n * 44100 / 49.761). The expected values are BgmPalOracle: the predicted oracle
/// docs/plan-bgm-tick-pal-annexe/oracle-pal.tsv, and for what cannot be predicted the capture oracle_sha256_pal.tsv.
/// The former byte-prefix guards against the X2 render (Track_StartsWithTheX2RenderByteForByte) are gone: the X2 render
/// is a 60 Hz render with no PAL counterpart, and every byte of every file is guarded by the capture's SHA-256.
/// Runs on real data-extracted content; returns early (rather than failing) when data-extracted/ or the needed annex
/// is not present next to the built test binaries. Each executed case writes "executed" to the test output so a run
/// can report how many cases really ran.
/// </summary>
public class BgmLoopAtMarkerTests
{
    private const int BytesPerStereoFrame = 4;
    private const int WavHeaderBytes = 44;

    private readonly ITestOutputHelper _output;

    public BgmLoopAtMarkerTests(ITestOutputHelper output)
    {
        _output = output;
    }

    // (soundIndex, J1 = first loop jump, J2 = second loop jump = the written Frames, LoopStartSample = start(J1)).
    public static TheoryData<int, int, int, int> LoopingTracks
    {
        get
        {
            var data = new TheoryData<int, int, int, int>();
            foreach (var track in BgmPalOracle.LoopingTracks)
            {
                data.Add(track.SoundIndex, track.LoopStartFrame, track.Frames, track.LoopStartSample);
            }

            return data;
        }
    }

    // (soundIndex, end tick + 1) of the 7 tracks without a loop: Frames is the end of the track plus its release tail.
    public static TheoryData<int, int> OneShotTracks
    {
        get
        {
            var data = new TheoryData<int, int>();
            foreach (var track in BgmPalOracle.OneShotTracks)
            {
                data.Add(track.SoundIndex, track.MinFrames);
            }

            return data;
        }
    }

    // (soundIndex, LoopStartSample) of the looping tracks.
    public static TheoryData<int, int> SeamTracks
    {
        get
        {
            var data = new TheoryData<int, int>();
            foreach (var track in BgmPalOracle.LoopingTracks)
            {
                data.Add(track.SoundIndex, track.LoopStartSample);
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

    // L-A: a looping track records Looping, its loop start J1, start(J1) and the PAL tick rate, and is written up to J2.
    [Theory]
    [MemberData(nameof(LoopingTracks))]
    public void LoopingTrack_RecordsItsLoopStartAndEndsAtTheSecondJump(int soundIndex, int loopStartFrame, int frames, int loopStartSample)
    {
        var bgmJson = FindFile("sound", "bgm.json");
        if (bgmJson is null)
        {
            return;
        }

        _output.WriteLine("executed");
        var entry = ReadEntry(bgmJson, soundIndex);
        Assert.Equal(BgmPalOracle.TickRate, BgmPalOracle.ReadTickRate(entry));
        Assert.True(entry.GetProperty("Looping").GetBoolean());
        Assert.Equal(loopStartFrame, entry.GetProperty("LoopStartFrame").GetInt32());
        Assert.Equal(loopStartSample, entry.GetProperty("LoopStartSample").GetInt32());
        Assert.Equal(BgmPalOracle.StartSample(loopStartFrame, BgmPalOracle.TickRate), loopStartSample);
        Assert.Equal(frames, entry.GetProperty("Frames").GetInt32());
    }

    // L-B: a track without a loop is not looping, has no loop start and keeps its release tail in Frames: at least the
    // end tick + 1 (predicted), exactly the captured Frames (oracle_sha256_pal.tsv, after the re-extraction).
    [Theory]
    [MemberData(nameof(OneShotTracks))]
    public void OneShotTrack_HasNoLoopStartAndKeepsItsReleaseTail(int soundIndex, int minFrames)
    {
        var bgmJson = FindFile("sound", "bgm.json");
        var capture = BgmPalOracle.ReadCapture();
        if (bgmJson is null || capture is null)
        {
            return;
        }

        _output.WriteLine("executed");
        var entry = ReadEntry(bgmJson, soundIndex);
        var frames = entry.GetProperty("Frames").GetInt32();
        Assert.False(entry.GetProperty("Looping").GetBoolean());
        Assert.Equal(JsonValueKind.Null, entry.GetProperty("LoopStartFrame").ValueKind);
        Assert.Equal(JsonValueKind.Null, entry.GetProperty("LoopStartSample").ValueKind);
        Assert.True(frames >= minFrames, $"Frames {frames} is before the end of the track ({minFrames}).");
        Assert.Equal(int.Parse(BgmPalOracle.CaptureRow(capture, soundIndex)["Frames"], CultureInfo.InvariantCulture), frames);
    }

    // L-C (guard): the WAV length is 44 + 4 x start(Frames) for every written track, start(n) on the entry's own grid
    // (TickRate; 735 n when the key is absent).
    [Theory]
    [MemberData(nameof(WrittenTracks))]
    public void WavLength_IsTheHeaderPlusFramesTimesTheFrameSize(int soundIndex)
    {
        var bgmJson = FindFile("sound", "bgm.json");
        var bgmDirectory = FindBgmDirectory();
        if (bgmJson is null || bgmDirectory is null)
        {
            return;
        }

        _output.WriteLine("executed");
        var entry = ReadEntry(bgmJson, soundIndex);
        var frames = entry.GetProperty("Frames").GetInt32();
        var length = new FileInfo(Path.Combine(bgmDirectory, $"bgm_{soundIndex:D3}.wav")).Length;
        Assert.Equal(WavHeaderBytes + BgmPalOracle.StartSample(frames, BgmPalOracle.ReadTickRate(entry)) * BytesPerStereoFrame, length);
    }

    // L-D: the loop seam. The crossfade over the last tick makes the last stereo sample of the file equal the stereo
    // sample just before the loop start, so the wrap J2 -> J1 is the junction the render itself made at J1.
    [Theory]
    [MemberData(nameof(SeamTracks))]
    public void LoopingTrack_LastFrameEqualsTheFrameBeforeTheLoopStart(int soundIndex, int loopStartSample)
    {
        var bgmDirectory = FindBgmDirectory();
        if (bgmDirectory is null)
        {
            return;
        }

        _output.WriteLine("executed");
        using var stream = File.OpenRead(Path.Combine(bgmDirectory, $"bgm_{soundIndex:D3}.wav"));
        var last = ReadStereoFrame(stream, stream.Length - BytesPerStereoFrame);
        var beforeLoopStart = ReadStereoFrame(stream, WavHeaderBytes + ((long)loopStartSample - 1) * BytesPerStereoFrame);
        Assert.Equal(beforeLoopStart, last);
    }

    // Golden: bgm.json is the captured one, byte for byte (the 45 WAV are checked by BgmFreshSoundSystemTests).
    [Fact]
    public void BgmJson_IsTheOracleByteForByte()
    {
        var bgmJson = FindFile("sound", "bgm.json");
        var capture = BgmPalOracle.ReadCapture();
        if (bgmJson is null || capture is null)
        {
            return;
        }

        _output.WriteLine("executed");
        var hash = Convert.ToHexString(SHA256.HashData(File.ReadAllBytes(bgmJson))).ToLowerInvariant();
        Assert.Equal(BgmPalOracle.CaptureRow(capture, null)["SHA256"], hash);
    }

    private static (short Left, short Right) ReadStereoFrame(FileStream stream, long offset)
    {
        stream.Seek(offset, SeekOrigin.Begin);
        var bytes = new byte[BytesPerStereoFrame];
        stream.ReadExactly(bytes);
        return (BitConverter.ToInt16(bytes, 0), BitConverter.ToInt16(bytes, 2));
    }

    private static JsonElement ReadEntry(string bgmJsonPath, int soundIndex)
    {
        using var document = JsonDocument.Parse(File.ReadAllText(bgmJsonPath));
        return document.RootElement.EnumerateArray()
            .Single(e => e.GetProperty("SoundIndex").GetInt32() == soundIndex)
            .Clone();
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
