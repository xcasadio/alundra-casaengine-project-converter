using System.Diagnostics;
using System.Security.Cryptography;
using Alundra.Entities;
using Alundra.Entities.Spawning;
using Alundra.Physics;
using CasaEngine.Engine.Physics;
using CasaEngine.Framework.AI.Navigation;
using CasaEngine.Framework.Assets.TileMap;
using CasaEngine.Framework.Scene.Entities;
using CasaEngine.Framework.Scene.Entities.Components;
using Microsoft.Xna.Framework;
using Newtonsoft.Json;
using Newtonsoft.Json.Linq;
using Xunit;
using Xunit.Abstractions;

namespace Alundra.Tests.Maps;

public sealed class TiledAuthoring249QualificationTests(ITestOutputHelper output)
{
    private const string ReferenceVariable = "ALUNDRA_PILOT249_REFERENCE";
    private const string CandidateVariable = "ALUNDRA_PILOT249_TILED_CANDIDATE";
    private const string GeneratorVariable = "ALUNDRA_PILOT249_GENERATOR_DLL";
    private const string MapDirectory = @"Maps\Inoa\Inoa (inner)-249\tilemap";
    private const string MapTmj = "Inoa (inner)-249.tmj";
    private const string MapTileMap = "Inoa (inner)-249.tileMap";
    private const string CellsKey = "AlundraCells";
    private const int SlopeX = 11;
    private const int SlopeY = 21;

