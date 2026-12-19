using AlundraCasaEngineProjectConverter.Readers;
using CasaEngine.EditorServices;
using CasaEngine.EditorServices.Tiled;
using CasaEngine.Framework.Assets;
using CasaEngine.Framework.Assets.TileMap;
using CasaEngine.Framework.Configuration;
using AlundraDataExtractor;
using Newtonsoft.Json.Linq;
using System.Text;

namespace AlundraCasaEngineProjectConverter.Writers;

/// <summary>
/// Phase 1: converts the Tiled export of each Alundra map (data/tiled/map_N.tmj) into CasaEngine
/// texture/tileset/tileMap assets, via the engine's own TiledMapImporter. Output files are
/// grouped under Maps/{Zone}/{MapName}-{id}/tilemap/ per maps.json - see
/// <see cref="MapLocation"/>, which owns that layout - and named "{MapName}-{id}" so the many maps
/// sharing an identical display name (e.g. 130 maps named "Inoa (inner)") don't collide.
/// </summary>
public static class TileMapWriter
{
    public static void ConvertMaps(
        TiledFamilyData tiledFamily,
        string outputDirectory,
        IReadOnlyList<int>? mapFilter,
        IReadOnlyDictionary<int, MapLocation> mapLocations,
        ConversionReport report)
    {
        var mapIndices = mapFilter is { Count: > 0 } ? mapFilter : MapDiscovery.DiscoverMapIndices(tiledFamily);

        foreach (var mapIndex in mapIndices.OrderBy(index => index))
        {
            ConvertMap(tiledFamily, outputDirectory, mapIndex, mapLocations, report);
        }
    }

    private static void ConvertMap(
        TiledFamilyData tiledFamily,
        string outputDirectory,
        int mapIndex,
        IReadOnlyDictionary<int, MapLocation> mapLocations,
        ConversionReport report)
    {
        if (!tiledFamily.TryGet(mapIndex, out var tiled))
        {
            report.Warnings.Add($"map_{mapIndex}: the Tiled map was not extracted.");
            return;
        }

        var location = ResolveLocation(mapIndex, mapLocations, report);

        // The importer derives its whole output (.tileMap, .tileset, .texture and the tileset PNG)
        // from the destination .tmj's folder and base name, so pointing it at
        // MapLocation.TiledMapRelativePath is what lands the tilemap assets in the map's tilemap/
        // subfolder.
        var destinationTmjPath = Path.Combine(outputDirectory, location.TiledMapRelativePath);
        var destinationDirectory = Path.GetDirectoryName(destinationTmjPath)!;
        Directory.CreateDirectory(destinationDirectory);

        // The logical path of the .tmj the engine resolves the tileset and the image against: a folder under the destination
        // folder that no file ever occupies (the content entry reads the held models and bytes, never a file).
        var sourceTmjPath = Path.GetFullPath(Path.Combine(destinationDirectory, "logical-source", tiled.MapFileName));

        PurgeStaleTilemapFiles(destinationDirectory, report);

        // The project .tmj is a project file: the extractor's own serialization of the map model (UTF-8 without BOM).
        var tmjBytes = TiledMapExporter.Serialize(tiled.Map);
        File.WriteAllBytes(destinationTmjPath, tmjBytes);
        File.WriteAllBytes(Path.Combine(destinationDirectory, tiled.TilesetFileName), TiledMapExporter.Serialize(tiled.Tileset));

        PreSeedAssetCatalog(tiled, location, mapIndex, report);

        var sourceTilesetPath = Path.GetFullPath(Path.Combine(Path.GetDirectoryName(sourceTmjPath)!, tiled.TilesetFileName));
        TiledMapImportResult result;
        try
        {
            // Content entry (engine ADR 0078): the .tmj text and the tileset PNG bytes come from the held Tiled family, never
            // from a file, and the tileset reference is built straight from the tileset model.
            // The resolver throws the FileNotFoundException the path entry throws for a tileset that is not the map's.
            result = EditorAssetImportService.ImportTiledMapContent(
                new UTF8Encoding(false).GetString(tmjBytes),
                sourceTmjPath,
                request =>
                {
                    if (!string.Equals(request.FilePath, sourceTilesetPath, StringComparison.OrdinalIgnoreCase))
                    {
                        throw new FileNotFoundException("Could not find file.", request.FilePath);
                    }

                    return TiledTilesetReferenceBuilder.Build(
                        tiled.Tileset, request.FilePath, request.FirstGid, request.MapTileWidth, request.MapTileHeight);
                },
                imagePath => string.Equals(
                    imagePath, TiledTilesetReferenceBuilder.ResolveImagePath(tiled.Tileset, sourceTilesetPath), StringComparison.OrdinalIgnoreCase)
                    ? tiled.TilesetPng
                    : null,
                destinationTmjPath);
        }
        catch (Exception exception)
        {
            report.Errors.Add($"map_{mapIndex}: Tiled import failed - {exception.Message}");
            return;
        }

        foreach (var warning in result.Warnings)
        {
            report.Warnings.Add($"map_{mapIndex}: {warning}");
        }

        foreach (var createdAssetFileName in result.CreatedAssetFileNames)
        {
            CountCreatedAsset(report, createdAssetFileName);

            if (string.Equals(Path.GetExtension(createdAssetFileName), ".tileset", StringComparison.OrdinalIgnoreCase))
            {
                CountAnimatedTiles(report, Path.Combine(outputDirectory, createdAssetFileName));
            }
        }

        report.Increment("Maps");
    }

