using PsxDiscImage.Sectors;

namespace PsxDiscImage.Tests.Fixtures;

/// <summary>
/// Builds small synthetic sectors for the image tests. The user data of every sector is a deterministic pattern of its
/// seed, so a test can tell which sector was read and at which offset. No disc content is used (plan P10).
/// </summary>
public static class SectorBuilder
{
    /// <summary>Deterministic user data: byte i = (i * 7 + seed) and 0xFF.</summary>
    public static byte[] UserData(int seed, int length)
    {
        var data = new byte[length];
        for (int i = 0; i < length; i++)
        {
            data[i] = (byte)(i * 7 + seed);
        }

        return data;
    }

    private static byte[] WithHeader(int headerLba, byte mode)
    {
        var sector = new byte[SectorSizes.Raw];
        for (int i = 1; i < 11; i++)
        {
            sector[i] = 0xFF;
        }

        Msf.FromLba(headerLba).ToBcd(sector.AsSpan(SectorSizes.HeaderMsfOffset, 3));
        sector[SectorSizes.HeaderModeOffset] = mode;
        return sector;
    }

    /// <summary>Raw Mode 1 sector: user data at offset 16 (no EDC/ECC; Mode 1 is not checked, plan P9).</summary>
    public static byte[] Mode1Raw(int lba, int seed)
    {
        byte[] sector = WithHeader(lba, 1);
        UserData(seed, SectorSizes.UserData).CopyTo(sector, SectorSizes.Mode1DataOffset);
        return sector;
    }

    /// <summary>Raw Mode 2 Form 1 sector (submode 0x08), user data at offset 24, valid EDC and ECC.</summary>
    public static byte[] Mode2Form1Raw(int lba, int seed, int? headerLba = null) =>
        Mode2Raw(headerLba ?? lba, seed, submode: 0x08, userLength: SectorSizes.UserData);

    /// <summary>Raw Mode 2 Form 2 sector (submode 0x20), 2324 bytes of user data at offset 24, valid EDC.</summary>
    public static byte[] Mode2Form2Raw(int lba, int seed) =>
        Mode2Raw(lba, seed, submode: 0x20, userLength: SectorSizes.Form2UserData);

    private static byte[] Mode2Raw(int headerLba, int seed, byte submode, int userLength)
    {
        byte[] sector = WithHeader(headerLba, 2);
        byte[] subHeader = [1, 0, submode, 0];
        subHeader.CopyTo(sector, SectorSizes.SubHeaderOffset);
        subHeader.CopyTo(sector, SectorSizes.SubHeaderCopyOffset);
        UserData(seed, userLength).CopyTo(sector, SectorSizes.Mode2DataOffset);
        EdcEcc.Compute(sector);
        return sector;
    }

    /// <summary>Raw Mode 2 sector whose two subheader copies differ (form undetermined).</summary>
    public static byte[] Mode2UndeterminedRaw(int lba, int seed)
    {
        byte[] sector = Mode2Form1Raw(lba, seed);
        sector[SectorSizes.SubHeaderCopyOffset + 2] = 0x20;
        return sector;
    }

    /// <summary>A raw sector of audio-like content: first byte non-zero, so it has no sync pattern.</summary>
    public static byte[] AudioRaw(int seed)
    {
        byte[] sector = UserData(seed, SectorSizes.Raw);
        sector[0] = 0x11;
        return sector;
    }

    /// <summary>
    /// A cooked image of <paramref name="sectorCount" /> sectors of 2048 bytes with an ISO 9660 "CD001" volume
    /// descriptor signature at sector 16 (type 1, identifier at byte 1, version 1). Sector 0 never starts with a
    /// sync pattern.
    /// </summary>
    public static byte[] CookedImage(int sectorCount, int seed = 5)
    {
        var image = new byte[sectorCount * SectorSizes.UserData];
        for (int lba = 0; lba < sectorCount; lba++)
        {
            UserData(seed + lba, SectorSizes.UserData).CopyTo(image, lba * SectorSizes.UserData);
        }

        if (sectorCount > 16)
        {
            int at = 16 * SectorSizes.UserData;
            image[at] = 1;
            "CD001"u8.CopyTo(image.AsSpan(at + 1));
            image[at + 6] = 1;
        }

        return image;
    }

    /// <summary>The user data pattern of a cooked sector built by <see cref="CookedImage" />.</summary>
    public static byte[] CookedUserData(int lba, int seed = 5) => UserData(seed + lba, SectorSizes.UserData);

    /// <summary>Concatenates sectors into one image.</summary>
    public static byte[] Concat(IEnumerable<byte[]> sectors)
    {
        using var stream = new MemoryStream();
        foreach (byte[] sector in sectors)
        {
            stream.Write(sector);
        }

        return stream.ToArray();
    }
}
