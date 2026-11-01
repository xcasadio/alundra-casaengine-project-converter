# E20.h3e2 T1 - results of the resumption (revisions 1.4 and 1.4.1): DONE

`results.md` stays the trace of the stop (`602248c3`). Starting HEAD `3c2c60db`, branch `chantier/theme2-attaques-objets`. No production file and no preset is touched.

## What moved

`BombMap14ArcTests.cs.txt` was copied to `Alundra.Tests/Arcs/BombMap14ArcTests.cs` (the `.cs.txt` stays in this annex as the trace of the stop). Only two expected values changed, nothing else:

1. **The y of the recoil of the dying Beannoid (B1, B4)**: `BeanRecoil` takes the rule of the revision 1.4, D the tick of D1: y(D) = 552, y(D + n) = key(D + n - 1) for n = 1 to 11 (554, 556, 558, 560, 561.25, 562.5, 563.75, 565, 566.25, 567.5, 568.75), y(D + 12) = 569.0 = key(D + 12). Each value is deduced from the key by this rule, cited in a comment that names D-E19-13 and ADR-0018; none comes from a test output. The animation column is unchanged at each tick (5 for n = 0 to 3, then 7); the y and the animation are now coupled differently in the array so that only the y moves.
2. **The z of the bomb at rest at the tick 72 (S1, H1)**: 80.0 (raw 5242880), commented with ADR-0026 (the value of the table, 80.00001525878906, minus one raw step).

The summary of the class and the doc comments of (b1), (b4) and (s1) say both points (revision 1.4.1, O-H3E2-1 for the theme 4).

## Measures

- `python -B tools/dll-structure/check_names.py --rules`: 0 findings (1 pre-existing warning, `TextBoxGpu.cs`).
- `BombMap14ArcTests` alone (Release, skipcopy): 21 of 21 green (B1, B2 x 14 lines, B4, L1, S1, H1, G1, G2).
- Full suite, Release with the neutralised copy, then Debug last, seven disjoint partitions (`suite/part.sh`, as `t0/suite/part.sh`): **0 failure** in both; totals 643 + 332 + 812 + 1923 + 924 + 2329 + 2463 = **9 426** = 9 405 + 21, in Release and in Debug (`suite/Release.summary`, `suite/Debug.summary`).
- The suite rewrote the line endings of `docs/hero-trace-389-*.txt` (four files): `git diff --ignore-cr-at-eol` empty, files restored by `git checkout`, never indexed. `docs/intro-trace-389.txt`: `git diff` empty and `cmp` equal to HEAD once the line endings are ignored (the working copy is CRLF by autocrlf, `cmp` of the raw bytes differs at the first CR only).
- The mutations of T2 were not run (the verifier's).

## Red before, green after

Before (at the stop, `results.md`): `B1_TheBeannoideDies_InOneBlast_TickByTick`, `B4_TheBombAt20PxWest_RecoilsToTheSouth`, `S1_TheRockFromTheEast_PicksTheChildUpInFlight`, `H1_Wounded_ThenThePickedUpHeart` red; after the two expected values: all four green, with the 17 others.
