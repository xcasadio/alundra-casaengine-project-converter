using System.Diagnostics;
using System.Globalization;
using System.Text;
using AlundraCasaEngineProjectConverter.Readers;
using AlundraCasaEngineProjectConverter;
using AlundraCasaEngineProjectConverter.Writers;
using AlundraDataExtractor;
using AlundraEngine.DatasBin;
using AlundraExtraction;
using CasaEngine.EditorServices;
using CasaEngine.EditorServices.Tiled;
using CasaEngine.Engine.Environment;
using CasaEngine.Framework.Assets.TileMap;
using Newtonsoft.Json.Linq;
using Xunit;

namespace AlundraProjectGenerator.Tests;

/// <summary>
/// Plan task T7.1a (D1): the Tiled family read from the analyser models. The model-to-reference builder is checked, without a disc,
/// against the engine's own reader (TiledMapImporter.ReadTilesetJson) on the serialization of synthetic models: the TEST
/// serializes the model to call the oracle. The 483 French maps are covered by TiledFamilyRealDiscTests.
/// </summary>
public class TiledFamilyTests
{
    private const string TilesetPath = @"C:\virtual-input\Alundra.cue\data\tiled\map_7_tileset.tsj";

    [Fact]
    public void Generated_tiled_files_can_be_edited_and_imported_from_disk()
    {
        var root = Path.Combine(Path.GetTempPath(), "tiled-roundtrip-" + Guid.NewGuid().ToString("N"));
        var output = Path.Combine(root, "generated");
        var source = Path.Combine(root, "source");
        var reimport = Path.Combine(root, "reimport");
        var previousProjectPath = EngineEnvironment.ProjectPath;
        try
        {
            Directory.CreateDirectory(output);
            Directory.CreateDirectory(source);
            Directory.CreateDirectory(reimport);
            EngineEnvironment.ProjectPath = output;
            EditorAssetCatalogService.Clear();

            var map = new TiledMapJson
            {
                Width = 2, Height = 1, TileWidth = 24, TileHeight = 16,
                Tilesets = [new TiledMapTilesetJson { FirstGid = 1, Source = "map_7_tileset.tsj" }],
                Layers =
                [
                    new TiledLayerJson { Id = 1, Name = "Ground", Type = "tilelayer", Width = 2, Height = 1, Data = [1, 0] },
                    new TiledLayerJson { Id = 2, Name = "Markers", Type = "objectgroup", Objects =
                        [new TiledObjectJson { Id = 3, Name = "marker", Type = "spawn", X = 5, Y = 6, Point = true,
                            Properties = [TiledProperty.String("tag", "original")] }] },
                ],
            };
            var tileset = Tileset();
            var tiled = new TiledMapData(7, "map_7_tileset.png", "map_7_tileset.tsj",
                "map_7.alundra.json", "map_7.tmj", tileset, new AlundraTiledCompanionJson(), map,
                [137, 80, 78, 71, 13, 10, 26, 10]);
            var location = new MapLocation("TestZone", "Test-7");
            var report = new ConversionReport();
            TileMapWriter.ConvertMaps(new TiledFamilyData([tiled]), output, [7],
                new Dictionary<int, MapLocation> { [7] = location }, report);
            Assert.Empty(report.Errors);

            var generatedMap = Path.Combine(output, location.TiledMapRelativePath);
            var generatedFolder = Path.GetDirectoryName(generatedMap)!;
            Assert.Equal(TiledMapExporter.Serialize(tileset), File.ReadAllBytes(Path.Combine(generatedFolder, tiled.TilesetFileName)));
            foreach (var name in new[] { tiled.TilesetFileName, tiled.TilesetImageFileName })
                File.Copy(Path.Combine(generatedFolder, name), Path.Combine(source, name));

            var edited = JObject.Parse(File.ReadAllText(generatedMap));
            edited["layers"]![0]!["data"]![1] = 2;
            var marker = edited["layers"]![1]!["objects"]![0]!;
            marker["x"] = 13;
            marker["properties"]![0]!["value"] = "changed";
            var sourceMap = Path.Combine(source, "edited.tmj");
            File.WriteAllText(sourceMap, edited.ToString());
            EngineEnvironment.ProjectPath = reimport;
            EditorAssetCatalogService.Clear();
            EditorAssetImportService.ImportTiledMap(sourceMap, Path.Combine(reimport, "edited.tmj"));

            var actual = new TileMapData();
            actual.Load(JObject.Parse(File.ReadAllText(Path.Combine(reimport, "edited.tileMap"))));
            Assert.Equal(new[] { 0, 1 }, actual.Layers.Single().tiles);
            var actualMarker = Assert.Single(Assert.Single(actual.ObjectLayers).Objects);
            Assert.Equal(3, actualMarker.Id);
            Assert.Equal("marker", actualMarker.Name);
            Assert.Equal("spawn", actualMarker.Type);
            Assert.Equal(13, actualMarker.X);
            Assert.Equal(6, actualMarker.Y);
            Assert.Equal("changed", actualMarker.CustomProperties["tag"]);
        }
        finally
        {
            EditorAssetCatalogService.Clear();
            EngineEnvironment.ProjectPath = previousProjectPath;
            Directory.Delete(root, recursive: true);
        }
    }

