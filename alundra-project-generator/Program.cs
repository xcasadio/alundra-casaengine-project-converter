using AlundraCasaEngineProjectConverter;
using AlundraCasaEngineProjectConverter.Readers;
using AlundraCasaEngineProjectConverter.Writers;
using AlundraDataExtractor;
using AlundraEngine.Sound;
using AlundraExtraction;
using AlundraPrefabInspector;
using AlundraProjectGenerator;

if (args.FirstOrDefault() is "--prepare-tiled" or "--reimport-tiled" or "--prepare-tiled-249" or "--reimport-tiled-249")
{
    return TiledAuthoring.Run(args);
}

if (YarnDialoguePublication.TryRun(args, out var publicationExitCode))
{
    return publicationExitCode;
}

// The whole project is generated from the disc image (docs: ai-agent/tasks/project-generator-tasks.md, ADR-0139). The analyser
// objects are read directly (no intermediate JSON, PNG or WAV file, not even in memory); the phases below are the converter's
// Program.cs flow.
var options = CliOptions.Parse(args);
if (options is null)
{
    return 1;
}

if (options.Phase >= 0)
{
    try
    {
        // Phase 0 rebuilds the asset catalog even when --maps excludes the edited map.
        TiledAuthoring.EnsureGenerationTargetIsSafe(options.OutputDirectory);
    }
    catch (Exception exception) when (TiledAuthoring.IsAuthoringError(exception))
    {
        Console.Error.WriteLine($"Cannot generate into '{options.OutputDirectory}': {exception.Message}");
        return 1;
    }
}

if (!File.Exists(options.ImagePath))
{
    Console.Error.WriteLine($"Image file not found: {options.ImagePath}");
    return 1;
}

DiscIdentification disc = FrenchDisc.Read(options.ImagePath);
if (!disc.IsAccepted)
{
    Console.Error.WriteLine(disc.Message);
    return 1;
}

Console.WriteLine("Start generation...");
Console.WriteLine($"Image : {options.ImagePath}");
Console.WriteLine($"Output: {options.OutputDirectory}");

var report = new ConversionReport();
var totalStopwatch = System.Diagnostics.Stopwatch.StartNew();

// The default extraction, from the bytes of the nine disc files. The defaults are those of the reference extraction (Compact
// layouts, PAL tick profile). The durations are printed on the console only: report.json stays equal to the converter's.
// The nine files are loaded once (DefaultExtraction.Load), then, in the order of the extractor's default mode:
//  - the text and interface family is read from the analyser objects of that context (TextAndUiData);
//  - the maps family runs once (SpriteFamilyData.Create): the sprites, effects and portraits objects (the shared Alundra map,
//    the 483 game maps and their sprite and effect sheet PNGs) and the Tiled models and tileset PNGs (TiledFamilyData) are held
//    for the readers and writers;
//  - the sound effects (computed from the context) and the music (computed from the SOUND.BIN bytes) are held as records and
//    samples for the writer (AudioData).
// The generator does not call the text, interface, audio or sprite and effect writes of the extraction at all.
var files = disc.Files!;
var inputs = new DefaultExtractionInputs(
    files.DatasBin, files.BalanceBin, "BALANCE.BIN", files.SoundBin, files.EtcResR, "ETC_RES.R",
    files.AlunCdExe, files.ClosingExe, files.Font3Tim, files.WindCl, files.WindTx);
var extractionStopwatch = System.Diagnostics.Stopwatch.StartNew();
var context = DefaultExtraction.Load(inputs);
using var textAndUi = TextAndUiData.Create(context);
var spriteData = SpriteFamilyData.Create(
    context, TiledTilesetLayoutMode.Compact, SpriteSheetLayoutMode.Compact, Console.WriteLine);
extractionStopwatch.Stop();
Console.WriteLine(
    $"Extraction: shared map and {spriteData.Maps.Count} maps held as objects, " +
    $"{spriteData.Tiled.Count} Tiled maps, {extractionStopwatch.Elapsed.TotalSeconds:F1} s.");

var audioStopwatch = System.Diagnostics.Stopwatch.StartNew();
var audio = AudioData.Create(context, SequencerTickProfile.PalBinary, Console.WriteLine);
audioStopwatch.Stop();
Console.WriteLine(
    $"Audio: {audio.Sfx.Records.Count} sound effect records ({audio.Sfx.Tones.Count} samples), {audio.BgmTracks.Count} music tracks, " +
    $"{audioStopwatch.Elapsed.TotalSeconds:F1} s.");

