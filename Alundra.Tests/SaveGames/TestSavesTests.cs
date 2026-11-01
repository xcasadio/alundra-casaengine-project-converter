#nullable enable
using System;
using System.Collections.Generic;
using System.Linq;
using System.Text.RegularExpressions;
using CasaEngine.Framework.Application;
using Microsoft.Xna.Framework.Input;
using Xunit;
using static Alundra.Tests.Support.SaveGameDirectorTestSupport;
using Alundra.Session;
using Alundra.Hero;
using Alundra.Transitions;
using Alundra.SaveGames;
using Alundra.Tests.Support;
using Alundra.Tests.Audio;

namespace Alundra.Tests.SaveGames;

/// <summary>
/// E19.d2a S1 (docs/plan-e19-opcodes.md section 1.2h.1, D-E19-33): the test-save presets of
/// <see cref="TestSaves"/>. Expected values are written by hand from the plan's table, never read from
/// the preset: new game plus the preset, nothing else.
/// </summary>
[Collection(MusicPlayerSingletonCollection.Name)]
public sealed class TestSavesTests : IDisposable
{
    // Copy of the slot-name rule of the engine's ADR-0044 (SaveGameNames.SlotNameRegex,
    // CasaEngine/Framework/SaveGames/SaveGameNames.cs, internal to the engine): 1 to 32 characters among
    // a-z, 0-9, '_' and '-'.
    private static readonly Regex SlotNameRule = new(@"\A[a-z0-9_-]{1,32}\z", RegexOptions.CultureInvariant);

    private static readonly DateTime T0 = new(2026, 10, 2, 12, 0, 0, DateTimeKind.Utc);

    public TestSavesTests()
    {
        ResetSingletons();
    }

    public void Dispose()
    {
        ResetSingletons();
    }

    private sealed record Expected(
        string Name,
        int MapId,
        int TileX,
        int TileY,
        int TileZ,
        (int Word, uint Value)[] Flags,
        (int Index, ushort Value)[] Table);

    // The plan's table: G203 = word 6 bit 11, G204 = word 6 bit 12, G1651 = word 51 bit 19, G1660 = word 51 bit 28.
    private static readonly Expected Day3 = new(
        "day3-after-dream", 179, 17, 7, 1,
        [(6, 0x800u), (51, 0x10080000u)],
        [(162, (ushort)176)]);

    private static readonly Expected Day4 = new(
        "day4-meeting", 185, 5, 18, 1,
        [(6, 0x1000u), (51, 0x00F80000u)],
        [(162, (ushort)183), (176, (ushort)183)]);

    public static TheoryData<string> PresetNames => new() { Day3.Name, Day4.Name };

    // E20.f0 T3: the six weapon presets, then the full list in the order of the table. The weapon presets are written by hand from the plan's table (section 1.8, test-means.md
    // section 7), never read from the code under test.
    private static readonly string[] WeaponPresetNames =
        ["arsenal-a-m14", "arsenal-b-m14", "steel-m14", "demon-m14", "fire-m303", "arrow-m16"];

    // E20.i T5: the swim preset, then the full list in the order of the table.
    private const string SwimPresetName = "swim-m14";
    private const string WallPresetName = "mur-m14";

    // E20.e0c T4: the two pickup recipes (docs/plan-e20-heros.md section 1.26, T0 (k)), then the full list in the order of the table.
    private static readonly string[] PickupPresetNames = ["pickup-m11", "loot-m14"];

    // E20.e T3: the cut-of-the-grass preset (docs/plan-e20-heros.md section 1.27), the last of the table: the weapon loadout (the Steel Edge in the slot 1) at the bushes of map 14.
    private const string GrassPresetName = "herbe-m14";

    // E19.d2c2 D5b T7: the lift of the map 22 (docs/plan-e19-opcodes.md section 1.2h.3.2b, D-D5B-10), the last of the table.
    private const string ElevatorPresetName = "elevator-m22";

    // E20.g4a T1: the barricade of the ship Klark (docs/plan-e20-heros.md section 1.29.1), the last of the table.
    private const string BarricadePresetName = "barricade-m392";

    // E20.g1b T2: the recipe of the lifting on the map 72 (docs/plan-e20-heros.md section 1.24.4, D-E20-71), the last of the table.
    private const string LiftPresetName = "porter-m72";

    // E20.g4b D-E20-79: the platform step of the same recipe, from the peninsula of the map 72 (docs/plan-e20-heros.md section 1.0), the last of the table.
    private const string LiftPlatformPresetName = "porter-plateforme-m72";

    // E20.g2c1 T3: the two presets of the transportable objects of the family C4 (docs/plan-e20-heros.md section 1.24.5, D-G2C1-9), the last of the table.
    private const string C4Map22PresetName = "c4-m22";
    private const string C4Map70PresetName = "c4-m70";

    // E20.e0d T3 (docs/plan-e20-heros.md section 1.26.2, D-E0D-11): the four chest presets, the last of the table. The cells are the T0 (e) cells of docs/plan-e20-annexe/e20-e0d/results.md: the arrival tile is the tile north of the chest.
    private static readonly string[] ChestPresetNames = ["coffre-m15", "coffre-m11", "coffre-m0", "coffre-m117"];

    // E20.b2 T2 (docs/plan-e20-heros.md section 1.4.1, D-B2-3, D-B2-6): the two presets of the Legendary Sword (the item 8), the last of the table. `legende-m14`: the Beannoids arena with the sword in hand; `legende-m7`: the map 7 under a block of the Snow King, the death counter at 20.
    private const string LegendM14PresetName = "legende-m14";
    private const string LegendM7PresetName = "legende-m7";

    // E20.c2b T4 (docs/plan-e20-heros.md section 1.12.1, D-C2B-12): the two presets of the hurt hero, the last of the table. `blessure-m15`: the orcs of the map 15, tile (7, 33, 7), three tiles from each of the two orcs of the records at the tiles (7, 30) and (7, 36); `blessure-m14`: the Beannoids arena, tile (5, 29, 5), three tiles from the Beannoid of the record 0 at the tile (5, 26). The cells are the T0 (e) cells of docs/plan-e20-annexe/e20-c2b/results.md.
    private static readonly string[] HurtPresetNames = ["blessure-m15", "blessure-m14"];

    // E20.A362 T1 (docs/plan-e20-heros.md section 1.30.1a, D-A362-2): the preset of the scene of Olen's dream, the last of the table. `olen-m362`: the map 362, tile (8, 9, 2), two tiles below Olen (tile (8, 7)) at the pixel column of the arrival of the arc, with the flag G248 (word 7, bit 24, set by the map 363) and no other. The cell is the T0 (e) cell of docs/plan-e20-annexe/e20-a362/t0a.md (it is not the tile (10, 16) level 2 of the program B[6], the arrival from the map 185).
    private const string OlenPresetName = "olen-m362";

    // E20.g2c2 T2 (docs/plan-e20-heros.md section 1.24.5, D-G2C2-7): the preset of the torches of the map 92, the last of the table. `torche-m92`: the map 92, tile (34, 11, 5), the new game's kit and no flag. The cell is the T0 (e) cell of docs/plan-e20-annexe/e20-g2c2/results.md.
    private const string TorchPresetName = "torche-m92";

    // E20.g2c3 T2 (docs/plan-e20-heros.md section 1.24.5, D-G2C3-6): the preset of the arrival from the map 91 into the map 92, the last of the table. `gouttes-m92`: the map 92, tile (38, 10, 5), the new game's kit and no flag. The cell is the T0 (f) cell of docs/plan-e20-annexe/e20-g2c3/results.md.
    private const string DropsPresetName = "gouttes-m92";

    // E20.h3b T3 (docs/plan-e20-heros.md section 1.30.3): the recipe of the bomb in the hands, the last of the table. `bombe-m14`: the map 14, tile (31, 43, 1) (the cell of `herbe-m14`), the weapon loadout (the bomb 35 among its items), the bomb on the Circle, the basic sword, life 10 of 10.
    private const string BombPresetName = "bombe-m14";

    // E20.h1 T2 (docs/plan-e20-heros.md section 1.30.5, Q-H1-1 answered A): the recipe of the five instant items, the last of the table. `heal-m14`: the map 14, tile (31, 43, 1) (the cell of `bombe-m14`), the weapon loadout with the brew added (so the five items are in the bag), the herb on the Circle, the basic sword, life 3 of 10, magic 1 of 4.
    private const string HealPresetName = "heal-m14";

