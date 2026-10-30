**Verdict.** I confirmed all the tables except one statement and one measure. Sections 0 point 2 and 3 (pickup distance) are corrected, and the post-pickup release ticks are not verifiable on this bench. Everything else in the report reproduced byte for byte, and I found no entity that wakes and changes a number.

All paths below are relative to `R2c/` = `C:/Users/casad/AppData/Local/Temp/claude/D--development-repo-alundra-casaengine-project-converter/b00d1a72-420d-4acc-ab34-0c25fbdad3a1/scratchpad/t2-next/h3e-r2-m10-critic/`. The report's folder is `R2/` = the same path without `-critic`. A line number of a `.tsv` equals t + 2.

## 1. Replays (all identical to the report)

- **`run_all.sh`, twice:**
  - `keys/A` and `keys/B`: 82 files each. `MANIFEST.md5` identical, and every file is `cmp`-identical to `R2/keys/A`.
- **Scans and block:**
  - `keys/scanA`/`scanB`: 88 files each, identical to `R2/keys/scanA`.
  - `keys/nopressA`/`nopressB`: 21 files each, identical to the report.
  - `keys/blockA.txt` = `blockB.txt` = `R2/keys/extraA/block_first_ticks.txt`.
- **Uninitialised reads:** every `dep_*.txt` ends with "uninitialised reads: 0".
- **Events off:** the five `dep_off_*` tables are identical to their counterparts with events on (`tail -n +2` then `cmp`).
- **Card rows:** all 349 rows of `R2/tables/cards_*.txt` match their cited `.tsv` line on t, K, hero, bomb, Result, child and money (`crit/cardcheck2.py`: 0 mismatches).
- **Master table:** I recomputed it from the `.tsv` files with `crit/master_check.py`. The 17 natural departures give the same values as `R2/tables/master.txt`.

## 2. Verdict per table

| Table | Verdict |
|---|---|
| §1 conventions and the facts of §2 | CONFIRMÉ. Frame order: `0x8002E100 jal 0x8003C67C`, then `0x8002E108 jal 0x8003B388` (my disassembly). |
| §3 master table, all columns | CONFIRMÉ. |
| §3 "Distance de ramassage" | CORRIGÉ (§3 below). |
| §4 east, north and no-press tables | CONFIRMÉ. Points compared with `R2/tables/scan_digest.txt`: rebound from 189, hurt classes 164 / 165–173 / 174–179 / 180–188, nord 460–512. |
| §5 r2a, r2b, r2c | CONFIRMÉ. I printed every cited line: `dep_wa_east_156.tsv:6,75,248,273,298,299,325,326`, `dep_wa_east_163.tsv:…`, `dep_wa_north_492.tsv:…`. |
| §5 r3a, rows "statut 4 / emplacement libre" | NON VÉRIFIABLE (§4 below). |
| §5 r3a other rows, r3b, h1, r4 | CONFIRMÉ. r3b first gain: `dep_wb_north_492.tsv:349`, `dep_wb_east_163.tsv:349`, `dep_wb_east_156.tsv:356`. |
| §6 (a) sword | CONFIRMÉ. Extended in §5. |
| §6 (b) reload | Replay CONFIRMÉ, but the reload is a composition of the harness, as the report says. The real loader is not run. |
| §6 (c) gift | CONFIRMÉ. B[8] at 980 has the gates G714 off, G215 on, G712 on, then `0x82 [35]`; the loop does not re-enter 995. |
| §7 mutation probes | CONFIRMÉ (`dep_mutP_east_156.tsv:297-299`, `dep_mutN_*`). |
| §0 point 2, last sentence | CORRIGÉ (§3 below). |

## 3. Corrections

**C1. "Une ouverture avec blessure laisse l'enfant au sol, non ramassé" is false.** It holds only for east departures 164 to 181. The master table itself shows north 468 as picked up in flight.

New keys in `keys/hurtpick/` (replayed in `keys/A` where the departure exists). The line is t + 2 in the `.tsv` named in the column.

