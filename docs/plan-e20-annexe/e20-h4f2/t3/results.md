# E20.h4f2 T3 - results (suite, mutants, ADR)

Starting HEAD `6bde1307` (T1 and T2 done), plan `docs/plan-e20-heros.md` section 1.31.10 (revision 7.4.1). T3 changes no code of the DLL and moves no existing test (nothing to compare with the predicted list: no test added, none moved).

## 1. Mutants (`mutants/mutate3.py`, result `mutants/mutants_out.txt`)

55 real mutants (of the 65 defined; indices 6, 7, 10, 11, 25, 35, 37, 53, 54, 55 were not run, being near-duplicates of killed neighbours: two more table fields, a second full-life sound, the birth lift, the birth radius, three C75 constants). Each is applied by script to `Alundra/Ai/Items/WaterTome1Ai.cs` (50) or `Alundra/Hero/PlayerManager.cs` (5), checked unique, built in Release with the neutralised copy, run against `FullyQualifiedName~WaterTome1` (313 tests; the five `PlayerManager` ones also `HeroItemUse`, `InstantItems`, `TomeStart`: 591 tests), then restored from a byte copy (SHA1 asserted; `git diff -- Alundra` empty after each batch). Result: **53 killed, 2 survivors, both equivalents declared by the plan**.

| Family (plan) | Mutants | Killers (test prefixes) |
|---|---|---|
| table 2 fields, record lost / swapped, tables swapped (T01-T15) | tick, p0, p1, p2, p3, base, p2 of record 1, record 1 lost, records 2/3 swapped, tables swapped | (t1), (d1), (d2), (w1..w7), (p1..p7), K1 for the orbit words |
| object ignored / swapped (O01, O02) | table 1 for all, table 2 for all | (d1), (d2), (w1), (p1..p7) |
| heal (O03, O04, O10) | heart for the water 2, potion for the water 1, heal skipped at full life | (d1), (d2), (s1), (p6), (w1) |
| sound (O05-O09, O11 not run) | 0x31 for the water 2, 0x30 for the water 1, absent, twice, before the heal | (s1) alone for the order; (d1), (d2), (s1), (w1), (p1) otherwise |
| phases (P01-P20) | heal at the 31st call, end pose `>`, sentinel not resetting the counter, sentinel to phase 2, birth `>=`, loop `<=`, guards ignored in phases 0 and 1, birth mode, duration, angle, p0/p1 swapped, p2 as p3, X as Y, pose test answering 1, sweep `>= 0`, bound excluded, type unchecked | (d1), (d2), (d3), (d4), (d5), (d6), (d7), (w1..w8) |
| C75 (C01-C05) | release repeating, Circle inverted, ellipse 2:2, no hero force X, lift 7 px | K1, K2, K3, E1, (p1..p7), (w3), (w5) |
| cancellation (X01-X05) | bound excluded, deactivated orbs taken, effect 27, raw Z, no destruction | C1, C2, (d1), (d3), (p3), (p7), (w5) |
| entries (E02-E05) | constant `0x2F`, driver entry takes the pilot of the water 1, cancellation entry removed, start entry removed | (p1..p7), A4; (p3), (p7) alone for the cancellation entry |

Declared equivalents that survive (0 failing): **E01** the three comparisons read `item != 0x2E` instead of `item == 0x2D` (the pilot is called with those two items only, in the vectors and in production); **P21** `count < 0` for `count <= 0` in the wait (with a count of 0 the sweep `1..0` is empty and answers 1 as well). The other equivalents of the plan (`base +- 256`, `p0 <-> p1` on lines 1 to 3, the four of the model) were not run. No survivor needed a test.

Note on the plan's text: the "entries of h4f1 that pass `0x2E`" family has no mutant of its own; the entry mutants E02-E05 and the removal proof of T2 (R1-R5) cover it, and the tests of h4f1 stay green under all the mutants of `PlayerManager`.

After the mutants the Release test binary is the last mutant's: it was rebuilt clean before the suite (the partitions 1, 2 and 3a passed at their T2 counts, which a surviving mutant binary would not).

## 2. Suite

Release, copy neutralised, eight disjoint partitions (`suite/part.sh`, `suite/Release.summary`), `--blame-hang-timeout 60s`: 643 + 332 + 1 064 + 75 + 1 923 + 923 + 2 329 + 2 463 = **9 752 tests, 0 failure**. Then the Debug build, last and without the neutralised copy, and the same partitions in Debug (`suite/Debug.summary`): **9 752, 0 failure**. `cmp Alundra/bin/Debug/net9.0-windows/Alundra.dll alundra-project/Alundra.dll`: identical. The four `docs/hero-trace-389-*.txt` rewritten with CR line ends by the suites: `git diff --ignore-cr-at-eol --quiet -- docs/` true, restored by `git checkout`, never indexed. `check_names.py --rules`: 0 finding (the old `TextBoxGpu.cs` warning only).

## 3. ADR

`docs/decisions/0123-the-water-tome-2-shares-the-pilot-and-c75-...md` (ADR-0123; numbers recounted on all branches: 0122 is the highest), the index updated.

## 4. Deviations

- The plan's T3 also lists the plan update and two fresh verifiers: they are the main session's, not done here; `docs/plan-e20-heros.md` was not touched.
- 55 mutants run, not all 65 defined (the ten left out are listed above); the plan asks for at least 40.
- The engine, the converter, the data and `alundra-datas-analyser` untouched.
