# E20.h2 T0 - results (annex, no code)

Run at the starting HEAD `252c3163b39419756c334acf38610631aaa4c786` (branch `chantier/theme2-attaques-objets`, 2026-10-30). Plan: `docs/plan-e20-heros.md` section 1.30.6 (revision 5, READY at the second re-reading of the epoch) with
D-H2-1 to D-H2-8, section 1.30 and 1.30.1 (h0a, ADR-0099), E20.i2a (ADR-0104, `docs/plan-e20-annexe/e20-i2a/`), E20.h1 (section 1.30.5, ADR-0113), h3b, h4a to h4e1 (ADR-0103, 0105 to 0112), E20.c2b (ADR-0096).
Binary `ALUN_CD.EXE` (France), SHA-1 `a705f8dab665645af5dfaf8fb348c7926b5caa58` (checked), read by the scripts at `D:\development\repo\Alundra Remake\Alundra (France)\Alundra (France)_extracted\ALUN_CD.EXE`. Python 3.14.2.
Nothing under `Alundra/`, `Alundra.Tests/`, `CasaEngineMonogame/`, `alundra-datas-analyser/`, `alundra-project/`, `data-extracted/` is changed by this commit: the throwaway wiring and the throwaway probe test were applied for the runs
and removed (`git status` clean for `Alundra/` and `Alundra.Tests/`); they are filed as `probes/temp-wiring.patch.txt` and `probes/H2T0ProbeTests.cs.txt`, never committed as code.
The line numbers of the plan date from 2026-10-25/27; the symbols were re-read at the HEAD (section 7).

## 0. Verdict: DONE, no stop of the plan reached

- (a0) the starting HEAD builds in Release and the whole suite is green: **8 135 tests, 0 failure, 0 skipped** (section 1).
- (a) the prerequisites hold (section 2).
- (b) the reading is deposited to `docs/plan-e20-annexe/e20-h2-disc/` (225 files, no `__pycache__`).
- (c) every key of the oracle replays identically on two runs and equals the filed output; the extra keys (mixed corner, sound 11 of each cycle, the two stairs of the map 402, plus the diagonals and the partial step
  down that the probes need) are produced, identical on two runs (section 3).
- (d) the nine probes of the DLL hold; the terrain rule, the level condition of `BlockedCorners`, the means to move the hero during a lock, the bit reserved to the hero, the clock of the animations, the traversal of
  an entity and O-G3-2 are all expressible in the DLL without the engine: no stop. One prediction was wrong in its detail (P2, section 4); the free bit is `0x20000`; O-H2-1 is confirmed (section 4).
- (e) the cells of the five presets are sand, flat, level and without current in their 3x3 (section 5).
- (f) the predicted list of the moved tests, recounted: five (section 6).

## 1. (a0) The starting HEAD and the suite

`git rev-parse HEAD` = `252c3163b39419756c334acf38610631aaa4c786`; build in Release with the neutralised copy (`-p:CustomAfterMicrosoftCommonTargets=.../skipcopy.targets`), `--blame-hang-timeout 60s`, seven disjoint partitions
(`suite/part.sh`, each under the 10 minutes of the harness, `--no-build`): 635, 332, 598, 1 331, 730, 2 274, 2 235 = **8 135 tests, 0 failure, 0 skipped** (`suite/release.summary`, the seven logs `suite/part?.Release.txt`).
The suites rewrote the four `docs/hero-trace-389-*.txt` with CR line ends: `git diff --ignore-cr-at-eol --quiet -- docs/` true, restored by `git checkout`, never indexed. The suite is the 8 135 of the end of E20.h1.

## 2. (a) The prerequisites

