# E20.h4f1 T1 - results (phase A1: the table, C75 `OrbTick`, the cancellation `Cancel`, the signed words, the counter field; inert in production)

Starting HEAD `4293dde2` (branch `chantier/theme2-attaques-objets`, 2026-11-01), plan `docs/plan-e20-heros.md` section 1.31.9 (revision 4.3, READY), T0 (`t0/`), T0b (`t0b/`) and T0r (`t0r/`) read, not redone. Two commits: the tests first, red on a skeleton (`608ab406`), then the code. In production the phase is inert: `WaterTome1Ai.Register` is not in `NativeSpriteRegistry.CreateForProduction`, the three `0x2D` entries of `PlayerManager` stay the stubs, `Drive` is the phase A2's (not written).

## 1. What was written

- `Alundra/Ai/Items/WaterTome1Ai.cs` (`internal static class WaterTome1Ai`): `SpriteTypes = {19}`, `OrbCode = 75`, `Keys = {(ProgramCTick, 75)}`, `Table` (three `TableEntry` records, `TableSentinel = 0xFFFF`), `OrbTick(orb, context, state)` (production: the hero of the world, the Circle of `state.TickPad`, `StoredCount`, the settings of production, `ReleaseOnce = true`) and `OrbTick(orb, hero, entities, count, inclusiveBound, sortThreshold, held, releaseOnce)` (C75), `Cancel(hero)` (production: `StoredCount`) and `Cancel(hero, entities, count)`, `Register(registry)` for `(C, 75)` and the type 19 alone.
- `Alundra/Ai/Items/TomeWords.cs`: `ReadAiWord(entity, index)` / `WriteAiWord(entity, index, value)`, the signed 32-bit words `+0x280` to `+0x290` as pairs of halfwords of `AIValues`, the low one first (D-H4F1-2).
- `Alundra/Entities/EntityScriptProxy.cs`: the field `ItemHealCounter` (the binary's `[0x80127118]`, D-H4F1-3, "Hero only", 0 on a new hero). Nothing reads it in A1 (the pilot of A2 does); no test is written for a field with no behaviour.
- Names checked: `python -B tools/dll-structure/check_names.py --rules` 0 finding, the old `TextBoxGpu.cs` warning only.
- Tests (mirror folder `Alundra.Tests/Ai/Items/`, ADR-0080): `WaterTome1AiTests` ((t1), (k1), (k2), (k3), (c1), (c2), the registrations of (e1)), `WaterTome1HealTests` ((h1)), `WaterTome1BirthTests` (the world part of (e1)), `WaterTome1Vectors` (the loader), `TomeWordsTests` ((t2), added), `AnnexFiles.WaterTome1Annex`.

## 2. Red before, green after

Commit 1 (`608ab406`): 54 of the 81 cases of the filter fail on the skeleton, 27 pass (`red_on_skeleton.txt`: the 19 existing `TomeWordsTests` cases, the 6 cases of (h1), two cases the zeros of the skeleton satisfy). Commit 2: the same filter, 82 cases (one case added to (k2), see 4.5), all pass, in Release and in Debug.

| Test | Cases | Covers |
|---|---|---|
| `WaterTome1AiTests.T1_*` | 2 | (t1): the table against `t1/table_exe.json` (`dump_table.py`, SHA-1 of `ALUN_CD.EXE` (France) checked): 3 records word for word and the sentinel `0xFFFF`; the ticks 40, 60, 80, the bases 0, 85, 170 |
| `TomeWordsTests.T2_*` | 14 | (t2): the round trip of the five words at 11 values (negative, `0x7FFF8000`, `int.MinValue`), low halfword first, the high bytes kept, the pairs independent and `+0x274` untouched, the clone |
| `WaterTome1AiTests.K1_*` | 1 | (k1): the 2 323 comparable vectors of C75 (4 050 less 1 727 `binary_only`), binary mode, `InclusiveBound` false, `SortThreshold` 3, `ReleaseOnce` false, the Circle read from the halfword at `0x80126F28`: the words `+0x274` to `+0x290`, the push, the Z force, the flags, the generator, the hero and the others unmoved |
| `WaterTome1AiTests.K2_*` | 26 | (k2): the growth by 80 then 16, the turn at 3 072 and the way back (the mode flips at each end), the angle `& 255` (4 cases), the push (sine on X times 3, cosine on Y times 2, the hero's force), the assignment, the Z force, the Circle held next to released, the last tick, the first result only, the key `0x3840` (7 cases) and the signed corner, the draw, the class A, the flags `0x2130` / `0xA0000`, the flight, `ReleaseOnce` true next to false |
| `WaterTome1AiTests.K3_*` | 2 | the registered handler: the hero of the world and the Circle of the state; the production settings (the nearest first, the corrected release) |
| `WaterTome1HealTests.H1_*` | 6 | (h1): the 504 vectors of `0x80032F84`, 336 not flagged, **168 compared** (56 all created, 56 one cell free, 56 none), the other 168 masks skipped; the life, the effect 14 (animation, X, Y, Z), the forces of the last, the generator; the life by hand (4 cases); no sound |
| `WaterTome1AiTests.C1_*` | 1 | (c1): the 338 comparable vectors of the cancellation: 103 orbs destroyed, each with its effect 26, 1 257 entities left alone |
| `WaterTome1AiTests.C2_*` | 7 | (c2): the effect first, at once, at the raw place in the binary's Z frame, **then** the destruction without a break effect; the last slot of the count and not the one above, the counts 0 and -1; the statuses 0, 1, 3, 4 and the types 17, 20 to 25, 16, 150, 0 and the map entity `0x113` left alone; the order of the slots, the hero never touched; the full reservoir |
| `WaterTome1AiTests.E1_*` | 1 | (e1): `(C, 75)` -> `{19}` only; not `0x113`, not 430, not 18; `(A, 254)` and `(E, 0)` absent; the disposable takes the key off |
| `WaterTome1BirthTests.E1_*` | 3 | (e1) on the real world of the map 14: an orb born by `SpawnEntityBySpriteIndex` (no `Drive`; the eight words written by the test from the first record of the table) moves from S + 1 = 43 by the positions of the key `tgt_orbit_touch` (6 595 840, 6 583 200), (6 652 000, 6 602 240), (6 920 800, 6 542 080), (6 971 920, 6 490 880); it touches the block at the tick 49 (the counter of the touch 25) and dies at 50 by the in-line E0, its break effect 8 created once at 51; without a target it keeps orbiting (radius 1 056 at 56) with no effect and no sound |

**Which bench the (e1) probe observes.** The orb is born by the interface (`HasLogicalZ`, as the game births it); the block is born by the interface too (`HasLogicalZ`), unlike a block placed by the load of a map. The bench is the one of T0's probes and of h4e2's `WindTome2BirthTests`; the game births its orbs the same way (the pilot, A2).

## 3. Mutants (real, applied by script, restored from a byte copy, `git diff` of the sources identical after)

`mutants/mutants.py`, result `mutants/mutants_out.txt`: **30 mutants, 30 killed, 0 survivors** (the bonus 64 and its comparison, the ellipse factors, sine and cosine swapped, the hero's force, the angle mask, the mode flip, the Z force, the Circle inverted, the duration step, the key `0x3841` and unsigned, the last result for the first, the draw bound, the flags, the release Z force, the velocity shift and tables, `ReleaseOnce` ignored, the flight without the copy, the cancellation of any type / any status / the exclusive count / without the Z frame / the effect 25, the type 430 registered, two table words). The 84 mutants of the model carried to the C# are T3's. The mutant "flags without `ResyncControllerFromFlags`" is declared equivalent by D-H4F1-12 (1) and not run.

## 4. Deviations from the plan, and findings

1. **`OrbTick` takes the hero.** D-H4F1-11 lists `OrbTick(orbe, entités, compte, inclusiveBound, sortThreshold, tenue, releaseOnce)`, without the hero, which C75 reads (position, `ForceX/Y`, Z). The overload has a `hero` parameter after the orb; the production entry takes it from `context.PlayerEntity` (a world without a hero does nothing; the binary always has one). A2's world tests call the overload with the hero of the arena.
2. **`Cancel(hero, entities, count)` has no creation function.** Unlike h4e2's, it creates the effect itself by `EffectStage.CreateNow(false, 26, 0, x, y, z)` and hands it to `NativeEffects.CreatedForTests` (D-H4F1-7); nothing else needs to be passed.
3. **The released count of (k1).** T0 counts "885 release vectors" by kind (`release` 835 + `release-range` 50); of them 450 reach the release (the duration read 1 and decremented to 0) and 435 are flights (read 0 or less: the duration goes to -1, as id 6). Added to them are 65 vectors of the kind `orbit` whose last tick of the orbit reaches 0. In all **515 releases**, of which **231 aimed** (200 of the kinds release and release-range, 16 of them by range, T0's number, plus 31 of the kind orbit) and **284 random**. All compared in one test; the two vectors of the corner (ids 4030 and 4031, `int.MinValue` on both axes) are aimed, no draw.
4. **(h1) compares the forces of the last effect only.** The vectors keep the last value written at the stub's words (`0x801E8054`, `58`, `5C`); the animations and positions of the created effects are compared one by one with the journal. The 168 other masks (`0b0101`, `0b1010`, `0b1000`) are skipped by the rule of T0 (b), counted (168).
5. **A case added to (k2) after the red run**: the angle (200 -> 207), because the mutant "angle mask 0x7F" was killed by (k1) alone (the (k2) angles 250, 249, 24, 255 all give the same value under 0x7F). Red on the skeleton by construction (the angle reads 0).
6. **(c1) compares the vector's own writes** (`+0x10` <- 4 and `+0x228` <- -1 go together, 103 times) with `DestroyedAlone`; the `+0x2C` of a carrier is `binary_only` (not compared, as the rule of T0 (b) says).
7. **No existing test moved**: the phase adds 63 test cases (`WaterTome1AiTests` 40, `WaterTome1HealTests` 6, `WaterTome1BirthTests` 3, `TomeWordsTests` T2 14) and changes no existing assertion; the list (d) of T0 is the phase B's.
8. The Z force of the orb in the orbit and the push read the hero's `PosZ`, `ForceX` and `ForceY` (`+0x11C`, `+0xC4`, `+0xC8`); the Z is the DLL's on both sides of the difference, so the ADR-0026 offset cancels (the adapter of (k1) puts both at the binary's minus 1). No vertical force column of a placed entity is compared in A1, so `EntityScriptProxy.TickForceZ` (E19.d2c2 F2b) is not involved; A2's world tests will say which member they compare if they compare `FinalForceZ`.

## 5. Suite

Release, copy neutralised, seven disjoint partitions (`suite/part.sh`, `suite/release.summary`), `--blame-hang-timeout 60s`: 643 + 332 + 875 + 1 923 + 924 + 2 329 + 2 463 = **9 489 tests, 0 failure** (the 9 426 of the starting HEAD plus the 63 new cases, all in the third partition, 812 to 875). The four `docs/hero-trace-389-*.txt` were rewritten with CR line ends by the suites: `git diff --ignore-cr-at-eol --quiet -- docs/` true, restored by `git checkout`, never indexed. The Debug build (last, without the neutralised copy): 0 error; the new cases and `TomeWordsTests` in Debug: 82 of 82.

## 6. Files

`dump_table.py`, `table_exe.json`, `red_on_skeleton.txt`, `mutants/mutants.py`, `mutants/mutants_out.txt`, `suite/part.sh`, `suite/release.summary`.
