using System.Reflection;
using System.Runtime.CompilerServices;
using System.Text.Json;
using AlundraCasaEngineProjectConverter;
using AlundraCasaEngineProjectConverter.Readers;
using AlundraCasaEngineProjectConverter.Writers;
using AlundraEngine.DatasBin;
using AlundraExtraction;
using Xunit;

namespace AlundraProjectGenerator.Tests;

/// <summary>
/// Plan task T6.1b (P8): the sprites, effects and portraits family read from the analyser objects, and its paths gone from the
/// store. The analyser objects are built from small hand-made byte layouts by the analyser's own constructors (SpriteRecord,
/// SpriteEffectRecord, MapEffectRecord, SiImage), so the reader is checked against real analyser types without a disc; the
/// comparison with project A is SpriteFamilyRealDiscTests and the end-to-end test.
/// </summary>
public class SpriteFamilyTests
{
    private static readonly string Root = Path.GetFullPath(@"C:\virtual-input\Alundra.cue");

    private static string Under(string relative) => Path.Combine(Root, relative.Replace('/', Path.DirectorySeparatorChar));

    private static readonly byte[] Png = [0x89, 0x50, 0x4E, 0x47];

    // ---- byte layouts ----

    private static readonly byte[] ImageA =
    [
        0x01, 0x02, 10, 20, 16, 24, 0xFC, 0xFB, 0x04, 0xFB, 0xFC, 0x05, 0x04, 0x05,
    ];

    // Mirrored horizontally (X1 > X2).
    private static readonly byte[] ImageB =
    [
        0x03, 0x05, 30, 40, 8, 8, 0x04, 0xFB, 0xFC, 0xFB, 0x04, 0x05, 0xFC, 0x05,
    ];

    /// <summary>
    /// One sprite record at offset 0 of a 160-byte stream: the 32-byte header, one animation set (down only), one animation of
    /// two displayed frames and a terminator (the first frame without collision, the second with one, both on one image set of two
    /// images at 124) and the collision volume at 100. <paramref name="offsetX"/> is the body box's OffsetX byte.
    /// </summary>
    private static SpriteRecord BuildSpriteRecord(int sector5Id, byte offsetX)
    {
        var buffer = new byte[160];
        PutInt32(buffer, 0, 32); // AnimationOffsetsPointer
        PutInt32(buffer, 4, 46); // AnimationsPointer
        PutInt32(buffer, 8, 100); // FrameCollisionPointer
        PutInt32(buffer, 12, 120); // FramesPointer
        Put(buffer, 16, 1, 2, 0x80, 4, 5, 6, 7, 8, offsetX, 0xFE, 0xFF, 10, 11, 12, 13, 14);

        // The animation set: down at 0, the other directions absent; Speed 300, Unknown 0xFE, Flags 0xFF, Sfx 9, Acceleration 7.
        Put(buffer, 32, 0x00, 0x00, 0xFF, 0xFF, 0xFF, 0xFF, 0xFF, 0xFF, 0x2C, 0x01, 0xFE, 0xFF, 9, 7);

        // The animation at 46: frame 0 (delay 0x84, no collision, image set pointer 4), frame 1 (delay 0x85, collision 0), terminator.
        Put(buffer, 46, 0x84, 0xFF, 0xFF, 0x02, 0x00, 0x85, 0x00, 0x00, 0x02, 0x00, 0x00, 0x82);

        // The collision volume at 100: offset (-1, -2, -3), size 4 x 5 x 6.
        Put(buffer, 100, 0xFF, 0xFE, 0xFD, 4, 5, 6);

        // The image set at 120 + 4: depth sort value 2, two images.
        Put(buffer, 124, 2, 2);
        Put(buffer, 126, ImageA);
        Put(buffer, 140, ImageB);

        using var reader = new BinaryReader(new MemoryStream(buffer));
        var record = new SpriteRecord(reader, 0, sector5Id, 0x1000, 0x2000);

        // Where the extractor's packing would have put the quads in the exported sheet.
        var images = record.AnimSets[0].PreloadedAnims[0].Frames[0].Images.Images;
        images[0].AtlasX = 100;
        images[0].AtlasY = 200;
        images[1].AtlasX = 108;
        images[1].AtlasY = 216;
        return record;
    }

