# E20.h4f1 T0r - results (annex, no code): the recount of D-E20-103

Run 2026-11-01 at the starting HEAD `58e6b6fc701817492f7d87990b7b413160696787` (branch `chantier/theme2-attaques-objets`). T0 measured at `261b38e5`; since then E20.h3e0 (ADR-0120, `ModdedPos` rewritten at the end of the move of every active entity), E20.h3e0b (ADR-0121), E20.h3e1, E20.h3e2. Prediction written and filed first: `predictions.md` (the readers of `ModdedPosX/Y/Z` in the code are `PillarAi`, `PickupAi` and the clone; nothing in the path of the orbs, `TargetQuery`, `DistanceKey`, `HitPass` or the throwaway ports reads it; so every probe and the list (d) were predicted unchanged). Nothing under `Alundra/`, `Alundra.Tests/`, `CasaEngineMonogame/`, `alundra-datas-analyser/`, `alundra-project/`, `data-extracted/` is changed by the commit: the temporary files were removed and `git diff` is empty (the two `m` of the submodules were already in the status at the start).

## 0. Verdict

- **(a)** the suite at the HEAD of departure: **9 426 tests, 0 failure, 0 skipped** (Release, neutralised copy), seven partitions (section 1).
- **(b)** the probes of T0 replayed twice: **all 59 JSON outputs equal the filed manifest `t0/probes/out_manifest.txt`** (section 2); the `survey.py` and `cmp_probe.py` outputs are **byte-identical** to the filed ones (50 keys; 66 clauses, 65 PASS, 1 FAIL); the only red clause is the one of P5 that the revision 4.2 rewrote, and **the rewritten clause holds**. R-EL-9 (P10) holds on the three keys with `tcD` = `tc` (73, 73, 127).
- **(c)** the list (d) recounted by execution: **the same nine tests, name for name** (section 3).
- No probe changed, no list changed: nothing to explain by ADR-0120 or ADR-0121, as the prediction said. No stop.

## 1. (a) The suite

Build `dotnet build -c Release -p:CustomAfterMicrosoftCommonTargets=.../skipcopy.targets`, then `suite/part.sh <1..7> Release` (the script of `t0/suite/part.sh`, scratch folder renamed; `--no-build`, `--blame-hang-timeout 60s`, disjoint namespace partitions): 643, 332, 812, 1 923, 924, 2 329, 2 463 = **9 426**, 0 failure (`suite/release.summary`, the first seven lines). The suites rewrote the four `docs/hero-trace-389-*.txt` with CR line ends: `git diff --ignore-cr-at-eol --quiet -- docs/` true, restored by `git checkout`, never indexed. (T0 counted 9 370; the 56 more are the tests of h3e0, h3e0b, h3e1, h3e2.)

## 2. (b) The probes

The source `t0/probes/H4f1T0ProbeTests.cs.txt` copied to `Alundra.Tests/Probes/H4f1T0ProbeTests.cs` (it compiles unchanged at this HEAD; its pilot, cancellation and C75 are throwaway ports inside the test, no other wiring is needed). Command, twice: `H4F1_OUT=<dir> H4F1_KEYS=<disc/keys> H4F1_AIMED=<t0/aimed.json> dotnet test Alundra.Tests -c Release -p:CustomAfterMicrosoftCommonTargets=<skipcopy.targets> --filter FullyQualifiedName~H4f1T0ProbeTests --blame-hang-timeout 60s` (5 tests, 42 s and 41 s, green).

