# ADR-0113: The five instant items are starts that heal through the bodies of E20.e0c on the entity with no fall back on the stats, and are never in use

- **Status**: Accepted
- **Date**: 2026-10-30
- **Source**: `docs/plan-e20-heros.md` section 1.30.5 (E20.h1, revision 6, READY; D-H1-1 to D-H1-7; answers Q-H1-1, Q-H1-2 = D-E20-50, Q-H1-3 = D-E20-78); `docs/plan-e20-annexe/e20-h1/` (`disc/`, `critic/`, `t0/` to `t3/`); ADR-0099 (the table of the starts, the seams of the use of an item); E20.e0c (`Alundra/Hero/HeroHeals.cs`)

## Context

- The items `0x24` (herb), `0x25` (large potion), `0x26` (magic extract), `0x27` (brew) and `0x29` (small potion) are started in ALUN_CD.EXE (France) by `0x80034680`, `0x800346F0`, `0x80034760`, `0x800347D4` and `0x80034870`. Each tests the life of the ENTITY (the magic for the extract, either for the brew), on a failure plays the sound 3 and nothing else, otherwise heals, plays the sound (49, 50, 48, 48, 49), drops the count by one (`UseItem`, `0x8004E5C4`) and answers 1: the item is never "in use".
- The bodies of the heals existed since E20.e0c (`HeroHeals.Herb`, `LargePotion`, `LargeCrystal`, `Brew`, `SmallPotion`, `LargeHeart`) with the effect creators of `NativeEffects.cs`; before h1 the five entries of the table of h0a were silent stubs.
- The decompilation sends the small potion to the body of the brew and indexes the rings of the large potion from the force index; the binary does not (replayed by two independent machines, 2 649 vectors; the critic's replays prevailed).

## Decision

- `Alundra/Hero/InstantItems.cs` holds the five starts, `(EntityScriptProxy, uint) -> int`, all answering 1; they call the bodies of `HeroHeals` and create no effect themselves. The five entries of `StartItem` in `PlayerManager` are these starts; no driver and no cancellation are wired (D-H1-1).
- The life is read and written on the entity, with no fall back on the stats: a hero that has not pulled its life (0 of 0) is refused (D-H1-2). The effects go through the queue of the effect stage with the position of the call and Z + 1 (D-H1-3). The HUD is never snapped (D-H1-4). Start + Select is not ported (D-H1-6, D-E20-50).
- The refusal (sound 3, nothing consumed) comes before the test for a world, so a host with no world is refused as the binary does and consumes nothing on a success.
- The preset `heal-m14` is added to the test saves (Q-H1-1).

## Consequences

- The five items work in the game; the dispatcher, the bomb and the tomes are untouched.
- T3: 78 real mutants of the C# (`docs/plan-e20-annexe/e20-h1/t3/`), applied by script and undone: 71 killed by the tests of T1/T2, 2 survived and were killed by two tests added (`RNuRefusal_...`, `ABareEntityWithNoHost_...`), 5 equivalent with a written proof.
- Deferred: the XA tracks and the other slices of the items (cape, seeds, tomes) keep their own entries.
