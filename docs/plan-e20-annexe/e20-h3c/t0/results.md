# E20.h3c T0 - results (annex, no code)

Run at the starting HEAD `8193af3cf3236696b760f47d779db96f7ff4c07b` (branch `chantier/theme2-attaques-objets`, 2026-10-31). Plan: `docs/plan-e20-heros.md` section 1.30.4a (revision 1, READY), with D-H3C-1 to D-H3C-6, D-E20-88, D-E20-90. Binary `ALUN_CD.EXE` (France), SHA-1 `a705f8dab665645af5dfaf8fb348c7926b5caa58`
(checked by the scripts), read at `D:\development\repo\Alundra Remake\Alundra (France)\Alundra (France)_extracted\ALUN_CD.EXE`. Python 3.14.2.
Nothing under `Alundra/`, `Alundra.Tests/`, `CasaEngineMonogame/`, `alundra-datas-analyser/`, `alundra-project/`, `data-extracted/` is changed by this commit: the throwaway probe test and the two throwaway wirings were applied for the runs and removed (`git status` clean for `Alundra/` and `Alundra.Tests/`);
they are filed as `probes/H3cT0ProbeTests.cs.txt`, `probes/temp-wiring.patch.txt` and `probes/temp-wiring-functional.patch.txt`, never committed as code. The line numbers of the plan date from 2026-10-27; the symbols were re-read at the HEAD.

## 0. Verdict: DONE, no stop of the plan reached

- (a) the starting HEAD builds in Release (copy neutralised) and the whole suite is green: **9 152 tests, 0 failure, 0 skipped** (section 1).
- (b) the reading and its critique are deposited to `docs/plan-e20-annexe/e20-h3cd-disc/` (section 2).
- (c) the vectors and the keys replay identically from copies; the new keys are produced and filed in `keys/`; two executions from two copies give **the same manifest** (22 files, `diff` empty) (section 3).
- (d) the four probes of the DLL hold; the prediction file was written first (SHA-1 `1974283cfaad1b0c91c14b53f54b9db895ee6229`, 2026-10-31 01:57, before the first probe was written or run); one probe result changes the plan's T3: the mutant "`ResyncControllerFromFlags` omitted" is equivalent (section 4).
- (e) the list of the existing tests that move, recounted by execution: **the plan's five sums are seven** (two more tests hold the count 31 as a literal), the list of presets, and two tests that reach the item `0x1F` without a seam and move (section 5).

## 1. (a) The starting HEAD and the suite

`git rev-parse HEAD` = `8193af3cf3236696b760f47d779db96f7ff4c07b`; build in Release with the neutralised copy (`-p:CustomAfterMicrosoftCommonTargets=.../skipcopy.targets`), `--blame-hang-timeout 60s`, seven disjoint partitions (`suite/part.sh`, from `e20-h4e1/t2/suite/part.sh`, `--no-build`):
635, 332, 598, 1 922, 925, 2 285, 2 455 = **9 152 tests, 0 failure, 0 skipped** (`suite/release.summary`, the seven logs `suite/part?.Release.txt`). That is the 9 152 of the end of E20.e2 (ADR-0117).
The suites rewrote the four `docs/hero-trace-389-*.txt` with CR line ends: `git diff --ignore-cr-at-eol --quiet -- docs/` true, restored by `git checkout`, never indexed. The Debug suite is T2's.

## 2. (b) The deposit

`../../e20-h3cd-disc/`: `report-main.md` (the reading of 2026-10-27, HEAD `539d4cf4`), `critic-main.md` (its critique, which prevails where it differs), `reader/` and `critic/` (the outputs, the censuses and listings of both, `L.py` and `bx.py`, and `scripts/`: the scripts each of them wrote that
the oracle of `../e20-h3/` does not already hold: 4 of the reading, 7 of the critique; every other file of their `run/`, `critic_run/`, `annex_run/`, `tools/` is byte for byte a file of `../e20-h3/bin/run`, `../e20-h3/critic/run` or `../e20-h3/bin/tools` and is not deposited; no `__pycache__`), `README.md`, `SHA1SUMS`.

## 3. (c) The vectors and the keys, replayed from copies

The oracle is the one of `../e20-h3/` (`bin/run`, `critic/run`, `bin/tools`, copied twice to two folders, the 4 + 3 scripts of the deposit added): `python -B -I L.py <folder> <script> ...`, the whole run is `replay/replay.sh <folder>` (the commands are in it). The outputs of the first run are in `replay/run1/out/`, the comparison with the files already deposited by h3 is `replay/compare.txt`.

