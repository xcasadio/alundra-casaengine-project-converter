# E20.e2 T3 - results (suites, mutants, ADR)

Annex of `docs/plan-e20-heros.md` section 1.27c (revision 1.2, D-E20-91), task T3. Branch `chantier/theme2-attaques-objets`, starting HEAD `24df5bc9` (T2 results). No source changed in T3.

## 0. Verdict: DONE, no stop reached

- Whole suite at `24df5bc9`: **9 148 tests, 0 failure, 0 skipped**, in Release (skipcopy targets, built and tested with it) and then in Debug (built last, copies the DLL). Seven disjoint partitions by namespace prefix (`suite/part.sh`, from the E20.h4e1 one): 635 + 332 + 598 + 1 920 + 923 + 2 285 + 2 455 (`suite/summary.txt`). `--blame-hang-timeout 60s`, each partition under 10 minutes.
- The suites rewrote the line ends of the four `docs/hero-trace-389-*.txt`: `git diff --ignore-cr-at-eol --quiet -- docs/` true (checked after the Release run and after the Debug run), restored by `git checkout`, never indexed.
- `cmp` of `Alundra/bin/Debug/net9.0-windows/Alundra.dll` and `.pdb` against `alundra-project/`: identical (before and after the Debug suite).
- `python -B tools/dll-structure/check_names.py --rules`: 0 finding, 1 old warning (`TextBoxGpu.cs`).
- ADR-0117 (number recounted over all branches: the last was 0116), index updated.

## 1. Mutants: 32 real mutants, 32 killed, 0 survivor, 0 equivalent

Each mutant is applied to the source by `mutants/mut.py` (literal replacement, the match count asserted), the Release build and the targeted suite run (the six classes `StepDustEffectTests`, `PlayerAnimationEffectsTests`, `HeroStepEffectsTests`, `HeroStepArenaTests`, `HeroStepTablesTests`, `WorldProxyDustEffectTests`: 736 tests, 733 green on the clean tree), then the file is restored and `git diff -- Alundra Alundra.Tests` checked empty (`diff-after: EMPTY` for the 32, `mutants/results.log`). The tests that fail for each are in `mutants/killers.txt`.

M01 to M20 are the plan's list (M05, M06 and M12 to M14 included; M20 first failed to build because of the expression-bodied member, fixed in the script and rerun: the BUILD-FAIL line is kept in the log). M21 to M32 go beyond the plan's list (cadences, guards, water slopes, property name, data tables, offsets).

| Mutant | Plan item | Killed by (among others) |
|---|---|---|
| M01 run cadence `& 3` to `& 7` | (c1), (w1) | RunDust_TheCadence, W1 |
| M02 slide factor to the run factor | (c1) | RunDust_TheCloudOrTheSplash |
| M03 `>> 8` omitted | (c1) | RunDust_TheCloudOrTheSplash, TwoFreeSlots_TheRun |
| M04 base of FZ omitted | (c1) | same |
| M05 water table never chosen | (c1), (m1) | PrepareDust_*, RunDust_* (not M1: see 2) |
| M06 `n = +0xB0` | (c1) | PrepareDust_TheGate, F1, W1, M1, G1 |
| M07 two clouds of landing | (c1), (w2) | LandingDust_*, W2, M1, C2 |
| M08 landing draws without creation | (c1) | FullReservoir, TwoFreeSlots_TheLanding |
| M09 full reservoir draws | (c1) | FullReservoir, TwoFreeSlots_TheRun |
| M10 id 0 asked | (s1) | four S1 tests |
| M11 sound tables swapped at the use sites | (s1), (m1) | S1 walk and run, M1, W1, W3 |
| M12 `AnimationDirection` for `TickFacing` | (f1) | F1_InAFrameOfTwoTicks (alone) |
| M13 `+1` of Z omitted | (z1) | Z1 x2, W1, W2, M1 |
| M14 `DustEffectIndex` ignored | (d1) | D1_OnAHostWhoseDustIsNine (alone) |
| M15 dive `/4` to `/2` | (c1), (w4) | SwimDashSplash_IsTheRowOfTheOracle |
| M16 sign of the sand X offset | (c1) | SandDust_IsTheRowOfTheOracle |
| M17 mode 1 without the steps | (w3) | W3_TheRunUnderTheLock, S1_TheLockedMode |
| M18 landing latch ignored | (w3) | W3_ALandingStateUnderTheLock, S1_TheLockedMode |
| M19 creators notify `CreatedForTests` | (g1) | G1, TheDedicatedSeam_IsToldEachEffectOnce |
| M20 `CreateNow`-like immediate application for the queue | (c2) | C2 x3, D1, Z1 |
| M21 to M32 | extra | see `mutants/killers.txt` |

## 2. Notes and deviations from the plan

1. The plan names (w4) for M15 and (m1) for M05: the mutants are killed by (c1) alone (the oracle keys of M1 and W4 do not discriminate them). The plan's other named killers are among the failing tests. No survivor, so no test was added.
2. M20 replaces the queue by the immediate application of the operation on the stage's reservoir (the DLL's `CreateNow` creates a slot, it cannot run an operation): same effect, the draws no longer deferred.
3. D-E2-7 text in the plan is still to be corrected by the main session (the Z is `FloorHeight + 1` on an entity too; T2 section 3).
