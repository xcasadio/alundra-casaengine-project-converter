using System.Security.Cryptography;
using System.Text;
using System.Text.Json;
using System.Text.Json.Serialization;
using BodyBox = AlundraPrefabInspector.SpriteRecordDocument.BodyBox;
using Selection = AlundraPrefabInspector.SpriteRecordDocument.Selection;

namespace AlundraPrefabInspector;

internal sealed class PrefabOverrideException(string message, Exception innerException) : IOException(message, innerException);

internal sealed class PrefabOverrides
{
    internal const string RelativePath = "Authoring/prefab-overrides.json";
    private const int Version = 1;
    private static readonly JsonSerializerOptions Options = new()
    {
        WriteIndented = true,
        DefaultIgnoreCondition = JsonIgnoreCondition.WhenWritingNull,
        UnmappedMemberHandling = JsonUnmappedMemberHandling.Disallow,
        RespectRequiredConstructorParameters = true,
        RespectNullableAnnotations = true,
    };

    internal sealed record BoxChange(BodyBox Original, BodyBox Value);
    internal sealed record SfxChange(int Original, int Value, int Acceleration);
    internal sealed record Entry(Guid PrefabId, int Anim, BoxChange? Box = null, SfxChange? Sfx = null);
    private sealed record Source(int Version, Entry[] Overrides);

    private readonly string _path;
    private readonly byte[]? _original;
    private readonly Entry[] _entries;

    private PrefabOverrides(string path, byte[]? original, Entry[] entries)
        => (_path, _original, _entries) = (path, original, entries);

    internal string Fingerprint => _original is null ? "missing" : Convert.ToHexString(SHA256.HashData(_original));

    internal static PrefabOverrides Open(string projectRoot)
    {
        var path = Path.Combine(projectRoot, RelativePath);
        var original = ReadOptional(path);
        if (original is null)
            return new(path, null, []);

        var start = original.AsSpan().StartsWith("\uFEFF"u8) ? 3 : 0;
        using var json = JsonDocument.Parse(original.AsMemory(start));
        RejectDuplicateMembers(json.RootElement);
        var source = json.RootElement.Deserialize<Source>(Options)
            ?? throw new InvalidDataException("Expected a prefab override document.");
        if (source.Version != Version)
            throw new InvalidDataException($"Unsupported prefab override version {source.Version}; expected {Version}.");
        Validate(source.Overrides);
        return new(path, original, source.Overrides);
    }

    internal static void WriteGenerated(string projectRoot, string path, string generatedJson)
    {
        var generated = Encoding.UTF8.GetBytes(generatedJson);
        try
        {
            var source = Open(projectRoot);
            if (source._entries.Length != 0)
            {
                var document = new SpriteRecordDocument(generated);
                Apply(document, source._entries, acceptMaterializedValues: false);
                generated = document.Render();
            }
        }
        catch (Exception exception) when (exception is IOException or InvalidDataException or UnauthorizedAccessException or JsonException)
        {
            throw new PrefabOverrideException($"Prefab overrides ({Path.Combine(projectRoot, RelativePath)}): {exception.Message}", exception);
        }
        File.WriteAllBytes(path, generated);
    }

    internal Selection Preview(Guid prefab, int animation, Selection companion)
    {
        var (box, _) = FindBox(prefab);
        var sfx = _entries.SingleOrDefault(entry => entry.PrefabId == prefab && entry.Anim == animation)?.Sfx;
        if (sfx is not null && sfx.Acceleration != companion.Acceleration)
            throw Conflict(prefab, animation, "Acceleration", sfx.Acceleration, companion.Acceleration);
        return companion with { Box = box?.Value ?? companion.Box, Sfx = sfx?.Value ?? companion.Sfx };
    }

    internal Entry[] Edit(Guid prefab, int animation, Selection companion, BodyBox? box, int? sfx)
    {
        var entries = _entries.ToDictionary(entry => (entry.PrefabId, entry.Anim));
        var (oldBox, owner) = FindBox(prefab);
        if (box is { } newBox && newBox != (oldBox?.Value ?? companion.Box))
        {
            var key = (prefab, owner ?? animation);
            var entry = entries.GetValueOrDefault(key) ?? new Entry(prefab, key.Item2);
            entries[key] = entry with { Box = new BoxChange(oldBox?.Original ?? companion.Box, newBox) };
        }
        var selected = entries.GetValueOrDefault((prefab, animation)) ?? new Entry(prefab, animation);
        if (sfx is { } newSfx && newSfx != (selected.Sfx?.Value ?? companion.Sfx))
        {
            entries[(prefab, animation)] = selected with
            {
                Sfx = new SfxChange(selected.Sfx?.Original ?? companion.Sfx, newSfx, companion.Acceleration),
            };
        }
        var updated = entries.Values.ToArray();
        Validate(updated);
        return updated;
    }

    internal bool Save(Entry[] entries)
    {
        if (_entries.SequenceEqual(entries))
        {
            EnsureUnchanged(_path, _original);
            return false;
        }
        var ordered = entries.OrderBy(entry => entry.PrefabId).ThenBy(entry => entry.Anim).ToArray();
        Replace(_path, _original, JsonSerializer.SerializeToUtf8Bytes(new Source(Version, ordered), Options));
        return true;
    }

