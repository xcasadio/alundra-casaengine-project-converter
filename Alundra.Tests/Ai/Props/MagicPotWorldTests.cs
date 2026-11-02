#nullable enable
using System;
using System.Collections.Generic;
using System.Globalization;
using System.IO;
using System.Linq;
using System.Text.RegularExpressions;
using Xunit;
using Alundra.Ai.Props;
using Alundra.Events;
using Alundra.Hero;
using Alundra.Rendering.Effects;
using Alundra.Session;
using Alundra.Tests.Audio;
using Alundra.Tests.Support;
using Alundra.Transitions;
using Alundra.UI.Inventory;

namespace Alundra.Tests.Ai.Props;

/// <summary>
/// E20.h3d T1, phase A, the tests of the world (w1) to (w5) (docs/plan-e20-heros.md section 1.30.4b): the magic pot in the hands of the REAL hero on the bench of the beans (<see cref="MagicPotRun"/>: the real world of map 14 emptied of its entities, a flat field at the level 0, the hero at (100, 100) facing east, the beans on the Circle), with the pot of the
/// record 153 born by the interface at (134.5, 100) and the handlers A20 and C74 on the registry of the run. Every expected value is the oracle's, read from the file of the key under <c>docs/plan-e20-annexe/e20-h3e/h3e0b/keys/h3d/</c> (the seeded copy of E20.h3e0b, D-E20-106: the keys of the bench with the index of the cell), made by the real code of
/// <c>ALUN_CD.EXE</c> (France): the beans thrown on the pot (<c>beans_pot_replay</c>), the hero who WALKS to the woken pot and jumps onto it (<c>walk_a</c>: the position of the hero is never written), jumps from it too early (<c>walk_early135</c>), jumps onto a pot that was not woken (<c>walk_nowake</c>). NO tolerance: the Z of the DLL is
/// the binary's minus one raw unit (ADR-0026), the only difference, and every other column of the key is the DLL's; the sounds of the pot's own sheet (31 and 86) are compared, the hero's and the dust's are not. The pad of a tick is the key's own column <c>hold</c> from the tick 95; before it the pad is the key's script (the Circle at the tick 1 and the Square at 42 for the beans).
/// A pot born by the interface is marked <c>HasLogicalZ</c> already: these tests do not prove that the marker comes from the load of a real map, (w6) does.
/// </summary>
[Collection(MusicPlayerSingletonCollection.Name)]
public sealed class MagicPotWorldTests : IDisposable
{
    private const string KeyFolder = "e20-h3e/h3e0b/keys/h3d/";

    private const uint Circle = MagicPotRun.Circle;
    private const uint Square = MagicPotRun.Square;

    public MagicPotWorldTests() => Reset();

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

    /// <summary>The pad before the walk: the beans thrown (the Circle at the tick 1, the Square at 42), or nothing; from the tick <paramref name="walkStart"/> the key's own column.</summary>
    private static Func<int, uint> Pad(SortedDictionary<int, MagicPotKeyRow> key, bool beans, int walkStart = 95)
        => t => t < walkStart ? (beans ? (t == 1 ? Circle : t == 42 ? Square : 0u) : 0u) : key[t].Hold;

    private static MagicPotRun Walk(string name, SortedDictionary<int, MagicPotKeyRow> key, bool beans)
    {
        var run = MagicPotRun.Synthetic(name, beans);
        try
        {
            run.SpawnPot(134.5, 100);
            run.Go(key.Keys.Max(), Pad(key, beans));
            return run;
        }
        catch
        {
            run.Dispose();
            throw;
        }
    }

    /// <summary>Every row of the key against the DLL's sample of its tick: the columns that differ, all of them listed.</summary>
    private static void AssertTheKey(SortedDictionary<int, MagicPotKeyRow> key, MagicPotRun run, bool compareSounds = true)
    {
        var differences = new List<string>();
        foreach (var row in key.Values)
        {
            differences.AddRange(row.Differences(run.Samples[row.Tick], compareSounds));
        }

        Assert.True(differences.Count == 0, $"{differences.Count} column(s) differ from the key:{Environment.NewLine}{string.Join(Environment.NewLine, differences.Take(40))}");
    }

    // -----------------------------------------------------------------------------------------
    // (w1) the awakening by the bean.
    // -----------------------------------------------------------------------------------------

    private static readonly Regex BeanPotLine = new(@"^ t\s*(\d+) beans \{.*?\} pot \{1: \((\d+), (\d+), (\d+), (-?[\d.]+)\)\} \[(.*)\]", RegexOptions.Compiled);

