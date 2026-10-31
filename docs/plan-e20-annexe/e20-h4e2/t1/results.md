# E20.h4e2 T1 - results (phase A1: C65, the cancellation 0x80034EC4, the tables)

Starting HEAD `e2d95540` (branch `chantier/theme2-attaques-objets`, 2026-10-31), plan `docs/plan-e20-heros.md` section 1.31.8 revision 1.3 (READY), D-H4E2-12 read from `t0/results.md` and `t0b/results.md` (T0 is not redone). Two commits: the tests first, red on a skeleton, then the code. In production the phase is inert: `WindTome2Ai.Register` is not in `CreateForProduction`, the three `0x32` entries of `PlayerManager` stay the stubs, the pilot (`Drive`) is the phase A2's.

## 1. What was written

- `Alundra/Ai/Items/SpellSineTable.cs` (`internal static class SpellSineTable`): `Sin`, 256 literals read from the executable by `t1/dump_tables.py` (`t1/tables_exe.json`, SHA1 of `ALUN_CD.EXE` (France) `a705f8da...`), never `Math.Sin`; `Cos[i] = Sin[(i + 64) & 255]` (equal to the executable's cosine table word for word, tested).
- `Alundra/Ai/Items/WindTome2Ai.cs` (`internal static class WindTome2Ai`): `SpriteTypes = {24}`, `Keys = {(ProgramCTick, 65)}`, `TornadoTick(tornado, context)` (production: `StoredCount`, production settings) and `TornadoTick(tornado, entities, count, inclusiveBound, sortThreshold)` (C65), `Cancel(hero)` (production: `StoredCount`, `EffectStage.CreateNow`) and `Cancel(hero, entities, count, create)`, `Register(registry)`.
- `NativeEffects.CreateTornadoCancelEffect(create, x, y, z)` (+ `TornadoCancelEffect = 0x12`, `TornadoCancelEffectCount = 16`): the two draws first, the creation by the received function, the third draw and the forces only if created, `CreatedForTests`. Names checked: `python -B tools/dll-structure/check_names.py --rules` 0 finding, the old `TextBoxGpu.cs` warning only.
- Tests (mirror folder `Alundra.Tests/Ai/Items/`, ADR-0080): `SpellSineTableTests` (t1), `WindTome2AiTests` (k1 to k4, c1, c2, the registrations of e1), `WindTome2BirthTests` (the world part of e1), `WindTome2Vectors` (the loader), `AnnexFiles.WindTome2Annex`.

## 2. Red before, green after

Commit 1 (`a663de99`): the 40 tests below fail on the skeleton, 0 pass (`red_on_skeleton.txt`, `NotImplementedException` or the zero tables). Commit 2: the same 40 pass.

| Test | Cases | Covers |
|---|---|---|
| `SpellSineTableTests.T1_*` | 4 | (t1): the sine and cosine against the executable (512 words), the truncation, the 32 entries C65 reads, the 1 787 words the vectors read |
| `WindTome2AiTests.K1_C65_InTheBinaryMode_*` | 1 | (k1): the 3 332 comparable vectors (3 440 less the 108 without an attack): the push of every entity written or intact, no draw, nothing else moves; 1 739 with a push, 1 593 without; 44 pushed candidates with a component `int.MinValue`, all compared |
| `WindTome2AiTests.K2_*` | 11 + 4 + 7 | (k2): the window edges (`EastX`, `SouthY` +-1 raw unit, both axes, +-), the four cardinal directions of the fact, the first outside skipped and the second pulled, two in the window (the marker of the second intact), assignment not accumulation, the two `int.MinValue` cases, no attack |
| `WindTome2AiTests.K3_*` | 2 | (k3): the registered handler asks with the production settings (sort from two, bound inclusive, the count of the world) next to the binary mode by the overload |
| `WindTome2AiTests.K4_*` | 1 | (k4): the attack byte `0x8B` asks the type 11 and the mask `ClassA`, next to `0x8A` |
| `WindTome2AiTests.C1_*` | 1 | (c1): the 500 vectors of the cancellation: 699 tornadoes deactivated and unblocked, 11 184 effect calls (7 392 created, 3 792 refused), positions, forces of the last effect, generator |
| `WindTome2AiTests.C2_*` | 6 | (c2): the tornado at the status 2 (16 effects, 48 draws, read before the stage runs a frame, every force by an independent replay of the generator), the full reservoir (32 draws), the last slot included and the entity above the count not, the statuses 0, 1, 3, 4 and the other types and the map entity `0x118` left alone, the order of the slots |
| `WindTome2AiTests.E1_*` | 2 | (e1): the registrations on a fresh registry (`(C, 65)` -> `{24}` only, not 154, `(A, 254)` and `(E, 1)` absent), the registered handler |
| `WindTome2BirthTests.E1_*` | 2 | (e1): a tornado born by `SpawnEntityBySpriteIndex` (no `Drive`) on the real world: the target at (160, 100) px is pulled from S + 1 = (10 346 752, 6 646 272) then (10 207 744, 6 738 944), (10 068 736, 6 831 616), not at S; the status 4 at S + 180, no effect, no sound |

Real mutants (applied by script, restored from a byte copy, `git diff` of the sources identical after): `mutants/mutants.py`, result `mutants/mutants_out.txt`: **38 mutants, 38 killed, 0 survivors** (the window +-1 and swapped axes, `Math.Abs` on `dx` and on `dy`, the stop at the first outside, all pulled, the cumulative push, the factor and the shifts, the direction shift, the swapped tables, `& 7`, the mask, the push on the tornado, the exclusive count, the status, the blocker, 15 effects, Z without the 1, any type, the effect 19, the third draw unconditional, the draw bounds, the forces, the cosine one entry off, 154 registered, the wrong key, the production settings). The 75 mutants of the model and the verifiers are T3's.

## 3. Suite

Release, copy neutralised, seven disjoint partitions (`suite/part.sh`, `suite/release.summary`), `--blame-hang-timeout 60s`: 635 + 332 + 710 + 1 923 + 925 + 2 285 + 2 459 = **9 269 tests, 0 failure** (the 9 229 of the starting HEAD plus the 40 new; the only partition that grew is the third, 670 to 710). No existing test moved. The four `docs/hero-trace-389-*.txt` were rewritten with CR line ends by the suites: `git diff --ignore-cr-at-eol --quiet -- docs/` true, restored by `git checkout`, never indexed. The Debug build (last, without the neutralised copy): 0 error.

## 4. Deviations from the plan, and findings

1. **The return of C65 is not compared.** (k1) says "le retour"; the vectors' `ret` and `ret_v1` are register residue of the MIPS function (the last push value or the last loop value), the DLL handler is a `void` action with no such member. The pushes, the generator and the untouched words are compared instead.
2. **Count of the `int.MinValue` candidates.** The plan's 44 is the number of pushed candidates whose difference has a component `int.MinValue` (24 on `dy`, 24 on `dx`, 4 on both, computed from the reads): my first script added the two axes (48). The 44 are compared like the others (the port of the direction is the binary's since E20.h4e2a, D-H4E2A-3): no vector is `binary_only`.
3. **The forces of the effects of (c1)**: the vectors keep only the last value written at the stub's words, so only the LAST created effect's forces are compared there; (c2) checks the 16 effects' forces and positions by an independent replay of the generator (the multiply-high of the test's own, not `EnemyHelpers.Below`), and the keys of T1 bis will compare them per tick.
4. **(e1), the slot of the tornado**: with the block put first, the tornado born at the head of tick 34 takes the slot 2, not 1 (the keys put the tornado in the slot 1 because the pilot births it before the blocks exist in that order of the key). The test asserts "in the table". The first C65 at S + 1 and the death at S + 180 hold for a birth at the head of the tick by the test, as for the pilot's.
5. **Two asserts of the tests corrected in the second commit** (a wrong count of mine, 48 for 44; the slot above): no behavioural change.
6. **The table (t1)** reads the executable through `t1/tables_exe.json` (a script of the annex, read-only on the exe), not the exe itself: the tests never need the game files. The 1 787 table words read by the vectors are also compared, the second independent check.
7. **The count -1** (the word `[0x80134360]` read as 0xFFFFFFFF): 48 of the 500 vectors of the cancellation hold it; the adapter reads it as -1 and the loop over the slots 1 to the count does nothing, as the binary (they are among the 277 vectors with no write and no effect).

## 5. Files

`dump_tables.py`, `tables_exe.json`, `red_on_skeleton.txt`, `mutants/mutants.py`, `mutants/mutants_out.txt`, `suite/part.sh`, `suite/release.summary`.
