#nullable enable
using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Text.Json;
using System.Text.Json.Nodes;
using Alundra.Rendering.Backdrops;
using Alundra.Rendering.Effects;
using CasaEngine.Framework.Assets.Sprites;
using CasaEngine.Framework.Rendering.CellularLayers;
using CasaEngine.Framework.Rendering.EffectQuads;
using CasaEngine.Framework.Rendering.ScrollingLayers;
using Microsoft.Xna.Framework;
using Xunit;

namespace Alundra.Tests.Rendering.Backdrops;

public sealed class BackdropAssetPilotTests
{
    private static readonly JsonSerializerOptions Fields = new() { IncludeFields = true };
    private static readonly Guid CellTexture = Guid.Parse("f8abc3e1-fe4b-55bf-a420-9d37e6972f08");
    private static readonly Guid TileTexture = Guid.Parse("863a0171-0258-5c0d-9811-b9da86632c69");

    [Fact]
    public void HistoricalMap48_PinsInventoryAndCatalogReferences()
    {
        var document = ReadBackdrop();
        Assert.Equal(48, document.MapIndex);
        Assert.True(document.Enabled);
        Assert.Equal(1, document.AnimNum);
        Assert.Equal(2, document.Layers.Count);
        var cell = document.Layers[0];
        Assert.Equal("Cellular", cell.Mode);
        Assert.True(cell.Ground);
        Assert.Equal(2, cell.BlendMode);
        Assert.Equal(120, cell.Cellular!.Cells.Count);
        Assert.All(cell.Cellular.Cells, item => Assert.Equal(4, item.Type));
        Assert.Equal(0, cell.Cellular.CountBase);
        Assert.Equal(120, cell.Cellular.Divisions);
        Assert.Equal(256, document.WaveLut!.Length);
        Assert.Equal(CellTexture.ToString(), document.CellularSheetTextureAssetIds![0]);
        Assert.Equal("Tiles", document.Layers[1].Mode);
        Assert.False(document.Layers[1].Ground);
        Assert.Equal(1, document.Layers[1].BlendMode);
        Assert.Equal(TileTexture.ToString(), document.Layers[1].TextureAssetId);
        Assert.Equal(CellTexture, WrapperId("map-48-cellsheet0.texture"));
        Assert.Equal(TileTexture, WrapperId("map-48-layer1.texture"));

        var cells = Assert.Single(BackdropStage.BuildCellularDefinitions(document));
        var tile = Assert.Single(BackdropStage.BuildDefinitions(document).Layers);
        Assert.Equal(SpritePsxSemiTransparency.Mode1, cells.PsxSemiTransparency);
        Assert.Equal(SpritePsxSemiTransparency.Mode0, tile.PsxSemiTransparency);
    }

    [Fact]
    public void HistoricalMap163_PinsClipsQuadsAndDestroyTick()
    {
        var document = JsonSerializer.Deserialize<EffectDocument>(Read("map-163.effects.json"))!;
        Assert.Equal(163, document.MapIndex);
        Assert.Equal(Guid.Parse("1d63d53c-c074-5b0d-a330-3c96be3cdf0b"), WrapperId("map-163-effectsheet.texture"));
        Assert.Equal(WrapperId("map-163-effectsheet.texture").ToString(), document.SheetTextureAssetId);
        Assert.Equal(4, document.Records.Count);
        Assert.All(document.Records, record => { Assert.Equal(0, record.Effect); Assert.Equal(1, record.Anim); });
        var table = Assert.Single(document.Effects);
        Assert.Equal(3, table.Animations.Count);
        Assert.Equal("Destroy", table.Animations[1].End);
        Assert.Equal(new[] { 10, 1 }, Assert.Single(table.Animations[1].Frames));
        var images = table.ImageSets[1].Images;
        Assert.Equal(2, images.Count);
        Assert.All(images, image => { Assert.True(image.Semi); Assert.Equal(1, image.Abr); });
        Assert.Equal((25, 0, 24, 31), (images[0].U, images[0].V, images[0].W, images[0].H));
        Assert.Equal(new[] { -12, -56, 12, -56, -12, -25, 12, -25 }, images[0].C);
        Assert.Equal((0, 0, 24, 31), (images[1].U, images[1].V, images[1].W, images[1].H));
        Assert.Equal(new[] { -12, -87, 12, -87, -12, -56, 12, -56 }, images[1].C);

        var reservoir = new EffectReservoir(new EffectBank(document, null));
        var slot = reservoir.Create(true, 0, 1, 0, 0, 0)!;
        for (var tick = 0; tick <= 11; tick++)
        {
            reservoir.Tick(false);
            Assert.Equal(tick <= 10, slot.Active);
            if (tick <= 10) Assert.Equal(1, slot.CurrentImageSetIndex);
            if (tick == 0)
            {
                var quads = new List<EffectQuad>();
                EffectQuadBuilder.Build(reservoir.Slots, true, 0, 0, quads);
                Assert.Equal(2, quads.Count);
                Assert.Equal(new Rectangle(25, 0, 24, 31), quads[0].Window);
                Assert.Equal(new Rectangle(0, 0, 24, 31), quads[1].Window);
                Assert.Equal(new Vector2(-12, 56), quads[0].TopLeft);
                Assert.Equal(new Vector2(-12, 87), quads[1].TopLeft);
                Assert.All(quads, quad => Assert.Equal(SpritePsxSemiTransparency.Mode1, quad.Mode));
            }
        }
    }

