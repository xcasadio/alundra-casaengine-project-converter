using System.Diagnostics;
using System.Security.Cryptography;
using System.Text;
using System.Text.Json;
using System.Text.RegularExpressions;
using AlundraCasaEngineProjectConverter;
using AlundraCasaEngineProjectConverter.Readers;
using AlundraCasaEngineProjectConverter.Writers;
using AlundraDataExtractor;
using AlundraEngine.DatasBin;
using AlundraExtraction;
using Xunit;
using Xunit.Abstractions;

namespace AlundraProjectGenerator.Tests;

/// <summary>
/// Plan task T6.1b (P8), opt-in like the end-to-end test: the French disc is loaded (DefaultExtraction.Load), the map loop runs
/// once (SpriteFamilyData.Create: map_alundra and the 483 maps), and then
///  - every game map is serialized again at the end and compared with its serialization at the moment of the consumer callback
///    (and, for the 483 maps, with the data/map_{id}.json the store holds): the readers read the objects later than the JSON was
///    made, so they must not have changed;
///  - the sprite and effect sheets of the project (Sprites/Textures/map_*_spritesheet.png, Data/effects/map_alundra_effectsheet.png,
///    the per-map effect sheets) are hashed and compared with the reference manifest (project A, made by the old chain);
///  - Sprites/hero/hero_effects.json (SerializeHeroEffects) is compared with the reference and with the raw text of the array
///    inside the serialized map_alundra, the method of the old chain;
///  - the sprite writer runs into a temporary project and every file it wrote (entities, animations, sprites, textures, the two
///    Data files) is compared with the reference manifest.
/// It fails, never skips, when a variable or file is missing. The files the later phases derive from the family (effect
/// companions, prefab links) are covered by the end-to-end test, which compares the whole project.
/// </summary>
[Trait("Category", "Generator")]
public class SpriteFamilyRealDiscTests
{
    private static readonly Regex SheetFileName = new(@"^map_(alundra|[0-9]+)_(spritesheet|effectsheet)\.png$", RegexOptions.CultureInvariant);

    private readonly ITestOutputHelper _output;

    public SpriteFamilyRealDiscTests(ITestOutputHelper output)
    {
        _output = output;
    }