    // E20.h2 T3 (docs/plan-e20-heros.md section 1.30.6, D-H2-3): the five presets of the sand cape, the last of the table: the cells of docs/plan-e20-annexe/e20-h2/t0/preset/check_presets.txt (sand, flat, level and without a current in their 3x3), the cape (item 0x20) on the Circle.
    private static readonly (string Name, int Map, int TileX, int TileY, int TileZ)[] CapePresets = [("cape-m402", 402, 9, 16, 1), ("cape-m450", 450, 20, 46, 2), ("cape-m19", 19, 44, 40, 2), ("cape-m26", 26, 7, 34, 1), ("cape-m406", 406, 12, 10, 1)];

    // E20.c2c T1 (docs/plan-e20-heros.md section 1.12.2, D-C2C-1): the four armour presets, on the cell of `blessure-m15`, listed after the two presets of the hurt hero.
    // E20.i2b T1 (docs/plan-e20-heros.md section 1.14.3, D-I2B-7, Q-I2-6 answered A): the preset of the slide, the last of the table. `glissement-m159`: the map 159 (Fairy cave, underwater: SlideEffectId 1), tile (34, 22, 1), the new game's kit and no flag. The cell is the T0 (f) cell of docs/plan-e20-annexe/e20-i2b/t0/out/f_preset.txt.
    private const string SlidePresetName = "glissement-m159";

    // E20.h3c T2 (docs/plan-e20-heros.md section 1.30.4a, D-H3C-6): the preset of the beans, the last of the table. `haricots-m144`: the map 144, tile (11, 17, 1), the weapon loadout with the beans (item 0x1F), the beans on the Circle, no flag. The pot (the entity record 42, sprite 153) stands two tiles north of the cell: the beans thrown to the north land on it (docs/plan-e20-annexe/e20-h3c/t3/results.md, F1; the proof is BeansProductionTests.P4 on the real cells; the tile (11, 16) does not work, the ledge of the row 14 stops the bean).
    private const string BeansPresetName = "haricots-m144";

    // E20.h3e1 T1 (docs/plan-e20-heros.md section 1.30.4c, D-H3E-4): the preset of the secret rock, the last of the table. `roche-m10`: the map 10, tile (6, 27, 0) (the pixel (156, 440)), the flags G215 and G712 alone, the weapon loadout (the bomb 35 among its items), the bomb on the Circle, the basic sword, life 10 of 10.
    private const string RockPresetName = "roche-m10";

    private static readonly string[] ArmourPresetNames = ["blessure-m15-tissu", "blessure-m15-cuir", "blessure-m15-ancienne", "blessure-m15-argent"];

    private static readonly string[] AllPresetNames = [Day3.Name, Day4.Name, .. WeaponPresetNames, SwimPresetName, WallPresetName, .. PickupPresetNames, GrassPresetName, ElevatorPresetName, BarricadePresetName, LiftPresetName, LiftPlatformPresetName, C4Map22PresetName, C4Map70PresetName, .. ChestPresetNames, LegendM14PresetName, LegendM7PresetName, .. HurtPresetNames, .. ArmourPresetNames, OlenPresetName, TorchPresetName, DropsPresetName, BombPresetName, HealPresetName, .. CapePresets.Select(c => c.Name), SlidePresetName, BeansPresetName, RockPresetName];

    public static TheoryData<string> WeaponNames => new([.. WeaponPresetNames, GrassPresetName, LegendM14PresetName]);

    public static TheoryData<string> EveryPresetName => new(AllPresetNames);

    private static Expected For(string name) => name == Day3.Name ? Day3 : Day4;

    private static SaveGame Build(string name)
    {
        Assert.True(TestSaves.TryBuild(name, RealRules(), out var save, out var error), error);
        Assert.NotNull(save);
        return save!;
    }

    [Fact]
    public void TheFortyFourPresets_AreListed_InTheOrderOfTheTable()
    {
        Assert.Equal(AllPresetNames, TestSaves.Presets.Select(p => p.Name));
        Assert.Equal(AllPresetNames.Length, TestSaves.Presets.Count);
    }

    [Theory]
    [InlineData("pickup-m11", 11, 27, 18, 10)]
    [InlineData("loot-m14", 14, 19, 34, 3)]
    public void ThePickupPresets_ArriveWhereTheRecipeSaysAndHaveTheLifeAndMagicToShowTheHeals(string name, int map, int tileX, int tileY, int tileZ)
    {
        var save = Build(name);

        Assert.Equal((map, tileX, tileY, tileZ), (save.InitialMapId, save.CameraTileX, save.CameraTileY, save.CameraTileZ));
        Assert.Equal((4, 10, 2, 4), (save.Hp, save.HpMax, save.Mp, save.MpMax)); // hurt and short of magic, so that a heart, a herb and a crystal can be seen.
    }

    [Theory]
    [MemberData(nameof(PresetNames))]
    public void ABuiltPreset_IsTheNewGamePlusThePreset_InEveryField(string name)
    {
        var expected = For(name);
        var rules = RealRules();

        // The new game, built the way the game builds it.
        var newGame = new GameState();
        PlayerManager.InitializeNewGameStats(newGame);
        PlayerManager.InitializeNewGameInventory(newGame, rules.ItemTables);
        var reference = SaveGame.Capture(newGame, expected.MapId, expected.TileX, expected.TileY, expected.TileZ);
        foreach (var (word, value) in expected.Flags)
        {
            reference.GameFlags[word] |= value;
        }

        foreach (var (index, value) in expected.Table)
        {
            reference.MapIdToInternalMapIndexTable[index] = value;
        }

        var save = Build(name);

        Assert.Equal(expected.MapId, save.InitialMapId);
        Assert.Equal((expected.TileX, expected.TileY, expected.TileZ), (save.CameraTileX, save.CameraTileY, save.CameraTileZ));

        // 64 flag words: zero except the posed words.
        Assert.Equal(64, save.GameFlags.Length);
        for (var word = 0; word < 64; word++)
        {
            var posed = expected.Flags.Where(f => f.Word == word).Select(f => f.Value).DefaultIfEmpty(0u).Single();
            Assert.Equal(posed, save.GameFlags[word]);
        }

        // 500 table entries: identity except the posed entries.
        Assert.Equal(500, save.MapIdToInternalMapIndexTable.Length);
        for (var i = 0; i < 500; i++)
        {
            var posed = expected.Table.Where(t => t.Index == i).Select(t => t.Value).DefaultIfEmpty((ushort)i).Single();
            Assert.Equal(posed, save.MapIdToInternalMapIndexTable[i]);
        }

        // 256 item counters: items 1, 17 and 25 once (NumberOfItems[3] = [35] = [51] = 1), nothing else - object 88 included.
        Assert.Equal(256, save.NumberOfItems.Length);
        for (var i = 0; i < 256; i++)
        {
            Assert.Equal(i is 3 or 35 or 51 ? 1 : 0, save.NumberOfItems[i]);
        }

        Assert.Equal(0, save.NumberOfItems[177]);

        // The nine stats: new game (HP 10/10, MP 0/0, gold 0, weapon 1, item 0, falcon 0/0), game time and retries 0.
        Assert.Equal(
            ((short)10, (short)10, (short)0, (short)0, (short)0, (short)1, (short)0, (short)0, (short)0),
            (save.Hp, save.HpMax, save.Mp, save.MpMax, save.Money, save.WeaponId, save.ItemId, save.FalconTemp, save.Falcon));
        Assert.Equal(0u, save.GameTime);
        Assert.Equal((byte)0, save.DeathRetryCount);

        // And field by field against the reference built above.
        Assert.Equal(reference.GameFlags, save.GameFlags);
        Assert.Equal(reference.MapIdToInternalMapIndexTable, save.MapIdToInternalMapIndexTable);
        Assert.Equal(reference.NumberOfItems, save.NumberOfItems);
    }

    [Fact]
    public void Day4_ClearsG203_AndOnlyDay3SetsIt()
    {
        Assert.Equal(0x800u, Build(Day3.Name).GameFlags[6]);
        Assert.Equal(0x1000u, Build(Day4.Name).GameFlags[6]);
    }

    [Theory]
    [MemberData(nameof(EveryPresetName))]
    public void ABuiltPreset_IsAcceptedByTheRealRules(string name)
    {
        var save = Build(name);

        Assert.True(save.TryValidate(RealRules(), out var error), error);
    }

    [Theory]
    [MemberData(nameof(EveryPresetName))]
    public void TwoConstructions_AreEqual_ByteForByte(string name)
    {
        var a = Build(name);
        var b = Build(name);

        Assert.NotSame(a, b);
        Assert.Equal(Serialize(a), Serialize(b));
    }

