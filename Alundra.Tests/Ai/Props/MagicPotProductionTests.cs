#nullable enable
using System;
using System.Collections.Generic;
using System.Linq;
using Xunit;
using Alundra.Ai;
using Alundra.Ai.Props;
using Alundra.Events;
using Alundra.Hero;
using Alundra.Rendering.Effects;
using Alundra.SaveGames;
using Alundra.Session;
using Alundra.Tests.Audio;
using Alundra.Tests.Support;
using Alundra.Transitions;
using Alundra.UI.Inventory;

namespace Alundra.Tests.Ai.Props;

/// <summary>
/// E20.h3d T2, phase B (docs/plan-e20-heros.md section 1.30.4b, the tests of production (p1) to (p3)): the magic pot through the PRODUCTION path, with nothing registered by the bench (no <see cref="MagicPotRun.Wire"/>): the enrolment of (A, 20) and (C, 74) in <see cref="NativeSpriteRegistry.CreateForProduction"/>. They are RED before the phase B (the registry holds neither key, the pot born by the load is not marked, the awakening makes no spark)
/// and green after it. (p1) the registry holds the two keys for the sprite type 0x199 alone; (p2) the bean of h3c thrown on the pot of the real map 144 wakes it and the pot, by its own C74, makes the sparks of the awakening; (p3) after the load of the map 144 by the cell of the preset the pot is marked (D-H3D-5) and the chest of the record 43 is not.
/// </summary>
[Collection(MusicPlayerSingletonCollection.Name)]
public sealed class MagicPotProductionTests : IDisposable
{
    public MagicPotProductionTests() => Reset();

    public void Dispose() => Reset();

    private static void Reset()
    {
        PlayerManager.ItemStartForTests = null;
        PlayerManager.ItemDriverForTests = null;
        PlayerManager.ItemCancelForTests = null;
        EventProgramRunner.NativeSpriteTypeFilterForTests = null;
        NativeEffects.CreatedForTests = null;
        GameState.Instance.ResetForTests();
        WarpDirector.Instance.ResetForTests();
        InventoryDirector.Instance.ResetForTests();
    }

    /// <summary>The real map 144 from the cell of the preset <c>haricots-m144</c>, the handlers of production only: no frame has run.</summary>
    private static ArcRun Real144(string name)
    {
        Assert.True(TestSaves.TryFind("haricots-m144", out var preset));
        var p = preset!;
        var spec = new ArcSpec("E20h3d-" + name, "Magyscar Entrance", "Magyscar Entrance-144", Array.Empty<int>(), 0, 0, 0, 3000, RealController: true, Prefabs: true,
            Arrival: new ArcArrival((p.TileX * 24 + 12) << 16, (p.TileY * 16 + 8) << 16, p.TileZ << 20, GameState.ResetAnimationId, 0));
        var arc = new ArcRun(spec);
        arc.Runner.NativeHandlersEnabled = true;
        return arc;
    }

    [Fact]
    public void P1_TheRegistryOfProduction_HoldsA20AndC74_ForTheSpriteType0x199Alone()
    {
        var registry = NativeSpriteRegistry.CreateForProduction();

        Assert.Equal(new[] { (ScriptHelper.ProgramALoad, 20), (ScriptHelper.ProgramCTick, 74) }, MagicPotAi.Keys.ToArray());
        Assert.Equal(0x199, MagicPotAi.SpriteType);
        foreach (var (slot, code) in MagicPotAi.Keys)
        {
            Assert.True(registry.TryGet(slot, code, 0x199, out var handler), $"({slot}, {code}) for the type 0x199");
            Assert.NotNull(handler);
            Assert.All(Enumerable.Range(0, 0x400).Where(type => type != 0x199), type => Assert.False(registry.TryGet(slot, code, type, out _), $"({slot}, {code}) for the type {type}"));
        }
    }

