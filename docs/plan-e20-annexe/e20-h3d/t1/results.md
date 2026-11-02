# E20.h3d T1 - results: phase A, tests first, then `MagicPotAi`; no production caller

Starting HEAD `bcfec475` (branch `chantier/theme2-attaques-objets`, 2026-11-02). Plan: `docs/plan-e20-heros.md` section 1.30.4b, revisions 1.2 to 1.4, T1, D-H3D-1 to D-H3D-3 and D-H3D-5; T0 bis in `../t0bis/`. Two commits: the tests with a compiling skeleton of `MagicPotAi` (`acb0ce71`), then the body (this commit).

## 0. Verdict

(v1) to (v3) and (w1) to (w6) are written; all 44 new cases are green on the body and 35 of the 57 cases run are red on the skeleton (the 13 others of the 57 are the `BeansTests.B1_Start*` cases that share the filter; 22 green before = 13 of them + 9 of the new ones, listed in 1). The Release suite is 9 796 tests (9 752 + 44), 0 failure, in eight partitions. Nothing in production calls `MagicPotAi`: `NativeSpriteRegistry.CreateForProduction` is untouched, the seven pins did not move. No stop.

## 1. Red before (against the skeleton: `Register` registers nothing, `Load` and `Tick` do nothing)

`red-before.tsv` (outcome, test name; 35 Failed, 22 Passed over 57 cases). The 9 new cases that pass on the skeleton, each by what it guards and not by what it proves:
- `MagicPotAiVectorTests.V1_TheVectorFiles_AreTheOnesT0Pinned_...` and `V1_C74_TheNewVectors_ReachWhatTheTwentyFiveDoNot`: the vector files (SHA-256) and what the 4 + 50 vectors cover, no call of the pot.
- `MagicPotAiTests.TheAnimation4_HoldsWhileTheHeroIsOnThePot`, `TheRest_..._(animation: 2, restPx: 16, zPx: 16, expectedForce: 0)`, `V2_TheAnimation1_WritesNothingButTheSpark_...`, `TheAnimationsOutsideTheTable_DoNothing_...`, `V3_C74_NeverTouchesTheMarker_...` (marked False and True): cases of "C74 does nothing" that a body which acts where it must not turns red (T3 mutants: C74 at the animation 0, the marker touched).
- `MagicPotWorldTests.W4_TheDormantPot_...`: a dormant pot is an inert block of 16 px; the skeleton leaves it inert. The plan lists (w4) red before; it cannot be, a pot that does nothing is the dormant pot. It guards the animation 0 (a C74 that acts there moves the pot, the apex is no longer 43.5). Declared deviation.

## 2. After the body: 44 of 44 green