    private static byte[] Serialize(SaveGame save)
    {
        // The slot's own metadata plus every field, through the public arrays and fields.
        using var stream = new System.IO.MemoryStream();
        using var writer = new System.IO.BinaryWriter(stream);
        writer.Write(save.GameTime);
        writer.Write(save.InitialMapId);
        writer.Write(save.CameraTileX);
        writer.Write(save.CameraTileY);
        writer.Write(save.CameraTileZ);
        foreach (var word in save.GameFlags)
        {
            writer.Write(word);
        }

        foreach (var value in save.MapIdToInternalMapIndexTable)
        {
            writer.Write(value);
        }

        writer.Write(save.Hp);
        writer.Write(save.HpMax);
        writer.Write(save.Mp);
        writer.Write(save.MpMax);
        writer.Write(save.Money);
        writer.Write(save.WeaponId);
        writer.Write(save.ItemId);
        writer.Write(save.FalconTemp);
        writer.Write(save.Falcon);
        foreach (var count in save.NumberOfItems)
        {
            writer.Write(count);
        }

        writer.Write(save.DeathRetryCount);
        writer.Flush();
        return stream.ToArray();
    }

    [Theory]
    [MemberData(nameof(EveryPresetName))]
    public void TheSlotOfAPreset_IsTestDashItsName_AndFollowsTheSlotNameRule(string name)
    {
        Assert.True(TestSaves.TryFind(name, out var preset));

        Assert.Equal("test-" + name, preset!.Slot);
        Assert.Matches(SlotNameRule, preset.Slot);
    }

    [Fact]
    public void AnUnknownName_IsRefused_WithAMessage_AndNoException()
    {
        var ok = TestSaves.TryBuild("day9-nowhere", RealRules(), out var save, out var error);

        Assert.False(ok);
        Assert.Null(save);
        Assert.Contains("day9-nowhere", error);
        Assert.False(TestSaves.TryFind("day9-nowhere", out _));
    }

    private static TestSaves.Preset Custom(uint[]? set = null, uint[]? clear = null, int mapId = 179, int tileX = 17, int tileY = 7, int tileZ = 1)
        => new(
            "custom", "test-custom", mapId, tileX, tileY, tileZ,
            set ?? [], clear ?? [], [], []);

    [Theory]
    [InlineData(0x8000u)]
    [InlineData(0x8000u + 5u)]
    [InlineData(0xFFFFu)]
    public void ATemporaryFlag_IsRefused_BecauseASaveNeverCarriesIt(uint flag)
    {
        var ok = TestSaves.TryBuild(Custom(set: [flag]), RealRules(), out var save, out var error);

        Assert.False(ok);
        Assert.Null(save);
        Assert.Contains("temporary", error, StringComparison.OrdinalIgnoreCase);
    }

    [Theory]
    [InlineData(2048u)]
    [InlineData(5000u)]
    [InlineData(0x7FFFu)]
    public void APersistentFlagBeyondTheSavedWords_IsRefused_InsteadOfBeingLostSilently(uint flag)
    {
        var ok = TestSaves.TryBuild(Custom(set: [flag]), RealRules(), out var save, out var error);

        Assert.False(ok);
        Assert.Null(save);
        Assert.Contains("2048", error);
    }

    [Fact]
    public void AClearedFlagOutOfRange_IsRefusedToo()
    {
        Assert.False(TestSaves.TryBuild(Custom(clear: [2048u]), RealRules(), out _, out var error));
        Assert.Contains("2048", error);
    }

    [Fact]
    public void ASaveTheRulesRefuse_IsRefused_WithTheRulesMessage()
    {
        // Map 99999 is no key of world-index.json.
        var ok = TestSaves.TryBuild(Custom(mapId: 99999), RealRules(), out var save, out var error);

        Assert.False(ok);
        Assert.Null(save);
        Assert.Contains("initialMapId", error);
    }

    [Fact]
    public void AFlagAtTheEdgeOfTheSavedWords_IsAccepted()
    {
        // Flag 2047 is the last bit of word 63, the last saved word.
        var ok = TestSaves.TryBuild(Custom(set: [2047u]), RealRules(), out var save, out var error);

        Assert.True(ok, error);
        Assert.Equal(0x80000000u, save!.GameFlags[63]);
    }

    // ---- E19.d2b B7: the hygiene of S1 (the mutations that survived the first 22 tests) ----------------------

    [Fact]
    public void APresetThatSetsThenClearsAFlag_EndsWithItCleared_AndTheOthersPosed()
    {
        // G203 is 0 in a new game, so clearing it alone proves nothing: set it and another, clear the first.
        var preset = new TestSaves.Preset("custom", "test-custom", 179, 17, 7, 1, [203u, 5u], [203u], [], []);

        Assert.True(TestSaves.TryBuild(preset, RealRules(), out var save, out var error), error);

        Assert.Equal(0u, save!.GameFlags[6]); // G203 (word 6 bit 11): set then cleared.
        Assert.Equal(1u << 5, save.GameFlags[0]); // G5: only set.
    }

    [Fact]
    public void AnItemCounter_IsWrittenToItsIndex_AndNothingElseMoves()
    {
        var preset = new TestSaves.Preset("custom", "test-custom", 179, 17, 7, 1, [], [], [], [(5, (short)1)]); // the rules cap each object (0..1 for the object 5).

        Assert.True(TestSaves.TryBuild(preset, RealRules(), out var save, out var error), error);

        for (var i = 0; i < 256; i++)
        {
            Assert.Equal(i switch { 3 or 35 or 51 => 1, 5 => 1, _ => 0 }, save!.NumberOfItems[i]);
        }
    }

    [Theory]
    [InlineData(-1)]
    [InlineData(500)]
    public void AMapTableIndexOutsideItsTable_IsRefused(int index)
    {
        var preset = new TestSaves.Preset("custom", "test-custom", 179, 17, 7, 1, [], [], [(index, (ushort)1)], []);

        Assert.False(TestSaves.TryBuild(preset, RealRules(), out var save, out var error));

        Assert.Null(save);
        Assert.Contains("map table index " + index, error);
    }

    [Theory]
    [InlineData(-1)]
    [InlineData(256)]
    public void AnItemCounterIndexOutsideItsTable_IsRefused(int index)
    {
        var preset = new TestSaves.Preset("custom", "test-custom", 179, 17, 7, 1, [], [], [], [(index, (short)1)]);

        Assert.False(TestSaves.TryBuild(preset, RealRules(), out var save, out var error));

        Assert.Null(save);
        Assert.Contains("item counter index " + index, error);
    }

    // ---- E20.f0 T3: the weapon presets and the optional fields (docs/plan-e20-heros.md section 1.8) ----------

    /// <summary>The loadout every weapon preset carries, as RAW counter indices (2 * item + 1), written by hand: the bomb 35 (71), the herbs 36 (73, nine), the elixirs 37 and 38
    /// (75, 77), the fortifier 41 (83) and the scrolls 43, 45, 47, 49 (87, 91, 95, 99); plus the kit's items 1, 17, 25 (3, 35, 51).</summary>
    private static readonly (int Index, int Count)[] CommonCounters =
        [(3, 1), (35, 1), (51, 1), (71, 1), (73, 9), (75, 1), (77, 1), (83, 1), (87, 1), (91, 1), (95, 1), (99, 1)];

    /// <summary>Hand-written rows: preset, map, tile, equipped weapon slot, the extra raw counters (weapons, books), the item the equipped slot resolves to.</summary>
    private sealed record WeaponExpected(string Name, int Map, int X, int Y, int Z, int Slot, (int Index, int Count)[] Extra, uint CurrentItem);

    // Weapon items: 2 -> 5, 3 -> 7, 4 -> 9, 5 -> 11, 6 -> 13, 7 -> 15, 9 -> 19, 10 -> 21, 14 -> 29, 16 -> 33; books 44 -> 89, 46 -> 93, 48 -> 97, 50 -> 101.
    private static readonly (int Index, int Count)[] ArsenalAWeapons = [(11, 1), (19, 1), (29, 1), (33, 1), (15, 1)]; // items 5, 9, 14, 16, 7.

