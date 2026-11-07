namespace PsxDiscImage.Iso9660;

/// <summary>The ISO 9660 structures of a disc are unreadable or violate what this reader supports; never a silent result.</summary>
public sealed class Iso9660Exception : FormatException
{
    /// <summary>Creates the exception.</summary>
    public Iso9660Exception(string message)
        : base(message)
    {
    }
}

/// <summary>
/// The CD-ROM XA system-use record of a directory record: 14 bytes, group id and user id (big-endian), attributes
/// (big-endian), the signature "XA", the file number and 5 reserved bytes.
/// </summary>
/// <param name="GroupId">Owner group id.</param>
/// <param name="UserId">Owner user id.</param>
/// <param name="Attributes">The 16 attribute bits (see the <c>Is…</c> helpers).</param>
/// <param name="FileNumber">The XA file number, matched by the file number of the subheaders of the file's sectors.</param>
public readonly record struct XaRecord(ushort GroupId, ushort UserId, ushort Attributes, byte FileNumber)
{
    /// <summary>Attribute bit 0x0800: the file's sectors are Mode 2 Form 1.</summary>
    public const ushort Form1Bit = 0x0800;

    /// <summary>Attribute bit 0x1000: the file's sectors are Mode 2 Form 2.</summary>
    public const ushort Form2Bit = 0x1000;

    /// <summary>Attribute bit 0x2000: the file is interleaved.</summary>
    public const ushort InterleavedBit = 0x2000;

    /// <summary>Attribute bit 0x4000: CD-DA file.</summary>
    public const ushort CddaBit = 0x4000;

    /// <summary>Attribute bit 0x8000: directory.</summary>
    public const ushort DirectoryBit = 0x8000;

    /// <summary>True when bit 0x0800 is set.</summary>
    public bool IsForm1 => (Attributes & Form1Bit) != 0;

    /// <summary>True when bit 0x1000 is set.</summary>
    public bool IsForm2 => (Attributes & Form2Bit) != 0;

    /// <summary>True when bit 0x2000 is set.</summary>
    public bool IsInterleaved => (Attributes & InterleavedBit) != 0;

    /// <summary>True when bit 0x4000 is set.</summary>
    public bool IsCdda => (Attributes & CddaBit) != 0;

    /// <summary>True when bit 0x8000 is set.</summary>
    public bool IsDirectory => (Attributes & DirectoryBit) != 0;
}

/// <summary>A file or directory of the ISO 9660 tree.</summary>
/// <param name="Path">Full path from the root with "/" separators, no version suffix ("/" for the root).</param>
/// <param name="Name">Name without the ";n" version suffix (empty for the root).</param>
/// <param name="Version">The n of a ";n" suffix, null when the name has none (directories never have one).</param>
/// <param name="Lba">First sector of the extent, as recorded: relative to the start of the data track (see <see cref="Iso9660FileSystem.ImageLba" />).</param>
/// <param name="Size">Data length in bytes as recorded in the directory record.</param>
/// <param name="IsDirectory">Directory flag (0x02) of the record.</param>
/// <param name="Xa">The CD-ROM XA record; null when the directory record has none (no "XA" signature) — nothing is guessed.</param>
public sealed record IsoEntry(string Path, string Name, int? Version, int Lba, long Size, bool IsDirectory, XaRecord? Xa)
{
    /// <summary>True when the directory record carries a CD-ROM XA record.</summary>
    public bool HasXa => Xa.HasValue;

    /// <summary>Sectors of the extent: the size divided by 2048, rounded up.</summary>
    public int SectorCount => checked((int)((Size + 2047) / 2048));
}

/// <summary>The fields of the primary volume descriptor that this reader uses.</summary>
/// <param name="Lba">Sector of the descriptor.</param>
/// <param name="SystemIdentifier">System identifier, trailing spaces removed.</param>
/// <param name="VolumeIdentifier">Volume identifier, trailing spaces removed.</param>
/// <param name="VolumeSpaceSize">Number of logical blocks of the volume.</param>
/// <param name="LogicalBlockSize">Always 2048 (anything else is an error).</param>
/// <param name="HasXaMarker">True when "CD-XA001" is at byte 1024 of the descriptor.</param>
public sealed record PrimaryVolumeDescriptor(
    int Lba,
    string SystemIdentifier,
    string VolumeIdentifier,
    long VolumeSpaceSize,
    int LogicalBlockSize,
    bool HasXaMarker);
