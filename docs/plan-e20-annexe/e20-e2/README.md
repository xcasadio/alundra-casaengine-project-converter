# E20.e2 - the steps and the dust of the hero

Annex of `docs/plan-e20-heros.md` section 1.27c. `../e20-e2-disc/` is the reading of 2026-10-27 (deposited by T0).

- `oracle/`: the oracle of the slice. `base/` is the E20.d harness (byte for byte `../e20-d/oracle/base`); `dust_probe.py` and `sand_probe.py` come from the reading (one path line changed in the first); `e2_oracle.py` replays the groups G1 to G10 and W1 to W10 through the pool of effect slots with one log per tick
  (`<group>/<scenario>.dust.txt`), `e2_extra.py` the 22 scenarios in the same format and the extra keys X1 to X8, `e2_support.py` the floor under a hero resting on a solid entity. Usage in the heading of each script; always `python -B -I`, from a copy (the scripts write next to themselves or to the folder they are given).
- `t0/`: the T0 of the slice (2026-10-30, no code): `results.md` (the verdict, the measures, the probes, the inventory, the findings for the plan), `predictions.md` (written before the probes), `replay/` (the manifests of the two runs, the outputs of the first run, `manifest.py`), `probes/` (the throwaway probe test kept as
  `.cs.txt`, the throwaway seam and wiring as patches, the rows), `inventory/` (the seven partitions of the run with the throwaway wiring and the list of the 27 failing cases), `suite/` (the seven partitions of the Release suite at the starting HEAD and their summary).

`SHA1SUMS` lists every file here except itself.
