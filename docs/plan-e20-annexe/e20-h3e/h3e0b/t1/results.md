# E20.h3e0b T1: results (2026-11-01)

T1 of E20.h3e0b (`docs/plan-e20-heros.md` section 1.30.4b2, revision 1.1). Two commits: the tests, then the code.

## The tests (commit of the tests)

The 21 tests of T0 (e) rewritten from `../t0/table_d.md`: `ThrownObjectContactArcTests` C1, C2 (2 rows), C5; `BombHandsWorldTests` W1, W2, W8, W9, W10, W11; `BeansWorldTests` W1, W2 (8 rows), W3; `BeansProductionTests.P1`. The tests that read a key by `AnnexFiles` read the new one under `../keys/` (D-H3E0B-3). The names that carry a tick moved with it (D-H3E0B-4):

| old | new |
|---|---|
| `W1_..._StatusIs3At243_..._LeavesItsSlotAt297_...` | `W1_..._StatusIs3At242_..._LeavesItsSlotAt296_...` |
| `W8_..._TheLinkAndTheItemStayUntil318_...` | `W8_..._TheLinkAndTheItemStayUntil316_...` |
| `W9_..._FromTheStartToTheTick243_AndOpensAfter` (rows 2, 100, 243, 244, 245) | `W9_..._FromTheStartToTheTick242_AndOpensAfter` (rows 2, 100, 242, 243, 244) |
| `W10_..._HurtAtTheTick273_...` | `W10_..._HurtAtTheTick272_...` |
| `W11_..._DropsItInTheSameTick264_TheItemIsFreedAt265_ItRestsAt287Unbroken_...` | `W11_..._DropsItInTheSameTick263_TheItemIsFreedAt264_ItRestsAt286Unbroken_...` |

No expected value was copied from the output of a test: each comes from a row of a key (the file and the line are in `../t0/table_d.md`). Two additions: the key of the beans (`keys/h3c/beans_basic.txt`) is read by `AssertTheBasicKey` (the bean is at the status 2 on its row t004, no row t005), and `W2` of the beans checks `st=2` on the row t004 of `beans_throw_4dirs.txt`.

**The flag of T0 (the t005 row of the beans).** The seeded keys of the beans print no row at the tick 5 (the print is at the change). The assertion of the bean at the tick 5 (Normal, linked, flags 3351424, z 1.0) is kept and cites a measure of the seeded oracle: `probe_bean_t5.txt` (the run directory of T0, `patch_spell.py` applied, the bean printed at each of the ticks 3 to 7: t5 `st=2 pos=(206.09,200.00,1.00) fl=3351424`), which agrees with the bomb of the same lift (`keys/m10/dep_east_150.tsv:7`).

Run on the DLL as it was (two lines still there): `red.txt`: **21 failed, 37 passed** of the 58 cases of the four classes, each on the assertion of the moved tick (the bomb or the bean at the status 1 at its birth, the fuse one more, the status 3, the wound and the sparks one tick late, the first `0x8E` of the rock not seen at the tick 270 for C2, the bomb at the status 2 and not 3 at K = 245 for C1, the child 2 px short at the tick 311 for C5). The 21 are exactly the 21 of `../t0/predictions.md`.

## The code (commit of the code)

D-H3E0B-1: `bomb.JoinsBirthTick = false;` and its comment (`BombAi.cs`), `bean.JoinsBirthTick = false;` (`BeansAi.cs`); no other line of production.

The four classes: `green.txt`: **58 passed, 0 failed**.

The whole suite in Release (neutralised copy, `skipcopy.targets` on the build and the tests), seven disjoint partitions as `e20-h4e1/t2/suite/part.sh` (`suite/part.sh`, outputs `suite/partN.Release.txt`), `--blame-hang-timeout 60s`, in the foreground:

| partition | passed | failed |
|---|---|---|
| 1 `Ai.Objects.` | 643 | 0 |
| 2 `Ai.Projectiles.` | 332 | 0 |
| 3 the rest of `Ai.` | 812 | 0 |
| 4 `Hero.Hero*` | 1923 | 0 |
| 5 the rest of `Hero.` | 924 | 0 |
| 6 `Arcs.`, `Audio.`, `Cameras.`, `Cells.`, `Combat.`, `Dialogues.`, `Entities.`, `Events.` | 2290 | 0 |
| 7 the rest | 2459 | 0 |
| **total** | **9383** | **0** |

The same partition counts as the HEAD of departure (`../t0/results.md`): no test outside the 21 moved. `git diff --ignore-cr-at-eol -- docs/` empty after the suites (the four `docs/hero-trace-389-*.txt` rewritten in their line ends were restored by `git checkout`, never indexed), `docs/intro-trace-389.txt` without diff. `check_names.py --rules`: 0 finding. The Debug build and the suite in Debug are T2.
