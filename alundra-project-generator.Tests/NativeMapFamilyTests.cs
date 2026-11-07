using System.Reflection;
using System.Runtime.CompilerServices;
using System.Text.Json;
using AlundraCasaEngineProjectConverter;
using AlundraCasaEngineProjectConverter.Readers;
using AlundraCasaEngineProjectConverter.Writers;
using AlundraDataExtractor;
using AlundraEngine.DatasBin;
using AlundraExtraction;
using Xunit;

namespace AlundraProjectGenerator.Tests;

/// <summary>
/// Plan task T7.1b (D1): the native maps (data/map_{id}.json) read from the GameMap objects. The analyser objects are built by
/// their own constructors from small byte layouts (or, for the large aggregates, without a constructor and with their fields
/// set), then every converted reader is compared with the reference it replaced: the JSON reader of the commit before T7.1b
/// (JsonReferenceReaders.cs), applied to the serialization of the same object with the extractor's own serializer. The 483
/// French maps are covered by NativeMapRealDiscTests and the whole project by the end-to-end test.
/// </summary>
public class NativeMapFamilyTests
{
    // ---- builders ----

    internal static T Uninitialized<T>() => (T)RuntimeHelpers.GetUninitializedObject(typeof(T));

    internal static void SetField(object target, string name, object? value) =>
        target.GetType().GetField(name, BindingFlags.Instance | BindingFlags.Public | BindingFlags.NonPublic)!.SetValue(target, value);

    private static BinaryReader Reader(params byte[] bytes) => new(new MemoryStream(bytes));

    /// <summary>A game map whose Map holds the given tiles (no other member is set).</summary>
    internal static GameMap MapWithTiles(params MapTile[] tiles)
    {
        var map = Uninitialized<Map>();
        SetField(map, nameof(Map.MapTiles), tiles);
        var gameMap = Uninitialized<GameMap>();
        gameMap.Map = map;
        return gameMap;
    }

    private static LiningInfos Infos(byte enabled, byte animNum, byte mode0, byte mode1, byte bgColorA)
    {
        using var reader = Reader(enabled, animNum, mode0, mode1, 1, 2, 3, bgColorA);
        return new LiningInfos(reader);
    }

    private static ScrollParameters BuildScroll(LiningInfos infos, bool hasGraphics, uint overlay)
    {
        var scroll = Uninitialized<ScrollParameters>();
        var data = new byte[64];
        for (var index = 0; index < data.Length; index++)
        {
            data[index] = (byte)(index * 7 + 3);
        }

        SetField(scroll, nameof(ScrollParameters.Data), data);
        SetField(scroll, nameof(ScrollParameters.DataSize), data.Length);
        scroll.Graphics = 16;
        scroll.Layers = [0, 0];
        scroll.Overlay = overlay;
        scroll.HasGraphics = hasGraphics;
        scroll.Infos = infos;
        scroll.TileSheetImageData = [1, 2, 0xFF, 0x80];
        scroll.PaletteWords = [[0x0000, 0x7FFF, 0x8001], [0xFFFF]];
        scroll.WaveLut = [5, -6, 70000];
        using (var layer0 = Reader(0, 3, 2, 1))
        using (var layer1 = Reader(0, 9, 0, 0))
        {
            scroll.LayerInfos = [new LayerInfos(layer0), new LayerInfos(layer1)];
        }

        using (var scrollar0 = Reader(0xFF, 2, 3, 0xFD, 0x80, 0x7F, 1, 0xFE))
        {
            scroll.Scrollars = [new ScrollScreen(scrollar0), new ScrollScreen()];
        }

        using (var cellular1 = Reader(1, 2, 3, 4, 5, 6, 7, 8))
        {
            scroll.Cellulars = [new Cellular(), new Cellular(cellular1)];
        }

        using var cell = Reader(2, 10, 20, 30, 40, 4, 0xFE, 0xFF, 0x00, 0x80, 0xFF, 2, 0x81, 7, 0xFE, 3, 0x80, 0x7F, 99, 98);
        scroll.Cells = [[], [new Cell(cell)]];
        return scroll;
    }

    private static GameMap WithScroll(ScrollParameters? scroll)
    {
        var gameMap = Uninitialized<GameMap>();
        gameMap.ScrollParameters = scroll!;
        return gameMap;
    }

    private static JsonDocument Serialized(GameMap gameMap) => JsonDocument.Parse(ExtractionJson.Serialize(gameMap));

    private static string Json(object value) => JsonSerializer.Serialize(value);

