using System.Diagnostics;
using System.Text;
using System.Text.Json;
using AlundraCasaEngineProjectConverter.Readers;
using AlundraDataExtractor;
using AlundraExtraction;
using CasaEngine.EditorServices.Tiled;
using Xunit;
using Xunit.Abstractions;

namespace AlundraProjectGenerator.Tests;

/// <summary>
/// Plan task T7.1a (D1), opt-in like the end-to-end test: the French disc is loaded, the map loop runs once
/// (SpriteFamilyData.Create) and, for each of the 483 maps,
///  - the tileset reference built from the TiledTilesetJson model equals, field by field (all members, dictionaries and lists in
///    order, warnings in order), the one the engine's TiledMapImporter.ReadTilesetJson gives for the serialized model;
///  - the raw-tile-id to gid map and the first gid read from the models equal the ones read from the serialized .tsj and .tmj with the
///    former JSON navigation (the oracle is written inline here);
///  - the cell arrays read from the companion model equal the ones read from the serialized .alundra.json the same way;
///  - the held files are those the extractor names (one tileset entry whose source and image are the held names, a PNG).
/// It fails, never skips, when a variable or file is missing. The project files themselves are compared with the reference
/// manifest by the end-to-end test.
/// </summary>
[Trait("Category", "Generator")]
public class TiledFamilyRealDiscTests
{
    private static readonly byte[] PngSignature = [0x89, 0x50, 0x4E, 0x47, 0x0D, 0x0A, 0x1A, 0x0A];
    private readonly ITestOutputHelper _output;

    public TiledFamilyRealDiscTests(ITestOutputHelper output)
    {
        _output = output;
    }

    [Fact]
    public void The_reference_built_from_each_tileset_model_equals_the_engine_reader_on_its_serialization_for_the_483_maps()
    {
        var imagePath = Environment.GetEnvironmentVariable(GeneratorEndToEndTests.ImageVariable);
        if (string.IsNullOrWhiteSpace(imagePath) || !File.Exists(imagePath))
        {
            Assert.Fail($"The environment variable {GeneratorEndToEndTests.ImageVariable} must name the French disc image (.cue).");
        }

        var disc = FrenchDisc.Read(imagePath);
        Assert.True(disc.IsAccepted, disc.Message);
        var files = disc.Files!;
        var context = DefaultExtraction.Load(new DefaultExtractionInputs(
            files.DatasBin, files.BalanceBin, "BALANCE.BIN", files.SoundBin, files.EtcResR, "ETC_RES.R",
            files.AlunCdExe, files.ClosingExe, files.Font3Tim, files.WindCl, files.WindTx));

        var store = new MemorySink(MemorySink.ConvertedFamilies);
        var stopwatch = Stopwatch.StartNew();
        var tiled = SpriteFamilyData.Create(
            context, TiledTilesetLayoutMode.Compact, SpriteSheetLayoutMode.Compact, store, _ => { }).Tiled;
        stopwatch.Stop();
        _output.WriteLine($"Map loop: {stopwatch.Elapsed.TotalSeconds:F1} s ({store.Count} files in the store).");

        Assert.Equal(483, tiled.Count);
        Assert.False(store.ContainsDirectory("data/tiled"));
        Assert.Equal(Enumerable.Range(0, 483).Select(id => $"map_{id}.tmj").OrderBy(name => name, StringComparer.OrdinalIgnoreCase)
            .Select(name => int.Parse(name.AsSpan(4, name.Length - 8))).ToArray(), tiled.MapIndices.ToArray());

        stopwatch.Restart();
        var problems = new List<string>();
        var animatedMaps = 0;
        var warningCount = 0;
        var propertyTiles = 0;
        foreach (var id in tiled.MapIndices.Order())
        {
            Assert.True(tiled.TryGet(id, out var data));
            var map = data.Map;

            if (map.Tilesets.Count != 1 || map.Tilesets[0].Source != data.TilesetFileName
                || data.Tileset.Image != data.TilesetImageFileName
                || data.MapFileName != $"map_{id}.tmj" || data.CompanionFileName != $"map_{id}.alundra.json"
                || data.TilesetFileName != $"map_{id}_tileset.tsj" || data.TilesetImageFileName != $"map_{id}_tileset.png"
                || !data.TilesetPng.AsSpan(0, PngSignature.Length).SequenceEqual(PngSignature))
            {
                problems.Add($"map_{id}: held names or PNG differ from the extractor's.");
                continue;
            }

            // 1. The builder against the engine's reader.
            var tilesetPath = Path.GetFullPath(Path.Combine(@"C:\virtual-input\Alundra.cue\data\tiled", data.TilesetFileName));
            var firstGid = map.Tilesets[0].FirstGid;
            var expected = TiledFamilyTests.Outcome(() => TiledMapImporter.ReadTilesetJson(
                Text(TiledMapExporter.Serialize(data.Tileset)), tilesetPath, firstGid, map.TileWidth, map.TileHeight));
            var built = TiledFamilyTests.Outcome(() => TiledTilesetReferenceBuilder.Build(
                data.Tileset, tilesetPath, firstGid, map.TileWidth, map.TileHeight));
            if (expected != built)
            {
                problems.Add($"map_{id}: reference differs.{Environment.NewLine}--- engine reader{Environment.NewLine}{Head(expected)}{Environment.NewLine}--- builder{Environment.NewLine}{Head(built)}");
            }

            if (expected.StartsWith("EXCEPTION", StringComparison.Ordinal))
            {
                problems.Add($"map_{id}: the engine reader fails: {Head(expected)}");
            }

            warningCount += expected.Split('\n').Count(line => line.StartsWith("warning:", StringComparison.Ordinal));
            propertyTiles += expected.Split('\n').Count(line => line.StartsWith("properties ", StringComparison.Ordinal));
            if (expected.Contains("\nanimation ", StringComparison.Ordinal))
            {
                animatedMaps++;
            }

            // 2. The gid map and the first gid, against the former JSON navigation of the serialized files.
            var (gidByRawTileId, modelFirstGid) = TileSetGidMapReader.Read(data.Tileset, map);
            var (jsonGidByRawTileId, jsonFirstGid) = ReadGidMapFromJson(Text(TiledMapExporter.Serialize(data.Tileset)), Text(TiledMapExporter.Serialize(map)));
            if (modelFirstGid != jsonFirstGid
                || !gidByRawTileId.OrderBy(pair => pair.Key).SequenceEqual(jsonGidByRawTileId.OrderBy(pair => pair.Key)))
            {
                problems.Add($"map_{id}: gid map differs.");
            }

            // 3. The cells, against the former JSON navigation of the serialized companion.
            var jsonCells = ReadCellsFromJson(Text(TiledMapExporter.Serialize(data.Companion)));
            if (!CompanionMatches(data.Companion, jsonCells))
            {
                problems.Add($"map_{id}: cell arrays differ.");
            }

            var size = CellMetadataReader.ReadMapSize(data.Companion);
            using var companionJson = JsonDocument.Parse(TiledMapExporter.Serialize(data.Companion));
            if (size != (companionJson.RootElement.GetProperty("Width").GetInt32(), companionJson.RootElement.GetProperty("Height").GetInt32()))
            {
                problems.Add($"map_{id}: map size differs.");
            }
        }

        stopwatch.Stop();
        _output.WriteLine(
            $"Compared 483 maps in {stopwatch.Elapsed.TotalSeconds:F1} s: {animatedMaps} maps with animated tiles, {propertyTiles} tiles with properties, {warningCount} warnings.");
        Assert.True(problems.Count == 0, $"{problems.Count} problem(s):{Environment.NewLine}" + string.Join(Environment.NewLine, problems.Take(10)));
    }

