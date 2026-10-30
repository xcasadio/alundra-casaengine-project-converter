# E20.e2 T0 - predictions (written and filed BEFORE the first run of any probe of the DLL)

Written on 2026-10-30, after the starting HEAD `17fc710e` was built and its whole suite run (8 412 tests, 0 failure) and after the oracle replays were designed, before any throwaway probe test or throwaway wiring existed.
A probe that contradicts a line below is a STOP of the plan (section 1.27c, "Arrets"), not a thing to explain away.

## P1 - both modes reach the three parts at the ticks of the keys (the stub journal, `PlayerAnimationEffects.StubCallsForTests`)

On the traces of the run oracle played by `RunMontage` (mode 0):
- `g1/R1-T+R` (Triangle + Right from the centre, 64 ticks): `PlayerRunStepEffects` is called at the ticks 1 to 26 (the state read at the call is 0x29 until the call of tick 26, the switch to 0x03 is written after it) and never after; `PlayerWalkStepEffects` is
  called from tick 27 (state 0x03 and a non-zero force at the call: the force 64 512 is written at the end of tick 26) to tick 64 and never before; no landing stub. Every tick of the oracle that has a sound 12 (9, 17, 25, 33, ...) or an effect 7 (29, 33, ...) is such a tick.
- `g1/R1-cross-with-T` (the jump with Triangle held): `PlayerLandingEffects` is called exactly once, at tick 22, the tick of the oracle's sound 11 and its three effects 7, in mode 0.
- `g6/R6-drop-32px` (the ledge): `PlayerLandingEffects` is called exactly once, at the tick of the oracle's sound 11.
In mode 1 (the locked branch, `GameState.PlayerControlFlags` with `ControlLocked` posed by the probe from tick 40 to 59 of `g1/R1-T+R`, and on a landing state posed on the ground):
- every locked tick calls the dispatches with `Mode == 1`: `PlayerWalkStepEffects` at every locked tick of the run (the forces are not cleared by the lock, the state stays 0x03), `PlayerRunStepEffects` never (state 0x03);
- a landing state (0x2C) on the ground under the lock: `PlayerLandingEffects` with `Mode == 1` at the first locked tick only (the latch), then nothing under the lock; after the unlock, `Mode == 0` calls it once more (the oracle's `X5-lock-landing-2C`: sound 11 at the tick 1 and at the tick 7).

## P2 - the Z of an effect: the floor + 1
- On a bare ground (the flat traces `g1`, `g2`, `g3`, `g4`, every tick): `Hero.FloorHeight + 1` of the DLL after tick t-1 equals the oracle's `floor` column (+0x134, the binary's terrain + 1) of the row t-1: no difference on any tick.
- On an entity (the binary measured by the oracle script `e2_support.py`: a solid target at the ground, z = 0x1, depth 0x7FFFF, the hero resting on it: `floor` = 0x80001 = z + depth + 1): the DLL's `FloorHeight` standing on a platform entity is `candidateTop + 1` with `candidateTop = PosZ + ModZ + Depth` of that platform; a platform spawned
  through the factory on a flat ground has `PosZ + ModZ` = terrain + 1 raw unit (the binary's z = 1), so the DLL's value equals the binary's z + depth + 1: nothing is added to it.

## P3 - the facing at the site
- At the two call sites of `Create` (mode 0 and mode 1) `PlayerManager.TickFacing(hero)` equals the oracle's `+0x98` read at the call (the `face=` field of the creation lines of the oracle logs) on every tick where the oracle creates a cloud, for the preparation held on a diagonal of one tick per frame.
- At two ticks per frame, on the second tick of a frame in which the direction changed at the first tick, `TickFacing` differs from `AnimationDirection` (the latter is written at the end of the frame by `FrameSyncPasses.SyncAnimation`): the new direction against the old one.
- At one tick per frame the two are equal at the head of every tick, the tick of the turn included.
- The pairs that a held diagonal can reach in the oracle (`X8-*`): 1 -> 0 (up to down) and 3 -> 2 (right to left), with the opposites; the plan's "3 -> 0" is not one of them (the facing keeps the axis of the pad that is still held).

## P4 - the order of the draws of a queued creation (ADR-0077)
A creator emitted on the stage (`EffectStage.Emit`, `NativeEffects.CreateChargeSpark` as the model) draws NOTHING when it is emitted: the generator word is unchanged after the emission and after the whole tick of the hero; the draws happen when the stage applies the queue, AFTER a direct draw
made by another entity of the same tick (the direct draw takes the first number, the creator the second and the third).

## (f) the predicted list of the moved tests (recounted at the HEAD by the inventory run of T0 (e))
The tests that bound a run, a walk or a landing of the hero with sounds, effects or the generator will move once the bodies exist: the consumers of `RunMontage.CompareRows` (`HeroRunTests`, `HeroRunArenaTests`, `HeroSwimTests`, `HeroDeepWaterWallTests`, `StickProbeTests`, `TomeOracleTests`, `InstantItemsOracleTests`
through the same montage), `FlailBounceTests` (the bounce, lines 620-700), `HeroAttackTests`, `HeroChargeTests`, `HeroJumpTests` (the `[10]` sound list of `UJSND` becomes `[10, 11]`), `ArrowLifeTests` (the generator comparison at the tick 22), `RandomPerTickTests.Advance`, `RandomTests`, `TurnOrderTests` (the
keys 0xAFBE9EAC, 0x24D2C78A, 0xC81B4C37) and the benches that count every created effect without a filter (`BombRun`, `BallRun`, `ChargedArrowRun`, `WaveSwordLifeTests`, `BallFlamesTests`). The inventory by execution confirms or amends this list; a test that moves and is not in it, after the recount, is
named in the results and decided there.
