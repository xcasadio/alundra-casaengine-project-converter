# Test saves

`tools/AlundraTestSaves` writes a prepared save into the game's save folder so that F9 (Debug DLL only) loads it and
the game resumes in the middle of the story, without playing the combats and the days before it (E19.d2a, D-E19-33,
ADR-0021).

## Use

Run it OUTSIDE the Claude app: neither from a terminal tab nor from the Run button of the app, nor by an agent working in it (writes
under `%LOCALAPPDATA%` made from the app are virtualized and invisible to the game). Use a terminal of your own, in Debug, from the
checkout whose DLL is deployed in `alundra-project/`:

```
dotnet run --project tools/AlundraTestSaves -c Debug -- <alundra-project\AlundraGame.json> <preset> [--dry-run]
```

- `--dry-run` prints the map, the tile, the flags posed and cleared, the map table entries and the target slot and
  file, and writes nothing.
- Without it the tool writes the JSON slot with the same metadata as F5/F6 and prints the file path
  (`%LOCALAPPDATA%\AlundraGame\SaveGames\<slot>.sav`).
- Exit code 0 on success, 2 on a usage error, 1 on any refusal (unknown preset, unreadable project, a `ProjectName` the engine
  would refuse as a folder name - `--dry-run` refuses it too -, item tables not loaded, save refused by the rules, write
  failure) and on any unexpected exception (a project file held open by another program, for instance).

