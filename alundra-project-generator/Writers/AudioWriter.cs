using System.Text.Json;
using AlundraCasaEngineProjectConverter.Readers;
using CasaEngine.EditorServices;
using CasaEngine.Framework.Assets;

namespace AlundraCasaEngineProjectConverter.Writers;

/// <summary>
/// Phase 4: preserves the extracted audio (45 BGM tracks, 996 SFX samples) in the CasaEngine
/// project.
///
/// Mapping decisions:
///  - CasaEngine has NO audio asset type: AssetLoaderRegistry registers no loader for .wav, and
///    CasaEngine.Framework.Audio.Sound is a thin runtime SoundEffect wrapper with no serialized
///    form. So there is nothing to convert the WAVs *into*. Per the converter's "never throw away
///    source data" rule they are instead written as the standard PCM WAVs the extractor's own encoders produce (T5.1b: the samples come from the analyser
///    objects, nothing is read back from a file) and registered in the asset catalog, so a future gameplay DLL can
///    resolve a sound id to a file through the same catalog it uses for every other asset. If the
///    engine later grows a real audio asset type, this phase only has to gain a wrapper document;
///    the files and ids stay where they are.
///  - Layout follows the folders Phase 0 already creates: BGM under Musics/, SFX under Sounds/.
///    Paths are relative to the output root, which IS the content root (same convention as
///    Maps/... and Sprites/Textures/...), so no extra "Content/" segment is introduced.
///  - Asset ids are deterministic (Ids.For on the source-relative path, e.g.
///    "sound/sfx/sfx_0001.wav"). Unlike the Phase 1/3 assets, nothing here is an engine ObjectBase
///    with a private Id setter generating its own guid, so the ids can be - and are - stable across
///    runs. That matters because the manifests below, and any future gameplay data, reference them.
///  - The manifests (Musics/bgm-manifest.json, Sounds/sfx-manifest.json) keep every source field
///    under its original name (snake_cased), plus the catalog asset id of each WAV, so they are
///    self-sufficient: a consumer needs the manifest only, not the extractor's originals. This is
///    where the data the engine cannot represent survives - per-tone SampleRate/LoopStart/LoopEnd
///    (MonoGame's SoundEffect exposes no loop points), the VAB/SEQ addressing (VabId,
///    ProgramNumber, ToneNumber, Note, SeqNum, RefSfxId, MaxVoices), and the BGM loudness analysis.
///    The BGM entries also carry the loop marker (looping, loop_start_frame, loop_start_sample; null when
///    the source bgm.json predates them) right after asset_id, then tick_rate, the cadence frames count in
///    (49.761 for the PAL tick of the binary; null when the source bgm.json has none, i.e. 60 Hz).
///  - Records the extractor could not decode (SkipReason non-null, 91 of them) are kept in the
///    manifest with an empty tone list rather than dropped: scripts address sfx by id, so the id
///    space must stay complete, and the reason is itself a fact worth keeping.
/// </summary>
public static class AudioWriter
{
    private const string BgmRelativeDirectory = "Musics";
    private const string SfxRelativeDirectory = "Sounds";

    private static readonly JsonSerializerOptions SerializerOptions = new()
    {
        PropertyNamingPolicy = JsonNamingPolicy.SnakeCaseLower,
        WriteIndented = true,
    };

    // T5.1b: the records and samples come straight from the analyser (AudioData), so there is no sound directory to look for
    // and no manifest to parse; the WAVs are the bytes of the extractor's own encoders, written once into the project.
    public static void ConvertAudio(string outputDirectory, AudioData audio, ConversionReport report)
    {
        var copiedWavCount = 0;
        copiedWavCount += ConvertBgm(outputDirectory, audio, report);
        copiedWavCount += ConvertSfx(outputDirectory, audio, report);

        EditorAssetCatalogService.Save();
        report.Increment("Audio.WavCopied", copiedWavCount);
    }