- E20.h0a done (ADR-0099): `EntityScriptProxy.ItemInUse`, `ItemUseCounter`, `ItemUsePhase`, `PlayerManager.StartItem` / `UpdateItemUseDriver` / `CancelItemMode` (the three switches, branches since h3b and the tomes, not tables), the guard of the Start menu
  (`InventoryDirector`), the locked branch calling `CancelItemMode` (binary `0x80031BFC`). The cape's entries are the silent stubs `ItemStartStub`, `ItemDriverStub` (answers 1), `ItemCancelStub`, pinned by `HeroItemUseTests.A4_...` and
  `InstantItemsProductionTests.P7_...` (row `0x20u`).
- E20.i2a done (ADR-0104): `PlayerManager.RefreshHeroWalkabilityMask(hero, state)` (called at the head of `PlayerManager.Tick`, before `ScriptedMotion.TickPlayer`, and by the adoption of the pawn in `WorldProxy`), `CellsCollisionField.DeepWaterWallMaskBit
  = 0x10000`, `ScriptedMotion.BlockedCorners` reading the live mask (D-I2A-3), `ResyncControllerFromFlags` keeping the bit.
- E20.h1 done (ADR-0113, 8 135 tests at its final HEAD); h3b, h4a, h4b1, h4c1, h4c2, h4d1, h4d2, h4e1 done; E20.c2b done (the hero is hurtable; the invulnerability of the byte `0xD0` is tested at the hit pass).
- Same branch of the theme 2; the tree has no change under `Alundra/` or `Alundra.Tests/` (only the untracked files of the author and the two modified submodule pointers); no slice in progress touches `TestSaves.cs`, `PlayerManager.cs`,
  `EntityScriptProxy.cs`, `ScriptedMotion.cs` or `CellsCollisionField.cs`.
- The next ADR number, recounted on every branch (`git branch -a`, `git ls-tree --name-only <branch> docs/decisions/`): the highest is `0113` (this branch); no branch holds `0114` or more: **ADR-0114** for T3, to recount at its writing.

## 3. (b), (c) The deposit and the replays (from copies)

(b): `../e20-h2-disc/` (`report-main.md`, `critic-main.md`, `oracle/`, `critic/`, `listings/`, `out/` and the `t_*.py` censuses; its README and `SHA1SUMS`).

(c): the scripts read the binary and the extracted data at absolute paths and write next to themselves: copied to the scratchpad (`.../scratchpad/h2-t0/rel1/`, `rel2/`, `crit1/`, `crit2/`) and run there with `python -B -I runw.py <script> <outdir>`.
The manifests (SHA-1 of every output file, sorted by name) are `replay/manifest_run1.txt` and `manifest_run2.txt` (103 files each); `diff` is empty. The text traces and the stdout logs of the first run are in `replay/run1/`.

