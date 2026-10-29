# E20.h4e1 T0 (b) - the table of the words and the rules of the adapter

Source: `disc/report.md` 3.2, completed by `mapping_scan.py` (output `mapping_scan.txt`) over the 800 vectors of `disc/vec/vec_wind1_80035EB0.json`; the line "`+0x144` -> `IsOnGround`" of the discovery is REPLACED by the rule of the host below (D-H4E1-5, revision 1).
The adapter is the one of h4b1 (image -> proxies), extended to the hero and to the words of the driver. Result of the scan: 23 read classes and 9 written classes; **no class without a member** (0): no stop.

| Class read / written | Member of the DLL (HEAD) / rule |
|---|---|
| entity k >= 1 `+0x00` and `+0x48` (identity words: the slot index, `-1`) | none (rule): a pointer maps to the `Slot` of the entity; an identity read different from the stored one is a dead reference (`Destroyed`, `Slot` -1) |
| entity k >= 1 `+0x10` / `+0x20` / `+0x6C` | `Status` (`IsActive()` for 2 and 3) / `BlockedByEntity` (any non-zero word = some entity) / `Flags` |
| `+0xB4` (read as a word, the low byte is the animation byte) / `+0x1CC` / `+0x1D0` | `HitAnimByte` / `DamagedTickCounter` / `FrameCollisionTickCounter` |
| `+0x114`, `+0x118`, `+0x11C` | `PosX`, `PosY`, `PosZ` (the Z of the DLL is the binary's minus 1: ADR-0026; the differences the driver tests are unchanged) |
| `+0x1C4` and the byte `fiche + 13` (the balance sheet byte `2 + type 11`) | a non-null `BalanceRecord` whose `ByteAt(13)` returns the byte of the vector; a null word = no record |
| hero `+0x88` / `+0x18C` / `+0x114..11C` | `TargetAnimationId` (read and written: `0x34` at the end) / `Slope_18c` / `PosX..PosZ` |
| **the newborn `+0x144` (read), `+0xB8` (written)** | **`+0x144`: the RULE OF THE HOST (D-H4E1-5), not `IsOnGround`**: the host of the test births (it answers `stub_spawn_ret` or `null`) gives the newborn a position and a floor such that `PosZ <= FloorHeight` equals the word `+0x144` of the vector (1: `PosZ == FloorHeight`; 0: `PosZ == FloorHeight + 1`); the driver reads `PosZ <= FloorHeight`, never `IsOnGround` (a posed `IsOnGround` would not kill the defect of R1, critique 5). `+0xB8`: `ForceZ` |
| `0x8012712C` | the new "Hero only" field of D-H4E1-2: the slot of the last target (0 = none; the case 0 is the hero, never a candidate). Proposed name `ItemLastTargetSlot` (free in `EntityScriptProxy`; to confirm in T1) |
| `0x8012715C` / `0x80127160` / `0x80127164` | `ItemUseCounter`, `ItemUsePhase`, `ItemInUse` (D-H-1 of h0a) |
| `0x80134360` | the parameter `count` of `Drive(hero, count)`; production computes it with `TargetQuery.StoredCount` (D-H4D2-5, which EXISTS at the HEAD: `Alundra/Combat/TargetQuery.cs`) |
| `0x80098708` | `GameRandom.RandomSeed` |
| `0x800235E0` (9 `u16`: 30, 40, ..., 100, `0xFFFF`) | `WindTome1Ai.Table`, compared with the executable by (t1) |
| `0x800233EC..` (73 reads: the jump table of the cancel dispatcher `0x800350C0`) | the executable's tables are not mapped (rule); the cancellation is `PlayerManager.CancelItemMode` (h0a) |
| `0x800CC058` / `0x800CC158` / `0x800CC000` (the output arrays of the query: pointers, keys) | not modelled: the driver reads the key by `TargetQuery.DistanceKey` (D-H4E1-3) and the result by the list `Find` returns |

Facts read at the HEAD that the plan asks to re-read by symbol (the line numbers of the plan date from 2026-10-18):
- `TargetQuery.StoredCount` exists (D-H4D2-5); `TargetQuery.InclusiveBound` (true) and `TargetQuery.SortThreshold` (2) are `const`, passed to `Find` as optional parameters: D-H4E1-7 applies as D-H4D2-10 did (the settings of the table of keys become parameters of an internal overload of `Drive`; production calls the production values; no constant made mutable).
- `TargetQuery.Key` is private and returns a `uint`; `DistanceKey` (D-H4E1-3) is additive.
- `EntityScriptProxy.SpellTarget` (h4d2) is the reference of the target of a fire ball: not the field of D-H4E1-2.
- Helpers the driver needs and that exist: `PlayerManager.TomeSlopeGuard`, `PlayerManager.TomeHoldAnimationId` / `TomeEndAnimationId`, `EnemyHelpers.Below`, `IEntityWorldContext.SpawnEntityBySpriteIndex` / `DestroyEntity`, `EntityScriptProxy.FloorHeight` / `ForceZ` / `ForceAdjusted`, `TomeWords` (not needed by this tome).
