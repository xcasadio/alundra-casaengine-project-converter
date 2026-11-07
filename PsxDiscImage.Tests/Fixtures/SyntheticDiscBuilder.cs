using System.Text;
using PsxDiscImage.Sectors;

namespace PsxDiscImage.Tests.Fixtures;

/// <summary>One file or directory of a synthetic disc, as the builder intended it.</summary>
/// <param name="Path">Path without version suffix, "/" separated, starting with "/".</param>
/// <param name="Lba">First sector of the extent.</param>
/// <param name="IsoSize">Size stored in the directory record (directories: sectors x 2048).</param>
/// <param name="SectorCount">Sectors in the extent (ceiling of IsoSize / 2048).</param>
/// <param name="XaAttributes">CD-ROM XA attributes of the record (big-endian in the system use area).</param>
/// <param name="XaFileNumber">CD-ROM XA file number of the record.</param>
/// <param name="Form1Sectors">Sectors of the extent that are Mode 2 Form 1 (directories: all).</param>
/// <param name="Form2Sectors">Sectors of the extent that are Mode 2 Form 2.</param>
public sealed record SyntheticEntry(
    string Path,
    bool IsDirectory,
    int Lba,
    int IsoSize,
    int SectorCount,
    ushort XaAttributes,
    byte XaFileNumber,
    int Form1Sectors,
    int Form2Sectors);

/// <summary>The model of one Mode 2 sector of a synthetic disc.</summary>
/// <param name="Payload">2048 bytes (Form 1) or 2324 bytes (Form 2).</param>
public sealed record SyntheticSector(bool Form2, byte FileNumber, byte Channel, byte Submode, byte Coding, byte[] Payload);

/// <summary>
/// A small PS1-style disc built from one model, rendered as a raw 2352 image (MODE2, EDC/ECC filled) or a cooked 2048
/// image (bytes 24..2071 of each raw sector). Test project only; it depends on no reader code.
/// </summary>
public sealed class SyntheticDisc
{
    /// <summary>CD-ROM XA attributes measured on the French Alundra disc (plan T4.1).</summary>
    public const ushort Form1FileAttributes = 0x0D55;

    public const ushort DirectoryAttributes = 0x8D55;
    public const ushort XaFileAttributes = 0x1555;
    public const ushort MovieAttributes = 0x3D55;

    public const int PrimaryVolumeDescriptorLba = 16;
    public const int TerminatorLba = 17;

    internal SyntheticDisc(
        IReadOnlyList<SyntheticSector> sectors,
        IReadOnlyList<SyntheticEntry> entries,
        int lPathTableLba,
        int mPathTableLba,
        int rootLba)
    {
        Sectors = sectors;
        Entries = entries;
        LPathTableLba = lPathTableLba;
        MPathTableLba = mPathTableLba;
        RootLba = rootLba;
    }

    public IReadOnlyList<SyntheticSector> Sectors { get; }

    /// <summary>All directories (breadth first, path table order) then all files, in the order they were allocated.</summary>
    public IReadOnlyList<SyntheticEntry> Entries { get; }

    public int SectorCount => Sectors.Count;

    public int LPathTableLba { get; }

    public int MPathTableLba { get; }

    public int RootLba { get; }

    public SyntheticEntry Entry(string path) => Entries.Single(e => e.Path == path);

    /// <summary>The raw 2352-byte MODE2 image: sync, header MSF = LBA + 150 in BCD, subheader twice, data, EDC/ECC.</summary>
    public byte[] RawImage()
    {
        var image = new byte[Sectors.Count * SectorSizes.Raw];
        for (int lba = 0; lba < Sectors.Count; lba++)
        {
            SyntheticSector model = Sectors[lba];
            Span<byte> sector = image.AsSpan(lba * SectorSizes.Raw, SectorSizes.Raw);
            for (int i = 1; i < 11; i++)
            {
                sector[i] = 0xFF;
            }

            Msf.FromLba(lba).ToBcd(sector.Slice(SectorSizes.HeaderMsfOffset, 3));
            sector[SectorSizes.HeaderModeOffset] = 2;
            byte[] subHeader = [model.FileNumber, model.Channel, model.Submode, model.Coding];
            subHeader.CopyTo(sector.Slice(SectorSizes.SubHeaderOffset));
            subHeader.CopyTo(sector.Slice(SectorSizes.SubHeaderCopyOffset));
            model.Payload.CopyTo(sector.Slice(SectorSizes.Mode2DataOffset));
            EdcEcc.Compute(sector);
        }

        return image;
    }

