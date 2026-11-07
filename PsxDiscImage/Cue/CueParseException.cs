namespace PsxDiscImage.Cue;

/// <summary>A cue sheet that cueparser's grammar rejects (or that P3 of the plan rejects), with the 1-based line number.</summary>
public sealed class CueParseException : FormatException
{
    /// <summary>Creates the exception.</summary>
    public CueParseException(int line, string reason)
        : base($"Cue sheet line {line}: {reason}")
    {
        Line = line;
        Reason = reason;
    }

    /// <summary>
    /// 1-based line of the error. A line break is CRLF, LF or a lone CR. Errors found at the end of the text
    /// (missing TRACK, missing INDEX, FILE without TRACK) carry the last line; an unterminated quote carries the
    /// line where the quote was opened.
    /// </summary>
    public int Line { get; }

    /// <summary>The reason, without the line prefix.</summary>
    public string Reason { get; }
}
