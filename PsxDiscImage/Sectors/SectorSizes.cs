namespace PsxDiscImage.Sectors;

/// <summary>
/// Sector sizes and raw-sector offsets of a CD-ROM / CD-ROM XA disc.
/// Sources: psx-spx, CDROM sector encoding (https://problemkaputt.de/psx-spx.htm);
/// ECMA-130 2nd edition (https://ecma-international.org/wp-content/uploads/ECMA-130_2nd_edition_june_1996.pdf);
/// pcsx-redux supportpsx/iec-60908b.h (MIT).
/// </summary>
public static class SectorSizes
{
    /// <summary>Size of a raw sector: 12 sync bytes, 4 header bytes and 2336 further bytes.</summary>
    public const int Raw = 2352;

    /// <summary>User data of a Mode 1 or Mode 2 Form 1 sector, and size of a "cooked" (ISO) sector.</summary>
    public const int UserData = 2048;

    /// <summary>User data of a Mode 2 Form 2 sector.</summary>
    public const int Form2UserData = 2324;

    /// <summary>Size of a Mode 2 sector without sync and header (subheader and data, 8 + 2328).</summary>
    public const int Mode2NoHeader = 2336;

    /// <summary>Length of the sync pattern at the start of a raw sector.</summary>
    public const int SyncLength = 12;

    /// <summary>Offset of the 3 BCD MSF bytes in a raw sector.</summary>
    public const int HeaderMsfOffset = 12;

    /// <summary>Offset of the mode byte in a raw sector.</summary>
    public const int HeaderModeOffset = 15;

    /// <summary>Offset of the first copy of the XA subheader in a Mode 2 raw sector.</summary>
    public const int SubHeaderOffset = 16;

    /// <summary>Length of one copy of the XA subheader.</summary>
    public const int SubHeaderLength = 4;

    /// <summary>Offset of the second copy of the XA subheader in a Mode 2 raw sector.</summary>
    public const int SubHeaderCopyOffset = 20;

    /// <summary>Offset of the user data of a Mode 1 raw sector.</summary>
    public const int Mode1DataOffset = 16;

    /// <summary>Offset of the user data of a Mode 2 raw sector (after the 8 subheader bytes).</summary>
    public const int Mode2DataOffset = 24;
}