    /// <summary>The cooked 2048-byte image: bytes 24..2071 of each raw sector (Form 2 sectors keep their first 2048 data bytes).</summary>
    public byte[] CookedImage()
    {
        byte[] raw = RawImage();
        var image = new byte[Sectors.Count * SectorSizes.UserData];
        for (int lba = 0; lba < Sectors.Count; lba++)
        {
            Array.Copy(raw, lba * SectorSizes.Raw + SectorSizes.Mode2DataOffset, image, lba * SectorSizes.UserData, SectorSizes.UserData);
        }

        return image;
    }
}

/// <summary>
/// Writes a small PS1-style ISO 9660 disc with CD-ROM XA records (ECMA-119, 6th edition; field order of
/// pcsx-redux supportpsx/iso9660-lowlevel.h, MIT, used as a layout reference only, no code adapted).
/// Layout: sectors 0-15 empty Form 1 system area, 16 PVD, 17 set terminator, 18 L path table, 19 M path table, then the
/// directories (breadth first), then the files in tree order.
/// </summary>
public static class SyntheticDiscBuilder
{
    private const int XaRecordLength = 14;
    private const int DirectoryRecordFixedLength = 33;
    private const byte SubmodeData = 0x08;
    private const byte SubmodeRealTime = 0x40;
    private const byte SubmodeForm2 = 0x20;
    private const byte SubmodeEof = 0x80;
    private const byte SubmodeEor = 0x01;

    /// <summary>Number of tiny files in /DATA: enough records for its directory to span three sectors.</summary>
    public const int DataFileCount = 80;

    public static SyntheticDisc Build()
    {
        Node root = new("", isDirectory: true);
        Node data = root.Add(new Node("DATA", isDirectory: true));
        Node movie = root.Add(new Node("MOVIE", isDirectory: true));
        Node sub = data.Add(new Node("SUB", isDirectory: true));

        for (int i = 0; i < DataFileCount; i++)
        {
            data.Add(PlainFile($"N{i:000}.DAT;1", 100 + i));
        }

        sub.Add(PlainFile("DEEP.BIN;1", 10));
        movie.Add(Interleaved("MOVIE.MOV;1", 20, SyntheticDisc.MovieAttributes, fileNumber: 2, MovieSector));
        root.Add(PlainFile("ODD.BIN;1", 5000));
        root.Add(Interleaved("SOUND.XA;1", 16, SyntheticDisc.XaFileAttributes, fileNumber: 1, SoundSector));
        root.Add(PlainFile("SYSTEM.CNF;1", 70));

        List<Node> directories = [];
        List<Node> files = [];
        Collect(root, directories, files);

        // Directory sizes depend on record lengths only, so they are known before any LBA.
        foreach (Node directory in directories)
        {
            directory.Sectors = DirectoryLayout(directory).Count;
        }

        int lba = SyntheticDisc.TerminatorLba + 1;
        int lPathTable = lba++;
        int mPathTable = lba++;
        foreach (Node directory in directories)
        {
            directory.Lba = lba;
            lba += directory.Sectors;
        }

        foreach (Node file in files)
        {
            file.Lba = lba;
            lba += file.Sectors;
        }

        int total = lba;
        var sectors = new SyntheticSector[total];
        for (int i = 0; i < total; i++)
        {
            sectors[i] = Form1(new byte[SectorSizes.UserData]);
        }

        // Directories.
        foreach (Node directory in directories)
        {
            List<byte[]> pages = DirectoryLayout(directory);
            for (int i = 0; i < pages.Count; i++)
            {
                sectors[directory.Lba + i] = Form1(pages[i]);
            }
        }

        // Files.
        foreach (Node file in files)
        {
            for (int i = 0; i < file.Sectors; i++)
            {
                sectors[file.Lba + i] = file.Spec is null
                    ? Form1(file.Content!.AsSpan(i * SectorSizes.UserData, SectorSizes.UserData).ToArray())
                    : file.Spec(i, file.Lba + i);
            }
        }

        // Path tables and volume descriptors.
        byte[] pathTableL = PathTable(directories, bigEndian: false, out int pathTableSize);
        byte[] pathTableM = PathTable(directories, bigEndian: true, out _);
        sectors[lPathTable] = Form1(Pad(pathTableL));
        sectors[mPathTable] = Form1(Pad(pathTableM));
        sectors[SyntheticDisc.PrimaryVolumeDescriptorLba] = Form1(PrimaryVolumeDescriptor(total, pathTableSize, lPathTable, mPathTable, root));
        sectors[SyntheticDisc.TerminatorLba] = Form1(Terminator());

        var entries = new List<SyntheticEntry>();
        foreach (Node node in directories.Concat(files))
        {
            int form2 = 0;
            for (int i = 0; i < node.Sectors; i++)
            {
                if (sectors[node.Lba + i].Form2)
                {
                    form2++;
                }
            }

            entries.Add(new SyntheticEntry(
                node.Path,
                node.IsDirectory,
                node.Lba,
                node.IsoSize,
                node.Sectors,
                node.Attributes,
                node.XaFileNumber,
                node.Sectors - form2,
                form2));
        }

        return new SyntheticDisc(sectors, entries, lPathTable, mPathTable, root.Lba);
    }

