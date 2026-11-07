# ADR-0139: The project generator reads the analyser objects through an extraction library and a copied converter

- **Status**: Accepted
- **Date**: 2026-11-07
- **Source**: this chantier: the author's answers of 2026-11-07 (decisions D1 to D11 of `ai-agent/tasks/project-generator-tasks.md`)

## Context

- ADR-0137 decided a new `alundra-project-generator` that reads the disc image (ADR-0136) with no intermediate files, references the analyser's code, and is compared with the kept old chain (extractor, then converter).
- The extractor's code lives in `AlundraTools/AlundraDataExtractor/Program.cs` at analyser `3cde0f8`, as `private static` functions of `internal class Program` that compute and write their files in one step (for example `ExtractDataFromBgm`, `ExtractDataFromDatasBin`); its helpers `GameMapHelper` and `TiledMapExporter` are public classes of the same executable.
- The converter reads the intermediate folder `data-extracted/` in about 70 places, copies WAV, PNG and `.tmj` files as they are, and imports Tiled maps through `EditorAssetImportService.ImportTiledMap(string, string)`, which reads the `.tmj` with `File.ReadAllText` and copies the tileset image with `File.Copy`.

## Decision

- The generator consumes the analyser's objects directly: no intermediate JSON, PNG or other data, not even in memory; the only files it writes are those of the project.
- The converter's code is copied into the new project, where its readers are rewritten for the analyser's objects. The old converter is left as it is and serves as the comparison oracle. Its unit tests are not copied: the generator is guaranteed by byte-for-byte equality with the old chain and by targeted tests.
- A new analyser library, `AlundraExtraction`, receives the extraction computations, separated from file writing. The old extractor and the generator both reference it.
- The analyser's disc readers get byte-array entry points in addition to their path entry points.
- The engine's Tiled import gets an entry point taking the map text (the `.tmj` is a project file), a tileset resolver that returns an engine tileset object rather than text, and the image bytes, in addition to the path entry point.
- The generator accepts the French disc only and refuses any other with a clear message.
- The work progresses through a transitional in-memory store, so the generator's whole output can be compared from the first slice; each later slice moves one data family to direct reading, and the last one removes the store.
- The durations of both chains are measured and reported, with no acceptance threshold.

## Consequences

- The analyser is restructured (a new project and moved files); every move is proven to leave the old extractor's output byte-identical.
- The engine and the analyser receive commits on their own branches, merged by the author.
- Until the old chain is retired (a later decision), a converter fix must be made in both copies to keep the two chains equal.
- Supporting another version of the game is a new decision.
