#nullable enable
using System;
using System.Linq;
using Xunit;
using Alundra.Entities;
using Alundra.SaveGames;
using Alundra.Tests.Support;
using Alundra.Ai;
using Alundra.Ai.Items;
using Alundra.Events;
using Alundra.Hero;
using Alundra.Rendering.Effects;
using Alundra.Session;
using Alundra.Tests.Audio;
using Alundra.Transitions;
using Alundra.UI.Inventory;

namespace Alundra.Tests.Ai.Items;

/// <summary>
/// E20.h3c T2, phase B (docs/plan-e20-heros.md section 1.30.4a, the tests of production (p1) and (p2); (p3), the preset <c>haricots-m144</c>, is <c>TestSavesTests.TheBeansPreset_...</c>): the beans through the PRODUCTION path, with no seam of the tests and nothing registered by the bench: the three entries <c>0x1F</c> of the seams of the item in use in
/// <see cref="PlayerManager"/> (the start, the driver, the cancellation) and the enrolment of (C, 73) and (E, 21) in <see cref="NativeSpriteRegistry.CreateForProduction"/>. They are RED before the phase B (the entry of the object is the stub of h0a: the Circle starts nothing, and the registry holds neither key) and green after it.
/// (p1) Rond with the beans: the whole key of <c>beans_basic.txt</c> of (w1), tick by tick, read by the same function; (p2) the registry of production holds (C, 73) and (E, 21) for the sprite type 1 of the global page and for no other type.
/// </summary>
[Collection(MusicPlayerSingletonCollection.Name)]
public sealed class BeansProductionTests : IDisposable
{
    public BeansProductionTests() => Reset();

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

    [Fact]
    public void P1_RondWithTheBeans_TheKeyOfW1HoldsThroughTheEntriesOfTheObjectAndTheRegistryOfProduction_NoSeamNothingRegisteredByTheBench()
    {
        using var run = new BombHandsRun("h3c-p1", 200, 200, givenItem: 0x1F, spriteType: 1);
        Assert.Null(PlayerManager.ItemStartForTests); // no seam: the entries of the object alone.
        Assert.Null(PlayerManager.ItemDriverForTests);
        Assert.Null(PlayerManager.ItemCancelForTests);

        run.Go(80, BeansWorldTests.Reading(squareAt: 50));

        BeansWorldTests.AssertTheBasicKey(run);
    }

    [Fact]
    public void P2_TheRegistryOfProduction_HoldsC73AndE21_ForTheSpriteType1Alone()
    {
        var registry = NativeSpriteRegistry.CreateForProduction();

        Assert.Equal(new[] { (ScriptHelper.ProgramCTick, 73), (ScriptHelper.ProgramEDeactivate, 21) }, BeansAi.Keys.ToArray());
        Assert.Equal(new[] { 1 }, BeansAi.SpriteTypes);
        foreach (var (slot, code) in BeansAi.Keys)
        {
            Assert.True(registry.TryGet(slot, code, 1, out var handler), $"({slot}, {code}) for the type 1");
            Assert.NotNull(handler);
            Assert.All(Enumerable.Range(0, 0x400).Where(type => type != 1), type => Assert.False(registry.TryGet(slot, code, type, out _), $"({slot}, {code}) for the type {type}"));
        }
    }

    [Theory]
    [InlineData(0)]
    [InlineData(1)]
    public void P4_FromTheCellOfThePreset_OnTheRealMap144_TheBeanThrownNorthLandsOnThePotAndWakesIt(int upFrames)
    {
        // The T0 probe P2 ran on a flat synthetic field and hid the ledge of the row 14; this one runs on the real cells of the map 144 and the real pot (record 42, sprite type 0x199), from the very cell of the preset.
        Assert.True(TestSaves.TryFind("haricots-m144", out var preset));
        var p = preset!;
        var spec = new ArcSpec("h3c-p4", "Magyscar Entrance", "Magyscar Entrance-144", Array.Empty<int>(), 0, 0, 0, 3000, RealController: true, Prefabs: true,
            Arrival: new ArcArrival((p.TileX * 24 + 12) << 16, (p.TileY * 16 + 8) << 16, p.TileZ << 20, GameState.ResetAnimationId, 0));
        using var a = new ArcRun(spec);
        a.Runner.NativeHandlersEnabled = true;
        var pot = a.Entities.FirstOrDefault(e => e.SpriteType == 0x199);
        Assert.NotNull(pot);
        for (var i = 0; i < 4; i++) a.OneFrame();
        a.Give(0x1F);
        a.SetItem(0x1F);
        if (upFrames == 0) a.Hero.TargetDirection = 16;
        else { a.HoldDirections(PadState.Up); for (var i = 0; i < upFrames; i++) a.OneFrame(); a.ReleaseDirections(); a.OneFrame(); }
        a.Press(PadState.Circle);
        for (var i = 0; i < 45; i++) a.OneFrame();
        Assert.Equal(0u, pot!.TargetAnimationId);

        a.Press(PadState.Square);
        for (var i = 0; i < 40; i++) a.OneFrame();

        Assert.Equal(1u, pot.TargetAnimationId);
    }
}
