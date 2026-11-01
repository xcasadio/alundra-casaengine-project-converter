# E20.h3e2 T0 - addendum of the revision 1.3 of the plan

Written by the main session on 2026-11-01, after the fresh review of the revision 1.2. `t0a.md`, `table_b.md`, `predictions.md` and `results.md` stay as they were committed (`1862d47a`, `41898ea2`); this file prevails over them on the three points below. Two rules of E20.h3e1 were not carried over to the section 1.30.4d.

## 1. (h1) needs the cloth armour

The hero of the oracle carries the cloth armour `0x11`: without it the wound is 10 -> 9 (h3e1, the revision 1.2 of the section 1.30.4c, `../../h3e1/t0/probes/out/h1v_none.txt:16` and `h1v_cloth11.txt:16`). The probe of T0b gives only `0x23` (`probes/H3e2T0ProbeTests.cs.txt`), so it did not measure the wound: `results.md` writes "PV 10 -> 5" for the DLL without having read it, and `probes/out/drive_h1.txt:33` ends at `hp 10`, 9 + 2 capped at 10. The table's values come from the key and are not in doubt: (h1) hurt at K + 21, PV 5; the heal at K + 77, PV 7. The spec of `H1` gives `Give(0x11)`, as `H1_East176_TheBombHurtsAlundraAndStillOpensTheRock` does.

## 2. The tick of the gain is the last assertion of (s1) and (h1)

The child of the rock is a placed object (`+0x274` = 0, `KindPlaced`) with the sound 52: in the DLL its pickup opens the box "gained" in the mode 0 (`Alundra/Ai/Objects/PickupAi.cs`, `OpenMessage(world, message, OrdinaryMessageMode)`), which stops the entities until the box closes, and the oracle does not model the box (critic C3 of h3e1). So, as in `BombRockMap10ArcTests`:

- (s1) ends at K + 76, the PV 5 -> 7; the row "picked up (77, 4, 7)" of `table_b.md` is not asserted.
- (h1) ends at K + 77, the PV 5 -> 7; the row "picked up (78, 4, 7)" and the walk after K + 77 are not asserted. The pad stays held as written (ticks 320 to 326); only what is read stops. Measured: `probes/out/drive_h1.txt` ends with the hero at x = 320.91, the value of the key at the tick 322 = K + 77.

## 3. What `S1` and `H1` read (replaces their line in `t0a.md`, section (c))

The bomb at K (position), the bomb at rest, the `0x95` of C[14] (the Result 1 and the tick of `vu` in the trace), the wound of (h1) read on `Hero.Hp`, the sway word, the child born (position, `0x8B`), `0x5B`/`0x5E`/`0x8D` in the trace, the child on the ground, `Hero.Hp` 5 -> 7, the bush (12, 24) cut (the cell's walkability bit) and no object born by it. Not the pickup status, not `PlayerStats.Hp` (the table's `hp_hist` reads the entity's word `+0x14`; the heal writes `hero.Hp` in C255, after `MovePlayer`, and the stats follow only at the mirror at the end of `MovePlayer`: deduced from the code, not run), no tick after the gain. They still do not read the generator, the number of draws or the sound 31 of the cut.

The reds and the greens of N1 to N5 do not change: N4 stays red in `S1` and `H1` by the `0x95` (no opening, no `vu`, no child), and N1, N2, N3, N5 stay green there, none of them reaching what is read.
