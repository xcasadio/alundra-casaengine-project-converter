# T0.3 — Contract from the converter inputs to the analyser objects (analyser `3cde0f8`)

All analyser references are at `3cde0f8`, read in the worktree clone `alundra-datas-analyser/AlundraTools/` (abbreviated
`AT/`); converter references are in `alundra-casaengine-project-converter/` (abbreviated `C/`). Between the analyser copy
read during discovery (`ec80ab1`) and `3cde0f8`, only `AT/AlundraDataExtractor/Program.cs` changed
(`git diff --stat ec80ab1 3cde0f8`), so `GameMapHelper.cs`, `TiledMapExporter.cs` and the `AlundraEngine` lines below
were re-read at `3cde0f8`. Measurements come from `tools/measure_reference.py` over the T0.2 reference
(`data-extracted-1`, project A); their output is kept in the work folder (`t0.2/measure-reference.txt`) and summarised in
section 4.

## 1. Inputs

The extractor's default mode reads nine disc files and one repository file; the converter reads twelve repository files
outside `data-extracted/`. No other disc file is read in the default mode.

| Input | Kind | Read at (`3cde0f8`) | Opened by | Reaches the generator by |
|---|---|---|---|---|
| `DATA/DATAS.BIN` | disc | `AT/AlundraDataExtractor/Program.cs:729`; `AT/AlundraEngine/DatasBin/DatasBin.cs:18` (ctor), `:57` (`OpenBin` reopens per use) | `DatasBin(path)` | bytes from the image (`PsxDiscImage`), byte entry point of T1.3 |
| `DATA/BALANCE.BIN` | disc | `Program.cs:730`; `AT/AlundraEngine/Balance/BalanceBin.cs:17` | `BalanceBin(path)` | bytes from the image |
| `DATA/SOUND.BIN` | disc | `Program.cs:731`; `ExtractDataFromBgm` (called at `Program.cs:160` with the path) opens a new `SoundBin` to count the tracks (`:221`) and one per track (`:236`); `AT/AlundraEngine/Sound/SoundBin.cs:51`, `:92` | `SoundBin(path)` | bytes from the image |
| `DATA/ETC_RES.R` | disc | `Program.cs:733-736` (`PathHelper.GetEtcFileName`, `AT/AlundraEngine/Editor/PathHelper.cs:8`: first `DATA/*.R`; a name containing `usa` selects `EtcResUsa`, else `EtcResR`); `AT/AlundraEngine/Etc/EtcResR.cs:7`, `:15` | `EtcResR(path)` | bytes from the image; the French disc has a single `*.R` in `DATA` (`ETC_RES.R`, step-1 image listing), so the choice is deterministic for D3 |
| `ALUN_CD.EXE` | disc | `Program.cs:147`; `AT/AlundraEngine/Editor/AlunCdExe.cs:16-18`, fixed offsets `:23`, `:28` | `AlunCdExe(gamePath)` | bytes from the image |
| `CLOSING.EXE` | disc | `Program.cs:148`; `AT/AlundraEngine/Closing/ClosingExeInspector.cs:54-55` | `ClosingExeInspector(gamePath)` | bytes from the image |
| `TAKI/SCREEN/FONT3.TIM` | disc | `Program.cs:732` (`Font3` on `DATA/../TAKI\SCREEN`); `AT/AlundraEngine/Text/Font3.cs:20-22`, `:143`; `AT/AlundraEngine/Graphics/TimLoader.cs:10-11`; `Program.cs:1315-1317` (`LoadTimRaw`) | `Font3(folder)`, `TimLoader` | bytes from the image |
| `TAKI/SCREEN/WIND.CL` | disc | `Font3.cs:118` (`LoadPalette`); `Program.cs:1318` (CLUT entry 8) | `Font3`, extractor | bytes from the image (read twice today) |
| `TAKI/SCREEN/WIND.TX` | disc | `Font3.cs:138` (`LoadImage`) | `Font3` | bytes from the image |
| `EntityNames.csv` | repository | `AT/AlundraEngine/EntityNames.cs:19-22` (working directory first, then `AppContext.BaseDirectory`), loaded by `GameEngine.cs:87` | `EntityNames.Load` | the tracked `AT/AlundraTools/EntityNames.csv` copied beside the generator executable (the converter already links it, `C/alundra-casaengine-project-converter.csproj`) |
| `maps.json` | repository | `C/Program.cs:26`, `C/Readers/MapCatalogReader.cs:86-98` (`JsonDocument.Parse`) | converter | copied like today (csproj `None Include`, lines 20-22) |
| 11 CSVs of `AT/AlundraTools/` (`EntityNames`, `MapMusicIndex`, `FontCharWidths`, `FontGlyphTable`, `EtcIndexTable`, `MapSoundGroupIndex`, `ItemsProperties`, `ItemPortrait`, `ItemDropProperties`, `UiBoxes`, `UiBoxCells`) | repository | `C/alundra-casaengine-project-converter.csproj:25-88`; read from `AppContext.BaseDirectory` (e.g. `C/Writers/WorldWriter.cs:546`, `:586`, `C/Writers/FontWriter.cs:155`, `:178`, `C/Writers/ItemsWriter.cs:53`, `:62`, `:99`) | converter catalog readers | linked like today; `MapMusicIndex.csv` and `MapSoundGroupIndex.csv` are **inputs** (read by `MusicIndexCatalogReader` and `MapSoundGroupIndexCatalogReader`; `WorldWriter` writes `Maps/music-index.json` and `Maps/sound-group-index.json` from them); no analyser code writes them (grep, critic) |

