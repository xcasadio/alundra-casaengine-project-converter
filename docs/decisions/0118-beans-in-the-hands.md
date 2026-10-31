# ADR-0118: The beans in the hands are `BeansAi`, a bomb-like pair of native handlers with no limit, no fuse and no timer

- **Status**: Accepted
- **Date**: 2026-10-31
- **Source**: this chantier: `docs/plan-e20-heros.md`, section 1.30.4a (E20.h3c), decisions D-H3C-1 to D-H3C-6, D-E20-88, D-E20-90 (2); results in `docs/plan-e20-annexe/e20-h3c/` (T0 to T3); ADR-0100 and ADR-0103 (the bomb, whose model is followed)

## Context

- In ALUN_CD.EXE (France) the item `0x1F` starts at `0x80034224`: refused with the sound 3 when the hero already holds something, stands on the slope 4 (deep water) or has an item in use; otherwise a sprite of the global page, index 1, is born at the hero and put in the hands. There is no ceiling on the number of beans, nothing reads the magic points or the inventory, and no timer ends the carry. The driver is `0x80035204`, the cancellation `0x80034ACC` (it tests `+0x24`, where the decompilation tests `+0x20`), the tick of the bean is C73 (`0x8007BB30`) and its deactivation E21 (`0x8007F7CC`), which wakes a magic pot (sprite type `0x199`) the bean rests on.
- Until now the Circle with the beans did nothing: the three entries of `PlayerManager` answered with the named stubs.
- T0 measured (P4) that `ResyncControllerFromFlags` changes nothing for the beans: gravity and fall speed are already 0 at the spawn and the walkability mask reads only the classes A and B, which neither C73 nor E21 touches.

## Decision

- `Alundra/Ai/Items/BeansAi.cs` holds `Start`, `Drive`, `Cancel`, C73 (`Tick`), E21 (`Deactivate`), `Keys` ((C, 73) and (E, 21)), `SpriteTypes` {1}, the pot's type constant and `Register`, on the model of `BombAi` and without its limit, fuse, spark, bounce or draw.
- The birth is the bomb's (`SpawnEntityBySpriteIndex`, the bean does not play its birth tick, `PutInHands`, the sub-pixel kept). The cancellation tests `+0x24`, as the binary does, and puts the effect 8 one raw unit above the bean (ADR-0026).
- E21 compares the support with the logic entity of the pot, as `WaterDropAi` does; after waking the pot it goes on to the path of E12 (both destructions can happen).
- `PlayerManager` gains three `0x1F` branches, `BeansAi.Register` joins `NativeSpriteRegistry.CreateForProduction` (+2 keys, seven registry pins follow by derivation), and the preset `haricots-m144` is added to `TestSaves`.
- `ResyncControllerFromFlags` is kept in C73 and E21 (as the other native handlers do) although its omission is equivalent for the beans; no test is written for it.
- The pot's own programs (A20, C74) are not part of this slice (E20.h3d).

## Consequences

- The Start menu stays closed while the beans are held, with no timer, through the existing refusal on `ItemInUse`.
- Proof of removal by real mutants: removing the three branches fails exactly 3 tests; removing the enrolment fails exactly 9. T3 applied 19 further real mutants of `BeansAi`, all killed by the tests the plan names, plus the one equivalent mutant above (`docs/plan-e20-annexe/e20-h3c/t3/`).
- Recorded assumption: the death branch of the hero (E18, not ported) is taken to release the bean as the wound does; the key shows the same state, the binary of that branch was not read.
