#nullable enable
using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Security.Cryptography;
using System.Text;
using Xunit;
using Alundra.Ai.Props;
using Alundra.Rng;
using Alundra.Session;
using Alundra.Tests.Audio;
using Alundra.Tests.Support;

namespace Alundra.Tests.Ai.Props;

/// <summary>
/// E20.h3d T1, phase A, (v1) (docs/plan-e20-heros.md section 1.30.4b): A20 (<c>0x800619DC</c>) and C74 (<c>0x8007BB9C</c>) against the vectors that the oracle made from the real code of the binary and replayed from an empty memory (T0, then the seeded copy of
/// E20.h3e0b, <c>docs/plan-e20-annexe/e20-h3e/h3e0b/keys/h3d/</c>): <c>goldens_pot.json</c> (25 vectors of each function, 0 read of an unlisted word) and <c>goldens_pot_extra.json</c> (the four vectors of the revision 1: the animation 1 with the counter at 4, the animation 2 with the support
/// the pot, the animation 4 with the hero gone and <c>H.ForceZ</c> zero and negative). Each vector is played through <see cref="MagicPotAi.Load"/> or <see cref="MagicPotAi.Tick"/> on entities made by hand: every word the real code wrote is compared, and every word it did not write is compared with
/// what was laid out (a stray write shows). The Z of the DLL is the binary's minus one raw unit (ADR-0026), laid out and compared as <see cref="MagicPotVector"/> says. The generator is the game's, posed at the word the vector read.
/// </summary>
[Collection(MusicPlayerSingletonCollection.Name)]
public sealed class MagicPotAiVectorTests : IDisposable
{
    private const string GoldensSha256 = "11e9554908e4dd65913b82c2139ebc2fb8b7a45343552fe6e0144790c8134816";

    private const string ExtraSha256 = "564c2a10cef3176e1de7f997f680d638539aa7774bcc11c81917f79bea46e141";

    private readonly ulong _previousSeed = GameRandom.RandomSeed;

    public MagicPotAiVectorTests() => GameState.Instance.ResetForTests();

    public void Dispose()
    {
        GameRandom.RandomSeed = _previousSeed;
        GameState.Instance.ResetForTests();
    }

    private static string Sha(string relative)
    {
        var text = File.ReadAllText(AnnexFiles.WaterDropAnnex(relative)).Replace("\r\n", "\n");
        return Convert.ToHexString(SHA256.HashData(Encoding.UTF8.GetBytes(text))).ToLowerInvariant();
    }

    [Fact]
    public void V1_TheVectorFiles_AreTheOnesT0Pinned_25VectorsOfEachFunctionAndTheFourNewOnes()
    {
        Assert.Equal(GoldensSha256, Sha(MagicPotVector.GoldensFile));
        Assert.Equal(ExtraSha256, Sha(MagicPotVector.ExtraFile));

        var goldens = MagicPotVector.Goldens();
        Assert.Equal(25, goldens.Count(v => v.Function == "A20"));
        Assert.Equal(25, goldens.Count(v => v.Function == "C74"));
        Assert.Equal(
            new[] { "v1_anim1_plus1c_4", "v2_anim2_support_is_the_pot", "v3a_anim4_hero_gone_forcez_0", "v3b_anim4_hero_gone_forcez_negative" },
            MagicPotVector.Extra().Select(v => v.Label).ToArray());
        Assert.All(MagicPotVector.Extra(), v => Assert.Equal("C74", v.Function));
    }

