using System.Text;

namespace PsxDiscImage.Cue;

/// <summary>
/// Turns the text of a cue sheet into a <see cref="CueSheet" />. A character-by-character port of the state machine
/// of cueparser (cueparser.c, MIT, see THIRD-PARTY-NOTICES.md), minus everything that needs file sizes (missing
/// file, index past the end of a file, disc too large), which belongs to the disc layout. One deliberate deviation
/// (plan P3): MODE1/2048 tracks are accepted.
/// </summary>
public sealed class CueSheetParser
{
    private const int MaxTrack = 100;
    private const int MaxIndex = 100;
    private const int MaxWordBytes = 255;

    private enum State
    {
        Start,
        Catalog,
        CdTextFile,
        FileName,
        FileType,
        Flags,
        IndexNumber,
        IndexTimecode,
        Isrc,
        Performer,
        Postgap,
        Pregap,
        Songwriter,
        Title,
        TrackNumber,
        TrackDataType,
    }

    private readonly CueSheet _sheet = new();
    private readonly StringBuilder _keyword = new();
    private readonly StringBuilder _word = new();
    private State _state = State.Start;
    private int _wordBytes;
    private bool _gotSpace = true;
    private bool _inQuotes;
    private bool _afterQuotes;
    private bool _inRem;
    private int _line = 1;
    private int _quoteLine = 1;
    private CueFile? _currentFile;
    private CueTrack? _currentTrack;
    private bool _isTrackANewFile;
    private bool _trackHasPostgap;
    private int _pendingIndexNumber;

    private CueSheetParser()
    {
    }

    /// <summary>Parses the text of a cue sheet. Throws <see cref="CueParseException" /> on a malformed sheet.</summary>
    public static CueSheet Parse(string text)
    {
        ArgumentNullException.ThrowIfNull(text);
        return new CueSheetParser().Run(text);
    }

    private CueSheet Run(string text)
    {
        int lastLine = 1;
        char previous = '\0';
        foreach (char c in text)
        {
            lastLine = _line;
            Feed(c);
            if (c == '\r' || (c == '\n' && previous != '\r'))
            {
                _line++;
            }

            previous = c;
        }

        // End of text. cueparser feeds a '\n' when a word or a state is pending (cueparser.c:729-735).
        if (_inQuotes)
        {
            // cueparser keeps feeding '\n' into the quoted word until it overflows ("argument too long").
            throw new CueParseException(_quoteLine, "cuesheet quote imbalance (unterminated quoted argument)");
        }

        _line = lastLine;
        Feed('\n');

        if (_currentFile is { Tracks.Count: 0 })
        {
            Fail("cuesheet has too many FILE without TRACK");
        }

        if (_sheet.TrackList.Count == 0)
        {
            Fail("cuesheet has no track");
        }

        foreach (CueTrack track in _sheet.TrackList)
        {
            if (track.Indices.Count == 0 || track.Indices[^1].Number < 1)
            {
                Fail("cuesheet TRACK doesn't have enough indices");
            }
        }

        return _sheet;
    }

    private static bool IsSpace(char c) => c is ' ' or '\t' or '\n' or '\v' or '\f' or '\r';

    private static bool NeedsArgument(State state) => state is State.Catalog or State.CdTextFile or State.FileName
        or State.IndexNumber or State.IndexTimecode or State.Isrc or State.Performer or State.Postgap or State.Pregap
        or State.Songwriter or State.Title or State.TrackNumber;

    private static int Utf8Length(char c) => c < 0x80 ? 1 : c < 0x800 ? 2 : char.IsSurrogate(c) ? 2 : 3;

    private void Fail(string reason) => throw new CueParseException(_line, reason);

    private bool AppendToWord(char c)
    {
        int length = Utf8Length(c);
        if (_wordBytes + length > MaxWordBytes)
        {
            return false;
        }

        _word.Append(c);
        _wordBytes += length;
        return true;
    }