    [Fact]
    public async Task Generator_authoring_publication_is_opt_in_round_trips_and_protects_edited_output()
    {
        var root = Directory.CreateTempSubdirectory("generator-tiled-authoring-").FullName;
        var ordinary = Path.Combine(root, "ordinary");
        var editable = Path.Combine(root, "editable");
        var previousProjectPath = EngineEnvironment.ProjectPath;
        var prefabId = Guid.Parse("9231110e-c0da-4d47-8560-1f70ea1b2623");
        var locations = new Dictionary<int, MapLocation>
        {
            [5] = new("Overworld", "Overworld 1,0-5"),
            [249] = new("Inoa", "Inoa (inner)-249"),
        };
        try
        {
            using var bitmap = new System.Drawing.Bitmap(48, 16);
            var png = ExtractionImages.EncodePng(bitmap);
            var tiled = new[] { BuildMap(5), BuildMap(249) };
            var native = NativeMapFamilyTests.MapWithTiles(new MapTile(), new MapTile());
            var sheet = SpriteSheetSource.FromBytes(png);
            var sprites = new SpriteFamilyData(native, sheet, null,
                locations.Keys.ToDictionary(id => id, id => new MapSpriteData(id, native, sheet, null)),
                new TiledFamilyData(tiled));

            var ordinaryReport = Generate(ordinary, null);
            var editableReport = Generate(editable, 5);
            Assert.DoesNotContain("Phase3.TiledAuthoring", ordinaryReport.PhaseDurationsSeconds.Keys);
            Assert.DoesNotContain("Maps.TiledAuthoring", ordinaryReport.Counters.Keys);
            Assert.Equal(1, editableReport.Counters["Maps.TiledAuthoring"]);
            var originalFiles = Snapshot(ordinary);
            var editableFiles = Snapshot(editable);
            var location = locations[5];
            var tmj = location.TiledMapRelativePath;
            var palette = new[] { "height", "profile", "surfaceType", "restrictions" }
                .SelectMany(field => new[] { $"map_5_terrain_{field}.tsj", $"map_5_terrain_{field}.png" })
                .Select(name => Path.Combine(location.TileMapDirectory, name)).ToArray();
            Assert.Equal(palette.Order(), editableFiles.Keys.Except(originalFiles.Keys).Order());
            Assert.Equal(TiledMapExporter.Serialize(tiled[0].Map), originalFiles[tmj]);
            foreach (var (name, bytes) in originalFiles.Where(file => file.Key != tmj))
                Assert.Equal(bytes, editableFiles[name]);
            Assert.Contains("Image file not found", await TryGenerate(ordinary, "5"));

            var tmjPath = Path.Combine(editable, tmj);
            var tileMapPath = Path.Combine(editable, location.TileMapRelativePath);
            var map = JObject.Parse(File.ReadAllText(tmjPath));
            Assert.Equal(new[] { "Terrain Height", "Terrain Slope", "Terrain Surface", "Terrain Walkability" },
                map["layers"]!.Skip(2).Select(layer => (string?)layer["name"]));
            Assert.Equal(prefabId.ToString(), (string?)map["layers"]![1]!["objects"]![0]!["properties"]!
                .Single(property => (string?)property["name"] == "PrefabAssetId")["value"]);
            TiledAuthoring.Reimport(editable, 5, location);
            Assert.Equal(originalFiles[location.TileMapRelativePath], File.ReadAllBytes(tileMapPath));

            map["layers"]![0]!["data"]![1] = 2;
            File.WriteAllText(tmjPath, map.ToString());
            TiledAuthoring.Reimport(editable, 5, location);
            var expected = JObject.Parse(Encoding.UTF8.GetString(originalFiles[location.TileMapRelativePath]));
            expected["layers"]![0]!["tiles"]![1] = 1;
            Assert.True(JToken.DeepEquals(expected, JObject.Parse(File.ReadAllText(tileMapPath))));

            await AssertProtected("5");
            foreach (var relativePath in palette)
                File.Delete(Path.Combine(editable, relativePath));
            await AssertProtected("249");

            async Task AssertProtected(string mapFilter)
            {
                var snapshot = Snapshot(editable);
                Assert.Contains("Generate into a different directory", await TryGenerate(editable, mapFilter));
                var after = Snapshot(editable);
                Assert.Equal(snapshot.Keys.Order(), after.Keys.Order());
                foreach (var (name, bytes) in snapshot)
                    Assert.Equal(bytes, after[name]);
            }

            ConversionReport Generate(string output, int? authoringMap)
            {
                var options = new CliOptions
                {
                    ImagePath = "unused.iso", OutputDirectory = output, Phase = 3,
                    MapFilter = [5, 249], TiledAuthoringMap = authoringMap,
                };
                var report = new ConversionReport();
                ProjectWriter.CreateEmptyProject(output, report);
                TileMapWriter.ConvertMaps(sprites.Tiled, output, options.MapFilter, locations, report);
                CellMetadataWriter.ConvertMaps(sprites, output, options.MapFilter, locations, report);
                NavigationWriter.ConvertMaps(sprites, output, options.MapFilter, locations, report);
                var prefabPath = Path.Combine("Entities", "Fixture.entity");
                File.WriteAllText(Path.Combine(output, prefabPath), new JObject { ["id"] = prefabId, ["name"] = "Fixture" }.ToString());
                EditorAssetCatalogService.Add(prefabId, "Fixture", prefabPath);
                EditorAssetCatalogService.Save();
                EntityPrefabLinkWriter.LinkMaps(sprites.Tiled, output, options.MapFilter, locations,
                    new Dictionary<string, Guid> { ["alundra_1"] = prefabId }, report);
                TiledAuthoring.PublishGeneratedMap(options, locations, report);
                Assert.Empty(report.Errors);
                return report;
            }

            TiledMapData BuildMap(int id)
            {
                var name = $"map_{id}_tileset";
                var tileset = Tileset([new TiledTileJson { Id = 0, Properties = [TiledProperty.Int("TileId", 0)] }],
                    name, name + ".png", columns: 2, tileCount: 2, imageWidth: 48, imageHeight: 16);
                var map = new TiledMapJson
                {
                    Width = 2, Height = 1, TileWidth = 24, TileHeight = 16,
                    Properties = [TiledProperty.Int("MapIndex", id)],
                    Tilesets = [new TiledMapTilesetJson { FirstGid = 1, Source = name + ".tsj" }],
                    Layers =
                    [
                        new TiledLayerJson { Id = 1, Name = "Render_0", Type = "tilelayer", Width = 2, Height = 1, Data = [1, 0] },
                        new TiledLayerJson { Id = 2, Name = "Entities", Type = "objectgroup", Objects =
                            [new TiledObjectJson { Id = 7, Name = "Entity_0", Type = "Entity",
                                Properties = [TiledProperty.Int("Index", 0), TiledProperty.Int("XPos", 1), TiledProperty.Int("YPos", 1),
                                    TiledProperty.Int("Height", 0), TiledProperty.Int("SpriteTableIndex", 1),
                                    TiledProperty.Int("SpriteDirection", 0), TiledProperty.Int("IsEnabled", 1)] }] },
                    ],
                };
                var companion = new AlundraTiledCompanionJson
                {
                    MapIndex = id, Width = 2, Height = 1, TileWidth = 24, TileHeight = 16,
                    Cells = [new AlundraCellJson { TileId = 0 }, new AlundraCellJson { TileId = ushort.MaxValue, Walkability = 64 }],
                };
                return new TiledMapData(id, name + ".png", name + ".tsj", $"map_{id}.alundra.json", $"map_{id}.tmj",
                    tileset, companion, map, png);
            }
        }
        finally
        {
            EditorAssetCatalogService.Clear();
            EngineEnvironment.ProjectPath = previousProjectPath;
            Directory.Delete(root, recursive: true);
        }

        static Dictionary<string, byte[]> Snapshot(string directory) =>
            Directory.EnumerateFiles(directory, "*", SearchOption.AllDirectories)
                .ToDictionary(path => Path.GetRelativePath(directory, path), File.ReadAllBytes);

        async Task<string> TryGenerate(string output, string mapFilter)
        {
            var start = new ProcessStartInfo("dotnet") { UseShellExecute = false, RedirectStandardError = true, CreateNoWindow = true };
            foreach (var arg in new[] { typeof(CliOptions).Assembly.Location, Path.Combine(root, "missing.iso"), output, "--phase", "3", "--maps", mapFilter })
                start.ArgumentList.Add(arg);
            using var process = Process.Start(start)!;
            var stderr = process.StandardError.ReadToEndAsync();
            try
            {
                await process.WaitForExitAsync().WaitAsync(TimeSpan.FromSeconds(15));
            }
            catch (TimeoutException)
            {
                if (!process.HasExited)
                    process.Kill();
                throw;
            }
            Assert.Equal(1, process.ExitCode);
            return await stderr;
        }
    }