    internal static void Apply(SpriteRecordDocument document, Entry[] entries, bool acceptMaterializedValues)
    {
        foreach (var entry in entries)
        {
            var (prefab, anim, box, sfx) = entry;
            Selection current;
            try
            {
                current = document.Read(prefab, anim);
            }
            catch (InvalidDataException exception)
            {
                throw new InvalidDataException($"Conflict for prefab {prefab}, Anim {anim}: {exception.Message}", exception);
            }
            if (box is not null && current.Box != box.Original && !(acceptMaterializedValues && current.Box == box.Value))
                throw Conflict(prefab, anim, "Box", box.Original, current.Box);
            if (sfx is not null)
            {
                if (current.Acceleration != sfx.Acceleration)
                    throw Conflict(prefab, anim, "Acceleration", sfx.Acceleration, current.Acceleration);
                if (current.Sfx != sfx.Original && !(acceptMaterializedValues && current.Sfx == sfx.Value))
                    throw Conflict(prefab, anim, "Sfx", sfx.Original, current.Sfx);
            }
            document.Stage(prefab, anim, box?.Value, sfx?.Value);
        }
    }

    internal void StageCompanion(SpriteRecordDocument document, Entry[] entries)
    {
        // Verify the companion against the previous author file before replacing its effective values.
        Apply(document, _entries, acceptMaterializedValues: true);
        foreach (var (prefab, anim, box, sfx) in entries)
            document.Stage(prefab, anim, box?.Value, sfx?.Value);
    }

    private (BoxChange? Box, int? Anim) FindBox(Guid prefab)
    {
        var owner = _entries.SingleOrDefault(entry => entry.PrefabId == prefab && entry.Box is not null);
        return (owner?.Box, owner?.Anim);
    }

    private static InvalidDataException Conflict<T>(Guid prefab, int anim, string field, T expected, T actual)
        => new($"Conflict for prefab {prefab}, Anim {anim}, {field}: expected original {expected}, found {actual}. "
            + "Review the PSX source and the prefab override before regenerating.");

    private static void Validate(Entry[] entries)
    {
        var keys = new HashSet<(Guid, int)>();
        var boxes = new HashSet<Guid>();
        foreach (var entry in entries)
        {
            if (entry is null || entry.PrefabId == Guid.Empty || entry.Anim < 0 || (entry.Box is null && entry.Sfx is null))
                throw new InvalidDataException("Each prefab override needs a non-empty PrefabId, a non-negative Anim and Box or Sfx.");
            if (!keys.Add((entry.PrefabId, entry.Anim)))
                throw new InvalidDataException($"Duplicate override for prefab {entry.PrefabId}, Anim {entry.Anim}.");
            if (entry.Box is { } box)
            {
                if (!boxes.Add(entry.PrefabId))
                    throw new InvalidDataException($"Logical box overrides are shared by all animations; prefab {entry.PrefabId} declares more than one.");
                SpriteRecordDocument.ValidateBox(box.Original);
                SpriteRecordDocument.ValidateBox(box.Value);
            }
            if (entry.Sfx is { } sfx)
            {
                SpriteRecordDocument.ValidateByte(sfx.Original, "Sfx.Original");
                SpriteRecordDocument.ValidateByte(sfx.Value, "Sfx.Value");
                SpriteRecordDocument.ValidateByte(sfx.Acceleration, "Sfx.Acceleration");
            }
        }
    }

    private static void RejectDuplicateMembers(JsonElement node)
    {
        if (node.ValueKind == JsonValueKind.Object)
        {
            var names = new HashSet<string>(StringComparer.Ordinal);
            foreach (var member in node.EnumerateObject())
            {
                if (!names.Add(member.Name))
                    throw new InvalidDataException($"Duplicate prefab override member '{member.Name}'.");
                RejectDuplicateMembers(member.Value);
            }
        }
        else if (node.ValueKind == JsonValueKind.Array)
        {
            foreach (var item in node.EnumerateArray())
                RejectDuplicateMembers(item);
        }
    }

    private static byte[]? ReadOptional(string path)
    {
        try { return File.ReadAllBytes(path); }
        catch (FileNotFoundException) { return null; }
        catch (DirectoryNotFoundException) { return null; }
    }

    internal static void EnsureUnchanged(string path, byte[]? original)
    {
        var current = ReadOptional(path);
        if (original is null ? current is not null : current is null || !original.AsSpan().SequenceEqual(current))
            throw new IOException($"'{path}' changed since opening; refusing to overwrite it.");
    }

    internal static void Replace(string path, byte[]? original, byte[] updated)
    {
        var directory = Directory.CreateDirectory(Path.GetDirectoryName(path)!).FullName;
        if (File.GetAttributes(directory).HasFlag(FileAttributes.ReparsePoint)
            || (File.Exists(path) && File.GetAttributes(path).HasFlag(FileAttributes.ReparsePoint)))
            throw new IOException($"Refusing to write '{path}' through a symbolic link.");

        var temporary = $"{path}.{Guid.NewGuid():N}.tmp";
        try
        {
            File.WriteAllBytes(temporary, updated);
            EnsureUnchanged(path, original);
            if (original is null)
                File.Move(temporary, path);
            else
                File.Replace(temporary, path, null);
        }
        finally
        {
            File.Delete(temporary);
        }
    }
}