    // ---------------------------------------------------------------- model

    private sealed class Node
    {
        public Node(string name, bool isDirectory)
        {
            Name = name;
            IsDirectory = isDirectory;
            Attributes = isDirectory ? SyntheticDisc.DirectoryAttributes : SyntheticDisc.Form1FileAttributes;
        }

        public string Name { get; }

        public bool IsDirectory { get; }

        public Node? Parent { get; private set; }

        public List<Node> Children { get; } = [];

        public ushort Attributes { get; init; }

        public byte XaFileNumber { get; init; }

        public byte[]? Content { get; init; }

        public int ByteSize { get; init; }

        public Func<int, int, SyntheticSector>? Spec { get; init; }

        public int Lba { get; set; }

        public int Sectors { get; set; }

        public int IsoSize => IsDirectory ? Sectors * SectorSizes.UserData : ByteSize;

        public string Path => Parent is null
            ? "/"
            : (Parent.Parent is null ? "" : Parent.Path) + "/" + Name.Split(';')[0];

        public Node Add(Node child)
        {
            child.Parent = this;
            Children.Add(child);
            return child;
        }
    }

    private static Node PlainFile(string name, int size)
    {
        int sectors = (size + SectorSizes.UserData - 1) / SectorSizes.UserData;
        byte[] content = new byte[sectors * SectorSizes.UserData];
        SectorBuilder.UserData(size, size).CopyTo(content, 0);
        return new Node(name, isDirectory: false) { ByteSize = size, Content = content, Sectors = sectors };
    }

    private static Node Interleaved(string name, int sectors, ushort attributes, byte fileNumber, Func<int, int, SyntheticSector> spec) =>
        new(name, isDirectory: false)
        {
            ByteSize = sectors * SectorSizes.UserData,
            Sectors = sectors,
            Attributes = attributes,
            XaFileNumber = fileNumber,
            Spec = spec,
        };

    // SOUND.XA: sector 3 of every group of 4 is Form 1 data, the others Form 2 audio on channels 0..2; the last sector ends the file.
    private static SyntheticSector SoundSector(int index, int lba)
    {
        bool last = index == 15;
        if (index % 4 == 3)
        {
            byte submode = (byte)(SubmodeData | SubmodeRealTime | (last ? SubmodeEof | SubmodeEor : 0));
            return new SyntheticSector(false, 1, 0, submode, 0, SectorBuilder.UserData(lba, SectorSizes.UserData));
        }

        byte audio = 0x04 | SubmodeForm2 | SubmodeRealTime;
        return new SyntheticSector(true, 1, (byte)(index % 4), audio, 0x01, SectorBuilder.UserData(lba, SectorSizes.Form2UserData));
    }

    // MOVIE.MOV: sector 0 of every group of 5 is Form 1 data, the others Form 2 video on channel 0; the last sector ends the file.
    private static SyntheticSector MovieSector(int index, int lba)
    {
        bool last = index == 19;
        if (index % 5 == 0)
        {
            return new SyntheticSector(false, 2, 0, SubmodeData | SubmodeRealTime, 0, SectorBuilder.UserData(lba, SectorSizes.UserData));
        }

        byte video = (byte)(0x02 | SubmodeForm2 | SubmodeRealTime | (last ? SubmodeEof | SubmodeEor : 0));
        return new SyntheticSector(true, 2, 0, video, 0, SectorBuilder.UserData(lba, SectorSizes.Form2UserData));
    }

