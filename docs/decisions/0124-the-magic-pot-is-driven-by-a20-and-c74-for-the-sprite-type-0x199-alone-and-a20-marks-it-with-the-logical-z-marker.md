# ADR-0124: The magic pot is driven by A20 and C74 for the sprite type 0x199 alone, and A20 marks it with the logical Z marker

- **Status**: Accepted
- **Date**: 2026-11-02
- **Source**: this chantier: `docs/plan-e20-heros.md`, section 1.30.4b (E20.h3d), decisions D-H3D-1 to D-H3D-5, D-E20-88, D-E20-90, D-E20-100, D-E20-105 (the author confirmed D-E20-100 on 2026-11-01), D-E20-106; measures in `docs/plan-e20-annexe/e20-h3d/` (`t0/`, `t0bis/`, `t1/`, `t2/`, `t3/`); ADR-0065, ADR-0121; exception to D-E0K-1 (`docs/plan-e20-heros.md`, section 1.18)

## Context

- In ALUN_CD.EXE (France) the magic pot (record 153 of the global page, sprite type `0x199`) holds two native handlers: A20 (`0x800619DC`, slot A, at the load) writes the rest word `+0x274` with the Z of the pot; C74 (`0x8007BB9C`, slot C, each tick) acts by the animation asked (`+0x88`): spark of the awakening, pull back to the rest Z by halves of the gap, push down by `0x8000` when the hero stands on it, the hold, and the great jump (`ForceZ` of the hero set to `0x98000`).
- The marker `HasLogicalZ` was raised only by `SpawnEntityBySpriteIndex` (D-E0K-1), so a pot born from the load of a map was not marked. The vertical step of the unmarked path lands a pot without gravity 4 px above the ground in one tick, and the hero loses the support for three ticks (T0, probe P2); the binary lets the pot sink by half a pixel per tick (24 ticks from 15.5 to 4.0) and keeps the support all along (T0 bis, P2 to P4, P7).
- On the real map 144, with the marker raised before the first frame, every column of the key `keys/m144_full_hold25.txt` is equal tick by tick from t1 to t240, up to the `-1` raw unit of Z of ADR-0026 (T0 bis, section 6). A20 runs at the head of the first tick of the pot, not at its construction.

## Decision

- D-H3D-1 to D-H3D-3: `MagicPotAi` (`Alundra/Ai/Props/MagicPotAi.cs`) implements A20 and C74 as the binary does; the hero's `ForceZ` is written in the pass of the programs, before the physics of the tick. The spark is made at once by the effect stage, with two draws of the generator only if the effect was obtained.
- D-H3D-4: `MagicPotAi.Register` is enrolled in `NativeSpriteRegistry.CreateForProduction`, keys (A, 20) and (C, 74), for the sprite type `0x199` and no other.
- D-H3D-5: A20 writes the rest word and, when the slot C of the pot is native (`ProgramIndexes[C] & 0x7f == 0`, so C74 drives it), raises `pot.HasLogicalZ = true`; it writes nothing else. This is an exception to D-E0K-1 (the marker raised by `SpawnEntityBySpriteIndex` only): it is not a creation by record, it is the load program of the one type `0x199`. It has the precedent of E20.g1 (D-E20-100). Nothing changes in the controller or in the shared vertical step. The six pots of the map 60 hold a native A20 and a map program in the slot C: A20 runs for them, C74 never does, and they are not marked (out of the slice; their behaviour under their scripts is not measured, the opcodes `0x6A` to `0x6C` not being ported).

## Consequences

- The pot of the map 144 sinks smoothly and the hero stays on it until the end; the great jump reaches the ledge (key of the t204 landing, z 64.0).
- The pot of the interface path and the pot of the load path are marked the same way; only (w6) of the tests proves that the marker comes from the load.
- The one-frame delay of D-E19-13 is untouched for the entities of the map; no NPC or intro behaviour moves.
- The seven pins of the registry add `MagicPotAi.Keys.Count` by derivation; removing the enrolment turns exactly those seven and the five cases of P1 to P4 red.
- E19.h2 (theme 3) may generalise the marker to every entity placed by a map; this ADR then stays the record of the pot's case.
