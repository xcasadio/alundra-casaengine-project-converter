using System.Globalization;
using System.Text.Json;
using Alundra.Events;

namespace AlundraEventTranslator;

internal static class EventEntryCensus
{
    private const string Slots = "ABCDEF";
    private static readonly string[] EntityProperties =
    [
        "EventCodesA_LoadIndex", "EventCodesB_MapIndex", "EventCodesC_TickIndex",
        "EventCodesD_TouchIndex", "EventCodesE_DeactivateIndex", "EventCodesF_InteractIndex",
    ];

    internal sealed record Report(MapReport[] Maps);
    internal sealed record MapReport(int Map, string? CompanionDiagnostic, Reference[] References,
        StaticSite[] UnprovenSites, ScanIssue[] ScanIssues);
    internal sealed record Reference(string Layer, int Record, string Origin, ProgramEntry Entry);
    internal sealed record ProgramEntry(char Slot, byte Byte, int Index, string Table, string Body,
        int? Offset, string Translation, string? Diagnostic);
    internal sealed record StaticSite(char SourceSlot, byte SourceByte, int Pc, int Opcode,
        string Kind, int? Record, ProgramEntry? Target, string? Diagnostic);
    internal sealed record ScanIssue(char Slot, byte Byte, int Pc, string Diagnostic);

    internal static Report Read(string projectRoot, int? selectedMap)
    {
        var root = Path.GetFullPath(projectRoot);
        var indexPath = Path.Combine(root, "Maps", "world-index.json");
        using var index = ReadJson(indexPath);
        var maps = new SortedDictionary<int, string>();
        foreach (var pair in RequireKind(index.RootElement, JsonValueKind.Object, indexPath).EnumerateObject())
        {
            if (!TryNumber(pair.Name, out var id) || id < 0 || pair.Value.ValueKind != JsonValueKind.String
                || string.IsNullOrWhiteSpace(pair.Value.GetString()))
            {
                throw new InvalidDataException($"{indexPath}: invalid map ID or world path at '{pair.Name}'.");
            }

            if (!maps.TryAdd(id, pair.Value.GetString()!))
            {
                throw new InvalidDataException($"{indexPath}: duplicate map ID {id}.");
            }
        }

        if (maps.Count == 0 || (selectedMap is { } requested && !maps.ContainsKey(requested)))
        {
            throw new InvalidDataException(selectedMap is { } id
                ? $"{indexPath}: map {id} is not indexed."
                : $"{indexPath}: no maps are indexed.");
        }

        return new Report(maps.Where(map => selectedMap == null || map.Key == selectedMap)
            .Select(map => ReadMap(root, map.Key, map.Value)).ToArray());
    }