| What | Result |
|---|---|
| `beans_basic`, `beans_hurt`, `beans_water`, `beans_carry_long`, `beans_throw_4dirs` (`sc_beans.py`, `sc_throw.py 0x1F`) | byte-identical to `e20-h3/bin/results/scenarios/beans_*.txt` |
| `beans_nopot`, `cancels_beans_death` (`scen_beans.py`, `scen_cancels.py death 0x1f 60`) | byte-identical to `e20-h3/critic/results/` |
| `beans_pot` (`my_beans_pot_replay.py`: the real pot of the map 12, record 153, at x 134.5) | identical to `e20-h3/critic/results/beans_pot.txt` but the first line (the label) |
| `goldens_critic.json` (`my_goldens.py 25 20261018`, regenerated from the real code) | byte-identical to the deposited file (300 vectors, 25 per function, the five of the plan among them: `start_beans`, `drv_beans`, `cancel_beans`, C73, E21) |
| the same file replayed from an empty memory through the critic's models (`my_goldcheck2.py`) | 300 vectors, 0 difference, 0 read of an unlisted word |
| random vectors, the real code against the critic's models (`my_diff.py 6000 20261027 start_beans drv_beans cancel_beans C73 E21`) | 6 000 each, 0 mismatch, coverage 63/63, 23/23, 34/34, 27/27, 43/43 instructions |
| random vectors against the reading's models (`h3_vec.py 3000 100 ...`) | 3 000, seed 100, 0 mismatch |
| **new** `cancels_beans_lock20` (`scen_cancels.py lock20 0x1f 60`) | at the tick 61 the hero's link is 0 and the item 0, the bean is in the status 4, `effect_3BDD8 [0, 8, 0, 6553600, 6553600, 2097153]` (the effect 8 at the bean's x 100 and y 100, z 32 px + 1 raw), the hero's animation still 12; the slot is free at 62 (sound at 62) |
| **new** `cancels_beans_exitcell` (`... exitcell 0x1f 60`) | the same effect 8 at the tick 61, the hero's animation 0 at 61, the sound at 61, the slot free at 62 |
| **new** `water_thrown_bomb_and_beans` (`scen_water.py`, the bomb 0x23 then the beans 0x1F thrown at the tick 42 into cells of the slope 4) | the beans: in the air from t60, at t65 the status 4 at (134.5, z 0) and `effect_3BE74 [0, 6]` (**the effect 6**, the splash, not the 8), the slot free at t66; the bomb is identical |
| **new** `p2_row16`, `p2_row17`, `p2_row16_nopot`, `p2_row17_nopot` (`oracle/h3c_p2.py`, section 4 P2) | section 4 |

Two executions, from two copies (`replay/run1`, `replay/run2`), give the same manifest: `replay/manifest_run1.txt` and `manifest_run2.txt` (SHA-1 of every output, 22 files, `replay/manifest.py`), **`diff` empty**. (The time printed by `my_diff.py` is stripped by `replay.sh`; the first runs of `replay.sh` before its P2 lines and its time strip were redone with the final script.)
The keys of `(w3b)`, `(w7)` are therefore: `keys/water_thrown_bomb_and_beans.txt` (the 0x1F half), `keys/cancels_beans_lock20.txt`, `keys/cancels_beans_exitcell.txt` and, deposited by h3, `e20-h3/critic/results/cancels_beans_death.txt`.

## 4. (d) The probes of the DLL

Predictions: `predictions.md`, written before any probe of the DLL was written. Bench: `probes/H3cT0ProbeTests.cs.txt` (13 cases, 13 passed in 10 s), run with `H3C_OUT=<dir> dotnet test -c Release --no-build -p:CustomAfterMicrosoftCommonTargets=<skipcopy> --filter FullyQualifiedName~H3cT0ProbeTests --blame-hang-timeout 60s`.
It is built on `ArcRun` (the real world of the map 14 emptied of its entities, a flat synthetic field, the real hero and prefabs, the native handlers on), a throwaway start/driver of the beans through the seams `PlayerManager.ItemStartForTests` / `ItemDriverForTests` (the refusals of `0x80034224`, the birth by `SpawnEntityBySpriteIndex(hero, false, 1, ...)`,
`JoinsBirthTick = false`, `PutInHands`, `PushLogicalPositionToRoot(keepSubPixel: true)`) and a throwaway (C, 73) registered on `Arc.Runner.NativeSprites` for the sprite type 1 (what the binary does at the throw, then the status 3 when free and on the ground; no E21). The rows are in `probes/out/`.

