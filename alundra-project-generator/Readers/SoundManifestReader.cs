using AlundraExtraction;

namespace AlundraCasaEngineProjectConverter.Readers;

/// <summary>
/// One background music track, as described by the extractor's sound/bgm.json. Every source field
/// is carried over verbatim; the analysis fields (Peak*/Rms*/FirstAudibleFrame/LoopDetected) are
/// measurements the extractor made on the decoded WAV, not values read from the game data, but
/// they are cheap to keep and a gameplay DLL may want them (e.g. to skip leading silence).
/// AssetId is the only field the converter adds: the catalog id of the copied WAV.
/// Looping / LoopStartFrame / LoopStartSample are the loop marker the extractor found (E19.L-b): null when
/// the key is absent (an older bgm.json), and for a one-shot (Looping false) the two positions are null too.
/// Frames counts up to the end of the rendered WAV (the loop end, or the end plus the release tail for a one-shot).
/// TickRate is the cadence, in ticks per second, that Frames, LoopStartFrame and FirstAudibleFrame count in
/// (docs/plan-bgm-tick-pal.md D5): 49.761 for the PAL tick of the binary; null when the key is absent (a desktop60 or
/// older extraction), which means 60 Hz and 735 samples per tick. Tick n starts at sample floor(n * 44100 / TickRate).
/// </summary>
public sealed class BgmEntry
{
    public int SoundIndex { get; set; }
    public string File { get; set; } = string.Empty;
    public int Frames { get; set; }
    public double DurationSeconds { get; set; }
    public bool LoopDetected { get; set; }
    public int PeakLeft { get; set; }
    public int PeakRight { get; set; }
    public double RmsLeft { get; set; }
    public double RmsRight { get; set; }
    public int FirstAudibleFrame { get; set; }
    public Guid AssetId { get; set; }
    public bool? Looping { get; set; }
    public int? LoopStartFrame { get; set; }
    public int? LoopStartSample { get; set; }
    public double? TickRate { get; set; }
}

/// <summary>
/// One decodable sample of a sound effect. A single sfx record can hold several tones (the game
/// picks one by note), so the WAV count is larger than the record count. LoopStart/LoopEnd are
/// sample offsets from the VAG loop points - MonoGame's SoundEffect does not expose loop points at
/// all, so they exist here only to be preserved.
/// </summary>
public sealed class SfxTone
{
    public int ToneIndex { get; set; }
    public string File { get; set; } = string.Empty;
    public int SampleRate { get; set; }
    public int LoopStart { get; set; }
    public int LoopEnd { get; set; }
    public bool Repeat { get; set; }
    public Guid AssetId { get; set; }

    // VagAtr.Vol/Pan of the tone (docs/plan-audio-mix-exact-muet.md, P9). Null when the source sfx.json does not
    // carry them, never 0: a real 0 exists (a silent tone) and must stay distinguishable from "unknown".
    public int? Volume { get; set; }
    public int? Pan { get; set; }
}

/// <summary>
/// One sound effect record from sound/sfx.json. Fields keep their extractor names because their
/// meaning comes from the game's own VAB/SEQ structures (VabId, ProgramNumber, ToneNumber, Note,
/// SeqNum, RefSfxId, MaxVoices) and renaming them would only obscure the mapping back to the
/// source data. SkipReason is non-null on records the extractor could not decode into a sample -
/// those keep an empty Tones list and are preserved as-is, since a gameplay DLL still needs to
/// know that sfx id exists (scripts reference sfx by id, including undecodable ones).
/// </summary>
public sealed class SfxRecord
{
    public int Id { get; set; }
    public int VabId { get; set; }
    public int ProgramNumber { get; set; }
    public int ToneNumber { get; set; }
    public int Note { get; set; }
    public int SeqNum { get; set; }
    public int RefSfxId { get; set; }
    public int MaxVoices { get; set; }
    public int NumTones { get; set; }
    public string? SkipReason { get; set; }
    public List<SfxTone> Tones { get; set; } = new();

    // VabHdr.Mvol and ProgAtr.Mvol/Mpan of the record whose samples were exported (P9). Null for a record the
    // extractor could not resolve, or when the source sfx.json predates these fields.
    public int? VabMasterVolume { get; set; }
    public int? ProgramVolume { get; set; }
    public int? ProgramPan { get; set; }
}

/// <summary>
/// Maps the analyser's sound export records to the manifest entries (plan task T5.1b, D1: there is no sound/bgm.json or
/// sound/sfx.json to parse any more). The member chain is the one the JSON reader followed (mapping.md, section 2.1): every
/// property of the record becomes the same-named property of the entry, a nullable record member stays nullable, a record with
/// no tone keeps an empty tone list. Entries are returned sorted by SoundIndex / Id (and tones by ToneIndex) so the manifests
/// the writer produces are byte-stable whatever the order of the source.
/// </summary>
public static class SoundManifestReader
{
    public static List<BgmEntry> FromBgm(IEnumerable<BgmExportRecord> records)
    {
        ArgumentNullException.ThrowIfNull(records);

        var entries = new List<BgmEntry>();
        foreach (var record in records)
        {
            entries.Add(new BgmEntry
            {
                SoundIndex = record.SoundIndex,
                File = record.File ?? string.Empty,
                Frames = record.Frames,
                DurationSeconds = record.DurationSeconds,
                LoopDetected = record.LoopDetected,
                PeakLeft = record.PeakLeft,
                PeakRight = record.PeakRight,
                RmsLeft = record.RmsLeft,
                RmsRight = record.RmsRight,
                FirstAudibleFrame = record.FirstAudibleFrame,
                Looping = record.Looping,
                LoopStartFrame = record.LoopStartFrame,
                LoopStartSample = record.LoopStartSample,
                TickRate = record.TickRate,
            });
        }

        entries.Sort((left, right) => left.SoundIndex.CompareTo(right.SoundIndex));
        return entries;
    }

    public static List<SfxRecord> FromSfx(IEnumerable<SfxExportRecord> exportRecords)
    {
        ArgumentNullException.ThrowIfNull(exportRecords);

        var records = new List<SfxRecord>();
        foreach (var export in exportRecords)
        {
            var record = new SfxRecord
            {
                Id = export.Id,
                VabId = export.VabId,
                ProgramNumber = export.ProgramNumber,
                ToneNumber = export.ToneNumber,
                Note = export.Note,
                SeqNum = export.SeqNum,
                RefSfxId = export.RefSfxId,
                MaxVoices = export.MaxVoices,
                NumTones = export.NumTones,
                SkipReason = export.SkipReason,
                VabMasterVolume = export.VabMasterVolume,
                ProgramVolume = export.ProgramVolume,
                ProgramPan = export.ProgramPan,
            };

            foreach (var tone in export.Tones ?? [])
            {
                record.Tones.Add(new SfxTone
                {
                    ToneIndex = tone.ToneIndex,
                    File = tone.File ?? string.Empty,
                    SampleRate = tone.SampleRate,
                    LoopStart = tone.LoopStart,
                    LoopEnd = tone.LoopEnd,
                    Repeat = tone.Repeat,
                    Volume = tone.Volume,
                    Pan = tone.Pan,
                });
            }

            record.Tones.Sort((left, right) => left.ToneIndex.CompareTo(right.ToneIndex));
            records.Add(record);
        }

        records.Sort((left, right) => left.Id.CompareTo(right.Id));
        return records;
    }
}