    private void Feed(char c)
    {
        bool isEow = IsSpace(c);
        bool isEol = c is '\r' or '\n';
        bool isSpace = isEow && !isEol;
        if (!isEow)
        {
            _keyword.Append(c is >= 'a' and <= 'z' ? (char)(c - 32) : c);
        }

        if (_inQuotes)
        {
            if (c == '"')
            {
                _inQuotes = false;
                _afterQuotes = true;
            }
            else if (!AppendToWord(c))
            {
                Fail("cuesheet argument too long");
            }

            return;
        }

        if (_inRem)
        {
            if (isEol)
            {
                _inRem = false;
                _keyword.Clear();
            }

            return;
        }

        if (_afterQuotes)
        {
            if (!isEow)
            {
                Fail("cuesheet quote imbalance (got characters after quotes)");
            }

            _afterQuotes = false;
        }

        if (!isEow)
        {
            if (NeedsArgument(_state))
            {
                if (c == '"')
                {
                    if (_gotSpace)
                    {
                        _inQuotes = true;
                        _quoteLine = _line;
                    }
                    else
                    {
                        Fail("cuesheet quote imbalance (got a quote in the middle of an argument)");
                    }
                }
                else if (!AppendToWord(c))
                {
                    Fail("cuesheet argument too long");
                }
            }

            _gotSpace = false;
            return;
        }

        _gotSpace = true;
        string keyword = _keyword.ToString();
        if (keyword.Length == 0 && isSpace)
        {
            return;
        }

        string argument = string.Empty;
        int length = _wordBytes;
        if (NeedsArgument(_state))
        {
            argument = _word.ToString();
            _word.Clear();
            _wordBytes = 0;
        }

        _keyword.Clear();
        while (true)
        {
            Dispatch(keyword, argument, length);

            // A line that ends before the state machine is back to Start is missing arguments: hand the state an
            // empty word, which ends FLAGS and makes the others report what is missing (cueparser.c:717-722).
            if (isEol && _state != State.Start)
            {
                keyword = string.Empty;
                argument = string.Empty;
                length = 0;
                continue;
            }

            break;
        }

        // Deliberate deviation from cueparser (author's decision of 2026-11-07, open point O3 of
        // ai-agent/tasks/psx-disc-image-tasks.md): cueparser sets inRem when the word REM is terminated
        // (cueparser.c:292-293), after the terminating character is consumed, so a bare REM ended by a lone LF also
        // swallows the next line (cueparser.c:248-253). Here a REM ended by the end of its line leaves nothing to skip.
        if (isEol)
        {
            _inRem = false;
        }
    }

    private void Dispatch(string keyword, string argument, int length)
    {
        switch (_state)
        {
            case State.Start:
                DispatchStart(keyword);
                break;

            case State.Catalog:
                if (length != 13)
                {
                    Fail("cuesheet CATALOG argument isn't 13 characters");
                }

                _sheet.Catalog = argument;
                _state = State.Start;
                break;

            case State.CdTextFile:
                RequireArgument(keyword, "cuesheet CDTEXTFILE missing its filename argument");
                _state = State.Start;
                break;

            case State.FileName:
                RequireArgument(keyword, "cuesheet FILE missing its filename argument");
                if (_isTrackANewFile)
                {
                    Fail("cuesheet has too many FILE without TRACK");
                }

                if (_currentFile is not null)
                {
                    if (_currentFile.Tracks.Count == 0)
                    {
                        Fail("cuesheet has too many FILE without TRACK");
                    }

                    _currentFile = null;
                }

                _currentFile = new CueFile(argument);
                _sheet.FileList.Add(_currentFile);
                _isTrackANewFile = true;
                _state = State.FileType;
                break;

            case State.FileType:
                _state = State.Start;
                DispatchFileType(keyword);
                break;

            case State.Flags:
                DispatchFlags(keyword);
                break;

            case State.IndexNumber:
                DispatchIndexNumber(keyword, argument);
                break;

            case State.IndexTimecode:
                DispatchIndexTimecode(keyword, argument);
                break;

            case State.Isrc:
                if (length != 12)
                {
                    Fail("cuesheet ISRC doesn't have 12 characters");
                }

                if (_currentTrack is not null)
                {
                    _currentTrack.Isrc = argument;
                }
                else
                {
                    _sheet.Isrc = argument;
                }

                _state = State.Start;
                break;

            case State.Performer:
                RequireArgument(keyword, "cuesheet PERFORMER missing its argument");
                _state = State.Start;
                break;

            case State.Postgap:
                DispatchPostgap(keyword, argument);
                break;

            case State.Pregap:
                DispatchPregap(keyword, argument);
                break;

            case State.Songwriter:
                RequireArgument(keyword, "cuesheet SONGWRITER missing its argument");
                _state = State.Start;
                break;

            case State.Title:
                RequireArgument(keyword, "cuesheet TITLE missing its argument");
                _state = State.Start;
                break;

            case State.TrackNumber:
                DispatchTrackNumber(keyword, argument);
                break;

            case State.TrackDataType:
                DispatchTrackDataType(keyword);
                break;
        }
    }

