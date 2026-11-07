using System.Diagnostics;
using System.Security.Cryptography;
using System.Text;
using System.Text.Json;
using AlundraCasaEngineProjectConverter;
using AlundraCasaEngineProjectConverter.Readers;
using AlundraCasaEngineProjectConverter.Writers;
using AlundraDataExtractor;
using AlundraEngine.DatasBin;
using AlundraExtraction;
using Xunit;
using Xunit.Abstractions;

namespace AlundraProjectGenerator.Tests;

/// <summary>
/// Plan task T7.1b (D1), opt-in like the end-to-end test: the French disc is loaded, the map loop runs once
/// (SpriteFamilyData.Create) and
///  - the store holds nothing at all and no write was skipped (the maps family no longer goes through it);
///  - for each of the 483 maps, the state of the game map when the readers get it equals its state when its JSON used to be serialized
///    (SHA-1 of the extractor's serialization at the Map callback and again here), and every converted reader (backdrop, event codes,
///    wall tile stacks, world object counters, strings) equals the reader of the commit before T7.1b (JsonReferenceReaders.cs) applied
///    to that serialization; the counters sum to the totals WorldWriter.CheckInvariants expects;
///  - the event code writer and the backdrop writer run into a temporary project and every file they wrote equals the reference
///    manifest (project A, made by the old chain); the state is checked a second time afterwards.
/// It fails, never skips, when a variable or file is missing. The files of the cell metadata, navigation, world and dialogue writers
/// are compared with the reference manifest by the end-to-end test.
/// </summary>
[Trait("Category", "Generator")]
public class NativeMapRealDiscTests
{
    // The totals of WorldWriter.CheckInvariants (the shipped corpus).
    private const int ExpectedEntities = 9741;
    private const int ExpectedEntitiesEnabled = 9631;
    private const int ExpectedPortals = 3316;
    private const int ExpectedMapEvents = 1714;

    private readonly ITestOutputHelper _output;

    public NativeMapRealDiscTests(ITestOutputHelper output)
    {
        _output = output;
    }

