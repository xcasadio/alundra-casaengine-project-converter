using System.Drawing;
using System.Globalization;
using AlundraCasaEngineProjectConverter.Readers;
using AlundraDataExtractor;
using AlundraExtraction;
using CasaEngine.EditorServices.Tiled;
using CasaEngine.Framework.AI.Navigation;
using CasaEngine.Framework.Assets.TileMap;
using Newtonsoft.Json;
using Newtonsoft.Json.Linq;

namespace AlundraCasaEngineProjectConverter.Writers;

public static partial class TiledAuthoring249
{
    private const int MapIndex = 249;
    private const int TileWidth = 24;
    private const int TileHeight = 16;
    private const int PaletteColumns = 16;
    private const int PaletteSize = 256;
    private const string GraphicSource = "map_249_tileset.tsj";
    private const string GraphicImage = "map_249_tileset.png";
    private const string PaletteName = "map_249_terrain";
    private const string PaletteSource = PaletteName + ".tsj";
    private const string PaletteImage = PaletteName + ".png";
    private const string ValueProperty = "alundra.rawValue";

    private static readonly MapLocation Location = new("Inoa", "Inoa (inner)-249");
    private static readonly (string Layer, string Field)[] TerrainLayers =
    [
        ("Terrain Height", "height"),
        ("Terrain Slope", "slope"),
        ("Terrain Surface", "ground_property"),
        ("Terrain Walkability", "walkability"),
    ];

    internal static int Run(string[] args)
    {
        if (args.Length != 2)
        {
            Console.Error.WriteLine("Usage: alundra-project-generator --prepare-tiled-249|--reimport-tiled-249 <copiedProjectDir>");
            return 1;
        }

        try
        {
            if (args[0] == "--prepare-tiled-249")
                Prepare(args[1]);
            else
                Reimport(args[1]);
            return 0;
        }
        catch (Exception exception) when (exception is IOException or InvalidDataException or JsonException
                                           or UnauthorizedAccessException or NotSupportedException or OverflowException)
        {
            Console.Error.WriteLine($"Map {MapIndex}: {exception.Message}");
            return 1;
        }
    }

    public static void Prepare(string projectDirectory)
    {
        var tmjPath = MapPath(projectDirectory);
        var (asset, _, cells) = ReadAsset(tmjPath);
        var map = ReadJson(tmjPath);
        var layers = RequiredArray(map, "layers");
        var tilesets = RequiredArray(map, "tilesets");
        if (tilesets.Count != 1 || TerrainLayers.Any(field => layers.Any(layer => (string?)layer["name"] == field.Layer)))
            throw new InvalidDataException("Preparation requires the original TMJ, with one graphic tileset and no terrain layers.");

        var imported = Import(tmjPath, map, asset);
        ApplyDecor(imported, asset, preparing: true);
        var firstGid = checked(imported.Tileset.FirstGid + imported.Tileset.TileCount);
        tilesets.Add(new JObject { ["firstgid"] = firstGid, ["source"] = PaletteSource });
        var nextLayerId = Math.Max((int?)map["nextlayerid"] ?? 1, layers.Max(layer => (int)layer["id"]!) + 1);
        foreach (var (name, field) in TerrainLayers)
        {
            var values = ReadValues(cells, field, imported.Width * imported.Height);
            layers.Add(new JObject
            {
                ["id"] = nextLayerId++,
                ["name"] = name,
                ["type"] = "tilelayer",
                ["x"] = 0,
                ["y"] = 0,
                ["width"] = imported.Width,
                ["height"] = imported.Height,
                ["visible"] = false,
                ["opacity"] = 0.75,
                ["data"] = new JArray(values.Select(value => firstGid + value)),
            });
        }
        map["nextlayerid"] = nextLayerId;
        PrepareEntities(projectDirectory, map, asset);

        WritePalette(Path.GetDirectoryName(tmjPath)!);
        SaveJson(tmjPath, map);
    }

