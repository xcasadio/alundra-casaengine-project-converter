using AlundraCasaEngineProjectConverter;
using AlundraCasaEngineProjectConverter.Readers;
using AlundraCasaEngineProjectConverter.Writers;
using CasaEngine.EditorServices.Tiled;
using CasaEngine.Framework.AI.Navigation;
using CasaEngine.Framework.Assets.TileMap;
using Newtonsoft.Json;
using Newtonsoft.Json.Linq;
using Xunit;

namespace AlundraProjectGenerator.Tests;

public sealed class TiledAuthoring249Tests
{
    [Theory]
    [InlineData("valid", 1)]
    [InlineData("unreferenced", 5)]
    [InlineData("invalidTypedValue", 5)]
    [InlineData("invalidImage", 2)]
    [InlineData("graphicAtlas", 5)]
    [InlineData("cataloguedPng", 2)]
    public void Verifier_requires_runtime_wrappers_but_not_a_verified_editor_palette(string variant, int missingWrappers)
    {
        using var project = new PilotProject();
        project.Prepare();
        var directory = Path.GetDirectoryName(project.TmjPath)!;
        var palettePath = Path.Combine(directory, "map_249_terrain_height.png");
        switch (variant)
        {
            case "unreferenced":
                var tmj = project.ReadTmj();
                tmj["tilesets"]![1]!.Remove();
                project.SaveTmj(tmj);
                break;
            case "invalidTypedValue":
                var tsjPath = Path.ChangeExtension(palettePath, ".tsj");
                var tsj = JObject.Parse(File.ReadAllText(tsjPath));
                tsj["tiles"]![255]!["properties"]![0]!["value"] = 0;
                File.WriteAllText(tsjPath, tsj.ToString());
                break;
            case "invalidImage":
                File.WriteAllText(palettePath, "not a PNG");
                break;
            case "graphicAtlas":
                var graphicPath = Path.Combine(directory, "map_249_tileset.tsj");
                var graphic = JObject.Parse(File.ReadAllText(graphicPath));
                graphic["image"] = Path.GetFileName(palettePath);
                File.WriteAllText(graphicPath, graphic.ToString());
                break;
            case "cataloguedPng":
                var catalogPath = Path.Combine(project.Root, "AssetInfos.json");
                var catalog = JObject.Parse(File.ReadAllText(catalogPath));
                ((JArray)catalog["asset_infos"]!).Add(new JObject
                {
                    ["id"] = Guid.NewGuid(),
                    ["file_name"] = Path.GetRelativePath(project.Root, palettePath),
                });
                File.WriteAllText(catalogPath, catalog.ToString());
                break;
        }

        var report = new ConversionReport();
        AssetVerifier.Verify(project.Root, report, isFullRun: false);

        Assert.Equal(missingWrappers, report.Counters["Verify.TilemapPngsMissingWrapper"]);
        Assert.Contains(report.Warnings, message => message.Contains("map_249_tileset.png' has no catalogued"));
        Assert.Equal(variant != "valid",
            report.Warnings.Any(message => message.Contains("map_249_terrain_height.png' has no catalogued")));
        Assert.False(File.Exists(Path.ChangeExtension(palettePath, ".texture")));
    }

    [Fact]
    public void Decor_replaces_erases_and_fills_cells_without_changing_other_tilemap_data()
    {
        using var project = new PilotProject();
        var expected = project.ReadTileMap();
        project.Prepare();
        var tmj = project.ReadTmj();
        project.EditTerrain(tmj, "Render_0", 0, 2);
        project.EditTerrain(tmj, "Render_0", 1, 2);
        project.SaveTmj(tmj);

        project.Reimport();

        expected["layers"]![0]!["tiles"] = new JArray(1, 1, 0, 0);
        Assert.True(JToken.DeepEquals(expected, project.ReadTileMap()));
        project.EditTerrain(tmj, "Render_0", 0, 0);
        project.SaveTmj(tmj);
        project.Reimport();
        expected["layers"]![0]!["tiles"]![0] = -1;
        Assert.True(JToken.DeepEquals(expected, project.ReadTileMap()));
    }

