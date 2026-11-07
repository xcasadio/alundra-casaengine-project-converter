using GameMap = AlundraEngine.DatasBin.GameMap;
using SpriteInfoHeader = AlundraEngine.DatasBin.SpriteInfoHeader;

namespace AlundraCasaEngineProjectConverter.Readers;

/// <summary>
/// The EventCodes pointer/size fields of SpriteInfo.Header, copied verbatim.
///
/// They are kept because <see cref="EventCodeDocument.Codes"/> is one flat blob and the six
/// per-program tables hold offsets into it: without EventCodeAddress (the address the blob was
/// loaded at in PSX RAM) and the per-program pointer/size pairs, an offset in a table cannot be
/// turned back into an index in Codes. Field names are the extractor's own - nothing here is
/// renamed or reinterpreted, because the meaning of the individual programs is not decoded yet.
/// </summary>
public sealed class EventCodeHeader
{
    public int EventCodeAddress { get; set; }
    public int EventCodesAPointer { get; set; }
    public int EventCodesASize { get; set; }
    public int EventCodesBPointer { get; set; }
    public int EventCodesBSize { get; set; }
    public int EventCodesCPointer { get; set; }
    public int EventCodesCSize { get; set; }
    public int EventCodesDPointer { get; set; }
    public int EventCodesDSize { get; set; }
    public int EventCodesEPointer { get; set; }
    public int EventCodesESize { get; set; }
    public int EventCodesFPointer { get; set; }
    public int EventCodesFSize { get; set; }
    public int EventCodesFAndRemainingSize { get; set; }
}

/// <summary>
/// One map's event bytecode, uninterpreted: the six program tables (A-F) and the raw code blob
/// they index into, plus the header fields needed to resolve those indices.
/// </summary>
public sealed class EventCodeDocument
{
    public int MapIndex { get; set; }
    public EventCodeHeader Header { get; set; } = new();
    public int[] EventCodesATable { get; set; } = Array.Empty<int>();
    public int[] EventCodesBTable { get; set; } = Array.Empty<int>();
    public int[] EventCodesCTable { get; set; } = Array.Empty<int>();
    public int[] EventCodesDTable { get; set; } = Array.Empty<int>();
    public int[] EventCodesETable { get; set; } = Array.Empty<int>();
    public int[] EventCodesFTable { get; set; } = Array.Empty<int>();
    public int[] Codes { get; set; } = Array.Empty<int>();
}

/// <summary>
/// Reads SpriteInfo.EventCodes (and the EventCodes part of SpriteInfo.Header) from the analyser's
/// game map (T7.1b; it used to be the native map dump data/map_N.json).
///
/// Deliberately a straight copy, not a decoder: the bytecode's opcodes are unknown, so any
/// structure imposed here would be a guess baked into the converted project. The tables and the
/// blob keep their source names and their source order; an absent field yields an empty array (or
/// zero) rather than an exception, since a map with no events is legitimate.
/// </summary>
public static class EventCodeReader
{
    public static EventCodeDocument Read(GameMap gameMap, int mapIndex)
    {
        ArgumentNullException.ThrowIfNull(gameMap);
        var document = new EventCodeDocument { MapIndex = mapIndex };

        var spriteInfo = gameMap.SpriteInfo;
        if (spriteInfo is null)
        {
            return document;
        }

        if (spriteInfo.Header is { } header)
        {
            document.Header = ReadHeader(header);
        }

        if (spriteInfo.EventCodes is not { } eventCodes)
        {
            return document;
        }

        document.EventCodesATable = ToInts(eventCodes.EventCodesATable);
        document.EventCodesBTable = ToInts(eventCodes.EventCodesBTable);
        document.EventCodesCTable = ToInts(eventCodes.EventCodesCTable);
        document.EventCodesDTable = ToInts(eventCodes.EventCodesDTable);
        document.EventCodesETable = ToInts(eventCodes.EventCodesETable);
        document.EventCodesFTable = ToInts(eventCodes.EventCodesFTable);
        document.Codes = ToInts(eventCodes.Codes);

        return document;
    }

    private static EventCodeHeader ReadHeader(SpriteInfoHeader header)
    {
        return new EventCodeHeader
        {
            EventCodeAddress = header.EventCodeAddress,
            EventCodesAPointer = header.EventCodesAPointer,
            EventCodesASize = header.EventCodesASize,
            EventCodesBPointer = header.EventCodesBPointer,
            EventCodesBSize = header.EventCodesBSize,
            EventCodesCPointer = header.EventCodesCPointer,
            EventCodesCSize = header.EventCodesCSize,
            EventCodesDPointer = header.EventCodesDPointer,
            EventCodesDSize = header.EventCodesDSize,
            EventCodesEPointer = header.EventCodesEPointer,
            EventCodesESize = header.EventCodesESize,
            EventCodesFPointer = header.EventCodesFPointer,
            EventCodesFSize = header.EventCodesFSize,
            EventCodesFAndRemainingSize = header.EventCodesFAndRemainingSize,
        };
    }

    private static int[] ToInts(short[]? values) => values is null ? Array.Empty<int>() : Array.ConvertAll(values, value => (int)value);

    private static int[] ToInts(byte[]? values) => values is null ? Array.Empty<int>() : Array.ConvertAll(values, value => (int)value);
}
