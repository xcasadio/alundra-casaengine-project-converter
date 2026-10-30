# E20.h1 T2 (phase B) - results

Starting HEAD `3b6ee656` (T1), branch `chantier/theme2-attaques-objets`. Plan: `docs/plan-e20-heros.md` section 1.30.5 (revision 6, READY), T2. Code commit: `f2a8dcb7`; this file and the annex are the second commit.

## 1. What was done

- `Alundra/Hero/PlayerManager.cs` (`StartItem`): five entries `0x24` (herb), `0x25` (large potion), `0x26` (extract), `0x27` (brew), `0x29` (small potion) added to the chain of the table, each the start of `InstantItems`; five private constants. No other entry touched (the bomb and the tomes keep their own; the driver and the cancellation chains are untouched: an instant item is never in use). `Alundra/SaveGames/TestSaves.cs`: the preset `heal-m14` (Q-H1-1 answered A): map 14, tile (31, 43, 1), the weapon loadout plus the brew (item 39), the herb on the Circle, life 3 of 10, magic 1 of 4.
- Tests (mirror folder, ADR-0080): `InstantItemsProductionTests` (P1 to P5, one key each through the table, no seam; P7: the five entries journal no stub and leave nothing in use, 11 entries of the other slices, 4 holes in production), `InstantItemsOracleTests` (o1: the five W9 traces), `TestSavesTests` (the Fact renamed `TheThirtySixPresets_...`, `AllPresetNames` gains `heal-m14`, one new Fact on the preset), `InstantItemsWorldTests.AssertReplayed(name, production)` extracted so the p-tests reuse the T1 comparison.
- T0 (i) census (`t0/census.md`) confirmed at the starting HEAD: 6 entries wired by other slices (`0x23`, `0x2B`, `0x2C`, `0x2F`, `0x30`, `0x31`), 5 silent stubs that stay (`0x1F`, `0x20`, `0x2D`, `0x2E`, `0x32`); p7 is written against it.

## 2. Red before, green after

On the code of T1 (`PlayerManager.cs` and `TestSaves.cs` at HEAD, the new tests added): 21 red (`red-before.names.txt`): P1 to P5, the five P7 entries, the five o1 traces, and the preset family (`ABuiltPreset_IsAcceptedByTheRealRules`, `TwoConstructions_AreEqual_ByteForByte`, `TheSlotOfAPreset_...` on `heal-m14`, the new `TheHealPreset_...`, `TheThirtySixPresets_AreListed_...`, `TheOtherPresets_LeaveTheDeathCounterAtZero`). After: 0 red. (o1) before: the DLL plays no sound at the tick 10 (silent stub); after: the sound 3 at the tick 10 and nothing else, all five traces equal to the oracle row by row, as predicted in `t0/predictions.md` (h): five refusals. (p6): the preset builds, is accepted by the real rules and byte-identical on two constructions; its pins (map, tile, no flag, counters 73/75/77/79/83 = 9/1/1/1/1, life 3/10, magic 1/4, weapon 1, item 36) hold.

## 3. Suite

Release (neutralised copy), seven disjoint partitions (`suite/part.sh`), `--blame-hang-timeout 60s`: 635 + 332 + 598 + 1 331 + 728 + 2 274 + 2 235 = **8 133 tests, 0 failure** (8 099 at the starting HEAD + 34: 5 P + 5 P7 + 11 P7 + 4 P7 holes + 5 o1 + 4 preset). Debug, last: the same seven partitions, **8 133, 0 failure** (`suite/release.summary`, `suite/debug.summary`). `cmp` of `Alundra/bin/Debug/net9.0-windows/Alundra.dll` and `.pdb` against `alundra-project/`: identical. `check_names.py --rules`: 0 finding (the one warning is old). The four `docs/hero-trace-389-*.txt` were rewritten with CR line ends by the suites: `git diff --ignore-cr-at-eol --quiet -- docs/` clean, restored by `git checkout`, never indexed. Moteur, convertisseur, donnees: no diff.

## 4. Removal proof (real mutations by script, `removal/mutate.py`, file restored by `git checkout`, `git diff` empty after each; failed sets in `removal/out/*.failed.txt`)

Run set: the T0 filter of the existing e0c tests (`t0/removal/mut-filter.txt`) plus `InstantItems*`, `HeroItemUseTests`, `TestSavesTests`, `HeroSwimTests`, `TomeOracleTests` (1 058 tests, Release).

| Mutation | Red | Exactly what the plan names |
|---|---|---|
| the five entries back to their stubs (`stubs`) | 15 | P1 to P5, the five P7 entries, the five o1; (v), (r), (e), (g), the world keys and the preset green |
| `UseItem` removed from the start of X (`useitem-24/25/26/27/29`) | 17 / 7 / 7 / 8 / 11 | (v2) of X, (r-X+), (r-ordre-X), the world keys of X with a drink (the pool keys included), the P of X; (r-X-), (r-nu), (r-hud), the refusal keys and the other objects green |
| the success `PlaySfx` removed from X (`sfx-24/25/26/27/29`) | 17 / 7 / 7 / 8 / 11 | the same sets as `useitem-X`, file for file (`cmp`) |
| the body H no longer queues its effects (`noemit-Herb/LargePotion/SmallPotion/LargeCrystal/Brew/LargeHeart`) | 21 / 13 / 17 / 10 / 14 / 3 | (v1) of H, (v2) of its starts, (e1) of H and the pair test of the refusal, (e2) when the object has one, (g1) for the sparks (small potion, brew), the world keys with an effect obtained, P of the object, and the e0c tests that observe the effects: `ItemEffectsTests` (3 to 4 each), `HeroHealsTests.WithoutAnEffectStage_...` (large potion), `PickupAiPlacedTests.P6_...` (small potion); (r), (r-ordre), the refusal keys and the `*_pool_full` keys green |

## 5. Deviations from the plan (flagged)

1. **The refusal needed no world** (code, `InstantItems.Drink`): the T1 code returned 1 with no sound for a host that is no `IEntityWorldContext`; the oracle bench of (o1) is such a host, so the five traces got no sound 3. The test of the refusal now comes before the world check (the sound 3 needs only the hero and the state); a host with no world still creates and consumes nothing on a successful test. No T1 test pinned the old order.
2. **Tests of T1 adjusted for the removal proof**: `RHud_`, `E2_` and `G1X_` used the sound as their "it drank" guard, so removing the success `PlaySfx` reddened them, against the plan ("(r-hud) ... verts"). They now guard "it drank" by the life or the magic that moved (`AssertDrank`); the `sfx` sets then equal the `useitem` sets, as the plan says. The first `sfx` runs (4 extra red each) are not kept.
3. **Predicted list**: `TheOtherPresets_LeaveTheDeathCounterAtZero` iterates `AllPresetNames`, so it is red before the preset like the three theories of T0 (e); it was not named in the list but follows the same mechanism. The Fact `TheThirtyFivePresets_AreListed_...` is renamed `TheThirtySixPresets_...`. No other existing test moved.
4. `useitem-X` and `noemit-H` ran before the `AssertDrank` change; neither set contains a test it touches (those tests only asserted the sound), so they were not repeated; the full suite ran after it.
5. The code commit `f2a8dcb7` precedes the final form of `InstantItemsTests.cs` (deviation 2); that file is in this second commit.