    [Theory]
    [InlineData(324, 1, false)]
    [InlineData(112, 1, true)]
    [InlineData(479, 0, true)]
    [InlineData(477, 1, true)]
    [InlineData(211, 1, true)]
    [InlineData(1, 1, true)]
    [InlineData(401, 0, true)]
    [InlineData(142, 0, true)]
    [InlineData(42, 0, true)]
    [InlineData(404, 0, true)]
    [InlineData(321, 1, true)]
    [InlineData(326, 1, true)]
    [InlineData(422, 0, true)]
    [InlineData(11, 1, true)]
    [InlineData(383, 1, true)]
    [InlineData(159, 0, true)]
    public void Expanded_maps_preserve_noops_and_allow_only_unprotected_decor(
        int mapIndex, int oldGid, bool hasPlacements)
    {
        using var project = new PilotProject(mapIndex, oldGid, hasPlacements);
        var expected = project.ReadTileMap();
        var original = File.ReadAllBytes(project.TileMapPath);
        project.Prepare();
        project.Reimport();
        Assert.Equal(original, File.ReadAllBytes(project.TileMapPath));

        var tmj = project.ReadTmj();
        if (hasPlacements)
        {
            foreach (var protectedX in new[] { 2, 3 })
            {
                project.EditTerrain(tmj, "Render_0", protectedX, 2);
                project.SaveTmj(tmj);
                var error = Assert.Throws<InvalidDataException>(project.Reimport);
                Assert.Contains($"cell ({protectedX},0): baked wall/floor", error.Message);
                Assert.Equal(original, File.ReadAllBytes(project.TileMapPath));
                project.EditTerrain(tmj, "Render_0", protectedX, 1);
            }
        }

        project.EditTerrain(tmj, "Render_0", 0, 2);
        project.SaveTmj(tmj);
        project.Reimport();
        expected["layers"]![0]!["tiles"]![0] = 1;
        Assert.True(JToken.DeepEquals(expected, project.ReadTileMap()));
    }

    [Theory]
    [InlineData(2)]
    [InlineData(3)]
    public void Wall_and_floor_placement_cells_are_not_editable_decor(int x)
    {
        using var project = new PilotProject();
        project.Prepare();
        var tmj = project.ReadTmj();
        project.EditTerrain(tmj, "Render_0", x, 2);
        project.SaveTmj(tmj);
        var before = File.ReadAllBytes(project.TileMapPath);

        var error = Assert.Throws<InvalidDataException>(project.Reimport);

        Assert.Contains($"cell ({x},0): baked wall/floor", error.Message);
        Assert.Equal(before, File.ReadAllBytes(project.TileMapPath));
    }

    [Theory]
    [InlineData("gid", 3L, "original graphic tileset")]
    [InlineData("gid", 279L, "does not match any imported tileset range")]
    [InlineData("gid", 0x80000001L, "without flip/rotation flags")]
    [InlineData("gid", 0x20000000L, "without flip/rotation flags")]
    [InlineData("offsetx", 24L, "at the map origin")]
    [InlineData("opacity", 0L, "must remain visible")]
    [InlineData("extraImageLayer", 0L, "groups and image layers are not editable")]
    public void Unsupported_decor_edit_does_not_write_the_tilemap(string field, long value, string diagnostic)
    {
        using var project = new PilotProject();
        project.Prepare();
        var tmj = project.ReadTmj();
        var layer = tmj["layers"]![0]!;
        if (field == "gid")
            layer["data"]![0] = value;
        else if (field == "extraImageLayer")
            ((JArray)tmj["layers"]!).Add(new JObject { ["name"] = "Extra", ["type"] = "imagelayer" });
        else
            layer[field] = value;
        project.SaveTmj(tmj);
        var before = File.ReadAllBytes(project.TileMapPath);

        Assert.Contains(diagnostic, Assert.Throws<InvalidDataException>(project.Reimport).Message);
        Assert.Equal(before, File.ReadAllBytes(project.TileMapPath));
    }

