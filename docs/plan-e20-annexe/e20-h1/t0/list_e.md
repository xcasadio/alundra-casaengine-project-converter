# E20.h1 T0 (e) - the predicted list of the existing tests that move, recounted at the starting HEAD `1d3b049f8957e08980b3030368a729a7817f735d`

## The tests that observe the effects of each body of `HeroHeals` (for the proof of removal)

Method: a REAL mutation applied by script (`removal/noemit.py BODY`: the `Emit` call of the body becomes a call of an empty `NoEmit`, so the body heals as before and queues no effect), a build in Release (neutralised copy), then the 488 tests of the classes that touch the pickups and the heal bodies (`removal/mut-filter.txt`: `HeroHealsTests`, `ItemEffectsTests`, `MagicSeedTests`, `PickupAi*`, `ChestAi*`, `LootDropTests`, `BeannoideLootArcTests`, `LegendarySwordSnowKingArcTests`, `WaterDrop*`, `PillarAi*`, `EnemyDeath*`, the two export guards, `NativeSpriteRegistryTests`, `DestroyEntityBreakEffectTests`, `WorldProxyBlinkTests`, `StopSoundSitesTests`, `BallFlamesTests`, `ChargedArrowAiTests`, `WaveSwordLifeTests`, `LiftableAiRegistrationTests`); the file is restored by `git checkout` after each (`git diff` empty). The outputs are `removal/mut-<Body>.txt`. Result (red tests per mutated body; the other 485 to 486 of the 488 stay green):

| Body (binary) | Red tests |
|---|---|
| `Herb` (`0x80032E50`) | `ItemEffectsTests.TheEffects_AfterTheApplicationOfTheQueue_AreTheKeysOfTheOracle_InTheOrderOfTheQueue_AndTheGeneratorEndsWhereTheOracleEnds`; `ItemEffectsTests.TheEffects_AreEmittedOnTheQueue_AndNeitherTheReservoirNorTheGeneratorMovesBeforeTheStageAppliesIt_ThenBoth_Move`; `ItemEffectsTests.AFullInventory_DrinksTheHerbAtOnce_AnInventoryWithRoomKeepsIt` |
| `LargePotion` (`0x80033274`) | `HeroHealsTests.WithoutAnEffectStage_TheHealIsDoneAll_TheSame_WhileWithOneTheEffectsAreQueued`; `ItemEffectsTests.ThePotionsAndTheBrew_AreUsedOnTheSpotWhenTheInventoryHoldsTheMaximum_AndKeptOtherwise(item: 37)`; the same two `ItemEffectsTests.TheEffects_*` as above |
| `SmallPotion` (`0x800330FC`) | `PickupAiPlacedTests.P6_TheSparksOfThePickup_AreOnTheQueue_TheReservoirIsEmptyAndNoNumberIsDrawnBeforeTheStageRuns_ThenTheyAreCreated`; `ItemEffectsTests.ThePotionsAndTheBrew_AreUsedOnTheSpotWhenTheInventoryHoldsTheMaximum_AndKeptOtherwise(item: 41)`; the same two `ItemEffectsTests.TheEffects_*` |
| `LargeCrystal` (`0x800336F0`) | the two `ItemEffectsTests.TheEffects_*` |
| `Brew` (`0x80033A2C`) | `ItemEffectsTests.ThePotionsAndTheBrew_AreUsedOnTheSpotWhenTheInventoryHoldsTheMaximum_AndKeptOtherwise(item: 39)`; the two `ItemEffectsTests.TheEffects_*` |
| `LargeHeart` (`0x80032F84`) | the two `ItemEffectsTests.TheEffects_*` |

Notes for the plan: `MagicSeedTests` is red for none of the six (it observes the magic seed, not these bodies), contrary to the "au moins ... ceux de `MagicSeedTests`" of T0 (e); `HeroHealsTests.WithoutAnEffectStage_...` is red for `LargePotion` only, as the plan says; the proof of removal of T3 therefore also lists, for the "H ne crée plus ses effets" mutation, the `ItemEffectsTests` tests above.

## The tests that move with the preset of Q-H1-1 (`heal-m14`, the default)

At the starting HEAD the table has 35 presets (`TestSaves.Presets`; `Alundra.Tests/SaveGames/TestSavesTests.cs`): the Fact `TheThirtyFivePresets_AreListed_InTheOrderOfTheTable` (line 138; its name and `AllPresetNames` move to thirty-six) and the three theories on `EveryPresetName` gain one row, `heal-m14`: `ABuiltPreset_IsAcceptedByTheRealRules`, `TwoConstructions_AreEqual_ByteForByte`, `TheSlotOfAPreset_IsTestDashItsName_AndFollowsTheSlotNameRule`. (The "AlundraTestSavesTests.TheNinePresets_AreListed_InTheOrderOfTheTable" of the plan is this Fact under its present name; the file is `SaveGames/TestSavesTests.cs`.) No other test counts the presets (`rg "Presets.Count"`).

## The tests that call a body or a start

- Every existing test that calls a body of `HeroHeals` does it directly or through `ItemEffects.GiveItem` (`HeroHealsTests`, `ItemEffectsTests`, `PickupAiPlacedTests`): none moves, `HeroHeals.cs` not being touched (no missing body: `probes/out/vector_replay.txt`).
- No test takes a heal for a stub outside the seams: `HeroItemUseTests.A3_EveryItemOfTheTableThatIsNotAHole_ReachesItsStart_NoSound` lists 0x24 to 0x29 but runs through the start seam (`Seams(rig)`); `A4_TheStubOfAnItemAnotherSliceCarries_...` takes the cape 0x20. `rg` of the equipments by id 36 to 41 and 0x24 to 0x29 in `Alundra.Tests` finds `ArcInventoryHelpersTests` (`SetItem(36)`, no Circle), `InventoryDirectorTests` (`ItemId = 0x24`, no tick), `LootDropTests`, `ChestAiBlockWorldTests` (contents), none pressing the Circle.
- The empirical check of the stubs is T2's: the full suite after the five entries.

**Predicted list: the Fact of the presets and the three theory families above (4 test names, 4 new theory rows). Everything else: zero.**
