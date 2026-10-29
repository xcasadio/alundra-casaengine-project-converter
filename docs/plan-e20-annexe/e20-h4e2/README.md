# E20.h4e2 - wind 2 (item 0x32): the driver 0x80036218, the tornado C65 and the cancel 0x80034EC4 (2026-10-29)

Provenance: read-only discovery of 2026-10-29 for `docs/plan-e20-heros.md` section 1.31.8. Repository read at `ab73d797` (the critic at
`028e697a`, the slice E20.h4e1 then in execution; no file the discovery reads changed); binary `ALUN_CD.EXE` (France), SHA-1
`a705f8dab665645af5dfaf8fb348c7926b5caa58`. Nothing in the repository or the binary was changed.

- `disc/`: the discovery (`report.md`, the agent's final message, kept verbatim, in French; `README.txt`, its own layout and rerun notes), its
  listings (`lst/`), models and vector tools (`tools/`, `w2model.py`, `vec_wind2.py`, `vec_selftest_w2.py`, `push_model_check.py`), the three
  vector files (`vec_final1/`, `vec_final1.md5`), the 69 world keys (`keys/`, `keys_manifest.txt`), the corrected h4 bench with the wind-2 bench
  (`h4o/`, `wind2_lib.py`, `wind2_make_keys.py`), the e20-h4b vector machine copy (`vech/`), the e20-h4e1 templates (`e1/`), the push check
  (`push_check/`) and the corpus scan (`maps_scan.json`).
- `critic/`: a fresh adversarial critic with its own disassembler and models (`check.md`, its final message; `mine/`). **Its verdict prevails**:
  every binary fact CONFIRMED, the keys and vectors replayed identically; seven corrections (the DLL direction port at `int.MinValue`, the corpus
  count, 989 of the 2 000 driver vectors only concern item 0x32, the walls and O-H4D2-1, mutants no vector kills, a sixth registry pin, the order
  after E20.i2b), applied in the plan.

Left out: the second runs, byte-identical (`keys_run2/`, `vec_final2/`: their logs and MD5 are kept), the regenerated fire-1 keys of the bench
fidelity check (`replay_fire1/`, its log kept), and from the critic its copies of the h4d2 harness and of the discovery scripts (`base/`, `his/`),
its reruns (`keys_r1/`, `keys_r2/`, `vec_r1/`, identical; its manifests kept) and its vector pickles (`mine/*.pkl`, 32 GB). The critic's scripts
read absolute paths of its working folder and its pickles: they are not rerun, their outputs are kept. The discovery's scripts read the binary at
the absolute path they name (outside the repository) and write next to themselves: rerun them from a copy, never in place. The MD5 of the key
manifest depends on the line endings: compare the 69 per-file MD5. `SHA1SUMS` lists every file here.