- The two runs are byte-identical (`diff -rq`, 63 files). `p1.txt`, `p18_dir.txt`, `K_all.log` are identical to the filed ones.
- The manifest: the filed `t0/probes/out_manifest.txt` is the MD5 of each file with the entity hash code (the `id` keys) dropped. The normalisation, not written in T0, is `json.dumps(strip_id(json.load(f)), sort_keys=True)` (found by trial on `cast.json`, then applied to the 59 files): **59 of 59 equal to the filed MD5, on both runs**. The new manifest (same normalisation) is `probes/out_manifest.txt`.
- `python -B -I t0/probes/survey.py <o1> disc/keys` gives `probes/survey.txt`: identical to `t0/probes/survey.txt` (CR dropped), also on the second run.
- `python -B -I t0/probes/cmp_probe.py <o1> disc/keys critic t0` gives `probes/cmp_probe.out`: identical to `t0/probes/cmp_probe.out`: 66 clauses, 65 PASS, 1 FAIL (P5, "the controller gravity is the map's after `ResyncControllerFromFlags` and 0 before it", the clause the revision 4.2 rewrote).
- The rewritten clause (plan section 1.31.9, P5: `Flags 0x32134`, `ForceZ` 622 592, the pushes, the draws, "le contrôleur inchangé par `ResyncControllerFromFlags`"): measured on `cast` at 342, slots 1 to 3: flags 0x32034 to 0x32134, `Controller.Settings.Gravity` 0 to 0, `MaxFallSpeed` 0 to 0, `WalkabilityMask` 64 to 64; run again with the call removed (`H4F1_NORESYNC=1`): `survey.py` identical to the run with the call. It holds.
- P10, R-EL-9 (the three keys): `wall_col5` tc 73 / tcD 73, `step_hb1_col5_9` 73 / 73, `walk_north_into_wall` 127 / 127; all columns equal up to `min(tc, tcD) - 1`; (a) (b) (c) PASS; the item freed at 169 / 169, 169 / 169, 178 (key 197); as in T0.
- P1 to P25 as `t0/results.md` section 5, clause for clause (the clause outputs are identical). The two integer-corner vectors (ids 4030, 4031): binary 12, DLL 12.

The temporary probe file removed; no change under `Alundra.Tests/`.

## 3. (c) The list (d), by execution

Throwaway wiring (never committed), as T0 (d): `Alundra/Ai/Items/WaterTome1Ai.cs` with `Keys = { (ProgramCTick, 75) }`, `Register` (the key `(C, 75)` for the type 19, a handler that does nothing), `Drive` (returns 1) and `Cancel` (nothing); in `PlayerManager.cs` the three entries of the item `0x2D` (the start by `TomeStart`, the driver, the cancellation); in `NativeSpriteRegistry.CreateForProduction` the line `WaterTome1Ai.Register(registry);`. The T0 ports of the driver were richer; no test outside the two named below runs the item 45 through the production path (`rg` of `0x2D` and of the item 45 in `Alundra.Tests`), so a no-op driver is enough to recount which tests move. Build Release, the seven partitions (`suite/part_wired.sh`; `suite/wired.summary`, the last seven lines: failures 1, 3, 3, 1, 1, 0, 0 = **9**), then `git checkout` of the two files and the class deleted: `git diff` empty.

The nine failing tests (`list_d.txt`) equal `t0/list_d.txt` name for name:

- the seven sums of the production registry: `NativeSpriteRegistryTests.ProductionRunner_RegistryHolds...`, `LiftableAiRegistrationTests.R1_...`, `ChargedArrowAiTests.C2_...`, `WaveSwordLifeTests.V3_...`, `BallFlamesTests.M3_...`, `WindTome1ProductionTests.P5_...`, `WindTome1AiTests.E1_...`;
- `HeroItemUseTests.A4_TheStubOfAnItemAnotherSliceCarries_...` (it takes the item `0x2D` as the remaining stub; the plan's h4f2 revision 7.2 settles it);
- `InstantItemsProductionTests.P7_TheEntriesOfTheOtherSlices_StayTheirs_TheStubsAreStillSilent(item: 45, isStub: True)`.

`TomeStartTests`, `PillarAiRegistrationTests`, the presets of `TestSaves` (the new `roche-m10` included) and `TestSavesTests` do not move.

## 4. The stop test

No key of the tranche and no bound of R-EL-9 ceases to hold; no probe, no manifest line, no list entry differs from T0. The change of ADR-0120 (`ModdedPos` rewritten at the end of the move) is read by no code of the path of the orbs, of the query, of the contact pass or of the throwaway ports (`predictions.md`), which the identical outputs confirm. ADR-0121 (the bomb and the bean take part in the tick of their birth) and the extension of `KeyAnimationOf` to the pickup objects born by an opcode touch no entity of type 19.

## 5. Files

`predictions.md` (before any run); `results.md`; `probes/` (`survey.txt`, `cmp_probe.out`, `out_manifest.txt`, `p1.txt`, `p18_dir.txt`, `K_all.log`, `Critic_all.log`); `list_d.txt`; `suite/` (`part.sh`, `part_wired.sh`, `release.summary`, `wired.summary`).
