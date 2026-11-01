# E20.h3e2 T0b - the smoke and the predictions of the probes of the DLL (written before the first run of any probe, never amended)

Written at the starting HEAD `7125f6de` with the T0a commit `1862d47a` below it. No probe and no smoke of the DLL on the map 14 had been written or run when this file was written. The bench is throwaway: a test class of `Alundra.Tests/Arcs/` built on `ArcRun` (the real map
`Overworld 3,1-14`, an arrival at a pixel, the real hero controller, the native handlers on) run with the real production registry; it is filed as `probes/H3e2T0ProbeTests.cs.txt` and never committed as code. **Which entities the probes observe**: the entities of the REAL map 14 as the load
builds them (the seven Beannoids, records 0 to 6, sprite 79; the rock record 14; the lid and the child are NOT born at the load), the hero by `ArcArrival` (the prefab), the bomb born by `IEntityWorldContext.SpawnEntityBySpriteIndex(hero, false, 2, x, y, z, 0)` (the interface: `SpawnWarpEntity`, page 0, the global sprite 2) with its fuse written by `BombAi.SetFuse`, or thrown by the real
Circle. Nothing else is placed in the world by a probe; the only writes are the fuse, the forced status 3 of the grass (the key does it too), the posed generator seed, the hero's life (the s1 start), and, in P3 only, the synthetic flat field and the removal of every entity but the hero (as `BombRun` does, said there). **When a value is read**: the states are read at the END of the frame, after
`ArcRun.OneFrame` returned; the opcodes in the order of the instruction trace with the name of the pass of `WorldProxy.TickTraceForTests`; the tick t is the t-th frame after the construction. The ticks of the table are NOT compared by the smoke; the other probes compare only the claims written below.

## Smoke (e) - nothing of the table is read

Prediction: `new ArcRun` on the map 14 with an arrival at (540, 472) on level 6 facing down, no flag in the spec, builds without an exception; `IScriptHost.ItemTables` is not null; twelve frames with no pad run without an exception; the hero stays at (540.00, 472.00) and z 96.00; the flag 1786 is down (0) before the tick 1 and at the end of each of the twelve ticks; `Entities` holds
the records 0 to 6 with the sprite type 79 and the rock record 14 (sprite 25), and holds neither the child (record 23, sprite 115) nor a lid (sprite 243) at the construction; after the twelve frames a lid (sprite 243, status Normal) is present, at (476.00, 180.00) and z 80.00. It records the number of entities, the sprite types and the records only.

## P3 - the opcode 0x95 against the points of K1 on the plateau of the 14

Method: the oracle's K1 points of the map 14 (`../disc/keys/runA/rock95_m14_grid.txt`, `_axes.txt`, `_edges.txt`: the cells that print `first/count`, each point = a bomb centre `(dx, dy)` from the centre (228, 408) of the rectangle), the bomb born by the interface at (228 + dx, 408 + dy, z 80), the fuse 240, the status 3 forced at the end of the tick 5 (= K), on a flat synthetic
field of height byte 5 (the plateau, `SyntheticField` as `BombRun` does; every entity but the hero removed, the hero far away); after each tick t from K + 1 `HitOpcodes.AnyAttackerInRectangle` with the operands of the C[14] program (`[8, 24, 5, 3, 3, 2, 8, 8, 3]`: the origin (192, 384, 80) px, 72 x 48 px, the mask `0x808`, the type index 3) is evaluated. The first tick with the Result 1 (relative to K) and the number of ticks with the Result 1.
Prediction: **0 difference** over all the points of the three files: the same first tick and the same count at each point (the Z + 1 convention of ADR-0026 holds on the plateau of the 14). The number of points is reported.

## P8 - the cells of the rock