| Probe | Prediction | Result |
|---|---|---|
| P1a (critic A7) a bean born in the pad pass of the tick T with its feet on the top of the pot | the support is the pot at the end of T | **holds**: `p1a.txt` t002 (the birth) `riding=POT` already at the end of the tick of the birth, and at every following tick; the bean's Z is `top + 1` raw as the exact test needs |
| P1b a bean born 10 px above the pot, falling | landing in the physics pass of L, support null at the end of L, the pot at L+1 | **holds**: `p1b.txt` ground 1 and `riding=null` at t008, `riding=POT` at t009 (the oracle: `gr=1`, `sup=0` at t070; `sup` = the pot at t071) |
| P2 the beans thrown north from the tile (11, 16) and (11, 17) of the map 144 | the DLL equals the oracle to the pixel and the tick | **holds**, below |
| P3 the Start menu while the beans are held | refused at 2, 100, 243, 244, 500; opens without the beans | **holds**: `p3.txt`, `menuActive=False` with `itemInUse=1F` at all five ticks, `menuActive=True` in the control (no Circle) |
| P4 what `ResyncControllerFromFlags` changes | nothing: the mutant is equivalent | **holds**: `p4.txt`, `Gravity=0`, `MaxFallSpeed=0`, `WalkabilityMask=0x40` at the birth, after the C73 write of the flags (`0x332390`) with and without the call, after the E21 write (`0x3323C0`) with and without the call; `WalkabilityMaskFor(0x332380)` = `BaseWalkabilityMask` = `0x40` |

**P2 in numbers** (oracle `oracle/h3c_p2.py`: the real pot of the record 153 of the map 144 installed by `bank.install` and born by the real `SpawnWarpEntity` on the map page at the pixel centre of the tile (11, 15), (276, 248), z 16; a flat field of the level 1; the hero poked to face up, at the pixel centre of his tile, z 16; Circle at the tick 4, Square at the tick 50;
DLL `H3cT0ProbeTests.P2_*`: the same, the pot born by `SpawnEntityBySpriteIndex(null, true, 153, ...)`; the limit of both: the field is synthetic and flat, not the cells of the map 144 (the critique checked that (11, 16) and (11, 17) are at the level 1 without obstruction)):

| Start | Pot | Oracle: landing (y, z, tick, support) | DLL: landing (y, z, tick, support) |
|---|---|---|---|
| tile (11, 16), hero y 264 | real | y 243.00, z 32, t070, the pot at t071 (wakes at t072, sound 31, the effect 14 every 4 ticks) | y 243.0000, z 32, t070, `riding=POT` at t071 |
| tile (11, 17), hero y 280 | real | y 259.00, z 32, t070, the pot at t071 (wakes at t072) | y 259.0000, z 32, t070, `riding=POT` at t071 |
| tile (11, 16) | none | y 241.00, z 16, t072, status 3 at t073, effect 8 at t075 | y 241.0000, z 16, t072 |
| tile (11, 17) | none | y 257.00, z 16, t072 | y 257.0000, z 16, t072 |

