# ADR-0119: The wind tome 2 is driven by the pilot `0x80036218`, its tornado by C65 registered for the sprite type 24 alone, and a pulled block slides along a body where the binary freezes it

- **Status**: Accepted
- **Date**: 2026-10-31
- **Source**: this chantier: `docs/plan-e20-heros.md`, section 1.31.8 (E20.h4e2, revision 1.3), decisions D-H4E2-1 to D-H4E2-12, D-E20-96, D-E20-102, Q-H4E2-1 to Q-H4E2-4 (defaults taken, D-E20-83); results in `docs/plan-e20-annexe/e20-h4e2/` (`t0` to `t3`); ADR-0112 (the wind tome 1) and ADR-0115 (the push consumed once)

## Context

- In ALUN_CD.EXE (France) the item `0x32` runs the pilot `0x80036218`: a tornado (sprite type 24, global page) is born at the hero when the animation is `0x33`, the hero then waits for the tornado to be recycled, plays `0x34`, and the item ends. Each tick of the tornado, C65 (`0x8007AF20`, slot C) looks up the enemies of the class A, nearest first, and pulls the first one inside a window of 320 px (X) and 240 px (Y) by writing a push from the 256-entry sine tables. The cancellation `0x80034EC4` gives 16 effects per tornado at the status 2.
- A second tornado (sprite 154) has the same keys, but nothing in the game makes it be born.
- T0 measured that a block pulled against the body of the hero or of another block diverges from the key (39 of 69 keys): the DLL's mover lets it slide along the body where the binary freezes it nearly in place (up to 24 px before the tornado ends, 57 px in a group of eight blocks).

## Decision

- `Alundra/Ai/Items/WindTome2Ai.cs` holds `Drive`, `Cancel`, `TornadoTick` (C65), `Keys` and `Register`; the sine and cosine tables are `SpellSineTable` (256 literals read from the executable, no `Math.Sin`).
- C65 assigns, never sums, the push `(cos * 3) << 8` and `sin << 9` on the first candidate inside the strict, signed window (`unchecked(-x)`, never `Math.Abs`); `(C, 65)` is registered for the type 24 alone, the type 154 is not (Q-H4E2-1, default A). One target at a time (Q-H4E2-2, default A).
- The cancellation creates its 16 effects at once (`EffectStage.CreateNow`), never queued, so the draws and effects are readable at the return.
- `PlayerManager` gains the three `0x32` entries (start, driver, cancellation) and `NativeSpriteRegistry.CreateForProduction` gains `WindTome2Ai.Register` (+1 key; the seven registry pins follow by derivation).
- The world keys are compared by class (D-H4E2-12): E exact, B bounded from the contact tick `tc` read in the key, R the ring; the slide against a wall or a body is accepted, bounded and recorded (Q-H4E2-3, Q-H4E2-4, default A; O-H4D2-1). `tc` lives in the test comparator, not in the DLL.

## Consequences

- The Circle with the tome 50 pulls one enemy at a time towards the tornado; a block pulled against a body slides along it instead of freezing (unknown on the console: the slide itself, the sounds of the effects 9 and 18, the value at address 0 for the sprite 154).
- Proof of removal by real mutants (T2): removing `Register` fails exactly 9 tests, restoring the three entries to the stubs exactly 3, the cancellation entry alone exactly 1. T3 applied 47 mutants of the slice, 45 killed by the tests the plan names and 2 equivalent as declared (the phase 1 chained in the phase 0, `y < 1` replaced by `y < 0` in the direction); the whole suite is 9 370 tests in Release and in Debug (`docs/plan-e20-annexe/e20-h4e2/t3/`).
- h4f1 reuses the sine tables.
