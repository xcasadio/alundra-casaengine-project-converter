# E20.h4e1 T0 - results (annex, no code)

Run at the starting HEAD `ab73d7975c9c6379e56593784d80ebe3deb48a9e` (branch `chantier/theme2-attaques-objets`, 2026-10-29). Plan: `docs/plan-e20-heros.md` section 1.31.7 (READY at the closing re-reading) and section 1.31 (R-EL-1 to R-EL-6, R-EL-6 revised 2026-10-25). Binary `ALUN_CD.EXE` (France), SHA-1 `a705f8dab665645af5dfaf8fb348c7926b5caa58` (checked), read by the
scripts at `D:\development\repo\Alundra Remake\Alundra (France)\Alundra (France)_extracted\ALUN_CD.EXE`. Python 3.14.2. Nothing under `Alundra/`, `CasaEngineMonogame/`, `alundra-datas-analyser/`, `alundra-project/`, `data-extracted/` was changed; the throwaway probe test was added to `Alundra.Tests/Probes/` for the runs and removed (the source is filed as `probes/H4e1T0ProbeTests.cs.txt`, never committed as code).
The line numbers of the plan date from 2026-10-18; the symbols were re-read at the HEAD.

## 0. Verdict: DONE, no stop of the plan reached; (a), (b), (c), (d), (e) done; no probe contradicted; two clauses of the PLAN to note (section 4, grain of a test seam, not probes)

- (a): every replay is identical on two runs and identical to the filed files (section 2).
- (b): no class read or written by the vectors lacks a member (`mapping_scan.txt`: 0), the line "`+0x144` -> `IsOnGround`" replaced by the rule of the host (`mapping.md`).
- (c): the 11 probes hold on the DLL (50 clauses, 0 FAIL, `probes/cmp_probe.out`); every entity row of the throwaway run equals the key row by row (cast 266 rows, `one_near_dec` 266, `plateau_h64` 266, the two edges, the four cliffs; 0 difference), the `+0x144` of the destroyed newborns excepted, which is the point of D-H4E1-5.
- (d): the predicted list, recounted: EMPTY (section 5).
- (e): `check_names.py --rules` is green with `WindTome1Ai`, `WindTome1AiTests` in place (section 6).

## 1. (a0) The starting HEAD and the suite

`git rev-parse HEAD` = `ab73d7975c9c6379e56593784d80ebe3deb48a9e`; build and suite in Release with the neutralised copy (`-p:CustomAfterMicrosoftCommonTargets=.../skipcopy.targets`), `--blame-hang-timeout 60s`, seven disjoint partitions by namespace prefix (`suite/part.sh`, each under the 10 minutes of the harness), `--no-build`:
**7 931 tests, 0 failure, 0 skipped** (635, 332, 512, 1 331, 619, 2 271, 2 231; `suite/release.summary`; the 7 930 of the end of h4d2 T2 + the test of the survivor of h4d2 T3). The suites rewrote the four `docs/hero-trace-389-*.txt` with CR line ends: `git diff --ignore-cr-at-eol --quiet -- docs/` true, restored by `git checkout`, never indexed.

## 2. (a) The replays, from copies

The scripts read the binary at an absolute path and write next to themselves: copied to the scratchpad (`.../scratchpad/h4e1-t0/rel1/`, `rel2/`, `tc1/`, `tc2/`, `w2_1/`, `crit1/` ...) and run there with `python -B`. Two executions of each; the manifests are in `replay/`.

