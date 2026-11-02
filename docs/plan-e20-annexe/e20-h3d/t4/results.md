# E20.h3d T4 - fix of the verifier finding F1 (the pots of the map 60 were marked)

Finding: after one frame the six pots of the map 60 (records 0 to 4 and 9, A slot native, C slot a map program: C indexes 1, 4, 10) had `HasLogicalZ` true. D-H3D-5 and ADR-0124 say they are not marked (out of the slice). Cause: A20 runs for them (native A slot 0, sprite program A = 20, `EventProgramRunner.RunSpriteEvent`), and `MagicPotAi.Load` raised the marker unconditionally; C74 never runs for them (the C program is the map's).

Fix (no decision changed, the code now says what D-H3D-5 says): `MagicPotAi.Load` still writes the rest word, and raises the marker only when the C slot is native (`ProgramIndexes[ProgramCTick] & 0x7f == 0`), i.e. when C74 drives the pot. The map 144 pot (C index 0) stays marked; the map 60 pots stay unmarked.

Test: `MagicPotProductionTests.P4_AfterTheLoadOfTheMap60_...` (real map 60, hero arrival at (660, 200, level 3) so the spawn zone holds the pots): 6 pots of the type 0x199, C slot non-native, after 2 frames none marked, rest word = Z. Red before the fix (marked), green after.

Proofs: Release (neutralised copy), eight partitions, 0 failure: 643, 332, 1064, 124, 1923, 923, 2329, 2463 = 9801 (9800 + P4), `suite/`. Debug (last): MagicPot, NativeSpriteRegistry, Beans filter 137 green. `check_names.py --rules` 0 finding. The hero-trace-389 files rewritten by the suites were restored, never indexed.

Not measured: the behaviour of the map 60 pots under their map scripts (the opcodes 0x6A-0x6C are not ported); unchanged by the fix since the verifier measured M01 (no marker) identical to the marked baseline over 400 frames.