    public static void Reimport(string projectDirectory)
    {
        var tmjPath = MapPath(projectDirectory);
        var (asset, properties, cells) = ReadAsset(tmjPath);
        var map = ReadJson(tmjPath);
        var tilesets = RequiredArray(map, "tilesets");
        if (tilesets.Count != 2 || (string?)tilesets[1]!["source"] != PaletteSource)
            throw new InvalidDataException($"Expected the original graphic tileset and the '{PaletteSource}' terrain palette.");

        var imported = Import(tmjPath, map, asset);
        var palette = imported.Tilesets[1];
        var tileCount = imported.Width * imported.Height;
        var layers = RequiredArray(map, "layers");
        foreach (var (name, field) in TerrainLayers)
        {
            var raw = Named(layers, name);
            if ((string?)raw["type"] != "tilelayer" ||
                new[] { "x", "y", "offsetx", "offsety" }.Any(key => ((decimal?)raw[key] ?? 0) != 0))
                throw new InvalidDataException($"Terrain layer '{name}' must be a tile layer at the map origin.");

            var layer = imported.Layers.Single(layer => layer.Name == name);
            var gids = RequiredArray(raw, "data");
            var values = new int[tileCount];
            for (var i = 0; i < tileCount; i++)
            {
                if (gids[i].Type != JTokenType.Integer || layer.TileSourceIndices[i] != 1 || layer.TileFlags[i] != TileCellFlags.None ||
                    !palette.CustomPropertiesByTileId.TryGetValue(layer.Tiles[i], out var tileProperties) ||
                    !tileProperties.TryGetValue(ValueProperty, out var value) ||
                    !byte.TryParse(value, NumberStyles.None, CultureInfo.InvariantCulture, out var rawValue))
                {
                    throw new InvalidDataException(
                        $"Terrain layer '{name}', cell ({i % imported.Width},{i / imported.Width}): expected an untransformed value tile.");
                }
                values[i] = rawValue;
            }
            cells[field] = new JArray(values);
        }

        ApplyDecor(imported, asset, preparing: false);
        var navigation = Named(RequiredArray(asset, "layers"), NavigationWriter.LayerName);
        var walkability = ReadValues(cells, "walkability", tileCount);
        var surface = ReadValues(cells, "ground_property", tileCount);
        navigation["tiles"] = new JArray(walkability.Zip(surface, NavigationWriter.NavigationTile));
        properties[CellMetadataWriter.CustomPropertyKey] = cells.ToString(Formatting.None);
        ReimportEntities(projectDirectory, map, asset);
        SaveJson(Path.ChangeExtension(tmjPath, ".tileMap"), asset);
    }

    private static string MapPath(string projectDirectory) =>
        Path.GetFullPath(Path.Combine(projectDirectory, Location.TiledMapRelativePath));

    private static (JObject Asset, JObject Properties, JObject Cells) ReadAsset(string tmjPath)
    {
        var asset = ReadJson(Path.ChangeExtension(tmjPath, ".tileMap"));
        var properties = asset["custom_properties"] as JObject
            ?? throw new InvalidDataException("The existing tileMap lacks custom properties to preserve.");
        var cells = ReadCompanion(properties, CellMetadataWriter.CustomPropertyKey);
        var runtime = new TileMapData();
        runtime.Load(asset);
        var tileCount = checked(runtime.MapSize.Width * runtime.MapSize.Height);
        if ((int?)cells["cell_count"] != tileCount || cells["wall_tiles"] is not JObject)
            throw new InvalidDataException("The existing tileMap has incomplete AlundraCells metadata.");
        foreach (var field in new[] { "tile_id", "palette", "tile", "flags", "wall_tiles_offset" })
            VerifyColumn(cells, field, tileCount);

        VerifyPlacements(properties, CellMetadataWriter.WallPlacementsCustomPropertyKey, isWall: true);
        VerifyPlacements(properties, CellMetadataWriter.FloorPlacementsCustomPropertyKey, isWall: false);
        var navigation = Named(RequiredArray(asset, "layers"), NavigationWriter.LayerName);
        if ((string?)navigation["custom_properties"]?[NavigationGrid2D.NavigationRoleProperty] != NavigationGrid2D.NavigationRoleGrid ||
            (string?)navigation["custom_properties"]?[TileMapDepthSettings.RoleKey] != nameof(TileMapDepthRole.CollisionOnly))
            throw new InvalidDataException("The existing tileMap lacks the base collision-only navigation grid.");
        return (asset, properties, cells);
    }

