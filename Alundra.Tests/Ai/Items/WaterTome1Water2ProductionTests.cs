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
/// E20.h4f2 T2, phase B (docs/plan-e20-heros.md section 1.31.10, tests (p1) to (p7)): the water tome 2 through the PRODUCTION path, with no seam of the tests: the three entries <c>0x2E</c> of the seams of the item in use in <see cref="PlayerManager"/> (the start of the tomes of h4a,
/// <see cref="WaterTome1Ai.Drive(EntityScriptProxy, uint)"/> with the item in use, <see cref="WaterTome1Ai.Cancel(EntityScriptProxy)"/>) and the (C, 75) that <see cref="NativeSpriteRegistry.CreateForProduction"/> registers for the two tomes (<see cref="WaterTome1Run.ForWater2KeyInProduction"/>). The settings of the query and the release are those of production, so the keys played are the ones of the plan's table at
/// the production settings (<c>_qfix</c> for a target, <c>_circfix</c> for the Circle held). A key without the corrected release is compared with the word <c>+0x290</c> of a released orb less one from the line of its release (<see cref="WaterTome1Compare.Options.ReleasedOnce"/>, D-H4F1-9); no other column changes.
/// (p1) to (p7) are RED before the phase B (the entry of the object is the stub of h0a: the Circle starts nothing) and green after it.
/// (p1) Rond with the tome 46 alone, magic 4/4, life 4/12: <c>cast</c>, the magic 3; (p2) one target at the release: <c>tgt_drop_near_qfix</c>; (p3) the interruption of the tick 143: <c>hurt143</c> (six effects 26, R-EL-6); (p4) the Circle held right after the first release: <c>circle_hold_353_360_circfix</c>;
/// (p5) the Circle held right after the second release, the new tome: <c>circle_hold_393_400_circfix</c>; (p6) the full life: <c>cast_hpfull</c> (the heal and its sound at full life); (p7) <c>crit2_recast394_hurt400</c>: the orbs of the first cast destroyed by the cancellation of the second.
/// </summary>
[Collection(MusicPlayerSingletonCollection.Name)]
public sealed class WaterTome1Water2ProductionTests : IDisposable
{
    private const uint Tome = 0x2E;

