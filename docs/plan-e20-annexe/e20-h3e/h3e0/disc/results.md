# E20.h3e0 discovery - the contact position after the move, and the stop of a thrown object (annex, no code committed)

Run by the main session on 2026-10-31 at the HEAD `759dd09c`, after the stop of E20.h3e1 T0 at its probe P9 (`../../h3e1/t0/results.md`, section 2). The patches of `patch.py` were applied to the tree for the measure and undone right after (`git status` clean of them). `exp.sh` is the whole measure: patch, the probe class of h3e1 (`../../h3e1/t0/probes/H3e1T0ProbeTests.cs.txt`) added and removed, `cmp_dll_key.py`, the seven partitions of the suite in Release with the copy disabled.

## 1. The binary

`stores.txt` (`fields.py store`, every store to `+0x1D8/+0x1DC/+0x1E0` of `ALUN_CD.EXE`, 31 lines): the physics writes the fields three times over in `0x80037730` (the attempt of the move, the magnet) and at its one exit `0x80037DC0-0x80037DF4`, in the carried branch of `0x80037E34` (`0x80037ED0-0x80037EF4`), and at the head of the pass `0x800383C0-0x800383E0`. A force of zero goes to the same exit (`0x800377A0-0x800377A8`). So the programs of the tick t read the position of the end of the tick t - 1, which is the rule C2 of the critic of the oracle (36 keys of 36).

The DLL writes the head only (`WorldProxy.cs`, the block of E20.e0c), plus `FollowCarrier`, plus the creation: the programs of the tick t read the position before the physics of the tick t - 1, the end of the tick t - 2, for the hero too. E20.e0c read the head and took it for the end of the tick; `PickupAi.Overlaps` is the reader that shows it. The two readers of the field in production are `PickupAi.Overlaps` and `PillarAi.Direction`; nothing else reads it but the snapshot of the state.

## 2. The stop of the child

The rock's program runs `0x59 [137, 0]` on the tick after the child lands (`0x5E` + 27 in the keys): the animation 0, speed 0. The binary resolves the animation in `UpdateAnimation` before the physics of the same tick, so the child does not move on that tick. The DLL keys the speed of an entity that is not marked `HasLogicalZ` on `CurrentAnimationId`, which the end of the frame validates: one more step at the old speed, 3 px. It is the lag of D-E19-13 (ADR-0018), which the author kept for the NPCs. The child is born by `0x8B`: `JoinsBirthTick` true, `HasLogicalZ` false, its animation validated at the end of the frame of its birth.

## 3. The measures

Three variants of the key were considered, two were run, both with the rewrite of the contact position at the end of `TickPhysics`:

- **B**, `JoinsBirthTick` alone takes the target (`cmp_B.txt`, `suite_B.txt`, `failed_B.txt`): the money and the positions equal the keys, but the suite is 9 361 of 9 370: nine story arcs move, among them the trace of the intro (1 704 frames become 1 703): entities born by `0x2D` in the scenes are scripted NPCs, and D-E19-13 pins them. Refused.
- **C**, the same limited to the sprite types of C255, 31 to 118 but 72 (`cmp_C.txt`, `suite_C.txt`): **9 370 of 9 370 in Release, `docs/intro-trace-389.txt` unchanged**, and against the keys of the departures of h3e1:
  - the money column is identical on every departure, the tick of the gain included;
  - the columns of the hero, the bomb, the child and the sway are identical up to the tick of the gain;
  - after the gain they differ, as the plan says they must: the box "gained" of the DLL stops the entities, the oracle does not model it (critic C3);
  - (h1) differs on the wound only because the probe has no armour (10 -> 9; with the cloth armour `0x11`, 10 -> 5, `../../h3e1/t0/probes/out/h1v_cloth11.txt`);
  - one column remains: the ground flag of the child at its birth tick, 0 in the DLL and 1 in the keys, on one tick. Nothing reads it there: the next tick is the `0x5E` of the rock, and `0x8D` waits for the child to land. Left open (O-H3E0-1).

Nothing in `Alundra.Tests` was changed for these runs.
