# E20.h4e2a - T0: annex, vectors, predicted list

Starting HEAD: `c97fb0d06dc42f7b38ba97397caf922107789778` (branch `chantier/theme2-attaques-objets`).

## Starting suite

Whole `Alundra.Tests` in Release (neutralised copy), seven disjoint partitions as `docs/plan-e20-annexe/e20-h4e1/t2/suite/part.sh`:
635 + 332 + 598 + 1 332 + 905 + 2 274 + 2 251 = **8 327 tests, 0 failures**. The traces of the 389 were rewritten (line endings only,
`diff --ignore-cr-at-eol` empty) and restored by `git checkout`.

## Vectors

`gen_dirto.py` (usage: `python gen_dirto.py <folder holding emu.py and lib.py> <output folder>`, here `docs/plan-e20-annexe/e20-h4e2/disc/vech/`)
and `check_fix.py` were replayed from copies, two executions (`a`, `b`): the vectors file is byte-identical in both and to `run1/`,
SHA-1 `56b459593012fbc91d8ba2ebed6e2e0aed39477c`; the two manifests and `run1/manifest.txt` are identical (39 277 rows, 29 thresholds,
2 231 with an `int.MinValue` component, 2 220 wrong in the port as it stands: 1 309 raise, 911 another direction, 0 outside `int.MinValue`);
`check_fix.py` output is identical to `check_fix.txt` (the fix 0 mismatches; mutants signed-max 2 230, arith-x 704, arith-y 1 161, abs 2 231,
no-neg-y 15 353, threshold-le 251, swap 34 555, y-below-0 0 = equivalent).

## (a) The `atan` oracle

`Alundra.Tests/Ai/EnemyHelpersTests.cs`, `GetDirectionToTarget_EqualsTheBinarysDirectionRoutine_OnEveryState`, reads the 10 000 rows of
`docs/plan-e14-annexe/e14a/oracle/out/h1/atan.txt.gz` (`EnemyOracle.Helper("atan")`). Read by script: **no row has an `int.MinValue` component**
(smallest input -2 140 139 923, largest 2 145 719 161). The test is not in the predicted list.

## (b) Search in `Alundra.Tests`

`GetDirectionToTarget` appears in `Ai/EnemyHelpersTests.cs` (the oracle above), `Ai/Items/FireTome1AiTests.cs` (a helper at `dx << 16`, `dy << 16`
with a radius search) and `Events/EventProgramRunnerTests.cs` (comments and values `100 << 16`). `MinValue` appears in 26 test files; none of them
passes an `int.MinValue` to `GetDirectionToTarget` (the one in `FireTome1AiTests.cs` is the wait word of the ball, `(int.MinValue, int.MaxValue)`
for a 32-bit decrement). **Nothing fixes the current behaviour at `int.MinValue`.**

The vector reader pattern for T1 is in `Alundra.Tests/Ai/Items/` (`*Vectors.cs`, `*Key.cs`, `*Compare.cs`, e.g. `EarthTome1Vectors.cs`).

## (c) Predicted list of moved existing tests

**Empty.**

## T1 - tests first, then the code

Test file: `Alundra.Tests/Events/ScriptHelperDirectionTests.cs` (self-contained reader of `run1/vec_dirto_8002E814.json`). Release, neutralised copy,
`--filter ScriptHelperDirectionTests`, 11 tests.

Before the code (commit of tests): 10 failed, 1 passed.
- (d1) `GetDirectionToTarget_EqualsTheBinarysRoutine_OnEveryVector`: red, **exactly 2 220 mismatches out of 39 277** (message of the test).
- (d2) `GetDirectionToTarget_AtIntMinValue_GivesTheBinarysDirection`: nine cases, all red (IndexOutOfRangeException or 24/8/0 instead of the binary's direction).
- (d3) `GetDirectionToTarget_WitnessWithoutIntMinValue_EqualsTheBinarysRoutine` (37 046 vectors): green.

After the code (D-H4E2A-1, `Alundra/Events/ScriptHelper.cs` only, comment address corrected to `0x8002E814`): 11/11 green. Targeted run with
`EnemyHelpersTests`, `EventProgramRunnerTests`, `FireTome1AiTests`: 319 green, 0 failures. No existing test moved. T2 (full suites, mutants) not done in this pass.
