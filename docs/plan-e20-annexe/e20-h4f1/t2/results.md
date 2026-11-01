# E20.h4f1 T2 - results (phase B: the three entries `0x2D`, `WaterTome1Ai.Register`, the production tests)

Starting HEAD `ab686f7b` (branch `chantier/theme2-attaques-objets`, 2026-11-01), plan `docs/plan-e20-heros.md` section 1.31.9 (revision 4.3, READY); T0, T0b, T0r, T1 and T1 bis read, not redone. The list predicted by T0r is `t0r/list_d.txt` (unchanged from `t0/list_d.txt`, nine tests). Two commits: the tests first, red (`2abbf4b6`), then the code (`e0022fe3`).

## 1. What was written

- `Alundra/Hero/PlayerManager.cs`: the constant `WaterTome1Item = 0x2D` and the three entries: the start (`TomeStart`, the tomes of h4a), the pilot (`WaterTome1Ai.Drive`), the cancellation (`WaterTome1Ai.Cancel`, in `CancelItemMode`). The item `0x2E` stays the last named stub (its cancellation, which the binary shares with `0x2D`, is h4f2's). Comments of the stubs updated.
- `Alundra/Ai/NativeSpriteRegistry.cs`: `WaterTome1Ai.Register(registry)` in `CreateForProduction` (+1 key, `(C, 75)` for the type 19), the two summaries.
- `Alundra/Ai/Items/WaterTome1Ai.cs`: the class summary (no longer "inert in production").
- Tests: `Alundra.Tests/Ai/Items/WaterTome1ProductionTests.cs` (P1 to P6); `WaterTome1Run.ForKeyInProduction` (no seam installed; C75 is the handler the registry of production held, looked up before the registry of the runner is replaced by an empty one, the filter of the native types restricted to the type 19, as in `WindTome2Run`); `WaterTome1Compare.Options.ReleasedOnce` (the word `+0x290` expected is the key's less one from the line where the key's word of that orb is 0, the line of the release; no other column changes); the seven sums of the production registry derived (`WaterTome1Ai.Keys.Count` added, and `WaterTome1Ai.Register(sum)` in the three tests that build a sum registry); `HeroItemUseTests.A4_TheStubOfAnItemAnotherSliceCarries_...` passed to `0x2E`; the `[InlineData(0x2Du, true)]` (item 45) case of `InstantItemsProductionTests.P7` withdrawn.
- Which tests are which: (p1) `cast` (Rond with the tome 45 alone, magic 4/4, life 4/12): the births at 42, 62, 82, the heal at 112, the release at 342 (`+0x290` is -1 where the key's is 0), the item freed at 343, magic 3, 11 draws. (p2) `tgt_drop_near_qfix` (the plan's "`tgt_drop_near` (equal to `_qfix`)" read as the key named `_qfix`, the one the production query settings (true, 2) reproduce; the test also asserts the settings of its row). (p3) `hurt62` (R-EL-6). (p4) `UnhandledWeaponSpriteCodes({19}, catalog, production)` empty and `[(C, 75)]` with an empty registry. (p5) `circle_hold_343_350_circfix`, compared as it stands (it already writes -1 at the release), the landings 381 / 382, the new cast of 343. (p6) `TryGet(C, 75, 430)` false in the production registry and in an empty one.

## 2. Red before, green after

Before the code (`red_before.txt`): **12 red** of the 266 tests selected (the new tests, the seven sums and their neighbours, `HeroItemUseTests`, `InstantItemsProductionTests`): exactly (p1), (p2), (p3), (p4), (p5) and the seven sums of T0 (d) (`NativeSpriteRegistryTests.ProductionRunner_...`, `LiftableAiRegistrationTests.R1`, `ChargedArrowAiTests.C2`, `WaveSwordLifeTests.V3`, `BallFlamesTests.M3`, `WindTome1ProductionTests.P5`, `WindTome1AiTests.E1`). Green before: (p6), `HeroItemUseTests.A4_...` (on `0x2E`), `InstantItemsProductionTests.P7` (without its item 45 case). After the code: the same 266, **0 failure**.

## 3. Tests moved, against the predicted list

The list of T0r (nine tests): the seven sums (derived, now green), `HeroItemUseTests.A4_...` (moved to `0x2E`), `InstantItemsProductionTests.P7` item 45 (withdrawn): all nine are exactly the ones touched; no other existing test moved, no trace changed.

## 4. Proof of removal (real mutations, `mutants/mut.py`, applied by script, source restored from a byte copy, `cmp` identical, `git diff` empty after)

The filter of each run: every `WaterTome1*` class and the seven pin tests, `HeroItemUseTests`, `InstantItemsProductionTests` (421 tests); the failing tests are in `mutants/<name>.txt`.

| Mutation | Red (observed) | Plan | Verdict |
|---|---|---|---|
| m1 the `Register` call removed | 12: (p1) to (p5) and the seven sums; (p6) green | (p1)-(p5), the seven sums, (p6) green | equal |
| m2 the three `0x2D` entries back to the stub | 4: (p1), (p2), (p3), (p5) | exactly these; (p4), (p6) green | equal |
| m3 the cancellation entry alone back to the stub | 1: (p3) | exactly (p3) | equal |
| m4 `Cancel` neutralised (the overload with the count returns at once) | 20: C1, C2 (7 tests), D1, D3 (its posed orb), P3, W5 x 9 (the `hurt*` with T = 43, 62, 82, 83, 112, 142 and the three locks `crit_lock200`, `crit_lock342`, `crit_lock100_one_free`); the other `hurt*` green | (c1), (c2), (d1), (d3), (w5) for T in {43, 62, 82, 83, 112, 142} and the three locks, (p3) | equal |
| m5 `Drive` neutralised (the overload returns 0) | 97: D1 to D7, every (w) (W1, W2, W2c, W3, W4, W5, W6, W7, W8 with `hero_in_water_cols3_5`, W9, W10), P1, P2, P3, P5; green: (t1), (t2), K1 to K3, H1, C1, C2, E1, P4, P6 | (d1)-(d7), all (w), (p1), (p2), (p3), (p5); green (t1), (t2), (k1), (k2), (h1), (c1), (c2), (e1), (p4), (p6) | equal |
| m6 `OrbTick` neutralised (the overload returns at entry) | 88: K1, K2 (26), **K3 (2)**, E1, P1, P2, P3, P5 and the world keys where an orb executes a C75: W5 x 11 (`hurt62`, 82, 83, 112, 142, 143, 200, 300 and the three locks; `hurt10`, 33, 34, 41, 42, 43 green), W7 x 2 (`table_full` green), W8 x 3 (`hero_in_water_cols3_5` green), W1, W2, W2c, W3, W4, W6, W9, W10; green: T1, H1, C1, C2, D1-D7, P4, P6 | (k1), (k2), (e1), (p1), (p2), (p3), (p5) and exactly the 47 keys of T0 (a) that run a C75 (the 8 that do not: `hero_in_water_cols3_5`, `hurt10`, `hurt33`, `hurt34`, `hurt41`, `hurt42`, `hurt43`, `table_full`) | equal, plus K3 (section 6) |
| m7 `ReleaseOnce` ignored (the overload treats it as false) | 6: K2 (the true case), **K3 (the production settings)**, P1, P2, P5, W4 (`_circfix`); P3, P4, P6 and the other tests green | the true case of (k2), `_circfix` of (w4), (p1), (p2), (p5); (p3), (p4), (p6) green | equal, plus K3 (section 6) |

## 5. Suite

Release with the neutralised copy (`-p:CustomAfterMicrosoftCommonTargets=.../skipcopy.targets`), seven disjoint partitions (`suite/part.sh`, `suite/release.summary`), `--blame-hang-timeout 60s`: 643 + 332 + 987 + 1 923 + 923 + 2 329 + 2 463 = **9 600 tests, 0 failure** (the 9 595 of the starting HEAD plus the six of `WaterTome1ProductionTests`, less the withdrawn case of P7). Then the Debug build (last, without the neutralised copy) and the same seven partitions in Debug (`suite/debug.summary`): **9 600, 0 failure**. `cmp alundra-project/Alundra.dll Alundra/bin/Debug/net9.0-windows/Alundra.dll`: identical (SHA-1 `e16b4ed45c121ef6f143478cee543ad3bca9f7d6`). The suites rewrote the four `docs/hero-trace-389-*.txt` with CR line ends; `git diff --ignore-cr-at-eol --quiet -- docs/` true, restored by `git checkout`, never indexed. `python -B tools/dll-structure/check_names.py --rules`: 0 finding (the old `TextBoxGpu.cs` warning only; 244 DLL files, 678 test files).

## 6. Deviations and findings

1. **(k3).** The plan's proof of removal of `OrbTick` and of `ReleaseOnce` names (k1), (k2), (e1) and the true case of (k2), but the phase A1 also delivered the two `K3_TheRegisteredHandler_...` tests (the handler of the registry: the hero of the world, the Circle of the state, the production settings and `ReleaseOnce`). They run `OrbTick` through the registry, so m6 turns both red and m7 turns the second red. The plan's text omits them (it lists "(k1) to (k3)" only in the T1 assignment); not a defect of the code or of the mutation. For the proof the extra red tests are those two named tests.
2. **The word `+0x290`** is the only column that differs between the DLL of production and a key without the corrected release (D-H4F1-9): `ReleasedOnce` shifts it by one from the release line of each orb; every other column of `cast` and `tgt_drop_near_qfix` equals the key. `circle_hold_343_350_circfix` needs no shift.
3. **Cancellation of `0x2E`.** The binary routes `0x2D` and `0x2E` to `0x80034C54`; only `0x2D` is wired here, as the plan says (m3 leaves exactly (p3) red); the entry for `0x2E` is h4f2's.
4. No stop: no key differs, no existing test outside the predicted list moved, no trace changed, the engine, the converter, the data and `alundra-datas-analyser` were not touched.
