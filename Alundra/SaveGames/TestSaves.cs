#nullable enable
using System;
using System.Collections.Generic;
using System.Globalization;
using Alundra.Session;
using Alundra.Hero;

namespace Alundra.SaveGames;

/// <summary>
/// E19.d2a S1 (docs/plan-e19-opcodes.md section 1.2h.1, D-E19-33): the presets of the test saves - a new game
/// plus the few flags, map-table entries and item counters that a map of the story chain reads - and the
/// builder that turns one into an <see cref="SaveGame"/>.
///
/// <para>Pure and without any global state or disk access: the builder starts from a fresh
/// <see cref="GameState"/> (flags at 0, identity map table), runs the new game's own
/// <see cref="PlayerManager.InitializeNewGameStats"/> and
/// <see cref="PlayerManager.InitializeNewGameInventory"/> with the item tables of the rules, applies the
/// preset, captures with <see cref="SaveGame.Capture"/> and validates with the real
/// <see cref="SaveGameRules"/>. A refusal is a <c>false</c> with a message, never an exception.</para>
///
/// <para>A save never carries the temporary flags (id &gt;= 0x8000) and keeps only the first
/// <see cref="SaveGame.GameFlagWordCount"/> words of the persistent bank, so a flag id of 2048 and above
/// would be lost silently by <see cref="SaveGame.Capture"/>: both are refused up front.</para>
///
/// <para>The slot of each preset is fixed, <c>test-&lt;name&gt;</c>, and follows the slot-name rule of the
/// engine's ADR-0044 (1 to 32 characters among <c>a-z0-9_-</c>), which the engine keeps internal.</para>
/// </summary>
public static class TestSaves
{
    /// <summary>The first id of the temporary flag bank (<c>g_temporaryFlags</c>), never saved.</summary>
    private const uint TemporaryFlagBit = 0x8000;

    /// <summary>The first persistent flag id a save cannot hold: 64 words of 32 bits.</summary>
    private const uint FirstUnsavedFlag = SaveGame.GameFlagWordCount * 32;

    /// <summary>
    /// One test save: where the hero arrives and what differs from a new game. The eight last fields are optional (E20.f0 T3, docs/plan-e20-heros.md section 1.8; E20.b2 T2 for the last): a
    /// <c>null</c> keeps the new game's value, otherwise the value goes through the DLL's own setter after the new-game kit and the item counters
    /// (<see cref="PlayerManager.SetPlayerHpMax"/>, <see cref="PlayerManager.SetPlayerHp"/>, <see cref="PlayerManager.SetPlayerMpMax"/>,
    /// <see cref="PlayerManager.SetPlayerMp"/>, <see cref="PlayerManager.SetMoney"/>, <see cref="PlayerManager.SetPlayerWeaponId"/>,
    /// <see cref="PlayerManager.SetCurrentItemId"/>; the death-retry counter is a plain byte of the state, <see cref="GameState.DeathRetryCount"/>, read by the script opcode 0xC2), and <see cref="CheckPreset"/> refuses a value
    /// outside the save's domains instead of letting a setter clamp it. <c>Weapon</c> is the equipped weapon SLOT (-1 or 1 to 6), <c>Item</c> the Circle item, <c>DeathRetryCount</c> the count of resumptions after a death (0 to 255).
    /// </summary>
    public sealed record Preset(
        string Name,
        string Slot,
        int MapId,
        int TileX,
        int TileY,
        int TileZ,
        IReadOnlyList<uint> FlagsToSet,
        IReadOnlyList<uint> FlagsToClear,
        IReadOnlyList<(int Index, ushort Value)> MapTableEntries,
        IReadOnlyList<(int Index, short Count)> ItemCounts,
        int? Weapon = null,
        int? Item = null,
        int? Hp = null,
        int? HpMax = null,
        int? Mp = null,
        int? MpMax = null,
        int? Money = null,
        int? DeathRetryCount = null);

    /// <summary>The raw <c>NumberOfItems</c> index of an item's counter: <c>2 * item + 1</c>.</summary>
    private static int CounterIndex(int item) => 2 * item + 1;

    /// <summary>
    /// What every weapon test save carries besides its weapons (docs/plan-e20-annexe/e20-armes/test-means.md section 7): the bomb (35, one), the herbs (36, nine), the
    /// strength and magic elixirs (37, 38), the fortifier (41) and the four scrolls (43, 45, 47, 49). The kit's basic sword (item 1) stays: the highest rank of a slot
    /// wins whatever the lower ones (f-check.md row 43, correction C10).
    /// </summary>
    private static readonly (int Item, short Count)[] TestKitItems =
    [
        (35, 1), (36, 9), (37, 1), (38, 1), (41, 1), (43, 1), (45, 1), (47, 1), (49, 1),
    ];