    private static readonly WeaponExpected[] WeaponRows =
    [
        new("arsenal-a-m14", 14, 8, 6, 0, 1, ArsenalAWeapons, 1),
        new("arsenal-b-m14", 14, 8, 6, 0, 1, [(9, 1), (13, 1), (21, 1), (29, 1), (33, 1), (15, 1), (89, 1), (93, 1), (97, 1), (101, 1)], 4), // items 4, 6, 10, 14, 16, 7 and the four books.
        new("steel-m14", 14, 8, 6, 0, 1, [(5, 1)], 2), // item 2; the kit's item 1 stays, the higher rank wins (correction C10).
        new("demon-m14", 14, 8, 6, 0, 1, [(7, 1)], 3), // item 3.
        new("fire-m303", 303, 38, 11, 1, 5, ArsenalAWeapons, 16),
        new("arrow-m16", 16, 34, 31, 3, 2, ArsenalAWeapons, 5),
        new(GrassPresetName, 14, 31, 43, 1, 1, [(5, 1)], 2), // E20.e: the Steel Edge (item 2) at the bushes of the map 14, tile (31, 43, 1).
        new(LegendM14PresetName, 14, 8, 6, 0, 1, [(17, 1)], 8), // E20.b2: the Legendary Sword (item 8, raw index 17) on top of the kit, in the Beannoids arena; rank 4 over the kit's item 1.
    ];

    private static WeaponExpected Row(string name) => WeaponRows.Single(r => r.Name == name);

    [Fact]
    public void TheSwimPreset_IsTheNewGamePlusTheSwimBoots_OnTheBankOfThePondOfMap14()
    {
        var rules = RealRules();
        var save = Build(SwimPresetName);

        Assert.Equal(14, save.InitialMapId);
        Assert.Equal((40, 48, 1), (save.CameraTileX, save.CameraTileY, save.CameraTileZ));
        Assert.All(save.GameFlags, word => Assert.Equal(0u, word));

        // The new game's counters (items 1, 17 and 25: raw indices 3, 35, 51) and the boots 0x1B (raw index 55), nothing else.
        var expectedCounts = new int[256];
        expectedCounts[3] = expectedCounts[35] = expectedCounts[51] = expectedCounts[55] = 1;
        Assert.Equal(expectedCounts, save.NumberOfItems.Select(c => (int)c));
        Assert.Equal(((short)10, (short)10, (short)0, (short)0, (short)0, (short)1, (short)0), (save.Hp, save.HpMax, save.Mp, save.MpMax, save.Money, save.WeaponId, save.ItemId));

        // The state a load puts in place owns the boots of level 2.
        var reloaded = new GameState();
        save.ApplyTo(reloaded);
        Assert.Equal(1, reloaded.NumberOfItems[2 * 0x1B + 1]);
        Assert.True(save.TryValidate(rules, out var error), error);
    }

    [Fact]
    public void TheWallPreset_IsTheNewGameWithoutTheSwimBoots_OnTheBankOfThePondOfMap14()
    {
        // E20.i2a (D-I2A-5): `swim-m14` without its boots; the walk south ends at the edge of the deep water.
        var rules = RealRules();
        var save = Build(WallPresetName);

        Assert.Equal(14, save.InitialMapId);
        Assert.Equal((40, 48, 1), (save.CameraTileX, save.CameraTileY, save.CameraTileZ));
        Assert.All(save.GameFlags, word => Assert.Equal(0u, word));

        // The new game's counters (items 1, 17 and 25: raw indices 3, 35, 51), nothing else: no boots of any level.
        var expectedCounts = new int[256];
        expectedCounts[3] = expectedCounts[35] = expectedCounts[51] = 1;
        Assert.Equal(expectedCounts, save.NumberOfItems.Select(c => (int)c));
        Assert.Equal(((short)10, (short)10, (short)0, (short)0, (short)0, (short)1, (short)0), (save.Hp, save.HpMax, save.Mp, save.MpMax, save.Money, save.WeaponId, save.ItemId));

        var reloaded = new GameState();
        save.ApplyTo(reloaded);
        Assert.Equal(0, PlayerManager.BootsLevelOf(reloaded));
        Assert.True(save.TryValidate(rules, out var error), error);
    }

    [Fact]
    public void TheElevatorPreset_IsTheNewGameAtTheRightHandLeverOfMap22()
    {
        var rules = RealRules();
        var save = Build(ElevatorPresetName);

        Assert.Equal(22, save.InitialMapId);
        Assert.Equal((46, 8, 2), (save.CameraTileX, save.CameraTileY, save.CameraTileZ));
        Assert.All(save.GameFlags, word => Assert.Equal(0u, word)); // the state of the lever (T1, T3) is temporary and not saved: nothing is posed.

        // The new game's counters (items 1, 17 and 25: raw indices 3, 35, 51), nothing else.
        var expectedCounts = new int[256];
        expectedCounts[3] = expectedCounts[35] = expectedCounts[51] = 1;
        Assert.Equal(expectedCounts, save.NumberOfItems.Select(c => (int)c));
        Assert.True(save.TryValidate(rules, out var error), error);
    }

    [Fact]
    public void TheBarricadePreset_IsTheNewGameAtTheShipKlarksStart_WithOnlyTheFlagG1641()
    {
        var rules = RealRules();
        var save = Build(BarricadePresetName);

        // The ArcSpec of the arc A5 (ShipCorridorArcTests): map 392, tile (29, 13), level 4, flag 1641 = word 51 (1641 >> 5), bit 9 (1641 & 31) = 0x200.
        Assert.Equal(392, save.InitialMapId);
        Assert.Equal((29, 13, 4), (save.CameraTileX, save.CameraTileY, save.CameraTileZ));
        for (var word = 0; word < save.GameFlags.Length; word++)
        {
            Assert.Equal(word == 51 ? 0x200u : 0u, save.GameFlags[word]);
        }

        // The new game's counters (items 1, 17 and 25: raw indices 3, 35, 51), nothing else.
        var expectedCounts = new int[256];
        expectedCounts[3] = expectedCounts[35] = expectedCounts[51] = 1;
        Assert.Equal(expectedCounts, save.NumberOfItems.Select(c => (int)c));
        Assert.True(save.TryValidate(rules, out var error), error);
    }

    [Fact]
    public void TheLiftPreset_IsTheNewGameOnTheWestBankOfTheCoastalCave_WithNoFlag()
    {
        var rules = RealRules();
        var save = Build(LiftPresetName);

        // Map 72 (Coastal Cave), tile (10, 12), level 3 (the bank, 48 px): the jar of the record 37 is 48 px to the west, the barrel of the record 1 behind it (docs/plan-e20-annexe/e20-g1b/README.md, T0 (a)).
        Assert.Equal(72, save.InitialMapId);
        Assert.Equal((10, 12, 3), (save.CameraTileX, save.CameraTileY, save.CameraTileZ));
        Assert.All(save.GameFlags, word => Assert.Equal(0u, word));

        // The new game's counters (items 1, 17 and 25: raw indices 3, 35, 51), nothing else.
        var expectedCounts = new int[256];
        expectedCounts[3] = expectedCounts[35] = expectedCounts[51] = 1;
        Assert.Equal(expectedCounts, save.NumberOfItems.Select(c => (int)c));
        Assert.True(save.TryValidate(rules, out var error), error);
    }

    [Theory]
    [InlineData("coffre-m15", 15, 35, 41, 5, 7)]
    [InlineData("coffre-m11", 11, 7, 23, 13, 0)]
    [InlineData("coffre-m0", 0, 13, 2, 0, 0)]
    [InlineData("coffre-m117", 117, 42, 40, 2, 0)]
    public void TheChestPresets_ArriveOnTheTileNorthOfTheirChest_WithTheLifeAndMagicToSeeTheSeed_NoFlag_AndTheHerbsOfTheBagFullRecipe(string name, int map, int tileX, int tileY, int tileZ, int herbs)
    {
        var rules = RealRules();
        var save = Build(name);

        Assert.Equal((map, tileX, tileY, tileZ), (save.InitialMapId, save.CameraTileX, save.CameraTileY, save.CameraTileZ));
        Assert.Equal((4, 10, 1, 2), (save.Hp, save.HpMax, save.Mp, save.MpMax)); // the magic maximum below 4: the seed adds one and fills it.
        Assert.All(save.GameFlags, word => Assert.Equal(0u, word));              // no chest is open: the flags of the chests are all down.

        // The new game's counters (items 1, 17 and 25: raw indices 3, 35, 51), and the herbs (item 0x24, raw index 73) of the preset that walks to the "too many things" message: 7, so that the second herb chest of the map 15 fills the bag and the third refuses.
        var expectedCounts = new int[256];
        expectedCounts[3] = expectedCounts[35] = expectedCounts[51] = 1;
        expectedCounts[73] = herbs;
        Assert.Equal(expectedCounts, save.NumberOfItems.Select(c => (int)c));
        Assert.True(save.TryValidate(rules, out var error), error);
    }

