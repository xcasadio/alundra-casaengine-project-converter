#nullable enable
using System;
using System.Collections.Generic;
using System.Linq;
using Xunit;
using Alundra.Ai.Props;
using Alundra.Entities;
using Alundra.Rendering.Effects;
using Alundra.Rng;
using Alundra.Session;
using Alundra.Tests.Audio;
using Alundra.Tests.Hero;
using Alundra.Tests.Support;

namespace Alundra.Tests.Ai.Props;

/// <summary>
/// E20.h3d T1, phase A, (v2) and (v3) and the hand cases (docs/plan-e20-heros.md section 1.30.4b): the pot made by hand, <see cref="MagicPotAi.Tick"/> and <see cref="MagicPotAi.Load"/> called directly. (v2) the spark of the awakening: made at the tick of the animation 1 whose counter is a multiple of 4 and at no other tick,
/// at the pot's position and one raw unit above its Z (ADR-0026), and the two numbers drawn from the generator only when the effect was obtained (a full reservoir and a world without a stage draw nothing); its three forces. (v3) A20 raises the marker (D-H3D-5) and writes the rest word, nothing else; C74 never touches the marker.
/// The hand cases next to the vectors: the support compared to the logic entity of the pot, the three ways a hero is not on it (nobody, another entity, no hero in the world), the sign of the hero's force. The generator is written out by hand in this file.
/// </summary>
[Collection(MusicPlayerSingletonCollection.Name)]
public sealed class MagicPotAiTests : IDisposable
{
    private const int Px = CarryBench.Px;

    private readonly ulong _previousSeed = GameRandom.RandomSeed;

    public MagicPotAiTests() => GameState.Instance.ResetForTests();

    public void Dispose()
    {
        GameRandom.RandomSeed = _previousSeed;
        GameState.Instance.ResetForTests();
    }

    private static uint Step(uint state) => unchecked(state * 0x7D2B89DDu + 0xE06A02E7u);

    private static int Hi(uint draw, uint factor) => (int)(((ulong)draw * factor) >> 32);

    private static uint State() => unchecked((uint)GameRandom.RandomSeed);

    private static void SetRest(EntityScriptProxy pot, int rest)
    {
        for (var i = 0; i < 4; i++)
        {
            pot.Bytes[i] = unchecked((byte)(rest >> (8 * i)));
        }
    }

    /// <summary>A pot at (134.5, 100, 16) px asking <paramref name="animation"/>, its counter <paramref name="counter"/>, its rest at 16 px, with a hero in a world that has an effect stage (or not).</summary>
    private static (EntityScriptProxy Pot, EntityScriptProxy Hero, PickupHost Host) World(uint animation, int counter = 0, bool stage = true, bool hero = true)
    {
        var pot = CarryBench.Make("pot", (int)(134.5 * 65536), 100 * Px, 16 * Px);
        pot.SpriteType = MagicPotAi.SpriteType;
        pot.TargetAnimationId = animation;
        pot.FrameCounter = counter;
        SetRest(pot, 16 * Px);
        var heroProxy = CarryBench.Make("hero", 100 * Px, 100 * Px, 0);
        heroProxy.IsPlayer = true;
        var host = new PickupHost { Hero = hero ? heroProxy : null, Stage = stage ? new EffectStage() : null };
        return (pot, heroProxy, host);
    }

    private static EffectSlot[] Slots(PickupHost host)
    {
        host.Stage!.RunFrame(0, Array.Empty<bool>());
        return host.Stage.Reservoir.ActiveSlots.ToArray();
    }

    // ------------------------------------------------------------------------------------------------------------------------------------------------------------------------
    // (v2) the spark.
    // ------------------------------------------------------------------------------------------------------------------------------------------------------------------------

