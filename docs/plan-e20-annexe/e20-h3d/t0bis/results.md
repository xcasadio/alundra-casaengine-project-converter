# E20.h3d T0 bis - results (annex, no code): every probe holds

Run at the starting HEAD `10a2156dd80481093173fd4d90cbab5518ccabd3` (branch `chantier/theme2-attaques-objets`, 2026-11-02). Plan: `docs/plan-e20-heros.md` section 1.30.4b, revisions 1.2 to 1.4 (T0 bis), D-H3D-1 to D-H3D-5, D-E20-100, D-E20-105, D-E20-106. Binary `ALUN_CD.EXE` (France), read by the oracle of `../../e20-h3/`.
Nothing under `Alundra/` or `Alundra.Tests/` is committed: the throwaway probe classes and the throwaway `MagicPotAi` were put in the tree for the runs and removed (`git status` shows nothing under `Alundra/` or `Alundra.Tests/`; `git diff` empty after the cancellation); they are filed as `probes/*.cs.txt`. Predictions: `predictions.md`, written after the starting suite and before the first run of the oracle copy and before any probe existed, never amended.

## 0. Verdict

All the probes the plan names hold on the real pot of the map 144 marked before its first tick: P1 to P7 as predicted, the key of (w6) made twice at the same manifest and equal to the seeded key, P6 (the pot of the record 3 of the map 356) at `PosZ` 192.0, and the list predicted by execution recounted: **seven existing tests move, the seven pins of the registry, and no other** (9 745 pass, 7 fail with the throwaway full wiring of `MagicPotAi`; the arcs of the maps 14 and 15, the arcs of h3e1 and h3e2 and every test of h3c that observes a pot stay green). No stop.

## 1. The starting HEAD and the suite (Release, copy neutralised)

`dotnet build -c Release --no-incremental -p:CustomAfterMicrosoftCommonTargets=.../skipcopy.targets`, then eight disjoint partitions as `../e20-h4f2/t3/suite/part.sh` (`suite/part.sh` here), `--blame-hang-timeout 60s`, in the foreground: 643, 332, 1 064, 75, 1 923, 923, 2 329, 2 463 = **9 752 tests, 0 failure, 0 skipped** (`suite/Release.summary`, the logs `suite/part*.Release.txt`). The suites rewrote the four `docs/hero-trace-389-*.txt` with CR line ends (`git diff --ignore-cr-at-eol --quiet -- docs/` true); restored by `git checkout`, never indexed. The Debug suite is not run (no code).

## 2. (a0) The key of (w6)

- Bench: a copy of the oracle built by `../../e20-h3e/h3e0b/t0/scripts/mkrd.sh` from the committed annex, SEEDED by D-H3E0B-2 (`patch_spell.py` on both `spellworld.py` of the copy, `run/` and `crun/`); two copies (`rd1`, `rd2`).
- **Validation of the bench**: the UNMODIFIED `../t0/oracle/h3d_m144.py 100 106 170 25 260` on the seeded copy gives `../../e20-h3e/h3e0b/keys/h3d/m144_wake_hold25.txt` byte for byte (CR ignored): `replay/m144_wake_hold25_seeded_bench_validation.txt`.
- `oracle/h3d_m144_full.py` (a copy without the filter `t >= 95` and without the print at the sole change; the only changed lines are the docstring and `if True:`), arguments `100 106 170 25 240`: 240 tick lines, t1 to t240, one per tick. Two executions on the two copies, the same SHA-1 `819e1793ee05840e666595124fa532f68ec2611e` (`replay/manifest.txt`). Filed as **`../keys/m144_full_hold25.txt`**.
- `oracle/filter_full.py`: its lines from the t100 to the t240, reduced to the lines where the state (hero, pot, sounds; the `hold` column excluded) changes against the previous tick, are 89 lines (header comprised) and **EQUAL** to `m144_wake_hold25.txt` of `h3e0b/keys/h3d/` (`replay/filter_full_check.txt`). As predicted.
- The entries are the ones of the plan: hero at the pixel (276, 280), z 16, `hero_dir` 0x10, Circle t4, Square t50, Up t100 to t113, Cross t106, Cross t170, Up t170 to t195.