Prediction: the cells (8, 25), (9, 25), (10, 25) of the map 14 hold the height byte 9 and the word `(groundProperty << 8) | (walkability & 0xFF)` has both bits of `0x1001`; the plateau around them is at the height byte 5 where it is read (the cells (7, 25) and (11, 25) are not asserted). The count of cells with the cuttable bit (`walkability & 2`) of the whole map is **179** (the plan's "179 cases coupables").

## P10 - the lid

Method: the real map 14, the arrival at (100, 100) facing down, no flag; the bomb born by the interface at (476, 190, z 80) (10 px south of the lid), fuse 2 (K = 4); 40 ticks. Second line: the arrival the same with the flag 1786 raised in the spec (the "reloaded" line: `ArcRun` resets the whole state at each construction, the flag stands for the saved state).
Prediction (first line): the lid (sprite 243) is present in the status Normal from a tick <= 3, at (476.00, 180.00) z 80.00 after C[2] (the B[6] activation and the C[2] shift in the trace of the programs, B[6] before C[2]); the flag 1786 is down up to the end of the tick 21 and **raised at the end of the tick 22**; the lid is touched (`TouchingEntity` = the bomb) at the end of the tick **21 = K + 17**, and not before; D[1] (the `0x87` of pc 544) returns true and the lid is in the status 3 (Deactivated) at the end of the tick **22 = K + 18**; the status 4 (FlagToDestroy) at the end of the tick **23**, the sound `0xE6` (230) requested once, at the tick 23, and ONE break effect 11 created in the frame of that tick; the lid has left the world at the end of the tick **24** and after (to 40). Second line (the flag 1786 raised from the start): no lid (sprite 243) in `Entities` at any of the twelve first ticks.
(Contradicted -> a stop: the contact tick, the flag tick, the status ticks.)

## P12 - the real grass, the four cells of the cluster

Method: the g1 driver below (the bomb born by the interface at (684, 696, z 16), fuse 240, the status 3 forced at the end of the tick 5, the seed `0x12345679` posed at the end of the tick 5, Alundra at (780, 696) level 1 facing west, no pad), 60 ticks; the cells with the cuttable bit read at the construction and after each tick.
Prediction: the cuttable cells at the construction include (28, 43), (27, 42), (27, 44), (29, 42); over the 60 ticks exactly these four lose the bit: (28, 43) at the end of the tick **K + 18 = 23**, the three others at **K + 21 = 26**; no other cell changes; the count of cuttable cells goes 179 -> 175. The g2 driver (the seed `0x12345678`) cuts the same four cells at the same ticks.

## P17 - the seven Beannoids present and dormant at each tick of each arc

Method: the drivers of the arcs, every tick of each, a census of the records 0 to 6 (present, sprite type 79, status, `Hp`, `TargetAnimationId`, `TouchingEntity`): b1 (Alundra (540, 472) level 6, the bomb born by the interface at (540, 552, z 48), fuse 2, 70 ticks), the fourteen lines of b2 (the bomb at (540 + dx, 552 + dy)), b4 (the bomb at (520, 552)), l1 (Alundra (100, 100), the bomb at (476, 190, z 80)), s1 and h1 (Alundra at (324, 408) and (300, 408) level 5 facing west, the bomb thrown by the Circle: Left held at the ticks 1 to 3, Circle at the tick 4, Square at the tick 50, the seed posed at the end of K, s1 with the life 5, h1 with the walk Left at the ticks 320 to 326; 340 ticks), g1 and g2 (60 ticks).
Prediction: at every tick of every driver the seven records are present with the sprite type 79; every Beannoid that is not the target of the arc (the record 1 in b1, b2 and b4) has the status Normal, `Hp` 9, `TargetAnimationId` 2 (dormant: the key's `ta=2`), `TouchingEntity` null, and is at its pixel; the target (record 1) keeps `Hp` 9 and the animation 2 until the contact, and is the only one that changes. In s1 and h1 the Beannoids 0 and 6 stay dormant (D-H3E-6). In l1, g1, g2, s1, h1 no Beannoid changes at all.

## P18 - the generator posed at K

Method: the g1, g2, s1, h1 drivers; the seed is written into `GameRandom.RandomSeed` right after the end of the tick K (the first end-of-tick where the bomb is in the status 3: the tick 5 forced in g1/g2, the measured tick in s1/h1); after each tick t > K the number of steps from the seed to the state of the generator at the end of that tick (`ArrowRun.Steps`, the per-frame step included).
Prediction: for g1 (seed `0x12345679`): steps(t) = t - K for K < t < K + 18; steps(K + 18) = 19 (one draw for the cell (28, 43)); steps(K + 19) = 20, steps(K + 20) = 21; steps(K + 21) = **26** = 21 + 5 (the cells (27, 42), (27, 44), (29, 42): four draws, one of them for the object); then +1 per tick. For g2 (seed `0x12345678`): the same up to K + 20, steps(K + 21) = **25** = 21 + 4 (three cells, no object). For s1 and h1: steps(t) = t - K for every tick before the cut of the bush (12, 24); at the cut tick it is (t - K) + 1; then +1 per tick. The first draw of the tick K + 1 starts from the seed (the key's `rng0(k + 1)`).

## P21 - the birth of the bomb by the interface

Prediction: a bomb born by `SpawnEntityBySpriteIndex(hero, false, 2, x, y, z, 0)` before the tick 1 with `BombAi.SetFuse(bomb, 2)` is in the status Normal (2) at the end of the ticks 1, 2 and 3 and in the status **3 at the end of the tick 4** (the key's K = t4), its box (`HasFrameBox`) closed up to the contact; its position at the end of the tick 1 is the pixel written (z read to two decimals, a raw unit of the interface apart); the sound 46 is requested at the tick 5 (K + 1). The forced status of the grass: written at the end of the tick 5, the bomb is in the status 3 at the end of the ticks 5 to 58, in the status 4 at **K + 53 = 58** and out of the world at **K + 54 = 59**.

## P22 - the content of the record 1

Prediction: read before the explosion (at the construction and at the end of each tick up to K + 17) the contents word of the record 1 (`ContentsItemId`) is **0x47** (71), the same whatever the arc and the posed seed (the creation drew it at the load, `GameRandom.InitialSeed`); the object born at the Beannoid's status 4 is of the sprite type 101.

## P23 - the block of the rock

Prediction: the rock block (record 14, sprite 25) is born by the load at z 160; its `PosZ` at the end of the ticks 1 to 8 is 159.50, 158.50, 157.00, 155.00, 152.50, 149.50, 146.00, 144.00 (the critic's `c_block_settle_grav_A.txt:2-9`), and 144.00 from the tick 8 to the tick of `0x8B` (traced, `K + 46` in h1, `K + 50` in s1), at which tick its `PosZ` is 144.00; the child of the `0x8B` is born at z 144.00.
