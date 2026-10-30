#nullable enable
using System.IO;
using CasaEngine.Framework.Assets.TileMap;
using Newtonsoft.Json.Linq;
using Xunit;
using Alundra.Tests.Support;

namespace Alundra.Tests.ExportGuards;

/// <summary>
/// E20.eC T6 guard on the REAL export (D-E20-90 (1), precedent ADR-0079): the byte 0xA of the header of a map is exported under the name <c>DustEffectId</c> (the effect of the dust of the steps and of the landing), no more under the raw name <c>C</c>.
/// The byte is 7 on the 483 maps. The name is a literal here: the DLL has no constant yet, E20.e2 can take one over. The three maps are the ones the guard of <c>TileCutEffectId</c> uses: 10, 14 and 16. A missing file FAILS, never skips.
/// </summary>
public sealed class DustEffectIdExportGuardTests
{
    private const string DustEffectPropertyName = "DustEffectId";

    [Theory]
    [InlineData("Overworld", "Overworld 2,1-10")]
    [InlineData("Overworld", "Overworld 3,1-14")]
    [InlineData("Overworld", "Overworld 3,3-16")]
    public void TheTileMapOfTheMap_CarriesDustEffectId_AndNoRawC(string folder, string name)
    {
        var path = Path.Combine(SaveGameDirectorTestSupport.FindProjectRoot(), "Maps", folder, name, "tilemap", name + ".tileMap");
        Assert.True(File.Exists(path), $"DustEffectIdExportGuardTests: the exported tile map is missing: '{path}'");
        var tileMapData = new TileMapData();
        tileMapData.Load(JObject.Parse(File.ReadAllText(path)));

        Assert.True(tileMapData.CustomProperties.TryGetValue(DustEffectPropertyName, out var value), $"'{name}' has no property '{DustEffectPropertyName}'");
        Assert.Equal("7", value);
        Assert.False(tileMapData.CustomProperties.ContainsKey("C"), $"'{name}' still carries the raw name 'C'");
    }
}
