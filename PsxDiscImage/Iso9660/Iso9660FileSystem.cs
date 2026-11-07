using System.Buffers.Binary;
using System.Text;
using PsxDiscImage.Images;
using PsxDiscImage.Sectors;

namespace PsxDiscImage.Iso9660;

/// <summary>
/// The ISO 9660 file system of the first data track of a <see cref="DiscImage" />, read through
/// <see cref="DiscImage.ReadUserData" /> (ECMA-119; record layout checked against the field order of pcsx-redux
/// <c>iso9660-lowlevel.h</c>, no code adapted). The whole tree is read once by <see cref="Read" />.
/// <para>
/// Only a first data track starting at LBA 0 is supported (any other start raises <see cref="Iso9660Exception" />), so
/// ISO 9660 LBAs are LBAs of the image; <see cref="ImageLba" /> makes the mapping explicit.
/// </para>
/// <para>
/// Every structure this reader does not support raises <see cref="Iso9660Exception" />: a logical block size other than
/// 2048, a missing or malformed volume descriptor, a record that overruns its sector, a directory extent visited twice
/// (a loop or a shared extent), an entry with the multi-extent flag (0x80), a non-zero extended attribute record length,
/// an unreadable directory sector. A file whose name appears twice (several versions) is listed twice in
/// <see cref="Entries" />; <see cref="Find" /> returns the first one.
/// </para>
/// </summary>
public sealed partial class Iso9660FileSystem
{
    private const int FixedRecordLength = 33;
    private const int XaRecordLength = 14;
    private const int VolumeDescriptorBase = 16;
    private const byte DirectoryFlag = 0x02;
    private const byte MultiExtentFlag = 0x80;

    private static readonly byte[] StandardIdentifier = "CD001"u8.ToArray();
    private static readonly byte[] XaMarker = "CD-XA001"u8.ToArray();

    private readonly Dictionary<string, IsoEntry> _byPath;

    private Iso9660FileSystem(
        DiscImage image,
        int trackStartLba,
        PrimaryVolumeDescriptor volume,
        IsoEntry root,
        List<IsoEntry> entries,
        Dictionary<string, IsoEntry> byPath)
    {
        Image = image;
        TrackStartLba = trackStartLba;
        Volume = volume;
        Root = root;
        Entries = entries;
        _byPath = byPath;
    }

    /// <summary>The image this file system was read from.</summary>
    public DiscImage Image { get; }

    /// <summary>Image LBA of the first sector of the data track used; ISO 9660 LBAs are relative to it.</summary>
    public int TrackStartLba { get; }

    /// <summary>The primary volume descriptor.</summary>
    public PrimaryVolumeDescriptor Volume { get; }

    /// <summary>The root directory (path "/"); its record is in the primary volume descriptor and has no XA record.</summary>
    public IsoEntry Root { get; }

    /// <summary>Every directory and file below the root, in discovery order (a directory's entries in record order, directories read breadth first).</summary>
    public IReadOnlyList<IsoEntry> Entries { get; }

    /// <summary>Every file (not directory) below the root.</summary>
    public IEnumerable<IsoEntry> Files => Entries.Where(e => !e.IsDirectory);

    /// <summary>Converts an ISO 9660 LBA (relative to the data track) to an LBA of the image.</summary>
    public int ImageLba(int isoLba) => checked(TrackStartLba + isoLba);

    /// <summary>
    /// Looks an entry up by path, case-insensitively; "/" and "\" both separate, a leading and a trailing separator are
    /// optional, the ";n" version is not part of the path. Null when there is no such entry.
    /// </summary>
    public IsoEntry? Find(string path)
    {
        ArgumentNullException.ThrowIfNull(path);
        string normalized = Normalize(path);
        return _byPath.TryGetValue(normalized, out IsoEntry? entry) ? entry : null;
    }

