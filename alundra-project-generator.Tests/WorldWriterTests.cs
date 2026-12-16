using AlundraCasaEngineProjectConverter;
using AlundraCasaEngineProjectConverter.Readers;
using AlundraCasaEngineProjectConverter.Writers;
using AlundraEngine.DatasBin;
using CasaEngine.EditorServices;
using CasaEngine.Engine.Environment;
using CasaEngine.Framework.Assets;
using CasaEngine.Framework.Assets.TileMap;
using CasaEngine.Framework.Scene.Entities;
using CasaEngine.Framework.Scene.Entities.Components;
using CasaEngine.Framework.Scene.World;
using Microsoft.Xna.Framework;
using Newtonsoft.Json.Linq;
using Xunit;

namespace AlundraProjectGenerator.Tests;

public sealed class WorldWriterTests
{
    [Fact]
    public void ConvertWorlds_LoadsTheSharedCameraAtTheMapCentreFromTheFirstWorld()
    {
        var directory = Directory.CreateTempSubdirectory();
        var previousProjectPath = EngineEnvironment.ProjectPath;
        try
        {
            const int mapId = 389;
            var location = new MapLocation("Test Zone", "Test Map-389");
            var report = new ConversionReport();
            EngineEnvironment.ProjectPath = directory.FullName;
            EditorAssetCatalogService.Clear();
            ProjectWriter.CreateEmptyProject(directory.FullName, report);
            Directory.CreateDirectory(Path.Combine(directory.FullName, location.TileMapDirectory));
            var tileMap = new TileMapData { MapSize = new(52, 60), TileSetDataAssetId = Guid.NewGuid() };
            EditorAssetWriterService.SaveAsset(location.TileMapRelativePath, tileMap);

            var map = NativeMapFamilyTests.Uninitialized<GameMap>();
            var sheet = SpriteSheetSource.FromBytes([]);
            var sprites = new SpriteFamilyData(map, sheet, null,
                new Dictionary<int, MapSpriteData> { [mapId] = new(mapId, map, sheet, null) });
            WorldWriter.ConvertWorlds(sprites, directory.FullName, [mapId],
                new Dictionary<int, MapLocation> { [mapId] = location }, Guid.NewGuid(), report);
            Assert.Empty(report.Errors);

            var project = ReadDocument(directory.FullName, "AlundraGame.json");
            var firstWorld = Assert.IsType<JValue>(project["FirstWorldLoaded"]).Value<string>()!;
            var assets = new AssetContentManager { RootDirectory = directory.FullName };
            AssetLoaderRegistry.RegisterLoaders(assets);
            var world = assets.LoadFromFile<World>(firstWorld);
            Assert.Equal("Alundra.Maps.WorldProxy", world.GameplayProxyClassName);

            var worldDocument = ReadDocument(directory.FullName, firstWorld);
            var reference = new EntityReference();
            reference.Load(Assert.IsType<JObject>(worldDocument["entity_references"]![0]));
            Assert.Equal(Ids.For("entity:camera"), reference.AssetId);
            reference.Load(assets);
            Assert.Equal("camera", reference.Entity.Name);
            var camera = Assert.IsType<Camera2dComponent>(reference.Entity.RootComponent);

            var cameraDocument = ReadDocument(directory.FullName, Path.Combine("Entities", "AlundraCamera.entity"));
            var component = Assert.IsType<JObject>(cameraDocument["root_component"]);
            Assert.Equal(Ids.For("entity:camera:component"), (Guid)component["id"]!);
            Assert.False(component.ContainsKey("target"));
            Assert.False(component.ContainsKey("coordinates"));
            var cameraAsset = Assert.IsType<Camera2dComponent>(assets.LoadCopy<Entity>(reference.AssetId).RootComponent);
            Assert.Equal(new Vector3(624f, -480f, 500f), Matrix.Invert(cameraAsset.ViewMatrix).Translation);
            Assert.Equal(new Vector3(624f, -480f, 500f), Matrix.Invert(camera.ViewMatrix).Translation);
            Assert.True(camera.PixelSnap);

            var viewProjection = camera.ViewMatrix * camera.ProjectionMatrix;
            var topLeft = Vector3.Transform(new Vector3(464f, -360f, 0.3f), viewProjection);
            Assert.Equal(-1f, topLeft.X, precision: 5);
            Assert.Equal(1f, topLeft.Y, precision: 5);
            Assert.InRange(topLeft.Z, 0f, 1f);
        }
        finally
        {
            EditorAssetCatalogService.Clear();
            EngineEnvironment.ProjectPath = previousProjectPath;
            directory.Delete(recursive: true);
        }
    }

    private static JObject ReadDocument(string directory, string relativePath)
        => JObject.Parse(File.ReadAllText(Path.Combine(directory, relativePath)));
}
