using System.IO;
using Alundra.Audio;
using Alundra.Combat;
using Alundra.Entities;
using Alundra.Items;
using Alundra.Maps;
using CasaEngine.Framework.Assets.TileMap;
using Newtonsoft.Json.Linq;
using Xunit;

namespace Alundra.Tests.Combat;

public sealed class TypedDataOracleTests
{
    private const string ExportVariable = "ALUNDRA_TYPED_DATA_REFERENCE";
    private const string HerbIcon = "696ff43f-bb09-52dd-be64-e4095bc84d5d";
    private const string OrcPrefab = "a135a585-ba4d-5807-82b2-dc1b663f2d38";
    private static readonly byte[] OrcResponses = [16, 16, 16, 64, 16, 16, 16, 16, 16, 16, 16];

    [ExportFact]
    public void Herb_tables_and_icon_resolve_to_the_exported_values()
    {
        using var export = CopyReference(
            "AssetInfos.json", @"Data\items-properties.json", @"Data\item-drop-properties.json",
            @"Data\item-icon-index.json", @"Data\inventory-portrait.json", @"Sounds\sfx-manifest.json");

        const int herb = 36;
        using var properties = System.Text.Json.JsonDocument.Parse(File.ReadAllText(Resolve(export.Root, @"Data\items-properties.json")));
        using var drops = System.Text.Json.JsonDocument.Parse(File.ReadAllText(Resolve(export.Root, @"Data\item-drop-properties.json")));
        Assert.Equal(ItemTables.ItemRowCount, properties.RootElement.GetArrayLength());
        Assert.Equal(ItemTables.DropRecordCount, drops.RootElement.GetArrayLength());
        Assert.Equal(new[] { 12, 0, 0, 9, 66 }, properties.RootElement[herb].EnumerateArray().Select(value => value.GetInt32()));
        Assert.Equal(new[] { 1, 52, 0, 9 }, drops.RootElement[herb].EnumerateArray().Select(value => value.GetInt32()));
        var items = new ItemTables(export.Root);
        Assert.Equal(new ushort[] { 12, 0, 0, 9, 66 },
            items.ItemsProperties.Skip(herb * ItemTables.ItemColumnCount).Take(ItemTables.ItemColumnCount));
        Assert.Equal(new byte[] { 1, 52, 0, 9 },
            new[] { items.DropField1[herb], items.DropSoundSfxIndex[herb], items.DropField3[herb], items.DropStockCap[herb] });
        Assert.True(items.TryGetIconAssetId(herb, out var icon));
        Assert.Equal(Guid.Parse(HerbIcon), icon);
        Assert.False(items.TryGetIconAssetId(42, out _));
        export.AssetPath(icon, "sprite");
        CheckGlobalCue(export, items.DropSoundSfxIndex[herb], 21, "f4fddbd7-f17f-5ba9-bbc9-5aba5aba7948");
    }