Note: the extracted folder `Alundra (France)_extracted/DATA` also holds a `BALANCE.BIN.json` that is not on the disc
(`ls`); the extractor does not read it, and the generator reads the disc.

## 2. Correspondence

### 2.1 Serialization rule

Every JSON file the converter reads from `data-extracted/` is a `System.Text.Json` serialization of analyser objects, so
a JSON property path read by the converter is the member chain of the serialized object, with these options:

| Intermediate | Serialized object | Written at | Options |
|---|---|---|---|
| `data/map_{id}.json` (483, `0`–`482`) | `GameMap` (`AT/AlundraEngine/DatasBin/GameMap.cs`) | `Program.cs:1636` (`SaveMap`, loop `:1591`) | `_jsonSerializerOptions` = `{ WriteIndented = true, IncludeFields = true }` (`Program.cs:18`) + `ByteArrayAsNumbersConverter` (`Program.cs:80`, every `byte[]` as a number array); no naming policy (PascalCase member names); `[JsonIgnore]` attributes apply (e.g. `GameMap.cs:33`, `WhenWritingNull`) |
| `data/map_alundra.json` | `GameMap` of the shared Alundra bank | `Program.cs:1618` (`SaveAlundraMap`) | same |
| `data/BALANCE.BIN.json` | `BalanceBin` | `Program.cs:1300-1305` | same |
| `data/ETC_RES.R.json` | `EtcResR.StringByIndex` sorted by key, as a dictionary | `Program.cs:1563-1570` | same; keys are integers written in numeric order (measured) |
| `ui/font3.json` | 256 `FontCharTile` (Code, X, Y, Width, Height, Palette = 8) in code order | `Program.cs:1347-1357` | same |
| `ui/wind.json` | `SpriteSheetTile` set, `OrderBy(U0).ThenBy(V0)` | `Program.cs:1360-1366` | same |
| `sound/bgm.json` | `BgmExportRecord` list (`TickRate` omitted when null) | `Program.cs:163-167`, written in `ExtractDataFromBgm` | same |
| `sound/sfx.json` | SFX export records | `Program.cs:641` | same |
| `data/tiled/map_{id}.tmj`, `_tileset.tsj`, `.alundra.json` | `TiledMapExporter` documents | `AT/AlundraDataExtractor/TiledMapExporter.cs:23-42` | `TiledJsonOptions` = `{ WriteIndented = true, DefaultIgnoreCondition = WhenWritingNull }` (`TiledMapExporter.cs:17-21`); `[JsonPropertyName]` names |

### 2.2 What each converter file reads

Generated by `tools/converter_reads.py` over `C/` (string literals only, comments excluded). The middle column lists the
property names the file uses; the last column lists the `data-extracted/` names it builds paths from. Files with neither
are absent. Indexer accesses (`["x"]`) cover writes too, so output-side names (for example in `TextureAssetWriter`,
`PlayerSetupWriter`) also appear; they are not inputs.