    /// <summary>The engine's reader applied to the serialized model: the oracle.</summary>
    internal static string Oracle(TiledTilesetJson model, int firstGid = 1, int mapTileWidth = 24, int mapTileHeight = 16) =>
        Outcome(() => TiledMapImporter.ReadTilesetJson(
            new UTF8Encoding(false).GetString(TiledMapExporter.Serialize(model)), TilesetPath, firstGid, mapTileWidth, mapTileHeight));

    internal static string Built(TiledTilesetJson model, int firstGid = 1, int mapTileWidth = 24, int mapTileHeight = 16) =>
        Outcome(() => TiledTilesetReferenceBuilder.Build(model, TilesetPath, firstGid, mapTileWidth, mapTileHeight));

    /// <summary>The full content of a reference (all members, dictionaries and lists in enumeration order, warnings in order), or the exception.</summary>
    internal static string Outcome(Func<TiledTilesetReference> build)
    {
        try
        {
            return Describe(build());
        }
        catch (Exception exception)
        {
            return $"EXCEPTION {exception.GetType().FullName}: {exception.Message}";
        }
    }

    internal static string Describe(TiledTilesetReference reference)
    {
        var text = new StringBuilder();
        var inv = CultureInfo.InvariantCulture;
        text.Append(inv, $"firstgid={reference.FirstGid};name={reference.Name};image={reference.ImageFilePath};");
        text.Append(inv, $"tile={reference.TileWidth}x{reference.TileHeight};columns={reference.Columns};count={reference.TileCount};");
        text.Append(inv, $"imagesize={reference.ImageWidth}x{reference.ImageHeight};\n");
        foreach (var (tileId, collision) in reference.CollisionByTileId)
        {
            text.Append(inv, $"collision {tileId}: {collision.X} {collision.Y} {collision.Width} {collision.Height}\n");
        }

        foreach (var (tileId, properties) in reference.CustomPropertiesByTileId)
        {
            text.Append(inv, $"properties {tileId}:");
            foreach (var (name, value) in properties)
            {
                text.Append(inv, $" [{name}]=[{value}]");
            }

            text.Append('\n');
        }

        foreach (var (tileId, frames) in reference.AnimationsByTileId)
        {
            text.Append(inv, $"animation {tileId}:");
            foreach (var frame in frames)
            {
                text.Append(inv, $" {frame.TileId}/{frame.DurationMilliseconds}");
            }

            text.Append('\n');
        }

        foreach (var warning in reference.Warnings)
        {
            text.Append(inv, $"warning: {warning}\n");
        }

        return text.ToString();
    }

