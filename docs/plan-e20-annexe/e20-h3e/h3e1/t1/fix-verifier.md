# E20.h3e1 T1, fixes after the fresh verification

F1 (P2): M1 gave 9 reds, (r4a) included, because R4a asserted `HitOpcodes.TypeNibble(3)` (the table M1 mutates). T0a (c) predicts (r4a) green under M1.
Fix `Alundra.Tests/Arcs/BombRockMap10ArcTests.cs`: the table assertion is removed (the nibble 4 stays a literal at the other assertion, `attribute & 0xF` against 4). Commits after `de675f3b`.
Proof (Release, skipcopy, `BombRockMap10ArcTests` + `TheRockPreset_`, scripted mutations, `git diff` empty after each):
- M0: 19 green.
- M1: 8 red = H1, R2a, R2b, R2c, R3a, R3b, R4d, R5; 11 green, R4a green.
- M2: 1 red, R4a (tick 5, Result 1, 0 expected); 18 green.
(M3, M4 unchanged by the fix: the file changed only on the removed line and the sway reset.)

A1 (P3): `CameraSway.Instance.ResetForTests()` added at the start of each `Rock` and after its `Dispose`.
A2 (P4): the M4 account of T0a (c) falls at vu + 25 (K + 46 for H1) because the `Child` support looks the child up by `ParentEntity`; the red names are those predicted. Noted, no change.
