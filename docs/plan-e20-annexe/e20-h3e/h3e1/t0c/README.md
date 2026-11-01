# E20.h3e1 T0c - the table (b) on the seeded keys (revision 1.3)

Plan: `docs/plan-e20-heros.md` section 1.30.4c, T0c. Docs only, no code. The keys are those of E20.h3e0b (`../../h3e0b/keys/m10/`, `../../h3e0b/keys/m10-reload/`), K = 245.

- `table_b.md`: the same rows and columns as `../t0/table_b.md`, every value read in the seeded key with its file and line (the file is in `h3e0b/keys/m10/` or `h3e0b/keys/m10-reload/`). It is made by `scripts/build_table_b.py`, which stops with a failed check when a pattern is missing or a relative tick is not the one of the plan (0 failed checks). It prevails over the plan text where T1 and T2 write K = 246, an absolute tick after K or the tick 396.
- `diff.md`: row by row (95 rows), the old value and the new one, with the verdict of the rule of the revision 1.3. 53 rows moved by the rule, 42 unchanged, 0 off the rule.
- `cmp_phase2.md`: (r5), the phase 2 of the reload, seeded against the old one on the axis of K (8 295 cells, 1 differing cell: the bomb status at tick 4, 1 -> 2), and against the new `dep_wb_east_156.tsv` (46 differing rows, from tick 325 = K + 80 to tick 370: the return of (r3b) is at the absolute tick 326, that of (r5) follows K).
- `suite/release.summary`: the starting HEAD `eb444a24`, the suite in Release (skipcopy), seven partitions, 9 383 of 9 383, 0 failure.
- `scripts/`: `build_table_b.py`, `diff_table_b.py`, `cmp_phase2.py`.

Rules checked (every row of `diff.md`): K = 245; what follows K keeps its distance to K (tick - 1); before K nothing changes but the bomb status at tick 4 (2, not 1; the five rows (r2a), (r2b), (r2c), (r3a), (h1)); the arcs stop at tick 395; (r3b): the return at the absolute tick 326 (K + 81), the gain at tick 354 (K + 109), same values; (r5): the gain at tick 353 (K + 108), the return at K + 80 (tick 325); (r4d): K = 245 on both phases; (r1), (g1), (g2), (g5), (r4a): unchanged.

Commands (from `docs/plan-e20-annexe/e20-h3e`):

    python -B h3e1/t0c/scripts/build_table_b.py h3e0b/keys/m10 h3e0b/keys/m10-reload h3e0b/keys/m10/gift_bag0_noflag_12.txt > h3e1/t0c/table_b.md
    python -B h3e1/t0c/scripts/diff_table_b.py h3e1/t0/table_b.md h3e1/t0c/table_b.md > h3e1/t0c/diff.md
    python -B h3e1/t0c/scripts/cmp_phase2.py h3e1/t0/replay/keys/reload_nopick_reload_phase2.tsv h3e0b/keys/m10-reload/reload_nopick_reload_phase2.tsv h3e0b/keys/m10/dep_wb_east_156.tsv > h3e1/t0c/cmp_phase2.md
