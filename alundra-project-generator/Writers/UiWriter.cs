using System.Text;
using System.Text.Json;
using System.Text.Json.Serialization.Metadata;
using AlundraCasaEngineProjectConverter.Readers;
using AlundraEngine.Balance;
using AlundraExtraction;
using CasaEngine.EditorServices;
using CasaEngine.Framework.Assets;
using CasaEngine.Framework.Assets.Sprites;
using CasaEngine.Framework.Configuration;
using Microsoft.Xna.Framework;
using Newtonsoft.Json.Linq;

namespace AlundraCasaEngineProjectConverter.Writers;

/// <summary>
/// Phase 7: UI sprites, the remaining standalone screens, and the BALANCE.BIN table.
///
/// Mapping decisions:
///  - ui/wind.json is a table of 277 crops into the single 256x256 ui/wind.png sheet (window
///    frames, HUD pieces, icons). Each becomes a SpriteData under UI/, all referencing one
///    wind.texture wrapper produced by TextureAssetWriter - the same shape Phase 3 uses for
///    spritesheets. Origin is the crop's own centre (Width/2, Height/2), matching Phase 3, so a
///    flipped UI element mirrors in place.
///  - Sprites are named by their source index (wind_000..wind_276), not by their rectangle:
///    several entries describe the exact same rectangle with the same palette, so a geometry-derived
///    name would collide, and the index is anyway the identity the game itself uses to address a
///    crop. For the same reason no deduplication is done here: two identical rectangles stay two
///    sprites, because a consumer resolving "UI element 42" must find sprite 42.
///  - PaletteIndex has nowhere to live in SpriteData (no custom-properties slot, and the extracted
///    PNG is already colour-resolved RGBA), so the full source table is preserved next to the
///    sprites as UI/wind-sprites.json, keyed by the same index and carrying each sprite's asset id.
///  - All Phase 7 PNGs (wind.png, the 3 memory-card frames, the 13 ending/closing screens and the
///    loading screen) are copied and catalogued under UI/Textures/, keeping the same
///    "<area>/Textures/" convention Phase 3 established with Sprites/Textures/. They get no
///    SpriteData: they are full-screen or full-frame images a UI layer draws directly, and inventing
///    a whole-image sprite for each would add an asset with no information in it.
///  - The BALANCE.BIN table (512 per-level records: Hp, the 11 unnamed Values, the NumAnimVals
///    AnimVals pairs, OffsetToNextLevel, Offset, Next) is written to Data/balance.json with its
///    structure and field names untouched - the fields' meanings are still unknown, so renaming
///    them would destroy the only handle a future gameplay DLL has on them. T4.1b: the file is the
///    BalanceBin object serialized directly (the extractor's options, <see cref="ExtractionJson.Options"/>)
///    without its FileName member, the same bytes as the former recopy of data/BALANCE.BIN.json. The member is
///    dropped because it is the name of the .BIN on the extractor's own machine, i.e. provenance of the
///    extraction rather than game data, and keeping it would make the converter's output depend on where
///    the extraction happened.
///  - The looping UI animations the screens name (cursor, magic pip, coin) are written from those sprites by
///    <see cref="UiAnimationWriter"/>, under UI/Animations/.
///  - UI/Screens/ holds screens versioned in git (parent ADR-0002): never written here, only catalogued again
///    on every export, since AssetInfos.json is rebuilt from scratch.
/// </summary>
public static class UiWriter
{
    private const string UiRelativeDirectory = "UI";
    private const string DataRelativeDirectory = "Data";
    private static readonly string UiTexturesRelativeDirectory = Path.Combine("UI", "Textures");
    private static readonly string ScreensRelativeDirectory = Path.Combine("UI", "Screens");

    // The versioned screen that replaces the engine's built-in dialogue box (engine setting DialogueScreenAsset).
    private static readonly string DialogueScreenRelativePath = Path.Combine(ScreensRelativeDirectory, "DialogueScreen.uiscreen");

    private static readonly JsonSerializerOptions SerializerOptions = new()
    {
        PropertyNamingPolicy = JsonNamingPolicy.SnakeCaseLower,
        WriteIndented = true,
    };

    // T4.1b, the one project file of this family that is the serialization of an analyser object (T8.1 exception list):
    // the extractor's options with the FileName member of BalanceBin removed.
    private static readonly JsonSerializerOptions BalanceSerializerOptions = CreateBalanceSerializerOptions();