    private void RequireArgument(string keyword, string reason)
    {
        if (keyword.Length == 0)
        {
            Fail(reason);
        }
    }

    private void DispatchStart(string keyword)
    {
        switch (keyword)
        {
            case "":
                break;
            case "REM":
                // The rest of the line is a comment. A REM ended by the end of its line is handled after the dispatch
                // loop of Feed: the comment is already over there.
                _inRem = true;
                break;
            case "CATALOG":
                if (_sheet.Catalog is not null)
                {
                    Fail("cuesheet has too many CATALOG arguments");
                }

                _state = State.Catalog;
                break;
            case "CDTEXTFILE":
                _state = State.CdTextFile;
                break;
            case "FILE":
                _state = State.FileName;
                break;
            case "FLAGS":
                if (_currentTrack is null)
                {
                    Fail("cuesheet FLAGS before any TRACK");
                }

                _state = State.Flags;
                break;
            case "INDEX":
                if (_currentTrack is null)
                {
                    Fail("cuesheet INDEX before any TRACK");
                }

                _state = State.IndexNumber;
                break;
            case "ISRC":
                if ((_currentTrack is not null ? _currentTrack.Isrc : _sheet.Isrc) is not null)
                {
                    Fail("cuesheet has too many ISRC arguments");
                }

                _state = State.Isrc;
                break;
            case "PERFORMER":
                _state = State.Performer;
                break;
            case "POSTGAP":
                _state = State.Postgap;
                break;
            case "PREGAP":
                _state = State.Pregap;
                break;
            case "SONGWRITER":
                _state = State.Songwriter;
                break;
            case "TITLE":
                _state = State.Title;
                break;
            case "TRACK":
                _state = State.TrackNumber;
                break;
            default:
                Fail("unknown keyword in cuesheet");
                break;
        }
    }

    private void DispatchFileType(string keyword)
    {
        switch (keyword)
        {
            case "":
                Fail("cuesheet FILE missing its filetype argument");
                break;
            case "BINARY":
                _currentFile!.Type = CueFileType.Binary;
                break;
            case "MOTOROLA":
                Fail("cuesheet FILETYPE MOTOROLA not supported at the moment");
                break;
            case "AIFF":
                Fail("cuesheet FILETYPE AIFF not supported at the moment");
                break;
            case "WAVE":
                _currentFile!.Type = CueFileType.Wave;
                break;
            case "MP3":
                _currentFile!.Type = CueFileType.Mp3;
                break;
            case "OGG":
                _currentFile!.Type = CueFileType.Ogg;
                break;
            case "OPUS":
                _currentFile!.Type = CueFileType.Opus;
                break;
            case "FLAC":
                _currentFile!.Type = CueFileType.Flac;
                break;
            default:
                Fail("cuesheet unknown FILE filetype");
                break;
        }
    }

    private void DispatchFlags(string keyword)
    {
        switch (keyword)
        {
            case "":
                _state = State.Start;
                break;
            case "DCP":
                _currentTrack!.Flags |= CueTrackFlags.DigitalCopyPermitted;
                break;
            case "4CH":
                _currentTrack!.Flags |= CueTrackFlags.FourChannelAudio;
                break;
            case "PRE":
                _currentTrack!.Flags |= CueTrackFlags.PreEmphasis;
                break;
            case "SCMS":
                _currentTrack!.Flags |= CueTrackFlags.SerialCopyManagementSystem;
                break;
            default:
                Fail("cuesheet FLAGS argument unknown");
                break;
        }
    }