| What | Command (from the copy) | Result |
|---|---|---|
| the chronologies C1 to C8 (the start, the plunge, the walk, the dash, the exit, the refusals; sounds; item and counter) | `python -B -I runw.py cape_oracle.py out` (24 s) | the 16 trace files and `out.stdout.txt` identical on the two runs and byte-identical to `../e20-h2-disc/oracle/out_cape/C*` and `cape_oracle.stdout.txt` |
| the units: the start (grid slope 0 to 7 x state 0, 1, 2, `0x2B`: only (3, 0) and (3, 1) succeed), the exit (the 12 lines of state and force; the slope not tested), the overlap bounds of X, Y, Z (free at -101, blocked from -100 to `hw`, free at `hw + 1`), the filters (status 2 and 3, `+0x20`, `+0x28`, Flags `0x80`, `AnimFlags & 0x80`), the loop bounds, the driver, the wrapper, the cancel, the dispatcher | `cape_units.py out` (37 s) | `cape_units.stdout.txt` identical on two runs and to the filed one |
| the speeds (walk 49152 per tick, dash 110592, with the boots #26 to #28 the double; the bit `0x08` halves the target without boots) | `cape_speed.py`, `cape_speed2.py`, `cape_extra.py` (5 s, 6 s, 7 s) | identical to the filed outputs |
| the terrains F1 to F4 with the cape and without (stops at x = 229.00, 157.00, 157.00, 157.00; without the cape 582.62, 432.70 (off the ledge), 157.00, 655.75) | `cape_terrain.py out` (37 s) | the 8 traces and the stdout identical on two runs and to the filed ones |
| the critic's own checks (14 cases of the wall test `0x80037488`, the overlap, the pilot, the units) | `python -B -I my_wall.py` etc. from a copy of `critic/oracle/` | the four stdout identical on two runs (`critic-replay/manifest_run1.txt`, `manifest_run2.txt`) |

The extra keys (`oracle-extra/cape_t0_extra.py`, run twice, 82 files, `replay/run1/out_extra.stdout.txt`, identical on the two runs):

- **X1 the mixed corner** (a sand corner against deep water at the same level; the hero at (100, 100), the corners on the cells (3,5) (4,5) (3,6) (4,6)). Variant A: three sand corners and one deep (the cell (4, 6)); B: one sand corner and three deep
  (the cell (3, 5) only). The Circle at tick 1 succeeds in both (the slope reads 3, the minimum of the four corners; the state `0x20` from the tick 1, the sound 15, the item `0x20`, the state `0x22` from the tick 73). Then the hero does not move
  in any of the four directions (the cape: a deep corner is not sand; without the cape: the wall of the deep water without boots): every run ends at (100.00, 100.00).
- **X2 the sound 11 of each cycle of `0x23`** (the cape on a wide sand field, the hero walks right after the plunge, 380 ticks): the sound 11 at the ticks 74, 106, 138, 170, 202, 234, 266, 298, 330, 362 (every 32), nothing else but the 15 at tick 1 and the 0 at tick 73.
- **X3 the two stairs of the map 402.** They are the two **sand** cells (5, 10) and (6, 10) (height 3, slope byte 5), the only non-flat sand cells of the map; under them the cells (5, 11) and (6, 11) (height 2, slope byte 5, walkability 0, not sand) lead to the hall of the row 12
  (sand, height 1). The real cells of the map as the field: the cape from the room (rows 8 to 10, height 3) walking down at x = 144 or 156 stops at y = 153.00 (tick 89), before the first stair cell (without the cape the hero walks down to y = 312); from the hall (row 12) walking up it stops
  at y = 199.00 (tick 85), before the cell (5, 11) (without the cape it climbs onto the room, z = 3 cells). The critic's reading of the `gp 70` cells (11, 22) and (11, 23) (flat, slope byte 4) is the corridor: the cape crosses them both ways like the column beside them (control).
- **X4 the diagonals** against F1 and F2 (cape on and off, 300 ticks at the cape's slow walk): F1 right+down ends at (220.03, 168.00), right+up at (220.00, 55.00); F2 right+down at (157.00, 180.07), right+up at (157.00, 19.93) (x pinned at the border of the lower sand, y growing).
- **X5 the partial step down** F2' (sand everywhere, height 1 for the columns <= 6 or the rows <= 6, height 0 in the south-east block): the cape walks east from (100, 108), the leading corners straddle the rows 6 and 7: the hero slides north to y = 104.00 and goes on east
  (x = 264.25 at tick 300); without the cape it walks straight at y = 108.

## 4. (d) The probes of the DLL

Predictions: `predictions.md` (written and filed BEFORE the first run of any probe, with one amendment on the X4 keys, also before). Bench: `probes/H2T0ProbeTests.cs.txt`: a hero rig (`JumpHeroRig`, the real `World`, the real `CharacterControllerComponent` with the settings of the hero export, free pad, the mask
`0x41` of the real hero) on `FlatCells` painted as the oracle's fields; the cape is not ported, so the probes pose `ItemInUse = 0x20` and replace the driver of the item by the seam `ItemDriverForTests` (answer 0). A throwaway wiring (`probes/temp-wiring.patch.txt`, 32 added lines, reverted after the
runs) stands for T2's production code: the pseudo-bit `SandCapeWallMaskBit = 0x20000`, the rule in `CellsCollisionField.TrySampleGround`, the bit posed by `RefreshHeroWalkabilityMask` from `ItemInUse == 0x20`, kept by `ResyncControllerFromFlags`, and `BlockedCorners` sampling at the foot. The rows are in `probes/out/` (those of the last run of the file). Command: `H2_OUT=<dir> dotnet test Alundra.Tests -c Release --no-build -p:CustomAfterMicrosoftCommonTargets=<skipcopy> --filter FullyQualifiedName~H2T0ProbeTests --blame-hang-timeout 60s` (10 tests, 10 passed in 0.3 s).

| Probe | Result |
|---|---|
| P0 the free bit | **`0x20000`**. The bits in use of the mask are `0x01` and `0x1000` (the flags), `0x40` (base) and `0x10000` (deep water); the tile word has 16 bits (walkability | ground property << 8); the engine reads the mask only through `TrySampleGround` (`CharacterControllerComponent.cs` lines 1346 and 1584). `check_names.py --rules` with `Alundra/Hero/SandCape.cs` (`internal static class SandCape`) and `Alundra.Tests/Hero/SandCapeTests.cs` put in the tree for the check and removed after: 0 finding, 1 warning (the old `TextBoxGpu.cs` one), as before (236 -> 237 DLL files, 635 -> 636 test files). A constant is no finding (the checker looks at files and top-level types). |
| P1 the terrain rule by the field | **holds, exactly**: with the bit the hero stops at **x = 229.000 on F1, 157.000 on F2, F3 and F4** (the oracle's stops, to the raw unit), the height kept (F2: z = 16); without the cape it walks out (680.125 on F1, 481.445 on F2 off the ledge, 753.250 on F4) and F3 stops at 157.000 too (the step up is above the step height), as the oracle. The rule needs the foot: the engine samples at `foot + StepHeight` and the field is told the step height of the hero by the refresh (a field member); the level test is `|ground height - (Z - step height)| < 0.01`. No engine change. |
| P1b the mixed corner | **holds**: `Slope_18c` reads 3 in both variants (the cape could start), the hero does not move in any of the four directions with the bit (`last_move_tick` 1) and does not move without it either (the i2a wall of the deep water, no boots), as the oracle's X1. |
| P2 the level condition in `BlockedCorners` | **holds, with one prediction wrong in its detail.** `BlockedCorners` with the bit and the foot: F1 at x = 229, (+1 px, 0) = 10 (the two east corners, bits 1 and 3); F2 at x = 157: 10 with the condition, **0 without it**; the partial step down F2' at (157, 108): 8 (the south-east corner only) with it, 0 without. The diagonal walk (right+down, right+up) ends against the east border as the oracle: F1 at x = 229.000, y = 168.000 (the south border of the patch, 176 - 8) or 55.000; F2 at x = 157.000 with y growing. **The control without the condition did not differ on the straight F2 diagonal** (my prediction said it would): the mover's own field rule blocks the step and `BlockedCorners` only feeds the slide and `ForceAdjusted`. The discriminating scenario is F2' (the oracle's X5): with the condition the cape slides north (`SlideCount` 8, y = 104.000, x goes on to 333.7 in 200 ticks); without it the hero is stopped at (157.000, 108.000) with `ForceAdjusted` = 1 and no slide. T2's tests of the diagonal use F1, F2 (the corners) and F2' (the slide). |
| P3 the means to move the hero during the tick of a lock | **holds, the means is the force left by the walk**: the hero walks to the border (x = 229.000, `ForceX` 79 872) with the cape, the control is locked, one tick: `MovePlayer`'s locked branch cancels the item (`ItemInUse` 0), the refresh drops the bit, `TickPlayer` moves the hero on its leftover force: x = **230.219** at the tick of the lock (the bit follows `ItemInUse` at the same tick). The control (the refresh moved after `TickPlayer`, `ProbeLateRefresh`): x = **229.000** at that tick, 230.219 at the next - the late bit holds the hero for one tick. T2's test and mutant of the site are thus expressible without a special means. |
| P4 the bit is the hero's | **holds**: the mask of the hero is `0x30041` before and after `ResyncControllerFromFlags` (the bit is kept); an NPC with a controller on the same sand has the mask `0x40` (no bit), its `BlockedCorners` over a non-sand cell is 0 (free) and over the sand 0, while the hero over non-sand cells has 15. |
| P5 the clock of the animations | **holds**: with the entries `0x20` (acceleration byte `0xD0`, 72 ticks, then `0x22`), `0x21` (72, then 0), `0x22` (`0xD4`, loop), `0x23` (`0xD1`, 32 per cycle chained to itself, sound 11), `0x24` (16, then `0x22`): `0x20` from the tick 1 to 72 and `0x22` from the tick 73 (the sound 15 at the tick 1); `0x23` sound 11 at the ticks 1, 33, 65, 97, 129 (every 32); `0x24` for 16 ticks (the sound 17 at the first) then `0x22` at the 17th; `0x21` for 72 ticks (the sound 15) then 0 at the 73rd. The oracle's C1 to C5 numbers. |
| P6 the traversal of an entity | **holds**: the hero whose animation set carries `0xD1` (bit `0x80`) walks through a collidable wall entity at x = 250 (ends at x = 346.250, `XCollisionEntity` null); with the byte `0x01` it is stopped at x = 229.000 (`XCollisionEntity` set). The subject gate refuses the hero (`AnimFlags & 0x80`) and the kinetic ghost body of the entity does not stop the controller's sweep: no engine change. |
| P7 O-G3-2 at the first tick | **holds**: in a frame of three ticks after the switch to `0x20` is requested, inside the tick (the driver hook runs in `MovePlayer`, before the clock): tick 1 `HitAnimByte` 0 and `AnimFlags` 0; ticks 2 and 3 `HitAnimByte` = **`0xD0`**, `AnimFlags` = **0**; at the end of the frame `AnimFlags` = `0xD0`. One tick per frame hides it (both `0xD0` at the end of the tick). The hit pass and the loop of the exit must read `HitAnimByte`, not `AnimFlags` (O-G3-2 stays the separate slice's). |
| P8 O-H2-1 | **confirmed, pre-existing, outside the cape**: `ApplyGravitySettingsToController` sets `Settings.Gravity` and `Settings.MaxFallSpeed` to 0 for any entity with a controller; on the hero (1250 and 800 in the rig) `ResyncControllerFromFlags` makes both 0 (the opcodes `0x16`/`0x17`, `0x62`/`0x63` aimed at the hero). The refresh of the mask writes only the mask (guarded by i2a's test (r6)); the cape never calls the resync for its own bit. Recorded as O-H2-1 for the plan, no fix here. |

## 5. (e) The cells of the presets

`preset/check_presets.py` (output `preset/check_presets.txt`), on `data-extracted/data/map_N.json`: the 3x3 cells around the preset cell are all sand (ground property bits 1 to 3 = 3, walkability `0x18`), flat (slope byte 4) and at the height of the preset, without a current (the Flags word without the bits
`0x40000`/`0x80000`): map 402 (9, 16, 1), map 450 (20, 46, 2), map 19 (44, 40, 2), map 26 (7, 34, 1), map 406 (12, 10, 1): all five. Control: the (46, 30, 2) of the reading is on the cells of slope byte 84 (a current word `0x2540618`), as the critic said. The centre cells of the maps 450 and 26 have the ground
property 22 (word `0x1618`, bit `0x1000`): the real hero's mask is `0x41` (`PrefabArcSupportTests`), without `0x1000`, so they are walkable. Names proposed: `cape-m402`, `cape-m450`, `cape-m19`, `cape-m26`, `cape-m406` (the item `0x20` on the Circle, `ItemCounts` 2 x `0x20` + 1).

## 6. (f) The predicted list of the moved tests, recounted at the starting HEAD

1. `HeroItemUseTests.A4_TheStubOfAnItemAnotherSliceCarries_StartsNothing_PlaysNoSound_AndJournalsTheCall_TheSeamedStartDoesPutTheItemInUse`: takes the cape `0x20` as its stub (`Cape` constant, `"start 0x20"`); once the cape is wired it takes another stub (`0x1F`, `0x2D`, `0x2E` or `0x32`).
2. `HeroItemUseTests.A6_AStateThatIsNotInTheTableOfTheStatesWithoutHandler_DoesNotCancelTheItem_OnTheGroundAndInTheDeepWater`, the row `InlineData(0x20u)` (h0a (a6): the state `0x20` becomes a state the DLL carries); the row takes another unported state (D-H2-8). To verify at T2 whether it stays green with a handler: it moves with the example anyway.
3. `PlayerManagerTests.MovePlayer_AirStillOnTheGround_GoesBackToMoving_AnUnportedAnimationIsLeftUnchanged`: the `TargetAnimationId = 0x20` "not one of the ported cases" becomes another unported id (D-H2-8).
4. `InstantItemsProductionTests.P7_TheEntriesOfTheOtherSlices_StayTheirs_TheStubsAreStillSilent`, the row `InlineData(0x20u, true)` (the stub of h1's list becomes `false`, the cape is wired).
5. `TestSavesTests.TheThirtySixPresets_AreListed_InTheOrderOfTheTable` (and its `AllPresetNames` array, the table of the order): 36 presets become 41 with the five of (e); the Fact is renamed (`TheFortyOnePresets_...`). The theories over `EveryPresetName` gain five rows each (not moved).

Not moved (checked): `HeroItemUseTests.A3_EveryItemOfTheTable...` (it installs the seams), `HeroSwimTablesTests` (the five states stay `Float` in deep water), `FlailBounceTests.TheWalkStates_CallTheWalkStepStub...` rows `0x23`, `0x24` (the effects dispatcher is untouched; the step dust is E20.e2), `PrefabArcSupportTests` line 127 (`0x41 | DeepWaterWallMaskBit`: no cape bit without the item), `TomeStartTests.T1` row `0x23` (the bomb item).

## 7. The line numbers of the plan, read by symbol at the HEAD

`PlayerManager.Tick` (line 2412, the head call of `RefreshHeroWalkabilityMask` at 2414, was 2366-2370), `PlayerManager.RefreshHeroWalkabilityMask` (2425), the adoption call in `WorldProxy` (2295, was 2272), `EntityScriptProxy.ResyncControllerFromFlags` (716-717, was 693-694), `ScriptedMotion.BlockedCorners` (983),
`CellsCollisionField.TrySampleGround` (the wall of the deep water at 192-193), `PlayerManager.StartItem`, `UpdateItemUseDriver`, `CancelItemMode` (the three switches with the branches of the bomb, the tomes, the instant items and, in `StartItem`, the five items of h1).

## 8. The stop test

h0a, i2a, h1 and the tomes done; the terrain rule is expressible by the field (the foot through the step height the refresh gives the field); the level condition is expressible in `BlockedCorners`; the means to move the hero in the tick of a lock exists (the leftover force); the bit
survives the resync and is the hero's alone; the clock numbers match; the traversal of an entity needs no sweep change; no scenario of the oracle diverges (P1: to the raw unit); no test outside the predicted list moves (nothing in `Alundra/` or `Alundra.Tests/` changed); no test loops; no need to touch the engine. **No stop.**

## 9. Files

`predictions.md` (before the probes); `replay/` (the manifests of the two runs, the text traces and logs of the first); `critic-replay/`; `oracle-extra/cape_t0_extra.py`; `probes/` (`H2T0ProbeTests.cs.txt`, `temp-wiring.patch.txt`, `out/` the rows); `preset/`; `suite/` (`part.sh`, `release.summary`, the seven logs); `SHA1SUMS`.