| What | Command (from the copy) | Result |
|---|---|---|
| the 42 world keys (84 files) | `python -B wind1_key.py OUT` twice (3 min 29 s and 3 min 20 s) | the two sets of 84 files have identical SHA-1 (`replay/replay_keys_manifest_run1.txt`, `_run2.txt`) and equal `disc/keys/MANIFEST.sha1`. NOTE: the script's docstring says it writes `OUTDIR/MANIFEST.sha1`; it does not (the 84 hashes were taken by `sha1sum` after the run, then compared, sorted by name, with the filed manifest) |
| `trace_cast.py 0x31` of `e20-h4` | `python -B trace_cast.py 0x31` from a copy of `e20-h4/work/oracle/`, twice | identical to each other and to `disc/out/replay_trace_cast_31.txt` (MP 4 -> 3, hero `0x34` at the tick 102, item freed at 129, 7 strikes born 42..102) |
| the 800 vectors | `python -B wind1_vec.py 800 20261018 OUT` twice (4.6 s) | SHA-1 `c0a0ca51f920bc3e8710c72289fd5003976824b4` on both, equal to the filed `disc/vec/vec_wind1_80035EB0.json`; "mismatches with my model: 0"; coverage driver 218/218, guard 19/19, query 94/94, sort 91/91, cancel 22/62 (`replay/vec_run1.log`, `_run2.log`) |
| the replay from an empty memory | `python -B wind1_replay.py VEC` twice | "800 vectors, reads=23524 words, writes=3512 words, replay: all ok" twice; equal to `disc/vec/vec_wind1_replay.txt` |
| the 45 mutants of the model | `python -B wind1_mut.py 800 20261018` twice | "mutants 45, killed 45, survivors 0" twice; the two logs identical and equal to `disc/out/mutants.txt` |
| the 48 mutants of the critic | `python -B wind1_mut.py 800 20261018` from a copy of `critic/work2/` (its tools, with the three query mutants more) twice | "mutants 48, killed 48, survivors 0" twice; the two logs identical |
| the bound check | `python -B wind1_boundcheck.py keys` twice | "ALL IDENTICAL" (the inclusive-bound rows equal the binary rows under the decoy), the two logs identical and equal to `disc/out/boundcheck.txt` |
| the 12 keys of the critic | `python -B critic_keys.py OUT` from a copy of `critic/work/`, twice | the 24 files identical on the two runs and equal to `critic/critic_keys/MANIFEST.sha1` (`replay/critic_keys_manifest_run1.txt`, `_run2.txt`) |
| the cliff scenario | `python -B cliff_scen.py HB OUT` for HB 2, 8, 9, twice | the 6 files identical on the two runs and equal to the three `wind1_cliff_hb<N>_pf` of the critic's keys (`replay/cliff_scen_manifest_run1.txt`, `_run2.txt`) |

## 3. (b) The table of the words and the rules of the adapter