    [Fact]
    public void Terrain_palette_round_trips_without_render_layers_and_rederives_base_navigation()
    {
        using var project = new PilotProject();
        var before = project.ReadTileMap();

        project.Prepare();

        var tmj = project.ReadTmj();
        var imported = new TiledMapImporter().Import(project.TmjPath);
        Assert.Empty(imported.Warnings);
        Assert.Equal(new[] { 256, 4, 8, 8 }, imported.Tilesets.Skip(1).Select(tileset => tileset.TileCount));
        Assert.All(imported.Tilesets.Skip(1), tileset => Assert.True(File.Exists(tileset.ImageFilePath)));
        var terrainLayers = ((JArray)tmj["layers"]!).OfType<JObject>()
            .Where(layer => ((string)layer["name"]!).StartsWith("Terrain ", StringComparison.Ordinal)).ToArray();
        Assert.Equal(4, terrainLayers.Length);
        Assert.All(terrainLayers, layer => Assert.False((bool)layer["visible"]!));

        project.Reimport();
        Assert.True(JToken.DeepEquals(before, project.ReadTileMap()));

        project.EditTerrain(tmj, "Terrain Height", 0, imported.Tilesets[1].FirstGid + 7);
        project.EditTerrain(tmj, "Terrain Slope", 0, imported.Tilesets[2].FirstGid + 2);
        project.EditTerrain(tmj, "Terrain Surface", 0, imported.Tilesets[3].FirstGid + 2);
        project.EditTerrain(tmj, "Terrain Walkability", 0, imported.Tilesets[4].FirstGid + 7);
        project.SaveTmj(tmj);
        project.Reimport();

        var result = project.ReadTileMap();
        var cells = ReadCells(result);
        Assert.Equal(new[] { 7, 1, 2, 3 }, cells["height"]!.Values<int>());
        Assert.Equal(new[] { 6, 4, 7, 4 }, cells["slope"]!.Values<int>());
        Assert.Equal(new[] { 0xb4, 16, 32, 112 }, cells["ground_property"]!.Values<int>());
        Assert.Equal(new[] { 0xc1, 1, 4, 65 }, cells["walkability"]!.Values<int>());
        var runtime = new TileMapData();
        runtime.Load(result);
        Assert.Equal(new[] { "Render_0", "Navigation" }, runtime.Layers.Select(layer => layer.Name));
        Assert.False(runtime.Layers[1].Depth.ShouldRenderTiles);
        var navTileset = new TileSetData();
        foreach (var (id, walkable) in new[] { (0, "true"), (1, "false") })
        {
            var tile = new StaticTileData { Id = id };
            tile.CustomProperties[NavigationGrid2D.WalkableProperty] = walkable;
            navTileset.AddTile(tile);
        }
        Assert.True(NavigationGrid2D.TryCreateFromTileMap(runtime, [new TileSetData(), navTileset], 1f, out var grid));
        Assert.Equal(new[] { false, true, true, false }, Enumerable.Range(0, 4).Select(x => grid.GetCell(x, 0).IsWalkable));

        var preservedCells = ReadCells(before);
        foreach (var field in new[] { "height", "slope", "ground_property", "walkability" })
            preservedCells[field] = cells[field];
        before["custom_properties"]!["AlundraCells"] = preservedCells.ToString(Formatting.None);
        before["layers"]![1]!["tiles"] = new JArray(1, 0, 0, 1);
        Assert.True(JToken.DeepEquals(before, result));
    }

    [Theory]
    [InlineData("AlundraWallPlacements")]
    [InlineData("AlundraFloorPlacements")]
    public void Missing_preservation_payload_prevents_reimport(string key)
    {
        using var project = new PilotProject();
        project.Prepare();
        var baked = project.ReadTileMap();
        ((JObject)baked["custom_properties"]!).Remove(key);
        File.WriteAllText(project.TileMapPath, baked.ToString());
        var before = File.ReadAllBytes(project.TileMapPath);

        var error = Assert.Throws<InvalidDataException>(project.Reimport);

        Assert.Contains(key, error.Message);
        Assert.Equal(before, File.ReadAllBytes(project.TileMapPath));
    }

    [Theory]
    [InlineData(0, "'Terrain Slope', cell (0,0)")]
    [InlineData(1, "'Terrain Slope', cell (0,0)")]
    [InlineData(3, "'Terrain Slope', cell (0,0)")]
    [InlineData(0x80000103, "Tiled flip/rotation flags")]
    public void Erased_foreign_or_transformed_terrain_tile_prevents_reimport(long gid, string diagnostic)
    {
        using var project = new PilotProject();
        project.Prepare();
        var map = project.ReadTmj();
        map["layers"]!.Single(layer => (string?)layer["name"] == "Terrain Slope")["data"]![0] = gid;
        project.SaveTmj(map);
        var before = File.ReadAllBytes(project.TileMapPath);

        var error = Assert.Throws<InvalidDataException>(project.Reimport);

        Assert.Contains(diagnostic, error.Message);
        Assert.Equal(before, File.ReadAllBytes(project.TileMapPath));
    }

