namespace PsxDiscImage.Sectors;

/// <summary>
/// Bits of the XA sub-mode byte (third byte of the subheader). Source: psx-spx, CDROM XA subheader
/// (https://problemkaputt.de/psx-spx.htm); the Form 2 bit 0x20 is the one pcsx-redux tests (MIT headers in supportpsx).
/// </summary>
[Flags]
public enum XaSubmode : byte
{
    /// <summary>No bit set.</summary>
    None = 0,

    /// <summary>End of record.</summary>
    EndOfRecord = 0x01,

    /// <summary>Video sector.</summary>
    Video = 0x02,

    /// <summary>Audio sector.</summary>
    Audio = 0x04,

    /// <summary>Data sector.</summary>
    Data = 0x08,

    /// <summary>Trigger on.</summary>
    Trigger = 0x10,

    /// <summary>Form 2 (2324 bytes of data); clear means Form 1 (2048 bytes of data).</summary>
    Form2 = 0x20,

    /// <summary>Real-time sector.</summary>
    RealTime = 0x40,

    /// <summary>End of file.</summary>
    EndOfFile = 0x80,
}

/// <summary>
/// One copy of the 4-byte XA subheader of a Mode 2 sector: file number, channel, sub-mode, coding information.
/// Source: psx-spx (https://problemkaputt.de/psx-spx.htm).
/// </summary>
public readonly record struct XaSubHeader(byte FileNumber, byte Channel, XaSubmode Submode, byte CodingInfo)
{
    /// <summary>Reads 4 bytes (the first or the second copy of the subheader).</summary>
    public static XaSubHeader Parse(ReadOnlySpan<byte> bytes)
    {
        if (bytes.Length < SectorSizes.SubHeaderLength)
        {
            throw new ArgumentException("A subheader is 4 bytes.", nameof(bytes));
        }

        return new XaSubHeader(bytes[0], bytes[1], (XaSubmode)bytes[2], bytes[3]);
    }

    /// <summary>True when the Form 2 bit is set.</summary>
    public bool IsForm2 => (Submode & XaSubmode.Form2) != 0;

    /// <summary>Returns true when the given bit(s) are all set in the sub-mode.</summary>
    public bool Has(XaSubmode flag) => (Submode & flag) == flag;
}
