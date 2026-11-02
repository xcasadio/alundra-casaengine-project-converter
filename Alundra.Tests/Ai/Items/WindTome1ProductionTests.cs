#nullable enable
using System;
using System.Collections.Generic;
using System.Linq;
using Xunit;
using Alundra.Ai;
using Alundra.Ai.Items;
using Alundra.Ai.Props;
using Alundra.Entities;
using Alundra.Hero;
using Alundra.Rendering.Effects;
using Alundra.Session;
using Alundra.Tests.Audio;
using Alundra.Tests.Support;

namespace Alundra.Tests.Ai.Items;

/// <summary>
/// E20.h4e1 T2, phase B (docs/plan-e20-heros.md section 1.31.7, tests (p1) to (p4), (p5) and (p6)): the wind tome 1 through the PRODUCTION path, with no seam of the tests: the three entries <c>0x31</c> of the seams of the item in use in <see cref="PlayerManager"/> (the start of the tomes of h4a,
/// <see cref="Alundra.Ai.Items.WindTome1Ai.Drive(EntityScriptProxy)"/>, <see cref="Alundra.Ai.Items.WindTome1Ai.Cancel"/>). The settings are those of production (the strike in the pose, the inclusive bound, the sort from 2), so the keys played are the production ones of the plan's table: the <c>_gateoff</c> keys and <c>one_near_fixgate</c>.
/// They are RED before the phase B (the entry of the object is the stub of h0a: the Circle starts nothing) and green after it; (p5) is green before and after (no key of registry, the wired weapon types unchanged).
/// (p1) Rond with the tome 49 alone, magic 4/4: <c>cast_pf_gateoff</c>; (p2) the table of the entities full: <c>full_table_gateoff</c>; (p3) one target: <c>one_near_fixgate</c>; (p4) the interruption of the tick 60: <c>hurt60_gateoff</c> (R-EL-6); (p6) the cliff of 9 height bytes: <c>cliff_hb9_gateoff</c>.
/// </summary>
[Collection(MusicPlayerSingletonCollection.Name)]
public sealed class WindTome1ProductionTests : IDisposable
{
    private const string Critic = "critic/critic_keys";
    private const uint Tome = 0x31;

    public WindTome1ProductionTests() => Reset();

    public void Dispose() => Reset();

    private static void Reset()
    {
        PlayerManager.ItemStartForTests = null;
        PlayerManager.ItemDriverForTests = null;
        PlayerManager.ItemCancelForTests = null;
        NativeEffects.CreatedForTests = null;
        GameState.Instance.ResetForTests();
    }

    private static void AssertEqual(List<string> wrong) => Assert.True(wrong.Count == 0, WindTome1Compare.Show(wrong));

    private static void AssertNoSeam()
    {
        Assert.Null(PlayerManager.ItemStartForTests); // no seam: the entries of the object alone.
        Assert.Null(PlayerManager.ItemDriverForTests);
        Assert.Null(PlayerManager.ItemCancelForTests);
    }

    private static IEnumerable<int> Births(WindTome1Run run) => run.Lives(WindTome1Run.Strike).Select(life => life[0].Tick);

    [Fact]
    public void P1_RondWithTheTome49_TheKeyOfW1bHoldsThroughTheEntriesOfTheObject_EightStrikesTheFirstAtTheTick32_TheHeroIn0x34At102_TheItemFreedAt129_TheMagic3()
    {
        var key = WindTome1Key.Load("cast_pf_gateoff");
        using var run = WindTome1Run.ForKeyInProduction("p1", key);
        AssertNoSeam();

        run.Go();

        AssertEqual(WindTome1Compare.Everything(key, run, 1, key.LastTick));
        Assert.Equal(new[] { 32, 42, 52, 62, 72, 82, 92, 102 }, Births(run));
        Assert.Equal(0x32u, run.Hero[32].TargetAnimation); // the first strike falls in the pose.
        Assert.Equal(0x34u, run.Hero[102].TargetAnimation);
        Assert.Equal(Tome, run.Hero[128].ItemInUse);
        Assert.Equal(129, Enumerable.Range(1, run.LastTick).First(t => run.Hero[t].ItemInUse == 0));
        Assert.All(Enumerable.Range(1, run.LastTick), t => Assert.Equal(3, run.Hero[t].Mp)); // 4 -> 3 at the start.
    }