    [ExportFact]
    public void Orc_uses_map_page_balance_338_at_both_exported_map_thresholds()
    {
        var maps = new[]
        {
            (Number: 18, Placement: 19, Id: "e84d1286-00f3-57e9-9fb7-07a0230dc10e", Stem: @"Maps\Overworld\Overworld 4,1-18\tilemap\Overworld 4,1-18"),
            (Number: 19, Placement: 33, Id: "c8b1d841-0cd6-50de-a853-9208d95da1d3", Stem: @"Maps\Overworld\Overworld 4,2-19\tilemap\Overworld 4,2-19"),
        };
        using var export = CopyReference(["AssetInfos.json", @"Data\sprite-records.json", @"Data\map-sprite-indices.json",
            @"Data\balance.json", @"Maps\sound-group-index.json", @"Sounds\sfx-manifest.json",
            .. maps.SelectMany(map => new[] { map.Stem + ".tileMap", map.Stem + ".tmj" })]);
        var orc = Guid.Parse(OrcPrefab);
        export.AssetPath(orc, "entity");
        var sprites = new SpriteRecordCatalog(export.Root);
        Assert.True(sprites.TryGetPrefab(isMapPage: true, 82, out var mapPrefab));
        Assert.Equal(orc, mapPrefab);
        Assert.False(sprites.TryGetPrefab(isMapPage: false, 82, out var globalPrefab) && globalPrefab == orc);
        Assert.True(sprites.TryGet(orc, out var header));
        Assert.Equal((-10, -7, 0, 20, 14, 32),
            (header.OffsetX, header.OffsetY, header.OffsetZ, header.SizeX, header.SizeY, header.SizeZ));
        Assert.Equal(8, header.BreakEffect);
        Assert.Equal(252, header.Contents);
        Assert.NotNull(header.AnimSets);
        var cue = header.AnimSets[3].Sfx;
        Assert.Equal(29, cue);

        var indices = new MapSpriteIndices(export.Root);
        Assert.True(indices.IsLoaded);
        Assert.False(indices.IsValid(18, 114));
        Assert.True(indices.IsValid(19, 114));
        var groups = new SoundGroupIndexTable(export.Root);
        var balance = new BalanceTables(export.Root);
        var entries = export.Read(@"Data\balance.json")["EntriesBySpriteIndex"]!;
        Assert.Equal(BalanceTables.EntryCount, entries.Count());
        Assert.Equal(JTokenType.Null, entries[338]!["NextLevel"]!.Type);
        foreach (var map in maps)
        {
            var relativePath = export.AssetPath(Guid.Parse(map.Id), "tilemap");
            Assert.Equal(map.Stem + ".tileMap", relativePath);
            var data = new TileMapData();
            data.Load(export.Read(relativePath));
            Assert.Equal(map.Number.ToString(), data.CustomProperties["MapIndex"]);
            Assert.Equal("0", data.CustomProperties[BalanceTables.ThresholdPropertyName]);
            var threshold = BalanceTables.ResolveThreshold(data);
            Assert.Equal(0, threshold);

            var tiled = export.Read(map.Stem + ".tmj");
            var placement = tiled["layers"]!.Single(layer => (string?)layer["name"] == "Entities")["objects"]!
                .Single(obj => (int)obj["id"]! == map.Placement);
            var properties = placement["properties"]!.ToDictionary(p => (string)p["name"]!, p => p["value"]!);
            var index = (int)properties["SpriteTableIndex"];
            Assert.Equal(82, index);
            Assert.NotEqual(0, (int)properties["SpriteDirection"] & 0x80);
            Assert.True(indices.IsValid(map.Number, index));
            var selected = balance.Select(0x100 + index, threshold);
            Assert.NotNull(selected);
            Assert.Same(balance.Entry(338), selected);
            Assert.NotSame(balance.Select(index, threshold), selected);
            Assert.Equal((255, 17, 9, 7614), (selected.Level, selected.RecordSize, selected.MaxHp, selected.FileOffset));
            Assert.Equal(OrcResponses, selected.DamageResponses);
            var attack = Assert.Single(selected.Attacks);
            Assert.Equal((1, 3), (attack.Attribute, attack.Power));
            Assert.Null(selected.Next);
            Assert.True(groups.TryGetGroup(map.Number, out var group));
            Assert.Equal(21, group);
            CheckGlobalCue(export, cue, group, "92ad9323-f83a-5d95-b684-1219fe9e2db7");
        }
    }

