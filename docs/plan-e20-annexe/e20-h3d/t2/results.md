# E20.h3d T2 - results: phase B and the tests of production

Starting HEAD `db7e77fe` (branch `chantier/theme2-attaques-objets`, 2026-11-02). Plan: `docs/plan-e20-heros.md` section 1.30.4b, revisions 1.2 to 1.4, T2, D-H3D-4, D-H3D-5. Commits: the tests first (`7701641e`), then the enrolment (`c10111bf`), then this annex.

## 0. Verdict

The enrolment `MagicPotAi.Register(registry)` is in `NativeSpriteRegistry.CreateForProduction`. (p1) to (p3) and the seven pins were red before and are green after; the removal proof is exact (11 red, the seven pins and the four cases of (p1) to (p3), nothing else); the suite is **9 800 tests (9 796 + 4), 0 failure**, in Release (copy neutralised) and in Debug (last), eight disjoint partitions. No stop.

## 1. Red before (`red-before.tsv`)

Against the registry of production without the enrolment: 11 red = the seven pins (below) + `MagicPotProductionTests.P1_...` + `P2_...(upFrames: 0)` and `(upFrames: 1)` (22 awake ticks pass, 0 sparks of the effect 14 instead of 5 to 6) + `P3_...` (the pot is not marked after one frame). Green after the enrolment.

New file `Alundra.Tests/Ai/Props/MagicPotProductionTests.cs` (4 cases, no `MagicPotRun.Wire`, nothing registered by the bench):
- (p1) `P1`: (A, 20) and (C, 74) for the type 0x199 and for no type of 0 to 0x3FF else; `MagicPotAi.Keys` equals the two keys.
- (p2) `P2` (two cases): the real map 144 from the cell of the preset, the bean of h3c thrown north (the `BeansProductionTests.P4` entries), the pot woken by the production path: 22 ticks of animation 1, the sparks (effect 14) the stage receives during them number 5 to 6 (one every fourth counter), then the animation 2.
- (p3) `P3`: after the load of the map 144 by the cell of the preset, the pot (record 42) is unmarked before the first frame, marked after one frame (A20 runs at the head of the first tick, T0 bis section 6) with the rest word 16 px, and the chest of the record 43 is not marked.

## 2. The seven pins, by derivation

Each adds `+ MagicPotAi.Keys.Count` (never a literal): `NativeSpriteRegistryTests.ProductionRunner_RegistryHoldsTheHandlersOfTheBeannoid...`, `LiftableAiRegistrationTests.R1_...`, `ChargedArrowAiTests.C2_...`, `WaveSwordLifeTests.V3_...`, `BallFlamesTests.M3_...`, `WindTome1ProductionTests.P5_...` (and its `using Alundra.Ai.Props;`), `WindTome1AiTests.E1_...` (id.). **Deviation from the plan's wording (nothing else moves)**: three of them (`LiftableAiRegistrationTests.R1`, `ChargedArrowAiTests.C2`, `BallFlamesTests.M3`) hold a second sum, a registry built by calling the `Register` of each class (`Assert.Equal(sum.Count, production.Count)`, an earlier assertion than the one with the derived sum). The first run after the enrolment showed them red (expected 35, actual 37): one line `MagicPotAi.Register(sum);` was added to each (the same derivation, in the same tests). Not a new test, not a literal.

## 3. The removal proof (`removal/`)

Real mutation by script (`removal/mutate.sh apply`: the line `MagicPotAi.Register(registry);` deleted from `CreateForProduction`; `revert`: `git checkout` of the file), clean `--no-incremental` Release build, the eight partitions (`removal/part*.Release.txt`): 643, 332 (3 red), 1 064 (2 red), 123 (5 red), 1 923, 923, 2 329, 2 463 = 9 800 tests, **11 red** (`removal/failed.txt`): the seven pins, `P1`, `P2` x2, `P3`. Rien d'autre: the tests of h3c that observe a pot (`BeansProductionTests.P4`, `BeansWorldTests.W6`, `BeansTests.B5_*`), the tests of phase A (they wire the pot themselves, `MagicPotRun.Wire`), the arcs of the maps 14 and 15 and of h3e1/h3e2 stay green, as T0 bis (e) predicted. Cancelled after (`git diff` empty under `Alundra/` and `Alundra.Tests/`).

## 4. The suite (`suite/`)

Release (`-p:CustomAfterMicrosoftCommonTargets=.../skipcopy.targets`, clean rebuild, `--blame-hang-timeout 60s`, foreground, one partition per call, `suite/part.sh`): 643, 332, 1 064, 123, 1 923, 923, 2 329, 2 463 = **9 800, 0 failure, 0 skipped**; Debug (built last, the DLL deposited): the same counts, 0 failure. `suite/Summary.txt` lists them. The suites rewrote the four `docs/hero-trace-389-*.txt` with CR line ends (`git diff --ignore-cr-at-eol --quiet -- docs/` true), restored by `git checkout`, never indexed. `cmp alundra-project/Alundra.dll Alundra/bin/Debug/net9.0-windows/Alundra.dll`: equal. `python -B tools/dll-structure/check_names.py --rules`: 0 finding (the one warning, `TextBoxGpu.cs` nested `Session`, is older).

## 5. Existing tests that moved

Against T0 bis (e): exactly the seven pins (their expectations are rewritten) and no other; the arcs of the maps 14 and 15, the arcs of h3e1 and h3e2 and every test of h3c that observes a pot did not move (all green with A20 and the marker in place, 199 tests load a pot).

## 6. Deviations and notes

- The three pins with a second sum (section 2).
- A first launch of four partitions in one command passed the 10 minute limit and was moved to the background by the harness; it was left to finish, then everything was rerun from a clean build, one partition per call. The figures above are the clean runs.
- (p2) counts the sparks from the first frame of the animation 1 on; the landing effects of the bean precede it.
- The engine, the converter and the data have no diff.
