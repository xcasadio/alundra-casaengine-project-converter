using PsxDiscImage.Sectors;

namespace PsxDiscImage.Cue;

/// <summary>
/// A cue sheet that parses but cannot be laid out on a disc, given the sizes of its files: a file is missing, an INDEX
/// lies past the end of its FILE, the disc is too large, or a FILE mixes stored sector sizes.
/// </summary>
public sealed class DiscLayoutException : FormatException
{
    /// <summary>Creates the exception.</summary>
    public DiscLayoutException(string reason)
        : base(reason)
    {
    }
}

/// <summary>
/// Position of one track on the disc, computed from the sheet and the sizes of its files with the semantics of
/// cueparser (<c>cueparser.c</c> and <c>disc.h</c>, MIT): absolute sector numbers count from the start of the first
/// FILE (the lead-in is not taken into account), a PREGAP command adds sectors that are not stored in any file, and
/// the first INDEX of a FILE cuts the sectors before it off the start of the file.
/// </summary>
public sealed class TrackLayout
{
    internal TrackLayout(CueTrack source, int sectorSize)
    {
        Source = source;
        SectorSize = sectorSize;
    }

    /// <summary>The sheet entry this layout belongs to.</summary>
    public CueTrack Source { get; }

    /// <summary>Track number (1 to 99).</summary>
    public int Number => Source.Number;

    /// <summary>Track mode.</summary>
    public CueTrackMode Mode => Source.Mode;

    /// <summary>True for an AUDIO track, false for a data track (cueparser's DATA).</summary>
    public bool IsAudio => Source.Mode == CueTrackMode.Audio;

    /// <summary>The FILE holding the track.</summary>
    public CueFile File => Source.File;

    /// <summary>Stored bytes per sector in the FILE: 2352, or 2048 for MODE1/2048.</summary>
    public int SectorSize { get; }

    /// <summary>
    /// Sector of the disc at which the FILE begins (cueparser's <c>fileOffset</c>); negative when the first INDEX of
    /// the FILE cuts sectors off its start. The FILE byte offset of an absolute sector is
    /// <c>(sector - FileOffset) * SectorSize</c>.
    /// </summary>
    public int FileOffset { get; internal set; }

    /// <summary>
    /// Absolute sector of every index, from index 0 up to the highest INDEX number of the track. Index 0 is the pregap
    /// start: the INDEX 00 line when the sheet gives one, otherwise derived from index 01 and not stored in any file.
    /// </summary>
    public IReadOnlyList<uint> Indices { get; internal set; } = [];

    /// <summary>
    /// Length in sectors, from index 0 to the index 0 of the next track (or the end of the disc), so including the
    /// pregap and excluding the postgap. Computed with unsigned wrap-around as in cueparser.
    /// </summary>
    public uint Length { get; internal set; }

    /// <summary>POSTGAP in sectors: counted neither in <see cref="Length" /> nor in any file.</summary>
    public uint Postgap { get; internal set; }

    /// <summary>True when the pregap (index 0 to index 1) is stored in the FILE, i.e. the sheet has an INDEX 00 line.</summary>
    public bool PregapStored => Source.HasExplicitIndex0;

    /// <summary>Length of the pregap in sectors (index 1 minus index 0), stored or not.</summary>
    public uint Pregap => unchecked(Indices[1] - Indices[0]);

    /// <summary>Byte offset in the FILE of index 01, where the track data starts (pcsx-redux's <c>byteOffset</c>).</summary>
    public long ByteOffset => ((long)Indices[1] - FileOffset) * SectorSize;

    /// <summary>Byte offset in the FILE of the first stored sector of the track: index 0 when the pregap is stored, else index 01.</summary>
    public long StoredStartByteOffset => ((long)Indices[PregapStored ? 0 : 1] - FileOffset) * SectorSize;
}

/// <summary>The layout of a whole disc.</summary>
public sealed class DiscLayout
{
    /// <summary>Largest disc, in sectors (exclusive): cueparser's <c>MAXSECTORS</c>, 0x40000000.</summary>
    public const long MaxSectors = 0x40000000;

    private DiscLayout(CueSheet sheet, List<TrackLayout> tracks, uint totalSectors)
    {
        Sheet = sheet;
        Tracks = tracks;
        TotalSectors = totalSectors;
    }

    /// <summary>The sheet this layout was computed from.</summary>
    public CueSheet Sheet { get; }

    /// <summary>One entry per track, in order: <c>Tracks[i].Number == i + 1</c>.</summary>
    public IReadOnlyList<TrackLayout> Tracks { get; }

    /// <summary>Size of the disc in sectors, pregaps that are not stored included, postgaps excluded.</summary>
    public uint TotalSectors { get; }