    public WaterTome1Water2ProductionTests() => Reset();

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
        GameState.Instance.LowHpAlarmCounter = 0;
        WarpDirector.Instance.ResetForTests();
    }

    private static void AssertEqual(List<string> wrong) => Assert.True(wrong.Count == 0, WaterTome1Compare.Show(wrong));

    private static void AssertNoSeam()
    {
        Assert.Null(PlayerManager.ItemStartForTests); // no seam: the entries of the object alone.
        Assert.Null(PlayerManager.ItemDriverForTests);
        Assert.Null(PlayerManager.ItemCancelForTests);
    }

    private static WaterTome1Compare.Options Opts(int? hurt = null, bool releasedOnce = false) => new(Hurt: hurt, ReleasedOnce: releasedOnce, Rings: true);

    private static int Freed(WaterTome1Run run) => Enumerable.Range(1, run.LastTick).FirstOrDefault(t => run.Hero[t].ItemInUse == 0);

    private static int Freed(WaterTome1Key key) => Enumerable.Range(1, key.LastTick).FirstOrDefault(t => key.At(t).Item.InUse == 0);

    private static int Draws(WaterTome1Run run) => Enumerable.Range(1, run.LastTick).Sum(t => run.FrameSteps[t]) - run.LastTick;

    private static List<WaterTome1Run.EntityRow> OrbsAt(WaterTome1Run run, int tick) => run.Entities[tick].Values.Where(r => r.SpriteType == WaterTome1Run.Orb).OrderBy(r => r.Slot).ToList();

    private static int Fx26(WaterTome1Run run, int tick) => run.Created[tick].Count(e => e.StartsWith("fx(26,", StringComparison.Ordinal));

    private static WaterTome1Run Play(string name, out WaterTome1Key key)
    {
        key = WaterTome1Key.LoadWater2(name);
        var run = WaterTome1Run.ForWater2KeyInProduction(name, key);
        AssertNoSeam();
        run.Go();
        return run;
    }

    [Fact]
    public void P1_RondWithTheTome46Alone_TheKeyOfCastHoldsThroughTheEntriesOfTheObject_SixOrbsAt42To142_TheFullHealAt172_TheItemFreedAt393_TheMagic3()
    {
        using var run = Play("cast", out var key);

        AssertEqual(WaterTome1Compare.Everything(key, run, Opts(releasedOnce: true)));
        Assert.Equal(new[] { 42, 62, 82, 102, 122, 142 }, run.Lives(WaterTome1Run.Orb).Select(l => l[0].Tick));
        Assert.Equal(Tome, run.Hero[100].ItemInUse);
        Assert.Equal(4, run.Hero[171].Hp);
        Assert.Equal(12, run.Hero[172].Hp);
        Assert.Equal(new[] { (172, 48) }, run.Heard.Played.Where(p => p.Sfx is 48 or 49).ToArray());
        Assert.Equal(393, Freed(run));
        Assert.Equal(393, Freed(key));
        Assert.Equal(3, run.Hero[393].Mp); // 4 -> 3 at the start.

        // The release made once (D-H4F1-9): the word +0x290 of the orbs is -1 at the line of the release, where the key's is 0.
        Assert.All(OrbsAt(run, 352).Where(o => o.Slot <= 3), o => Assert.Equal(-1, o.Word290));
        Assert.All(key.At(352).Ents.Values.Where(e => e.Type == WaterTome1Run.Orb && e.Slot <= 3), e => Assert.Equal(0, e.W290));
        Assert.Equal(6, Draws(run));
    }

    [Fact]
    public void P2_OneTargetAtTheRelease_TheKeyOfTgtDropNearQfixHoldsAtTheSettingsOfProduction_TheDropDrawsAsTheKey()
    {
        using var run = Play("tgt_drop_near_qfix", out var key);

        AssertEqual(WaterTome1Compare.Everything(key, run, Opts(releasedOnce: true)));
        Assert.Equal(key.Rows.Sum(r => r.Draws), Draws(run));
        Assert.Equal(Freed(key), Freed(run));
        Assert.Equal(new WaterTome1Run.Settings(true, 2, false), WaterTome1Run.SettingsOf("tgt_drop_near_qfix")); // the key's row is the query of production.
    }

    [Fact]
    public void P3_AnInterruptionAtTheTick143_TheKeyOfHurt143Holds_TheItemFreedAt143_SixEffects26_EveryLivingOrbIsDestroyed()
    {
        using var run = Play("hurt143", out var key);

        AssertEqual(WaterTome1Compare.Everything(key, run, Opts(hurt: 143)));
        Assert.Equal(Tome, run.Hero[142].ItemInUse);
        Assert.Equal(143, Freed(run));
        Assert.Equal(6, Fx26(run, 143));
        Assert.All(OrbsAt(run, 143), o => Assert.Equal(EntityStatus.FlagToDestroy, o.Status));
        Assert.Empty(OrbsAt(run, 144));
    }

    [Fact]
    public void P4_TheCircleHeldRightAfterTheFirstRelease_TheKeyOfCircleHold353_360Circfix_TheOrbsAreReleasedOnce_TheItemIsFreedAt401()
    {
        Assert.True(WaterTome1Ai.ReleaseOnce);
        using var run = Play("circle_hold_353_360_circfix", out var key);

        AssertEqual(WaterTome1Compare.Everything(key, run, Opts())); // the key as it stands: it already writes -1 at the release.
        Assert.Equal(392, Enumerable.Range(353, 100).First(t => OrbsAt(run, t).Any(o => o.Slot <= 3 && o.Status == EntityStatus.FlagToDestroy)));
        Assert.Equal(401, Freed(run));
        Assert.Equal(6, Draws(run));
    }

    [Fact]
    public void P5_TheCircleHeldRightAfterTheSecondRelease_TheKeyOfCircleHold393_400Circfix_TheNewTomeStarts_TheSmallOrbsLandAt432()
    {
        using var run = Play("circle_hold_393_400_circfix", out var key);

        AssertEqual(WaterTome1Compare.Everything(key, run, Opts()));
        Assert.Equal((Tome, 0, 0, 2, 0x32u), (run.Hero[393].ItemInUse, run.Hero[393].Phase, run.Hero[393].Counter, run.Hero[393].Mp, run.Hero[393].TargetAnimation));
        Assert.Equal(2, run.Hero[460].Mp);
        Assert.Equal(6, Draws(run));
    }

    [Fact]
    public void P6_TheFullHeal_AtFullLife_TheKeyOfCastHpfullHolds_TheLifeStays12_TheSound48IsPlayedOnceAt172_NeverThe49()
    {
        using var run = Play("cast_hpfull", out var key);

        AssertEqual(WaterTome1Compare.Everything(key, run, Opts(releasedOnce: true)));
        Assert.Equal(12, run.Hero[171].Hp);
        Assert.Equal(12, run.Hero[172].Hp);
        Assert.Equal(new[] { (172, 48) }, run.Heard.Played.Where(p => p.Sfx is 48 or 49).ToArray());
        Assert.Equal(8, run.NewSlots[173].Count(f => f.Effect == 14)); // the eight rings, at full life too.
        Assert.Equal(3, run.Hero[393].Mp);
    }

    [Fact]
    public void P7_TheNewTomeInterruptedAt400_DestroysTheThreeOrbsInFlightOfTheFirstCast_ThroughTheCancellationOfTheObject_ThreeEffects26()
    {
        using var run = Play("crit2_recast394_hurt400", out var key);

        AssertEqual(WaterTome1Compare.Everything(key, run, Opts(hurt: 400, releasedOnce: true)));
        Assert.Equal((Tome, 0, 2), (run.Hero[394].ItemInUse, run.Hero[394].Phase, run.Hero[394].Mp)); // the new tome of the same press.
        Assert.Equal(3, Fx26(run, 400));
        Assert.All(run.Created[400].Where(e => e.StartsWith("fx(26,", StringComparison.Ordinal)), e => Assert.EndsWith(",4587521)", e));
        Assert.Equal(Freed(key), Freed(run));
    }
}
