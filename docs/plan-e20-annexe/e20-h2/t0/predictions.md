# E20.h2 T0 (d) - predictions, written BEFORE the first run of any probe

Source of the expected values: the oracle keys of (c) (`../rel1/out/`, `../rel1/out_extra*`), the plan (section 1.30.6, D-H2-6), never the DLL. Bench of every probe: a hero rig (`JumpHeroRig`, real `World`, real
`CharacterControllerComponent` and settings of the hero export, free pad) on a `FlatCells` field painted as the oracle's fields; the cape is NOT ported (no state 0x20 to 0x24, no start), so the probes
pose `hero.ItemInUse = 0x20` by hand and replace the driver of the item by a seam that answers 0 (`PlayerManager.ItemDriverForTests`). A throwaway wiring (never committed, reverted after the runs, `git diff` empty
afterwards) stands for the production code of T2: a pseudo-bit `SandCapeWallMaskBit = 0x20000` of the walkability mask, the rule in `CellsCollisionField.TrySampleGround`
(blocked unless `(tileFlags & 0xE00) == 0x600` and the ground height equals the foot of the hero, the foot being the Z of the sampled point minus the step height that the hero's refresh gives the field),
`PlayerManager.RefreshHeroWalkabilityMask` posing the bit when `ItemInUse == 0x20`, `ResyncControllerFromFlags` keeping it, `ScriptedMotion.BlockedCorners` sampling at the foot.

## P0 the free bit
Predicted: the bits in use of the mask are 0x01, 0x40, 0x1000 (flags) and 0x10000 (deep water, i2a); the tile word has 16 bits (walkability | ground property << 8); the engine reads the mask only through
`TrySampleGround`. `0x20000` is free. `check_names.py --rules` looks at files and top-level types: a constant is no finding.

## P1 the terrain rule by the field, F1 to F4 (hero walks right from (100, 100) with the cape bit, speeds are the plain walk's, not the cape's)
Predicted: the hero stops where the oracle's hero stops, the right edge of the box against the border of the sand patch: F1 x = 229.00, F2 157.00 (the hero stays at its height, 16 px), F3 157.00, F4 157.00,
within one raw step of the mover (the halving search of the DLL finds the last free position: |x - oracle| <= 1.0 px; I expect <= 0.05 px). Without the bit (control) the hero walks out of the sand and past 300 px on F1, F4;
F3: it stops at 157.00 too (the step up of 16 px is above the step height); F2: it walks off the ledge. The rule is expressible by the field: no stop.

## P1b the mixed corner (one sand corner against deep water at the same level, two variants, the hero at (100, 100))
Predicted: `Slope_18c` reads 3 (the minimum of the four corners) in both variants; with the bit the hero does not move in any of the four directions (a deep cell is not sand), as the oracle's `X1` runs; the
oracle's hero does not move without the cape either (deep water, no boots), and the DLL's hero without the cape bit does not move either (the i2a wall of the deep water, no boots).

## P2 the level condition of the cape in `BlockedCorners`, diagonal against F1 and F2
Predicted: with the cape bit and the foot sampled, on F1 and F2 a diagonal walk (right and down) ends against the east border and slides down it: x stays at the oracle's stop (229.00 on F1, 157.00 on F2) while y
grows (the oracle's `X4` runs). Without the condition of level in `BlockedCorners` (the throwaway wiring minus that line, run as a control) the slide on F2 differs from the oracle's: the lower sand on the other side is
not seen as a wall, so the corners of the slide are judged free and x passes 157.00 or the hero does not slide. The condition is expressible in `BlockedCorners`: no stop.

## P3 the means to move the hero during the tick of a lock
Predicted: the locked branch of `MovePlayer` neither reads the pad nor writes the forces: a force left by the previous tick (`ForceX`) still moves the hero in `ScriptedMotion.TickPlayer` of the same tick. So a hero
at the sand border with `ForceX > 0` and the lock posed before the tick is displaced past the border by that tick when the bit is gone (ordering of D-H2-6: `MovePlayer` cancels the item, then `PlayerManager.Tick`
refreshes the bit, then the movement) and is held at the border when the bit is late (control: the refresh moved after `TickPlayer`).

## P4 the bit is the hero's
Predicted: (i) `hero.ResyncControllerFromFlags()` keeps the bit (with the wiring); the unwired resync loses it (control); (ii) an NPC and an enemy on the same sand, with a controller, never carry the bit (their mask is
`WalkabilityMaskFor(Flags)`), and walk from the sand to a non-sand cell and down a step while the hero holds the cape bit; (iii) a resync of the NPC does not take the hero's bit.

## P5 the clock of the animations
Predicted: with entries `0x20` (72 ticks, then 0x22), `0x21` (72, then 0), `0x22` (loop), `0x23` (32 per cycle, chained to itself, sound 11), `0x24` (16, then 0x22), each with the acceleration byte 0xD0/0xD4/0xD1,
the montage's clock changes the target at the ticks of the oracle (C1: 0x20 from the tick 1, 0x22 from the tick 73; C2: 0x23 from 74, sounds 11 at 74 and 106; the dash 0x24 from 74 to 89, 0x22 from 90; the exit
0x21 from 138 to 209, Idle from 210). The set sound of an animation is requested at every cycle of the chain to itself (the swim 0x0F does it).

## P6 the traversal of an entity
Predicted: the hero whose animation byte is 0xD0 (bit 0x80) walks through a collidable NPC placed in its way: `MovementObstacleProbe` answers free because the subject gate (`EntitySupport.IsEligibleSubject`,
`AnimFlags & 0x80`) refuses the hero; the kinetic ghost body of the NPC does not stop the controller's sweep. With the byte 0 (control) the hero is stopped at the NPC. The sweep needs no engine change.

## P7 O-G3-2 at the first tick
Predicted: at the tick where the hero's target animation becomes 0x20, `HitAnimByte` (written by `LoadAnimationSwitch`) already holds 0xD0 at the end of that tick, `AnimFlags` (written by the end-of-frame pass)
holds it one frame later (one tick later at one tick per frame). The invulnerability read (the hit pass) and the loop of the exit use `HitAnimByte`.

## P8 O-H2-1, `ApplyGravitySettingsToController`
Predicted (read of the code at the HEAD): it sets `Settings.Gravity` and `Settings.MaxFallSpeed` to 0 unconditionally for any entity with a controller; the hero, whose vertical is driven by the engine, loses its fall
when `ResyncControllerFromFlags` runs on it (opcodes 0x16, 0x17, 0x62, 0x63 aimed at the hero). Pre-existing, outside the cape; recorded as O-H2-1; the cape's refresh never calls it.

## Amendment (still before any probe run): the X4 keys read
The oracle's diagonal runs (`rel1/out_extra.stdout.txt`, X4, 300 ticks at the cape's slow walk): F1 right+down ends at (220.03, 168.00) and is still creeping east at tick 300, F1 right+up at (220.00, 55.00);
F2 right+down at (157.00, 180.07), F2 right+up at (157.00, 19.93) (x pinned at the border of the lower sand, y still growing). The DLL's plain walk is faster than the cape's: P2 compares the REST state, not a tick: on F2
x must stay at 157.00 (+- 0.05 px) while y grows; on F1 x must stay <= 229.00 and y must reach 168.00 (the south border of the patch, 176 - 8) or stay under it while sliding; the control without the level condition
of `BlockedCorners` must differ on F2.
