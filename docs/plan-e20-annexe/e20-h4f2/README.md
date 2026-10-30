# E20.h4f2 - water 2 (item 0x2E): the table 0x8002357C, the full heal 0x80033274 and the shared driver 0x80035790 (2026-10-29)

Provenance: read-only discovery of 2026-10-29 for `docs/plan-e20-heros.md` section 1.31.10. Repository read at `1d3b049f` (the slice E20.h1
then in execution; the discovery and the critic read the DLL with `git show` at that commit); binary `ALUN_CD.EXE` (France), SHA-1
`a705f8dab665645af5dfaf8fb348c7926b5caa58`. Nothing in the repository or the binary was changed.

- `disc/`: the discovery (`report.md`, the agent's final message, kept verbatim, in French), its bench (`w/`: a copy of the corrected h4f1 bench
  `e20-h4f1/disc/w/`, byte-identical, plus `w/h4o/water2_make_keys.py`, `w/tools/w2model.py`, `vec_water2.py`, `vec_selftest_w2.py` and
  `c75_tuples.py`), its checks (`scripts/`), its outputs and manifests (`out/`: `keys_manifest.txt`, `vec_manifest_run1.txt`, `selftest_w2.log`,
  `classes2.txt`, `mapping_scan2.txt`, `c75_tuples.txt`, `orbit_check.txt`, `dll_largepotion_check.txt`, `SHA1SUMS_h4f2.txt`), the 85 world keys
  (`keys/`) and the three vector files (`vec/`).
- `critic/`: a fresh adversarial critic with its own disassembler and models (`check.md`, its final message). **Its verdict prevails**: every
  carrying fact CONFIRMED; seven corrections (C1 to C7) and four gaps, with 12 new keys (`xA/`, made by `crit_scen.py`, which expects the bench at
  `./w/h4o/`: copy `disc/w/` next to it), its scripts (`scripts/`) and outputs (`out/`).

Left out: the second runs, byte-identical (`keys_run2/`, `vec_run2/`: their logs and manifests are kept in `disc/out/`), the sequential replay of
three keys (`keys_seq/`, identical MD5), the integrity replay of four h4f1 keys (`h4f1_replay/`, the MD5 of its manifest), the discovery's copy of
the h4f1 critic (`critic-copy/`), and from the critic its reruns of the keys and vectors (`keysA/`, `keysB/`, `vecA/`, identical; their logs are
kept), its second run of the new keys (`xB/`, identical, its log kept), its copy of the discovery's bench (`w/`) and its HEAD copies (`dll1d3b/`). The
scripts read the binary and `data-extracted/` at the absolute paths they name (outside the repository) and write next to themselves: rerun them
from a copy, never in place. `SHA1SUMS` lists every file here.
