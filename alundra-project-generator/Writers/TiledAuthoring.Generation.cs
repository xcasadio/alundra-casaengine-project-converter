using AlundraCasaEngineProjectConverter.Readers;
using Newtonsoft.Json.Linq;

namespace AlundraCasaEngineProjectConverter.Writers;

public static partial class TiledAuthoring
{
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
