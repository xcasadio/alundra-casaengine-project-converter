using PsxDiscImage.Cue;
using PsxDiscImage.Sectors;

namespace PsxDiscImage.Images;

/// <summary>
/// An opened PlayStation disc image: a <c>.cue</c> sheet with its BINARY files, a lone raw <c>.bin</c>/<c>.img</c>, or a
/// cooked <c>.iso</c>.
/// <para>
/// Sectors are addressed by LBA, counted as in cueparser's model (<see cref="DiscLayout" />): from the start of the
/// first file, the 150-sector lead-in not included, so LBA 16 is the ISO 9660 primary volume descriptor.
/// </para>
/// <para>
/// Not thread-safe: reads share one file position per file and one scratch sector. Reads allocate nothing; files are
/// read through buffered <see cref="FileStream" />s, opened by <see cref="Open" /> and closed by <see cref="Dispose" />.
/// </para>
/// <para>
/// A <c>.cue</c> file is read with <see cref="File.ReadAllText(string)" />: a BOM (UTF-8, UTF-16, UTF-32) is honoured
/// and removed, and text without BOM is decoded as UTF-8. File names written in another code page (for example
/// Windows-1252 accents without BOM) are therefore decoded wrongly and may not match the file on disk.
/// </para>
/// </summary>
public sealed class DiscImage : IDisposable
{
    /// <summary>The largest user-data size of a sector (Mode 2 Form 2), and the least size of a <see cref="ReadUserData" /> destination.</summary>
    public const int MaxUserDataLength = SectorSizes.Form2UserData;

    private static readonly byte[] IsoSignature = "CD001"u8.ToArray();

    private readonly List<FileStream> _streams;
    private readonly DiscTrack[] _tracks;
    private readonly byte[] _scratch = new byte[SectorSizes.Raw];
    private bool _disposed;

    private DiscImage(string path, DiscImageFormat format, DiscTrack[] tracks, int totalSectors, List<FileStream> streams)
    {
        Path = path;
        Format = format;
        _tracks = tracks;
        TotalSectors = totalSectors;
        _streams = streams;
    }

    /// <summary>Full path the image was opened from.</summary>
    public string Path { get; }

    /// <summary>How the image was opened.</summary>
    public DiscImageFormat Format { get; }

    /// <summary>The tracks in order; <c>Tracks[i].Number == i + 1</c>.</summary>
    public IReadOnlyList<DiscTrack> Tracks => _tracks;

    /// <summary>
    /// Number of sectors of the disc, not-stored pregaps included, postgaps excluded. Valid LBAs are 0 to
    /// <c>TotalSectors - 1</c>.
    /// </summary>
    public int TotalSectors { get; }

    /// <summary>
    /// Opens an image. A path ending in <c>.cue</c> (any case) is a cue sheet; any other path is a lone image whose
    /// format is decided by its content (plan P4), never by its size or extension: a raw image has a sync pattern
    /// (<c>00 FF×10 00</c>) and the same mode byte 1 or 2 in its sectors 0 and 16, a cooked image has the signature
    /// "CD001" at byte 16 * 2048 + 1.
    /// </summary>
    /// <exception cref="FileNotFoundException">The image, or a file the sheet references, does not exist.</exception>
    /// <exception cref="DiscImageFormatException">
    /// The content is neither a raw nor a cooked image, a sheet FILE is not BINARY (audio files are not decoded), or a
    /// raw/cooked file is not a whole number of sectors.
    /// </exception>
    /// <exception cref="FormatException">The sheet is malformed (<see cref="CueParseException" />) or cannot be laid out (<see cref="DiscLayoutException" />).</exception>
    public static DiscImage Open(string path)
    {
        ArgumentException.ThrowIfNullOrEmpty(path);
        string full = System.IO.Path.GetFullPath(path);
        if (!File.Exists(full))
        {
            throw new FileNotFoundException($"Disc image not found: \"{full}\"", full);
        }

        return string.Equals(System.IO.Path.GetExtension(full), ".cue", StringComparison.OrdinalIgnoreCase)
            ? OpenCue(full)
            : OpenLone(full);
    }