    private static TiledTilesetJson Tileset(
        List<TiledTileJson>? tiles = null, string name = "map_7_tileset", string image = "map_7_tileset.png",
        int columns = 16, int tileCount = 32, int imageWidth = 384, int imageHeight = 32, int tileWidth = 24, int tileHeight = 16) =>
        new()
        {
            Version = "1.10", TiledVersion = "1.10", Name = name, TileWidth = tileWidth, TileHeight = tileHeight, Columns = columns,
            TileCount = tileCount, Image = image, ImageWidth = imageWidth, ImageHeight = imageHeight, Tiles = tiles ?? [],
        };

    private static void AssertSame(TiledTilesetJson model, int firstGid = 1, int mapTileWidth = 24, int mapTileHeight = 16)
    {
        var expected = Oracle(model, firstGid, mapTileWidth, mapTileHeight);
        Assert.Equal(expected, Built(model, firstGid, mapTileWidth, mapTileHeight));
    }

    // ---- the builder against the engine's reader ----

    [Fact]
    public void A_plain_tileset_gives_the_same_reference_with_the_asked_first_gid()
    {
        var model = Tileset([new TiledTileJson { Id = 0 }, new TiledTileJson { Id = 1 }]);
        AssertSame(model);
        AssertSame(model, firstGid: 1);
        AssertSame(model, firstGid: 77);
        var reference = TiledTilesetReferenceBuilder.Build(model, TilesetPath, 77, 24, 16);
        Assert.Equal(77, reference.FirstGid);
        Assert.Equal("map_7_tileset", reference.Name);
        Assert.Equal(@"C:\virtual-input\Alundra.cue\data\tiled\map_7_tileset.png", reference.ImageFilePath);
        Assert.Empty(reference.CollisionByTileId);
        Assert.Empty(reference.CustomPropertiesByTileId);
        Assert.Empty(reference.AnimationsByTileId);
        Assert.Empty(reference.Warnings);
    }

