# E20.h3e0 T0 - the chronology written in advance (annex, no code)

Plan: `docs/plan-e20-heros.md` section 1.30.4b1, revision 1 (READY). Nothing under `Alundra/`, `Alundra.Tests/`, `CasaEngineMonogame/`, `alundra-datas-analyser/`, `alundra-project/`, `data-extracted/` is changed by this commit.

## 0. The starting HEAD and the whole suite (Release, copy disabled)

HEAD `1be21b8244e32c65b686229c5e6860b17ef3e1a0`, branch `chantier/theme2-attaques-objets`. Release build with `-p:CustomAfterMicrosoftCommonTargets=<skipcopy.targets>` (0 errors), then the seven disjoint partitions of `suite/part.sh` (same filters as `docs/plan-e20-annexe/e20-h4e1/t2/suite/part.sh`), one after the other, in the foreground, `--blame-hang-timeout 60s`:

| partition | failed | passed | total |
|---|---|---|---|
| 1 | 0 | 635 | 635 |
| 2 | 0 | 332 | 332 |
| 3 | 0 | 812 | 812 |
| 4 | 0 | 1923 | 1923 |
| 5 | 0 | 924 | 924 |
| 6 | 0 | 2285 | 2285 |
| 7 | 0 | 2459 | 2459 |
| **sum** | **0** | **9370** | **9370** |

