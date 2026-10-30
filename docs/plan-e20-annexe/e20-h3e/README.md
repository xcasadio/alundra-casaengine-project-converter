# E20.h3e - the bomb arcs: the gift and the secret rock 0x95 of map 10, the Beannoid, the lid, the rock and the grass of map 14 (2026-10-29)

Provenance: read-only reading of 2026-10-29 for `docs/plan-e20-heros.md` sections 1.30.4c (E20.h3e1) and 1.30.4d (E20.h3e2). Repository read
at `1d3b049f` (the slice E20.h1 then in execution; the DLL read with `git show` at that commit); binary `ALUN_CD.EXE` (France), SHA-1
`a705f8dab665645af5dfaf8fb348c7926b5caa58`. Nothing in the repository or the binary was changed.

- `disc/`: the reading (`report.md`, the agent's final message, kept verbatim, in French; `FILES.txt`, its own index), its bench (`bench/`: a copy of
  the bomb benches of `e20-h3/bin/run`, `e20-h3/critic/run`, `e20-h3a` and `e20-a362-disc/critic/src`, plus its new scripts `k_rock95.py`,
  `vec95.py`, `model_rock.py`, `k_bean_bomb.py`, `k_grass_loot.py`, `k_grass_real.py`, `k_hop.py`, `k_child.py`, `k_rock_throw.py`), its map
  decoders and scans, its runners (`run_all.sh`, `run_extra.sh`), its outputs (`out/`: the decoded maps 10 and 14, the flag scans) and its keys
  (`keys/runA`, `keys/extraA`, `keys/replay`).
- `critic/`: a fresh adversarial critic with its own disassembly and models (`check.md`, its final message). **Its verdict prevails**: the
  carrying facts CONFIRMED; four corrections and the gaps measured (the thrower hurt by its own bomb, the throws on map 14, the Beannoids near the
  rock of map 14, the loot seeds), its bench (`bench/`: the bomb bench assembled from the annex and its scripts `c_*.py`), its outputs (`out/`), the
  manifests and logs of its replay of the reading's keys (`keys/`) and the loot keys on the real grass of map 14 (`keys/grass_seeds/`).

Left out: the second runs, byte-identical (`keys/runB`, `keys/extraB`: their manifests are in the reading's `keys/runA/MANIFEST.md5` and the
critic's `keys/mine_*_manifest.txt`), the raw copies the reading's bench was assembled from (`h3bin/`, `h3critic/`, `work/`), the HEAD copies
(`head/`) and from the critic its replay bench (`replay/`), its key reruns (`keys/runA`, `runB`, `extraA`, `extraB`, identical to the reading's) and
its copies of the reading's scripts (`disc_scripts/`, SHA-1 checked). The scripts read the binary and `data-extracted/` at the absolute paths they
name (outside the repository) and write on stdout or next to themselves: rerun them from a copy, never in place. `SHA1SUMS` lists every file here.

## Second oracle round (2026-10-30), read-only, at HEAD `f2a8dcb7`

The review of revision 0 of both slices asked for measurements; this round provides them. Nothing in the repository or the binary was changed.

- `r2-m10/`: map 10, one integrated key per departure (the real rock record 104 created by the real `0x8003A1B8`, its program C[75] read by
  the real executor `0x8004205C`, the child born by the real `0x8B`, the real pickup and money, the 22 map events running): `report.md` (the
  agent's final message, kept verbatim, in French), `bench/` (its scripts `m10lib.py`, `m10run.py`, `m10_dep.py`, `m10_gift.py`, `m10_sword.py`,
  `m10_reload.py`, `m10_block.py` and the table builders, on a copy of the h3e bench), `h3critic/` (the copy of `e20-h3/critic/run` its bench
  imports, `my_maps.py` adapted), the runners (`run_all.sh`, `run_scan.sh`, `run_nopress.sh`, `run_deps.sh`, `run_walks.sh`), the keys
  (`keys/A`: `dep_*.txt` and `dep_*.tsv` - a `.tsv` line is the tick t + 2 -, `gift_*`, `sword_*`, `reload_*`, with `MANIFEST.md5`;
  `keys/scanA`, `keys/nopressA`, `keys/extraA`) and the per-departure tables (`tables/`, every row citing its `.tsv` line).
- `r2-m10-critic/`: its fresh critic (`check.md`, its final message; **its verdict prevails**): every key replayed byte for byte, 349 table rows
  checked against their files, two corrections (C1: an opening that hurts Alundra from the south lets her pick the child up; C2: the pickup
  rule, the overlap of the boxes stored at the end of the previous tick, `crit/pickrule.py`, 36/36 and 18/18 keys), C3 (the child's statuses
  after a pickup depend on the message window, not modelled), and its added keys (`keys/hurtpick`, `keys/pick`, `keys/allspawn` - the 14 records
  born at load created by the real function, keys identical -, `keys/seed`, `keys/sword`, `keys/rng_*`).
- `r2-m14/`: map 14 on its real cells (`report.md`, `bench/`, `h3critic/`, `out/` with `MANIFEST.md5`, 372 files): the Beannoid under a bomb
  posed by the interface (its fuse cut to 2), its recoil per side, its zone edges (the north edge cut short by a terrain step), the loot decided
  at the creation (record 1 of `ArcRun` holds `0x47`, the type 101), the grass of the real cluster, the rock approached from the east, the lid.
- `r2-m14-critic/`: its fresh critic (`check.md`; **its verdict prevails**): every value replayed byte for byte, three recommendations corrected
  (the medium heart gives `max(1, HpMax / 4)`; the departures near a step edge; the child's birth height, measured at 144.0) and its added
  measurements (`mine/`, `out/`, with `MANIFEST.md5`); its runners `run_critic.sh` and `run_loot.sh` reproduce the report's outputs with the
  report's names (the report's own `run_all.sh` does not, `check.md` section 1).
- `r2-main/`: one measurement of the main session (`arc_rock_combined.py`, run twice from the bench of `r2-m14`, outputs `_A` and `_B`
  identical): the two rock arcs of E20.h3e2 exactly as the plan writes them, in one run each; and `m10_reload_nopick.py` (run twice from the
  bench of `r2-m10`, `reload_nopick_reload_*` and `reload_nopick_noreload_*`, `_A` and `_B` identical): the arcs (r5) and (r4d) of E20.h3e1 with a
  phase 1 without a pickup (a copy of `m10_reload.py` with the return walk of phase 1 removed).

Left out: the byte-identical second runs (`r2-m10/keys/B`, `scanB`, `nopressB`, `extraB`; from the critic of map 10 its replays `keys/A`, `B`,
`scanA`, `scanB`, `nopressA`, `nopressB` and `blockB.txt`, identical to the report's; their manifests are kept) and the HEAD copies (`head/`). The
runners name their own folder by an absolute scratchpad path (the variable `S` or `C`) and the benches read the binary and `data-extracted/` at
absolute paths: rerun them from a copy, the leading path set to the copy, never in place. `SHA1SUMS` lists every file here.

