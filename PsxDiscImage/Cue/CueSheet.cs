using PsxDiscImage.Sectors;

namespace PsxDiscImage.Cue;

/// <summary>Type of a FILE entry, as recognised by cueparser (cueparser.c:41-76); MOTOROLA and AIFF are rejected at parse time.</summary>
public enum CueFileType
{
    /// <summary>BINARY: raw sectors.</summary>
    Binary,

    /// <summary>WAVE.</summary>
    Wave,

    /// <summary>MP3.</summary>
    Mp3,

    /// <summary>OGG.</summary>
    Ogg,

    /// <summary>OPUS.</summary>
    Opus,

    /// <summary>FLAC.</summary>
    Flac,
}

/// <summary>Mode of a TRACK, with the stored sector size.</summary>
public enum CueTrackMode
{
    /// <summary>AUDIO (2352 bytes per sector).</summary>
    Audio,

    /// <summary>MODE1/2048: cooked data sectors (accepted here, rejected by cueparser: plan P3).</summary>
    Mode1Cooked2048,

    /// <summary>MODE1/2352: raw mode 1 sectors.</summary>
    Mode1Raw2352,

    /// <summary>MODE2/2352: raw mode 2 sectors (PlayStation data tracks).</summary>
    Mode2Raw2352,
}

/// <summary>FLAGS of a track.</summary>
[Flags]
public enum CueTrackFlags
{
    /// <summary>No flag.</summary>
    None = 0,

    /// <summary>DCP: digital copy permitted.</summary>
    DigitalCopyPermitted = 1,

    /// <summary>4CH: four channel audio.</summary>
    FourChannelAudio = 2,

    /// <summary>PRE: pre-emphasis.</summary>
    PreEmphasis = 4,

    /// <summary>SCMS: serial copy management system.</summary>
    SerialCopyManagementSystem = 8,
}

/// <summary>An INDEX line: number and position in its FILE, as written (before any cut or offset is applied).</summary>
public readonly record struct CueIndex(int Number, int Frames)
{
    /// <summary>The position as a minute:second:frame value.</summary>
    public Msf Position => Msf.FromFrames(Frames);
}

/// <summary>A FILE entry.</summary>
public sealed class CueFile
{
    private readonly List<CueTrack> _tracks = [];

    internal CueFile(string name)
    {
        Name = name;
    }

    /// <summary>File name exactly as written in the sheet (quotes removed, no path resolution).</summary>
    public string Name { get; }

    /// <summary>File type.</summary>
    public CueFileType Type { get; internal set; }

    /// <summary>Tracks that follow this FILE, in order. Never empty in a parsed sheet.</summary>
    public IReadOnlyList<CueTrack> Tracks => _tracks;

    internal void AddTrack(CueTrack track) => _tracks.Add(track);
}

/// <summary>A TRACK entry.</summary>
public sealed class CueTrack
{
    private readonly List<CueIndex> _indices = [];

    internal CueTrack(int number, CueFile file, bool startsFile)
    {
        Number = number;
        File = file;
        StartsFile = startsFile;
    }

    /// <summary>Track number, 1 to 99, consecutive from 1 over the sheet.</summary>
    public int Number { get; }

    /// <summary>Track mode.</summary>
    public CueTrackMode Mode { get; internal set; }

    /// <summary>The FILE this track belongs to.</summary>
    public CueFile File { get; }

    /// <summary>True when this is the first track of its FILE (cueparser's trackStartsFile).</summary>
    public bool StartsFile { get; }

    /// <summary>FLAGS given for this track.</summary>
    public CueTrackFlags Flags { get; internal set; }

    /// <summary>ISRC of this track (12 characters), null when the sheet gives none.</summary>
    public string? Isrc { get; internal set; }

    /// <summary>
    /// PREGAP length in frames (0 when absent). As in cueparser it only takes effect when the first INDEX is
    /// INDEX 01 (see <see cref="HasExplicitIndex0" />); the last PREGAP given wins.
    /// </summary>
    public int PregapFrames { get; internal set; }

    /// <summary>POSTGAP length in frames (0 when absent).</summary>
    public int PostgapFrames { get; internal set; }

    /// <summary>
    /// INDEX lines in order, numbers consecutive. The first has number 0 or 1; at least one has number 1 or more
    /// in a parsed sheet.
    /// </summary>
    public IReadOnlyList<CueIndex> Indices => _indices;

    /// <summary>
    /// True when the first INDEX is INDEX 00. When false the first INDEX is INDEX 01 and cueparser derives the
    /// implicit index 0 from it (cueparser.c:524-528).
    /// </summary>
    public bool HasExplicitIndex0 => _indices.Count > 0 && _indices[0].Number == 0;

    internal void AddIndex(CueIndex index) => _indices.Add(index);
}

/// <summary>A parsed cue sheet: text only, no file system access.</summary>
public sealed class CueSheet
{
    private readonly List<CueFile> _files = [];
    private readonly List<CueTrack> _tracks = [];

    /// <summary>CATALOG (13 characters), null when absent.</summary>
    public string? Catalog { get; internal set; }

    /// <summary>ISRC given before any TRACK (12 characters), null when absent.</summary>
    public string? Isrc { get; internal set; }

    /// <summary>FILE entries in order; each has at least one track.</summary>
    public IReadOnlyList<CueFile> Files => _files;

    /// <summary>All tracks in order: <c>Tracks[i].Number == i + 1</c>.</summary>
    public IReadOnlyList<CueTrack> Tracks => _tracks;

    internal List<CueFile> FileList => _files;

    internal List<CueTrack> TrackList => _tracks;
}
