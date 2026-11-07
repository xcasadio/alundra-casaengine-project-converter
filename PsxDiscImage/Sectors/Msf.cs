namespace PsxDiscImage.Sectors;

/// <summary>
/// A minute:second:frame disc address (75 frames per second). The absolute address of a sector is its LBA + 150
/// (the 2 second lead-in pregap). Sources: psx-spx (https://problemkaputt.de/psx-spx.htm);
/// ECMA-130 (https://ecma-international.org/wp-content/uploads/ECMA-130_2nd_edition_june_1996.pdf);
/// pcsx-redux supportpsx/iec-60908b.h (MIT).
/// </summary>
public readonly record struct Msf(int Minutes, int Seconds, int Frames)
{
    /// <summary>Frames per second.</summary>
    public const int FramesPerSecond = 75;

    /// <summary>Offset between a LBA and its absolute MSF.</summary>
    public const int AbsoluteOffset = 150;

    /// <summary>Highest address representable with two BCD digits of minutes: 99:59:74.</summary>
    public const int MaxFrames = (99 * 60 + 59) * FramesPerSecond + 74;

    /// <summary>Converts a frame count (not a LBA) to an MSF.</summary>
    public static Msf FromFrames(int frames)
    {
        if (frames < 0 || frames > MaxFrames)
        {
            throw new ArgumentOutOfRangeException(nameof(frames), frames, "Frame count outside 00:00:00..99:59:74.");
        }

        return new Msf(frames / (60 * FramesPerSecond), frames / FramesPerSecond % 60, frames % FramesPerSecond);
    }

    /// <summary>The frame count of this MSF.</summary>
    public int ToFrames() => (Minutes * 60 + Seconds) * FramesPerSecond + Frames;

    /// <summary>Absolute MSF of a sector: LBA + 150 frames.</summary>
    public static Msf FromLba(int lba) => FromFrames(lba + AbsoluteOffset);

    /// <summary>Tries to compute the absolute MSF of a LBA; false when it does not fit in 99:59:74.</summary>
    public static bool TryFromLba(int lba, out Msf msf)
    {
        long frames = (long)lba + AbsoluteOffset;
        if (frames < 0 || frames > MaxFrames)
        {
            msf = default;
            return false;
        }

        msf = FromFrames((int)frames);
        return true;
    }

    /// <summary>The LBA of this absolute MSF (frames - 150); negative inside the lead-in pregap.</summary>
    public int ToLba() => ToFrames() - AbsoluteOffset;

    /// <summary>Encodes the three fields as BCD bytes (minutes, seconds, frames).</summary>
    public void ToBcd(Span<byte> destination)
    {
        if (destination.Length < 3)
        {
            throw new ArgumentException("Destination must hold 3 bytes.", nameof(destination));
        }

        destination[0] = ToBcdByte(Minutes);
        destination[1] = ToBcdByte(Seconds);
        destination[2] = ToBcdByte(Frames);
    }

    /// <summary>Decodes three BCD bytes; false when a nibble is above 9 or a field is out of range.</summary>
    public static bool TryFromBcd(ReadOnlySpan<byte> bcd, out Msf msf)
    {
        msf = default;
        if (bcd.Length < 3 ||
            !TryFromBcdByte(bcd[0], out int m) || !TryFromBcdByte(bcd[1], out int s) || !TryFromBcdByte(bcd[2], out int f) ||
            s >= 60 || f >= FramesPerSecond)
        {
            return false;
        }

        msf = new Msf(m, s, f);
        return true;
    }

    /// <summary>Encodes 0..99 as a BCD byte.</summary>
    public static byte ToBcdByte(int value)
    {
        if (value is < 0 or > 99)
        {
            throw new ArgumentOutOfRangeException(nameof(value), value, "BCD byte holds 0..99.");
        }

        return (byte)(value / 10 << 4 | value % 10);
    }

    /// <summary>Decodes a BCD byte; false when either nibble is above 9.</summary>
    public static bool TryFromBcdByte(byte bcd, out int value)
    {
        int high = bcd >> 4;
        int low = bcd & 0x0F;
        if (high > 9 || low > 9)
        {
            value = 0;
            return false;
        }

        value = high * 10 + low;
        return true;
    }

    /// <inheritdoc />
    public override string ToString() => $"{Minutes:00}:{Seconds:00}:{Frames:00}";
}