    [Fact]
    public void V2_TheSpark_IsMadeAtTheAnimation1AloneAndOnlyWhenTheCounterIsAMultipleOf4_ThenTwoNumbersAreDrawn()
    {
        foreach (var animation in new uint[] { 0, 1, 2, 3, 4, 5, 6, 0xFFFFFFFF })
        {
            for (var counter = 0; counter <= 16; counter++)
            {
                var (pot, _, host) = World(animation, counter);
                GameRandom.RandomSeed = 777;

                MagicPotAi.Tick(pot, host);

                var spark = animation == 1 && (counter & 3) == 0;
                Assert.True(spark == (Slots(host).Length == 1), $"animation {animation}, counter {counter}: the spark");
                Assert.True(spark ? Step(Step(777)) == State() : State() == 777, $"animation {animation}, counter {counter}: the two numbers");
            }
        }
    }

    [Theory]
    [InlineData(0x12345678u)]
    [InlineData(777u)]
    [InlineData(0xFFFFFFFFu)]
    public void V2_TheSpark_IsTheEffect14AtThePotAndOneRawUnitAboveItsZ_WithItsThreeForces(uint seed)
    {
        var (pot, _, host) = World(1, 8);
        pot.PosZ = 0x123456;
        GameRandom.RandomSeed = seed;
        var first = Step(seed);
        var second = Step(first);

        MagicPotAi.Tick(pot, host);

        var slot = Assert.Single(Slots(host));
        Assert.Equal((false, 14, 0), (slot.TargetMapTable, slot.TargetEffect, slot.TargetAnimation));
        Assert.Equal(((int)(134.5 * 65536), 100 * Px, 0x123457), (slot.X, slot.Y, slot.Z));
        Assert.Equal(Hi(first, 0x30001) - 0x18000, slot.ForceX);
        Assert.Equal(Hi(second, 0x20001) - 0x10000, slot.ForceY);
        Assert.Equal(0x20000, slot.ForceZ);
        Assert.Equal(second, State());
    }

    [Fact]
    public void V2_ASparkThatIsNotObtained_DrawsNothing_AFullReservoirOrNoStage_AndTheAnimationStaysAsked()
    {
        // positive case: a stage with room draws twice.
        var (pot, _, host) = World(1, 8);
        GameRandom.RandomSeed = 777;
        MagicPotAi.Tick(pot, host);
        Assert.Equal(Step(Step(777)), State());

        // a full reservoir (the 128 slots busy): no effect, no draw.
        var (second, _, full) = World(1, 8);
        for (var i = 0; i < EffectReservoir.SlotCount; i++)
        {
            Assert.NotNull(full.Stage!.CreateNow(false, 14, 0, 0, 0, 0));
        }

        GameRandom.RandomSeed = 777;
        MagicPotAi.Tick(second, full);
        Assert.Equal(777u, State());
        Assert.Equal(EffectReservoir.SlotCount, Slots(full).Length);
        Assert.Equal(1u, second.TargetAnimationId);

        // no stage at all.
        var (third, _, bare) = World(1, 8, stage: false);
        GameRandom.RandomSeed = 777;
        MagicPotAi.Tick(third, bare);
        Assert.Equal(777u, State());
        Assert.Equal(1u, third.TargetAnimationId);
    }

    [Fact]
    public void V2_TheAnimation1_WritesNothingButTheSpark_NotTheForceNorTheAnimation()
    {
        var (pot, hero, host) = World(1, 4);
        pot.ForceZ = 0x1357;
        hero.ForceZ = 0x2468;

        MagicPotAi.Tick(pot, host);

        Assert.Equal((1u, 0x1357, 0x2468), (pot.TargetAnimationId, pot.ForceZ, hero.ForceZ));
        Assert.Equal(((int)(134.5 * 65536), 100 * Px, 16 * Px), (pot.PosX, pot.PosY, pot.PosZ));
    }

    // ------------------------------------------------------------------------------------------------------------------------------------------------------------------------
    // (v3) the marker.
    // ------------------------------------------------------------------------------------------------------------------------------------------------------------------------