    private static int ConvertBgm(string outputDirectory, AudioData audio, ConversionReport report)
    {
        var entries = SoundManifestReader.FromBgm(audio.BgmTracks.Select(track => track.Record!));
        var tracksByFileName = audio.BgmTracks.ToDictionary(track => track.FileName, StringComparer.OrdinalIgnoreCase);
        var targetDirectory = Path.Combine(outputDirectory, BgmRelativeDirectory);
        Directory.CreateDirectory(targetDirectory);

        var referencedFileNames = new HashSet<string>(StringComparer.OrdinalIgnoreCase);
        var copiedCount = 0;

        foreach (var entry in entries)
        {
            referencedFileNames.Add(entry.File);
            // Identity seed, not a path (T8.1 exception category (c)): frozen so the asset id of each WAV stays the one the converter
            // gave it; changing it would change the id of every music asset of the project (equality with project A is proven by manifest).
            entry.AssetId = Ids.For($"sound/bgm/{entry.File}");

            tracksByFileName.TryGetValue(entry.File, out var track);
            if (WriteAndRegister(
                    targetDirectory, BgmRelativeDirectory, entry.File, entry.AssetId, track is null ? null : AudioData.EncodeBgmWav(track), report))
            {
                copiedCount++;
            }
        }

        WarnAboutUnreferencedWavs(tracksByFileName.Keys, referencedFileNames, "bgm", report);

        WriteManifest(Path.Combine(targetDirectory, "bgm-manifest.json"), entries);

        report.Increment("Audio.Bgm", entries.Count);
        return copiedCount;
    }

    private static int ConvertSfx(string outputDirectory, AudioData audio, ConversionReport report)
    {
        var records = SoundManifestReader.FromSfx(audio.Sfx.Records.Values);
        var tonesByFileName = audio.Sfx.Tones.ToDictionary(tone => tone.FileName, StringComparer.OrdinalIgnoreCase);
        var targetDirectory = Path.Combine(outputDirectory, SfxRelativeDirectory);
        Directory.CreateDirectory(targetDirectory);

        var referencedFileNames = new HashSet<string>(StringComparer.OrdinalIgnoreCase);
        var copiedCount = 0;
        var toneCount = 0;
        var skippedCount = 0;

        foreach (var record in records)
        {
            if (record.SkipReason != null)
            {
                skippedCount++;
            }

            foreach (var tone in record.Tones)
            {
                toneCount++;
                referencedFileNames.Add(tone.File);
                // Identity seed, not a path (T8.1 exception category (c), see the music seed above).
                tone.AssetId = Ids.For($"sound/sfx/{tone.File}");

                tonesByFileName.TryGetValue(tone.File, out var pcm);
                if (WriteAndRegister(
                        targetDirectory, SfxRelativeDirectory, tone.File, tone.AssetId, pcm is null ? null : AudioData.EncodeSfxWav(pcm), report))
                {
                    copiedCount++;
                }
            }
        }

        WarnAboutUnreferencedWavs(tonesByFileName.Keys, referencedFileNames, "sfx", report);

        WriteManifest(Path.Combine(targetDirectory, "sfx-manifest.json"), records);

        report.Increment("Audio.Sfx", records.Count);
        report.Increment("Audio.SfxTones", toneCount);
        report.Increment("Audio.SfxSkipped", skippedCount);
        return copiedCount;
    }

    // wavBytes is null when the manifest references a file the analyser did not produce (the warning the file-based phase gave
    // for a missing WAV).
    private static bool WriteAndRegister(
        string targetDirectory,
        string relativeDirectory,
        string fileName,
        Guid assetId,
        byte[]? wavBytes,
        ConversionReport report)
    {
        if (wavBytes is null)
        {
            report.Warnings.Add($"Audio: manifest references '{fileName}' but the analyser produced no such sample.");
            return false;
        }

        File.WriteAllBytes(Path.Combine(targetDirectory, fileName), wavBytes);

        EditorAssetCatalogService.Add(new AssetInfo(assetId)
        {
            Name = Path.GetFileNameWithoutExtension(fileName),
            FileName = Path.Combine(relativeDirectory, fileName),
        });

        return true;
    }

    // The reverse check of the missing-file warning: a WAV nobody references would be silently lost
    // (it is never written), which is exactly the kind of data loss this phase exists to prevent. The produced names are those
    // of the samples the analyser computed.
    private static void WarnAboutUnreferencedWavs(
        IEnumerable<string> producedFileNames, HashSet<string> referencedFileNames, string label, ConversionReport report)
    {
        foreach (var fileName in producedFileNames.OrderBy(name => name, StringComparer.Ordinal))
        {
            if (!referencedFileNames.Contains(fileName))
            {
                report.Warnings.Add($"Audio: '{label}/{fileName}' was produced but no manifest entry references it.");
            }
        }
    }

    /// <summary>The text of a project manifest: the entries serialized with the converter's own options (snake_case, indented).</summary>
    public static string SerializeManifest<T>(IReadOnlyList<T> entries) => JsonSerializer.Serialize(entries, SerializerOptions);

    private static void WriteManifest<T>(string filePath, List<T> entries)
    {
        File.WriteAllText(filePath, SerializeManifest(entries));
    }
}
