using AlundraCasaEngineProjectConverter.Readers;
using AlundraCasaEngineProjectConverter.Writers;
using CasaEngine.EditorServices;
using CasaEngine.Engine.Environment;
using CasaEngine.Framework.Assets;
using CasaEngine.Framework.Scene.Entities;
using CasaEngine.Framework.Scene.Entities.Components;
using Microsoft.Xna.Framework;
using Newtonsoft.Json.Linq;
using Xunit;
using World = CasaEngine.Framework.Scene.World.World;

namespace AlundraCasaEngineProjectConverter.Tests;

public class WorldWriterTests
{
    // Minimal 8-byte PNG signature: enough for the importer's file-copy pipeline, which does not
    // decode image content. Not related to any Alundra asset.
    private static readonly byte[] FakePngBytes = { 137, 80, 78, 71, 13, 10, 26, 10 };

    private const int NewGameMapIndex = 389;

    // Stands in for the real Alundra.gameMode id (written by PlayerSetupWriter, Phase 6): these
    // tests exercise WorldWriter in isolation, so a fixed placeholder is enough to assert the value
    // makes it into player_startup_settings_asset_id unchanged.
    private static readonly Guid TestGameModeAssetId = Ids.For("test:gameMode");

    [Theory]
    // The documented New Game spawn: docs/demarrage-nouvelle-partie.md section 2.1 gives tile
    // (33, 59, 0) -> pixels (804, 952). E3.a (docs/plan-e3-collisions.md, decision E3-1): the spawn's
    // world position is now the LOGICAL pose - Y is the un-flipped depth (952, not -952), and Z is
    // the elevation in pixels rather than always 0.
    [InlineData(33, 59, 0, 804, 952, 804f, 952f, 0f)]
    [InlineData(33, 59, 2, 804, 952, 804f, 952f, 32f)]
    [InlineData(0, 0, 0, 12, 8, 12f, 8f, 0f)]
    public void ResolveTileCentreSpawn_ConvertsTileCoordinatesToTheCasaEngineLogicalFrame(
        int tileX, int tileY, int tileZ, int expectedPixelX, int expectedPixelY,
        float expectedWorldX, float expectedWorldY, float expectedWorldZ)
    {
        var spawn = WorldWriter.ResolveTileCentreSpawn(tileX, tileY, tileZ);

        Assert.Equal(expectedPixelX, spawn.PixelX);
        Assert.Equal(expectedPixelY, spawn.PixelY);
        Assert.Equal(expectedWorldX, spawn.WorldX);
        Assert.Equal(expectedWorldY, spawn.WorldY);
        Assert.Equal(expectedWorldZ, spawn.WorldZ);
    }