    private static SyntheticSector Form1(byte[] payload) =>
        new(false, 0, 0, SubmodeData, 0, payload);

    private static void Collect(Node directory, List<Node> directories, List<Node> files)
    {
        // Breadth first: path table order is level, then parent number, then name.
        var queue = new Queue<Node>();
        queue.Enqueue(directory);
        while (queue.Count > 0)
        {
            Node current = queue.Dequeue();
            directories.Add(current);
            current.Children.Sort((a, b) => string.CompareOrdinal(a.Name, b.Name));
            foreach (Node child in current.Children)
            {
                if (child.IsDirectory)
                {
                    queue.Enqueue(child);
                }
            }
        }

        // Files in directory order so the allocation reads like a mastering tool's.
        foreach (Node d in directories)
        {
            files.AddRange(d.Children.Where(c => !c.IsDirectory));
        }
    }

    // ---------------------------------------------------------------- ISO 9660 records

    private static int RecordLength(int nameLength) =>
        DirectoryRecordFixedLength + nameLength + (nameLength % 2 == 0 ? 1 : 0) + XaRecordLength;

    /// <summary>Directory content as 2048-byte pages; a record never crosses a page.</summary>
    private static List<byte[]> DirectoryLayout(Node directory)
    {
        var records = new List<byte[]>
        {
            DirectoryRecord([0], directory.Lba, directory.IsoSize, directory, isDirectory: true),
            DirectoryRecord([1], (directory.Parent ?? directory).Lba, (directory.Parent ?? directory).IsoSize, directory.Parent ?? directory, isDirectory: true),
        };

        foreach (Node child in directory.Children)
        {
            records.Add(DirectoryRecord(Encoding.ASCII.GetBytes(child.Name), child.Lba, child.IsoSize, child, child.IsDirectory));
        }

        var pages = new List<byte[]> { new byte[SectorSizes.UserData] };
        int offset = 0;
        foreach (byte[] record in records)
        {
            if (offset + record.Length > SectorSizes.UserData)
            {
                pages.Add(new byte[SectorSizes.UserData]);
                offset = 0;
            }

            record.CopyTo(pages[^1], offset);
            offset += record.Length;
        }

        return pages;
    }

    private static byte[] DirectoryRecord(byte[] name, int lba, int size, Node xaSource, bool isDirectory)
    {
        int length = RecordLength(name.Length);
        var record = new byte[length];
        record[0] = (byte)length;
        record[1] = 0; // extended attribute record length
        BothEndian32(record, 2, lba);
        BothEndian32(record, 10, size);
        RecordingDate(record, 18);
        record[25] = (byte)(isDirectory ? 0x02 : 0x00);
        record[26] = 0; // file unit size
        record[27] = 0; // interleave gap size
        BothEndian16(record, 28, 1); // volume sequence number
        record[32] = (byte)name.Length;
        name.CopyTo(record, 33);
        int systemUse = length - XaRecordLength;
        // Group id 0, user id 0 (big-endian), attributes (big-endian), "XA", file number, 5 reserved bytes.
        record[systemUse + 4] = (byte)(xaSource.Attributes >> 8);
        record[systemUse + 5] = (byte)xaSource.Attributes;
        record[systemUse + 6] = (byte)'X';
        record[systemUse + 7] = (byte)'A';
        record[systemUse + 8] = xaSource.XaFileNumber;
        return record;
    }

    private static void RecordingDate(byte[] buffer, int at)
    {
        // 1998-01-01 12:00:00, GMT offset 0 (years since 1900).
        byte[] date = [98, 1, 1, 12, 0, 0, 0];
        date.CopyTo(buffer, at);
    }

    private static void BothEndian32(byte[] buffer, int at, int value)
    {
        BitConverter.TryWriteBytes(buffer.AsSpan(at, 4), value);
        buffer[at + 4] = (byte)(value >> 24);
        buffer[at + 5] = (byte)(value >> 16);
        buffer[at + 6] = (byte)(value >> 8);
        buffer[at + 7] = (byte)value;
    }

    private static void BothEndian16(byte[] buffer, int at, int value)
    {
        buffer[at] = (byte)value;
        buffer[at + 1] = (byte)(value >> 8);
        buffer[at + 2] = (byte)(value >> 8);
        buffer[at + 3] = (byte)value;
    }

