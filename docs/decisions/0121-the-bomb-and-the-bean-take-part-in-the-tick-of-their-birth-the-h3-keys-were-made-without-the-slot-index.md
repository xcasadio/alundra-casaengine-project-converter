# ADR-0121: The bomb and the bean take part in the tick of their birth; the keys of h3 were made on a bench without the slot index

- **Status**: Accepted
- **Date**: 2026-11-01
- **Source**: this chantier: `docs/plan-e20-heros.md`, section 1.30.4b2 (E20.h3e0b), decisions D-H3E0B-1 to D-H3E0B-6, D-E20-106, O-H-4, R-EL-1; measures in `docs/plan-e20-annexe/e20-h3e/h3e0b/` (`disc/`, `keys/`, `t0/`, `t1/`, `t2/`); ADR-0065 (kept whole)

## Context

- In ALUN_CD.EXE (France) the map load `0x8003B24C` writes the slot index `+0 = i` at `0x8003B2BC`. The start of an object (`0x80039D04`, reached by the bomb through `0x800345DC`, `0x80039F58`, `0x8003A014`) raises the word `0x80134360` to `[slot + 0]` (`0x80039D24-0x80039D3C`). The pass `0x800386D0` runs `MovePlayer`, then walks the slots from 1 to that word, read again at every turn (`0x800388A0`), and turns the status 1 into 2 there (`0x80038754-0x80038760`). An entity born in `MovePlayer` therefore takes part in the tick of its birth, in a new slot as in a reused one (`disc/disasm.txt`).
- The oracle bench of h3 (`spellworld.make`) does not write `+0 = i`. O-H-4 said so on 2026-10-18 and asked for the keys of h3a and h3b to be remade; nobody did. On that bench a bomb or a bean born in a new slot sits above the word and does not take part in its birth tick (status 1 at the tick 4, the fuse one tick longer).
- `BombAi` and `BeansAi` copied that artefact with `JoinsBirthTick = false`. T1 of E20.h3e1 stopped on it: K = 246 in the DLL, 245 in the key, once the key was read in the slot-reuse phase (`disc/r4d_slots_unseeded.txt`, `r4d_slots_seeded.txt`).
- On the seeded bench (`+0 = i` and `+0x48 = -1` on the slots 1 to 63, as `e20-h1/disc/oracle/keys_h1.py`), every column of every key of the rock of the map 10 is identical to the old key on the time axis of K; the only difference before K is the bomb's status at the tick 4 (`disc/cmp_k.txt`). The DLL without the two lines equals the seeded keys (`disc/cmp_dll_seeded_keys.txt`, reproduced in `t2/`).

## Decision

- D-H3E0B-1: `bomb.JoinsBirthTick = false` (`BombAi`) and `bean.JoinsBirthTick = false` (`BeansAi`) are removed; the marker of the interface stays true. ADR-0065 holds for the bomb and the bean too.
- D-H3E0B-2/3: the seeded bench is the reference of the h3 keys; the remade keys are in `docs/plan-e20-annexe/e20-h3e/h3e0b/keys/` (`m10`, `m10-reload`, `m14`, `h3a`, `h3b`, `h3c`, `h3d`). The old keys stay as history; the existing annexes are not edited.
- D-H3E0B-4/6: the 21 tests that pinned the artefact are rewritten from the seeded keys. The Circle of W8 follows the wound (one tick after it): 261, not 262.
- Every difference between a seeded key and its old twin falls in one of four classes: the birth (N), the fuse (M), the absolute pad (A), the draws (T); one outside them is a stop (`t0/diff.md`, zero outside).

## Consequences

- The fuse of a bomb ends one tick sooner in the game (K = 245); the throw and the landing do not move. Nothing is visible to the eye.
- The ticks after K written in ADR-0100, ADR-0103, ADR-0118 and ADR-0120 come from the bench without the slot index and are one tick late; no ADR is replaced, the seeded keys are the reference from now on.
- E20.h3e1, E20.h3e2 and E20.h3d read their keys from `h3e0b/keys/`. The equality of the phase 2 of (r5) with `dep_east_156`/`dep_wb_east_156`, true on the old bench, no longer holds: the two keys do not have the same return.
- `vec95.py` and `c_vec95.py` still empty slots without a world tick; they are out of the slice.