    [Fact]
    public void P2_WithTheTableOfTheEntitiesFull_NoStrikeIsBorn_NoException_TheDrawsMade_TheItemFreedAt129_TheKeyOfFullTableGateOffHolds()
    {
        var key = WindTome1Key.Load("full_table_gateoff", Critic);
        using var run = WindTome1Run.ForKeyInProduction("p2", key);
        AssertNoSeam();

        run.Go();

        AssertEqual(WindTome1Compare.Everything(key, run, 1, key.LastTick));
        Assert.Empty(run.Lives(WindTome1Run.Strike));
        Assert.Equal(Tome, run.Hero[128].ItemInUse);
        Assert.Equal(129, Enumerable.Range(1, run.LastTick).First(t => run.Hero[t].ItemInUse == 0));
        Assert.True(run.StateAtHead.Count > 0 && Enumerable.Range(2, run.LastTick - 1).Any(t => run.StateAtHead[t] != run.StateAtHead[1])); // the generator moved.
    }

    [Fact]
    public void P3_OneTargetNear_TheKeyOfOneNearFixGateHolds_TheFirstStrikeFallsOnIt_TheLastTargetIsItsCase()
    {
        var key = WindTome1Key.Load("one_near_fixgate");
        using var run = WindTome1Run.ForKeyInProduction("p3", key);
        AssertNoSeam();

        run.Go();

        AssertEqual(WindTome1Compare.Everything(key, run, 1, key.LastTick));
        var first = run.Lives(WindTome1Run.Strike)[0];
        Assert.Equal((140 << 16, 100 << 16), (first[0].PosX, first[0].PosY)); // the first strike is on the target.
        Assert.Equal(1, run.Hero[first[0].Tick].LastTargetSlot);
    }

    [Fact]
    public void P4_AnInterruptionAtTheTick60_TheKeyOfHurt60GateOffHolds_TheItemFreedAt60_NoMoreBirth_TheStrikesAlreadyBornGoOn()
    {
        var key = WindTome1Key.Load("hurt60_gateoff", Critic);
        using var run = WindTome1Run.ForKeyInProduction("p4", key);
        AssertNoSeam();

        run.Go();

        // R-EL-6: the hero is the injury's after the poke, compared up to the tick before it.
        AssertEqual(WindTome1Compare.Everything(key, run, 1, key.LastTick, heroTo: 59, heroSoundFrom: 60));
        Assert.Equal(Tome, run.Hero[59].ItemInUse);
        Assert.All(Enumerable.Range(60, run.LastTick - 59), t => Assert.Equal(0u, run.Hero[t].ItemInUse));
        Assert.Equal(new[] { 32, 42, 52 }, Births(run));
    }

    [Fact]
    public void P5_TheInvariants_TheRegistryOfProductionHoldsTheSame31Keys_TheWiredWeaponTypesAreTheSame_NothingIsRegisteredForTheSprite22()
    {
        Assert.Equal(31 + BeansAi.Keys.Count + WindTome2Ai.Keys.Count + WaterTome1Ai.Keys.Count + MagicPotAi.Keys.Count, NativeSpriteRegistry.CreateForProduction().Count); // E20.h3c: the 31 keys of the head of h4e1 the two of the beans (C73, E21) the one of the wind tome 2 (C65, E20.h4e2) and the one of the water tome 1 (C75, E20.h4f1) and the two of the magic pot (A20, C74, E20.h3d).
        Assert.Equal(new[] { 3, 4, 7, 11, 12, 14, 15, 27, 28, 29 }, PlayerManager.ProductionWiredWeaponTypes.OrderBy(t => t).ToArray());
    }

    [Fact]
    public void P6_TheCliffOf9Bytes_TheKeyOfCliffHb9GateOffHolds_ThroughTheEntries_TheNewbornsOfThe42_82_92AreDestroyedAtTheirBirth()
    {
        var key = WindTome1Key.Load("cliff_hb9_gateoff", Critic);
        using var run = WindTome1Run.ForKeyInProduction("p6", key, (column, _) => column >= 5 ? new CutBench.Cell(0, 9) : default);
        AssertNoSeam();

        run.Go();

        AssertEqual(WindTome1Compare.Everything(key, run, 1, key.LastTick));
        var destroyed = run.Lives(WindTome1Run.Strike).Where(life => life[0].Status == EntityStatus.FlagToDestroy).Select(life => life[0].Tick);
        Assert.Equal(new[] { 42, 82, 92 }, destroyed);
        Assert.Equal(129, Enumerable.Range(1, run.LastTick).First(t => run.Hero[t].ItemInUse == 0));
    }
}