| Converter file | JSON property names used (GetProperty/TryGetProperty/Value reads, and ["x"] indexers, which also cover writes) | data-extracted names in string literals |
|---|---|---|
| `AssetVerifier.cs` | Verify.Assets, Verify.LoadableFilesOnDisk, Verify.TilemapPngsMissingWrapper, Verify.UncataloguedFiles, anim2d, asset_infos, buttonsmapping, dialogue, entity, gamemode, sprite, texture, tilemap, tileset, uiscreen, world | — |
| `Readers/BackdropReader.cs` | Cells, Cellulars, HasGraphics, Infos, LayerInfos, ModeLayer, PaletteWords, ScrollParameters, Scrollars | — |
| `Readers/CellMetadataReader.cs` | Cells, Flags, GroundProperty, Height, Map, MapTiles, Offset, Palette, Slope, Tile, TileId, Tiles, Walkability, WallTiles, WallTilesOffset, Width | — |
| `Readers/EffectBankReader.cs` | Images, SpriteInfo | — |
| `Readers/EventCodeReader.cs` | EventCodes, Header, SpriteInfo | — |
| `Readers/MapCatalogReader.cs` | id, name | `map_{id}`, `{FileBaseName}.tmj` |
| `Readers/SoundManifestReader.cs` | Tones | — |
| `Readers/SpriteBankReader.cs` | AnimSets, AtlasX, AtlasY, CollisionData, Delay, Depth, DepthSortValue, Frames, Header, Height, Images, IsZForceApplied, OffsetX, OffsetY, OffsetZ, Palette, PreloadedAnims, Sector5Id, Sheight, Signature, SizeX, SizeY, SizeZ, SpriteInfo, SpriteRecords, SpriteTable, Spritesheet, Swidth, TransformIndexLow, Width, X1, X2, X3, X4, Y1, Y2, Y3, Y4 | `data`, `map_alundra.json`, `map_alundra.json bank source not found at '{alundraPath}'.`, `map_alundra_spritesheet.png`, `map_{mapIndex}.json`, `map_{mapIndex}: native map file not found at '{mapPath}'.`, `map_{mapIndex}: the non-null SpriteRecords indices [{string.Join(`, `map_{mapIndex}_spritesheet.png` |
| `Readers/StringTableReader.cs` | Strings | — |
| `Readers/TileSetGidMapReader.cs` | firstgid, id, name, properties, tiles, tilesets, value | — |
| `Writers/AudioWriter.cs` | — | `bgm`, `bgm.json`, `sfx`, `sfx.json`, `sound` |
| `Writers/BackdropWriter.cs` | — | `data`, `map_{mapIndex}.json`, `map_{mapIndex}: backdrop layer {layer.LayerId} has graphics but its tile grid offset `, `map_{mapIndex}: failed to read backdrop - {exception.Message}`, `map_{mapIndex}: native map file not found at '{nativeMapPath}'.` |
| `Writers/CellMetadataWriter.cs` | — | `data`, `map_{mapIndex}.alundra.json`, `map_{mapIndex}.json`, `map_{mapIndex}.tmj`, `map_{mapIndex}: closure invariant violated - plane {plane} at ({x},{y}) still holds a `, `map_{mapIndex}: companion file not found at '{companionPath}'.`, `map_{mapIndex}: failed to compute wall placements - {exception.Message}`, `map_{mapIndex}: failed to read cell metadata - {exception.Message}`, `map_{mapIndex}: floor placement count mismatch - emitted {floorDocument.Count}, `, `map_{mapIndex}: floor placement verification failed - could not read plane {plane} at ({x},{y}) `, `map_{mapIndex}: floor placement verification failed - predicted plane {plane} does not `, `map_{mapIndex}: floor placement verification failed at plane {plane} ({x},{y}) for cell `, `map_{mapIndex}: native map file not found at '{nativeMapPath}'.`, `map_{mapIndex}: tileMap asset not found at '{tileMapFullPath}' (run Phase 1 first).`, `map_{mapIndex}: tileset or Tiled map not found; AlundraWallPlacements not written.`, `map_{mapIndex}: wall placement count mismatch - emitted {document.Count}, `, `map_{mapIndex}: wall placement verification failed - could not read plane {plane} at ({x},{y}) `, `map_{mapIndex}: wall placement verification failed - predicted plane {plane} does not `, `map_{mapIndex}: wall placement verification failed at plane {plane} ({x},{y}) for cell `, `map_{mapIndex}_tileset.tsj`, `tiled` |
| `Writers/EffectWriter.cs` | — | `data`, `map_alundra.json`, `map_alundra: effect sheet not found at '{sheetPath}'.`, `map_alundra: effects - {error}`, `map_alundra: failed to read effects - {exception.Message}`, `map_alundra_effectsheet.png`, `map_{mapIndex}.json`, `map_{mapIndex}: effect record {index} (flags 0x{record.Flags:X2}) names effect {record.Effect} `, `map_{mapIndex}: effect sheet not found at '{sheetPath}'.`, `map_{mapIndex}: effects - {error}`, `map_{mapIndex}: failed to read effects - {exception.Message}`, `map_{mapIndex}: native map file not found at '{nativeMapPath}'.`, `map_{mapIndex}_effectsheet.png` |
| `Writers/EntityPrefabLinkWriter.cs` | — | `map_{mapIndex}: tileMap asset not found at '{tileMapFullPath}' (run Phase 1 first).`, `map_{mapIndex}: {record.Name}: SpriteTableIndex {spriteTableIndex} ` |
| `Writers/EventCodeWriter.cs` | — | `data`, `map_{mapIndex}.json`, `map_{mapIndex}: failed to read event codes - {exception.Message}`, `map_{mapIndex}: native map file not found at '{nativeMapPath}'.` |
| `Writers/FontWriter.cs` | Code, Height, Palette, Width, X, Y | `Font: failed to import font3.png - {exception.Message}`, `falling back to the rectangle of its ui/font3.json record.`, `font3.json`, `font3.png`, `page id=0 file=\"Textures/font3.png\"`, `rectangle of its ui/font3.json record.`, `ui` |
| `Writers/MapDiscovery.cs` | — | `data`, `map_*.tmj`, `tiled` |
| `Writers/NavigationWriter.cs` | collision, collision_type, custom_properties, h, id, is_breakable, location, name, sprite_sheet_asset_id, tile_size, tile_sources, tiles, type, w, x, y, z_offset | `data`, `map_{mapIndex}.alundra.json`, `map_{mapIndex}.json`, `map_{mapIndex}: failed to read cell metadata for navigation - {exception.Message}`, `map_{mapIndex}: navigation cell count mismatch - tileMap is {mapWidth}x{mapHeight} `, `map_{mapIndex}: tileMap asset not found at '{tileMapFullPath}' (run Phase 1 first).`, `tiled` |
| `Writers/PlayerSetupWriter.cs` | alternative_key_button, analog_axis, button_behavior, buttons, dead_zone, default_pawn_asset_id, game_pad_button, game_pad_number, hud_classClass, id, input_device, invert, key, key_button, mouse_button, name, player_controller_class | — |
| `Writers/ProjectWriter.cs` | Assets, DialogueScreenAsset, FirstWorldLoaded, IsAudioMuted, ProjectFiles | — |
| `Writers/SpriteWriter.cs` | SpriteEffectRecords, SpriteInfo | `Hero SpriteEffectRecords not found in map_alundra.json.`, `data`, `map_alundra.json`, `map_alundra.json carries no {SpriteBankReader.InventoryPortraitPropertyName}: ` |
| `Writers/TextureAssetWriter.cs` | a, address_u, address_v, address_w, b, border_color, comparison_function, filter_mode, g, id, max_anisotropy, max_mip_level, mip_map_level_of_detail_bias, name, r, sampler_state, texture_asset_id, texture_filter | — |
| `Writers/TileMapWriter.cs` | image, source, tilesets | `data`, `map_{mapIndex}`, `map_{mapIndex}.tmj`, `map_{mapIndex}: Phase 1 asset id pre-seeding skipped - {skipReason}.`, `map_{mapIndex}: Tiled import failed - {exception.Message}`, `map_{mapIndex}: not listed in maps.json; placed under 'Uncategorized'.`, `map_{mapIndex}: source Tiled map not found at '{sourceTmjPath}'.`, `map_{mapIndex}: {warning}`, `tiled` |
| `Writers/UiBoxBaker.cs` | — | `{where}: tile ({cell.U0}, {cell.V0}, {cell.W}x{cell.H}, palette {cell.Clut}) is not in wind.json.` |
| `Writers/UiBoxWriter.cs` | — | `ui`, `wind.json`, `wind.png` |
| `Writers/UiWriter.cs` | BalanceRecords, id, name | `BALANCE.BIN.json`, `Data/balance.json is a structured recopy of BALANCE.BIN.json with unknown field names kept; `, `UI: failed to import wind.png - {exception.Message}`, `closing`, `data`, `loading_screen.png`, `memorycard`, `ui`, `wind.json`, `wind.png` |
| `Writers/WorldWriter.cs` | DestMapId, Entities, Info, IsEnabled, MapEvents, Portals, Records, SpriteInfo, asset_id, children_component, components, entity, entity_references, gameplay_mode_asset_id, h, id, initial_local_transform, local_transform, max_depth, min_depth, name, pixel_snap, player_startup_settings_asset_id, position, root_component, rotation, scale, script_class_name, space_policy, target, tile_map_data_asset_id, type, view_distance, viewport, w, x, y, z, zoom | `data`, `map_{mapIndex}.json`, `map_{mapIndex}: failed to count world objects - {exception.Message}`, `map_{mapIndex}: failed to reload '{tileMapRelativePath}' - {exception.Message}`, `map_{mapIndex}: native map file not found at '{nativeMapPath}'; world object counters skipped.`, `map_{mapIndex}: tileMap asset not found at '{tileMapFullPath}' (run Phase 1 first); no world written.` |
| `Writers/YarnDialogueWriter.cs` | id | `ETC_RES.R.json`, `Yarn: map_{mapIndex}: failed to read strings - {exception.Message}`, `Yarn: map_{mapIndex}: native map file not found at '{mapJsonPath}'.`, `Yarn: map_{mapIndex}: no 'Strings' array in '{mapJsonPath}'.`, `data`, `map_alundra.json`, `map_{mapIndex}`, `map_{mapIndex}.json` |

