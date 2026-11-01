# E20.h3e0b T0 (e): the red and the green of T3, test by test

Copied from T3 of `docs/plan-e20-heros.md` section 1.30.4b2 (revision 1.1) and read again against `table_d.md` and `diff.md`. Written before T1: nothing has run on the DLL.

The 21 tests that move (D-H3E0B-4, the list of `../disc/failed.txt` without the ten arcs of h3e1 that are not committed):

- `Alundra.Tests.Arcs.ThrownObjectContactArcTests`: `C1_R3a_TheSackIsPickedUpInTheAir_TheTickTheRuleSays`, `C2_TheChildStopsWhereItLands_TheTickTheScriptAsksForTheAnimationZero` (2 data rows: (156, 440) and (252, 492)), `C5_R3a_AtTheEndOfTheTick_TheModdedPositionIsThePositionPlusTheOffset_ForTheChildAndForTheHero`. That is 4 cases. `C3_R3b_TheSackOfTheChildAtRestIsPickedUpWhenTheHeroTouchesIt` does not move (its gain is on the absolute tick 354, `table_d.md`).
- `Alundra.Tests.Ai.Items.BombHandsWorldTests`: `W1_...`, `W2_...`, `W8_...`, `W9_...` (5 data rows, 2 of them keep their tick), `W10_...` (4 data rows, 1 moves), `W11_...`. That is the six tests of the plan; their data rows count as the plan counts them (a theory is one test).
- `Alundra.Tests.Ai.Items.BeansWorldTests`: `W1_...` (1), `W2_...` (8 data rows), `W3_...` (1) = 10 cases.
- `Alundra.Tests.Ai.Items.BeansProductionTests.P1_...` (1; it calls `BeansWorldTests.AssertTheBasicKey`).

4 + 6 + 10 + 1 = 21.

## M1: the line `bomb.JoinsBirthTick = false` of `BombAi` put back (T3, after T1 has made the tests green)

- Red: `ThrownObjectContactArcTests` C1, C2 (the two data rows), C5; `BombHandsWorldTests` W1, W2, W8, W9, W10, W11. That is 4 + 6 = 10 red cases (the six tests of BombHandsWorldTests, counting each theory once).
- Green: everything else of the suite, `ThrownObjectContactArcTests.C3` and the eleven tests of the beans (`BeansWorldTests` W1, W2 x8, W3, `BeansProductionTests.P1`) included.

## M2: the line `bean.JoinsBirthTick = false` of `BeansAi` put back

- Red: the eleven tests of the beans: `BeansWorldTests.W1`, `W2` (the 8 data rows), `W3`, `BeansProductionTests.P1`.
- Green: everything else, the arcs and the bomb tests included.

## What must not move

No test outside the 21 changes its verdict at T1 (the suite without the two lines failed exactly the 21 and the ten arcs of h3e1, `../disc/failed.txt`), and `docs/intro-trace-389.txt` has no diff.

## Flags for T1 (found by the table, not predictions)

- **The row t005 of the beans.** The seeded keys of the beans print no `t005` row (the print is at the change and the status no longer changes at the tick 5: `keys/h3c/beans_basic.txt:2`, `keys/h3c/beans_throw_4dirs.txt` each block). `BeansWorldTests.W1` (through `AssertTheBasicKey`, so `P1`) and `W2` assert the bean at the tick 5 (`Normal, 0, true, flags, x, y, z 1.0`); that assertion cites no seeded row. The value 1.0 is the old `t005` row (`e20-h3c/t0/replay/run1/out/beans_basic.txt:3`), and the bomb of the same lift reads z 1.00 at the tick 5 in the seeded tsv (`keys/m10/dep_east_150.tsv:7`, column bz). T1 either keeps the assertion with that citation or drops it; this is for the main session to choose (D-H3E0B-4 says "jamais depuis la sortie d'un test").
- The `bomb_air_start` line at the tick 15 (z 27.5 -> 27.0) is not read by a test of the 21.