    [Fact]
    public void ConvertWorlds_WritesAWorldThatRoundTripsThroughTheEngine()
    {
        var inputDirectory = CreateTempDirectory();
        var outputDirectory = CreateTempDirectory();
        var previousProjectPath = EngineEnvironment.ProjectPath;

        try
        {
            WriteMapFixture(inputDirectory, NewGameMapIndex);
            var mapLocations = new Dictionary<int, MapLocation>
            {
                [NewGameMapIndex] = new MapLocation("The Klark", "Ship Klark (beginning)-389"),
            };

            EngineEnvironment.ProjectPath = outputDirectory;
            EditorAssetCatalogService.Clear();

            var report = new ConversionReport();
            ProjectWriter.CreateEmptyProject(outputDirectory, report);
            TileMapWriter.ConvertMaps(inputDirectory, outputDirectory, mapFilter: null, mapLocations, report);

            // Narrowed run: the global invariants (483 worlds, 9 631 enabled entities, ...) only
            // hold for the whole data-extracted corpus, so WorldWriter skips them when --maps is
            // given, which is exactly what a fixture is.
            WorldWriter.ConvertWorlds(
                inputDirectory, outputDirectory, mapFilter: new[] { NewGameMapIndex }, mapLocations,
                TestGameModeAssetId, report);

            Assert.Empty(report.Errors);
            Assert.Equal(1, report.Counters["Worlds"]);
            Assert.Equal(1, report.Counters["Worlds.PlayerStartFromSaveData"]);
            Assert.False(report.Counters.ContainsKey("Worlds.PlayerStartPlaceholders"));

            var worldRelativePath = Path.Combine(
                "Maps", "The Klark", "Ship Klark (beginning)-389", "Ship Klark (beginning)-389.world");
            var worldFullPath = Path.Combine(outputDirectory, worldRelativePath);
            Assert.True(File.Exists(worldFullPath));

            // world-index.json points at exactly the file that was written, and at the same string
            // the asset catalog registered (GameManager resolves a world name by ordinal lookup on
            // that string).
            var index = JObject.Parse(
                File.ReadAllText(Path.Combine(outputDirectory, "Maps", "world-index.json")));
            Assert.Equal(worldRelativePath, (string?)index["389"]);

            var worldAssetInfo = Assert.Single(
                EditorAssetCatalogService.AssetInfos, assetInfo => assetInfo.FileName == worldRelativePath);
            Assert.Equal("Ship Klark (beginning)-389", worldAssetInfo.Name);

            // FirstWorldLoaded is derived, not hard-coded: it must be the path just produced.
            var projectSettings = JObject.Parse(File.ReadAllText(Path.Combine(outputDirectory, "AlundraGame.json")));
            Assert.Equal(worldRelativePath, (string?)projectSettings["FirstWorldLoaded"]);

            // Round-trip through the engine's own loaders. World.Load parses the document
            // headlessly; the entities inside an entity_reference are normally materialised by
            // AssetContentManager (which needs a running CasaEngineGame), so they are loaded here
            // with Entity.Load directly - that is the same code path, minus the asset manager.
            var worldDocument = JObject.Parse(File.ReadAllText(worldFullPath));
            var world = new World();
            world.Load(worldDocument);
            Assert.Equal(worldAssetInfo.Id, world.Id);
            Assert.Equal(TestGameModeAssetId, world.PlayerStartupSettingsAssetId);
            // The engine creates the world proxy by the FULL name from the gameplay assembly (ADR-0075): a
            // simple name here would stop the game at the first world load.
            Assert.Equal("Alundra.Maps.WorldProxy", (string?)worldDocument["script_class_name"]);
            Assert.Equal("Alundra.Maps.WorldProxy", world.GameplayProxyClassName);

            var entityNodes = (JArray)worldDocument["entity_references"]!;
            Assert.Equal(3, entityNodes.Count);

            // The camera is a reference to the single shared asset, and it comes first:
            // DefaultRuntimeViewBootstrapper keeps the first entity carrying a CameraComponent.
            var cameraAssetInfo = Assert.Single(
                EditorAssetCatalogService.AssetInfos,
                assetInfo => assetInfo.FileName == Path.Combine("Entities", "AlundraCamera.entity"));
            var cameraReferenceNode = (JObject)entityNodes[0];
            Assert.Equal(cameraAssetInfo.Id.ToString(), (string?)cameraReferenceNode["asset_id"]);
            Assert.Equal("camera", (string?)cameraReferenceNode["name"]);
            Assert.Null(cameraReferenceNode["entity"]);
            Assert.NotNull(cameraReferenceNode["initial_local_transform"]);

            // The engine reads the reference back the way it was written.
            var entityReference = new EntityReference();
            entityReference.Load(cameraReferenceNode);
            Assert.Equal(cameraAssetInfo.Id, entityReference.AssetId);
            Assert.Equal("camera", entityReference.Name);
            Assert.Equal(Vector3.One, entityReference.InitialLocalTransform.Scale);

            var tileMapEntity = LoadEntity(entityNodes, "tileMap");
            var tileMapComponent = Assert.IsType<TileMapComponent>(tileMapEntity.RootComponent);

            var tileMapDocument = JObject.Parse(File.ReadAllText(
                Path.Combine(
                    outputDirectory,
                    "Maps", "The Klark", "Ship Klark (beginning)-389", "tilemap",
                    "Ship Klark (beginning)-389.tileMap")));
            Assert.Equal(Guid.Parse((string)tileMapDocument["id"]!), tileMapComponent.TileMapDataAssetId);
            Assert.NotEqual(Guid.Empty, tileMapComponent.TileMapDataAssetId);

            var playerStartEntity = LoadEntity(entityNodes, "PlayerStart");
            var playerStartComponent = Assert.IsType<PlayerStartComponent>(playerStartEntity.RootComponent);
            // Logical pose (E3.a, decision E3-1): Y is the un-flipped depth, not the render Y this
            // used to emit.
            Assert.Equal(804f, playerStartComponent.LocalPosition.X);
            Assert.Equal(952f, playerStartComponent.LocalPosition.Y);
            Assert.Equal(0f, playerStartComponent.LocalPosition.Z);
        }
        finally
        {
            EditorAssetCatalogService.Clear();
            EngineEnvironment.ProjectPath = previousProjectPath;
            Directory.Delete(inputDirectory, recursive: true);
            Directory.Delete(outputDirectory, recursive: true);
        }
    }