    /// <summary>
    /// Pre-cleans the map's tilemap/ directory before this run's Phase 1 outputs land in it. The
    /// engine's TiledMapImporter suffixes ("_2", "_3"...) any imported texture whose destination
    /// name already exists on disk and isn't the same source (avoidExistingDestinationFileCollisions),
    /// so a stale copy from a previous run makes every re-run add one more generation of tileset PNG
    /// + .texture wrapper that nothing ever removes. This directory is owned exclusively by Phase 1
    /// (tmj/tsj/tileset/tileMap/png/texture are all rewritten every run), so a targeted delete of every
    /// file in it - never a recursive sweep, never touching subdirectories - is safe. Same shape as
    /// AlundraDataExtractor's DeleteStaleBgm.
    /// </summary>
    private static void PurgeStaleTilemapFiles(string tilemapDirectory, ConversionReport report)
    {
        var purgedCount = 0;

        foreach (var filePath in Directory.EnumerateFiles(tilemapDirectory))
        {
            File.Delete(filePath);
            purgedCount++;
        }

        if (purgedCount > 0)
        {
            report.Increment("Phase1.StalePagesPurged", purgedCount);
        }
    }

    /// <summary>
    /// Makes Phase 1's five per-map catalog ids (tmj, .tileset, raw PNG, .texture wrapper,
    /// .tileMap) deterministic across runs, without touching the engine: EnsureAssetInfo
    /// (EditorAssetImportService.cs:857-876) first looks up an EXISTING catalog entry by exact
    /// FileName before minting a fresh Guid, and SerializeAsset overwrites the written "name" from
    /// that same entry (:878-888) - so pre-seeding an entry whose FileName and Name are
    /// byte-identical to what the engine would itself compute makes the engine reuse our
    /// Ids.For-derived id and name instead of a random one.
    ///
    /// The one value not derivable from MapLocation or the .tmj's own top-level fields is the
    /// tileset PNG's file name: every Alundra .tmj references its tileset EXTERNALLY (a "source"
    /// pointing at a sibling .tsj, no "image" on the .tmj's own tileset entry), so this reads the
    /// SOURCE .tmj (mirroring the engine, which resolves against sourceFilePath too - the .tsj
    /// lives beside the input tmj, never beside the copied destination one), follows "source" to
    /// the .tsj and takes the file name of ITS "image". If the .tmj does not reference EXACTLY one
    /// tileset image (zero, several, or an unreadable/embedded-without-image .tsj), seeding is
    /// skipped for this map and counted: the import then falls back to Guid.NewGuid, visibly (the
    /// double-export oracle catches it) rather than silently.
    /// </summary>
    private static void PreSeedAssetCatalog(
        TiledMapData tiled,
        MapLocation location,
        int mapIndex,
        ConversionReport report)
    {
        if (!TryResolveSingleTilesetImageFileName(tiled, out var pngFileName, out var skipReason))
        {
            report.Increment("Phase1.IdSeedingSkipped");
            report.Warnings.Add($"map_{mapIndex}: Phase 1 asset id pre-seeding skipped - {skipReason}.");
            return;
        }

        var mapBaseName = location.FileBaseName;
        var tmjRelativePath = location.TiledMapRelativePath;
        var tileSetRelativePath = Path.Combine(location.TileMapDirectory, $"{mapBaseName}{Constants.FileNameExtensions.TileSet}");
        var rawTextureRelativePath = Path.Combine(location.TileMapDirectory, pngFileName);
        var wrapperRelativePath = Path.ChangeExtension(rawTextureRelativePath, Constants.FileNameExtensions.Texture);
        var tileMapRelativePath = location.TileMapRelativePath;

        AddCatalogEntry("tmj:" + tmjRelativePath, tmjRelativePath, Path.GetFileName(tmjRelativePath));
        AddCatalogEntry("tileset-doc:" + tileSetRelativePath, tileSetRelativePath, $"{mapBaseName}_TileSet");
        AddCatalogEntry("texture-raw:" + rawTextureRelativePath, rawTextureRelativePath, $"{mapBaseName}_{pngFileName}");
        AddCatalogEntry(
            "texture-wrapper:" + wrapperRelativePath,
            wrapperRelativePath,
            $"{mapBaseName}_{Path.GetFileNameWithoutExtension(pngFileName)}");
        AddCatalogEntry("tilemap-doc:" + tileMapRelativePath, tileMapRelativePath, mapBaseName);
    }

