# E20.h3e0b T0: results (2026-11-01)

T0 of E20.h3e0b (`docs/plan-e20-heros.md` section 1.30.4b2, revision 1.1). HEAD of departure `ee51f922`, branch `chantier/theme2-attaques-objets`. **No code of `Alundra/` or `Alundra.Tests/` changed**; nothing but this folder is committed. The throwaway scripts carry the absolute paths of the scratchpad of the session: rerun them from a copy (`scripts/`).

## (a) The HEAD of departure

The suite in Release with the neutralised copy (`-p:CustomAfterMicrosoftCommonTargets=...skipcopy.targets` on the build and on the tests), seven disjoint partitions as `e20-h4e1/t2/suite/part.sh` (`scripts/part.sh`, outputs in `suite/`), `--blame-hang-timeout 60s`, in the foreground:

| partition | passed | failed |
|---|---|---|
| 1 `Ai.Objects.` | 643 | 0 |
| 2 `Ai.Projectiles.` | 332 | 0 |
| 3 the rest of `Ai.` | 812 | 0 |
| 4 `Hero.Hero*` | 1923 | 0 |
| 5 the rest of `Hero.` | 924 | 0 |
| 6 `Arcs.`, `Audio.`, `Cameras.`, `Cells.`, `Combat.`, `Dialogues.`, `Entities.`, `Events.` | 2290 | 0 |
| 7 the rest | 2459 | 0 |
| **total** | **9383** | **0** |

`dotnet test --list-tests` counts 9383 tests: the seven partitions are disjoint and complete. The suites rewrote the line ends of `docs/hero-trace-389-*.txt`; `git diff --ignore-cr-at-eol -- docs/` was empty and the four files were restored by `git checkout`, never indexed.

## (b) The seeded bench

**Method.** A copy of the annexes (`e20-h3`, `e20-h3b`, `e20-h3c`, `e20-h3d`, `e20-h3e`, `e20-h3cd-disc`, `e20-a362-disc`) in the scratchpad; D-H3E0B-2 applied by `scripts/patch_spell.py` to **every** `spellworld.py` of the copy (12 files: `e20-h3/bin/run`, `e20-h3/critic/run`, and the benches of `e20-h3e` `critic`, `disc`, `r2-m10`, `r2-m10/h3critic`, `r2-m10-critic`, `r2-m10-critic/h3critic`, `r2-m14`, `r2-m14/h3critic`, `r2-m14-critic`, `r2-m14-critic/h3critic`): `+0 = i` and `+0x48 = -1` on the slots 1 to 63, `+0x48 = -1` on the template, written in `spellworld.make` right before the uninit reads are cleared (the places of the real map load `0x8003B24C`). The three reloads (`r2-m10/bench/m10_reload.py`, `r2-main/m10_reload_nopick.py`, `h3e1/t0/replay/scripts/m10_reload_nopick_tsv.py`, and the copy of the critic) write the same two words again after `m.zero(W.ent(i), 0x294)` (`scripts/patch_reload.py`), as the real loader does.

**The search `m.zero(W.ent`** (T0 redoes it in its copy): it finds exactly ten files: `e20-h3e/critic/bench/c_vec95.py`, `e20-h3e/disc/bench/vec95.py`, `e20-h3e/h3e1/t0/replay/scripts/m10_reload_nopick_tsv.py`, `e20-h3e/r2-m10/bench/m10_reload.py`, `e20-h3e/r2-m10/bench/vec95.py`, `e20-h3e/r2-m10-critic/bench/m10_reload.py`, `e20-h3e/r2-m10-critic/bench/vec95.py`, `e20-h3e/r2-m14/bench/vec95.py`, `e20-h3e/r2-m14-critic/bench/vec95.py`, `e20-h3e/r2-main/m10_reload_nopick.py`. The three reloads and the critic's copy are patched. **`vec95.py` and `c_vec95.py` are not**: they empty slots for vectors of the opcode `0x95` run without a world tick (D-H3E0B-2, outside the slice); none of them is cited by `table_b.md`, by T0a of h3e2 or by a test of the 21.

