# ADR-0112: The wind tome 1 is driven by the pilot 0x80035EB0 with a signed distance key and a birth floor test, and registers no sprite key

- **Status**: Accepted
- **Date**: 2026-10-29
- **Source**: `docs/plan-e20-heros.md` section 1.31.7 (E20.h4e1, READY at the closing re-reading; D-H4E1-1 to D-H4E1-7; rules R-EL-1 to R-EL-6 of section 1.31); `docs/plan-e20-annexe/e20-h4e1/` (`disc/`, `critic/`, `t0/` to `t3/`); ADR-0105 (start, states and slope guard of the tomes), ADR-0106 (`TargetQuery`), ADR-0111 (`TargetQuery.StoredCount`).

## Context

- The item `0x31` (the wind tome 1) is driven in the executable (France) by the pilot `0x80035EB0` (table `0x800235F4`, wrapper `0x8003634C`) and cancelled by `0x800351A0`, which does nothing. The strike it throws is the sprite 22 of the global page, which has no handler of its own: it lives 37 ticks and dies by its programs (E1 in line).
- The pilot and its table (`0x800235E0`, ticks 30 to 100 by ten and the sentinel `0xFFFF`) were replayed by two independent machines (800 vectors, 42 world keys plus the critic's); the critic's verdict prevailed (the "dead branch" of the discovery was refuted; the birth floor test was added).
- The author's answers: Q-H4E1-1 B (the strike of the counter 30 is not lost: eight strikes from the tick 32), Q-H4B-2 and Q-H4B-3 (the query scans the last slot and sorts from two results).

## Decision

- A new file `Alundra/Ai/Items/WindTome1Ai.cs` holds the table, the pilot (`Drive`) and the empty cancellation (`Cancel`). No key is added to the sprite registry (D-H4E1-1).
- The last target is a slot number in `EntityScriptProxy.ItemLastTargetSlot` (0 = none), so an entity born in the case of the old target is skipped as the old one is (D-H4E1-2).
- `TargetQuery.DistanceKey(caller, entity)` is added without touching `Find`: the squared distance as a SIGNED 32-bit word, compared with `0x6401`; at the corner dx = dy = -32 768 px the key is 2^31, negative, and the target is kept as in the binary (D-H4E1-3).
- The count of the query is `TargetQuery.StoredCount` (D-H4E1-4). The settings of the keys (`StrikeDuringPose`, inclusive bound, sort threshold) are parameters of an overload of `Drive`; the production entry gives the production values; nothing is made mutable (D-H4E1-7).
- A strike at random is destroyed at once, with no effect and no sound, when its newborn has `PosZ <= FloorHeight` (the original reads the word its creation wrote); `IsOnGround` is never read; a strike on a target never tests the floor (D-H4E1-5). The two draws are made before the birth, X then Y (D-H4E1-6).
- The three entries `0x31` of `PlayerManager` (start of h4a, `WindTome1Ai.Drive`, `WindTome1Ai.Cancel`) are wired in production.

## Consequences

- The wind tome 1 works: 1 PM, a pose of 32 ticks, eight strikes every 10 ticks from the tick 32, each on the nearest class A enemy within 160 px (never twice in a row on the same, never more than 80 px above the hero), otherwise at random in a 192 x 128 px rectangle around the hero; the item is freed at the tick 129.
- Tests: 8 020 after T2, Release and Debug without failure. At T3, 54 real mutants of the C# (the model's ported where the C# has the counterpart, the critic's, and those of the query, the sort and the key) were applied by script and undone, each killed by the tests the plan names; no survivor (`docs/plan-e20-annexe/e20-h4e1/t3/results.md`).
- Deferred: the `_bin_` keys (h4b1b), the sprite 22 effects' own draws, the track XA of the cast (Q-H4-1), the tome 49 on the chain (Q-H4-7).