    [Theory]
    [InlineData("height", 256)]
    [InlineData("profile", 4)]
    [InlineData("surfaceType", 8)]
    [InlineData("restrictions", 2)]
    [InlineData("restrictions", 0x40)]
    public void Invalid_or_remapped_palette_property_prevents_reimport(string field, int value)
    {
        using var project = new PilotProject();
        project.Prepare();
        var tsjPath = Path.Combine(Path.GetDirectoryName(project.TmjPath)!, $"map_249_terrain_{field}.tsj");
        var tsj = JObject.Parse(File.ReadAllText(tsjPath));
        var properties = (JArray)tsj["tiles"]![0]!["properties"]!;
        Property(properties, field)["value"] = value;
        File.WriteAllText(tsjPath, tsj.ToString());
        var before = File.ReadAllBytes(project.TileMapPath);

        var error = Assert.Throws<InvalidDataException>(project.Reimport);

        Assert.Contains($"invalid '{field}'", error.Message);
        Assert.Equal(before, File.ReadAllBytes(project.TileMapPath));
    }

    [Fact]
    public void Changing_opaque_psx_bits_is_not_a_terrain_edit()
    {
        using var project = new PilotProject();
        project.Prepare();
        var map = project.ReadTmj();
        var opaque = Property((JArray)map["properties"]!, "alundra.terrainOpaque");
        var value = (string)opaque["value"]!;
        opaque["value"] = "00" + value[2..];
        project.SaveTmj(map);
        var before = File.ReadAllBytes(project.TileMapPath);

        Assert.Contains("preserved PSX terrain bits", Assert.Throws<InvalidDataException>(project.Reimport).Message);
        Assert.Equal(before, File.ReadAllBytes(project.TileMapPath));
    }

    [Fact]
    public void Marker_moves_only_its_instance_and_height_is_an_independent_explicit_property()
    {
        using var project = new PilotProject();
        var expected = project.ReadTileMap();
        var prefabBytes = File.ReadAllBytes(project.PrefabPath);
        project.Prepare();

        var tmj = project.ReadTmj();
        var marker = Marker(tmj);
        var properties = (JArray)marker["properties"]!;
        Assert.True((bool)marker["point"]!);
        Assert.Equal(24, (int)marker["x"]!);
        Assert.Equal(16, (int)marker["y"]!);
        Assert.All(((JArray)tmj["layers"]!).Single(layer => (string?)layer["name"] == "Entities")["objects"]!, obj =>
            Assert.Equal(project.PrefabId, Guid.Parse((string)Property((JArray)obj["properties"]!, "PrefabAssetId")["value"]!)));
        Assert.DoesNotContain(properties, property => (string?)property["name"] is "XPos" or "YPos");
        marker["x"] = 36;
        marker["y"] = 24;
        Property(properties, "Height")["value"] = 5;
        properties.Add(new JObject { ["name"] = "XPos", ["type"] = "int", ["value"] = 255 });
        project.SaveTmj(tmj);

        project.Reimport();

        var expectedRecord = expected["object_layers"]![0]!["objects"]![0]!["custom_properties"]!;
        expectedRecord["XPos"] = "2";
        expectedRecord["YPos"] = "2";
        expectedRecord["Height"] = "5";
        Assert.True(JToken.DeepEquals(expected, project.ReadTileMap()));
        Assert.Equal(prefabBytes, File.ReadAllBytes(project.PrefabPath));
    }

    [Theory]
    [InlineData("x", 25)]
    [InlineData("x", 24.01)]
    [InlineData("y", 0)]
    [InlineData("y", 2056)]
    public void Unrepresentable_marker_position_leaves_the_existing_tilemap_untouched(string axis, double position)
    {
        using var project = new PilotProject();
        project.Prepare();
        var tmj = project.ReadTmj();
        Marker(tmj)[axis] = position;
        project.SaveTmj(tmj);
        var before = File.ReadAllBytes(project.TileMapPath);

        var error = Assert.Throws<InvalidDataException>(project.Reimport);

        Assert.Contains($"marker {axis.ToUpperInvariant()}=", error.Message);
        Assert.Equal(before, File.ReadAllBytes(project.TileMapPath));
    }

