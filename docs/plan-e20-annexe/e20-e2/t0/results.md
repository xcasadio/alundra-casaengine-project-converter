# E20.e2 T0 - results (annex, no code)

Run at the starting HEAD `17fc710eeafd8d4964b3529e79b88b5d3291b6ef` (branch `chantier/theme2-attaques-objets`, 2026-10-30). Plan: `docs/plan-e20-heros.md` section 1.27c (revision 1.2, taken without a new reading on the author's order, D-E20-91), with D-E2-1 to D-E2-9,
D-E20-88 to D-E20-90. Binary `ALUN_CD.EXE` (France), SHA-1 `a705f8dab665645af5dfaf8fb348c7926b5caa58` (checked), read by the scripts at `D:\development\repo\Alundra Remake\Alundra (France)\Alundra (France)_extracted\ALUN_CD.EXE`. Python 3.14.2.
Nothing under `Alundra/`, `Alundra.Tests/`, `CasaEngineMonogame/`, `alundra-datas-analyser/`, `alundra-project/`, `data-extracted/` is changed by this commit: the throwaway seam, the throwaway wiring and the throwaway probe test were applied for the runs and removed
(`git status` clean for `Alundra/` and `Alundra.Tests/`); they are filed as `probes/p3-seam.patch.txt`, `probes/temp-wiring.patch.txt` and `probes/E2T0ProbeTests.cs.txt`, never committed as code.
The line numbers of the plan date from 2026-10-27; the symbols were re-read at the HEAD (section 7).

## 0. Verdict: DONE, no stop of the plan reached

- (a) the starting HEAD builds in Release (copy neutralised) and the whole suite is green: **8 412 tests, 0 failure, 0 skipped**; the property `DustEffectId` is in the **483** exported `.tileMap`, value `"7"` each (section 1).
- (b) the reading and its critique are deposited to `docs/plan-e20-annexe/e20-e2-disc/` (README, SHA1SUMS; no oracle copy, no `__pycache__`).
- (c) the oracle `docs/plan-e20-annexe/e20-e2/oracle/` (the E20.d harness `base/` byte for byte, `dust_probe.py`, `sand_probe.py` and the new `e2_oracle.py`, `e2_extra.py`, `e2_support.py`) replays the 22 scenarios, the groups G1 to G10 and W1 to W10 with the pool of slots, and the extra keys; two runs from two copies give
  **the same manifest** (884 files, `diff` empty); the 22 scenarios and the sand probe are byte-identical to the filed outputs of the reading (section 3).
- (d) the four probes of the DLL hold; one line of MY prediction file was off by one tick in its detail (P1, tick 1), explained by the oracle itself; the plan's claim holds (section 4).
- (e) the inventory by execution: **27 test cases of 8 412 move** under a throwaway wiring, in 7 test methods (section 5).
- (f) the predicted list, recounted: section 6; findings that the plan must take: section 8.

## 1. (a) The starting HEAD and the suite

`git rev-parse HEAD` = `17fc710eeafd8d4964b3529e79b88b5d3291b6ef`; build in Release with the neutralised copy (`-p:CustomAfterMicrosoftCommonTargets=.../skipcopy.targets`), `--blame-hang-timeout 60s`, seven disjoint partitions (`suite/part.sh`, each under the 10 minutes of
the harness, `--no-build`): 635, 332, 598, 1 332, 905, 2 285, 2 325 = **8 412 tests, 0 failure, 0 skipped** (`suite/release.summary`, the seven logs `suite/part?.Release.txt`). That is the 8 412 of the end of E20.eC (ADR-0116).
The suites rewrote the four `docs/hero-trace-389-*.txt` with CR line ends: `git diff --ignore-cr-at-eol --quiet -- docs/` true, restored by `git checkout`, never indexed. The Debug suite is T3's.
`DustEffectId`: `rg --no-ignore -o 'DustEffectId[^>]*' alundra-project --glob '*.tileMap'`: 483 files, 483 times `"7"`; no `.tileMap` still carries the property `C`. The analyser submodule is at `ec80ab1` (`fix(extractor): export the map header byte 0xA as the DustEffectId ...`).

## 2. (b) The deposit

`../e20-e2-disc/`: `report-main.md` (the discovery), `critic-main.md` (its critique, which prevails), the scripts/outputs/disassemblies of both, `README.md`, `SHA1SUMS`. `diff -r` of the oracle copy of the reading against `../e20-d/oracle/base` was empty (so the copy is not deposited).

## 3. (c) The oracle and the replays (from copies)

The oracle is `oracle/` of this annex: `base/` (the E20.d harness, `diff -rq` against `../e20-d/oracle/base` empty), `dust_probe.py` (one line changed from the reading's copy: `BASE = HERE/'base'`), `sand_probe.py` (unchanged), and three new files:
- `e2_oracle.py <out> [G1 .. G10 W1 .. W10]`: the groups of the run oracle (E20.d) and of the swim oracle (E20.i) replayed through the pool of slots of `dust_probe.install_pool` (the stub of `CreateEffect` replaced by distinct zeroed slots, so the forces written after the call are readable), with one
  line PER TICK in `<out>/<group>/<scenario>.dust.txt`: the tick, the pad, the state, `+0x1C`, `b0`, the facing, the slope, the forces, the generator word before and after the tick, the number of draws, the sounds (`snd<id>`), the effects (`FX<id>#<slot>@(x,y,z)[F=fx,fy,fz]` and the hero's context
  at the call: state, `+0x1C`, `b0`, facing, slope, forces), and `REFUSED(id=...)` for a creation the pool refused;
- `e2_extra.py <out>`: the 22 scenarios of `dust_probe.py` in the same per-tick format (`p/`) and the extra keys X1 to X8 (below);
- `e2_support.py`: the floor under a hero that rests on a solid entity (P2).

Commands (from a copy, `python -B -I`): `dust_probe.py`; `sand_probe.py`; `e2_oracle.py ../out G1 G2 G3 G4 G5` (2 min), `... G6 G7 G8 G9 G10` (1 min 40), `... W1 W2 W3 W4 W5` (1 min 53), `... W6 W7 W8 W9 W10` (1 min 47); `e2_extra.py ../outx` (1 min 37); `e2_support.py`.
`replay/manifest_run1.txt` and `manifest_run2.txt` (SHA-1 of every output and stdout log, `replay/manifest.py`): 884 files each, **`diff` empty**. `replay/run1/` keeps the outputs of the first run (`out/` the 20 groups: 637 per-tick logs; `outx/` the extra keys and the 22 scenarios: 233 per-tick logs; the stdout logs).
- the 22 scenarios (`out_probe_all.txt`) are byte-identical to the reading's and to its critique's; the sand probe (`out_sand.txt`) is identical to the reading's;
- **the pool changes no behaviour of the hero**: the text trace of every one of the 637 comparable scenarios of G1 to G10 and W1 to W10 (`replay/trace-md5-all.txt`) equals the E20.d output (`replay/trace-diff-vs-e20-d.txt`: 13 names, all `g7/tackle/R7-tackle-s36 .. s60`, differ only by the trailer
  "damage experiments" that `rscen.write` appends to the file and `trace_text` does not produce: the 13 traces are equal line by line).

The extra keys (all identical on the two runs), read in `replay/run1/outx/`:
- **X1 the preparation held on a diagonal, one per facing** (`X1-prep-face0..3`, 170 ticks, 30 clouds each): the sound 12 every 8 ticks from tick 9; the first cloud at tick 33 (`+0x1C` = 32, `b0` = 1), then every 8 ticks while `b0` is 1 and 2 (mask index `n` = 0, 1: mask 7) -
  33, 41, 49 | 57, 65, 73 - and every 4 ticks from `b0` = 3 (`n` = 2, 3: mask 3): 77, 81, 85, ...; 3 draws per cloud. `b0` reaches 7 in 170 ticks. The forces follow the facing at the call and the rank `n`: facing 3, `n` = 0: (-3061, 9370, 11179); facing 2: (46091, -23342, 11179);
  facing 1: (21515, -23342, 11179); facing 0: (21515, -6958, 11179) (same three draws, the generator started at 0x12345678).
- **X2 the preparation on the other tables**: slopes 1 and 2 (word 0x200, 0x400): the splash 6 (no map byte), the water table masks 15 15 7 7 (clouds at 33, 49, 65, 81, then 89, 97, ... every 8 from `b0` = 3 (mask 7)), the sounds 21 and 19 every 8 ticks, 3 draws per cloud; slope 3 (word 0x600): the land table and
  the effect 7, the sound 16; slope 4 (deep water, boots): no preparation at all (the swim states 0x0F and 0x1D), the only sound is the swim's 22, no cloud, no draw.
- **X3 the sand states in time** (state and a force of 100 000 / -100 000 poked at every tick, 48 ticks): `0x23`: one effect 7 at ticks 1, 9, 17, 25, 33, 41 (every 8), `0x24`: at 1, 5, 9, ... 45 (every 4); 3 draws per effect, no sound; the sign of the force changes nothing.
- **X4 the landing from every state of the table** (20 states x 8 ground words, `x4/`): for each slope all 20 states give the SAME result (the table of the states decides only whether the part runs): slope 0 and 6: sound 11, three effects 7, 6 draws; slope 1 and 4: sound 21, one effect 6, no draw; slope 2: sound 19,
  one effect 6, no draw; slope 3: sound 17, three effects 7, 6 draws; slopes 5 and 7: no sound (`T_atterrissage[5]` and `[7]` are 0: `PlaySound(0)` does nothing), three effects 7, 6 draws.
- **X5 mode 1** (the lock `[0x800DC4B8] & 0x34`): a run locked from tick 40 to 59 keeps its sounds and its clouds (the forces are not cleared); the preparation locked keeps its sound and clouds; a landing state 0x2C on the ground locked 1-6: the landing at tick 1 (sound 11, three effects 7) and again at tick 7 after
  the unlock (the latch `0x80098F30`: once under the lock, then once in mode 0); a jump whose landing falls under the lock (tick 22: sound 11, three effects 7) lands again at tick 30 at the unlock (same latch); a walk on slope 1 locked: the sound 20 every 16 ticks continues.
- **X6 the full reservoir** (`cap` 0, and 2 free slots): `CreateEffect` answers 0 and **draws nothing**; the caller draws nothing either: run, slide, preparation, dive, sand: 0 draws and the sound unchanged; the landing at cap 0: three refusals, **0 draws**, the sound 11 kept; at 2 free slots: two effects, one refusal, **4 draws**
  (not 6); the run with 2 free slots: two clouds then refusals (1 draw each).
- **X7 vertical**: the run up, down, left: the same cadence as the run to the right (clouds at 29, 33, ..., sound 12 every 8, 11 draws in 70 ticks), the forces on the right axis; the swim dash in the four directions: the effect 6 at ticks 25, 33, 41, 49, 57 (every 8), no draw, the sounds 22, 21, 22 (ticks 2, 20, 63).
- **X8 the facing at the site (f1)**: the preparation held on a diagonal, the pad changed at tick 31 or 32; the cloud is born at tick 33 and its forces follow the facing at the call, which is already the new one when the change was made at tick 32 (the tick that precedes the cloud): right -> left (3 -> 2):
  forces (46091, -23342, 11179) against (-3061, 9370, 11179) for the control; up -> down (1 -> 0): (21515, -6958, 11179) against (21515, -23342, 11179) for the control. **The pairs that a held diagonal can reach are 1 <-> 0 and 3 <-> 2**: from facing 3 the pad Down+Left gives 2 and Down+Right keeps 3 (the facing keeps the
  axis of the direction that is still held), so the plan's "from 3 to 0" is not an oracle case (section 8, point 2). The key line of (f1) is `x8/X8-f1-right-to-left-at32.dust.txt` tick 33 (and `X8-f1-up-to-down-at32` for the vertical pair).
- **P2 on an entity (`e2_support.py`)**: a solid target (flags | 0x80) of map 14 at the ground, `z` = 0x1, `tsize_z` = 0x7FFFF, the hero resting on it: `+0x134` = 0x80001 = `z + tsize_z + 1`; on the bare ground `+0x134` = terrain + 1 (1 for 0).

## 4. (d) The probes of the DLL

Predictions: `predictions.md` (SHA-1 `a44c133ba63e2eed5c5abbdabeb7a25a212e20e5`, written 2026-10-30 18:47, before the first run of any probe, never amended). Bench: `probes/E2T0ProbeTests.cs.txt` (5 tests, 5 passed in 0.7 s), run with `E2_OUT=<dir> dotnet test -c Release --no-build
-p:CustomAfterMicrosoftCommonTargets=<skipcopy> --filter FullyQualifiedName~E2T0ProbeTests --blame-hang-timeout 60s`; the seam for P3 is a `[ThreadStatic] ProbeForTests` hook at the head of `PlayerAnimationEffects.Create` (`probes/p3-seam.patch.txt`, reverted). The rows are in `probes/out/`.

| Probe | Result |
|---|---|
| P1 mode 0 | **holds** (the plan's claim: the three parts are reached at the ticks of the keys). `g1/R1-T+R`: `PlayerRunStepEffects` at the ticks 2 to 26 (the oracle's sounds 12 at 9, 17, 25 are inside), `PlayerWalkStepEffects` at the ticks 27 to 64 (the clouds at 29, 33, ... and the sounds 12 are inside); `g1/R1-cross-with-T`: `PlayerLandingEffects` once, at tick 22 (the oracle's sound 11 and three effects 7); `g6/R6-drop-32px`: once, at tick 101 (the oracle's sound 11). **One detail of my prediction line was wrong: I wrote "the ticks 1 to 26"; the state read at the call of tick 1 is the state before the tick (Idle, 0), in the DLL as in the oracle (the oracle's row 0 is Idle and its first logged call has `state 0x29` only from tick 2), so the stub is called from tick 2.** This is an error of my prediction, not a contradiction of the plan; it is kept visible here and in the report. |
| P1 mode 1 | **holds**. The run locked at the ticks 40 to 59: `PlayerWalkStepEffects` with `Mode == 1` at every locked tick, no `PlayerRunStepEffects`; a landing state 0x2C posed on the ground, locked 1-6: `PlayerLandingEffects` with `Mode == 1` at tick 1 only, nothing at the ticks 2-6, `Mode == 0` at tick 7 - the oracle's `X5-lock-landing-2C` (sound 11 at 1 and 7). |
| P2 | **holds**. Bare ground: `Hero.FloorHeight + 1` equals the oracle's `floor` on all **9 089** ticks of the 4 groups `g1`, `g2`, `g3`, `g4`, 0 difference. Entity: a hero resting on a platform of the montage of UH-14: `FloorHeight` = `PosZ + ModZ + Depth + 1` of the platform (1 048 576 = 1 048 575 + 1), the same relation as the binary's (`floor` = `z + tsize_z + 1`, section 3): nothing is added on an entity. The factory's `+1` on a spawned entity (`PosZ - ModZ + 1`, `EntitySpawnFactory.ApplySpawnInitialization`, `FloorHeightTests.ProductionCallSite_HeroSeededAboveRecordOnePlatform_FloorHeightEqualsPlatformTop`, `NpcCharacterControllerMoverTests.Support_...`) was not re-measured: the montage poses the platform at the ground without it; T1's (z1) pins it with a platform spawned through the factory. |
| P3 | **holds**. One tick per frame: at every call of the state 0x29 `PlayerManager.TickFacing` equals `AnimationDirection`; with the pad turned from Up+Right to Up+Left at tick 32, both are 2 at the call of tick 33 (the oracle's `X8-f1-right-to-left-at32`: facing 2 at the call). Two ticks per frame (Up+Right for the frames 1-16, Up+Left from the frame 17, i.e. the ticks 33-34): at tick 33 both are 3, at **tick 34 `TickFacing` is 2 and `AnimationDirection` 3**, equal again from tick 35. The two calls (mode 0 and mode 1) use the same value. |
| P4 | **holds**. `NativeEffects.CreateChargeSpark` emitted on a stage: the generator word is unchanged by the emission; a direct draw made after it takes the first number (the oracle's second word of the sequence 0x12345678, 0xB806E07F, 0x24D2C78A, 0x5D571F09); the application (`RunFrame`) draws the next two; the spark's forces are derived from the 2nd and 3rd numbers. |

## 5. (e) The inventory by execution

A throwaway wiring (`probes/temp-wiring.patch.txt`, 233 lines, reverted) gives the three bodies of `PlayerAnimationEffects` the binary's behaviour as the plan states it (the tables, the sounds by slope, the cadences, the forces, the draws, the queue of `EffectStage.Emit`, the effect index 7 in a constant, `FloorHeight + 1` for the Z)
and the whole suite is run in the seven partitions (Release, copy neutralised): `inventory/part?.Release.txt`. **27 cases fail of 8 412**, in 7 test methods (`inventory/failures.txt`):

| Test | Cases | What moves |
|---|---|---|
| `Hero.HeroJumpTests.UJSND_TheSoundOfASwitchIsAskedOnceAtTheTickOfTheSwitch_...` | 1 | the sound list `[10]` becomes `[11, 10]` (the landing) |
| `Hero.FlailBounceTests.FIronAir_AHitAtTick8_...LandingStubCalledThere` | 1 | the landing sound 11 at tick 22 which the oracle of the flail (neutralised) does not have |
| `Hero.FlailBounceTests.FSteelAir_AHitAtTick8_...LandingStubCalledAtTick22` | 1 | the same |
| `Hero.HeroItemUseTests.A7_AnEdgeOfTheCircle_InAStateThatCallsTryUseItem_StartsTheItem` | 21 (the `state` cases) | `Assert.Empty` of the sounds fails: `[11]` (the hero put in the landing states, on the ground) |
| `Hero.SandCapeWorldTests.C4_TheCircleInMoving_PlungesAtOnce_...` | 1 | the sounds `[15]` become `[16, 15]` (the walk sound of the slope 3 under the sand) |
| `Arcs.ShipCorridorArcTests.A5r_HoldingDownInPlace_...` | 1 | a count (`Expected 2, Actual 18`, line 226): the generator moves, the ship's random roll with it |
| `Arcs.ShipBarricadeArcTests.B6_TheRollWhileCarrying_...` (the case k: 3, liftImage: 75, standTick: 263, pollImage: 89) | 1 | `roll+0 x: expected 653.6294, got 656.8159`: the same cause |

## 6. (f) The predicted list, recounted

The plan's list: the consumers of `RunMontage.CompareRows` (`HeroRunTests`, `HeroRunArenaTests`, `HeroSwimTests`, `HeroDeepWaterWallTests`, `StickProbeTests`, `TomeOracleTests`), `FlailBounceTests` (`:620-700`), `HeroAttackTests` (`:40`, `:159-161`), `HeroChargeTests` (`:654-685`), `HeroJumpTests` (`:262-312`),
`ArrowLifeTests` (`:497-511`), "the benches that run or land with a scene" (keys `0xAFBE9EAC`, `0x24D2C78A`, `0xC81B4C37`). Recounted at the HEAD by the execution of section 5:
- **moves under the wiring and is on the plan's list**: `FlailBounceTests` (2 methods, the lines recounted by symbol: the two `F...Air_...` tests), `HeroJumpTests.UJSND` (one method);
- **is on the plan's list and does NOT move under the wiring**: `HeroRunTests`, `HeroRunArenaTests`, `HeroSwimTests`, `HeroDeepWaterWallTests`, `StickProbeTests`, `TomeOracleTests` (`RunMontage` filters the sounds 11 and 12 on both sides, `IsStubbedSound`, and compares only the effects 9: the plan lifts the exclusions in T1 (m1), so they move only then),
  `HeroAttackTests`, `HeroChargeTests`, `ArrowLifeTests`, `RandomPerTickTests.Advance`, `RandomTests`, `TurnOrderTests` (they do not assert at a tick where the hero now draws, or already tolerate it; `ArrowLifeTests` compares the generator "rétablie" only in T1);
- **moves and is NOT on the plan's list** (the plan says "au moins"): `HeroItemUseTests.A7_...` (21 cases), `SandCapeWorldTests.C4_...`, `ShipCorridorArcTests.A5r_...`, `ShipBarricadeArcTests.B6_...` (one case): section 8, point 3.

## 7. The symbols of the plan, re-read at the HEAD

`PlayerAnimationEffects` (`Alundra/Hero/PlayerAnimationEffects.cs`): the three stubs `PlayerRunStepEffects`, `PlayerWalkStepEffects`, `PlayerLandingEffects` record their call only; `Create`, `IsGrassCutState`, `IsWalkStepState`, `IsLandingState` as in the plan (the landing table has the 20 states); `PlayerManager.TickFacing` (`:210`), the call
sites of `Create` at `:350` (mode 1) and `:377` (mode 0) by symbol; `NativeEffects.CreatedForTests` (`:174`), `CreateBallPuff`, `CreateSprintBounce`, `CreateChargeSpark`; `EffectStage.Emit` / `CreateNow`; `TileEffect.ResolveCutEffectIndex` / `IScriptHost.TileCutEffectIndex`; the pins of the registry of production: the five sums
(`NativeSpriteRegistryTests`, `LiftableAiRegistrationTests.R1`, `ChargedArrowAiTests.C2`, `WaveSwordLifeTests.V3`, `BallFlamesTests.M3`) are not touched by T0. `TestSaves` presets and the list Fact of `TestSavesTests`: not touched by T0 (their recount belongs to the tranche that adds a preset).
Next ADR number, recounted on every branch (`git for-each-ref refs/heads refs/remotes`, `git ls-tree --name-only <branch> docs/decisions/`): the highest is `0116` (this branch); **ADR-0117** for T3, to recount at its writing.

## 8. What the plan must take from T0

1. **The stub is called from tick 2, not 1** (P1): the first call of a run reads the state before the tick. No consequence for the keys.
2. **"from 3 to 0" in (f1) is not reachable by a held diagonal** (X8): a held diagonal keeps the axis of the direction still pressed, so the facing pairs are 1 <-> 0 and 3 <-> 2. T1's (f1) takes the oracle's `X8-f1-right-to-left-at32` (3 -> 2) or `X8-f1-up-to-down-at32` (1 -> 0), whichever the montage can drive; the claim it proves
   (the forces follow the facing at the call, not the facing written at the end of the previous frame) is the same. The two-tick frame test: `TickFacing` differs from `AnimationDirection` at the second tick of the frame in which the pad turned (P3), as the plan says.
3. **Four tests outside the plan's list move** (section 5): `HeroItemUseTests.A7` (21 cases - the hero is put in each state of the landing table on the ground and the test asserts "no sound"; the landing sound is now real), `SandCapeWorldTests.C4` (the walk sound of the slope 3 under the cape),
   `ShipCorridorArcTests.A5r` and `ShipBarricadeArcTests.B6` (the arcs where a roll depends on the generator, moved by the hero's draws). They are consequences of the binary's own behaviour (the draws and the sounds are real); each is to be rewritten by derivation (D-E0B-8) at the commit that moves it, and the list of T0 (e) is `inventory/failures.txt`. The wiring approximated
   the Z, the effect index and the facing; the arcs' amounts (`A5r`: 18, `B6`: 3.2 px) may differ with the real code - T2 recounts.
4. **The reservoir full**: the pool answers 0 after the free slots are gone and the caller draws nothing for a refused creation (X6): the landing with 2 free slots draws 4, not 6.
5. **The sounds of the slopes 5 and 7 are 0** (`PlaySound(0)` does nothing): the landing still creates three clouds there (X4); the maps have no slope 5 or 7 (reading F9), so no test is needed beyond the guard of the id 0 (s1).
6. **Mode 1 and the latch** (X5): a landing under a lock plays once; the unlock plays it again in mode 0 (the latch is cleared by the next state outside the table, or kept while the state stays in it): (w3) must test both.
