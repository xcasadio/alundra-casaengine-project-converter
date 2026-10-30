#nullable enable
using System;
using System.Linq;
using CasaEngine.Framework.Assets.TileMap;
using CasaEngine.Framework.Scene.Entities.Components;
using Xunit;
using World = CasaEngine.Framework.Scene.World.World;
using Alundra.Maps;
using Alundra.Tests.Support;

namespace Alundra.Tests.Maps;

/// <summary>
/// E20.e2 T1 (docs/plan-e20-heros.md section 1.27c, (d1), D-E2-4): the effect of the dust of the steps is the byte 0xA of the map header, exported as the property <c>DustEffectId</c> (E20.eC, ADR-0116) and read ONCE at the map load by the world
/// (<see cref="WorldProxy.ResolveDustEffectIndex"/>, <see cref="IScriptHost.DustEffectIndex"/>), as <c>TileCutEffectIndex</c> is. Against the T1 skeleton (the world ignores the property) the tests with another value than 7 are red.
/// </summary>
public sealed class WorldProxyDustEffectTests
{
    private static ArcRun Arc(Action<World>? beforeInitialize = null)
        => new(new ArcSpec("E20e2-d1", "Overworld", "Overworld 3,1-14", Array.Empty<int>(), 8, 6, 0, 2000, RealController: true, Prefabs: true), beforeInitialize);

    private static TileMapData MapWith(string? value)
    {
        var data = new TileMapData();
        if (value != null)
        {
            data.CustomProperties[WorldProxy.DustEffectPropertyName] = value;
        }

        return data;
    }

    private static TileMapData TileMapOf(ArcRun arc) => arc.RealWorld!.Entities.First(e => e.Name == "tileMap").GetComponent<TileMapComponent>()!.TileMapData;

    [Fact]
    public void D1_ResolveDustEffectIndex_ReadsTheProperty_AndFallsBackOnSeven_WhenMissingNotNumericOrNoMap()
    {
        Assert.Equal(9, WorldProxy.ResolveDustEffectIndex(MapWith("9")));
        Assert.Equal(5, WorldProxy.ResolveDustEffectIndex(MapWith("5")));
        Assert.Equal(7, WorldProxy.ResolveDustEffectIndex(MapWith("7")));
        Assert.Equal(7, WorldProxy.ResolveDustEffectIndex(MapWith(null)));
        Assert.Equal(7, WorldProxy.ResolveDustEffectIndex(MapWith("seven")));
        Assert.Equal(7, WorldProxy.ResolveDustEffectIndex(null));
        Assert.Equal("DustEffectId", WorldProxy.DustEffectPropertyName);
        Assert.Equal(7, WorldProxy.DefaultDustEffectIndex);
    }

    [Fact]
    public void D1_TheOldNameOfTheProperty_IsNotRead_TheFallbackWouldHideAWrongName()
    {
        var data = new TileMapData();
        data.CustomProperties["C"] = "9"; // the name of the property before E20.eC.
        Assert.Equal(7, WorldProxy.ResolveDustEffectIndex(data));
        data.CustomProperties[WorldProxy.DustEffectPropertyName] = "9";
        Assert.Equal(9, WorldProxy.ResolveDustEffectIndex(data));
    }

    [Fact]
    public void D1_AHostThatSaysNothing_HasTheEffectSeven_TheDefaultOfTheInterface()
    {
        Assert.Equal(7, new ContactHost().DustEffectIndex);
        Assert.Equal(7, ((IScriptHost)new ContactHost()).DustEffectIndex);
    }

    [Fact]
    public void D1_TheWorldReadsTheRealExportedProperty_DustEffectId_OfTheMap14_ItIsSeven()
    {
        using var arc = Arc();
        var tileMap = TileMapOf(arc);

        Assert.Equal("7", tileMap.CustomProperties[WorldProxy.DustEffectPropertyName]); // the real property, not the fallback.
        Assert.Equal(7, ((IScriptHost)arc.Proxy).DustEffectIndex);
    }

    [Fact]
    public void D1_TheWorldReadsThePropertyOnceAtItsLoad_ThePropertyOfTheMapChangesTheIndex_ALaterChangeDoesNot()
    {
        using var arc = Arc(world => world.Entities.First(e => e.Name == "tileMap").GetComponent<TileMapComponent>()!.TileMapData.CustomProperties[WorldProxy.DustEffectPropertyName] = "9");
        Assert.Equal(9, ((IScriptHost)arc.Proxy).DustEffectIndex);

        TileMapOf(arc).CustomProperties[WorldProxy.DustEffectPropertyName] = "5";
        arc.OneFrame();
        Assert.Equal(9, ((IScriptHost)arc.Proxy).DustEffectIndex);
    }

    [Fact]
    public void D1_TheEffectOfTheCutAndTheEffectOfTheDust_AreTwoDifferentProperties()
    {
        using var arc = Arc(world =>
        {
            var properties = world.Entities.First(e => e.Name == "tileMap").GetComponent<TileMapComponent>()!.TileMapData.CustomProperties;
            properties["DustEffectId"] = "9";
            properties["TileCutEffectId"] = "4";
        });

        Assert.Equal(9, ((IScriptHost)arc.Proxy).DustEffectIndex);
        Assert.Equal(4, ((IScriptHost)arc.Proxy).TileCutEffectIndex);
    }
}