    [Theory]
    [InlineData("blessure-m15", 15, 7, 33, 7)]
    [InlineData("blessure-m14", 14, 5, 29, 5)]
    public void TheHurtPresets_ArriveThreeTilesFromTheEnemies_WithFullLife_TheFourArmours_TheBraceletTheCharmAndTheBootsOfLevel3_NoFlag(string name, int map, int tileX, int tileY, int tileZ)
    {
        var rules = RealRules();
        var save = Build(name);

        Assert.Equal((map, tileX, tileY, tileZ), (save.InitialMapId, save.CameraTileX, save.CameraTileY, save.CameraTileZ));
        Assert.All(save.GameFlags, word => Assert.Equal(0u, word));
        Assert.Equal(((short)10, (short)10, (short)1), (save.Hp, save.HpMax, save.WeaponId)); // life 10 of 10: a hit must show (the new game's 10/10), the basic sword in hand.

        // The new game's counters (items 1, 17 = the cloth armour and 25: raw indices 3, 35, 51), and by hand (2 * item + 1): the armours 0x12, 0x13, 0x14 (37, 39, 41), the boots of level 3 0x1C (57), the bracelet 0x35 (107) and the Charm of Nava 0x36 (109).
        var expectedCounts = new int[256];
        expectedCounts[3] = expectedCounts[35] = expectedCounts[51] = 1;
        expectedCounts[37] = expectedCounts[39] = expectedCounts[41] = expectedCounts[57] = expectedCounts[107] = expectedCounts[109] = 1;
        Assert.Equal(expectedCounts, save.NumberOfItems.Select(c => (int)c));
        Assert.True(save.TryValidate(rules, out var error), error);
    }

    // ---- E20.c2c T1: the four armour presets (docs/plan-e20-heros.md section 1.12.2, D-C2C-1, D-C2C-2) ----------

    /// <summary>(p1) The content of each armour preset, written by hand: the cell of <c>blessure-m15</c> (map 15, tile (7, 33, 7)), 10 of 10, the basic sword, no flag, the new game's kit (the items 1, 17 = the cloth armour, 25) and only the armour of the name among 0x12 to 0x14; no boots (0x1C), no bracelet (0x35), no charm (0x36).</summary>
    [Theory]
    [InlineData("blessure-m15-tissu", 0x11)]
    [InlineData("blessure-m15-cuir", 0x12)]
    [InlineData("blessure-m15-ancienne", 0x13)]
    [InlineData("blessure-m15-argent", 0x14)]
    public void TheArmourPresets_AreTheCellOfBlessureM15_WithFullLife_TheKitAndTheOneArmourOfTheirName_NoBootsNoBraceletNoCharm(string name, int armour)
    {
        var rules = RealRules();
        var save = Build(name);

        Assert.Equal((15, 7, 33, 7), (save.InitialMapId, save.CameraTileX, save.CameraTileY, save.CameraTileZ));
        Assert.All(save.GameFlags, word => Assert.Equal(0u, word));
        Assert.Equal(((short)10, (short)10, (short)1), (save.Hp, save.HpMax, save.WeaponId));

        // The new game's counters (items 1, 17 and 25: raw indices 3, 35, 51), and by hand the raw index 2 * armour + 1 of the armour of the name (the cloth armour 0x11 is the kit's item 17: nothing added).
        var expectedCounts = new int[256];
        expectedCounts[3] = expectedCounts[35] = expectedCounts[51] = 1;
        expectedCounts[2 * armour + 1] = 1;
        Assert.Equal(expectedCounts, save.NumberOfItems.Select(c => (int)c));
        Assert.Equal(0, save.NumberOfItems[2 * 0x1C + 1]);
        Assert.Equal(0, save.NumberOfItems[2 * 0x35 + 1]);
        Assert.Equal(0, save.NumberOfItems[2 * 0x36 + 1]);
        Assert.True(save.TryValidate(rules, out var error), error);
    }

    /// <summary>(p2) The real rule: the armour the game wears for the bag of the preset (steps 2 to 6 of UpdateItemEffectState) and the life after a blow of the orc of the map 15 (the sheet 341, attribute 2, power 4) through Damage.ResolveBalanceTarget: 4, 3, 2 and 1 hearts.</summary>
    [Theory]
    [InlineData("blessure-m15-tissu", 0x11, 6)]
    [InlineData("blessure-m15-cuir", 0x12, 7)]
    [InlineData("blessure-m15-ancienne", 0x13, 8)]
    [InlineData("blessure-m15-argent", 0x14, 9)]
    public void TheArmourPresets_WearTheArmourOfTheirName_AndAnOrcsBlowCostsFourThreeTwoOneHearts(string name, int armour, int lifeAfterTheBlow)
    {
        var rules = RealRules();
        var balance = Alundra.Combat.BalanceTables.GetOrCreate(ProjectRootFinder.Find());
        var state = new GameState();
        Build(name).ApplyTo(state);
        var records = new Alundra.Items.EquipmentRecords();

        PlayerManager.FillEquipmentRecords(state, rules.ItemTables, balance, 0, records);
        PlayerManager.ComputeHeroSheet(new Alundra.Entities.EntityScriptProxy { IsPlayer = true }, records);

        Assert.Equal(armour, records.ItemIdOf(Alundra.Items.EquipmentRecords.Armour));
        var orcBlow = balance.Select(341, 0)!.Attacks[0];
        Assert.Equal((2, 4), (orcBlow.Attribute, orcBlow.Power));
        Assert.Equal(lifeAfterTheBlow, Alundra.Combat.Damage.ResolveBalanceTarget(orcBlow, records.HeroSheet, state.PlayerStats.Hp, records, 0));
    }

    [Fact]
    public void TheTorchPreset_IsTheNewGameOnTheLedgeOfTheTorchesOfTheMap92_WithNoFlag()
    {
        var rules = RealRules();
        var save = Build(TorchPresetName);

        // Map 92 (Magyscar), tile (34, 11), level 5: walkable (the cells (30 to 40, 10 to 11) of the map are at the height 5), between the torches of the tiles (33, 10) and (35, 10) (T0 (e), docs/plan-e20-annexe/e20-g2c2/results.md).
        Assert.Equal(92, save.InitialMapId);
        Assert.Equal((34, 11, 5), (save.CameraTileX, save.CameraTileY, save.CameraTileZ));

        // No flag, no entry of the map table beyond the new game's, the new game's counters (items 1, 17 and 25: raw indices 3, 35, 51), the basic sword in hand, life 10 of 10.
        Assert.All(save.GameFlags, word => Assert.Equal(0u, word));
        var expectedCounts = new int[256];
        expectedCounts[3] = expectedCounts[35] = expectedCounts[51] = 1;
        Assert.Equal(expectedCounts, save.NumberOfItems.Select(c => (int)c));
        Assert.Equal(((short)10, (short)10), (save.Hp, save.HpMax));
        Assert.True(save.TryValidate(rules, out var error), error);
    }

    [Fact]
    public void TheDropsPreset_IsTheNewGameAtTheArrivalFromTheMap91IntoTheMap92_WithNoFlag()
    {
        var rules = RealRules();
        var save = Build(DropsPresetName);

        // Map 92 (Magyscar), tile (38, 10), level 5: the arrival of the portal of the map 91 (the box of tiles (40, 43) to (41, 43)), walkable (height 5), inside the box of the four torches (tiles x 26 to 42, y 0 to 28) and of the zone of the program B[1] (tiles x 26 to 42, y 8 to 28) (T0 (f), docs/plan-e20-annexe/e20-g2c3/results.md).
        Assert.Equal(92, save.InitialMapId);
        Assert.Equal((38, 10, 5), (save.CameraTileX, save.CameraTileY, save.CameraTileZ));

        // No flag, the new game's counters (items 1, 17 and 25: raw indices 3, 35, 51), the basic sword in hand, life 10 of 10.
        Assert.All(save.GameFlags, word => Assert.Equal(0u, word));
        var expectedCounts = new int[256];
        expectedCounts[3] = expectedCounts[35] = expectedCounts[51] = 1;
        Assert.Equal(expectedCounts, save.NumberOfItems.Select(c => (int)c));
        Assert.Equal(((short)10, (short)10), (save.Hp, save.HpMax));
        Assert.True(save.TryValidate(rules, out var error), error);
    }