    [Fact]
    public void ConvertWorlds_ForAMapWithoutAKnownSpawn_PlacesThePlayerStartAtTheMapCentreAndSaysSo()
    {
        var inputDirectory = CreateTempDirectory();
        var outputDirectory = CreateTempDirectory();
        var previousProjectPath = EngineEnvironment.ProjectPath;

        try
        {
            WriteMapFixture(inputDirectory, mapIndex: 4);
            var mapLocations = new Dictionary<int, MapLocation> { [4] = new MapLocation("TestZone", "Test Map-4") };

            EngineEnvironment.ProjectPath = outputDirectory;
            EditorAssetCatalogService.Clear();

            var report = new ConversionReport();
            ProjectWriter.CreateEmptyProject(outputDirectory, report);
            TileMapWriter.ConvertMaps(inputDirectory, outputDirectory, mapFilter: null, mapLocations, report);
            WorldWriter.ConvertWorlds(
                inputDirectory, outputDirectory, mapFilter: new[] { 4 }, mapLocations, TestGameModeAssetId, report);

            Assert.Empty(report.Errors);
            Assert.Equal(1, report.Counters["Worlds.PlayerStartPlaceholders"]);

            // The invariant counters count source objects, not written entities: enabled entities
            // only, portals with a real DestMapId only, non-null records only.
            Assert.Equal(3, report.Counters["Worlds.Entities"]);
            Assert.Equal(2, report.Counters["Worlds.EntitiesEnabled"]);
            Assert.Equal(2, report.Counters["Worlds.Portals"]);
            Assert.Equal(1, report.Counters["Worlds.MapEvents"]);

            // The fixture map is 2 x 2 tiles of 24 x 16 px, so its centre is (24, 16) in the logical
            // (un-flipped) frame (E3.a, decision E3-1).
            var worldDocument = JObject.Parse(
                File.ReadAllText(Path.Combine(outputDirectory, "Maps", "TestZone", "Test Map-4", "Test Map-4.world")));
            var playerStartEntity = LoadEntity((JArray)worldDocument["entity_references"]!, "PlayerStart");
            Assert.Equal(24f, playerStartEntity.RootComponent!.LocalPosition.X);
            Assert.Equal(16f, playerStartEntity.RootComponent.LocalPosition.Y);

            // Map 389 was not converted, so the project must stay pointed at nothing rather than at
            // a world that does not exist.
            var projectSettings = JObject.Parse(File.ReadAllText(Path.Combine(outputDirectory, "AlundraGame.json")));
            Assert.Equal(string.Empty, (string?)projectSettings["FirstWorldLoaded"]);
            Assert.Contains(report.Warnings, warning => warning.Contains("FirstWorldLoaded is left empty", StringComparison.Ordinal));
        }
        finally
        {
            EditorAssetCatalogService.Clear();
            EngineEnvironment.ProjectPath = previousProjectPath;
            Directory.Delete(inputDirectory, recursive: true);
            Directory.Delete(outputDirectory, recursive: true);
        }
    }

