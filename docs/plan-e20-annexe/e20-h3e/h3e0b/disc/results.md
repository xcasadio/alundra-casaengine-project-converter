# E20.h3e0b, the discovery: the keys of h3 have no slot index (2026-11-01)

Measured by the main session at the HEAD `eb171e99` of `chantier/theme2-attaques-objets`, after the stop of T1 of E20.h3e1 on (r4d). Throwaway measures: nothing here is committed code, and the tree was restored after each one. The scripts carry the absolute paths of the session's scratchpad: rerun them from a copy.

## The stop

(r4d) of h3e1: the second bomb, thrown without a reload, gives K = 246 in the DLL and K = 245 in the key. The other 17 cases of the arc were green.

## The root: O-H-4, open since 2026-10-18 and never treated

Rule R-EL-1 of the plan says the world keys of h4 were one tick off for an entity born in a new slot, because the bench zeroes the 64 slots. The h4 keys were remade. O-H-4 says the bench of h3 comes from the same bench and that the keys of h3a and h3b had to be remade with `+0 = i`. Nothing did: `e20-h3a/`, `e20-h3b/`, `e20-h3c/` and `e20-h3e/` have no such write.

Read in the binary (`disasm.txt`, `count_refs.txt`, `callers.txt`):

- the map load `0x8003B24C` (called at `0x8002E02C`) copies the template over the 64 slots and writes `+0 = i` at `0x8003B2BC`;
- `0x80039D04` raises the word `0x80134360` to `[slot + 0]` at `0x80039D24-0x80039D3C`; the start of the bomb reaches it through `0x80039F58` (`0x800345DC`, then `0x8003A014`);
- `0x800386D0` runs `MovePlayer` first, then walks the slots from 1 to `0x80134360`, read again at every turn (`0x800388A0`), and a status 1 becomes 2 there (`0x80038754-0x80038760`);
- the slot pass `0x80038634`, at the head of the tick, puts the word back to the highest live slot.

So an entity born in `MovePlayer` always takes part in the tick of its birth: in a new slot the word is raised for it, in a reused slot it is under the word anyway.

## The measures

| measure | file | result |
|---|---|---|
| the two phases of (r4d) on the bench as it is | `r4d_slots_unseeded.txt` | phase 1: the bomb in the slot 8, the word stays 7, status 1 at t4, K 246; phase 2: the slot 8 under the child of the slot 9, the word 9, status 2 at t4, K 245 |
| the same with `+0 = i` | `r4d_slots_seeded.txt` | status 2 at t4 and K 245 in both phases |
| the 27 departures of the rock on the seeded bench (`patch_seed.py`, `make.sh`, `seeded_keys/`) against `r2-m10/keys/A/` | `cmp_k.txt`, `cmp_seed.txt` | on the time axis of K, every column of every key is identical; before K the only difference is the bomb's status at t4; the three `wb_*` differ only by their return, whose pad stays on absolute ticks |
| the DLL without the two `JoinsBirthTick = false`, the probes of h3e1 T0 replayed against the seeded keys | `cmp_dll_seeded_keys.txt` | the same figure as `../../h3e0/disc/cmp_C.txt`: the bomb's status identical on every tick, every column identical up to the gain, then the known gaps (the ground flag at the child's birth O-H3E0-1, the box of the gain, the armour of (h1)) |
| the suite without the two lines | `failed.txt` | 31 red: 10 arcs of h3e1 (not committed), 4 of `ThrownObjectContactArcTests`, 6 of `BombHandsWorldTests`, 10 of `BeansWorldTests`, `BeansProductionTests.P1`; nothing else moves |

K is the tick the bomb reaches the status 3: the fuse counts from the status 2, so it ends one tick sooner; the throw and the landing do not move.

## What this changes

`BombAi.cs:205` and `BeansAi.cs:100` (`JoinsBirthTick = false`) reproduce an artefact of the bench. ADR-0065 was right for them too. Every value after K in the h3 keys, in h3e1's table (b), in the tests of h3e0 and in the tests of h3b and h3c is one tick late.

`spellworld.py` is the place to seed: `h3_game.make` and every bench of h3 go through it (`S.make`). A scenario that blanks the slots again (the reload of `r2-main/m10_reload_nopick.py`) must write them again, as the real map load does.