// maps.json groups map ids into named zones (Maps/{Zone}/{Name}-{id}.*); it ships with the
// generator itself, not with the disc.
var mapsJsonPath = Path.Combine(AppContext.BaseDirectory, "maps.json");
var mapLocations = (IReadOnlyDictionary<int, MapLocation>)new Dictionary<int, MapLocation>();
if (File.Exists(mapsJsonPath))
{
    var mapCatalog = MapCatalogReader.Read(mapsJsonPath);
    mapLocations = mapCatalog.Locations;
    foreach (var warning in mapCatalog.Warnings)
    {
        report.Warnings.Add(warning);
    }
}
else
{
    report.Errors.Add($"maps.json not found at '{mapsJsonPath}'; maps will be placed under 'Uncategorized'.");
}

// Phase 0: bootstrap an empty CasaEngine project.
if (options.Phase >= 0)
{
    report.RunPhase("Phase0.Project", () => ProjectWriter.CreateEmptyProject(options.OutputDirectory, report));
}

// Phase 1: textures, tilesets and tilemaps from the Tiled export.
if (options.Phase >= 1)
{
    report.RunPhase("Phase1.TileMaps", () =>
        TileMapWriter.ConvertMaps(spriteData.Tiled, options.OutputDirectory, options.MapFilter, mapLocations, report));
}

// Phase 2: per-cell gameplay metadata merged into TileMapData.CustomProperties.
if (options.Phase >= 2)
{
    report.RunPhase("Phase2.CellMetadata", () =>
        CellMetadataWriter.ConvertMaps(spriteData, options.OutputDirectory, options.MapFilter, mapLocations, report));

    // E4.a (docs/plan-e4-deplacement-scripte.md, D5): a "Navigation" layer + its shared tileset, for
    // the same maps Phase 2 just wrote AlundraCells onto. Runs from the same phase gate - it
    // read-modify-writes the .tileMap files exactly like Phase 2 does and depends on nothing later.
    report.RunPhase("Phase2.Navigation", () =>
        NavigationWriter.ConvertMaps(spriteData, options.OutputDirectory, options.MapFilter, mapLocations, report));
}

// Phase 3: sprite banks, their animations, and the per-bank entity prefab. Phase 3.5 then links
// every map's "Entities" object-layer records (already written by Phase 1) to the prefab of the
// bank their SpriteTableIndex resolves to - it needs the bank -> prefab id map Phase 3 produces, so
// it must run after it, and it read-modify-writes the .tileMap files the same way Phase 2 does.
var prefabAssetIdsByBankKey = (IReadOnlyDictionary<string, Guid>)new Dictionary<string, Guid>();
if (options.Phase >= 3)
{
    try
    {
        report.RunPhase("Phase3.Sprites", () =>
            prefabAssetIdsByBankKey = SpriteWriter.ConvertSprites(spriteData, options.OutputDirectory, report));
    }
    catch (PrefabOverrideException exception)
    {
        Console.Error.WriteLine(exception.Message);
        report.Errors.Add(exception.Message);
        report.Save(Path.Combine(options.OutputDirectory, "report.json"));
        return 1;
    }
    report.RunPhase("Phase3.PrefabLinks", () =>
        EntityPrefabLinkWriter.LinkMaps(
            spriteData.Tiled, options.OutputDirectory, options.MapFilter, mapLocations,
            prefabAssetIdsByBankKey, report));
    TiledAuthoring.PublishGeneratedMap(options, mapLocations, report);
}

// Phase 4: BGM and SFX preserved as WAV assets plus their manifests, written from the analyser's records and samples.
if (options.Phase >= 4)
{
    report.RunPhase("Phase4.Audio", () =>
        AudioWriter.ConvertAudio(options.OutputDirectory, audio, report));
}

// Phase 5: initialize missing Yarn sources, publish dialogue assets, and convert the bitmap font.
if (options.Phase >= 5)
{
    report.RunPhase("Phase5.Yarn", () =>
        YarnDialogueWriter.ConvertDialogues(
            spriteData, options.OutputDirectory, options.MapFilter, mapLocations, textAndUi.EtcStrings,
            spriteData.AlundraMap.Strings, report, options.YarnSourceDirectory ?? options.OutputDirectory));
    report.RunPhase("Phase5.Font", () =>
        FontWriter.ConvertFont(options.OutputDirectory, textAndUi, report));
}

