# E20.h3e0 T2 - the ADR and the replay

Run on the branch `chantier/theme2-attaques-objets` from the HEAD `fa66526d` (T1 code commit), 2026-10-31. Plan: `docs/plan-e20-heros.md` section 1.30.4b1 (READY), T2. Nothing under `CasaEngineMonogame/`, `alundra-datas-analyser/`, `data-extracted/`, `tools/` was changed; `alundra-project/` only received the Debug DLL deposit.

## ADR

`docs/decisions/0120-...md` (ADR-0120, Accepted, 2026-10-31), index line added to `docs/decisions/README.md`. The number was recounted on every local branch (`git ls-tree` of `docs/decisions/`): the last number anywhere is 0119, so 0120 is free (h4f1, paused, took none). D-E19-13 (ADR-0018) is not replaced.

## Replay of the probes

`H3e1T0ProbeTests.cs.txt` copied to `Alundra.Tests/Arcs/H3e1T0ProbeTests.cs`, Release build (copy neutralised), the 34 probe tests run (34 passed), the file removed right after (`git status` shows no trace of it). `probes/dep_*.txt` are the per-tick rows of the 15 departures it wrote.

- `cmp_dll_key.txt`: `cmp_dll_key.py` on the twelve departures of `disc/exp.sh`, against `keys/A`. Compared with `../disc/cmp_C.txt` with the line ends normalised (`tr -d '\r'`): **identical** (`diff` empty). The money column is identical on every departure; the only column outside the planned differences is the ground flag of the child at its birth tick (O-H3E0-1), as in `cmp_C.txt`.
- `pick_offline_dll.txt`: `pick_offline.py dll` on the 15 departure files: the tick of the gain of the DLL equals the rule C2 (`C2 both-prev`) on every departure that has a gain (r3a 313, r3b 354, east153 325, east156 322, east161 316, east163 316), and the departures with no gain in the key have none in the DLL (r2a, r2b, r2c, r4b, r4c, h1, east164, east180, r4a). The keys give the same ticks (`../../h3e1/t0/probes/pick_offline.txt`, rows `dep_*.tsv`); (east180: the key and the DLL both have no gain; the DLL had one at 322 before the code).

## The suite

Seven disjoint partitions (`suite/part.sh`, from `docs/plan-e20-annexe/e20-h4e1/t2/suite/part.sh`), `--blame-hang-timeout 60s`, `--no-build`; Release with the neutralised copy (build and test), then Debug (built last, deposits the DLL).

| partition | failed | total (Release) | total (Debug) |
|---|---|---|---|
| 1 | 0 | 643 | 643 |
| 2 | 0 | 332 | 332 |
| 3 | 0 | 812 | 812 |
| 4 | 0 | 1923 | 1923 |
| 5 | 0 | 924 | 924 |
| 6 | 0 | 2290 | 2290 |
| 7 | 0 | 2459 | 2459 |
| **sum** | **0** | **9383** | **9383** |

Equal to the T1 count (9370 + 13). The suites rewrote the line ends of the four `docs/hero-trace-389-*.txt`: `git diff --ignore-cr-at-eol --quiet` on them and on `docs/intro-trace-389.txt` is clean (the intro trace has no diff at all), the four traces restored by `git checkout`, never indexed.

`cmp` of `Alundra/bin/Debug/net9.0-windows/Alundra.dll` and `.pdb` against `alundra-project/`: identical. `python -B tools/dll-structure/check_names.py --rules`: 0 finding (the one warning is old: `TextBoxGpu.cs`).

The mutations of T3 were not run (they are the verifier's).
