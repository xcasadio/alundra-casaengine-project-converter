# E20.h1 T0 - results (annex, no code)

Run at the starting HEAD `1d3b049f8957e08980b3030368a729a7817f735d` (branch `chantier/theme2-attaques-objets`, 2026-10-29). Plan: `docs/plan-e20-heros.md` section 1.30.5 (revision 6, READY) and section 1.31 (R-EL-1 to R-EL-6). Binary `ALUN_CD.EXE` (France), SHA-1 `a705f8dab665645af5dfaf8fb348c7926b5caa58` (checked), read by the scripts at `D:\development\repo\Alundra Remake\Alundra (France)\Alundra (France)_extracted\ALUN_CD.EXE`. Python 3.14.2, capstone 5.0.7. Nothing under `Alundra/`, `Alundra.Tests/`, `CasaEngineMonogame/`, `alundra-datas-analyser/`, `alundra-project/`, `data-extracted/` was changed (throwaway probes and real mutations were applied and removed, `git diff` empty after each).

## 0. Verdict: no stop of the plan reached; one FINDING that the plan does not foresee (section 4, the pools of the vectors) and a few corrections of text

- (a0): 8 020 tests, 0 failure, in Release (neutralised copy), seven partitions (`suite/`).
- (a): the oracle rerun gives the same SHA-1 for the 46 files of `out/SHA1SUMS_vectors_keys.txt`; `critic/c_replay.py` 2 649 on 2 649 (and 31 on 31 for the Start + Select vectors), twice identical.
- (b): the six keys are remade (36 keys, two runs identical, the 30 of the discovery unchanged to the byte); `spotion_two_uses` reads "one use then a refusal".
- (c): the adapter covers every address (0 unmapped); the "binary only" vectors are marked in `vector_classes.tsv`: the 15 + 18 of the plan, and **865 more of a class the plan does not name** (section 4).
- (d): P1 to P5 hold (32 keys, 12 150 clauses, 0 failure).
- (e): the predicted list recounted; (f) h0a done; (g) the names pass the guard; (h) the five traces are five refusals (predicted); (i) the census: 6 wired by other slices, 5 of h1, 5 silent stubs.
- The six existing bodies of `HeroHeals` agree with every vector they can take: 1 032 vectors replayed from the C#, 0 failure (section 6). No body is missing.

## 1. (a0) The starting HEAD and the suite

Build and suite in Release with `-p:CustomAfterMicrosoftCommonTargets=.../skipcopy.targets`, `--blame-hang-timeout 60s`, seven disjoint partitions (`suite/part.sh`, as `e20-h4e1/t2/suite/part.sh`): **8 020 tests, 0 failure, 0 skipped** (635, 332, 598, 1 331, 619, 2 274, 2 231; `suite/release.summary`). The suites rewrote the four `docs/hero-trace-389-*.txt` with CR line ends: `git diff --ignore-cr-at-eol --quiet -- docs/` true, restored by `git checkout`, never indexed. The Debug build is T3's (last).

## 2. (a) The replays, from copies

Copies in the scratchpad (`.../scratchpad/h1-oracle/disc_oracle/`, `.../critic/`); the scripts write next to themselves.

| What | Result |
|---|---|
| `bash run_all.sh` (copy of `disc/oracle/`, 2 min 27 s) | `out/SHA1SUMS_vectors_keys.txt` identical to the filed one (`replay/oracle_SHA1SUMS_vectors_keys_rerun.txt`; `diff` empty); the manifests of its two key runs identical (`replay/oracle_keys_compare_out_rerun.txt`); `replay_out`, `check_model_out`, `mutants_out`, `check_startselect_out`, `loaddelay_out`, `rw_classes_out`, `gen_out`, `keys_run1_out` identical to the filed outputs (`gen_startselect_out` differs only by the absolute path of the copy it prints) |
| `critic/c_replay.py` on the regenerated `vec/` | `TOTAL 2649/2649 load-delay hazards seen: 0`, twice identical (`replay/critic_replay_vec_run1.txt`, `_run2.txt`); on `vec_ss/` `TOTAL 31/31` (`replay/critic_replay_vec_ss_run1.txt`) |

## 3. (b) The six keys added

