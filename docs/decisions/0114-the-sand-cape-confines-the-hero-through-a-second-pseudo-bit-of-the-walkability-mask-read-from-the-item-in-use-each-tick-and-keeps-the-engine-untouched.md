# ADR-0114: The sand cape confines the hero through a second pseudo-bit of the walkability mask, read from the item in use each tick, and keeps the engine untouched

- **Status**: Accepted
- **Date**: 2026-10-30
- **Source**: `docs/plan-e20-heros.md` section 1.30.6 (E20.h2, revision 5, READY; D-H2-1 to D-H2-8; closes O-H-1); `docs/plan-e20-annexe/e20-h2/` (`t0/` to `t3/`, the reading in `e20-h2-disc/`); ADR-0099 (the frame of the items in use), ADR-0104 (`RefreshHeroWalkabilityMask`, D-I2A-2 and D-I2A-3).

## Context

- The item `0x20` (the sand cape) of the executable (France) has a start `0x80034320` with two branches chosen by the item in use (the plunge on a slope of 3, the exit from the state `0x22`), a driver `0x80035260`, the default cancellation `0x800351A0`, and five hero states `0x20` to `0x24`.
- Under the sand the binary's corner test (`0x80037488`, the hero's own) reads `[0x80127164] == 0x20` at each tick: a corner is open only on a cell of sand at exactly the level of the hero.
- E20.i2a had added `PlayerManager.RefreshHeroWalkabilityMask`, which writes only the hero's mask (never the gravity: `ResyncControllerFromFlags` would zero it, O-H2-1) and carries the pseudo-bit of the deep water.
- The probes of T0 found every needed means expressible in the DLL: no change of the engine, no stop.

## Decision

- The item `0x20` is wired by three branches in the existing switches of `PlayerManager` (`StartItem`, `UpdateItemUseDriver`, `CancelItemMode`, whose cancellation is the default one: the item freed and nothing else), and the five states by two tick functions and `TryUseItem` in `MovePlayer`.
- A second pseudo-bit, `CellsCollisionField.SandCapeWallMaskBit` (`0x20000`), reserved to the hero and never produced by `WalkabilityMaskFor`, is written by `RefreshHeroWalkabilityMask` from `ItemInUse == 0x20` at each tick, at the site of i2a (before the movement, after `MovePlayer`); the bit follows the item in the same tick and falls on every release path (D-H2-6).
- The field interprets it: a corner is a wall unless it is sand at exactly the level of the foot (the step height of the controller is given by the refresh), so lower ground is a wall too. `ScriptedMotion.BlockedCorners` samples the corners at the foot under the bit, so a diagonal slides along the edge.
- `EntityScriptProxy.ResyncControllerFromFlags` keeps the bit, as it keeps the one of the deep water; an NPC or an enemy never carries it.
- The loop of the exit is a dedicated function over the entities of the world with the filters of the binary and `HitAnimByte`, not `AnimFlags` (D-H2-7). The examples "state not ported" of the tests take another state (D-H2-8).
- Five presets are added (`cape-m402`, `cape-m450`, `cape-m19`, `cape-m26`, `cape-m406`) on cells of sand without a current (D-H2-3).

## Consequences

- The cape works: plunge, walk and dash on sand only, stops at the edge of the sand and at a step, exit, refusals with the sound 3, the Start menu refused, a lock of the control lifts the hero without the exit animation.
- One known gap, inherited: on the diagonal walks the mover of the DLL and the binary differ by one step of the halving search at the tick the free axis meets the wall (O-E19-42, D-E20-80); the cape is not in it.
- Tests: 8 327 after T3, Release and Debug without failure; 17 real mutants of the C# were applied by script and undone, each killed (`docs/plan-e20-annexe/e20-h2/t3/results.md`).
- Deferred: the dust of the step and the shadow (E20.e2), the currents of the sand (E20.i2), O-H2-1 (the gravity zeroed by `ApplyGravitySettingsToController` on a resync of the hero, pre-existing).
