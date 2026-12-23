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

public static partial class TiledAuthoring
{
    private static readonly int[] QualifiedMaps =
    [
        0, 1, 2, 3, 4, 5, 6, 7, 8, 10, 11, 13, 17, 18, 19, 20,
        21, 22, 23, 24, 25, 26, 27, 28, 29, 30, 31, 32, 33, 34, 35, 36,
        37, 38, 39, 40, 41, 42, 44, 45, 46, 47, 48, 49, 50, 51, 52, 53,
        54, 55, 57, 58, 59, 60, 61, 62, 63, 64, 65, 66, 67, 68, 69, 70,
        71, 72, 73, 74, 75, 76, 77, 78, 79, 80, 81, 82, 83, 84, 85, 86,
        87, 88, 89, 90, 91, 92, 93, 94, 95, 96, 97, 98, 99, 100, 101, 102,
        103, 104, 105, 106, 107, 108, 109, 110, 111, 112, 113, 114, 115, 116, 117, 118,
        119, 120, 121, 122, 123, 124, 125, 126, 127, 128, 129, 130, 131, 132, 133, 134,
        135, 136, 137, 138, 139, 140, 141, 142, 143, 144, 145, 146, 147, 148, 149, 150,
        151, 152, 153, 154, 155, 156, 157, 158, 159, 160, 163, 164, 165, 166, 167, 168,
        169, 170, 171, 172, 173, 174, 175, 176, 177, 178, 179, 180, 181, 182, 183, 184,
        185, 186, 187, 188, 189, 190, 191, 192, 193, 194, 195, 196, 197, 198, 199, 200,
        201, 202, 203, 204, 206, 207, 208, 209, 210, 211, 212, 213, 214, 215, 216, 217,
        218, 219, 220, 221, 222, 223, 224, 225, 226, 227, 228, 229, 230, 231, 232, 233,
        234, 235, 236, 238, 239, 240, 242, 243, 244, 245, 246, 247, 248, 249, 250, 251,
        252, 253, 254, 255, 256, 257, 258, 259, 260, 261, 262, 263, 264, 265, 267, 268,
        269, 270, 271, 272, 273, 274, 275, 276, 277, 278, 279, 280, 281, 282, 283, 284,
        285, 286, 287, 288, 289, 291, 292, 293, 294, 295, 296, 297, 298, 299, 300, 301,
        302, 303, 304, 305, 306, 307, 308, 309, 310, 311, 312, 313, 314, 315, 316, 317,
        318, 319, 320, 321, 322, 323, 324, 325, 326, 327, 328, 329, 330, 331, 332, 333,
        334, 335, 336, 337, 338, 339, 340, 341, 342, 343, 344, 345, 346, 347, 348, 349,
        350, 351, 352, 353, 354, 355, 356, 357, 358, 359, 360, 361, 362, 363, 364, 365,
        366, 367, 368, 369, 370, 371, 372, 373, 374, 375, 376, 377, 378, 379, 380, 381,
        382, 383, 384, 385, 386, 387, 388, 389, 390, 391, 392, 393, 394, 395, 396, 397,
        398, 399, 400, 401, 402, 403, 404, 405, 406, 407, 408, 409, 410, 411, 412, 413,
        414, 415, 417, 418, 419, 420, 421, 422, 423, 424, 425, 426, 427, 428, 429, 430,
        431, 432, 433, 434, 435, 436, 437, 438, 439, 440, 441, 442, 443, 444, 445, 446,
        447, 448, 449, 450, 451, 452, 453, 454, 455, 456, 457, 458, 459, 460, 461, 462,
        463, 464, 465, 466, 467, 468, 469, 470, 472, 473, 474, 475, 477, 478, 479, 482,
    ];
    private const int TileWidth = 24;
    private const int TileHeight = 16;
    private const int PaletteColumns = 16;
    private const int PaletteSize = 256;
    private const string ValueProperty = "alundra.rawValue";

    private static readonly (string Layer, string Field)[] TerrainLayers =
    [
        ("Terrain Height", "height"),
        ("Terrain Slope", "slope"),
        ("Terrain Surface", "ground_property"),
        ("Terrain Walkability", "walkability"),
    ];

