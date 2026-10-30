# ADR-0116: The map header's byte 0xA is exported as `DustEffectId`, renamed at the source

- **Status**: Accepted
- **Date**: 2026-10-30
- **Source**: this chantier: `docs/plan-e20-heros.md`, section 1.27b (E20.eC) and section 1.27c (the binary reading); decisions D-E20-89 (4) and D-E20-90 (1) in section 0.1; precedent ADR-0079

## Context

- The analyser's Tiled exporter writes byte `0xA` of the map header as the map property `C` (`alundra-datas-analyser/AlundraTools/AlundraDataExtractor/TiledMapExporter.cs:276`, from `GameMapInfo.C`). `AlundraTools/docs/datas-bin-structure.md:79` described it as "Unknown / reserved".
- The byte is 7 on all 483 maps. The binary reads it at `[[0x800E4334] + 0xA]` as the effect id of the dust of the steps and of the landing (plan section 1.27c, E20.e2). The decompilation reads `Info.C` as an effect id but hesitates, and names the sand field `_10`; the binary settles it.
- The analyser's own rule keeps raw names unless a source file proves a better one; the author's decision D-E20-90 (1) and the reading of the binary are that proof.
- ADR-0079 renamed byte 9 the same way, at the source, with a fresh extraction mirrored into `data-extracted/`.

## Decision

- The exported map property is renamed `DustEffectId` at the source, in the analyser's Tiled exporter (`TiledMapExporter.cs:276`); the doc row keeps the field name `C` and now reads "Dust effect id (exported as the Tiled map property `DustEffectId`)".
- The decompilation's `GameMapInfo.C`, its readers and the native JSON `Info.C` keep their name; the decompilation is read, never corrected.
- The maps are extracted again into a fresh folder, the direction of every difference is proven (exactly the 483 `map_N.tmj`, each differing by the renamed property only), then mirrored into `data-extracted/`; the converter export follows.
- A guard on the real project (`Alundra.Tests/ExportGuards/DustEffectIdExportGuardTests.cs`) pins the name on maps 10, 14 and 16. E20.e2 then reads `DustEffectId` (default 7).

## Consequences

- The slice touches the analyser submodule on its own branch (`chantier/e20ec-dusteffectid`); the author's local changes there are not staged, and the author pushes and fetches the submodules.
- No behaviour changes in game: no line of the DLL reads the byte yet.
- Living docs that list the carried map fields (`CellMetadataWriter.cs` comment, `docs/formats/cells-companion.md`) follow; historical docs and frozen oracle annexes do not.