    /// <summary>A20: the rest word takes the Z (one lower in the DLL), the marker is raised, and nothing else moves.</summary>
    private static void ReplayA20(MagicPotVector v)
    {
        var why = $"A20 vector {v.Index}";
        var layout = v.Build();
        var pot = layout.Pot;
        var z = pot.PosZ;
        var seed = (uint)GameRandom.RandomSeed;
        Assert.False(pot.HasLogicalZ);

        MagicPotAi.Load(pot);

        var written = v.PotWrote(0x274) ?? throw new InvalidOperationException($"{why}: the real code writes the rest word");
        Assert.True(unchecked(written - 1) == MagicPotVector.RestOf(pot), $"{why}: the rest word is the Z of the pot (the binary's minus 1)");
        Assert.True(z == pot.PosZ, $"{why}: PosZ is only read");
        Assert.True(pot.HasLogicalZ, $"{why}: the marker (D-H3D-5)");
        Assert.True(MagicPotVector.FreeWord == pot.ForceZ && MagicPotVector.FreeAnimation == pot.TargetAnimationId, $"{why}: nothing else of the pot is written");
        Assert.True(unchecked((uint)MagicPotVector.FreeWord) == unchecked((uint)pot.PosX) && unchecked((uint)MagicPotVector.FreeWord) == unchecked((uint)pot.PosY) && unchecked((uint)MagicPotVector.FreeWord) == unchecked((uint)pot.FrameCounter), $"{why}: nor its position and counter");
        Assert.True(unchecked((uint)MagicPotVector.FreeWord) == unchecked((uint)layout.Hero.ForceZ), $"{why}: nor the hero");
        Assert.True(seed == (uint)GameRandom.RandomSeed, $"{why}: no draw");
        Assert.Empty(Effects(layout));
    }

    private static Alundra.Rendering.Effects.EffectSlot[] Effects(MagicPotVector.Layout layout)
    {
        layout.Host.Stage!.RunFrame(0, Array.Empty<bool>());
        return layout.Host.Stage.Reservoir.ActiveSlots.ToArray();
    }

    /// <summary>C74: every word the real code wrote, and no other word of the pot, the hero, the generator or the stage.</summary>
    private static void ReplayC74(MagicPotVector v)
    {
        var why = $"C74 vector {v.Index} ({v.Label}, animation {v.Animation})";
        var layout = v.Build();
        var pot = layout.Pot;
        var hero = layout.Hero;
        var seedBefore = v.RandomRead ?? (uint)MagicPotVector.FreeSeed;
        GameRandom.RandomSeed = seedBefore;
        var support = hero.RidingEntity;
        var (x, y, z, counter) = (pot.PosX, pot.PosY, pot.PosZ, pot.FrameCounter);
        var rest = MagicPotVector.RestOf(pot);
        Assert.False(pot.HasLogicalZ);

        MagicPotAi.Tick(pot, layout.Host);

        Assert.True((v.PotWrote(0x88) ?? v.Animation) == pot.TargetAnimationId, $"{why}: the animation asked");
        Assert.True((v.PotWrote(0xB8) ?? unchecked((uint)MagicPotVector.FreeWord)) == unchecked((uint)pot.ForceZ), $"{why}: ForceZ of the pot");
        Assert.True((v.HeroWrote(0xB8) ?? v.HeroRead(0xB8) ?? unchecked((uint)MagicPotVector.FreeWord)) == unchecked((uint)hero.ForceZ), $"{why}: ForceZ of the hero");
        Assert.True((x, y, z, counter, rest) == (pot.PosX, pot.PosY, pot.PosZ, pot.FrameCounter, MagicPotVector.RestOf(pot)), $"{why}: the position, the counter and the rest word are only read");
        Assert.True(ReferenceEquals(support, hero.RidingEntity), $"{why}: the support of the hero is only read");
        Assert.False(pot.HasLogicalZ, $"{why}: C74 does not touch the marker");
        Assert.True((v.RandomWrote ?? seedBefore) == (uint)GameRandom.RandomSeed, $"{why}: the generator");

        var made = Effects(layout);
        var journal = v.Effects;
        Assert.True(journal.Count == made.Length, $"{why}: {journal.Count} effect(s) expected, {made.Length} made");
        for (var i = 0; i < journal.Count; i++)
        {
            var (mapTable, effect, animation, jx, jy, jz) = journal[i];
            var slot = made[i];
            Assert.True((mapTable != 0, (int)effect, (int)animation, jx, jy, jz) == (slot.TargetMapTable, slot.TargetEffect, slot.TargetAnimation, slot.X, slot.Y, slot.Z), $"{why}: the effect (the Z is the binary's, the pot's plus 1)");
            Assert.True((MagicPotVector.I(v.EffectWrote(0x54)!.Value), MagicPotVector.I(v.EffectWrote(0x58)!.Value), MagicPotVector.I(v.EffectWrote(0x5C)!.Value)) == (slot.ForceX, slot.ForceY, slot.ForceZ), $"{why}: the three forces of the spark");
        }
    }

