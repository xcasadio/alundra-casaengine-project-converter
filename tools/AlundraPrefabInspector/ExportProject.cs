using System.Globalization;
using System.Text.Json;

namespace AlundraPrefabInspector;

internal sealed class ExportProject
{
    private static readonly string[] DirectionNames = ["down", "up", "left", "right"];
    private readonly string _root;
    private readonly Dictionary<Guid, Asset> _assets;

    internal sealed record Asset(Guid Id, string Name, string RelativePath);

    internal ExportProject(string root)
    {
        _root = Path.GetFullPath(root);
        using var catalog = Open("AssetInfos.json");
        _assets = Index(catalog.RootElement.GetProperty("asset_infos").EnumerateArray().Select(node =>
        {
            var id = node.GetProperty("id").GetGuid();
            return (id, new Asset(id, node.GetProperty("name").GetString() ?? "",
                node.GetProperty("file_name").GetString() ?? ""));
        }), "asset GUID");
    }

    internal Asset Prefab(Guid id) => Find(id, ".entity");

    internal void DescribePrefab(Guid prefabId, int animation, IReadOnlyList<SpriteRecordDocument.Direction> directions, TextWriter output)
    {
        var prefab = Prefab(prefabId);
        using var doc = Open(prefab.RelativePath);
        var entity = doc.RootElement;
        if (entity.GetProperty("id").GetGuid() != prefab.Id)
            throw new InvalidDataException($"'{prefab.RelativePath}' does not contain prefab '{prefabId}'.");

        var components = Components(entity.GetProperty("root_component"))
            .Concat(entity.GetProperty("components").EnumerateArray().SelectMany(Components)).ToArray();
        var animated = Component("AnimatedSpriteComponent")
            ?? throw new InvalidDataException($"Prefab '{prefabId}' has no AnimatedSpriteComponent.");
        var clips = animated.GetProperty("animations").EnumerateArray().Select(value =>
        {
            var asset = Find(value.GetGuid(), ".anim2d");
            using var clip = Open(asset.RelativePath);
            var root = clip.RootElement;
            if (root.GetProperty("id").GetGuid() != asset.Id)
                throw new InvalidDataException($"'{asset.RelativePath}' does not contain clip '{asset.Id}'.");
            return (Asset: asset, Name: root.GetProperty("name").GetString() ?? "",
                Type: root.GetProperty("animation_type").GetString(),
                Collisions: root.TryGetProperty("collision_keyframes", out var keys) ? keys.GetArrayLength() : 0);
        }).ToArray();

        output.WriteLine($"Prefab {prefab.Name}: {prefab.Id} ({prefab.RelativePath})");
        if (Component("CollisionComponent") is { } collision)
        {
            foreach (var fixture in collision.GetProperty("fixtures").EnumerateArray())
            {
                var shape = fixture.GetProperty("shape");
                var type = shape.GetProperty("shape_type").GetString();
                output.WriteLine(type == "Box"
                    ? $"  Native fixture (read-only): Box {shape.GetProperty("w")}, {shape.GetProperty("h")}, {shape.GetProperty("l")}"
                    : $"  Native fixture (read-only): {type}");
            }
        }
        if (Component("CharacterControllerComponent") is { } controller)
        {
            var settings = controller.GetProperty("settings");
            output.WriteLine($"  Native capsule (read-only): radius={settings.GetProperty("radius")}, height={settings.GetProperty("height")}");
        }

        foreach (var direction in directions)
        {
            var name = DirectionNames[direction.Index];
            var suffix = $"_anim{animation.ToString(CultureInfo.InvariantCulture)}_{name}";
            var matches = clips.Where(clip => clip.Name.EndsWith(suffix, StringComparison.Ordinal)).ToArray();
            if (matches.Length != 1)
                throw new InvalidDataException($"Expected one linked clip for '{suffix}', found {matches.Length}.");
            var clip = matches[0];
            var end = direction.ChainTo is { } target ? $"{direction.End} -> {target}" : direction.End;
            output.WriteLine($"  {name}: {end}; clip {clip.Asset.Id} ({clip.Asset.RelativePath}); {clip.Type}, {clip.Collisions} collision key(s)");
        }

        JsonElement? Component(string type)
        {
            var matches = components.Where(node => node.GetProperty("type").GetString() == type).ToArray();
            return matches.Length switch
            {
                0 => null,
                1 => matches[0],
                _ => throw new InvalidDataException($"Prefab '{prefabId}' has multiple '{type}' components."),
            };
        }
    }