**Validation of the bench.** The same drivers run on a pristine copy (not seeded) reproduce the stored keys byte for byte (CR ignored): `h3b` replay and replay_pf, `explode_in_hands.txt`, the sparks, the replays of h3c and h3d (`diff -rq` against `e20-h3c/t0/replay/run1/out` and `e20-h3d/t0/replay/run1/out`: empty), the critic's `bomb_limit3.txt`, `k_w5_lid.txt` of h3a. On the seeded bench, the 27 departures of `disc/seeded_keys/` of the main session are byte-identical to the ones this run makes (`cmp`, 27 of 27).

**Keys made** (all in `../keys/`, run A; run B equal to run A, `determinism.txt`, `keys.md5`):

| folder | what | made by |
|---|---|---|
| `keys/m10/` | the 82 files of `r2-m10/keys/A/` without the manifest (dep_* tsv and txt, gifts, sword, reloads of `m10_reload.py`), `block_first_ticks.txt`, `gift_bag0_noflag_12.txt` | `r2-m10/run_all.sh` (path of the copy), `bench/m10_block.py`, `m10_gift.py 0 - 12` |
| `keys/m10-reload/` | `reload_nopick_reload_A.txt`, `reload_nopick_noreload_A.txt`, `reload_nopick_reload_phase2.tsv`, its stdout, `r5_phase2_vs_wb_east_156.txt` | `r2-main/m10_reload_nopick.py reload|noreload`, `h3e1/t0/replay/scripts/m10_reload_nopick_tsv.py`, `cmp_phase2.py` |
| `keys/m14/` | the 120 files of `r2-m14/out/` (bean, bean_alt, grass, rock, lid, loot, others, uninit...), `arc_rock_combined_A.txt`, `critic/bean_bomb_west20_heroN_A.txt`, `critic/bean_bomb_south16_heroN_A.txt` | `r2-m14/run_all.sh`; `r2-main/arc_rock_combined.py`; `r2_bean.py --hero 540 472 --bean 540 552 --bomb 520 552 --quiet` and `--bomb 540 568` |
| `keys/h3b/` | the table (b) of `e20-h3b/README.md` (every scenario, plain and `pf/`), the sparks plain and with the step, the copy `explode_in_hands.txt` of `k_w8_explode_in_hands.txt`, `circle262/` (W8 with the Circle left at 262, to show the class (A) of D-H3E0B-6) | `scripts/run_h3b.sh` |
| `keys/h3c/` | `e20-h3c/t0/replay/replay.sh` | the script as it is |
| `keys/h3d/` | `e20-h3d/t0/replay/replay.sh` | the script as it is |
| `keys/h3a/` | `k_w5_lid.txt`, the key `OlenBombLidArcTests` reads (the lid is born by the harness outside the tick: **identical** to the stored one, seeded or not) | `k_w5_lid.py` |

`run_critic.sh A` of `r2-m14-critic` ran twice too (A, B: identical, 38 outputs), its `bean`, `grass`, `rock`, `bean_alt` equal to the ones of `run_all.sh`, `bean_main_dllcontent` equal; `run_loot.sh A` reproduced the loot files unchanged. The `.md5` manifests of `r2-m14/out` and the `*_A` and `_B` pairs are not republished: `keys.md5` lists the committed files, `determinism.txt` the A/B comparisons.

**W8 (D-H3E0B-6).** In the copy: `k_w8_explode_in_hands.py` and `scen_hurt_circle.py`, the Circle at 261 instead of 262 (the original text `t in (1, 262)` and `if t == 262: return W.CIRCLE`); the check_sparks filter of the tick 260 replaced by `calls 1` (the line of the wound is at 259). Measured: the Circle at 261, born at the status 2, status 3 at 262, sound 46 at 263, end flag 314, status 4 at 315, slot free at 316, x 103; the sounds (1, 44), (243, 46), (260, 23), (261, 44), (263, 46) (`keys/h3b/explode_in_hands.txt`, `table_d.md`). The same key with the Circle at 262 (`keys/h3b/circle262/`): x 106, the shape the plan calls "un pas de plus".

