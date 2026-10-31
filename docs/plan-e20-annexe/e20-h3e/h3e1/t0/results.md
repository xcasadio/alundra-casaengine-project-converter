# E20.h3e1 T0b - results of the smoke and the probes (annex, no production code): STOP at the probe P9

Run at the starting HEAD `917ba798f7412146cbd6fca760cf31e39861f983`, T0a committed as `874a7349`. The predictions are in `predictions.md` (SHA-1 `7612d8ee92f5bd2cca8575a6e93a6fd809ff3c5c`), written before the first run of the smoke and of every probe, never amended.
Nothing under `Alundra/`, `Alundra.Tests/` (the throwaway test class was added to `Alundra.Tests/Arcs/` for the runs and removed: `git status` shows nothing there), `CasaEngineMonogame/`, `alundra-datas-analyser/`, `alundra-project/`, `data-extracted/` is changed by this commit. The class is filed as `probes/H3e1T0ProbeTests.cs.txt`.
Run with `H3E1_OUT=<dir> dotnet test -c Release --no-build -p:CustomAfterMicrosoftCommonTargets=<skipcopy> --filter FullyQualifiedName~H3e1T0ProbeTests --blame-hang-timeout 60s`; the outputs are `probes/out/`.

## 0. Verdict: STOP. One probe is contradicted (P9, the tick of the pickup); the rest hold, and the comparison of the DLL with the keys shows what T1 would hit

