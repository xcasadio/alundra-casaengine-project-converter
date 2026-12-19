using System.Drawing;
using System.Drawing.Imaging;
using System.Globalization;
using AlundraCasaEngineProjectConverter.Readers;
using CasaEngine.Framework.Assets.TileMap;
using Newtonsoft.Json.Linq;

namespace AlundraCasaEngineProjectConverter.Writers;

public static partial class TiledAuthoring
{
    internal static bool IsReferencedTerrainPalette(string imagePath)
    {
        var mapIndex = Array.FindIndex(QualifiedMaps, index =>
            Path.GetFileName(imagePath).Equals(PaletteName(index) + ".png", StringComparison.Ordinal));
        if (mapIndex < 0)
            return false;
        mapIndex = QualifiedMaps[mapIndex];
        var directory = Path.GetDirectoryName(imagePath)!;
        var suffix = "-" + mapIndex.ToString(CultureInfo.InvariantCulture);
        var tmjPaths = Directory.GetFiles(directory, $"*{suffix}.tmj");
        if (tmjPaths.Length != 1)
            return false;

        try
        {
            var tmjPath = tmjPaths[0];
            var map = ReadJson(tmjPath);
            var references = RequiredArray(map, "tilesets");
            var graphicName = $"map_{mapIndex.ToString(CultureInfo.InvariantCulture)}_tileset";
            if (references.Count != 2 ||
                (string?)references[0]?["source"] != graphicName + ".tsj" ||
                (string?)references[1]?["source"] != PaletteSource(mapIndex) ||
                (string?)ReadJson(Path.Combine(directory, graphicName + ".tsj"))["image"] != graphicName + ".png" ||
                (string?)ReadJson(Path.Combine(directory, PaletteSource(mapIndex)))["image"] != Path.GetFileName(imagePath))
                return false;

            var (asset, _, _) = ReadAsset(tmjPath, mapIndex);
            var imported = Import(tmjPath, map, asset, mapIndex);
            var palette = imported.Tilesets[1];
            if (palette.FirstGid != imported.Tileset.FirstGid + imported.Tileset.TileCount ||
                palette.TileWidth != TileWidth || palette.TileHeight != TileHeight ||
                palette.TileCount != PaletteSize || palette.Columns != PaletteColumns ||
                palette.ImageWidth != PaletteColumns * TileWidth ||
                palette.ImageHeight != PaletteSize / PaletteColumns * TileHeight ||
                palette.AnimationsByTileId.Count != 0 || palette.CollisionByTileId.Count != 0 ||
                !Enumerable.Range(0, PaletteSize).All(id =>
                    palette.CustomPropertiesByTileId.TryGetValue(id, out var properties) &&
                    properties.GetValueOrDefault(ValueProperty) == id.ToString(CultureInfo.InvariantCulture)))
                return false;

            var layers = RequiredArray(map, "layers");
            foreach (var (name, _) in TerrainLayers)
            {
                var raw = Named(layers, name);
                if ((string?)raw["type"] != "tilelayer" ||
                    (int?)raw["width"] != imported.Width || (int?)raw["height"] != imported.Height)
                    return false;
                var layer = imported.Layers.Single(layer => layer.Name == name);
                if (layer.Tiles.Count != imported.Width * imported.Height ||
                    layer.TileSourceIndices.Any(index => index != 1) ||
                    layer.TileFlags.Any(flags => flags != TileCellFlags.None))
                    return false;
            }
            if (imported.Layers.Any(layer => !TerrainLayers.Any(field => field.Layer == layer.Name) &&
                layer.TileSourceIndices.Contains(1)))
                return false;

            using var bitmap = new Bitmap(imagePath);
            return bitmap.RawFormat.Guid == ImageFormat.Png.Guid &&
                bitmap.Width == palette.ImageWidth && bitmap.Height == palette.ImageHeight;
        }
        catch (Exception exception) when (IsAuthoringError(exception) ||
            exception is ArgumentException or FormatException or InvalidOperationException)
        {
            // Unverifiable candidates still receive the standard missing-wrapper diagnostic.
            return false;
        }
    }

    internal static void EnsureGenerationTargetIsSafe(string outputDirectory)
    {
        var mapsDirectory = Path.Combine(outputDirectory, MapLocation.MapsRootFolder);
        if (!Directory.Exists(mapsDirectory))
            return;

        var fileNames = QualifiedMaps.SelectMany(mapIndex => new[] { PaletteSource(mapIndex), PaletteName(mapIndex) + ".png" })
            .ToHashSet(StringComparer.OrdinalIgnoreCase);
        var existingPalette = Directory.EnumerateFiles(mapsDirectory, "map_*_terrain.*", SearchOption.AllDirectories)
            .FirstOrDefault(path => fileNames.Contains(Path.GetFileName(path)));
        if (existingPalette != null)
            Refuse(existingPalette);

        // Keep protecting a prepared TMJ if the palette files have been moved or deleted.
        foreach (var path in Directory.EnumerateFiles(mapsDirectory, "*.tmj", SearchOption.AllDirectories))
        {
            var name = Path.GetFileNameWithoutExtension(path);
            if (!QualifiedMaps.Any(mapIndex =>
                    name.EndsWith($"-{mapIndex}", StringComparison.Ordinal) ||
                    name.Equals($"map_{mapIndex}", StringComparison.OrdinalIgnoreCase)))
                continue;

            var map = ReadJson(path);
            if (RequiredArray(map, "tilesets").OfType<JObject>().Any(reference =>
                    Path.GetFileName((string?)reference["source"]) is { } source && fileNames.Contains(source)) ||
                RequiredArray(map, "layers").OfType<JObject>().Any(layer =>
                    TerrainLayers.Any(field => field.Layer == (string?)layer["name"])))
                Refuse(path);
        }

        static void Refuse(string path) => throw new InvalidDataException(
            $"The output contains an editable Tiled map ('{path}'). Generate into a different directory to preserve your edits.");
    }

    public static void PublishGeneratedMap(CliOptions options, IReadOnlyDictionary<int, MapLocation> mapLocations, ConversionReport report)
    {
        if (options.TiledAuthoringMap is not int mapIndex)
            return;

        if (report.Errors.Count != 0)
        {
            report.Errors.Add($"map_{mapIndex}: Tiled authoring was not published because generation already reported errors.");
            return;
        }

        report.RunPhase("Phase3.TiledAuthoring", () =>
        {
            try
            {
                if (!mapLocations.TryGetValue(mapIndex, out var location))
                    throw new InvalidDataException("Missing location in the generator's maps.json.");
                Prepare(options.OutputDirectory, mapIndex, location);
                report.Increment("Maps.TiledAuthoring");
            }
            catch (Exception exception) when (IsAuthoringError(exception))
            {
                report.Errors.Add($"map_{mapIndex}: Tiled authoring publication failed - {exception.Message}");
            }
        });
    }
}