**The sparks.** `pf_run.py k_h3b_sparks.py` then `check_sparks.py ... pf` with the filter `calls 1`: **7 sparks checked, 0 differences**, plain and with the step; the seven couples of `SparkForces` are in `table_d.md` (ticks 186, 194, ..., 234).

**The three reloads: K = 245 in phase 2** (`keys/m10/reload_reload.txt`, `keys/m10-reload/reload_nopick_reload_A.txt`, the stdout and the header of the tsv).

**Files cited by `h3e1/t0/table_b.md` and by T0a (b) of h3e2: copies or exceptions.**

| cited file | seeded copy |
|---|---|
| `dep_*.tsv` (wa_east_156, wa_east_163, wa_north_492, east_176, wb_east_156, east_150, north_492, reb_198, mutP_east_156, east_156) | `keys/m10/` |
| `sword_north_252_480.txt` | `keys/m10/` (identical to the old) |
| `block_first_ticks.txt` | `keys/m10/` |
| `gift_*` (7 files) | `keys/m10/` (identical to the old; `gift_bag0_noflag_12.txt` made again) |
| `reload_nopick_reload_A.txt`, `reload_nopick_noreload_A.txt` | `keys/m10-reload/` |
| `reload_nopick_reload_phase2.tsv` and `reload_nopick_reload_tsv_stdout.txt` | `keys/m10-reload/` |
| `r5_phase2_vs_wb_east_156.txt` | `keys/m10-reload/` (the equality no longer holds, `diff.md`) |
| `pickrule_runA.txt`, `pickrule_hurtpick.txt`, `MANIFEST.*.md5` of `h3e1/t0/replay/` | **exception**: analyses and manifests made from the old keys by `r2-m10-critic/crit/pickrule.py` and `md5sum`, not keys; h3e1 T0c remakes them if it still needs them |
| `suite/testsaves-list.txt`, `docs/test-saves.md`, `check.md` | **exception**: not keys |
| `b1_main_heroN.txt`, `SUMMARY.txt` (bean), `bean_main_dllcontent_A.txt`, `bean_bomb_west20_heroN.txt`, `lid_arcs_A.txt`, `g_hero780_*` (h3e2) | `keys/m14/` (identical to the old: the Beannoid, the lid and the grass do not depend on the bomb's birth) |
| `arc_rock_combined_A.txt` (h3e2) | `keys/m14/arc_rock_combined_A.txt` |
| the key `OlenBombLidArcTests` (`k_w5_lid.txt`, h3a) | `keys/h3a/` (identical) |

## (c) The classes

`diff.md` classifies every difference (N), (M), (A) or (T); **the total of lines outside the four is 0**. The files that differ are the ones that give birth to a bomb or a bean in `MovePlayer` (the per-tick tsv, their summaries, the rock of the map 14, the h3b scenarios, the beans of h3c); the keys of h3d, the Beannoid, the grass, the lid and the loot of the map 14 are byte-identical to their old twin.

## (d) The 21 tests

`table_d.md` (101 rows).

## (e) The predicted reds and greens of T3

`predictions.md`.

## Flags for the main session

1. **The t005 row of the beans** (`predictions.md`): the seeded keys of the beans print no row at the tick 5; the assertion `t5 bean ... z 1.0` of `BeansWorldTests.W1`, `W2` and `BeansProductionTests.P1` has no row to cite. The old row and the bomb's tsv (same lift) give 1.0. To decide at T1.
2. `uninit_reads_check.txt` (map 14, rock 300 + walk): the count of reads of one site, 21 -> 22, is classed (A) (the window after K is one tick longer in a run whose end is posed on an absolute tick); no test reads it.
3. The ten arcs of h3e1 stay outside this slice (their work is kept out of the repository).

## Files

`diff.md`, `table_d.md`, `predictions.md`, `determinism.txt`, `keys.md5`, `suite/` (the seven partitions), `scripts/` (`patch_spell.py` as the main session wrote it, `patch_reload.py`, `mkrd.sh`, `run_h3b.sh`, `part.sh`, `k_w8_c262.py` and `tools/`: the classification and the generators of `diff.md` and `table_d.md`), `../keys/`.