Both tiles of D-H3C-6 put the bean on the pot (the overlap of its box with the pot's footprint is 4 px from (11, 17)): the throw lands 21 px north of the hero on the pot (23 px on flat ground) and the pot wakes in both. The DLL probe has no E21 and the bean never leaves the flight animation 2, so it keeps sliding 1 px per tick after its landing; the oracle's
bean stops (E21 asks the animation 1). That is the throwaway's gap, not a finding on the DLL; (w1) and (w6) of T1 compare the whole key.
A save carries no direction (always south): to throw north from (11, 16) the player presses Up (the pot is a wall 8 px away: the hero may first walk up to it, and the landing then follows his y: the pot's footprint is y 240 to 256), which the recipe of the preset must say; that walked case is not a key.

## 5. (e) The inventory by execution and the predicted list

Two throwaway wirings (`probes/temp-wiring.patch.txt`, `temp-wiring-functional.patch.txt`, reverted), the first: (C, 73) and (E, 21) registered for the type 1 with empty handlers (+2 keys), the preset `haricots-m144` added to `TestSaves.Presets`, and a log of every reach of the item `0x1F` at the three sites of `PlayerManager` when no seam is
installed; the whole suite in the seven partitions (`inventory/part?.Release.txt`): **8 failures of 9 152** (`inventory/failures.txt`). The second adds a functional start and driver; the two partitions with a reach are re-run (`inventory/func-part4.Release.txt`, `func-part5.Release.txt`): 2 failures. The predicted list, recounted at the HEAD:

| Existing test | What moves in the phase B | Plan's list |
|---|---|---|
| `NativeSpriteRegistryTests.ProductionRunner_RegistryHoldsTheHandlers...` | the sum gains `+ BeansAi.Keys.Count` | yes |
| `LiftableAiRegistrationTests.R1_...` | the same | yes |
| `BallFlamesTests.M3_...` | the same | yes |
| `ChargedArrowAiTests.C2_...` | the same | yes |
| `WaveSwordLifeTests.V3_...` | the same | yes |
| **`WindTome1ProductionTests.P5_TheInvariants_TheRegistryOfProductionHoldsTheSame31Keys_...`** | the literal 31 keys becomes 33 | **no: a sixth** |
| **`WindTome1AiTests.E1_NoKeyIsAddedToTheRegistryOfProduction_TheCountIsTheOneOfTheStartingHead`** | the literal 31 becomes 33 | **no: a seventh** |
| `TestSavesTests.TheFortyTwoPresets_AreListed_InTheOrderOfTheTable` | the list `AllPresetNames` and the name (42 presets before, 43 after); the three Theories fed by `EveryPresetName` (`ABuiltPreset_IsAcceptedByTheRealRules`, `TwoConstructions_AreEqual_ByteForByte`, `TheSlotOfAPreset_IsTestDashItsName_AndFollowsTheSlotNameRule`) gain one case each when the name is added to the list (they do not fail by themselves) | yes |
| `HeroItemUseTests.A4_TheStubOfAnItemAnotherSliceCarries_...` | passes through `StartItem` with `0x1F` without a seam: the stub journal `start 0x1F` and the "starts nothing" are the stub's; with the real start the item is put in use | **no** (T0 (e) names it, as the proof of removal asks) |
| `InstantItemsProductionTests.P7_TheEntriesOfTheOtherSlices_StayTheirs_TheStubsAreStillSilent`, the case `(item: 31, isStub: True)` | the same: `isStub` becomes false for `0x1F` (the stubs `0x2D`, `0x2E`, `0x32` stay) | **no** |
| `HeroStepEffectsTests.M1_TheDustAndTheStepSounds_AreTheOracle_OnEveryKey` | reaches the start of `0x1F` (a hero of `RunMontage` with the beans equipped) and **does not move** under a functional start | not a mover |

No test reaches the driver or the cancel with `0x1F` without a seam. The removal proof of T2 is therefore: removing the three branches `0x1F` turns red (p1) and the two tests `HeroItemUseTests.A4` and `InstantItemsProductionTests.P7[item: 31]` once rewritten for the beans; removing the registry entry turns red (p1), (p2) and the **seven**
registry tests above, nothing else.

## 6. What the plan must take from T0

1. **Seven registry pins, not five**: add `WindTome1ProductionTests.P5` and `WindTome1AiTests.E1` (literal counts) to the tests rewritten by derivation in T2 and to the registry removal proof (T2); the "five sums" statement of the task stays true of the sums.
2. **The Resync mutant is equivalent** (P4): for the beans the controller's gravity and fall speed are 0 from the spawn and the mask reads only ClassA/ClassB, which neither C73 nor E21 touches. The call is kept (D-H3C-3, the other native handlers do the same) but no test can kill its omission; T3 replaces it by a killed mutant, for example E21
   comparing the support by the proxy instead of by the logic entity `LogicContextEntity` ((c5) with a pot whose proxy differs from its logic entity, and (w6)), or E21 writing the flags without the `& ~0x30` ((c5), the flags being read).
3. **(w3b) is the effect 6**: the bean thrown into the deep water dies at its landing with the splash (the effect 6) and no effect 8 (`keys/water_thrown_bomb_and_beans.txt`); (w3) (carried) is the effect 8 of the cancel (`beans_water`); (w7) lock and exit cell: the effect 8 at the tick 61 (`keys/cancels_beans_lock20.txt`, `cancels_beans_exitcell.txt`), the hero's animation stays 12 at the lock (the carry) and is 0 at the exit cell.
4. **D-H3C-6 holds on the oracle and the DLL**: both (11, 16) and (11, 17) put the thrown bean on the pot; the preset may take (11, 16) as planned. The recipe must say the hero is first turned north (the pad is the only way: a save carries no direction).
5. **P1**: the support of a bean is computed at the lists step of its own birth tick when it is born before the lists step (as the interface does) and at L+1 after a landing (the oracle's order); (w6) needs no change of the order of the passes.
6. **The Start menu** (P3): no change in the DLL; (w5) needs only the throwaway-free run.
