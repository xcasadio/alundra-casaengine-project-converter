# E20.h4e2a T2 results

The executor of T2 ended its turn on "Waiting for the partitions to finish" and left nothing in the tree: no result, no commit, no mutant applied, no Debug build. The
acceptance was measured by the first fresh verifier, on an isolated copy of the same code (`bc16cecf`, 883 tracked files of `Alundra` and `Alundra.Tests` compared to HEAD, line
endings normalised, `bad 0` at the copy and after the mutants). Its logs are filed here: they are the evidence of this task. The main session then built Debug in the repository.

## Suites

Seven partitions (`suite/part.sh`, `--blame-hang-timeout 60s`): 635 + 332 + 598 + 1 332 + 905 + 2 285 + 2 251 = **8 338 tests, 0 failure**, in Release (copy neutralised) and in Debug
(`suite/part*.Release.txt`, `suite/part*.Debug.txt`). That is the 8 327 of the starting HEAD plus the 11 new tests: no existing test moved, as the empty predicted list said.

## Mutants

Real, one build and the targeted suite per mutant, undone (`mutants/mut.py.txt`, `mutants/mut_*.txt`). Every one is killed by (d1); its mismatch count equals `check_fix.txt`.

| Mutant | Mismatches of (d1) | `check_fix.txt` |
|---|---|---|
| the greatest compared signed | 2 230 | 2 230 |
| arithmetic shift of X | 704 | 704 |
| arithmetic shift of Y | 1 161 | 1 161 |
| `Math.Abs` | 1 071 (applied to X alone) | 2 231 (both components) |
| the opposite of Y removed | 15 353 | 15 353 |
| threshold `<=` | 251 | 251 |
| X and Y swapped | 34 555 | 34 555 |
| `y < 0` instead of `y < 1` | 0, 11 of 11 green: the declared equivalent (line 0 of the table is 0) | 0 |

`mutants/mut_red-before.txt`: the port of `c97fb0d0` under the tests of HEAD: 10 failures, 1 pass; (d1) exactly `2220 mismatches out of 39277`, (d2) nine red, (d3) green.

## The Debug build, in the repository (2026-10-30, 11:07)

`dotnet build -c Debug` in `Alundra.Tests`: 0 error. `cmp Alundra/bin/Debug/net9.0-windows/Alundra.dll alundra-project/Alundra.dll`: identical. `ScriptHelperDirectionTests` in Debug
by `--no-build`: 11 of 11. `check_names.py --rules`: 0 finding, the old warning of `TextBoxGpu.cs`. The four `docs/hero-trace-389-*.txt` have no diff.
