# E20.e2 - the reading of 2026-10-27 (deposited by T0 of E20.e2, 2026-10-30)

The read-only discovery of the steps and the dust of the hero (`CreatePlayerAnimationEffects`, `0x8002FB14-0x80030678`) and its fresh critique, as the session that wrote section 1.27c of `docs/plan-e20-heros.md` left them. They are
FROZEN: the facts that stand are those of the plan (revision 1.2, D-E20-91); the reading used the name `C` for the map byte `0xA` (exported as `DustEffectId` since E20.eC, ADR-0116) and the paths of its scratchpad.

- `report-main.md`: the discovery report (facts F1 to F12, the measures of the emulator).
- `critic-main.md`: the critique (verdict per fact, 3 corrections, 1 ADR citation redressed, 10 additions; it prevails over the report where they differ).
- the scripts, outputs and disassemblies of the discovery at the top level (`dust_probe.py`, `sand_probe.py`, `tables.py`, `census_*.py`, `scan_mapbyte.py`, `out_probe_all.txt`, `out_sand.txt`, `out_slopes.txt`, `out_deep.txt`, `dis_*.txt`, `tables.out`, `run_all.log`);
- `critic/`: the critic's own scripts and outputs (`out_probe_all.txt` byte-identical to the discovery's, `dis_full_mine.txt`, `drop_all.py`, `who_reads_c.py`, `t38e84.py`, ...).

NOT deposited, as the plan says: the copies of the E20.d oracle (`oracle/`, which is `../e20-d/oracle/base` byte for byte: `diff -r` empty at T0) and the `__pycache__` folders. The oracle of the slice is `../e20-e2/oracle/`.
`SHA1SUMS` lists every file here.
