# E20.h2 T1 - results (phase A: tests first, then the inert code)

Starting HEAD `37daed4a`. Plan: `docs/plan-e20-heros.md` section 1.30.6 (T1). No change of production behaviour: `Alundra/Hero/SandCape.cs` is new and called by nothing outside the tests (the entry `0x20` of the three switches of `PlayerManager` is still the silent stub of h0a).

## Commits
1. Tests and skeleton: `Alundra/Hero/SandCape.cs` as a skeleton (answers 1 / false, does nothing), `Alundra.Tests/Hero/SandCapeRig.cs`, `SandCapeTests.cs`, `SandCapeOverlapTests.cs`; 124 new tests (Release, copy neutralised): **96 red, 28 green** on the skeleton (`red-on-skeleton.txt`: the green ones are the false side of a bound or of a filter, the refusals of the loop of the exit, and the driver rows that answer 1 without cancelling).
2. The code (this commit): `SandCape.Start(player)`, `Start(player, entities, count)`, `IsBlockedByEntity`, `Drive`; the 124 tests are **124 green** (T1 command: `dotnet test Alundra.Tests -c Release --no-build -p:CustomAfterMicrosoftCommonTargets=<skipcopy> --filter FullyQualifiedName~SandCape`).

## What the tests cover (expectations: the oracle's `cape_units.stdout.txt`, replayed twice at T0)
- S1 the start grid slope 0..7 x state 0, 1, 2, `0x2B` (32 rows: only (3, 0) and (3, 1) start the plunge, answer 0, state `0x20`; the 30 others the sound 3, answer 1, state unchanged).
- S2/S3/S4/S5 the exit: the twelve lines of state and force (ten rows of state, final forces, ground, plus the slope 0 and 4 rows: the slope is not tested), the branch chosen by the item in use, the production overload on a host with no world.
- O1..O5 the overlap bounds on X, Y, Z (10 deltas each: free at -101, blocked from -100 to the hero's box included, free one raw unit beyond), the three axes all needed, the modified position (position plus offset) on both sides.
- F0..F5 the filters (status 2 and 3 only, `+0x20`, `+0x28`, flag `0x80`, bit `0x80` of `HitAnimByte`) and D-H2-7: `AnimFlags = 0x80` with `HitAnimByte = 0` still blocks, the reverse is free.
- L1..L4 the loop bounds (slot 1 to the count included, slot 0 never, the slot judged by the entity not by its index), E1/E2 the exit that asks the loop and the single sound 3.
- D1/D2 the driver (13 lines of the oracle) and its default cancellation (item freed, state and forces kept).

## Suites (seven disjoint partitions, `suite/part.sh`, `--no-build`, `--blame-hang-timeout 60s`)
Release (copy neutralised): 635 + 332 + 598 + 1 331 + 854 + 2 274 + 2 235 = **8 259 tests, 0 failure** (8 135 of the T0 plus the 124 new; the partition 5 grew from 730 to 854). Debug (built last, copy active): the same seven counts, **8 259, 0 failure**. Logs `suite/part?.Release.txt`, `suite/part?.Debug.txt`.
The suites rewrote the four `docs/hero-trace-389-*.txt` with CR line ends: `git diff --ignore-cr-at-eol --quiet -- docs/` true, restored by `git checkout`, never indexed.
`python -B tools/dll-structure/check_names.py --rules`: 0 finding, 1 warning (the old `TextBoxGpu.cs` one).

## Moved tests
None: no existing test changed (the five tests of the predicted list of T0 (f) move at T2, when the cape is wired).

## Deviations from the plan
- The sound 3 is played through `ScriptHost.SoundPlayer`, as the other starts. The loop takes the entities and the stored count as arguments (`TargetQuery.StoredCount` in the production overload), so the unit tests need no world.
- The loop skips `ReferenceEquals(entity, hero)` in addition to the slot test (a hero whose slot is not 0 in a bare list); the slot test alone is the binary's.