    [Theory]
    [InlineData("PrefabAssetId", true)]
    [InlineData("PrefabAssetId", false)]
    [InlineData("Height", true)]
    [InlineData("Index", false)]
    public void Invalid_prefab_height_or_identity_leaves_the_existing_tilemap_untouched(string name, bool remove)
    {
        using var project = new PilotProject();
        project.Prepare();
        var tmj = project.ReadTmj();
        var property = Property((JArray)Marker(tmj)["properties"]!, name);
        if (remove)
            property.Remove();
        else
            property["value"] = name == "Index" ? new JValue(42) : new JValue(Guid.NewGuid().ToString());
        project.SaveTmj(tmj);
        var before = File.ReadAllBytes(project.TileMapPath);

        var error = Assert.Throws<InvalidDataException>(project.Reimport);

        Assert.Contains($"'{name}'", error.Message);
        Assert.Equal(before, File.ReadAllBytes(project.TileMapPath));
    }

    private static JObject Marker(JObject map) =>
        (JObject)((JArray)map["layers"]!).Single(layer => (string?)layer["name"] == "Entities")["objects"]![0]!;

    private static JObject Property(JArray properties, string name) =>
        (JObject)properties.Single(property => (string?)property["name"] == name);

    private static JObject ReadCells(JObject baked) => JObject.Parse((string)baked["custom_properties"]!["AlundraCells"]!);

    private sealed class PilotProject : IDisposable
    {
        private readonly MapLocation _location;
        private readonly int _mapIndex;
        public string Root { get; } = Path.Combine(Path.GetTempPath(), $"tiled-authoring-249-{Guid.NewGuid():N}");
        public string TmjPath => Path.Combine(Root, _location.TiledMapRelativePath);
        public string TileMapPath => Path.Combine(Root, _location.TileMapRelativePath);
        public string PrefabPath => Path.Combine(Root, "Test.entity");
        public Guid PrefabId { get; } = Guid.NewGuid();