| Departure | Hurt | Hero end | Pickup |
|---|---|---|---|
| E 164 to 180 (also 174, 178, 179 in `hurtpick`) | K+18 to K+27 | 137 to 153 | none |
| E 181 | K+18 | 154,00 | **none, but exactly at equality** (child box 165,0 against hero box 144,0, d = 21,0, not < 21). `keys/pick/pick_east_181.txt` shows 141 ticks without a gain. |
| E 182, 183, 184 | K+18 | 155 / 156 / 157 | K+74 with the child on the ground (171, 440, z0), `dep_east_182.tsv:322` (same for 183 and 184) |
| E 185, 186 | K+18 | 158 / 159 | K+73, landing tick, `dep_east_185.tsv:321` |
| E 188 | K+18 | 161 | K+72 in flight (174, 440, z5,5), `dep_east_188.tsv:320` |
| N 468 | K+18 | 486 | K+67 in flight (252, 488, z22), `dep_north_468.tsv:315` |
| N 470, 472, 474, 476, 478 | K+18 to K+25 | 488 to 496 | K+67, same child position (`dep_north_470.tsv:315`, `dep_north_478.tsv:315`) |
| N 480 | K+25 | 498 | K+68 (252, 490, z14), `dep_north_480.tsv:316` |
| N 482 | K+27 | 500 | K+69 (252, 492, z5,5), `dep_north_482.tsv:317` |

- The hurt hero ends at x_start − 27,00 (east) and y_start + 18 (north).
- East 180 keeps the child on the ground by a margin of 1 px; E 181 has none. For (h1), the draft's (176, 440) has 5 px of margin.
- The north hurt cases all leave the child picked up. The recoil is 33,09 px in x and 22,06 px in y, a ratio of 1,5.

**C2. The pickup rule is a bounding-box overlap, not a radius.** The bracket "12,91 à 18,00" is replaced by the rule below.
- **Where it comes from:** `0x8007C174`, state 1, `0x8007C488` to `0x8007C598`. It compares the stored boxes at `+0x1D8/1DC/1E0` (origin) and `+0x1F0/1F4/1F8` (size).
- **What I read in memory** (`keys/pick/pick_east_156.txt`, identical twice):
  - hero: origin = (x−10, y−7, z), size (21, 15, 32);
  - child (sprite 100, kind 0): origin = (x−6, y−4, z), size (12, 8, 8).
- **Per axis:** let d = child origin − hero origin. If d ≥ 0, the axis passes when d < hero size; otherwise it passes when −d < child size.
- **In positions (C = child, H = hero), all strict:**
  - −16 < Cx−Hx < 17
  - −11 < Cy−Hy < 12
  - −8 < Cz−Hz < 32
- **Which boxes:** both are the boxes stored at the end of the previous tick. The hero's box also lags: the rule matches the three walk-back keys (`wb_*`) only with the previous-tick hero box.
- **Validation:** predicted first-gain tick equals the measured one on 36/36 keys of `keys/A` and 18/18 of `keys/hurtpick` (`crit/pickrule.py`).
- **Gates:** the menu word `0x80152F08` bit 2 must be clear, and `0x80033F00` must accept the item.
- **Corollary for E 153:** it is picked up "au sol" only because the previous-tick box is still in flight at x = 174.
- **Thresholds that decide the in-flight tick (these are the margins to keep in mind):**
  - E 156: the previous child x is 180, which is 17,91 from the hero, against a limit of 17. Margin 0,91 px.
  - E 161, E 163 and N 492: the z axis decides. The previous child z is 36,5 (fail) then 29,5 (pass), against a limit of 32.

**C3. NON VÉRIFIABLE: the ticks "statut 4 (K+77) / emplacement libre (K+78)" after a pickup.**
- After the gain, the pickup AI waits on `0x8005A7D4` and on `0x80045004` (menu word) before it frees the child. The message window is opened by `0x800450F0`.
- In the oracle `0x80152F08` stays 0 for 399 ticks, and `0x800DC4B8` also stays 0 for the whole run (`crit/bench/crit_lock.py`). The message window never opens.
- `0x8003B388` runs only pass `0x800384F4` if `0x800DC4B8 & 0x48` is set. The real post-pickup behaviour (freeze, lock, retention of the child) is therefore unmodeled.
- Consequence for E 153: "0x8D passe à K+80" relies on the child living one tick after the pickup, so it is harness-dependent by one tick. The in-flight cases are unaffected: the frozen child is freed while still in the air, so `0x8D` loops at pc 6456 whatever the retention.

**C4. Minor inaccuracies.**
- "K vaut 246 dans toutes les clés" is false for `scan_east_207` to `210` (K = 75). These are outside the report's tables.
- Animation 12 (carrying, ticks 40 to 49) is missing from the list of animations seen.

## 4. What the report missed, and my measured additions