    private static IReadOnlyList<(int Index, short Count)> Loadout(params int[] extraItems)
    {
        var counts = new List<(int Index, short Count)>();
        foreach (var (item, count) in TestKitItems)
        {
            counts.Add((CounterIndex(item), count));
        }

        foreach (var item in extraItems)
        {
            counts.Add((CounterIndex(item), 1));
        }

        return counts;
    }

    /// <summary>A weapon test save: the loadout above on a map, the weapon slot equipped, life 4 of 10 and magic 4 of 4 (herbs and the staff need both to be testable).</summary>
    private static Preset WeaponPreset(string name, int mapId, int tileX, int tileY, int tileZ, int weaponSlot, params int[] extraItems)
        => new(
            name, "test-" + name, mapId, tileX, tileY, tileZ,
            [], [], [], Loadout(extraItems),
            Weapon: weaponSlot, Hp: 4, HpMax: 10, Mp: 4, MpMax: 4);

    /// <summary>A hurt-hero test save (E20.c2b T4): life 10 of 10 and the basic sword of the new game's kit, the armours, the boots of level 3, the bracelet and the charm on top.</summary>
    private static Preset BlessurePreset(string name, int mapId, int tileX, int tileY, int tileZ)
        => new(
            name, "test-" + name, mapId, tileX, tileY, tileZ,
            [], [], [], [(CounterIndex(0x12), 1), (CounterIndex(0x13), 1), (CounterIndex(0x14), 1), (CounterIndex(0x1C), 1), (CounterIndex(0x35), 1), (CounterIndex(0x36), 1)]);

    /// <summary>An armour test save (E20.c2c T1, D-C2C-1): the cell of <c>blessure-m15</c>, life 10 of 10, the basic sword and the new game's kit (with the cloth armour 0x11), and at most one armour on top: <paramref name="armourItem"/>, or none for the cloth armour. No boots, no bracelet, no charm.</summary>
    private static Preset ArmourPreset(string name, int? armourItem)
        => new(
            name, "test-" + name, 15, 7, 33, 7,
            [], [], [], armourItem is { } armour ? [(CounterIndex(armour), 1)] : []);

