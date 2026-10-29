# E20.h1 T1 (phase A) - results

Starting HEAD `c3b05780` (T0), branch `chantier/theme2-attaques-objets`. Plan: `docs/plan-e20-heros.md` section 1.30.5 (revision 6, READY), T1. Two commits: the tests on a skeleton (`996c52fc`), then the code (the commit that carries this file). Inert in production: the five entries of the table of h0a stay silent stubs (`PlayerManager.cs` is not touched); the starts are reached only by the seam `ItemStartForTests`.

## 1. What was added

- `Alundra/Hero/InstantItems.cs` (new, one file, Q-R-7): `StartHerb`, `StartLargePotion`, `StartLargeCrystal` (the extract), `StartBrew`, `StartSmallPotion`, each `(EntityScriptProxy, uint) -> int`, always 1. Order: the test (life of the ENTITY below its maximum, no fall back on the stats; the magic of the stats; either for the brew), a refusal = the sound 3 alone; else the body of `HeroHeals` (unchanged), the sound (49, 50, 48, 48, 49), `PlayerManager.UseItem(item)`. `HeroHeals.cs` and `NativeEffects.cs` not touched (T0 section 6: no body missing).
- Tests in `Alundra.Tests/Hero/` (mirror folder, ADR-0080): `InstantItemsVectorTests` (v1 x6, v2 x5, the class counts), `InstantItemsTests` (r-X+ x5, r-X- x5, r-nu, r-hud, r-ordre x5, e1 x6, e2 x2, g1 x5), `InstantItemsWorldTests` (one test per key: 36, plus the key list), and the supports `InstantItemsKey`, `InstantItemsVectors`, `InstantItemsBench` (direct calls on the real world of map 14), `InstantItemsRun` (the key bench: `HitArena`, flat field, deep-water field and boots for the two water keys). `AnnexFiles.InstantItemsAnnex` added. `python -B tools/dll-structure/check_names.py --rules`: 0 finding (the one warning is old).

## 2. Red before, green after

79 new tests. On the skeleton (starts answering 1, doing nothing) **71 are red and 8 green** (`red-on-skeleton.txt`): the 8 green are the six guards (v1) of the existing bodies of `HeroHeals` (green before and after, as the plan asks), `TheBinaryOnlyVectors_AreTheOnesOfT0_ByClass` and `TheThirtySixKeys_AreThere_...`. With the code: **79 of 79 green**, including the walk, the jump, the deep water at rest and the swim (the six keys of T0 (b)) on the real world.

Real mutations of `InstantItems.cs` (applied by script, file restored, `cmp` with the final copy equal; a sample, the 40 mutants are T3's): the `UseItem` call removed gives 45 red; the success `PlaySfx` removed 53 red; the sound of the herb 49 -> 48 gives 20 red.

## 3. The suite

Release (neutralised copy `skipcopy.targets`), seven disjoint partitions (`suite/part.sh`, as `e20-h4e1/t2/suite/part.sh`), `--blame-hang-timeout 60s`: 635 + 332 + 598 + 1 331 + 698 + 2 274 + 2 231 = **8 099 tests, 0 failure** (8 020 at the starting HEAD + 79; `suite/release.summary`). Debug, last: the same seven partitions, **8 099, 0 failure** (`suite/debug.summary`). No existing test moved (the predicted list of T0 (e) concerns the preset of Q-H1-1, which is T2). The suites rewrote the four `docs/hero-trace-389-*.txt` with CR line ends: `git diff --ignore-cr-at-eol --quiet -- docs/` true, restored by `git checkout`, never indexed. Moteur, convertisseur et donnees: no diff.

## 4. Deviations from the plan (flagged)

1. **Third binary-only class, `pool_nonprefix`** (the FINDING of T0 section 4, proposal accepted without a decision from the main session): (v1)/(v2) replay "the vectors minus the binary-only ones" with the class named; 865 vectors cannot be replayed by any member (the creation hook answers a creation after a refusal, which no reservoir does). Replayed: heals 298, 159, 163, 138, 137, 137 (herb, water 1, small potion, large potion, extract, brew); starts 72, 58, 37, 114, 56. The counts are pinned by the tests (so a drift of the classification shows) and the class counts by `TheBinaryOnlyVectors_AreTheOnesOfT0_ByClass`. The reachable pools are covered by the keys `*_pool_*` and by (e2).
2. The world tests read the effects after a game frame (one update of the reservoir applied), as P2 of T0 says; the creation values are checked by (e1) and (e2) on the stage with no tick (`RunFrame(0, ...)`).
3. The walking, jumping and swimming keys compare the same rows as the others (life, magic, count, words of the item, generator, sounds in order, effects as a set); the sound 0 ("no sound") is dropped on both sides.
4. The (v2) replay of a start whose item is outside the table (the synthetic vectors with the item 0, 48, 98 or -1) is included: the DLL start consumes the item it is given, as the binary.
