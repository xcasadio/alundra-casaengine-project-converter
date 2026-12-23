#nullable enable
using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Text.Json;
using System.Text.Json.Nodes;
using Alundra.Rendering.Effects;
using Alundra.Tests.Support;
using CasaEngine.Framework.Assets.Sprites;
using CasaEngine.Framework.Rendering.EffectQuads;
using Microsoft.Xna.Framework;
using Xunit;

namespace Alundra.Tests.Rendering.Effects;

public sealed class EffectAssetPilotTests
{
    private static readonly Guid Texture = Guid.Parse("1d63d53c-c074-5b0d-a330-3c96be3cdf0b");
    private static readonly JsonSerializerOptions Fields = new() { IncludeFields = true };
    private static bool TextureExists(Guid id) => id == Texture;

    [Fact]
    public void Map163_RoundTripsUnknownDataAndMatchesHistoricalBankOnEveryTick()
    {
        var json = JsonNode.Parse(ReadFixture())!;
        json["FutureRoot"] = 17;
        json["Records"]![0]!["FutureRecord"] = true;
        json["Effects"]![0]!["FutureTable"] = 18;
        json["Effects"]![0]!["Clips"] = "future source field";
        json["Effects"]![0]!["Animations"]![1]!["FutureClip"] = 19;
        json["Effects"]![0]!["ImageSets"]![1]!["FutureSet"] = 20;
        json["Effects"]![0]!["ImageSets"]![1]!["Images"]![0]!["FutureQuad"] = 21;
        var historical = JsonSerializer.Deserialize<EffectDocument>(json.ToJsonString())!;
        var (asset, records) = EffectAsset.FromDocument(Guid.NewGuid(), "map 163", historical);
        Assert.Single(asset.Tables);
        Assert.Equal(4, records.Count);
        Assert.Equal(3, asset.Tables[0].Clips.Count);
        asset.Tables[0].Clips[1].Name = "Fire";
        asset = EffectAsset.Deserialize(asset.Serialize());
        records = JsonSerializer.Deserialize<List<EffectRecord>>(JsonSerializer.Serialize(records))!;
        Assert.Equal("Fire", asset.Tables[0].Clips[1].Name);
        Assert.Equal(17, asset.SourceExtra!["FutureRoot"].GetInt32());
        Assert.True(records[0].Extra!["FutureRecord"].GetBoolean());
        Assert.Equal(18, asset.Tables[0].SourceExtra!["FutureTable"].GetInt32());
        Assert.Equal("future source field", asset.Tables[0].SourceExtra!["Clips"].GetString());
        Assert.Equal(19, asset.Tables[0].Clips[1].Data.Extra!["FutureClip"].GetInt32());
        Assert.Equal(20, asset.Tables[0].ImageSets[1].Extra!["FutureSet"].GetInt32());
        Assert.Equal(21, asset.Tables[0].ImageSets[1].Images[0].Extra!["FutureQuad"].GetInt32());
        Assert.Empty(asset.Validate(TextureExists));
        var actualBank = EffectAssetAdapter.Build(asset, null, records, TextureExists);
        Assert.Equal(JsonSerializer.Serialize(historical), JsonSerializer.Serialize(actualBank.Map));
        Assert.NotSame(historical.Records[0], records[0]);
        var original = new EffectReservoir(new EffectBank(historical, null));
        var adapted = new EffectReservoir(actualBank);
        for (var i = 0; i < 4; i++) { Assert.NotNull(original.Spawn(i)); Assert.NotNull(adapted.Spawn(i)); }
        for (var tick = 0; tick <= 11; tick++)
        {
            original.Tick(false); adapted.Tick(false);
            Assert.Equal(tick <= 10 ? 4 : 0, adapted.ActiveCount);
            Assert.Equal(original.Slots.Select(s => (s.Active, s.CurrentImageSetIndex)),
                adapted.Slots.Select(s => (s.Active, s.CurrentImageSetIndex)));
            var a = Quads(original);
            var b = Quads(adapted);
            Assert.Equal(JsonSerializer.Serialize(a, Fields), JsonSerializer.Serialize(b, Fields));
            if (tick == 0)
            {
                Assert.Equal(8, b.Count);
                Assert.Equal(new Rectangle(25, 0, 24, 31), b[0].Window);
                Assert.Equal(new Rectangle(0, 0, 24, 31), b[1].Window);
                Assert.All(b, quad => Assert.Equal(SpritePsxSemiTransparency.Mode1, quad.Mode));
            }
        }
    }

    [Fact]
    public void Map163_FixtureAdapterMatchesLoaderFromReferenceExport()
    {
        var historical = EffectBankLoader.Load(SaveGameDirectorTestSupport.FindProjectRoot(), "Inoa (inner)-163");
        Assert.NotNull(historical.Map);
        var fixture = JsonSerializer.Deserialize<EffectDocument>(ReadFixture())!;
        var (asset, records) = EffectAsset.FromDocument(Guid.NewGuid(), "map 163", fixture);
        var adapted = EffectAssetAdapter.Build(asset, null, records, TextureExists);
        Assert.Equal(JsonSerializer.Serialize(historical.Map), JsonSerializer.Serialize(adapted.Map));
        var a = new EffectReservoir(historical);
        var b = new EffectReservoir(adapted);
        for (var i = 0; i < 4; i++) { Assert.NotNull(a.Spawn(i)); Assert.NotNull(b.Spawn(i)); }
        for (var tick = 0; tick <= 11; tick++)
        {
            a.Tick(false); b.Tick(false);
            Assert.Equal(tick <= 10 ? 4 : 0, b.ActiveCount);
            Assert.Equal(a.Slots.Select(s => (s.Active, s.CurrentImageSetIndex)),
                b.Slots.Select(s => (s.Active, s.CurrentImageSetIndex)));
            Assert.Equal(Quads(a), Quads(b));
        }
    }

