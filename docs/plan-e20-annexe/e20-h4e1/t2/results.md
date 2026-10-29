# E20.h4e1 T2 (phase B and production tests) - results

Run on the branch `chantier/theme2-attaques-objets` from the HEAD `ab547612` (T1), 2026-10-29. Plan: `docs/plan-e20-heros.md` section 1.31.7 (READY), T2. Two commits, as the plan says: the tests first (red), then the code. Nothing under `CasaEngineMonogame/`, `alundra-datas-analyser/`, `data-extracted/`, `tools/` was changed; `alundra-project/` only received the Debug DLL deposit (`cmp` of `Alundra.dll` and `.pdb` identical).

## 1. What was written

| File | Content |
|---|---|
| `Alundra/Hero/PlayerManager.cs` | `WindTome1Item = 0x31` and the three entries: start = `TomeStart` (h4a, same branch as the tomes `0x2B`, `0x2C`, `0x2F`, `0x30`), driver = `WindTome1Ai.Drive(player)` (the production entry: count by `TargetQuery.StoredCount`, `ProductionStrikeDuringPose`, `TargetQuery.InclusiveBound`, `TargetQuery.SortThreshold`), cancellation = `WindTome1Ai.Cancel` (three branches of the existing ternaries / `if` chain). No `Register`, nothing in `CreateForProduction` |
| `Alundra.Tests/Ai/Items/WindTome1ProductionTests.cs` (new) | (p1) to (p6) |
| `Alundra.Tests/Ai/Items/WindTome1Run.cs` | `ForKeyInProduction(name, key, cell)`: the scenario of the key, no seam installed, the settings of production |

(p1) Rond with the tome 49 alone, magic 4/4, `cast_pf_gateoff`: the whole key, eight strikes from the tick 32, `0x34` at 102, the item freed at 129, magic 3 throughout. (p2) `full_table_gateoff` (critic key): no strike, no exception, the draws made (the generator moves), the item freed at 129. (p3) `one_near_fixgate`: the whole key, the first strike on the target, the last target is its case. (p4) `hurt60_gateoff` (critic key, R-EL-6: the hero compared up to the tick 59): the item freed at 60, births 32, 42, 52 only. (p5) the registry of production holds the same 31 keys and `ProductionWiredWeaponTypes` is `{3, 4, 7, 11, 12, 14, 15, 27, 28, 29}`. (p6) `cliff_hb9_gateoff` (critic key, height 9 from the 5th column): the newborns of the ticks 42, 82, 92 destroyed at their birth.

## 2. Red before, green after

Tests commit `d0fe02fe` against the HEAD without the phase B: **5 red, 1 green of 6** (`red_before_phase_b.txt`): (p1), (p2), (p3), (p4), (p6) red; (p5) green. Code commit: the 6 green; the filter `WindTome1` is 86 tests (80 + 6) all green. Moved tests: none (the list predicted by T0 is empty, and no existing test was edited).

## 3. Proof of removal (real mutations by script `removal_proof.py`, undone after each run, `git diff` empty after each; outputs `removal_*.txt`)

Filter of each run: `WindTome1`, `TargetQueryDistanceKey`, and the five tests with the sum of the registry (`NativeSpriteRegistryTests`, `LiftableAiRegistrationTests`, `ChargedArrowAiTests`, `WaveSwordLifeTests`, `BallFlamesTests`): 174 tests.