    /// <summary>Stored sector size of a mode: 2048 for MODE1/2048, 2352 otherwise.</summary>
    public static int StoredSectorSize(CueTrackMode mode) =>
        mode == CueTrackMode.Mode1Cooked2048 ? SectorSizes.UserData : SectorSizes.Raw;

    /// <summary>
    /// Lays the disc out. <paramref name="fileSize" /> returns the size in bytes of a FILE given its name as written in
    /// the sheet, or null when the file does not exist.
    /// </summary>
    /// <exception cref="DiscLayoutException">
    /// A file is missing (cueparser: "references a file that can't be found"); an INDEX lies past the end of its FILE
    /// ("INDEX past the end of its FILE"); the disc reaches <see cref="MaxSectors" /> ("disc is too large"); or a
    /// FILE mixes tracks of different stored sector sizes (not in cueparser, which has a single sector size; a
    /// consequence of accepting MODE1/2048).
    /// </exception>
    public static DiscLayout Compute(CueSheet sheet, Func<string, long?> fileSize)
    {
        ArgumentNullException.ThrowIfNull(sheet);
        ArgumentNullException.ThrowIfNull(fileSize);

        var tracks = new List<TrackLayout>(sheet.Tracks.Count);
        uint sector = 0; // cueparser's currentSectorNumber
        uint cutting = 0;
        long currentSize = 0; // bytes of the current FILE left after its cut
        long previousSize = 0;
        int currentSectorSize = SectorSizes.Raw;
        int previousSectorSize = SectorSizes.Raw;

        foreach (CueFile file in sheet.Files)
        {
            long size = fileSize(file.Name)
                ?? throw new DiscLayoutException($"cue sheet references a file that can't be found: \"{file.Name}\"");
            if (size < 0)
            {
                throw new DiscLayoutException($"file \"{file.Name}\" has a negative size");
            }

            previousSize = currentSize;
            previousSectorSize = currentSectorSize;
            currentSize = size;
            currentSectorSize = FileSectorSize(file);

            foreach (CueTrack source in file.Tracks)
            {
                if (source.StartsFile)
                {
                    sector = Advance(sector, previousSize, previousSectorSize);
                }

                var track = new TrackLayout(source, currentSectorSize);
                var indices = new uint[source.Indices[^1].Number + 1];
                uint pregap = unchecked((uint)source.PregapFrames);

                for (int i = 0; i < source.Indices.Count; i++)
                {
                    CueIndex index = source.Indices[i];
                    uint frames = unchecked((uint)index.Frames);
                    bool implicitIndex = i == 0 && index.Number == 1;

                    // Only the first INDEX of a FILE can cut its leading sectors; later tracks of the same FILE
                    // count from that cut.
                    if (source.StartsFile && i == 0)
                    {
                        if ((long)frames * currentSectorSize > currentSize)
                        {
                            throw new DiscLayoutException(
                                $"track {source.Number}: INDEX past the end of its FILE \"{file.Name}\"");
                        }

                        cutting = frames;
                        currentSize -= (long)frames * currentSectorSize;
                    }

                    uint position = unchecked(sector + frames - cutting);
                    indices[index.Number] = position;
                    if (implicitIndex)
                    {
                        indices[0] = position;
                        indices[1] = unchecked(position + pregap);
                        track.FileOffset = unchecked((int)indices[1] - (int)frames);
                        sector = unchecked(sector + pregap);
                    }
                    else if (index.Number == 0)
                    {
                        track.FileOffset = unchecked((int)position - (int)frames);
                    }
                }

                track.Indices = indices;
                track.Postgap = unchecked((uint)source.PostgapFrames);
                tracks.Add(track);
            }
        }

        for (int i = 1; i < tracks.Count; i++)
        {
            tracks[i - 1].Length = unchecked(tracks[i].Indices[0] - tracks[i - 1].Indices[0]);
        }

        sector = Advance(sector, currentSize, currentSectorSize);
        TrackLayout last = tracks[^1];
        last.Length = unchecked(sector - last.Indices[0]);

        return new DiscLayout(sheet, tracks, sector);
    }

    private static int FileSectorSize(CueFile file)
    {
        int size = StoredSectorSize(file.Tracks[0].Mode);
        foreach (CueTrack track in file.Tracks)
        {
            if (StoredSectorSize(track.Mode) != size)
            {
                throw new DiscLayoutException(
                    $"FILE \"{file.Name}\" mixes tracks with different stored sector sizes (track {track.Number})");
            }
        }

        return size;
    }

    // cueparser's advance_sectors: the file's size rounded up to whole sectors, bounded by MaxSectors.
    private static uint Advance(uint sector, long fileSize, int sectorSize)
    {
        long sectors = sector + (fileSize / sectorSize) + (fileSize % sectorSize != 0 ? 1 : 0);
        if (sectors >= MaxSectors)
        {
            throw new DiscLayoutException("cue sheet disc is too large");
        }

        return (uint)sectors;
    }
}