    private static void AddCatalogEntry(string idKey, string relativeFileName, string name)
    {
        EditorAssetCatalogService.Add(new AssetInfo(Ids.For(idKey)) { Name = name, FileName = relativeFileName });
    }

    /// <summary>
    /// Reads the map model's single tileset entry and, following its "source" to the tileset model the map holds (Alundra's only
    /// shape - see the caller's doc), returns the file name of that tileset's image. Same rules as the former navigation of the
    /// .tmj and .tsj JSON: exactly one tileset entry, a non-blank source naming the held tileset, a non-blank image. The model has
    /// no embedded tileset shape, so a blank source is reported as a tileset with no image, as the former read of the entry gave.
    /// </summary>
    private static bool TryResolveSingleTilesetImageFileName(TiledMapData tiled, out string pngFileName, out string skipReason)
    {
        pngFileName = string.Empty;

        var tilesets = tiled.Map.Tilesets;
        if (tilesets.Count != 1)
        {
            skipReason = $"expected exactly one tileset, found {tilesets.Count}";
            return false;
        }

        var source = tilesets[0].Source;
        if (string.IsNullOrWhiteSpace(source))
        {
            skipReason = "tileset has no 'image'";
            return false;
        }

        if (!string.Equals(source.Replace('/', Path.DirectorySeparatorChar), tiled.TilesetFileName, StringComparison.OrdinalIgnoreCase))
        {
            skipReason = $"external tileset '{source}' not found";
            return false;
        }

        var image = tiled.Tileset.Image;
        if (string.IsNullOrWhiteSpace(image))
        {
            skipReason = "tileset has no 'image'";
            return false;
        }

        pngFileName = Path.GetFileName(image.Replace('/', Path.DirectorySeparatorChar));
        skipReason = string.Empty;
        return true;
    }

    internal static MapLocation ResolveLocation(
        int mapIndex, IReadOnlyDictionary<int, MapLocation> mapLocations, ConversionReport report)
    {
        if (mapLocations.TryGetValue(mapIndex, out var location))
        {
            return location;
        }

        report.Warnings.Add($"map_{mapIndex}: not listed in maps.json; placed under 'Uncategorized'.");
        return new MapLocation("Uncategorized", $"map_{mapIndex}");
    }

    /// <summary>
    /// The engine's TiledMapImporter already turns each Tiled tile's native "animation" property
    /// (baked by the analyser's TiledMapExporter from g_tileAnimDescriptorTable + the map's
    /// SpriteMapEntries) into AnimatedTileData entries when it writes the .tileset asset - see
    /// CasaEngine.EditorServices/EditorAssetImportService.cs CreateTileSetData(). This just counts
    /// how many of a map's tileset entries came out animated, for reporting.
    /// </summary>
    private static void CountAnimatedTiles(ConversionReport report, string tileSetFullPath)
    {
        var tileSetData = new TileSetData();
        tileSetData.Load(JObject.Parse(File.ReadAllText(tileSetFullPath)));

        var animatedTileCount = tileSetData.Tiles.Count(tile => tile is AnimatedTileData);
        if (animatedTileCount > 0)
        {
            report.Increment("TileSets.AnimatedTiles", animatedTileCount);
        }
    }

    private static void CountCreatedAsset(ConversionReport report, string relativeFileName)
    {
        var extension = Path.GetExtension(relativeFileName).TrimStart('.').ToLowerInvariant();
        var counterName = extension switch
        {
            "tilemap" => "Assets.TileMap",
            "tileset" => "Assets.TileSet",
            "texture" => "Assets.Texture",
            _ => $"Assets.{extension}",
        };
        report.Increment(counterName);
    }
}