    [Fact]
    public void AssetRoundTrip_PreservesUnknownFieldsAndAdaptedDefinitionsAndStates()
    {
        var json = JsonNode.Parse(Read("map-48.backdrop.json"))!;
        json["FutureRoot"] = 17;
        json["Layers"]![0]!["FutureLayer"] = "untouched";
        json["Layers"]![0]!["Cellular"]!["Cells"]![0]!["FutureCell"] = true;
        var historical = JsonSerializer.Deserialize<BackdropDocument>(json.ToJsonString())!;
        var asset = BackdropAsset.FromDocument(Guid.Parse("95c8aa4d-f01e-4e16-9c79-16ab07ce5b90"), "map 48", historical);
        asset.Layers[0].Name = "Waves";
        asset.Layers[1].Name = "Background";
        asset = BackdropAsset.Deserialize(asset.Serialize());
        Assert.Empty(asset.Validate(TextureExists));
        Assert.Equal(17, asset.Parameters.Extra!["FutureRoot"].GetInt32());
        Assert.Equal("untouched", asset.Layers[0].Data.Extra!["FutureLayer"].GetString());
        Assert.True(asset.Layers[0].Data.Cellular!.Cells[0].Extra!["FutureCell"].GetBoolean());
        Assert.Equal(120, asset.Layers[0].Data.Cellular!.Divisions);

        var expected = BackdropStage.BuildDefinitions(historical);
        var expectedCells = BackdropStage.BuildCellularDefinitions(historical);
        var actual = BackdropAssetAdapter.Build(asset, TextureExists);
        EqualFields(expected.Layers, actual.Layers);
        EqualFields(expectedCells, actual.Cells);
        EqualFields(expected.Tint, actual.Tint);
        EqualFields(expected.Configuration, actual.Configuration);
        Assert.Equal(historical.WaveLut, actual.WaveLut);

        var scrollA = new ScrollingLayerService();
        var scrollB = new ScrollingLayerService();
        scrollA.SetConfiguration(expected.Configuration);
        scrollB.SetConfiguration(actual.Configuration);
        scrollA.SetLayers(expected.Layers);
        scrollB.SetLayers(actual.Layers);
        var cellA = new CellularLayerService();
        var cellB = new CellularLayerService();
        cellA.SetLayers(expectedCells);
        cellB.SetLayers(actual.Cells);
        cellA.SetWaveLut(historical.WaveLut);
        cellB.SetWaveLut(actual.WaveLut);

        var previous = 0;
        foreach (var tick in new[] { 0, 1, 10, 11, 255, 256, 257 })
        {
            var camera = new Vector3(123 + tick, -45 + tick, 2);
            if (tick == 11) { scrollA.SetLayerActive(1, false); scrollB.SetLayerActive(1, false); cellA.SetLayerActive(0, false); cellB.SetLayerActive(0, false); }
            if (tick == 255) { scrollA.SetLayerActive(1, true); scrollB.SetLayerActive(1, true); cellA.SetLayerActive(0, true); cellB.SetLayerActive(0, true); }
            scrollA.SetFrame((int)camera.X, (int)camera.Y, tick - previous, camera);
            scrollB.SetFrame((int)camera.X, (int)camera.Y, tick - previous, camera);
            cellA.SetFrame((int)camera.X, (int)camera.Y, tick - previous, camera);
            cellB.SetFrame((int)camera.X, (int)camera.Y, tick - previous, camera);
            scrollA.Advance(); scrollB.Advance();
            cellA.Advance(() => 1234); cellB.Advance(() => 1234);
            Assert.True(scrollA.TryGetLayerState(0, out var scrollStateA));
            Assert.True(scrollB.TryGetLayerState(0, out var scrollStateB));
            EqualFields(scrollStateA, scrollStateB);
            Assert.True(cellA.TryGetLayerState(0, out var cellStateA));
            Assert.True(cellB.TryGetLayerState(0, out var cellStateB));
            EqualFields(cellStateA, cellStateB);
            for (var i = 0; i < 120; i++)
            {
                Assert.True(cellA.TryGetCellState(0, i, out var a));
                Assert.True(cellB.TryGetCellState(0, i, out var b));
                EqualFields(a, b);
            }
            previous = tick;
        }
    }