    /// <summary>One effect table at offset 0 of a 32-byte stream: two animations (the first loops, the second is destroyed), one image set.</summary>
    private static SpriteEffectRecord BuildEffectTable()
    {
        var buffer = new byte[32];
        Put(buffer, 0, 0x04, 0x00, 0x08, 0x00); // offsets: 4 (-> two cases) and 8
        Put(buffer, 4, 0x83, 0x08, 0x00, 0x01); // animation 0: one displayed frame (3 ticks, image set 16), then "loop" (a lone 1)
        Put(buffer, 8, 0x85, 0x08, 0x00, 0x00, 0x00); // animation 1: 5 ticks, then "destroy" (a 0 and its value)
        Put(buffer, 16, 3, 1); // image set: depth sort value 3, one image
        Put(buffer, 18, 0x18, 0x02, 5, 6, 8, 9, 0xFC, 0xFB, 0x04, 0xFB, 0xFC, 0x05, 0x04, 0x05);

        using var reader = new BinaryReader(new MemoryStream(buffer));
        var record = new SpriteEffectRecord(reader, 0, 0x8001, 0, 0);
        foreach (var animation in record.PreloadedAnims)
        {
            foreach (var image in animation.Frames.Where(frame => frame.Images is not null).SelectMany(frame => frame.Images.Images))
            {
                image.AtlasX = 11;
                image.AtlasY = 22;
            }
        }

        return record;
    }

    private static MapEffectRecord BuildMapEffectRecord()
    {
        using var reader = new BinaryReader(new MemoryStream([1, 2, 3, 4, 0xC0, 5, 6, 7, 8, 9, 0, 0]));
        return new MapEffectRecord(reader);
    }

    private static SiImage BuildImage(byte[] bytes)
    {
        using var reader = new BinaryReader(new MemoryStream(bytes));
        return new SiImage(reader);
    }

    private static void Put(byte[] buffer, int offset, params byte[] bytes) => Array.Copy(bytes, 0, buffer, offset, bytes.Length);

    private static void PutInt32(byte[] buffer, int offset, int value) => Array.Copy(BitConverter.GetBytes(value), 0, buffer, offset, 4);

    private static T Uninitialized<T>() => (T)RuntimeHelpers.GetUninitializedObject(typeof(T));

    private static void SetField(object target, string name, object? value) =>
        target.GetType().GetField(name, BindingFlags.Instance | BindingFlags.Public | BindingFlags.NonPublic)!.SetValue(target, value);

    private static GameMap BuildMap(
        SpriteRecord?[] records, int[]? spriteTable, MapEffectRecord[]? mapEffects = null, SpriteEffectRecord?[]? effectTables = null)
    {
        var spriteInfo = Uninitialized<SpriteInfo>();
        SetField(spriteInfo, nameof(SpriteInfo.SpriteRecords), records);
        SetField(spriteInfo, nameof(SpriteInfo.SpriteTable), spriteTable);
        SetField(spriteInfo, nameof(SpriteInfo.MapEffectRecords), mapEffects ?? []);
        SetField(spriteInfo, nameof(SpriteInfo.SpriteEffectRecords), effectTables ?? []);

        var map = Uninitialized<GameMap>();
        map.SpriteInfo = spriteInfo;
        return map;
    }

    private static SpriteFamilyData BuildData(GameMap alundraMap, params (int Id, GameMap Map)[] maps) =>
        new(
            alundraMap, Png, null,
            maps.ToDictionary(entry => entry.Id, entry => new MapSpriteData(entry.Id, entry.Map, Png, null)));

    // ---- sprite banks ----