    private static FileStream OpenStream(string path) =>
        new(path, FileMode.Open, FileAccess.Read, FileShare.Read, bufferSize: 16 * 1024);

    private static DiscImage OpenCue(string cuePath)
    {
        CueSheet sheet = CueSheetParser.Parse(File.ReadAllText(cuePath));

        foreach (CueFile file in sheet.Files)
        {
            if (file.Type != CueFileType.Binary)
            {
                throw new DiscImageFormatException(
                    $"cue sheet \"{cuePath}\": FILE \"{file.Name}\" has type {file.Type.ToString().ToUpperInvariant()}; " +
                    "only BINARY files can be read (audio files are not decoded).");
            }
        }

        string folder = System.IO.Path.GetDirectoryName(cuePath)!;
        string Resolve(string name) => System.IO.Path.Combine(folder, name);

        long? SizeOf(string name)
        {
            string resolved = Resolve(name);
            var info = new FileInfo(resolved);
            return info.Exists
                ? info.Length
                : throw new FileNotFoundException(
                    $"cue sheet \"{cuePath}\" references a file that can't be found: \"{name}\" (looked for \"{resolved}\")", resolved);
        }

        DiscLayout layout = DiscLayout.Compute(sheet, SizeOf);

        var streams = new List<FileStream>();
        try
        {
            var byFile = new Dictionary<CueFile, FileStream>();
            foreach (CueFile file in sheet.Files)
            {
                FileStream stream = OpenStream(Resolve(file.Name));
                streams.Add(stream);
                byFile[file] = stream;
            }

            var tracks = new DiscTrack[layout.Tracks.Count];
            for (int i = 0; i < tracks.Length; i++)
            {
                TrackLayout t = layout.Tracks[i];
                var indices = new int[t.Indices.Count];
                for (int j = 0; j < indices.Length; j++)
                {
                    indices[j] = unchecked((int)t.Indices[j]);
                }

                tracks[i] = new DiscTrack(
                    t.Number, t.Mode, t.SectorSize, t.FileOffset, indices, unchecked((int)t.Length),
                    unchecked((int)t.Postgap), t.PregapStored, Resolve(t.File.Name), byFile[t.File]);
            }

            return new DiscImage(cuePath, DiscImageFormat.Cue, tracks, (int)layout.TotalSectors, streams);
        }
        catch
        {
            foreach (FileStream stream in streams)
            {
                stream.Dispose();
            }

            throw;
        }
    }

    private static DiscImage OpenLone(string path)
    {
        FileStream stream = OpenStream(path);
        try
        {
            long length = stream.Length;
            Span<byte> header = stackalloc byte[SectorSizes.Mode1DataOffset];
            DiscImageFormat format;
            CueTrackMode mode;
            int sectorSize;

            // Raw: sync pattern and a mode byte of 1 or 2, equal, in sectors 0 and 16.
            long rawSector16 = 16L * SectorSizes.Raw;
            if (length >= rawSector16 + header.Length
                && ReadHeader(stream, 0, header, out byte mode0)
                && ReadHeader(stream, rawSector16, header, out byte mode16))
            {
                if (mode0 != mode16 || (mode0 != 1 && mode0 != 2))
                {
                    throw new DiscImageFormatException(
                        $"\"{path}\": raw sectors 0 and 16 have sync patterns but mode bytes {mode0} and {mode16}; " +
                        "expected the same mode, 1 or 2.");
                }

                format = DiscImageFormat.RawBin;
                mode = mode0 == 1 ? CueTrackMode.Mode1Raw2352 : CueTrackMode.Mode2Raw2352;
                sectorSize = SectorSizes.Raw;
            }
            else if (length >= 16L * SectorSizes.UserData + 1 + IsoSignature.Length
                     && HasIsoSignature(stream))
            {
                format = DiscImageFormat.CookedIso;
                mode = CueTrackMode.Mode1Cooked2048;
                sectorSize = SectorSizes.UserData;
            }
            else
            {
                throw new DiscImageFormatException(
                    $"\"{path}\" is not a recognised disc image ({length} bytes): neither raw sectors 0 and 16 with a sync " +
                    "pattern and mode byte, nor the \"CD001\" signature at byte 16 * 2048 + 1.");
            }

            if (length % sectorSize != 0)
            {
                throw new DiscImageFormatException(
                    $"\"{path}\": {length} bytes is not a whole number of {sectorSize}-byte sectors.");
            }

            int sectors = checked((int)(length / sectorSize));
            var track = new DiscTrack(1, mode, sectorSize, 0, [0, 0], sectors, 0, false, path, stream);
            return new DiscImage(path, format, [track], sectors, [stream]);
        }
        catch
        {
            stream.Dispose();
            throw;
        }
    }