    [Theory]
    [InlineData(0)]
    [InlineData(1)]
    public void P2_TheBeanThrownOnThePotOfTheRealMap144_WakesItAndThePotMakesItsSparks_ByTheRegistryOfProductionAlone(int upFrames)
    {
        using var a = Real144("p2");
        var pot = a.Entities.First(e => e.SpriteType == MagicPotAi.SpriteType);
        for (var i = 0; i < 4; i++) a.OneFrame();
        a.Give(0x1F);
        a.SetItem(0x1F);
        if (upFrames == 0) a.Hero.TargetDirection = 16;
        else { a.HoldDirections(PadState.Up); for (var i = 0; i < upFrames; i++) a.OneFrame(); a.ReleaseDirections(); a.OneFrame(); }
        a.Press(PadState.Circle);
        for (var i = 0; i < 45; i++) a.OneFrame();
        Assert.Equal(0u, pot.TargetAnimationId);
        a.Press(PadState.Square);

        // from the frame where the pot is awake (animation 1, 22 ticks), count the sparks (effect 14) the stage receives for the first time.
        var seen = new HashSet<(int Index, int Generation)>();
        var sparks = 0;
        var awakeTicks = 0;
        for (var i = 0; i < 120; i++)
        {
            a.OneFrame();
            var awake = pot.TargetAnimationId == 1;
            awakeTicks += awake ? 1 : 0;
            if (a.Proxy.EffectStage is { } stage)
            {
                foreach (var slot in stage.Reservoir.ActiveSlots)
                {
                    if (seen.Add((slot.Index, slot.Generation)) && awake && slot.TargetEffect == 14)
                    {
                        sparks++;
                    }
                }
            }
        }

        Assert.Equal(22, awakeTicks);
        Assert.InRange(sparks, 5, 6); // one spark every fourth counter over the 22 ticks of the awakening.
        Assert.Equal(2u, pot.TargetAnimationId);
    }

    [Fact]
    public void P3_AfterTheLoadOfTheMap144_ThePotIsMarkedByItsOwnA20_AndTheChestOfTheRecord43IsNot()
    {
        using var a = Real144("p3");
        var pot = a.Entities.First(e => e.SpriteType == MagicPotAi.SpriteType);
        var chest = a.EntityByRecord(43)!;
        Assert.NotNull(chest);
        Assert.NotEqual(MagicPotAi.SpriteType, chest.SpriteType);
        Assert.False(pot.HasLogicalZ); // born by the load, no frame yet: the marker is A20's, run at the head of the first tick.
        Assert.False(chest.HasLogicalZ);

        a.OneFrame();

        Assert.True(pot.HasLogicalZ);
        Assert.Equal(16u * 65536, MagicPotVector.RestOf(pot));
        Assert.False(chest.HasLogicalZ);
    }

    [Fact]
    public void P4_AfterTheLoadOfTheMap60_ThePotsUnderMapPrograms_AreNotMarked_ButTheirRestIsWritten()
    {
        var spec = new ArcSpec("E20h3d-p4", "Torla Buggy_ with bar music and random texts", "Torla Buggy_ with bar music and random texts (early version of Torla)-60", Array.Empty<int>(), 0, 0, 0, 2000, RealController: true, Prefabs: true,
            Arrival: new ArcArrival(660 << 16, 200 << 16, 3 << 20, GameState.ResetAnimationId, 0));
        using var a = new ArcRun(spec);
        a.Runner.NativeHandlersEnabled = true;
        var pots = a.Entities.Where(e => e.SpriteType == MagicPotAi.SpriteType).ToList();
        Assert.Equal(6, pots.Count);
        Assert.All(pots, p => Assert.NotEqual(0, p.ProgramIndexes[ScriptHelper.ProgramCTick] & 0x7f)); // D-H3D-5: the C program is the map's.

        a.OneFrame();
        a.OneFrame();

        Assert.All(pots, p => Assert.False(p.HasLogicalZ));
        Assert.All(pots, p => Assert.Equal((uint)p.PosZ, MagicPotVector.RestOf(p))); // A20 still ran: the rest word is written.
    }
}