    private void DispatchIndexNumber(string keyword, string argument)
    {
        RequireArgument(keyword, "cuesheet INDEX missing index number argument");
        if (!StrToLong.TryParseWhole(argument, out long number) || number < 0 || number >= MaxIndex)
        {
            Fail("cuesheet INDEX number invalid");
        }

        if (_trackHasPostgap)
        {
            Fail("cuesheet INDEX after a POSTGAP");
        }

        CueTrack track = _currentTrack!;
        int indexCount = track.Indices.Count == 0 ? -1 : track.Indices[^1].Number;
        if (!(indexCount == -1 && number == 1) && indexCount != number - 1)
        {
            Fail("cuesheet INDEX not consecutive");
        }

        _pendingIndexNumber = (int)number;
        _state = State.IndexTimecode;
    }

    private void DispatchIndexTimecode(string keyword, string argument)
    {
        RequireArgument(keyword, "cuesheet INDEX missing timecode argument");
        int frames = StrToLong.TimecodeToFrames(argument);
        if (frames < 0)
        {
            Fail("cuesheet INDEX timecode invalid");
        }

        _currentTrack!.AddIndex(new CueIndex(_pendingIndexNumber, frames));
        _state = State.Start;
    }

    private void DispatchPostgap(string keyword, string argument)
    {
        RequireArgument(keyword, "cuesheet POSTGAP missing its argument");
        if (_currentTrack is null)
        {
            Fail("cuesheet POSTGAP before any TRACK");
        }

        if (_currentTrack!.Indices.Count == 0)
        {
            Fail("cuesheet POSTGAP before an INDEX");
        }

        if (_trackHasPostgap)
        {
            Fail("cuesheet has too many POSTGAP");
        }

        int frames = StrToLong.TimecodeToFrames(argument);
        if (frames < 0)
        {
            Fail("cuesheet POSTGAP length invalid");
        }

        _currentTrack.PostgapFrames = frames;
        _trackHasPostgap = true;
        _state = State.Start;
    }

    private void DispatchPregap(string keyword, string argument)
    {
        RequireArgument(keyword, "cuesheet PREGAP missing its argument");
        if (_currentTrack is null)
        {
            Fail("cuesheet PREGAP before any TRACK");
        }

        if (_currentTrack!.Indices.Count != 0)
        {
            Fail("cuesheet PREGAP after an INDEX");
        }

        int frames = StrToLong.TimecodeToFrames(argument);
        if (frames < 0)
        {
            Fail("cuesheet PREGAP length invalid");
        }

        _currentTrack.PregapFrames = frames;
        _state = State.Start;
    }

    private void DispatchTrackNumber(string keyword, string argument)
    {
        RequireArgument(keyword, "cuesheet TRACK missing its track number argument");
        _state = State.TrackDataType;
        if (!StrToLong.TryParseWhole(argument, out long number) || number < 1 || number >= MaxTrack)
        {
            Fail("cuesheet TRACK number invalid");
        }

        if (_sheet.TrackList.Count != number - 1)
        {
            Fail("cuesheet TRACK not consecutive");
        }

        if (_currentFile is null)
        {
            Fail("cuesheet TRACK without a FILE first");
        }

        var track = new CueTrack((int)number, _currentFile!, _isTrackANewFile);
        _currentFile!.AddTrack(track);
        _sheet.TrackList.Add(track);
        _currentTrack = track;
        _trackHasPostgap = false;
        _isTrackANewFile = false;
    }

    private void DispatchTrackDataType(string keyword)
    {
        CueTrack track = _currentTrack!;
        switch (keyword)
        {
            case "AUDIO":
                track.Mode = CueTrackMode.Audio;
                break;
            case "CDG":
                Fail("cuesheet TRACK type CDG not supported at the moment");
                break;
            case "CDI/2336":
                Fail("cuesheet TRACK type CDI_2336 not supported at the moment");
                break;
            case "CDI/2352":
                Fail("cuesheet TRACK type CDI_2352 not supported at the moment");
                break;
            case "MODE1/2048":
                // The one deliberate deviation from cueparser (cueparser.c:690-694 rejects it): plan P3 / D5.
                track.Mode = CueTrackMode.Mode1Cooked2048;
                break;
            case "MODE1/2352":
                track.Mode = CueTrackMode.Mode1Raw2352;
                break;
            case "MODE2/2336":
                Fail("cuesheet TRACK type MODE2_2336 not supported at the moment");
                break;
            case "MODE2/2352":
                track.Mode = CueTrackMode.Mode2Raw2352;
                break;
            default:
                Fail("cuesheet TRACK has unknown or missing datatype");
                break;
        }

        _state = State.Start;
    }
}
