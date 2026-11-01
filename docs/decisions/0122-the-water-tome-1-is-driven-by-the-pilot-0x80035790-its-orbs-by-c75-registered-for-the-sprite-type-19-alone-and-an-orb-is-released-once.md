# ADR-0122: The water tome 1 is driven by the pilot `0x80035790`, its orbs by C75 registered for the sprite type 19 alone, and an orb is released once

- **Status**: Accepted
- **Date**: 2026-11-01
- **Source**: this chantier: `docs/plan-e20-heros.md`, section 1.31.9 (E20.h4f1, revision 4.3), decisions D-H4F1-1 to D-H4F1-12, D-E20-93, D-E20-94, D-E20-96, D-E20-99, D-E20-103, D-E20-105, Q-H4F1-1 to Q-H4F1-3 (defaults taken, D-E20-83), Q-ORBE-MUR (answer B); results in `docs/plan-e20-annexe/e20-h4f1/` (`t0` to `t3`); `Alundra/Ai/Items/WaterTome1Ai.cs`; ADR-0112 (the wind tome 1), ADR-0119 (the wind tome 2)

## Context

- In ALUN_CD.EXE (France) the item `0x2D` runs the pilot `0x80035790`: three orbs (sprite type 19) are born at the hero at the counters 40, 60 and 80 from a table of 14-byte records (`0x80023544`), the heal `0x80032F84` comes at the 30th call of the second phase, the end pose `0x34` at the 60th, and the item ends when no orb with a duration above zero is left. Each tick of an orb, C75 (`0x8007BD8C`, slot C) makes it orbit the hero on a 3:2 ellipse, then release it towards the nearest enemy (the first result only of the spell query, key below `0x3840`, compared signed) or in a drawn direction, then fly. The cancellation `0x80034C54` gives the effect 26 to each orb at the status 2 and destroys it.
- With the Circle held after the release, the binary leaves the duration at 0, so the orb is released again at every tick (Q-H4F1-1). Orbs burst at the first touch of the scenery and a held Circle freezes their countdown (Q-H4F1-2, Q-H4F1-3).
- The DLL's mover lets an orb slide along a wall where the binary searches the step by halves (Q-ORBE-MUR); the author answered B (keep the current move, accept the difference).
- Measured (T1 bis, T2): the pilot, the cancellation, C75 and the heal replay their oracle vectors; the world keys equal the DLL except at the accepted wall contacts (R-EL-8, R-EL-9).

## Decision

- `Alundra/Ai/Items/WaterTome1Ai.cs` holds `Table`, `Drive`, `Cancel`, `OrbTick` (C75), `Keys` and `Register`; `(C, 75)` is registered for the type 19 alone (the type 430 is not). `PlayerManager` gains the three `0x2D` entries (start, driver, cancellation) and `NativeSpriteRegistry.CreateForProduction` gains `WaterTome1Ai.Register` (+1 key; the seven registry pins follow by derivation). The item `0x2E` stays a stub (h4f2).
- The orb is released once (Q-H4F1-1, default A, D-H4F1-9): in production the release writes `+0x290 = -1`; the binary behaviour stays available through the internal overload (`releaseOnce: false`) for the oracle tests. Orbs burst at the scenery and a held Circle freezes the countdown, as in the original (D-H4F1-10).
- The cancellation creates the effect 26 at once (`EffectStage.CreateNow`), then destroys the orb; the orbs at the status `Deactivated` are not touched. The sweep of the second phase tests the type and the duration, not the status.
- Orbs follow the DLL's mover at the scenery: the earlier death is accepted and recorded (Q-ORBE-MUR B, D-E20-99).

## Consequences

- With the tome 45 an orb leaves once instead of being relaunched at every tick while the Circle is held; the heal, sounds and cancellation are those of the binary.
- Proof of removal by real mutants (T2, seven; T3, 74 applied by script and undone, `git diff` empty after each): 72 were killed by the tests of the slice; the query mask 5 survived the 2323 vectors of K1 and is now killed by a hand test added in T3 (`K2_TheRelease_TheMaskOfTheQueryIsTheClassABitAlone_...`); the birth angle by the floor modulo is equivalent for the constant table (`Base + P3 * counter` is 280, 505 or 730, never negative; proof in `t3/results.md`). The equivalents declared by the plan (`0x383F` key, sparks at the healed entity, flags without `ResyncControllerFromFlags`) were not run.
- h4f2 (the water tome 2) adds its table and the full heal to the same class.