The sum is the recount at the starting HEAD (it equals the 9 370 of the discovery's mesure C). The runs rewrote the line endings of the four `docs/hero-trace-389-*.txt`; `git diff --ignore-cr-at-eol --quiet -- docs/` was clean, and they were restored by `git checkout`. Logs: `suite/part*.Release.txt`, `suite/release.summary`.

## 0b. `stores.txt` replayed

`disc/fields.py store` was copied to a scratch folder and run from the copy (capstone, `ALUN_CD.EXE` France): 31 lines, `stores_replay.txt`. `diff <(tr -d '\r' < stores_replay.txt) <(tr -d '\r' < ../disc/stores.txt)`: **identical**. No stop.

## (a) The values the tests will assert, each with its file and line

Keys: `docs/plan-e20-annexe/e20-h3e/r2-m10/keys/A/`. A row of a key is the tick t on the line t + 2 (the first two lines are the header). K = 246 in every key used here. The plan's decimal comma in `158,44` is the value 158.44.

**(c1) (r3a)** hero (252, 492) facing up, flags 215 and 712, key `dep_north_492.tsv`. Money 0 at K + 66, 5 at K + 67; the child in the air at the gain.

| value | t | K+ | key row | cite |
|---|---|---|---|---|
| money 0 | 312 | K + 66 | hero (252.00, 487.94, z 0.00); child st 2 (252.00, 486.00, z 29.50) ground 0; money 0 | `dep_north_492.tsv:314` |
| money 5 (the LAST assertion) | 313 | K + 67 | hero (252.00, 487.94, z 0.00); child st 2 (252.00, **488.00**, z **22.00**) ground 0; money 5 | `dep_north_492.tsv:315` |

Also in the table of `h3e1/t0/table_b.md` ((r3a), the same two rows, `:314` and `:315`). Red before (discovery, `h3e1/t0/results.md` section 2): the DLL's money rises at 314 (K + 68); at the gain tick the child is at z 14 / y 490.

**(c2) the two lines of the theory**, the child on the ground, then still there one tick later and at the end of the key. `vu` is the tick of `0x95` returning 1 (271 in (r2a), 264 in (r2c)), the child lands at `vu` + 52 and `0x8D` passes at `vu` + 53.

| line | value | t | key row | cite |
|---|---|---|---|---|
| (r2a) walk away, hero (156, 440) right, `dep_wa_east_156.tsv` | `vu` + 52 = 323: child (171.00, 440.00, z 0.00) ground 1 | 323 | st 2, pc 6456, ops 8D, money 0 | `dep_wa_east_156.tsv:325` |
| (r2a) | `vu` + 53 = 324: the same point (171.00, 440.00) | 324 | st 2, pc 6464, ops 8D,59, money 0 | `dep_wa_east_156.tsv:326` |
| (r2a) | tick 396: the same point | 396 | st 2, pc 6464, money 0, PV 10 | `dep_wa_east_156.tsv:398` |
| (r2c) walk away, hero (252, 492) up, `dep_wa_north_492.tsv` | `vu` + 52 = 316: child (252.00, 494.00, z 0.00) ground 1 | 316 | st 2, pc 6456, ops 8D, money 0 | `dep_wa_north_492.tsv:318` |
| (r2c) | `vu` + 53 = 317: the same point (252.00, 494.00) | 317 | st 2, pc 6464, ops 8D,59, money 0 | `dep_wa_north_492.tsv:319` |
| (r2c) | tick 396: the same point | 396 | st 2, pc 6464, money 0, PV 10 | `dep_wa_north_492.tsv:398` |

`vu` itself: (r2a) 271 = K + 25, `h3e1/t0/table_b.md` (r2a) row "vu", cite `dep_wa_east_156.tsv:273`; (r2c) 264 = K + 18, `dep_wa_north_492.tsv:266`. Red before (`h3e1/t0/results.md` section 3): the child moves one more step after its landing, to x 168 in (r2a) and y 496 in (r2c), at `vu` + 53 and after (the plan's "(168, 496)" names the two coordinates of the two lines, not one point).

**(c3) (r3b)** hero (156, 440) right, walk away and back, key `dep_wb_east_156.tsv`. Money 0 at K + 107, 5 at K + 108, Alundra at (158.44, 440) at the gain.

| value | t | K+ | key row | cite |
|---|---|---|---|---|
| money 0 | 353 | K + 107 | hero (156.00, 440.00, z 0.00) anim 1; child (171.00, 440.00, z 0.00) ground 1; money 0 | `dep_wb_east_156.tsv:355` |
| money 5, Alundra (158.44, 440.00) (the LAST assertion) | 354 | K + 108 | hero (158.44, 440.00, z 0.00) anim 1; child (171.00, 440.00, z 0.00); money 5 | `dep_wb_east_156.tsv:356` (also `table_b.md` (r3b), the row "the gain") |

Red before: the DLL's money rises at 353 (K + 107), with Alundra at x = 156.00, the child resting at x 168 (`h3e1/t0/results.md` sections 2 and 3).

**(c5)** (r3a) departure, read at K + 66 = tick 312 at the end of the frame, the child in flight (252.00, 486.00, z 29.50) (`dep_north_492.tsv:314`) and the hero (252.00, 487.94, z 0.00) (the same row). The asserted relation is `ModdedPos == Pos + Mod` for the child and for the hero, which is not a number of a key: its source is the binary, `disc/stores.txt` lines 10-12 (`0x80037DD8`, `0x80037DEC`, `0x80037DF4`, the one exit of `0x80037730` writing `+0x1D8/+0x1DC/+0x1E0`), 13-15 (the carried branch of `0x80037E34`) and 16-18 (the head of `0x8003836C`). Red before on the child only (the head of the pass writes the position of the end of the tick t - 2; the hero's boxes do not lag, `h3e1/t0/results.md` section 2).

No value of (c1), (c2), (c3) is missing from these lines: no stop. The values equal the plan's text digit for digit.

## (b) The mutations of T3 and their predicted results, name by name

Mutations are real, applied by script on the tree and undone (`git diff` empty after each). Test names are the plan's labels until T1 gives them identifiers; the lines of (c2) are `(c2)(r2a)` and `(c2)(r2c)`, the rows of (c4) are the arguments of the theory. The scope of each prediction is written with it.

| mutation | what is changed | scope | predicted red | predicted green |
|---|---|---|---|---|
| **M1** | the rewrite `ModdedPosX/Y/Z = Pos + Mod` removed from `EntityScriptProxy.TickPhysics` | (c1) to (c5) | `(c1)`, `(c3)`, `(c5)` | `(c2)(r2a)`, `(c2)(r2c)`, `(c4)` (every row) |
| **M2** | the clause `PickupAi.IsPickupType(entity.SpriteType)` removed from `ScriptedMotion.KeyAnimationOf` | (c1) to (c5) | `(c2)(r2a)`, `(c2)(r2c)`, `(c3)` | `(c1)`, `(c4)` (every row), `(c5)` |
| **M3** | the key widened to every `JoinsBirthTick` entity (the discovery's measure B, `disc/patch.py B`) | the whole suite, T1's new tests included | exactly the nine tests of `disc/failed_B.txt` (listed below) | everything else of the suite, `(c1)` to `(c5)` included |
| **M4** | `not 72` removed from `PickupAi.IsPickupType` (72 becomes a pickup type) | (c1) to (c5) | the row 72 of `(c4)` (72 expected false), and the row of `(c4)` on the 87 entries of `SpriteTypes` (it would hold 88 and 72 would be a member) | `(c1)`, `(c2)(r2a)`, `(c2)(r2c)`, `(c3)`, `(c5)`, and the other rows of `(c4)` (30, 31, 71, 73, 118, 119). Outside the scope, `SpriteTypes` derives from the predicate and export guards read it: not predicted here |
| **M5** | the guard `Status.IsActive()` removed from the rewrite of `TickPhysics` | (c1) to (c5) | none predicted | all of (c1) to (c5): a survivor is expected; T3 writes its equivalence (an entity that is not active has no program tick reading the field, and the next head of the pass rewrites it) or adds a test |

The nine tests of M3 (`disc/failed_B.txt`, partition 6):
1. `Alundra.Tests.Arcs.Day3SceneArcTests.A14_TheVillagersOnMap179_NestusClearsT800AndT801_TheHeroStopsAtSeptimus_AndLeavesFor176`
2. `Alundra.Tests.Arcs.EntityContactArcTests.TA10v_TheVillagersOnMap10_NestusStopsAtMeade_TheSceneReachesItsEnd`
3. `Alundra.Tests.Arcs.HeroJumpArcTests.A10J_TheHeroJumpsTheCliffOfMap10_TheWaterSlowsHim_GilesJumpsToo_TheSceneLeavesFor135`
4. `Alundra.Tests.Arcs.InoaAwakeningArcTests.A8_TheAwakeningOnMap163_JessWalksToTheWall_TheHeroTakesBackTheHand`
5. `Alundra.Tests.Arcs.InoaDayOneArcTests.A10_TheFirstVisitOnMap165_TheActorsPassTheSceneOnByFlags_ThePlayerGetsTheHandBack`
6. `Alundra.Tests.Arcs.IntroTraceHarnessTests.IntroTrace_Map389_ProducesOrderedOpcodeAndSystemTrace`
7. `Alundra.Tests.Arcs.ShipBlockArcTests.A6_TheCameraBlockLandsAndWalksSouth_ThenTheWarpToMap416Departs`
8. `Alundra.Tests.Arcs.VisionAndCoastArcTests.A7_TheCoastOnMap416_TheBlockWalksNorth_JessAppearsAndWalks_ThenTheWarpToMap163Departs`
9. `Alundra.Tests.Arcs.VisionArcTests.A4p_TheSameVisionWithRealPrefabs_TheBlockIsAControllerEntity_AndPansLikeA4`

Re-read against T3 of the plan (same wording, same scopes): M1 red (c1), (c3), (c5), green the two lines of (c2) and (c4); M2 red the two lines of (c2) and (c3), green (c1), (c4), (c5); M3 the nine; M4 the lines of (c4) on 72 and on the 87 entries; M5 one expected survivor. Consistency check of the table against the facts: (c1) stops while the child is in the air, so the key clause cannot move it (M2 green); (c2) and (c3) need the child to stop where it lands (M1 does not change that, M2 does); (c3) and (c1) need the gain one tick earlier, which only the rewrite gives (M1 red, M2 green for (c1)); (c3) is red under M2 because the child then rests at x 168 instead of 171 (`h3e1/t0/results.md` section 3, (r3b)), the plan's own prediction; whether the gain tick or only the child's position differs is not predicted here, the test asserts both.

## (c) The predicted list of existing tests that move: empty

No existing test is expected to move. Basis: mesure C, 9 370 of 9 370 in Release with both corrections and `docs/intro-trace-389.txt` unchanged (`disc/suite_C.txt`); and the starting HEAD recounted above at 9 370 of 9 370. T2 compares the suite after T1 with this empty list.