    [Fact]
    public void Synthetic_balance_distinguishes_shared_threshold_chains_physical_followers_and_missing_entries()
    {
        using var fixture = new PrivateExport();
        Directory.CreateDirectory(Path.Combine(fixture.Root, "Data"));
        var last = Record(130, 255, 23);
        last["Unmapped"] = JObject.Parse("""{"flags":[true,null,"01",{"scale":1.5}]}""");
        var chain = Record(100, 4, 9, last);
        var entries = new JArray(chain, JValue.CreateNull(), Record(115, 3, 17),
            Record(70, 4, 12, (JObject)last.DeepClone()), last.DeepClone(), Record(85, 2, 19));
        var balance = new JObject { ["EntriesBySpriteIndex"] = entries };
        var path = Resolve(fixture.Root, @"Data\balance.json");
        File.WriteAllText(path, balance.ToString());
        var rawEntries = fixture.Read(@"Data\balance.json")["EntriesBySpriteIndex"]!;
        Assert.True(JToken.DeepEquals(last["Unmapped"], rawEntries[3]!["NextLevel"]!["Unmapped"]));

        var tables = new BalanceTables(fixture.Root);
        foreach (var (index, offset, hp, follower, followerHp) in new[] { (0, 100, 9, 2, 17), (3, 70, 12, 5, 19) })
        {
            var first = tables.Select(index, 4);
            Assert.NotNull(first);
            Assert.Equal((offset, hp), (first.FileOffset, first.MaxHp));
            var next = tables.Select(index, 5);
            Assert.NotNull(next);
            Assert.Same(first.Next, next);
            Assert.Equal((130, 23), (next.FileOffset, next.MaxHp));
            Assert.NotNull(first.Following);
            Assert.Same(tables.Entry(follower), first.Following);
            Assert.Equal(offset + first.RecordSize, first.Following.FileOffset);
            Assert.Equal(followerHp, first.ByteAt(first.RecordSize + 2));
        }
        Assert.Null(tables.Select(1, 0));
        Assert.Null(tables.Select(511, 0));

        static JObject Record(int offset, int level, int hp, JObject? next = null) => new()
        {
            ["FileOffset"] = offset,
            ["BalanceLevel"] = level,
            ["RecordSize"] = 15,
            ["MaxHp"] = hp,
            ["DamageResponses"] = new JArray(Enumerable.Repeat(16, 11)),
            ["Attacks"] = new JArray(),
            ["NextLevel"] = (JToken?)next ?? JValue.CreateNull(),
        };
    }

    private static void CheckGlobalCue(PrivateExport export, int cue, int group, string expectedTone)
    {
        Assert.True(new SfxBank(export.Root).TryResolve(cue, group, out var resolution));
        Assert.Equal((-1, -1, cue), (resolution.RequestedVabId, resolution.VabId, resolution.ResolvedId));
        var tone = Assert.Single(resolution.Tones);
        Assert.Equal(Guid.Parse(expectedTone), tone.AssetId);
        Assert.Equal(@"Sounds\" + tone.File, export.AssetPath(tone.AssetId, "wav"));
    }

    private static PrivateExport CopyReference(params string[] files)
    {
        var export = new PrivateExport();
        try
        {
            var source = Path.GetFullPath(Environment.GetEnvironmentVariable(ExportVariable)!);
            foreach (var file in files)
            {
                var destination = Resolve(export.Root, file);
                Directory.CreateDirectory(Path.GetDirectoryName(destination)!);
                File.Copy(Resolve(source, file), destination);
            }
            return export;
        }
        catch
        {
            export.Dispose();
            throw;
        }
    }

    private static string Resolve(string root, string relative)
        => Path.Combine(root, relative.Replace('\\', Path.DirectorySeparatorChar));

    private sealed class PrivateExport : IDisposable
    {
        private readonly DirectoryInfo _directory = Directory.CreateTempSubdirectory("alundra-typed-data-oracle-");
        private JObject? _catalog;

        public string Root => _directory.FullName;

        public JObject Read(string relative) => JObject.Parse(File.ReadAllText(Resolve(Root, relative)));

        public string AssetPath(Guid id, string type)
        {
            var catalog = _catalog ??= Read("AssetInfos.json");
            var entry = Assert.Single(catalog["asset_infos"]!, asset => Guid.Parse((string)asset["id"]!) == id);
            Assert.Equal(type, (string?)entry["asset_type"]);
            return (string)entry["file_name"]!;
        }

        public void Dispose() => _directory.Delete(recursive: true);
    }

    private sealed class ExportFactAttribute : FactAttribute
    {
        public ExportFactAttribute()
        {
            if (string.IsNullOrWhiteSpace(Environment.GetEnvironmentVariable(ExportVariable)))
            {
                Skip = $"Set {ExportVariable} to a reference project export.";
            }
        }
    }
}
