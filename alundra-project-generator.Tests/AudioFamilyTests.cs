using System.Text.Json;
using AlundraCasaEngineProjectConverter.Readers;
using AlundraCasaEngineProjectConverter.Writers;
using AlundraExtraction;
using Xunit;

namespace AlundraProjectGenerator.Tests;

/// <summary>
/// Plan task T5.1b (P8): the audio family read from the analyser records and samples, and its paths gone from the store.
/// Synthetic objects only, no disc; the comparison of the produced WAVs with project A is AudioRealDiscTests and the
/// end-to-end test.
/// </summary>
public class AudioFamilyTests
{
    private static readonly string Root = Path.GetFullPath(@"C:\virtual-input\Alundra.cue");

    private static string Under(string relative) => Path.Combine(Root, relative.Replace('/', Path.DirectorySeparatorChar));

    [Fact]
    public void FromBgm_carries_every_member_and_keeps_the_nullable_ones_nullable()
    {
        var looping = new BgmExportRecord(7, "bgm_007.wav", 1234, 24.75, true, 100, 200, 3.5, 4.25, 12, true, 30, 1480, 49.761);
        var oneShot = new BgmExportRecord(2, "bgm_002.wav", 99, 2.0, false, 1, 2, 0.5, 0.25, 0, false, null, null, null);

        var entries = SoundManifestReader.FromBgm([looping, oneShot]);

        Assert.Equal([2, 7], entries.Select(entry => entry.SoundIndex));

        var first = entries[0];
        Assert.Equal("bgm_002.wav", first.File);
        Assert.Equal((99, 2.0, false), (first.Frames, first.DurationSeconds, first.LoopDetected));
        Assert.Equal((1, 2, 0.5, 0.25, 0), (first.PeakLeft, first.PeakRight, first.RmsLeft, first.RmsRight, first.FirstAudibleFrame));
        Assert.False(first.Looping);
        Assert.Null(first.LoopStartFrame);
        Assert.Null(first.LoopStartSample);
        Assert.Null(first.TickRate);
        Assert.Equal(Guid.Empty, first.AssetId); // the writer adds it

        var second = entries[1];
        Assert.Equal("bgm_007.wav", second.File);
        Assert.Equal((1234, 24.75, true), (second.Frames, second.DurationSeconds, second.LoopDetected));
        Assert.Equal((100, 200, 3.5, 4.25, 12), (second.PeakLeft, second.PeakRight, second.RmsLeft, second.RmsRight, second.FirstAudibleFrame));
        Assert.True(second.Looping);
        Assert.Equal(30, second.LoopStartFrame);
        Assert.Equal(1480, second.LoopStartSample);
        Assert.Equal(49.761, second.TickRate);
    }

    [Fact]
    public void FromSfx_carries_every_member_sorts_records_and_tones_and_keeps_a_skipped_record_without_tone()
    {
        var withTones = new SfxExportRecord(
            9, 3, 4, 5, 6, -1, 7, 8, 2, null,
            [
                new SfxToneExport(1, "sfx_0009_1.wav", 22050, 10, 20, true, 100, 64),
                new SfxToneExport(0, "sfx_0009_0.wav", 11025, 0, 0, false, null, null),
            ],
            127, 90, 60);
        var skipped = new SfxExportRecord(4, -2, 0, 0, 0, -1, 0, 0, 0, "invalid (VabId=-2)", [], null, null, null);

        var records = SoundManifestReader.FromSfx([withTones, skipped]);

        Assert.Equal([4, 9], records.Select(record => record.Id));

        var skippedRecord = records[0];
        Assert.Equal("invalid (VabId=-2)", skippedRecord.SkipReason);
        Assert.Empty(skippedRecord.Tones);
        Assert.Equal(-2, skippedRecord.VabId);
        Assert.Null(skippedRecord.VabMasterVolume);
        Assert.Null(skippedRecord.ProgramVolume);
        Assert.Null(skippedRecord.ProgramPan);

        var record = records[1];
        Assert.Equal((3, 4, 5, 6, -1, 7, 8, 2), (record.VabId, record.ProgramNumber, record.ToneNumber, record.Note, record.SeqNum, record.RefSfxId, record.MaxVoices, record.NumTones));
        Assert.Null(record.SkipReason);
        Assert.Equal((127, 90, 60), (record.VabMasterVolume, record.ProgramVolume, record.ProgramPan));
        Assert.Equal([0, 1], record.Tones.Select(tone => tone.ToneIndex));

        var tone0 = record.Tones[0];
        Assert.Equal("sfx_0009_0.wav", tone0.File);
        Assert.Equal((11025, 0, 0, false), (tone0.SampleRate, tone0.LoopStart, tone0.LoopEnd, tone0.Repeat));
        Assert.Null(tone0.Volume);
        Assert.Null(tone0.Pan);
        Assert.Equal(Guid.Empty, tone0.AssetId);

        var tone1 = record.Tones[1];
        Assert.Equal("sfx_0009_1.wav", tone1.File);
        Assert.Equal((22050, 10, 20, true), (tone1.SampleRate, tone1.LoopStart, tone1.LoopEnd, tone1.Repeat));
        Assert.Equal(100, tone1.Volume);
        Assert.Equal(64, tone1.Pan);
    }

