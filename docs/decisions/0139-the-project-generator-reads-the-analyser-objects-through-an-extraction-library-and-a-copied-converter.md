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

## Amendment of 2026-11-07: choices refined during the work

The text above is kept as it was decided. These are the choices made while carrying it out, recorded in the notes of the tasks of `ai-agent/tasks/project-generator-tasks.md`. None of them changes a decision above.

- The orchestration of the extractor's default mode lives in `AlundraExtraction`, not in the extractor or the generator (T3.3a, T4.1a, T5.1a, T6.1a): `DefaultExtraction.Load` builds the readers and the engine from the nine files' bytes; `DefaultExtraction.Write` keeps the extractor's output (the extractor now calls it), with one step per family (`WriteTextAndUi`, `WriteMaps`, `WriteSoundEffects`, `WriteMusic`). The per-family computations are public: the `Compute*` functions of `TextAndUiExtraction`, `AudioExtraction` (including `ComputeBgm`, which returns every track result and the summary) and `SpriteExtraction`, and `MapExtraction.ProcessAllMaps`, which walks the shared Alundra map and the 483 maps once and hands each result to an `IMapFamilyConsumer`. `SinkMapFamilyConsumer` writes the extractor's files; the generator has its own consumer. The generator calls `DefaultExtraction.Load`, `ProcessAllMaps` and the `Compute*` functions, never the `Write*` ones.
- The consumer has two options, added in T8.1 so that nothing computed for the generator is thrown away: `WantsTileSheets` (default `true`) lets a consumer decline the map tile-sheet PNGs, and `WantsSpriteSheetPngs` (default `true`) lets a consumer receive the packed sprite sheet to encode on demand (`DeferredSpriteSheet.EncodePng`) instead of an encoded PNG. The generator answers `false` to both; the extractor's output is unchanged (fresh extraction identical to the reference, T8.1).
- The files copied from the converter kept their namespaces and their paths. At the copy (T3.1) only `Program.cs` and `CliOptions.cs` differed; `FrenchDisc.cs` was added in T3.2; the readers and writers that read `data-extracted/` were then adapted family by family (T4.1 to T8.1), so 28 copied files differ from the converter's on 2026-11-07 (`Program.cs` and `CliOptions.cs` included), four new holders keep the analyser objects (`AudioData`, `SpriteFamilyData`, `TextAndUiData`, `TiledFamilyData`) and a new builder makes the engine tileset object from the analyser's model (`TiledTilesetReferenceBuilder`). A converter fix must be ported by hand to the matching file, comparing the two versions.
- The engine's tileset object is built from the analyser's tileset model, without any `.tsj` text (T7.1a, `Readers/TiledTilesetReferenceBuilder.cs`); the engine entry point is `EditorAssetImportService.ImportTiledMapContent` (ADR 0078 of the engine).
- The transitional in-memory store was removed in T8.1 (`Scaffold/`, the input interface and the ambient holder). It emptied family by family: text and interface (T4.1), audio (T5.1), sprites and effects (T6.1), Tiled files and native maps (T7.1).
- Search amendments to the T8.1 criterion for string literals, decided on 2026-11-07: (b) literals that name a file of the project whose name is the old chain's (`map_alundra_spritesheet.png`, `map_{id}_spritesheet.png`, `map_{id}_effectsheet.png`, `map_alundra_effectsheet.png`) are allowed, the names being those of the reference project; (c) the `sound/bgm/{file}` and `sound/sfx/{file}` literals of `AudioWriter` are allowed, as identity seeds passed to `Ids.For` that fix the asset ids of the reference project (changing them changes the 1 041 WAV ids).
- The French-only acceptance rule is the subject of ADR-0141.
