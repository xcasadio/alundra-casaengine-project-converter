# alundra-project-generator

Reads the French Alundra disc image (`.cue`, `.bin` or `.iso`) and writes the CasaEngine project. On the French image the
project it writes matches the old chain (the extractor, then the converter), except for `report.json` and the added Tiled
`.tsj` companions next to the `.tmj` files (see "Comparing with the old chain"). No intermediate extraction tree is kept:
the generator calls the analyser's extraction code in memory and
reads the analyser's objects directly; the only files it writes are those of the project. Decisions: ADR-0136, ADR-0137,
ADR-0139 and ADR-0141 (`docs/decisions/`), and ADR 0078 of the engine
(`CasaEngineMonogame/docs/decisions/0078-the-tiled-json-map-import-has-a-content-entry.md`). The plan is
`ai-agent/tasks/project-generator-tasks.md`.

## Command line

```text
alundra-project-generator <image .cue/.bin/.iso> <outputDir> [--phase N] [--maps 0,4,10] [--no-verify] [--tiled-authoring <mapId>] [--yarn-source <dir>]
```

Phase 5 initializes only missing Yarn sources. `--yarn-source` selects a separate authoring tree;
without it the sources remain alongside the generated dialogue assets. To rebuild dialogue assets
in an existing project without a disc image or extraction:

```text
alundra-project-generator --publish-dialogues <yarnSourceDir> <outputDir>
```

See the [Yarn source and publication contract](../docs/formats/dialogues-yarn.md#initialiser-éditer-et-republier)
for the directory layout, stable references and error behavior.

- `<image>`: a `.cue`, `.bin` or `.iso` file (extension compared without case), read through `PsxDiscImage`.
- `<outputDir>`: the folder of the project. The comparisons of the plan were all made into a new, empty folder.
  Phase 3 reapplies optional [authored prefab overrides](../docs/formats/prefab-overrides.md) stored in
  this folder. The historical converter uses the same source file.
- `--phase N`: runs the phases up to N (default: all, 0 to 9, see "How it works"). The verification runs unless
  `--no-verify` is given, whatever N is.
- `--maps 0,4,10`: restricts the map-based phases to these map indices.
- `--no-verify`: skips the final phase that loads every generated asset back through its engine class.
- `--tiled-authoring <mapId>`: publishes one editable map (`5` or `249`) after phase 3 writes the prefab links.
  Requires phase 3 or later and, if `--maps` is set, the selected ID must be included in it.

Same phases and same `report.json` as the converter. `maps.json` and the CSV tables are read by the generator from the
executable's folder (`AppContext.BaseDirectory`), except `EntityNames.csv` as read by the analyser (`EntityNames.Load`,
`AlundraEngine/EntityNames.cs`, called by `GameEngine.InitializeEngine` and by `SpriteFamilyData.Create` before the map
loop): it is taken from the
current working directory when a file of that name is there, and from the executable's folder otherwise. All measurements
of the plan launched the executable from its own folder, where both rules give the same file.

Exit codes (`Program.cs`, `CliOptions.cs`):

| Code | Meaning |
|---|---|
| 0 | the generation ended and `report.json` holds no error |
| 1 | missing positional arguments, a bad `--phase`, `--maps` or `--tiled-authoring` value, or an image extension other than `.cue`, `.bin`, `.iso` (usage or message on stderr) |
| 1 | the output already contains an editable Tiled map (refused before generation writes any files) |
| 1 | the image file does not exist (`Image file not found: ...`) |
| 1 | the disc is not accepted (the reason is on stderr, see "Which disc is accepted"); nothing is written |
| 1 | invalid prefab overrides or a conflict with the source sprite records (stderr; the existing companion is not replaced) |
| 1 | the generation ended and `report.json` holds at least one error |

A third positional argument is ignored without a message, as in the converter. A hand-made ISO image with an invalid
record can still stop the program on an unhandled exception instead of a refusal (open point O3 of the plan).

### Opt-in: edit decor, terrain and instances in Tiled