    [Fact]
    public void Custom_properties_keep_each_value_as_the_engine_reads_it()
    {
        var model = Tileset(
        [
            new TiledTileJson
            {
                Id = 3,
                Properties =
                [
                    TiledProperty.Int("TileId", 4097), TiledProperty.Int("Palette", 0), TiledProperty.Int("Tile", -5),
                    TiledProperty.String("Text", "a b"), TiledProperty.String("Empty", ""), TiledProperty.String("Spaces", "  "),
                    TiledProperty.File("Path", "../map_7.json"),
                    new TiledProperty { Name = "Long", Type = "int", Value = 5_000_000_000L },
                    new TiledProperty { Name = "Bool", Type = "bool", Value = true },
                    new TiledProperty { Name = "Double", Type = "float", Value = 1.5 },
                    new TiledProperty { Name = "Whole", Type = "float", Value = 2.0 },
                    new TiledProperty { Name = "Null", Type = "string", Value = null! },
                    TiledProperty.Int("TileId", 4098), // a later duplicate name overwrites
                ],
            },
            new TiledTileJson { Id = 4, Properties = [TiledProperty.Int("", 1), TiledProperty.Int("  ", 2)] }, // blank names: no entry
            new TiledTileJson { Id = 9, Properties = [TiledProperty.Int("Only", 1)] },
            new TiledTileJson { Id = 3, Properties = [TiledProperty.Int("Again", 1)] }, // the same tile id again replaces the entry
        ]);
        AssertSame(model);

        var reference = TiledTilesetReferenceBuilder.Build(model, TilesetPath, 1, 24, 16);
        Assert.Equal(["3", "9"], reference.CustomPropertiesByTileId.Keys.Select(key => key.ToString()).ToArray());
        Assert.Equal(new Dictionary<string, string> { ["Again"] = "1" }, reference.CustomPropertiesByTileId[3]);
        var first = TiledTilesetReferenceBuilder.Build(
            Tileset([model.Tiles[0]]), TilesetPath, 1, 24, 16).CustomPropertiesByTileId[3];
        Assert.Equal("4098", first["TileId"]);
        Assert.Equal("5000000000", first["Long"]);
        Assert.Equal("True", first["Bool"]);
        Assert.Equal("1.5", first["Double"]);
        Assert.Equal("2", first["Whole"]);
        Assert.Equal("", first["Null"]);
    }