    public static void ConvertUi(string outputDirectory, TextAndUiData data, ConversionReport report)
    {
        var textureAssetIdsBySourcePath = new Dictionary<string, Guid>(StringComparer.OrdinalIgnoreCase);

        var writtenWindIndices = ConvertWindSprites(outputDirectory, data, textureAssetIdsBySourcePath, report);
        UiAnimationWriter.WriteUiAnimations(outputDirectory, writtenWindIndices, report);
        RegisterVersionedScreens(outputDirectory, report);
        CopyStandaloneTextures(outputDirectory, data, textureAssetIdsBySourcePath, report);
        ConvertBalance(outputDirectory, data.Balance, report);

        EditorAssetCatalogService.Save();
        report.Increment("Assets.UiTexture", textureAssetIdsBySourcePath.Count);
    }

    /// <returns>The wind.json indices whose sprite was written (empty when the table is missing).</returns>
    private static HashSet<int> ConvertWindSprites(
        string outputDirectory,
        TextAndUiData data,
        Dictionary<string, Guid> textureAssetIdsBySourcePath,
        ConversionReport report)
    {
        Guid textureAssetId;
        try
        {
            textureAssetId = TextureAssetWriter.EnsureTexture(
                "ui/wind.png", "wind.png", data.WindPng, UiTexturesRelativeDirectory, outputDirectory, textureAssetIdsBySourcePath);
        }
        catch (Exception exception)
        {
            report.Errors.Add($"UI: failed to import wind.png - {exception.Message}");
            return new HashSet<int>();
        }

        var entries = UiSpriteReader.Read(data.WindTiles);
        Directory.CreateDirectory(Path.Combine(outputDirectory, UiRelativeDirectory));

        var companionEntries = new List<UiSpriteManifestEntry>(entries.Count);
        var writtenIndices = new HashSet<int>();

        foreach (var entry in entries)
        {
            var spriteData = new SpriteData(WindSpriteId(entry.Index))
            {
                SpriteSheetAssetId = textureAssetId,
                PositionInTexture = new Rectangle(entry.U0, entry.V0, entry.Width, entry.Height),
                Origin = new Point(entry.Width / 2, entry.Height / 2),
                Name = $"wind_{entry.Index:D3}",
            };
            spriteData.FileName = Path.Combine(UiRelativeDirectory, $"{spriteData.Name}.sprite");

            EditorAssetWriterService.SaveAsset(spriteData.FileName, spriteData);
            EditorAssetCatalogService.Add(new AssetInfo(spriteData.Id)
            {
                Name = spriteData.Name,
                FileName = spriteData.FileName,
            });
            writtenIndices.Add(entry.Index);

            companionEntries.Add(new UiSpriteManifestEntry
            {
                Index = entry.Index,
                Name = spriteData.Name,
                AssetId = spriteData.Id,
                U0 = entry.U0,
                V0 = entry.V0,
                Width = entry.Width,
                Height = entry.Height,
                PaletteIndex = entry.PaletteIndex,
            });
        }

        File.WriteAllText(
            Path.Combine(outputDirectory, UiRelativeDirectory, "wind-sprites.json"),
            JsonSerializer.Serialize(companionEntries, SerializerOptions));

        report.Increment("Assets.UiSprite", entries.Count);
        return writtenIndices;
    }

    /// <summary>The id of the wind_NNN sprite for a wind.json index - stable across exports.</summary>
    public static Guid WindSpriteId(int index) => Ids.For($"sprite-ui:wind_{index}");

    /// <summary>
    /// Catalogues the screens versioned in the project under UI/Screens/ (parent ADR-0002). Those files are
    /// authored in git, not generated: the converter never writes there, but it rebuilds AssetInfos.json from
    /// scratch on every export (ProjectWriter.CreateEmptyProject), so each .uiscreen must be registered again,
    /// with the id its envelope carries. Only the .uiscreen is catalogued, as RPGDemo does: the .xaml and the
    /// design-time data file are files the envelope names, not assets. The project file is pointed at
    /// UI/Screens/DialogueScreen.uiscreen, when it is there, as the replacement of the engine's dialogue box.
    /// </summary>
    private static void RegisterVersionedScreens(string outputDirectory, ConversionReport report)
    {
        var screensDirectory = Path.Combine(outputDirectory, ScreensRelativeDirectory);
        if (!Directory.Exists(screensDirectory))
        {
            return;
        }

        var screenPaths = Directory
            .EnumerateFiles(screensDirectory, "*" + Constants.FileNameExtensions.UIScreen, SearchOption.AllDirectories)
            .OrderBy(path => path, StringComparer.Ordinal);

        var registered = 0;
        foreach (var screenPath in screenPaths)
        {
            var relativePath = Path.GetRelativePath(outputDirectory, screenPath);
            try
            {
                var envelope = JObject.Parse(File.ReadAllText(screenPath));
                if (!Guid.TryParse(envelope["id"]?.ToString(), out var screenId) || screenId == Guid.Empty)
                {
                    report.Errors.Add($"UI: versioned screen '{relativePath}' has no valid 'id'; not catalogued.");
                    continue;
                }

                var name = envelope["name"]?.ToString();
                EditorAssetCatalogService.Add(new AssetInfo(screenId)
                {
                    Name = string.IsNullOrWhiteSpace(name) ? Path.GetFileNameWithoutExtension(screenPath) : name,
                    FileName = relativePath,
                });
                registered++;

                if (string.Equals(relativePath, DialogueScreenRelativePath, StringComparison.Ordinal))
                {
                    ProjectWriter.SetDialogueScreenAsset(outputDirectory, screenId, report);
                }
            }
            catch (Exception exception)
            {
                report.Errors.Add($"UI: versioned screen '{relativePath}' could not be read - {exception.Message}");
            }
        }

        report.Increment("Assets.UiScreen", registered);
    }

