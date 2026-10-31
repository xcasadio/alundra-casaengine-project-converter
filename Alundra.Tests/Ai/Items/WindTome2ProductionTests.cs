#nullable enable
using System;
using System.Collections.Generic;
using System.Linq;
using Xunit;
using Alundra.Ai;
using Alundra.Ai.Items;
using Alundra.Entities;
using Alundra.Events;
using Alundra.Hero;
using Alundra.Rendering.Effects;
using Alundra.Session;
using Alundra.Tests.Audio;
using Alundra.Tests.Support;
using Alundra.Transitions;

namespace Alundra.Tests.Ai.Items;

/// <summary>
/// E20.h4e2 T2, phase B (docs/plan-e20-heros.md section 1.31.8, tests (p1) to (p5)): the wind tome 2 through the PRODUCTION path, with no seam of the tests: the three entries <c>0x32</c> of the seams of the item in use in <see cref="PlayerManager"/> (the start of the tomes of h4a, <see cref="WindTome2Ai.Drive(EntityScriptProxy)"/>,
/// <see cref="WindTome2Ai.Cancel(EntityScriptProxy)"/>) and the (C, 65) that <see cref="NativeSpriteRegistry.CreateForProduction"/> registers (<see cref="WindTome2Run.ForKeyInProduction"/>: the handler is the one the registry of the runner holds, wrapped to note the pushes at its return). The settings are those of production, so the
/// keys played are the production ones of the plan's table. They are compared BY THEIR CLASS of D-H4E2-12. (p1) to (p4) are RED before the phase B (the entry of the object is the stub of h0a: the Circle starts nothing; C65 is not registered) and green after it; (p5) is green before and after (the sprite 154 is not registered, D-H4E2-9).
/// (p1) Rond with the tome 50 alone, magic 4/4: <c>cast_pf</c>; (p2) one target: <c>one_far_fix_pf</c> (class B, the push consumed by E20.i2b); (p3) the interruption of the tick 100: <c>hurt100_pf</c> (R-EL-6); (p4) <see cref="PlayerManager.UnhandledWeaponSpriteCodes"/> of {24} is empty with the production registry and is <c>[(C, 65)]</c> with an empty one;
/// (p5) the same of {154} is <c>[(C, 65)]</c> with the production registry too.
/// </summary>
[Collection(MusicPlayerSingletonCollection.Name)]
public sealed class WindTome2ProductionTests : IDisposable
{
    private const uint Tome = 0x32;

    public WindTome2ProductionTests() => Reset();

    public void Dispose() => Reset();

    private static void Reset()
    {
        PlayerManager.ItemStartForTests = null;
        PlayerManager.ItemDriverForTests = null;
        PlayerManager.ItemCancelForTests = null;
        PlayerManager.ItemStubCallsForTests = null;
        PlayerManager.TomeTrackCallsForTests = null;
        EventProgramRunner.NativeSpriteTypeFilterForTests = null;
        NativeEffects.CreatedForTests = null;
        GameState.Instance.ResetForTests();
        WarpDirector.Instance.ResetForTests();
    }

    private static void AssertEqual(List<string> wrong) => Assert.True(wrong.Count == 0, WindTome2Compare.Show(wrong));

    private static void AssertNoSeam()
    {
        Assert.Null(PlayerManager.ItemStartForTests); // no seam: the entries of the object alone.
        Assert.Null(PlayerManager.ItemDriverForTests);
        Assert.Null(PlayerManager.ItemCancelForTests);
    }

    private static int Freed(WindTome2Run run) => Enumerable.Range(1, run.LastTick).First(t => run.Hero[t].ItemInUse == 0);

    private static WindTome2Run Play(string name, out WindTome2Key key, out WindTome2Key.ClassOf cls)
    {
        key = WindTome2Key.Load(name);
        cls = WindTome2Key.Classes[name];
        var run = WindTome2Run.ForKeyInProduction(name, key);
        AssertNoSeam();
        run.Go();
        return run;
    }