    internal static int Run(string[] args)
    {
        var legacy = args[0] is "--prepare-tiled-249" or "--reimport-tiled-249";
        var mapIndex = 249;
        if (args.Length != (legacy ? 2 : 3) ||
            (!legacy && !int.TryParse(args[1], NumberStyles.None, CultureInfo.InvariantCulture, out mapIndex)))
        {
            Console.Error.WriteLine("Usage: alundra-project-generator --prepare-tiled|--reimport-tiled <mapId> <copiedProjectDir>");
            Console.Error.WriteLine("Aliases: --prepare-tiled-249|--reimport-tiled-249 <copiedProjectDir>");
            return 1;
        }

        try
        {
            RequireQualifiedMap(mapIndex);
            var locations = MapCatalogReader.Read(Path.Combine(AppContext.BaseDirectory, "maps.json")).Locations;
            if (!locations.TryGetValue(mapIndex, out var location))
                throw new InvalidDataException("Missing location in the generator's maps.json.");
            if (args[0] is "--prepare-tiled" or "--prepare-tiled-249")
                Prepare(args[^1], mapIndex, location);
            else
                Reimport(args[^1], mapIndex, location);
            return 0;
        }
        catch (Exception exception) when (IsAuthoringError(exception))
        {
            Console.Error.WriteLine($"Map {mapIndex}: {exception.Message}");
            return 1;
        }
    }

    internal static bool IsAuthoringError(Exception exception) =>
        exception is IOException or InvalidDataException or JsonException or System.Text.Json.JsonException
            or UnauthorizedAccessException or NotSupportedException or OverflowException;

    internal static bool IsQualifiedMap(int mapIndex) => QualifiedMaps.Contains(mapIndex);

    internal static string QualifiedMapList => string.Join(", ", QualifiedMaps);

    private static void RequireQualifiedMap(int mapIndex)
    {
        if (!IsQualifiedMap(mapIndex))
            throw new InvalidDataException($"Tiled authoring is only qualified for maps {QualifiedMapList}.");
    }

    public static void Prepare(string projectDirectory, int mapIndex, MapLocation location)
    {
        RequireQualifiedMap(mapIndex);
        PrepareCore(projectDirectory, mapIndex, location);
    }

    private static void PrepareCore(string projectDirectory, int mapIndex, MapLocation location)
    {
        var tmjPath = MapPath(projectDirectory, location);
        var (asset, properties, cells) = ReadAsset(tmjPath, mapIndex);
        var map = ReadJson(tmjPath);
        var layers = RequiredArray(map, "layers");
        var tilesets = RequiredArray(map, "tilesets");
        if (tilesets.Count != 1 || TerrainLayers.Any(field => layers.Any(layer => (string?)layer["name"] == field.Layer)))
            throw new InvalidDataException("Preparation requires the original TMJ, with one graphic tileset and no terrain layers.");

        var imported = Import(tmjPath, map, asset, mapIndex);
        ApplyDecor(imported, asset, properties, mapIndex, preparing: true);
        var firstGid = checked(imported.Tileset.FirstGid + imported.Tileset.TileCount);
        tilesets.Add(new JObject { ["firstgid"] = firstGid, ["source"] = PaletteSource(mapIndex) });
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

        WritePalette(Path.GetDirectoryName(tmjPath)!, mapIndex);
        SaveJson(tmjPath, map);
    }

    public static void Reimport(string projectDirectory, int mapIndex, MapLocation location)
    {
        RequireQualifiedMap(mapIndex);
        ReimportCore(projectDirectory, mapIndex, location);
    }

    private static void ReimportCore(string projectDirectory, int mapIndex, MapLocation location)
    {
        var tmjPath = MapPath(projectDirectory, location);
        var (asset, properties, cells) = ReadAsset(tmjPath, mapIndex);
        var original = asset.DeepClone();
        var map = ReadJson(tmjPath);
        var tilesets = RequiredArray(map, "tilesets");
        var paletteSource = PaletteSource(mapIndex);
        if (tilesets.Count != 2 || (string?)tilesets[1]!["source"] != paletteSource)
            throw new InvalidDataException($"Expected the original graphic tileset and the '{paletteSource}' terrain palette.");

        var imported = Import(tmjPath, map, asset, mapIndex);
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

        ApplyDecor(imported, asset, properties, mapIndex, preparing: false);
        var navigation = Named(RequiredArray(asset, "layers"), NavigationWriter.LayerName);
        var walkability = ReadValues(cells, "walkability", tileCount);
        var surface = ReadValues(cells, "ground_property", tileCount);
        navigation["tiles"] = new JArray(walkability.Zip(surface, NavigationWriter.NavigationTile));
        properties[CellMetadataWriter.CustomPropertyKey] = cells.ToString(Formatting.None);
        ReimportEntities(projectDirectory, map, asset);
        if (!JToken.DeepEquals(original, asset))
            SaveJson(Path.ChangeExtension(tmjPath, ".tileMap"), asset);
    }

