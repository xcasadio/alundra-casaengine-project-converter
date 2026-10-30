"""E20.h1 T3: the table of the real C# mutants. Each: id, family (the family the plan names), file, old text (must occur exactly once), new text, the test that is expected to kill it (substring of a failed test name; None = declared equivalent, must survive)."""
F = {
    "HH": "Alundra/Hero/HeroHeals.cs",
    "II": "Alundra/Hero/InstantItems.cs",
    "PM": "Alundra/Hero/PlayerManager.cs",
    "NE": "Alundra/Rendering/Effects/NativeEffects.cs",
}
M = []


def m(mid, family, f, old, new, killer):
    M.append((mid, family, F[f], old, new, killer))


LP = "        hero.Hp = hero.HpMax;\n        Emit(world, hero, static (reservoir, x, y, z) => Rings(reservoir, x, y, z, static _ => RingAnimationOfLife));"
BREW = "        hero.Hp = hero.HpMax;\n        PlayerManager.SetPlayerMp(state, state.PlayerStats.MpMax);\n        Emit(world, hero, static (reservoir, x, y, z) =>\n        {"
EXT = "PlayerManager.SetPlayerMp(state, state.PlayerStats.MpMax);\n        Emit(world, hero, static (reservoir, x, y, z) => Rings(reservoir, x, y, z, static _ => RingAnimationOfMagic));"
SPK = "            spark.ForceX = (int)(((ulong)r1 * 0x20001) >> 32) - 0x10000;\n            spark.ForceY = (int)(((ulong)r2 * 0x30001) >> 32) - 0x18000;\n        }\n    }\n\n    /// <summary>\n    /// E20.e0c T1: ring number"