    private static void VerifyPlacements(JObject properties, string key, bool isWall)
    {
        var placements = ReadCompanion(properties, key);
        if ((int?)placements["count"] is not int count || count < 0)
            throw new InvalidDataException($"Invalid '{key}' placement count.");
        foreach (var field in new[] { "cell_x", "cell_y", "plane", "x", "y", "gid", "depth_slot" })
            VerifyColumn(placements, field, count);
        if (isWall)
            VerifyColumn(placements, "stack_index", count);
    }

    private static JObject ReadCompanion(JObject properties, string key)
    {
        if (properties[key]?.Type != JTokenType.String || string.IsNullOrWhiteSpace((string?)properties[key]))
            throw new InvalidDataException($"The existing tileMap lacks '{key}' data to preserve.");
        var companion = JObject.Parse((string)properties[key]!);
        if ((int?)companion["map_index"] != MapIndex)
            throw new InvalidDataException($"'{key}' belongs to a map other than {MapIndex}.");
        return companion;
    }

    private static JArray VerifyColumn(JObject document, string field, int count)
    {
        var column = RequiredArray(document, field);
        if (column.Count != count || column.Any(value => value.Type != JTokenType.Integer))
            throw new InvalidDataException($"'{field}' must contain {count} integer values.");
        return column;
    }

    private static int[] ReadValues(JObject cells, string field, int count)
    {
        var values = VerifyColumn(cells, field, count).Values<int>().ToArray();
        if (values.Any(value => value is < byte.MinValue or > byte.MaxValue))
            throw new InvalidDataException($"Terrain column '{field}' requires raw byte values.");
        return values;
    }

    private static TiledMapImportDocument Import(string tmjPath, JObject map, JObject asset)
    {
        if ((string?)RequiredArray(map, "tilesets")[0]?["source"] != GraphicSource)
            throw new InvalidDataException($"Expected the original graphic tileset '{GraphicSource}'.");

        var width = (int?)asset["map_size"]?["w"];
        var height = (int?)asset["map_size"]?["h"];
        foreach (var raw in RequiredArray(map, "layers").OfType<JObject>().Where(layer =>
                     (string?)layer["type"] == "tilelayer" && !TerrainLayers.Any(field => field.Layer == (string?)layer["name"])))
        {
            var name = (string?)raw["name"];
            if ((int?)raw["width"] != width || (int?)raw["height"] != height ||
                new[] { "x", "y", "offsetx", "offsety" }.Any(key => ((decimal?)raw[key] ?? 0) != 0) ||
                ((bool?)raw["visible"] ?? true) != true || ((decimal?)raw["opacity"] ?? 1) != 1)
                throw new InvalidDataException($"Graphic layer '{name}' must remain visible, full-size and at the map origin.");

            var gids = RequiredArray(raw, "data");
            for (var i = 0; i < gids.Count; i++)
            {
                if (gids[i].Type != JTokenType.Integer || (long)gids[i] is < 0 or > 0x0FFFFFFF)
                    throw new InvalidDataException(
                        $"Graphic layer '{name}', cell {i}: expected an integer GID without flip/rotation flags.");
            }
        }

        var imported = new TiledMapImporter().Import(tmjPath);
        if (imported.Warnings.Count != 0)
            throw new InvalidDataException(string.Join("; ", imported.Warnings));
        if (imported.CustomProperties.GetValueOrDefault("MapIndex") != MapIndex.ToString(CultureInfo.InvariantCulture) ||
            imported.Width != width || imported.Height != height ||
            imported.TileWidth != TileWidth || imported.TileHeight != TileHeight)
            throw new InvalidDataException("The TMJ map index or dimensions do not match the baked map 249.");
        if (imported.Tileset.ImageFilePath != Path.Combine(Path.GetDirectoryName(tmjPath)!, GraphicImage))
            throw new InvalidDataException($"Expected the original graphic image '{GraphicImage}'.");
        foreach (var tileset in imported.Tilesets)
        {
            if (!File.Exists(tileset.ImageFilePath))
                throw new FileNotFoundException($"Missing tileset image '{tileset.ImageFilePath}'.");
        }
        return imported;
    }