    /// <summary>
    /// The shared camera asset. Its values are the pixel-perfect checklist of
    /// CasaEngineMonogame/docs/engine/rendering-2d-3d-spaces.md: Camera2dComponent, integer Zoom,
    /// PixelSnap on - and a view centred on an Alundra map, which is the same point for all
    /// 483 of them (52 x 60 tiles of 24 x 16 px).
    /// </summary>
    [Fact]
    public void ConvertWorlds_WritesOneSharedCamera2dEntityForEveryWorld()
    {
        var inputDirectory = CreateTempDirectory();
        var outputDirectory = CreateTempDirectory();
        var previousProjectPath = EngineEnvironment.ProjectPath;

        try
        {
            WriteMapFixture(inputDirectory, NewGameMapIndex);
            WriteMapFixture(inputDirectory, mapIndex: 4);
            var mapLocations = new Dictionary<int, MapLocation>
            {
                [NewGameMapIndex] = new MapLocation("The Klark", "Ship Klark (beginning)-389"),
                [4] = new MapLocation("TestZone", "Test Map-4"),
            };

            EngineEnvironment.ProjectPath = outputDirectory;
            EditorAssetCatalogService.Clear();

            var report = new ConversionReport();
            ProjectWriter.CreateEmptyProject(outputDirectory, report);
            TileMapWriter.ConvertMaps(inputDirectory, outputDirectory, mapFilter: null, mapLocations, report);
            WorldWriter.ConvertWorlds(
                inputDirectory, outputDirectory, mapFilter: new[] { NewGameMapIndex, 4 }, mapLocations,
                TestGameModeAssetId, report);

            Assert.Empty(report.Errors);
            Assert.Equal(2, report.Counters["Worlds"]);
            // One asset for two worlds - that is the whole point.
            Assert.Equal(1, report.Counters["Worlds.SharedCameras"]);

            var cameraRelativePath = Path.Combine("Entities", "AlundraCamera.entity");
            var cameraFullPath = Path.Combine(outputDirectory, cameraRelativePath);
            Assert.True(File.Exists(cameraFullPath));

            var cameraAssetInfo = Assert.Single(
                EditorAssetCatalogService.AssetInfos, assetInfo => assetInfo.FileName == cameraRelativePath);
            Assert.Equal("AlundraCamera", cameraAssetInfo.Name);

            var cameraDocument = JObject.Parse(File.ReadAllText(cameraFullPath));
            Assert.Equal(cameraAssetInfo.Id.ToString(), (string?)cameraDocument["id"]);
            var componentDocument = Assert.IsType<JObject>(cameraDocument["root_component"]);
            Assert.Equal("Camera2dComponent", (string?)componentDocument["type"]);
            Assert.False(componentDocument.ContainsKey("target"));
            Assert.False(componentDocument.ContainsKey("coordinates"));

            // Loaded through the engine, not just read as JSON: the point is that Camera2dComponent
            // gets its framing back, which the component this replaced could not do.
            var cameraEntity = new Entity();
            cameraEntity.Load(cameraDocument);
            var camera = Assert.IsType<Camera2dComponent>(cameraEntity.RootComponent);
            Assert.Equal(new Vector3(624f, -480f, 500f), Matrix.Invert(camera.ViewMatrix).Translation);
            Assert.Equal(AlundraDisplay.CameraZoom, camera.Zoom);
            Assert.True(camera.PixelSnap);

            // Both worlds point at that one asset, and both point at it first.
            var assets = new AssetContentManager { RootDirectory = outputDirectory };
            assets.RegisterAssetLoader(typeof(Entity), new AssetLoader<Entity>());
            foreach (var worldRelativePath in new[]
                     {
                         Path.Combine("Maps", "The Klark", "Ship Klark (beginning)-389", "Ship Klark (beginning)-389.world"),
                         Path.Combine("Maps", "TestZone", "Test Map-4", "Test Map-4.world"),
                     })
            {
                var worldDocument = JObject.Parse(File.ReadAllText(Path.Combine(outputDirectory, worldRelativePath)));
                var firstReference = (JObject)((JArray)worldDocument["entity_references"]!)[0];
                Assert.Equal(cameraAssetInfo.Id.ToString(), (string?)firstReference["asset_id"]);
                Assert.Equal("camera", (string?)firstReference["name"]);

                var reference = new EntityReference();
                reference.Load(firstReference);
                reference.Load(assets);
                var instance = Assert.IsType<Camera2dComponent>(reference.Entity.RootComponent);
                Assert.Equal(new Vector3(624f, -480f, 500f), Matrix.Invert(instance.ViewMatrix).Translation);
            }
        }
        finally
        {
            EditorAssetCatalogService.Clear();
            EngineEnvironment.ProjectPath = previousProjectPath;
            Directory.Delete(inputDirectory, recursive: true);
            Directory.Delete(outputDirectory, recursive: true);
        }
    }