    [Fact]
    public void SpriteBankReader_maps_every_member_of_a_sprite_record_and_keeps_the_numeric_widths_and_nulls()
    {
        var record = BuildSpriteRecord(7, 0xFD); // OffsetX = -3
        record.DialoguePortrait = BuildImage(ImageB);
        var map = BuildMap([null, record, null], [-1, 5, -1]);
        var alundra = BuildMap([], null);
        alundra.InventoryPortrait = BuildImage(ImageA);
        var report = new ConversionReport();
        var valid = new SortedDictionary<int, IReadOnlyList<int>>();

        var banks = SpriteBankReader.ReadAllBanks(BuildData(alundra, (3, map)), report, valid);

        Assert.Empty(report.Errors);
        Assert.Empty(report.Warnings);
        Assert.Equal([1], valid[3]);
        var bank = Assert.Single(banks);
        Assert.Equal((7, false, 3, "map_3_spritesheet.png", "7"), (bank.Sector5Id, bank.IsAlundraBank, bank.SourceMapIndex, bank.SourceSpritesheetFileName, bank.BankKey));

        var animSetHeader = Assert.Single(bank.AnimSetHeaders);
        Assert.Equal((300, 7, 255, 254, 9, -2), (animSetHeader.Speed, animSetHeader.Acceleration, animSetHeader.Flags, animSetHeader.Unknown, animSetHeader.Sfx, animSetHeader.IsZForceApplied));

        Assert.Equal((-3, -2, -1, 10, 11, 12), (bank.BodyBox!.OffsetX, bank.BodyBox.OffsetY, bank.BodyBox.OffsetZ, bank.BodyBox.SizeX, bank.BodyBox.SizeY, bank.BodyBox.SizeZ));
        var header = bank.Header;
        Assert.Equal((1, 2, 0x80, 4, 5, 6, 7, 8), (header.MoreFlags, header.CanPickup, header.FlagsPortraitShadowType, header.ProgramLoad, header.ProgramTick, header.ProgramTouch, header.ProgramDeactivate, header.ProgramInteract));
        Assert.Equal((-3, -2, -1, 10, 11, 12, 13, 14), (header.OffsetX, header.OffsetY, header.OffsetZ, header.SizeX, header.SizeY, header.SizeZ, header.BreakEffect, header.Contents));

        var directions = Assert.Single(bank.AnimSets);
        Assert.Equal(4, directions.Length);
        Assert.Null(directions[1]);
        Assert.Null(directions[2]);
        Assert.Null(directions[3]);
        var frames = directions[0]!.Frames;
        Assert.Equal(3, frames.Count);

        Assert.Equal((4, 0x84, 255, 2, false), (frames[0].DelayFrames, frames[0].TerminatorCode, frames[0].TransformIndexLow, frames[0].Idsv, frames[0].IsTerminator));
        Assert.Null(frames[0].Collision);
        Assert.Equal(2, frames[0].Quads.Count);
        var quad = frames[0].Quads[0];
        Assert.Equal((1, 2, 100, 200, 16, 24), (quad.Spritesheet, quad.Palette, quad.AtlasX, quad.AtlasY, quad.Width, quad.Height));
        Assert.Equal((-4, -5, 4, -5, -4, 5, 4, 5), (quad.X1, quad.Y1, quad.X2, quad.Y2, quad.X3, quad.Y3, quad.X4, quad.Y4));
        Assert.Equal(map.SpriteInfo.SpriteRecords[1]!.AnimSets[0].PreloadedAnims[0].Frames[0].Images.Images[0].Signature, quad.Signature);
        var mirrored = frames[0].Quads[1];
        Assert.Equal((3, 5, 108, 216, 8, 8, 4, -4), (mirrored.Spritesheet, mirrored.Palette, mirrored.AtlasX, mirrored.AtlasY, mirrored.Width, mirrored.Height, mirrored.X1, mirrored.X2));

        Assert.Equal((5, 0x85, 0, 2), (frames[1].DelayFrames, frames[1].TerminatorCode, frames[1].TransformIndexLow, frames[1].Idsv));
        var collision = frames[1].Collision!;
        Assert.Equal((-1, -2, -3, 4, 5, 6), (collision.OffsetX, collision.OffsetY, collision.OffsetZ, collision.Width, collision.Depth, collision.Height));

        Assert.Equal((0, 0, 130, 0, true), (frames[2].DelayFrames, frames[2].TerminatorCode, frames[2].TransformIndexLow, frames[2].Idsv, frames[2].IsTerminator));
        Assert.Null(frames[2].Collision);

        var portrait = bank.DialoguePortrait!;
        Assert.Equal((3, 5, 8, 8), (portrait.Spritesheet, portrait.Palette, portrait.Width, portrait.Height));
        Assert.Equal(4, portrait.X1);

        var inventory = SpriteBankReader.ReadInventoryPortrait(alundra)!;
        Assert.Equal((1, 2, 16, 24), (inventory.Spritesheet, inventory.Palette, inventory.Width, inventory.Height));
        alundra.InventoryPortrait = null;
        Assert.Null(SpriteBankReader.ReadInventoryPortrait(alundra));
    }

