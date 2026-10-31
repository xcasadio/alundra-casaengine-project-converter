# E20.h3e1 T0a - the replay, the table of the expected ticks, the predictions of the mutations, the preset and the predicted list (written before any run of map 10 by a new arc or probe)

Starting HEAD `917ba798f7412146cbd6fca760cf31e39861f983` (branch `chantier/theme2-attaques-objets`, 2026-10-31). Plan: `docs/plan-e20-heros.md` section 1.30.4c (revision 1.1, READY). Nothing under `Alundra/`, `Alundra.Tests/`, `CasaEngineMonogame/`,
`alundra-datas-analyser/`, `alundra-project/`, `data-extracted/` is changed by this commit. Binary `ALUN_CD.EXE` (France), read by the scripts of `../../r2-m10/` (not read again here).
This file, `table_b.md` and the scripts in `replay/scripts/` are written and committed BEFORE the first execution of map 10 by an arc or a probe of the DLL that this slice adds (the T0b commit follows).

## 0. The starting HEAD and the suite

Release build with `-p:CustomAfterMicrosoftCommonTargets=.../skipcopy.targets`, then the whole suite in seven disjoint partitions (`suite/part.sh`, the script of `../../../e20-h4e1/t2/suite/part.sh` with its output folder changed), `--no-build`,
`--blame-hang-timeout 60s`, one partition per command, in the foreground: 635 + 332 + 812 + 1 923 + 924 + 2 285 + 2 459 = **9 370 tests, 0 failure, 0 skipped** (`suite/release.summary`, the seven logs `suite/part?.Release.txt`). That is the
9 370 of the end of E20.h4e2 (ADR-0119): the recount agrees. The suites rewrote the four `docs/hero-trace-389-*.txt` with CR line ends: `git diff --ignore-cr-at-eol --quiet -- docs/` true, restored by `git checkout`, never indexed. The Debug suite is not run in T0 (no code).

## 1. (a) The replay, from copies, in the foreground

The annex folders `r2-m10/`, `r2-m10-critic/` and `r2-main/` were copied to a scratch folder; the only change in the scripts is the leading path of the runners (`S`) and of `my_maps.py` (the copy of the folder, and its `head/EventOpcodeSizeTable.cs`, copied
from the first round's scratch folder). Nothing was run in place. The bench reads the binary and `data-extracted/` at the absolute paths it names (outside this repository's tracked files). Every comparison is `cmp` on the files, never a count of files
(`replay/replay-results.txt`):