    /// <summary>Reads the volume descriptors and the whole directory tree of the first data track.</summary>
    /// <exception cref="Iso9660Exception">The file system is absent, unsupported or malformed.</exception>
    public static Iso9660FileSystem Read(DiscImage image)
    {
        ArgumentNullException.ThrowIfNull(image);
        DiscTrack? track = image.Tracks.FirstOrDefault(t => !t.IsAudio)
            ?? throw new Iso9660Exception("The image has no data track.");
        int trackStart = track.StartLba;
        if (trackStart != 0)
        {
            // Every image this library is checked against has its data track at LBA 0. How ISO 9660 addresses relate
            // to the disc when the data track starts elsewhere (for example after audio tracks) is not established
            // here, so it is refused rather than guessed.
            throw new Iso9660Exception(
                $"The first data track (track {track.Number}) starts at LBA {trackStart}, not 0: not supported.");
        }

        var reader = new SectorReader(image, trackStart);

        PrimaryVolumeDescriptor volume = ReadVolumeDescriptors(reader, out ReadOnlyMemory<byte> rootRecord);
        IsoEntry root = ParseRootRecord(rootRecord.Span);

        var entries = new List<IsoEntry>();
        var byPath = new Dictionary<string, IsoEntry>(StringComparer.OrdinalIgnoreCase) { ["/"] = root };
        var visited = new HashSet<int> { root.Lba };
        var queue = new Queue<IsoEntry>();
        queue.Enqueue(root);
        while (queue.Count > 0)
        {
            IsoEntry directory = queue.Dequeue();
            foreach (IsoEntry entry in ReadDirectory(reader, directory))
            {
                if (entry.IsDirectory && !visited.Add(entry.Lba))
                {
                    throw new Iso9660Exception(
                        $"Directory \"{entry.Path}\": its extent (LBA {entry.Lba}) was already visited; " +
                        "the directory tree has a loop or two directories share an extent.");
                }

                entries.Add(entry);
                byPath.TryAdd(entry.Path, entry);
                if (entry.IsDirectory)
                {
                    queue.Enqueue(entry);
                }
            }
        }

        return new Iso9660FileSystem(image, trackStart, volume, root, entries, byPath);
    }

    private static string Normalize(string path)
    {
        string[] parts = path.Split(['/', '\\'], StringSplitOptions.RemoveEmptyEntries);
        return "/" + string.Join('/', parts);
    }

    // ---------------------------------------------------------------- volume descriptors

    private static PrimaryVolumeDescriptor ReadVolumeDescriptors(SectorReader reader, out ReadOnlyMemory<byte> rootRecord)
    {
        PrimaryVolumeDescriptor? pvd = null;
        rootRecord = default;
        for (int lba = VolumeDescriptorBase; lba < reader.SectorCount; lba++)
        {
            byte[] sector = reader.Read(lba, "volume descriptor");
            if (!sector.AsSpan(1, StandardIdentifier.Length).SequenceEqual(StandardIdentifier))
            {
                throw new Iso9660Exception(
                    $"LBA {lba} is not a volume descriptor (no \"CD001\" at byte 1) and no volume descriptor set terminator (type 255) came before it.");
            }

            byte type = sector[0];
            if (type == 255)
            {
                return pvd ?? throw new Iso9660Exception(
                    $"The volume descriptor set ends at LBA {lba} without a primary volume descriptor (type 1).");
            }

            if (type == 1 && pvd is null)
            {
                pvd = ParsePrimaryVolumeDescriptor(sector, lba);
                rootRecord = sector.AsMemory(156, 34).ToArray();
            }
        }

        throw new Iso9660Exception(
            $"No volume descriptor set terminator (type 255) found between LBA {VolumeDescriptorBase} and the end of the data track.");
    }

    private static PrimaryVolumeDescriptor ParsePrimaryVolumeDescriptor(byte[] sector, int lba)
    {
        int blockSize = BinaryPrimitives.ReadUInt16LittleEndian(sector.AsSpan(128, 2));
        if (blockSize != SectorSizes.UserData)
        {
            throw new Iso9660Exception(
                $"The primary volume descriptor at LBA {lba} has a logical block size of {blockSize}; only {SectorSizes.UserData} is supported.");
        }

        return new PrimaryVolumeDescriptor(
            lba,
            Text(sector.AsSpan(8, 32)),
            Text(sector.AsSpan(40, 32)),
            BinaryPrimitives.ReadUInt32LittleEndian(sector.AsSpan(80, 4)),
            blockSize,
            sector.AsSpan(1024, XaMarker.Length).SequenceEqual(XaMarker));
    }

    private static string Text(ReadOnlySpan<byte> field) =>
        Encoding.Latin1.GetString(field).TrimEnd(' ', '\0');

    private static IsoEntry ParseRootRecord(ReadOnlySpan<byte> record)
    {
        if (record[0] < 34 || (record[25] & DirectoryFlag) == 0)
        {
            throw new Iso9660Exception("The root directory record of the primary volume descriptor is malformed (length below 34 or not a directory).");
        }

        int lba = checked((int)BinaryPrimitives.ReadUInt32LittleEndian(record.Slice(2, 4)));
        long size = BinaryPrimitives.ReadUInt32LittleEndian(record.Slice(10, 4));
        return new IsoEntry("/", string.Empty, null, lba, size, true, null);
    }

    // ---------------------------------------------------------------- directories