    // Reads 16 bytes at `position`; true when they start with the sync pattern (mode byte returned).
    private static bool ReadHeader(FileStream stream, long position, Span<byte> header, out byte mode)
    {
        stream.Position = position;
        stream.ReadExactly(header);
        mode = header[SectorSizes.HeaderModeOffset];
        return RawSector.HasSync(header);
    }

    private static bool HasIsoSignature(FileStream stream)
    {
        Span<byte> signature = stackalloc byte[5];
        stream.Position = 16L * SectorSizes.UserData + 1;
        stream.ReadExactly(signature);
        return signature.SequenceEqual(IsoSignature);
    }

    /// <summary>The track containing <paramref name="lba" />, pregap included.</summary>
    /// <exception cref="ArgumentOutOfRangeException"><paramref name="lba" /> is outside the disc.</exception>
    public DiscTrack TrackAt(int lba)
    {
        CheckRange(lba);
        for (int i = _tracks.Length - 1; i > 0; i--)
        {
            if (lba >= _tracks[i].PregapStartLba)
            {
                return _tracks[i];
            }
        }

        return _tracks[0];
    }

    /// <summary>
    /// True when the sector is stored in a file. False for the pregap of a track given by a PREGAP command, which
    /// exists on the disc but not in the image (cueparser's model, <c>cueparser.c:492-599</c>: the pregap adds sector
    /// numbers and no file bytes).
    /// </summary>
    /// <exception cref="ArgumentOutOfRangeException"><paramref name="lba" /> is outside the disc.</exception>
    public bool IsStored(int lba) => Locate(lba, out _, out _);

    /// <summary>
    /// Copies the 2352 bytes of a stored sector to <paramref name="destination" /> (at least 2352 bytes). Only tracks
    /// stored in 2352-byte sectors have raw sectors.
    /// </summary>
    /// <returns>True; false, with nothing copied, when the sector is not stored (see <see cref="IsStored" />).</returns>
    /// <exception cref="NotSupportedException">The sector belongs to a cooked (2048-byte) track.</exception>
    /// <exception cref="ArgumentOutOfRangeException"><paramref name="lba" /> is outside the disc.</exception>
    /// <exception cref="ArgumentException"><paramref name="destination" /> is shorter than 2352 bytes.</exception>
    /// <exception cref="DiscImageFormatException">The file ends before the end of the sector.</exception>
    public bool ReadRawSector(int lba, Span<byte> destination)
    {
        ThrowIfDisposed();
        if (destination.Length < SectorSizes.Raw)
        {
            throw new ArgumentException("A raw sector is 2352 bytes.", nameof(destination));
        }

        bool stored = Locate(lba, out DiscTrack track, out long offset);
        if (track.SectorSize != SectorSizes.Raw)
        {
            throw new NotSupportedException(
                $"LBA {lba} is in track {track.Number}, which is stored in {track.SectorSize}-byte sectors: it has no raw sector.");
        }

        if (!stored)
        {
            return false;
        }

        ReadStored(track, offset, destination[..SectorSizes.Raw], lba);
        return true;
    }