    [Pilot249Fact]
    [Trait("Category", "Pilot249")]
    public async Task Real_map_preserves_the_export_and_updates_only_the_edited_slope_and_cruche()
    {
        var reference = RequiredPath(ReferenceVariable);
        var candidate = RequiredPath(CandidateVariable);
        var generator = RequiredPath(GeneratorVariable);
        var root = Directory.CreateTempSubdirectory("tiled-authoring-249-").FullName;
        try
        {
            var sourceTmj = Path.Combine(reference, MapDirectory, MapTmj);
            var sourcePng = Path.Combine(reference, MapDirectory, "map_249_tileset.png");
            Assert.Equal(Hash(sourceTmj), Hash(Path.Combine(candidate, "map_249.tmj")));
            Assert.Equal(Hash(sourcePng), Hash(Path.Combine(candidate, "map_249_tileset.png")));

            var sourceHashes = new Dictionary<string, string>();
            string CopyFromReference(string relative)
            {
                var source = Path.Combine(reference, relative);
                var copy = Path.Combine(root, relative);
                sourceHashes.Add(source, Hash(source));
                Directory.CreateDirectory(Path.GetDirectoryName(copy)!);
                File.Copy(source, copy);
                return copy;
            }

            var tmjPath = CopyFromReference(Path.Combine(MapDirectory, MapTmj));
            var tileMapPath = CopyFromReference(Path.Combine(MapDirectory, MapTileMap));
            CopyFromReference(Path.Combine(MapDirectory, "map_249_tileset.png"));
            var candidateTsj = Path.Combine(candidate, "map_249_tileset.tsj");
            var tsjHash = Hash(candidateTsj);
            File.Copy(candidateTsj, Path.Combine(root, MapDirectory, "map_249_tileset.tsj"));
            CopyFromReference(Path.Combine("Data", "sprite-records.json"));
            var catalog = Read(CopyFromReference("AssetInfos.json"))["asset_infos"]!
                .ToDictionary(entry => Guid.Parse((string)entry["id"]!), entry => (string)entry["file_name"]!);
            var original = Read(tileMapPath);
            var originalMap = LoadMap(original);
            var tilesets = originalMap.TileSetDataAssetIds.Select(id =>
            {
                var tileset = new TileSetData();
                tileset.Load(Read(CopyFromReference(catalog[id])));
                return tileset;
            }).ToArray();
            var links = originalMap.ObjectLayers.Single(layer => layer.Name == "Entities").Objects.ToDictionary(
                record => record.Id, record =>
                {
                    Assert.True(EntitySpawnFactory.TryGetPrefabAssetId(record, out var id), record.Name);
                    return id;
                });
            Assert.Equal(15, links.Count);
            var prefabPaths = links.Values.Distinct().ToDictionary(id => id, id => CopyFromReference(catalog[id]));
            var prefabHashes = prefabPaths.ToDictionary(pair => pair.Key, pair => Hash(pair.Value));
            var originalCells = CustomPayload(original, CellsKey);
            Assert.Equal(3120, (int)originalCells["cell_count"]!);
            Assert.Equal(964, (int)CustomPayload(original, "AlundraWallPlacements")["count"]!);
            Assert.Equal(1291, (int)CustomPayload(original, "AlundraFloorPlacements")["count"]!);

            await RunGenerator(generator, "--prepare-tiled-249", root);
            await RunGenerator(generator, "--reimport-tiled-249", root);
            var unchanged = Read(tileMapPath);
            Assert.True(JToken.DeepEquals(original, unchanged), "Unedited round trip changed the tileMap.");
            var unchangedMap = LoadMap(unchanged);
            var originalField = VerifyNavigation(unchangedMap, tilesets);

            var decor = Read(tmjPath);
            var decorData = Named(decor["layers"]!, "Render_0")["data"]!;
            Assert.Equal(14, (int)decorData[0]!);
            decorData[0] = 1;
            File.WriteAllText(tmjPath, decor.ToString());
            await RunGenerator(generator, "--reimport-tiled-249", root);
            var expectedDecor = (JObject)original.DeepClone();
            var expectedTiles = Named(expectedDecor["layers"]!, "Render_0")["tiles"]!;
            Assert.Equal(13, (int)expectedTiles[0]!);
            expectedTiles[0] = 0;
            var changedDecor = Read(tileMapPath);
            Assert.True(JToken.DeepEquals(expectedDecor, changedDecor), "Output changed beyond Render_0 at (0,0).");
            Assert.Equal(0, LoadMap(changedDecor).Layers.Single(layer => layer.Name == "Render_0").tiles[0]);
            decorData[0] = 14;
            File.WriteAllText(tmjPath, decor.ToString());
            await RunGenerator(generator, "--reimport-tiled-249", root);
            Assert.True(JToken.DeepEquals(original, Read(tileMapPath)), "Reverting the decor did not restore the full tileMap.");

            var edited = Read(tmjPath);
            var slope = Named(edited["layers"]!, "Terrain Slope")["data"]!;
            var firstGid = (int)edited["tilesets"]!.Single(set => (string?)set["source"] == "map_249_terrain.tsj")["firstgid"]!;
            var index = SlopeX + SlopeY * unchangedMap.MapSize.Width;
            Assert.Equal(firstGid + 6, (int)slope[index]!);
            slope[index] = firstGid + 7;
            var marker = Named(edited["layers"]!, "Entities")["objects"]!.Single(obj => (int)obj["id"]! == 19);
            Assert.Equal(252, (int)marker["x"]!);
            Assert.Equal(392, (int)marker["y"]!);
            marker["x"] = 264;
            marker["y"] = 400;
            File.WriteAllText(tmjPath, edited.ToString());
            await RunGenerator(generator, "--reimport-tiled-249", root);

            var changed = Read(tileMapPath);
            originalCells["slope"]![index] = 7;
            original["custom_properties"]![CellsKey] = originalCells.ToString(Formatting.None);
            var movedRecord = Named(original["object_layers"]!, "Entities")["objects"]!
                .Single(obj => (int)obj["id"]! == 19)["custom_properties"]!;
            movedRecord["XPos"] = "21";
            movedRecord["YPos"] = "49";
            Assert.True(JToken.DeepEquals(original, changed), "Output changed beyond the requested slope and the cruche's XPos/YPos.");
            var changedMap = LoadMap(changed);
            var changedField = VerifyNavigation(changedMap, tilesets);
            Assert.Equal((48f, 33f), GroundHeights(originalField));
            Assert.Equal((33f, 48f), GroundHeights(changedField));

            var prefabId = links[19];
            Assert.Equal(prefabId, links[20]);
            var prefab = new Entity();
            prefab.Load(Read(prefabPaths[prefabId]));
            Assert.NotNull(prefab.RootComponent);
            var prefabPosition = prefab.RootComponent.LocalTransform.Position;
            var headers = new SpriteRecordCatalog(root);
            Assert.True(headers.TryGet(prefabId, out _));
            var (_, before) = SpawnCruche(unchangedMap, originalField, 19);
            var (movedEntity, moved) = SpawnCruche(changedMap, changedField, 19);
            var (_, otherBefore) = SpawnCruche(unchangedMap, originalField, 20);
            var (otherEntity, other) = SpawnCruche(changedMap, changedField, 20);
            Assert.NotSame(movedEntity, otherEntity);
            Assert.Equal((252, 392), (before.PosX >> 16, before.PosY >> 16));
            Assert.Equal((264, 400), (moved.PosX >> 16, moved.PosY >> 16));
            Assert.Equal((276, 392), (other.PosX >> 16, other.PosY >> 16));
            Assert.Equal((otherBefore.PosX, otherBefore.PosY, otherBefore.PosZ), (other.PosX, other.PosY, other.PosZ));
            Assert.Equal(2, moved.RecordHeight);
            Assert.Equal(prefabPosition, prefab.RootComponent.LocalTransform.Position);
            foreach (var (id, path) in prefabPaths)
                Assert.Equal(prefabHashes[id], Hash(path));
            foreach (var (path, hash) in sourceHashes)
                Assert.Equal(hash, Hash(path));
            Assert.Equal(tsjHash, Hash(candidateTsj));

            output.WriteLine("Unedited: full tileMap identity; 3120 cells, 964 walls, 1291 floors, 15 prefab links.");
            output.WriteLine("Decor only: Render_0 (0,0), GID 14 -> 1, runtime tile 13 -> 0; reverting restores full tileMap identity.");
            output.WriteLine("Edited: slope (11,21) 6 -> 7, sampled heights (48,33) -> (33,48); 530 base blocks, 585 ClassB blocks.");
            output.WriteLine("Cruche 19 moved (252,392) -> (264,400) with Height=2; cruche 20 and prefab unchanged.");

            (Entity, EntityScriptProxy) SpawnCruche(TileMapData map, CellsCollisionField field, int objectId)
            {
                var record = map.ObjectLayers.Single(layer => layer.Name == "Entities").Objects.Single(obj => obj.Id == objectId);
                Assert.True(EntitySpawnFactory.ShouldSpawnRecord(record, out var reason), reason);
                var entity = EntitySpawnFactory.CreateEntityFromRecord(
                    record, id => id == prefabId ? prefab : null, headers, tileMapData: map, collisionField: field);
                Assert.NotNull(entity.GetComponent<AnimatedSpriteComponent>());
                return (entity, Assert.IsType<EntityScriptProxy>(entity.GameplayProxy));
            }
        }
        finally
        {
            Directory.Delete(root, recursive: true);
        }
    }

