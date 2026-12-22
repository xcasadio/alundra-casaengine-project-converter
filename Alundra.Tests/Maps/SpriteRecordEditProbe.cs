using System.Globalization;
using System.IO;
using System.Text;
using System.Text.Json;

namespace Alundra.Tests.Maps;

// Test-only document: locate the existing numeric literals, never serialize the catalog.
internal sealed class SpriteRecordEditProbe
{
    private static readonly string[] BoxFields = ["OffsetX", "OffsetY", "OffsetZ", "SizeX", "SizeY", "SizeZ"];
    private readonly string _path;
    private readonly byte[] _original;
    private readonly Dictionary<Guid, Token> _records = new();
    private readonly Dictionary<int, (Token Token, int Value)> _edits = new();

    internal readonly record struct BodyBox(int X, int Y, int Z, int Width, int Height, int Depth)
    {
        internal int[] Values() => [X, Y, Z, Width, Height, Depth];
    }

    internal readonly record struct Selection(BodyBox Box, int Sfx, int Acceleration);
    private readonly record struct Token(int Start, int Length);

    internal SpriteRecordEditProbe(string path)
    {
        _path = Path.GetFullPath(path);
        _original = File.ReadAllBytes(_path);
        var start = _original.AsSpan().StartsWith("\uFEFF"u8) ? 3 : 0;
        foreach (var (key, token) in Members(new Token(start, _original.Length - start)))
        {
            if (!Guid.TryParseExact(key, "D", out var id) || id == Guid.Empty || !_records.TryAdd(id, token))
                throw new InvalidDataException($"Invalid or ambiguous prefab key '{key}'.");
        }
    }

    internal Selection Read(Guid prefab, int animation) => Locate(prefab, animation).Selection;

    internal void Stage(Guid prefab, int animation, BodyBox box, int sfx)
    {
        ValidateBox(box);
        ValidateByte(sfx, "Sfx");
        var (boxTokens, sfxToken, before) = Locate(prefab, animation);
        var previous = before.Box.Values();
        var next = box.Values();
        for (var index = 0; index < next.Length; index++)
            StageValue(boxTokens[index], previous[index], next[index]);
        StageValue(sfxToken, before.Sfx, sfx);
    }

    internal bool Save()
    {
        if (_edits.Count == 0)
            return false;

        using var updated = new MemoryStream();
        var position = 0;
        foreach (var (token, value) in _edits.Values.OrderBy(edit => edit.Token.Start))
        {
            updated.Write(_original.AsSpan(position, token.Start - position));
            updated.Write(Encoding.UTF8.GetBytes(value.ToString(CultureInfo.InvariantCulture)));
            position = token.Start + token.Length;
        }
        updated.Write(_original.AsSpan(position));

        var temporary = $"{_path}.{Guid.NewGuid():N}.tmp";
        try
        {
            File.WriteAllBytes(temporary, updated.ToArray());
            if (!_original.AsSpan().SequenceEqual(File.ReadAllBytes(_path)))
                throw new IOException("The sprite records changed since opening; refusing to overwrite them.");
            File.Replace(temporary, _path, null);
            return true;
        }
        finally
        {
            File.Delete(temporary);
        }
    }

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
        ValidateBox(box);

        Dictionary<string, Token>? selected = null;
        var indices = new HashSet<int>();
        var array = Require(members, "AnimSets");
        var reader = new Utf8JsonReader(_original.AsSpan(array.Start, array.Length));
        if (!reader.Read() || reader.TokenType != JsonTokenType.StartArray)
            throw new InvalidDataException("Expected an AnimSets array.");
        while (reader.Read() && reader.TokenType != JsonTokenType.EndArray)
        {
            var row = Members(TakeToken(ref reader, array.Start));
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

    private static void ValidateByte(int value, string name)
    {
        if ((uint)value > byte.MaxValue)
            throw new InvalidDataException($"'{name}' must be an unsigned byte.");
    }

    private static void ValidateBox(BodyBox box)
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
