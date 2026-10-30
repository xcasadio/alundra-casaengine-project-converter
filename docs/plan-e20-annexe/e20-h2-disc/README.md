# E20.h2 - the reading of the sand cape (item 0x20, states 0x20 to 0x24), deposited by T0 (2026-10-30)

Provenance: read-only discovery of 2026-10-24 for `docs/plan-e20-heros.md` section 1.30.6 (HEAD of the reading `86d421b5`), deposited here as it was in the scratchpad of the main session
(`scratchpad/t2-cape/`), without the `__pycache__` folders; nothing was edited. Binary `ALUN_CD.EXE` (France), SHA-1 `a705f8dab665645af5dfaf8fb348c7926b5caa58`.

- `report-main.md`: the reading (in French, kept verbatim). `critic-main.md`: the fresh adversarial critic (its verdict prevails where it contradicts the report: the slope 3 is the minimum of the four corners,
  the preset of the map 19 (46, 30) is on a current, the question Q-H2-2 was already settled by Q-H3-4, the sources of the object and the two sites `0x8A` of the maps 10 and 331).
- `oracle/`: the copy of the E14.a oracle (the MIPS machine over the binary) and the cape scripts (`cape_oracle.py`, `cape_units.py`, `cape_terrain.py`, `cape_speed*.py`, `cape_extra.py`) with the outputs of the
  reading in `oracle/out_cape/`. `critic/oracle/`: the critic's own interpreter and checks (`my_units.py`, `my_overlap.py`, `my_pilot.py`, `my_wall.py`). The scripts read the binary and the extracted data at the
  absolute paths they name (outside the repository) and write next to themselves: rerun them from a copy (`python -B -I runw.py <script> <outdir>`), never in place.
- `listings/`: the disassembly of the functions of the cape; `out/`, `t_*.py`, `corpus.py`, `gp_census.*`: the data censuses (slope 3 cells, sources of the object, readers of `[0x80127164]`).

`SHA1SUMS` lists every file here. The T0 of the slice (results, replays, probes) is in `../e20-h2/t0/`.
