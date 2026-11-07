using AlundraEngine.Sound;
using AlundraExtraction;

namespace AlundraCasaEngineProjectConverter.Readers;

/// <summary>
/// Plan task T5.1b (D1): the audio family taken straight from the analyser, with no intermediate file of any kind (no
/// sound/bgm.json, sound/sfx.json or WAV is serialized and read back). The sound effects are computed from the SoundBin of the
/// loaded <see cref="DefaultExtractionContext"/> (<see cref="AudioExtraction.ComputeSfx"/>), the music from the SOUND.BIN bytes
/// (<see cref="AudioExtraction.ComputeBgm(byte[], SequencerTickProfile, Action{string})"/>), in the order the extractor ran them
/// (sound effects first). Everything is held until the converted writer consumes it: the rendered samples of the 45 tracks
/// take about 1.3 GB on the French disc.
///
/// What each member replaces (mapping.md, sections 2 and 3):
///  - BgmTracks (rendered ones only, track order): sound/bgm.json (the records) and sound/bgm/*.wav (the samples, encoded by
///    <see cref="EncodeBgmWav"/>, the encoder the extractor used);
///  - Sfx: sound/sfx.json (<see cref="SfxExtraction.Records"/>) and sound/sfx/*.wav (<see cref="SfxExtraction.Tones"/>, encoded
///    by <see cref="EncodeSfxWav"/>).
/// </summary>
public sealed class AudioData
{
    public AudioData(SfxExtraction sfx, IReadOnlyList<BgmTrackResult> bgmTracks, BgmSummary bgmSummary)
    {
        Sfx = sfx;
        BgmTracks = bgmTracks;
        BgmSummary = bgmSummary;
    }

    public SfxExtraction Sfx { get; }

    /// <summary>The rendered music tracks only (each has its <see cref="BgmTrackResult.Record"/> and samples), in track order.</summary>
    public IReadOnlyList<BgmTrackResult> BgmTracks { get; }

    public BgmSummary BgmSummary { get; }

    /// <summary>Computes the sound effects from the context, then the music from the SOUND.BIN bytes; log gets the extractor's lines.</summary>
    public static AudioData Create(DefaultExtractionContext context, SequencerTickProfile tickProfile, Action<string> log)
    {
        ArgumentNullException.ThrowIfNull(context);
        ArgumentNullException.ThrowIfNull(tickProfile);
        ArgumentNullException.ThrowIfNull(log);

        var soundBin = context.GameEngine.SoundBin;
        log("Extract sound effects");
        var sfx = AudioExtraction.ComputeSfx(soundBin);
        log($"Extracted {sfx.Records.Values.Count(r => r.Tones.Length > 0)}/{soundBin.SfxRecords.Length - 1} sound effects ({sfx.Records.Values.Sum(r => r.Tones.Length)} WAV files)");

        log($"Extract BGM (tick {tickProfile.Name}, {tickProfile.TickRate.ToString(System.Globalization.CultureInfo.InvariantCulture)} Hz)");
        var bgm = AudioExtraction.ComputeBgm(context.Inputs.SoundBin, tickProfile, log);
        var summary = bgm.Summary;
        log($"Extracted BGM: rendered={summary.Rendered} silent={summary.Silent} failed={summary.Failed} (of {summary.MaxSoundIndex})");
        log(VoicePitchGuard.FormatReport());

        var rendered = bgm.Tracks.Where(track => track.Status == BgmTrackStatus.Rendered).ToList();
        return new AudioData(sfx, rendered, summary);
    }

    /// <summary>The bytes of a music WAV: 16-bit stereo PCM at the mixer's rate, as <see cref="AudioExtraction.WriteBgmTrack"/> wrote them.</summary>
    public static byte[] EncodeBgmWav(BgmTrackResult track)
    {
        ArgumentNullException.ThrowIfNull(track);
        return ExtractionAudio.EncodeStereoWav(track.Samples, SpuMixerSoundPlaybackBackend.OutputSampleRate);
    }

    /// <summary>The bytes of a sound-effect WAV: mono PCM at the tone's rate, as <see cref="AudioExtraction.WriteSfx"/> wrote them.</summary>
    public static byte[] EncodeSfxWav(SfxTonePcm tone)
    {
        ArgumentNullException.ThrowIfNull(tone);
        return ExtractionAudio.EncodeMonoWav(tone.Pcm, tone.SampleRate);
    }
}