    [Fact]
    public void W1_TheBeanThrownOnThePot_WakesItAtTheTick64_TheAnimation1LastsUntil86_TheSparkIsMadeAt65_69_To85_AndTheAnimation2Follows_TheKey()
    {
        // The key's rows are printed at each change: a tick without a row holds the columns of the row before it.
        var rows = new List<(int Tick, uint Animation)>();
        var sparks = new List<int>();
        var sound31 = new List<int>();
        foreach (var text in File.ReadAllLines(AnnexFiles.WaterDropAnnex(KeyFolder + "beans_pot_replay.txt")))
        {
            var m = BeanPotLine.Match(text);
            if (!m.Success)
            {
                continue;
            }

            var tick = int.Parse(m.Groups[1].Value, CultureInfo.InvariantCulture);
            rows.Add((tick, uint.Parse(m.Groups[3].Value, CultureInfo.InvariantCulture)));
            sparks.AddRange(Regex.Matches(m.Groups[6].Value, @"\('effect_3BDD8', \[0, 14\]\)").Select(_ => tick));
            sound31.AddRange(Regex.Matches(m.Groups[6].Value, @"\('sound', 31\)").Select(_ => tick));
        }

        uint Asked(int tick) => rows.Last(r => r.Tick <= tick).Animation;

        Assert.Equal(new[] { 65, 69, 73, 77, 81, 85 }, sparks);
        Assert.Equal(new[] { 64 }, sound31);

        using var run = MagicPotRun.Synthetic("w1");
        var pot = run.SpawnPot(134.5, 100);
        run.Go(95, t => t == 1 ? Circle : t == 42 ? Square : 0u);

        for (var t = 42; t <= rows.Last().Tick; t++)
        {
            Assert.True(Asked(t) == run.Samples[t].PotAnimation, $"t{t} pot animation asked: key {Asked(t)}, test {run.Samples[t].PotAnimation}");
        }

        Assert.Equal((0u, 1u, 1u, 2u), (run.Samples[63].PotAnimation, run.Samples[64].PotAnimation, run.Samples[85].PotAnimation, run.Samples[86].PotAnimation));
        Assert.Equal(sparks, run.Effects.Where(e => e.Id == 14).Select(e => e.Tick).ToArray());
        Assert.Equal(sound31, run.Samples.Values.Where(s => s.Sounds.Contains(31)).Select(s => s.Tick).ToArray());
        Assert.Equal(0, run.Effects.Count(e => e.Id == 8));
    }

    // -----------------------------------------------------------------------------------------
    // (w2) the great jump.
    // -----------------------------------------------------------------------------------------

    [Fact]
    public void W2_TheHeroWalksToTheWokenPot_JumpsOntoIt_SinksWithItAndJumpsFromTheHold_TheGreatJumpOf99Pixels_TheKeyOfWalkA()
    {
        var key = MagicPotKeyRow.Read(KeyFolder + "walk_a.txt");
        Assert.Equal((95, 260), (key.Keys.First(), key.Keys.Last()));
        using var run = Walk("w2", key, beans: true);

        AssertTheKey(key, run);

        // the chronology of the plan, read from the DLL's own rows: the landing on the pot at 117 (z 16), the support at 118, the animation 3 at 119, the sink to -12 at 142, the hold (animation 4) at 147,
        // the jump at 175, the animation 5 at 177 (the hero rises 9 pixels in the tick), the apex 99 at 194, the landing at 213.
        var s = run.Samples;
        Assert.Equal(("16.0000", "16.0000", MagicPotSupport.None, MagicPotSupport.Pot), (MagicPotKeyRow.PrintZ(s[117].HeroZ), MagicPotKeyRow.PrintZ(s[118].HeroZ), s[117].Support, s[118].Support));
        Assert.Equal((2u, 3u), (s[118].PotAnimation, s[119].PotAnimation));
        Assert.Equal((3u, 4u, 4u, 5u), (s[146].PotAnimation, s[147].PotAnimation, s[176].PotAnimation, s[177].PotAnimation));
        Assert.Equal(("99.0000", 194), (MagicPotKeyRow.PrintZ(s.Values.Max(x => x.HeroZ)), s.Values.First(x => x.HeroZ == s.Values.Max(y => y.HeroZ)).Tick));
        Assert.Equal((1, 213), (s[213].HeroGround, s.Values.Where(x => x.Tick > 195 && x.HeroGround == 1).Min(x => x.Tick)));
        // the sounds of the pot's sheet: 31 at the awakening (64) and at each sinking (119, 215), 86 at the return (177).
        Assert.Equal(new[] { (64, 31), (119, 31), (177, 86), (215, 31) }, s.Values.SelectMany(x => x.Sounds.Where(MagicPotSample.PotSounds.Contains).Select(sound => (x.Tick, sound))).ToArray());
    }