**Entity that wakes: none changes a number.**
- **How the binary loads records:** `0x8003B24C` calls `0x8003A1B8(0, i, 0)` for every record. In that mode a record spawns only if its flag byte has bit 0x40 and the hero tile is inside its window. All windows are (0, 0, 51, 59), i.e. the whole map.
- **What the harness does:** it spawns only the block, in mode 1.
- **Records with bit 0x40:** 1, 18 to 21, 99 to 104, 109, 110, 116.
- **Positions in px** (x = 12·XPos + 12, y = 8·YPos + 8):
  - 104 is the rock block at (252, 440).
  - 116 is the only one near the arcs: global sprite 254, size 20×14×28, at (168, 408, z16), with a program F only.
  - The others are at x ≥ 396 and far from the arcs.
- **What I did:** `bench/crit_dep.py allspawn=1` spawns the 14 records through the real function. The block lands in slot 11 and the bomb later takes a higher slot.
- **Result:** 14 keys are byte-identical to the report: E 153, 156, 161, 163, 164, 168, 180; reb 190, 198; N 468, 492, 498; wa_east_156; wb_east_156 (`keys/allspawn/*.tsv`). Zero uninitialised reads, including during the spawns (`bench/crit_uninit.py`).
- **No lid on map 10:** the lids are sprites 241 to 243, or map-page 58 and 59, and no record uses them.

**Generator draws** (`bench/crit_rng.py`, `crit_rngpc.py`; `keys/rng_*.txt`).
- Draws occur at t = 190, 198, …, 238 (K−56 to K−8) at pcs `0x8007AA58/74`, called from `0x8007AA00`.
- There is one draw at K+26 for E 164, one tick before the HP drop.
- There is no draw at all after K in E 156, N 492 or wa_east_156, so the opening, the child and the pickup do not draw.
- The keys do not depend on the seed: 3 seeds × 3 keys (E 156, E 164, N 492), with the per-frame generator step added, give `.tsv` identical to `keys/A` (`keys/seed/`).

**Rectangle and timing.**
- **Rectangle:** by my disassembly of `0x800407C0`, the 0x95 rectangle is x [216, 288), y [416, 464), z [0, 72). The z extent equals the x extent. The lower edges are extended by the attacker's box size + 1 raw. The filters are status 2 or 3, `+0x20 == 0`, `+0x1D4 != 0`, `+0x1C8 != 0` with a non-zero byte, mask `0x0808`, and attack nibble == 4.
- **Vu:** my own evaluation on every slot at the end of each tick (`bench/crit_rect.py`, E 156) first sees an overlap at the end of K+24, by slot 8, the bomb. The block's Result becomes 1 at K+25, so vu is the tick after the stored box overlaps.

**Sword after the block has landed.** With Square at tick 30, `keys/sword/sword_north_252_480_sq30.txt` and `sword_east_195_440_sq30.txt` give the same results: 21 ticks with a box, as-is Result 0, nibble counterfactual 1 (east: `[0, 1]`, as in the Square-at-tick-4 east key). The north file is identical on two runs.

**Pickup state** (`keys/pick/`).
- Dumps of the stored boxes at the ticks around the gain for E 156, E 181, E 182 and N 470.
- `child +0xB8` is negative, so state 0 passes to 1 at once. `+0x278 = 0`, so the child never expires.

**Not measured by the report, still open.**
- The child's direction is quantised toward the hero (`0x8003CFC8`, mode 3). All keys have the hero exactly aligned. Behaviour for a hero off axis is unmeasured.
- Distance beyond 163 px from the block: the passes ran without culling at that distance, but the camera is not modeled.
- The DLL's search code 137 with zero matches: in the oracle `0x8D` then loops forever. A probe of the DLL should pin this.

## 5. Pointers for the plan

- **Pickup tick:** copy it from the rule above, applied to the previous-tick boxes.
- **(h1):** E 176 gives hero end 149,00 and child left on the ground (`dep_east_176.tsv`, master). E 180 has a 1 px margin and E 181 zero.
- **Child statuses after the gain:** do not assert them from this oracle.

My scripts are in `bench/` (`crit_dep.py`, `crit_rect.py`, `crit_pick.py`, `crit_rng.py`, `crit_rngpc.py`, `crit_lock.py`, `crit_uninit.py`, `crit_dbg.py`) and `crit/` (`pickrule.py`, `master_check.py`, `hurt_table.py`, `cardcheck2.py`, `prog.py`, `bprog.py`, `ents.py`, `near.py`, `cells.py`).