# E20.h4e1 T3 - the mutants (results)

Run on the branch `chantier/theme2-attaques-objets` from the HEAD `4df51512` (T2), 2026-10-29. Plan: `docs/plan-e20-heros.md` section 1.31.7, T3. Script `mutation_proof.py` (real edits of the C# source applied by script, the targeted suite run in Release with the neutralised copy, the source restored; filter `WindTome1|TargetQuery`, 117 tests = 86 + 31; `git diff` empty after each, written at the end of each `<name>.txt`).

## 1. Verdict

**54 mutants, 54 killed, 0 survivor.** The plan asked for at least 30. They port the families of the model (`disc/out/mutants.txt`, 45 mutants) where the C# has the counterpart, the critic's four (`ground_check_off`, `floor_on_ground`, `floor_strict`, `floor_shifted`) and the key / sort / query mutants. The 11 mutations of the T2 proof of removal (`t2/`) are not repeated. Killer tests are the ones the plan names; the second column is the number of red tests, the third the test groups that are red (D = `WindTome1DriverTests`, W = `WindTome1WorldTests`, P = `WindTome1ProductionTests`, Q/T/C = the h4b1 / DistanceKey / table / cancellation tests).

| Mutant | Red | Red test groups |
|---|---|---|
| `count_zero` | 1 | P3 |
| `dir_1` | 2 | D1, D2 |
| `draw_order_swapped` | 48 | D1, D2, D8, P1, P3, P4, P6, W10, W1 ... |
| `end_no_phase` | 40 | D1, D6, P1, P2, P3, P6, W10, W1, W1b ... |
| `end_one_call_late` | 40 | D1, D6, P1, P2, P3, P6, W10, W1, W1b ... |
| `far_continues` | 3 | D1, D7c, W7 |
| `fire_every_tick` | 59 | D1, D6, P1, P2, P3, P4, P6, W10, W1 ... |
| `floor_on_ground` | 5 | D1, D8, P6, W10 |
| `floor_shifted` | 3 | D1, D8, W10 |
| `floor_strict` | 5 | D1, D8, P6, W10 |
| `forcez_4` | 23 | D1, D2, D8, P3, W5, W6, W7, W8 |
| `gate_off` | 39 | D3, W10, W1, W2, W3, W4, W5, W6, W7 ... |
| `ground_check_in_target` | 1 | D8 |
| `ground_check_off` | 5 | D1, D8, P6, W10 |
| `guard_no_return` | 7 | C1, D1, D3, D4, D5, W3 |
| `guard_result_ignored` | 5 | C1, D1, D3, D4, D5 |
| `key_dy_only` | 34 | D1, D7a, D7c, W6, W7, Q1, Q2, Q3, Q4 ... |
| `key_shift_logical` | 3 | Q1 |
| `last_ignored` | 4 | D1, D5, D7d, W8 |
| `last_not_cleared_random` | 21 | D1, D2, D5, D7d, D8, P3, W5, W7, W8 |
| `last_not_set` | 33 | D1, D2, D3, D5, D7a, D7b, D7c, D7d, D8 ... |
| `last_only_if_spawned` | 2 | D1, D2 |
| `near_le` | 5 | D1, D7a |
| `near_unsigned` | 1 | D1 |
| `offset_wrong` | 48 | D1, D2, D8, P1, P3, P4, P6, W10, W1 ... |
| `one_draw` | 55 | D1, D2, D8, P1, P2, P3, P4, P6, W10 ... |
| `other_phase_finishes` | 2 | D1, D4 |
| `phase0_keeps_last` | 2 | D1, D5 |
| `phase2_guard` | 38 | D1, D4, P1, P2, P3, P6, W10, W1, W1b ... |
| `phase2_inverted` | 40 | D1, D4, P1, P2, P3, P6, W10, W1, W1b ... |
| `pivot_signed` | 2 | D1, Q5 |
| `q_inclusive` | 23 | D2, D3, D5, D7a, D7b, D7c, D7d, D8, P3 ... |
| `q_mask2` | 60 | D1, D2, D3, D5, D7a, D7b, D7c, D7d, D8 ... |
| `q_no_b4` | 1 | Q3 |
| `q_no_blocked` | 1 | Q3 |
| `q_no_c1cc` | 21 | P3, W5, W6, W7, W8, Q3 |
| `q_no_c1d0` | 1 | Q3 |
| `q_no_fiche` | 4 | D1, Q1, Q2, Q3 |
| `q_no_status` | 2 | Q3 |
| `q_resp_c0` | 4 | D1, Q1, Q2, Q3 |
| `q_sort2` | 16 | D1, D7c, W6, W7, Q1, Q2, Q4, Q5 |
| `q_sort_stable` | 10 | D1, W6, Q1, Q2, Q4 |
| `q_type10` | 1 | D1 |
| `rand_z_64` | 47 | D1, D2, P1, P3, P4, P6, W10, W1, W1b ... |
| `scale_swapped` | 48 | D1, D2, D8, P1, P3, P4, P6, W10, W1 ... |
| `settings_ignored` | 5 | D1, D7c, W6, W7 |
| `swap_le` | 5 | D1, W6 |
| `table_first_31` | 25 | T1, D1, D3, D6, P1, P2, P3, P4, P6 ... |
| `table_loop_lt` | 70 | D1, D2, D3, D5, D6, D7a, D7b, D7c, D7d ... |
| `target_xy_swapped` | 31 | D1, D2, D5, D7a, D7b, D7c, D7d, P3, W5 ... |
| `target_z_64` | 22 | D1, D2, P3, W5, W6, W7, W8 |
| `z_gate_off` | 3 | D1, D7b, W7 |
| `z_ge` | 3 | D1, D7b, W7 |
| `z_limit_60` | 3 | D1, D7b, W7 |

## 2. Notes

- `swap_le` (the swap taken at `i <= j` in the sort): run with the filter `WindTome1` it gives 5 red (D1 and the four `six_*` of W6); run with the filter `Combat.TargetQuery` it crashes the test host (`TargetQueryTests.Q4`, a stack overflow, `swap_le_targetquery_filter.txt`), which is a kill too. In the combined filter of the table the host crashes before the report, which is why `swap_le.txt` comes from the `WindTome1` run.
- Not ported, with the reason: the model's "last target by reference" (D-H4E1-2 stores a case number, no reference exists; the equivalent mutants `last_ignored` and `last_not_set` are killed by D5, D7d and W8 `slot_reuse`); `guard_accepts_34`, `guard_no_slope`, `guard_no_cancel` as such (the guard is `PlayerManager.TomeSlopeGuard`, shared with the other tomes and outside the slice: its effect on the pilot is mutated by `guard_result_ignored` and `guard_no_return`, killed by C1, D1, D3, D4, D5, W3; the T2 `guard_neutral` too); the model's `q_status_2_only`, `q_status_1_to_3`, `q_no_b4` variants of the status byte are covered by `q_no_status`, `q_no_b4`.
- The weakest kills (one test each) are single-purpose by design: `ground_check_in_target` by D8, `count_zero` by P3 (the production entry must take `StoredCount`), `q_type10` by the 800 vectors of D1, `q_no_blocked` / `q_no_c1d0` / `q_no_b4` by Q3 (the h4b1 vectors). Each is a real kill; no test was added.
- A first run of `key_shift_logical` reported no summary (a host failure, not a result); the rerun gave 3 red (Q1). Both outputs were overwritten by the rerun.
- No test was added in T3 and no test moved: no survivor to answer for.