For a new output directory, use `--tiled-authoring 5` (Overworld 1,0) or `--tiled-authoring 249` (Inoa inner)
to publish the selected map ready to edit. For example:

```text
alundra-project-generator <image> <newOutputDir> --phase 3 --maps 5 --tiled-authoring 5
```

Without this option, an ordinary generation does not publish authoring layers. To prepare a **copy** of an
already generated project with the map's terrain, navigation, graphic tileset and linked prefabs, run
`alundra-project-generator --prepare-tiled <mapId> <copiedProjectDir>`.

Both paths add four hidden terrain overlays and named brush palettes to the map's `.tmj`.
Show the overlay you want to edit and paint one brush per cell from its matching palette
(height, slope profile, surface type or passage restrictions). See the
[terrain format](../docs/formats/terrain-surface.md) for brush labels and preservation rules.
Save the finite orthogonal map as JSON with uncompressed
tile arrays. On the existing graphic layers, paint with untransformed tiles from the original graphic
tileset or erase cells (GID 0). Keep the tileset and image, layer names, order, size, placement and display
settings unchanged; flips, rotations, and terrain palette tiles in the decor are not supported. Cells
backing baked wall or floor placements are not editable: changing them would break runtime depth sorting.

Each `Entities` point marks the logical X/Y of one instance, independent of elevation. Move the point to
a positive multiple of 12 px on X and 8 px on Y, with each axis limited to 256 steps. `Height` is the
explicit elevation byte (0–255, in 8 px units). Keep the point shape, object ID, `Index` and `PrefabAssetId`;
the pilot does not add/remove instances or switch their sprite banks. Other baked instance properties,
including legacy preview geometry, are preserved; they do not drive the spawn position.

Run `alundra-project-generator --reimport-tiled <mapId> <projectDir>` to update the existing `.tileMap`.
`--prepare-tiled-249 <copiedProjectDir>` and `--reimport-tiled-249 <copiedProjectDir>` remain aliases for map 249.
Keep that asset in the copy: it is also the source of the non-editable cell metadata and baked wall/floor
placements. Reimport leaves those placements unchanged, strips the authoring layers from runtime output,
and derives the collision-only navigation grid from base mask `0x40`, not from any entity-specific mask.
Neither standalone command reads a disc image. To regenerate, use a different output directory: a generation
into a project with an editable map is refused even without `--tiled-authoring` or when `--maps` excludes
that map, since generation rebuilds the shared asset catalog.

## Inputs

- The disc image. Nine files are read from it, through `PsxDiscImage`, as user data (`FrenchDisc.Read`):
  `DATA/DATAS.BIN`, `DATA/BALANCE.BIN`, `DATA/SOUND.BIN`, `DATA/ETC_RES.R`, `ALUN_CD.EXE`, `CLOSING.EXE`,
  `TAKI/SCREEN/FONT3.TIM`, `TAKI/SCREEN/WIND.CL`, `TAKI/SCREEN/WIND.TX`. The default mode of the extractor reads no other
  disc file (measured on a folder holding only these nine files, plan T1.3). `SYSTEM.CNF` is also read, to identify the disc.
- Files that ship beside the executable, not read from the disc: `maps.json` (the zones and names of the maps) and eleven CSV
  tables (`EntityNames.csv`, `MapMusicIndex.csv`, `FontCharWidths.csv`, `FontGlyphTable.csv`, `EtcIndexTable.csv`,
  `MapSoundGroupIndex.csv`, `ItemsProperties.csv`, `ItemPortrait.csv`, `ItemDropProperties.csv`, `UiBoxes.csv`,
  `UiBoxCells.csv`). The project file links the eleven CSV files from `alundra-datas-analyser/AlundraTools/AlundraTools/`
  and copies them to the output folder at build time. The field-level list of every input is
  `ai-agent/tasks/project-generator/mapping.md`.

## Which disc is accepted

The French disc only (decision D3; ADR-0141). An image is accepted when both hold (`FrenchDisc.Identify`):

