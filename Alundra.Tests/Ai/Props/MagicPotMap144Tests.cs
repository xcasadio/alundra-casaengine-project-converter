#nullable enable
using System;
using System.Collections.Generic;
using System.Linq;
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
/// E20.h3d T1, phase A, (w6) (docs/plan-e20-heros.md section 1.30.4b, revision 1.2 and T0 bis): the magic pot on the REAL map 144, from the very cell of the preset <c>haricots-m144</c>. The pot is the record 42 of the map, born by the LOAD of the map: it is not marked <c>HasLogicalZ</c> and the test never marks it (the marker is A20's, run at the head of the pot's first tick, D-H3D-5);
/// no frame runs before the tick 1, no cell is synthetic. The beans thrown north from the cell wake it, Alundra jumps onto it (it is a wall for a hero on the ground) and sinks with it, and the great jump from the hold lands on the ledge of the row 14 (z 64, tick 204). Every column that T0 bis (P7) proved equal to the key
/// is compared with <c>docs/plan-e20-annexe/e20-h3d/keys/m144_full_hold25.txt</c> (one line per tick from the tick 1 to 240, made twice at the same manifest on the oracle seeded by D-H3E0B-2, its lines from the tick 100 equal to the seeded <c>m144_wake_hold25.txt</c>): the hero's animation asked, x, y, z, <c>ForceZ</c>, ground flag and support (and that the
/// support is the pot's logic entity), the pot's animation asked, z and <c>ForceZ</c>; NO tolerance but the one raw unit of the Z of ADR-0026. The sounds and the effects are not among them. This is the test that tells the marker came from the load: the same pot unmarked drops 4 pixels in one tick at the end of its sinking and Alundra loses her support for three ticks (T0, probe P2).
/// </summary>
[Collection(MusicPlayerSingletonCollection.Name)]
public sealed class MagicPotMap144Tests : IDisposable
{
    private const string Key = "e20-h3d/keys/m144_full_hold25.txt";

    public MagicPotMap144Tests() => Reset();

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

    /// <summary>The entries of the key, written out: the Circle at the tick 4 (the beans in the hands), the Square at 50 (thrown), Up from 100 to 113 (the hero climbs), the Cross at 106 (the jump onto the pot), the Cross at 170 (the great jump) with Up from 170 to 195.</summary>
    private static uint Pad(int t)
        => (t >= 100 && t <= 113 || t >= 170 && t <= 195 ? MagicPotRun.Up : 0u) | (t == 4 ? MagicPotRun.Circle : t == 50 ? MagicPotRun.Square : t == 106 || t == 170 ? MagicPotRun.Cross : 0u);

    [Fact]
    public void W6_TheRealMap144_ThePotBornByTheLoadIsMarkedByItsOwnProgram_TheWakeTheSinkingTheSupportAndTheGreatJumpToTheLedgeAreTheKeyTickByTick()
    {
        var key = MagicPotKeyRow.Read(Key);
        Assert.Equal((1, 240), (key.Keys.First(), key.Keys.Last()));
        Assert.All(key.Values, row => Assert.True(Pad(row.Tick) == row.Hold, $"t{row.Tick}: the entries of the test are the key's: {row.Hold:X4}, test {Pad(row.Tick):X4}"));

        using var run = MagicPotRun.Real144("w6");
        var pot = run.Pot!;

        // the pot as the load of the map made it: no frame has run, nothing marked it.
        Assert.Equal(0, run.Arc.Frame);
        Assert.False(pot.HasLogicalZ);
        Assert.False(pot.JoinsBirthTick);
        Assert.Equal(16 * 65536, pot.PosZ);

        run.Go(240, Pad);

        var differences = new List<string>();
        foreach (var row in key.Values)
        {
            differences.AddRange(row.Differences(run.Samples[row.Tick], compareSounds: false));
        }

        Assert.True(differences.Count == 0, $"{differences.Count} column(s) differ from the key:{Environment.NewLine}{string.Join(Environment.NewLine, differences.Take(40))}");

        // the marker came from A20 at the head of the first tick, and the rest word is the load's Z: 16 pixels.
        Assert.True(pot.HasLogicalZ);
        Assert.Equal(16u * 65536, MagicPotVector.RestOf(pot));

        // the milestones of the plan: the landing on the pot at the tick 123 (z 32), the sinking from 15.5 to 4 in 24 ticks with the hero on it all along, the great jump and the landing on the ledge at 204 (z 64).
        var s = run.Samples;
        Assert.Equal(("32.0000", MagicPotSupport.Pot), (MagicPotKeyRow.PrintZ(s[124].HeroZ), s[124].Support));
        Assert.Equal(("15.5000", "4.0000", 3u), (MagicPotKeyRow.PrintZ(s[125].PotZ), MagicPotKeyRow.PrintZ(s[148].PotZ), s[148].PotAnimation));
        Assert.All(Enumerable.Range(124, 170 - 124), t => Assert.True(s[t].Support == MagicPotSupport.Pot && s[t].HeroGround == 1, $"t{t}: the hero is carried by the pot all along"));
        Assert.Equal(("64.0000", 1), (MagicPotKeyRow.PrintZ(s[204].HeroZ), s[204].HeroGround));
    }
}
