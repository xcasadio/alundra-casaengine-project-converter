using System.Globalization;
using Newtonsoft.Json.Linq;

namespace AlundraCasaEngineProjectConverter.Writers;

public static partial class TiledAuthoring249
{
    private const string PrefabKey = EntityPrefabLinkWriter.PrefabAssetIdPropertyKey;

    private static void PrepareEntities(string projectDirectory, JObject map, JObject asset)
    {
        var prefabs = new PrefabLookup(projectDirectory);
        foreach (var (marker, properties, baked, label) in PairEntities(map, asset))
        {
            var prefabId = prefabs.Resolve((string?)baked[PrefabKey], label);
            // EntityRecordMapper uses centred half-tile coordinates, not the exporter's lossy preview rectangle.
            marker["x"] = (ReadByte(baked, "XPos", label) + 1) * (TileWidth / 2);
            marker["y"] = (ReadByte(baked, "YPos", label) + 1) * (TileHeight / 2);
            marker["point"] = true;
            marker["width"] = 0;
            marker["height"] = 0;
            marker.Remove("rotation");
            foreach (var property in properties.OfType<JObject>()
                         .Where(property => (string?)property["name"] is "XPos" or "YPos" or "Height" or PrefabKey).ToArray())
                property.Remove();
            properties.Add(Property("Height", "int", ReadByte(baked, "Height", label)));
            properties.Add(Property(PrefabKey, "string", prefabId.ToString()));
        }
    }

    private static void ReimportEntities(string projectDirectory, JObject map, JObject asset)
    {
        var prefabs = new PrefabLookup(projectDirectory);
        foreach (var (marker, properties, baked, label) in PairEntities(map, asset))
        {
            if (marker["point"]?.Type != JTokenType.Boolean || !(bool)marker["point"]! ||
                marker["gid"] != null || marker["template"] != null ||
                new[] { "width", "height", "rotation" }.Any(key => ((decimal?)marker[key] ?? 0) != 0))
                throw new InvalidDataException($"{label}: expected an unrotated point marker, not a tile, template or rectangle.");

            var prefabId = prefabs.Resolve((string?)MarkerProperty(properties, PrefabKey, "string", label), label);
            if (!Guid.TryParse((string?)baked[PrefabKey], out var bakedId) || prefabId != bakedId)
                throw new InvalidDataException($"{label}: '{PrefabKey}' must keep the baked sprite-bank prefab ({bakedId}).");

            var height = MarkerProperty(properties, "Height", "int", label);
            if (height.Type != JTokenType.Integer || (decimal)height is < byte.MinValue or > byte.MaxValue)
                throw new InvalidDataException($"{label}: 'Height' must be an explicit integer byte (0–255).");

            baked["XPos"] = DecodeCoordinate(marker["x"], TileWidth / 2, "X", label).ToString(CultureInfo.InvariantCulture);
            baked["YPos"] = DecodeCoordinate(marker["y"], TileHeight / 2, "Y", label).ToString(CultureInfo.InvariantCulture);
            baked["Height"] = ((int)height).ToString(CultureInfo.InvariantCulture);
        }
    }

    private static IEnumerable<(JObject Marker, JArray Properties, JObject Baked, string Label)> PairEntities(JObject map, JObject asset)
    {
        var name = EntityPrefabLinkWriter.EntitiesLayerName;
        var layer = Named(RequiredArray(map, "layers"), name);
        if ((string?)layer["type"] != "objectgroup" ||
            new[] { "x", "y", "offsetx", "offsety" }.Any(key => ((decimal?)layer[key] ?? 0) != 0))
            throw new InvalidDataException($"'{name}' must be an object layer at the map origin.");
        var markers = RequiredArray(layer, "objects");
        var records = RequiredArray(Named(RequiredArray(asset, "object_layers"), name), "objects");
        if (markers.Count != records.Count)
            throw new InvalidDataException($"'{name}' must contain the original {records.Count} instance markers.");
        var index = new Dictionary<int, JObject>();
        foreach (var marker in markers)
        {
            if (marker is not JObject obj || obj["id"]?.Type != JTokenType.Integer ||
                !index.TryAdd((int)obj["id"]!, obj))
                throw new InvalidDataException($"'{name}' requires a unique integer id on each marker.");
        }
        foreach (var record in records.OfType<JObject>())
        {
            var id = (int?)record["id"] ?? throw new InvalidDataException($"Missing baked '{name}' object id.");
            var label = $"{name} object {id} ({(string?)record["name"]})";
            if (!index.Remove(id, out var marker))
                throw new InvalidDataException($"{label}: missing original marker id.");
            var baked = record["custom_properties"] as JObject
                ?? throw new InvalidDataException($"{label}: missing baked instance properties.");
            var properties = RequiredArray(marker, "properties");
            var entityIndex = MarkerProperty(properties, "Index", "int", label);
            if (entityIndex.Type != JTokenType.Integer ||
                !int.TryParse((string?)baked["Index"], NumberStyles.None, CultureInfo.InvariantCulture, out var bakedIndex) ||
                (decimal)entityIndex != bakedIndex)
                throw new InvalidDataException($"{label}: 'Index' must keep its baked instance identity.");
            yield return (marker, properties, baked, label);
        }
        if (index.Count != 0)
            throw new InvalidDataException($"'{name}' contains a marker without a matching baked instance.");
    }

