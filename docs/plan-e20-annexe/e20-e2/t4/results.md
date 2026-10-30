# E20.e2 - the correction after the verifier (T4)

HEAD checked by the verifier: `16265714`. Correction commit: `b43d76bd` (tests and two comments only; no production behaviour changed).

## F1 (P2) - the case (w5) under the cape did not exist: FIXED

Cause: T1 covered the sand by the forced states only (`HeroStepEffectsTests.W5_...`, 0x23 and 0x24 poked at every tick) and sent the cape to T2c, which wrote no test. `SandCapeWorld` had no effect stage and no frame counter, so the sand cadences (`+0x1C & 7` and `& 3`) could not be observed through the real entries of the cape.

Correction (`Alundra.Tests/Hero/SandCapeWorld.cs`, `SandCapeWorldTests.cs`):
- `SandCapeWorld.AttachEffectStage(root, map)` gives the host an effect stage over the bank of the map 163; once attached, `Step` runs the stage's frame and advances the hero's frame counter by one (0 at the first tick, as the montage of the run). Nothing changes for the other cape tests (no stage attached).
- `W5_TheCapeWalk_CreatesTheSandCloud_EveryEightTicks_NoneInThePlungeNorInTheRest`: Circle, then Right for 48 ticks (the state 0x23 is the ticks 74 to 121): the clouds are born at the ticks 81, 89, 97, 105, 113, 121 (the verifier's probe), all the effect 7, Z = 1 (floor 0 + 1), in the state 0x23, X within 0xC0000 and Y within 0x80000 of the hero; none in the plunge 0x20 nor in the rest 0x22.
- `W5_TheCapeDash_CreatesTheSandCloud_EveryFourTicks`: Circle, then Right + Cross (the state 0x24 is the ticks 74 to 89): clouds at the ticks 77, 81, 85, 89 (pinned from the first run: counter 76, 80, 84, 88), the effect 7, Z = 1. The verifier's probe did not reach the dash (the Cross was the held-button tick of its own script); this test does, the way C3 does.
- The random numbers stay the oracle's business (the forced-state test); the cape tests assert cadence, id, Z and bounds, which derive from the binary's code.

Proof that the tests bite (real mutants applied by script and undone, `t4/mut/fmut.py`; filter: the two new cape tests + the new A1 theory; `git diff` empty after):

| Mutant | Result |
|---|---|
| walk cadence mask 7 -> 3 | killed (1 red) |
| `case 0x23` not routed to the sand body | killed (1 red) |
| Z + 1 omitted | killed (2 red) |
| sand Y offset sign | killed (1 red) |

## A1 (P3) - forces X/Y of the run and dive bodies not pinned: FIXED

Cause: the creators were tested with a force on Y (the `x7` rows) but the bodies were only compared on X/Y/Z positions (M1), so swapping `forceX`/`forceY` at the call survived.

Correction (`HeroStepEffectsTests.A1_AHeroPushedOnYAlone_ThrowsItsDustOnYAlone_FromTheBodyToTheCreator`, 2 cases): `g1/R1-T+D` (the run 0x03 Down, effect 7) and `w3/W3-dive-dir-D` (the dive 0x28 Down, effect 6) through the real tick: every cloud has ForceX = 0 and ForceY < 0 (the sign of the oracle's rows `[0, -64512, z]` and `[0, -22528, 0]`).

| Mutant | Result |
|---|---|
| X1: run body swaps the forces | killed (1 red) |
| X2: dive body swaps the forces | killed (1 red) |

## A2 (P3) - zero guard of the effect id absent: DEFERRED (disposition for the main session)

The binary tests `beqz` at 0x8002FC30, 0x8002FF14, 0x800302E8; the DLL creates the effect 0 if `DustEffectId` is 0. Unreachable today: `DustEffectIdExportGuardTests` pins the 483 maps at 7. Adding the guard is a production change with its own oracle rows (T1 has none for a zero id); it is left for a decision of the main session rather than widened here.

## A3 (P3) - documented differences from the plan text: NOT CHANGED

(m1) excludes G10 and `g2/R2-mapedge`, (w4) uses the montage and not `swim-m14`: already written in `t1/results.md` sections 6.3 and 6.5. For the main session to dispose in the plan text.

## A4 (P4) - stale comments: FIXED

`NativeEffects.cs` no longer says "T1 SKELETON"; `HeroStepTables.cs` says Y is at [18..25] (the facing 3 reads the words 24 and 25 that are also Z's).

## Measures after the correction

Release, copy neutralised, `--blame-hang-timeout 60s`, rebuilt after the mutants: partition 4 (`Hero.Hero*`) 1 922 green (was 1 920, +2 A1), partition 5 (`Hero.` other) 925 green (was 923, +2 cape). The other five partitions hold no changed test (635 + 332 + 598 + 2 285 + 2 455 unchanged): the suite is 9 152 tests. `check_names.py --rules`: 0 finding. The slice's named tests: 740. The `hero-trace-389` files were not rewritten this time.
