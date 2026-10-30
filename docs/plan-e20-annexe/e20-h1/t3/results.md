# E20.h1 T3 - real mutants of the C# (results)

Starting HEAD of the task `f2c66458` (T2), branch `chantier/theme2-attaques-objets`. Plan: `docs/plan-e20-heros.md` section 1.30.5, T3. Test commit `3e72224b`; this annex and ADR-0113 are the docs commit.

## Method

`h1_mutants.py` is the table (106 candidate mutants taken from the 141 of the model `disc/oracle/out/mutants_out.txt` where the C# has the counterpart, plus the C# ones: the table entries, the UseItem, the effect creators); `run_mutants.py` applies one by script (exactly one occurrence of the old text, CRLF kept), builds `Alundra.Tests` in Release (neutralised copy), runs the targeted suite, records the failed tests in `out/<id>.json`, restores the file by `git checkout` and checks `git diff` of the file is empty (it was, after every mutant). The unmutated tree passes the targeted suite (`out/baseline.json`, 135 tests; 297 for the dispatcher suite). Targeted suites: `InstantItems*`, `HeroHealsTests`, `ItemEffectsTests` for `HeroHeals.cs`, `InstantItems.cs` and `NativeEffects.cs`; `InstantItems*`, `HeroItemUseTests`, `TomeOracleTests`, `ItemAndMoneyOpcodesTests` for `PlayerManager.cs`. 28 of the 106 near-duplicates were left out (list `DROPPED` in `run_mutants.py`) to keep the run under three hours; 78 were run.

## Totals

78 real mutants: 71 killed by the existing tests; 2 survived the first pass and were each killed after one test was added (commit `3e72224b`); 5 equivalent, which survive, with the proofs below. Every family the plan names is covered: the minimums 5 and 10, the divisors, the cap, the sounds, the absent and the double consumption, `<` to `<=`, the brew and/or, two draws per spark, a spark drawn with no effect obtained, the ring indices (the defect of the decompilation of the large potion), the shift 11, the factor 448, the animations 2 and 0, the Z, the write on the stats instead of the entity, the fall back on the stats, the HUD snap, the consumption before the sound, the small potion sent to the body of the brew (the other defect of the decompilation). The killer named in the table `h1_mutants.py` was among the failed tests for 69 of the 71 (two were killed by other tests of the set: `glow-forcez` changes the constant shared with the sparks, the literal glow is the mutant `glow-forcez-literal`, killed by the herb tests; `useitem-count0` by the five V2 vectors and `Use_0x84_Item88AtCount0_...`).

## Survivors

- `stats-fallback` (fall back on the stats when the entity is 0/0): survived `RNu_...`, which looked at the entity and the stats only; the heal of a life capped at 0 changes neither. Killed by the new `InstantItemsTests.RNuRefusal_AHeroWhoHasNotPulledItsLife_...` (the sound 3, no item consumed, for the four items that test the life).
- `nohost-answers-0` (a bare entity with no host answers 0): unreachable from the table (`TryUseItem` answers before), no test called a start directly with no host. Killed by the new `InstantItemsTests.ABareEntityWithNoHost_IsAnsweredOne_ByEveryStart`.

## Equivalents (survive, as the plan declares)

- `bound-61`, `bound-signed` (the bound `0x62` of the dispatcher as `0x61`, as a signed word; `0x63` is the same argument and was not run): the next test, `item - 0x1F >= 0x14` on unsigned words, refuses every item above `0x32` and every negative one (the subtraction wraps), so the first bound changes no answer.
- `eq-cap-lifeunsigned`: `(int)(uint)Hp` is the same 32 bits in an `unchecked` sum.
- `eq-negmax-floor`: `HpMax >> 2` against `HpMax / 4` differ only for a negative maximum, where `Math.Max(5, ...)` gives 5 either way.
- `eq-brew-order`: the two tests of the brew are pure reads, `||` only short-circuits.

## Table

| Mutant | Family | File | Failed | First failed tests | Result |
|---|---|---|---|---|---|
| herb-min4 | minimum 5 | HeroHeals.cs | 16 | TheHerb_HealsAQuarterOfTheMaximum_NeverLessThanF, P1_TheHerb_IsDrunkByTheTableOfProduction_AsTheKe | killed |
| herb-third | divisor | HeroHeals.cs | 10 | TheHerb_HealsAQuarterOfTheMaximum_NeverLessThanF, TheHerb_HealsAQuarterOfTheMaximum_NeverLessThanF | killed |
| herb-nomin | minimum 5 | HeroHeals.cs | 16 | TheHerb_HealsAQuarterOfTheMaximum_NeverLessThanF, P1_TheHerb_IsDrunkByTheTableOfProduction_AsTheKe | killed |
| spotion-min9 | minimum 10 | HeroHeals.cs | 4 | RSmallPotionPlus_HealsMaxOfTenAndAHalf_UpToTheMa, V1_SmallPotion_ReplaysTheVectorsOfTheBinary | killed |
| spotion-min5 | minimum 10 | HeroHeals.cs | 9 | P5_TheSmallPotion_IsDrunkByTheTableOfProduction_, ROrderSmallPotion_TheLifeIsHealed_TheCountNotYet | killed |
| spotion-quarter | divisor | HeroHeals.cs | 7 | RSmallPotionPlus_HealsMaxOfTenAndAHalf_UpToTheMa, V1_SmallPotion_ReplaysTheVectorsOfTheBinary | killed |
| lheart-min4 | minimum 5 | HeroHeals.cs | 1 | V1_LargeHeart_TheWater1_ReplaysTheVectorsOfTheBi | killed |
| cap-removed | cap | HeroHeals.cs | 15 | TheHealStopsAtTheMaximum_AndAFullHeroStaysFull, P5_TheSmallPotion_IsDrunkByTheTableOfProduction_ | killed |
| cap-unsigned | cap | HeroHeals.cs | 4 | V1_Herb_ReplaysTheVectorsOfTheBinary, V1_LargeHeart_TheWater1_ReplaysTheVectorsOfTheBi | killed |
| cap-saturating | cap | HeroHeals.cs | 3 | V1_Herb_ReplaysTheVectorsOfTheBinary, V1_LargeHeart_TheWater1_ReplaysTheVectorsOfTheBi | killed |
| lpotion-nofill | life filled | HeroHeals.cs | 17 | EveryBodyOfHeal_WritesTheEntityOfTheHero_AndLeav, TheBrew_FillsTheLifeAndTheMagic_TheLargePotionOn | killed |
| lpotion-onstats | stats written instead of the entity | HeroHeals.cs | 17 | EveryBodyOfHeal_WritesTheEntityOfTheHero_AndLeav, TheBrew_FillsTheLifeAndTheMagic_TheLargePotionOn | killed |
| brew-nolife | life filled | HeroHeals.cs | 12 | EveryBodyOfHeal_WritesTheEntityOfTheHero_AndLeav, TheBrew_FillsTheLifeAndTheMagic_TheLargePotionOn | killed |
| brew-nomagic | magic filled | HeroHeals.cs | 11 | TheBrew_FillsTheLifeAndTheMagic_TheLargePotionOn, P4_TheBrew_IsDrunkByTheTableOfProduction_AsTheKe | killed |
| extract-nomagic | magic filled | HeroHeals.cs | 14 | TheBrew_FillsTheLifeAndTheMagic_TheLargePotionOn, P3_TheMagicExtract_IsDrunkByTheTableOfProduction | killed |
| sparks-three | spark count | HeroHeals.cs | 22 | P4_TheBrew_IsDrunkByTheTableOfProduction_AsTheKe, P5_TheSmallPotion_IsDrunkByTheTableOfProduction_ | killed |
| lpotion-anim2 | ring animation | HeroHeals.cs | 9 | P2_TheLargePotion_IsDrunkByTheTableOfProduction_, E1LargePotion_EightRingsOfTheAnimation0_OnTheEll | killed |
| extract-anim0 | ring animation | HeroHeals.cs | 8 | P3_TheMagicExtract_IsDrunkByTheTableOfProduction, E1LargeCrystal_EightRingsOfTheAnimation2 | killed |
| brew-ringswap | ring animation | HeroHeals.cs | 10 | P4_TheBrew_IsDrunkByTheTableOfProduction_AsTheKe, E1Brew_EightRingsAlternating2And0_ThenEightSpark | killed |
| brew-spark1-z | Z of the spark | HeroHeals.cs | 9 | P4_TheBrew_IsDrunkByTheTableOfProduction_AsTheKe, E1Brew_EightRingsAlternating2And0_ThenEightSpark | killed |
| brew-spark2-z | Z of the spark | HeroHeals.cs | 9 | P4_TheBrew_IsDrunkByTheTableOfProduction_AsTheKe, E1Brew_EightRingsAlternating2And0_ThenEightSpark | killed |
| brew-sparkswap | spark order | HeroHeals.cs | 9 | P4_TheBrew_IsDrunkByTheTableOfProduction_AsTheKe, E1Brew_EightRingsAlternating2And0_ThenEightSpark | killed |
| glow-forcez | Z of the effect | HeroHeals.cs | 20 | P4_TheBrew_IsDrunkByTheTableOfProduction_AsTheKe, P5_TheSmallPotion_IsDrunkByTheTableOfProduction_ | killed |
| emit-z0 | Z of the effect | HeroHeals.cs | 51 | P1_TheHerb_IsDrunkByTheTableOfProduction_AsTheKe, P2_TheLargePotion_IsDrunkByTheTableOfProduction_ | killed |
| emit-xy-swapped | position of the effect | HeroHeals.cs | 20 | E1Brew_EightRingsAlternating2And0_ThenEightSpark, E1Herb_OneGlowOfTheAnimation0_AtTheHero_ZPlusThe | killed |
| glow-forcez-literal | Z of the effect | NativeEffects.cs | 18 | P1_TheHerb_IsDrunkByTheTableOfProduction_AsTheKe, E1Herb_OneGlowOfTheAnimation0_AtTheHero_ZPlusThe | killed |
| glow-lift | Z of the effect | NativeEffects.cs | 18 | P1_TheHerb_IsDrunkByTheTableOfProduction_AsTheKe, E1Herb_OneGlowOfTheAnimation0_AtTheHero_ZPlusThe | killed |
| spark-lift | Z of the effect | NativeEffects.cs | 20 | P4_TheBrew_IsDrunkByTheTableOfProduction_AsTheKe, P5_TheSmallPotion_IsDrunkByTheTableOfProduction_ | killed |
| spark-refused-draws | a spark drawn without an effect | NativeEffects.cs | 11 | E2_AFullReservoir_CreatesNothing_AndTheSparksDra, E2_KFreeSlots_GiveKCreations_AndTwoDrawsPerSpark | killed |
| spark-onedraw | two draws per spark | NativeEffects.cs | 22 | P4_TheBrew_IsDrunkByTheTableOfProduction_AsTheKe, P5_TheSmallPotion_IsDrunkByTheTableOfProduction_ | killed |
| spark-mul1 | spark forces | NativeEffects.cs | 20 | P4_TheBrew_IsDrunkByTheTableOfProduction_AsTheKe, P5_TheSmallPotion_IsDrunkByTheTableOfProduction_ | killed |
| spark-noforcez | Z of the spark | NativeEffects.cs | 20 | P4_TheBrew_IsDrunkByTheTableOfProduction_AsTheKe, P5_TheSmallPotion_IsDrunkByTheTableOfProduction_ | killed |
| ring-shift12 | ring offset | NativeEffects.cs | 24 | P2_TheLargePotion_IsDrunkByTheTableOfProduction_, P3_TheMagicExtract_IsDrunkByTheTableOfProduction | killed |
| ring-x448to512 | ring force | NativeEffects.cs | 24 | P2_TheLargePotion_IsDrunkByTheTableOfProduction_, P3_TheMagicExtract_IsDrunkByTheTableOfProduction | killed |
| ring-forcez | ring Z | NativeEffects.cs | 24 | P2_TheLargePotion_IsDrunkByTheTableOfProduction_, P3_TheMagicExtract_IsDrunkByTheTableOfProduction | killed |
| ring-fly4 | ring index | NativeEffects.cs | 24 | P2_TheLargePotion_IsDrunkByTheTableOfProduction_, P3_TheMagicExtract_IsDrunkByTheTableOfProduction | killed |
| ring-pos2i | ring index | NativeEffects.cs | 24 | P2_TheLargePotion_IsDrunkByTheTableOfProduction_, P3_TheMagicExtract_IsDrunkByTheTableOfProduction | killed |
| ring-y-from-x | ring index | NativeEffects.cs | 24 | P2_TheLargePotion_IsDrunkByTheTableOfProduction_, P3_TheMagicExtract_IsDrunkByTheTableOfProduction | killed |
| ring-lift | ring Z | NativeEffects.cs | 24 | P2_TheLargePotion_IsDrunkByTheTableOfProduction_, P3_TheMagicExtract_IsDrunkByTheTableOfProduction | killed |
| ring-decomp-D-H1-2 | DECOMPILATION D-H1-2: the ring indices of the large potion | NativeEffects.cs | 24 | P2_TheLargePotion_IsDrunkByTheTableOfProduction_, P3_TheMagicExtract_IsDrunkByTheTableOfProduction | killed |
| sfx-herb50 | sound | InstantItems.cs | 17 | P1_TheHerb_IsDrunkByTheTableOfProduction_AsTheKe, RHerbPlus_HealsMaxOfFiveAndAQuarter_UpToTheMaxim | killed |
| sfx-magic49 | sound | InstantItems.cs | 15 | P3_TheMagicExtract_IsDrunkByTheTableOfProduction, P4_TheBrew_IsDrunkByTheTableOfProduction_AsTheKe | killed |
| sfx-refusal4 | refusal sound | InstantItems.cs | 21 | O1_TheInstantItemAtFullLifeAndMagic_InDeepWater_, O1_TheInstantItemAtFullLifeAndMagic_InDeepWater_ | killed |
| no-consume | consumption | InstantItems.cs | 50 | P1_TheHerb_IsDrunkByTheTableOfProduction_AsTheKe, P2_TheLargePotion_IsDrunkByTheTableOfProduction_ | killed |
| double-consume | consumption | InstantItems.cs | 20 | P1_TheHerb_IsDrunkByTheTableOfProduction_AsTheKe, RHerbPlus_HealsMaxOfFiveAndAQuarter_UpToTheMaxim | killed |
| consume-before-sound | order | InstantItems.cs | 5 | ROrderBrew_BothAreHealed_TheCountNotYetDropped_A, ROrderHerb_TheLifeIsHealed_TheCountNotYetDropped | killed |
| sound-before-heal | order | InstantItems.cs | 5 | ROrderBrew_BothAreHealed_TheCountNotYetDropped_A, ROrderHerb_TheLifeIsHealed_TheCountNotYetDropped | killed |
| test-lessequal | life test | InstantItems.cs | 17 | O1_TheInstantItemAtFullLifeAndMagic_InDeepWater_, O1_TheInstantItemAtFullLifeAndMagic_InDeepWater_ | killed |
| magic-lessequal | magic test | InstantItems.cs | 10 | O1_TheInstantItemAtFullLifeAndMagic_InDeepWater_, O1_TheInstantItemAtFullLifeAndMagic_InDeepWater_ | killed |
| life-unsigned | life test | InstantItems.cs | 4 | V2_StartBrew_ReplaysTheVectorsOfTheBinary, V2_StartHerb_ReplaysTheVectorsOfTheBinary | killed |
| brew-and | brew and/or | InstantItems.cs | 5 | RBrewPlus_FillsWhatIsLow_TheThreeCombinationsTha, RNu_AHeroWhoHasNotPulledItsLife_IsRefusedTheLife | killed |
| brew-magiconly | brew and/or | InstantItems.cs | 3 | RBrewPlus_FillsWhatIsLow_TheThreeCombinationsTha, V2_StartBrew_ReplaysTheVectorsOfTheBinary | killed |
| extract-lifetest | magic test | InstantItems.cs | 8 | P3_TheMagicExtract_IsDrunkByTheTableOfProduction, G1LargeCrystal_DrawsNothing_AndLeavesTheGenerato | killed |
| spotion-brewbody | DECOMPILATION D-H1-1: the small potion sent to the body of the brew | InstantItems.cs | 12 | P5_TheSmallPotion_IsDrunkByTheTableOfProduction_, E1SmallPotion_FourSparksOfTheAnimation0_TwoDraws | killed |
| answer-0 | answer | InstantItems.cs | 65 | P1_TheHerb_IsDrunkByTheTableOfProduction_AsTheKe, P2_TheLargePotion_IsDrunkByTheTableOfProduction_ | killed |
| stats-fallback | fall back on the stats | InstantItems.cs | 1 | RNuRefusal_AHeroWhoHasNotPulledItsLife_PlaysTheS | killed (survived the first pass, killed by the test added in 3e72224b) |
| hud-snap | HUD snap | InstantItems.cs | 1 | RHud_NoStartSnapsTheDisplayedLifeAndMagic | killed |
| world-before-test | refusal without a world | InstantItems.cs | 5 | O1_TheInstantItemAtFullLifeAndMagic_InDeepWater_, O1_TheInstantItemAtFullLifeAndMagic_InDeepWater_ | killed |
| nohost-answers-0 | no host | InstantItems.cs | 1 | ABareEntityWithNoHost_IsAnsweredOne_ByEveryStart | killed (survived the first pass, killed by the test added in 3e72224b) |
| entry-herb-as-lpotion | entry of the table | PlayerManager.cs | 1 | P1_TheHerb_IsDrunkByTheTableOfProduction_AsTheKe | killed |
| entry-extract-as-brew | entry of the table | PlayerManager.cs | 1 | P3_TheMagicExtract_IsDrunkByTheTableOfProduction | killed |
| entry-brew-as-extract | entry of the table | PlayerManager.cs | 1 | P4_TheBrew_IsDrunkByTheTableOfProduction_AsTheKe | killed |
| entry-spotion-as-herb | entry of the table | PlayerManager.cs | 1 | P5_TheSmallPotion_IsDrunkByTheTableOfProduction_ | killed |
| bound-61 | dispatcher bound 0x62 | PlayerManager.cs | 0 | - | equivalent (survives) |
| bound-signed | dispatcher bound 0x62 | PlayerManager.cs | 0 | - | equivalent (survives) |
| inuse-ignored | in-use rule | PlayerManager.cs | 1 | A3_AnotherItemInUse_IsRefusedWithTheSound3_TheSa | killed |
| inuse-inverted | in-use rule | PlayerManager.cs | 1 | A3_AnotherItemInUse_IsRefusedWithTheSound3_TheSa | killed |
| table-size-13 | table size | PlayerManager.cs | 2 | A3_EveryItemOfTheTableThatIsNotAHole_ReachesItsS, P7_TheEntriesOfTheOtherSlices_StayTheirs_TheStub | killed |
| hole-28 | hole of the table | PlayerManager.cs | 2 | A3_AnItemThatTheTableRefuses_PlaysTheSound3_AndS, P7_TheFourHoles_RefuseWithTheSound3_InProduction | killed |
| inuse-set-on-answer1 | answer | PlayerManager.cs | 140 | A1_TheCircleHeldWithoutAnEdge_TriesNothing_AnEdg, A2_AnEdge_UnderAControlBitThatDoesNotLockTheBran | killed |
| try-circle-mask | TryUseItem | PlayerManager.cs | 174 | A1_TheCircleHeldWithoutAnEdge_TriesNothing_AnEdg, A2_AnEdge_UnderAControlBitThatDoesNotLockTheBran | killed |
| try-flags-ignored | TryUseItem | PlayerManager.cs | 7 | A2_AnEdge_UnderAControlBitThatDoesNotLockTheBran, A2_AnEdge_UnderAControlBitThatDoesNotLockTheBran | killed |
| useitem-dec2 | UseItem | PlayerManager.cs | 52 | P1_TheHerb_IsDrunkByTheTableOfProduction_AsTheKe, P2_TheLargePotion_IsDrunkByTheTableOfProduction_ | killed |
| useitem-count0 | UseItem | PlayerManager.cs | 6 | V2_StartBrew_ReplaysTheVectorsOfTheBinary, V2_StartHerb_ReplaysTheVectorsOfTheBinary | killed |
| useitem-halfword | UseItem | PlayerManager.cs | 52 | P1_TheHerb_IsDrunkByTheTableOfProduction_AsTheKe, P2_TheLargePotion_IsDrunkByTheTableOfProduction_ | killed |
| eq-cap-lifeunsigned | EQUIVALENT cap: the life read as unsigned | HeroHeals.cs | 0 | - | equivalent (survives) |
| eq-negmax-floor | EQUIVALENT floor division of a negative maximum | HeroHeals.cs | 0 | - | equivalent (survives) |
| eq-brew-order | EQUIVALENT brew: order of the two tests | InstantItems.cs | 0 | - | equivalent (survives) |

## Final state

Release rebuilt clean (neutralised copy) and the five suites `InstantItems*`, `HeroHealsTests`, `ItemEffectsTests`, `HeroItemUseTests`, `TestSavesTests`: 479 tests, 0 failure. Debug built last (0 error). `check_names.py --rules`: 0 finding. Tests moved: none (two tests added in `InstantItemsTests`, the list of the plan unchanged). The full suite is not rerun in T3 (the only code change is two new tests in a test file; the T2 summaries stand: 8 133 then 8 135 with the two tests). Engine, converter and data: no diff.