    [Fact]
    public void Validation_RejectsMissingTextureInvalidLutAndOutOfRangePalette()
    {
        var asset = BackdropAsset.FromDocument(Guid.NewGuid(), "map 48", ReadBackdrop());
        Assert.NotEmpty(asset.Validate(_ => false));
        asset.Parameters.WaveLut = new int[255];
        asset.Layers[0].Data.Cellular!.Cells[0].PalDex = 8;
        var errors = asset.Validate(TextureExists);
        Assert.Contains(errors, error => error.Contains("WaveLut"));
        Assert.Contains(errors, error => error.Contains("out of bounds"));
        Assert.Throws<InvalidDataException>(() => BackdropAssetAdapter.Build(asset, TextureExists));
    }

    [Fact]
    public void EditingAndDisablingLayers_RoundTripsWithoutChangingOtherValues()
    {
        var asset = BackdropAsset.FromDocument(Guid.NewGuid(), "map 48", ReadBackdrop());
        var originalId = asset.Id;
        asset.Layers[0].Data.Cellular!.AWaveAmp = 9;
        asset.Layers[1].Enabled = false;
        asset = BackdropAsset.Deserialize(asset.Serialize());
        Assert.Equal(originalId, asset.Id);
        Assert.Equal("map 48", asset.Source);
        Assert.Equal(9, asset.Layers[0].Data.Cellular!.AWaveAmp);
        Assert.Equal(120, asset.Layers[0].Data.Cellular!.Divisions);
        Assert.Equal(TileTexture.ToString(), asset.Layers[1].Data.TextureAssetId);
        var result = BackdropAssetAdapter.Build(asset, TextureExists);
        Assert.Empty(result.Layers);
        Assert.Equal(9, Assert.Single(result.Cells).AWaveAmp);
    }

    [Fact]
    public void SyntheticOverlayAndPeriodicScroll_MatchHistoricalDefinitionsAndState()
    {
        var historical = ReadBackdrop();
        historical.OverlayEnabled = true;
        historical.OverlayColorR = 27;
        historical.OverlayBlendMode = 3;
        var scroll = historical.Layers[1].Scrollar!;
        scroll.ScrollXSpeed = -2;
        scroll.ScrollXPeriod = 3;
        scroll.ScrollYSpeed = 1;
        scroll.ScrollYPeriod = -4;
        var expected = BackdropStage.BuildDefinitions(historical);
        var actual = BackdropAssetAdapter.Build(BackdropAsset.FromDocument(Guid.NewGuid(), "synthetic", historical), TextureExists);
        EqualFields(expected.Layers, actual.Layers);
        EqualFields(expected.Tint, actual.Tint);
        var a = new ScrollingLayerService();
        var b = new ScrollingLayerService();
        a.SetConfiguration(expected.Configuration);
        b.SetConfiguration(actual.Configuration);
        a.SetLayers(expected.Layers);
        b.SetLayers(actual.Layers);
        a.SetFrame(42, -17, 11, new Vector3(42, -17, 1));
        b.SetFrame(42, -17, 11, new Vector3(42, -17, 1));
        a.Advance();
        b.Advance();
        Assert.True(a.TryGetLayerState(0, out var stateA));
        Assert.True(b.TryGetLayerState(0, out var stateB));
        EqualFields(stateA, stateB);
    }

    private static bool TextureExists(Guid id) => id == CellTexture || id == TileTexture;
    private static void EqualFields<T>(T a, T b) => Assert.Equal(JsonSerializer.Serialize(a, Fields), JsonSerializer.Serialize(b, Fields));
    private static BackdropDocument ReadBackdrop() => JsonSerializer.Deserialize<BackdropDocument>(Read("map-48.backdrop.json"))!;
    private static Guid WrapperId(string name) => Guid.Parse(JsonNode.Parse(Read(name))!["id"]!.GetValue<string>());
    private static string Read(string name)
    {
        var directory = new DirectoryInfo(AppContext.BaseDirectory);
        while (directory != null)
        {
            var path = Path.Combine(directory.FullName, "Alundra.Tests", "Fixtures", "BackdropPilot", name);
            if (File.Exists(path)) return File.ReadAllText(path);
            directory = directory.Parent;
        }
        throw new FileNotFoundException(name);
    }
}