Building the tool also builds `Alundra` and copies its DLL into `alundra-project/` (the DLL's own post-build step):
build in Debug, a Release DLL has no F9. Then start the game and press F9.

## What F9 loads, and when it refuses

- The slot is chosen by DATE, not by name: the readable slot with the greatest write time (`LastWriteTime`) of the folder; on a tie the
  greatest name. A newer slot (a recent F5/F6 save, or any slot rewritten since) wins over the test slot, and a time in the future
  always wins. Write the test slot last, or remove the other slots.
- "Readable" only means that the header opened: a most recent slot that is damaged blocks F9 (it does not fall back to the previous
  one). Every slot is read whole (1 MiB at most).
- F9 refuses, with a warning in the log and nothing changed, when: there is no hero in the world; a load is already pending; a dialogue
  box is open; the inventory or the sub-inventory is open (or its portrait not idle); a map transition is in progress; the master BGM
  fade is armed; any bit of the player control flags is posed (a locked scene, a box open); the warp is disabled on the map; the slot
  does not pass the validation rules; no readable slot has a known write time. Press it on a map where the hero walks free.
- The load applies on the arrival map; it does not restore the local state of a
  map (see below).

## Presets

Each preset is the new game (HP 10/10, MP 0/0, no gold, weapon 1, items 1, 17 and 25, game time 0, no retries) plus
what is listed. The slot is fixed, `test-<preset>`.

A preset may also set the equipped weapon SLOT (`Weapon`: -1 or 1 to 6), the Circle item (`Item`), life (`Hp`, `HpMax`), magic
(`Mp`, `MpMax`), gold (`Money`) and the count of resumptions after a death (`DeathRetryCount`, E20.b2). They are optional (a missing one keeps the new game's value), applied after the new-game kit and
the item counters through the DLL's own setters, and refused outside the save's domains (HP max 0 to 50, HP 0 to its max, MP max 0 to
4, MP 0 to its max, gold 0 to 9999, weapon -1 or 1 to 6, item 0 to 98, death-retry count 0 to 255): they are never clamped silently. The death-retry
count is the byte `g_saveData + 0x756` that the script opcode `0xC2` compares; the game never increments it before E18 (the resumption after a death), so a preset is the only way to set it.

### Story presets

| Preset | Map, tile, z | Flags posed | Flags cleared | Map table |
|---|---|---|---|---|
| `day3-after-dream` | 179, (17, 7), 1 | G203, G1651, G1660 | none | `[162] = 176` |
| `day4-meeting` | 185, (5, 18), 1 | G204, G1651 to G1655 | G203 | `[162] = 183`, `[176] = 183` |

Expected: `day3-after-dream` starts the scene of map 179 at the first tick, then 176, 179, 176 and map 10, where the
scripted jump stalls until E19.d2c; `day4-meeting` lands on map 185, where the four villagers must be spoken to before
the meeting starts, and Septimus stalls until E19.d2b.

### Weapon presets (E20.f0)

For the weapon and item recipes. All six carry the loadout of `docs/plan-e20-annexe/e20-armes/test-means.md` section 7: HP 4/10 (so
that the herbs heal), MP 4/4, the bomb (35), nine herbs (36), the two elixirs (37, 38), the fortifier (41) and the four scrolls (43, 45,
47, 49), on top of the kit's items 1, 17 and 25. No flag is posed and the map table stays the identity. The arrival tile is
accepted by the save rules (the map exists and the tile is inside it and inside the camera limits); that it is a free cell is the
author's to see in the game.

The weapon items by slot: 1 sword (1, 2, 3, 4, 8), 2 bows (5, 6), 3 flails (9, 10), 4 ice rod (14), 5 fire rod (16), 6 magic staff
(7). In a slot the highest rank owned is the one equipped, so the kit's item 1 never hides a better sword. The books (44, 46, 48,
50) win over the scroll of their slot.

| Preset | Map, tile, z | Weapons owned (item numbers) | Equipped slot, then item |
|---|---|---|---|
| `arsenal-a-m14` | 14, (8, 6), 0 | 1 (kit), 5, 9, 14, 16, 7 | 1, item 1 (basic sword) |
| `arsenal-b-m14` | 14, (8, 6), 0 | 1 (kit), 4, 6, 10, 14, 16, 7 and the books 44, 46, 48, 50 | 1, item 4 (Holy Sword) |
| `steel-m14` | 14, (8, 6), 0 | 1 (kit), 2 | 1, item 2 (Steel Edge) |
| `demon-m14` | 14, (8, 6), 0 | 1 (kit), 3 | 1, item 3 (Demon Buster) |
| `fire-m303` | 303, (38, 11), 1 | as `arsenal-a-m14` | 5, item 16 (fire rod) |
| `arrow-m16` | 16, (34, 31), 3 | as `arsenal-a-m14` | 2, item 5 (hunter's bow) |

From `arsenal-a-m14` the inventory (Start) reaches the slots 1 to 6 as items 1, 5, 9, 14, 16, 7; from `arsenal-b-m14` as items
4, 6, 10, 14, 16, 7. The tool is run, as above, outside the Claude app, in Debug; the author generates the files.

### Swim preset (E20.i)

| Preset | Map, tile, z | Owned | Equipped |
|---|---|---|---|
| `swim-m14` | 14, (40, 48), 1 | the kit's items 1, 17, 25 and the swim boots (item 0x1B, level 2) | the basic sword |
| `mur-m14` | 14, (40, 48), 1 | the kit's items 1, 17, 25 alone (no boots; E20.i2a) | the basic sword |

The arrival tile is on the bank (height 1) of the pond of map 14: 81 deep cells at the tiles x 40 to 46, y 43 to 59 (height 0), a bank of 16
pixels all around. Walk south off the bank into the water: the hero falls, floats, then swims (0x1D, 0x0F); the Triangle, the Cross
and the Square start a burst of 42 ticks (0x28), the Circle does not. Known gaps of the port: no splash, no wake, no ripple of the burst
(E20.e); a hero without the swim boots is stopped at the edge of the deep water, as the original does (O-E19-22, E20.i2a: see `mur-m14`); the pond has
no exit at the same level but its south edge, a bank is a wall for the swimmer. Do not go near the cascade of map 416 (currents,
O-E20-16).

`mur-m14` (E20.i2a) is the same arrival without the boots: walk south, the hero stops at the edge of the water (the original's wall, O-E19-22) instead of falling in; `swim-m14` is the control.

### Pickup presets (E20.e0c)

For the recipes of the objects (docs/plan-e20-heros.md section 1.26). Both carry the new game's kit (the basic sword) with HP 4/10 and MP 2/4, so that a heart, a herb and a crystal show. No flag is posed.

| Preset | Map, tile, z | What is near |
|---|---|---|
| `pickup-m11` | 11 (Debug zone), (27, 18), 10 | to the north on the same column the herb (27, 16), the Small Potion (27, 15), the Large Potion (27, 14); the Magic Extract (29, 15), the Brew (29, 14), a key (24, 20); the 22 key objects are in the rows 22 to 30 |
| `loot-m14` | 14 (Beannoides arena), (19, 34), 3 | a Beannoid 72 pixels to the east at the same height (record 1, tile (22, 34, 3)); kill several, what they let fall depends on the generator |

Walk onto an ordinary object: its name and "gained!" in a box, the world stands still under it, the object is gone when the box closes.
Take a key object: the same message, the hero and the other entities are held while it is up, the fanfare of the CD is not played yet (E19.sm7) and the music goes on.
Kill a Beannoid: what it let fall rises, bounces, is taken on contact (money, hearts, magic, herb) with its sound, or goes out after 600 ticks.

### Cut-of-the-grass preset (E20.e)

For the cut of the grass (docs/plan-e20-heros.md section 1.27). The loadout of the weapon presets with the Steel Edge in the slot 1 (life 4/10, magic 4/4, no flag).

| Preset | Map, tile, z | Owned | Equipped |
|---|---|---|---|
| `herbe-m14` | 14, (31, 43), 1 | the kit, the weapon loadout, item 2 (Steel Edge) | 1, item 2 |

The arrival tile is on the flat ground (height 1) east of the 16 bushes of the cells 26 to 29, rows 40 to 44. A save does not carry the direction (always south): walk west, then tap the Square: the sword cuts the bushes under its
box (the bush goes, the global effect 2 flashes at the middle of the cell, the sound 31; one time in eight a coin or a heart appears, with the sound 84 first). Hold the Square and let go: the wave crosses the bushes of the same rows and cuts them
too. A cut bush grows back when the map is entered again. The steps, the dust and the landing are E20.e2.

### Lift preset (E19.d2c2 D5b)

For the recipe of the lift of the map 22 (docs/plan-e19-opcodes.md section 1.2h.3.2b, D-D5B-10). The new game's kit, no flag.

| Preset | Map, tile, z | Owned | Equipped |
|---|---|---|---|
| `elevator-m22` | 22, (46, 8), 2 | the kit's items 1, 17, 25 | the basic sword |

The arrival tile is south of the right-hand lever. A start already on the platform is impossible: the state of the lever (the temporary flags T1 and T3) is not saved. Strike the lever, go down into the hollow, jump onto the platform and wait:
Alundra rises with the platform, with no slide and no fall (before D5b he went through it and ended at the bottom of the hollow). On the way up, a barrel or a crate put on the platform rises with it too.

### Barricade preset (E20.g4a)

For the barricade of the ship Klark (docs/plan-e20-heros.md section 1.29.1): the way out of the corridor of the portal is shut by crates, and the hero passes them by the jump. The new game's kit, the flag G1641 posed (the start of the arc A5).

| Preset | Map, tile, z | Owned | Equipped |
|---|---|---|---|
| `barricade-m392` | 392 (Ship Klark, night, inner), (29, 13), 4 | the kit's items 1, 17, 25 | the basic sword |

The map program walks the hero 48 pixels east and then gives him the hand. Hold Down, then Left along the north wall of the door (the game lines the hero up on y = 295 plus a multiple of half a pixel), and when he is flush against the crates
(x = 657, y between 295 and 297) press Cross and Left together: he lands on the low crate, walks off its west edge, goes round the crate in his way by the south and reaches the portal. Entering the door further south (y above 297) refuses the jump.
Do not hold a direction when the ship polls the pad (every 16 ticks): the hero rolls in a random direction.

### Lifting preset (E20.g1b)

For the lifting of jars, crates and stones (docs/plan-e20-heros.md section 1.24.4, D-E20-71): the map 72 (Coastal Cave) has the three things of the recipe within a few steps. The new game's kit, no flag.

| Preset | Map, tile, z | Owned | Equipped |
|---|---|---|---|
| `porter-m72` | 72 (Coastal Cave), (10, 12), 3 | the kit's items 1, 17, 25 | the basic sword |

The arrival tile is on the west bank (48 px high). A save does not carry the direction (always south): walk west into the jar 48 px away (the "Cruche generique" of the record 37) and press the Square: Alundra lifts it over her head (36 images), then carries it.
Carry it west and jump (Cross + Left) onto the barrel behind it, a top of 16 px (the barrel itself is not liftable: the Square against it swings the sword). Throw the jar with the Square: it flies and breaks.
The platform "Plateforme flottante (grande)" shuttles 96 px east and west by itself over the lagoon, at 64 px (its top is at 72); the 80 px peninsula that touches its west end is not reachable on foot from the bank (it is 32 px up): riding it with a jar is shown by the
arc of the tests; to ride it in the game, start from the preset below.

For the platform step alone, the preset `porter-plateforme-m72` starts on the peninsula (D-E20-79).

| Preset | Map, tile, z | Owned | Equipped |
|---|---|---|---|
| `porter-plateforme-m72` | 72 (Coastal Cave), (22, 15), 5 | the kit's items 1, 17, 25 | the basic sword |

The arrival tile is on the 80 px peninsula, next to the west end of the platform. Wait for the platform to come back to that end and walk east onto it: Alundra rides it (its top is at 72), and the platform takes her east and west with it.
The other steps of the recipe (jar, barrel) start from `porter-m72`.

### Transportable objects presets (E20.g2c1)

For the barrels, stones, trunks and objects of the family C4 (docs/plan-e20-heros.md section 1.24.5): they lift, carry and throw like a jar since the phase C. The new game's kit, no flag.

| Preset | Map, tile, z | Owned | Equipped |
|---|---|---|---|
| `c4-m22` | 22 (Lars' Crypt), (25, 20), 3 | the kit's items 1, 17, 25 | the basic sword |
| `c4-m70` | 70 (Coastal Cave), (33, 29), 3 | the kit's items 1, 17, 25 | the basic sword |

`c4-m22` is the arrival of the author's save `66-crypte-de-lars.sav`. The two barrels of the map stand at (888, 464) and (1104, 240) pixels: lift one with the Square, carry it, throw it against an enemy (it breaks) or against a wall during its rise (it rebounds).
`c4-m70` arrives on the bank, next to the trunk of the record 8 (780, 456), out of the water: lift it and throw it into the water, it floats. The five trunks of the records 9 to 12 and 21 already float on the water to the north from the load.

### Chest presets (E20.e0d)

For the treasure chests and the magic seed (docs/plan-e20-heros.md section 1.26.2). The new game's kit (the basic sword), life 4/10, magic 1/2, no flag (every chest is closed). The hero arrives on the tile north of the chest and faces south: push against the chest, then press the Square.

| Preset | Map, tile, z | The chest in front | Owned besides the kit |
|---|---|---|---|
| `coffre-m15` | 15 (Overworld 3,2), (35, 41), 5 | the magic seed (flag 1741) at (35, 42, 5) | 7 herbs |
| `coffre-m11` | 11 (Debug zone), (7, 23), 13 | the life vessel, no flag (it fills itself again at every entry) | none |
| `coffre-m0` | 0 (Test Map), (13, 2), 0 | the Epee, no flag (a key object: the fanfare) | none |
| `coffre-m117` | 117 (Tarn's Manor, unused), (42, 40), 2 | the Key (flag 260) | none |

`coffre-m15`: open the seed (the magic maximum goes from 2 to 3 and the magic is filled; the box closes, the sound and the sparks come); the same map has three chests of herbs (records 21 to 23, at (4, 51), (2, 51) and (5, 53)): with 7 herbs, the second fills the bag to 9 and the third answers
"Too many things to carry" (nothing is given and the chest closes again, it opens again once there is room). `coffre-m117`: take the Key, then the door of the map 115 (Tarn's Manor) can be opened with it.

### Legendary Sword presets (E20.b2)

For the Legendary Sword (item 8, docs/plan-e20-heros.md section 1.4.1): it is the sword of the slot 1 of the highest rank (4), swings like the basic sword, with no charge, no aura and no wave, and takes 51 life from a Beannoid (the basic sword 2). The original gives it, on
the map 7, only to a player who resumed after a death 20 times or more.

| Preset | Map, tile, z | Owned | Equipped | Death-retry count |
|---|---|---|---|---|
| `legende-m14` | 14 (Beannoids arena), (8, 6), 0 | the weapon loadout (bomb, herbs, elixirs, fortifier, scrolls), the kit's items and the item 8 | the slot 1, which resolves to the item 8 | 0 |
| `legende-m7` | 7 (Overworld 1,2-7), (25, 17), 7 | the kit's items 1, 17, 25 only | the basic sword | 20 |

`legende-m14`: life 4/10, magic 4/4; strike a Beannoid: the swing of the basic sword, the Beannoid loses 51 life (a Beannoid of the map has 9: it dies at once), and holding the Square does not charge. `legende-m7`: the hero stands on the ground at pixel (612, 280), straight south of the
transparent block of the record 28 (tile (25, 16)); a save cannot carry the direction, so walk north into the block. The Snow King speaks (dialogue 130), gives the Legendary Sword and sets the flag 1787 (the scene does not replay afterwards). With a count below 20 (edit the preset)
the refusal dialogue 129 is shown and nothing is given.

### Hurt hero presets (E20.c2b)

For the hurt hero (docs/plan-e20-heros.md section 1.12.1): at the contact of an enemy Alundra loses the hearts of the blow (at least 1, less with the armour), is thrown back about 33 pixels, turns his back to the enemy, is invulnerable and blinks for 120 ticks, and keeps playing at 0 heart (the death is E18).

| Preset | Map, tile, z | Owned | Equipped | Life |
|---|---|---|---|---|
| `blessure-m15` | 15 (Overworld 3,2), (7, 33), 7 | the kit's items, the armours 0x12, 0x13, 0x14, the boots of level 3 (0x1C), the bracelet (0x35) and the Charm of Nava (0x36) | the basic sword | 10/10 |
| `blessure-m14` | 14 (Beannoids arena), (5, 29), 5 | the same | the basic sword | 10/10 |
| `blessure-m15-tissu` | 15 (Overworld 3,2), (7, 33), 7 | the kit's items (the cloth armour 0x11 is the only armour) | the basic sword | 10/10 |
| `blessure-m15-cuir` | 15, (7, 33), 7 | the kit's items and the leather armour (0x12) | the basic sword | 10/10 |
| `blessure-m15-ancienne` | 15, (7, 33), 7 | the kit's items and the ancient armour (0x13) | the basic sword | 10/10 |
| `blessure-m15-argent` | 15, (7, 33), 7 | the kit's items and the silver armour (0x14) | the basic sword | 10/10 |

`blessure-m15`: the two orcs of the map stand three tiles (48 px) north and south of the arrival; walk to one and let it hit you. `blessure-m14`: the Beannoid of the record 0 stands three tiles north. The game wears the best armour owned (the silver one here), so an orc's blow costs 1 heart with `blessure-m15`. The four `blessure-m15-*` presets are on the same cell with ONE armour each, no boots, no bracelet and no charm (the bracelet, once selected as the Circle item, would change the count; owned but not selected it does not): walk to an orc and let it hit you, an orc's blow costs 4 hearts with `-tissu`, 3 with `-cuir`, 2 with `-ancienne` and 1 with `-argent`. With `blessure-m15` and `blessure-m14`, select the Charm of Nava as the Circle item to be spared the fire. The hazard cells (maps 0 and 36) hurt every 120 ticks the hero who has not the boots of level 3: build a save without the item 0x1C to walk onto them (the map 0, tiles (4, 53) and (10, 53)).

### Olen's dream preset (E20.A362)

For the scene of the map 362 (Coal Mine, Olen's dream; docs/plan-e20-heros.md section 1.30.1a): Olen throws his bomb, which explodes against the lid of the bomb stalk, then the four Murutas come out. The new game's kit (the basic sword, life 10/10), the flag G248 (set by the map 363; without it Olen repeats his first conversation) and no other.

| Preset | Map, tile, z | Flag | Owned | Equipped |
|---|---|---|---|---|
| `olen-m362` | 362 (Coal Mine, Olen's dream), (8, 9), 2 | G248 | the kit's items 1, 17, 25 | the basic sword |

The hero stands on the cell x 192 to 215, y 144 to 159 (walkable, level 2), two tiles below Olen (tile (8, 7)); this is not the tile (10, 16) level 2 that the program B[6] reads (the arrival from the map 185). A save does not carry the direction (always south): walk up to Olen and press the button. The talk starts the scene: the hero is walked 48 pixels south without control, Olen walks and throws his bomb, which slides to the north wall, inside the footprint of the lid, and explodes against it; the lid reacts (its program deactivates it) but stays in place until E20.h3a makes it disappear with its break effect, and the bomb stays in the world, invisible; the four Murutas are born at 125, 156, 187 and 218 ticks after the explosion touches the lid.

### Torches preset (E20.g2c2)

For the torches (docs/plan-e20-heros.md section 1.24.5, "E20.g2c2"): Alundra lifts a torch (Magyscar, maps 86 to 94), throws it, and it burns at the first contact or at the landing and leaves a flame for 39 ticks; the flame lights the switches of the map 92 and burns the brambles. The new game's kit (the basic sword, life 10/10) and no flag.

| Preset | Map, tile, z | Flag | Owned | Equipped |
|---|---|---|---|---|
| `torche-m92` | 92 (Magyscar), (34, 11), 5 | none | the kit's items 1, 17, 25 | the basic sword |

The hero stands on the cell x 816 to 839, y 176 to 191 (walkable, level 5), one tile south of the torches of the tiles (33, 10) and (35, 10), four levels above the room of the four switches at the tiles (31, 15), (34, 14), (34, 17) and (37, 15). A save does not carry the direction (always south): walk to a torch, press the Square against it to lift it, then throw it
south with the Square (walking, it flies farther) onto a switch: the switch lights (sound 39), the torch burns where it meets it and its flame lives 39 ticks (it touches the switch again 25 ticks after the blow, and hurts Alundra who walks into it). The lever of the room (the record 14, tile (2, 19)) lets four torches fall on the east room (216 to 288, 424 to 456): each burns where it lands. A torch thrown over
a hole disappears without a flame; a flame born over deep water is destroyed. The brambles are for the save `tools/Saves/160-magyscar.sav` (the map 86): throw a torch at one, it burns, stops blocking and goes; the sword does nothing to it. The drops of water that put the torches out are the next preset.

### Drops of water preset (E20.g2c3)

For the drops of water (docs/plan-e20-heros.md section 1.24.5, "E20.g2c3"): the arrival of the portal from the map 91 into the map 92 (Magyscar), the only one that holds the four torches of the top row of the room and the zone of the program that makes four drops fall on them. The new game's kit and no flag.

| Preset | Map, tile, z | Flag | Owned | Equipped |
|---|---|---|---|---|
| `gouttes-m92` | 92 (Magyscar), (38, 10), 5 | none | the kit's items 1, 17, 25 | the basic sword |

The hero stands on the cell x 912 to 935, y 160 to 175 (walkable, level 5). A save does not carry the direction (always south). Stay at the back of the room: about 13.5 seconds (674 ticks at 50 Hz) after the arrival four drops of water are born above the four torches of the top row (tiles (31, 10), (33, 10), (35, 10), (37, 10)) and fall; the torches go out without leaving a flame (the sound 142 and a small break effect). Going out of the zone (tiles x 26 to 42, y 8 to 28) before makes no drop. To see a drop fall on Alundra: lift a torch (Square against it) before the drops arrive and stand under one: the torch goes out in his hands in a fraction of a second and disappears, he stays standing, unhurt; without a torch only the splash is heard. Every drop of the game cycles the same way: it waits, falls in 24 ticks, splashes (sound 145) for 21 ticks and goes back up 160 pixels to start again; in the Fairy cave (map 158) the drops fall only while Alundra is in their zone.

### Bomb preset (E20.h3b)

For the bomb in the hands (docs/plan-e20-heros.md section 1.30.3, "E20.h3b"): the weapon loadout (the bomb, item 35, among its items) on the cell of `herbe-m14`, with the bomb on the Circle and the basic sword (life 10/10, no flag).

| Preset | Map, tile, z | Flag | Owned | Equipped |
|---|---|---|---|---|
| `bombe-m14` | 14 (Beannoides arena), (31, 43), 1 | none | the kit, the weapon loadout (the bomb 35, the herbs, the elixirs, four scrolls) | the basic sword, the bomb on the Circle |

A save does not carry the direction (always south). Press the Circle: the bomb is born in the hands (sound 44) and Alundra lifts it; walk and jump with it, then throw it with the Square (34.5 pixels east or west, 23 north or south, in an arc of 22 ticks
with the sound 24 at the landing); the fuse is 241 ticks, then the bomb explodes (sound 46) and cuts the bushes of its box (the 16 bushes of the cells 26 to 29, rows 40 to 44, are a few cells to the west: walk west first). A bomb held when the fuse ends explodes in
the hands and hurts Alundra (10 to 5 hearts); thrown to the south and left standing it lands half a pixel inside the zone of its own explosion and hurts him too (Q-H3B-1, as the original). At most three bombs are in the world at once: a fourth start is refused with the
sound 3 until the first bomb has left. A bomb carried into deep water, or held when the control is locked, goes out in smoke.

### Sand cape presets (E20.h2)

For the sand cape (docs/plan-e20-heros.md section 1.30.6, "E20.h2"): five cells of sand, each with the cape (item 0x20) owned and on the Circle, the weapon loadout of the other presets, the basic sword, life 10/10 and no flag. Each cell is a flat, level 3x3 of sand without a current
(docs/plan-e20-annexe/e20-h2/t0/preset/check_presets.txt; the cell (46, 30) of the map 19 is on a current and is not used).

| Preset | Map, tile, z | Flag | Owned | Equipped |
|---|---|---|---|---|
| `cape-m402` | 402, (9, 16), 1 | none | the kit, the weapon loadout, the cape 0x20 | the basic sword, the cape on the Circle |
| `cape-m450` | 450, (20, 46), 2 | none | the same | the same |
| `cape-m19` | 19, (44, 40), 2 | none | the same | the same |
| `cape-m26` | 26, (7, 34), 1 | none | the same | the same |
| `cape-m406` | 406, (12, 10), 1 | none | the same | the same |

A save does not carry the direction (always south). Press the Circle on the sand: Alundra plunges (72 ticks, sound 15) and stays under the sand while the cape is in use. Under the sand she walks (slow) or dashes (Triangle, Cross or Square), only on sand at her own level: the edge of the
sand, a step down and a step up stop her; the diagonals slide along the edge. Press the Circle at rest to come out (72 ticks); the Circle on the grass or while an entity covers the box is refused with the sound 3, and so is the Start menu under the sand.

### Slide preset (E20.i2b)

For the forces pass of the maps whose header carries a `SlideEffectId` of 1, the maps 159 and 160 (docs/plan-e20-heros.md section 1.14.3, "E20.i2b"): everything the physics integrates goes half as fast on the horizontal (the force is shifted right by one before the step).

| Preset | Map, tile, z | Flag | Owned | Equipped |
|---|---|---|---|---|
| `glissement-m159` | 159 (Fairy cave, underwater), (34, 22), 1 | none | the kit's items 1, 17, 25 | the basic sword |

A save does not carry the direction (always south). The cell is flat, level and walkable, without water, ice, current or lock, identical to the 3 x 3 around it and to the ten cells to its east (docs/plan-e20-annexe/e20-i2b/t0/out/f_preset.txt), and no crate of the map stands in that strip. Walk east: Alundra goes 79 872 raw units
(1.22 pixels) per tick at her steady pace instead of 159 744 (2.44 pixels) as on the map 14, and she drifts half as far after the release.

### Beans preset (E20.h3c)

For the beans in the hands (docs/plan-e20-heros.md section 1.30.4a, "E20.h3c"): the map 144, with the magic pot (the entity record 42, sprite 153) two tiles north of the cell, the weapon loadout with the beans (item 0x1F) added, the beans on the Circle, the basic sword, life 10/10 and no flag.

| Preset | Map, tile, z | Flag | Owned | Equipped |
|---|---|---|---|---|
| `haricots-m144` | 144, (11, 17), 1 | none | the kit, the weapon loadout, the beans 0x1F | the basic sword, the beans on the Circle |

A save does not carry the direction (always south): press Up briefly first to turn north (the pot is a wall: the hero cannot walk up to it, and the landing follows his position: measured on the real map, from 0 to 9 ticks of Up the throw wakes the pot, from 10 ticks on the bean stops on the ledge and dies in the air). Press the Circle: the beans are born in the hands (sound 44) and Alundra lifts them; there is no limit on their number and no timer, they can be held for ever (the Start menu stays closed while they are held). Press the Square to throw them (34.5 pixels east or west, 23 north or south); they break 3 ticks after landing (the effect 8). Thrown to the north from this cell they land on the pot (21 pixels in front of the hero, y 259, z 32) and the pot wakes: its animation and the sound 31 (its sparks and its great jump are E20.h3d's). Carried into deep water they go out in smoke, and they fall from the hands when Alundra is hurt.

### Rock preset (E20.h3e1)

For the secret rock of the map 10 ("Overworld 2,1-10", docs/plan-e20-heros.md section 1.30.4c, "E20.h3e1"): the cell (6, 27) of the map 10, level 0 (the pixel (156, 440)), with the flags G215 and G712 raised (the silent gift of the bomb by the automaton B[8] needs both, and the chain carried so far raises neither), the weapon loadout (the bomb, item 35, among its items), the bomb on the Circle and the basic sword (life 10/10).

| Preset | Map, tile, z | Flag | Owned | Equipped |
|---|---|---|---|---|
| `roche-m10` | 10 (Overworld 2,1-10), (6, 27), 0 | G215, G712 | the kit, the weapon loadout (the bomb 35 and the others) | the basic sword, the bomb on the Circle |

A save does not carry the direction (always south): turn east first (the rock stands to the east, its face at x = 205). Press the Circle and then the Square without moving: the bomb falls just short of the rock and nothing opens. Take half a step towards the rock, then drop and throw: the explosion opens the rock without hurting Alundra, the camera shakes about 0.4 s later and a sack of 5 coins jumps out towards her (walk into it to pick it up, or away to leave it). One more step towards the rock (the tile (7, 27)) and Alundra is hurt by her own bomb (10 to 5), the rock opens all the same. Stuck to the rock (less than one tile) the bomb rebounds and opens nothing. A second bomb does not reopen the rock; leave the map and come back: it is shut again (as the original). Stay west of the column 26: east of it the tutorial scene starts (the flags G215 and G712 raise two more characters on this map).

## What a save cannot carry

- the temporary flags (id 0x8000 and above): the tool refuses them;
- the persistent flags past the 64 saved words (id 2048 and above): the tool refuses them rather than lose them;
- the local state of a map (positions of the entities, open boxes, the state of programs): the map restarts from its
  own load programs;
- the hero's direction (always 0) and animation (`0x36`): the save has neither;
- the HUD phase (not saved: after F9 the jauge is armed by the map entry like the original's, so it slides in when the
  saved flags carry the latch G1662, and stays hidden otherwise).

The presets pose only what the targeted maps read: another map visited from a test save may behave as an inconsistent
game.