    /// <summary>
    /// The regression guard for the framing bug: the visible world area is window / Zoom, and those
    /// two values are written by two different phases into two different files. Reading them back
    /// from the files the game actually consumes - not from AlundraDisplay, which would only test
    /// that a constant equals itself - is what catches them drifting apart. Before this, the window
    /// kept the engine's 1024x768 default while Zoom stayed at 1, and the game showed 1024x768 world
    /// pixels instead of Alundra's 320x240: ten times too much map on screen.
    /// </summary>
    [Fact]
    public void ProjectWindowAndCameraZoom_TogetherFrameTheNativeAlundraScreen()
    {
        var inputDirectory = CreateTempDirectory();
        var outputDirectory = CreateTempDirectory();
        var previousProjectPath = EngineEnvironment.ProjectPath;

        try
        {
            WriteMapFixture(inputDirectory, mapIndex: 4);
            var mapLocations = new Dictionary<int, MapLocation>
            {
                [4] = new MapLocation("TestZone", "Test Map-4"),
            };

            EngineEnvironment.ProjectPath = outputDirectory;
            EditorAssetCatalogService.Clear();

            var report = new ConversionReport();
            ProjectWriter.CreateEmptyProject(outputDirectory, report);
            TileMapWriter.ConvertMaps(inputDirectory, outputDirectory, mapFilter: null, mapLocations, report);
            WorldWriter.ConvertWorlds(
                inputDirectory, outputDirectory, new[] { 4 }, mapLocations, TestGameModeAssetId, report);

            var projectDocument = JObject.Parse(
                File.ReadAllText(Path.Combine(outputDirectory, "AlundraGame.json")));
            var windowWidth = (int)projectDocument["DebugWidth"]!;
            var windowHeight = (int)projectDocument["DebugHeight"]!;

            var cameraEntity = new Entity();
            cameraEntity.Load(JObject.Parse(
                File.ReadAllText(Path.Combine(outputDirectory, "Entities", "AlundraCamera.entity"))));
            var camera = Assert.IsType<Camera2dComponent>(cameraEntity.RootComponent);
            var zoom = camera.Zoom;

            // The 320 x 240 screen of the original binary (ALUN_CD.EXE sets the draw and display environments
            // to 0x140 x 0xF0; the decompilation's 236 was wrong, E19.s).
            Assert.Equal(320f, windowWidth / zoom);
            Assert.Equal(240f, windowHeight / zoom);

            // An integer zoom is what makes one tileset texel cover a whole number of screen pixels;
            // the engine's pixel-perfect checklist requires it.
            Assert.Equal(MathF.Round(zoom), zoom);

            var viewProjection = camera.ViewMatrix * camera.ProjectionMatrix;
            foreach (var z in new[] { 0f, 0.3f })
            {
                var centre = Vector3.Transform(new Vector3(624f, -480f, z), viewProjection);
                var topLeft = Vector3.Transform(new Vector3(464f, -360f, z), viewProjection);
                Assert.Equal(0f, centre.X, precision: 5);
                Assert.Equal(0f, centre.Y, precision: 5);
                Assert.Equal(-1f, topLeft.X, precision: 5);
                Assert.Equal(1f, topLeft.Y, precision: 5);
                Assert.InRange(centre.Z, 0f, 1f);
            }
        }
        finally
        {
            EditorAssetCatalogService.Clear();
            EngineEnvironment.ProjectPath = previousProjectPath;
            Directory.Delete(inputDirectory, recursive: true);
            Directory.Delete(outputDirectory, recursive: true);
        }
    }

