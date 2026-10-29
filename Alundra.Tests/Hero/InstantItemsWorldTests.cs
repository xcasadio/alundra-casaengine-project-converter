#nullable enable
using System;
using System.Collections.Generic;
using System.Linq;
using Alundra.Audio;
using Alundra.Rng;
using Alundra.Tests.Audio;
using Xunit;

namespace Alundra.Tests.Hero;

/// <summary>
/// E20.h1 T1 (docs/plan-e20-heros.md section 1.30.5, phase A): the world tests of the five instant items, ONE PER KEY - the 30 keys of the discovery and the six of T0 (b), the rows of the real code of <c>ALUN_CD.EXE</c> in the MIPS machine. The run
/// (<see cref="InstantItemsRun"/>) is the real world of map 14 on a flat field, one tick per frame, Circle by a real pad, the start installed by the seam of h0a (<c>ItemStartForTests</c>, D-H-4): the table of production is not touched (phase B). After
/// EVERY tick the life of the entity and of the stats, the magic, the count of the item, the three words of the item in use (always 0: an instant item is never "in use"), the generator (the state after the frame is <c>rng2</c> of the key and the number of steps
/// is <c>draws + 1</c>), the sounds in the order of the code (the alarm 400 of the low life included) and the effects created (as a set; a game frame leaves them advanced by one update of the reservoir) equal the key's. The keys of refusal are
/// <see cref="InstantItemsKey.RefusalNames"/>; the others drink at least once. The walk, the jump, the deep water and the swim are the keys of T0 (b): the effect is born at the position of the hero BEFORE the tick.
/// </summary>
[Collection(MusicPlayerSingletonCollection.Name)]
public sealed class InstantItemsWorldTests
{
    public static IEnumerable<object[]> Keys() => InstantItemsKey.DiscoveryNames.Concat(InstantItemsKey.AddedNames).Select(n => new object[] { n });

    [Theory]
    [MemberData(nameof(Keys))]
    public void TheKey_IsReplayedTickByTick_ByTheStartOfTheSeam(string name) => AssertReplayed(name, production: false);

    /// <summary>
    /// Replays the key and compares every row (E20.h1 T1 for the seam, T2 for the table of production: <paramref name="production"/> leaves <c>ItemStartForTests</c> empty, so the start is the entry of
    /// <c>PlayerManager.StartItem</c>).
    /// </summary>
    internal static void AssertReplayed(string name, bool production)
    {
        var key = InstantItemsKey.Load(name);
        using var run = new InstantItemsRun(key, production);
        run.Go();
        Assert.Equal(key.Ticks, run.Rows.Count);

        var drank = false;
        var refused = false;
        foreach (var got in run.Rows)
        {
            var want = key.At(got.Tick);
            var at = $"key {name} tick {got.Tick}";
            Assert.True(got.HeroHp == want.HeroHp && got.HeroHpMax == want.HeroHpMax, $"{at}: life {got.HeroHp}/{got.HeroHpMax} want {want.HeroHp}/{want.HeroHpMax}");
            Assert.True(got.StatsHp == want.StatsHp && got.StatsHpMax == want.StatsHpMax, $"{at}: stats life {got.StatsHp}/{got.StatsHpMax} want {want.StatsHp}/{want.StatsHpMax}");
            Assert.True(got.Mp == want.Mp && got.MpMax == want.MpMax, $"{at}: magic {got.Mp}/{got.MpMax} want {want.Mp}/{want.MpMax}");
            Assert.True(got.Count == want.Count, $"{at}: count {got.Count} want {want.Count}");
            Assert.True(got.InUse == (uint)want.InUse && got.Phase == want.Phase && got.Counter == want.Counter, $"{at}: the words of the item in use {got.InUse}/{got.Phase}/{got.Counter} want {want.InUse}/{want.Phase}/{want.Counter}");
            Assert.True(got.StateAfter == want.Rng2, $"{at}: generator {got.StateAfter} want {want.Rng2}");
            Assert.True(got.Steps == want.Draws + 1, $"{at}: steps {got.Steps} want {want.Draws + 1}");
            Assert.True(got.Sounds.SequenceEqual(want.Sounds), $"{at}: sounds [{string.Join(",", got.Sounds)}] want [{string.Join(",", want.Sounds)}]");
            var gotEffects = got.Effects.Select(e => e.ToString()).OrderBy(x => x, StringComparer.Ordinal).ToList();
            var wantEffects = want.Effects.Select(e => e.AfterOneUpdate().ToString()).OrderBy(x => x, StringComparer.Ordinal).ToList();
            Assert.True(gotEffects.SequenceEqual(wantEffects), $"{at}: effects ({gotEffects.Count})\n got {string.Join("\n     ", gotEffects.Take(3))}\nwant {string.Join("\n     ", wantEffects.Take(3))} ({wantEffects.Count})");
            drank |= want.Sounds.Any(s => s is 48 or 49 or 50);
            refused |= want.Sounds.Contains(3);
        }

        // the key is what its name says: a refusal key refuses and never drinks, any other drinks at least once
        if (InstantItemsKey.RefusalNames.Contains(name))
        {
            Assert.True(refused && !drank, $"key {name} must refuse and never drink");
        }
        else
        {
            Assert.True(drank, $"key {name} must drink at least once");
        }
    }

    [Fact]
    public void TheThirtySixKeys_AreThere_ThirtyOfTheDiscoveryAndSixOfT0()
    {
        Assert.Equal(30, InstantItemsKey.DiscoveryNames.Length);
        Assert.Equal(6, InstantItemsKey.AddedNames.Length);
        Assert.Equal(36, InstantItemsKey.DiscoveryNames.Concat(InstantItemsKey.AddedNames).Distinct().Count());
        Assert.All(InstantItemsKey.RefusalNames, n => Assert.Contains(n, InstantItemsKey.DiscoveryNames));
    }
}
