using PsxDiscImage.Images;
using PsxDiscImage.Sectors;

namespace PsxDiscImage.Iso9660;

/// <summary>One sector of a file extent, as reported by <see cref="Iso9660FileSystem.EnumerateSectors" />.</summary>
/// <param name="Index">Zero-based index of the sector in the file.</param>
/// <param name="ImageLba">LBA of the sector in the image.</param>
/// <param name="Info">Classification, header and subheaders of the raw sector (<see cref="RawSector.Classify" />).</param>
public readonly record struct IsoFileSector(int Index, int ImageLba, SectorInfo Info);

public sealed partial class Iso9660FileSystem
{
    /// <summary>
    /// Opens the user data of a file as a read-only, seekable stream of exactly <see cref="IsoEntry.Size" /> bytes.
    /// <para>
    /// Each sector contributes 2048 bytes, whatever its form: Mode 2 (Form 1, Form 2 or undetermined form) gives bytes
    /// 24..2071 of the raw sector, Mode 1 gives bytes 16..2063, a cooked image gives its stored 2048-byte sector. A Form 2
    /// sector therefore gives its first 2048 data bytes only, as a 2048-byte-per-sector extraction does; use
    /// <see cref="OpenRawSectors" /> for the whole 2324 bytes. A sector without sync, of an unknown mode, in an audio
    /// track or not stored in the image raises <see cref="IOException" /> naming the LBA when read.
    /// </para>
    /// The stream does not own the <see cref="DiscImage" />: the image must outlive it. Not thread-safe.
    /// </summary>
    /// <exception cref="ArgumentNullException"><paramref name="entry" /> is null.</exception>
    /// <exception cref="ArgumentException"><paramref name="entry" /> is a directory.</exception>
    public Stream OpenUserData(IsoEntry entry)
    {
        CheckFile(entry);
        return new UserDataStream(Image, ImageLba(entry.Lba), entry.Size);
    }

    /// <summary>
    /// Opens the raw sectors of a file as a read-only, seekable stream of 2352 bytes per sector over
    /// <see cref="IsoEntry.SectorCount" /> sectors (the file size divided by 2048, rounded up): sync, header,
    /// subheaders, data and error-detection bytes as stored. The bytes are not interpreted, so a sector without sync is
    /// returned as stored; a sector not stored in the image raises <see cref="IOException" />.
    /// The stream does not own the <see cref="DiscImage" />: the image must outlive it. Not thread-safe.
    /// </summary>
    /// <exception cref="ArgumentNullException"><paramref name="entry" /> is null.</exception>
    /// <exception cref="ArgumentException"><paramref name="entry" /> is a directory.</exception>
    /// <exception cref="NotSupportedException">The image is cooked (2048-byte sectors): it has no raw sectors.</exception>
    public Stream OpenRawSectors(IsoEntry entry)
    {
        CheckFile(entry);
        CheckRaw(entry);
        return new RawSectorStream(Image, ImageLba(entry.Lba), entry.SectorCount);
    }

    /// <summary>
    /// Lists the sectors of a file with their image LBA and raw classification (kind, header, both subheaders), for
    /// consumers of Form 2 data. Reads one raw sector at a time into a single buffer allocated when enumeration starts.
    /// A sector without sync is listed with kind <see cref="SectorKind.NoSync" />; a sector not stored in the image
    /// raises <see cref="IOException" />. The image must outlive the enumeration. Not thread-safe.
    /// </summary>
    /// <exception cref="ArgumentNullException"><paramref name="entry" /> is null.</exception>
    /// <exception cref="ArgumentException"><paramref name="entry" /> is a directory.</exception>
    /// <exception cref="NotSupportedException">The image is cooked (2048-byte sectors): it has no raw sectors.</exception>
    public IEnumerable<IsoFileSector> EnumerateSectors(IsoEntry entry)
    {
        CheckFile(entry);
        CheckRaw(entry);
        return Enumerate(entry);
    }

    private IEnumerable<IsoFileSector> Enumerate(IsoEntry entry)
    {
        int first = ImageLba(entry.Lba);
        byte[] buffer = new byte[SectorSizes.Raw];
        for (int i = 0; i < entry.SectorCount; i++)
        {
            int lba = first + i;
            StreamSectors.ReadRaw(Image, lba, buffer);
            yield return new IsoFileSector(i, lba, RawSector.Classify(buffer, lba));
        }
    }

    private static void CheckFile(IsoEntry entry)
    {
        ArgumentNullException.ThrowIfNull(entry);
        if (entry.IsDirectory)
        {
            throw new ArgumentException($"\"{entry.Path}\" is a directory.", nameof(entry));
        }
    }

    private void CheckRaw(IsoEntry entry)
    {
        bool cooked = Image.Format == DiscImageFormat.CookedIso
            || (entry.SectorCount > 0
                && Image.TotalSectors > ImageLba(entry.Lba)
                && Image.TrackAt(ImageLba(entry.Lba)).SectorSize != SectorSizes.Raw);
        if (cooked)
        {
            throw new NotSupportedException(
                $"\"{entry.Path}\" is in an image stored in 2048-byte sectors: it has no raw sectors.");
        }
    }
}

// Sector reads shared by the streams: every failure is an IOException naming the LBA.
internal static class StreamSectors
{
    public static void ReadRaw(DiscImage image, int lba, byte[] raw)
    {
        bool stored;
        try
        {
            stored = image.ReadRawSector(lba, raw);
        }
        catch (ArgumentOutOfRangeException e)
        {
            throw new IOException($"LBA {lba}: outside the disc ({image.TotalSectors} sectors).", e);
        }
        catch (DiscImageFormatException e)
        {
            throw new IOException($"LBA {lba}: {e.Message}", e);
        }

        if (!stored)
        {
            throw new IOException($"LBA {lba}: the sector is not stored in the image.");
        }
    }