    [Fact]
    public void ConvertWorlds_WithoutTileMapAsset_WarnsAndSkips()
    {
        var inputDirectory = CreateTempDirectory();
        var outputDirectory = CreateTempDirectory();
        var previousProjectPath = EngineEnvironment.ProjectPath;

        try
        {
            WriteMapFixture(inputDirectory, mapIndex: 4);

            EngineEnvironment.ProjectPath = outputDirectory;
            EditorAssetCatalogService.Clear();

            var report = new ConversionReport();
            ProjectWriter.CreateEmptyProject(outputDirectory, report);

            // Phase 1 intentionally not run: no .tileMap asset exists yet.
            WorldWriter.ConvertWorlds(
                inputDirectory, outputDirectory, mapFilter: new[] { 4 }, new Dictionary<int, MapLocation>(),
                TestGameModeAssetId, report);

            Assert.Empty(report.Errors);
            Assert.False(report.Counters.ContainsKey("Worlds"));
            Assert.Contains(report.Warnings, warning => warning.Contains("no world written", StringComparison.Ordinal));
        }
        finally
        {
            EditorAssetCatalogService.Clear();
            EngineEnvironment.ProjectPath = previousProjectPath;
            Directory.Delete(inputDirectory, recursive: true);
            Directory.Delete(outputDirectory, recursive: true);
        }
    }

    /// <summary>
    /// T3 bis of docs/plan-e11c-musique.md, slice C1: <c>Maps/music-index.json</c> is written next to
    /// <c>world-index.json</c> (D-C-2, item 1), carries all 483 entries of <c>MapMusicIndex.csv</c>
    /// (independent of the narrowed <c>--maps</c> filter this fixture uses - see
    /// <see cref="WorldWriter.WriteMusicIndex"/>'s own doc for why), and map 389's own entry is 25
    /// (fact 1.1).
    /// </summary>
    [Fact]
    public void ConvertWorlds_WritesMusicIndex_AllEntries_Map389Is25()
    {
        var inputDirectory = CreateTempDirectory();
        var outputDirectory = CreateTempDirectory();
        var previousProjectPath = EngineEnvironment.ProjectPath;

        try
        {
            WriteMapFixture(inputDirectory, NewGameMapIndex);
            var mapLocations = new Dictionary<int, MapLocation>
            {
                [NewGameMapIndex] = new MapLocation("The Klark", "Ship Klark (beginning)-389"),
            };

            EngineEnvironment.ProjectPath = outputDirectory;
            EditorAssetCatalogService.Clear();

            var report = new ConversionReport();
            ProjectWriter.CreateEmptyProject(outputDirectory, report);
            TileMapWriter.ConvertMaps(inputDirectory, outputDirectory, mapFilter: null, mapLocations, report);
            WorldWriter.ConvertWorlds(
                inputDirectory, outputDirectory, mapFilter: new[] { NewGameMapIndex }, mapLocations,
                TestGameModeAssetId, report);

            Assert.Empty(report.Errors);

            var musicIndexPath = Path.Combine(outputDirectory, "Maps", "music-index.json");
            Assert.True(File.Exists(musicIndexPath));

            var musicIndex = JObject.Parse(File.ReadAllText(musicIndexPath));
            Assert.Equal(483, musicIndex.Properties().Count());
            Assert.Equal(25, (int)musicIndex["389"]!);
        }
        finally
        {
            EditorAssetCatalogService.Clear();
            EngineEnvironment.ProjectPath = previousProjectPath;
            Directory.Delete(inputDirectory, recursive: true);
            Directory.Delete(outputDirectory, recursive: true);
        }
    }

