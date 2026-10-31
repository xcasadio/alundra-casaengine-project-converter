# E20.h3c T3 - results (mutants, ADR, suites)

Branch `chantier/theme2-attaques-objets`; plan `docs/plan-e20-heros.md` section 1.30.4a, T3. Starting HEAD `d013f68d` (clean; T0, T1 and T2 done). Source untouched by this pass (`git diff` empty after every mutant); the one new test-side file set is this annex, plus ADR-0118.

## Suites (seven disjoint partitions, `suite/part.sh`, `--blame-hang-timeout 60s`, foreground)

- Release, copy neutralised (`skipcopy.targets` on build and test): 635 + 332 + 668 + 1 923 + 925 + 2 285 + 2 459 = **9 227 tests, 0 failure, 0 skipped** (`suite/release/`, `suite/release.summary`).
- Debug, built last: same partitions, **9 227 tests, 0 failure** (`suite/debug/`, `suite/debug.summary`). Same count as T2 (this pass adds no test).
- `cmp` of `Alundra/bin/Debug/net9.0-windows/Alundra.dll` and `.pdb` against `alundra-project/`: identical.
- The suites rewrote the line ends of the four `docs/hero-trace-389-*.txt`: `git diff --ignore-cr-at-eol --quiet -- docs/` true, restored by `git checkout`, never indexed.
- `python -B tools/dll-structure/check_names.py --rules`: 0 finding, 1 old warning (`TextBoxGpu.cs`).

## Mutants (real, `mutants/apply.py` applied by `mutants/run.sh`, reverted by `git checkout`, `git diff` empty after each; Release build, then the targeted suite `FullyQualifiedName~Alundra.Tests.Ai.Items.Beans`, 70 tests)

20 mutants, all killed; plus the equivalent mutant of the plan, shown to survive. The failing tests of each are in `mutants/failures.txt`, the full outputs in `mutants/out/`.

| Mutant | What | Failures | Killed by (the tests the plan names) |
|---|---|---|---|
| M01 | a limit of three beans | 1 | (c1) `B1_Start_HasNoLimit_...` |
| M02 | birth index 2 | 27 | (c1) `B1_Start_Births...`, `B1_Start_TheTwentyFive...`; (w1) `W1`, `P1` |
| M03 | animations 5 and 0x0B exchanged | 15 | (c1) `B1_Start_TheHeroTakesTheLiftAnimation5...`; (w1) |
| M04 | driver does not cancel on the slope 4 | 4 | (c2) `B2_Drive_ABeanCarriedIntoTheDeepWater4...`; (w3) `W3` |
| M05 | cancellation on `+0x20` | 2 | (c3) `B3_Cancel_ReadsTheCodeOfThrowAt0x24...` |
| M06 | effect 12 instead of 8 | 6 | (c3) `B3_Cancel_ABeanInTheHands...`; (w7) `W7a`, `W7b`; `W3` |
| M07 | C73 clears `Collidable` | 10 | (c4) `B4_C73_...WithoutLosingCollidable` (5 cases) |
| M08 | C73 without `DeactivateOnImpact` | 20 | (c4) same; (w1) `W1` |
| M09 | E21 without the type `0x199` test | 2 | (c5) `B5_E21_ASupportOfAnotherType...` |
| M10 | E21 wakes a pot already woken | 3 | (c5) `B5_E21_AnAlreadyWokenPot...` (3 cases) |
| M11 | E21 destroys with the effect at the wake | 7 | (c5) `B5_E21_ASleepingPot...`; (w6) `W6_...OnAMagicPot` |
| M12 | E21 flags without `& ~0x30` (replaces the equivalent Resync mutant) | 7 | (c5) `B5_E21_TheCommonPath...`, vectors; (w1) |
| M13 | enrolment for another type | 26 | (p2) `P2_...`; `B6`; (w1) |
| M14 | the bean plays its birth tick | 12 | (w1) `W1`; `B1_Start_Births...` |
| M15 | driver answers 0 with nothing in the hands | 5 | (c2) `B2_Drive_WithNothing...`, vectors |
| M16 | refusal sound 4 | 3 | (c1) `B1_Start_ARefusal...` |
| M17 | cancellation keeps the hero's link | 5 | (c3) `B3_Cancel_ABeanInTheHands...`, `B3_Cancel_WithoutAWorld...` |
| M18 | cancellation effect at the bean's Z (no +1) | 6 | (c3), (w3), (w7) |
| M19 | deep water slope 3 | 8 | (c1), (c2), (w3) |
| M20 | C73 does not set the status 3 | 3 | (c4) `B4_C73_AFreeBeanOnTheGround...` |
| M12e | `ResyncControllerFromFlags` omitted (both sites) | **0, survives** | equivalent, see below |

20 killed (the plan asks at least 14). Nothing survived but the declared equivalent.

### Equivalent mutant: `ResyncControllerFromFlags` omitted

T0 probe P4 (`t0/results.md`, `t0/probes/out/p4.txt`) shows the controller settings `Gravity = 0`, `MaxFallSpeed = 0` and `WalkabilityMask = 0x40` are identical with and without the call after C73's write of the flags (`0x332390`) and after E21's (`0x3323C0`): gravity and fall speed are 0 from the spawn of a scripted entity, and the mask reads only ClassA/ClassB, which neither handler touches and the bean (`0x332380`) does not have. M12e confirms it: 70 of 70 green. No test can distinguish it; the call is kept (D-H3C-3). It is replaced in the count by the killed mutants M12 (and M09 to M11, M13 to M20).

## ADR

`docs/decisions/0118-beans-in-the-hands.md` (0118 was the next free number on every branch; the index is updated).

## Deviations from the plan's text

None beyond the replacement of the equivalent mutant, which the plan provided for. Survivors needing a new test: none.
