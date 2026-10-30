# E20.h2 T3 - results (presets, suites, mutants, ADR)

Starting HEAD `b6d7d8e3` (T2 wiring). Commits: `d0c5e8ec` (the five presets and their tables), this docs commit (results, mutants, suites, ADR-0114).

Note: at the start of this pass the T2 wiring and its test corrections were in the tree, uncommitted (the Release partitions 1 to 3 of T2 done, no results file). They were verified here (Release partitions 4 to 7: 1 332 + 905 + 2 274 + 2 235, 0 failure; `../t2/suite/`), described in `../t2/results.md` and committed as `b6d7d8e3` before T3.

## Presets (T0 (e))
`cape-m402` (402, 9, 16, 1), `cape-m450` (450, 20, 46, 2), `cape-m19` (19, 44, 40, 2), `cape-m26` (26, 7, 34, 1), `cape-m406` (406, 12, 10, 1): the weapon loadout plus the cape (item `0x20`, raw index 65) on the Circle, the basic sword, life 10/10, no flag.
`Alundra/SaveGames/TestSaves.cs`, `docs/test-saves.md` (section "Sand cape presets"), `TestSavesTests` (`TheFortyOnePresets_AreListed_InTheOrderOfTheTable` renamed from the thirty-six, `AllPresetNames`, and the new Fact `TheCapePresets_AreTheWeaponLoadoutWithTheCape_...`; the theories over `EveryPresetName` gained 15 rows).

