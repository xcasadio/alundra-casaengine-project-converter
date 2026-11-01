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
/// E20.h4f1 T2, phase B (docs/plan-e20-heros.md section 1.31.9, tests (p1) to (p6)): the water tome 1 through the PRODUCTION path, with no seam of the tests: the three entries <c>0x2D</c> of the seams of the item in use in <see cref="PlayerManager"/> (the start of the tomes of h4a, <see cref="WaterTome1Ai.Drive(EntityScriptProxy)"/>,
/// <see cref="WaterTome1Ai.Cancel(EntityScriptProxy)"/>) and the (C, 75) that <see cref="NativeSpriteRegistry.CreateForProduction"/> registers (<see cref="WaterTome1Run.ForKeyInProduction"/>: the handler is the one the registry of the runner holds). The settings of the query and the release are those of production, so the keys played are the ones of the plan's table at
/// the production settings (<c>_qfix</c> for a target, <c>_circfix</c> for the Circle held). A key without the corrected release is compared with the word <c>+0x290</c> of a released orb less one from the line of its release (<see cref="WaterTome1Compare.Options.ReleasedOnce"/>, D-H4F1-9); no other column changes.
/// (p1) to (p5) are RED before the phase B (the entry of the object is the stub of h0a: the Circle starts nothing; C75 is not registered) and green after it; (p6) is green before and after.
/// (p1) Rond with the tome 45 alone, magic 4/4, life 4/12: <c>cast</c>; (p2) one target at the release: <c>tgt_drop_near_qfix</c>; (p3) the interruption of the tick 62: <c>hurt62</c> (R-EL-6); (p4) <see cref="PlayerManager.UnhandledWeaponSpriteCodes"/> of {19} is empty with the production registry and is <c>[(C, 75)]</c> with an empty one;
/// (p5) the Circle held right after the release: <c>circle_hold_343_350_circfix</c> (one release, the new cast of 343); (p6) the witness: nothing is registered for the sprite 430.
/// </summary>
[Collection(MusicPlayerSingletonCollection.Name)]
public sealed class WaterTome1ProductionTests : IDisposable
{
    private const uint Tome = 0x2D;