`keys_h1_t0.py` is a copy of `disc/oracle/keys_h1.py` (run from a copy of `oracle/`) with the pad of a key as a function, the deep-water field (`make_water`, as `critic/c_swim.py:15-21`: the whole field in cells `0x0800`, slope 4) and the swim boots `0x1B`, and `pos0` (the hero's position BEFORE the tick) in the rows of the new keys. 36 keys written twice: **the two manifests identical** (`keys/manifest_36_run1.txt`, `_run2.txt`), and the 30 lines of the discovery identical to `disc/oracle/keys/manifest.txt` (same bytes). The six new files are `keys/key_*_pf.json`. No read of an unwritten byte on any (`uninitialised_reads` empty).

| Key | What the machine does |
|---|---|
| `herb_two_uses` | count 3, life lowered to 3 at the tick 29, Circle at the ticks 1 and 30: two uses (sound 49 each, count 3 to 2 to 1), the life 3 to 8 each time, one effect each |
| `spotion_hp3of19` | life 3 of 19: 3 + max(10, 19 / 2 = 9) = 13, four sparks, 8 draws |
| `herb_walk_east` | RIGHT held, Circle at the tick 30: the effect at X 11 106 304 = the hero's X BEFORE the tick (`pos0`; after the tick 11 266 048) |
| `herb_jump` | Cross at the tick 1, Circle at the tick 6, in the air: the effect Z 2 359 297 = `pos0` Z 1 310 721 + 0x100000 |
| `herb_deepwater_rest` | water field, boots, animation 0x1D, Circle at 10: drunk (sound 49, one effect Z 1 048 577), life 3 to 8 |
| `herb_deepwater_swim` | same, RIGHT held (animation 0x0F), Circle at 20: drunk, the effect X 8 278 144 = `pos0` |
| `spotion_two_uses` (existing) | read: one use at the tick 1 (3 to 18, count 1 to 0, alarm 400 then sound 49), a refusal (sound 3) at the tick 35 |

## 4. (c) The adapter, the "binary only" vectors, and the FINDING

`adapter_scan.py` (output `adapter_scan.txt`): every address read or written by the 2 267 vectors of the five starts and the six heals falls in a class with a member of D-H1-7 (hero fields, `PlayerStats.Mp/MpMax`, `NumberOfItems`, `ItemsCount`, `GameRandom.RandomSeed`, `EffectSlot` fields, `BurstTableX/Y`): **0 unmapped, no stop**. The table of the adapter is the one of `disc/report.md` section 3.g, completed by the scan (versed to `README.md`).
`vector_classes.tsv` marks each vector: 15 `table_size` (3 per start; D-H1-7), 18 `a0_not_hero` (3 per heal; D-H1-1), as the plan says.
**FINDING (not in the plan, a decision for the main session before T1):** **865 of the 2 267 vectors cannot be replayed by any C# member either**: their hook `0x8003BDD8` answers a creation after a refusal ("alternated", "random" pools of the generator; 161, 72, 161, 7, 160, 14, 135, 16, 139 by file, `adapter_scan.txt`). The adapter maps the hook to `EffectReservoir.Create`, which can only answer a prefix of obtained creations then refusals (a full pool stays full inside a body; the binary's pool is scanned from its start and nothing is freed between two creations of a body), so those pools are unreachable in the game, although the generator labels many of them `game`. The 32 keys cover the reachable pools (`*_pool_*`, K free slots). Proposal: a third class "binary only", `pool_nonprefix`, in D-H1-7 (it leaves 1 369 replayable vectors, all the reachable pools); the alternative is to build a test double of the reservoir, which the plan does not foresee and the class `EffectReservoir` (sealed, `Create` not virtual) does not allow without touching `Alundra/`. T1 (v1)/(v2) must say "the vectors minus the binary-only ones" with this class named, or the plan keeps its two classes and (v1)/(v2) cannot be green.

## 5. (d) The probes P1 to P5

Predictions: `predictions.md` (written and filed BEFORE the first run of the probes; the expected values come from the keys by `key_facts.py`, `key_facts.txt`, `expected.json`, none from the DLL). Bench: as `predictions.md` says; the source is `probes/H1T0ProbeTests.cs.txt` (throwaway, added to `Alundra.Tests/Probes/` for the runs and removed). Command: `H1_OUT=<dir> H1_KEYS="<disc/oracle/keys>;<t0/keys>" dotnet test Alundra.Tests -c Release -p:CustomAfterMicrosoftCommonTargets=<skipcopy.targets> --filter FullyQualifiedName~H1T0ProbeTests --blame-hang-timeout 60s` (3 tests, 3 passed in 38 s); the rows are in `probes/out/A/`, `probes/out/B/`; two runs identical (`diff -rq` empty); the comparator is `probes/cmp_probe.py` (output `probes/cmp_probe.out`: **keys probed 32, 12 150 clauses, 0 FAIL**). The comparator was checked by corrupting a value in a copy: it reports 41 failures. The four keys that move or swim (walk, jump, two deep waters) are not run on the DLL (the plan gives them to the world tests of T1); the machine side is done (section 3).

| Probe | Result |
|---|---|
| P1 | **holds** on the 32 keys: after every frame the state of the generator equals `rng0(t+1)` of the key and the steps equal `draws + 1` (9 at the use tick of the potion S, 17 of the brew, 5 for two sparks, 1 elsewhere), on the variant A (production queue, the effects read after the frame) and B (applied at once) |
| P2 | **holds** on the variant B (creation values): glow Z 1 048 577, `ForceZ` 131 072; rings Z 524 289, `ForceZ` 196 608 with the offsets of the tables; sparks Z 1 048 577 and their two draws; the animations 0, 2, alternating 2/0. On the variant A the effect already carries one update of the reservoir (`Z + ForceZ`: 1 179 649 for the glow) because the frame applies the queue and ticks the reservoir in the same frame: **the world tests of T1 must read the effects as (e1) says, after `RunFrame`, and compare creation values by the same route as `ItemEffectsTests` (`RunFrame(0, ...)`) or add the one update; they cannot compare the creation values after a game frame.** |
| P3 | **holds**: a reservoir filled to 128 - K gives K creations then refuses (0, 3 rings, 2 sparks with 4 draws, 0 sparks with 0 draws, 5 of 8 rings), a refused spark draws nothing |
| P4 | **holds**: at the end of every tick `PlayerStats.HpMax` = `Hero.HpMax` and `PlayerStats.Hp` = `Hero.Hp` (19, 24, 25, 30, 40 included) |
| P5 | **holds**: `SfxBank.TryResolve` answers true for 3, 48, 49, 50 and 400 (`probes/out/p5.txt`), one tone each, `skip_reason` null, the wave files exist |

Two points of the bench worth noting for T1 (not probe failures): **`GameState.LowHpAlarmCounter` is a session global** (the alarm of the low life, `PlayerAnimationEffects.PlayerLowHpAlarm`, sound 400 every 46 ticks); the keys with a life of at most a fifth of the maximum (`herb_hp3of24`, `3of25_odd`, `3of40`, `lpotion_hp1of24`, `spotion_hp3of19/25/30`, `spotion_two_uses`) contain the sound 400 BEFORE the heal at the tick 1, and the DLL plays it too, in the same order, **only if the counter is 0 at the head of the run** (a first probe run that did not reset it saw the sound 400 for `herb_hp3of24` alone). Every T1 world test must set `GameState.Instance.LowHpAlarmCounter = 0`. And the sound events of a key list the 400 in the order of the code: the comparison must keep it.

## 6. (i) `HeroHeals.cs` against the vectors

`probes/H1T0VectorProbeTests.cs.txt` (throwaway): the six existing bodies (`Herb`, `LargeHeart`, `SmallPotion`, `LargePotion`, `LargeCrystal`, `Brew`) replay every replayable vector of their file by the adapter: the entity's life, the stats' magic, the generator, the effects created (animation, X, Y, Z, forces) of the vectors where a0 is the hero and the pool is a prefix: **1 032 vectors (298, 159, 163, 138, 137, 137), 0 failure** (`probes/out/vector_replay.txt`). The checker was checked by a real mutation (`Math.Max(5, ...)` to `Math.Max(6, ...)` in `Herb`, reverted): 62 failures (`probes/out/vector_replay_mutant_herb_min6.txt`). No existing body contradicts a vector; no body is missing (the five starts call these six).

## 7. (e) The predicted list

`list_e.md`. The tests that observe the effects of each body, by real mutation (the `Emit` call removed): `ItemEffectsTests` for all six, plus `HeroHealsTests.WithoutAnEffectStage_...` (`LargePotion`) and `PickupAiPlacedTests.P6_...` (`SmallPotion`); `MagicSeedTests` observes none of them (a text correction of the plan). With the preset of Q-H1-1: the Fact of the preset list (named `TheThirtyFivePresets_AreListed_InTheOrderOfTheTable` at the HEAD, 35 presets) and one new row in each of the three theories on `EveryPresetName`. Nothing else moves.

## 8. (f), (g), (h), (i)

- (f) h0a is done (ADR-0099, `0099-the-use-of-an-item-has-a-frame-...`): the table of the starts (`StartItem`), the three seams `ItemStartForTests`, `ItemDriverForTests`, `ItemCancelForTests`, the words `ItemInUse`, `ItemUsePhase`, `ItemUseCounter` (`EntityScriptProxy.cs`), the refusal by the sound 3.
- (g) `python -B tools/dll-structure/check_names.py --rules` is green (0 findings, the one warning is old) with placeholder files `Alundra/Hero/InstantItems.cs` and `Alundra.Tests/Hero/InstantItems{Tests,WorldTests,ProductionTests,Keys}.cs` in place (removed after); those names are free.
- (h) `predictions.md` section (h) (written before): the five traces `W9-item24`, `-25`, `-26`, `-27`, `-29` are five refusals (life and magic at the maximum): the sound 3 at the tick 10 and nothing else. Compared by (o1) of T2.
- (i) `census.md`: of the 16 items of `0x1F` to `0x32` outside the four holes, 6 are wired by another slice (`0x23`, `0x2B`, `0x2C`, `0x2F`, `0x30`, `0x31`), 5 are h1's (`0x24`, `0x25`, `0x26`, `0x27`, `0x29`), 5 stay silent stubs (`0x1F`, `0x20`, `0x2D`, `0x2E`, `0x32`).

## 9. Corrections of text for the plan (no stop)

1. The `MagicSeedTests` of T0 (e) observe none of the six bodies (list_e.md).
2. The names: `AlundraTestSavesTests.TheNinePresets_AreListed_InTheOrderOfTheTable` is `TestSavesTests.TheThirtyFivePresets_AreListed_InTheOrderOfTheTable` (35 presets at this HEAD); the Fact is renamed with the new count.
3. The stubs left by h1 are five (`0x1F`, `0x20`, `0x2D`, `0x2E`, `0x32`), not the plan's "dix".
4. P2: the effects read after a game frame carry one reservoir update (section 5).
5. The alarm counter of the low life (section 5).
6. The pools of the vectors (section 4).
