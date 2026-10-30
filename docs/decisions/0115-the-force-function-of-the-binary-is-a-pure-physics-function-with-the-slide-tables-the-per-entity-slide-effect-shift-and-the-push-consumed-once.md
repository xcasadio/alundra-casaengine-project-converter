# ADR-0115: The force function of the binary is a pure physics function with the slide tables, the per-entity slide effect shift and the push consumed once

- **Status**: Accepted
- **Date**: 2026-10-30
- **Source**: `docs/plan-e20-heros.md` section 1.14.3 (E20.i2b, revision 4.1, READY; D-I2B-1 to D-I2B-7; closes O-E19-31 and Q-H4-3); `docs/plan-e20-annexe/e20-i2b/` (`t0/` to `t2/`); ADR-0104 (E20.i2a, `RefreshHeroWalkabilityMask`).

## Context

- The force function of the executable (France) at `0x800366FC` computes the adjusted force of an entity as `((F + table[index]) >> (shift & 31)) + push`, with two 16-word tables (`0x80028B94` for X, `0x80028BD4` for Y) read word by word from the EXE by T0 and equal to `tables.json`. It does not clamp: the clamp to the map edge stays at its own place (`ClampStepToMapEdge`).
- The shift is the signed byte `SlideEffectId` of the map header; the push is the stored `PreviousAdjustedForceX/Y` (`+0xCC/+0xD0`), which had no reader and no writer outside the clone copy before this slice.
- The real map 159 has a `SlideEffectId` of 1: the hero walks and a thrown crate flies at half the pace. T0 derived the key of that behaviour from the oracle (`g4-throw-still`, sprite 36) and 37 vectors without clamp from `vec_push_800366FC.json`.

## Decision

- A pure function `SlideForce` in `Alundra/Physics/` holds the 32 table words and `Compute`; it adds with `unchecked` (four vectors leave the `int` range, as the binary's `addu`), takes the shift as `(sbyte)` with `& 31`, the index as `& 0xF`, and returns the push consumed (D-I2B-1, D-I2B-2).
- `ScriptedMotion.RunOneKinematicTick` calls it before the carrier is added, writes `AdjustedForceX/Y`, and zeroes the push of every entity that passes through it; a carried entity keeps its push untouched through `FollowCarrier`, as the binary (D-I2B-3). `PeekAdjustedForce` applies the same function without writing, so a passenger reads the force of a drifting or pushed carrier (D-I2B-4).
- `SlideEffectId` is stored per entity, as a signed byte from the exported unsigned byte (absent or malformed: 0), at the two sites of the map words: the adoption of the hero (`WorldProxy`) and the birth of entities (`EntitySpawnFactory.ResolveSlideEffectId`) (D-I2B-5).
- The table index is `TileAttributes & 0xF`, which stays 0 until E20.i2c: the table is inert on every map today (D-I2B-6).
- A preset `glissement-m159` (map 159) shows the slowing; the test of the list of presets changed mechanically (D-I2B-7).

## Consequences

- The hero and the thrown objects move at half the pace on the maps whose header has a shift of 1; maps with a shift of 0 and no push keep `adj = F`, so the arcs of the existing chain do not move (witness W4).
- The currents (table index from the cell) and the locked cell are deferred to E20.i2c; E20.h4e2 and E20.h4f1 (the wind and water tomes) now rely on the consumed push.
- Tests: 8 409 at the end of T2, Release and Debug without failure; 13 real mutants of the C# were applied by script and undone, each killed by the test the plan names (`docs/plan-e20-annexe/e20-i2b/t2/results.md`). The equivalents declared by the plan (unsigned shift byte, unsigned `SlideEffectId`, shift without `& 31`) were not run.
- Recipe of the author (non-blocking): `glissement-m159`, walk east, half the pace of the map 14.