    // The standalone PNGs, in the order the folder listings gave them: memory card frames, closing images (each by ordinal
    // file name), then the loading screen. The bytes are the extractor's encoder output (TextAndUiData).
    private static void CopyStandaloneTextures(
        string outputDirectory,
        TextAndUiData data,
        Dictionary<string, Guid> textureAssetIdsBySourcePath,
        ConversionReport report)
    {
        var textures = new List<(string Directory, NamedPng Png)>();
        textures.AddRange(data.MemoryCardPngs.OrderBy(png => png.FileName, StringComparer.Ordinal).Select(png => ("memorycard", png)));
        textures.AddRange(data.ClosingPngs.OrderBy(png => png.FileName, StringComparer.Ordinal).Select(png => ("closing", png)));
        textures.Add(("data", new NamedPng("loading_screen.png", data.LoadingScreenPng)));

        foreach (var (directory, png) in textures)
        {
            var cacheKey = $"{directory}/{png.FileName}";
            try
            {
                TextureAssetWriter.EnsureTexture(
                    cacheKey, png.FileName, png.Bytes, UiTexturesRelativeDirectory, outputDirectory, textureAssetIdsBySourcePath);
            }
            catch (Exception exception)
            {
                report.Errors.Add($"UI: failed to import '{cacheKey}' - {exception.Message}");
            }
        }
    }

    private static JsonSerializerOptions CreateBalanceSerializerOptions()
    {
        var options = new JsonSerializerOptions(ExtractionJson.Options)
        {
            TypeInfoResolver = new DefaultJsonTypeInfoResolver
            {
                Modifiers =
                {
                    typeInfo =>
                    {
                        if (typeInfo.Type == typeof(BalanceBin))
                        {
                            typeInfo.Properties.Remove(typeInfo.Properties.Single(property => property.Name == nameof(BalanceBin.FileName)));
                        }
                    },
                },
            },
        };
        return options;
    }

    /// <summary>
    /// The bytes of Data/balance.json: the BalanceBin object serialized with the extractor's options, FileName left out, in UTF-8
    /// without a byte order mark and without a trailing newline (as the former Utf8JsonWriter output).
    /// </summary>
    public static byte[] SerializeBalance(BalanceBin balance) =>
        new UTF8Encoding(false).GetBytes(JsonSerializer.Serialize(balance, BalanceSerializerOptions));

    private static void ConvertBalance(string outputDirectory, BalanceBin balance, ConversionReport report)
    {
        var targetDirectory = Path.Combine(outputDirectory, DataRelativeDirectory);
        Directory.CreateDirectory(targetDirectory);

        File.WriteAllBytes(Path.Combine(targetDirectory, "balance.json"), SerializeBalance(balance));

        // O1 (plan "Points ouverts", P9): the former code counted the elements of a "BalanceRecords" property, which the
        // extracted JSON never had (BalanceBin's list is EntriesBySpriteIndex), so the counter was always 0. The defect is
        // kept as it is, for the equality of report.json: the counter stays 0.
        const int balanceRecordsCounter = 0;
        report.Increment("Data.BalanceRecords", balanceRecordsCounter);
        report.Messages.Add(
            "Data/balance.json is a structured recopy of BALANCE.BIN.json with unknown field names kept; "
            + "only the top-level 'FileName' was dropped (an absolute path from the extractor's machine, "
            + "which would make the output machine-dependent).");
    }

    /// <summary>
    /// One row of UI/wind-sprites.json: the source record plus the sprite it produced, so a
    /// consumer can go from a game UI index to both the asset and the data SpriteData cannot hold.
    /// </summary>
    private sealed class UiSpriteManifestEntry
    {
        public int Index { get; set; }
        public string Name { get; set; } = string.Empty;
        public Guid AssetId { get; set; }
        public int U0 { get; set; }
        public int V0 { get; set; }
        public int Width { get; set; }
        public int Height { get; set; }
        public int PaletteIndex { get; set; }
    }
}
