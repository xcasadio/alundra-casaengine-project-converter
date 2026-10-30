# E20.e2 T2 - results (the code, three commits)

Annex of `docs/plan-e20-heros.md` section 1.27c (revision 1.2, D-E20-91), task T2. Branch `chantier/theme2-attaques-objets`, starting HEAD `4ab78fb6` (the T1 commits: the skeleton `0da80d62`, the tests `4c0e68ed`, their results `4ab78fb6`).

## 0. Verdict: DONE, no stop of the plan reached

- Three commits of code: **T2a** `042b412b` (the run), **T2b** `9df30764` (the landing), **T2c** `9912b8eb` (the dive and the sand). The bodies are those of the throwaway implementation of T1 (`../t1/validation/validation-impl.patch.txt`, which turned the 736 new tests green), written as code, with the documentation and the corrections of section 3.
- The whole Release suite at the final HEAD of T2c: **9 148 tests, 0 failure** (the seven partitions, `suite/summary.txt`, lines `c part1` to `c part7`): 635 + 332 + 598 + 1 920 + 923 + 2 285 + 2 455. The 692 tests that were red against the skeleton are green (419 new, 273 existing that compare the lifted columns). The Debug build and suite are T3's.
- `python -B tools/dll-structure/check_names.py --rules`: 0 finding (one pre-existing warning, `TextBoxGpu.cs`).
- Existing tests moved by T2: exactly the 27 cases of T0 (e) (section 2). No test outside that list moved.

## 1. The commits

| Commit | What | Files |
|---|---|---|
| `042b412b` T2a | `HeroStepTables` filled with the words of the executable (the five tables); `NativeEffects.CreateSprintPrepareDust` and `CreateRunDust`; `PlayerRunStepEffects` (the preparation `0x29`: the run sound every 8 ticks, the dust) and the `0x01`, `0x07`, `0x03`, `0x04`, `0x2A` parts of `PlayerWalkStepEffects` (the walk sound every 16 ticks, the run sound every 8, the dust); the helpers `Sound` (an identifier above 0 only), `Emit` (the stage queue), `DustOf`, `FloorOf` (the floor + 1); `Create(player, mode, tickFacing)` and its two callers in `PlayerManager` (the direction at the head of the tick); `WorldProxy.ResolveDustEffectIndex` reads `DustEffectId` at the map load. Tests moved: `HeroItemUseTests.A7` (state `0x29`), `SandCapeWorldTests.C4`, `ShipCorridorArcTests.A5r`, `ShipBarricadeArcTests.B6`; the support `Support/HeroDustDrawCounter.cs` (new) | `Alundra/Hero/{HeroStepTables,PlayerAnimationEffects,PlayerManager}.cs`, `Alundra/Maps/WorldProxy.cs`, `Alundra/Rendering/Effects/NativeEffects.cs`, the four tests and the support |
| `9df30764` T2b | `NativeEffects.CreateLandingDust`; `PlayerLandingEffects` (the sound of the slope, three clouds or the splash). Tests moved: `HeroItemUseTests.A7` (the 20 landing states), `HeroJumpTests.UJSND`, `FlailBounceTests` (the exclusion of the sound 11 lifted) | `PlayerAnimationEffects.cs`, `NativeEffects.cs`, three tests |
| `9912b8eb` T2c | `NativeEffects.CreateSwimDashSplash` and `CreateSandDust`; the states `0x28`, `0x23`, `0x24` of `PlayerWalkStepEffects`. No test moves | `PlayerAnimationEffects.cs`, `NativeEffects.cs` |

## 2. The existing tests that move, against the list of T0 (e) (`../t0/inventory/failures.txt`: 27 cases in 7 methods)