    [Fact]
    public void Maps_keep_their_state_and_the_files_written_from_the_analyser_objects_equal_project_A_byte_for_byte()
    {
        var imagePath = RequireFile(GeneratorEndToEndTests.ImageVariable, "the French disc image (.cue)");
        var referencePath = RequireFile(GeneratorEndToEndTests.ReferenceManifestVariable, "the reference manifest (manifest.py format)");
        var reference = new Dictionary<string, string>(StringComparer.Ordinal);
        foreach (var line in File.ReadLines(referencePath, Encoding.UTF8).Where(line => line.Length > 0))
        {
            var separator = line.IndexOf("  ", StringComparison.Ordinal);
            Assert.True(separator > 0, $"Malformed manifest line in \"{referencePath}\": \"{line}\".");
            reference[line[(separator + 2)..]] = line[..separator];
        }

        var disc = FrenchDisc.Read(imagePath);
        Assert.True(disc.IsAccepted, disc.Message);
        var files = disc.Files!;
        var context = DefaultExtraction.Load(new DefaultExtractionInputs(
            files.DatasBin, files.BalanceBin, "BALANCE.BIN", files.SoundBin, files.EtcResR, "ETC_RES.R",
            files.AlunCdExe, files.ClosingExe, files.Font3Tim, files.WindCl, files.WindTx));

        var store = new MemorySink(MemorySink.ConvertedFamilies);
        var snapshots = new Dictionary<string, string>(StringComparer.Ordinal);
        var stopwatch = Stopwatch.StartNew();
        var data = SpriteFamilyData.Create(
            context, TiledTilesetLayoutMode.Compact, SpriteSheetLayoutMode.Compact, store, _ => { },
            inner => new SnapshotConsumer(inner, snapshots));
        stopwatch.Stop();
        _output.WriteLine($"Map loop: {stopwatch.Elapsed.TotalSeconds:F1} s ({store.Count} files in the store).");

        Assert.Equal(483, data.Maps.Count);
        Assert.Equal(484, snapshots.Count);
        Assert.NotNull(data.AlundraEffectSheetPng);
        Assert.False(store.ContainsFile("data/map_alundra.json"));
        Assert.False(store.ContainsFile("data/map_0_spritesheet.png"));

        // 1. The state of every game map when the readers get it equals its state when its JSON was serialized.
        stopwatch.Restart();
        var drifts = new List<string>();
        void CheckState(string key, GameMap map)
        {
            var now = Sha1(ExtractionJson.Serialize(map));
            if (now != snapshots[key])
            {
                drifts.Add("DRIFT " + key);
            }
        }

        CheckState("alundra", data.AlundraMap);
        foreach (var (id, mapData) in data.Maps)
        {
            CheckState(id.ToString(), mapData.Map);
            Assert.Equal(snapshots[id.ToString()], Sha1(store.TryGet($"data/map_{id}.json")!));
        }

        _output.WriteLine($"State check (484 serializations): {stopwatch.Elapsed.TotalSeconds:F1} s.");
        Assert.True(drifts.Count == 0, $"{drifts.Count} game map(s) changed after their callback:{Environment.NewLine}" + string.Join(Environment.NewLine, drifts));

        var differences = new List<string>();

        // 2. The sheets.
        var produced = new Dictionary<string, byte[]>(StringComparer.Ordinal)
        {
            ["map_alundra_spritesheet.png"] = data.AlundraSpriteSheetPng,
            ["map_alundra_effectsheet.png"] = data.AlundraEffectSheetPng!,
        };
        foreach (var (id, mapData) in data.Maps)
        {
            produced[SpriteFamilyData.SpriteSheetFileName(id)] = mapData.SpriteSheetPng;
            if (mapData.EffectSheetPng is { } effectSheet)
            {
                produced[SpriteFamilyData.EffectSheetFileName(id)] = effectSheet;
            }
        }

        var sheetsCompared = 0;
        foreach (var (path, expected) in reference.OrderBy(pair => pair.Key, StringComparer.Ordinal))
        {
            var name = path[(path.LastIndexOf('/') + 1)..];
            if (!SheetFileName.IsMatch(name))
            {
                continue;
            }

            sheetsCompared++;
            if (!produced.TryGetValue(name, out var bytes))
            {
                differences.Add("NOT PRODUCED " + path);
            }
            else if (Sha1(bytes) != expected)
            {
                differences.Add("CHANGED " + path);
            }
        }

        Assert.Equal(191, sheetsCompared); // measured in the reference manifest: 1 + 1 + the sprite sheets and effect sheets in use

        // 3. hero_effects.json.
        var heroText = SpriteWriter.SerializeHeroEffects(data.AlundraMap.SpriteInfo!.SpriteEffectRecords);
        Assert.Equal(29, data.AlundraMap.SpriteInfo.SpriteEffectRecords.Length);
        using (var document = JsonDocument.Parse(ExtractionJson.Serialize(data.AlundraMap)))
        {
            var oldChainText = document.RootElement.GetProperty("SpriteInfo").GetProperty("SpriteEffectRecords").GetRawText();
            Assert.Equal(oldChainText, heroText);
        }

        if (!reference.TryGetValue("Sprites/hero/hero_effects.json", out var heroExpected))
        {
            differences.Add("NOT IN REFERENCE Sprites/hero/hero_effects.json");
        }
        else if (Sha1(new UTF8Encoding(false).GetBytes(heroText)) != heroExpected)
        {
            differences.Add("CHANGED Sprites/hero/hero_effects.json");
        }

        // 4. The sprite writer, into a temporary project.
        var outputDirectory = Path.Combine(Path.GetTempPath(), "alundra-generator-sprites-" + Guid.NewGuid().ToString("N"));
        var written = 0;
        try
        {
            var report = new ConversionReport();
            stopwatch.Restart();
            ProjectWriter.CreateEmptyProject(outputDirectory, report);
            SpriteWriter.ConvertSprites(data, outputDirectory, report);
            _output.WriteLine($"Sprite writer: {stopwatch.Elapsed.TotalSeconds:F1} s.");
            Assert.Empty(report.Errors);

            var rootLength = Path.GetFullPath(outputDirectory).TrimEnd('\\', '/').Length + 1;
            foreach (var file in Directory.EnumerateFiles(outputDirectory, "*", SearchOption.AllDirectories))
            {
                var relative = Path.GetFullPath(file)[rootLength..].Replace('\\', '/');
                if (relative.StartsWith(".casaeditor/", StringComparison.Ordinal)
                    || relative is "AssetInfos.json" or "AlundraGame.json" or "report.json")
                {
                    continue; // the catalog and the project file are completed by the other phases
                }

                written++;
                if (!reference.TryGetValue(relative, out var expected))
                {
                    differences.Add("NOT IN REFERENCE " + relative);
                }
                else
                {
                    using var stream = File.OpenRead(file);
                    if (Convert.ToHexString(SHA1.HashData(stream)).ToLowerInvariant() != expected)
                    {
                        differences.Add("CHANGED " + relative);
                    }
                }
            }
        }
        finally
        {
            if (Directory.Exists(outputDirectory))
            {
                Directory.Delete(outputDirectory, recursive: true);
            }
        }

        _output.WriteLine($"Compared {sheetsCompared} sheets, hero_effects.json and {written} files of the sprite writer.");
        Assert.True(written > 1000, $"The sprite writer wrote only {written} comparable files.");
        Assert.True(
            differences.Count == 0,
            $"{differences.Count} file(s) differ from the reference manifest:{Environment.NewLine}" +
            string.Join(Environment.NewLine, differences.Take(60)));
    }