| Mutation | Red | Against the plan |
|---|---|---|
| the three entries `0x31` back to the stub (`entries_stub`) | (p1), (p2), (p3), (p4), (p6): 5 | exactly; (p5) and all of phase A green |
| the pilot entry alone back to the stub (`driver_stub`) | the same 5 | exactly |
| the start entry alone back to the stub (`start_stub`, extra) | the same 5 | (extra) |
| the cancellation entry alone back to the stub (`cancel_stub`) | none (0) | exactly: declared equivalent (the general cancellation of h0a frees the object, the body of `Cancel` is empty) |
| `Drive` neutralised (returns 0 first, nothing else) (`drive_neutral`) | 82: (d1) to (d8) (18 rows), (w1) to (w10) (58 rows), (p1) to (p4), (p6), **and (c1)**; green: (t1), (q1), (e1), (p5) | as the plan except (c1), see the deviation 1 |
| the query emptied (`query_empty`) | 33: D1, D2 (with a target), D3, D5, D7a (5 rows), D7b, D7c, D7d, D8, P3, and exactly the 19 world keys of the plan (W5 four `one_near_*`, W6 four `six_*`, W7 nine: `d8_far_first_fix`, `d8_far_first_fixgate`, `d8_near_first_dec`, `d8_three_sorted_dec`, the four `edge_*160*`, `zgate_pass_dec`, W8 the two `slot_*`) | the plan's set, plus D3, D5, D8, see the deviation 2; (p1), (p2), (p4), (p6) green as the plan says |
| the guard neutralised (`guard_neutral`) | 20: D1, D3, W3 (14 rows of 16), P4, **and C1, D4, D5** | the plan's set (d1), (d3), (w3), (p4), plus C1, D4, D5, see the deviation 3; (w1), (w2), (w4) to (w10), (p1) to (p3), (p6) green as the plan says |
| `StrikeDuringPose` ignored (the gate `0x33` always applied) (`ignore_pose`) | 22: W1b, W9 (2 rows `cast_pf_gateoff`), W3 (6 `hurt*_gateoff`), W5 (`one_near_dec_gateoff`, `one_near_fixgate`), W6 (`six_dec_gateoff`, `six_fixgate`), W7 (`d8_far_first_fixgate`), W10 (`cliff_hb9_gateoff`), P1, P2, P3, P4, P6, **and D3, W4 (`full_table_gateoff`)** | the plan's list plus two, see the deviation 4 |
| `DistanceKey` always `0x6401` (`key_always_6401`) | 36 = Q1 (3 rows) + exactly the 33 tests of `query_empty` (same set, checked by `diff`) | exactly as the plan |
| the key computed in 64 bits, clamped (`key_64bit`) | 2: Q1 and D1 | exactly |
| the birth floor test neutralised (`floor_neutral`) | 5: D1, D8 (the random newborn), W10 `cliff_hb9` and `cliff_hb9_gateoff`, P6 | exactly |
| a key `(E, 1)` added to the registry (`registry_add`) | 8: E1, P5, the five sums, `NativeSpriteRegistryTests.DeactivateIndexes0And1(code: 1)` | the plan's (e1) and the two pins (now five sums), plus (p5) and the old test of the inline indexes 0 and 1, see the deviation 5 |

## 4. Deviations from the plan (none is a stop)

1. **(c1) is red when `Drive` is neutralised.** The plan lists (c1) among the green ones, but the test reaches the cancellation through the guard of `Drive` (an animation outside `0x32`/`0x33` makes the pilot cancel through the general cancellation, then asserts the item freed and the strikes left alone): the guard is part of `Drive`, so a `Drive` that returns 0 first cannot free the item. The body of `Cancel` itself (also in the test) stays green. Not changed: T1 did what its plan text says (strikes put by hand, the item freed by the general cancellation); the prediction of the proof is what was imprecise.
2. **`query_empty`**: D3 (the gate in faithful mode next to the animation `0x33` that asks, the target asserted), D5 (the phase 0 strikes in the same call, on a target) and D8 (the second test, a strike on a target whose floor is not tested) are also red: their positive case needs a retained target. A superset of the plan's list by three tests; the world keys are exactly the 19 of the plan.
3. **`guard_neutral`**: C1 (see 1), D4 (the phase 2 next to the phase 1, whose guard cancels) and D5 (the phase 0 chained to the guard of the phase 1) are also red. In W3, 14 of the 16 rows are red; the 2 green are `hurt103` and `hurt103_gateoff` (the interruption at the tick 103 comes after the end of the phase 1 at the tick 102, in the phase 2 where there is no guard and the pilot frees the item by itself). Plan: (w3) red; superset by C1, D4, D5.
4. **`ignore_pose`**: D3 (it plays the gate) and `full_table_gateoff` of W4 (its settings row has `StrikeDuringPose` true: the plan's own rule "every key whose row has it true, in every test that plays it" includes it; the plan's list omitted it). The two replays `hurt20` and `hurt31` in gate-off stay green (the interruption comes before the first strike at the counter 30).
5. **`registry_add`**: P5 is red by design (it asserts 31 keys), and the older test `NativeSpriteRegistryTests.DeactivateIndexes0And1` (code 1) is red too because it expects the key (E, 1) to be unregistered. The plan's "two pins" are the five sums, as the task says.
6. The proof of removal leaves `git diff` empty after each mutation (checked: only the two submodule markers appear in `git status`).

## 5. Suites (all green)

Seven disjoint partitions by namespace prefix (`suite/part.sh`), `--blame-hang-timeout 60s`, `--no-build`; Release with `-p:CustomAfterMicrosoftCommonTargets=skipcopy.targets` (build and test), then Debug (built last, copies the DLL). Each partition under the 10 minutes of the harness. Total **8020** = 8014 (T1) + 6, 0 failure, 0 skipped, in Release and in Debug (`suite/release.summary`, `suite/debug.summary`): 635 + 332 + 598 + 1331 + 619 + 2274 + 2231. The suites rewrote the line ends of the four `docs/hero-trace-389-*.txt`: `git diff --ignore-cr-at-eol --quiet -- docs/` clean, restored by `git checkout`, never indexed. `cmp` of `Alundra/bin/Debug/net9.0-windows/Alundra.dll` and `.pdb` against `alundra-project/`: identical. `python -B tools/dll-structure/check_names.py --rules`: 0 finding (the one warning is old: `TextBoxGpu.cs`).

## 6. Left for the next task

T3 (ADR, plan, the 48 mutants ported with their killer tests, two fresh verifiers).