    [Fact]
    public void TheBombPreset_IsTheWeaponLoadoutOnTheCellOfTheGrassPreset_WithTheBombOnTheCircle_AndNoFlag()
    {
        var rules = RealRules();
        var save = Build(BombPresetName);

        // Map 14 (the Beannoids arena), tile (31, 43), level 1: the cell of `herbe-m14`, already validated in game.
        Assert.Equal(14, save.InitialMapId);
        Assert.Equal((31, 43, 1), (save.CameraTileX, save.CameraTileY, save.CameraTileZ));
        Assert.Equal((31, 43, 1), (TestSaves.Presets.Single(p => p.Name == GrassPresetName).TileX, TestSaves.Presets.Single(p => p.Name == GrassPresetName).TileY, TestSaves.Presets.Single(p => p.Name == GrassPresetName).TileZ));

        // No flag; the bomb (item 35, raw index 71) owned and equipped on the Circle; the weapon slot 1 with the basic sword; life 10 of 10.
        Assert.All(save.GameFlags, word => Assert.Equal(0u, word));
        Assert.Equal(1, (int)save.NumberOfItems[71]);
        Assert.Equal(((short)10, (short)10, (short)1, (short)35), (save.Hp, save.HpMax, save.WeaponId, save.ItemId));
        Assert.True(save.TryValidate(rules, out var error), error);
    }

    [Fact]
    public void TheHealPreset_IsTheWeaponLoadoutWithTheBrew_OnTheCellOfTheBombPreset_WithTheHerbOnTheCircle_AndNoFlag()
    {
        var rules = RealRules();
        var save = Build(HealPresetName);

        // Map 14, tile (31, 43), level 1: the cell of `bombe-m14` and `herbe-m14`.
        Assert.Equal(14, save.InitialMapId);
        Assert.Equal((31, 43, 1), (save.CameraTileX, save.CameraTileY, save.CameraTileZ));
        Assert.Equal((31, 43, 1), (TestSaves.Presets.Single(p => p.Name == BombPresetName).TileX, TestSaves.Presets.Single(p => p.Name == BombPresetName).TileY, TestSaves.Presets.Single(p => p.Name == BombPresetName).TileZ));

        // No flag; the five instant items owned (raw index 2 * item + 1): the herb 36 (73, nine), the large potion 37 (75), the extract 38 (77), the brew 39 (79), the small potion 41 (83); the herb on the Circle; the basic sword; life 3 of 10 and magic 1 of 4.
        Assert.All(save.GameFlags, word => Assert.Equal(0u, word));
        Assert.Equal((9, 1, 1, 1, 1), ((int)save.NumberOfItems[73], (int)save.NumberOfItems[75], (int)save.NumberOfItems[77], (int)save.NumberOfItems[79], (int)save.NumberOfItems[83]));
        Assert.Equal(((short)3, (short)10, (short)1, (short)4, (short)1, (short)36), (save.Hp, save.HpMax, save.Mp, save.MpMax, save.WeaponId, save.ItemId));
        Assert.True(save.TryValidate(rules, out var error), error);
    }

    [Fact]
    public void TheCapePresets_AreTheWeaponLoadoutWithTheCape_OnTheFiveCellsOfSand_WithTheCapeOnTheCircle_AndNoFlag()
    {
        var rules = RealRules();

        Assert.Equal(5, CapePresets.Length);
        foreach (var (name, map, tileX, tileY, tileZ) in CapePresets)
        {
            var save = Build(name);

            Assert.Equal(map, save.InitialMapId);
            Assert.Equal((tileX, tileY, tileZ), (save.CameraTileX, save.CameraTileY, save.CameraTileZ));

            // No flag; the cape (item 0x20, raw index 2 * 0x20 + 1 = 65) owned once and on the Circle; the weapon slot 1 with the basic sword; life 10 of 10; the bomb of the loadout still owned (raw index 71).
            Assert.All(save.GameFlags, word => Assert.Equal(0u, word));
            Assert.Equal(1, (int)save.NumberOfItems[65]);
            Assert.Equal(1, (int)save.NumberOfItems[71]);
            Assert.Equal(((short)10, (short)10, (short)1, (short)0x20), (save.Hp, save.HpMax, save.WeaponId, save.ItemId));
            Assert.True(save.TryValidate(rules, out var error), error);
        }
    }

    [Fact]
    public void TheBeansPreset_IsTheWeaponLoadoutWithTheBeans_OnTheCellOfTheMap144_WithTheBeansOnTheCircle_AndNoFlag()
    {
        var rules = RealRules();
        var save = Build(BeansPresetName);

        // Map 144, tile (11, 17), level 1 (D-H3C-6): two tiles south of the magic pot (tile (11, 15)).
        Assert.Equal(144, save.InitialMapId);
        Assert.Equal((11, 17, 1), (save.CameraTileX, save.CameraTileY, save.CameraTileZ));

        // No flag; the beans (item 0x1F, raw index 2 * 0x1F + 1 = 63) owned once and on the Circle; the weapon slot 1 with the basic sword; life 10 of 10; the bomb of the loadout still owned (raw index 71).
        Assert.All(save.GameFlags, word => Assert.Equal(0u, word));
        Assert.Equal(1, (int)save.NumberOfItems[63]);
        Assert.Equal(1, (int)save.NumberOfItems[71]);
        Assert.Equal(((short)10, (short)10, (short)1, (short)0x1F), (save.Hp, save.HpMax, save.WeaponId, save.ItemId));
        Assert.True(save.TryValidate(rules, out var error), error);
        Assert.Equal("test-" + BeansPresetName, TestSaves.Presets.Single(p => p.Name == BeansPresetName).Slot);
    }

    [Fact]
    public void TheRockPreset_IsTheWeaponLoadoutOnTheCellOfTheMap10_WithTheFlags215And712Alone_AndTheBombOnTheCircle()
    {
        var rules = RealRules();
        var save = Build(RockPresetName);

        // Map 10 ("Overworld 2,1-10"), tile (6, 27), level 0: the pixel (6 * 24 + 12, 27 * 16 + 8) = (156, 440), the departure of the arc (r2a) (docs/plan-e20-annexe/e20-h3e/h3e1/t0c/table_b.md).
        Assert.Equal(10, save.InitialMapId);
        Assert.Equal((6, 27, 0), (save.CameraTileX, save.CameraTileY, save.CameraTileZ));
        Assert.Equal((6 * 24 + 12, 27 * 16 + 8), (156, 440));

        // G215 is the word 6 (215 / 32), bit 23 (215 % 32): 0x00800000; G712 is the word 22 (712 / 32), bit 8 (712 % 32): 0x00000100; nothing else is set (G714 stays down: with it the gift of the bomb is skipped).
        for (var word = 0; word < save.GameFlags.Length; word++)
        {
            Assert.Equal(word == 6 ? 0x00800000u : word == 22 ? 0x00000100u : 0u, save.GameFlags[word]);
        }

        // The bomb (item 0x23, raw index 2 * 0x23 + 1 = 71) owned once and on the Circle; the weapon slot 1 with the basic sword; life 10 of 10.
        Assert.Equal(1, (int)save.NumberOfItems[71]);
        Assert.Equal(((short)10, (short)10, (short)1, (short)0x23), (save.Hp, save.HpMax, save.WeaponId, save.ItemId));
        Assert.True(save.TryValidate(rules, out var error), error);
        Assert.Equal("test-" + RockPresetName, TestSaves.Presets.Single(p => p.Name == RockPresetName).Slot);
    }

    [Fact]
    public void TheSlidePreset_IsTheNewGameOnTheCellOfTheMap159_WithNoFlag()
    {
        var rules = RealRules();
        var save = Build(SlidePresetName);

        // Map 159 (Fairy cave, underwater: SlideEffectId 1), tile (34, 22), level 1: a flat, level, walkable cell with no water, ice, current or lock, identical to the 3 x 3 around it and to the ten cells to its east (T0 (f), docs/plan-e20-annexe/e20-i2b/t0/out/f_preset.txt).
        Assert.Equal(159, save.InitialMapId);
        Assert.Equal((34, 22, 1), (save.CameraTileX, save.CameraTileY, save.CameraTileZ));

        // No flag, the new game's counters (items 1, 17 and 25: raw indices 3, 35, 51), nothing else, the basic sword in hand, life 10 of 10.
        Assert.All(save.GameFlags, word => Assert.Equal(0u, word));
        var expectedCounts = new int[256];
        expectedCounts[3] = expectedCounts[35] = expectedCounts[51] = 1;
        Assert.Equal(expectedCounts, save.NumberOfItems.Select(c => (int)c));
        Assert.Equal(((short)10, (short)10), (save.Hp, save.HpMax));
        Assert.True(save.TryValidate(rules, out var error), error);
    }

