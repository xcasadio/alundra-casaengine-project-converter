using System.Diagnostics;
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
/// Plan task T8.1 recovery (P8), opt-in like the end-to-end test: the French disc is loaded and the map loop runs once with the
/// generator's consumer, which takes the sprite sheets packed but not encoded. Then
///  - for all 484 sheets (map_alundra and the 483 maps), the bytes the deferred sheet gives after the loop equal the bytes the
///    extractor's own eager path (SpriteExtraction.ComputeSpriteSheetPng: pack, draw, encode, run at the map's callback) gives;
///  - the loop itself encodes nothing, and a run of the sprite writer encodes exactly the sheets it writes to the project.
/// It fails, never skips, when a variable or file is missing.
/// </summary>
[Trait("Category", "Generator")]
public class SpriteSheetLazinessRealDiscTests
{
    private readonly ITestOutputHelper _output;

    public SpriteSheetLazinessRealDiscTests(ITestOutputHelper output)
    {
        _output = output;
    }

    [Fact]
    public void Deferred_sprite_sheets_equal_the_eager_ones_and_only_the_written_sheets_are_encoded()
    {
        var imagePath = Environment.GetEnvironmentVariable(GeneratorEndToEndTests.ImageVariable);
        if (string.IsNullOrWhiteSpace(imagePath) || !File.Exists(imagePath))
        {
            Assert.Fail($"The environment variable {GeneratorEndToEndTests.ImageVariable} must name the French disc image (.cue).");
        }

        var disc = FrenchDisc.Read(imagePath);
        Assert.True(disc.IsAccepted, disc.Message);
        var files = disc.Files!;
        var context = DefaultExtraction.Load(new DefaultExtractionInputs(
            files.DatasBin, files.BalanceBin, "BALANCE.BIN", files.SoundBin, files.EtcResR, "ETC_RES.R",
            files.AlunCdExe, files.ClosingExe, files.Font3Tim, files.WindCl, files.WindTx));

        var eager = new Dictionary<string, byte[]>(StringComparer.Ordinal);
        var deferred = new Dictionary<string, DeferredSpriteSheet>(StringComparer.Ordinal);
        var stopwatch = Stopwatch.StartNew();
        var data = SpriteFamilyData.Create(
            context, TiledTilesetLayoutMode.Compact, SpriteSheetLayoutMode.Compact, _ => { },
            inner => new ComparingConsumer(inner, eager, deferred));
        _output.WriteLine($"Map loop (deferred sheets + eager computation of each): {stopwatch.Elapsed.TotalSeconds:F1} s.");

        Assert.Equal(484, eager.Count);
        Assert.Equal(484, deferred.Count);
        Assert.Equal(0, data.SpriteSheetsEncoded); // the loop encoded no sheet for the generator

        stopwatch.Restart();
        var differences = new List<string>();
        foreach (var (key, sheet) in deferred)
        {
            if (!eager[key].AsSpan().SequenceEqual(sheet.EncodePng()))
            {
                differences.Add(key);
            }
        }

        _output.WriteLine($"Deferred encoding of 484 sheets and comparison: {stopwatch.Elapsed.TotalSeconds:F1} s.");
        Assert.True(differences.Count == 0, $"{differences.Count} deferred sheet(s) differ from the eager bytes: {string.Join(", ", differences.Take(20))}");

        var outputDirectory = Path.Combine(Path.GetTempPath(), "alundra-generator-lazy-" + Guid.NewGuid().ToString("N"));
        try
        {
            var report = new ConversionReport();
            stopwatch.Restart();
            ProjectWriter.CreateEmptyProject(outputDirectory, report);
            SpriteWriter.ConvertSprites(data, outputDirectory, report);
            _output.WriteLine($"Sprite writer: {stopwatch.Elapsed.TotalSeconds:F1} s.");
            Assert.Empty(report.Errors);

            var written = Directory.GetFiles(Path.Combine(outputDirectory, "Sprites", "Textures"), "*_spritesheet.png").Length;
            _output.WriteLine($"Sprite sheets: 484 packed, {data.SpriteSheetsEncoded} encoded during the writer run, {written} written to the project.");
            Assert.True(written > 0 && written < 484, $"Unexpected number of written sprite sheets: {written}.");
            Assert.Equal(written, data.SpriteSheetsEncoded);
        }
        finally
        {
            if (Directory.Exists(outputDirectory))
            {
                Directory.Delete(outputDirectory, recursive: true);
            }
        }
    }

    /// <summary>
    /// Forwards to the generator's consumer, keeps the deferred sheets, and computes for each the extractor's eager bytes at the
    /// callback of its map (the packing the deferred sheet stands for has run; the eager call packs again, which stamps the same values).
    /// </summary>
    private sealed class ComparingConsumer : IMapFamilyConsumer
    {
        private readonly IMapFamilyConsumer _inner;
        private readonly Dictionary<string, byte[]> _eager;
        private readonly Dictionary<string, DeferredSpriteSheet> _deferred;

        public ComparingConsumer(IMapFamilyConsumer inner, Dictionary<string, byte[]> eager, Dictionary<string, DeferredSpriteSheet> deferred)
        {
            _inner = inner;
            _eager = eager;
            _deferred = deferred;
        }

        public bool WantsSpriteSheetPngs => _inner.WantsSpriteSheetPngs;

        public bool WantsTileSheets => _inner.WantsTileSheets;

        public void AlundraMapSpriteSheet(byte[] png) => _inner.AlundraMapSpriteSheet(png);

        public void AlundraMapSpriteSheetDeferred(DeferredSpriteSheet sheet)
        {
            _deferred["alundra"] = sheet;
            _inner.AlundraMapSpriteSheetDeferred(sheet);
        }

        public void AlundraMapEffectSheet(byte[]? png) => _inner.AlundraMapEffectSheet(png);

        public void AlundraMap(GameMap gameMap)
        {
            _eager["alundra"] = SpriteExtraction.ComputeSpriteSheetPng(gameMap, SpriteSheetLayoutMode.Compact);
            _inner.AlundraMap(gameMap);
        }

        public void MapSpriteSheet(int id, byte[] png) => _inner.MapSpriteSheet(id, png);

        public void MapSpriteSheetDeferred(int id, DeferredSpriteSheet sheet)
        {
            _deferred[id.ToString()] = sheet;
            _inner.MapSpriteSheetDeferred(id, sheet);
        }

        public void MapEffectSheet(int id, byte[]? png) => _inner.MapEffectSheet(id, png);

        public void Map(int id, GameMap gameMap)
        {
            _eager[id.ToString()] = SpriteExtraction.ComputeSpriteSheetPng(gameMap, SpriteSheetLayoutMode.Compact);
            _inner.Map(id, gameMap);
        }

        public void TiledMap(int id, GameMap gameMap, TiledMapResult tiled) => _inner.TiledMap(id, gameMap, tiled);
    }
}
