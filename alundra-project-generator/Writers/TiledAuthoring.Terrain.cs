using System.Drawing;
using System.Globalization;
using AlundraCasaEngineProjectConverter.Readers;
using AlundraDataExtractor;
using AlundraExtraction;
using CasaEngine.EditorServices.Tiled;
using CasaEngine.Framework.Assets.TileMap;
using Newtonsoft.Json.Linq;

namespace AlundraCasaEngineProjectConverter.Writers;

public static partial class TiledAuthoring
{
    private const string OpaqueTerrainProperty = "alundra.terrainOpaque";
    private const string PaletteLabelProperty = "label";

    private sealed record TerrainTile(int Value, string Label, string Icon);

    private sealed record TerrainPalette(string Layer, string Field, string Name, Color Color, int Columns,
        TerrainTile[] Tiles, Func<SurfaceCell, int> Read, Func<SurfaceCell, int, SurfaceCell> Apply)
    {
        public string FileStem(int mapIndex) => $"{PaletteName(mapIndex)}_{Field}";
        public int ImageWidth => Columns * TileWidth;
        public int ImageHeight => Tiles.Length / Columns * TileHeight;
    }

    private static readonly TerrainPalette[] TerrainLayers =
    [
        new("Terrain Height", "height", "Height (16 px units)", Color.MidnightBlue, 16,
            Enumerable.Range(0, 256).Select(i => new TerrainTile(i, $"Height {i} ({i * 16} px)",
                i.ToString(CultureInfo.InvariantCulture))).ToArray(),
            cell => cell.Height, (cell, value) => cell.WithHeight(value)),
        new("Terrain Slope", "profile", "Slope profiles", Color.DarkGreen, 4,
            [new(0, "Flat", "FLAT"), new(1, "Along Y", "Y"), new(2, "Along X (reversed)", "X-"), new(3, "Along X", "X+")],
            cell => (int)cell.Profile, (cell, value) => cell.WithProfile((SlopeProfile)value)),
        new("Terrain Surface", "surfaceType", "Surface types", Color.DarkMagenta, 8,
            Enumerable.Range(0, 8).Select(i => new TerrainTile(i, $"Surface type {i}", $"S{i}")).ToArray(),
            cell => cell.SurfaceType, (cell, value) => cell.WithSurfaceType(value)),
        new("Terrain Walkability", "restrictions", "Passage restrictions", Color.Maroon, 8,
            [new(0, "None", "--"), new(0x0001, "ClassB", "B"), new(0x0040, "Base", "40"),
                new(0x0041, "Base + ClassB", "40+B"), new(0x1000, "ClassA", "A"), new(0x1001, "ClassA + ClassB", "A+B"),
                new(0x1040, "Base + ClassA", "40+A"), new(0x1041, "Base + ClassA + ClassB", "ALL")],
            cell => (int)cell.Restrictions, (cell, value) => cell.WithRestrictions((PassageRestrictions)value)),
    ];

    private static string PaletteName(int mapIndex) => $"map_{mapIndex.ToString(CultureInfo.InvariantCulture)}_terrain";

    private static void PrepareTerrain(JObject map, TiledMapImportDocument imported, JObject cells, int mapIndex)
    {
        var layers = RequiredArray(map, "layers");
        var tilesets = RequiredArray(map, "tilesets");
        var properties = RequiredArray(map, "properties");
        if (properties.Any(property => (string?)property["name"] == OpaqueTerrainProperty))
            throw new InvalidDataException($"The original TMJ must not already have '{OpaqueTerrainProperty}'.");
        var terrain = ReadSurfaceCells(cells, checked(imported.Width * imported.Height));
        properties.Add(Property(OpaqueTerrainProperty, "string", EncodeOpaqueTerrain(terrain)));
        var firstGid = checked(imported.Tileset.FirstGid + imported.Tileset.TileCount);
        var nextLayerId = Math.Max((int?)map["nextlayerid"] ?? 1, layers.Max(layer => (int)layer["id"]!) + 1);
        foreach (var palette in TerrainLayers)
        {
            tilesets.Add(new JObject { ["firstgid"] = firstGid, ["source"] = palette.FileStem(mapIndex) + ".tsj" });
            layers.Add(new JObject
            {
                ["id"] = nextLayerId++,
                ["name"] = palette.Layer,
                ["type"] = "tilelayer",
                ["x"] = 0,
                ["y"] = 0,
                ["width"] = imported.Width,
                ["height"] = imported.Height,
                ["visible"] = false,
                ["opacity"] = 0.75,
                ["data"] = new JArray(terrain.Select(cell =>
                {
                    var value = palette.Read(cell);
                    var id = Array.FindIndex(palette.Tiles, tile => tile.Value == value);
                    return id >= 0 ? firstGid + id
                        : throw new InvalidDataException($"No brush for '{palette.Field}' value {value}.");
                })),
            });
            firstGid = checked(firstGid + palette.Tiles.Length);
        }
        map["nextlayerid"] = nextLayerId;
    }