    [Fact]
    public void P1_RondWithTheTome50_TheKeyOfCastPfHoldsThroughTheEntriesOfTheObject_TheTornadoBornAt34_DeadAt214_TheItemFreedAt242_TheMagic3()
    {
        using var run = Play("cast_pf", out var key, out var cls);

        AssertEqual(WindTome2Compare.Everything(key, run, cls));
        var life = Assert.Single(run.Lives(WindTome2Run.Tornado));
        Assert.Equal(34, life[0].Tick);
        Assert.Equal(214, life[^1].Tick);
        Assert.Equal(0x34u, run.Hero[215].TargetAnimation);
        Assert.Equal(Tome, run.Hero[241].ItemInUse);
        Assert.Equal(242, Freed(run));
        Assert.All(Enumerable.Range(1, run.LastTick), t => Assert.Equal(3, run.Hero[t].Mp)); // 4 -> 3 at the start.
    }

    [Fact]
    public void P2_OneTarget_TheKeyOfOneFarFixHoldsByItsClassB_TheFirstPushAt35_TheTargetIsPulledByTheRegisteredC65()
    {
        using var run = Play("one_far_fix_pf", out var key, out var cls);

        Assert.Equal(WindTome2Key.KeyClass.B, cls.Class);
        AssertEqual(WindTome2Compare.Everything(key, run, cls));
        Assert.Equal(cls.Tc, run.ContactTick()); // tcD equals tc.
        var pushes = run.Pushes.Where(p => p.Value.Count > 0).OrderBy(p => p.Key).ToList();
        Assert.NotEmpty(pushes); // the handler of the registry of production wrote the pushes.
        Assert.Equal(35, pushes[0].Key); // never at the birth: the first C65 is at S + 1.
    }

    [Fact]
    public void P3_AnInterruptionAtTheTick100_TheKeyOfHurt100Holds_TheItemFreedAt100_The16EffectsAnd48Draws_TheTornadoDestroyedAt100()
    {
        using var run = Play("hurt100_pf", out var key, out var cls);

        AssertEqual(WindTome2Compare.Everything(key, run, cls));
        Assert.Equal(Tome, run.Hero[99].ItemInUse);
        Assert.Equal(100, Freed(run));
        var life = Assert.Single(run.Lives(WindTome2Run.Tornado));
        Assert.Equal(100, life[^1].Tick);
        Assert.Equal(EntityStatus.FlagToDestroy, life[^1].Status);
        Assert.Equal(16, run.Events[100].Count(e => e.StartsWith("fx(18,0,", StringComparison.Ordinal)));
        Assert.Equal(16, run.EffectForces[100].Count);
    }

    [Fact]
    public void P4_TheProductionRegistryHandlesTheCodeOfTheType24_AnEmptyOneLacksC65()
    {
        var catalog = new SpriteRecordCatalog(ProjectRootFinder.Find());
        var production = new EventProgramRunner(null, GameState.Instance).NativeSprites;

        Assert.Empty(PlayerManager.UnhandledWeaponSpriteCodes(new[] { 24 }, catalog, production));
        Assert.Equal(new[] { (ScriptHelper.ProgramCTick, WindTome2Ai.TornadoCode) }, PlayerManager.UnhandledWeaponSpriteCodes(new[] { 24 }, catalog, new NativeSpriteRegistry()).ToArray());
    }

    [Fact]
    public void P5_TheSprite154IsNotRegistered_TheProductionRegistryLacksC65ForIt_BeforeAndAfterThePhaseB()
    {
        var catalog = new SpriteRecordCatalog(ProjectRootFinder.Find());
        var production = new EventProgramRunner(null, GameState.Instance).NativeSprites;
        var expected = new[] { (ScriptHelper.ProgramCTick, WindTome2Ai.TornadoCode) };

        Assert.Equal(expected, PlayerManager.UnhandledWeaponSpriteCodes(new[] { 154 }, catalog, production).ToArray());
        Assert.Equal(expected, PlayerManager.UnhandledWeaponSpriteCodes(new[] { 154 }, catalog, new NativeSpriteRegistry()).ToArray());
        Assert.False(production.TryGet(ScriptHelper.ProgramCTick, WindTome2Ai.TornadoCode, 154, out _));
    }
}
