namespace PsxDiscImage.Cue;

/// <summary>
/// The decimal parsing of cueparser, which uses C <c>strtol</c> (cueparser.c:202-217, 482, 621): leading white space
/// and a sign are accepted, trailing characters are not, an empty string reads as 0. Values that overflow are
/// clamped (cueparser truncates them to an int, which is platform dependent; every clamped value is out of range
/// for the callers anyway).
/// </summary>
internal static class StrToLong
{
    private const long Clamp = 1L << 40;

    /// <summary>Equivalent of <c>strtol(s, &amp;end, 10)</c>; <paramref name="position" /> is advanced to <c>end</c>.</summary>
    internal static long Parse(string text, ref int position)
    {
        int start = position;
        int i = start;
        while (i < text.Length && text[i] is ' ' or '\t' or '\n' or '\v' or '\f' or '\r')
        {
            i++;
        }

        bool negative = false;
        if (i < text.Length && text[i] is '+' or '-')
        {
            negative = text[i] == '-';
            i++;
        }

        int digitsStart = i;
        long value = 0;
        while (i < text.Length && text[i] is >= '0' and <= '9')
        {
            if (value < Clamp)
            {
                value = value * 10 + (text[i] - '0');
            }

            i++;
        }

        if (i == digitsStart)
        {
            // No conversion: end stays at the start of the string.
            return 0;
        }

        position = i;
        return negative ? -value : value;
    }

    /// <summary>True when <c>strtol</c> consumes the whole string (<c>*endptr == 0</c>); the empty string reads as 0.</summary>
    internal static bool TryParseWhole(string text, out long value)
    {
        int position = 0;
        value = Parse(text, ref position);
        return position == text.Length;
    }

    /// <summary>cueparser's timecodeToSectorNumber: mm:ss:ff with mm 0-99, ss 0-59, ff 0-74; -1 when invalid.</summary>
    internal static int TimecodeToFrames(string timecode)
    {
        int position = 0;
        long minutes = Parse(timecode, ref position);
        if (position >= timecode.Length || timecode[position] != ':' || minutes < 0 || minutes >= 100)
        {
            return -1;
        }

        position++;
        long seconds = Parse(timecode, ref position);
        if (position >= timecode.Length || timecode[position] != ':' || seconds < 0 || seconds >= 60)
        {
            return -1;
        }

        position++;
        long frames = Parse(timecode, ref position);
        if (position != timecode.Length || frames < 0 || frames >= 75)
        {
            return -1;
        }

        return (int)(frames + seconds * 75 + minutes * 60 * 75);
    }
}
