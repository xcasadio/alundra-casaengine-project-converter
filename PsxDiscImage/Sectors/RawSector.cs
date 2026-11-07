namespace PsxDiscImage.Sectors;

/// <summary>Classification of a raw 2352-byte sector.</summary>
public enum SectorKind
{
    /// <summary>No sync pattern (00 FF x10 00): audio or unknown content.</summary>
    NoSync,

    /// <summary>Sync present, mode byte 1.</summary>
    Mode1,

    /// <summary>Sync present, mode byte 2, both subheader copies equal, Form 2 bit clear.</summary>
    Mode2Form1,

    /// <summary>Sync present, mode byte 2, both subheader copies equal, Form 2 bit set.</summary>
    Mode2Form2,

    /// <summary>
    /// Sync present, mode byte 2, but the two subheader copies (bytes 16-19 and 20-23) differ: the form is
    /// undetermined and is never defaulted to Form 1 or Form 2 (same choice as pcsx-redux src/cdrom/file.cc, read only).
    /// </summary>
    Mode2FormUndetermined,

    /// <summary>Sync present, mode byte neither 1 nor 2.</summary>
    UnknownMode,
}

/// <summary>Result of <see cref="RawSector.Classify"/>.</summary>
/// <param name="Kind">The sector kind.</param>
/// <param name="HeaderMsf">The raw BCD MSF bytes of the header (meaningful when sync is present).</param>
/// <param name="ModeByte">The mode byte of the header (meaningful when sync is present).</param>
/// <param name="HeaderMsfMismatch">
/// True when sync is present and the header MSF differs from LBA + 150. Reported only; the sector is not reclassified.
/// </param>
/// <param name="SubHeader">First copy of the subheader (Mode 2 kinds only, otherwise default).</param>
/// <param name="SubHeaderCopy">Second copy of the subheader (Mode 2 kinds only, otherwise default).</param>
public readonly record struct SectorInfo(
    SectorKind Kind,
    HeaderMsfBytes HeaderMsf,
    byte ModeByte,
    bool HeaderMsfMismatch,
    XaSubHeader SubHeader,
    XaSubHeader SubHeaderCopy);

/// <summary>The three BCD bytes (minutes, seconds, frames) of a raw sector header, kept undecoded.</summary>
public readonly record struct HeaderMsfBytes(byte Minutes, byte Seconds, byte Frames)
{
    /// <summary>Decodes the BCD bytes; false when they are not valid BCD or not a valid MSF.</summary>
    public bool TryDecode(out Msf msf) => Msf.TryFromBcd([Minutes, Seconds, Frames], out msf);
}

/// <summary>
/// Reads the header and subheader of raw 2352-byte sectors and classifies them. Allocation free.
/// Sources: psx-spx (https://problemkaputt.de/psx-spx.htm); ECMA-130
/// (https://ecma-international.org/wp-content/uploads/ECMA-130_2nd_edition_june_1996.pdf);
/// pcsx-redux supportpsx/iec-60908b.h (MIT).
/// </summary>
public static class RawSector
{
    /// <summary>True when the first 12 bytes are 00, ten FF, 00.</summary>
    public static bool HasSync(ReadOnlySpan<byte> sector)
    {
        if (sector.Length < SectorSizes.SyncLength || sector[0] != 0x00 || sector[11] != 0x00)
        {
            return false;
        }

        for (int i = 1; i < 11; i++)
        {
            if (sector[i] != 0xFF)
            {
                return false;
            }
        }

        return true;
    }

    /// <summary>
    /// Classifies a raw sector. <paramref name="lba"/> is the sector's position on the disc; the header MSF is compared
    /// with LBA + 150 and a difference is flagged, not used to reclassify.
    /// </summary>
    /// <exception cref="ArgumentException">The span is shorter than 2352 bytes.</exception>
    public static SectorInfo Classify(ReadOnlySpan<byte> sector, int lba)
    {
        if (sector.Length < SectorSizes.Raw)
        {
            throw new ArgumentException("A raw sector is 2352 bytes.", nameof(sector));
        }

        if (!HasSync(sector))
        {
            return new SectorInfo(SectorKind.NoSync, default, 0, false, default, default);
        }

        var msfBytes = new HeaderMsfBytes(
            sector[SectorSizes.HeaderMsfOffset], sector[SectorSizes.HeaderMsfOffset + 1], sector[SectorSizes.HeaderMsfOffset + 2]);
        byte mode = sector[SectorSizes.HeaderModeOffset];
        bool mismatch = !HeaderMsfEquals(msfBytes, lba);

        switch (mode)
        {
            case 1:
                return new SectorInfo(SectorKind.Mode1, msfBytes, mode, mismatch, default, default);
            case 2:
                var first = XaSubHeader.Parse(sector.Slice(SectorSizes.SubHeaderOffset, SectorSizes.SubHeaderLength));
                var copy = XaSubHeader.Parse(sector.Slice(SectorSizes.SubHeaderCopyOffset, SectorSizes.SubHeaderLength));
                SectorKind kind = first != copy
                    ? SectorKind.Mode2FormUndetermined
                    : first.IsForm2 ? SectorKind.Mode2Form2 : SectorKind.Mode2Form1;
                return new SectorInfo(kind, msfBytes, mode, mismatch, first, copy);
            default:
                return new SectorInfo(SectorKind.UnknownMode, msfBytes, mode, mismatch, default, default);
        }
    }

    private static bool HeaderMsfEquals(HeaderMsfBytes header, int lba)
    {
        if (!Msf.TryFromLba(lba, out Msf expected))
        {
            return false;
        }

        return header.Minutes == Msf.ToBcdByte(expected.Minutes) &&
               header.Seconds == Msf.ToBcdByte(expected.Seconds) &&
               header.Frames == Msf.ToBcdByte(expected.Frames);
    }
}