    private static void AssertSameBackdrop(GameMap gameMap)
    {
        using var json = Serialized(gameMap);
        var expected = JsonBackdropReference.Read(json.RootElement, 12);
        var actual = BackdropReader.Read(gameMap, 12);

        Assert.Equal(Json(expected.Document), Json(actual.Document));
        Assert.Equal(expected.TileSheetImageData, actual.TileSheetImageData);
        Assert.Equal(expected.PaletteWords.Length, actual.PaletteWords.Length);
        for (var index = 0; index < expected.PaletteWords.Length; index++)
        {
            Assert.Equal(expected.PaletteWords[index], actual.PaletteWords[index]);
        }

        Assert.Equal(expected.Data, actual.Data);
        Assert.Equal(expected.HasGraphics, actual.HasGraphics);
        Assert.Equal(expected.Graphics, actual.Graphics);
        Assert.Equal(expected.LayerIsTiles, actual.LayerIsTiles);
    }

    // ---- backdrops ----

    [Fact]
    public void BackdropReader_reads_a_tiles_layer_a_cellular_layer_the_overlay_and_the_wave_table_as_the_json_reader_did()
    {
        var scroll = BuildScroll(Infos(1, 4, 1, 2, 2), hasGraphics: true, overlay: 8);
        var gameMap = WithScroll(scroll);
        AssertSameBackdrop(gameMap);

        var result = BackdropReader.Read(gameMap, 12);
        var document = result.Document;
        Assert.True(document.Enabled);
        Assert.Equal(4, document.AnimNum);
        Assert.True(document.OverlayEnabled);
        Assert.Equal(2, document.OverlayBlendMode);
        Assert.Equal([5, -6, 70000], document.WaveLut);
        Assert.Equal(scroll.Data[8], document.OverlayColorR);
        Assert.Equal("Tiles", document.Layers[0].Mode);
        Assert.Equal(-1, document.Layers[0].Scrollar!.FactorXNum);
        Assert.Equal(-128, document.Layers[0].Scrollar!.ScrollXSpeed);
        Assert.Equal(127, document.Layers[0].Scrollar!.ScrollXPeriod);
        Assert.True(document.Layers[0].Ground);
        Assert.Equal("Cellular", document.Layers[1].Mode);
        var cell = Assert.Single(document.Layers[1].Cellular!.Cells);
        Assert.Equal(-2, cell.X0);
        Assert.Equal(-32768, cell.Y0);
        Assert.Equal(-1, cell.CamXNum);
        Assert.Equal(-128, cell.DY);
        Assert.Equal(127, cell.PeriodY);
        Assert.Equal([true, false], result.LayerIsTiles);
        Assert.Equal(16, result.Graphics);
        Assert.NotSame(scroll.Data, result.Data); // the result owns its arrays
    }

    [Fact]
    public void BackdropReader_matches_the_json_reader_for_a_disabled_map_a_missing_scroll_and_the_graphics_and_overlay_gates()
    {
        AssertSameBackdrop(WithScroll(null)); // no ScrollParameters
        Assert.False(BackdropReader.Read(WithScroll(null), 3).Document.Enabled);
        AssertSameBackdrop(WithScroll(BuildScroll(Infos(0, 0, 0, 0, 0), hasGraphics: true, overlay: 8))); // not enabled
        AssertSameBackdrop(WithScroll(BuildScroll(Infos(1, 1, 1, 1, 0), hasGraphics: false, overlay: 8))); // tiles without graphics: no layer texture
        AssertSameBackdrop(WithScroll(BuildScroll(Infos(1, 1, 0, 0, 1), hasGraphics: true, overlay: 62))); // overlay pointer 62 + 3 > 64: tint disabled
        Assert.False(BackdropReader.Read(WithScroll(BuildScroll(Infos(1, 1, 0, 0, 1), hasGraphics: true, overlay: 62)), 3).Document.OverlayEnabled);
        AssertSameBackdrop(WithScroll(BuildScroll(Infos(1, 1, 2, 2, 5), hasGraphics: true, overlay: 0)));
    }

    // ---- event codes ----

    private static GameMap WithEventCodes(bool withHeader, bool withEventCodes)
    {
        var spriteInfo = Uninitialized<SpriteInfo>();
        if (withHeader)
        {
            var header = Uninitialized<SpriteInfoHeader>();
            var value = 100;
            foreach (var name in new[]
            {
                "EventCodeAddress", "EventCodesAPointer", "EventCodesASize", "EventCodesBPointer", "EventCodesBSize", "EventCodesCPointer",
                "EventCodesCSize", "EventCodesDPointer", "EventCodesDSize", "EventCodesEPointer", "EventCodesESize", "EventCodesFPointer",
                "EventCodesFSize", "EventCodesFAndRemainingSize",
            })
            {
                SetField(header, name, value++);
            }

            SetField(spriteInfo, nameof(SpriteInfo.Header), header);
        }

        if (withEventCodes)
        {
            var eventCodes = Uninitialized<SpriteInfoEventCodes>();
            SetField(eventCodes, nameof(SpriteInfoEventCodes.EventCodesATable), new short[] { 1, -2, 32767, -32768 });
            SetField(eventCodes, nameof(SpriteInfoEventCodes.EventCodesBTable), Array.Empty<short>());
            SetField(eventCodes, nameof(SpriteInfoEventCodes.EventCodesCTable), new short[] { 3 });
            SetField(eventCodes, nameof(SpriteInfoEventCodes.EventCodesDTable), new short[] { 4, 5 });
            SetField(eventCodes, nameof(SpriteInfoEventCodes.EventCodesETable), new short[] { 6 });
            SetField(eventCodes, nameof(SpriteInfoEventCodes.EventCodesFTable), new short[] { -7, 8 });
            SetField(eventCodes, nameof(SpriteInfoEventCodes.Codes), new byte[] { 0, 1, 127, 128, 255 });
            SetField(spriteInfo, nameof(SpriteInfo.EventCodes), eventCodes);
        }

        var gameMap = Uninitialized<GameMap>();
        gameMap.SpriteInfo = spriteInfo;
        return gameMap;
    }