    private static SurfaceCell[] ReadSurfaceCells(JObject cells, int count)
    {
        var heights = ReadValues(cells, "height", count);
        var slopes = ReadValues(cells, "slope", count);
        var surfaces = ReadValues(cells, "ground_property", count);
        var restrictions = ReadValues(cells, "walkability", count);
        return Enumerable.Range(0, count)
            .Select(i => new SurfaceCell(heights[i], slopes[i], surfaces[i], restrictions[i])).ToArray();
    }

    private static string EncodeOpaqueTerrain(SurfaceCell[] terrain)
    {
        var bytes = new byte[checked(terrain.Length * 3)];
        for (var i = 0; i < terrain.Length; i++)
        {
            // Store only the bits that do not have a brush; never a second copy of the editable fields.
            var opaque = terrain[i].WithProfile(SlopeProfile.Flat).WithSurfaceType(0).WithRestrictions(PassageRestrictions.None);
            bytes[i * 3] = opaque.RawSlope;
            bytes[i * 3 + 1] = opaque.RawSurface;
            bytes[i * 3 + 2] = opaque.RawWalkability;
        }
        return Convert.ToHexString(bytes);
    }

    private static void RequireTerrainSources(JObject map, int mapIndex)
    {
        var tilesets = RequiredArray(map, "tilesets");
        if (!tilesets.Skip(1).Select(reference => (string?)reference["source"])
                .SequenceEqual(TerrainLayers.Select(palette => palette.FileStem(mapIndex) + ".tsj")))
            throw new InvalidDataException("Expected the original graphic tileset followed by the four typed terrain palettes from prepare.");
    }

    private static SurfaceCell[] ReadAuthoredTerrain(string tmjPath, JObject map, TiledMapImportDocument imported,
        JObject cells, int mapIndex)
    {
        var directory = Path.GetDirectoryName(tmjPath)!;
        var count = checked(imported.Width * imported.Height);
        var opaque = MarkerProperty(RequiredArray(map, "properties"), OpaqueTerrainProperty, "string", "TMJ terrain");
        if (opaque.Type != JTokenType.String || opaque.Value<string>() is not { } hex ||
            hex != EncodeOpaqueTerrain(ReadSurfaceCells(cells, count)))
            throw new InvalidDataException($"'{OpaqueTerrainProperty}' does not match the preserved PSX terrain bits; reimport would lose provenance.");
        var bytes = Convert.FromHexString(hex);
        var terrain = Enumerable.Range(0, count)
            .Select(i => new SurfaceCell(0, bytes[i * 3], bytes[i * 3 + 1], bytes[i * 3 + 2])).ToArray();

        var layers = RequiredArray(map, "layers");
        var firstGid = checked(imported.Tileset.FirstGid + imported.Tileset.TileCount);
        for (var index = 0; index < TerrainLayers.Length; index++)
        {
            var palette = TerrainLayers[index];
            var tileset = imported.Tilesets[index + 1];
            ValidatePalette(directory, mapIndex, palette, tileset, firstGid);
            firstGid = checked(firstGid + palette.Tiles.Length);
            var raw = Named(layers, palette.Layer);
            if ((string?)raw["type"] != "tilelayer" ||
                (int?)raw["width"] != imported.Width || (int?)raw["height"] != imported.Height ||
                new[] { "x", "y", "offsetx", "offsety" }.Any(key => ((decimal?)raw[key] ?? 0) != 0))
                throw new InvalidDataException($"Terrain layer '{palette.Layer}' must be a full-size tile layer at the map origin.");
            var gids = RequiredArray(raw, "data");
            if (gids.Count != count)
                throw new InvalidDataException($"Terrain layer '{palette.Layer}' must contain {count} cells.");
            var layer = imported.Layers.Single(layer => layer.Name == palette.Layer);
            for (var i = 0; i < count; i++)
            {
                var tile = layer.Tiles[i];
                if (gids[i].Type != JTokenType.Integer || layer.TileSourceIndices[i] != index + 1 ||
                    layer.TileFlags[i] != TileCellFlags.None || (long)gids[i] != tileset.FirstGid + tile ||
                    (uint)tile >= palette.Tiles.Length)
                    throw new InvalidDataException($"Terrain layer '{palette.Layer}', cell ({i % imported.Width},{i / imported.Width}): " +
                        $"expected an untransformed tile from the {palette.Name} palette.");
                terrain[i] = palette.Apply(terrain[i], palette.Tiles[tile].Value);
            }
        }
        return terrain;
    }