    [Theory]
    [InlineData(0)]
    [InlineData(16 * Px)]
    [InlineData(-3 * Px)]
    public void V3_A20_RaisesTheMarkerAndWritesTheRestWord_AndNothingElse(int z)
    {
        var (pot, hero, host) = World(0);
        pot.PosZ = z;
        SetRest(pot, 0x7B7B7B7B);
        pot.Flags = 0x6080;
        pot.ForceZ = 0x1357;
        pot.Status = EntityStatus.Normal;
        GameRandom.RandomSeed = 777;
        Assert.False(pot.HasLogicalZ);

        MagicPotAi.Load(pot);

        Assert.True(pot.HasLogicalZ);
        Assert.Equal(unchecked((uint)z), MagicPotVector.RestOf(pot));
        Assert.Equal((z, 0x1357, 0x6080u, 0u, 777u), (pot.PosZ, pot.ForceZ, pot.Flags, pot.TargetAnimationId, State()));
        Assert.Equal(EntityStatus.Normal, pot.Status);
        Assert.Empty(Slots(host));
        Assert.Equal(0, hero.ForceZ);
    }

    [Theory]
    [InlineData(false)]
    [InlineData(true)]
    public void V3_C74_NeverTouchesTheMarker_WhateverTheAnimation(bool marked)
    {
        foreach (var animation in new uint[] { 0, 1, 2, 3, 4, 5, 6, 0xFFFFFFFF })
        {
            var (pot, hero, host) = World(animation, 4);
            pot.HasLogicalZ = marked;
            hero.RidingEntity = pot.LogicContextEntity;

            MagicPotAi.Tick(pot, host);

            Assert.True(marked == pot.HasLogicalZ, $"animation {animation}");
        }
    }

    // ------------------------------------------------------------------------------------------------------------------------------------------------------------------------
    // The hand cases: the support, the force, the table.
    // ------------------------------------------------------------------------------------------------------------------------------------------------------------------------

    [Theory]
    [InlineData(2u, 16, 16, 0)]
    [InlineData(2u, 16, 10, 3 * Px)]
    [InlineData(2u, 16, 30, -7 * Px)]
    [InlineData(2u, 16, 17, -(Px / 2))]
    [InlineData(5u, 16, 4, 6 * Px)]
    [InlineData(5u, 16, 40, -12 * Px)]
    [InlineData(5u, 16, 15, Px / 2)]
    public void TheRest_TheAnimations2And5_PullThePotBackByHalvesOfTheGap(uint animation, int restPx, int zPx, int expectedForce)
    {
        var (pot, hero, host) = World(animation);
        SetRest(pot, restPx * Px);
        pot.PosZ = zPx * Px;

        MagicPotAi.Tick(pot, host);

        Assert.Equal((expectedForce, animation), (pot.ForceZ, pot.TargetAnimationId));
        Assert.Equal(0, hero.ForceZ);
    }

    [Fact]
    public void TheRest_TheGapIsASignedDifferenceOf32Bits_AndHalvedWithTheSignKept()
    {
        var (pot, _, host) = World(2);
        SetRest(pot, 5);
        pot.PosZ = 0;
        MagicPotAi.Tick(pot, host);
        Assert.Equal(2, pot.ForceZ);

        var (odd, _, host2) = World(5);
        SetRest(odd, 0);
        odd.PosZ = 5;
        MagicPotAi.Tick(odd, host2);
        Assert.Equal(-3, odd.ForceZ);

        var (wrap, _, host3) = World(2);
        SetRest(wrap, int.MinValue + 10);
        wrap.PosZ = int.MaxValue - 5;
        MagicPotAi.Tick(wrap, host3);
        Assert.Equal(unchecked(int.MinValue + 10 - (int.MaxValue - 5)) >> 1, wrap.ForceZ);
    }

    [Fact]
    public void TheAnimation2_WithTheHeroOnThePot_PushesItDownBy0x8000AndStartsTheAnimation3_WhateverTheRest()
    {
        var (pot, hero, host) = World(2);
        SetRest(pot, 40 * Px);
        hero.RidingEntity = pot.LogicContextEntity;

        MagicPotAi.Tick(pot, host);

        Assert.Equal((-0x8000, 3u), (pot.ForceZ, pot.TargetAnimationId));
    }