    [Theory]
    [InlineData(true, true)]
    [InlineData(true, false)]
    [InlineData(false, true)]
    [InlineData(false, false)]
    public void EventCodeReader_matches_the_json_reader_including_the_absent_header_and_tables(bool withHeader, bool withEventCodes)
    {
        var gameMap = WithEventCodes(withHeader, withEventCodes);
        using var json = Serialized(gameMap);
        var expected = JsonEventCodeReference.Read(json.RootElement, 9);
        var actual = EventCodeReader.Read(gameMap, 9);
        Assert.Equal(Json(expected), Json(actual));

        if (withHeader && withEventCodes)
        {
            Assert.Equal(101, actual.Header.EventCodesAPointer);
            Assert.Equal(113, actual.Header.EventCodesFAndRemainingSize);
            Assert.Equal([1, -2, 32767, -32768], actual.EventCodesATable);
            Assert.Equal([0, 1, 127, 128, 255], actual.Codes);
        }
    }

    [Fact]
    public void EventCodeReader_reads_a_map_without_sprite_info_as_an_empty_document()
    {
        var gameMap = Uninitialized<GameMap>();
        using var json = Serialized(gameMap);
        Assert.Equal(Json(JsonEventCodeReference.Read(json.RootElement, 4)), Json(EventCodeReader.Read(gameMap, 4)));
        Assert.Empty(EventCodeReader.Read(gameMap, 4).Codes);
    }

    // ---- wall tiles (cell metadata) ----

    [Fact]
    public void CellMetadataReader_reads_the_wall_tile_stacks_of_the_map_tiles_as_the_json_reader_did()
    {
        var plain = new MapTile();
        var withWalls = new MapTile { WallTiles = new WallTiles { Offset = -3, Count = 3, Tiles = [0, 65535, 4097] } };
        var empty = new MapTile { WallTiles = new WallTiles { Offset = 127, Count = 0, Tiles = [] } };
        var gameMap = MapWithTiles(plain, withWalls, empty, new MapTile { WallTiles = new WallTiles { Offset = 1, Count = 1, Tiles = [9] } });

        var companion = new AlundraTiledCompanionJson
        {
            MapIndex = 5, Width = 3, Height = 1,
            Cells = [new AlundraCellJson(), new AlundraCellJson(), new AlundraCellJson()],
        };

        var document = CellMetadataReader.Read(companion, gameMap, 5);

        // The reader stops at the companion's cell count (the fourth tile is beyond it), like the JSON reader.
        using var json = Serialized(gameMap);
        var reference = new CellMetadataDocument { CellCount = 3 };
        JsonWallTileReference.MergeWallTiles(reference, json);
        Assert.Equal(Json(reference.WallTiles), Json(document.WallTiles));
        Assert.Equal(["1", "2"], document.WallTiles.Keys.OrderBy(key => key, StringComparer.Ordinal));
        Assert.Equal(-3, document.WallTiles["1"].Offset);
        Assert.Equal([0, 65535, 4097], document.WallTiles["1"].Tiles);
        Assert.Equal(127, document.WallTiles["2"].Offset);
        Assert.Empty(document.WallTiles["2"].Tiles);
    }

    [Fact]
    public void CellMetadataReader_fails_loudly_when_the_game_map_has_no_map_or_no_tiles()
    {
        var companion = new AlundraTiledCompanionJson { MapIndex = 1, Width = 0, Height = 0, Cells = [] };
        Assert.Throws<InvalidOperationException>(() => CellMetadataReader.Read(companion, Uninitialized<GameMap>(), 1));
        Assert.Throws<InvalidOperationException>(() => CellMetadataReader.Read(companion, MapWithNullTiles(), 1));
        Assert.Throws<ArgumentNullException>(() => CellMetadataReader.Read(companion, null!, 1));

        static GameMap MapWithNullTiles()
        {
            var map = Uninitialized<Map>();
            var gameMap = Uninitialized<GameMap>();
            gameMap.Map = map;
            return gameMap;
        }
    }