    private static string Text(byte[] utf8) => new UTF8Encoding(false).GetString(utf8);

    private static string Head(string text) => text.Length <= 1500 ? text : text[..1500] + "...";

    // The former TileSetGidMapReader, over the JSON texts.
    private static (Dictionary<int, int> Map, int FirstGid) ReadGidMapFromJson(string tilesetText, string mapText)
    {
        var firstGid = 1;
        using (var mapDocument = JsonDocument.Parse(mapText))
        {
            foreach (var tilesetElement in mapDocument.RootElement.GetProperty("tilesets").EnumerateArray())
            {
                firstGid = tilesetElement.GetProperty("firstgid").GetInt32();
                break;
            }
        }

        var result = new Dictionary<int, int>();
        using var document = JsonDocument.Parse(tilesetText);
        if (!document.RootElement.TryGetProperty("tiles", out var tilesElement))
        {
            return (result, firstGid);
        }

        foreach (var tileElement in tilesElement.EnumerateArray())
        {
            var localTileId = tileElement.GetProperty("id").GetInt32();
            if (!tileElement.TryGetProperty("properties", out var propertiesElement))
            {
                continue;
            }

            foreach (var propertyElement in propertiesElement.EnumerateArray())
            {
                if (propertyElement.GetProperty("name").GetString() != "TileId")
                {
                    continue;
                }

                result[propertyElement.GetProperty("value").GetInt32()] = firstGid + localTileId;
                break;
            }
        }

        return (result, firstGid);
    }

    private static List<int[]> ReadCellsFromJson(string companionText)
    {
        using var document = JsonDocument.Parse(companionText);
        var cells = new List<int[]>();
        foreach (var cell in document.RootElement.GetProperty("Cells").EnumerateArray())
        {
            cells.Add(
            [
                cell.GetProperty("Walkability").GetInt32(), cell.GetProperty("GroundProperty").GetInt32(), cell.GetProperty("Slope").GetInt32(),
                cell.GetProperty("Height").GetInt32(), cell.GetProperty("TileId").GetInt32(), cell.GetProperty("Palette").GetInt32(),
                cell.GetProperty("Tile").GetInt32(), cell.GetProperty("Flags").GetInt32(), cell.GetProperty("WallTilesOffset").GetInt32(),
            ]);
        }

        return cells;
    }

    private static bool CompanionMatches(AlundraTiledCompanionJson companion, List<int[]> jsonCells)
    {
        var document = CellMetadataReader.Read(companion, NativeMapFamilyTests.MapWithTiles(), 0); // the wall tiles are not part of this comparison
        if (document.CellCount != jsonCells.Count)
        {
            return false;
        }

        for (var index = 0; index < jsonCells.Count; index++)
        {
            int[] actual =
            [
                document.Walkability[index], document.GroundProperty[index], document.Slope[index], document.Height[index],
                document.TileId[index], document.Palette[index], document.Tile[index], document.Flags[index], document.WallTilesOffset[index],
            ];
            if (!actual.SequenceEqual(jsonCells[index]))
            {
                return false;
            }
        }

        return true;
    }
}