    private static void ValidatePalette(string directory, int mapIndex, TerrainPalette palette, TiledTilesetReference tileset, int firstGid)
    {
        var stem = palette.FileStem(mapIndex);
        if (tileset.FirstGid != firstGid || tileset.TileWidth != TileWidth || tileset.TileHeight != TileHeight ||
            tileset.TileCount != palette.Tiles.Length || tileset.Columns != palette.Columns ||
            tileset.ImageWidth != palette.ImageWidth || tileset.ImageHeight != palette.ImageHeight ||
            tileset.ImageFilePath != Path.Combine(directory, stem + ".png") ||
            tileset.AnimationsByTileId.Count != 0 || tileset.CollisionByTileId.Count != 0)
            throw new InvalidDataException($"Terrain palette '{stem}' must keep its generated image, layout and tile IDs.");

        var tiles = RequiredArray(ReadJson(Path.Combine(directory, stem + ".tsj")), "tiles");
        var ids = new HashSet<int>();
        foreach (var tile in tiles)
        {
            if (tile is not JObject definition || definition["id"]?.Type != JTokenType.Integer ||
                (long)definition["id"]! < 0 || (long)definition["id"]! >= palette.Tiles.Length ||
                !ids.Add((int)definition["id"]!))
                throw new InvalidDataException($"Terrain palette '{stem}' must have one definition for each generated tile ID.");
            var id = (int)definition["id"]!;
            var expected = palette.Tiles[id];
            var label = $"Terrain palette '{stem}', tile {id}";
            var properties = RequiredArray(definition, "properties");
            var value = MarkerProperty(properties, palette.Field, "int", label);
            if (value.Type != JTokenType.Integer || (long)value != expected.Value)
                throw new InvalidDataException($"{label}: invalid '{palette.Field}'; expected the generated value {expected.Value}.");
            var name = MarkerProperty(properties, PaletteLabelProperty, "string", label);
            if (name.Type != JTokenType.String || (string?)name != expected.Label)
                throw new InvalidDataException($"{label}: expected the generated label '{expected.Label}'.");
        }
        if (ids.Count != palette.Tiles.Length)
            throw new InvalidDataException($"Terrain palette '{stem}' is missing generated tile definitions.");
    }

    private static void WritePalette(string directory, int mapIndex, TerrainPalette palette)
    {
        var stem = palette.FileStem(mapIndex);
        var tileset = new TiledTilesetJson
        {
            Name = $"Alundra - {palette.Name}",
            TileWidth = TileWidth,
            TileHeight = TileHeight,
            Columns = palette.Columns,
            TileCount = palette.Tiles.Length,
            Image = stem + ".png",
            ImageWidth = palette.ImageWidth,
            ImageHeight = palette.ImageHeight,
            Tiles = palette.Tiles.Select((tile, id) => new TiledTileJson
            {
                Id = id,
                Properties = [TiledProperty.Int(palette.Field, tile.Value), TiledProperty.String(PaletteLabelProperty, tile.Label)],
            }).ToList(),
        };

        using var bitmap = new Bitmap(tileset.ImageWidth, tileset.ImageHeight);
        using (var graphics = Graphics.FromImage(bitmap))
        using (var font = new Font(FontFamily.GenericMonospace, 8, GraphicsUnit.Pixel))
        using (var format = new StringFormat { Alignment = StringAlignment.Center, LineAlignment = StringAlignment.Center })
        {
            graphics.Clear(palette.Color);
            for (var i = 0; i < palette.Tiles.Length; i++)
            {
                var x = i % palette.Columns * TileWidth;
                var y = i / palette.Columns * TileHeight;
                graphics.DrawRectangle(Pens.Gray, x, y, TileWidth - 1, TileHeight - 1);
                graphics.DrawString(palette.Tiles[i].Icon, font, Brushes.White, new RectangleF(x, y, TileWidth, TileHeight), format);
            }
        }
        File.WriteAllBytes(Path.Combine(directory, tileset.Image), ExtractionImages.EncodePng(bitmap));
        File.WriteAllBytes(Path.Combine(directory, stem + ".tsj"), TiledMapExporter.Serialize(tileset));
    }
}