    private static string Sha1(byte[] bytes) => Convert.ToHexString(SHA1.HashData(bytes)).ToLowerInvariant();

    private static string RequireFile(string variable, string what)
    {
        var value = Environment.GetEnvironmentVariable(variable);
        if (string.IsNullOrWhiteSpace(value))
        {
            Assert.Fail($"The environment variable {variable} is not set; set it to {what}.");
        }

        if (!File.Exists(value))
        {
            Assert.Fail($"{variable} names \"{value}\", which does not exist ({what}).");
        }

        return value;
    }

    /// <summary>Delegates everything and records the SHA-1 of each game map's serialization at the moment of its callback.</summary>
    private sealed class SnapshotConsumer : IMapFamilyConsumer
    {
        private readonly IMapFamilyConsumer _inner;
        private readonly Dictionary<string, string> _snapshots;

        public SnapshotConsumer(IMapFamilyConsumer inner, Dictionary<string, string> snapshots)
        {
            _inner = inner;
            _snapshots = snapshots;
        }

        public void AlundraMapSpriteSheet(byte[] png) => _inner.AlundraMapSpriteSheet(png);

        public void AlundraMapEffectSheet(byte[]? png) => _inner.AlundraMapEffectSheet(png);

        public void AlundraMap(GameMap gameMap)
        {
            _snapshots["alundra"] = Sha1(ExtractionJson.Serialize(gameMap));
            _inner.AlundraMap(gameMap);
        }

        public void MapTileSheet(int id, byte[] png) => _inner.MapTileSheet(id, png);

        public void MapSpriteSheet(int id, byte[] png) => _inner.MapSpriteSheet(id, png);

        public void MapEffectSheet(int id, byte[]? png) => _inner.MapEffectSheet(id, png);

        public void Map(int id, GameMap gameMap)
        {
            _snapshots[id.ToString()] = Sha1(ExtractionJson.Serialize(gameMap));
            _inner.Map(id, gameMap);
        }

        public void TiledMap(int id, GameMap gameMap, TiledMapResult tiled) => _inner.TiledMap(id, gameMap, tiled);
    }
}