    [Fact]
    public void TheOlenPreset_IsTheNewGameInOlensDream_OnTheCellBelowOlen_WithTheFlag248Alone()
    {
        var rules = RealRules();
        var save = Build(OlenPresetName);

        // Map 362 (Coal Mine, Olen's Dream), tile (8, 9), level 2: the cell x 192 to 215, y 144 to 159, walkable, two tiles below Olen (tile (8, 7)); not the tile (10, 16) level 2 of B[6] (docs/plan-e20-annexe/e20-a362/t0a.md, (e)).
        Assert.Equal(362, save.InitialMapId);
        Assert.Equal((8, 9, 2), (save.CameraTileX, save.CameraTileY, save.CameraTileZ));
        Assert.NotEqual((10, 16, 2), (save.CameraTileX, save.CameraTileY, save.CameraTileZ));

        // The flag G248 is word 7 (248 / 32), bit 24 (248 % 32): 0x01000000, and nothing else is set.
        for (var word = 0; word < save.GameFlags.Length; word++)
        {
            Assert.Equal(word == 7 ? 0x01000000u : 0u, save.GameFlags[word]);
        }

        // The new game's counters (items 1, 17 and 25: raw indices 3, 35, 51), nothing else, the basic sword in hand, life 10 of 10.
        var expectedCounts = new int[256];
        expectedCounts[3] = expectedCounts[35] = expectedCounts[51] = 1;
        Assert.Equal(expectedCounts, save.NumberOfItems.Select(c => (int)c));
        Assert.Equal(((short)10, (short)10), (save.Hp, save.HpMax));
        Assert.True(save.TryValidate(rules, out var error), error);
    }

    [Fact]
    public void TheC4Map22Preset_IsTheNewGameInLarsCrypt_WithNoFlag() => AssertC4Preset(C4Map22PresetName, 22, 25, 20, 3);

    [Fact]
    public void TheC4Map70Preset_IsTheNewGameOnTheBankOfTheCoastalCave_WithNoFlag() => AssertC4Preset(C4Map70PresetName, 70, 33, 29, 3);

    private static void AssertC4Preset(string name, int map, int tileX, int tileY, int tileZ)
    {
        var rules = RealRules();
        var save = Build(name);

        // Map 22 (Lars' Crypt): the arrival of the author's save 66-crypte-de-lars.sav; map 70 (Coastal Cave): the bank next to the trunk of the record 8 (docs/plan-e20-annexe/e20-g2c1/results.md, T3).
        Assert.Equal((map, tileX, tileY, tileZ), (save.InitialMapId, save.CameraTileX, save.CameraTileY, save.CameraTileZ));
        Assert.All(save.GameFlags, word => Assert.Equal(0u, word));

        // The new game's counters (items 1, 17 and 25: raw indices 3, 35, 51), nothing else.
        var expectedCounts = new int[256];
        expectedCounts[3] = expectedCounts[35] = expectedCounts[51] = 1;
        Assert.Equal(expectedCounts, save.NumberOfItems.Select(c => (int)c));
        Assert.True(save.TryValidate(rules, out var error), error);
    }

    [Fact]
    public void TheLiftPlatformPreset_IsTheNewGameOnThePeninsulaOfTheCoastalCave_WithNoFlag()
    {
        var rules = RealRules();
        var save = Build(LiftPlatformPresetName);

        // Map 72, tile (22, 15), level 5 (the peninsula, 80 px high: pixel (540, 248)), next to the west end of the platform of the record 2 (D-E20-79).
        Assert.Equal(72, save.InitialMapId);
        Assert.Equal((22, 15, 5), (save.CameraTileX, save.CameraTileY, save.CameraTileZ));
        Assert.All(save.GameFlags, word => Assert.Equal(0u, word));

        // The new game's counters (items 1, 17 and 25: raw indices 3, 35, 51), nothing else.
        var expectedCounts = new int[256];
        expectedCounts[3] = expectedCounts[35] = expectedCounts[51] = 1;
        Assert.Equal(expectedCounts, save.NumberOfItems.Select(c => (int)c));
        Assert.True(save.TryValidate(rules, out var error), error);
    }

    [Theory]
    [MemberData(nameof(WeaponNames))]
    public void AWeaponPreset_IsTheNewGamePlusItsLoadout_InEveryField(string name)
    {
        var row = Row(name);

        var save = Build(name);

        Assert.Equal(row.Map, save.InitialMapId);
        Assert.Equal((row.X, row.Y, row.Z), (save.CameraTileX, save.CameraTileY, save.CameraTileZ));
        Assert.All(save.GameFlags, word => Assert.Equal(0u, word));
        for (var i = 0; i < 500; i++)
        {
            Assert.Equal((ushort)i, save.MapIdToInternalMapIndexTable[i]);
        }

        var expectedCounts = new int[256];
        foreach (var (index, count) in CommonCounters.Concat(row.Extra))
        {
            expectedCounts[index] = count;
        }

        Assert.Equal(expectedCounts, save.NumberOfItems.Select(c => (int)c));

        // Life 4 of 10, magic 4 of 4, no gold, the preset's weapon slot, no Circle item, no falcon.
        Assert.Equal(
            ((short)4, (short)10, (short)4, (short)4, (short)0, (short)row.Slot, (short)0, (short)0, (short)0),
            (save.Hp, save.HpMax, save.Mp, save.MpMax, save.Money, save.WeaponId, save.ItemId, save.FalconTemp, save.Falcon));
        Assert.Equal(0u, save.GameTime);
        Assert.Equal((byte)0, save.DeathRetryCount);
    }

    [Theory]
    [MemberData(nameof(WeaponNames))]
    public void AWeaponPreset_ReloadedByTheLoadPath_GivesTheChosenWeapon_TheLifeTheMagicAndTheObjects(string name)
    {
        var row = Row(name);
        var rules = RealRules();
        var reloaded = new GameState();

        Build(name).ApplyTo(reloaded); // the state a load puts in place: the aller-retour of the save.

        Assert.Equal(row.CurrentItem, PlayerManager.GetItemIdFromCurrentWeapon(reloaded, rules.ItemTables));
        Assert.Equal(((short)4, (short)10, (short)4, (short)4), (reloaded.PlayerStats.Hp, reloaded.PlayerStats.HpMax, reloaded.PlayerStats.Mp, reloaded.PlayerStats.MpMax));
        Assert.Equal((short)row.Slot, reloaded.PlayerStats.WeaponId);
        Assert.Equal(9, reloaded.NumberOfItems[73]); // the herbs.
        Assert.Equal(1, reloaded.NumberOfItems[71]); // the bomb.
        foreach (var (index, count) in CommonCounters.Concat(row.Extra))
        {
            Assert.Equal(count, reloaded.NumberOfItems[index]);
        }
    }

    [Fact]
    public void ArsenalA_And_ArsenalB_GiveOneWeaponPerSlot_TheHighestRankOfTheSlotEquipped()
    {
        var rules = RealRules();
        var expected = new Dictionary<string, uint[]>
        {
            // Slots 1 to 6: the sword (arsenal-b: the Holy Sword 4 over the kit's dagger 1), the bow, the flail, the ice rod, the fire rod, the staff.
            ["arsenal-a-m14"] = [1, 5, 9, 14, 16, 7],
            ["arsenal-b-m14"] = [4, 6, 10, 14, 16, 7],
        };

        foreach (var (name, items) in expected)
        {
            var state = new GameState();
            Build(name).ApplyTo(state);
            for (var slot = 1; slot <= 6; slot++)
            {
                PlayerManager.SetPlayerWeaponId(state, rules.ItemTables, slot);
                Assert.Equal(items[slot - 1], PlayerManager.GetItemIdFromCurrentWeapon(state, rules.ItemTables));
            }
        }
    }

    [Fact]
    public void TheOptionalFields_AreAppliedThroughTheSetters_AfterTheKit_AndTheEdgesAreAccepted()
    {
        var preset = new TestSaves.Preset(
            "custom", "test-custom", 14, 8, 6, 0, [], [], [], [(5, (short)1)],
            Weapon: -1, Item: 36, Hp: 50, HpMax: 50, Mp: 4, MpMax: 4, Money: 9999);

        Assert.True(TestSaves.TryBuild(preset, RealRules(), out var save, out var error), error);

        Assert.Equal(
            ((short)50, (short)50, (short)4, (short)4, (short)9999, (short)-1, (short)36),
            (save!.Hp, save.HpMax, save.Mp, save.MpMax, save.Money, save.WeaponId, save.ItemId));
        Assert.Equal(1, save.NumberOfItems[5]);
    }

