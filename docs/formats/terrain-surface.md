# Typed terrain surface

The map's `.tmj` is the sole editable terrain source. `--prepare-tiled` (or
generation with `--tiled-authoring`) adds four hidden overlays and four
named, color-coded external palettes. Each 24×16 cell has one logical
surface. Separate brushes let an author edit one field without replacing the
others or choosing from a combinatorial palette; identical graphic tiles can
still have different surfaces.

| Tiled layer | Palette tile's integer property | Raw bits |
|---|---|---|
| `Terrain Height` | `height`: 0..255 in units of 16 px | Entire `height` byte. |
| `Terrain Slope` | `profile`: `FLAT`, `Y`, `X-`, `X+` (0..3) | `slope & 0x03`: flat, along Y, along X reversed, along X. |
| `Terrain Surface` | `surfaceType`: `S0`..`S7` | `(ground_property & 0x0e) >> 1`. Numeric labels avoid inventing semantics for PSX types. |
| `Terrain Walkability` | `restrictions`: the eight flag combinations (`--` means none) | `walkability \| (ground_property << 8)` masked by `0x1041`: Base `0x0040` (`40`), ClassB `0x0001` (`B`), ClassA `0x1000` (`A`). |

Show the overlay you want to edit, then paint an untransformed brush from its
matching palette. The tile's `label` string gives its full name in the Tiled
properties inspector. Keep all four overlays full-size at the origin with one
brush per cell; save JSON with uncompressed GID arrays. Palettes are generated
brush definitions, not an editable ruleset: changing a tile's type, integer
value or label is rejected rather than remapping every occurrence.

The TMJ's read-only `alundra.terrainOpaque` map property stores the uneditable
bits in row-major order as uppercase hex: three bytes per cell, from `slope`,
`ground_property`, and `walkability` respectively, with all brush-owned bits
cleared. It contains no copy of an editable value. Reimport rejects missing
or modified provenance instead of silently adopting different unknown bits.

`--reimport-tiled` compiles the overlays and provenance through `SurfaceCell`
and recomputes the base Navigation layer from bit `0x40` in the same
`.tileMap` replacement. `.tileMap`, its `AlundraCells` payload and Navigation
are derived, not additional authoring inputs. Terrain-only edits leave
graphic placements, prefab links, IDs and other cells unchanged. Validation
finishes before any output is written; a no-op does not rewrite `.tileMap`.
The base grid is not full actor collision: it does not represent height
obstacles, slope, water, sand or actor-specific restrictions. The runtime
still applies those rules.

Preparation requires an original export without terrain overlays. The old
numbered-palette authoring format is not reinterpreted as
typed brushes. Keep any existing authored copy; prepare a separate original
export for typed editing. Generation refuses to overwrite a prepared copy
rather than silently merging or discarding author edits.

Headless qualification uses the private reference and TSJ inputs documented
in [the map 249 pilot](../plans/tiled-authoring-249.md#phase-3--preuve-sur-249).
With those three `ALUNDRA_PILOT249_*` variables set and
`ALUNDRA_TERRAIN_TRACE_PROJECT` pointing at the same private reference, run
`dotnet test Alundra.Tests\Alundra.Tests.csproj -c Release --filter 'Category=Pilot249|Category=TiledAuthoringReal|Category=TerrainTrace'`.
This verifies the no-op byte oracle on maps 5 and 249, isolated field edits and
invalid edits with no writes, and the published height edit at `(36,7)` on map
5 that changes the movement solution at tick 1. It does not open Tiled.
