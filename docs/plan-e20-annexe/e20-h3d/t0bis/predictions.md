# E20.h3d T0 bis - predictions (written before the first run of the oracle copy and before any probe of the DLL existed, never amended)

Starting HEAD `10a2156dd80481093173fd4d90cbab5518ccabd3` (branch `chantier/theme2-attaques-objets`, 2026-11-02). The suite in Release (copy neutralised, clean rebuild with `--no-incremental`, eight disjoint partitions as `docs/plan-e20-annexe/e20-h4f2/t3/suite/part.sh`) was run green BEFORE these predictions: 9 752 tests, 0 failure (`suite/Release.summary`). Plan: `docs/plan-e20-heros.md` section 1.30.4b, revision 1.4 (READY), T0 bis.

## (a0) The key of (w6)

- `h3d_m144_full.py`, a copy of `t0/oracle/h3d_m144.py` without the filter `t >= 95` and without the print at the sole change: one line per tick, t1 to t240, same line format as the seeded key, run on a copy of the oracle SEEDED by D-H3E0B-2 (`h3e0b/t0/scripts/patch_spell.py` on every `spellworld.py`), built by `mkrd.sh` from the committed annex; arguments `100 106 170 25 240`.
- Two executions at the same manifest (SHA-1 of the output): identical.
- Its lines from the t100 to the t240, reduced to the lines where the (hero, pot, sounds) state changes against the previous tick (the filter of the original script, `prev` carried from the t1), are equal to `h3e0b/keys/h3d/m144_wake_hold25.txt` (89 lines with the header) character by character. Validation of the bench: the UNMODIFIED `h3d_m144.py 100 106 170 25 260` run on the same seeded copy gives `m144_wake_hold25.txt` byte for byte (CR ignored).
- Landings read from the existing seeded key: the hero lands on the pot at t123 (z 32.0), the support at t124, the pot goes down 0.5 px per tick from t125 (z 15.5) to 4.0 at t148 (24 ticks), animation 4 at t153, the great jump at t170, the pot in animation 5 at t172, the hero's apex 115.0 at t189-t190, the landing on the ledge at t204 (z 64.0).

## (a) P1 to P4 on the REAL pot of the map 144, marked before its first tick

The bench is the one of `t0/probes/H3dT0ProbeTests.cs.txt` (the real map 144, `Arrival` on the cell of the preset (11, 17) level 1, no synthetic field), with ONE addition: `pot.HasLogicalZ = true` set right after the construction of the run, before the first frame (the throwaway marker of D-H3D-5); nothing else is registered for the pot in P1 to P4. The pot of the map is born by the load (`HasLogicalZ` false before the marker, `JoinsBirthTick` false).
- **P1**: animation 1 lasts 22 ticks then 2; animation 3, 28 ticks then 4; animation 5, 18 ticks then 2 (the unmarked real pot gave these numbers, `t0/probes/out/r1.txt`; the marker does not touch the chain).
- **P2**: with `ForceZ = -0x8000` written once, the marked real pot goes down 0.5 px per tick: z 15.5 at the first tick, 8.0 at the 16th, 4.0 at the 24th, with `IsOnGround` 0 before the 24th tick and 1 at the 24th, no snap (every step 0.5), no move after. `ForceZ` is not zeroed (no gravity).
- **P3**: the hero on the marked real pot, `ForceZ = 0x98000` written before the physics of the tick: the first step is +9.0 (not 9.5), then 8.5, 8.0, ...
- **P4**: from the tick after the landing on the pot and at every tick of the descent and of the hold, `ReferenceEquals(hero.RidingEntity, pot.LogicContextEntity)`; the hero's z follows the pot's z at 0.5 px per tick and he keeps `IsOnGround` 1 all along (the unmarked pot lost the support for three ticks at the snap; the marked one does not).

## (b) P5 - the bean of h3c on the marked pot

