#nullable enable
using System;
using System.Linq;
using Xunit;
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
}