### 2.3 Values computed only when an intermediate file is written

The generator must compute these with the same code (moved into `AlundraExtraction`, T1.2), not read them back:

- **Tiled export**: tileset entries sorted by raw tile id, distinct, `0xFFFF` dropped (`TiledMapExporter.cs:914-927`);
  Compact layout of 16 columns (`:993-1012`; measured: 483 tilesets, all 16 columns); render planes by first free plane
  (`:338-358`); animation durations `round(frames × 1000 / fps)`, at least 1 ms (`:198-206`), with fps = 50 for the French
  `EtcResR` (`Program.cs:155`); cell `Flags` = `MapTile.Flags`, a computed `uint` (`TiledMapExporter.cs:601`, `:664`;
  measured maximum 1 006 899 265, below `int.MaxValue`, maximum `Height` 60); `WallTilesOffset` doubled at read time
  (`AT/AlundraEngine/DatasBin/MapTile.cs:40-44`).
- **Sprite and effect sheets**: `GameMapHelper.SaveSpriteSheet` (`AT/AlundraDataExtractor/GameMapHelper.cs:128`) and
  `SaveEffectSheet` (`:315`) set `AtlasX`/`AtlasY` (`:166-167`) before the map is serialized (`:122`, `:307`), so the
  native map JSON carries atlas positions that exist only after packing; pixel conversion and PNG in `SaveWordCanvas`
  (`:199-223`).