1. `SYSTEM.CNF` exists and its `BOOT` value is exactly `cdrom:\SLES_011.98;1`;
2. the nine input files exist and the SHA-1 of the user data of each (exactly `Size` bytes) equals the value in
   `DiscReference.French` (`FrenchDisc.cs`).

Otherwise the program prints one line on stderr and exits with code 1. The messages are:

- `SYSTEM.CNF not found: this is not a PlayStation game disc with a SYSTEM.CNF; only the French Alundra disc (BOOT cdrom:\SLES_011.98;1) is supported.`
- `SYSTEM.CNF has no BOOT line; only the French Alundra disc (BOOT cdrom:\SLES_011.98;1) is supported.`
- `Unsupported disc: BOOT is '<value>' but 'cdrom:\SLES_011.98;1' is expected; only the French Alundra disc is supported.`
- `Required file '<path>' is not on the disc.`
- `File '<path>' is not the French original: SHA-1 is <found> but <expected> is expected.`
- `Cannot read the disc image: <reason>` (unreadable or malformed image, cue sheet or layout).

Measured on the nine local images in plan task T3.2: only the French image is accepted and the eight others are refused,
among them the Spanish Alundra (BOOT `cdrom:\SLES_012.58;1`, same executables as the French one but different `DATAS.BIN`
and `ETC_RES.R`).

## How it works

`Program.cs` runs these steps in this order.

1. `FrenchDisc.Read`: identification (above) and the bytes of the nine files.
2. `DefaultExtraction.Load` (`AlundraExtraction`): builds the analyser's readers from the bytes (`DatasBin`, `SoundBin`,
   `BalanceBin`, `EtcRes`, `AlunCdExe`, `ClosingExeInspector`, `Font3`) and the `GameEngine`, in the order of the extractor's
   default mode. The readers have byte-array entry points in addition to their path entry points: the old extractor's
   default mode also reads the nine files as bytes (plan T1.3), while the game and the extractor's analysis subcommands
   keep using the path ones.
3. Text and interface data (`TextAndUiData.Create`): glyph records and font page, the window atlas, the memory-card
   frames, the closing images, the loading screen, `BALANCE.BIN`, the sorted ETC strings. These are analyser objects and
   PNG bytes from `ExtractionImages.EncodePng`.
4. Maps (`SpriteFamilyData.Create`): `MapExtraction.ProcessAllMaps` walks the shared Alundra map and the 483 maps once and
   hands each result to the generator's consumer (`SpriteFamilyConsumer`, an `IMapFamilyConsumer`). The generator keeps
   the 484 `GameMap` objects (marked with their sprite-sheet atlas positions), the effect-sheet PNGs, and the Tiled models
   and tileset PNGs. It declines two things through the consumer's options: `WantsTileSheets` is `false` (the map tile
   sheets are neither drawn nor encoded) and `WantsSpriteSheetPngs` is `false` (the sprite sheets are only packed; a sheet
   is drawn and encoded when a writer asks for it: 104 of the 484 are written to the project).
5. Audio (`AudioData.Create`): `AudioExtraction.ComputeSfx` and `AudioExtraction.ComputeBgm` with the PAL tick profile
   (`SequencerTickProfile.PalBinary`). The rendered music samples are held in memory (about 1.3 GB on the French disc,
   plan T5.1a) until the audio writer encodes the WAV files.
6. The phases, copied from the converter (`Phase0.Project` to `Phase9.Effects`, then `Phase8.Verify`): empty project,
   tile maps, cell metadata and navigation, sprites and prefab links, audio, Yarn dialogue and font, player setup, worlds,
   event code and items, user interface, backdrops and effects, then verification. The copied readers and writers read the
   analyser's objects (`TextAndUiData`, `SpriteFamilyData`, `TiledFamilyData`, `AudioData`) instead of the files of
   `data-extracted/`. The copied files kept their namespaces (`AlundraCasaEngineProjectConverter...`) and their paths, but
   not all their content: the readers and writers that used to read `data-extracted/` were adapted family by family (plan
   T4.1 to T8.1), so 28 of the copied files now differ from the converter's (counted on 2026-11-07, including `Program.cs`
   and `CliOptions.cs`, rewritten at the copy in T3.1). `Program.cs` and
   `CliOptions.cs` were rewritten; `FrenchDisc.cs`, `Readers/AudioData.cs`, `Readers/SpriteFamilyData.cs`,
   `Readers/TextAndUiData.cs`, `Readers/TiledFamilyData.cs` and `Readers/TiledTilesetReferenceBuilder.cs` are new. A fix
   made in the converter must be ported by hand to the matching file here, comparing the two versions.