    private static void ApplyDecor(TiledMapImportDocument imported, JObject asset, bool preparing)
    {
        var layers = imported.Layers.Where(layer => !TerrainLayers.Any(field => field.Layer == layer.Name)).ToArray();
        var baked = RequiredArray(asset, "layers").OfType<JObject>()
            .Where(layer => (string?)layer["name"] != NavigationWriter.LayerName).ToArray();
        if (!layers.Select(layer => layer.Name).SequenceEqual(baked.Select(layer => (string?)layer["name"])))
            throw new InvalidDataException("Graphic layers must match the baked layer names and order.");

        for (var i = 0; i < layers.Length; i++)
        {
            var layer = layers[i];
            var original = VerifyColumn(baked[i], "tiles", layer.Tiles.Count);
            if (layer.TileSourceIndices.Any(source => source != 0) || layer.TileFlags.Any(flag => flag != TileCellFlags.None) ||
                new[] { "tile_sources", "tile_flags" }.Any(key => baked[i][key] != null &&
                    VerifyColumn(baked[i], key, layer.Tiles.Count).Values<int>().Any(value => value != 0)))
                throw new InvalidDataException($"Graphic layer '{layer.Name}' requires untransformed tiles from the original graphic tileset.");

            if (layer.Tiles.SequenceEqual(original.Values<int>()))
                continue;
            if (preparing)
                throw new InvalidDataException($"Graphic layer '{layer.Name}' differs from the baked map; prepare the original TMJ.");
            baked[i]["tiles"] = new JArray(layer.Tiles);
        }
    }

    private static void WritePalette(string directory)
    {
        var tileset = new TiledTilesetJson
        {
            Name = "Alundra raw terrain values (decimal)",
            TileWidth = TileWidth,
            TileHeight = TileHeight,
            Columns = PaletteColumns,
            TileCount = PaletteSize,
            Image = PaletteImage,
            ImageWidth = PaletteColumns * TileWidth,
            ImageHeight = PaletteSize / PaletteColumns * TileHeight,
            Tiles = Enumerable.Range(0, PaletteSize).Select(i => new TiledTileJson
            {
                Id = i,
                Properties = [TiledProperty.Int(ValueProperty, i)],
            }).ToList(),
        };

        using var bitmap = new Bitmap(tileset.ImageWidth, tileset.ImageHeight);
        using (var graphics = Graphics.FromImage(bitmap))
        using (var font = new Font(FontFamily.GenericMonospace, 9, GraphicsUnit.Pixel))
        {
            graphics.Clear(Color.MidnightBlue);
            for (var i = 0; i < PaletteSize; i++)
            {
                var x = i % PaletteColumns * TileWidth;
                var y = i / PaletteColumns * TileHeight;
                graphics.DrawRectangle(Pens.SlateBlue, x, y, TileWidth - 1, TileHeight - 1);
                graphics.DrawString(i.ToString(CultureInfo.InvariantCulture), font, Brushes.White, x + 2, y + 2);
            }
        }
        File.WriteAllBytes(Path.Combine(directory, PaletteImage), ExtractionImages.EncodePng(bitmap));
        File.WriteAllBytes(Path.Combine(directory, PaletteSource), TiledMapExporter.Serialize(tileset));
    }

    private static JArray RequiredArray(JObject document, string key) =>
        document[key] as JArray ?? throw new InvalidDataException($"Missing '{key}' array.");

    private static JObject Named(JArray elements, string name)
    {
        var matches = elements.OfType<JObject>().Where(layer => (string?)layer["name"] == name).ToArray();
        return matches.Length == 1 ? matches[0] : throw new InvalidDataException($"Expected exactly one '{name}' layer.");
    }

    private static JObject ReadJson(string path)
    {
        using var file = File.OpenText(path);
        using var reader = new JsonTextReader(file) { FloatParseHandling = FloatParseHandling.Decimal, DateParseHandling = DateParseHandling.None };
        return JObject.Load(reader);
    }

    private static void SaveJson(string path, JObject document)
    {
        var temporary = $"{path}.{Guid.NewGuid():N}.tmp";
        try
        {
            File.WriteAllText(temporary, document.ToString(Formatting.Indented));
            File.Move(temporary, path, overwrite: true);
        }
        finally
        {
            File.Delete(temporary);
        }
    }
}
