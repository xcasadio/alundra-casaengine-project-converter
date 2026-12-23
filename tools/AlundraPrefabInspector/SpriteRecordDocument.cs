using System.Globalization;
using System.Security.Cryptography;
using System.Text;
using System.Text.Json;
using System.Text.Json.Serialization;

namespace AlundraPrefabInspector;

// Locate existing numeric literals without serializing the catalog.
internal sealed class SpriteRecordDocument
{
    private static readonly string[] BoxFields = ["OffsetX", "OffsetY", "OffsetZ", "SizeX", "SizeY", "SizeZ"];
    private readonly string? _path;
    private readonly byte[] _original;
    private readonly Dictionary<Guid, Token> _records = new();
    private readonly Dictionary<int, (Token Token, int Value)> _edits = new();

    [method: JsonConstructor]
    internal readonly record struct BodyBox(int X, int Y, int Z, int Width, int Height, int Depth)
    {
        internal int[] Values() => [X, Y, Z, Width, Height, Depth];
    }

    internal readonly record struct Selection(BodyBox Box, int Sfx, int Acceleration);
    internal readonly record struct Direction(int Index, string End, int? ChainTo);
    private readonly record struct Token(int Start, int Length);

    internal SpriteRecordDocument(string path) : this(File.ReadAllBytes(path))
    {
        _path = Path.GetFullPath(path);
    }

    internal SpriteRecordDocument(byte[] original)
    {
        _original = original;
        var start = _original.AsSpan().StartsWith("\uFEFF"u8) ? 3 : 0;
        foreach (var (key, token) in Members(new Token(start, _original.Length - start)))
        {
            if (!Guid.TryParseExact(key, "D", out var id) || id == Guid.Empty || !_records.TryAdd(id, token))
                throw new InvalidDataException($"Invalid or ambiguous prefab key '{key}'.");
        }
    }

    internal string Fingerprint => Convert.ToHexString(SHA256.HashData(_original));

    internal Dictionary<Guid, string> Banks()
    {
        var result = new Dictionary<Guid, string>();
        var keys = new HashSet<string>(StringComparer.Ordinal);
        foreach (var (id, token) in _records)
        {
            var bank = String(Require(Members(token), "BankKey"));
            if (string.IsNullOrEmpty(bank) || !keys.Add(bank))
                throw new InvalidDataException($"Missing or ambiguous BankKey '{bank}' for '{id}'.");
            result.Add(id, bank);
        }
        return result;
    }

    internal Selection Read(Guid prefab, int animation) => Locate(prefab, animation).Selection;

    internal IReadOnlyList<Direction> Directions(Guid prefab, int animation)
    {
        var token = Require(Members(_records[prefab]), "IdsvAnimDirs");
        var directions = new Dictionary<int, Direction>();
        foreach (var row in ArrayMembers(token, "IdsvAnimDirs"))
        {
            if (Integer(Require(row, "Anim")) != animation)
                continue;
            var index = Integer(Require(row, "Direction"));
            var end = String(Require(row, "End"));
            var chainTo = row.TryGetValue("ChainTo", out var target) ? Integer(target) : (int?)null;
            if (index is < 0 or > 3 || end is not ("Loop" or "Hold" or "Chain")
                || (end == "Chain" ? chainTo is null or < 0 : chainTo.HasValue)
                || !directions.TryAdd(index, new Direction(index, end, chainTo)))
                throw new InvalidDataException($"Invalid or ambiguous direction '{index}' for animation '{animation}'.");
        }
        if (directions.Count == 0)
            throw new InvalidDataException($"Animation '{animation}' has no direction in IdsvAnimDirs.");
        return directions.Values.OrderBy(direction => direction.Index).ToArray();
    }

    internal void Stage(Guid prefab, int animation, BodyBox? box, int? sfx)
    {
        if (box is { } proposedBox)
            ValidateBox(proposedBox);
        if (sfx is { } proposedSfx)
            ValidateByte(proposedSfx, "Sfx");
        var (boxTokens, sfxToken, before) = Locate(prefab, animation);
        if (box is { } newBox)
        {
            ValidateBox(before.Box);
            var previous = before.Box.Values();
            var next = newBox.Values();
            for (var index = 0; index < next.Length; index++)
                StageValue(boxTokens[index], previous[index], next[index]);
        }
        if (sfx is { } newSfx)
            StageValue(sfxToken, before.Sfx, newSfx);
    }

    internal byte[] Render()
    {
        if (_edits.Count == 0)
            return _original;

        using var updated = new MemoryStream();
        var position = 0;
        foreach (var (token, value) in _edits.Values.OrderBy(edit => edit.Token.Start))
        {
            updated.Write(_original.AsSpan(position, token.Start - position));
            updated.Write(Encoding.UTF8.GetBytes(value.ToString(CultureInfo.InvariantCulture)));
            position = token.Start + token.Length;
        }
        updated.Write(_original.AsSpan(position));
        return updated.ToArray();
    }

    internal void EnsureUnchanged() => PrefabOverrides.EnsureUnchanged(FilePath, _original);

    internal bool Save()
    {
        if (_edits.Count == 0)
            return false;
        PrefabOverrides.Replace(FilePath, _original, Render());
        return true;
    }