    public WaterTome1ProductionTests() => Reset();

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
        GameState.Instance.PlayerControlFlags = 0;
        WarpDirector.Instance.ResetForTests();
    }

    private static void AssertEqual(List<string> wrong) => Assert.True(wrong.Count == 0, WaterTome1Compare.Show(wrong));

    private static void AssertNoSeam()
    {
        Assert.Null(PlayerManager.ItemStartForTests); // no seam: the entries of the object alone.
        Assert.Null(PlayerManager.ItemDriverForTests);
        Assert.Null(PlayerManager.ItemCancelForTests);
    }

    private static int Freed(WaterTome1Run run) => Enumerable.Range(1, run.LastTick).FirstOrDefault(t => run.Hero[t].ItemInUse == 0);

    private static int Freed(WaterTome1Key key) => Enumerable.Range(1, key.LastTick).FirstOrDefault(t => key.At(t).Item.InUse == 0);

    private static int Draws(WaterTome1Run run) => Enumerable.Range(1, run.LastTick).Sum(t => run.FrameSteps[t]) - run.LastTick;

    private static List<WaterTome1Run.EntityRow> OrbsAt(WaterTome1Run run, int tick) => run.Entities[tick].Values.Where(r => r.SpriteType == WaterTome1Run.Orb).OrderBy(r => r.Slot).ToList();

    private static WaterTome1Run Play(string name, out WaterTome1Key key)
    {
        key = WaterTome1Key.Load(name);
        var run = WaterTome1Run.ForKeyInProduction(name, key);
        AssertNoSeam();
        run.Go();
        return run;
    }

    [Fact]
    public void P1_RondWithTheTome45Alone_TheKeyOfCastHoldsThroughTheEntriesOfTheObject_ThreeOrbsAt42_62_82_TheHealAt112_TheReleaseAt342_TheItemFreedAt343_TheMagic3()
    {
        using var run = Play("cast", out var key);

        AssertEqual(WaterTome1Compare.Everything(key, run, new WaterTome1Compare.Options(ReleasedOnce: true)));
        var lives = run.Lives(WaterTome1Run.Orb);
        Assert.Equal(new[] { 42, 62, 82 }, lives.Select(l => l[0].Tick));
        Assert.Equal(Tome, run.Hero[100].ItemInUse);
        Assert.Equal(key.Info.Hp, run.Hero[111].Hp);
        Assert.Equal(Math.Min(key.Info.HpMax, key.Info.Hp + Math.Max(5, key.Info.HpMax / 2)), run.Hero[112].Hp);
        Assert.Equal(343, Freed(run));
        Assert.Equal(3, run.Hero[343].Mp); // 4 -> 3 at the start.

        // The release made once (D-H4F1-9): the word +0x290 of the orbs is -1 at the line of the release, where the key's is 0.
        Assert.All(OrbsAt(run, 342), o => Assert.Equal(-1, o.Word290));
        Assert.All(key.At(342).Ents.Values.Where(e => e.Type == WaterTome1Run.Orb), e => Assert.Equal(0, e.W290));
        Assert.Equal(11, Draws(run));
    }

    [Fact]
    public void P2_OneTargetAtTheRelease_TheKeyOfTgtDropNearQfixHoldsAtTheSettingsOfProduction_TheDropDrawsAsTheKey()
    {
        using var run = Play("tgt_drop_near_qfix", out var key);

        AssertEqual(WaterTome1Compare.Everything(key, run, new WaterTome1Compare.Options(ReleasedOnce: true)));
        Assert.Equal(key.Rows.Sum(r => r.Draws), Draws(run));
        Assert.Equal(Freed(key), Freed(run));
        Assert.Equal(new WaterTome1Run.Settings(true, 2, false), WaterTome1Run.SettingsOf("tgt_drop_near_qfix")); // the key's row is the query of production.
    }

    [Fact]
    public void P3_AnInterruptionAtTheTick62_TheKeyOfHurt62Holds_TheItemFreedAt62_EveryLivingOrbGivesItsEffect26ThenIsDestroyed()
    {
        using var run = Play("hurt62", out var key);

        AssertEqual(WaterTome1Compare.Everything(key, run, new WaterTome1Compare.Options(Hurt: 62)));
        Assert.Equal(Tome, run.Hero[61].ItemInUse);
        Assert.Equal(62, Freed(run));
        var alive = key.At(61).Ents.Values.Count(e => e.Type == WaterTome1Run.Orb && e.Status == 2);
        Assert.True(alive > 0);
        Assert.Equal(alive, run.Created[62].Count(e => e.StartsWith("fx(26,", StringComparison.Ordinal)));
        Assert.All(OrbsAt(run, 62), o => Assert.Equal(EntityStatus.FlagToDestroy, o.Status));
        Assert.Empty(OrbsAt(run, 63));
    }

    [Fact]
    public void P4_TheProductionRegistryHandlesTheCodeOfTheType19_AnEmptyOneLacksC75()
    {
        var catalog = new SpriteRecordCatalog(ProjectRootFinder.Find());
        var production = new EventProgramRunner(null, GameState.Instance).NativeSprites;

        Assert.Empty(PlayerManager.UnhandledWeaponSpriteCodes(new[] { 19 }, catalog, production));
        Assert.Equal(new[] { (ScriptHelper.ProgramCTick, WaterTome1Ai.OrbCode) }, PlayerManager.UnhandledWeaponSpriteCodes(new[] { 19 }, catalog, new NativeSpriteRegistry()).ToArray());
    }

    [Fact]
    public void P5_TheCircleHeldRightAfterTheRelease_TheKeyOfCircleHold343_350Circfix_TheOrbsAreReleasedOnce_TheNewCastOf343Starts_TheLandingsAre381And382()
    {
        Assert.True(WaterTome1Ai.ReleaseOnce);
        using var run = Play("circle_hold_343_350_circfix", out var key);

        AssertEqual(WaterTome1Compare.Everything(key, run)); // the key as it stands: it already writes -1 at the release.
        Assert.Equal((Tome, 0, 0, 2, 0x32u), (run.Hero[343].ItemInUse, run.Hero[343].Phase, run.Hero[343].Counter, run.Hero[343].Mp, run.Hero[343].TargetAnimation));
        Assert.Equal(381, Enumerable.Range(344, 100).First(t => OrbsAt(run, t).Any(o => o.Ground == 1)));
        Assert.Equal(382, Enumerable.Range(382, 10).First(t => OrbsAt(run, t).Any(o => o.Ground == 1)));
        Assert.Equal(2, run.Hero[400].Mp);
    }

    [Fact]
    public void P6_TheWitness_NothingIsRegisteredForTheSprite430_BeforeAndAfterThePhaseB()
    {
        var production = new EventProgramRunner(null, GameState.Instance).NativeSprites;

        Assert.False(production.TryGet(ScriptHelper.ProgramCTick, WaterTome1Ai.OrbCode, 430, out _));
        Assert.False(new NativeSpriteRegistry().TryGet(ScriptHelper.ProgramCTick, WaterTome1Ai.OrbCode, 430, out _));
    }
}