| What | Result |
|---|---|
| `run_all.sh`, twice (`runA`, `runB`) | 83 files each (82 keys + `MANIFEST.md5`); every file `cmp`-identical to `keys/A`, and `runA` to `runB`; `MANIFEST.md5` identical to the annex's (`f3af315f...`), `MANIFEST.runA.md5` = `MANIFEST.runB.md5` |
| `run_scan.sh` | 89 files, every one `cmp`-identical to `keys/scanA` |
| `run_nopress.sh` | 22 files, every one `cmp`-identical to `keys/nopressA` |
| `bench/m10_block.py` | `cmp`-identical to `keys/extraA/block_first_ticks.txt` |
| `m10_reload_nopick.py` (the main session's script of `r2-main/`), modes `reload` and `noreload`, twice each | `cmp`-identical to `reload_nopick_reload_A/B.txt` and `reload_nopick_noreload_A/B.txt` |
| `r2-m10-critic/crit/pickrule.py` on the replayed `keys/A` | the rule "both boxes stored at the end of the previous tick" (the column `predicted(hero prev)`) matches the measured gain tick on **36 of 36** keys; on the critic's `keys/hurtpick` **18 of 18** (`replay/pickrule_runA.txt`, `replay/pickrule_hurtpick.txt`) |

**Gap 1 (not a stop; the claim is carried by the other column).** The committed `pickrule.py` ends with a counter `ok / tot` that counts the column `predicted(hero current)`, not `predicted(hero prev)`: on `keys/A` it prints `33 / 36` (the three walk-back keys
`wb_east_156`, `wb_east_163`, `wb_north_492` are the three lines marked `MISMATCH`, one tick early). The column `predicted(hero prev)` - the rule the critic wrote (check.md C2: "the rule matches the three walk-back keys only with the previous-tick hero box") and the
plan restates - matches the 36 keys and the 18 hurt keys (I counted the columns, `replay/pickrule_*.txt`). The 36/36 of the plan is therefore exact for the written rule; the script's own total is not the number to quote. The rule T1 uses is the previous-tick boxes of both.

**Gap 2 (a key added, not a stop).** The plan (b) writes "aucun `0x82` aux trames 1 à 6 (1 à 12 pour « aucun »)" for the four lines of (g2). The four keys of the round run 6 ticks (`run_all.sh`: `m10_gift.py ... 6`; the script prints a frame only when it holds a `0x82` event
or is the first three or the last one), so the "12" of the no-flag line is not on any line of the annex. A value cannot be written without a cited line: the same script was run with 12 ticks, twice, `cmp`-identical (`replay/keys/gift_bag0_noflag_12.txt`: no `0x82`
event on any of the 12 frames, count 0, equipped 0; its frames 1 to 3 equal those of `gift_bag0_noflag.txt`). It is the cited line of the 12 ticks.

**Gap 3 (the line-by-line comparison asked by (b) for (r5)).** `reload_nopick_reload_A.txt` is a summary, not a per-tick table. A copy of the script that also writes the per-tick table of phase 2 (`replay/scripts/m10_reload_nopick_tsv.py`, made by
`mk_tsv_variant.py` from the committed script: one block appended, the rest unchanged; its standard output is `cmp`-identical to `reload_nopick_reload_A.txt`) gives `replay/keys/reload_nopick_reload_phase2.tsv` (396 rows). Compared with `r2-m10/keys/A/dep_wb_east_156.tsv`
(446 rows, the same pad: Left 60-99, Right 326-370) on the 396 rows they share: **0 differing rows, all 23 columns** (`replay/r5_phase2_vs_wb_east_156.txt`, `scripts/cmp_phase2.py`). The ticks of (r5)'s phase 2 are those of (r3b), row for row.

## 2. (b) The table of the expected ticks, arc by arc

`table_b.md` (generated by `replay/scripts/build_table_b.py` from the keys; the script finds each tick by the rules of the oracle round's own table builder `card.py`, copies the row of the key, cites `file:line` - the line of a `.tsv` is t + 2 - and then CHECKS the
relative ticks the plan writes in T1; any difference would be printed as `MISMATCH` and be a stop). **Result: 0 mismatch, 0 failed check**: every relative tick of the plan (vu at K + 25 / 21 / 18, the sway word from vu to vu + 24 and 0 at vu + 25, `0x8F` and `0x8B`
at vu + 25, `0x5B` and `0x5E` at vu + 26, the child on the ground at vu + 52 in (171, 440) or (252, 494), `0x8D` and `0x59` at vu + 53, the money 0 and the PV 10 on every tick; (r3a) vu K + 18 and the gain at K + 67 with the child in flight in (252, 488, z 22);
(r3b) the child on the ground at K + 77, `0x8D` at K + 78, the gain at K + 108 with Alundra in (158,44, 440); (r4b) the bomb at rest in 191,34 at the tick 73, the status 4 at K + 53, the slot free at K + 54, Result 0 and PV 10 on every tick; (r4c) the bomb at rest in
168,25 at the tick 76, Result 0 and PV 10 on every tick; (h1) vu and the wound at K + 21 with the animation 49, Alundra at 149,00 at K + 46, `0x5B` at K + 47, the child on the ground at K + 73, `0x8D` at K + 74, PV 5 from the wound to the end, the money 0; (r1) the
block `z` 160,00 / 160,00 / 159,50 at the ticks 1 / 2 / 3 and 65,00 then 64,00 at the ticks 21 / 22; (g1), (g2), (g5)) is read in the key, with its line. The sword (r4a) and (r4d)/(r5) are cited as the plan cites them (`sword_north_252_480.txt:6-29`,
`reload_nopick_*_A.txt`), and checked by the script on their text.

How each arc is read (the moment of the reading, said with the value): every value of the `.tsv` keys is the state **at the end of the tick t** (after the map events and the eight passes of the tick, `0x8002E100` then `0x8002E108`); the lines of the gift keys are the
frame n, where the `0x82` runs **before the passes of the tick n** (the map-events pass of the frame precedes the entity passes: `m10_gift.py` header). T1 reads the DLL at the end of the frame (after `ArcRun.OneFrame`) for the states and through the instruction trace
(with the pass name that was running) for the opcodes; P7 of T0b checks that the two readings are the same tick.

The pads (all from `pad_hold` of `m10run.py`, copied by the plan): Alundra faces the direction of the departure; the direction held on ticks 1-3 (the "press"), Circle alone on the tick 4, Square alone on the tick 50, then the walk of the arc (`walk=T0:DIR:N`: DIR held on the ticks T0 to T0 + N - 1). (r2a)
and (r2b): Left held 60-99; (r2c): Down held 60-99; (r3a): none; (r3b): Left 60-99 then Right 326-370; (r4a): no press, Square on the tick 4; (r4b), (r4c), (h1): none; (r4d): Left 60-99, then in phase 2 the reference pad again (Right 1-3, Circle 4, Square 50, Left 60-99) with the time axis
restarted; (r5): Left 60-99 in phase 1; after the reload the pad of (r3b).

## 3. (c) The rouges et verts predicted for the four mutations of T2

Written from the definition of each mutation and the code read at the starting HEAD, before any test of this slice exists. The cases are the 19 of the file of the arcs and the test of the preset; the names are fixed here (the file `Alundra.Tests/Arcs/BombRockMap10ArcTests.cs`, class
`BombRockMap10ArcTests`; the preset's test in `TestSavesTests`): `G1_TheEmptyBagReceivesTheBombSilentlyAtTick1`; the theory `G2_NothingIsGivenWithoutBothFlagsOrWithG714` with the four lines `G215Only`, `G712Only`, `G215G712G714`, `NoFlag`; `G5_TheBombAlreadyInTheBag_GivesNothingMore`;
`R1_TheRockBlockFallsTo64AndLandsAtTick22`; the theory `R2_AnOpeningThatDoesNotHurtShakesTheCameraAndThrowsTheChildToTheGround` with the lines `R2a_East156`, `R2b_East163`, `R2c_South492`; the theory `R3_AlundraPicksTheChildUp` with the lines `R3a_South492InFlight`, `R3b_East156OnTheGround`;
`R4a_TheSwordOpensNothing`; `R4b_East150_TheBombFallsShortAndOpensNothing`; `R4c_East198_TheBombReboundsAndOpensNothing`; `R4d_ASecondBombDoesNotReopenTheRock`; `R5_AfterTheReloadTheRockOpensAgain`; `H1_East176_TheBombHurtsAlundraAndStillOpensTheRock`;
and `TestSavesTests.TheRockPreset_ArrivesOnTheMap10AtTheCellWithBothFlagsAndTheBombOnTheCircle`. (If T1 must rename one, it says so in its results; a rename is not a prediction change.)

Facts read for the predictions (the code at the starting HEAD, by symbol; the numbers of the plan's lines are not used):
- `HitOpcodes.TypeNibbles` is read only by `HitOpcodes.TypeNibble`, itself called only by `IsTouchedByAttackType` (opcode `0x87`) and `AnyAttackerInRectangle` (opcode `0x95`, `EventProgramRunner`).
- On map 10 the only `0x95` is the rock's (C[75], `[149, 9, 26, 0, 3, 3, 2, 8, 8, 3]`: the rectangle (216, 416, 0) of 72 x 48 px, the mask `0x808`, the type index 3 = the bomb, nibble 4); the only `0x87` are the two of D[1] and D[3] with the type index **1** (the scan of the 483 maps by
  `r2-m10/bench/my_maps.py`: the sites of `0x87` with the index 3 are in the maps 6, 14, 61, 63, ... and not in the map 10; a scan of `map_10.json` alone, `replay/scripts/scan_ga.py`, finds exactly these three sites, and none in `map_alundra.json`). `TypeNibbles[3]` therefore matters, on this map, to the rock's `0x95` and to nothing else.
- M1 changes `TypeNibbles[3]` from 4 to 5: the bomb (attack nibble 4) no longer passes the rock's `0x95`; an attacker of nibble 5 (what the indices 4 and 5 ask for) is not expected in these arcs (P19 of T0b counts the attackers that overlap the rectangle: the bomb, and the sword in (r4a)). So Result stays 0 at every tick: every arc that
  asserts a "vu" (the tick where `0x95` returns 1), and everything after it, fails; every arc whose expected Result is 0 at every tick (the sword, the two lancers that open nothing) or that does not involve the rock's program passes. (r4a) asserts that the quartet of the sword (1) differs from 4: the 4 is written as a literal in the
  test, not read from `TypeNibbles`, so M1 does not change it.
- M2 removes, in `AnyAttackerInRectangle`'s `Matches` only, the comparison of the attack quartet (the `HasFrameBox`, the non-zero attribute, the status, the `BlockedByEntity` and the mask tests stay; `0x87` is unchanged): an attacker with a frame box, a non-zero attack attribute and the mask bits, whose stored box overlaps the rectangle, now opens the rock whatever its
  quartet. In (r4a) the sword (attribute 129, quartet 1) has its stored box inside the rectangle on 21 ticks (`sword_north_252_480.txt`), so the rock opens: (r4a) fails (it asserts Result 0 at each of the ticks 4 to 24 and the program at pc 6413). Any other arc: the only attacker that overlaps is the bomb, whose quartet is already 4 (P19).
- M3 replaces, in the default branch of `HandleMapTriggerCommand` (the port of `0x80033EC8`), `before < PlayerManager.AddOneItemIfUnlocked(...)` by `before < PlayerManager.GetNumberOfItem(...)` (the count is not raised, `before < before` is false: Result 0). (g1) asserts Result 1 and the count 0 -> 1: it fails. In (g5) the bag already holds the bomb: Result 0 and the count 1 unchanged are what the
  mutated branch gives too. (g2): no `0x82` runs. The rock arcs get the bomb from the spec (`Give`, the harness), the money from `AddMoney` (not the default branch), and the gift of the load is the (g5) case: unchanged.
- M4 sets `spawned.ParentEntity = null` right after the call of `SpawnEntityByRecordId` in the case `0x8B` (`SpawnEntityNextToEntity`), the factory (`EntitySpawnFactory`, shared with `0x2D` and `0x8A`) unchanged: the child is born without a parent, the code-137 search of the rock's program finds nobody: `0x5B`/`0x5E` move nobody, the child stays in (252, 440, z 64), `0x8D`
  loops for ever (the oracle's counterfactual `dep_mutP_east_156.txt:5-10`). Every arc that asserts the jump, the landing, `0x8D` or the gain fails.

| Case | M1 (`TypeNibbles[3]` 4 -> 5) | M2 (no quartet in `0x95`) | M3 (`0x82` default: no raise) | M4 (child without parent) |
|---|---|---|---|---|
| `G1_...` | green | green | **red** | green |
| `G2_...` `G215Only`, `G712Only`, `G215G712G714`, `NoFlag` (4 lines) | green x4 | green x4 | green x4 | green x4 |
| `G5_...` | green | green | green | green |
| `R1_...` | green | green | green | green |
| `R2a_East156`, `R2b_East163`, `R2c_South492` | **red** x3 | green x3 | green x3 | **red** x3 |
| `R3a_South492InFlight`, `R3b_East156OnTheGround` | **red** x2 | green x2 | green x2 | **red** x2 |
| `R4a_...` | green | **red** | green | green |
| `R4b_...` | green | green | green | green |
| `R4c_...` | green | green | green | green |
| `R4d_...` | **red** | green | green | **red** |
| `R5_...` | **red** | green | green | **red** |
| `H1_...` | **red** | green | green | **red** |
| the preset test | green | green | green | green |

Totals over the 19 cases: M1 8 red / 11 green; M2 1 red / 18 green; M3 1 red / 18 green; M4 8 red / 11 green. The red set of M1 and the red set of M4 are the same eight cases (the cases that assert a "vu" or what follows it); M2 and M3 each have the single red the plan names. The reds of M1 and M4 are told apart by what they
assert: M1 fails at the first `vu`, M4 passes the `vu` and the sway and fails at the child's jump (`R2*`: at `vu + 26`; `R3a`: the child never moves; `H1`: the child at K + 47).

## 4. (d) The preset and the predicted list of the tests that move

- **The preset** `roche-m10` (D-H3E-4): the map 10, the tile (6, 27), level 0, i.e. the pixel (6 x 24 + 12, 27 x 16 + 8) = (156, 440), the cell of (r2a) and of the departure of the plan; the flags G215 and G712; no counter change; the weapon loadout (`Loadout()`), the basic sword (`Weapon: 1`), the bomb on the Circle
  (`Item: 35`); life 10 of 10. `new Preset("roche-m10", "test-roche-m10", 10, 6, 27, 0, [215u, 712u], [], [], Loadout(), Weapon: 1, Item: 35)` (the record is `Preset(Name, Slot, MapId, TileX, TileY, TileZ, FlagsToSet, FlagsToClear, MapTableEntries, ItemCounts, Weapon, Item, ...)`, as `olen-m362` writes its flag). The cell is the key's: the departure x = 156 of `dep_east_156.tsv` (ArcRun
  places the hero at the pixel; the preset places it at the tile centre = the same pixel, which T1's test of content pins).
- **The doc**: a section "Rock preset (E20.h3e1)" in `docs/test-saves.md` (the table row, the recipe of the author written in the plan's "Recette de l'auteur"), the first line of the table of presets unchanged.
- **The list of the tests that move** (the only ones; written before any execution): in `TestSavesTests` (a) the Fact `TheFortyThreePresets_AreListed_InTheOrderOfTheTable` (the real count at the starting HEAD is 43, the listing of the tests confirms it: `suite/testsaves-list.txt`, 228 lines, the three theories fed by `EveryPresetName` have 43 cases
  each) becomes `TheFortyFourPresets_AreListed_InTheOrderOfTheTable` (the id changes; its list `AllPresetNames` gains `roche-m10` after `haricots-m144`); (b) the three theories `ABuiltPreset_IsAcceptedByTheRealRules`, `TwoConstructions_AreEqual_ByteForByte`,
  `TheSlotOfAPreset_IsTestDashItsName_AndFollowsTheSlotNameRule` gain one line each (`roche-m10`; +3 test cases); (c) the Fact `TheOtherPresets_LeaveTheDeathCounterAtZero` runs one preset more and keeps its id. Nothing else: no other test reads `TestSaves.Presets` as a whole. New (not "moved"): the 18 cases of the file of the arcs
  and `TheRockPreset_...`. Expected count after T1: 9 370 + 3 + 1 + 18 = **9 392** (the Fact renamed counts once).