- **Event codes**: `SpriteInfoHeader.EventCodesFSize` is overwritten while `SpriteInfoEventCodes` is built
  (`AT/AlundraEngine/DatasBin/SpriteInfoEventCodes.cs:87`).
- **Music**: render, crossfade (`Program.cs:459-475`), statistics and loop points (`Program.cs:279-280`), WAV only for
  audible tracks (`Program.cs:248-286`); measured: 45 entries, all with `TickRate` 49.761, 45 WAV files.
- **Sound effects**: file names `sfx_{id:D4}[_{tone}].wav` (`Program.cs:575`), skip reasons (`Program.cs:596-598`);
  measured: 961 entries, 91 with a skip reason.
- **Interface**: wind tile order `OrderBy(U0).ThenBy(V0)` (`Program.cs:1365`; measured 277 tiles, all `(U0, V0)`
  distinct, so the `HashSet` order never decides); ETC keys `OrderBy(Key)` (`Program.cs:1568`; measured 916 keys, 562
  null, numeric order); font3 records in code order (`Program.cs:1349-1357`), `font3.png` decoded with CLUT 8
  (`Program.cs:1342`).

## 3. Output bytes

Files that end up in the project as they were written by the extractor (the converter copies them, or the engine import
copies them), and the encoder that produces their bytes:

