# E20.h3d - the magic pot (A20 and C74)

Annex of `docs/plan-e20-heros.md` section 1.30.4b. `../e20-h3cd-disc/` is the reading of 2026-10-27; `../e20-h3c/` is the slice before.

- `t0/`: the T0 of the slice (2026-10-31, no code, STOP at the probe P2): `results.md` (the verdict, the replays, the sequence of the preset on the real cells of the map 144, the probes, the contradiction and the fork), `predictions.md` (written before the probes), `replay/` (`replay.sh`, `manifest.py`, the outputs of the first run, the manifests of the two runs, `compare.txt`), `oracle/` (the scripts of this slice: `my_goldens_pot_extra.py`, `my_goldcheck_pot_extra.py`, `my_potwalk_nowake.py`, `h3d_m144.py`), `probes/` (the throwaway probe test kept as `.cs.txt`, the rows in `out/`), `suite/` (the seven partitions of the Release suite at the starting HEAD and their summary).
- `t0bis/`: the T0 bis (2026-11-02, no code, every probe holds): `predictions.md`, `results.md` (the full key of (w6), P1 to P7 on the real pot marked, the list recounted by execution: the seven pins), `oracle/` (`h3d_m144_full.py`, the filter and the comparison scripts), `replay/`, `probes/` (the throwaway probe classes and the throwaway `MagicPotAi` as `.cs.txt`, the rows in `out/`), `suite/` and `suite_wired/` (the eight partitions at the starting HEAD and with the throwaway wiring).
- `keys/`: the keys and vectors of the slice: `goldens_pot.json` (50 vectors), `goldens_pot_extra.json` (the new vectors), `potjump_*.txt`, `walk_a.txt`, `walk_early135.txt`, `walk_nowake.txt`, and `m144_*.txt` (for the recipe only, the oracle of no test), `m144_full_hold25.txt` (T0 bis (a0): one line per tick from the t1, the key of (w6); made on the oracle seeded by D-H3E0B-2).

`SHA1SUMS` lists every file here except itself.
