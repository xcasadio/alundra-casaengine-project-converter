# E20.h3c T0 - predictions of the probes of the DLL (written before the first run of any probe, never amended)

Written at the starting HEAD `8193af3cf3236696b760f47d779db96f7ff4c07b`. The oracle (the keys, the vectors, and the P2 oracle half, `h3c_p2.py`) had been replayed when this file was written; no probe of the DLL had been written or run. The bench of the probes is throwaway: a
test class of `Alundra.Tests` built on `ArcRun` (a real world of an exported map, the real hero, the native handlers on), a throwaway start/driver of the beans through the seams `PlayerManager.ItemStartForTests` / `ItemDriverForTests`, and a throwaway (C, 73) registered on `ArcRun.Runner.NativeSprites`.
None of it is committed as code.

## P1 (critic A7): the support `RidingEntity` of a bean born by the interface and set on a collidable entity

Read of the code: `SpawnEntityBySpriteIndex` puts the newborn in `_spawnedEntities` at once; the lists step of a tick (`RefreshUpdateProxiesAndCollidables`) rebuilds the collidables from `_spawnedEntities` and calls `EntitySupport.UpdateRidingEntities`, which
needs `Gravity` and not `NoRiders` (the bean: `0x332380`, Collidable | Gravity), `PlatformEntity == null`, and the feet EXACTLY at the top of the other plus one raw unit. The lists step comes after the programs and before the physics.
- P1a (bean born in the pad pass of the tick T, with its feet at the top of the pot, the pot at rest on the ground): `RidingEntity` is the logic entity of the pot at the END of the tick T already (the lists step of T sees the newborn), and at T+1, T+2. The plan's claim ("calculated at the tick that follows its birth") holds: null is never seen from T+1 on.
- P1b (bean born 10 px above the top of the pot, it falls on it): the landing is in the physics pass of a tick L (`IsOnGround` 1 at the end of L), `RidingEntity` is still null at the end of L (the lists step of L precedes the physics), and is the pot at the end of L+1.
  This is the oracle's order (`h3c_p2.py`: `gr=1` and `sup=0` at t070, `sup=pot` at t071).

## P2: the landing of the bean thrown to the north from the tiles (11, 16) and (11, 17) of the map 144

Oracle half (run, `out/p2_row16.txt`, `out/p2_row17.txt`, `out/p2_row*_nopot.txt`): with the real pot at (276, 248), the hero at the pixel centre of his tile facing up, Circle at the tick 4 and Square at the tick 50: from (11, 16) the bean lands at (276.00, 243.00), z 32, at t070 and rests on the pot at t071;
from (11, 17) at (276.00, 259.00), z 32, t070, support = the pot at t071 (the pot wakes at t072 in both). Without the pot the beans land 23 px north of the hero (241.00 and 257.00 at t072).
DLL half (prediction): with the production throw (`CarryRules.ThrowCarried` through the Square) and a throwaway (C, 73) that does what the binary's does at the throw (the code of throw cleared, the flight animation 2, the two links cleared, `DeactivateOnImpact`), the bean thrown to the north from the cell of the arrival (11, 16) lands at y = 243.00 px (the hero's y minus 21 or 23 as the
oracle's, to the pixel), x = 276.00, on the top of the pot (z = 32 px), the tick of the landing is the oracle's (the Circle of the run's first tick plays the oracle's tick 4: the landing 66 ticks after the Circle in both), and `RidingEntity` is the pot at the end of the tick after the landing. From (11, 17) the bean lands at y = 259.00, still on the pot (the
overlap of its box with the pot's footprint is 4 px). The hero's own position may differ by a fraction of a pixel (the arrival places him by `AdoptPlayerPawn`); the landing minus the hero's y is the quantity compared (23.0 px to the north without the pot, 21.0 on the pot).

## P3: the menu Start while the beans are held

`InventoryDirector` refuses to open while `EntityScriptProxy.ItemInUse != 0` (`:419-421`), generic on the item. With the throwaway start that leaves the bean in the hands and the driver that answers 0 while it is held, the Start is refused at the ticks 2, 100, 243, 244 and 500 (no minuter, unlike the bomb's 243 ticks), `ItemInUse` stays `0x1F`;
without the Circle (control) the same Start opens the menu.

## P4: what `ResyncControllerFromFlags` changes to the controller of the bean after C73 and after E21

`ResyncControllerFromFlags` writes `Settings.Gravity = 0`, `Settings.MaxFallSpeed = 0` and `Settings.WalkabilityMask = WalkabilityMaskFor(Flags) | (old & the two pseudo-bits)`; the mask reads only ClassA and ClassB. C73 adds `DeactivateOnImpact` (0x10), E21 writes `(flags | 0x40) & ~0x30`: neither touches ClassA/ClassB, the bean has neither
(`0x332380`), and the controller of a scripted entity already has gravity 0 and fall speed 0 from the spawn. Prediction: after a write of the flags as C73 does and after one as E21 does, the three settings are IDENTICAL with and without the call of `ResyncControllerFromFlags`; **the mutant "Resync omitted" is EQUIVALENT** for the beans, no test can kill it, and T3 replaces it
with a killed mutant. (If a setting differs, the probe names the test that kills the mutant.)

## (e) The predicted list of the existing tests that move (before any execution of the inventory)

- the five pins of the registry of production (`NativeSpriteRegistryTests`, `LiftableAiRegistrationTests.R1`, `BallFlamesTests.M3`, `ChargedArrowAiTests.C2`, `WaveSwordLifeTests.V3`): each sum gains `+ BeansAi.Keys.Count` (2) in the phase B and is rewritten by derivation;
- `TestSavesTests`: the Fact of the list (`TheFortyTwoPresets_AreListed_InTheOrderOfTheTable`, its name and its list `AllPresetNames` gain the preset) and the three Theories fed by `EveryPresetName` (`ABuiltPreset_IsAcceptedByTheRealRules`, `TwoConstructions_AreEqual_ByteForByte`, `TheSlotOfAPreset_IsTestDashItsName_AndFollowsTheSlotNameRule`) gain one case each;
- no other existing test reaches the three sites of `PlayerManager` (`StartItem`, `UpdateItemUseDriver`, `CancelItemMode`) with the item `0x1F` without a seam: the tests of `HeroItemUseTests` install the seams; I expect the inventory by reach-log to find none.
