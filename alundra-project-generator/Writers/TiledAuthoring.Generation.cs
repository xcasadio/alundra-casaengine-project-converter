using System.Drawing;
using System.Drawing.Imaging;
using System.Globalization;
using AlundraCasaEngineProjectConverter.Readers;
using Newtonsoft.Json.Linq;

namespace AlundraCasaEngineProjectConverter.Writers;

public static partial class TiledAuthoring
{
    internal static bool IsReferencedTerrainPalette(string imagePath)
    {
        var imageName = Path.GetFileName(imagePath);
        var parts = imageName.Split('_');
        if (parts.Length != 4 || !int.TryParse(parts[1], NumberStyles.None, CultureInfo.InvariantCulture, out var mapIndex) ||
            !IsQualifiedMap(mapIndex))
            return false;
        var palette = TerrainLayers.SingleOrDefault(field => field.FileStem(mapIndex) + ".png" == imageName);
        if (palette == null)
            return false;
        var directory = Path.GetDirectoryName(imagePath)!;
        var suffix = "-" + mapIndex.ToString(CultureInfo.InvariantCulture);
        var tmjPaths = Directory.GetFiles(directory, $"*{suffix}.tmj");
        if (tmjPaths.Length != 1)
            return false;

        try
        {
            var tmjPath = tmjPaths[0];
            var map = ReadJson(tmjPath);
            var graphicName = $"map_{mapIndex.ToString(CultureInfo.InvariantCulture)}_tileset";
            if ((string?)ReadJson(Path.Combine(directory, graphicName + ".tsj"))["image"] != graphicName + ".png")
                return false;

            RequireTerrainSources(map, mapIndex);
            var (asset, _, cells) = ReadAsset(tmjPath, mapIndex);
            var imported = Import(tmjPath, map, asset, mapIndex);
            ReadAuthoredTerrain(tmjPath, map, imported, cells, mapIndex);
            if (imported.Layers.Any(layer => !TerrainLayers.Any(field => field.Layer == layer.Name) &&
                layer.TileSourceIndices.Any(index => index != 0)))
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

        var fileNames = QualifiedMaps.SelectMany(mapIndex => TerrainLayers.Select(palette => palette.FileStem(mapIndex))
                .Append(PaletteName(mapIndex)))
            .SelectMany(stem => new[] { stem + ".tsj", stem + ".png" })
            .ToHashSet(StringComparer.OrdinalIgnoreCase);
        var existingPalette = Directory.EnumerateFiles(mapsDirectory, "map_*_terrain*", SearchOption.AllDirectories)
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