    [Fact]
    public void Synthetic_GlobalLoopMultiKeyMirrorAndAllAbrModes_MatchHistorical()
    {
        var images = Enumerable.Range(0, 4).Select(abr => new EffectImage
        {
            U = 0, V = 0, W = 8, H = 8, C = new[] { 4, 4, -4, 4, 4, -4, -4, -4 }, Semi = true, Abr = abr,
        }).ToList();
        var document = new EffectDocument
        {
            SheetTextureAssetId = Texture.ToString(),
            Effects = { new EffectTable
            {
                Animations = { new EffectAnimation { End = "Loop", Frames = new[] { new[] { 0, 0 }, new[] { 1, 1 } } } },
                ImageSets = { new EffectImageSet { Images = images }, new EffectImageSet { Images = images } },
            } },
        };
        var (asset, records) = EffectAsset.FromDocument(Guid.NewGuid(), "global", document);
        var historical = new EffectReservoir(new EffectBank(null, document));
        var adapted = new EffectReservoir(EffectAssetAdapter.Build(null, asset, records, TextureExists));
        var first = historical.Create(false, 0, 0, 0, 0, 0)!;
        var second = adapted.Create(false, 0, 0, 0, 0, 0)!;
        for (var tick = 0; tick <= 257; tick++)
        {
            historical.Tick(false); adapted.Tick(false);
            Assert.True(second.Active);
            Assert.Equal(tick < 256 ? 0 : tick == 256 ? 1 : 0, second.CurrentImageSetIndex);
            Assert.Equal(first.CurrentImageSetIndex, second.CurrentImageSetIndex);
            var a = Quads(historical);
            var b = Quads(adapted);
            Assert.Equal(JsonSerializer.Serialize(a, Fields), JsonSerializer.Serialize(b, Fields));
            Assert.Equal(4, b.Count);
            for (var i = 0; i < 4; i++)
            {
                Assert.Equal(new Rectangle(-1, -1, 8, 8), b[i].Window);
                Assert.Equal((SpritePsxSemiTransparency)(i + 1), b[i].Mode);
                Assert.Equal(1, b[i].SheetIndex);
            }
        }
    }

    [Fact]
    public void Validation_RejectsMissingTexturesInvalidIndicesAndDurations()
    {
        var historical = JsonSerializer.Deserialize<EffectDocument>(ReadFixture())!;
        var (asset, records) = EffectAsset.FromDocument(Guid.NewGuid(), "map 163", historical);
        Assert.Contains(asset.Validate(_ => false), e => e.Contains("texture"));
        asset.Tables[0].Clips[1].Data.Frames[0][0] = 256;
        asset.Tables[0].Clips[1].Data.Frames[0][1] = 99;
        var errors = asset.Validate(TextureExists);
        Assert.Contains(errors, e => e.Contains("duration"));
        Assert.Contains(errors, e => e.Contains("image set index"));
        Assert.Throws<InvalidDataException>(() => EffectAssetAdapter.Build(asset, null, records, TextureExists));
        asset.Tables[0].Clips[1].Data.Frames[0] = new[] { 10, 1 };
        records[0].Anim = 3;
        Assert.Throws<InvalidDataException>(() => EffectAssetAdapter.Build(asset, null, records, TextureExists));
    }

    [Fact]
    public void EditingDuration_PreservesSourceAndOtherClips()
    {
        var historical = JsonSerializer.Deserialize<EffectDocument>(ReadFixture())!;
        var (asset, records) = EffectAsset.FromDocument(Guid.NewGuid(), "map 163", historical);
        var id = asset.Id;
        asset.Tables[0].Clips[1].Data.Frames[0][0] = 3;
        asset = EffectAsset.Deserialize(asset.Serialize());
        var bank = EffectAssetAdapter.Build(asset, null, records, TextureExists);
        Assert.Equal(id, asset.Id);
        Assert.Equal("map 163", asset.Source);
        Assert.Equal(Texture.ToString(), bank.Map!.SheetTextureAssetId);
        Assert.Equal(10, historical.Effects[0].Animations[1].Frames[0][0]);
        Assert.Equal(3, bank.Map.Effects[0].Animations[1].Frames[0][0]);
        Assert.Equal(10, bank.Map.Effects[0].Animations[0].Frames[0][0]);
    }

    private static List<EffectQuad> Quads(EffectReservoir reservoir)
    {
        var result = new List<EffectQuad>();
        EffectQuadBuilder.Build(reservoir.Slots, false, 0, 0, result);
        return result;
    }

    private static string ReadFixture()
    {
        var directory = new DirectoryInfo(AppContext.BaseDirectory);
        while (directory != null)
        {
            var path = Path.Combine(directory.FullName, "Alundra.Tests", "Fixtures", "BackdropPilot", "map-163.effects.json");
            if (File.Exists(path)) return File.ReadAllText(path);
            directory = directory.Parent;
        }
        throw new FileNotFoundException("map-163.effects.json");
    }
}