    // Copies the 2048 user-data bytes of the sector at `lba` to `destination` (2048 bytes); `raw` is a 2352-byte scratch.
    public static void ReadUserData2048(DiscImage image, int lba, byte[] raw, byte[] destination)
    {
        DiscTrack track;
        try
        {
            track = image.TrackAt(lba);
        }
        catch (ArgumentOutOfRangeException e)
        {
            throw new IOException($"LBA {lba}: outside the disc ({image.TotalSectors} sectors).", e);
        }

        if (track.IsAudio)
        {
            throw new IOException($"LBA {lba}: the sector is in audio track {track.Number}, which has no user data.");
        }

        if (track.SectorSize == SectorSizes.UserData)
        {
            Span<byte> whole = stackalloc byte[DiscImage.MaxUserDataLength];
            UserDataRead read;
            try
            {
                read = image.ReadUserData(lba, whole);
            }
            catch (DiscImageFormatException e)
            {
                throw new IOException($"LBA {lba}: {e.Message}", e);
            }

            if (read.Status != DataSectorStatus.Ok || read.Length != SectorSizes.UserData)
            {
                throw new IOException($"LBA {lba}: no user data ({read.Status}).");
            }

            whole[..SectorSizes.UserData].CopyTo(destination);
            return;
        }

        ReadRaw(image, lba, raw);
        SectorInfo info = RawSector.Classify(raw, lba);
        int start = info.Kind switch
        {
            SectorKind.Mode1 => SectorSizes.Mode1DataOffset,
            SectorKind.Mode2Form1 or SectorKind.Mode2Form2 or SectorKind.Mode2FormUndetermined => SectorSizes.Mode2DataOffset,
            SectorKind.NoSync => throw new IOException($"LBA {lba}: the sector has no sync pattern."),
            _ => throw new IOException($"LBA {lba}: the sector has unknown mode byte {info.ModeByte}."),
        };
        raw.AsSpan(start, SectorSizes.UserData).CopyTo(destination);
    }
}

// A read-only seekable stream over fixed-size sectors; subclasses fill one sector at a time.
internal abstract class SectorStreamBase : Stream
{
    private readonly byte[] _cache;
    private readonly long _length;
    private long _position;
    private int _cachedSector = -1;

    protected SectorStreamBase(int sectorSize, long length)
    {
        _cache = new byte[sectorSize];
        _length = length;
    }

    public override bool CanRead => true;

    public override bool CanSeek => true;

    public override bool CanWrite => false;

    public override long Length => _length;

    public override long Position
    {
        get => _position;
        set
        {
            ArgumentOutOfRangeException.ThrowIfNegative(value);
            _position = value;
        }
    }

    // Fills `destination` (one sector long) with the sector `index` of the file.
    protected abstract void FillSector(int index, byte[] destination);

    public override int Read(byte[] buffer, int offset, int count) => Read(buffer.AsSpan(offset, count));

    public override int Read(Span<byte> buffer)
    {
        int total = 0;
        while (!buffer.IsEmpty && _position < _length)
        {
            int index = checked((int)(_position / _cache.Length));
            int inSector = (int)(_position % _cache.Length);
            if (_cachedSector != index)
            {
                _cachedSector = -1;
                FillSector(index, _cache);
                _cachedSector = index;
            }

            int n = (int)Math.Min(Math.Min(buffer.Length, _cache.Length - inSector), _length - _position);
            _cache.AsSpan(inSector, n).CopyTo(buffer);
            buffer = buffer[n..];
            _position += n;
            total += n;
        }

        return total;
    }

    public override long Seek(long offset, SeekOrigin origin)
    {
        long target = origin switch
        {
            SeekOrigin.Begin => offset,
            SeekOrigin.Current => _position + offset,
            SeekOrigin.End => _length + offset,
            _ => throw new ArgumentOutOfRangeException(nameof(origin)),
        };
        if (target < 0)
        {
            throw new IOException("An attempt was made to seek before the beginning of the stream.");
        }

        _position = target;
        return target;
    }

    public override void Flush()
    {
    }

    public override void SetLength(long value) => throw new NotSupportedException("The stream is read-only.");

    public override void Write(byte[] buffer, int offset, int count) => throw new NotSupportedException("The stream is read-only.");
}

internal sealed class UserDataStream : SectorStreamBase
{
    private readonly DiscImage _image;
    private readonly int _firstLba;
    private readonly byte[] _raw = new byte[SectorSizes.Raw];

    public UserDataStream(DiscImage image, int firstLba, long size)
        : base(SectorSizes.UserData, size)
    {
        _image = image;
        _firstLba = firstLba;
    }

    protected override void FillSector(int index, byte[] destination) =>
        StreamSectors.ReadUserData2048(_image, _firstLba + index, _raw, destination);
}

internal sealed class RawSectorStream : SectorStreamBase
{
    private readonly DiscImage _image;
    private readonly int _firstLba;

    public RawSectorStream(DiscImage image, int firstLba, int sectorCount)
        : base(SectorSizes.Raw, (long)sectorCount * SectorSizes.Raw)
    {
        _image = image;
        _firstLba = firstLba;
    }

    protected override void FillSector(int index, byte[] destination) =>
        StreamSectors.ReadRaw(_image, _firstLba + index, destination);
}