## 3. (a) P1 to P4 on the real pot of the map 144, marked before its first frame

Bench: `probes/H3dT0bisProbeTests.cs.txt` = `../t0/probes/H3dT0ProbeTests.cs.txt` with one change: the real-pot probe sets `pot.HasLogicalZ = true` right after the construction of the `ArcRun` and before the first frame (the pot is read first: `marked=False joins=False` before; `before the first frame` line of each output). Real map 144, `Arrival` on the cell of the preset, no synthetic field; nothing is registered for the pot. 15 cases (`R1` x3, `R2`, `R2m`, `R3` x3, `R4` x6, `R5`) all executed, rows in `probes/out/`.

| Probe | Prediction | Result |
|---|---|---|
| P1 chains | 22, 28, 18 ticks | **holds** (`out/r1.txt`): 1 gives 22 then 2; 3 gives 28 then 4; 5 gives 18 then 2 |
| P2 descent | 0.5 px per tick, 15.5 first, 8.0 at the 16th, 4.0 at the 24th, `IsOnGround` 0 before and 1 at the 24th, no move after | **holds** (`out/r2.txt`, pot alone; `out/r5.txt`, hero on it): z 15.5, 15.0, ..., 8.0 at t016, ..., 4.0 at t024 with `gnd` 1, 4.0 afterwards; every step 0.5, no snap; `ForceZ` -32768 kept. With the hero on it, the pot given its force at t50: 4.0 at t073, the 24th tick |
| P3 +9.0 | first step +9.0, then 8.5, 8.0 | **holds** (`out/r3_write62.txt`, `r3_write61.txt`): hero z 41.5 then 50.5 (+9.0), 59.0 (+8.5), 67.0 (+8.0), 74.5, ...; the control (no write) in `r3_control.txt` |
| P4 support | `RidingEntity` == the pot's logic entity from the tick after the landing, at every tick of the descent and the hold, `IsOnGround` 1 all along | **holds** on 8 files (`r4_j9` to `r4_j14`, `r5`, `r2m`): from the first `POTLOGIC` row to the last row of the file, zero row with another support or `gnd` != 1. The three-tick loss of the unmarked pot (`../t0/probes/out/r5.txt`) is gone. In `r5` the landing is t027, the first `POTLOGIC` row t028 |

## 4. (b) P5 - the bean of h3c on the marked pot

`probes/H3dT0bisBeansProbeTests.cs.txt`: `BeansProductionTests.P4` (production registry, real map 144, cell of the preset) with a row per frame, with the marker (`marked`) and without (`control`), both cases of the test (`upFrames` 0 and 1); the test's own assertions pass in the four runs. `probes/out/p5_chronology.txt` (script `oracle/p5_chronology.py`):