    private static byte[] PathTable(List<Node> directories, bool bigEndian, out int size)
    {
        using var stream = new MemoryStream();
        foreach (Node directory in directories)
        {
            byte[] id = directory.Parent is null ? [0] : Encoding.ASCII.GetBytes(directory.Name);
            int parentNumber = directory.Parent is null ? 1 : directories.IndexOf(directory.Parent) + 1;
            stream.WriteByte((byte)id.Length);
            stream.WriteByte(0);
            Span<byte> numbers = new byte[6];
            if (bigEndian)
            {
                System.Buffers.Binary.BinaryPrimitives.WriteInt32BigEndian(numbers, directory.Lba);
                System.Buffers.Binary.BinaryPrimitives.WriteUInt16BigEndian(numbers[4..], (ushort)parentNumber);
            }
            else
            {
                System.Buffers.Binary.BinaryPrimitives.WriteInt32LittleEndian(numbers, directory.Lba);
                System.Buffers.Binary.BinaryPrimitives.WriteUInt16LittleEndian(numbers[4..], (ushort)parentNumber);
            }

            stream.Write(numbers);
            stream.Write(id);
            if (id.Length % 2 == 1)
            {
                stream.WriteByte(0);
            }
        }

        // Size recorded in the PVD excludes the padding of the last sector.
        size = (int)stream.Length;
        return stream.ToArray();
    }

    private static byte[] Pad(byte[] content)
    {
        var page = new byte[SectorSizes.UserData];
        content.CopyTo(page, 0);
        return page;
    }

    private static byte[] Terminator()
    {
        var sector = new byte[SectorSizes.UserData];
        sector[0] = 255;
        "CD001"u8.CopyTo(sector.AsSpan(1));
        sector[6] = 1;
        return sector;
    }

    private static byte[] PrimaryVolumeDescriptor(int volumeSpace, int pathTableSize, int lPath, int mPath, Node root)
    {
        var pvd = new byte[SectorSizes.UserData];
        pvd[0] = 1;
        "CD001"u8.CopyTo(pvd.AsSpan(1));
        pvd[6] = 1;
        Text(pvd, 8, 32, "PLAYSTATION");
        Text(pvd, 40, 32, "SYNTHETIC");
        BothEndian32(pvd, 80, volumeSpace);
        BothEndian16(pvd, 120, 1); // volume set size
        BothEndian16(pvd, 124, 1); // volume sequence number
        BothEndian16(pvd, 128, SectorSizes.UserData); // logical block size
        BothEndian32(pvd, 132, pathTableSize);
        BitConverter.TryWriteBytes(pvd.AsSpan(140, 4), lPath);
        // Optional L path table location (144) stays 0.
        System.Buffers.Binary.BinaryPrimitives.WriteInt32BigEndian(pvd.AsSpan(148, 4), mPath);
        // Optional M path table location (152) stays 0.

        // Root directory record (34 bytes, no system use area, as ECMA-119 8.4.18 fixes it).
        var rootRecord = new byte[34];
        rootRecord[0] = 34;
        BothEndian32(rootRecord, 2, root.Lba);
        BothEndian32(rootRecord, 10, root.IsoSize);
        RecordingDate(rootRecord, 18);
        rootRecord[25] = 0x02;
        BothEndian16(rootRecord, 28, 1);
        rootRecord[32] = 1;
        rootRecord[33] = 0;
        rootRecord.CopyTo(pvd, 156);

        Text(pvd, 190, 128, "SYNTHETIC");
        Text(pvd, 318, 128, "");
        Text(pvd, 446, 128, "");
        Text(pvd, 574, 128, "PSXDISCIMAGE TESTS");
        Text(pvd, 702, 37, "");
        Text(pvd, 739, 37, "");
        Text(pvd, 776, 37, "");
        LongDate(pvd, 813, "1998010112000000");
        LongDate(pvd, 830, "1998010112000000");
        LongDate(pvd, 847, "0000000000000000");
        LongDate(pvd, 864, "0000000000000000");
        pvd[881] = 1; // file structure version
        "CD-XA001"u8.CopyTo(pvd.AsSpan(1024));
        return pvd;
    }

    private static void Text(byte[] buffer, int at, int length, string text)
    {
        Array.Fill(buffer, (byte)' ', at, length);
        Encoding.ASCII.GetBytes(text).CopyTo(buffer, at);
    }

    private static void LongDate(byte[] buffer, int at, string digits)
    {
        Encoding.ASCII.GetBytes(digits).CopyTo(buffer, at);
        buffer[at + 16] = 0; // GMT offset
    }
}
