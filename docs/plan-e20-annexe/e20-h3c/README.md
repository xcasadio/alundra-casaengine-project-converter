# E20.h3c - the beans in the hands

Annex of `docs/plan-e20-heros.md` section 1.30.4a. `../e20-h3cd-disc/` is the reading of 2026-10-27 (deposited by T0); the bomb and the beans of the first reading are in `../e20-h3/`.

- `t0/`: the T0 of the slice (2026-10-31, no code): `results.md` (the verdict, the replays, the probes, the inventory, the findings for the plan), `predictions.md` (written before the probes), `replay/` (`replay.sh` and the outputs of the first run, the manifests of the two runs, `compare.txt`), `oracle/h3c_p2.py` (the landing of the thrown beans from the tiles (11, 16) and (11, 17) of the map 144, on the oracle of `../e20-h3/`),
  `keys/` (the new keys: the lock and the exit cell with the item 0x1F, the beans thrown into the deep water, the P2 rows), `probes/` (the throwaway probe test kept as `.cs.txt`, the two throwaway wirings as patches, the rows), `inventory/` (the seven partitions of the run with the first wiring, the list of failures and of reaches, the two partitions with the functional start), `suite/` (the seven partitions of the Release suite at the starting HEAD and their summary).

- `t1/`: the T1 of the slice (2026-10-31, phase A: the tests then `BeansAi`, no production caller): `results.md` (what is new, red before and green after, the suite, how each key is read, the deviations), `red-before.tsv` (the 68 cases against the skeleton, all red, with the first line of each message), `green-after.tsv` (the same 68, all green), `suite/` (`part.sh`, the seven partitions of the Release suite and their summary: 9 220 tests, 0 failure).

- `t2/`: the T2 of the slice (2026-10-31, phase B: the tests of production, then the wiring): `results.md` (the tests, the suite, the proof of removal, the deviations), `red-before.tsv`, `green-after.txt`, `mutants/apply.py` (the two real mutants M1 and M2), `suite/` (`part.sh`, the Release and Debug partitions, the two mutant runs and their failure lists).

- `t3/`: the T3 of the slice (2026-10-31, mutants and ADR): `results.md` (the suites in Release and Debug, 9 227 tests, 0 failure; the 20 real mutants and the equivalent Resync mutant), `mutants/` (`apply.py`, `run.sh`, `failures.txt`, `out/`), `suite/` (`part.sh`, the Release and Debug partitions and their summaries). ADR-0118.

- `t4/`: the fix of the finding F1 of the verifier (2026-10-31): `results.md` (the preset moves to the tile (11, 17), the test P4, the suite 9 229), `suite/` (the Release partitions), `probe/` (the throwaway probe and the traces of the verifier).

`SHA1SUMS` lists every file here except itself.
