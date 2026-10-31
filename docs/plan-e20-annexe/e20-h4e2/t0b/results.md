# E20.h4e2 plan revision 1.3 - the contact measure (annex, no code)

Run by the main session on 2026-10-31 at the HEAD `efddc79f`, to settle the stop of T0 (`../t0/results.md` section 5). `contact.py` reads the 69 keys of `../disc/keys` and the rows of the generic test `K_all` of T0 (`all__<key>.*`, the probe `../t0/probes/H4e2T0ProbeTests.cs.txt`, not filed: 11 MB, rerun the probe with `H4E2_OUT`). Two executions, identical output (`contact.txt`).

The contact tick comes from the key alone: `tk(slot)` is the first line where, in the key, a pulled target with status 2 realises another step than `(finx, finy)` of that line, and `tc` the smallest of the key. `tcD` is the same on the DLL rows.

- `tcD` = `tc` on each of the 43 keys that have one (`tk` and `tkD` differ only on `ring8` and `ring8_ties`, after their first contact, where the paths have already parted).
- No compared column differs before `tc`, on any key.
- Class E, every column equal to the last line: 30 keys (29 compared, `topslot_bin` is not), `edge_west` and `edge_south` among them although they have a `tc`.
- Class B: 35 keys, 0 line beyond the bound of D-H4E2-11 taken from `tc`. Only six families differ from `tc` on: the target's X, Y, final force X and Y, `ForceAdjusted`, and the value of a push. The tick and the slot of each push, the generator, the touches, `+0x1CC`, `+0x1D0` and the whole tornado stay equal.
- Class R: 4 keys, `ring8` and `ring8_ties` (dec and fix), 466 and 125 lines beyond the bound. There the pushes and `+0x1D0` differ too, and the generator and the touches, from lines 110 and 137. The hero, the item, the set of entities, the whole tornado, and the target's status, flags, Z, forces, ground and `+0x1CC` stay equal on every line.

T0's `effects.csv` holds only the effects of the cancel (the bench's `NativeEffects.CreatedForTests` hook): the effect 9 of the touches was not measured here. T1 bis compares it, by line, per D-H4E2-12.

The decision is D-H4E2-12 and D-E20-102 in `docs/plan-e20-heros.md`.