    private static string MapPath(string projectDirectory, MapLocation location) =>
        Path.GetFullPath(Path.Combine(projectDirectory, location.TiledMapRelativePath));

    private static (JObject Asset, JObject Properties, JObject Cells) ReadAsset(string tmjPath, int mapIndex)
    {
        var asset = ReadJson(Path.ChangeExtension(tmjPath, ".tileMap"));
        var properties = asset["custom_properties"] as JObject
            ?? throw new InvalidDataException("The existing tileMap lacks custom properties to preserve.");
        var cells = ReadCompanion(properties, CellMetadataWriter.CustomPropertyKey, mapIndex);
        var runtime = new TileMapData();
        runtime.Load(asset);
        var tileCount = checked(runtime.MapSize.Width * runtime.MapSize.Height);
        if ((int?)cells["cell_count"] != tileCount || cells["wall_tiles"] is not JObject)
            throw new InvalidDataException("The existing tileMap has incomplete AlundraCells metadata.");
        foreach (var field in new[] { "tile_id", "palette", "tile", "flags", "wall_tiles_offset" })
            VerifyColumn(cells, field, tileCount);

        var navigation = Named(RequiredArray(asset, "layers"), NavigationWriter.LayerName);
        if ((string?)navigation["custom_properties"]?[NavigationGrid2D.NavigationRoleProperty] != NavigationGrid2D.NavigationRoleGrid ||
            (string?)navigation["custom_properties"]?[TileMapDepthSettings.RoleKey] != nameof(TileMapDepthRole.CollisionOnly))
            throw new InvalidDataException("The existing tileMap lacks the base collision-only navigation grid.");
        return (asset, properties, cells);
    }

    private static IEnumerable<(int Plane, int X, int Y)> ReadPlacementCells(JObject properties, string key, int mapIndex, bool isWall)
    {
        var placements = ReadCompanion(properties, key, mapIndex);
        if ((int?)placements["count"] is not int count || count < 0)
            throw new InvalidDataException($"Invalid '{key}' placement count.");
        foreach (var field in new[] { "cell_x", "cell_y", "plane", "x", "y", "gid", "depth_slot" })
            VerifyColumn(placements, field, count);
        if (isWall)
            VerifyColumn(placements, "stack_index", count);

        var planes = RequiredArray(placements, "plane");
        var xs = RequiredArray(placements, "x");
        var ys = RequiredArray(placements, "y");
        for (var i = 0; i < count; i++)
            yield return ((int)planes[i], (int)xs[i], (int)ys[i]);
    }