    private static List<IsoEntry> ReadDirectory(SectorReader reader, IsoEntry directory)
    {
        var result = new List<IsoEntry>();
        if (directory.Size == 0)
        {
            throw new Iso9660Exception($"Directory \"{directory.Path}\" has a size of 0.");
        }

        int sectors = directory.SectorCount;
        for (int i = 0; i < sectors; i++)
        {
            byte[] sector = reader.Read(checked(directory.Lba + i), $"directory \"{directory.Path}\"");
            int end = (int)Math.Min(SectorSizes.UserData, directory.Size - (long)i * SectorSizes.UserData);
            int offset = 0;
            while (offset < end)
            {
                int length = sector[offset];
                if (length == 0)
                {
                    break; // no more records in this sector; records never cross a sector boundary
                }

                if (length < FixedRecordLength || offset + length > end)
                {
                    throw new Iso9660Exception(
                        $"Directory \"{directory.Path}\": record at byte {offset} of sector {i} has length {length}, " +
                        $"which is below {FixedRecordLength} or overruns the sector.");
                }

                IsoEntry? entry = ParseRecord(sector.AsSpan(offset, length), directory);
                if (entry is not null)
                {
                    result.Add(entry);
                }

                offset += length;
            }
        }

        return result;
    }

    // Returns null for the "." and ".." records.
    private static IsoEntry? ParseRecord(ReadOnlySpan<byte> record, IsoEntry parent)
    {
        int nameLength = record[32];
        if (FixedRecordLength + nameLength > record.Length)
        {
            throw new Iso9660Exception($"Directory \"{parent.Path}\": a record's file identifier ({nameLength} bytes) overruns the record ({record.Length} bytes).");
        }

        ReadOnlySpan<byte> id = record.Slice(FixedRecordLength, nameLength);
        if (nameLength == 1 && id[0] <= 1)
        {
            return null;
        }

        string rawName = Encoding.Latin1.GetString(id);
        string where = (parent.Path == "/" ? string.Empty : parent.Path) + "/" + rawName;
        byte flags = record[25];
        if ((flags & MultiExtentFlag) != 0)
        {
            throw new Iso9660Exception($"\"{where}\" has the multi-extent flag (0x80); multi-extent files are not supported.");
        }

        if (record[1] != 0)
        {
            throw new Iso9660Exception($"\"{where}\" has an extended attribute record ({record[1]} blocks); this is not supported.");
        }

        bool isDirectory = (flags & DirectoryFlag) != 0;
        int lba = checked((int)BinaryPrimitives.ReadUInt32LittleEndian(record.Slice(2, 4)));
        long size = BinaryPrimitives.ReadUInt32LittleEndian(record.Slice(10, 4));

        string name = rawName;
        int? version = null;
        int semicolon = rawName.LastIndexOf(';');
        if (!isDirectory && semicolon >= 0)
        {
            name = rawName[..semicolon];
            if (!int.TryParse(rawName.AsSpan(semicolon + 1), out int parsed))
            {
                throw new Iso9660Exception($"\"{where}\": the version after \";\" is not a number.");
            }

            version = parsed;
        }

        string path = (parent.Path == "/" ? string.Empty : parent.Path) + "/" + name;
        return new IsoEntry(path, name, version, lba, size, isDirectory, ParseXa(record, nameLength));
    }

    // The system use area starts after the identifier, plus one padding byte when the identifier length is even.
    private static XaRecord? ParseXa(ReadOnlySpan<byte> record, int nameLength)
    {
        int start = FixedRecordLength + nameLength + (nameLength % 2 == 0 ? 1 : 0);
        if (start + XaRecordLength > record.Length || record[start + 6] != (byte)'X' || record[start + 7] != (byte)'A')
        {
            return null;
        }

        return new XaRecord(
            BinaryPrimitives.ReadUInt16BigEndian(record.Slice(start, 2)),
            BinaryPrimitives.ReadUInt16BigEndian(record.Slice(start + 2, 2)),
            BinaryPrimitives.ReadUInt16BigEndian(record.Slice(start + 4, 2)),
            record[start + 8]);
    }

    // ---------------------------------------------------------------- sector access

    private sealed class SectorReader
    {
        private readonly DiscImage _image;
        private readonly int _base;
        private readonly byte[] _buffer = new byte[DiscImage.MaxUserDataLength];

        public SectorReader(DiscImage image, int trackStart)
        {
            _image = image;
            _base = trackStart;
        }

        // Sectors from the start of the data track to the end of the disc.
        public int SectorCount => _image.TotalSectors - _base;

        // Returns the shared buffer (user data in its first 2048 bytes); valid until the next call.
        public byte[] Read(int isoLba, string what)
        {
            if (isoLba < 0 || isoLba >= SectorCount)
            {
                throw new Iso9660Exception($"The {what} at LBA {isoLba} lies outside the data track ({SectorCount} sectors).");
            }

            UserDataRead read = _image.ReadUserData(_base + isoLba, _buffer);
            if (read.Status != DataSectorStatus.Ok)
            {
                throw new Iso9660Exception($"The {what} at LBA {isoLba} cannot be read: {read.Status}.");
            }

            return _buffer;
        }
    }
}