## Suites (seven disjoint partitions, `suite/part.sh`, `--no-build`, `--blame-hang-timeout 60s`)
Release (copy neutralised) and Debug (built last, copy active), the same counts: 635 + 332 + 598 + 1 332 + 905 + 2 274 + 2 251 = **8 327 tests, 0 failure** (the 8 311 of T2 plus 16: 15 theory rows and the Fact). Logs `suite/part?.Release.txt`, `suite/part?.Debug.txt`.
The suites rewrote the four `docs/hero-trace-389-*.txt` with CR line ends: `git diff --ignore-cr-at-eol --quiet -- docs/` true, then restored by `git checkout`; `git diff --quiet -- docs/` true afterwards (byte-identical to the index; `cmp` against the raw blob differs only by the checkout's line-end conversion), never indexed.
`python -B tools/dll-structure/check_names.py --rules`: 0 finding, 1 warning (the old `TextBoxGpu.cs` one).

## Mutants (17 real ones, `mutants/m??-*.txt`: the diff, the failed tests, the tree clean after revert)
Each applied by `mutate.py` (a literal replacement in the C# source), the targeted suite run in Release (copy neutralised; filter: the `SandCape`, `HeroItemUse`, `InstantItemsProduction`, `PlayerManagerTests` classes), the file restored by `git checkout`, `git diff` empty after each (column "clean"). All 17 killed, no survivor.

| Mutant | Failed tests | Killed by (first three) | Tree clean |
|---|---|---|---|
| `m01-slope3to2` | 23 | SandCapeTerrainTests.ALockOfTheControl_AtTheBorder_FreesTheHeroAtTheSameTick; SandCapeTerrainTests.AfterAChangeOfMap_TheItemInUseIsGone_AndNothingConfinesTheHero; SandCapeTerrainTests.AfterTheExit_AlundraWalksFromTheSandOntoTheGrass_AndTheRightHeldAtTheReleaseTickMovesAtOnce ... | yes |
| `m02-state-lt2-to-le2` | 1 | SandCapeTests.S1_TheFirstUse_StartsOnlyOnTheSlope3_FromTheIdleOrTheMoving_ElseTheSound3 | yes |
| `m03-exit-tests-slope` | 2 | SandCapeTests.AssertExit; SandCapeTests.S3_TheSecondUse_DoesNotTestTheSlope | yes |
| `m04-filter-blockedby-removed` | 1 | SandCapeOverlapTests.F2_AnEntityBlockedByAnother_OrCarried_IsNotCounted | yes |
| `m05-animflags-for-hitanimbyte` | 2 | SandCapeOverlapTests.F4_TheHitAnimByteBit0x80_ExemptsTheEntity; SandCapeOverlapTests.F5_TheLoop_ReadsHitAnimByte_NotAnimFlags | yes |
| `m06-overlap-symmetric` | 4 | SandCapeOverlapTests.O1_TheOverlapOnX_IsAsymmetric_AndSemiOpen; SandCapeOverlapTests.O2_TheOverlapOnY_IsAsymmetric_AndSemiOpen; SandCapeOverlapTests.O3_TheOverlapOnZ_IsAsymmetric_AndSemiOpen ... | yes |
| `m07-driver-no-cancel-in-air` | 2 | SandCapeTests.D1_TheDriver_AnswersByTheStateTheGroundAndTheDeepWater; SandCapeTests.D2_TheCancellationOfTheDriver_KeepsTheForcesAndTheCarried | yes |
| `m08-lower-accepted` | 4 | SandCapeTerrainTests.AnNpcOrAnEnemy_OnTheSameSand_IsNotConfined_WhileAlundraIsUnderTheSand; SandCapeTerrainTests.TheDiagonalWalk_AgainstTheEdge_IsTheOracle_UpToTheOneStepOfTheWallSlide; SandCapeTerrainTests.TheHero_UnderTheSand_StopsAtTheEdgeOfTheSandAtItsLevel ... | yes |
| `m09-rule-on-state-not-item` | 3 | SandCapeTerrainTests.ALockOfTheControl_AtTheBorder_FreesTheHeroAtTheSameTick; SandCapeWorldTests.TheBit_IsPosedAtTheTickOfTheStart_AndDroppedAtTheTickOfTheRelease; SandCapeWorldTests.TheLockOfTheControl_RaisesAlundra_WithoutTheAnimationOfTheExit | yes |
| `m10-rule-lifted-never-by-refresh` | 7 | SandCapeTerrainTests.ALockOfTheControl_AtTheBorder_FreesTheHeroAtTheSameTick; SandCapeTerrainTests.AfterAChangeOfMap_TheItemInUseIsGone_AndNothingConfinesTheHero; SandCapeTerrainTests.AfterTheExit_AlundraWalksFromTheSandOntoTheGrass_AndTheRightHeldAtTheReleaseTickMovesAtOnce ... | yes |
| `m11-rule-for-any-entity` | 5 | SandCapeTerrainTests.ALockOfTheControl_AtTheBorder_FreesTheHeroAtTheSameTick; SandCapeTerrainTests.AfterAChangeOfMap_TheItemInUseIsGone_AndNothingConfinesTheHero; SandCapeTerrainTests.AfterTheExit_AlundraWalksFromTheSandOntoTheGrass_AndTheRightHeldAtTheReleaseTickMovesAtOnce ... | yes |
| `m12-refresh-calls-resync` | 1 | SandCapeWorldTests.TheGravityAndTheMaxFallSpeedOfTheHero_AreUntouched_ThroughTheWholeCape | yes |
| `m13-dash-without-front` | 3 | SandCapeWorldTests.C3_TheDash_AndTheRefusalsOfTheExit_AreTheOracle_TickForTick; SandCapeWorldTests.TheDash_HasTheSpeedOfTheOracle_HalvedOnTheSandWithoutTheBoots; SandCapeWorldTests.TheFiveStates_AreInvulnerable_OutOfTheCollisions_AndWithoutAShadow | yes |
| `m14-sound3-forgotten` | 11 | SandCapeOverlapTests.E1_TheExit_IsRefusedByAnEntityOnTheBox_AndGoesThroughWhenItIsOff; SandCapeOverlapTests.E2_ARefusedExit_PlaysTheSound3Once; SandCapeTests.AssertExit ... | yes |
| `m15-site-refresh-after-tickplayer` | 2 | SandCapeTerrainTests.ALockOfTheControl_AtTheBorder_FreesTheHeroAtTheSameTick; SandCapeTerrainTests.AfterTheExit_AlundraWalksFromTheSandOntoTheGrass_AndTheRightHeldAtTheReleaseTickMovesAtOnce | yes |
| `m16-resync-drops-the-bit` | 1 | SandCapeTerrainTests.AnOpcodeOfFlags_AimedAtTheHero_KeepsTheConfinement | yes |
| `m17-blockedcorners-no-level` | 1 | SandCapeTerrainTests.TheWalkAlongAPartialStepDown_SlidesNorthAlongTheStep_AndGoesOn | yes |
The mutants of the plan's list with no site in the DLL: "the speed without the halving" (the speeds come from the animation data, no C# line to mutate; the dash speed is pinned by `TheDash_HasTheSpeedOfTheOracle_HalvedOnTheSandWithoutTheBoots`, also red under m13) is not mutated. The plan's "the rule attached to the state instead of the item" is m09, "lifted only at the cancellation" is m10 (the refresh never lifts it), "applied to any entity" is m11, the site mutant is m15, "ResyncControllerFromFlags without the bit" is m16, "BlockedCorners without the level condition" is m17, "the resync that zeroes the gravity" is m12.

## Deviations
- m17 (no level condition in `BlockedCorners`) is killed by the partial-step-down diagonal test alone; the F1/F2 diagonal rows (`TheDiagonalWalk_AgainstTheEdge_...`) stay green under it (not investigated further: the mutant is killed, which is the acceptance). The plan said "killed by the diagonal tests": it is killed by one of them.
- The plan's T3 "traces de la 389; cmp": read as the restore of the four trace files and their byte identity with the index (`git diff --quiet`).
