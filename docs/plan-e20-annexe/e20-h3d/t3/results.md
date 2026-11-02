# E20.h3d T3 - results: mutants, ADR, suite

Starting HEAD `a7565b95` (branch `chantier/theme2-attaques-objets`, 2026-11-02). Plan: `docs/plan-e20-heros.md` section 1.30.4b, T3. Commits: ADR-0124 (`00954d14`), then this annex.

## 0. Verdict

21 real mutants of `Alundra/Ai/Props/MagicPotAi.cs` (the 15 of the plan, plus six more), each applied by script (`mutate.py apply Mxx`), built in Release (copy neutralised), run on the targeted suite (`FullyQualifiedName~MagicPot`, 50 tests), then cancelled by `git checkout` of the file (`git diff` under `Alundra/` and `Alundra.Tests/` empty after each, see `run_mutant.sh`). **All 21 killed**, each by the test(s) the plan names; no survivor, no equivalent declared, no test added. The suite is **9 800 tests, 0 failure** in Release (copy neutralised, clean rebuild) and in Debug (last), eight disjoint partitions. ADR-0124 written (D-H3D-5 and the exception to D-E0K-1). No stop.

## 1. The mutants (`mutants/Mxx.failed.txt`, the failing tests of each)

Plan item -> mutant: A20 without the marker M01; A20 without the rest M02; return without `>> 1` M03 (and M20 for the animation 2); `-0x8000` M04; hold without the guard M05; `0x98000` M06; cadence `& 7` M07; draws without the effect M08; `+0x5C` of the spark (the `ForceZ = 0x20000`) M09; animation 3 not returning M10; support compared to the proxy M11; animation 5 without return M12; shifted table M13; other type M14; animation 0 M15. Extra: M16 (spark Z), M17 (sink force), M18 (great jump not given), M19 (spark ForceX offset), M20, M21 (animation 3 not asked).

| Id | Mutant | Red | Killed by |
|---|---|---|---|
| M01 | A20 without the marker | 6 | MagicPotAiTests.V3 x3, MagicPotAiVectorTests.V1, MagicPotMap144Tests.W6, MagicPotProductionTests.P3 |
| M02 | A20 does not write the rest word | 6 | MagicPotAiTests.V3 x3, MagicPotAiVectorTests.V1, MagicPotMap144Tests.W6, MagicPotProductionTests.P3 |
| M03 | the return without >> 1 | 8 | MagicPotAiTests.TheRest x4, MagicPotAiVectorTests.V1, MagicPotMap144Tests.W6, MagicPotWorldTests.W2, MagicPotWorldTests.W5 |
| M04 | -0x8000 becomes -0x10000 | 6 | MagicPotAiTests.TheAnimation2, MagicPotAiVectorTests.V1, MagicPotMap144Tests.W6, MagicPotWorldTests.W2, MagicPotWorldTests.W3, MagicPotWorldTests.W5 |
| M05 | the hold without the guard H.ForceZ > 0 | 6 | MagicPotAiTests.TheAnimation4 x3, MagicPotAiVectorTests.V1 x3 |
| M06 | 0x98000 becomes 0x90000 | 6 | MagicPotAiTests.TheAnimation4 x2, MagicPotAiVectorTests.V1, MagicPotMap144Tests.W6, MagicPotWorldTests.W2, MagicPotWorldTests.W5 |
| M07 | the spark cadence & 3 becomes & 7 | 5 | MagicPotAiTests.V2, MagicPotAiVectorTests.V1, MagicPotProductionTests.P2 x2, MagicPotWorldTests.W1 |
| M08 | the draws without the effect obtained | 1 | MagicPotAiTests.V2 |
| M09 | the +0x5C of the spark omitted | 5 | MagicPotAiTests.V2 x3, MagicPotAiVectorTests.V1 x2 |
| M10 | the animation 3 does not return to 2 | 3 | MagicPotAiTests.TheAnimation3, MagicPotAiVectorTests.V1, MagicPotWorldTests.W3 |
| M11 | the support compared to the proxy, not the logic entity | 9 | MagicPotAiTests.TheAnimation2, MagicPotAiTests.TheAnimation3, MagicPotAiTests.TheAnimation4, MagicPotAiVectorTests.V1 x2, MagicPotMap144Tests.W6, MagicPotWorldTests.W2, MagicPotWorldTests.W3, MagicPotWorldTests.W5 |
| M12 | the animation 5 without the return | 8 | MagicPotAiTests.TheRest x4, MagicPotAiVectorTests.V1, MagicPotMap144Tests.W6, MagicPotWorldTests.W2, MagicPotWorldTests.W5 |
| M13 | the table of the animations shifted by one | 34 | MagicPotAiTests.TheAnimation2 x2, MagicPotAiTests.TheAnimation3, MagicPotAiTests.TheAnimation4 x6, MagicPotAiTests.TheAnimationsOutsideTheTable, MagicPotAiTests.TheRest x7, MagicPotAiTests.V2 x5, MagicPotAiVectorTests.V1 x5, MagicPotMap144Tests.W6, MagicPotProductionTests.P2 x2, MagicPotWorldTests.W1, MagicPotWorldTests.W2, MagicPotWorldTests.W3, MagicPotWorldTests.W5 |
| M14 | the registration for another type | 12 | BeansTests.B5, BeansWorldTests.W6, MagicPotMap144Tests.W6, MagicPotProductionTests.P1, MagicPotProductionTests.P2 x2, MagicPotProductionTests.P3, MagicPotWorldTests.W1, MagicPotWorldTests.W2, MagicPotWorldTests.W3, MagicPotWorldTests.W4, MagicPotWorldTests.W5 |
| M15 | C74 acts at the animation 0 | 5 | Arcs.BombMap14ArcTests.G1, Arcs.BombMap14ArcTests.G2, MagicPotAiTests.TheAnimationsOutsideTheTable, MagicPotAiTests.V2, MagicPotWorldTests.W1 |
| M16 | the spark one raw unit above dropped | 5 | MagicPotAiTests.V2 x3, MagicPotAiVectorTests.V1 x2 |
| M17 | the sinking force not written | 6 | MagicPotAiTests.TheAnimation2, MagicPotAiVectorTests.V1, MagicPotMap144Tests.W6, MagicPotWorldTests.W2, MagicPotWorldTests.W3, MagicPotWorldTests.W5 |
| M18 | the great jump not given to the hero | 6 | MagicPotAiTests.TheAnimation4 x2, MagicPotAiVectorTests.V1, MagicPotMap144Tests.W6, MagicPotWorldTests.W2, MagicPotWorldTests.W5 |
| M19 | the spark ForceX offset 0x18000 becomes 0x10000 | 5 | MagicPotAiTests.V2 x3, MagicPotAiVectorTests.V1 x2 |
| M20 | the rest pull of the animation 2 without >> 1 | 10 | MagicPotAiTests.TheAnimation2, MagicPotAiTests.TheRest x4, MagicPotAiVectorTests.V1, MagicPotMap144Tests.W6, MagicPotWorldTests.W2, MagicPotWorldTests.W3, MagicPotWorldTests.W5 |
| M21 | the sinking animation not asked when the hero stands on the pot | 6 | MagicPotAiTests.TheAnimation2, MagicPotAiVectorTests.V1, MagicPotMap144Tests.W6, MagicPotWorldTests.W2, MagicPotWorldTests.W3, MagicPotWorldTests.W5 |