    [Fact]
    public void SpriteBankReader_agrees_with_the_serialized_JSON_member_chain_it_replaces()
    {
        var record = BuildSpriteRecord(7, 0xFD);
        var map = BuildMap([null, record, null], [-1, 5, -1]);
        using var document = JsonDocument.Parse(ExtractionJson.Serialize(map));

        var jsonRecord = document.RootElement.GetProperty("SpriteInfo").GetProperty("SpriteRecords")[1];
        Assert.Equal(JsonValueKind.Null, document.RootElement.GetProperty("SpriteInfo").GetProperty("SpriteRecords")[0].ValueKind);
        var jsonHeader = jsonRecord.GetProperty("Header");
        var jsonAnimSet = jsonRecord.GetProperty("AnimSets")[0];
        var jsonFrames = jsonAnimSet.GetProperty("PreloadedAnims")[0].GetProperty("Frames");
        var jsonQuad = jsonFrames[0].GetProperty("Images").GetProperty("Images")[0];

        var bank = Assert.Single(SpriteBankReader.ReadAllBanks(BuildData(BuildMap([], null), (3, map)), new ConversionReport()));

        Assert.Equal(jsonHeader.GetProperty("Sector5Id").GetInt32(), bank.Sector5Id);
        Assert.Equal(jsonHeader.GetProperty("OffsetX").GetInt32(), bank.Header.OffsetX);
        Assert.Equal(jsonHeader.GetProperty("Contents").GetInt32(), bank.Header.Contents);
        Assert.Equal(jsonAnimSet.GetProperty("IsZForceApplied").GetInt32(), bank.AnimSetHeaders[0].IsZForceApplied);
        Assert.Equal(jsonAnimSet.GetProperty("Speed").GetInt32(), bank.AnimSetHeaders[0].Speed);
        Assert.Equal(jsonFrames[1].GetProperty("Delay").GetInt32(), bank.AnimSets[0][0]!.Frames[1].TerminatorCode);
        Assert.Equal(JsonValueKind.Null, jsonFrames[0].GetProperty("CollisionData").ValueKind);
        Assert.Equal(JsonValueKind.Null, jsonFrames[2].GetProperty("Images").ValueKind);
        Assert.Equal(jsonQuad.GetProperty("AtlasX").GetInt32(), bank.AnimSets[0][0]!.Frames[0].Quads[0].AtlasX);
        Assert.Equal(jsonQuad.GetProperty("Swidth").GetInt32(), bank.AnimSets[0][0]!.Frames[0].Quads[0].Width);
        Assert.Equal(jsonQuad.GetProperty("Y1").GetInt32(), bank.AnimSets[0][0]!.Frames[0].Quads[0].Y1);
        Assert.Equal(jsonQuad.GetProperty("Signature").GetInt64(), bank.AnimSets[0][0]!.Frames[0].Quads[0].Signature);
    }

    [Fact]
    public void SpriteBankReader_keeps_the_first_bank_counts_a_conflicting_body_box_and_flags_a_sprite_table_that_disagrees()
    {
        var first = BuildMap([BuildSpriteRecord(7, 0xFD)], [5]);
        var second = BuildMap([BuildSpriteRecord(7, 0x01)], [5]); // same Sector5Id, other body box
        var third = BuildMap([null, BuildSpriteRecord(8, 0xFD)], [-1, -1]); // the table says no record
        var report = new ConversionReport();
        var valid = new SortedDictionary<int, IReadOnlyList<int>>();

        var banks = SpriteBankReader.ReadAllBanks(BuildData(BuildMap([], null), (1, first), (2, second), (3, third)), report, valid);

        Assert.Equal([7, 8], banks.Select(bank => bank.Sector5Id));
        Assert.Equal("map_1_spritesheet.png", banks[0].SourceSpritesheetFileName);
        Assert.Equal(-3, banks[0].BodyBox!.OffsetX);
        Assert.Equal(1, report.Counters.GetValueOrDefault("Sprites.BodyBoxConflicts"));
        var error = Assert.Single(report.Errors);
        Assert.Contains("map_3: the non-null SpriteRecords indices [1] differ from the SpriteTable entries other than -1 []", error);
        Assert.Equal([0], valid[1]);
    }

    // ---- effects ----

