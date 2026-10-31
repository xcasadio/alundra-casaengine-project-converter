# E20.h3d - the magic pot (A20 and C74)

Annex of `docs/plan-e20-heros.md` section 1.30.4b. `../e20-h3cd-disc/` is the reading of 2026-10-27; `../e20-h3c/` is the slice before.

- `t0/`: the T0 of the slice (2026-10-31, no code, STOP at the probe P2): `results.md` (the verdict, the replays, the sequence of the preset on the real cells of the map 144, the probes, the contradiction and the fork), `predictions.md` (written before the probes), `replay/` (`replay.sh`, `manifest.py`, the outputs of the first run, the manifests of the two runs, `compare.txt`), `oracle/` (the scripts of this slice: `my_goldens_pot_extra.py`, `my_goldcheck_pot_extra.py`, `my_potwalk_nowake.py`, `h3d_m144.py`), `probes/` (the throwaway probe test kept as `.cs.txt`, the rows in `out/`), `suite/` (the seven partitions of the Release suite at the starting HEAD and their summary).
- `keys/`: the keys and vectors of the slice: `goldens_pot.json` (50 vectors), `goldens_pot_extra.json` (the new vectors), `potjump_*.txt`, `walk_a.txt`, `walk_early135.txt`, `walk_nowake.txt`, and `m144_*.txt` (for the recipe only, the oracle of no test).

`SHA1SUMS` lists every file here except itself.