    // ---- world object counters ----

    private static SiEntityRecord Entity(byte isEnabled)
    {
        var bytes = new byte[20];
        bytes[4] = isEnabled;
        using var reader = Reader(bytes);
        return new SiEntityRecord(reader, 0);
    }

    private static Portal PortalTo(short destMapId)
    {
        var bytes = new byte[12];
        BitConverter.GetBytes(destMapId).CopyTo(bytes, 4);
        using var reader = Reader(bytes);
        return new Portal(reader);
    }

    private static GameMap WithCountedObjects(SiEntityRecord?[] entities, SiMapEventRecord?[] records, Portal?[] portals)
    {
        var spriteInfo = Uninitialized<SpriteInfo>();
        var entityHolder = Uninitialized<SpriteInfoEntities>();
        SetField(entityHolder, nameof(SpriteInfoEntities.Entities), entities);
        SetField(spriteInfo, nameof(SpriteInfo.Entities), entityHolder);
        var eventHolder = Uninitialized<SpriteInfoMapEvents>();
        SetField(eventHolder, nameof(SpriteInfoMapEvents.Records), records);
        SetField(spriteInfo, nameof(SpriteInfo.MapEvents), eventHolder);
        var info = Uninitialized<GameMapInfo>();
        SetField(info, nameof(GameMapInfo.Portals), portals);

        var gameMap = Uninitialized<GameMap>();
        gameMap.SpriteInfo = spriteInfo;
        gameMap.Info = info;
        return gameMap;
    }

    [Fact]
    public void MapObjectCounts_counts_the_non_null_entities_enabled_entities_map_events_and_portals_with_a_destination_as_the_json_reader_did()
    {
        using var eventReader = Reader(1, 2, 3, 4, 5, 6, 7, 8);
        var gameMap = WithCountedObjects(
            [Entity(1), null, Entity(0), Entity(255), null],
            [null, new SiMapEventRecord(eventReader), null],
            [PortalTo(0), PortalTo(-1), null, PortalTo(482), PortalTo(0)]);

        using var json = Serialized(gameMap);
        var expected = JsonObjectCountReference.Count(json.RootElement);
        var actual = WorldWriter.MapObjectCounts.Read(gameMap);

        Assert.Equal(expected, actual);
        Assert.Equal(new WorldWriter.MapObjectCounts(Entities: 3, EntitiesEnabled: 2, Portals: 2, MapEvents: 1), actual);
    }

    [Fact]
    public void MapObjectCounts_of_a_map_without_those_members_is_zero()
    {
        var actual = WorldWriter.MapObjectCounts.Read(Uninitialized<GameMap>());
        Assert.Equal(new WorldWriter.MapObjectCounts(0, 0, 0, 0), actual);
    }

    // ---- strings ----

    [Fact]
    public void ReadMapStrings_of_a_map_keeps_the_order_the_nulls_and_the_padding()
    {
        var gameMap = Uninitialized<GameMap>();
        gameMap.Strings = ["Un Nouveau Depart   ", null!, "éè", ""];
        using var json = Serialized(gameMap);

        var expected = json.RootElement.GetProperty("Strings").EnumerateArray()
            .Select(element => element.ValueKind == JsonValueKind.Null ? null : element.GetString()).ToList();
        Assert.Equal(expected, StringTableReader.ReadMapStrings(gameMap.Strings));
        Assert.Equal(4, StringTableReader.ReadMapStrings(gameMap.Strings).Count);
        Assert.Empty(StringTableReader.ReadMapStrings(Uninitialized<GameMap>().Strings));
    }

    // ---- the consumer and the writers' lookup ----

    [Fact]
    public void The_writers_find_a_map_through_the_holder_and_report_a_missing_one_without_a_file_name()
    {
        var report = new ConversionReport();
        var outputDirectory = Path.Combine(Path.GetTempPath(), "alundra-generator-native-" + Guid.NewGuid().ToString("N"));
        try
        {
            var data = new SpriteFamilyData(Uninitialized<GameMap>(), SpriteSheetSource.FromBytes([0x89]), null, new Dictionary<int, MapSpriteData>());
            var locations = new Dictionary<int, MapLocation>();
            EventCodeWriter.ConvertEvents(data, outputDirectory, [3], locations, report);

            Assert.Contains("map_3: the game map was not extracted.", report.Warnings);
            Assert.Empty(report.Errors);
            Assert.False(Directory.Exists(outputDirectory));
        }
        finally
        {
            if (Directory.Exists(outputDirectory))
            {
                Directory.Delete(outputDirectory, recursive: true);
            }
        }
    }
}