    [Fact]
    public void EffectBankReader_reads_the_records_and_the_tables_of_a_game_map()
    {
        var map = BuildMap([], null, [BuildMapEffectRecord()], [BuildEffectTable(), null]);

        var bank = EffectBankReader.Read(map);

        Assert.Empty(bank.Errors);
        var record = Assert.Single(bank.Records);
        Assert.Equal(new EffectRecord(1, 3, 2, 4, 0xC0, 5, 6, 7, 8, 9), record);

        Assert.Equal(2, bank.Tables.Count); // the null entry is an empty table
        Assert.Empty(bank.Tables[1].Animations);
        var table = bank.Tables[0];
        Assert.Equal(2, table.Animations.Count);
        Assert.Equal("Loop", table.Animations[0].End);
        Assert.Equal([3, 0], Assert.Single(table.Animations[0].Frames));
        Assert.Equal("Destroy", table.Animations[1].End);
        Assert.Equal([5, 0], Assert.Single(table.Animations[1].Frames));
        var imageSet = Assert.Single(table.ImageSets);
        Assert.Equal(3, imageSet.Idsv);
        var image = Assert.Single(imageSet.Images);
        Assert.Equal((11, 22, 8, 9, true, 1), (image.U, image.V, image.W, image.H, image.Semi, image.Abr));
        Assert.Equal([-4, -5, 4, -5, -4, 5, 4, 5], image.C);
        Assert.Equal((2, 1, 0, 0), (bank.Frames, bank.Images, bank.AnimationSlotsDropped, bank.ImagesDegenerateDropped));

        Assert.Empty(EffectBankReader.Read(Uninitialized<GameMap>()).Tables);
    }

    // ---- hero_effects.json ----

    [Fact]
    public void SerializeHeroEffects_equals_the_raw_text_of_the_array_inside_the_serialized_map()
    {
        SpriteEffectRecord[] records = [BuildEffectTable(), null!, BuildEffectTable()];

        var text = SpriteWriter.SerializeHeroEffects(records);

        // The old chain: the array copied as raw text out of the extractor's map_alundra.json.
        var wrapper = new { SpriteInfo = new { SpriteEffectRecords = records } };
        using var document = JsonDocument.Parse(System.Text.Encoding.UTF8.GetBytes(JsonSerializer.Serialize(wrapper, ExtractionJson.Options)));
        var expected = document.RootElement.GetProperty("SpriteInfo").GetProperty("SpriteEffectRecords").GetRawText();

        Assert.Equal(expected, text);
        Assert.StartsWith("[" + Environment.NewLine + "      {", text, StringComparison.Ordinal);
        Assert.EndsWith(Environment.NewLine + "    ]", text, StringComparison.Ordinal);
        Assert.Contains("null", text, StringComparison.Ordinal);
    }

    // ---- shared strings ----

    [Fact]
    public void ReadMapStrings_of_the_array_keeps_the_order_and_the_nulls_and_turns_a_missing_table_into_an_empty_list()
    {
        Assert.Equal(new string?[] { "a", null, "\u00E9" }, StringTableReader.ReadMapStrings(["a", null, "\u00E9"]));
        Assert.Empty(StringTableReader.ReadMapStrings((string?[]?)null));
    }

    // ---- the holder and the store guard ----

    [Fact]
    public void SpriteFamilyData_names_the_sheets_the_way_the_extractor_did()
    {
        var data = BuildData(BuildMap([], null), (12, BuildMap([], null)));

        Assert.Same(Png, data.GetSpriteSheet("map_alundra_spritesheet.png"));
        Assert.Same(Png, data.GetSpriteSheet("map_12_spritesheet.png"));
        Assert.Throws<FileNotFoundException>(() => data.GetSpriteSheet("map_13_spritesheet.png"));
        Assert.Equal("map_5_effectsheet.png", SpriteFamilyData.EffectSheetFileName(5));
    }

    [Fact]
    public void The_consumer_keeps_the_sprite_objects_and_the_game_maps_and_writes_nothing_to_the_sink()
    {
        var sink = new MemorySink();
        var consumer = new SpriteFamilyConsumer(sink);
        var alundra = BuildMap([], null);
        var map = BuildMap([], null);

        Assert.Throws<InvalidOperationException>(consumer.ToSpriteData);
        consumer.AlundraMapSpriteSheet(Png);
        consumer.AlundraMapEffectSheet(null);
        consumer.AlundraMap(alundra);
        consumer.MapTileSheet(4, [1]);
        consumer.MapSpriteSheet(4, Png);
        consumer.MapEffectSheet(4, [9]);
        consumer.Map(4, map);

        var data = consumer.ToSpriteData();
        Assert.Same(alundra, data.AlundraMap);
        Assert.Null(data.AlundraEffectSheetPng);
        var entry = data.Maps[4];
        Assert.Same(map, entry.Map);
        Assert.Equal(new byte[] { 9 }, entry.EffectSheetPng);
        Assert.Equal(0, sink.Count); // T7.1b: no data/map_4.json, no tile sheet
        Assert.Empty(sink.Keys());
    }

