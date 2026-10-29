#nullable enable
using System;
using System.Collections.Generic;
using System.Linq;
using System.Reflection;
using Alundra.Entities;
using Alundra.Hero;
using Alundra.Maps;
using Alundra.Rendering.Effects;
using Alundra.Rng;
using Alundra.Session;
using Alundra.Tests.Support;
using Alundra.UI.Hud;
using Xunit;

namespace Alundra.Tests.Hero;

/// <summary>
/// E20.h1 T1: the bench of the tests that call a start of the five instant items DIRECTLY (never by the table of h0a): the real world of map 14 built by the production path of the arcs (<see cref="ArcRun"/>: real prefabs, the real controller of the hero), a flat
/// field, every entity of the map but the hero removed, the sounds told to a recorder in place of the world's player, the effect stage of the world (its reservoir emptied), the item tables of the world. A test poses the life of the ENTITY, the magic by
/// the real setters, the count by the real giver; it calls a start and, to see the effects, applies the queue of the stage with no tick (<see cref="Apply"/>, the way the tests of E20.e0c read them).
/// </summary>
internal sealed class InstantItemsBench : IDisposable
{
    internal const int HerbItem = 0x24;
    internal const int LargePotionItem = 0x25;
    internal const int LargeCrystalItem = 0x26;
    internal const int BrewItem = 0x27;
    internal const int SmallPotionItem = 0x29;

    internal readonly ArcRun Arc;
    internal readonly RecordingSoundPlayer Sounds = new();

    internal InstantItemsBench(string name)
    {
        GameState.Instance.ResetForTests();
        GameState.Instance.LowHpAlarmCounter = 0;
        GameRandom.Reset();
        HudDirector.Instance.ResetForTests();
        Arc = new ArcRun(new ArcSpec("E20h1-" + name, "Overworld", "Overworld 3,1-14", Array.Empty<int>(), 8, 6, 0, 4000, RealController: true, Prefabs: true));
        try
        {
            Arc.HoldDirections(0);
            for (var i = 0; i < 4; i++)
            {
                Arc.OneFrame();
            }

            SyntheticField.Install(Arc, null);
            foreach (var other in Arc.Entities.Where(e => !ReferenceEquals(e, Arc.Hero)).ToList())
            {
                other.Status = EntityStatus.FlagToDestroy;
            }

            Arc.Proxy.RecycleDestroyedEntities();
            typeof(WorldProxy).GetField("<SoundPlayer>k__BackingField", BindingFlags.Instance | BindingFlags.NonPublic)!.SetValue(Arc.Proxy, Sounds);
            Arc.PlaceHero(100, 100, 0);
            for (var i = 0; i < 6; i++)
            {
                Arc.OneFrame();
            }

            Sounds.Requests.Clear();
            ClearReservoir();
        }
        catch
        {
            Dispose();
            throw;
        }
    }

    internal EntityScriptProxy Hero => Arc.Hero;

    /// <summary>Puts <paramref name="player"/> in place of the recorder as the world's sound player.</summary>
    internal void ReplaceSounds(Alundra.Audio.ISoundPlayer player)
        => typeof(WorldProxy).GetField("<SoundPlayer>k__BackingField", BindingFlags.Instance | BindingFlags.NonPublic)!.SetValue(Arc.Proxy, player);

    /// <summary>Poses the count of the item directly (the giver caps it at the item's maximum: 9 for the herb, 1 for the others).</summary>
    internal static void SetCount(int item, int count) => State.NumberOfItems[(item * 2) + 1] = (short)count;

    internal static GameState State => GameState.Instance;

    internal static PlayerStats Stats => GameState.Instance.PlayerStats;

    internal EffectStage Stage => Arc.Proxy.EffectStage!;

    internal EffectReservoir Reservoir => Stage.Reservoir;

    /// <summary>Gives <paramref name="count"/> of the item through the real giver (capped by the item's maximum).</summary>
    internal void Give(int item, int count = 1)
    {
        for (var i = 0; i < count; i++)
        {
            Arc.Give(item);
        }
    }

    internal static int CountOf(int item) => PlayerManager.GetNumberOfItem(State, item);

    /// <summary>The life of the ENTITY and the magic of the stats, as a start reads them.</summary>
    internal void Pose(int hp, int hpMax, int mp, int mpMax)
    {
        Hero.HpMax = hpMax;
        Hero.Hp = hp;
        Arc.SetMp(mpMax, mp);
    }

    /// <summary>Applies the queue of the effect stage with no tick of the reservoir (the creation values, untouched by an update).</summary>
    internal void Apply() => Stage.RunFrame(0, Array.Empty<bool>());

    internal void ClearReservoir()
    {
        foreach (var slot in Reservoir.ActiveSlots.ToList())
        {
            Reservoir.Free(slot);
        }
    }

    /// <summary>Fills the reservoir until only <paramref name="free"/> creations remain.</summary>
    internal void LeaveFree(int free)
    {
        while (Reservoir.ActiveCount < EffectReservoir.SlotCount - free)
        {
            Assert.NotNull(Reservoir.Create(false, 14, 0, 0, 0, 0));
        }
    }

    /// <summary>The slots created since <paramref name="before"/> was taken, by index.</summary>
    internal List<EffectSlot> Created(HashSet<(int Index, int Generation)> before)
        => Reservoir.ActiveSlots.Where(s => !before.Contains((s.Index, s.Generation))).OrderBy(s => s.Index).ToList();

    internal HashSet<(int Index, int Generation)> Snapshot() => Reservoir.ActiveSlots.Select(s => (s.Index, s.Generation)).ToHashSet();

    /// <summary>The start of the item (<see cref="InstantItems"/>), called directly.</summary>
    internal int Start(int item) => item switch
    {
        HerbItem => InstantItems.StartHerb(Hero, (uint)item),
        LargePotionItem => InstantItems.StartLargePotion(Hero, (uint)item),
        LargeCrystalItem => InstantItems.StartLargeCrystal(Hero, (uint)item),
        BrewItem => InstantItems.StartBrew(Hero, (uint)item),
        SmallPotionItem => InstantItems.StartSmallPotion(Hero, (uint)item),
        _ => throw new ArgumentOutOfRangeException(nameof(item)),
    };

    public void Dispose()
    {
        Arc.HoldDirections(0);
        Arc.Dispose();
        GameRandom.Reset();
        GameState.Instance.ResetForTests();
        HudDirector.Instance.ResetForTests();
    }
}