    [Fact]
    public void The_readers_of_the_game_maps_equal_the_json_readers_for_the_483_maps_and_the_event_and_backdrop_files_equal_project_A()
    {
        var imagePath = RequireFile(GeneratorEndToEndTests.ImageVariable, "the French disc image (.cue)");
        var referencePath = RequireFile(GeneratorEndToEndTests.ReferenceManifestVariable, "the reference manifest (manifest.py format)");
        var reference = new Dictionary<string, string>(StringComparer.Ordinal);
        foreach (var line in File.ReadLines(referencePath, Encoding.UTF8).Where(line => line.Length > 0))
        {
            var separator = line.IndexOf("  ", StringComparison.Ordinal);
            Assert.True(separator > 0, $"Malformed manifest line in \"{referencePath}\": \"{line}\".");
            reference[line[(separator + 2)..]] = line[..separator];
        }

        var disc = FrenchDisc.Read(imagePath);
        Assert.True(disc.IsAccepted, disc.Message);
        var files = disc.Files!;
        var context = DefaultExtraction.Load(new DefaultExtractionInputs(
            files.DatasBin, files.BalanceBin, "BALANCE.BIN", files.SoundBin, files.EtcResR, "ETC_RES.R",
            files.AlunCdExe, files.ClosingExe, files.Font3Tim, files.WindCl, files.WindTx));

        var store = new MemorySink(MemorySink.ConvertedFamilies);
        var snapshots = new Dictionary<int, string>();
        var stopwatch = Stopwatch.StartNew();
        var data = SpriteFamilyData.Create(
            context, TiledTilesetLayoutMode.Compact, SpriteSheetLayoutMode.Compact, store, _ => { },
            inner => new SnapshotConsumer(inner, snapshots));
        stopwatch.Stop();
        _output.WriteLine($"Map loop: {stopwatch.Elapsed.TotalSeconds:F1} s.");

        Assert.Equal(483, data.Maps.Count);
        Assert.Equal(483, snapshots.Count);
        Assert.Equal(0, store.Count);
        Assert.Equal(0, store.DroppedCount);
        Assert.Empty(store.Keys());

        // 1. The readers against the JSON readers of the previous commit, on the serialization of each map.
        stopwatch.Restart();
        var problems = new List<string>();
        var entities = 0;
        var entitiesEnabled = 0;
        var portals = 0;
        var mapEvents = 0;
        var wallStacks = 0;
        var nullStrings = 0;
        var backdropsEnabled = 0;
        foreach (var (id, mapData) in data.Maps)
        {
            var gameMap = mapData.Map;
            var bytes = ExtractionJson.Serialize(gameMap);
            if (Sha1(bytes) != snapshots[id])
            {
                problems.Add($"STATE map {id} changed after its callback");
            }

            using var json = JsonDocument.Parse(bytes);
            var root = json.RootElement;

            var backdropExpected = JsonBackdropReference.Read(root, id);
            var backdropActual = BackdropReader.Read(gameMap, id);
            if (backdropExpected.Document.Enabled)
            {
                backdropsEnabled++;
            }

            if (Json(backdropExpected.Document) != Json(backdropActual.Document)
                || !backdropExpected.TileSheetImageData.AsSpan().SequenceEqual(backdropActual.TileSheetImageData)
                || !backdropExpected.Data.AsSpan().SequenceEqual(backdropActual.Data)
                || backdropExpected.HasGraphics != backdropActual.HasGraphics
                || backdropExpected.Graphics != backdropActual.Graphics
                || !backdropExpected.LayerIsTiles.SequenceEqual(backdropActual.LayerIsTiles)
                || backdropExpected.PaletteWords.Length != backdropActual.PaletteWords.Length
                || !backdropExpected.PaletteWords.Zip(backdropActual.PaletteWords).All(pair => pair.First.AsSpan().SequenceEqual(pair.Second)))
            {
                problems.Add($"BACKDROP map {id}");
            }

            if (Json(JsonEventCodeReference.Read(root, id)) != Json(EventCodeReader.Read(gameMap, id)))
            {
                problems.Add($"EVENTS map {id}");
            }

            Assert.True(data.Tiled.TryGet(id, out var tiled));
            var cells = CellMetadataReader.Read(tiled.Companion, gameMap, id);
            var cellsReference = new CellMetadataDocument { CellCount = tiled.Companion.Cells.Count };
            JsonWallTileReference.MergeWallTiles(cellsReference, json);
            wallStacks += cells.WallTiles.Count;
            if (Json(cellsReference.WallTiles) != Json(cells.WallTiles))
            {
                problems.Add($"WALLTILES map {id}");
            }

            var countsExpected = JsonObjectCountReference.Count(root);
            var countsActual = WorldWriter.MapObjectCounts.Read(gameMap);
            if (countsExpected != countsActual)
            {
                problems.Add($"COUNTS map {id}: {countsExpected} vs {countsActual}");
            }

            entities += countsActual.Entities;
            entitiesEnabled += countsActual.EntitiesEnabled;
            portals += countsActual.Portals;
            mapEvents += countsActual.MapEvents;

            var stringsExpected = root.TryGetProperty("Strings", out var stringsElement) && stringsElement.ValueKind == JsonValueKind.Array
                ? stringsElement.EnumerateArray().Select(element => element.ValueKind == JsonValueKind.Null ? null : element.GetString()).ToList()
                : [];
            if (gameMap.Strings is null)
            {
                nullStrings++;
            }

            if (!stringsExpected.SequenceEqual(StringTableReader.ReadMapStrings(gameMap.Strings)))
            {
                problems.Add($"STRINGS map {id}");
            }
        }

        _output.WriteLine(
            $"Readers vs JSON readers (483 maps): {stopwatch.Elapsed.TotalSeconds:F1} s; {backdropsEnabled} enabled backdrops, {wallStacks} wall stacks, " +
            $"{nullStrings} maps without a string table, counters {entities}/{entitiesEnabled}/{portals}/{mapEvents}.");
        Assert.True(problems.Count == 0, $"{problems.Count} difference(s):{Environment.NewLine}" + string.Join(Environment.NewLine, problems.Take(60)));
        Assert.Equal(ExpectedEntities, entities);
        Assert.Equal(ExpectedEntitiesEnabled, entitiesEnabled);
        Assert.Equal(ExpectedPortals, portals);
        Assert.Equal(ExpectedMapEvents, mapEvents);
        Assert.True(backdropsEnabled > 0 && wallStacks > 0);

        // 2. The event code writer and the backdrop writer, into a temporary project.
        var mapsJsonPath = Path.Combine(AppContext.BaseDirectory, "maps.json");
        Assert.True(File.Exists(mapsJsonPath), $"maps.json was not found at \"{mapsJsonPath}\".");
        var locations = MapCatalogReader.Read(mapsJsonPath).Locations;
        TiledFamily.Current = data.Tiled;
        InputFiles.Store = new MemoryInputStore(store, imagePath); // TextureAssetWriter asks the transitional input whether a path is one of its files (removed by T8.1)

        var outputDirectory = Path.Combine(Path.GetTempPath(), "alundra-generator-native-" + Guid.NewGuid().ToString("N"));
        var differences = new List<string>();
        var written = 0;
        try
        {
            var report = new ConversionReport();
            stopwatch.Restart();
            ProjectWriter.CreateEmptyProject(outputDirectory, report);
            EventCodeWriter.ConvertEvents(imagePath, data, outputDirectory, null, locations, report);
            _output.WriteLine($"Event code writer: {stopwatch.Elapsed.TotalSeconds:F1} s.");
            stopwatch.Restart();
            BackdropWriter.ConvertBackdrops(imagePath, data, outputDirectory, null, locations, report);
            _output.WriteLine($"Backdrop writer: {stopwatch.Elapsed.TotalSeconds:F1} s.");
            Assert.Empty(report.Errors);
            Assert.Equal(483, report.Counters.GetValueOrDefault("Events.Maps"));

            var rootLength = Path.GetFullPath(outputDirectory).TrimEnd('\\', '/').Length + 1;
            foreach (var file in Directory.EnumerateFiles(outputDirectory, "*", SearchOption.AllDirectories))
            {
                var relative = Path.GetFullPath(file)[rootLength..].Replace('\\', '/');
                if (relative.StartsWith(".casaeditor/", StringComparison.Ordinal)
                    || relative is "AssetInfos.json" or "AlundraGame.json" or "report.json")
                {
                    continue; // the catalog and the project file are completed by the other phases
                }

                written++;
                if (!reference.TryGetValue(relative, out var expected))
                {
                    differences.Add("NOT IN REFERENCE " + relative);
                }
                else
                {
                    using var stream = File.OpenRead(file);
                    if (Convert.ToHexString(SHA1.HashData(stream)).ToLowerInvariant() != expected)
                    {
                        differences.Add("CHANGED " + relative);
                    }
                }
            }
        }
        finally
        {
            if (Directory.Exists(outputDirectory))
            {
                Directory.Delete(outputDirectory, recursive: true);
            }
        }

        _output.WriteLine($"Compared {written} files of the event code and backdrop writers.");

        // 3. The state again, after the readers and the writers ran.
        stopwatch.Restart();
        var drifts = data.Maps.Where(pair => Sha1(ExtractionJson.Serialize(pair.Value.Map)) != snapshots[pair.Key]).Select(pair => pair.Key).ToList();
        _output.WriteLine($"State check after the writers (483 serializations): {stopwatch.Elapsed.TotalSeconds:F1} s.");
        Assert.True(drifts.Count == 0, $"{drifts.Count} game map(s) changed while the writers read them: {string.Join(", ", drifts.Take(20))}");

        Assert.True(written > 483, $"The writers wrote only {written} comparable files.");
        Assert.True(
            differences.Count == 0,
            $"{differences.Count} file(s) differ from the reference manifest:{Environment.NewLine}" +
            string.Join(Environment.NewLine, differences.Take(60)));
    }