| Test | Cases | At | Rewrite (by derivation, D-E0B-8) |
|---|---|---|---|
| `Hero.HeroItemUseTests.A7_AnEdgeOfTheCircle_InAStateThatCallsTryUseItem_StartsTheItem` | 21 | T2a for the state `0x29`, T2b for the 20 states of the landing table | The empty list of sounds becomes `StepSoundsOfTheTick(state)`: `[12]` for `0x29` (the run sound of the slope 0, `0x80022814`), `[11]` for the states of `PlayerAnimationEffects.IsLandingState` (`0x80022804`), else empty. Never the refusal sound. |
| `Hero.SandCapeWorldTests.C4_...` | 1 | T2a | `[15]` becomes `[16, 15]`: the walk (counter 0 at the tick 14, every 16 ticks) asks the sound of the slope 3, `0x800227F4[3] = 16`, before the cape's 15. |
| `Hero.HeroJumpTests.UJSND_...` | 1 | T2b | `[10]` becomes `[11, 10]` (the state 43 = `0x2B` stands in the landing table on the ground: the landing sound before the switch sound), at the three places that list the sounds; the arrival case becomes `[11]` (no switch sound, the landing sound only). |
| `Hero.FlailBounceTests.FIronAir_...` and `FSteelAir_...` | 2 | T2b | The exclusion that removed the oracle's landing sound 11 from the comparison is lifted (`RunProbe`): every sound of the oracle is compared, the 11 of the tick 22 included. |
| `Arcs.ShipCorridorArcTests.A5r_...` | 1 | T2a | The ship's roll (`0x0C @119`) is one draw of the stream (top two bits: the cardinal `0, 0x10, 0x08, 0x18`; `0x08 [2]` adds 2). It is the step `frame + draws + 1` of the stream (220 + 3 + 1 = 224: top bits 1, direction `0x12`, no longer the step 221 of a hero that draws nothing: top bits 0, direction `0x02`). `Support/HeroDustDrawCounter` counts the draws of the hero's clouds by the step part that queued each (3 for the preparation, 1 for the run); the direction is derived from the observed word of the generator; the roll's forces are those of `0x02` negated (OffsetXList/OffsetYList), the first and last ticks blend with the walk Down (Y `(106496 - 98384) / 2 = 4056`); the final position is derived (50798592 + 30576 + 4 * 61152 + 30576, 15699968 + 4056 + 4 * -98384 + 4056). |
| `Arcs.ShipBarricadeArcTests.B6_...` | 1 (the case k = 3; k = 1, 2 pass unchanged) | T2a | Same derivation: the HEAD without dust draws gives the draw at the step 269 (k = 1, 2) and 268 (k = 3), top bits 0 (direction `0x02`); with the 3 draws of the hero's clouds it is the step 272 (top bits 0: the same direction, the same path) and 271 (top bits 3: the cardinal `0x18`, direction `0x1A`). The path of k = 3 is derived from the force of the direction: `OffsetXList[d] * 208`, `OffsetYList[d] * 208` (the speed 208 is `61152 / 294` of A5r), the first tick added to the walk Left (`-0x300 * 208 / 65536 = -2.4375`), four ticks of the roll alone, then the walk Left alone until the east face of the crates (x = 657.000). End `(657.0, 295 + 5 * Ry)`. |

The list predicted by the plan (consumers of `RunMontage`, `FlailBounceTests`, `HeroAttackTests`, `HeroChargeTests`, `HeroJumpTests`, `ArrowLifeTests` and the benches of the generator keys) and the four tests T0 added (A7, C4, A5r, B6) are the 27 cases above, with the consumers of `RunMontage` moved at T1 by the lifted columns. `HeroAttackTests`, `HeroChargeTests`, `ArrowLifeTests`, the benches that count effects and the generator keys `0xAFBE9EAC`, `0x24D2C78A`, `0xC81B4C37` did not move (confirmed by the whole suite).

## 3. Deviations from the plan and corrections

1. **D-E2-7 corrected** (T1 finding 1): the Z of an effect is `FloorHeight + 1` on a bare ground AND on a solid entity (the DLL's `FloorHeight` on an entity is the binary's minus one); `FloorOf` takes it everywhere, its comment says so. The plan's text ("nothing is added" on an entity) is to be corrected by the main session.
2. `PlayerAnimationEffects.Create(player, mode, int? tickFacing = null)`: the facing is passed by the two callers of `MovePlayer` (D-E2-6); a caller without it gets `PlayerManager.TickFacing`.
3. The preparation `0x29` is the body of the method that keeps the historical name `PlayerRunStepEffects` (`RunStepStubName`), the others `PlayerWalkStepEffects` and `PlayerLandingEffects`; each still records its call (`Record`), as D-E2-1 says.
4. The comment of `HeroStepTables` (T1 finding 7) now names the 32 halfwords of the dust tables as they are used.
5. The stub journal and the dedicated seam are installed by the new `Support/HeroDustDrawCounter.cs` in the two arcs; they are put back on disposal. Its draw count assumes the landing is on a ground slope (no arc using it lands on a water slope), documented in the class.
6. The T1 tests were red against the skeleton, so the commits of T2 leave tests red until the part they cover is written: after T2a, 234 failing (the tests of the landing, the dive and the sand, plus the five existing tests of section 2 run before their rewrite: `suite/after-T2a-before-test-rewrites.failing-tests.txt`); after T2b and the rewrites, 108 (the dive and the sand only: `suite/after-T2b.failing-tests.txt`); after T2c, 0.

## 4. Measures

- `suite/summary.txt`: `a` = after the T2a code, before the rewrites of the existing tests (parts 4, 5, 7, then 1, 2, 3, 6; part 6 shows the two arcs); `b` = after T2b and the rewrites (parts 4, 5, 7, 6); `c` = the final state, all seven partitions, 0 failure. (Parts 1, 2, 3 were not re-run at `b`: they were green at `a` and are green at `c`.)
- The Release build and tests with `-p:CustomAfterMicrosoftCommonTargets=<skipcopy.targets>`, `--no-build`, `--blame-hang-timeout 60s`, partitions as `part.sh` of the E20.h4e1 annex. The suites rewrote the four `docs/hero-trace-389-*.txt` (line ends only: `git diff --ignore-cr-at-eol --quiet` true), restored by `git checkout`, never indexed.