    // -----------------------------------------------------------------------------------------
    // (w3) the jump from the pot that is still sinking.
    // -----------------------------------------------------------------------------------------

    [Fact]
    public void W3_ASprungJumpFromThePotAtTheTick135_DuringTheAnimation3_IsAnOrdinaryJump_TheApexIs35AndAHalf_TheKeyOfWalkEarly135()
    {
        var key = MagicPotKeyRow.Read(KeyFolder + "walk_early135.txt");
        Assert.Equal((95, 200), (key.Keys.First(), key.Keys.Last()));
        using var run = Walk("w3", key, beans: true);

        AssertTheKey(key, run);

        var apex = run.Samples.Values.Where(x => x.Tick >= 135).Max(x => x.HeroZ);
        Assert.Equal("35.5000", MagicPotKeyRow.PrintZ(apex));
        Assert.DoesNotContain(run.Samples.Values, x => x.PotAnimation == 5);
    }

    // -----------------------------------------------------------------------------------------
    // (w4) the dormant pot.
    // -----------------------------------------------------------------------------------------

    [Fact]
    public void W4_TheDormantPot_IsASolidBlockOf16Pixels_TheHeroStandsOnItAndJumpsFromIt_TheApexIs43AndAHalf_TheKeyOfWalkNowake()
    {
        var key = MagicPotKeyRow.Read(KeyFolder + "walk_nowake.txt");
        Assert.Equal((95, 260), (key.Keys.First(), key.Keys.Last()));
        using var run = Walk("w4", key, beans: false);

        AssertTheKey(key, run);

        Assert.All(run.Samples.Values, x => Assert.Equal((0u, 0, 0), (x.PotAnimation, x.PotZ, x.PotForceZ)));
        Assert.Equal("43.5000", MagicPotKeyRow.PrintZ(run.Samples.Values.Max(x => x.HeroZ)));
        Assert.Equal((1, MagicPotSupport.Pot), (run.Samples[260].HeroGround, run.Samples[260].Support));
        Assert.Equal("16.0000", MagicPotKeyRow.PrintZ(run.Samples[260].HeroZ));
    }

    // -----------------------------------------------------------------------------------------
    // (w5) the sinking and the return by halves.
    // -----------------------------------------------------------------------------------------

    [Fact]
    public void W5_ThePotSinksHalfAPixelPerTickTo12PixelsBelowItsRest_HoldsThere_AndComesBackByHalvesOfTheGap_TheKeyOfWalkA()
    {
        var key = MagicPotKeyRow.Read(KeyFolder + "walk_a.txt");
        using var run = Walk("w5", key, beans: true);
        var s = run.Samples;

        // the rest word is the Z of the pot at its load: the level 0.
        Assert.Equal(0, s[118].PotZ);
        Assert.Equal(0, s[118].PotForceZ);

        // the sinking: 24 ticks of half a pixel, the force -0x8000 written by C74 at the tick 119; the box stops on the ground at -12 and the force stays.
        for (var t = 119; t <= 142; t++)
        {
            Assert.True(unchecked(s[t - 1].PotZ - 0x8000) == s[t].PotZ && s[t].PotForceZ == -0x8000, $"t{t}: the pot sinks by half a pixel: z {s[t].PotZ}, force {s[t].PotForceZ}");
        }

        Assert.Equal(-12 * 65536, s[142].PotZ);
        for (var t = 143; t <= 177; t++)
        {
            Assert.True(s[t].PotZ == -12 * 65536 && s[t].PotForceZ == -0x8000, $"t{t}: the pot holds at -12 with its force kept: z {s[t].PotZ}, force {s[t].PotForceZ}");
        }

        // the return from the animation 5 (the tick 177 starts it, the great jump) until the hero lands on the pot again (the tick 213): each tick the force is half the gap to the rest, and the pot moves by that force.
        for (var t = 178; t <= 213; t++)
        {
            var force = unchecked(0 - s[t - 1].PotZ) >> 1;
            Assert.True(force == s[t].PotForceZ && unchecked(s[t - 1].PotZ + force) == s[t].PotZ, $"t{t}: the pot comes back by half the gap: z {s[t - 1].PotZ} -> {s[t].PotZ}, force {s[t].PotForceZ}, expected {force}");
        }

        Assert.Equal((5u, 2u), (s[194].PotAnimation, s[195].PotAnimation));
        Assert.InRange(s[213].PotZ, -1, 0);
    }
}