    [Fact]
    public void Animations_keep_valid_frames_and_warn_in_order_about_the_others()
    {
        var model = Tileset(
        [
            new TiledTileJson
            {
                Id = 10,
                Animation = [new TiledTileAnimationFrameJson { TileId = 10, Duration = 100 }, new TiledTileAnimationFrameJson { TileId = 11, Duration = 0 },
                    new TiledTileAnimationFrameJson { TileId = 12, Duration = 250 }],
            },
            new TiledTileJson { Id = 11, Animation = [new TiledTileAnimationFrameJson { TileId = 1, Duration = -4 }] }, // no frame left: no entry
            new TiledTileJson { Id = 12, Animation = [] },
            new TiledTileJson { Id = 13, Animation = null },
            new TiledTileJson { Id = 14, Animation = [new TiledTileAnimationFrameJson { TileId = 5, Duration = 16 }, new TiledTileAnimationFrameJson { TileId = 6, Duration = 0 }] },
        ]);
        AssertSame(model);

        var reference = TiledTilesetReferenceBuilder.Build(model, TilesetPath, 1, 24, 16);
        Assert.Equal([10, 14], reference.AnimationsByTileId.Keys.ToArray());
        Assert.Equal(
            [
                "Tile 10 has an animation frame with invalid duration; the frame was ignored.",
                "Tile 11 has an animation frame with invalid duration; the frame was ignored.",
                "Tile 14 has an animation frame with invalid duration; the frame was ignored.",
            ],
            reference.Warnings);
    }

    [Fact]
    public void The_model_has_no_tile_collision_so_the_collision_map_is_empty_like_the_serialized_tileset_gives()
    {
        var model = Tileset([new TiledTileJson { Id = 0, Properties = [TiledProperty.Int("TileId", 1)] }]);
        Assert.Empty(TiledTilesetReferenceBuilder.Build(model, TilesetPath, 1, 24, 16).CollisionByTileId);
        AssertSame(model);
        Assert.DoesNotContain("objectgroup", new UTF8Encoding(false).GetString(TiledMapExporter.Serialize(model)), StringComparison.Ordinal);
    }

    [Theory]
    [InlineData("map_7_tileset", "x.png", "map_7_tileset")]
    [InlineData("", "sub/dir/tiles_a.png", "tiles_a")]
    [InlineData("   ", "tiles_b.png", "tiles_b")]
    public void The_name_defaults_to_the_image_name_when_blank(string name, string image, string expectedName)
    {
        var model = Tileset(name: name, image: image);
        AssertSame(model);
        Assert.Equal(expectedName, TiledTilesetReferenceBuilder.Build(model, TilesetPath, 1, 24, 16).Name);
    }

    [Theory]
    [InlineData(0, 32, 384, 32)] // columns from the image width
    [InlineData(16, 0, 384, 32)] // tile count from the image size
    [InlineData(0, 0, 384, 32)] // both
    [InlineData(-3, -3, 385, 33)] // not positive: both, with integer division
    [InlineData(0, 32, 0, 0)] // no image width: still not positive
    [InlineData(16, 0, 384, 0)] // no image height: the tile count stays 0
    [InlineData(16, 32, 0, 0)] // given columns and count are kept without an image size
    public void Missing_columns_and_tile_count_fall_back_to_the_image_size_or_fail_the_same_way(int columns, int tileCount, int imageWidth, int imageHeight)
    {
        AssertSame(Tileset(columns: columns, tileCount: tileCount, imageWidth: imageWidth, imageHeight: imageHeight));
    }

    [Fact]
    public void Failures_throw_the_exceptions_the_engine_throws()
    {
        var mismatch = Tileset(tileWidth: 32);
        AssertSame(mismatch);
        Assert.StartsWith("EXCEPTION System.NotSupportedException: Tileset tile size 32x16 does not match map tile size 24x16.", Built(mismatch));

        var noImage = Tileset(image: " ");
        AssertSame(noImage);
        Assert.StartsWith("EXCEPTION System.IO.InvalidDataException: Tiled tileset requires property 'image'.", Built(noImage));

        var noColumns = Tileset(columns: 0, tileCount: 0, imageWidth: 0, imageHeight: 0);
        AssertSame(noColumns);
        Assert.StartsWith("EXCEPTION System.IO.InvalidDataException: Tiled tileset must define columns/tilecount or image width/height.", Built(noColumns));

        AssertSame(Tileset(), mapTileWidth: 16, mapTileHeight: 16);
    }

    // ---- the holder ----

