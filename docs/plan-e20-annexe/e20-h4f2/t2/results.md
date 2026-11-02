# E20.h4f2 T2 - results (phase B: the three entries 0x2E of the item in use; tests of production)

Starting HEAD `07322da8` (T1 done). Two commits: the tests first, red on the stubs (`31cdb589`), then the code (`0f154276`). Plan `docs/plan-e20-heros.md` section 1.31.10 (revision 7.4.1).

## 1. What was written

- `Alundra/Hero/PlayerManager.cs`: the constant `WaterTome2Item = 0x2E`; the three entries of the seams of the item in use: the start (`TomeStart`, the start of the tomes of h4a), the driver (`WaterTome1Ai.Drive(player, item)`, the pilot with the item as its argument), the cancellation (`WaterTome1Ai.Cancel`, shared with `0x2D`); comments of the stub updated (no item of the table reaches a stub any more). `WaterTome1Ai`, the registry (C75 is registered once, for the two tomes), `HeroHeals`, the moteur, the converter and the data are untouched.
- Tests: `Alundra.Tests/Ai/Items/WaterTome1Water2ProductionTests.cs` (7 cases, no seam: `WaterTome1Run.ForWater2KeyInProduction`, the item `0x2E`, the production handler of C75, the settings of production, `ReleasedOnce` on the keys that are not `_circfix`): (p1) `cast` (PM 4 -> 3, PV 4 -> 12 at 172, the sound 48 once, the item freed at 393, the word +0x290 at -1 at 352), (p2) `tgt_drop_near_qfix`, (p3) `hurt143` (six effects 26), (p4) `circle_hold_353_360_circfix`, (p5) `circle_hold_393_400_circfix` (the new tome, PM 2), (p6) `cast_hpfull` (the heal, eight rings and the sound at full life), (p7) `crit2_recast394_hurt400` (three effects 26 at 400 for the orbs of the first cast). (p8) is the existing `WaterTome1ProductionTests.P1_*` of h4f1, unchanged (green before and after, run in both states).
- The two tests of T0 (d), reduced by derivation: `HeroItemUseTests.A4_TheStubOfAnItemAnotherSliceCarries_...` becomes `A4_TheSeamedStartOfTheWaterTome2_PutsTheItemInUse_AndNoStubIsJournaled` (its seam half, plus a no-seam rig whose stub journal stays empty, in the manner of the beans test: this is what makes it red under the stubs); `InstantItemsProductionTests.P7_TheEntriesOfTheOtherSlices_...` loses its `isStub` parameter and its stub branch (its last true case was `0x2E`) and becomes `..._NoneIsAStubAnyMore`, the case `0x2E` stays as a plain wired entry. The seven sums of the registry, the literal pins of `CreateForProduction()`, `HeroItemUseTests.A3_*`, `TomeStartTests` and all tests of h4f1 are byte-identical and green (the sums did not move: C75 was already registered).
- Names: `check_names.py --rules`: 0 finding, the old `TextBoxGpu.cs` warning only.

## 2. Red before, green after

Before the code (`red_before_phase_b.txt`): (p1) to (p7) red (the item `0x2E` is never put in use: "item 0 ... (key 2E ...)" from the tick 1), the witness (p8) green. After: 13/13 green with the h4f1 production tests.

With the entries wired, the full suite (Release) moves exactly two existing tests, both predicted by the plan (T0 (d)): `HeroItemUseTests.A4_TheStubOfAnItemAnotherSliceCarries_...` and `InstantItemsProductionTests.P7_..(item: 46, isStub: True)`. No test of h4f1 moves.

## 3. Removal proof (`mutants/mutate2.py`, `mutants/proof.txt`: real mutants applied by script on the source, restored from a byte copy with the SHA1 checked, `git diff` empty after)

- **R1, the three entries back to the stubs** (filter: `Ai.Items.*` + `Hero.HeroItemUse*`, `InstantItems*`, `TomeStart*`, 1 342 tests): exactly 9 red: (p1) to (p7), `A4_TheSeamedStartOfTheWaterTome2_...` and `P7_..(item: 46)`; all the tests of phase A (they go through the seams), (p8), and everything of h4f1 stay green. Deviation from the plan's text: it lists "(p8)" among the reds; (p8) is the h4f1 witness, green in the plan's own acceptance (green before and after), and it does not go through `0x2E`: it stays green, which is the coherent reading.
- **R2, the cancellation entry alone back to the stub** (production + HeroItemUse + InstantItems + TomeStart classes, 291 tests; the world tests use the cancellation seam and cannot see the entry): exactly 2 red, (p3) and (p7).
- **R3, the object ignored** (the pilot always takes the branch of `0x2D`): in the four `WaterTome1Water2*` classes and the production class (151): 126 red, 25 green: (t1) 2, (h1) 8, (c1) 1, (k1) 1, the cases `0x2D` of (d2) and its "nothing happens" companions between two records (including the `0x2E` ones at counters 41, 99 and 101, where the table 1 also births nothing), `D2_TheEntriesOfH4f1_...`, the five `hurt` keys finished before any birth (`hurt10`, `hurt33`, `hurt34`, `hurt41`, `hurt42`: five `W5_*`), and `W8_TheHeroInTheDeepWater_...` (`hero_in_water_cols3_5`); red: (d1) both files, the births of (d2) for `0x2E`, (s1), (p1) to (p7), (w1) to (w10) otherwise, `table_full`, (w10). The rest of `Ai.Items.*` (h4f1 and the others) and `Hero.HeroItemUse*`, `InstantItems*`, `TomeStart*`, 1 191 tests: 0 red.
- **R4, the heal removed from the branch of the water 2** and **R5, the sound removed** (151 tests each): R4 100 red, R5 98 red; R4 minus R5 = the four keys of R-EL-9 (`W3_..WalksNorthIntoTheWall`, `W8_..Column5` step, column 3 wall, column 5 wall: red by the life at their last line in R4, green in R5, no bound reads the sound) and R5 minus R4 = the two `S1` cases at full life (hp 1/1 and 12/12: the life cannot move, the sound does). Green in both: (p3), `hurt172`, (t1), (h1), (c1), (k1), the cases `0x2D` of (d2), (p8).
- Not done here: the 40 mutants of T3.

## 4. Suite

Release, copy neutralised, eight disjoint partitions (`suite/part.sh`, `suite/Release.summary`): 643 + 332 + 1 064 + 75 + 1 923 + 923 + 2 329 + 2 463 = **9 752 tests, 0 failure** (the 9 745 of T1 plus the 7 new). Then the Debug build, last and without the neutralised copy, and the same partitions in Debug (`suite/Debug.summary`): **9 752, 0 failure**. `cmp` of `Alundra/bin/Debug/net9.0-windows/Alundra.dll` and `alundra-project/Alundra.dll`: identical. The four `docs/hero-trace-389-*.txt` rewritten with CR line ends by the suites: `git diff --ignore-cr-at-eol --quiet -- docs/` true, restored by `git checkout`, never indexed.

## 5. Notes

- No sound, no table or constant was added in T2: the `0x30` and `Table2` of T1 are used as they are. `FinalForceZ` is not compared by any key (T1), so `TickForceZ` is not involved. No contact with a body differs.
- The stubs `ItemStartStub`, `ItemDriverStub` and `ItemCancelStub` are now unreachable from the table (kept: removing them is not in the plan; the journal `ItemStubCallsForTests` stays for the default branch).