    [Fact]
    public void The_store_guard_skips_the_sprite_effect_tiled_and_native_map_paths_and_refuses_every_read_of_them()
    {
        var dropped = MemorySink.ConvertedFamilies;
        Assert.True(dropped.Covers("data/map_alundra.json"));
        Assert.True(dropped.Covers("data/map_alundra_spritesheet.png"));
        Assert.True(dropped.Covers("Data/Map_Alundra_EffectSheet.png"));
        Assert.True(dropped.Covers("data/map_0_spritesheet.png"));
        Assert.True(dropped.Covers("data/map_482_effectsheet.png"));
        Assert.True(dropped.Covers("sound/bgm.json")); // the earlier guards are kept
        Assert.True(dropped.Covers("ui/wind.json"));
        Assert.True(dropped.Covers("data/map_12.json")); // T7.1b: the native maps left the store
        Assert.True(dropped.Covers("Data/Map_12_TileSheet.png"));
        Assert.False(dropped.Covers("data/map_x.json"));
        Assert.False(dropped.Covers("data/map_12.json.bak"));
        Assert.False(dropped.Covers("data/map_12_tilesheet.png.bak"));
        Assert.True(dropped.Covers("data/tiled/map_12_tileset.png")); // T7.1a: the Tiled family left the store
        Assert.True(dropped.Covers("data/tiled"));
        Assert.False(dropped.Covers("data/tiled_other/x.png"));
        Assert.False(dropped.Covers("data/map_x_spritesheet.png"));
        Assert.False(dropped.Covers("data/map_12_spritesheet.png.bak"));
        Assert.Equal("T4.1 text and interface, T5.1 audio, T6.1 sprites and effects, T7.1 Tiled, T7.1 native maps", dropped.Slice);

        var sink = new MemorySink(dropped);
        sink.WriteBytes("data/map_alundra.json", [1]);
        sink.WriteBytes("data/map_7_spritesheet.png", [2]);
        sink.WriteBytes("data/map_7_effectsheet.png", [3]);
        sink.WriteBytes("data/map_7.json", [4]);
        sink.WriteBytes("data/map_7_tilesheet.png", [5]);
        sink.WriteBytes("data/tiled/map_7.tmj", [6]);
        Assert.Equal(0, sink.Count); // nothing is stored any more (T7.1b)
        Assert.Equal(6, sink.DroppedCount);

        var store = new MemoryInputStore(sink, Root);
        foreach (var relative in new[] { "data/map_alundra.json", "data/map_alundra_spritesheet.png", "data/map_alundra_effectsheet.png", "data/map_7_spritesheet.png", "data/map_7_effectsheet.png" })
        {
            var path = Under(relative);
            var exception = Assert.Throws<InvalidOperationException>(() => store.FileExists(path));
            Assert.Contains("T6.1 sprites and effects", exception.Message);
            Assert.Contains(path, exception.Message);
            Assert.Throws<InvalidOperationException>(() => store.ReadAllBytes(path));
            Assert.Throws<InvalidOperationException>(() => store.OpenRead(path));
            Assert.Throws<InvalidOperationException>(() => store.OpenBitmap(path));
        }

        foreach (var relative in new[] { "data/map_7.json", "data/map_7_tilesheet.png" })
        {
            var nativeException = Assert.Throws<InvalidOperationException>(() => store.FileExists(Under(relative)));
            Assert.Contains("T7.1 native maps", nativeException.Message);
            Assert.Throws<InvalidOperationException>(() => store.ReadAllBytes(Under(relative)));
        }

        var tiledException = Assert.Throws<InvalidOperationException>(() => store.FileExists(Under("data/tiled/map_7.tmj")));
        Assert.Contains("T7.1 Tiled", tiledException.Message);
        Assert.Throws<InvalidOperationException>(() => store.DirectoryExists(Under("data/tiled")));
        Assert.Throws<InvalidOperationException>(() => store.EnumerateFiles(Under("data/tiled"), "map_*.tmj"));
    }
}
