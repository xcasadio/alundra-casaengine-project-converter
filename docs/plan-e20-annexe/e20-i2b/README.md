# E20.i2b, T0: the oracle, the key and the inventory (docs/plan-e20-heros.md section 1.14.3, revision 4.1)

Written 2026-10-30 by the executor of T0. Binary `ALUN_CD.EXE` (France), SHA-1 `a705f8dab665645af5dfaf8fb348c7926b5caa58` (checked), read at `D:\development\repo\Alundra Remake\Alundra (France)\Alundra (France)_extracted\ALUN_CD.EXE`.
No code of `Alundra/`, no test, no engine and no converter file is touched by T0: the DLL probes and the temporary wiring below were reverted (`git diff -- Alundra Alundra.Tests` empty).

Layout of `t0/`: `h/` (copy of the h4b tools, byte for byte), `vec/` (copies of `vec_push_800366FC.json`, `tables.json`, `vec_physpass_80036828.json`: `cmp` identical to `../e20-h4b/bin/vec/`),
`oracle/` (copy of `../e20-g/oracle/` without `out/`, plus `i2b_key.py` and `i2b_equiv.py`), `b_vectors.py`, `d_census.py`, `f_preset.py`, `dll-probes/` (the source of the throwaway probe, as a `.txt`, NOT a test of the project), `out/` (every output). `SHA1SUMS.txt` lists the files.

## HEAD of departure and the whole suite (revision 4.1: zero failure required before (e))