    /// <summary>
    /// The presets, values written in advance (docs/plan-e19-opcodes.md, S1). Flags: G203 = word 6 bit 11, G204 =
    /// word 6 bit 12, G1651 to G1655 = word 51 bits 19 to 23, G1660 = word 51 bit 28. Tables, from the original's
    /// setters: opcode 0x38 at 117 <c>@1068</c> (<c>[162] = 176</c>) and 178 <c>C[6]</c> (<c>[176] = 183</c>,
    /// <c>[162] = 183</c>).
    /// </summary>
    public static IReadOnlyList<Preset> Presets { get; } =
    [
        new Preset(
            "day3-after-dream", "test-day3-after-dream", 179, 17, 7, 1,
            [203u, 1651u, 1660u],
            [],
            [(162, (ushort)176)],
            []),
        new Preset(
            "day4-meeting", "test-day4-meeting", 185, 5, 18, 1,
            [204u, 1651u, 1652u, 1653u, 1654u, 1655u],
            [203u],
            [(162, (ushort)183), (176, (ushort)183)],
            []),

        // E20.f0 T3: the weapon test saves (docs/plan-e20-annexe/e20-armes/test-means.md section 7). The weapon items by slot: 1 sword (1, 2, 3, 4, 8), 2 bows (5, 6), 3 flails (9, 10),
        // 4 ice rod (14), 5 fire rod (16), 6 magic staff (7); the books 44, 46, 48, 50 win over the scrolls of their slot. Map 14 is the Beannoides arena (tile (8, 6, 0)); the
        // fire rod save arrives on map 303 (38, 11, 1) and the bow save on map 16 (34, 31, 3), where the arenas A3 and A4 stand.
        WeaponPreset("arsenal-a-m14", 14, 8, 6, 0, 1, 5, 9, 14, 16, 7),
        WeaponPreset("arsenal-b-m14", 14, 8, 6, 0, 1, 4, 6, 10, 14, 16, 7, 44, 46, 48, 50),
        WeaponPreset("steel-m14", 14, 8, 6, 0, 1, 2),
        WeaponPreset("demon-m14", 14, 8, 6, 0, 1, 3),
        WeaponPreset("fire-m303", 303, 38, 11, 1, 5, 5, 9, 14, 16, 7),
        WeaponPreset("arrow-m16", 16, 34, 31, 3, 2, 5, 9, 14, 16, 7),

        // E20.i T5 (docs/plan-e20-heros.md section 1.14): the swim. Map 14, tile (40, 48, 1), on the bank of the pond (81 deep cells at the tiles x 40 to 46, y 43 to 59, height 0; the bank is height 1, walkable, no
        // portal floor), with the swim boots (item 0x1B, level 2) on top of the new game's kit. Walk south off the bank into the water. Without the boots the original stops the hero at the edge of the deep water
        // (O-E19-22, ported by E20.i2a): see `mur-m14` below.
        new Preset("swim-m14", "test-swim-m14", 14, 40, 48, 1, [], [], [], [(CounterIndex(0x1B), 1)]),

        // E20.i2a (D-I2A-5, docs/plan-e20-heros.md section 1.14.2, T0 (e)): the wall of the deep water. `mur-m14` is `swim-m14` without the boots: map 14, tile (40, 48, 1), the bank of the pond (height 1; deep water from the row 49), the
        // new game's kit alone, the boots level 0. Walk south: the hero stops at the edge of the water, as the original does (O-E19-22); with `swim-m14` it falls in and swims.
        new Preset("mur-m14", "test-mur-m14", 14, 40, 48, 1, [], [], [], []),

        // E20.e0c T4 (docs/plan-e20-heros.md section 1.26, T0 (k)): the pickup recipes, on the new game's kit (the basic sword) with HP 4/10 and MP 2/4 so that the hearts, the herbs and the crystals show. `pickup-m11`: the Debug zone (map 11),
        // tile (27, 18, 10), the hero rests on the ground; to the north on the same column the herb (27, 16), the Small Potion (27, 15) and the Large Potion (27, 14); the Magic Extract (29, 15), the Brew (29, 14) and a key (24, 20); the 22 key objects
        // are in the rows 22 to 30. `loot-m14`: the Beannoides arena (map 14), tile (19, 34, 3), a Beannoid 72 pixels to the east at the same height (record 1, tile (22, 34, 3)); kill several, what they let fall depends on the generator.
        new Preset("pickup-m11", "test-pickup-m11", 11, 27, 18, 10, [], [], [], [], Weapon: 1, Hp: 4, HpMax: 10, Mp: 2, MpMax: 4),
        new Preset("loot-m14", "test-loot-m14", 14, 19, 34, 3, [], [], [], [], Weapon: 1, Hp: 4, HpMax: 10, Mp: 2, MpMax: 4),

        // E20.e T3 (docs/plan-e20-heros.md section 1.27): the cut of the grass. Map 14, tile (31, 43, 1), on the flat ground (height 1) east of the 16 bushes of the cells 26 to 29, rows 40 to 44 (the rows 43 and 44 are walkable up to the
        // bushes; row 42 is a wall to the east). The kit with the Steel Edge in the slot 1 (a tap of the Square cuts with the swing 0x3F, a held Square cuts with the wave when it is released). A save cannot carry the direction
        // (always 0, south): walk west first, then swing.
        WeaponPreset("herbe-m14", 14, 31, 43, 1, 1, 2),

        // E19.d2c2 D5b T7 (docs/plan-e19-opcodes.md section 1.2h.3.2b, D-D5B-10, D-E19-124): the lift of the map 22. Tile (46, 8), level 2, south of the right-hand lever, on the new game's kit. A start already on the platform is
        // impossible (the state of the lever, the temporary flags T1 and T3, is not saved): strike the lever, go down into the hollow, jump onto the platform and wait; Alundra rises with it.
        new Preset("elevator-m22", "test-elevator-m22", 22, 46, 8, 2, [], [], [], []),

        // E20.g4a T1 (docs/plan-e20-heros.md section 1.29.1): the barricade of the ship Klark (map 392). Tile (29, 13), level 4, with the flag G1641 posed (the same start as the arc A5: the ArcSpec of
        // ShipCorridorArcTests). The map program B1 walks the hero 48 pixels east to (775, 216), then leaves him the hand: hold Down, then Left along the north wall of the door (the hero is aligned
        // on y = 295 + a multiple of 0.5), jump (Cross + Left) when he is flush against the crates (x = 657), land on the low crate, walk off its west edge and go round the crate rec9 by the south.
        // Do not hold a direction when the ship polls the pad (every 16 ticks): the hero rolls in a random direction.
        new Preset("barricade-m392", "test-barricade-m392", 392, 29, 13, 4, [1641u], [], [], []),

        // E20.g1b T2 (docs/plan-e20-heros.md section 1.24.4, D-E20-71): the recipe of the lifting, on the map 72 (Coastal Cave). Tile (10, 12), level 3 (the west bank, 48 px high), on the new game's kit with no flag: the jar "Cruche generique" of the record 37 stands
        // 48 px to the west of the arrival, at (204, 200), the barrel (record 1, a top of 16 px) at (180, 200) 24 px behind it; walk west into the jar and press the Square (a save cannot carry the direction, always south). Carry the jar west, jump onto the barrel (Cross + Left),
        // and throw it with the Square: it breaks. The platform "Plateforme flottante (grande)" (record 2) shuttles 96 px east and west by itself over the lagoon at 64 px (top 72); the peninsula of 80 px that touches its west end is not reachable on foot from the bank
        // (32 px up), so the ride of the platform is a recipe of the arc and not of the save.
        new Preset("porter-m72", "test-porter-m72", 72, 10, 12, 3, [], [], [], []),

        // E20.g4b D-E20-79 (docs/plan-e20-heros.md section 1.0): the platform step of the recipe of the lifting, on the map 72. Tile (22, 15), level 5 (the peninsula, 80 px high: pixel (540, 248), the cells of the columns 17 to 22 of the row 16 and 21, 22 of the row 15),
        // next to the west end of the platform "Plateforme flottante (grande)" (record 2), which the bank preset cannot reach on foot (a climb of 32 px, the jump rises 27.5 px). Wait for the platform to come back to its west end and walk east onto it. The other steps of the recipe start from porter-m72.
        new Preset("porter-plateforme-m72", "test-porter-plateforme-m72", 72, 22, 15, 5, [], [], [], []),

        // E20.g2c1 T3 (docs/plan-e20-heros.md section 1.24.5, D-G2C1-9): the transportable objects of the family C4. `c4-m22`: Lars' Crypt (map 22), tile (25, 20), level 3 (the arrival of the author's save 66-crypte-de-lars.sav), on the new game's kit, no flag:
        // the two barrels of the map are the records 21 at (888, 464) and 33 at (1104, 240); lift one with the Square, carry it, throw it against an enemy (it breaks) or against a wall in its rise (it rebounds).
        new Preset("c4-m22", "test-c4-m22", 22, 25, 20, 3, [], [], [], []),

        // `c4-m70`: the Coastal Cave (map 70), tile (33, 29), level 3 (48 px, the bank), on the new game's kit, no flag: the trunk of the record 8 stands 24 px to the north-west at (780, 456), out of the water, and the five trunks of the records 9 to 12 and 21 float
        // on the water to the north (they float from the load: the animation 5, the slope 4). Lift the trunk of the record 8, throw it into the water: it floats.
        new Preset("c4-m70", "test-c4-m70", 70, 33, 29, 3, [], [], [], []),

        // E20.e0d T3 (docs/plan-e20-heros.md section 1.26.2, D-E0D-11): the chests. The hero arrives on the tile north of a chest (a save cannot carry the direction, always south: the chest is straight ahead); push against it and press the Square. On the new game's kit with HP 4/10 and
        // MP 1/2 so that the seed (+1 to the magic maximum, up to 4) and the hearts show; no flag, every chest closed. `coffre-m15`: the Overworld 3,2 (map 15), tile (35, 41, 5), the magic seed (flag 1741) at (35, 42, 5); the same map has three chests of herbs (records 21 to 23) and the
        // preset carries 7 herbs (the bag holds 9): the second one fills the bag and the third answers "too many things to carry" (the chest closes again). `coffre-m11`: the Debug zone, tile (7, 23, 13), the life vessel with no flag (it fills itself at every entry). `coffre-m0`: the test map,
        // tile (13, 2, 0), the Epee (a key object: the fanfare). `coffre-m117`: Tarn's Manor (unused, broken), tile (42, 40, 2), the Key (flag 260) that the door of the map 115 consumes.
        new Preset("coffre-m15", "test-coffre-m15", 15, 35, 41, 5, [], [], [], [(CounterIndex(0x24), 7)], Weapon: 1, Hp: 4, HpMax: 10, Mp: 1, MpMax: 2),
        new Preset("coffre-m11", "test-coffre-m11", 11, 7, 23, 13, [], [], [], [], Weapon: 1, Hp: 4, HpMax: 10, Mp: 1, MpMax: 2),
        new Preset("coffre-m0", "test-coffre-m0", 0, 13, 2, 0, [], [], [], [], Weapon: 1, Hp: 4, HpMax: 10, Mp: 1, MpMax: 2),
        new Preset("coffre-m117", "test-coffre-m117", 117, 42, 40, 2, [], [], [], [], Weapon: 1, Hp: 4, HpMax: 10, Mp: 1, MpMax: 2),

        // E20.b2 T2 (docs/plan-e20-heros.md section 1.4.1, D-B2-3): the Legendary Sword (item 8, 51 damage on a Beannoid, no charge, no aura, no wave). `legende-m14`: the Beannoids arena (map 14), tile (8, 6, 0), the weapon loadout and the item 8 (rank 4
        // over the kit's sword): strike a Beannoid. `legende-m7`: the Overworld 1,2-7, tile (25, 17, 7), straight south of the transparent block of the record 28 (tile (25, 16)), on the new game's kit with the death-retry counter at 20 and no flag: a save
        // cannot carry the direction, so walk north into the block; the Snow King's scene (B[10], 0xC2 [20]) gives the item 8 and sets the flag 1787. The original gives it only to a player who resumed after a death 20 times or more (E18 is not ported:
        // the counter is only ever set by this preset).
        WeaponPreset("legende-m14", 14, 8, 6, 0, 1, 8),
        new Preset("legende-m7", "test-legende-m7", 7, 25, 17, 7, [], [], [], [], DeathRetryCount: 20),

        // E20.c2b T4 (docs/plan-e20-heros.md section 1.12.1, D-C2B-12): the hurt hero, on the new game's kit (the basic sword, the cloth armour, life 10/10) with the armours 0x12, 0x13 and 0x14, the boots of level 3 (0x1C), the bracelet (0x35) and the Charm of Nava (0x36) in the bag.
        // `blessure-m15`: the Overworld 3,2 (map 15), tile (7, 33, 7), the ground at height 14: the two orcs (sprite 85, records at the tiles (7, 30) and (7, 36)) stand three tiles (48 px) north and south of the arrival; walk to one and let it hit you. `blessure-m14`: the
        // Beannoids arena (map 14), tile (5, 29, 5): the Beannoid of the record 0 stands three tiles north at the tile (5, 26); the cells (5, 27 to 29) are walkable at the same height. Neither map has a hazard cell, which the boots of level 3 would spare anyway. The
        // game wears the best armour owned (FillEquipmentRecords), the silver one here, so the blow of an orc costs 1 heart; the 4, 3, 2 hearts of the lower armours are the presets `blessure-m15-tissu`, `-cuir`, `-ancienne` (below).
        BlessurePreset("blessure-m15", 15, 7, 33, 7),
        BlessurePreset("blessure-m14", 14, 5, 29, 5),

        // E20.c2c T1 (docs/plan-e20-heros.md section 1.12.2, D-C2C-1): one armour each, on the cell of `blessure-m15` (the orc blow costs 4, 3, 2, 1 hearts): the cloth armour of the kit (0x11), the leather one (0x12), the ancient one (0x13) and the silver one (0x14); no boots, no bracelet (it would change the count), no charm.
        ArmourPreset("blessure-m15-tissu", null),
        ArmourPreset("blessure-m15-cuir", 0x12),
        ArmourPreset("blessure-m15-ancienne", 0x13),
        ArmourPreset("blessure-m15-argent", 0x14),

        // E20.A362 T1 (docs/plan-e20-heros.md section 1.30.1a, D-A362-2): the scene of Olen's dream (the map 362, Coal Mine). Tile (8, 9), level 2 (the cell x 192 to 215, y 144 to 159, walkable), two tiles below Olen (tile (8, 7)) at the pixel column of the arrival of the arc A362, on the new
        // game's kit, with the flag G248 (set by the map 363; word 7, bit 24) and no other: without it Olen repeats his first conversation. It is not the tile (10, 16) level 2 of the program B[6] (the arrival from the map 185). A save cannot carry the direction: walk up to Olen and press the button;
        // he talks, throws his bomb, and the bomb explodes against the lid of the bomb stalk, which stays in place until E20.h3a, then the four Murutas come out.
        new Preset("olen-m362", "test-olen-m362", 362, 8, 9, 2, [248u], [], [], []),

        // E20.g2c2 T2 (docs/plan-e20-heros.md section 1.24.5, D-G2C2-7): the torches of the map 92 (Magyscar), on the new game's kit with no flag. Tile (34, 11), level 5: the cell (x 816 to 839, y 176 to 191) is walkable (the cells (30 to 40, 10 to 11) are all at the height 5, T0 (e) of
        // docs/plan-e20-annexe/e20-g2c2/results.md), on the ledge between the torches of the tiles (33, 10) and (35, 10) (the records 43 to 46 stand on the row 10 at the tiles 31, 33, 35, 37), one tile south of them, four levels above the room of the four switches at the tiles (31, 15), (34, 14), (34, 17) and (37, 15). A save cannot
        // carry the direction: lift a torch (Square against it), throw it south onto a switch (the switch lights, then its flame burns for 39 ticks); then the lever (the record 14, tile (2, 19)) lets four torches fall on the east room, each of which burns where it lands. The brambles are for the save 160 (the map 86).
        new Preset("torche-m92", "test-torche-m92", 92, 34, 11, 5, [], [], [], []),

        // E20.g2c3 T2 (docs/plan-e20-heros.md section 1.24.5, D-G2C3-6): the arrival of the portal from the map 91 into the map 92 (Magyscar), on the new game's kit with no flag. Tile (38, 10), level 5 (the pixel centre (924, 168); the cell is walkable, T0 (f),
        // docs/plan-e20-annexe/e20-g2c3/results.md): the only arrival from the 91 that holds the four torches of the top row (the records 43 to 46) and the zone of the program B[1], which makes four drops of water fall on them after 603 ticks. A save cannot carry the direction:
        // stay at the back of the room about 13.5 seconds (674 ticks) and the four drops put the four torches out without a flame; lift a torch (Square against it) and stand under a drop: it goes out in the hands of Alundra, who stays standing, unhurt.
        new Preset("gouttes-m92", "test-gouttes-m92", 92, 38, 10, 5, [], [], [], []),

        // E20.h3b T3 (docs/plan-e20-heros.md section 1.30.3): the bomb in the hands. Map 14 (the Beannoids arena), tile (31, 43), level 1: the cell of `herbe-m14`, already validated in game (flat, walkable; the 16 bushes of the cells 26 to 29, rows 40 to 44, are a few
        // cells to the west, the row 42 is a wall to the east). The weapon loadout (the bomb, item 35, among the items) with the bomb on the Circle (item 35) and the basic sword; life 10 of 10, since the explosion hurts (5 hearts). A save cannot carry the direction (always
        // south): press the Circle (the bomb is born in the hands, the fuse runs 241 ticks), walk, jump with it, throw it with the Square (34.5 px east or west, 23 px north or south; walk west first to cut the bushes). Stand off the throw: facing south the
        // bomb lands half a pixel inside the zone of its own explosion and hurts you (Q-H3B-1, as the original). At most three bombs are in the world at once.
        new Preset("bombe-m14", "test-bombe-m14", 14, 31, 43, 1, [], [], [], Loadout(), Weapon: 1, Item: 35),

        // E20.h1 T2 (docs/plan-e20-heros.md section 1.30.5, Q-H1-1 answered A on 2026-10-22): the five instant items in the bag. Map 14 (the Beannoids arena), tile (31, 43), level 1: the cell of `herbe-m14` and `bombe-m14`. The weapon loadout with the brew (item 39) added, so the bag holds the herb (36, nine), the large potion (37), the magic extract (38),
        // the brew (39) and the small potion (41); the herb on the Circle, the basic sword, life 3 of 10 and magic 1 of 4. Press the Circle: the life rises (the herb gives 5 at least, a quarter of the maximum), the sound, the rings or sparks, one herb less; change the object by the menu to drink the others; at full life or magic the sound 3 and nothing consumed.
        new Preset("heal-m14", "test-heal-m14", 14, 31, 43, 1, [], [], [], Loadout(39), Weapon: 1, Item: 36, Hp: 3, HpMax: 10, Mp: 1, MpMax: 4),

        // E20.h2 T3 (docs/plan-e20-heros.md section 1.30.6, D-H2-3): the sand cape in the bag, five cells of sand. Each is a flat, level 3x3 of sand without a current (docs/plan-e20-annexe/e20-h2/t0/preset/check_presets.txt): the map 402 (9, 16, 1), the map 450 (20, 46, 2), the map 19 (44, 40, 2: a block
        // without a current, not the cell (46, 30), which is on one), the map 26 (7, 34, 1) and the map 406 (12, 10, 1). The weapon loadout with the cape (item 0x20) added, the cape on the Circle, the basic sword, life 10 of 10. A save cannot carry the direction (always south): press the Circle on the sand
        // (the plunge, 72 ticks), walk and dash under the sand, aim at an edge (the stop), press the Circle again to come out (72 ticks), the Circle on the grass is refused (the sound 3), the Start menu is refused under the sand.
        new Preset("cape-m402", "test-cape-m402", 402, 9, 16, 1, [], [], [], Loadout(0x20), Weapon: 1, Item: 0x20),
        new Preset("cape-m450", "test-cape-m450", 450, 20, 46, 2, [], [], [], Loadout(0x20), Weapon: 1, Item: 0x20),
        new Preset("cape-m19", "test-cape-m19", 19, 44, 40, 2, [], [], [], Loadout(0x20), Weapon: 1, Item: 0x20),
        new Preset("cape-m26", "test-cape-m26", 26, 7, 34, 1, [], [], [], Loadout(0x20), Weapon: 1, Item: 0x20),
        new Preset("cape-m406", "test-cape-m406", 406, 12, 10, 1, [], [], [], Loadout(0x20), Weapon: 1, Item: 0x20),

        // E20.i2b T1 (docs/plan-e20-heros.md section 1.14.3, D-I2B-7, Q-I2-6 answered A): the slide of the maps 159 and 160 (SlideEffectId 1: everything the physics integrates goes half as fast on the horizontal). Map 159 (Fairy cave, underwater), tile (34, 22), level 1, the new game's kit and no flag: a flat,
        // level, walkable cell with no water, ice, current or lock, identical to the 3 x 3 around it and to the ten cells to its east, and no crate of the map in that strip (docs/plan-e20-annexe/e20-i2b/t0/out/f_preset.txt). A save cannot carry the direction (always south): walk east and watch the pace, half of that on the map 14.
        new Preset("glissement-m159", "test-glissement-m159", 159, 34, 22, 1, [], [], [], []),

        // E20.h3c T2 (docs/plan-e20-heros.md section 1.30.4a, D-H3C-6, D-E20-90): the beans in the hands. Map 144, tile (11, 17), level 1: the magic pot (the entity record 42, sprite 153) stands on the tile (11, 15), two tiles north of the hero; the beans thrown to the north land on it (y 259, z 32) and wake it (the oracle and the DLL
        // agree to the pixel and the tick: docs/plan-e20-annexe/e20-h3c/t0/results.md, P2). The weapon loadout with the beans (item 0x1F) added, the beans on the Circle, the basic sword, life 10 of 10, no flag. A save cannot carry the direction (always south): press Up to turn north, the Circle (the beans are born in the hands),
        // the Square (they are thrown); the pot wakes when they land on it (the animation 1 and the sound 31; its jump is h3d).
        new Preset("haricots-m144", "test-haricots-m144", 144, 11, 17, 1, [], [], [], Loadout(31), Weapon: 1, Item: 31),

        // E20.h3e1 T1 (docs/plan-e20-heros.md section 1.30.4c, D-H3E-4, Q-H3E-3 answered A): the secret rock of the map 10 ("Overworld 2,1-10"). Tile (6, 27), level 0, the pixel (156, 440), the departure of the arc (r2a) and of the keys of docs/plan-e20-annexe/e20-h3e/h3e1/t0c/table_b.md: the flags G215 and G712 raised (the gift of the bomb needs them and the chain
        // carried so far does not raise them), the weapon loadout (the bomb, item 35, among its items) with the bomb on the Circle and the basic sword, life 10 of 10. A save cannot carry the direction (always south): turn east first. The bomb dropped without moving falls just short of the rock (nothing opens); half a step towards the rock, the throw opens it
        // without hurting Alundra (the camera shakes, a sack of 5 coins jumps out); one step further (the tile (7, 27)) Alundra is hurt by her own bomb; stuck to the rock the bomb rebounds and opens nothing; a second bomb does not reopen it; leave the map and come back: the rock is shut again.
        new Preset("roche-m10", "test-roche-m10", 10, 6, 27, 0, [215u, 712u], [], [], Loadout(), Weapon: 1, Item: 35),
    ];