    /// <summary>
    /// B3 of docs/plan-e11b-opcodes-audio.md, D-B-7: <c>Maps/sound-group-index.json</c> is written next
    /// to <c>music-index.json</c>, carries all 483 entries of <c>MapSoundGroupIndex.csv</c> (independent
    /// of the narrowed <c>--maps</c> filter this fixture uses - same "whole table" behaviour as
    /// <see cref="ConvertWorlds_WritesMusicIndex_AllEntries_Map389Is25"/> above, see
    /// <see cref="WorldWriter.WriteSoundGroupIndex"/>'s own doc for why), and map 389's own entry is 56
    /// (measured off the decompiled <c>VabIndexByMapId</c>, <c>SoundBin.cs:2335</c>).
    /// </summary>
    [Fact]
    public void ConvertWorlds_WritesSoundGroupIndex_AllEntries_Map389Is56()
    {
        var inputDirectory = CreateTempDirectory();
        var outputDirectory = CreateTempDirectory();
        var previousProjectPath = EngineEnvironment.ProjectPath;

        try
        {
            WriteMapFixture(inputDirectory, NewGameMapIndex);
            var mapLocations = new Dictionary<int, MapLocation>
            {
                [NewGameMapIndex] = new MapLocation("The Klark", "Ship Klark (beginning)-389"),
            };

            EngineEnvironment.ProjectPath = outputDirectory;
            EditorAssetCatalogService.Clear();

            var report = new ConversionReport();
            ProjectWriter.CreateEmptyProject(outputDirectory, report);
            TileMapWriter.ConvertMaps(inputDirectory, outputDirectory, mapFilter: null, mapLocations, report);
            WorldWriter.ConvertWorlds(
                inputDirectory, outputDirectory, mapFilter: new[] { NewGameMapIndex }, mapLocations,
                TestGameModeAssetId, report);

            Assert.Empty(report.Errors);

            var soundGroupIndexPath = Path.Combine(outputDirectory, "Maps", "sound-group-index.json");
            Assert.True(File.Exists(soundGroupIndexPath));

            var soundGroupIndex = JObject.Parse(File.ReadAllText(soundGroupIndexPath));
            Assert.Equal(483, soundGroupIndex.Properties().Count());
            Assert.Equal(56, (int)soundGroupIndex["389"]!);
        }
        finally
        {
            EditorAssetCatalogService.Clear();
            EngineEnvironment.ProjectPath = previousProjectPath;
            Directory.Delete(inputDirectory, recursive: true);
            Directory.Delete(outputDirectory, recursive: true);
        }
    }

    private static Entity LoadEntity(JArray entityReferenceNodes, string entityName)
    {
        foreach (var entityReferenceNode in entityReferenceNodes)
        {
            // References to a separate .entity asset carry no inline entity - see
            // EntityReference.Load - so only the inlined ones can be materialised from the world.
            if (entityReferenceNode["entity"] is not JObject entityNode)
            {
                continue;
            }

            if ((string?)entityNode["name"] != entityName)
            {
                continue;
            }

            var entity = new Entity();
            entity.Load(entityNode);
            return entity;
        }

        Assert.Fail($"No entity named '{entityName}' in the world.");
        return null!;
    }