    [Fact]
    public void TheAnimation2_WithTheHeroOnAnotherEntity_IsTheRestPullAlone()
    {
        var (pot, hero, host) = World(2);
        SetRest(pot, 20 * Px);
        hero.RidingEntity = CarryBench.Make("other").LogicContextEntity;

        MagicPotAi.Tick(pot, host);

        Assert.Equal((2 * Px, 2u), (pot.ForceZ, pot.TargetAnimationId));
    }

    [Fact]
    public void TheAnimation3_StaysWhileTheHeroIsOnThePot_AndReturnsTo2WhenHeIsNot_NobodyAnotherEntityOrNoHero()
    {
        var (on, onHero, onHost) = World(3);
        onHero.RidingEntity = on.LogicContextEntity;
        on.ForceZ = 0x1357;
        MagicPotAi.Tick(on, onHost);
        Assert.Equal((3u, 0x1357), (on.TargetAnimationId, on.ForceZ));

        var (nobody, _, nobodyHost) = World(3);
        MagicPotAi.Tick(nobody, nobodyHost);
        Assert.Equal(2u, nobody.TargetAnimationId);

        var (other, otherHero, otherHost) = World(3);
        otherHero.RidingEntity = CarryBench.Make("other").LogicContextEntity;
        MagicPotAi.Tick(other, otherHost);
        Assert.Equal(2u, other.TargetAnimationId);

        var (alone, _, aloneHost) = World(3, hero: false);
        MagicPotAi.Tick(alone, aloneHost);
        Assert.Equal(2u, alone.TargetAnimationId);
    }

    [Fact]
    public void TheAnimation4_HoldsWhileTheHeroIsOnThePot()
    {
        var (pot, hero, host) = World(4);
        hero.RidingEntity = pot.LogicContextEntity;
        hero.ForceZ = 0x50000;
        pot.ForceZ = 0x1357;

        MagicPotAi.Tick(pot, host);

        Assert.Equal((4u, 0x1357, 0x50000), (pot.TargetAnimationId, pot.ForceZ, hero.ForceZ));
    }

    [Theory]
    [InlineData(1, 0x98000, 5u)]
    [InlineData(0x7FFFFFFF, 0x98000, 5u)]
    [InlineData(0, 0, 2u)]
    [InlineData(-1, -1, 2u)]
    [InlineData(-0x10000, -0x10000, 2u)]
    public void TheAnimation4_WithTheHeroGone_GivesTheGreatJumpOnlyToAHeroThatIsRising(int heroForce, int expectedHeroForce, uint expectedAnimation)
    {
        var (pot, hero, host) = World(4);
        hero.ForceZ = heroForce;

        MagicPotAi.Tick(pot, host);

        Assert.Equal((expectedHeroForce, expectedAnimation), (hero.ForceZ, pot.TargetAnimationId));
        Assert.Equal(0, pot.ForceZ);
    }

    [Fact]
    public void TheAnimation4_WithNoHeroInTheWorld_GoesBackTo2()
    {
        var (pot, _, host) = World(4, hero: false);

        MagicPotAi.Tick(pot, host);

        Assert.Equal(2u, pot.TargetAnimationId);
    }

    [Fact]
    public void TheAnimationsOutsideTheTable_DoNothing_ZeroSixAndTheWordsBelowAndAbove()
    {
        foreach (var animation in new uint[] { 0, 6, 7, 100, 0x80000000, 0xFFFFFFFF })
        {
            var (pot, hero, host) = World(animation, 4);
            pot.ForceZ = 0x1357;
            hero.ForceZ = 0x2468;
            hero.RidingEntity = pot.LogicContextEntity;
            GameRandom.RandomSeed = 777;

            MagicPotAi.Tick(pot, host);

            Assert.True((animation, 0x1357, 0x2468, 777u, 0) == (pot.TargetAnimationId, pot.ForceZ, hero.ForceZ, State(), Slots(host).Length), $"animation {animation}");
        }
    }
}
