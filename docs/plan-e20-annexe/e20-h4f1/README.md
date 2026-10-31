# E20.h4f1 - water 1 (item 0x2D): the driver 0x80035790, the orbs C75, the heal 0x80032F84 and the cancel 0x80034C54 (2026-10-29)

Provenance: read-only discovery of 2026-10-29 for `docs/plan-e20-heros.md` section 1.31.9. Repository read at `ab73d797` (the critic at
`c153d50b`, the slice E20.h4e1 then in execution; no file the discovery reads changed); binary `ALUN_CD.EXE` (France), SHA-1
`a705f8dab665645af5dfaf8fb348c7926b5caa58`. Nothing in the repository or the binary was changed.

- `disc/`: the discovery (`report.md`, the agent's final message, kept verbatim, in French), its bench, models and vector tools (`w/`: the
  corrected h4 bench with `water1_lib.py` and `water1_make_keys.py` in `w/h4o/`, the e20-h4b vector machine in `w/vech/`, `w1model.py`,
  `vec_water1.py` and `vec_selftest_w1.py` in `w/tools/`, the h4d2 listings in `w/lst0/`), its checks (`scripts/`), its outputs and manifests
  (`out/`: `keys_manifest.txt`, `vec_manifest.txt`, `selftest.log`, `mapping_scan.txt`, `keysum_all.txt`), the 50 world keys (`keys/`) and the five
  vector files (`vec/`). Its listings of the water code are those of `e20-h4/work/lst/`.
- `critic/`: a fresh adversarial critic with its own reader and models (`check.md`, its final message). **Its verdict prevails**: every carrying
  fact CONFIRMED, the 50 keys, the five vector files and the 86 mutants replayed identically; six corrections and five gaps, with five new keys
  (`ckeys/edge_w40.json`, `clock/lock200.json`, `clock/lock342.json`, `clock/lockfull100.json`, `cjump/jump200.json`; `ckeys/` also holds two
  unused variants), applied in the plan.

Left out: the second runs, byte-identical (`keys_run2/`, `vec_run2/`: their logs and manifests are kept in `out/`), a trial run of the circfix key
(`keys_x1/`, `keys_x2/`, the key itself is in `keys/`), the discovery's copies of HEAD files (`head/`), and from the critic its rerun of the keys
and vectors (`keysA/`, its manifest kept as `keysA_manifest.txt`; `vecA/`), its double runs (`ckeys2/`, `clock2/`, `cjump2/`: their MD5 are in
`check.md` section 5), its copy of the discovery's `w/` and `scripts/` (identical) and of `PlayerManager.cs`. The critic's scenario scripts expect
the bench at `./w/h4o/`: copy `disc/w/` next to them. The scripts read the binary at the absolute path they name (outside the repository) and
write next to themselves: rerun them from a copy, never in place. `SHA1SUMS` lists every file here.
- `t0/`: the T0 of the slice (2026-10-31, `docs/plan-e20-heros.md` section 1.31.9): the replays of the discovery's scripts from copies (two executions), the counts, the predictions written before the probes of the DLL, the throwaway probe test (`.cs.txt`, never code), the comparators and their output, the predicted list of the tests that move, `results.md` (the verdict and the findings). `SHA1SUMS` of the folder lists the files of `t0/`.