    [Fact]
    public void The_holder_lists_the_maps_in_the_order_of_the_map_tmj_file_names_the_store_gave()
    {
        var png = new byte[] { 1 };
        var maps = new[] { 2, 10, 1, 100, 0, 482, 48 }.Select(id =>
            new TiledMapData(
                id, $"map_{id}_tileset.png", $"map_{id}_tileset.tsj", $"map_{id}.alundra.json", $"map_{id}.tmj",
                Tileset(), new AlundraTiledCompanionJson(), new TiledMapJson(), png)).ToList();
        var data = new TiledFamilyData(maps);

        Assert.Equal(7, data.Count);
        Assert.Equal([0, 1, 10, 100, 2, 48, 482], data.MapIndices.ToArray());
        Assert.Equal(
            data.MapIndices.ToArray(),
            maps.Select(map => map.MapFileName).OrderBy(name => name, StringComparer.OrdinalIgnoreCase)
                .Select(name => int.Parse(name.AsSpan(4, name.Length - 8), CultureInfo.InvariantCulture)).ToArray());
        Assert.True(data.Contains(482));
        Assert.False(data.Contains(3));
        Assert.True(data.TryGet(10, out var found));
        Assert.Equal("map_10.tmj", found.MapFileName);
        Assert.False(data.TryGet(3, out _));
    }

    // ---- the readers over the models ----

    [Fact]
    public void The_gid_map_reads_the_TileId_property_of_each_tile_and_the_first_gid_of_the_map()
    {
        var tileset = Tileset(
        [
            new TiledTileJson { Id = 0, Properties = [TiledProperty.Int("TileId", 4100), TiledProperty.Int("Palette", 1)] },
            new TiledTileJson { Id = 1, Properties = [TiledProperty.Int("Palette", 1)] },
            new TiledTileJson { Id = 2 },
            new TiledTileJson { Id = 5, Properties = [TiledProperty.Int("Palette", 1), TiledProperty.Int("TileId", 8195), TiledProperty.Int("TileId", 9)] },
        ]);
        var map = new TiledMapJson { Tilesets = [new TiledMapTilesetJson { FirstGid = 3, Source = "map_7_tileset.tsj" }] };

        var (gidByRawTileId, firstGid) = TileSetGidMapReader.Read(tileset, map);

        Assert.Equal(3, firstGid);
        Assert.Equal(new Dictionary<int, int> { [4100] = 3, [8195] = 8 }, new Dictionary<int, int>(gidByRawTileId));
        Assert.Equal(1, TileSetGidMapReader.Read(tileset, new TiledMapJson()).FirstGid);

        var bad = Tileset([new TiledTileJson { Id = 0, Properties = [TiledProperty.String("TileId", "x")] }]);
        Assert.Throws<InvalidDataException>(() => TileSetGidMapReader.Read(bad, map));
    }

    [Fact]
    public void The_cell_metadata_reads_the_companion_cells_in_order()
    {
        var companion = new AlundraTiledCompanionJson
        {
            MapIndex = 7, Width = 2, Height = 1,
            Cells =
            [
                new AlundraCellJson { Index = 0, Walkability = 1, GroundProperty = 2, Slope = 3, Height = 4, WallTilesOffset = -5, TileId = 6, Palette = 7, Tile = 8, Flags = 9 },
                new AlundraCellJson { Index = 1, Walkability = 255, GroundProperty = 0, Slope = 0, Height = 200, WallTilesOffset = 30000, TileId = 65535, Palette = -1, Tile = -2, Flags = 2_000_000_000 },
            ],
        };

        Assert.Equal((2, 1), CellMetadataReader.ReadMapSize(companion));

        var gameMap = NativeMapFamilyTests.MapWithTiles(
            new AlundraEngine.DatasBin.MapTile(),
            new AlundraEngine.DatasBin.MapTile { WallTiles = new AlundraEngine.DatasBin.WallTiles { Offset = -1, Count = 2, Tiles = [5, 6] } }); // T7.1b: read from the object
        var document = CellMetadataReader.Read(companion, gameMap, 7);

        Assert.Equal(7, document.MapIndex);
        Assert.Equal(2, document.CellCount);
        Assert.Equal([1, 255], document.Walkability);
        Assert.Equal([2, 0], document.GroundProperty);
        Assert.Equal([3, 0], document.Slope);
        Assert.Equal([4, 200], document.Height);
        Assert.Equal([6, 65535], document.TileId);
        Assert.Equal([7, -1], document.Palette);
        Assert.Equal([8, -2], document.Tile);
        Assert.Equal([9, 2_000_000_000], document.Flags);
        Assert.Equal([-5, 30000], document.WallTilesOffset);
        var stack = Assert.Single(document.WallTiles);
        Assert.Equal("1", stack.Key);
        Assert.Equal(-1, stack.Value.Offset);
        Assert.Equal([5, 6], stack.Value.Tiles);
    }
}