// Phase 6: the hero's PlayerStartupSettings (.gameMode) and input mapping (.buttonsMapping) - see
// PlayerSetupWriter - then one world per map (tilemap + camera + player start, each pointing at the
// gameMode above), the MapId -> world index, and the raw event bytecode companions. Map
// entities/portals/map events stay in the .tileMap object layers Phase 1 wrote them to - see
// WorldWriter's summary. The gameMode needs the hero prefab's asset id, which only Phase 3 knows, so
// it must run after Phase 3 and before the worlds that reference it. Last, the two raw item tables -
// see ItemsWriter - whose icon index resolves every item to a .sprite Phase 3 already emitted, so it
// reads the asset catalog Phase 3 filled and must run after it too.
var playerStartupSettingsAssetId = Guid.Empty;
if (options.Phase >= 6)
{
    report.RunPhase("Phase6.PlayerSetup", () =>
    {
        playerStartupSettingsAssetId =
            PlayerSetupWriter.WriteGameMode(options.OutputDirectory, prefabAssetIdsByBankKey, report);
        PlayerSetupWriter.WriteButtonsMapping(options.OutputDirectory, report);
    });
    report.RunPhase("Phase6.Worlds", () =>
        WorldWriter.ConvertWorlds(
            spriteData, options.OutputDirectory, options.MapFilter, mapLocations,
            playerStartupSettingsAssetId, report));
    report.RunPhase("Phase6.Events", () =>
        EventCodeWriter.ConvertEvents(spriteData, options.OutputDirectory, options.MapFilter, mapLocations, report));
    report.RunPhase("Phase6.Items", () =>
        ItemsWriter.ConvertItems(options.OutputDirectory, report));
}

// Phase 7: UI sprites, standalone screen textures and the BALANCE.BIN table.
if (options.Phase >= 7)
{
    report.RunPhase("Phase7.Ui", () => UiWriter.ConvertUi(options.OutputDirectory, textAndUi, report));

    // E13.d D3.b (docs/plan-e13d-inventaire.md, D-E13D-13): the main inventory's background boxes, one
    // baked image each, from the analyser's box layout and the wind atlas Phase7.Ui just registered.
    report.RunPhase("Phase7.UiBoxes", () =>
        UiBoxWriter.ConvertUiBoxes(options.OutputDirectory, textAndUi, report));
}

// Phase 9: each map's scrolling background layers (the PSX parallax backdrop), then its effects.
if (options.Phase >= 9)
{
    report.RunPhase("Phase9.Backdrops", () =>
        BackdropWriter.ConvertBackdrops(spriteData, options.OutputDirectory, options.MapFilter, mapLocations, report));

    // E19.g G1: the effects of each map and of the global table (raw companions + effect sheets). After the
    // backdrops, before the verification, which loads the sheets' texture wrappers.
    report.RunPhase("Phase9.Effects", () =>
        EffectWriter.ConvertEffects(spriteData, options.OutputDirectory, options.MapFilter, mapLocations, report));
}

// Phase 8: load every generated asset back through its engine class. On by default - assets that
// only fail at load time are otherwise silently broken until the editor opens them.
var verificationPassed = true;
if (options.Verify)
{
    Console.WriteLine("Verifying generated assets...");
    report.RunPhase("Phase8.Verify", () => verificationPassed = AssetVerifier.Verify(options.OutputDirectory, report, options.IsFullRun));
}

totalStopwatch.Stop();
report.TotalDurationSeconds = totalStopwatch.Elapsed.TotalSeconds;
report.MeasureOutput(options.OutputDirectory);

report.Save(Path.Combine(options.OutputDirectory, "report.json"));
report.PrintSummary();
Console.WriteLine(
    $"  Duration: extraction {extractionStopwatch.Elapsed.TotalSeconds:F1} s, audio {audioStopwatch.Elapsed.TotalSeconds:F1} s, " +
    $"total {totalStopwatch.Elapsed.TotalSeconds:F1} s.");
Console.WriteLine(
    $"  Sprite sheets: {spriteData.Maps.Count + 1} packed, {spriteData.SpriteSheetsEncoded} drawn and encoded (those written to the project).");

if (!options.Verify)
{
    Console.WriteLine("  Verification: SKIPPED (--no-verify)");
}
else if (verificationPassed)
{
    Console.WriteLine(
        $"  Verification: PASSED ({report.Counters.GetValueOrDefault("Verify.Loaded")} loaded, " +
        $"{report.Counters.GetValueOrDefault("Verify.ExistenceChecked")} existence-checked).");
}
else
{
    Console.WriteLine(
        $"  Verification: FAILED ({report.Counters.GetValueOrDefault("Verify.Failed")} assets failed, " +
        $"see report.json).");
}

return report.Errors.Count > 0 ? 1 : 0;
