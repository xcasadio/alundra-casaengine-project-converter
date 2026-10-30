# E20.i2b, T1 and T2: the tests, the code, the suites and the mutants (docs/plan-e20-heros.md section 1.14.3, revision 4.1)

Written 2026-10-30 by the executor of T1. Branch `chantier/theme2-attaques-objets`.

## Commits

| SHA | Content |
|---|---|
| `72a05d0b` | tests first, red before: `Alundra.Tests/Physics/SlideForceTests.cs`, `SlideForceWorldTests.cs`, the list of presets in `TestSavesTests.cs`; the skeleton that makes them compile (the `SlideEffectId` field of `EntityScriptProxy`, `SlideForce` with zero tables and a `Compute` that throws, `SlideForceResult`) |
| `b83f5aa7` | the code: `SlideForce` (tables and function), `ScriptedMotion.RunOneKinematicTick` and `PeekAdjustedForce`, the map word at the two sites (`WorldProxy` adoption, `EntitySpawnFactory` birth, `ResolveSlideEffectId`) |
| `7b2d4c9c` | the preset `glissement-m159` (map 159, tile (34, 22, 1)), `docs/test-saves.md` |

## Red before, green after

Run on the skeleton (commit `72a05d0b`), filter `SlideForce|TestSavesTests`: 62 failures of 289.
- Red before, green after: `F1_*` (37 vectors), `F2_*`, `F3_AShiftOfOne_*`, `F3_TheSignedByteMinus127_*`, `F3_TheVectorsWithAShiftOfOne_*` (3), `F3_ANegativeShiftByte_*` (3), `W1a_TheHeroAdoptedOnTheRealMap159_HoldsTheSlideEffectId1` (value 0, expected 1), `W1a_TheEntitiesBornOnTheRealMap159_*` (the same), `W1b_TheHeroWalking*` (3 ticks per frame; tick 1 got 79 872, key 39 936), `W1b_TheCrateThrown*` (3; got 98 304, key 49 152), `W2_APushOf131072_*`, `W3_ThePassengerOfAPushedCarrier_*`, and the list-of-presets tests (the list Fact, `TheSlidePreset_*`, the `EveryPresetName` theories).
- Green before and after (the appuis and the witnesses): `W1a_TheGravity3AndTheViscosity256_*`, `W2b_AnEntityInTheHandsOfTheHero_*` (3), `W4_*` hero (3) and crate (3), the vectors Fact.
- (w1b) compares to the key of T0 (c) EXACTLY at every tick (hero 40 ticks, crate 64 ticks from the oracle tick 61 to 124), at 1, 2 and 3 ticks per frame: no gap after the code. The three words of the hero and of the crate are those that `WorldProxy` / `EntitySpawnFactory` store from the real export of the map 159 (loaded by `ArcRun`, no tick; the entity is the record 3, sprite 35). The hero also receives his words in the throw scene: the origin (109, 100) px is unchanged.

## Suites (Release with the neutralised copy, then Debug last; seven disjoint partitions, `docs/plan-e20-annexe/e20-i2b/t1/part.sh`)

635 + 332 + 598 + 1332 + 905 + 2285 + 2322 = **8409 tests, 0 failure**, in Release and in Debug (`suite_summary.txt`). The HEAD of departure had 8338: +71 = 47 in `SlideForceTests` (1 + 37 + 1 + 1 + 3 + 3 + 1), 20 in `SlideForceWorldTests` (3 + 6 + 6 + 1 + 1 + 3), 4 in `TestSavesTests` (the content test and the three `EveryPresetName` theories, now 42 rows). `python -B tools/dll-structure/check_names.py --rules`: 0 finding (1 warning that was already there).

## Existing tests moved

None, except the test of the list of presets (D-I2B-7, mechanical): `TheFortyOnePresets_AreListed_InTheOrderOfTheTable` renamed `TheFortyTwoPresets_AreListed_InTheOrderOfTheTable`, `glissement-m159` added at the end of the expected names; the three `EveryPresetName` theories gain a row. This is the predicted list of T0 (e); `HeroObjectTopsTests` and the repository tests on the 159 did not move.

## Mutants (real: applied by `mut.py`, tests run, reverted by `git checkout`; `git diff` empty after)

Filter: `SlideForce`, `HeroObjectTops`, `CarryThrowWorld`.

| Mutant | Killed by |
|---|---|
| m01 push shifted with the force | F1, F3 shift of one, F3 negative byte |
| m02 push not zeroed | F1, W2, W3 |
| m03 `FollowCarrier` zeroes the push | W2b (3 ticks per frame) |
| m04 table index on 3 bits | F1 (12 vectors fail, as T0 (b)) |
| m05 X and Y tables swapped | F1, F3 (two families) |
| m06 table added after the shift | F1, F3 (two families) |
| m07 logical shift in place of the arithmetic one | F1, F3 (two families) |
| m08 pushes X and Y swapped | F1, F3, W2, W3 |
| m09 `PeekAdjustedForce` without the function | W3 |
| m10 map word not stored at the adoption | W1a (hero), W1b (hero walk) |
| m11 map word not stored at the birth | W1a (entities), W1b (crate throw) |
| m12 `RunOneKinematicTick` takes a shift 0 instead of the entity's | W1b (both scenes) |
| m13 a shift of 1 everywhere | W4 (hero and crate), the `CarryThrowWorldTests` V1 to V8 and the `HeroObjectTopsTests` (81 failures in all) |

13 mutants, all killed by the tests the plan names. The equivalents declared by the plan (shift byte read unsigned, `SlideEffectId` read unsigned, shift without `& 31`) were not run: `(sbyte)` + `& 31` is the code, and the C# shift of an `int` masks its count.

## Notes and gaps

- The additions are `unchecked` (the vectors 37, 48, 51 and 192 leave the `int` range); `Compute` wraps as the binary's `addu`.
- `SlideEffectId` is stored as an `sbyte` from the exported unsigned byte (`(sbyte)(byte)value`), like the binary's `lb`; absent or malformed: 0.
- The hero's store is inside the existing `proxy.Controller != null` guard of `WorldProxy` (as the gravity words); the entities' store is under `tileMapData != null` (as theirs).
- The table index is `TileAttributes & 0xF`, which stays 0 until E20.i2c: the table is inert (the 159 has no current).
- The Debug build wrote the DLL into `alundra-project/` (ignored by git). The suites rewrote the line endings of the four `docs/hero-trace-389-*.txt`; checked with `git diff --ignore-cr-at-eol --quiet -- docs/` (identical) and restored with `git checkout`.
- Recipe of the author (not blocking): `glissement-m159`, walk east: half the pace of the map 14.
