# E20.h1 T0 (i) - the three switches at the starting HEAD `1d3b049f8957e08980b3030368a729a7817f735d`

`Alundra/Hero/PlayerManager.cs`, read by symbol: `StartItem` (the start), `UpdateItemUseDriver` (the driver), `CancelItemMode` (the cancellation). The table of the starts is the chain of `?:` of `StartItem` after `ItemStartForTests`; the driver chain after `ItemDriverForTests`; the cancellation chain of `if/else if` after `ItemCancelForTests`. The holes `0x21`, `0x22`, `0x28`, `0x2A` refuse before any entry (`IsHoleOfTheItemTable`).

| Item | Object | Start | Driver | Cancel | By |
|---|---|---|---|---|---|
| `0x1F` | the seeds | `ItemStartStub` | `ItemDriverStub` | `ItemCancelStub` | stub (h3) |
| `0x20` | the cape of sand | `ItemStartStub` | `ItemDriverStub` | `ItemCancelStub` | stub (h2) |
| `0x23` | the bomb | `BombAi.Start` | `BombAi.Drive` | `BombAi.Cancel` | E20.h3b, ADR-0103 |
| `0x24` | the herb | `ItemStartStub` | `ItemDriverStub` | `ItemCancelStub` | stub, **h1** |
| `0x25` | the L potion | `ItemStartStub` | `ItemDriverStub` | `ItemCancelStub` | stub, **h1** |
| `0x26` | the extract | `ItemStartStub` | `ItemDriverStub` | `ItemCancelStub` | stub, **h1** |
| `0x27` | the brew | `ItemStartStub` | `ItemDriverStub` | `ItemCancelStub` | stub, **h1** |
| `0x29` | the S potion | `ItemStartStub` | `ItemDriverStub` | `ItemCancelStub` | stub, **h1** |
| `0x2B` | earth tome 1 | `TomeStart` | `EarthTome1Ai.Driver` | `EarthTome1Ai.Cancel` | E20.h4c1, ADR-0107 |
| `0x2C` | earth tome 2 | `TomeStart` | `EarthTome2Ai.Driver` | `EarthTome2Ai.Cancel` | E20.h4c2, ADR-0109 |
| `0x2D` | water tome 1 | `ItemStartStub` | `ItemDriverStub` | `ItemCancelStub` | stub (h4f1) |
| `0x2E` | water tome 2 | `ItemStartStub` | `ItemDriverStub` | `ItemCancelStub` | stub (h4f2) |
| `0x2F` | fire tome 1 | `TomeStart` | `FireTome1Ai.Drive` | `FireTome1Ai.Cancel` | E20.h4d2, ADR-0111 |
| `0x30` | fire tome 2 | `TomeStart` | `FireTome2Ai.Driver` | `FireTome2Ai.Cancel` | E20.h4d1, ADR-0110 |
| `0x31` | wind tome 1 | `TomeStart` | `WindTome1Ai.Drive` | `WindTome1Ai.Cancel` | E20.h4e1, ADR-0112 |
| `0x32` | wind tome 2 | `ItemStartStub` | `ItemDriverStub` | `ItemCancelStub` | stub (h4e2) |

16 items (`0x1F` to `0x32` is 20, less the 4 holes). **Wired by another slice: 6** (`0x23`, `0x2B`, `0x2C`, `0x2F`, `0x30`, `0x31`), left as they are. **The five of h1: `0x24`, `0x25`, `0x26`, `0x27`, `0x29`.** **Silent stubs that stay (p7): 5**, `0x1F`, `0x20`, `0x2D`, `0x2E`, `0x32` (the plan's "dix au 2026-10-27" less the five tomes wired since: `0x2B`, `0x2C`, `0x2F`, `0x30`, `0x31`). The three chains hold the same six items.

`HeroItemUseTests.A3_...` and `A4_...` take no heal for the example of a stub (`A4_TheStubOfAnItemAnotherSliceCarries_...` takes the cape `0x20`).