    private static string Json(object value) => JsonSerializer.Serialize(value);

    private static string Sha1(byte[] bytes) => Convert.ToHexString(SHA1.HashData(bytes)).ToLowerInvariant();

    private static string RequireFile(string variable, string what)
    {
        var value = Environment.GetEnvironmentVariable(variable);
        if (string.IsNullOrWhiteSpace(value))
        {
            Assert.Fail($"The environment variable {variable} is not set; set it to {what}.");
        }

        if (!File.Exists(value))
        {
            Assert.Fail($"{variable} names \"{value}\", which does not exist ({what}).");
        }

        return value;
    }

    /// <summary>Delegates everything and records the SHA-1 of each game map's serialization at the moment of its callback.</summary>
    private sealed class SnapshotConsumer : IMapFamilyConsumer
    {
        private readonly IMapFamilyConsumer _inner;
        private readonly Dictionary<int, string> _snapshots;

        public SnapshotConsumer(IMapFamilyConsumer inner, Dictionary<int, string> snapshots)
        {
            _inner = inner;
            _snapshots = snapshots;
        }

        public void AlundraMapSpriteSheet(byte[] png) => _inner.AlundraMapSpriteSheet(png);

        public void AlundraMapEffectSheet(byte[]? png) => _inner.AlundraMapEffectSheet(png);

        public void AlundraMap(GameMap gameMap) => _inner.AlundraMap(gameMap);

        public void MapTileSheet(int id, byte[] png) => _inner.MapTileSheet(id, png);

        public void MapSpriteSheet(int id, byte[] png) => _inner.MapSpriteSheet(id, png);

        public void MapEffectSheet(int id, byte[]? png) => _inner.MapEffectSheet(id, png);

        public void Map(int id, GameMap gameMap)
        {
            _snapshots[id] = Sha1(ExtractionJson.Serialize(gameMap));
            _inner.Map(id, gameMap);
        }

        public void TiledMap(int id, GameMap gameMap, TiledMapResult tiled) => _inner.TiledMap(id, gameMap, tiled);
    }
}