7. Tiled maps go to the engine through its content entry point,
   `EditorAssetImportService.ImportTiledMapContent` (ADR 0078 of the engine): the text of the `.tmj` (a project file,
   serialised by `TiledMapExporter.Serialize`), a resolver that returns an engine tileset object built straight from the
   analyser's tileset model (`Readers/TiledTilesetReferenceBuilder.cs`), and the tileset image bytes. It also serializes the
   tileset model to the `.tsj` named by the project `.tmj`, so external Tiled tools can resolve the companion image.
   The path given to the import for the `.tmj` is logical (`logical-source/map_{id}.tmj`) and is never created.
8. `report.json` is written at the end, with the same phases and counters as the converter's. The extraction and audio
   durations are printed on the console only.

Files of the project that are a direct serialisation of an analyser object, written by the generator itself, are the
exceptions listed in plan task T8.1: `Data/balance.json` (`BalanceBin` without its `FileName` member) and
`Sprites/hero/hero_effects.json` (the effect records with the extractor's JSON options, indented to the depth they had in
`map_alundra.json`; method in `mapping.md`, section 3). The PNG and WAV files of the project are the bytes of the analyser's
encoders, written as they are.

## The old chain and how to compare with it

The old chain (`AlundraDataExtractor`, then `alundra-casaengine-project-converter`) is kept unchanged and is the reference
(ADR-0137). Until it is retired by a later decision, a converter fix must be made in both copies (ADR-0139).

Tools in `ai-agent/tasks/project-generator/tools/` (Python 3, run with `python -I`):

- `manifest.py <tree-dir> <manifest-out>`: SHA-1 of every file of a project (excluding `Alundra.dll`, `Alundra.pdb` at the
  root and `.casaeditor/`); prints the file count and the SHA-1 of the manifest.
- `diff_manifests.py <before> <after>`: lists added, removed and changed paths; by default only `report.json` is allowed to
  differ, otherwise the exit code is 1.
- `compare_reports.py <report-a> <report-b> <out-root-a> <in-root-a> <out-root-b> <in-root-b>`: compares two `report.json`
  after replacing the output and input roots by `<OUT>` and `<IN>` in `Messages`, `Warnings`, `WarningsByCategory` and `Errors`
  and masking only `Metrics.TotalDurationSeconds` and each value of `Metrics.PhaseDurationsSeconds`.
- `ai-agent/tasks/project-generator/run_old_chain.sh <worktree> <work-dir> <run-name>...`: runs the old chain into new
  folders (it refuses an existing one). It expects the extractor built in Release and the converter built in Debug.

At the original comparison, the exclusion set E was `{ report.json }` (measured in plan task T0.2 as the only file that differs between
two complete runs of the old chain). The reference was made from the analyser at `3cde0f8`; `ai-agent/tasks/project-generator/reference.md`
holds the commands, durations and manifests. The measured result at the close of the plan (T8.1): the generator's project and
the old chain's project have the same 24 083 files in the manifest; only `report.json` differs; the two reports are equal
after normalisation. The generator now additionally emits each referenced `.tsj`; the end-to-end test checks its presence and
image reference before excluding this added companion from the historical manifest comparison. The old manifest comparison
tools predate this change and will report these additions.

## Tests

Project `alundra-project-generator.Tests` (xunit). From the repository root:

