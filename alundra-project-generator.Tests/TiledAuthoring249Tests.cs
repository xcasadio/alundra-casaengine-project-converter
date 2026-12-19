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
    [Fact]
    public void Terrain_palette_round_trips_without_render_layers_and_rederives_base_navigation()
    {
        using var project = new PilotProject();
        var before = project.ReadTileMap();

        TiledAuthoring249.Prepare(project.Root);

        var tmj = project.ReadTmj();
        var imported = new TiledMapImporter().Import(project.TmjPath);
        Assert.Empty(imported.Warnings);
        Assert.Equal(256, imported.Tilesets[1].TileCount);
        Assert.True(File.Exists(imported.Tilesets[1].ImageFilePath));
        Assert.All(((JArray)tmj["layers"]!).OfType<JObject>().Skip(1), layer => Assert.False((bool)layer["visible"]!));

        TiledAuthoring249.Reimport(project.Root);
        Assert.True(JToken.DeepEquals(before, project.ReadTileMap()));

        var firstGid = imported.Tilesets[1].FirstGid;
        project.EditTerrain(tmj, "Terrain Height", 0, firstGid + 7);
        project.EditTerrain(tmj, "Terrain Slope", 0, firstGid + 6);
        project.EditTerrain(tmj, "Terrain Surface", 0, firstGid + 144);
        project.EditTerrain(tmj, "Terrain Walkability", 0, firstGid + 64);
        project.SaveTmj(tmj);
        TiledAuthoring249.Reimport(project.Root);

        var result = project.ReadTileMap();
        var cells = ReadCells(result);
        Assert.Equal(new[] { 7, 1, 2, 3 }, cells["height"]!.Values<int>());
        Assert.Equal(new[] { 6, 4, 7, 4 }, cells["slope"]!.Values<int>());
        Assert.Equal(new[] { 144, 16, 32, 112 }, cells["ground_property"]!.Values<int>());
        Assert.Equal(new[] { 64, 1, 4, 65 }, cells["walkability"]!.Values<int>());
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
        TiledAuthoring249.Prepare(project.Root);
        var baked = project.ReadTileMap();
        ((JObject)baked["custom_properties"]!).Remove(key);
        File.WriteAllText(project.TileMapPath, baked.ToString());
        var before = File.ReadAllBytes(project.TileMapPath);

        var error = Assert.Throws<InvalidDataException>(() => TiledAuthoring249.Reimport(project.Root));

        Assert.Contains(key, error.Message);
        Assert.Equal(before, File.ReadAllBytes(project.TileMapPath));
    }

    [Theory]
    [InlineData(0)]
    [InlineData(1)]
    public void Erased_or_graphic_terrain_tile_prevents_reimport(int gid)
    {
        using var project = new PilotProject();
        TiledAuthoring249.Prepare(project.Root);
        var map = project.ReadTmj();
        project.EditTerrain(map, "Terrain Slope", 0, gid);
        project.SaveTmj(map);
        var before = File.ReadAllBytes(project.TileMapPath);

        var error = Assert.Throws<InvalidDataException>(() => TiledAuthoring249.Reimport(project.Root));

        Assert.Contains("'Terrain Slope', cell (0,0)", error.Message);
        Assert.Equal(before, File.ReadAllBytes(project.TileMapPath));
    }

    private static JObject ReadCells(JObject baked) => JObject.Parse((string)baked["custom_properties"]!["AlundraCells"]!);

    private sealed class PilotProject : IDisposable
    {
        private readonly MapLocation _location = new("Inoa", "Inoa (inner)-249");
        public string Root { get; } = Path.Combine(Path.GetTempPath(), $"tiled-authoring-249-{Guid.NewGuid():N}");
        public string TmjPath => Path.Combine(Root, _location.TiledMapRelativePath);
        public string TileMapPath => Path.Combine(Root, _location.TileMapRelativePath);

        public PilotProject()
        {
            var directory = Path.GetDirectoryName(TmjPath)!;
            Directory.CreateDirectory(directory);
            File.WriteAllText(Path.Combine(directory, "decor.tsj"), """
                {"type":"tileset","name":"decor","tilewidth":24,"tileheight":16,"columns":1,"tilecount":1,
                 "image":"decor.png","imagewidth":24,"imageheight":16}
                """);
            using (var bitmap = new System.Drawing.Bitmap(24, 16))
                bitmap.Save(Path.Combine(directory, "decor.png"), System.Drawing.Imaging.ImageFormat.Png);
            File.WriteAllText(TmjPath, """
                {"type":"map","orientation":"orthogonal","width":4,"height":1,"tilewidth":24,"tileheight":16,
                 "tilesets":[{"firstgid":1,"source":"decor.tsj"}],
                 "properties":[{"name":"MapIndex","type":"int","value":249}],
                 "layers":[{"id":1,"name":"Render_0","type":"tilelayer","width":4,"height":1,"data":[1,0,1,1]}]}
                """);
            var cells = JObject.Parse("""
                {"map_index":249,"cell_count":4,"walkability":[0,1,4,65],"ground_property":[0,16,32,112],
                 "slope":[4,4,7,4],"height":[0,1,2,3],"tile_id":[0,65535,0,0],"palette":[0,0,0,0],
                 "tile":[0,0,0,0],"flags":[0,0,0,0],"wall_tiles_offset":[0,0,0,0],"wall_tiles":{}}
                """);
            var wall = """{"map_index":249,"count":1,"cell_x":[2],"cell_y":[0],"plane":[0],"x":[2],"y":[0],"gid":[1],"depth_slot":[0],"stack_index":[0]}""";
            var floor = """{"map_index":249,"count":1,"cell_x":[3],"cell_y":[0],"plane":[0],"x":[3],"y":[0],"gid":[1],"depth_slot":[0]}""";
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
            };
            File.WriteAllText(TileMapPath, baked.ToString());
        }

        public JObject ReadTmj() => JObject.Parse(File.ReadAllText(TmjPath));
        public JObject ReadTileMap() => JObject.Parse(File.ReadAllText(TileMapPath));
        public void SaveTmj(JObject map) => File.WriteAllText(TmjPath, map.ToString());
        public void EditTerrain(JObject map, string name, int index, int gid) =>
            ((JArray)map["layers"]!).Single(layer => (string?)layer["name"] == name)["data"]![index] = gid;
        public void Dispose() => Directory.Delete(Root, recursive: true);
    }
}
