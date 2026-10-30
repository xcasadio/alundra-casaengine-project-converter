# E20.e2 - the steps and the dust of the hero

Annex of `docs/plan-e20-heros.md` section 1.27c. `../e20-e2-disc/` is the reading of 2026-10-27 (deposited by T0).

- `oracle/`: the oracle of the slice. `base/` is the E20.d harness (byte for byte `../e20-d/oracle/base`); `dust_probe.py` and `sand_probe.py` come from the reading (one path line changed in the first); `e2_oracle.py` replays the groups G1 to G10 and W1 to W10 through the pool of effect slots with one log per tick
  (`<group>/<scenario>.dust.txt`), `e2_extra.py` the 22 scenarios in the same format and the extra keys X1 to X8, `e2_support.py` the floor under a hero resting on a solid entity. Usage in the heading of each script; always `python -B -I`, from a copy (the scripts write next to themselves or to the folder they are given).
- `t0/`: the T0 of the slice (2026-10-30, no code): `results.md` (the verdict, the measures, the probes, the inventory, the findings for the plan), `predictions.md` (written before the probes), `replay/` (the manifests of the two runs, the outputs of the first run, `manifest.py`), `probes/` (the throwaway probe test kept as
  `.cs.txt`, the throwaway seam and wiring as patches, the rows), `inventory/` (the seven partitions of the run with the throwaway wiring and the list of the 27 failing cases), `suite/` (the seven partitions of the Release suite at the starting HEAD and their summary).

- `t1/`: the T1 of the slice (tests first, red before, on a skeleton): `results.md` (the verdict, the tests, the red and green lists, the existing tests that move, the deviations and the findings of the plan), `gen.py` (the generator of the rows of the pure tests, from the logs of T0), `oracle-x9/` (the new oracle key X9 for (f1), `../oracle/e2_extra.py x9`), `suite/` (the seven partitions against the skeleton: the counts and the failing tests), `validation/` (the throwaway implementation of the bodies that turned the new tests green, as a patch, never committed as code; the probe of the Z of an entity; the partitions that show the 27 cases of T0 (e) moving).
- `t2/`: the T2 of the slice (the code in three commits `042b412b`, `9df30764`, `9912b8eb`): `results.md` (the verdict, the commits, the 27 existing cases that moved and how each was rewritten, the deviations, the measures), `suite/` (the counts of the partitions after each step, the failing tests after T2a and after T2b).
- `t4/`: the correction after the verifier (commit `b43d76bd`): `results.md` (F1 the cape cases of (w5), A1 the axes of the forces, A2 deferred, A4 comments), `mut/fmut.py` (the real mutants, applied by script and undone).

`SHA1SUMS` lists every file here except itself.
