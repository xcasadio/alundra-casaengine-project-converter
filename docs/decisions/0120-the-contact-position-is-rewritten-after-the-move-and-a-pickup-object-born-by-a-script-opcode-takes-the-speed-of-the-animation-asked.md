# ADR-0120: The contact position is rewritten after the move, and a pickup object born by a script opcode takes the speed of the animation asked

- **Status**: Accepted
- **Date**: 2026-10-31
- **Source**: this chantier: `docs/plan-e20-heros.md`, section 1.30.4b1 (E20.h3e0), decisions D-H3E0-1 to D-H3E0-5, D-E20-104, D-E20-83 (the default of Q-H3E0-1); measures in `docs/plan-e20-annexe/e20-h3e/h3e0/` (`disc/`, `t0/`, `t1/`, `t2/`); ADR-0018 (D-E19-13, kept whole)

## Context

- In ALUN_CD.EXE (France) the field `+0x1D8/+0x1DC/+0x1E0` (`ModdedPos`, the position the contacts read) is written `Pos + Mod` at the one exit of the XY move `0x80037730` (`0x80037DC0-0x80037DF4`, a force of zero included, `0x800377A0-0x800377A8`), in the carried branch of `0x80037E34` (`0x80037ED0-0x80037EF4`) and at the head of the pass `0x8003836C` (`0x800383C0-0x800383E0`) (`disc/stores.txt`, 31 stores). The programs of the tick t therefore read the position of the end of the tick t - 1 (rule C2 of the critique of the oracle, 36 keys of 36).
- The DLL wrote the field at the head of the pass only (`WorldProxy`, the block of E20.e0c, which took that head for the end of the tick), plus `FollowCarrier` and the creation: the programs of the tick t read the end of the tick t - 2, for the hero too. The two readers of the field in production are `PickupAi.Overlaps` and `PillarAi.Direction`.
- The sack the secret rock of the map 10 gives birth to is born by `0x8B` (`JoinsBirthTick` true, `HasLogicalZ` false) and carries C255. The rock's program stops it with `0x59 [137, 0]` (animation 0, speed 0). The binary resolves the animation before the physics of the same tick; the DLL keyed the speed of such an entity on the animation the last frame validated (`ScriptedMotion.KeyAnimationOf`, the lag ADR-0018 keeps for the scripted NPCs), so the sack made one more step of 3 px and the pickup on foot came one tick early.
- Measure B (the key on every `JoinsBirthTick` entity) matched the keys but failed nine story arcs, the intro trace among them (entities born by `0x2D` in the scenes are scripted NPCs). Measure C (the same limited to the sprite types of C255, 31 to 118 but 72) kept the suite at 9370 of 9370 and `docs/intro-trace-389.txt` unchanged.

## Decision

- D-H3E0-1: `EntityScriptProxy.TickPhysics` rewrites `ModdedPosX/Y/Z = Pos + Mod` after `TickMotion()` and before `StoreHitBox()`, for `Status.IsActive()`, with the `unchecked` of `FollowCarrier`. The head block of `WorldProxy` stays (the binary has it); its comment now says that the end of the previous tick comes from the exit of the move.
- D-H3E0-2: `KeyAnimationOf` takes `TargetAnimationId` for a `JoinsBirthTick` entity whose sprite type is a pickup type: `JoinsBirthTick && (CurrentAnimationId == ~0u || PickupAi.IsPickupType(SpriteType))`. Nothing changes for the NPCs or the entities of the map; D-E19-13 (ADR-0018) stays whole, an object is not an NPC.
- D-H3E0-3: `PickupAi.IsPickupType(int)` (31 to 118 but 72) is the single source of the set; `PickupAi.SpriteTypes` derives from it.
- D-H3E0-5: the ground flag of the child at its birth tick (0 in the DLL, 1 in the key, one tick, no reader) is not treated (O-H3E0-1).

## Consequences

- The sack of the rock stops where it lands and is picked up on the tick the rule C2 gives: the money column of the DLL equals the keys on the twelve departures of h3e1, the tick of the gain included (`t2/`).
- No existing test moved; the starting suite was 9370 of 9370 and is 9383 of 9383 with the thirteen new tests.
- The scripted NPCs and the entities of the map keep their one-frame lag (ADR-0018 unchanged); a later alignment of them is the business of E19.h2 (the marking by `HasLogicalZ`).
- Known limits: the box "gained" of the DLL stops the entities after the gain of a placed object, which the oracle does not model (critique C3); the ground flag at the birth tick stays different (O-H3E0-1).
