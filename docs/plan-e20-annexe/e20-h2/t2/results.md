# E20.h2 T2 - results (phase B: the world tests, red before, then the wiring)

Starting HEAD `55797ae9` (T1). Plan: `docs/plan-e20-heros.md` section 1.30.6 (T2).

## Commits
1. `a7fc4464` the world tests on the real hero controller (`SandCapeWorld.cs`, `SandCapeWorldTests.cs`, `SandCapeTerrainTests.cs`): red before the wiring, `red-before.txt` (the red and green lists).
2. The wiring (this commit, with these results): the three branches of the item `0x20` in `PlayerManager` (`StartItem`: `SandCape.Start`; `UpdateItemUseDriver`: `SandCape.Drive`; `CancelItemMode`: the default cancellation, the item freed and nothing else),
   the five states in `MovePlayer` (`SandCapeRestTick` for `0x22`/`0x23`, `SandCapeEnterTick` for `0x20`/`0x24`, `TryUseItem` for `0x21`), the pseudo-bit `CellsCollisionField.SandCapeWallMaskBit` (`0x20000`) written by
   `PlayerManager.RefreshHeroWalkabilityMask` from `ItemInUse`, the rule of the level in `CellsCollisionField.TrySampleGround` (sand at exactly the level of the foot, `SandCapeStepHeight`), `ResyncControllerFromFlags` that keeps the bit,
   and `ScriptedMotion.BlockedCorners` that samples the corners at the foot under the bit.

## Suites (seven disjoint partitions, `suite/part.sh`, Release, copy neutralised, `--no-build`, `--blame-hang-timeout 60s`)
635 + 332 + 598 + 1 332 + 905 + 2 274 + 2 235 = **8 311 tests, 0 failure** (the 8 259 of T1 plus the 52 world tests). Logs `suite/part?.Release.txt`. The Debug run comes with T3.
The suites rewrote the four `docs/hero-trace-389-*.txt` with CR line ends: `git diff --ignore-cr-at-eol --quiet -- docs/` true, restored by `git checkout`, never indexed.
`python -B tools/dll-structure/check_names.py --rules`: 0 finding, 1 warning (the old `TextBoxGpu.cs` one).

## Moved tests (T0 (f) list)
- `HeroItemUseTests.A4_TheStubOfAnItemAnotherSliceCarries_...`: takes the seeds `0x1F` as the stub example (the cape is no stub).
- `HeroItemUseTests.A6_...` : one row added (`0x3C`, a state the DLL does not carry), the row `0x20` stays (it is a state of the table, not a stub).
- `InstantItemsProductionTests.p7` : the row `(0x20, true)` becomes `(0x20, false)` (wired).
- `PlayerManagerTests` (the "state not ported" example): `0x20` becomes `0x39` (D-H2-8).

## Deviations from the plan
- The diagonal walks against F1 and F2 (`TheDiagonalWalk_AgainstTheEdge_IsTheOracle_UpToTheOneStepOfTheWallSlide`) equal the oracle to the raw unit up to the tick where the unblocked axis meets the wall; at that one tick the mover of the DLL and the binary differ by the step of the halving
  search (O-E19-42, D-E20-80, the same gap `HeroDeepWaterWallTests` already pins for the wall of the water), then the offset stays constant (22 464, 24 583, 11 776, -11 771 raw units, under 0.4 px). The cape is not in that gap.
- Two world tests were corrected once the wiring existed (a test-side fact, not a production one): the NPC moved by `RootComponent.LocalTransform.Position` too (the engine drives the position), and the exit chronology reads the ticks 146/147.