    private static void WriteMapFixture(string inputDirectory, int mapIndex)
    {
        var tiledDirectory = Path.Combine(inputDirectory, "data", "tiled");
        var dataDirectory = Path.Combine(inputDirectory, "data");
        Directory.CreateDirectory(tiledDirectory);

        var baseName = $"map_{mapIndex}";
        File.WriteAllBytes(Path.Combine(tiledDirectory, $"{baseName}_tileset.png"), FakePngBytes);

        File.WriteAllText(
            Path.Combine(tiledDirectory, $"{baseName}_tileset.tsj"),
            """
            {
                "type": "tileset",
                "name": "tileset",
                "tilewidth": 24,
                "tileheight": 16,
                "tilecount": 2,
                "columns": 2,
                "image": "map_INDEX_tileset.png",
                "imagewidth": 48,
                "imageheight": 16
            }
            """.Replace("INDEX", mapIndex.ToString()));

        File.WriteAllText(
            Path.Combine(tiledDirectory, $"{baseName}.tmj"),
            """
            {
                "type": "map",
                "orientation": "orthogonal",
                "infinite": false,
                "width": 2,
                "height": 2,
                "tilewidth": 24,
                "tileheight": 16,
                "tilesets": [ { "firstgid": 1, "source": "map_INDEX_tileset.tsj" } ],
                "layers": [
                    {
                        "type": "tilelayer",
                        "name": "Render_0",
                        "width": 2,
                        "height": 2,
                        "data": [1, 2, 1, 1]
                    }
                ]
            }
            """.Replace("INDEX", mapIndex.ToString()));

        // Two enabled entities out of three records, two real portals out of three slots, one map
        // event: enough to prove the counters filter on IsEnabled / DestMapId / null.
        File.WriteAllText(
            Path.Combine(dataDirectory, $"{baseName}.json"),
            """
            {
                "Info": {
                    "Portals": [
                        { "X1": 5, "Y1": 6, "X2": 6, "Y2": 6, "DestMapId": 3, "DestTileX": 5, "DestTileY": 59, "ZLevel": 0, "Flags": 20482 },
                        { "X1": 0, "Y1": 0, "X2": 0, "Y2": 0, "DestMapId": 7, "DestTileX": 0, "DestTileY": 0, "ZLevel": 0, "Flags": 0 },
                        { "X1": 0, "Y1": 0, "X2": 0, "Y2": 0, "DestMapId": 0, "DestTileX": 0, "DestTileY": 0, "ZLevel": 0, "Flags": 0 }
                    ]
                },
                "Map": { "MapTiles": [] },
                "SpriteInfo": {
                    "Entities": {
                        "Entities": [
                            { "IsEnabled": 1, "SpriteTableIndex": 205, "XPos": 8, "YPos": 36, "Height": 10 },
                            { "IsEnabled": 1, "SpriteTableIndex": 12, "XPos": 4, "YPos": 4, "Height": 0 },
                            { "IsEnabled": 0, "SpriteTableIndex": 13, "XPos": 6, "YPos": 6, "Height": 0 },
                            null
                        ]
                    },
                    "MapEvents": {
                        "Records": [
                            { "X1": 0, "Y1": 0, "X2": 51, "Y2": 59, "EventCodesBIndex": 129, "Ub1": 0, "Ub2": 0, "Ub3": 0 },
                            null
                        ]
                    }
                }
            }
            """);
    }

    private static string CreateTempDirectory()
    {
        var directory = Path.Combine(Path.GetTempPath(), "AlundraCasaEngineConverterTests", Guid.NewGuid().ToString("N"));
        Directory.CreateDirectory(directory);
        return directory;
    }
}
