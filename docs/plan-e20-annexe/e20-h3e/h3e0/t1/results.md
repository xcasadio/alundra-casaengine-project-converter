# E20.h3e0 T1 - tests first, red before

Test file: `Alundra.Tests/Arcs/ThrownObjectContactArcTests.cs` (commit of tests, builds). Release build with the neutralised copy, 0 errors. The five tests ran at the starting code (HEAD `58643631` plus the file): **5 failed, 0 passed** (`red_before.txt`), each on the assertion the plan announces:

| test | plan's announced red | red message |
|---|---|---|
| `C1_R3a_TheSackIsPickedUpInTheAir_TheTickTheRuleSays` | money 0 at K + 67 (tick 313) | `tick 313 (K + 67): money 0, 5 expected` |
| `C2_TheChildStopsWhereItLands_...(r2a)` | the child one step further at `vu` + 53 (x 168) | `tick 324 (vu + 53): child x: 168 px, 171 px expected` |
| `C2_TheChildStopsWhereItLands_...(r2c)` | the same, (y 496) | `tick 317 (vu + 53): child y: 496 px, 494 px expected` |
| `C3_R3b_TheSackOfTheChildAtRestIsPickedUpWhenTheHeroTouchesIt` | money 5 at K + 107 (tick 353) | `tick 353 (K + 107): money 5, 0 expected` |
| `C5_R3a_AtTheEndOfTheTick_TheModdedPositionIsThePositionPlusTheOffset_ForTheChildAndForTheHero` | the child's `ModdedPos` is not `Pos + Mod` | `child: ModdedPosY 31457280, Pos + Mod 31588352 expected` |

The hero's half of (c5) passes before (the first `foreach` item is the hero; the failure is on the child). Every expected value is recopied from a row of a key (see `../t0/results.md`, section (a)); (c2) also checks that the first `0x8E` of the rock's program is traced at `vu` (271, 264), which holds before. `check_names.py --rules`: 0 findings.

# Green after (the code commit)

D-H3E0-1 (the rewrite of `ModdedPos = Pos + Mod` at the end of `EntityScriptProxy.TickPhysics`, guarded by `Status.IsActive()`), D-H3E0-2 (`KeyAnimationOf` takes the target for a `JoinsBirthTick` entity of a pickup type), D-H3E0-3 (`PickupAi.IsPickupType`, `SpriteTypes` derives from it), the comments of the scope (head block of `WorldProxy`, doc of `JoinsBirthTick`, `KeyAnimationOf`, `TickScriptedNpc`), and (c4) in `Alundra.Tests/Ai/Objects/PickupAiTests.cs` (a 7-row theory and a fact on the 87 types; no red before: the symbol did not exist, M4 proves it).

(c1), (c2) both rows, (c3), (c5): green. (c4): green (8 tests). Release, copy neutralised, seven disjoint partitions in sequence (`suite/part.sh`, logs `suite/part*.Release.txt`):

| partition | failed | passed | total | at T0 |
|---|---|---|---|---|
| 1 | 0 | 643 | 643 | 635 (+8, c4) |
| 2 | 0 | 332 | 332 | 332 |
| 3 | 0 | 812 | 812 | 812 |
| 4 | 0 | 1923 | 1923 | 1923 |
| 5 | 0 | 924 | 924 | 924 |
| 6 | 0 | 2290 | 2290 | 2285 (+5, the arcs) |
| 7 | 0 | 2459 | 2459 | 2459 |
| **sum** | **0** | **9383** | **9383** | 9370 (+13) |

Existing tests that moved: none (every partition other than the two that gained the 13 new tests has the T0 count, and none failed). `docs/intro-trace-389.txt`: no diff (`git diff --ignore-cr-at-eol --quiet -- docs/` clean after the suite; the four `docs/hero-trace-389-*.txt` restored by `git checkout`). `check_names.py --rules`: 0 findings. The Debug build and the Debug suite are T2.