    private static JObject ReadCompanion(JObject properties, string key, int mapIndex)
    {
        if (properties[key]?.Type != JTokenType.String || string.IsNullOrWhiteSpace((string?)properties[key]))
            throw new InvalidDataException($"The existing tileMap lacks '{key}' data to preserve.");
        var companion = JObject.Parse((string)properties[key]!);
        if ((int?)companion["map_index"] != mapIndex)
            throw new InvalidDataException($"'{key}' belongs to a map other than {mapIndex}.");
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

    private static TiledMapImportDocument Import(string tmjPath, JObject map, JObject asset, int mapIndex)
    {
        var graphicName = $"map_{mapIndex.ToString(CultureInfo.InvariantCulture)}_tileset";
        var graphicSource = graphicName + ".tsj";
        if ((string?)RequiredArray(map, "tilesets")[0]?["source"] != graphicSource)
            throw new InvalidDataException($"Expected the original graphic tileset '{graphicSource}'.");

        var width = (int?)asset["map_size"]?["w"];
        var height = (int?)asset["map_size"]?["h"];
        var layers = RequiredArray(map, "layers");
        if (layers.Any(layer => layer is not JObject || (string?)layer["type"] is not ("tilelayer" or "objectgroup")))
            throw new InvalidDataException("Only the original tile and object layers are supported; groups and image layers are not editable.");

        foreach (var raw in layers.OfType<JObject>().Where(layer =>
                     (string?)layer["type"] == "tilelayer" && !TerrainLayers.Any(field => field.Layer == (string?)layer["name"])))
        {
            var name = (string?)raw["name"];
            if ((int?)raw["width"] != width || (int?)raw["height"] != height ||
                new[] { "x", "y", "offsetx", "offsety" }.Any(key => ((decimal?)raw[key] ?? 0) != 0) ||
                new[] { "opacity", "parallaxx", "parallaxy" }.Any(key => ((decimal?)raw[key] ?? 1) != 1) ||
                ((bool?)raw["visible"] ?? true) != true || raw["tintcolor"] != null)
                throw new InvalidDataException($"Graphic layer '{name}' must remain visible and full-size at the map origin, without tint or parallax.");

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
        if (imported.CustomProperties.GetValueOrDefault("MapIndex") != mapIndex.ToString(CultureInfo.InvariantCulture) ||
            imported.Width != width || imported.Height != height ||
            imported.TileWidth != TileWidth || imported.TileHeight != TileHeight)
            throw new InvalidDataException($"The TMJ map index or dimensions do not match the baked map {mapIndex}.");
        var graphicImage = graphicName + ".png";
        if (imported.Tileset.ImageFilePath != Path.Combine(Path.GetDirectoryName(tmjPath)!, graphicImage))
            throw new InvalidDataException($"Expected the original graphic image '{graphicImage}'.");
        foreach (var tileset in imported.Tilesets)
        {
            if (!File.Exists(tileset.ImageFilePath))
                throw new FileNotFoundException($"Missing tileset image '{tileset.ImageFilePath}'.");
        }
        return imported;
    }

    private static void ApplyDecor(TiledMapImportDocument imported, JObject asset, JObject properties, int mapIndex, bool preparing)
    {
        var layers = imported.Layers.Where(layer => !TerrainLayers.Any(field => field.Layer == layer.Name)).ToArray();
        var runtimeLayers = RequiredArray(asset, "layers");
        var baked = runtimeLayers.OfType<JObject>()
            .Where(layer => (string?)layer["name"] != NavigationWriter.LayerName).ToArray();
        if (!layers.Select(layer => layer.Name).SequenceEqual(baked.Select(layer => (string?)layer["name"])))
            throw new InvalidDataException("Graphic layers must match the baked layer names and order.");

        var placementCells = ReadPlacementCells(properties, CellMetadataWriter.WallPlacementsCustomPropertyKey, mapIndex, isWall: true)
            .Concat(ReadPlacementCells(properties, CellMetadataWriter.FloorPlacementsCustomPropertyKey, mapIndex, isWall: false))
            .ToHashSet();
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
            // The runtime only depth-sorts a baked placement if its original tile still matches.
            var plane = runtimeLayers.IndexOf(baked[i]);
            for (var cell = 0; cell < layer.Tiles.Count; cell++)
            {
                var x = cell % imported.Width;
                var y = cell / imported.Width;
                if (layer.Tiles[cell] != (int)original[cell] && placementCells.Contains((plane, x, y)))
                    throw new InvalidDataException($"Graphic layer '{layer.Name}', cell ({x},{y}): baked wall/floor placement cells cannot be edited.");
            }
            baked[i]["tiles"] = new JArray(layer.Tiles);
        }
    }

    private static string PaletteName(int mapIndex) => $"map_{mapIndex.ToString(CultureInfo.InvariantCulture)}_terrain";

    private static string PaletteSource(int mapIndex) => PaletteName(mapIndex) + ".tsj";

    private static void WritePalette(string directory, int mapIndex)
    {
        var tileset = new TiledTilesetJson
        {
            Name = "Alundra raw terrain values (decimal)",
            TileWidth = TileWidth,
            TileHeight = TileHeight,
            Columns = PaletteColumns,
            TileCount = PaletteSize,
            Image = PaletteName(mapIndex) + ".png",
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
        File.WriteAllBytes(Path.Combine(directory, tileset.Image), ExtractionImages.EncodePng(bitmap));
        File.WriteAllBytes(Path.Combine(directory, PaletteSource(mapIndex)), TiledMapExporter.Serialize(tileset));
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
