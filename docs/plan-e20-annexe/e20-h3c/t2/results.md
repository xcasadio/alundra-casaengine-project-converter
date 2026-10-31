# E20.h3c T2 - results (phase B, tests of production, proof of removal)

Branch `chantier/theme2-attaques-objets`; plan `docs/plan-e20-heros.md` section 1.30.4a, T2. Two commits: `a45fc873` (tests first, 17 red against the starting HEAD, `red-before.tsv`) and `ff28b9a1` (the wiring: the three entries `0x1F` of `PlayerManager` (start, driver, cancel), `BeansAi.Register` in `NativeSpriteRegistry.CreateForProduction` (+2 keys), the preset `haricots-m144` in `TestSaves` and `docs/test-saves.md`). `green-after.txt` lists the same tests, all green after.

## Tests written first (red before, green after)

- `Ai/Items/BeansProductionTests.cs`: (p1) the Circle with the beans by the production path (the key of (w1), no seam, nothing registered by the bench), (p2) (C, 73) and (E, 21) for the sprite type 1 alone, (p3) the preset `haricots-m144` (built, deterministic, accepted by the real rules, on the cell of the map 144 with the beans on the Circle and no flag).
- Pins of the registry rewritten by derivation (`+ BeansAi.Keys.Count`): `NativeSpriteRegistryTests`, `LiftableAiRegistrationTests.R1`, `ChargedArrowAiTests.C2`, `WaveSwordLifeTests.V3`, `BallFlamesTests.M3` (the five sums), plus the two literal counts of 31 keys, `WindTome1ProductionTests.P5` and `WindTome1AiTests.E1`, found by T0 (e): seven, as T0 announced.
- Existing tests that move, compared to the predicted list of T0 (e): the seven registry pins; `TestSavesTests` (the list of 43 presets, the death counter; the Theories gain the case `haricots-m144`); `HeroItemUseTests.A4` and `InstantItemsProductionTests.P7[item: 31]` (named by T0 (e) as the proof of removal). Nothing outside the list.

## Suite

Starting point of this pass: clean HEAD `ff28b9a1`. Release (copied neutralised, `-p:CustomAfterMicrosoftCommonTargets=skipcopy.targets`), seven disjoint partitions (`suite/part.sh`): 635 + 332 + 668 + 1 923 + 925 + 2 285 + 2 459 = **9 227 tests, 0 failure** (`suite/release/`). Debug last, same partitions: **9 227 tests, 0 failure** (`suite/debug/`). `check_names.py --rules`: 0 finding, 1 pre-existing warning (`TextBoxGpu.cs`). The suites rewrote the line ends of `docs/hero-trace-389-*.txt`: `git diff --ignore-cr-at-eol` empty, restored by `git checkout`, never indexed.

## Proof of removal (real mutants, `mutants/apply.py`, applied then reverted, `git diff` empty after; each time a Release build and the full suite in seven partitions)

- **M1**, the three branches `0x1F` of `PlayerManager` removed: exactly **3 failures** (`suite/mutant-M1/failures.txt`): `BeansProductionTests.P1`, `HeroItemUseTests.A4`, `InstantItemsProductionTests.P7[item: 31, isStub: False]`. Nothing else.
- **M2**, `BeansAi.Register(registry)` removed from the registry of production: exactly **9 failures** (`suite/mutant-M2/failures.txt`): (p1) `P1`, (p2) `P2`, and the seven registry pins (the five of the plan and `WindTome1ProductionTests.P5`, `WindTome1AiTests.E1`). Nothing else.

## Deviations from the plan's text

- Seven registry pins instead of five (announced by T0 (e), section 6).
- A previous pass left a running Release suite on a mutant; its output was discarded and every mutant run above was redone cleanly from a fresh build.