    private static MapReport ReadMap(string root, int map, string relativeWorld)
    {
        var relative = relativeWorld.Replace('\\', Path.DirectorySeparatorChar).Replace('/', Path.DirectorySeparatorChar);
        if (Path.IsPathRooted(relative) || !string.Equals(Path.GetExtension(relative), ".world", StringComparison.OrdinalIgnoreCase))
        {
            throw new InvalidDataException($"Map {map}: expected an export-relative .world path, got '{relativeWorld}'.");
        }

        var world = Path.GetFullPath(relative, root);
        var normalized = Path.GetRelativePath(root, world);
        if (Path.IsPathRooted(normalized) || normalized.StartsWith($"..{Path.DirectorySeparatorChar}", StringComparison.Ordinal))
        {
            throw new InvalidDataException($"Map {map}: world path leaves the export root: '{relativeWorld}'.");
        }

        var folder = Path.GetDirectoryName(world)!;
        var stem = Path.GetFileNameWithoutExtension(world);
        var eventPath = Path.Combine(folder, "events", $"{stem}.events.json");
        var tilePath = Path.Combine(folder, "tilemap", $"{stem}.tileMap");
        using var tileMap = ReadJson(tilePath);
        EventProgramDocument? document = null;
        string? companionDiagnostic = null;
        try
        {
            using var eventJson = ReadJson(eventPath);
            var obj = RequireKind(eventJson.RootElement, JsonValueKind.Object, eventPath);
            if (!obj.TryGetProperty(nameof(EventProgramDocument.MapIndex), out var id)
                || id.ValueKind != JsonValueKind.Number || !id.TryGetInt32(out var eventMap) || eventMap != map)
            {
                throw new InvalidDataException($"{eventPath}: MapIndex must match world-index map {map}.");
            }

            document = obj.Deserialize<EventProgramDocument>()!;
            if (document.Codes is null || Enumerable.Range(0, Slots.Length).Any(slot => document.TableFor(slot) is null))
            {
                throw new InvalidDataException($"{eventPath}: code blob and program tables must not be null.");
            }

            for (var i = 0; i < document.Codes.Length; i++)
            {
                if ((uint)document.Codes[i] > byte.MaxValue)
                {
                    throw new InvalidDataException($"{eventPath}: Codes[{i}] is not a byte: {document.Codes[i]}.");
                }
            }
        }
        catch (FileNotFoundException)
        {
            companionDiagnostic = "Missing event companion.";
        }
        catch (DirectoryNotFoundException)
        {
            companionDiagnostic = "Missing event companion directory.";
        }
        catch (JsonException ex)
        {
            throw new InvalidDataException($"{eventPath}: {ex.Message}", ex);
        }

        var tile = RequireKind(tileMap.RootElement, JsonValueKind.Object, tilePath);
        var layers = tile.TryGetProperty("object_layers", out var objects)
            ? RequireKind(objects, JsonValueKind.Array, $"{tilePath}: object_layers").EnumerateArray().ToArray()
            : Array.Empty<JsonElement>();
        var entries = new Dictionary<(char Slot, byte Byte), ProgramEntry>();
        var pending = new Queue<ProgramEntry>();
        ProgramEntry Entry(char slot, byte program)
        {
            if (!entries.TryGetValue((slot, program), out var entry))
            {
                entry = Describe(document, slot, program);
                entries.Add((slot, program), entry);
                if (entry.Offset != null)
                {
                    pending.Enqueue(entry);
                }
            }

            return entry;
        }

        var references = new List<Reference>();
        var seenLayers = new HashSet<string>();
        var entityRecords = new HashSet<int>();
        foreach (var layer in layers)
        {
            if (!RequireKind(layer, JsonValueKind.Object, tilePath).TryGetProperty("name", out var layerName))
            {
                throw new InvalidDataException($"{tilePath}: object layer has no name field.");
            }

            if (layerName.ValueKind == JsonValueKind.Null)
            {
                continue;
            }

            var name = RequireKind(layerName, JsonValueKind.String, $"{tilePath}: layer name").GetString()!;
            if (name is not ("MapEvents" or "Entities"))
            {
                continue;
            }

            var context = $"{tilePath}: map {map}, {name}";
            if (!seenLayers.Add(name))
            {
                throw new InvalidDataException($"{context}: duplicate layer.");
            }

            var records = name == "Entities" ? entityRecords : new HashSet<int>();
            foreach (var obj in Property(layer, "objects", JsonValueKind.Array, context).EnumerateArray())
            {
                var props = Property(obj, "custom_properties", JsonValueKind.Object, context);
                var id = Integer(props, "Index", context)
                    ?? throw new InvalidDataException($"{context}: missing record Index.");
                if (id < 0 || !records.Add(id))
                {
                    throw new InvalidDataException($"{context}: invalid or duplicate record Index {id}.");
                }

                var owner = $"{context}, record {id}";
                if (name == "MapEvents")
                {
                    Add('B', "EventCodesBIndex", "MapEvent");
                }
                else
                {
                    var enabled = Integer(props, "IsEnabled", owner);
                    var direction = Integer(props, "SpriteDirection", owner);
                    var origin = enabled == 0 ? "DisabledRecord"
                        : direction == null ? "SpawnGateUnknown"
                        : (direction & 0x40) == 0 ? "PossibleDynamicRecord" : "LoadFlagSet";
                    for (var i = 0; i < Slots.Length; i++)
                    {
                        Add(Slots[i], EntityProperties[i], origin);
                    }
                }

                void Add(char slot, string key, string origin)
                {
                    var raw = Integer(props, key, owner);
                    if (raw is null or 0)
                    {
                        return;
                    }

                    if (raw < 0 || raw > byte.MaxValue)
                    {
                        throw new InvalidDataException($"{owner}, slot {slot}: {key}={raw} is not a byte.");
                    }

                    references.Add(new Reference(name, id, origin, Entry(slot, (byte)raw)));
                }
            }
        }

        var sites = new List<StaticSite>();
        var issues = new List<ScanIssue>();
        while (document != null && pending.TryDequeue(out var source))
        {
            foreach (var (pc, opcode) in EventProgramWalk.Walk(document, source.Offset!.Value))
            {
                if (!EventOpcodeSizeTable.Entries.TryGetValue((byte)opcode, out var layout) || layout.Size == 0
                    || layout.Size > document.Codes.Length - pc)
                {
                    issues.Add(new ScanIssue(source.Slot, source.Byte, pc, $"Unknown or truncated opcode 0x{opcode:X2}."));
                    continue;
                }

                if (opcode == 0x40)
                {
                    var slot = document.Codes[pc + 1];
                    var raw = (byte)document.Codes[pc + 2];
                    sites.Add(new StaticSite(source.Slot, source.Byte, pc, opcode, "ProgramReassignment", null,
                        slot < Slots.Length ? Entry(Slots[slot], raw) : null,
                        slot < Slots.Length ? "Logic entity owner is not resolved." : $"Invalid target slot {slot}."));
                }
                else if (opcode is 0x2D or 0x8A or 0x8B)
                {
                    var record = document.Codes[pc + (opcode == 0x8B ? 2 : 1)];
                    sites.Add(new StaticSite(source.Slot, source.Byte, pc, opcode, "DynamicSpawn", record, null,
                        entityRecords.Contains(record) ? "Spawn is not proven." : "Entity record is absent from this export."));
                }
            }
        }

        return new MapReport(map, companionDiagnostic,
            references.OrderBy(r => r.Layer == "MapEvents" ? 0 : 1).ThenBy(r => r.Record).ThenBy(r => r.Entry.Slot).ToArray(),
            sites.OrderBy(s => s.SourceSlot).ThenBy(s => s.SourceByte).ThenBy(s => s.Pc).ToArray(),
            issues.OrderBy(s => s.Slot).ThenBy(s => s.Byte).ThenBy(s => s.Pc).ToArray());
    }

