# E20.h4e2 T3 - results (the whole suite, the mutants, the ADR)

Start HEAD `16e24114` (branch `chantier/theme2-attaques-objets`, 2026-10-31), plan `docs/plan-e20-heros.md` section 1.31.8 revision 1.3. No code was changed in this pass (nothing under `Alundra/`, `Alundra.Tests/`, `CasaEngineMonogame/`, `alundra-datas-analyser/`, `data-extracted/`, `tools/`); `git diff` of `Alundra/` and `Alundra.Tests/` is empty after every mutant.

## 1. The suite

Release (copy neutralised), seven disjoint partitions (`suite/part.sh`, `suite/release.summary`), `--blame-hang-timeout 60s`: 635 + 332 + 812 + 1 923 + 924 + 2 285 + 2 459 = **9 370 tests, 0 failure**. Then the Debug build (last, without the neutralised copy, 0 error) and the same partitions (`suite/debug.summary`): the same counts, **0 failure**. Counts equal the end of T2 (no test added or moved). The suites rewrote the line ends of the four `docs/hero-trace-389-*.txt`: `git diff --ignore-cr-at-eol --quiet -- docs/` true, restored by `git checkout`, never indexed (the traces are unchanged).

- `cmp` of `Alundra/bin/Debug/net9.0-windows/Alundra.dll` and `.pdb` against `alundra-project/Alundra.dll` and `.pdb`: identical.
- `python -B tools/dll-structure/check_names.py --rules`: 0 finding (the old `TextBoxGpu.cs` warning only).

## 2. The mutants

47 real mutants (`mutants/mutants.py`, applied by text replacement, built in Release with the copy neutralised, restored from byte copies; `mutants/summary.txt`, the red lists `mutants/<id>.red.txt`, `table.md`). Filter of each: every `WindTome2` class and `SpellSine` (142 tests); 479 tests (the filter of T2) for the two registry mutants. Result: **45 killed, 2 survivors, both the equivalents the plan declares** (the phase 1 chained in the phase 0, F3; `y < 1` replaced by `y < 0` in `GetDirectionToTarget`, the line 0 of the table is 0): 142/142 pass for both. No survivor to cover, no test added.

Families of the plan and the killers (details in `table.md`): the window +-1 and X/Y swapped (K1, K2, W2); `Math.Abs` on dx and on dy, the stop at the first outside the window (D8), all the results pushed, `+=` on X and on Y (K2); the shifts 8 and 9, the factor 3, the direction shift, the tables swapped (K1, K2, E1); the mask `ClassA` replaced by 5 or 8 and the type `& 7` (K1, K4, K2); integer pixels (K1, K2); 15 effects, the effect 19, the bounds of the draws, the forces (C1, C2); the third draw unconditional (C2, the full reservoir); the cancellation count exclusive, the status, the blocker, the Z without +1, any type, `Emit` instead of `CreateNow` (C1, C2, D3, W7); `(C, 65)` registered for 154 and another code (registry tests, E1, P5); the guards removed in phases 0 and 1, the identity by slot alone, inverted, the phase 2 guarded (D1, D3, D4, D5, W-tests).

Mutants of the plan's list not rerun here: `Register` removed, the three entries back to the stubs, `Cancel`, `Drive` and `TornadoTick` neutralised (the proof of removal, done in T2 `t2/mutants/`); "C65 at the tick of birth" has no one-line mutation (it is the order of the world pass, read by (e1) and (w1) at every tick of the keys). The "reset of the other candidates" mutant of the plan has no counterpart in the code (the push is an assignment on the first candidate only; `push_x_accumulates` and `all_candidates_pushed` cover both neighbours).

## 3. ADR

`docs/decisions/0119-...md` (the number recounted on every branch: the highest was 0118; the index updated).

## 4. Deviations

None from the plan. The two verifiers fresh of the plan's title are the main session's.
