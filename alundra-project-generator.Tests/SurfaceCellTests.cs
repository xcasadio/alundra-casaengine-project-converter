using AlundraCasaEngineProjectConverter.Readers;
using Newtonsoft.Json.Linq;
using Xunit;

namespace AlundraProjectGenerator.Tests;

public sealed class SurfaceCellTests
{
    [Fact]
    public void Edits_change_only_their_own_bits()
    {
        var cell = new SurfaceCell(0xa5, 0xfd, 0xeb, 0xfe);

        Assert.Equal(new SurfaceCell(0x12, 0xfd, 0xeb, 0xfe), cell.WithHeight(0x12));
        Assert.Equal(new SurfaceCell(0xa5, 0xfe, 0xeb, 0xfe), cell.WithProfile(SlopeProfile.AlongXReversed));
        Assert.Equal(new SurfaceCell(0xa5, 0xfd, 0xe5, 0xfe), cell.WithSurfaceType(2));
        Assert.Equal(new SurfaceCell(0xa5, 0xfd, 0xfb, 0xbf),
            cell.WithRestrictions(PassageRestrictions.ClassA | PassageRestrictions.ClassB));
        Assert.Equal(new SurfaceCell(0xa5, 0xfd, 0xeb, 0xfe), cell);
    }

    [Fact]
    public void Invalid_values_are_rejected_with_named_diagnostics()
    {
        Assert.Equal("height", Assert.Throws<ArgumentOutOfRangeException>(() => new SurfaceCell(256, 0, 0, 0)).ParamName);
        Assert.Equal("slope", Assert.Throws<ArgumentOutOfRangeException>(() => new SurfaceCell(0, -1, 0, 0)).ParamName);
        Assert.Equal("surface", Assert.Throws<ArgumentOutOfRangeException>(() => new SurfaceCell(0, 0, 256, 0)).ParamName);
        Assert.Equal("walkability", Assert.Throws<ArgumentOutOfRangeException>(() => new SurfaceCell(0, 0, 0, -1)).ParamName);
        var cell = new SurfaceCell(0, 0, 0, 0);
        Assert.Equal("height", Assert.Throws<ArgumentOutOfRangeException>(() => cell.WithHeight(-1)).ParamName);
        Assert.Equal("profile", Assert.Throws<ArgumentOutOfRangeException>(() => cell.WithProfile((SlopeProfile)4)).ParamName);
        Assert.Equal("surfaceType", Assert.Throws<ArgumentOutOfRangeException>(() => cell.WithSurfaceType(8)).ParamName);
        Assert.Equal("restrictions", Assert.Throws<ArgumentOutOfRangeException>(() => cell.WithRestrictions((PassageRestrictions)2)).ParamName);
    }

    [Fact]
    public void Raw_values_survive_reading_and_reapplying_every_typed_field()
    {
        for (var value = 0; value <= 255; value++)
        {
            var cell = new SurfaceCell(value, value, value, value);
            Assert.Equal(cell, cell.WithHeight(cell.Height).WithProfile(cell.Profile)
                .WithSurfaceType(cell.SurfaceType).WithRestrictions(cell.Restrictions));
        }
    }

    [RealSurfaceFact]
    [Trait("Category", "TiledAuthoringReal")]
    public void Real_maps_round_trip_all_terrain_bytes()
    {
        var root = Environment.GetEnvironmentVariable("ALUNDRA_PILOT249_REFERENCE")!;
        foreach (var relative in new[]
        {
            @"Maps\Overworld\Overworld 1,0-5\tilemap\Overworld 1,0-5.tileMap",
            @"Maps\Inoa\Inoa (inner)-249\tilemap\Inoa (inner)-249.tileMap",
        })
        {
            var map = JObject.Parse(File.ReadAllText(Path.Combine(root, relative)));
            var cells = JObject.Parse((string)map["custom_properties"]!["AlundraCells"]!);
            Assert.Equal(3120, (int)cells["cell_count"]!);
            var height = (JArray)cells["height"]!;
            var slope = (JArray)cells["slope"]!;
            var surface = (JArray)cells["ground_property"]!;
            var walkability = (JArray)cells["walkability"]!;
            Assert.All(new[] { height, slope, surface, walkability }, column => Assert.Equal(3120, column.Count));
            for (var i = 0; i < 3120; i++)
            {
                var cell = new SurfaceCell((int)height[i]!, (int)slope[i]!, (int)surface[i]!, (int)walkability[i]!);
                var result = cell.WithHeight(cell.Height).WithProfile(cell.Profile)
                    .WithSurfaceType(cell.SurfaceType).WithRestrictions(cell.Restrictions);
                Assert.Equal(((int)height[i]!, (int)slope[i]!, (int)surface[i]!, (int)walkability[i]!),
                    ((int)result.Height, (int)result.RawSlope, (int)result.RawSurface, (int)result.RawWalkability));
            }
        }
    }

    private sealed class RealSurfaceFactAttribute : FactAttribute
    {
        public RealSurfaceFactAttribute()
        {
            if (string.IsNullOrWhiteSpace(Environment.GetEnvironmentVariable("ALUNDRA_PILOT249_REFERENCE")))
                Skip = "Opt-in: set ALUNDRA_PILOT249_REFERENCE to a private export copy.";
        }
    }
}
