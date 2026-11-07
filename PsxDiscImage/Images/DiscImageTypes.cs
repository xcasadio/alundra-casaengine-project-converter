using PsxDiscImage.Cue;
using PsxDiscImage.Sectors;

namespace PsxDiscImage.Images;

/// <summary>An image that cannot be opened or read as a disc: unrecognised content, an unsupported FILE type, or a stored file shorter than its layout.</summary>
public sealed class DiscImageFormatException : FormatException
{
    /// <summary>Creates the exception.</summary>
    public DiscImageFormatException(string message)
        : base(message)
    {
    }
}

/// <summary>How an image was opened.</summary>
public enum DiscImageFormat
{
    /// <summary>A <c>.cue</c> sheet with one or more BINARY files.</summary>
    Cue,

    /// <summary>A lone file of raw 2352-byte sectors (<c>.bin</c>, <c>.img</c>), recognised by its content.</summary>
    RawBin,

    /// <summary>A lone cooked image of 2048-byte sectors (<c>.iso</c>), recognised by the ISO 9660 signature.</summary>
    CookedIso,
}

/// <summary>Outcome of <see cref="DiscImage.ReadUserData" />.</summary>
public enum DataSectorStatus
{
    /// <summary>The user data was copied to the destination.</summary>
    Ok,

    /// <summary>
    /// The sector exists on the disc but is stored in no file: the pregap of a track given by a PREGAP command.
    /// Nothing was read or copied.
    /// </summary>
    NotStored,

    /// <summary>The sector belongs to an AUDIO track, which has no user data.</summary>
    AudioTrack,

    /// <summary>A sector of a data track has no sync pattern.</summary>
    NoSync,

    /// <summary>A Mode 2 sector whose two subheader copies differ: Form 1 or Form 2 cannot be told, none is guessed.</summary>
    FormUndetermined,

    /// <summary>A sector with a sync pattern whose mode byte is neither 1 nor 2.</summary>
    UnknownMode,
}

/// <summary>
/// Result of <see cref="DiscImage.ReadUserData" />.
/// </summary>
/// <param name="Status">Whether data was copied, and if not why.</param>
/// <param name="Info">
/// Classification of the raw sector read; null for a cooked sector, an audio track or a sector that is not stored.
/// </param>
/// <param name="Length">Bytes copied to the destination: 2048, 2324, or 0 when <paramref name="Status" /> is not Ok.</param>
public readonly record struct UserDataRead(DataSectorStatus Status, SectorInfo? Info, int Length)
{
    /// <summary>Kind of the raw sector, null when none was classified.</summary>
    public SectorKind? Kind => Info?.Kind;
}

/// <summary>One track of an opened image, with the positions of the cue layout.</summary>
public sealed class DiscTrack
{
    internal DiscTrack(
        int number,
        CueTrackMode mode,
        int sectorSize,
        int fileOffset,
        int[] indices,
        int length,
        int postgap,
        bool pregapStored,
        string filePath,
        FileStream stream)
    {
        Number = number;
        Mode = mode;
        SectorSize = sectorSize;
        FileOffset = fileOffset;
        Indices = indices;
        Length = length;
        Postgap = postgap;
        PregapStored = pregapStored;
        FilePath = filePath;
        Stream = stream;
        FileLength = stream.Length;
    }

    /// <summary>Track number (1 to 99).</summary>
    public int Number { get; }

    /// <summary>Track mode.</summary>
    public CueTrackMode Mode { get; }

    /// <summary>True for an AUDIO track.</summary>
    public bool IsAudio => Mode == CueTrackMode.Audio;

    /// <summary>Stored bytes per sector in the file: 2352, or 2048 for a cooked track.</summary>
    public int SectorSize { get; }

    /// <summary>Absolute sector (LBA) of index 01, where the track data starts.</summary>
    public int StartLba => Indices[1];

    /// <summary>Absolute sector of index 00, the start of the pregap (equal to <see cref="StartLba" /> when there is none).</summary>
    public int PregapStartLba => Indices[0];

    /// <summary>Absolute sector of every index, from index 0 up to the highest INDEX number of the track.</summary>
    public IReadOnlyList<int> Indices { get; }

    /// <summary>Length in sectors from <see cref="PregapStartLba" /> to the start of the next track (or the end of the disc).</summary>
    public int Length { get; }

    /// <summary>
    /// POSTGAP in sectors. Not addressable: cueparser's model gives postgap sectors no sector number, so no LBA of the
    /// image lies in a postgap.
    /// </summary>
    public int Postgap { get; }

    /// <summary>True when the pregap is stored in the file (the sheet has an INDEX 00 line); false for a PREGAP command.</summary>
    public bool PregapStored { get; }

    /// <summary>Full path of the file holding the track.</summary>
    public string FilePath { get; }

    // Sector of the disc at which the file begins; the byte offset of an absolute sector is (lba - FileOffset) * SectorSize.
    internal int FileOffset { get; }

    internal FileStream Stream { get; }

    internal long FileLength { get; }
}