**Which entities the probes observe** (the lesson of h3c/h3d): the entities of the REAL map 10 built by `ArcRun` with an `ArcArrival` at the pixel (the 14 records born by the load of the map, among them the rock record 104, sprite 25, born in status 1, `HasLogicalZ` false - the game's own), the hero (the prefab), the bomb
born by the hero's Circle (sprite 2, the production path), the child born by the `0x8B` of the rock's program (sprite 100, record 105). Nothing is placed in the world by a probe; the only write is the removal of the child in P13 (said there). The game makes the same: a map-born rock, a bomb and a child born by the interface and by a program, a hero that arrives by a portal.
**When a value is read**: states at the end of the frame (after `ArcRun.OneFrame`), opcodes through the instruction trace with the name of the pass of `TickTraceForTests` that was running; the tick t is the t-th frame (the oracle's tick t, P7).

**A first run had a bug of the harness** (found by the sword probe, fixed, everything re-run): the probe passed the pad bit (`PadState.Up`...) as the arrival direction code (the code is 24 east, 16 up, 8 west, 0 down). The pressed departures re-face the hero at the first tick so their rows are byte-identical before and after the fix; only the sword departure (no press) changed
(`DirectionCode` in the class). The results below are those of the fixed run.

## 1. The probes against their predictions

| Probe | Prediction | Result |
|---|---|---|
| smoke | builds, `ItemTables` not null, 12 frames, hero (156, 440) z 0, record 104 and "14 other records" | **holds**, one miscount of mine: there are 14 records born at the load **including** 104 (the entities at the arrival: 15 with the hero; `probes/out/smoke.txt`); the plan's "14 enregistrements" is the right number |
| P1 the gift | tick 1, before the passes, one object, no sound, no dialogue, not equipped; the bomb already in the bag: count stays 1 | **holds**: bag empty, G215 + G712: `0x82` at the pc 995 of B[8] traced once, tick 1, pass "mapEvents" (`30 31 31 82 2D 31 37` at the pcs 980..1013); count 0 -> 1 at the end of tick 1 and 1 to tick 12; Circle item 0; sounds none; box closed (`p1p2_bag0_215_712.txt`). Bomb in the bag (and on the Circle): the same `0x82` at the tick 1, the count stays 1, the Circle stays 35 (`p1p2_bag1_215_712.txt`) |
| P2 / (g2) | G714 alone, G215 alone, G712 alone, the three, none: the pc 995 never reached, count 0 | **holds** on 12 ticks for the five lines (G714 alone and the three: B[8] goes `30` then `37@1096`; G215 alone: `30 31 31 FF@1129`; G712 alone: `30 31 FF@1129`; none: `30 31 FF@1129`) |
| P4 the block | z 160,00 at the ticks 1-2, 159,50 / 158,50 / 157,00 at 3 / 4 / 5, 65,00 at 21, **64,00 at 22**, 64,00 to 100, `2B 62 95 4B` from the tick 3 | **holds**, to the digit (`p4.txt`: the z of the ticks 19 / 20 / 21 / 22 = 83,50 / 74,50 / 65,00 / 64,00, `IsOnGround` 1 at 22) |
| P5 / P16 the sway | flag 1 on vu .. vu + 24, 0 at vu + 25; parameters 12, 12, 6, 2; zero at the end | **holds**: flag 1 on 271 .. 295, 0 at 296; speed (12, 12), limit (6, 2) at the `0x8E`; at the end of a run flag, limit, speed, offset 0 and reach (1, 1); `ArcRun` zeroes all nine fields at its construction and its disposal (`CameraSway.ResetForTests` in `ResetSingletons`), so the arcs need no reset of their own (`p5.txt`, `p20.txt`) |
| P6 the parent | the child's `ParentEntity` is the block's `LogicContextEntity`; code 137 returns it | **holds**: at the tick of `0x8B` (296) and the three after it, `ReferenceEquals` true, the search returns exactly the child (`p6.txt`) |
| P7 the order | tick 1 = the oracle's frame 1; the gift in "mapEvents" before the entities; vu = the tick after the first end-of-tick overlap of the bomb's stored box | **holds**: the gift is traced in the pass "mapEvents" of the tick 1; the rock's program runs in the pass "programs" (its first op at the tick 2, the loop `2B 62 95 4B` from the tick 3); vu - first overlap tick = 1 in every departure that opens (270 / 271, 266 / 267, 263 / 264) |
| P8 the cells | (9..11, 27): height 4, walkability 1, ground property 0x10 = the word `0x1001`; (8, 27) and (12, 27) not | **holds** (`p8.txt`; the cells (9..11, 26) carry 0x1000, the cell (13, 27) 0x0002) |
| **P9 the pickup** | the DLL's pickup tick is the C2 rule's tick computed on the DLL's own end-of-tick positions | **CONTRADICTED**: in every departure where the child is picked up the DLL's money rises **one tick after** the tick the rule predicts from the DLL's own end-of-tick boxes (section 2) |
| P13 code 137 without a match | `0x8D` loops every tick to 396 at the same pc, never passes; after `0x59` the program stays on `0xFF` | **holds**: the child removed at the end of the tick 298 (`0x5E` at 297): `0x8D` traced on the 99 contiguous ticks 298 .. 396 at the pc 6456, no `0x59`, money 0. The (r4d) shape: after the phase 1 (`0x59` at 324) the program stays on `FF@6464` on every tick of the second throw (a second bomb reached the status 3 at K = 246), no `0x8E`, no `0x95`, money 0, Alundra at (82,00, 440) as the oracle's (`p13.txt`; the child left standing on the ground of the phase 1 is the old one, "present") |
| P15 | `ItemTables` not null | **holds** (`p1p2_*.txt`, line 1, and `smoke.txt`) |
| P19 the census | at every evaluation of the rock's `0x95` only the bomb (quartet 4) and, in (r4a), the sword (quartet 1) pass all filters but the quartet and overlap | **holds**: 15 departures, each evaluation of the `0x95` counted (262 to 394 per departure, 28 in (r4a)): the only census is `sprite 2 / quartet 4 / attribute 4`, once (the vu tick), in every departure that opens, none in the others; (r4a): `HERO / quartet 1 / attribute 129` at 21 evaluations (the ticks 5 to 25 = the stored boxes of the ticks 4 to 24, which are the oracle's: (228, 455), size 23 x 19 x 15 at the tick 4, `p19b_sword.txt`). The wound, the child, the block, the running and jumping hero never appear |
| P20 the reload | the second `ArcRun` is the oracle's reload; no box, no entity stopped; same trace as a fresh run | **holds** (two corrections of my own text): the second construction has the flags G215 + G712, the hero at (156, 440) facing 24, the block at z 160 and its program at the pc 0, no box, `PlayerControlFlags` 0, the hero moves at the tick 1; the trace and the summary of the second run equal the first's tick for tick (`summaries equal: True`). My sentence "the gift's `0x82` runs again only if the bag is empty" was wrong: it is traced at the tick 1 of every construction (B[8] always runs), what depends on the bag is its Result and the count (P1, second line). The sway fields are 0 at the construction (`ResetForTests`), not "whatever the previous test left" |

## 2. P9 - the pickup of the DLL is one tick later than the rule of the oracle

`probes/pick_offline.txt` (script `probes/scripts/pick_offline.py`: the rule of the critic's C2, both boxes taken at the end of the previous tick, applied to the rows of a probe or of a key) and `probes/out/p9detail.txt`:

| Departure | DLL: money rises at | C2 on the DLL's own rows | oracle key: money rises at | C2 on the key |
|---|---|---|---|---|
| (r3a) south 492 | **314** (K + 68) | 313 | 313 (K + 67) | 313 |
| east 153 | **326** | 325 | 325 | 325 |
| east 156, no walk | **323** | 322 | 322 | 322 |
| east 161 / 163, no walk | **317 / 317** | 316 / 316 | 316 / 316 | 316 / 316 |
| (r3b) east 156 walk away and back | **353** (K + 107) | 352 | 354 (K + 108) | 354 |

In every case the oracle's gain is exactly the C2 tick (36 of 36 keys, T0a); the DLL's is C2 + 1 on its own rows. Cause read in the code (not a guess of the harness: `p9detail.txt` prints it): `WorldProxy` rewrites `ModdedPosX/Y/Z = Pos + Mod` of every active entity in the step "clock" of the tick, BEFORE the physics step (the comment cites `0x80038364`), and `PickupAi.Overlaps` reads them in the
pass "programs" of the next tick, which comes before that tick's clock step: at the pickup of the tick t the child's `ModdedPos` is its position before the physics of the tick t - 1, i.e. the end of the tick t - 2, while the oracle's rule uses the end of the tick t - 1. In (r3a) the child's `ModdedPosZ` is 36,5 at the tick 313 (the position of the end of 311) and 29,5 at the tick 314 (end of 312): the z test (< 32)
passes one tick later than in the oracle (end of 312: 29,5 at the tick 313). The hero's boxes do not lag the same way (he moves in "movePlayer", before the clock). The positions of the child, the hero, the bomb and the rock are otherwise equal to the key's, tick for tick.

## 3. What the DLL gives against the table (b), departure by departure (information, `probes/cmp_dll_key.txt`)

The DLL's per-tick rows of the nine departures of the plan equal the key's rows on `hx hy hz hp money bst bx by bz cst cy cz sway` except where stated:
- (r2a), (r2b), (r2c), (h1): vu, the sway word, `0x8F`/`0x8B` at vu + 25, `0x5B`/`0x5E` at vu + 26, the child on the ground at vu + 52 in (171, 440) / (252, 494), `0x8D` and `0x59` at vu + 53 - **all equal to the table**. Two differences after those ticks: the child moves one more step after its landing (x 168 instead of 171, or y 496 instead of 494 by the south; the tick of the landing itself is equal) and its ground flag is 0 (the key: 1) at its birth tick.
- (r4b) and (r4c): every column equals the key on the 396 ticks.
- (r1): equal (P4). (g1), (g2), (g5): equal (P1, P2). (r4a): the stored boxes of the sword equal the lines 6-26 of the key and the `0x95` stays at 0 on the 21 evaluations.
- (r3a): the gain at K + 68, the key K + 67 (P9); at the gain tick the child is at z 14 / y 490 (the key: 22 / 488).
- (r3b): the child rests at x 168 (the key 171) and the gain is at K + 107 with Alundra at x = 156,00, then frozen by the "gained" box (the key: K + 108, 158,44).
- (h1): the wound is 10 -> 9 with the hero as `ArcRun` builds it on an arrival (an empty inventory): with the cloth armour `0x11` given (`Give(0x11)`, the new game's kit that the oracle's hero carries) the wound is 10 -> 5 at K + 21 as the key (`h1v_*.txt`; with the sword too). A setup of T1, not a divergence.
- (r4d), (r5): the structure holds (P13 second line, P20); the gain of (r5)'s phase 2 follows (r3b)'s.

## 4. The stop, and the fork for the main session

The plan's stop list: "une sonde contredite" and "un besoin de code de production". Two things are in the way of the table of T0a (b) as the plan writes T1, both in the pickup of a thrown child, which is production code (`PickupAi`, `WorldProxy` clock step, the spawn/landing of a child by `0x5E`), not test code:
1. the pickup tick: (r3a) K + 68 against K + 67, (r3b) and (r5) K + 107 against K + 108 (these two also depend on 2);
2. the child's rest position after the landing (168 / 496 against 171 / 494), which moves where (r3b) and (r5) meet it.
(The rest of the table - the gift, the block, the camera, the opening, the jump and the landing tick, `0x8D`/`0x59`, the lancers that open nothing, the wound with the armour - is what the DLL does.)
Recommendation (the author's rule 2026-09-25: a proven defect of the original is corrected, a defect of the port is a defect of the port; the binary decides): the two are defects of the port against the binary (the oracle is the binary's code run). Either (A) a production slice before h3e1 that makes the pickup read the box of the end of the previous tick (the order of the `ModdedPos` write against the program pass, shared with `PillarAi` and the other readers) and stops the child at its landing, with its own plan and ADR; h3e1 then resumes unchanged; or (B) h3e1 limited to what holds
(drop (r3a), (r3b), (r5) and the gain of (h1)-like arcs, keep (g1)-(g5), (r1), (r2), (r4a)-(r4d), (h1) without the gain) and the two differences written as follow-ups; or (C) the author accepts the one-tick and 3-pixel differences as ported behaviour and the table is rewritten with the DLL's numbers (this reverses the "binary decides" rule: I do not recommend it). Recommendation: A.
Nothing was fitted: no assertion was written, no tick of the table was moved.

## 5. Commits and state

T0a `874a7349`; T0b this commit (predictions, results, probes). The Debug suite is not run (no code); the Release suite of the starting HEAD is the 9 370 of T0a. `git status`: the same four untracked entries and two modified submodule pointers as at the start.
