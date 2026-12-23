# Headless terrain traces

`Alundra.Tests/Maps/TerrainTraceTests.cs` is an opt-in regression oracle for
the current collision runtime, not for original hardware or the complete game.
Set `ALUNDRA_TERRAIN_TRACE_PROJECT` to a local exported `alundra-project`,
then run:

```powershell
dotnet test Alundra.Tests\Alundra.Tests.csproj --filter "Category=TerrainTrace"
```

Each run copies only the selected tileMap and `Entities\Alundra\Alundra.entity`
to a fresh private temporary directory and deletes that copy afterward.
The source is never edited. Without the variable the tests are explicitly
skipped; a missing file when it is set is an error. Reference input SHA-256:

| Input | SHA-256 |
| --- | --- |
| Overworld 1,0-5.tileMap | `30c77e43d0589302a2f02bf87cd47a99489d9588c06009d563ebb84c22b378b0` |
| Inoa (inner)-249.tileMap | `f2d5336b4ccbf583d80c257ed84f55c184f7ba7c6e9d692bd39abd46cf18f019` |
| Alundra.entity | `dc82992177719e45f862035070e47c8bd44f0b43e1ca298c58d5375f832cb113` |

The test actor uses the existing headless hero-pawn fixture, exported controller
settings, gravity 1250, maximum fall speed 800, and a 1/50-second fixed step.
It sends a fixed horizontal displacement directly to the real controller; it
does not execute hero input, animation, navigation, events, or authoring
publication. The starts are deliberately seeded and do not imply reachability
from a game spawn. One initial update registers the actor, then each line is
one movement/update tick. The base and ClassB tests use masks `0x40` and
`0x41`, respectively.

The versioned files under `Alundra.Tests/Maps/TerrainTraces` record position,
controller velocity, center-sampled ground, grounded state, cell and raw
terrain, actor mask, center walkability, requested and resolved displacement,
and whether displacement was curtailed. Float columns are exact IEEE-754
single-precision bit patterns in hexadecimal; other columns are decimal.
The ground sample is at the actor center, while collision also samples its
footprint. The blocked column describes curtailed controller displacement, not
the script proxy's `ForceAdjusted` flag or an entity contact list. Comparisons
are exact and report the first divergent tick. Each scenario is run twice.

The traces include crossing cell (36,7), descending a 32-pixel cliff, the
blocked reverse ascent, ClassB versus base on map 5, and descending slope 6 at
(11,21) plus a base-restricted cell on map 249. Ramp descent also records
successive ground-height steps. The sensitivity test raises the height of
(36,7) through `SurfaceCell` in a copied map: the footprint already intersects
that cell, so resolved movement first changes at tick 1. This test does not
exercise the Tiled publication pipeline or prove a non-edited publication is
identical; those remain separate qualification requirements.