    /// <summary>Finds a preset by its exact name.</summary>
    public static bool TryFind(string name, out Preset? preset)
    {
        foreach (var candidate in Presets)
        {
            if (string.Equals(candidate.Name, name, StringComparison.Ordinal))
            {
                preset = candidate;
                return true;
            }
        }

        preset = null;
        return false;
    }

    /// <summary>Builds the save of a preset by name; <c>false</c> with a message on an unknown name or any refusal.</summary>
    public static bool TryBuild(string name, SaveGameRules rules, out SaveGame? save, out string error)
    {
        if (!TryFind(name, out var preset))
        {
            save = null;
            error = Format($"unknown preset '{name}'");
            return false;
        }

        return TryBuild(preset!, rules, out save, out error);
    }

    /// <summary>Builds the save of a preset: the new game, the preset, the capture, the real validation.</summary>
    public static bool TryBuild(Preset preset, SaveGameRules rules, out SaveGame? save, out string error)
    {
        ArgumentNullException.ThrowIfNull(preset);
        ArgumentNullException.ThrowIfNull(rules);

        save = null;
        error = CheckPreset(preset);
        if (error.Length != 0)
        {
            return false;
        }

        var state = new GameState();
        PlayerManager.InitializeNewGameStats(state);
        PlayerManager.InitializeNewGameInventory(state, rules.ItemTables);

        foreach (var flag in preset.FlagsToSet)
        {
            state.AddFlag(flag, 1u << (int)(flag & 31));
        }

        foreach (var flag in preset.FlagsToClear)
        {
            state.SetFlag(flag, ~(1u << (int)(flag & 31)));
        }

        foreach (var (index, value) in preset.MapTableEntries)
        {
            state.MapIdToInternalMapIndexTable[index] = value;
        }

        foreach (var (index, count) in preset.ItemCounts)
        {
            state.NumberOfItems[index] = count;
        }

        // E20.f0 T3: the optional fields, through the setters of the DLL (maxima before the values they bound, the weapon after the counters it resolves).
        if (preset.HpMax is { } hpMax)
        {
            PlayerManager.SetPlayerHpMax(state, hpMax);
        }

        if (preset.Hp is { } hp)
        {
            PlayerManager.SetPlayerHp(state, (short)hp);
        }

        if (preset.MpMax is { } mpMax)
        {
            PlayerManager.SetPlayerMpMax(state, (short)mpMax);
        }

        if (preset.Mp is { } mp)
        {
            PlayerManager.SetPlayerMp(state, (short)mp);
        }

        if (preset.Money is { } money)
        {
            PlayerManager.SetMoney(state, (short)money);
        }

        if (preset.DeathRetryCount is { } deathRetryCount)
        {
            state.DeathRetryCount = (byte)deathRetryCount;
        }

        if (preset.Weapon is { } weapon)
        {
            PlayerManager.SetPlayerWeaponId(state, rules.ItemTables, weapon);
        }

        if (preset.Item is { } item)
        {
            PlayerManager.SetCurrentItemId(state, (uint)item);
        }

        var captured = SaveGame.Capture(state, preset.MapId, preset.TileX, preset.TileY, preset.TileZ);
        if (!captured.TryValidate(rules, out var validationError))
        {
            error = Format($"preset '{preset.Name}' refused by the save-game rules: {validationError}");
            return false;
        }

        save = captured;
        return true;
    }