# --- the minimums, the divisors, the cap (HeroHeals) ---
m("herb-min4", "minimum 5", "HH", "Math.Max(5, hero.HpMax / 4)", "Math.Max(4, hero.HpMax / 4)", "RHerbPlus")
m("herb-min6", "minimum 5", "HH", "Math.Max(5, hero.HpMax / 4)", "Math.Max(6, hero.HpMax / 4)", "RHerbPlus")
m("herb-third", "divisor", "HH", "Math.Max(5, hero.HpMax / 4)", "Math.Max(5, hero.HpMax / 3)", "V1_Herb")
m("herb-eighth", "divisor", "HH", "Math.Max(5, hero.HpMax / 4)", "Math.Max(5, hero.HpMax / 8)", "V1_Herb")
m("herb-nomin", "minimum 5", "HH", "Math.Max(5, hero.HpMax / 4)", "hero.HpMax / 4", "V1_Herb")
m("spotion-min9", "minimum 10", "HH", "Math.Max(10, hero.HpMax / 2)", "Math.Max(9, hero.HpMax / 2)", "V1_SmallPotion")
m("spotion-min5", "minimum 10", "HH", "Math.Max(10, hero.HpMax / 2)", "Math.Max(5, hero.HpMax / 2)", "V1_SmallPotion")
m("spotion-quarter", "divisor", "HH", "Math.Max(10, hero.HpMax / 2)", "Math.Max(10, hero.HpMax / 4)", "V1_SmallPotion")
m("spotion-third", "divisor", "HH", "Math.Max(10, hero.HpMax / 2)", "Math.Max(10, hero.HpMax / 3)", "V1_SmallPotion")
m("lheart-min4", "minimum 5", "HH", "Math.Max(5, hero.HpMax / 2)", "Math.Max(4, hero.HpMax / 2)", "V1_LargeHeart")
m("cap-removed", "cap", "HH", "hero.Hp = hero.HpMax < sum ? hero.HpMax : sum;", "hero.Hp = sum;", "RHerbPlus")
m("cap-unsigned", "cap", "HH", "hero.Hp = hero.HpMax < sum ? hero.HpMax : sum;", "hero.Hp = (uint)hero.HpMax < (uint)sum ? hero.HpMax : sum;", "V1_")
m("cap-lessequal", "cap", "HH", "hero.Hp = hero.HpMax < sum ? hero.HpMax : sum;", "hero.Hp = hero.HpMax <= sum ? sum : hero.HpMax;", "V1_")
m("cap-saturating", "cap", "HH", "var sum = unchecked(hero.Hp + amount);", "var sum = (int)Math.Min((long)hero.Hp + amount, int.MaxValue);", "V1_")
m("lpotion-nofill", "life filled", "HH", LP, LP.split("\n", 1)[1], "V1_LargePotion")
m("lpotion-fromlife", "life filled", "HH", LP, LP.replace("hero.Hp = hero.HpMax;", "hero.Hp = hero.Hp;"), "V1_LargePotion")
m("lpotion-onstats", "stats written instead of the entity", "HH", LP, LP.replace("hero.Hp = hero.HpMax;", "PlayerManager.SetPlayerHp(state, state.PlayerStats.HpMax);"), "V1_LargePotion")
m("brew-nolife", "life filled", "HH", BREW, BREW.split("\n", 1)[1], "V1_Brew")
m("brew-nomagic", "magic filled", "HH", BREW, BREW.replace("        PlayerManager.SetPlayerMp(state, state.PlayerStats.MpMax);\n", ""), "V1_Brew")
m("brew-mpzero", "magic filled", "HH", BREW, BREW.replace("state.PlayerStats.MpMax", "0"), "V1_Brew")
m("extract-nomagic", "magic filled", "HH", EXT, EXT.split("\n", 1)[1].lstrip(" "), "V1_LargeCrystal")
m("extract-lifemax", "magic filled", "HH", EXT, EXT.replace("MpMax", "HpMax"), "V1_LargeCrystal")
# --- the effects: counts, animations, Z ---
m("rings-seven", "ring count", "HH", "private const int RingCount = 8;", "private const int RingCount = 7;", "E1LargePotion")
m("sparks-three", "spark count", "HH", "private const int SparkCount = 4;", "private const int SparkCount = 3;", "E1SmallPotion")
m("sparks-five", "spark count", "HH", "private const int SparkCount = 4;", "private const int SparkCount = 5;", "E1SmallPotion")
m("lpotion-anim2", "ring animation", "HH", LP, LP.replace("RingAnimationOfLife", "RingAnimationOfMagic"), "E1LargePotion")
m("extract-anim0", "ring animation", "HH", EXT, EXT.replace("RingAnimationOfMagic", "RingAnimationOfLife"), "E1LargeCrystal")
m("brew-ringswap", "ring animation", "HH", "i % 2 == 0 ? RingAnimationOfMagic : RingAnimationOfLife", "i % 2 == 0 ? RingAnimationOfLife : RingAnimationOfMagic", "E1Brew")
m("brew-spark1-z", "Z of the spark", "HH", "CreateHealSpark(reservoir, x, y, z, RingAnimationOfLife, SparkRisingFast);", "CreateHealSpark(reservoir, x, y, z, RingAnimationOfLife, GlowForceZ);", "E1Brew")
m("brew-spark2-z", "Z of the spark", "HH", "CreateHealSpark(reservoir, x, y, z, RingAnimationOfMagic, GlowForceZ);", "CreateHealSpark(reservoir, x, y, z, RingAnimationOfMagic, SparkRisingFast);", "E1Brew")
m("brew-spark2-anim0", "spark animation", "HH", "CreateHealSpark(reservoir, x, y, z, RingAnimationOfMagic, GlowForceZ);", "CreateHealSpark(reservoir, x, y, z, RingAnimationOfLife, GlowForceZ);", "E1Brew")
m("brew-sparkswap", "spark order", "HH", "                NativeEffects.CreateHealSpark(reservoir, x, y, z, RingAnimationOfLife, SparkRisingFast);\n                NativeEffects.CreateHealSpark(reservoir, x, y, z, RingAnimationOfMagic, GlowForceZ);", "                NativeEffects.CreateHealSpark(reservoir, x, y, z, RingAnimationOfMagic, GlowForceZ);\n                NativeEffects.CreateHealSpark(reservoir, x, y, z, RingAnimationOfLife, SparkRisingFast);", "E1Brew")
m("brew-firstspark-only", "spark count", "HH", "                NativeEffects.CreateHealSpark(reservoir, x, y, z, RingAnimationOfMagic, GlowForceZ);\n", "", "G1Brew")
m("glow-forcez", "Z of the effect", "HH", "private const int GlowForceZ = 0x20000;", "private const int GlowForceZ = 0x40000;", "E1Herb")
m("emit-z0", "Z of the effect", "HH", "unchecked(hero.PosZ + 1)", "hero.PosZ", "E1Herb")
m("emit-xy-swapped", "position of the effect", "HH", "(hero.PosX, hero.PosY, unchecked(hero.PosZ + 1))", "(hero.PosY, hero.PosX, unchecked(hero.PosZ + 1))", "E1Herb")
# --- NativeEffects: sparks, rings, glow ---
m("glow-forcez-literal", "Z of the effect", "NE", "glow.ForceZ = 0x20000;", "glow.ForceZ = 0x40000;", "E1Herb")
m("glow-lift", "Z of the effect", "NE", "unchecked(z + 0x100000));\n        if (glow != null)", "unchecked(z + 0x80000));\n        if (glow != null)", "E1Herb")
m("spark-lift", "Z of the effect", "NE", "animation, x, y, z + 0x100000);\n            if (spark == null)", "animation, x, y, z + 0x80000);\n            if (spark == null)", "E1SmallPotion")
m("spark-refused-draws", "a spark drawn without an effect", "NE", "            if (spark == null)\n            {\n                return;\n            }\n\n            var r1 = (uint)GameRandom.Next();\n            var r2 = (uint)GameRandom.Next();\n            spark.ForceZ = forceZ;", "            if (spark == null)\n            {\n                GameRandom.Next();\n                GameRandom.Next();\n                return;\n            }\n\n            var r1 = (uint)GameRandom.Next();\n            var r2 = (uint)GameRandom.Next();\n            spark.ForceZ = forceZ;", "E2_")
m("spark-onedraw", "two draws per spark", "NE", "            var r2 = (uint)GameRandom.Next();\n            spark.ForceZ = forceZ;", "            var r2 = r1;\n            spark.ForceZ = forceZ;", "G1")
m("spark-mul1", "spark forces", "NE", SPK, SPK.replace("r1 * 0x20001", "r1 * 0x30001"), "E1SmallPotion")
m("spark-mul2", "spark forces", "NE", SPK, SPK.replace("r2 * 0x30001", "r2 * 0x20001"), "E1SmallPotion")
m("spark-offx", "spark forces", "NE", SPK, SPK.replace("- 0x10000;", "- 0x18000;"), "E1SmallPotion")
m("spark-noforcez", "Z of the spark", "NE", "            spark.ForceZ = forceZ;\n", "", "E1SmallPotion")
m("ring-shift12", "ring offset", "NE", "ring.X += BurstTableX[4 * index] << 11;", "ring.X += BurstTableX[4 * index] << 12;", "E1LargePotion")
m("ring-shift-y10", "ring offset", "NE", "ring.Y += BurstTableY[4 * index] << 11;", "ring.Y += BurstTableY[4 * index] << 10;", "E1LargePotion")
m("ring-x448to512", "ring force", "NE", "ring.ForceX = BurstTableX[fly] * 448;", "ring.ForceX = BurstTableX[fly] * 512;", "E1LargePotion")
m("ring-y448to384", "ring force", "NE", "ring.ForceY = BurstTableY[fly] * 448;", "ring.ForceY = BurstTableY[fly] * 384;", "E1LargePotion")
m("ring-forcez", "ring Z", "NE", "ring.ForceZ = 0x30000;", "ring.ForceZ = 0x20000;", "E1LargePotion")
m("ring-fly4", "ring index", "NE", "var fly = (8 + 4 * index) & 31;", "var fly = (4 + 4 * index) & 31;", "E1LargePotion")
m("ring-fly-mask63", "ring index", "NE", "var fly = (8 + 4 * index) & 31;", "var fly = (8 + 4 * index) & 63;", "E1LargePotion")
m("ring-pos2i", "ring index", "NE", "ring.X += BurstTableX[4 * index] << 11;", "ring.X += BurstTableX[2 * index] << 11;", "E1LargePotion")
m("ring-y-from-x", "ring index", "NE", "ring.Y += BurstTableY[4 * index] << 11;", "ring.Y += BurstTableX[4 * index] << 11;", "E1LargePotion")
m("ring-fx-from-y", "ring index", "NE", "ring.ForceX = BurstTableX[fly] * 448;", "ring.ForceX = BurstTableY[fly] * 448;", "E1LargePotion")
m("ring-lift", "ring Z", "NE", "z + 0x80000);\n            if (ring == null)", "z + 0x100000);\n            if (ring == null)", "E1LargePotion")
m("ring-x-replaced", "ring offset", "NE", "ring.X += BurstTableX[4 * index] << 11;", "ring.X = BurstTableX[4 * index] << 11;", "E1LargePotion")
m("ring-decomp-D-H1-2", "DECOMPILATION D-H1-2: the ring indices of the large potion", "NE", "ring.X += BurstTableX[4 * index] << 11;\n            ring.Y += BurstTableY[4 * index] << 11;", "ring.X += BurstTableX[(8 + 4 * index) & 31] << 11;\n            ring.Y += BurstTableY[(8 + 4 * index) & 31] << 11;", "E1LargePotion")
# --- InstantItems: the sounds, the consumption, the order, the tests ---
m("sfx-herb50", "sound", "II", "private const int HerbSoundId = 49;", "private const int HerbSoundId = 50;", "RHerbPlus")
m("sfx-lpotion49", "sound", "II", "private const int LargePotionSoundId = 50;", "private const int LargePotionSoundId = 49;", "RLargePotionPlus")
m("sfx-magic49", "sound", "II", "private const int MagicSoundId = 48;", "private const int MagicSoundId = 49;", "RExtractPlus")
m("sfx-spotion50", "sound", "II", "private const int SmallPotionSoundId = 49;", "private const int SmallPotionSoundId = 50;", "RSmallPotionPlus")
m("sfx-refusal4", "refusal sound", "II", "private const int RefusalSoundId = 3;", "private const int RefusalSoundId = 4;", "RHerbMinus")
m("no-consume", "consumption", "II", "        PlayerManager.UseItem(state, unchecked((int)item));\n", "", "RHerbPlus")
m("double-consume", "consumption", "II", "        PlayerManager.UseItem(state, unchecked((int)item));\n", "        PlayerManager.UseItem(state, unchecked((int)item));\n        PlayerManager.UseItem(state, unchecked((int)item));\n", "RHerbPlus")
m("consume-before-sound", "order", "II", "        host.SoundPlayer?.PlaySfx(soundId);\n        PlayerManager.UseItem(state, unchecked((int)item));", "        PlayerManager.UseItem(state, unchecked((int)item));\n        host.SoundPlayer?.PlaySfx(soundId);", "ROrder")
m("sound-before-heal", "order", "II", "        heal(world, state, player);\n        host.SoundPlayer?.PlaySfx(soundId);", "        host.SoundPlayer?.PlaySfx(soundId);\n        heal(world, state, player);", "ROrder")
m("test-lessequal", "life test", "II", "hero.Hp < hero.HpMax;", "hero.Hp <= hero.HpMax;", "RHerbMinus")
m("magic-lessequal", "magic test", "II", "state.PlayerStats.Mp < state.PlayerStats.MpMax;", "state.PlayerStats.Mp <= state.PlayerStats.MpMax;", "RExtractMinus")
m("life-unsigned", "life test", "II", "hero.Hp < hero.HpMax;", "(uint)hero.Hp < (uint)hero.HpMax;", "V2_")
m("brew-and", "brew and/or", "II", "LifeIsLow(hero, state) || MagicIsLow(hero, state)", "LifeIsLow(hero, state) && MagicIsLow(hero, state)", "RBrewPlus")
m("brew-lifeonly", "brew and/or", "II", "LifeIsLow(hero, state) || MagicIsLow(hero, state)", "LifeIsLow(hero, state)", "RBrewPlus")
m("brew-magiconly", "brew and/or", "II", "LifeIsLow(hero, state) || MagicIsLow(hero, state)", "MagicIsLow(hero, state)", "RBrewPlus")
m("extract-lifetest", "magic test", "II", "Drink(player, item, MagicIsLow, HeroHeals.LargeCrystal, MagicSoundId)", "Drink(player, item, LifeIsLow, HeroHeals.LargeCrystal, MagicSoundId)", "RExtract")
m("spotion-brewbody", "DECOMPILATION D-H1-1: the small potion sent to the body of the brew", "II", "Drink(player, item, LifeIsLow, HeroHeals.SmallPotion, SmallPotionSoundId)", "Drink(player, item, LifeIsLow, HeroHeals.Brew, SmallPotionSoundId)", "V2_StartSmallPotion")
m("answer-0", "answer", "II", "        PlayerManager.UseItem(state, unchecked((int)item));\n        return 1;", "        PlayerManager.UseItem(state, unchecked((int)item));\n        return 0;", "V2_")
m("refusal-answer-0", "answer", "II", "            host.SoundPlayer?.PlaySfx(RefusalSoundId);\n            return 1;", "            host.SoundPlayer?.PlaySfx(RefusalSoundId);\n            return 0;", "RHerbMinus")
m("stats-fallback", "fall back on the stats", "II", "hero.Hp < hero.HpMax;", "(hero.Hp == 0 && hero.HpMax == 0) ? state.PlayerStats.Hp < state.PlayerStats.HpMax : hero.Hp < hero.HpMax;", "RNu")
m("hud-snap", "HUD snap", "II", "        heal(world, state, player);\n", "        heal(world, state, player);\n        Alundra.UI.Hud.HudDirector.Instance.SnapDisplayedLifeAndMagic(state.PlayerStats);\n", "RHud")
WORLD_OLD = "        var state = host.GameState;\n        if (!canDrink(player, state))\n        {\n            host.SoundPlayer?.PlaySfx(RefusalSoundId);\n            return 1;\n        }\n\n        if (host is not IEntityWorldContext world)\n        {\n            return 1; // a host with no world (a bench of the oracle): nothing to create the effects in, nothing consumed\n        }\n"
WORLD_NEW = "        var state = host.GameState;\n        if (host is not IEntityWorldContext world)\n        {\n            return 1;\n        }\n\n        if (!canDrink(player, state))\n        {\n            host.SoundPlayer?.PlaySfx(RefusalSoundId);\n            return 1;\n        }\n"
m("world-before-test", "refusal without a world", "II", WORLD_OLD, WORLD_NEW, "O1_")
m("nohost-answers-0", "no host", "II", "            return 1; // a bare entity with no host: nothing to test, nothing to consume", "            return 0;", "P7_")
# --- PlayerManager: the table, the dispatcher, TryUseItem, UseItem ---
m("entry-herb-as-lpotion", "entry of the table", "PM", "item == HerbItem ? InstantItems.StartHerb(player, item)", "item == HerbItem ? InstantItems.StartLargePotion(player, item)", "P1_")
m("entry-extract-as-brew", "entry of the table", "PM", "item == ExtractItem ? InstantItems.StartLargeCrystal(player, item)", "item == ExtractItem ? InstantItems.StartBrew(player, item)", "P3_")
m("entry-brew-as-extract", "entry of the table", "PM", "item == BrewItem ? InstantItems.StartBrew(player, item)", "item == BrewItem ? InstantItems.StartLargeCrystal(player, item)", "P4_")
m("entry-spotion-as-herb", "entry of the table", "PM", "item == SmallPotionItem ? InstantItems.StartSmallPotion(player, item)", "item == SmallPotionItem ? InstantItems.StartHerb(player, item)", "P5_")
m("entry-lpotion-id", "entry of the table", "PM", "private const uint LargePotionItem = 0x25;", "private const uint LargePotionItem = 0x2A;", "P2_")
m("bound-61", "dispatcher bound 0x62", "PM", "private const uint ItemRefusalBound = 0x62;", "private const uint ItemRefusalBound = 0x61;", None)
m("bound-63", "dispatcher bound 0x62", "PM", "private const uint ItemRefusalBound = 0x62;", "private const uint ItemRefusalBound = 0x63;", None)
m("bound-signed", "dispatcher bound 0x62", "PM", "if (item >= ItemRefusalBound\n", "if ((int)item >= (int)ItemRefusalBound\n", None)
m("inuse-ignored", "in-use rule", "PM", "            || (player.ItemInUse != 0 && player.ItemInUse != item)\n", "", "HeroItemUseTests")
m("inuse-inverted", "in-use rule", "PM", "(player.ItemInUse != 0 && player.ItemInUse != item)", "(player.ItemInUse != 0 && player.ItemInUse == item)", "HeroItemUseTests")
m("table-size-13", "table size", "PM", "private const uint UsableItemCount = 0x14;", "private const uint UsableItemCount = 0x13;", "P7_")
m("table-first-20", "table lower bound", "PM", "private const uint FirstUsableItem = 0x1F;", "private const uint FirstUsableItem = 0x20;", "P7_")
m("hole-28", "hole of the table", "PM", "item is 0x21 or 0x22 or 0x28 or 0x2A;", "item is 0x21 or 0x22 or 0x2A;", "P7_TheFourHoles")
m("hole-2A", "hole of the table", "PM", "item is 0x21 or 0x22 or 0x28 or 0x2A;", "item is 0x21 or 0x22 or 0x28;", "P7_TheFourHoles")
m("inuse-set-on-answer1", "answer", "PM", "        if (answer == 0)\n        {\n            player.ItemInUse = item;", "        if (answer == 1)\n        {\n            player.ItemInUse = item;", "P7_")
m("try-circle-mask", "TryUseItem", "PM", "if ((pad.ButtonsJustPressed & PadState.Circle) == 0 || player.ScriptHost is not { } host)", "if ((pad.ButtonsJustPressed & PadState.Triangle) == 0 || player.ScriptHost is not { } host)", "HeroItemUseTests")
m("try-flags-ignored", "TryUseItem", "PM", "if (host.GameState.PlayerControlFlags != 0)", "if (false)", "HeroItemUseTests")
m("try-answer-lost", "TryUseItem", "PM", "        return StartItem(player, host);\n    }\n\n    /// <summary>The sound of every refusal", "        StartItem(player, host);\n        return 1;\n    }\n\n    /// <summary>The sound of every refusal", "HeroItemUseTests")
m("useitem-dec2", "UseItem", "PM", "state.NumberOfItems[itemId * 2 + 1] = (short)(numberOfItem - 1);\n        return numberOfItem - 1;", "state.NumberOfItems[itemId * 2 + 1] = (short)(numberOfItem - 2);\n        return numberOfItem - 2;", "UseItem_")
m("useitem-count0", "UseItem", "PM", "        if (numberOfItem == 0)\n        {\n            return -1;\n        }\n\n        state.NumberOfItems[itemId * 2 + 1]", "        state.NumberOfItems[itemId * 2 + 1]", "UseItem_")
m("useitem-halfword", "UseItem", "PM", "var numberOfItem = state.NumberOfItems[itemId * 2 + 1];\n\n        if (numberOfItem == 0)", "var numberOfItem = state.NumberOfItems[itemId * 2];\n\n        if (numberOfItem == 0)", "UseItem_")
m("useitem-nobound", "UseItem", "PM", "if (itemId < 0 || itemId >= ItemsCount)\n        {\n            CasaEngine.Core.Logging.Logs.WriteWarning($\"PlayerManager: invalid itemId {itemId} in UseItem.\");", "if (itemId < 0)\n        {\n            CasaEngine.Core.Logging.Logs.WriteWarning($\"PlayerManager: invalid itemId {itemId} in UseItem.\");", "UseItem_")
# equivalents declared by the plan: the life read unsigned, the rounding of a negative maximum, the order of the two tests of the brew, the three bounds 0x62
m("eq-cap-lifeunsigned", "EQUIVALENT cap: the life read as unsigned", "HH", "var sum = unchecked(hero.Hp + amount);", "var sum = unchecked((int)(uint)hero.Hp + amount);", None)
m("eq-negmax-floor", "EQUIVALENT floor division of a negative maximum", "HH", "Math.Max(5, hero.HpMax / 4)", "Math.Max(5, hero.HpMax >> 2)", None)
m("eq-brew-order", "EQUIVALENT brew: order of the two tests", "II", "LifeIsLow(hero, state) || MagicIsLow(hero, state)", "MagicIsLow(hero, state) || LifeIsLow(hero, state)", None)