    internal AudioLinks AudioFor(int[] maps)
    {
        using var table = Open("Maps/sound-group-index.json");
        var groups = Index(table.RootElement.EnumerateObject().Select(node =>
            (int.Parse(node.Name, NumberStyles.None, CultureInfo.InvariantCulture), node.Value.GetInt32())), "map ID");
        return new AudioLinks(this, maps.Select(map =>
        {
            if (!groups.TryGetValue(map, out var group) || group < 0)
                throw new InvalidDataException($"Map '{map}' has no valid sound group.");
            return (map, group);
        }).ToArray());
    }

    internal sealed class AudioLinks(ExportProject project, (int Map, int Group)[] maps)
    {
        internal IReadOnlyList<string> Resolve(int cue)
        {
            using var manifest = project.Open("Sounds/sfx-manifest.json");
            var sounds = Index(manifest.RootElement.EnumerateArray().Select(record =>
                (record.GetProperty("id").GetInt32(), (Vab: record.GetProperty("vab_id").GetInt32(), Record: record))), "SFX ID");
            var knownGroups = sounds.Values.Select(sound => sound.Vab).ToHashSet();
            // Same VAB selection as Alundra.Audio.SfxBank.TryResolve, without loading the game.
            return maps.Select(context =>
            {
                var (map, group) = context;
                if (!knownGroups.Contains(group))
                    throw new InvalidDataException($"Map '{map}' has unknown sound group '{group}'.");
                if (cue == 0)
                    return $"map {map} / group {group}: no cue";

                var current = cue;
                var seen = new HashSet<int>();
                while (seen.Add(current) && sounds.TryGetValue(current, out var sound))
                {
                    var (vab, record) = sound;
                    if (current == cue && vab == -2)
                        break;
                    if (vab == -1 || vab == group)
                    {
                        if (!record.TryGetProperty("tones", out var tones)
                            || tones.ValueKind != JsonValueKind.Array || tones.GetArrayLength() == 0)
                            break;
                        var files = tones.EnumerateArray().Select(tone =>
                        {
                            var asset = project.Find(tone.GetProperty("asset_id").GetGuid(), ".wav");
                            if (!string.Equals(Path.GetFileName(HostPath(asset.RelativePath)), tone.GetProperty("file").GetString(),
                                    StringComparison.OrdinalIgnoreCase) || !File.Exists(project.FullPath(asset.RelativePath)))
                                throw new InvalidDataException($"SFX '{current}' has a missing or mismatched WAV '{asset.RelativePath}'.");
                            return $"{asset.RelativePath} ({asset.Id})";
                        });
                        return $"map {map} / group {group}: SFX {cue} -> {current}, {string.Join("; ", files)}";
                    }
                    if (!record.TryGetProperty("ref_sfx_id", out var reference) || (current = reference.GetInt32()) == 0)
                        break;
                }
                throw new InvalidDataException($"SFX '{cue}' cannot resolve for map '{map}' (group '{group}').");
            }).ToArray();
        }
    }

    private Asset Find(Guid id, string extension)
        => _assets.TryGetValue(id, out var asset)
           && string.Equals(Path.GetExtension(asset.RelativePath), extension, StringComparison.OrdinalIgnoreCase)
            ? asset : throw new InvalidDataException($"No '{extension}' asset for GUID '{id}'.");

    private JsonDocument Open(string relative) => JsonDocument.Parse(File.ReadAllText(FullPath(relative)));

    private string FullPath(string relative)
    {
        var path = HostPath(relative);
        if (Path.IsPathRooted(path) || path.Split(Path.DirectorySeparatorChar).Contains(".."))
            throw new InvalidDataException($"Asset path '{relative}' is not inside the export.");
        return Path.Combine(_root, path);
    }

    private static string HostPath(string path) => path.Replace('\\', Path.DirectorySeparatorChar).Replace('/', Path.DirectorySeparatorChar);

    private static Dictionary<TKey, TValue> Index<TKey, TValue>(IEnumerable<(TKey Key, TValue Value)> values, string keyName)
        where TKey : notnull
    {
        var result = new Dictionary<TKey, TValue>();
        foreach (var (key, value) in values)
            if (!result.TryAdd(key, value))
                throw new InvalidDataException($"Ambiguous {keyName} '{key}'.");
        return result;
    }

    private static IEnumerable<JsonElement> Components(JsonElement component)
    {
        yield return component;
        if (component.TryGetProperty("children_component", out var children))
            foreach (var child in children.EnumerateArray().SelectMany(Components))
                yield return child;
    }
}