`mapping.md` (with `mapping_scan.py`, `mapping_scan.txt`): the classes of addresses read / written by the 800 vectors, each with its member of the DLL, and the rules of the adapter. **No class without a member: no stop.** The line "`+0x144` -> `IsOnGround`" is replaced by the rule of the host of D-H4E1-5 (the host gives the newborn a position and a floor such that `PosZ <= FloorHeight` equals the word of the vector).
The scan first reported three classes without a member in my own table (the word read at `+0xB4`, and two words of the executable's jump table of the cancel dispatcher); they are the `HitAnimByte` of h4b1 and the executable tables the rule of h4d2 leaves unmapped: my table was incomplete, the plan's was not (`mapping.md` has them).
Members the plan says to create "if the other slice did not": **the function of the count EXISTS** (`TargetQuery.StoredCount`, D-H4D2-5), h4e1 reuses it; `ItemLastTargetSlot` (proposed name of the field of D-H4E1-2) does not exist and has no homonym (`rg LastTarget Alundra`: only `LastTargetAnimationId` and `LastTargetDirection`).

## 4. (c) The probes of the DLL

Predictions: `predictions.md` (written and filed BEFORE the first run of the probes; the expected values come from the keys by `key_facts.py`, `key_facts.txt`, `expected.json`, none from the DLL). Bench: as `predictions.md` says (the real world of the map 14, the flat field with the relief of each key, a throwaway port of the driver `0x80035EB0` written from the plan's facts only, with the production
`TargetQuery.Find` / `StoredCount`, E1 in line, the cancellation neutral). Command: `H4E1_OUT=<dir> dotnet test Alundra.Tests -c Release -p:CustomAfterMicrosoftCommonTargets=<skipcopy.targets> --filter FullyQualifiedName~H4e1T0ProbeTests --blame-hang-timeout 60s` (13 tests, 13 passed in 11 s; the rows are in `probes/out/`; two runs identical, `diff -rq` empty);
the comparison is `probes/cmp_probe.py` (output `probes/cmp_probe.out`: **50 clauses, 0 FAIL**). The comparator was checked by corrupting one value of the DLL rows in a copy: it reports the difference.

| Probe | Result |
|---|---|
| P1 | **holds**: seven strikes at 42, 52, ..., 102 in the slots 1, 2, 3, 4, 1, 2, 3; the Z of the first over the fall 7 831 553, 7 241 729, 6 619 137, 5 963 777, 5 275 649 (the key minus 1); on the ground at S+11 with Z 0; `ForceZ` -557 056 at S |
| P2 | **holds**: the target block's `FrameCollisionTickCounter` is 25 at the ticks 51, 76, 101 (24 the tick after); 9 draws at each (10 steps with the frame step); the first strike is on the target (140, 100) in the branch target |
| P3 | **holds**: `ForceResetAnimationFlag` 1 at S+36, status 4 at S+37, `Destroyed` with `Slot < 0` at S+38 for the seven strikes; the slot 1 is taken again at the tick 82 |
| P4 | **holds**: status 2 at the end of the birth tick; (X, Y) constant from S to S+10 |
| P5 | **holds**: `edge_west_x20` (five births outside the grid) and `edge_north_y10` (five): X 3.0 px / Y 2.0 px at the birth tick as the key, `ForceAdjusted` 1 for those and only those |
| P6 | **holds**: `plateau_h64` lands at 48, 58, 68, 83, 88, 98, 113 (S+6 for the five on the plateau, S+11 for the two others), Z 4 194 304 on the plateau (the key 4 194 305 minus 1), 0 for the others. **A wording slip of my prediction, not of the DLL**: the sentence listed the landings "48, 58, 68, 88, 98" then "the sixth at 83, the seventh at 113"; the order of the births makes 83 the fourth and 113 the seventh. The set is the plan's (five at S+6, two at S+11) |
| P7 | **holds**: on `cliff_hb9` `PosZ <= FloorHeight` is 1 at the returns of the births of the ticks 72 and 102 (`PosZ == FloorHeight == 9 437 184`, the key 9 437 185 minus 1) and 0 for the five others; 0 for every birth of `cliff_hb8` (`PosZ` 8 388 609, floor 8 388 608, the plan's "0x800001") and of `cliff_hb2`, and on the flat field (floor 0) |
| P8 | **holds**: the strike lands at Z 0 (the ground), also the one born on the target block |
| P9 | **holds**: `IsOnGround` is 0 at every return, `cliff_hb9` included (and `ForceAdjusted` 0): the reason for D-H4E1-5 |
| P10 | **holds**: the newborns destroyed at their birth (72, 102 on `cliff_hb9`; 42, 82, 92 on `cliff_hb9_gateoff`) have the status 4 in the row of their birth tick, no effect and no sound is emitted in the two runs, and the slots of all births equal the key's (the slot 2 of the tick 42 is taken again at 52, the slot 2 of 92 at 102) |
| P11 | **holds**: after every frame t the state equals `rng0(t+1)` and the steps equal `draws(t) + 1`: `cast` 153 steps (14 draws + 139 frames), `one_near_dec` 188 (39 + 149), `cast_gateoff` 155 (16 + 139) |

Two observations, flagged (the grain of the test seam, not probes):
1. **The blocks of the targets in the host.** A block spawned by `SpawnEntityBySpriteIndex(hero, false, 25, x, y, 0, 0)` gets `PosZ` 1 in the DLL (the interface adds 1), while the key's block is at the binary Z 1, i.e. the DLL's 0: the first strike on a target was born one unit too high (7 831 554 instead of 7 831 553) and the whole-row comparison of `one_near_dec` failed on `z` alone. The probe spawns the blocks (and the decoy) with the Z argument -1 (`PosZ` 0): T1's world tests must do the same (the strike's Z is `target.PosZ + 0x800000`).
2. **The `+0x144` of the destroyed newborns.** The key's row of a newborn destroyed at its birth has `ground` 1 (the binary word); the DLL's row has `IsOnGround` 0 (it never writes it at the birth), by design (D-H4E1-5). The comparison of the destroyed rows excludes the word and replaces it by the clause "destroyed in the key <=> `PosZ <= FloorHeight` at the return" (`cmp_probe.py`). On `cliff_hb8` the key's `ground` at the birth tick of the two non-destroyed strikes is 1 (they land on the ledge in the tick's physics) and the DLL's is 1 too: the rows are equal.
Information: at 2 and 3 ticks per frame the births are the same (42 + 10k) and every strike ends at S+37 (`cast_t2`, `cast_t3`); `cast_gateoff` (first strike at the tick 32, eight strikes) equals its key row by row (304 rows).

