# E20.h3e1 T0b - the smoke and the predictions of the probes of the DLL (written before the first run of any probe, never amended)

Written at the starting HEAD `917ba798f7412146cbd6fca760cf31e39861f983` with the T0a commit `874a7349` below it. No probe and no smoke of the DLL on the map 10 had been written or run when this file was written. The bench is throwaway: a test class of `Alundra.Tests/Arcs/` built on `ArcRun` (the arrival at a pixel of
the real map 10 `Overworld 2,1-10`, the real hero controller, the native handlers on - the default of `EventProgramRunner`), run with the real production registry; it is filed as `probes/H3e1T0ProbeTests.cs.txt` and never committed as code. **Which entities the probes observe**: the entities of the real map 10
(the rock record 104, `HasLogicalZ` false as every entity born by the load of a map), the bomb and the child born by the interface or by `0x8B` (the DLL's own spawn path: what the game does too, nothing is placed by the probe except the hero's arrival), the hero born by `ArcRun` (the prefab, as the arcs of the plan will have it). The one thing a probe
writes into the world is the removal of the child in P13 (said there). **When a value is read**: the states (positions, statuses, counts, flags of the sway) are read at the END of the frame, after `ArcRun.OneFrame` returned (all passes of the tick done); the opcodes are read in the order of the instruction trace, each with the NAME of the pass of
`WorldProxy.TickTraceForTests` that was running when it executed ("pad", "box", "mapEvents", "inventory", "lists", "movePlayer", "programs", "pending", "counters", "clock", "physics", "activeEffects", "hit"); the tick t is the t-th frame after the construction (`Frame` = t after the t-th `OneFrame`).

## Smoke (e) - nothing of the table is read

Prediction: `new ArcRun` on the map 10 with an arrival at (156, 440) facing east, the flags G215 and G712 in the spec, builds without an exception; `IScriptHost.ItemTables` is not null; twelve frames with no pad run without an exception, the hero stays at (156, 440) on the ground (z 0), `Entities` holds the rock record 104 and
the 14 other records born at the load. It records the number of entities and the sprite types of the records only.

## P1 - the gift at the tick 1, before the passes

Read of the code: `HandleMapTriggerCommand` has no case for the item `0x23`; the default branch counts the item, calls `PlayerManager.AddOneItemIfUnlocked`, answers `before < after`. The map-events pass runs first in each tick (`RunMapEventsPass` before `RunEntityBlock`).
Prediction (bag empty, G215 + G712, hero still, 12 ticks): the instruction `0x82` of the slot B at the pc 995 (B[8]) is traced once, at the tick 1, during the pass "mapEvents"; never at the ticks 2 to 12; the count of the item `0x23` is 0 before the tick 1, 1 at the end of the tick 1 and of every following tick; the item of the Circle
(`PlayerStats.ItemId`) stays 0 (the bomb is not equipped); no sound other than the silence is requested by the world on any tick 1 to 12; the dialogue box is never open. Second line (the bomb already given and on the Circle, the same flags): `0x82` at the tick 1 as above; the count stays 1; the Circle item stays 35; no sound; no box.
(A "reloaded" bag is this second line: `ArcRun` resets the whole state at each construction, so a second construction has an empty bag again.)

## P2 - G714 alone does not give

Prediction: with G714 raised and G215, G712 down (12 ticks): no instruction of B[8] at the pc 995 ever; the count of `0x23` stays 0 on every tick. The same for the three other lines of (g2) (G215 alone, G712 alone, G215 + G712 + G714, no flag): no `0x82` at the pc 995 on the ticks 1 to 12, count 0.

## P4 - the block 104 falls on the rock and stays on it

Prediction: the entity of the record 104 exists at the end of the construction; with the hero still and no bomb, its `PosZ` is 160,00 px at the ticks 1 and 2, then falls with the law of the oracle (159,50 / 158,50 / 157,00 ... at the ticks 3 / 4 / 5) and **is 64,00 px at the end of the tick 22**, 65,00 at the tick 21, and stays at 64,00 on every tick from 22 to 100: it does not go through the
rock (the cells (9..11, 27), height 4 = 64 px). Its program runs `0x2B, 0x62, 0x95, 0x4B` on each tick from the tick 3 (the pc 6413 from the tick 2).

## P5 and P16 - the camera sway of the rock

Read of the code: `0x8E` calls `CameraSway.Instance.Start(speedX, speedY, limitX, limitY)`, `0x8F` calls `Stop()`; the singleton is shared and the world's tick steps it. Prediction (the (r2a) geometry: east 156, Left held 60-99): `CameraSway.Instance.Flag` is 0 on every tick up to the tick before the traced `0x8E`, 1 at the end of the ticks vu to vu + 24 (25 ticks), 0 at the end of
the tick of the traced `0x8F` (vu + 25) and after; at the `0x8E` the parameters are speedX 12, speedY 12, limitX 6, limitY 2. At the end of a long run (tick 396) `Flag`, `LimitX/Y`, `SpeedX/Y` and `OffsetX/Y` are 0 (the first `Step` with the flag at 0 clears them); `ReachX` and `ReachY` may be non zero (the binary keeps them): the test that starts the sway sets
the nine fields to 0 at its start and at its end (a probe sets them to 0 before and after and reads them before the run: they are 0 after `new ArcRun`, whose map load calls `OnMapLoad`, for `Flag`; the other eight are whatever the previous test left, which is why the test zeroes them).

## P6 - the child has the block as its parent