    private static CellsCollisionField VerifyNavigation(TileMapData map, TileSetData[] tilesets)
    {
        Assert.True(CellsCollisionField.TryCreate(map, "map_249", out var maybeField));
        var field = Assert.IsType<CellsCollisionField>(maybeField);
        Assert.Equal(5, map.Layers.Count);
        Assert.False(map.Layers.Single(layer => layer.Name == "Navigation").Depth.ShouldRenderTiles);
        Assert.True(NavigationGrid2D.TryCreateFromTileMap(map, tilesets, 1f, out var grid));
        var baseBlocks = 0;
        var classBBlocks = 0;
        for (var y = 0; y < grid.Height; y++)
        for (var x = 0; x < grid.Width; x++)
        {
            var point = new Vector3(x * 24, y * 16, 0f);
            Assert.True(field.TrySampleGround(point, float.MaxValue, 0x40, out var baseSample));
            Assert.True(field.TrySampleGround(point, float.MaxValue, 0x41, out var classBSample));
            Assert.Equal(baseSample.IsWalkable, grid.GetCell(x, y).IsWalkable);
            baseBlocks += baseSample.IsWalkable ? 0 : 1;
            classBBlocks += classBSample.IsWalkable ? 0 : 1;
        }
        Assert.Equal(530, baseBlocks);
        Assert.Equal(585, classBBlocks);
        return field;
    }

    private static (float Left, float Right) GroundHeights(CellsCollisionField field)
    {
        var leftPoint = new Vector3(SlopeX * 24, SlopeY * 16, 0f);
        var rightPoint = leftPoint + new Vector3(23, 0, 0);
        Assert.True(field.TrySampleGround(leftPoint, float.MaxValue, out GroundSample left));
        Assert.True(field.TrySampleGround(rightPoint, float.MaxValue, out GroundSample right));
        return (left.GroundHeight, right.GroundHeight);
    }

    private static async Task RunGenerator(string generator, string command, string root)
    {
        var info = new ProcessStartInfo("dotnet")
        {
            UseShellExecute = false,
            CreateNoWindow = true,
            RedirectStandardOutput = true,
            RedirectStandardError = true,
        };
        info.ArgumentList.Add(generator);
        info.ArgumentList.Add(command);
        info.ArgumentList.Add(root);
        using var process = Process.Start(info)!;
        var stdout = process.StandardOutput.ReadToEndAsync();
        var stderr = process.StandardError.ReadToEndAsync();
        try
        {
            await process.WaitForExitAsync().WaitAsync(TimeSpan.FromSeconds(30));
        }
        catch (TimeoutException)
        {
            if (!process.HasExited)
                process.Kill();
            throw;
        }
        Assert.True(process.ExitCode == 0, $"{command} exited {process.ExitCode}: {await stdout}{await stderr}");
    }

    private static string RequiredPath(string variable) =>
        Environment.GetEnvironmentVariable(variable) is { Length: > 0 } path
            ? Path.GetFullPath(path)
            : throw new InvalidOperationException($"Set {variable} to run the real map 249 qualification.");

    private static JObject Read(string path) => JObject.Parse(File.ReadAllText(path));
    private static string Hash(string path)
    {
        using var file = File.OpenRead(path);
        return Convert.ToHexString(SHA256.HashData(file));
    }
    private static TileMapData LoadMap(JObject document)
    {
        var map = new TileMapData();
        map.Load(document);
        return map;
    }

    private static JToken Named(JToken layers, string name) => layers.Single(layer => (string?)layer["name"] == name);
    private static JObject CustomPayload(JObject tileMap, string key) =>
        JObject.Parse((string)tileMap["custom_properties"]![key]!);

    private sealed class Pilot249FactAttribute : FactAttribute
    {
        public Pilot249FactAttribute()
        {
            if (new[] { ReferenceVariable, CandidateVariable, GeneratorVariable }
                .All(variable => string.IsNullOrWhiteSpace(Environment.GetEnvironmentVariable(variable))))
                Skip = "Opt-in: set the three ALUNDRA_PILOT249_* inputs to qualify a local export without a disc.";
        }
    }
}