Notes: M01 and M02 are killed by the same six tests (the A20 vectors write the word and the marker together); M01 is also killed by (w6) and (p3), as the plan says. M08 is killed by the single V2 test of the draws without the effect. M15 on the 50 tests is killed by `TheAnimationsOutsideTheTable`, V2 and W1; rerun with the arcs added (`FullyQualifiedName~MagicPot|FullyQualifiedName~Alundra.Tests.Arcs.`, 262 tests) it is also killed by `BombMap14ArcTests.G1` and `G2` (the arcs of the map 14 the plan names): `mutants/M15.failed.txt` (the 50-test list kept as `M15.magicpot-only.failed.txt`). M14 is killed by P1 (and P2, P3, W1 to W6, the beans tests that observe the pot).

## 2. The suite (`suite/`)

Release, clean `--no-incremental` rebuild after the last mutant, `-p:CustomAfterMicrosoftCommonTargets=.../skipcopy.targets`, `--blame-hang-timeout 60s`, foreground, `suite/part.sh`: 643, 332, 1 064, 123, 1 923, 923, 2 329, 2 463 = **9 800, 0 failure, 0 skipped**; Debug (built last, the DLL deposited): the same counts, 0 failure (`suite/part*.{Release,Debug}.txt`). The suites rewrote the four `docs/hero-trace-389-*.txt` with CR line ends (`git diff --ignore-cr-at-eol --quiet -- docs/` true), restored by `git checkout`, never indexed. `cmp alundra-project/Alundra.dll Alundra/bin/Debug/net9.0-windows/Alundra.dll`: equal. `python -B tools/dll-structure/check_names.py --rules`: 0 finding (the one warning, `TextBoxGpu.cs` nested `Session`, is older).

## 3. Existing tests that moved

None: T3 touches no code. The tests moved by the slice are the seven pins of T2.

## 4. Notes

- The first launch of four Release partitions in one command passed the 10 minute limit and the harness moved it to the background; it was left to finish (all four green, counted above), and the other partitions ran one per call.
- Build and test logs of the mutants (`Mxx.txt`, `Mxx.build.txt`) are not filed; the failing lists are.
- The engine, the converter and the data have no diff.