`BeansProductionTests.P4` (the production registry, the cell of the preset, the real pot of the map 144) with the marker set before the first frame, on both of its cases (`upFrames` 0 and 1) and with the chronology of D-H3C-6 read at each tick: the bean lands at the tick L, the pot is the bean's support from L+1, the pot is woken (`TargetAnimationId` 1) at L+2. The marker changes none of these ticks (L, L+1, L+2 are the same marked or not: nothing moves the pot before the wake) and the test's assertion (animation 1 forty frames after the Square) holds. The pot stays at z 16.0 until the wake (the marked path keeps a pot at rest at rest).

## (c) P6 - the pot of the record 3 of the map 356

Arrival named: the map 356 (`Lake Shrine (roof)-356`, zone `Lake Shrine`), the hero at the tile (6, 56), z = level 11 (176 px), i.e. `Arrival((6 * 24 + 12) << 16, (56 * 16 + 8) << 16, 11 << 20, ...)`, the pot (record 3, `Height` 22, `ModZ` 12, `XPos` 12 `YPos` 108, the cell (6, 54) of height 12) read before the first frame: **`PosZ` = 192.0000** (= the terrain of the cell, 12 x 16), by `EntitySpawnFactory.cs:808-819` from `Height` 22 (176) + `ModZ` 12 = 164 raised to the terrain 192; `HasLogicalZ` false before the marker. No key, no oracle, nothing else asserted.

## (d) P7 - the whole sequence on the real cells against `keys/m144_full_hold25.txt`

The bench: the real map 144, `Arrival` on the cell of the preset, no frame before the t1 (the t1 is the first frame of the bench), the hero `TargetDirection` 16 set before the t1, the inputs of the key (Circle at the t4, Square at the t50, Up from the t100 to the t113, Cross at the t106, Cross at the t170, Up from the t170 to the t195), the marker set before the first frame, the beans given and equipped as `BeansProductionTests.P4` does. `MagicPotAi` is not at the HEAD: the pot's A20 and C74 are the THROWAWAY ones of the wiring of (e) (A20: the rest into `Bytes[0..3]`; C74 as the table of the plan; the spark with two draws only if the effect is obtained), registered on the run's registry, the rest word written by the bench after the construction (the handler A20 is run by hand since the load has already happened). Prediction: the columns of the pot (animation asked, z, ForceZ) and the Z of the hero and his support from his landing on the pot are EQUAL to the key, tick by tick, from the t1 to the t240; the hero's x and y columns are equal too, or differ by the alignment of the ArcRun frames at most; if they differ, the first column and the first tick will be written with the cause. The `ForceZ` column of the pot may differ from the key only if the DLL's `ForceZ` is not the binary's (E19.d2c2 F2b: `TickForceZ`, not `FinalForceZ`); that would be a stop.

## (e) The predicted list by execution (the throwaway full wiring of `MagicPotAi`, marker included, the whole suite)

- the seven pins of the registry of production (`NativeSpriteRegistryTests`, `LiftableAiRegistrationTests.R1`, `ChargedArrowAiTests.C2`, `WaveSwordLifeTests.V3`, `BallFlamesTests.M3`, `WindTome1ProductionTests.P5`, `WindTome1AiTests.E1`): each sum or literal is short of `MagicPotAi.Keys.Count` = 2 (the production registry gains the two keys (A, 20) and (C, 74)). Seven failures, no other;
- `BeansProductionTests.P4_FromTheCellOfThePreset_...` (both cases): does not move (the pot is woken to the animation 1, C74 does the effect 14 only at the animation 1 and keeps it; the assertion is the animation asked, 1);
- `BeansWorldTests.W6_...`: does not move (a registry of its own with only `BeansAi`; a pot born by the interface is marked already); `BeansTests.B5_*` call `BeansAi.Deactivate` on a fake pot: do not move;
- the arcs of the maps 14 and 15 with a pot in their entity list (A20 writes a word and poses the marker, C74 is inert at the animation 0): none moves; the arcs that the slices h3e1 and h3e2 added after the writing of the plan (the arcs of the maps 10 and 14, `roche-m10`): none moves;
- `TestSavesTests`: nothing (the preset `haricots-m144` is listed since h3c).
Total: 7 existing tests move, 9 745 passing and 7 failing after the wiring; `git diff` empty after the cancellation.