    [Fact]
    public void WithoutTheOptionalFields_ThePresetKeepsTheNewGamesValues()
    {
        var preset = new TestSaves.Preset("custom", "test-custom", 14, 8, 6, 0, [], [], [], []);

        Assert.True(TestSaves.TryBuild(preset, RealRules(), out var save, out var error), error);

        Assert.Equal(
            ((short)10, (short)10, (short)0, (short)0, (short)0, (short)1, (short)0),
            (save!.Hp, save.HpMax, save.Mp, save.MpMax, save.Money, save.WeaponId, save.ItemId));
    }

    private static TestSaves.Preset WithFields(
        int? weapon = null, int? item = null, int? hp = null, int? hpMax = null, int? mp = null, int? mpMax = null, int? money = null)
        => new("custom", "test-custom", 14, 8, 6, 0, [], [], [], [], weapon, item, hp, hpMax, mp, mpMax, money);

    public static TheoryData<string, int?, int?, int?, int?, int?, int?, int?> OutOfDomain => new()
    {
        // field named in the message, then weapon, item, hp, hpMax, mp, mpMax, money.
        { "hpMax ", null, null, null, 51, null, null, null },
        { "hpMax ", null, null, null, -1, null, null, null },
        { "hp ", null, null, 11, 10, null, null, null }, // 11 over the maximum declared with it.
        { "hp ", null, null, 11, null, null, null, null }, // 11 over the new game's maximum 10.
        { "hp ", null, null, -1, null, null, null, null },
        { "mpMax ", null, null, null, null, null, 5, null },
        { "mpMax ", null, null, null, null, null, -1, null },
        { "mp ", null, null, null, null, 5, 4, null },
        { "mp ", null, null, null, null, 1, null, null }, // 1 over the new game's magic maximum 0.
        { "money ", null, null, null, null, null, null, 10000 },
        { "money ", null, null, null, null, null, null, -1 },
        { "weapon ", 0, null, null, null, null, null, null },
        { "weapon ", 7, null, null, null, null, null, null },
        { "weapon ", -2, null, null, null, null, null, null },
        { "item ", null, 99, null, null, null, null, null },
        { "item ", null, -1, null, null, null, null, null },
    };

    [Theory]
    [MemberData(nameof(OutOfDomain))]
    public void AnOptionalFieldOutsideItsDomain_IsRefusedByCheckPreset_NotClamped(
        string field, int? weapon, int? item, int? hp, int? hpMax, int? mp, int? mpMax, int? money)
    {
        var ok = TestSaves.TryBuild(WithFields(weapon, item, hp, hpMax, mp, mpMax, money), RealRules(), out var save, out var error);

        Assert.False(ok);
        Assert.Null(save);
        Assert.Contains("preset 'custom'", error);
        Assert.Contains(field, error);
    }

    // ---- The existing application path (the pattern of SaveGameApplyTests) ----------------------------

    [Theory]
    [MemberData(nameof(PresetNames))]
    public void APreset_AppliedByTheExistingLoadPath_PutsItsFlagsAndTableInTheArrivalState(string name)
    {
        var expected = For(name);
        var keys = new HeldKeys();
        var slots = new FakeSaveSlots();
        var director = SaveGameDirector.Instance;
        SaveGameDirector.RecipeKeysEnabledOverrideForTests = true;
        director.KeyHeldProviderForTests = keys.IsHeld;
        director.SaveSlots = slots;
        director.RulesFactoryForTests = RealRules;
        slots.Slots.Add(new SlotEntry("test-" + name, true, T0));
        WarpDirector.Instance.AttachToWorld(BuildGameManager(), null, FindProjectRoot());

        var state = GameState.Instance;
        slots.LoadedSave = Build(name);
        director.UpdateRecipeKeys(null, state, Map389WorldName, HeroAt());
        keys.Held.Add(Keys.F9);
        director.UpdateRecipeKeys(null, state, Map389WorldName, HeroAt());
        keys.Held.Clear();
        Assert.True(director.HasPendingLoad);

        state.InstallForMapEntry();
        director.ApplyPendingLoad(state, expected.MapId);

        foreach (var (word, value) in expected.Flags)
        {
            Assert.Equal(value, state.GameFlags[word]);
        }

        foreach (var (index, value) in expected.Table)
        {
            Assert.Equal(value, state.MapIdToInternalMapIndexTable[index]);
        }

        Assert.Equal(1, state.NumberOfItems[3]);
        Assert.Equal(10, state.PlayerStats.HpMax);
    }

    // ---- E20.b2 T2: the presets of the Legendary Sword (docs/plan-e20-heros.md section 1.4.1, D-B2-3; cells: docs/plan-e20-annexe/e20-b2/results.md, "Cells for the presets") -------------

    /// <summary>
    /// `legende-m7`: the Overworld 1,2-7, tile (25, 17), level 7 (pixel (612, 280, 112), straight south of the transparent block of the record 28 at the tile (25, 16)), on the new game's kit with the death counter at 20 and the flag 1787
    /// (the Snow King's gift, word 55 bit 27) down; the item 8 is not owned: the scene gives it. Walk north into the block.
    /// </summary>
    [Fact]
    public void TheLegendM7Preset_IsTheNewGameUnderABlockOfTheSnowKing_WithTheDeathCounterAt20_NoFlag_AndNoItem8()
    {
        var rules = RealRules();
        var save = Build(LegendM7PresetName);

        Assert.Equal(7, save.InitialMapId);
        Assert.Equal((25, 17, 7), (save.CameraTileX, save.CameraTileY, save.CameraTileZ));
        Assert.Equal((byte)20, save.DeathRetryCount);
        Assert.All(save.GameFlags, word => Assert.Equal(0u, word)); // the flag 1787 and every other flag down.

        // The new game's counters (items 1, 17 and 25: raw indices 3, 35, 51), nothing else: the Legendary Sword (raw index 17) is not owned.
        var expectedCounts = new int[256];
        expectedCounts[3] = expectedCounts[35] = expectedCounts[51] = 1;
        Assert.Equal(expectedCounts, save.NumberOfItems.Select(c => (int)c));
        Assert.Equal(((short)10, (short)10, (short)0, (short)0, (short)0, (short)1), (save.Hp, save.HpMax, save.Mp, save.MpMax, save.Money, save.WeaponId));
        Assert.True(save.TryValidate(rules, out var error), error);
    }

    [Fact]
    public void TheLegendM7Preset_ReloadedByTheLoadPath_PutsTheDeathCounterAt20_AndTheBasicSwordInHand()
    {
        var rules = RealRules();
        var reloaded = new GameState();

        Build(LegendM7PresetName).ApplyTo(reloaded);

        Assert.Equal((byte)20, reloaded.DeathRetryCount);
        Assert.Equal(1u, PlayerManager.GetItemIdFromCurrentWeapon(reloaded, rules.ItemTables));
    }

    [Fact]
    public void TheOtherPresets_LeaveTheDeathCounterAtZero()
    {
        foreach (var name in AllPresetNames.Where(n => n != LegendM7PresetName))
        {
            Assert.Equal((byte)0, Build(name).DeathRetryCount);
        }
    }

    [Theory]
    [InlineData(-1)]
    [InlineData(256)]
    public void ADeathRetryCountOutsideItsByte_IsRefusedByCheckPreset_NotWrapped(int count)
    {
        var preset = new TestSaves.Preset("custom", "test-custom", 14, 8, 6, 0, [], [], [], [], DeathRetryCount: count);

        Assert.False(TestSaves.TryBuild(preset, RealRules(), out var save, out var error));

        Assert.Null(save);
        Assert.Contains("preset 'custom'", error);
        Assert.Contains("deathRetryCount ", error);
    }

    [Theory]
    [InlineData(0)]
    [InlineData(1)]
    [InlineData(255)]
    public void ADeathRetryCountAtTheEdgesOfItsByte_IsAccepted_AndReachesTheSave(int count)
    {
        var preset = new TestSaves.Preset("custom", "test-custom", 14, 8, 6, 0, [], [], [], [], DeathRetryCount: count);

        Assert.True(TestSaves.TryBuild(preset, RealRules(), out var save, out var error), error);

        Assert.Equal((byte)count, save!.DeathRetryCount);
    }
}