## 5. (d) The predicted list, recounted at the starting HEAD

**EMPTY, as the plan says.** Recount:
- The sums of keys of the production registry are FIVE (`NativeSpriteRegistryTests`, `LiftableAiRegistrationTests.R1`, `ChargedArrowAiTests.C2`, `WaveSwordLifeTests.V3`, `BallFlamesTests.M3`, with their secondary sums): the registry holds 31 keys at the HEAD (`list_d.txt`); h4e1 adds no key (E1 in line, the sprite 22 has A0, C0, D0), so none of them moves.
- `UnhandledWeaponSpriteCodes({22}, catalog, production)` is empty at the HEAD and on an empty registry (`list_d.txt`): the type 22 needs no handler; `ProductionWiredWeaponTypes` (3 4 7 11 12 14 15 27 28 29) is unchanged.
- No existing test presses the Circle with the tome 49 on the production seams: the tests of the item table that name `0x31` (`HeroItemUseTests.A3_...`, `TomeStartTests`, `TomeStatesTests.T4_...`) install the three seams themselves (`Seams(rig)`, `ItemStartForTests`, `ItemCancelForTests`); the only test that reads the production stubs (`HeroItemUseTests` line 318) names the item `0x20`. The presets of `TestSaves` do not move.
- The loops that make a type 22 born without ticking it (`SpawnBySpriteIndex*` tests) do not move.

## 6. (e) The names

`python -B tools/dll-structure/check_names.py --rules` with `Alundra/Ai/Items/WindTome1Ai.cs` (`internal static class WindTome1Ai`) and `Alundra.Tests/Ai/Items/WindTome1AiTests.cs` (mirror folder, ADR-0080) put in the tree for the check and removed after: 0 finding, 1 warning (the old `TextBoxGpu.cs` one), as before (234 -> 235 DLL files, 618 -> 619 test files).
`DistanceKey` (a method of `TargetQuery`) and `ItemLastTargetSlot` (a field of `EntityScriptProxy`) are members: the checker looks at files and top-level types; no homonym member exists (`rg DistanceKey`, `rg ItemLastTarget` in `Alundra/`: none).

## 7. The stop test

h0a, h4a, h4b1 done; `TargetQuery` keeps its contract and allows `DistanceKey` (the private `Key` returns a `uint`, additive); no existing test moves; no trace changes (the traces restored); every replay identical on two runs; no byte of table differs (the table of the executable is compared by (t1) in T1; the vectors read the nine words `{30..100, 0xFFFF}` of `0x800235E0`, which the scan lists); no word of the vectors without a member; no need to touch the engine; no name refused;
the answers of the author are the defaults of the plan (Q-H4E1-1 B, Q-H4B-2 and Q-H4B-3 correct). **No stop.**

## 8. Files

`predictions.md` (before the probes); `key_facts.py`, `key_facts.txt`, `expected.json`; `mapping.md`, `mapping_scan.py`, `mapping_scan.txt`; `replay/` (the manifests and logs of the two runs of each replay); `probes/` (`H4e1T0ProbeTests.cs.txt`, `cmp_probe.py`, `cmp_probe.out`, `out/` the rows); `list_d.txt`; `suite/` (`part.sh`, `release.summary`); `SHA1SUMS`.