    /// <summary>The refusals that come before the build: a flag a save cannot carry, an index out of its table.</summary>
    private static string CheckPreset(Preset preset)
    {
        foreach (var flag in preset.FlagsToSet)
        {
            var refusal = CheckFlag(preset, flag);
            if (refusal.Length != 0)
            {
                return refusal;
            }
        }

        foreach (var flag in preset.FlagsToClear)
        {
            var refusal = CheckFlag(preset, flag);
            if (refusal.Length != 0)
            {
                return refusal;
            }
        }

        foreach (var (index, _) in preset.MapTableEntries)
        {
            if (index < 0 || index >= SaveGame.MapIndexTableLength)
            {
                return Format($"preset '{preset.Name}': map table index {index} is outside 0..{SaveGame.MapIndexTableLength - 1}");
            }
        }

        foreach (var (index, _) in preset.ItemCounts)
        {
            if (index < 0 || index >= SaveGame.NumberOfItemsLength)
            {
                return Format($"preset '{preset.Name}': item counter index {index} is outside 0..{SaveGame.NumberOfItemsLength - 1}");
            }
        }

        return CheckStats(preset);
    }

    /// <summary>The optional stat fields against the domains of the save (<see cref="SaveGame"/>): a setter would clamp a value outside them silently.</summary>
    private static string CheckStats(Preset preset)
    {
        var newGame = new GameState();
        PlayerManager.InitializeNewGameStats(newGame);
        var hpMax = preset.HpMax ?? newGame.PlayerStats.HpMax;
        var mpMax = preset.MpMax ?? newGame.PlayerStats.MpMax;

        if (preset.HpMax is { } declaredHpMax && (declaredHpMax < 0 || declaredHpMax > SaveGame.MaxHpMax))
        {
            return Format($"preset '{preset.Name}': hpMax {declaredHpMax} is outside 0..{SaveGame.MaxHpMax}");
        }

        if (preset.Hp is { } hp && (hp < 0 || hp > hpMax))
        {
            return Format($"preset '{preset.Name}': hp {hp} is outside 0..{hpMax} (the maximum)");
        }

        if (preset.MpMax is { } declaredMpMax && (declaredMpMax < 0 || declaredMpMax > SaveGame.MaxMpMax))
        {
            return Format($"preset '{preset.Name}': mpMax {declaredMpMax} is outside 0..{SaveGame.MaxMpMax}");
        }

        if (preset.Mp is { } mp && (mp < 0 || mp > mpMax))
        {
            return Format($"preset '{preset.Name}': mp {mp} is outside 0..{mpMax} (the maximum)");
        }

        if (preset.Money is { } money && (money < 0 || money > SaveGame.MaxMoney))
        {
            return Format($"preset '{preset.Name}': money {money} is outside 0..{SaveGame.MaxMoney}");
        }

        if (preset.DeathRetryCount is { } deathRetryCount && (deathRetryCount < 0 || deathRetryCount > byte.MaxValue))
        {
            return Format($"preset '{preset.Name}': deathRetryCount {deathRetryCount} is outside 0..{byte.MaxValue}");
        }

        if (preset.Weapon is { } weapon && weapon != -1 && (weapon < 1 || weapon > SaveGame.MaxWeaponId))
        {
            return Format($"preset '{preset.Name}': weapon {weapon} is outside -1 or 1..{SaveGame.MaxWeaponId}");
        }

        if (preset.Item is { } item && (item < 0 || item >= PlayerManager.ItemsCount))
        {
            return Format($"preset '{preset.Name}': item {item} is outside 0..{PlayerManager.ItemsCount - 1}");
        }

        return string.Empty;
    }

    private static string CheckFlag(Preset preset, uint flag)
    {
        if (flag >= TemporaryFlagBit)
        {
            return Format($"preset '{preset.Name}': flag {flag} is a temporary flag (id >= {TemporaryFlagBit}), a save never carries it");
        }

        if (flag >= FirstUnsavedFlag)
        {
            return Format($"preset '{preset.Name}': flag {flag} is outside the saved words (id >= {FirstUnsavedFlag}, 2048), the save would lose it");
        }

        return string.Empty;
    }

    private static string Format(FormattableString message)
    {
        return message.ToString(CultureInfo.InvariantCulture);
    }
}
