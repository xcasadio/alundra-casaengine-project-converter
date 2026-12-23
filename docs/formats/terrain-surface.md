# Typed terrain surface

The Tiled document remains the sole authoring source. The four hidden terrain
layers encode one independent logical surface per cell; the tileMap,
AlundraCells and base navigation grid are derived. `SurfaceCell` is an
authoring-side contract only and is not connected to the runtime or writers.
Visual tile IDs are not part of this contract: identical visuals can have
different surface values.

| Field | Raw source | Typed view and editable bits |
|---|---|---|
| Height | `height` | Entire byte, 0..255; runtime height units are 16 pixels. |
| Slope | `slope` | Bits `0x03`: flat, along Y, reversed along X, along X (0..3). Other bits are retained. |
| Surface | `ground_property` | Bits `0x0e`, shifted right one (0..7). Values are numeric; do not infer names or semantics beyond the known runtime rules. |
| Restrictions | `walkability` and `ground_property` | Combined word `walkability | (ground_property << 8)`; Base `0x0040`, ClassB `0x0001`, ClassA `0x1000`. Other bits remain untouched. |

Raw bytes are exposed without loss. Each immutable `With` operation changes
only the field's bits, preserving unknown bits and all other bytes; restrictions
do not subsume water, sand, slope or height rules. Values outside the byte,
profile, surface-type or supported-restriction range throw
`ArgumentOutOfRangeException` with the offending parameter name. No PSX
provenance or metadata outside these four bytes is rewritten by this model.

The base navigation grid reflects only bit `0x40`, not full actor collision.
The existing runtime remains the authority for collision behavior.