`tests.txt` (the 44 cases). By file (`Alundra.Tests/Ai/Props/`):
- `MagicPotAiVectorTests` (8 cases): the pins of the two vector files; **A20 against its 25 vectors** (the rest word, the marker, nothing else written); **C74 against its 25 vectors** (every animation of the table 0 to 6 and 0xFFFFFFFF, the support the pot at 3 and 4, the single spark); the **four new vectors** one case each (the animation 1 with `+0x1C` = 4, the animation 2 with the support the pot, the animation 4 with the hero gone and `H.ForceZ` zero, then negative); what they cover that the 50 do not. Every word the real code wrote is compared, every other word is compared with what was laid out (sentinels); the Z is laid out one raw unit lower than the vector's and the spark's Z compared as the journal's (ADR-0026). The multipliers of the spark (`0x30001`, `0x20001`) are checked by the extra vector `v1` (generator `0x12345678` to `0x24D2C78A`, forces 43 029 and -46 683, recomputed here), not copied from the bomb on trust.
- `MagicPotAiTests` (30 cases, theory rows counted): (v2) the spark only at the animation 1 on the counters 0, 4, 8, 12, 16 and never otherwise, two draws exactly when it is made; position, effect 14, the Z one above the pot's, the three forces for three seeds; not obtained (128 slots busy, or no stage): no draw; (v3) A20 raises the marker and writes the rest word, nothing else (three Z); C74 never touches the marker; the hand cases (the signed 32-bit gap, halves with the sign kept, the support compared to the logic entity, nobody / another entity / no hero, the sign of `H.ForceZ`, the animations outside the table).
- `MagicPotWorldTests` (5 cases) on the bench of the beans at the level 0 (`MagicPotRun.Synthetic`), keys read from `docs/plan-e20-annexe/e20-h3e/h3e0b/keys/h3d/` (the seeded copy, not `e20-h3d/keys/`): (w1) `beans_pot_replay` (animation 1 from the tick 64, the effect 14 at 65, 69, 73, 77, 81, 85, the sound 31 at 64, the animation 2 at 86); (w2) `walk_a`, ticks 95 to 260, every column (hero animation asked, x, y, z, `ForceZ`, ground flag, support is the pot's logic entity, pot animation asked, z, `ForceZ`) and the sounds 31 and 86 tick by tick, then the milestones of the plan (landing 117 at z 16, support 118, animation 3 at 119, 4 at 147, 5 at 177, apex 99 at 194, landing 213); (w3) `walk_early135` (apex 35.5, no great jump); (w4) `walk_nowake` (apex 43.5, the pot never moves); (w5) the sinking in 24 ticks of -0x8000 to -12 px, the hold, the return by halves `ForceZ = (rest - Z) >> 1` and `Z += ForceZ` from the tick 178 to 213.
- `MagicPotMap144Tests` (1 case): **(w6)** the real map 144 from the cell of the preset, the pot the record 42 born by the load. Asserted before the first frame: no frame run, the pot not marked, not `JoinsBirthTick`, `PosZ` 16 px. Then the 240 ticks against `../keys/m144_full_hold25.txt`, the pad written out and asserted equal to the key's `hold` column, every column that T0 bis proved equal (the sounds and effects are not among them), no tolerance but the ADR-0026 raw unit; afterwards the pot is marked and its rest word is 16 px. The test never writes the marker.

Printing: the oracle prints `'%.4f'` of an exact 16.16 value, rounded half to even with the sign kept; `MagicPotKeyRow.Print` does the same with a `decimal`, so the three ties of T0 bis (15.90625 at the ticks 179, 183, 185) are equal without a tolerance: the only slack is the raw unit of the Z (`PrintZ` prints the DLL's word plus one).

Helpers (not tests): `MagicPotRun.cs` (the two benches and the wiring of `MagicPotAi` on the registry of the run only when it does not hold it yet, so that the phase B does not turn the worlds red), `MagicPotKeyRow.cs` (reader and comparison), `MagicPotVector.cs` (layout of a vector), no shared helper of an existing test is edited.

## 3. The suite

Release (`-p:CustomAfterMicrosoftCommonTargets=.../skipcopy.targets`, clean rebuild before, `--blame-hang-timeout 60s`, foreground, partitions as `../t0bis/suite/part.sh`, `suite/part.sh` here): 643, 332, 1 064, 119, 1 923, 923, 2 329, 2 463 = **9 796 tests, 0 failure, 0 skipped** (`suite/Release.summary`, the logs `suite/part*.Release.txt`); the previous 9 752 plus the 44. Only the partition 3b grows (75 to 119): `Ai.Props.` is in it. Debug: built after the Release suites (the DLL is deposited), and run on the new cases, the registry pins and the beans tests (153 tests, 0 failure); the full Debug suite is T2's. The suites rewrote the four `docs/hero-trace-389-*.txt` with CR line ends (`git diff --ignore-cr-at-eol --quiet -- docs/` true), restored by `git checkout`, never indexed. `python -B tools/dll-structure/check_names.py --rules`: 0 finding.

## 4. Existing tests that moved

None of the existing tests changes its behaviour; the predicted list of the plan for the phase A is empty (no production caller). The lot of O-H3E0B-1 (comments and one name, in the commit of the tests, not counted as moved tests):
- `BeansAi.Start` summary (`Alundra/Ai/Items/BeansAi.cs`): the bean takes part in the tick of its birth since ADR-0121.
- `BeansTests.B1_Start_..._AndTheBeanDoesNotPlayItsBirthTick` renamed `..._AndTheStartItselfRaisesNoBirthTickMarker`; the assertion `Assert.False(bean.JoinsBirthTick)` is kept (no assertion added or moved) with a comment saying it pins nothing of production: the hand bench's interface does not raise the marker.
- `ThrownObjectContactArcTests` doc of C2: 395, not 396; `BombHandsWorldTests` comment of W2: the key's last bomb leaves at 317, not 316; `WaterTome1Ai` class summary: the entries `0x2E` are h4f2's and done.

## 5. Deviations and notes

- (w4) is green before the body (1). It is a guard of the animation 0, not a red-before test.
- After the first green run one expectation of W2 was corrected in the code commit: the sounds of the pot's sheet are 31 at 64 (the awakening, which I had left out), 31 at 119, 86 at 177, 31 at 215 (I had written 31, 86, 31). The key comparison of the same test was green and unchanged.
- A light check, not T3: with the line `pot.HasLogicalZ = true;` of A20 commented out, (w6) and the A20 cases of (v1) and (v3) are red (5 cases) and nothing else; restored (`git diff` empty), clean rebuild before the suites.
- The marker is raised in A20, which runs at the head of the pot's first tick (T0 bis section 6): (w6) asserts the pot unmarked before the first frame and marked after the run, and (p3) of T2 must read the marker after a frame.
- `BeansAi.PotSpriteType` now reads `MagicPotAi.SpriteType` (D-H3D-1); `BeansTests` still pins 0x199.
- The synthetic worlds put `MagicPotAi` on the registry of the run through `MagicPotRun.Wire`; the real map (w6) too, because the production enrolment is the phase B.
