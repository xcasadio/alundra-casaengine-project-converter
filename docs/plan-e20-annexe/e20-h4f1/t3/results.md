# E20.h4f1 T3 - results (suite, mutants, ADR)

Starting HEAD `c1f88fc7` (branch `chantier/theme2-attaques-objets`, 2026-11-01), plan `docs/plan-e20-heros.md` section 1.31.9 (revision 4.3). The predicted list is `t0r/list_d.txt` (nine tests; unchanged). T3 moves no existing test and changes no code of the DLL.

## 1. Mutants (`mutants/mut.py`, result `mutants/mutants_out.txt`)

74 real mutants of `Alundra/Ai/Items/WaterTome1Ai.cs` (indices 0 to 73), each applied by script from the text of the source, built in Release with the neutralised copy, run against every `WaterTome1*` test (162 tests, about 50 s per mutant), then the source restored from a byte copy (`cmp` identical and `git diff -- Alundra/Ai/Items/WaterTome1Ai.cs` empty after each; the last column of the output). Families: the table (3), the guard (2), the birth (13), the heal (9), the phase 2 (6), C75 (33), the cancellation (8), the DLL (`(C, 75)` also for 430). They are the families of the plan's list (the 84 non-equivalent mutants of the model carried to the C#), without the heal-internals of `HeroHeals` (E20.e0c, not this slice's code) and the three declared equivalents.

The output file holds three non-final rows, kept as run: #53 "not applied" (the text `found[0]` occurs three times; the mutant was rewritten with a unique text and rerun, killed by K1, K2, W2), #54 "build error" (a cast that does not exist, `(EntityFlags)5`; rewritten as `5u`), and #54 "survived" (below).

Result: 72 killed by the tests of their family at the first run; 2 survivors:

1. **#54, the query mask `ClassA` -> 5** (`ClassA | HitsClassA`). The plan names (k1), but the 2323 comparable vectors replayed by K1 do not kill it (measured: K1 green on the mutant). The model counts 246 kills on the oracle vectors; the C# replay does not reproduce them and I did not find why. A test was added, in a separate commit (`214742df`): `WaterTome1AiTests.K2_TheRelease_TheMaskOfTheQueryIsTheClassABitAlone_AnEntityOfTheBit4WithoutTheClassABitIsNotAimedAt_NextToTheClassAThatIs` (an enemy with the bit 4 alone is not aimed at, a lucky direction is drawn; one with the bit 1 is aimed, no draw). Green on the code, and the mutant #54 rerun after it: killed by it alone.
2. **#7, the birth angle by the floor modulo** (`((x % 256) + 256) % 256` for `x % 256`). Survives D1 to D7 and the world keys. **Equivalence, written**: the table of the DLL is a constant (`Table`: bases 0, 85, 170, step p3 = 7, ticks 40, 60, 80) and an orb is born only at `counter == entry.Tick`, so `Base + P3 * counter` is 280, 505 or 730 in every reachable state: never negative, and the two remainders are equal on the non-negative integers. The nine vectors of the oracle where the two differ (for instance #1532: record tick 100, p3 = -6, a negative angle word) read other table words than the executable's; they are not comparable with this constant table (the T0 rule), so no test replays them. A test could only kill the mutant through a seam that passes another record to the private `BirthOrb`, a production change out of the slice; none was added.

Declared equivalents of the plan, not run: the key `0x383F` (14 399 is a sum of two squares for no pair), the sparks at the healed entity rather than at the hero (the comparable domain is the hero), the flags without `ResyncControllerFromFlags` (D-H4F1-12 (1)). Mutant #29 of T1 bis ("count <= 0 not tested") is equivalent as T1 bis wrote it and was not run again.

Lesson recorded: after a mutant run the Release test binary is the last mutant's; it is rebuilt clean before any suite (a first run of the partition 3 failed on the mask-5 binary and was discarded).

## 2. Suite

Release with the neutralised copy, seven disjoint partitions (`suite/part.sh`, `suite/release.summary`), `--blame-hang-timeout 60s`: 643 + 332 + 988 + 1 923 + 923 + 2 329 + 2 463 = **9 601 tests, 0 failure** (the 9 600 of T2 plus the new K2 test). The partitions 1, 2 and 4 to 7 ran before the new test was added, on the clean binary (their 6 613 tests are unchanged); the partition 3 was rerun after it, on a clean rebuild (988). Then the Debug build, last and without the neutralised copy, and the seven partitions in Debug (`suite/debug.summary`): **9 601, 0 failure**. `cmp alundra-project/Alundra.dll Alundra/bin/Debug/net9.0-windows/Alundra.dll`: identical (SHA-1 `afd068ac7bacdc64327201d7672f75f643f726cb`). The suites rewrote the four `docs/hero-trace-389-*.txt` with CR line ends; `git diff --ignore-cr-at-eol --quiet -- docs/` true, restored by `git checkout`, never indexed. `python -B tools/dll-structure/check_names.py --rules`: 0 finding (the old `TextBoxGpu.cs` warning only).

## 3. ADR

`docs/decisions/0122-...md` (ADR-0122; numbers recounted on all branches: 0121 is the highest), the index updated.

## 4. Deviations

- The plan's T3 also lists two fresh verifiers and the plan update: they are the main session's, not done here. The plan file was not touched.
- No stop: no existing test moved, no trace changed, the engine, the converter, the data and `alundra-datas-analyser` untouched.