| Intermediate | In the project | Encoder and options | Evidence |
|---|---|---|---|
| `data/tiled/map_{id}.tmj` | copied by `C/Writers/TileMapWriter.cs:61`, then imported | `TiledJsonOptions` | `TiledMapExporter.cs:17-21`, `:41` |
| `data/tiled/map_{id}_tileset.png` | copied by the engine import (`EditorAssetImportService.cs:703`) | `Bitmap.Save(…, ImageFormat.Png)` | `TiledMapExporter.cs:105-117` |
| `data/map_alundra_spritesheet.png`, `map_{id}_spritesheet.png`, `…_effectsheet.png` | copied by `C/Writers/TextureAssetWriter.cs:49` | `SaveWordCanvas`, `Bitmap.Save(…, Png)`, `Format32bppArgb` | `GameMapHelper.cs:199-223` |
| `ui/font3.png`, `ui/wind.png`, `data/loading_screen.png`, `memorycard/memorycardframe{1,2,3}.png`, `closing/closing_NN.png` | copied by `TextureAssetWriter.cs:49` | `Bitmap.Save(…, Png)` | `Program.cs:1286-1298`, `:1342-1345`, `:1574` |
| `sound/bgm/bgm_NNN.wav` | copied by `C/Writers/AudioWriter.cs:169` | `WriteStereoWav`: 44-byte RIFF header, PCM 16-bit stereo, 44 100 Hz (measured on `bgm_001.wav`) | `Program.cs:276`, `:948-969` |
| `sound/sfx/sfx_*.wav` | copied by `AudioWriter.cs:169` | `SoundBin.WriteWavFile(pcm, 0, len, rate, false, 0x7F, 0x7F)`, mono PCM 16-bit | `Program.cs:576-578` |
| `$.SpriteInfo.SpriteEffectRecords` of `data/map_alundra.json` | `Sprites/hero/hero_effects.json`, the raw text of that element (`C/Writers/SpriteWriter.cs:1127-1140`, `GetRawText()`) | `_jsonSerializerOptions` of `map_alundra.json` | `Program.cs:18`, `:80`, `:1618` |

`hero_effects.json` method (for T6.1): the element is an array at depth 2 (root object › `SpriteInfo` object ›
`SpriteEffectRecords`), so its inner lines carry the indentation of that depth. Measured: the 29 records serialized with a
2-space indent, every line after the first then prefixed with 4 spaces, give exactly the text of project A's
`hero_effects.json` — checked with Python's `json.dumps(indent=2)` as a proxy;
T6.1 proves the C# implementation (the extractor's options) byte for byte against project A.
Correction (2026-11-07, T6.1): the file has **CRLF** line ends, 2 109 309 bytes (2 045 180 characters of text plus 64 129
CR, counted on the raw bytes of `t0.2/project-1`). The first measurement said LF because `measure_reference.py` read the
file in Python text mode, which turns CRLF into LF before the comparison; the script now reads it with `newline=""`. The
C# serializer writes `Environment.NewLine` on Windows, so the T6.1 output matches A's bytes.

## 4. Measurements (`tools/measure_reference.py`, T0.2 reference)

| Question | Result |
|---|---|
| Native maps | `map_0.json` … `map_482.json`, contiguous, and `map_alundra.json` |
| Cell `Height ≥ 128`, `Flags > int.MaxValue` | no: max `Height` 60, max `Flags` 1 006 899 265 over 1 506 960 cells |
| `Frames` longer than `NumberOfFrames` | none over 92 452 objects |
| Tileset layout | Compact: 483 tilesets with 16 columns |
| CSV rows | `MapMusicIndex.csv` 484 lines, `MapSoundGroupIndex.csv` 484, `EntityNames.csv` 513, `EtcIndexTable.csv` 1025 (non-empty lines, header included) |
| Music manifest | 45 entries, all with `TickRate` 49.761; 45 WAV files, each named in `bgm.json` |
| Sound effects manifest | 961 entries, 91 with a skip reason |
| Wind tiles | 277, all `(U0, V0)` distinct, in `(U0, V0)` order |
| ETC table | 916 keys, 562 null, numeric order |
| `hero_effects.json` | method above, equal byte for byte (Python proxy) |

## 5. Points carried forward

- A USA disc would give `data/ETC_USA.R.json`, which the converter does not read (`C/Writers/YarnDialogueWriter.cs:227`
  names `ETC_RES.R.json`): out of scope (D3, France only).
- `PathHelper.GetEtcFileName` takes the first `DATA/*.R` returned by `Directory.GetFiles` (`PathHelper.cs:8`); with the
  French disc there is one such file, so the result is deterministic; the generator reads `DATA/ETC_RES.R` by name.
- The converter's own outputs derived from these inputs (asset ids, origins, Yarn text, font metrics) are computed by the
  copied converter code from the same values; they are covered by the end-to-end equality, not listed here.
