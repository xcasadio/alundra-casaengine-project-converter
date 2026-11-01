# E20.h3e1 T1 - results (the arcs and the preset)

Starting HEAD of the pass: `ce8a8473` (T0c done; E20.h3e0 and E20.h3e0b done). Code commit: `2908b34c`.

## What was written

- `Alundra.Tests/Arcs/BombRockMap10ArcTests.cs` (new): 18 cases, one tick per frame, the pad of the keys (the press of 3 ticks towards the gaze, Circle at tick 4, Square at tick 50, then the walk of the arc). Every expected row is a row of a SEEDED key (`h3e0b/keys/m10/`, `h3e0b/keys/m10-reload/`, K = 245) written by `t1/gen_rows.py` (reproduced identical from the committed block), never copied from an output of a test. `t1/check_vs_table.py` compares the 57 tick rows of `t0c/table_b.md` (the table that prevails) with the rows of the test: 0 difference. The only value not affirmed is the ground flag of the child at its tick of birth (`x` in the rows; `ground 1` in the table; O-H3E0-1).
  - (g1) G1, (g2) G2 (4 lines), (g5) G5, (r1) R1, (r2a/b/c) R2 (3 lines), (r3a/b) R3 (2 lines), (r4a) R4a, (r4b) R4b, (r4c) R4c, (r4d) R4d, (r5) R5, (h1) H1.
  - K = 245; every "tick 396" of the plan is the tick 395 (the arcs stop at 395); (r3a) gain at tick 312 (K + 67); (r3b) return Right held at ticks 326 to 370, gain at 354 (K + 109); (r5) the return follows K: Right held at ticks 325 to 369 of the phase 2, gain at 353 (K + 108); the status of the bomb at tick 4 is 2.
  - (h1): the cloth armour 0x11 is given by `Give(0x11)` (without it 10 to 9).
  - R-EL-5 was not needed: the bomb touching the face at 205.00 (h1, tick 72) equals the key to the 0.005 px of the printing, like every other value.
- `Alundra/SaveGames/TestSaves.cs`: the preset `roche-m10` (map 10, tile (6, 27, 0), G215 and G712, `Loadout()`, `Weapon: 1`, `Item: 35`); `docs/test-saves.md`: its section; `Alundra.Tests/SaveGames/TestSavesTests.cs`: the constant, the list, the Fact renamed `TheFortyFourPresets_AreListed_InTheOrderOfTheTable` (the count at the starting HEAD was 43), the content test `TheRockPreset_IsTheWeaponLoadoutOnTheCellOfTheMap10_WithTheFlags215And712Alone_AndTheBombOnTheCircle`.
- No `ArcRun` change was needed (every member used exists at the HEAD). No production code but the preset line. `ThrownObjectContactArcTests.cs` untouched.

## Red before, green after

The preset commented out (TestSaves.cs at HEAD, the test code in place), `TestSavesTests`: 6 red of 230 - `TheRockPreset_IsTheWeaponLoadoutOnTheCellOfTheMap10_WithTheFlags215And712Alone_AndTheBombOnTheCircle`, `TheFortyFourPresets_AreListed_InTheOrderOfTheTable`, `TheOtherPresets_LeaveTheDeathCounterAtZero`, and the three theory lines `roche-m10` of `ABuiltPreset_IsAcceptedByTheRealRules`, `TwoConstructions_AreEqual_ByteForByte`, `TheSlotOfAPreset_IsTestDashItsName_AndFollowsTheSlotNameRule`. With the preset: 230 of 230. The arcs were green on the first run against the seeded table (18 of 18; the 17 of the stopped pass were on the old keys).

## Tests that moved (against the plan's predicted list)

Exactly the predicted ones: the Fact renamed (`TheFortyThree...` to `TheFortyFour...`, counts once), +3 theory lines (`roche-m10`), `TheOtherPresets_LeaveTheDeathCounterAtZero` keeps its id and runs one preset more. New: the 18 arcs + `TheRockPreset_...`. Nothing else moved.

## Counts

Starting suite 9 383 (E20.h3e0b) + 18 arcs + 3 theory lines + 1 content test = **9 405**; seven disjoint partitions (`h4e1/t2/suite/part.sh`), Release (skipcopy) then Debug last, 0 failure in both: 643 + 332 + 812 + 1 923 + 924 + 2 308 + 2 463 = 9 405 (`suite/summary.txt`). `check_names.py --rules`: 0 finding (1 pre-existing warning, `TextBoxGpu.cs`). The traces `docs/hero-trace-389-*.txt` were rewritten by the suites (CR at EOL only, `git diff --ignore-cr-at-eol --quiet` = 0) and restored by `git checkout`; a `cmp` of the working copy against `git show HEAD:` differs at byte 83 only because of the autocrlf conversion of the checkout (LF blob, CRLF working copy), `git status` is clean for them.