```text
dotnet build alundra-project-generator.Tests/alundra-project-generator.Tests.csproj -c Release
dotnet test alundra-project-generator.Tests/alundra-project-generator.Tests.csproj -c Release --no-build --blame-hang-timeout 10m --filter "Category!=RealDisc&Category!=Generator"
```

| Category | What it needs | What it checks |
|---|---|---|
| none (unit tests) | nothing | the command line, the disc identification on synthetic data, and each family's readers and writers on objects built by hand |
| `RealDisc` | `PSXDISCIMAGE_REALDISC_PATHS`: the path of a JSON file mapping image ids to image paths (model: `PsxDiscImage.Tests/TestData/real-disc-paths.example.json`) | the nine local images: the French one is accepted, the eight others are refused |
| `Generator` | `ALUNDRA_GENERATOR_IMAGE`: the French `.cue`; `ALUNDRA_GENERATOR_REFERENCE_MANIFEST`: the manifest of the old chain's project, made by `manifest.py` | per-family checks and an end-to-end manifest comparison excluding `report.json` and validated added `.tsj` companions |

The `RealDisc` and `Generator` tests fail, and name what is missing, when a variable, a file or an image id is absent; they are
never skipped. The end-to-end test does not compare `report.json`: `compare_reports.py` does. At the close of T8.1 the unit
tests were 111, the `RealDisc` tests 9 and the `Generator` tests 7, all passing. The `RealDisc` filter is run with
`--filter "Category=RealDisc"` and the `Generator` one with `--filter "Category=Generator"`, both with `--blame-hang-timeout 10m`.

## Measured durations

Reported, not judged (decision D11). These are the figures recorded in the plan, on one machine, one run each, with other
load on it at times:

| Run | Extraction | Conversion or generation | Source |
|---|---|---|---|
| old chain, run 1 | 72.3 s | 65.9 s | `reference.md` |
| old chain, run 2 | 85.4 s | 82.2 s | `reference.md` |
| generator, Release, end of T8.1 | 5.4 s (load, text, maps) | 89.2 s in total, of which 52.3 s for the audio | plan T8.1, `t8.1d` |

The generator's other runs in the plan range from 88.0 s to 221 s in Release and from 355 s to 428 s in Debug, depending on the
task they closed and the load of the machine. The old chain's "extraction" reads an already extracted folder of the disc
files, so its figures do not include reading the image.

## Limits

- The French disc only. Another dump or another version of the game is a new decision (ADR-0141).
- Only the extractor's default mode is in the generator (P10). The analysis modes of the extractor (`--trace-bgm`,
  `--render-bgm`, `--verify-bgm`, `--probe-portraits`, `--extract-movies`, and the others) stay in the old extractor; the XA
  tracks and the movies are not added.
- Defects of the converter are copied as they are, to keep the equality (P9). O1 is fixed in both chains since
  2026-11-07 at the author's request: the report counter `Data.BalanceRecords` counts `EntriesBySpriteIndex` (512 on the
  French disc) instead of a `BalanceRecords` property that the extracted JSON never had (it was always 0). Project A's
  `report.json` of T0.2 therefore differs from a new run by that counter only; the reports of both chains with the fix are
  kept in the work folder (`o1-fix/report-a.json`, `o1-fix/report-b.json`).
- Open point O2: the generator inherits the EPPlus dependency of `AlundraEngine`; EPPlus 8.0.6 declares a license file that
  begins with "Polyform Noncommercial License 1.0.0". Nothing is decided.
- Open point O3: hand-made ISO images with an out-of-range record can stop the program on an unhandled exception.
- Low findings deferred during the plan (priority P3 or P4, none reachable on the French disc or none changing an output):
  see the verification notes of each task in the plan. Examples: some warning texts that cannot trigger on the French disc
  were reworded (a missing intermediate file no longer exists); the second console line about the sound effects is no longer
  printed; three writers (backdrops, user-interface boxes, navigation) encode their PNG before consulting the texture cache.
- The music samples of the whole disc are held in memory during the run (about 1.3 GB).