    private static ProgramEntry Describe(EventProgramDocument? document, char slot, byte program)
    {
        var index = program & 0x7F;
        var table = (program & 0x80) == 0 ? "Global" : "Local";
        ProgramEntry Unresolved(string body, string diagnostic) =>
            new(slot, program, index, table, body, null, "NotEvaluated", diagnostic);

        if (index == 0)
        {
            return Unresolved("NoBytecode", "Masked index zero selects no bytecode.");
        }

        if (table == "Global")
        {
            return Unresolved("GlobalNotResolved", "No global event table is supplied; the local fallback is not used.");
        }

        if (document == null)
        {
            return Unresolved("CompanionMissing", "Local companion is absent.");
        }

        var offsets = document.TableFor(Slots.IndexOf(slot));
        if (index >= offsets.Length)
        {
            return Unresolved("EntryMissing", "Masked index is outside the local table.");
        }

        var offset = offsets[index];
        if ((uint)offset >= document.Codes.Length)
        {
            return Unresolved("OffsetOutsideBlob", $"Local entry offset {offset} is outside Codes.");
        }

        var entry = new ProgramEntry(slot, program, index, table, "EntryInBlob", offset, "NotApplicable", null);
        if (slot is not ('C' or 'F'))
        {
            return entry;
        }

        try
        {
            EventTranslator.Validate(document, slot, program);
            return entry with { Translation = "Candidate" };
        }
        catch (TranslationException ex)
        {
            return entry with { Translation = "Rejected", Diagnostic = ex.Message };
        }
    }

    private static JsonDocument ReadJson(string path)
    {
        using var input = File.OpenRead(path);
        try
        {
            return JsonDocument.Parse(input);
        }
        catch (JsonException ex)
        {
            throw new InvalidDataException($"{path}: {ex.Message}", ex);
        }
    }

    private static JsonElement Property(JsonElement parent, string key, JsonValueKind kind, string context) =>
        RequireKind(parent, JsonValueKind.Object, context).TryGetProperty(key, out var value)
            ? RequireKind(value, kind, $"{context}: {key}")
            : throw new InvalidDataException($"{context}: missing {key}.");

    private static JsonElement RequireKind(JsonElement value, JsonValueKind kind, string context) =>
        value.ValueKind == kind ? value : throw new InvalidDataException($"{context}: expected {kind}.");

    private static int? Integer(JsonElement parent, string key, string context)
    {
        if (!parent.TryGetProperty(key, out var value))
        {
            return null;
        }

        if ((value.ValueKind == JsonValueKind.Number && value.TryGetInt32(out var number))
            || (value.ValueKind == JsonValueKind.String && TryNumber(value.GetString(), out number)))
        {
            return number;
        }

        throw new InvalidDataException($"{context}: {key} must be an integer.");
    }

    internal static bool TryNumber(string? value, out int number) =>
        int.TryParse(value, NumberStyles.Integer, CultureInfo.InvariantCulture, out number);
}