    [Fact]
    public void The_project_manifest_is_the_converters_own_serialization_of_the_entries()
    {
        var entries = SoundManifestReader.FromBgm(
        [
            new BgmExportRecord(1, "bgm_001.wav", 10, 0.5, false, 1, 1, 1.0, 1.0, 0, false, null, null, null),
            new BgmExportRecord(2, "bgm_002.wav", 20, 1.5, true, 2, 2, 2.0, 2.0, 3, true, 4, 5, 49.761),
        ]);

        using var document = JsonDocument.Parse(AudioWriter.SerializeManifest(entries));

        var items = document.RootElement.EnumerateArray().ToList();
        Assert.Equal(2, items.Count);
        Assert.Equal("bgm_001.wav", items[0].GetProperty("file").GetString());
        Assert.Equal(JsonValueKind.Null, items[0].GetProperty("tick_rate").ValueKind);
        Assert.Equal(JsonValueKind.Null, items[0].GetProperty("loop_start_frame").ValueKind);
        Assert.Equal(JsonValueKind.False, items[0].GetProperty("looping").ValueKind);
        Assert.Equal(49.761, items[1].GetProperty("tick_rate").GetDouble());
        Assert.Equal(4, items[1].GetProperty("loop_start_frame").GetInt32());
        Assert.Equal(Guid.Empty.ToString(), items[0].GetProperty("asset_id").GetString());
    }

    [Fact]
    public void A_music_wav_is_the_stereo_wav_the_extractor_wrote_44100_Hz_16_bit()
    {
        short[] samples = [0, 1, -1, 32767, -32768, 12345, 7, -7];
        var track = new BgmTrackResult { SoundIndex = 5, FileName = "bgm_005.wav", Status = BgmTrackStatus.Rendered, Samples = samples };

        var bytes = AudioData.EncodeBgmWav(track);

        var written = new MemorySink();
        AudioExtraction.WriteBgmTrack(track, written);
        Assert.Equal(written.TryGet("sound/bgm/bgm_005.wav"), bytes);

        Assert.Equal(44 + samples.Length * sizeof(short), bytes.Length);
        Assert.Equal("RIFF", System.Text.Encoding.ASCII.GetString(bytes, 0, 4));
        Assert.Equal(36 + samples.Length * sizeof(short), BitConverter.ToInt32(bytes, 4));
        Assert.Equal("WAVE", System.Text.Encoding.ASCII.GetString(bytes, 8, 4));
        Assert.Equal(2, BitConverter.ToInt16(bytes, 22)); // channels
        Assert.Equal(44100, BitConverter.ToInt32(bytes, 24));
        Assert.Equal(16, BitConverter.ToInt16(bytes, 34));
        Assert.Equal(samples.Length * sizeof(short), BitConverter.ToInt32(bytes, 40));
        Assert.Equal(samples[3], BitConverter.ToInt16(bytes, 44 + 3 * sizeof(short)));
        Assert.Equal(samples[^1], BitConverter.ToInt16(bytes, 44 + 7 * sizeof(short)));
    }

    [Fact]
    public void A_sound_effect_wav_is_the_mono_wav_the_extractor_wrote_at_the_tone_rate()
    {
        var tone = new SfxTonePcm("sfx_0003.wav", [1, 0, 2, 0, 3, 0, 4, 0], 11025);
        var extraction = new SfxExtraction();
        extraction.Tones.Add(tone);

        var bytes = AudioData.EncodeSfxWav(tone);

        var written = new MemorySink();
        AudioExtraction.WriteSfx(extraction, written);
        Assert.Equal(written.TryGet("sound/sfx/sfx_0003.wav"), bytes);

        Assert.Equal("RIFF", System.Text.Encoding.ASCII.GetString(bytes, 0, 4));
        Assert.Equal(1, BitConverter.ToInt16(bytes, 22)); // channels
        Assert.Equal(11025, BitConverter.ToInt32(bytes, 24));
        Assert.Equal(tone.Pcm.Length, BitConverter.ToInt32(bytes, 40));
        Assert.Equal(44 + tone.Pcm.Length, bytes.Length);
    }

    [Fact]
    public void The_store_guard_skips_the_audio_paths_and_refuses_every_read_of_them()
    {
        var dropped = MemorySink.ConvertedFamilies;
        Assert.True(dropped.Covers("sound"));
        Assert.True(dropped.Covers("sound/bgm.json"));
        Assert.True(dropped.Covers("Sound/BGM/bgm_001.wav"));
        Assert.True(dropped.Covers("sound/sfx/sfx_0001.wav"));
        Assert.True(dropped.Covers("ui/wind.json")); // the text and interface guard is kept
        Assert.False(dropped.Covers("sounds"));
        Assert.True(dropped.Covers("data/map_0.json")); // T7.1b: the native maps left the store too
        Assert.Equal("T4.1 text and interface, T5.1 audio, T6.1 sprites and effects, T7.1 Tiled, T7.1 native maps", dropped.Slice);

        var sink = new MemorySink(dropped);
        sink.WriteBytes("sound/bgm/bgm_001.wav", [1]);
        sink.WriteBytes("sound/sfx.json", [2]);
        sink.WriteBytes("data/map_0.json", [3]);
        Assert.Equal(0, sink.Count);
        Assert.Equal(3, sink.DroppedCount);
        Assert.False(sink.ContainsDirectory("sound"));

        var store = new MemoryInputStore(sink, Root);
        var exception = Assert.Throws<InvalidOperationException>(() => store.FileExists(Under("sound/bgm.json")));
        Assert.Contains("T5.1 audio", exception.Message);
        Assert.Throws<InvalidOperationException>(() => store.DirectoryExists(Under("sound")));
        Assert.Throws<InvalidOperationException>(() => store.EnumerateFiles(Under("sound/sfx"), "*.wav"));
        Assert.Throws<InvalidOperationException>(() => store.ReadAllBytes(Under("sound/sfx/sfx_0001.wav")));
        Assert.Throws<InvalidOperationException>(() => store.OpenRead(Under("sound/bgm/bgm_001.wav")));
        var mapException = Assert.Throws<InvalidOperationException>(() => store.FileExists(Under("data/map_0.json")));
        Assert.Contains("T7.1 native maps", mapException.Message);
    }
}