    /// <summary>
    /// Copies the user data of a data sector to <paramref name="destination" /> (at least
    /// <see cref="MaxUserDataLength" /> bytes), whatever the track or file: a cooked sector is returned whole (2048
    /// bytes); a raw Mode 1 sector gives 2048 bytes at offset 16; Mode 2 Form 1 gives 2048 bytes at offset 24; Mode 2
    /// Form 2 gives 2324 bytes at offset 24. The raw sector is classified by its content
    /// (<see cref="RawSector.Classify" />). An audio track, a sector without sync, one of undetermined form, one of an
    /// unknown mode, and a sector that is not stored are reported in the result with nothing copied: no form or
    /// offset is guessed.
    /// </summary>
    /// <exception cref="ArgumentOutOfRangeException"><paramref name="lba" /> is outside the disc.</exception>
    /// <exception cref="ArgumentException"><paramref name="destination" /> is shorter than <see cref="MaxUserDataLength" />.</exception>
    /// <exception cref="DiscImageFormatException">The file ends before the end of the sector.</exception>
    public UserDataRead ReadUserData(int lba, Span<byte> destination)
    {
        ThrowIfDisposed();
        if (destination.Length < MaxUserDataLength)
        {
            throw new ArgumentException($"The destination must hold {MaxUserDataLength} bytes.", nameof(destination));
        }

        if (!Locate(lba, out DiscTrack track, out long offset))
        {
            return new UserDataRead(DataSectorStatus.NotStored, null, 0);
        }

        if (track.IsAudio)
        {
            return new UserDataRead(DataSectorStatus.AudioTrack, null, 0);
        }

        if (track.SectorSize == SectorSizes.UserData)
        {
            ReadStored(track, offset, destination[..SectorSizes.UserData], lba);
            return new UserDataRead(DataSectorStatus.Ok, null, SectorSizes.UserData);
        }

        ReadStored(track, offset, _scratch, lba);
        SectorInfo info = RawSector.Classify(_scratch, lba);
        int start;
        int length;
        switch (info.Kind)
        {
            case SectorKind.Mode1:
                start = SectorSizes.Mode1DataOffset;
                length = SectorSizes.UserData;
                break;
            case SectorKind.Mode2Form1:
                start = SectorSizes.Mode2DataOffset;
                length = SectorSizes.UserData;
                break;
            case SectorKind.Mode2Form2:
                start = SectorSizes.Mode2DataOffset;
                length = SectorSizes.Form2UserData;
                break;
            case SectorKind.NoSync:
                return new UserDataRead(DataSectorStatus.NoSync, info, 0);
            case SectorKind.Mode2FormUndetermined:
                return new UserDataRead(DataSectorStatus.FormUndetermined, info, 0);
            default:
                return new UserDataRead(DataSectorStatus.UnknownMode, info, 0);
        }

        _scratch.AsSpan(start, length).CopyTo(destination);
        return new UserDataRead(DataSectorStatus.Ok, info, length);
    }

    /// <summary>Closes the files. Safe to call more than once.</summary>
    public void Dispose()
    {
        if (_disposed)
        {
            return;
        }

        _disposed = true;
        foreach (FileStream stream in _streams)
        {
            stream.Dispose();
        }
    }

    private void CheckRange(int lba)
    {
        if (lba < 0 || lba >= TotalSectors)
        {
            throw new ArgumentOutOfRangeException(nameof(lba), lba, $"LBA is outside the disc (0 to {TotalSectors - 1}).");
        }
    }

    // Finds the track of an LBA and, when the sector is stored, its byte offset in the track's file.
    private bool Locate(int lba, out DiscTrack track, out long offset)
    {
        track = TrackAt(lba);
        offset = 0;
        if (lba < track.StartLba && !track.PregapStored)
        {
            return false;
        }

        offset = ((long)lba - track.FileOffset) * track.SectorSize;
        return true;
    }

    private void ReadStored(DiscTrack track, long offset, Span<byte> destination, int lba)
    {
        ThrowIfDisposed();
        if (offset < 0 || offset + destination.Length > track.FileLength)
        {
            throw new DiscImageFormatException(
                $"LBA {lba}: sector at byte {offset} of \"{track.FilePath}\" lies beyond the end of the file ({track.FileLength} bytes).");
        }

        track.Stream.Position = offset;
        track.Stream.ReadExactly(destination);
    }

    private void ThrowIfDisposed() => ObjectDisposedException.ThrowIf(_disposed, this);
}
