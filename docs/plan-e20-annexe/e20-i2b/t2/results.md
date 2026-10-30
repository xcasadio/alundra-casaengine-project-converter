# E20.i2b, T2: suites, mutants, ADR (docs/plan-e20-heros.md section 1.14.3, revision 4.1)

Run 2026-10-30 on the HEAD `24cac472` (code of `b83f5aa7` and `7b2d4c9c`, docs only since), branch `chantier/theme2-attaques-objets`. T2 was run again in full (a first run was recorded in `../t1/results.md`); the figures agree.

## Suites (Release with the neutralised copy, then Debug last; seven disjoint partitions, `part.sh`)

635 + 332 + 598 + 1332 + 905 + 2285 + 2322 = **8409 tests, 0 failure**, in Release and in Debug (`suite_summary.txt`).
- The four `docs/hero-trace-389-*.txt` were rewritten by the suites: `git diff --ignore-cr-at-eol --quiet -- docs/` identical, restored by `git checkout`, never indexed.
- `cmp` of `t0/vec/{vec_push_800366FC,tables,vec_physpass_80036828}.json` against `../e20-h4b/bin/vec/`: identical.
- `python -B tools/dll-structure/check_names.py --rules`: 0 finding, 1 warning (already there: `TextBoxGpu.cs` nested type `Session`).

## Mutants (13 real: applied by `mut.py`, Release build with the neutralised copy, filtered suite `SlideForce|Hero.HeroObjectTops|CarryThrowWorld`, 177 tests, reverted by `git checkout`; `git diff` empty after each)

| Mutant | Failures | Killed by |
|---|---|---|
| m01 push shifted with the force | 32 | F1 (37 vectors), F3 shift of one, F3 negative byte |
| m02 push not zeroed | 37 | F1, W2, W3 |
| m03 `FollowCarrier` zeroes the push | 3 | W2b |
| m04 table index on 3 bits | 12 | F1 |
| m05 X and Y tables swapped | 24 | F1, F3 (two families) |
| m06 table added after the shift | 26 | F1, F3 (two families) |
| m07 logical shift for the arithmetic one | 25 | F1, F3 (two families) |
| m08 pushes X and Y swapped | 41 | F1, F3 (two), W2, W3 |
| m09 `PeekAdjustedForce` without the function | 1 | W3 |
| m10 map word not stored at the adoption | 4 | W1a hero, W1b hero walk |
| m11 map word not stored at the birth | 4 | W1a entities, W1b crate throw |
| m12 `RunOneKinematicTick` takes a shift 0 | 6 | W1b (both scenes) |
| m13 a shift of 1 everywhere | 81 | W4 (hero and crate, 6 rows: the plan's killer), `CarryThrowWorldTests` V1 to V8, `HeroObjectTopsTests` SJ13 and UH10 |

Every mutant is killed by a test the plan names. No survivor, so no test added. The equivalents declared by the plan (shift byte read unsigned, `SlideEffectId` read unsigned, shift without `& 31`) were not run: the code is `(sbyte)` plus `& 31`, and the C# shift of an `int` masks its count. Raw outputs: `m*.test.txt`.

## ADR

`docs/decisions/0115-...md` (number recounted over all branches: the last was 0114), index updated.

## Gaps to the plan

None. Existing tests moved: only the list-of-presets test (T1, predicted by T0 (e)).