    [Fact]
    public void V1_A20_TheTwentyFiveVectors_WriteTheRestWordAndNothingElse_AndPoseTheMarker()
    {
        var vectors = MagicPotVector.Goldens().Where(v => v.Function == "A20").ToArray();
        Assert.Equal(25, vectors.Length);
        foreach (var v in vectors)
        {
            ReplayA20(v);
        }
    }

    [Fact]
    public void V1_C74_TheTwentyFiveVectors_FollowTheOracleWordForWord_EveryAnimationTheSupportAndTheSpark()
    {
        var vectors = MagicPotVector.Goldens().Where(v => v.Function == "C74").ToArray();
        Assert.Equal(25, vectors.Length);
        foreach (var v in vectors)
        {
            ReplayC74(v);
        }

        // what the 25 cover: every animation of the table, one past it (6), a negative one, the support the pot and not, the single spark.
        Assert.Equal(new uint[] { 0, 1, 2, 3, 4, 5, 6, 0xFFFFFFFF }, vectors.Select(v => v.Animation).Distinct().OrderBy(a => a).ToArray());
        Assert.Equal(1, vectors.Count(v => v.Effects.Count == 1));
        Assert.Equal(new[] { 3, 4 }, vectors.Where(v => v.HeroRead(0x12C) == v.Self).Select(v => (int)v.Animation).Distinct().OrderBy(a => a).ToArray());
    }

    [Theory]
    [InlineData(0, "v1_anim1_plus1c_4")]
    [InlineData(1, "v2_anim2_support_is_the_pot")]
    [InlineData(2, "v3a_anim4_hero_gone_forcez_0")]
    [InlineData(3, "v3b_anim4_hero_gone_forcez_negative")]
    public void V1_C74_TheFourNewVectors_FollowTheOracle(int index, string label)
    {
        var v = MagicPotVector.Extra()[index];
        Assert.Equal(label, v.Label);

        ReplayC74(v);
    }

    [Fact]
    public void V1_C74_TheNewVectors_ReachWhatTheTwentyFiveDoNot()
    {
        var extra = MagicPotVector.Extra();

        // the animation 1 with the counter at 4: the spark at a multiple of 4 that is not a multiple of 8 (the 25 have 8, 65 and nothing else).
        Assert.Equal(4u, extra[0].PotRead(0x1C));
        Assert.Single(extra[0].Effects);
        Assert.Equal(new uint?[] { 8, 65 }, MagicPotVector.Goldens().Where(v => v.Function == "C74" && v.Animation == 1).Select(v => v.PotRead(0x1C)).OrderBy(c => c).ToArray());

        // the animation 2 with the support the pot: ForceZ -0x8000 and the animation 3 (the 25 have the support the pot only at the animations 3 and 4).
        Assert.Equal(extra[1].Self, extra[1].HeroRead(0x12C));
        Assert.Equal(0xFFFF8000u, extra[1].PotWrote(0xB8));
        Assert.Equal(3u, extra[1].PotWrote(0x88));

        // the animation 4 with the hero gone and a force that is not positive: back to 2, the hero untouched.
        Assert.Equal(0u, extra[2].HeroRead(0xB8));
        Assert.True(MagicPotVector.I(extra[3].HeroRead(0xB8)!.Value) < 0);
        Assert.All(new[] { extra[2], extra[3] }, v =>
        {
            Assert.Equal(2u, v.PotWrote(0x88));
            Assert.Null(v.HeroWrote(0xB8));
        });
    }
}
