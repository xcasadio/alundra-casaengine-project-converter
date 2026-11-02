#nullable enable
using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using Xunit;
using Alundra.Ai;
using Alundra.Ai.Items;
using Alundra.Ai.Props;
using Alundra.Entities;
using Alundra.Hero;
using Alundra.Maps;
using Alundra.Session;
using Alundra.Tests.Audio;
using Alundra.Tests.Support;

namespace Alundra.Tests.Ai.Items;

/// <summary>
/// E20.h4e1 T1, phase A (docs/plan-e20-heros.md section 1.31.7, tests (t1), (e1), (c1)): the table <c>0x800235E0</c> against the executable, the registry of production, the strike of the sprite 22 left to its own programs (E1 in line) and the neutral cancellation. The pilot is (d1) to (d8)
/// (<see cref="WindTome1DriverTests"/>), the keys of the world are (w1) to (w10) (<see cref="WindTome1WorldTests"/>), the key of the query is (q1) (<c>TargetQueryDistanceKeyTests</c>).
/// </summary>
[Collection(MusicPlayerSingletonCollection.Name)]
public sealed class WindTome1AiTests : IDisposable
{
    public WindTome1AiTests() => Reset();

    public void Dispose() => Reset();

    private static void Reset()
    {
        PlayerManager.ItemStartForTests = null;
        PlayerManager.ItemDriverForTests = null;
        PlayerManager.ItemCancelForTests = null;
        GameState.Instance.ResetForTests();
    }

    // ------------------------------------------------------------------------------------------------------------------------------------------------------------------------
    // (t1) the table.
    // ------------------------------------------------------------------------------------------------------------------------------------------------------------------------

    [Fact]
    public void T1_TheTable_IsTheOneOfTheExecutable_NineU16_ThirtyToAHundredByTen_AndTheSentinel()
    {
        var expected = Convert.FromHexString(File.ReadAllText(AnnexFiles.WindTome1Annex("t1/table_800235E0.hex")).Trim());

        Assert.Equal(18, expected.Length);
        var words = Enumerable.Range(0, 9).Select(i => (ushort)(expected[2 * i] | (expected[2 * i + 1] << 8))).ToArray();
        Assert.Equal(words, WindTome1Ai.Table);
        Assert.Equal(new ushort[] { 30, 40, 50, 60, 70, 80, 90, 100, 0xFFFF }, WindTome1Ai.Table); // the sentinel is the executable's.
    }

    // ------------------------------------------------------------------------------------------------------------------------------------------------------------------------
    // (e1) no key of registry; the strike runs its own programs.
    // ------------------------------------------------------------------------------------------------------------------------------------------------------------------------

    [Fact]
    public void E1_NoKeyIsAddedToTheRegistryOfProduction_TheCountIsTheOneOfTheStartingHead()
    {
        // The registry of production holds 31 keys at the head of h4e1 (t0/list_d.txt); the wind tome 1 adds none (E1 in line, the sprite 22 has no handler).
        Assert.Equal(31 + BeansAi.Keys.Count + WindTome2Ai.Keys.Count + WaterTome1Ai.Keys.Count + MagicPotAi.Keys.Count, NativeSpriteRegistry.CreateForProduction().Count); // E20.h3c: the 31 keys of the head of h4e1 the two of the beans (C73, E21) the one of the wind tome 2 (C65, E20.h4e2) and the one of the water tome 1 (C75, E20.h4f1) and the two of the magic pot (A20, C74, E20.h3d).
    }

    [Fact]
    public void E1_AStrikeBornByTheInterface_WithoutThePilot_DiesAtS37ByItsOwnPrograms_WithoutAnEffectNorASound()
    {
        using var run = WindTome1Run.Bare("e1");
        EntityScriptProxy? born = null;
        const int birth = 5;
        run.Go(80, atHead: tick =>
        {
            if (tick == birth)
            {
                born = ((IEntityWorldContext)run.Arena.Arc.Proxy).SpawnEntityBySpriteIndex(run.Arena.Hero, false, WindTome1Run.Strike, 120 << 16, 100 << 16, 0x800000, 0);
            }
        }, press: false);

        Assert.NotNull(born);
        var lives = run.Lives(WindTome1Run.Strike);
        var life = Assert.Single(lives);
        Assert.Equal(birth, life[0].Tick);
        Assert.Equal(EntityStatus.Normal, life[0].Status);
        Assert.Equal(birth + 36, life.First(r => r.AnimationEnd == 1).Tick); // +0xAC at S+36.
        Assert.Equal(birth + 37, life.First(r => r.Status == EntityStatus.FlagToDestroy).Tick); // the status 4 at S+37, by E1 in line.
        Assert.Equal(birth + 37, life[^1].Tick);
        Assert.All(Enumerable.Range(1, run.LastTick), t => Assert.Empty(run.Events[t])); // neither an effect nor a sound in the whole run.
    }

    // ------------------------------------------------------------------------------------------------------------------------------------------------------------------------
    // (c1) the neutral cancellation.
    // ------------------------------------------------------------------------------------------------------------------------------------------------------------------------

    [Fact]
    public void C1_TheCancellation_IsNeutral_TheStrikesAlreadyBornAreLeftAlone_TheItemIsFreedByTheGeneralCancellationOfH0a()
    {
        var bench = BombHandsBench.Create(effectStage: false);
        var hero = bench.Hero;
        hero.TargetAnimationId = 0x31; // the guard cancels (an animation outside 0x32 and 0x33).
        hero.ItemInUse = 0x31;
        hero.ItemUsePhase = 1;
        hero.ItemUseCounter = 55;
        hero.ItemLastTargetSlot = 3;
        PlayerManager.ItemCancelForTests = (h, item) =>
        {
            if (item == 0x31)
            {
                WindTome1Ai.Cancel(h);
            }
        };
        var strikes = new List<EntityScriptProxy>();
        for (var slot = 1; slot <= 3; slot++)
        {
            var strike = new EntityScriptProxy { Slot = slot, Status = EntityStatus.Normal, SpriteType = 22, PosZ = 100 };
            strikes.Add(strike);
            bench.Host.Born.Add(strike);
        }

        // The body of the cancellation itself leaves everything alone.
        WindTome1Ai.Cancel(hero);
        Assert.Equal((0x31u, 1, 55, 3), (hero.ItemInUse, hero.ItemUsePhase, hero.ItemUseCounter, hero.ItemLastTargetSlot));
        Assert.All(strikes, s => Assert.Equal(EntityStatus.Normal, s.Status));

        // The pilot cancels through the general cancellation: the item is freed, the strikes keep living, nothing is destroyed, nothing is born.
        Assert.Equal(1, WindTome1Ai.Drive(hero));

        Assert.Equal(0u, hero.ItemInUse);
        Assert.All(strikes, s => Assert.Equal(EntityStatus.Normal, s.Status));
        Assert.Empty(bench.Host.DestroyedAlone);
        Assert.Empty(bench.Host.Destroyed);
        Assert.Empty(bench.Host.SpawnCalls);
    }
}