    private string FilePath => _path ?? throw new InvalidOperationException("The sprite document is not backed by a file.");

    private void StageValue(Token token, int before, int after)
    {
        if (before == after)
            _edits.Remove(token.Start);
        else
            _edits[token.Start] = (token, after);
    }

    private (Token[] Box, Token Sfx, Selection Selection) Locate(Guid prefab, int animation)
    {
        if (!_records.TryGetValue(prefab, out var record))
            throw new InvalidDataException($"Unknown prefab '{prefab}'.");

        var members = Members(record);
        var boxTokens = BoxFields.Select(field => Require(members, field)).ToArray();
        var values = boxTokens.Select(Integer).ToArray();
        var box = new BodyBox(values[0], values[1], values[2], values[3], values[4], values[5]);

        Dictionary<string, Token>? selected = null;
        var indices = new HashSet<int>();
        foreach (var row in ArrayMembers(Require(members, "AnimSets"), "AnimSets"))
        {
            var index = Integer(Require(row, "Anim"));
            if (index < 0 || !indices.Add(index))
                throw new InvalidDataException($"Invalid or ambiguous Anim index '{index}'.");
            if (index == animation)
                selected = row;
        }
        if (selected == null)
            throw new InvalidDataException($"Unknown Anim index '{animation}' for prefab '{prefab}'.");

        var cue = Require(selected, "Sfx");
        var sfx = Integer(cue);
        var acceleration = Integer(Require(selected, "Acceleration"));
        ValidateByte(sfx, "Sfx");
        ValidateByte(acceleration, "Acceleration");
        return (boxTokens, cue, new Selection(box, sfx, acceleration));
    }

    private List<Dictionary<string, Token>> ArrayMembers(Token token, string name)
    {
        var reader = new Utf8JsonReader(_original.AsSpan(token.Start, token.Length));
        if (!reader.Read() || reader.TokenType != JsonTokenType.StartArray)
            throw new InvalidDataException($"Expected a '{name}' array.");
        var items = new List<Dictionary<string, Token>>();
        while (reader.Read() && reader.TokenType != JsonTokenType.EndArray)
            items.Add(Members(TakeToken(ref reader, token.Start)));
        return items;
    }

    private Dictionary<string, Token> Members(Token token)
    {
        var reader = new Utf8JsonReader(_original.AsSpan(token.Start, token.Length));
        if (!reader.Read() || reader.TokenType != JsonTokenType.StartObject)
            throw new InvalidDataException("Expected a JSON object.");
        var members = new Dictionary<string, Token>(StringComparer.Ordinal);
        while (reader.Read() && reader.TokenType == JsonTokenType.PropertyName)
        {
            var name = reader.GetString()!;
            if (!reader.Read())
                throw new InvalidDataException($"Missing value for '{name}'.");
            if (!members.TryAdd(name, TakeToken(ref reader, token.Start)))
                throw new InvalidDataException($"Ambiguous JSON member '{name}'.");
        }
        if (reader.TokenType != JsonTokenType.EndObject || reader.Read())
            throw new InvalidDataException("Expected exactly one JSON object.");
        return members;
    }

    private static Token TakeToken(ref Utf8JsonReader reader, int origin)
    {
        var start = (int)reader.TokenStartIndex;
        reader.Skip();
        return new Token(origin + start, (int)reader.BytesConsumed - start);
    }

    private static Token Require(Dictionary<string, Token> members, string name)
        => members.TryGetValue(name, out var token) ? token : throw new InvalidDataException($"Missing '{name}'.");

    private int Integer(Token token)
    {
        var reader = new Utf8JsonReader(_original.AsSpan(token.Start, token.Length));
        if (reader.Read() && reader.TokenType == JsonTokenType.Number && reader.TryGetInt32(out var value))
            return value;
        throw new InvalidDataException($"Expected an integer at byte {token.Start}.");
    }

    private string String(Token token)
    {
        var reader = new Utf8JsonReader(_original.AsSpan(token.Start, token.Length));
        if (reader.Read() && reader.TokenType == JsonTokenType.String)
            return reader.GetString()!;
        throw new InvalidDataException($"Expected a string at byte {token.Start}.");
    }

    internal static void ValidateByte(int value, string name)
    {
        if ((uint)value > byte.MaxValue)
            throw new InvalidDataException($"'{name}' must be an unsigned byte.");
    }

    internal static void ValidateBox(BodyBox box)
    {
        // Match the fixed-point arithmetic and clip bounds in EntitySpawnFactory.SetEntityDimensions.
        ValidateAxis(box.X, box.Width, 0x4e00000);
        ValidateAxis(box.Y, box.Height, 0x3c00000);
        ValidateAxis(box.Z, box.Depth, 0x7800000);

        static void ValidateAxis(int offset, int size, int clipBound)
        {
            var end = ((long)offset + size) << 16;
            if (size <= 0 || (long)size << 16 > int.MaxValue
                || Math.Abs((long)offset << 16) > int.MaxValue
                || end is < int.MinValue or > int.MaxValue
                || (clipBound - end) is < int.MinValue or > int.MaxValue)
                throw new InvalidDataException("The body must be positive and fit the gameplay fixed-point bounds.");
        }
    }
}
