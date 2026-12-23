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
    internal const string CandidateVariable = "ALUNDRA_PILOT249_TILED_CANDIDATE";
    internal const string GeneratorVariable = "ALUNDRA_PILOT249_GENERATOR_DLL";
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

            var uneditedHash = Hash(tileMapPath);
            await RunGenerator(generator, "--prepare-tiled-249", root);
            Assert.Equal(uneditedHash, Hash(tileMapPath));
            await RunGenerator(generator, "--reimport-tiled-249", root);
            Assert.Equal(uneditedHash, Hash(tileMapPath));
            var unchanged = Read(tileMapPath);
            Assert.True(JToken.DeepEquals(original, unchanged), "Unedited round trip changed the tileMap.");
            var unchangedMap = LoadMap(unchanged);
            var originalField = VerifyNavigation(unchangedMap, tilesets);
            var index = SlopeX + SlopeY * unchangedMap.MapSize.Width;
            await AssertOtherTerrainEdits(root, tmjPath, tileMapPath, generator, "249", index);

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
            Assert.Equal(6, (int)originalCells["slope"]![index]!);
            Assert.Equal(TerrainGid(tmjPath, edited, "249", "profile", 2), (int)slope[index]!);
            PaintTerrain(tmjPath, edited, "249", "Terrain Slope", "profile", index, 3);
            File.WriteAllText(tmjPath, edited.ToString());
            await RunGenerator(generator, "--reimport-tiled-249", root);
            originalCells["slope"]![index] = 7;
            original["custom_properties"]![CellsKey] = originalCells.ToString(Formatting.None);
            Assert.True(JToken.DeepEquals(original, Read(tileMapPath)), "Output changed beyond the requested slope.");

            var marker = Named(edited["layers"]!, "Entities")["objects"]!.Single(obj => (int)obj["id"]! == 19);
            Assert.Equal(252, (int)marker["x"]!);
            Assert.Equal(392, (int)marker["y"]!);
            marker["x"] = 264;
            marker["y"] = 400;
            File.WriteAllText(tmjPath, edited.ToString());
            await RunGenerator(generator, "--reimport-tiled-249", root);

            var changed = Read(tileMapPath);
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

    [Pilot249Fact]
    [Trait("Category", "TiledAuthoringReal")]
    public async Task Overworld_5_round_trips_and_decor_slope_and_instance_edits_are_independent()
    {
        var reference = RequiredPath(ReferenceVariable);
        var candidate = RequiredPath(CandidateVariable);
        var generator = RequiredPath(GeneratorVariable);
        var root = Directory.CreateTempSubdirectory("tiled-authoring-5-").FullName;
        const string directory = @"Maps\Overworld\Overworld 1,0-5\tilemap";
        try
        {
            var sourceHashes = new Dictionary<string, string>();
            string Copy(string source, string relative)
            {
                var copy = Path.Combine(root, relative);
                sourceHashes.Add(source, Hash(source));
                Directory.CreateDirectory(Path.GetDirectoryName(copy)!);
                File.Copy(source, copy);
                return copy;
            }

            var tmj = Path.Combine(directory, "Overworld 1,0-5.tmj");
            var png = Path.Combine(directory, "map_5_tileset.png");
            var tmjPath = Copy(Path.Combine(reference, tmj), tmj);
            var pngPath = Copy(Path.Combine(reference, png), png);
            Assert.Equal(Hash(tmjPath), Hash(Path.Combine(candidate, "map_5.tmj")));
            Assert.Equal(Hash(pngPath), Hash(Path.Combine(candidate, "map_5_tileset.png")));
            Copy(Path.Combine(candidate, "map_5_tileset.tsj"), Path.Combine(directory, "map_5_tileset.tsj"));
            var relativeTileMap = Path.ChangeExtension(tmj, ".tileMap");
            var tileMapPath = Copy(Path.Combine(reference, relativeTileMap), relativeTileMap);
            var original = Read(tileMapPath);
            var originalMap = LoadMap(original);
            var cells = CustomPayload(original, CellsKey);
            Assert.Equal(3120, (int)cells["cell_count"]!);
            Assert.Equal(14, cells["slope"]!.Values<int>().Distinct().Count());
            Assert.Equal(11, cells["height"]!.Values<int>().Distinct().Count());
            Assert.Equal(1730, (int)CustomPayload(original, "AlundraWallPlacements")["count"]!);
            Assert.Equal(2662, (int)CustomPayload(original, "AlundraFloorPlacements")["count"]!);
            Assert.Equal(6, originalMap.Layers.Count);
            var catalog = Read(Copy(Path.Combine(reference, "AssetInfos.json"), "AssetInfos.json"))["asset_infos"]!
                .ToDictionary(entry => Guid.Parse((string)entry["id"]!), entry => (string)entry["file_name"]!);
            string CopyAsset(Guid id) => Copy(Path.Combine(reference, catalog[id]), catalog[id]);
            var prefabIds = originalMap.ObjectLayers.Single(layer => layer.Name == "Entities").Objects.Select(record =>
            {
                Assert.True(EntitySpawnFactory.TryGetPrefabAssetId(record, out var id), record.Name);
                return id;
            }).ToArray();
            Assert.Equal(17, prefabIds.Length);
            Assert.Equal(13, prefabIds.Distinct().Count());
            var prefabHashes = prefabIds.Distinct().Select(CopyAsset).ToDictionary(path => path, Hash);
            var tilesets = originalMap.TileSetDataAssetIds.Select(id =>
            {
                var tileset = new TileSetData();
                tileset.Load(Read(CopyAsset(id)));
                return tileset;
            }).ToArray();

            const string outsideCatalogMapId = "2147483647";
            await RunGenerator(generator, "--prepare-tiled", root, outsideCatalogMapId,
                $"Map {outsideCatalogMapId}: Tiled authoring is only qualified for maps");
            var uneditedHash = Hash(tileMapPath);
            await RunGenerator(generator, "--prepare-tiled", root, "5");
            Assert.Equal(uneditedHash, Hash(tileMapPath));
            var prepared = Read(tmjPath);
            Assert.Equal(474, (int)prepared["tilesets"]![1]!["firstgid"]!);
            await RunGenerator(generator, "--reimport-tiled", root, "5");
            Assert.Equal(uneditedHash, Hash(tileMapPath));
            Assert.True(JToken.DeepEquals(original, Read(tileMapPath)), "Unedited round trip changed map 5.");
            var (originalField, baseBlocks, classBBlocks) = SampleNavigation(originalMap, tilesets, "map_5");

            const int slopeX = 36, slopeY = 7;
            var cell = slopeX + slopeY * originalMap.MapSize.Width;
            await AssertOtherTerrainEdits(root, tmjPath, tileMapPath, generator, "5", cell);

            Assert.Equal(0, (int)Named(prepared["layers"]!, "Render_1")["data"]![0]!);
            await EditOnly(
                map => Named(map["layers"]!, "Render_1")["data"]![0] = 1,
                expected => Named(expected["layers"]!, "Render_1")["tiles"]![0] = 0);
            var rejected = (JObject)prepared.DeepClone();
            Assert.Equal(170, (int)Named(rejected["layers"]!, "Render_0")["data"]![0]!);
            Named(rejected["layers"]!, "Render_0")["data"]![0] = 1;
            File.WriteAllText(tmjPath, rejected.ToString());
            var beforeRejected = Hash(tileMapPath);
            await RunGenerator(generator, "--reimport-tiled", root, "5", "baked wall/floor placement cells cannot be edited");
            Assert.Equal(beforeRejected, Hash(tileMapPath));

            Assert.Equal(68, (int)cells["slope"]![cell]!);
            var changedSlope = await EditOnly(
                map => PaintTerrain(tmjPath, map, "5", "Terrain Slope", "profile", cell, 2),
                expected =>
                {
                    var payload = CustomPayload(expected, CellsKey);
                    payload["slope"]![cell] = 70;
                    expected["custom_properties"]![CellsKey] = payload.ToString(Formatting.None);
                });
            var (changedField, changedBaseBlocks, changedClassBBlocks) = SampleNavigation(LoadMap(changedSlope), tilesets, "map_5");
            Assert.Equal((baseBlocks, classBBlocks), (changedBaseBlocks, changedClassBBlocks));
            var beforeSlope = GroundHeights(originalField, slopeX, slopeY);
            var afterSlope = GroundHeights(changedField, slopeX, slopeY);
            Assert.Equal((32f, 32f), beforeSlope);
            Assert.Equal((32f, 17f), afterSlope);

            await EditOnly(
                map =>
                {
                    var marker = Instance(map["layers"]!);
                    Assert.Equal((900, 424), ((int)marker["x"]!, (int)marker["y"]!));
                    marker["x"] = 912;
                    marker["y"] = 432;
                },
                expected =>
                {
                    var record = Instance(expected["object_layers"]!)["custom_properties"]!;
                    record["XPos"] = "75";
                    record["YPos"] = "53";
                });

            foreach (var (path, hash) in prefabHashes.Concat(sourceHashes))
                Assert.Equal(hash, Hash(path));
            output.WriteLine($"Map 5: full no-op identity; 3120 cells, 1730 walls, 2662 floors, 17 links to 13 prefabs; {baseBlocks} base blocks, {classBBlocks} ClassB blocks.");
            output.WriteLine($"Independent edits: Render_1 (0,0) GID 0 -> 1; slope (36,7) 68 -> 70, sampled heights {beforeSlope} -> {afterSlope}; instance 20 (900,424) -> (912,432), Height=12.");

            async Task<JObject> EditOnly(Action<JObject> edit, Action<JObject> editExpected)
            {
                var map = (JObject)prepared.DeepClone();
                edit(map);
                File.WriteAllText(tmjPath, map.ToString());
                await RunGenerator(generator, "--reimport-tiled", root, "5");
                var expected = (JObject)original.DeepClone();
                editExpected(expected);
                var result = Read(tileMapPath);
                Assert.True(JToken.DeepEquals(expected, result), "Reimport changed more than the isolated edit.");
                File.WriteAllText(tmjPath, prepared.ToString());
                await RunGenerator(generator, "--reimport-tiled", root, "5");
                Assert.True(JToken.DeepEquals(original, Read(tileMapPath)), "Reverting the edit did not restore the full tileMap.");
                return result;
            }

            static JToken Instance(JToken layers) => Named(layers, "Entities")["objects"]!.Single(obj => (int)obj["id"]! == 20);
        }
        finally
        {
            Directory.Delete(root, recursive: true);
        }
    }

    private async Task AssertOtherTerrainEdits(string root, string tmjPath, string tileMapPath, string generator,
        string mapId, int index)
    {
        var prepared = Read(tmjPath);
        var original = Read(tileMapPath);
        var cells = CustomPayload(original, CellsKey);
        var height = (int)cells["height"]![index]!;
        var surface = (int)cells["ground_property"]![index]!;
        var walkability = (int)cells["walkability"]![index]!;
        var restrictions = (walkability | (surface << 8)) & 0x1041;

        await Edit("Terrain Height", "height", height + 1,
            (payload, _) => payload["height"]![index] = height + 1);
        await Edit("Terrain Surface", "surfaceType", ((surface & 0x0e) >> 1) ^ 1,
            (payload, _) => payload["ground_property"]![index] = surface ^ 0x02);
        await Edit("Terrain Walkability", "restrictions", restrictions ^ 0x1041, (payload, expected) =>
        {
            payload["ground_property"]![index] = surface ^ 0x10;
            payload["walkability"]![index] = walkability ^ 0x41;
            Named(expected["layers"]!, "Navigation")["tiles"]![index] = (walkability & 0x40) == 0 ? 1 : 0;
        });

        var invalid = (JObject)prepared.DeepClone();
        PaintTerrain(tmjPath, invalid, mapId, "Terrain Height", "height", index, height + 1);
        File.WriteAllText(tmjPath, invalid.ToString());
        var palettePath = Path.Combine(Path.GetDirectoryName(tmjPath)!, $"map_{mapId}_terrain_profile.tsj");
        var paletteBytes = File.ReadAllBytes(palettePath);
        var palette = Read(palettePath);
        palette["tiles"]![0]!["properties"]!.Single(p => (string?)p["name"] == "profile")["value"] = 4;
        File.WriteAllText(palettePath, palette.ToString());
        var before = Directory.EnumerateFiles(root, "*", SearchOption.AllDirectories).ToDictionary(path => path, Hash);
        await RunGenerator(generator, "--reimport-tiled", root, mapId, "invalid 'profile'");
        Assert.Equal(before.Keys.Order(), Directory.EnumerateFiles(root, "*", SearchOption.AllDirectories).Order());
        foreach (var (path, hash) in before)
            Assert.Equal(hash, Hash(path));

        File.WriteAllBytes(palettePath, paletteBytes);
        File.WriteAllText(tmjPath, prepared.ToString());
        await RunGenerator(generator, "--reimport-tiled", root, mapId);
        Assert.True(JToken.DeepEquals(original, Read(tileMapPath)));
        output.WriteLine($"Map {mapId}: isolated height, surface type and restriction edits; only the restriction toggled the base navigation cell. Invalid profile wrote no files.");

        async Task Edit(string layer, string field, int value, Action<JObject, JObject> changeExpected)
        {
            var edited = (JObject)prepared.DeepClone();
            PaintTerrain(tmjPath, edited, mapId, layer, field, index, value);
            File.WriteAllText(tmjPath, edited.ToString());
            await RunGenerator(generator, "--reimport-tiled", root, mapId);

            var expected = (JObject)original.DeepClone();
            var payload = CustomPayload(expected, CellsKey);
            changeExpected(payload, expected);
            expected["custom_properties"]![CellsKey] = payload.ToString(Formatting.None);
            Assert.True(JToken.DeepEquals(expected, Read(tileMapPath)), $"Map {mapId}: {field} changed more than expected.");
        }
    }

    internal static void PaintTerrain(string tmjPath, JObject map, string mapId, string layer, string field, int index, int value) =>
        Named(map["layers"]!, layer)["data"]![index] = TerrainGid(tmjPath, map, mapId, field, value);

    private static int TerrainGid(string tmjPath, JObject map, string mapId, string field, int value)
    {
        var source = $"map_{mapId}_terrain_{field}.tsj";
        var definition = Read(Path.Combine(Path.GetDirectoryName(tmjPath)!, source));
        var tile = definition["tiles"]!.Single(tile => tile["properties"]!.Any(property =>
            (string?)property["name"] == field && (string?)property["type"] == "int" && (int)property["value"]! == value));
        var reference = map["tilesets"]!.Single(set => (string?)set["source"] == source);
        return (int)reference["firstgid"]! + (int)tile["id"]!;
    }

    private static CellsCollisionField VerifyNavigation(TileMapData map, TileSetData[] tilesets)
    {
        Assert.Equal(5, map.Layers.Count);
        var (field, baseBlocks, classBBlocks) = SampleNavigation(map, tilesets, "map_249");
        Assert.Equal(530, baseBlocks);
        Assert.Equal(585, classBBlocks);
        return field;
    }

    private static (CellsCollisionField Field, int BaseBlocks, int ClassBBlocks) SampleNavigation(
        TileMapData map, TileSetData[] tilesets, string mapName)
    {
        Assert.True(CellsCollisionField.TryCreate(map, mapName, out var maybeField));
        var field = Assert.IsType<CellsCollisionField>(maybeField);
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
        return (field, baseBlocks, classBBlocks);
    }

    private static (float Left, float Right) GroundHeights(CellsCollisionField field, int x = SlopeX, int y = SlopeY)
    {
        var leftPoint = new Vector3(x * 24, y * 16, 0f);
        var rightPoint = leftPoint + new Vector3(23, 0, 0);
        Assert.True(field.TrySampleGround(leftPoint, float.MaxValue, out GroundSample left));
        Assert.True(field.TrySampleGround(rightPoint, float.MaxValue, out GroundSample right));
        return (left.GroundHeight, right.GroundHeight);
    }

    internal static async Task RunGenerator(string generator, string command, string root, string? mapId = null, string? expectedError = null)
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
        if (mapId != null)
            info.ArgumentList.Add(mapId);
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
        var errors = await stderr;
        if (expectedError is null)
            Assert.True(process.ExitCode == 0, $"{command} exited {process.ExitCode}: {await stdout}{errors}");
        else
        {
            Assert.Equal(1, process.ExitCode);
            Assert.Contains(expectedError, errors);
        }
    }

    internal static string RequiredPath(string variable) =>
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
