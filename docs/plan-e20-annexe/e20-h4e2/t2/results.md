# E20.h4e2 T2 - results (phase B: the three entries 0x32 and (C, 65) in production, the production tests, the proof of removal)

Start HEAD `ffd820d9` (branch `chantier/theme2-attaques-objets`, 2026-10-31), plan `docs/plan-e20-heros.md` section 1.31.8 revision 1.3 (READY). Two commits: the tests first (`201d5b80`, red), then the code (`11bea773`). Nothing under `CasaEngineMonogame/`, `alundra-datas-analyser/`, `data-extracted/`, `tools/` was changed; `alundra-project/` only received the Debug DLL deposit (`cmp` of `Alundra/bin/Debug/net9.0-windows/Alundra.dll` and `.pdb` against `alundra-project/`: identical).

## 1. What was written

- Code (`11bea773`): `PlayerManager.cs`: the constant `WindTome2Item = 0x32`; the start (`TomeStart`, with the other tomes), the driver (`WindTome2Ai.Drive`) and the cancellation (`WindTome2Ai.Cancel`); `NativeSpriteRegistry.CreateForProduction`: `WindTome2Ai.Register(registry)` (+1 key, (C, 65) for the type 24 alone). No seam, no member added elsewhere.
- Tests (`201d5b80`): `Alundra.Tests/Ai/Items/WindTome2ProductionTests.cs` ((p1) to (p5)); `WindTome2Run.ForKeyInProduction` (no seam of h0a; C65 is looked up in the registry of the runner BEFORE the bench replaces it by an empty one, and registered again wrapped only to note the pushes at its return; a registry without the key registers nothing, so the code stays a no-op as in the game); the seven pins derived (`+ WindTome2Ai.Keys.Count`, and `WindTome2Ai.Register(sum)` in the three tests that build a sum); the case `0x32u` of `InstantItemsProductionTests.P7_TheEntriesOfTheOtherSlices_...` withdrawn.
- Names: `python -B tools/dll-structure/check_names.py --rules`: 0 finding (the old `TextBoxGpu.cs` warning only).

## 2. Red before, green after

Before the code (`red_before.txt`, 67 selected tests): **11 red** = (p1) `P1_RondWithTheTome50_...`, (p2) `P2_OneTarget_...`, (p3) `P3_AnInterruptionAtTheTick100_...`, (p4) `P4_TheProductionRegistryHandlesTheCodeOfTheType24_...`, and the seven pins: `NativeSpriteRegistryTests.ProductionRunner_RegistryHolds...`, `LiftableAiRegistrationTests.R1_...`, `ChargedArrowAiTests.C2_...`, `WaveSwordLifeTests.V3_...`, `BallFlamesTests.M3_...`, `WindTome1ProductionTests.P5_...`, `WindTome1AiTests.E1_NoKeyIsAdded...`. (p5) `P5_TheSprite154IsNotRegistered_...` green before. After: the 67 pass.

Tests moved = exactly the 8 of the predicted list (T0 (d)): the seven sums of the registry (rewritten by derivation) and the `item: 50` case of `InstantItemsProductionTests.P7` (withdrawn; the entry is not a stub any more). `HeroItemUseTests` (the tests with the item `0x32` in use) did not move.

## 3. Suite

Release, copy neutralised, seven disjoint partitions (`suite/part.sh`, `suite/release.summary`), `--blame-hang-timeout 60s`: 635 + 332 + 812 + 1 923 + 924 + 2 285 + 2 459 = **9 370 tests, 0 failure** (the 9 366 of the end of T1 bis, plus the 5 of `WindTome2ProductionTests`, minus the withdrawn case of P7). Then the Debug build (last, without the neutralised copy: 0 error) and the same seven partitions in Debug (`suite/debug.summary`): the same counts, 0 failure. The suites rewrote the line ends of the four `docs/hero-trace-389-*.txt`: `git diff --ignore-cr-at-eol --quiet -- docs/` true, restored by `git checkout`, never indexed.

## 4. The proof of removal (real mutations by script, restored from byte copies, `git diff` empty after; `mutants/retrait.py`, the red lists in `mutants/*.red.txt`, `mutants/summary.txt`)

Selection run for each mutant: 479 tests (`mutants/filter.txt`: every `WindTome*` class, the registries' tests, `InstantItemsProductionTests`, `HeroItemUseTests`, `SpellSine`); not the whole suite per mutant (about 25 minutes each).

| Mutation | Red (exactly) | The plan says |
|---|---|---|
| `WindTome2Ai.Register` removed from `CreateForProduction` | 9: (p2), (p4) and the seven pins; (p1), (p3), (p5) green | as the plan |
| the three `0x32` entries back to the stub | 3: (p1), (p2), (p3); (p4), (p5) green | as the plan |
| the cancellation entry alone back to the stub | 1: (p3) | as the plan |
| `Cancel` neutralised (the overload with the count, through which the entry of the item and the vectors go) | 17: (c1), (c2) x6, (d1), (d3), (p3), (w7) for T = 35, 36, 100, 190, 212, 213, 214 only (T <= 34 and T >= 215 green) | as the plan |
| `Drive` neutralised (answers 0, writes nothing) | 93: (d1) to (d5), every (w) case but (w11), (p1), (p2), (p3); green: (t1), (k1) to (k4), (c1), (c2), (e1), (p4), (p5) | as the plan, see deviation 1 |
| `TornadoTick` neutralised (the overload returns at once) | 70: (k1) to (k4), (e1) (both), (p2) and the world cases of exactly the 45 keys where C65 writes a push (`mutants/keys_with_push.txt` = `t0/push_ticks.txt`; `mutants/red_keys.txt` holds 44 distinct key names (46 lines, two keys being played by two tests) plus `W9_ANotClassABlockNextToAClassAOne...` for `not_class_a_plus_class_a_pf`), plus (w2) `TheOneTargetAtTheTick35...`; green: (t1), (c1), (c2), (d1) to (d5), the other keys, (p1), (p3), (p4), (p5) | as the plan |

`mutants/cancel_neutralised_entry_only.red.txt` is a first attempt that neutralised the one-argument `Cancel` only (15 red: it leaves (c1) and (d1), which call the overload, green): kept to show why the overload is the right target.

## 5. Deviations from the plan, and findings

1. **(w11) stays green when `Drive` is neutralised**: it only reads the keys' `tc` (the 7 tests that read the keys and not the pilot, as at the end of T1 bis); the plan's "tous les (w)" is read as every (w) that plays a key.
2. **The production bench replaces the registry of the runner by a registry holding only the production C65 handler** (wrapped to note the pushes): the other sprites' native handlers are off anyway (`NativeSpriteTypeFilterForTests = {24}`), as in T1 bis. A production registry without the key leaves the code unregistered, which is what makes (p2) alone red when `Register` is removed ((p1) and (p3) have no target, so C65 writes nothing).
3. The mutants were run on the 479 selected tests, not on the whole suite for each mutant (see the section 4).

## 6. Files

`red_before.txt`, `green_after.txt`, `suite/part.sh`, `suite/release.summary`, `suite/debug.summary`, `mutants/` (`retrait.py`, the red lists, `summary.txt`).