Prediction: at the end of the tick of `0x8B` (vu + 25), the child (the entity of sprite type 100... the one entity whose `ParentEntity` is the block's `LogicContextEntity`) exists in the status 1 at (252, 440, z 64); `EntitySearchService.GetMatchingEntitiesBySearchType(block, 137, entities, hero)` returns exactly that entity; the child's `ParentEntity` is the block's
`LogicContextEntity` (reference equality). At vu + 26 (`0x5B` and `0x5E`) the same search still returns it.

## P7 - the order of the tick, and the tick of "vu"

Prediction: the tick 1 after `ArcArrival` is the oracle's frame 1: the gift's `0x82` runs during the pass "mapEvents" of the tick 1, before any pass of the entities of that tick ("programs"/entity block: the block's `0x2B` first appears at the tick 3). The rock's `0x95` is evaluated in the entity block of each tick, after the map events, and sees the box the
hit pass of the PREVIOUS tick stored: "vu" (the tick of the traced `0x8E`) is the tick that follows the first tick END where the stored box of the bomb (the attack quartet 4) overlaps the rectangle (216, 416, 0, 72 x 48 px, the mask `0x808`). Checked on the (r2a) geometry: first end-of-tick overlap tick + 1 = the tick of `0x8E`.

## P8 - the cells of the rock

Prediction: in the field of the DLL the cells (9, 27), (10, 27), (11, 27) have the height byte 4, the walkability byte `0x01` and the ground-property byte `0x10` (the word `0x1001` of the critic's 3.1), and the cells (8, 27) and (12, 27) do not have this word.

## P9 - the pickup of the DLL follows the rule of the critic's C2

Read of the code: `PickupAi.Overlaps` uses `ModdedPos*` (the end of the previous tick) of the object and of the hero, the sizes `Width`, `Height`, `Depth`, `distance >= 0 ? distance < heroSize + 1 : -distance < objectSize + 1`. Prediction, on the geometries (r3a) (south 492, no walk), (r3b) (east 156, walk away, back) and (r2a) (no pickup): the tick where the money rises is the first tick i at which
the child existed in the status 2 at the end of the tick i - 1 and its box (x - 6, y - 4, z; 12 x 8 x 8), taken at the end of the tick i - 1, overlaps the hero's box (x - 10, y - 7, z; 21 x 15 x 32) taken at the end of the tick i - 1, with the strict inequalities -16 < Cx - Hx < 17, -11 < Cy - Hy < 12, -8 < Cz - Hz < 32 (all positions the DLL's own at the end of the tick i - 1, computed by the probe); the
money rises by 5; in (r2a) the money never rises.

## P13 - the code 137 without a match

Prediction (the (r2a) geometry; at the beginning of the tick that follows the traced `0x5E`, the probe flags the child `FlagToDestroy` and recycles it, then plays on): `0x8D` is traced at every tick from that tick to the tick 396 at the same pc and never "passes" (no `0x59` after it, the program never reaches its end), exactly as the oracle's `dep_east_156.tsv` after an in-flight pickup (pc 6456 to the end of the key);
the money stays 0. Second line (the (r4d) shape: the (r2a) run to the tick 396, then the reference pad again from the tick 1 with Alundra where she stands, a second bomb): after the `0x59` the program stays at the same last pc (the `0xFF` after `0x59`) on every tick, the traced opcodes of the rock's program are empty, no new child, no `0x8E`, the money 0.

## P15 - the item tables

Prediction: `((IScriptHost)arc.Proxy).ItemTables` is not null on the map 10 as built by `ArcRun` (as in `ArcInventoryHelpersTests`, which reads it without a null).

## P19 - who overlaps the rectangle

Read of the code: `AnyAttackerInRectangle` scans the hero first, then every spawned entity; `Matches` tests the status, `BlockedByEntity`, `Flags & mask`, the frame box and the attribute, then the nibble, then the three overlaps. Prediction: at EVERY evaluation of the rock's `0x95` (the traced instruction), in every scenario of T1 (the east departures 150, 156, 163, 176, 198 with and without the walks, the south 492, (r4a) the sword, the (r4d) second throw, the reload),
the entities that pass all filters but the nibble comparison and overlap the rectangle by their stored box are: the bomb (quartet 4) at the ticks where it overlaps, the sword of Alundra (quartet 1) at the 21 ticks 4 to 24 of (r4a) (the stored box on the lines of `sword_north_252_480.txt`), and no other entity - not the hero when he is hurt, not the child, not the block, not the hero running or jumping, not an explosion box of another entity.
Where the bomb's quartet is read: 4 on every evaluation where it appears.

## P20 - the reload

Prediction: after the (r2a)-style phase 1 (to the tick 396, no gain) the second `new ArcRun` of the same spec (the flags, the bomb given and on the Circle, the arrival (156, 440) facing east) is the reload of the oracle's `m10_reload.py`: record 104 recreated and its program at the pc 0 (the block's first traced instruction as in a fresh run, the pc 6413 at the tick 2 and `0x2B, 0x62, 0x95, 0x4B` from the tick 3); the map events reinitialised
(the gift's `0x82` runs again at the tick 1 only if the bag is empty - the bomb is given, so none); the flags kept (G215 and G712 up); Alundra at (156, 440) facing east. At the first tick of the second run: no box open (`DialogueDirector.IsOpen` false), `GameState.PlayerControlFlags` 0, the entities not stopped (the block's program runs at the tick 3, Alundra answers the pad of the tick 1: x grows); the phase 1 having no gain, nothing is left over from it. The whole second run
has the instruction trace of a fresh run of the same pad, tick for tick (same ticks of the `0x95` loop, same `vu`).