    private static int DecodeCoordinate(JToken? coordinate, int step, string axis, string label)
    {
        if (coordinate?.Type is JTokenType.Integer or JTokenType.Float)
        {
            var pixel = (decimal)coordinate;
            if (pixel >= step && pixel <= step * (byte.MaxValue + 1) && pixel % step == 0)
                return (int)(pixel / step) - 1;
        }
        throw new InvalidDataException(
            $"{label}: marker {axis}={coordinate} is not representable; use a multiple of {step} pixels from {step} to {step * (byte.MaxValue + 1)}.");
    }

    private static byte ReadByte(JObject baked, string key, string label) =>
        byte.TryParse((string?)baked[key], NumberStyles.None, CultureInfo.InvariantCulture, out var value)
            ? value : throw new InvalidDataException($"{label}: missing or invalid baked '{key}'.");

    private static JObject Property(string name, string type, JToken value) =>
        new() { ["name"] = name, ["type"] = type, ["value"] = value };

    private static JToken MarkerProperty(JArray properties, string key, string type, string label)
    {
        var matches = properties.OfType<JObject>().Where(property => (string?)property["name"] == key).ToArray();
        if (matches.Length != 1 || (string?)matches[0]["type"] != type || matches[0]["value"] is not JValue value)
            throw new InvalidDataException($"{label}: expected exactly one '{key}' property of type '{type}'.");
        return value;
    }

    private sealed class PrefabLookup(string projectDirectory)
    {
        private readonly string _root = Path.GetFullPath(projectDirectory);
        private readonly HashSet<Guid> _verified = [];
        private ILookup<Guid, JObject>? _entries;

        public Guid Resolve(string? reference, string label)
        {
            if (!Guid.TryParse(reference, out var id) || id == Guid.Empty)
                throw new InvalidDataException($"{label}: invalid '{PrefabKey}' GUID.");
            if (_verified.Contains(id))
                return id;

            _entries ??= RequiredArray(ReadJson(Path.Combine(_root, "AssetInfos.json")), "asset_infos").OfType<JObject>()
                .ToLookup(entry => Guid.TryParse((string?)entry["id"], out var key) ? key : Guid.Empty);
            var entries = _entries[id].ToArray();
            var fileName = entries.Length == 1 ? (string?)entries[0]["file_name"] : null;
            if (fileName is null || Path.IsPathRooted(fileName) ||
                !string.Equals(Path.GetExtension(fileName), ".entity", StringComparison.OrdinalIgnoreCase))
                throw new InvalidDataException($"{label}: '{PrefabKey}' {id} does not resolve to a unique .entity catalog entry.");
            var path = Path.GetFullPath(Path.Combine(_root, fileName));
            var relative = Path.GetRelativePath(_root, path);
            if (Path.IsPathRooted(relative) || relative.StartsWith($"..{Path.DirectorySeparatorChar}", StringComparison.Ordinal) ||
                !File.Exists(path) || !Guid.TryParse((string?)ReadJson(path)["id"], out var assetId) || assetId != id)
                throw new InvalidDataException($"{label}: '{PrefabKey}' {id} does not resolve to a matching prefab in the copied project.");

            _verified.Add(id);
            return id;
        }
    }
}
