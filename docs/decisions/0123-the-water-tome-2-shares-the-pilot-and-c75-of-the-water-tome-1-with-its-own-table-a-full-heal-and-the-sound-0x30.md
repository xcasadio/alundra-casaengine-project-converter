# ADR-0123: The water tome 2 shares the pilot and C75 of the water tome 1, with its own table, a full heal and the sound `0x30`

- **Status**: Accepted
- **Date**: 2026-11-02
- **Source**: this chantier: `docs/plan-e20-heros.md`, section 1.31.10 (E20.h4f2, revision 7.4.1), decisions D-H4F2-1 to D-H4F2-11, D-E20-94, D-E20-99, D-E20-105, D-E20-107, Q-H4F2-1 to Q-H4F2-4 (defaults taken, D-E20-83); results in `docs/plan-e20-annexe/e20-h4f2/` (`t0` to `t3`); `Alundra/Ai/Items/WaterTome1Ai.cs`, `Alundra/Hero/PlayerManager.cs`; ADR-0122 (the water tome 1)

## Context

- In ALUN_CD.EXE (France) the item `0x2E` runs the same pilot `0x80035790` as `0x2D`. The only differences are two comparisons of the item with `0x2D` (`0x800357F8-0x80035810`, `0x80035984-0x800359B4`): the table of the births (`0x8002357C`, six records and the sentinel, against the three of `0x80023544`), and the heal and sound of the 30th call (`0x80033274`, the life to the maximum with eight rings, and the sound `0x30`, against the heart heal and the sound `0x31`). The orb C75, the sweep of the second phase and the cancellation `0x80034C54` are shared.
- The heal of `0x80033274` is played at full life too (Q-H4F2-4, default A, as the original).
- Measured (T0, T1, T2): the 43 half-words of the table, the pilot, the heal and the sound replay the oracle vectors and the world keys; `walk_west_to_edge` differs from the binary at the map edge (O-E19-17, D-E20-107), pinned in two passes.

## Decision

- `WaterTome1Ai` gains `Table2` and the object overloads `Drive(hero, item)` and `Drive(hero, item, entities, count)`: the item `0x2D` takes `Table`, the heart heal and the sound `0x31`; every other item takes `Table2`, `HeroHeals.LargePotion` and `NativeEffects.FullHealSfx` (`0x30`, a public constant; the private `InstantItems.MagicSoundId` stays, the duplicate accepted).
- `PlayerManager` gains `WaterTome2Item = 0x2E` and its three entries (start of the tomes of h4a, `WaterTome1Ai.Drive(player, item)`, `WaterTome1Ai.Cancel`). C75 is registered once for both tomes: no registry pin moves.
- The orbs are released once for both tomes (Q-H4F2-1, default A); the cancellation, the lock and the full-life heal are as in the original (Q-H4F2-2 to -4, default A).

## Consequences

- The tome 46 works in production; no stub is reachable from the item table any more (the stubs stay for the default branch).
- Proof of removal by real mutants (T2 five removal proofs R1 to R5; T3 55 applied by script and undone, `git diff` empty after each): 53 killed by the tests named by their family (table 2 fields, records lost or swapped, object ignored or swapped, heal, sound, order, phases, birth words, sweep, cancellation, C75, the entries of `PlayerManager`); the 2 survivors are declared equivalents (`item != 0x2E` for `item == 0x2D`, the only two items the pilot is called with; `count < 0` for `count <= 0`, an empty sweep answering 1 as well). Results in `t3/results.md`.
- The suite is 9 752 tests, 0 failure, Release and Debug.