        public PilotProject(int mapIndex = 249, int firstGid = 1, bool hasPlacements = true)
        {
            _mapIndex = mapIndex;
            _location = mapIndex == 249 ? new("Inoa", "Inoa (inner)-249") : new("Test", $"Fixture-{mapIndex}");
            var directory = Path.GetDirectoryName(TmjPath)!;
            Directory.CreateDirectory(directory);
            File.WriteAllText(Path.Combine(directory, $"map_{mapIndex}_tileset.tsj"), $$"""
                {"type":"tileset","name":"decor","tilewidth":24,"tileheight":16,"columns":2,"tilecount":2,
                 "image":"map_{{mapIndex}}_tileset.png","imagewidth":48,"imageheight":16}
                """);
            using (var bitmap = new System.Drawing.Bitmap(48, 16))
                bitmap.Save(Path.Combine(directory, $"map_{mapIndex}_tileset.png"), System.Drawing.Imaging.ImageFormat.Png);
            File.WriteAllText(TmjPath, $$"""
                {"type":"map","orientation":"orthogonal","width":4,"height":1,"tilewidth":24,"tileheight":16,
                 "tilesets":[{"firstgid":1,"source":"map_{{mapIndex}}_tileset.tsj"}],
                 "properties":[{"name":"MapIndex","type":"int","value":{{mapIndex}}}],
                 "layers":[{"id":1,"name":"Render_0","type":"tilelayer","width":4,"height":1,"data":[{{firstGid}},0,1,1]},
                    {"id":2,"name":"Entities","type":"objectgroup","objects":[
                        {"id":7,"name":"Entity_0","type":"Entity","x":0,"y":0,"width":24,"height":16,"properties":[
                            {"name":"Index","type":"int","value":0},{"name":"XPos","type":"int","value":1},
                            {"name":"YPos","type":"int","value":1},{"name":"Height","type":"int","value":3}]},
                        {"id":8,"name":"Entity_1","type":"Entity","x":24,"y":0,"width":24,"height":16,"properties":[
                            {"name":"Index","type":"int","value":1},{"name":"XPos","type":"int","value":2},
                            {"name":"YPos","type":"int","value":1},{"name":"Height","type":"int","value":2}]}]}]}
                """);
            File.WriteAllText(PrefabPath, new JObject { ["id"] = PrefabId, ["name"] = "Shared prefab" }.ToString());
            File.WriteAllText(Path.Combine(Root, "AssetInfos.json"), new JObject
            {
                ["asset_infos"] = new JArray(new JObject { ["id"] = PrefabId, ["file_name"] = Path.GetFileName(PrefabPath) }),
            }.ToString());
            var cells = JObject.Parse("""
                {"map_index":249,"cell_count":4,"walkability":[128,1,4,65],"ground_property":[160,16,32,112],
                 "slope":[4,4,7,4],"height":[0,1,2,3],"tile_id":[0,65535,0,0],"palette":[0,0,0,0],
                 "tile":[0,0,0,0],"flags":[0,0,0,0],"wall_tiles_offset":[0,0,0,0],"wall_tiles":{}}
                """);
            cells["map_index"] = mapIndex;
            var wall = PlacementMetadata("""{"cell_x":[2],"cell_y":[0],"plane":[0],"x":[2],"y":[0],"gid":[1],"depth_slot":[0],"stack_index":[0]}""");
            var floor = PlacementMetadata("""{"cell_x":[3],"cell_y":[0],"plane":[0],"x":[3],"y":[0],"gid":[1],"depth_slot":[0]}""");
            var baked = new JObject
            {
                ["id"] = Guid.NewGuid(),
                ["name"] = _location.FileBaseName,
                ["map_size"] = new JObject { ["w"] = 4, ["h"] = 1 },
                ["tile_set_asset_ids"] = new JArray(Guid.NewGuid(), Guid.NewGuid()),
                ["custom_properties"] = new JObject
                {
                    ["AlundraCells"] = cells.ToString(Formatting.None),
                    ["AlundraWallPlacements"] = wall,
                    ["AlundraFloorPlacements"] = floor,
                },
                ["layers"] = JArray.Parse("""
                    [{"name":"Render_0","z_offset":0.0,"tiles":[0,-1,0,0]},
                     {"name":"Navigation","z_offset":0.0,"tiles":[0,0,0,1],"tile_sources":[1,1,1,1],
                      "custom_properties":{"depth.role":"CollisionOnly","navigation.role":"grid"}}]
                    """),
                ["object_layers"] = JArray.Parse("""
                    [{"name":"Entities","z_offset":0.0,"objects":[
                        {"id":7,"name":"Entity_0","type":"Entity","x":0,"y":0,"width":24,"height":16,
                         "custom_properties":{"Index":"0","XPos":"1","YPos":"1","Height":"3","EventCodesA_LoadIndex":"5"}},
                        {"id":8,"name":"Entity_1","type":"Entity","x":24,"y":0,"width":24,"height":16,
                         "custom_properties":{"Index":"1","XPos":"2","YPos":"1","Height":"2","EventCodesA_LoadIndex":"8"}}]}]
                    """),
            };
            baked["layers"]![0]!["tiles"]![0] = firstGid - 1;
            foreach (var record in baked["object_layers"]![0]!["objects"]!)
                record["custom_properties"]!["PrefabAssetId"] = PrefabId.ToString();
            File.WriteAllText(TileMapPath, baked.ToString());

            string PlacementMetadata(string json)
            {
                var placement = JObject.Parse(json);
                if (!hasPlacements)
                    foreach (var column in placement.Properties())
                        column.Value = new JArray();
                placement["map_index"] = mapIndex;
                placement["count"] = hasPlacements ? 1 : 0;
                return placement.ToString(Formatting.None);
            }
        }

        public JObject ReadTmj() => JObject.Parse(File.ReadAllText(TmjPath));
        public JObject ReadTileMap() => JObject.Parse(File.ReadAllText(TileMapPath));
        public void Prepare() => TiledAuthoring.Prepare(Root, _mapIndex, _location);
        public void Reimport() => TiledAuthoring.Reimport(Root, _mapIndex, _location);
        public void SaveTmj(JObject map) => File.WriteAllText(TmjPath, map.ToString());
        public void EditTerrain(JObject map, string name, int index, int gid) =>
            ((JArray)map["layers"]!).Single(layer => (string?)layer["name"] == name)["data"]![index] = gid;
        public void Dispose() => Directory.Delete(Root, recursive: true);
    }
}