| case | L (bean `IsOnGround`) | support (pot's logic entity) | wake (`TargetAnimationId` 1) |
|---|---|---|---|
| upFrames 0, control and marked | frame 71 | 72 (L+1) | 73 (L+2) |
| upFrames 1, control and marked | frame 73 | 74 (L+1) | 75 (L+2) |

The rows of the marked and the control runs are identical (the marker column apart), the pot stays at z 16.0000 while asleep. **Holds**: the chronology of D-H3C-6 (L, L+1, L+2) is the same marked or not.

## 5. (c) P6 - the pot of the record 3 of the map 356

Arrival named in the predictions: map 356 (`Lake Shrine (roof)-356`, zone `Lake Shrine`), tile (6, 56), level 11 (`(6*24+12) << 16`, `(56*16+8) << 16`, `11 << 20`). `probes/H3dT0bisP6ProbeTests.cs.txt`, read after the construction, **zero frame run** (`out/p6.txt`): `pot record=3 x=156.0000 y=872.0000 z=192.0000 ModZ=786432 tile=(6, 54) marked=False joins=False flags=00006080`. **`PosZ` 192.0000** = the terrain of the cell (height 12, 12 x 16), `ModZ` 12 px, as the calculation of the revision 1.4 says (`Height` 22 gives 176, minus `ModZ` 12 gives 164, below the terrain 192, raised to the terrain by the creation floor of `EntitySpawnFactory.cs:808-819`). The pot is the only 0x199 entity listed by the run. No key, nothing else asserted; the jump from this pot has no key and stays with (w2) on the bench.

## 6. (d) P7 - the whole sequence against `keys/m144_full_hold25.txt`

`probes/H3dT0bisP7ProbeTests.cs.txt` + `probes/MagicPotAi.cs.txt` (the throwaway A20 and C74, registered in `NativeSpriteRegistry.CreateForProduction`): the real map 144, `Arrival` on the cell of the preset, **no frame before the t1** (`frames run 0`), `Give(0x1F)`, `SetItem(0x1F)`, `Hero.TargetDirection = 16` before the t1, the entries of the key (`Press` Circle at t4, Square at t50, Cross at t106 and t170; Up held t100 to t113 and t170 to t195). One row per tick in the key's columns. `oracle/cmp_p7.py` (`out/p7_vs_key.txt`), 240 ticks:

| column | ticks that differ |
|---|---|
| hero animation asked, x, y, z, ForceZ, ground flag, support (0 / pot) | **0** |
| pot animation asked, ForceZ | **0** |
| pot z, printed at 4 decimals | 3 (t179, t183, t185): 15.9063 / 15.9942 / 15.9986 in the key against 15.9062 / 15.9941 / 15.9985 |

The 3 ticks are the print, not the value: in raw 16.16 units (`oracle/h3d_m144_raw.py` for the key, `oracle/rawcmp.py`, `out/p7_raw_vs_key.txt`) the key is the DLL **plus 1 raw unit on all 240 ticks, for the hero and for the pot** (`{1: 240}` twice): the `-1` of Z of ADR-0026 (the key prints the binary's frame), the only tolerance the plan allows. At t179 the DLL pot is at 1042432 (15.90625 exactly, a tie that the print rounds down) and the key at 1042433. Nothing else differs: the landing on the pot at t123 (z 32.0), the support at t124, the descent from t125 (z 15.5) to t148 (4.0), the hold, the great jump at t170 (`ForceZ` 0x98000 taken again, +9.0), the apex 115.0, the landing on the ledge at t204 (z 64.0). The sounds and the effects are not compared in P7 (they are not among the columns the plan names for P7; the support is compared as zero / not zero, the key printing a pointer).

What this bench is and is not (the plan's lesson): the pot is the one the **load** of the map made (`marked=False joins=False` before the run), never marked by the test; the marker was posed by the throwaway A20 itself. **A20 runs in the first tick of the entity** (its status passes Loaded to Normal in the first frame), not in the constructor of `ArcRun`: after the construction and before the first frame the pot is unmarked with a rest word of 0, after the t1 it is marked with the rest 16 (`after t1` line of `out/p7.txt`). So in the production path the marker comes at the head of the pot's first tick, before its physics of that tick, and the whole key from the t1 is equal: nothing needs the marker earlier. For P1 to P4 the marker was set by hand before the first frame, as the plan says.

## 7. (e) The predicted list recounted by execution

Throwaway full wiring: `Alundra/Ai/Props/MagicPotAi.cs` (`probes/MagicPotAi.cs.txt`: A20 writes the rest into `Bytes[0..3]` and poses `HasLogicalZ`; C74 as the table of the plan, the spark by `EffectStage.CreateNow` at `PosZ + 1` with two draws only if the effect is obtained and the three forces; `Keys` = (A, 20), (C, 74); the spark's two multipliers are the bomb's, not the pot's, which `goldens_pot_extra.json` v1 would give and no probe reads) and `MagicPotAi.Register(registry)` in `CreateForProduction`; clean rebuild; the eight partitions (`suite_wired/`): **9 745 pass, 7 fail**, run twice (the second time with an instrument that logs the test name each time A20 loads a pot, `suite_wired/pot_loads_by_test.txt`, 559 loads): the same seven failures.

The seven (`suite_wired/failed.txt`), the seven pins, each short of `MagicPotAi.Keys.Count` = 2:
1. `Alundra.Tests.Ai.NativeSpriteRegistryTests.ProductionRunner_RegistryHoldsTheHandlersOfTheBeannoid...`
2. `Alundra.Tests.Ai.Objects.LiftableAiRegistrationTests.R1_TheKeyIsInTheSlotCOnly_...`
3. `Alundra.Tests.Ai.Projectiles.ChargedArrowAiTests.C2_TheProductionRegistry_...`
4. `Alundra.Tests.Ai.Projectiles.WaveSwordLifeTests.V3_TheProductionRegistryHoldsTheKeysOfItsClasses_...`
5. `Alundra.Tests.Ai.Projectiles.BallFlamesTests.M3_TheProductionRegistryHoldsC60AndE9_...`
6. `Alundra.Tests.Ai.Items.WindTome1ProductionTests.P5_TheInvariants_TheRegistryOfProductionHoldsTheSame31Keys_...`
7. `Alundra.Tests.Ai.Items.WindTome1AiTests.E1_NoKeyIsAddedToTheRegistryOfProduction_...`

No other test moves. Specifically (the plan's list): `BeansProductionTests.P4` (both cases) green, `BeansProductionTests.P1`, `BeansWorldTests.W1` to `W7c` and `BeansTests.B5_*` green (the 169 tests of the pins and of the Beans classes also pass on the cleaned tree); the arcs of the maps 14 and 15 and the arcs added by h3e1 and h3e2 after the plan was written green. The tests in whose run a pot is loaded and its A20 runs (maps 14, 15 and the few others: records 18 on the map 14, 42 on the 144, 4, 5, 12): **199 tests** (`suite_wired/tests_with_a_pot.txt`), all green with the marker and A20 in place, among them `BeansWorldTests.W6_TheBeansThrownOnAMagicPot_...`, `BeansProductionTests.P4`, `ChestAiWorldTests.C3`, `BombMap14ArcTests.*`, `BeannoideLootArcTests`, `CreationSwitchClockTests.*`, `HeroLifeArcTests.E3`, `TomeStatesTests.*`. `TestSavesTests`: nothing (the preset `haricots-m144` is listed since h3c).

After the cancellation: `NativeSpriteRegistry.cs` restored by `git checkout`, `MagicPotAi.cs` removed, the probe classes removed; `git diff` empty under `Alundra/` and `Alundra.Tests/`; a clean `--no-incremental` Release build of the tree and the pins and Beans tests: 169 pass.

## 8. For the main session

- **Predicted vs measured, the list T2's removal proof will use**: the seven pins above; (p1), (p2), (p3) and the tests of (w1) to (w6) are new. The tests of h3c that observe a pot (`BeansProductionTests.P4`, `BeansWorldTests.W6` pot, `BeansTests.B5_*`) do not move.
- **A20 in the first tick**: (p3) should read the marker after the first frame (`HasLogicalZ` is false between the construction of the run and the first frame); a test that wants the marker before the first tick must not rely on the constructor of `ArcRun`.
- **ADR-0026**: any (w6) comparison of a Z at 4 decimals must carry the `-1` raw of the key, or compare in raw; two prints of the same tie differ (see section 6).
- The throwaway C74 is a transcription of the plan's table, validated here only by P7 equal to the key (the pot columns equal on 240 ticks, the great jump included): T1 (v1) must still check it against the vectors of `goldens_pot.json` and `goldens_pot_extra.json`.
- Nothing is contradicted, nothing pending for the author. O-H3D-1 (the elevator of the map 22) untouched.

## Files

`predictions.md`, `results.md`, `oracle/` (`h3d_m144_full.py`, `h3d_m144_raw.py`, `filter_full.py`, `cmp_p7.py`, `rawcmp.py`, `p5_chronology.py`), `replay/` (the validation of the bench, the manifest of the two executions, `filter_full_check.txt`, the raw diagnostic), `probes/` (the four throwaway probe classes and `MagicPotAi.cs.txt` as `.cs.txt`, `out/` the rows), `suite/` (the eight partitions of the starting HEAD, their summary and `part.sh`), `suite_wired/` (the eight partitions with the throwaway wiring, `failed.txt`, `tests_with_a_pot.txt`, `pot_loads_by_test.txt`), `../keys/m144_full_hold25.txt`.
