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
