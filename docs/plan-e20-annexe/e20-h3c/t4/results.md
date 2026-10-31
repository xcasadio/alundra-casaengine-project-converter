# E20.h3c, T4: the fix of the finding F1 of the verifier (2026-10-31)

## F1 (P2): the preset `haricots-m144` on the tile (11, 16) does not wake the pot

- **Cause.** The probe P2 of T0 ran on a flat synthetic field (the limit `t0/results.md` notes) and its "holds" hid the ledge of the row 14 (height 4) of the real map 144. From the tile (11, 16), the thrown bean stops at y 247, goes to status 3 in the air (z 38.5), dies at z 33 with no support, and the pot stays at `ta=0`. The port is faithful; the cell of the preset and its texts were wrong. The tile (11, 17) lands at y 259, z 32 at tick 70, the pot is the support at L+1 and wakes at L+2 (sound 31): `t4/probe/row17-press-up.txt`.
- **Fix (commit `9cb924c2`).**
  - `Alundra/SaveGames/TestSaves.cs`: `haricots-m144` on the tile (11, 17, 1) (D-H3C-6 names both cells; the plan's text keeps (11, 16, 1) as its first choice, measured wrong on the real cells). The comment says it.
  - `docs/test-saves.md` and `TestSavesTests`: the cell, the pot described as "the entity record 42, sprite 153" (the advice A3: "record 153" was the sprite index), no more "8 px".
  - New test `BeansProductionTests.P4` (2 cases, Up not pressed / pressed one frame): on the real cells of the map 144 and the real pot (sprite type 0x199), from the very cell read from the preset, Circle then Square, the pot goes from `ta=0` to `ta=1`.
- **Proof.** Mutant (real, by `sed`, then undone, `git diff` empty after): the preset put back on (11, 16) with a rebuild: P4 fails, 2 of 2. Release suite, `skipcopy`, `--blame-hang-timeout 60s`, seven partitions: 635 + 332 + 670 + 1 923 + 925 + 2 285 + 2 459 = **9 229 tests, 0 failure** (9 227 plus the 2 cases of P4, partition 3); `t4/suite/`. Debug build and targeted Debug tests (`Beans`, `BeansProductionTests`, `TestSavesTests`): 298, 0 failure. `check_names.py --rules`: 0 finding, the old warning. The traces `docs/hero-trace-389-*.txt` rewritten by the suites were restored, not indexed.

## Notes on the other advice

- A1 (the death and the exit cell are covered by the bench): the ADR-0118 keeps it; E18.
- A2 ((w6) with `NativeSpriteTypeFilterForTests = {1}`): equivalent to the new registry, kept.
- A3: the wording of the comment and the doc is fixed (above); the mutant `ResyncControllerFromFlags` stays equivalent (T0 P4, T3).
- The T0 results (`t0/results.md`, P2 and finding 4) keep their text as the record of that time; this file supersedes them for the cell: **(11, 17), not (11, 16)**. The plan's D-H3C-6 and the recipe of the author must read (11, 17).