- Code HEAD `a955e093` (branch `chantier/theme2-attaques-objets`). While T0 ran the main session committed `60ec86ee` (plan file only: `git diff --stat a955e093 60ec86ee` = `docs/plan-e20-heros.md`); `Alundra/` and `Alundra.Tests/` are those of `a955e093`.
- The tranches the revision requires before i2b (h4c1, h4c2, h4d1, h4d2, h4e1, h1, h2, and h4e2a) are in the history; the tree held no other work (`git status`: the author's untracked `tools/` files and the two submodules only).
- Release build with the neutralised copy (`-p:CustomAfterMicrosoftCommonTargets=…/skipcopy.targets`), seven disjoint partitions of `docs/plan-e20-annexe/e20-h4e1/t2/suite/part.sh`: 635 + 332 + 598 + 1332 + 905 + 2285 + 2251 = **8338 tests, 0 failure**, 0 skipped.
- Presets of `TestSaves` at the HEAD: **41** (`EveryPresetName` has 41 rows; the Fact of the list compares `AllPresetNames.Length` with `TestSaves.Presets.Count`). The list of the plan (h1 `heal-m14`, h2 five capes) is therefore 41 before the 42nd, `glissement-m159`.
- Reread at the HEAD: `SlideEffectId` is read nowhere in `Alundra/` nor in `Alundra.Tests/` (`rg SlideEffectId`: no hit); `PreviousAdjustedForceX/Y` has no reader and no writer outside the declaration, the clone (`EntityScriptProxy.cs`, `PreviousAdjustedForceX = PreviousAdjustedForceX`) and the marker of the oracle tests of Beannoide and Muruta (`0x5A5A5A5A`, no physics pass). Nothing new.
- Lines of the plan, read by symbol at the HEAD: `ScriptedMotion.RunOneKinematicTick` (`AdjustedForceX = ForceX` then the carriers loop, `ClampStepToMapEdge` only for `HasLogicalZ`), `PeekAdjustedForce` (calls `PlanForce` alone), `EntityScriptProxy.PreviousAdjustedForceX/Y`, `EntitySpawnFactory.ResolveMapGravitySettings` and its use in the birth, `WorldProxy` adoption (`AdoptPlayerPawn`). Unchanged in substance.

## (b) The 32 words, the vectors, the 37 without clamp

- `out/b_tables_vectors.txt` (produced by `b_vectors.py`, run twice, `cmp` identical): the 32 words read in the EXE, address by address (`0x80028B94` X and `0x80028BD4` Y, 16 words each), equal to `tables.json` `slide_x` / `slide_y`. X nonzero at the indices 4 to 11 (-61440 at 4, 5, 6; -983040 at 7; +61440 at 8, 9, 10; +983040 at 11); Y nonzero at 1, 2, 5, 6, 9, 10, 13, 14 (-40960 at 1, 5, 9, 13; +40960 at 2, 6, 10, 14).
- `out/b_disasm_800366FC.txt`: the function (the `lb` of `[[0x800E4334] + 8]`, the two `srav`, the two stores of zero at `+0xCC/+0xD0`, the clamp, the stores at `+0xDC/+0xE0`).
- Replay from copies (two runs, identical output): `out/replay_all.txt`: `vec_push_800366FC.json` 200 vectors **all ok** (the real MIPS code on an empty memory, every write and the return value reproduced bit for bit); the copy also replays `vec_physpass_80036828.json` (40 ok) because the replay tool does every file of `vec/`; i2b does not use those 40. `out/b4_tables.txt`: `b4_tables.py` rerun from a copy regenerates `tables.json` byte for byte.
- The 37 vectors without clamp (`+0x13C` not written) are exactly the ids of the plan (12, 14, 15, 22, 27, 29, 30, 33, 37, 41, 44, 45, 48, 49, 51, 56, 58, 60, 66, 71, 78, 85, 101, 102, 126, 127, 135, 140, 154, 167, 171, 174, 176, 180, 186, 192, 194); their words (F, push, index, shift byte, expected `+0xDC/+0xE0`) are listed in `out/b_tables_vectors.txt`. A Python model `adj = ((F + tab[idx]) >> (sb & 31)) + push` reproduces the 37 expected outputs exactly (and the pushes written to 0): **37 of 37**.
- The counts quoted by the plan hold: index >= 8 in **19** vectors; negative F and a nonzero shift in **18**; two different pushes in **33**.
- Mutants of T2 killed by vectors, and the vectors that kill each (a mutant of the model; every one is killed by at least 12 vectors):

| mutant | vectors that kill it |
|---|---|
| push shifted with the force | 26: 14, 15, 27, 29, 37, 44, 45, 48, 51, 56, 58, 66, 71, 78, 85, 101, 102, 126, 127, 135, 140, 167, 171, 174, 176, 194 |
| push not zeroed after use | 35: 12, 14, 15, 27, 29, 30, 33, 37, 41, 44, 45, 48, 49, 51, 56, 58, 60, 66, 71, 78, 85, 101, 102, 126, 127, 135, 140, 154, 167, 171, 174, 176, 180, 186, 194 |
| table index on 3 bits | 12: 12, 22, 30, 33, 41, 48, 60, 154, 167, 171, 176, 192 |
| X and Y tables swapped | 20: 12, 22, 29, 33, 37, 41, 48, 49, 51, 71, 85, 101, 102, 135, 140, 154, 167, 171, 176, 192 |
| table added after the shift | 21: 15, 22, 29, 37, 48, 51, 56, 58, 66, 71, 78, 85, 101, 102, 126, 135, 140, 167, 171, 176, 192 |
| logical shift in place of the arithmetic one | 19: 14, 27, 29, 37, 48, 56, 58, 71, 78, 85, 101, 102, 127, 135, 167, 171, 174, 176, 194 |
| push X and Y swapped | 33: 14, 15, 27, 29, 30, 33, 37, 41, 44, 45, 48, 51, 56, 58, 60, 66, 71, 78, 85, 101, 102, 126, 127, 135, 140, 154, 167, 171, 174, 176, 180, 186, 194 |

  The other mutants of T2 are killed by DLL tests: `FollowCarrier` zeroing the push (w2b), `PeekAdjustedForce` without the function (w3), the map word not stored at the adoption / at the birth (w1a), a shift 0 instead of the entity's (w1b), a shift of 1 everywhere (w4).
  Equivalents (declared by the plan): the shift byte read unsigned (the low 5 bits of the byte are the same signed or unsigned: checked on the 200 vectors), and the shift without `& 31` (the C# shift of an `int` masks its count by 31 itself).
  Note for T1: `F + tab` leaves the `int` range in the vectors 37, 48, 51 and 192 (F = 2147483647 or -2147483648 plus a nonzero table word), and the final addition of the push can too: the C# must be `unchecked` (the model wraps at 32 bits and matches 37 of 37).

## (c) The key of (w1b), the equivalence, the probes

- `oracle/i2b_key.py` (a copy of the oracle of `e20-g`, `gl.py` and the real `MovePlayer`, lift, throw and forces pass, on the synthetic field): one harness write more than `e20-g`, the header of the montage carries the three words of the map 159 (`out/c_header_words.txt`: Gravity `lhu 4`, ZViscosity `lhu 6`, SlideEffectId `lb 8` of `[0x800E4334]`, read back through the pointer: gravity 3, viscosity 256, SlideEffectId 1). The reference runs (`ref`: 128, 4096, 0) are the same scenes without shift.
- Scenes: (c1) hero at (100, 100), Right held ticks 1 to 30 then released (40 ticks); (c2) hero (100, 100), crate (130, 100) of map 392 sprite 36, Right 10 ticks, Right+Square at tick 11 (the lift), Square at tick 60 without a direction: the throw (the same as `g4-throw-still`). The key rows: `out/key_c1_159.txt` (40 rows, the hero), `out/key_c2_159.txt` (65 rows: tick 60 is the origin, the last tick in the hands; ticks 61 to 124 are compared, 124 = T + 64, the crate does not land with gravity 3), columns `tick adjX adjY dX dY` (`+0xDC/+0xE0`, displacement since the start, raw 16.16). **T of the plan (the tick of the Square front in the DLL, `At(0)`) = the oracle tick 61**; the DLL `At(-1)` is the oracle tick 60.
- Result: with `SlideEffectId` 1 the adjusted force is exactly half the reference at every tick of both scenes (`adj159 == adjref >> 1`: 40 of 40 rows of c1, 23 of 23 common rows of c2): the walk 79 872 for `ForceX` 159 744 (39 936 at the first tick and at the release half step), the crate 49 152 for 98 304. Y is 0 throughout.
- **Two executions, identical manifest** (`out/manifest_key.txt`, SHA-1 of the nine text outputs, two fresh copies, `cmp` identical, including the field dump).
- `out/field_key.txt`: the field of the key read back from the RAM of the machine, case by case (60 rows x 52 columns, one 4-byte cell each): every one of the 3120 cells is (0, 0, 0, 0).
- **Proof of equivalence** (`out/equivalence_c.txt`, `oracle/i2b_equiv.py`): the DLL side is `CarryRig` on a `FlatCells` field built from `field_key.txt` cell by cell (read back: 0 cell different), the hero and the crate of `CarryThrowWorldTests`, at 1, 2 and 3 ticks per frame, with the crate given the words of the 159 (gravity 3, viscosity 256) and also those of the map 10 (gravity 128, landing at k = 22). For c1 (40 ticks) and c2 (crate, ticks 61 to 124): the cells under the four corners of the box 21 x 15 (walkability, ground property, height), the ice and water bits (`+0x180 & 0x28` against `CombinedVramFlagsOR & 0x28`), the terrain height, the absence of wall (step realized = step planned, `+0x13C` 0), all **equal**; the margin to the bounds of the map (arrival = position before + adjusted force, minus `+0x108/+0x10C`, `+0xFC/+0x100` of the binary, `NegMod/ScreenClip` of the DLL) strictly positive on both sides (smallest: 5 938 176 raw on the low X bound, 67 633 152 on the high one, 6 094 848 and 55 836 672 on Y). Verdict **EQUIVALENT (0 difference)**.
  Extra evidence (B4): the DLL of today (no shift) gives, tick for tick, the adjusted force and the displacement of the key `ref` (SlideEffectId 0): 40 of 40 (c1) and 22 of 22 (c2, to the landing of the ref crate) plus the analytic continuation `adj = 98 304` to tick 124: the montage is the oracle's apart from the shift.
  Known and not compared (the plan: "ni Z ni sol"): the oracle stands one raw unit above the terrain (`floor` 1, `pz` 1) where the DLL stands at 0.
- **Probe A** (`out/dll/dll_probeA.txt`; predictions in `out/probes_predictions.txt`, written before): the real map 159 loaded by `ArcRun` (zone `Fairy cave`, world `Fairy cave (underwater)-159`), frame counter 0: the hero adopted by `WorldProxy.AdoptPlayerPawn` has `MapGravityRaw` 3 and `MapZViscosityRaw` 256; the tile map property `SlideEffectId` reads 1; **10 entities** are born by the load from the records of the map, all with (3, 256): the crates of the sprite 35 (flags `0x3323E4`), records 3 to 12. **The entity named for (w1a): record 3, sprite 35, at pixel (924, 184)** (the first of the ten). Predictions A1 to A5 held.
- **Probe B** (`out/dll/dll_probeB_*.txt`, temporary counter on `RunOneKinematicTick`): the hero passes through it once at **every** tick of c1 (1 to 40) and of c2 (-1 to 80), at 1, 2 and 3 ticks per frame; the crate passes through it once at every tick of its flight (k 0 to 80) and **not** at k = -1 (the last tick in the hands, `FollowCarrier`). Predictions B1 to B4 held. So the crate is compared from k = 0 (the oracle tick 61) and tick 60 only gives its origin (7 143 424, 6 553 600) = the oracle's.
- Note for T1, not an écart: every cell of the real 159 has the slope byte 4 (the field of the key has 0); the binary derives `+0x188` from the current and lock bits only (the 159 has no current and no lock: `e20-i2-disc` census), so the index is 0 and the table is inert.

## (d) Census of `SlideEffectId`

`out/d_census.txt` (`d_census.py`, 483 exported tile maps): values 0 in 481 maps, 1 in two: `Fairy cave (underwater)-159` and `-160` (Gravity 3, ZViscosity 256), none without the property.

## (e) Inventory by execution

Temporary wiring (`out/e_wiring.diff.txt`, reverted): a `SlideEffectId` field set at the adoption and at the birth, `RunOneKinematicTick` and `PeekAdjustedForce` applying `adj = (F >> (SlideEffectId & 31)) + push` (index 0: the table is zero) and consuming the push. The whole suite from the HEAD of departure, Release, the seven partitions: **8338 of 8338 pass, zero test moves**. The list of the plan (the list of the presets and "perhaps no other"; to watch `HeroObjectTopsTests` 494-512 and the repository tests on the 159) is confirmed: **no existing test moves because of the function**; the only mechanical change is the test of the list of presets (+1 preset, D-I2B-7): the Fact of the list and the three `EveryPresetName` theories (`TwoConstructions_AreEqual_ByteForByte`, `TheSlotOfAPreset_IsTestDashItsName_AndFollowsTheSlotNameRule`, `ABuiltPreset_IsAcceptedByTheRealRules`, 41 to 42 rows each). Limit: no test of the project sets `SlideEffectId` or a nonzero push before a tick, so the negative inventory rests on the absence of such a test, not on a positive control run in the suite (the key of (c) is the positive evidence).

## (f) The preset

`out/f_preset.txt` (`f_preset.py`): **`glissement-m159`** = map 159, tile **(34, 22, 1)**: the cell (walkability 0, ground property 0, slope byte 4 as the whole map, height 1) is the same as the 3 x 3 around it and as the ten cells of the row 22 from column 34 to 43 (240 px to the east, about 196 ticks at the half pace); no water, no ice, no current, no lock; none of the ten crates of the map stands in the strip. New game kit, no flag, no weapon loadout. Not played (no game run): it is the author's recipe (walk east: twice slower than on the map 14).

## Écarts and clarifications

1. The plan writes "la caisse de T jusqu'au tick qui précède son atterrissage ou T + 64": T is the DLL tick of the Square front (the oracle tick 61); the crate in the hands at the oracle tick 60 is the origin only (it does not pass through `RunOneKinematicTick`, probe B). Compared ticks of c2: oracle 61 to 124 (K 0 to 63).
2. With the words of the 159 the crate never lands before T + 64 (gravity 3): 64 compared ticks. With the words of the map 10 it lands at the oracle tick 83 (22 compared ticks).
3. `replay_all.py` also replays `vec_physpass_80036828.json` (40 ok); i2b does not use it.
4. The main session committed `60ec86ee` (plan only) during T0.
