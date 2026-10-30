#nullable enable
using System;
using System.Collections.Generic;
using System.Linq;
using Xunit;
using Alundra.Audio;
using Alundra.Entities;
using Alundra.Hero;
using Alundra.Rendering.Effects;
using Alundra.Rng;
using Alundra.Session;
using Alundra.Tests.Rendering.Effects;
using Alundra.Tests.Rng;
using Alundra.Tests.Support;

namespace Alundra.Tests.Hero;

/// <summary>
/// E20.e2 T1 (docs/plan-e20-heros.md section 1.27c): the BODIES of <see cref="PlayerAnimationEffects"/> (the steps, the run, the landing, the dive, the sand) on the hero rig of E20.b with a recorder of the sounds and an effect stage, called state by state
/// (<c>PlayerAnimationEffects.Create(hero, mode)</c>, the way <c>FlailBounceTests</c> calls it): (c2) the creations are queued and the draws happen when the stage applies them; (s1) the sounds by slope, their cadence, the id 0 never asked; (d1) the effect
/// of the map is the one the clouds carry; (z1) the Z of the effects, on a bare ground and on a solid entity. The numbers of the tables are those of the executable (<see cref="HeroStepTablesTests"/>), the cadences those of the oracle of T0
/// (<c>docs/plan-e20-annexe/e20-e2/t0/replay</c>). Against the T1 skeleton (the bodies are stubs) every test but the ones that expect nothing is red.
/// </summary>
[Collection(RandomStaticStateCollection.Name)]
public sealed class PlayerAnimationEffectsTests : IDisposable
{
    private static readonly string Root = SaveGameDirectorTestSupport.FindProjectRoot();

    private const uint Seed = 0x12345678u;

    private static readonly short[] RunSounds = { 12, 21, 19, 16, 21, 0, 12, 0 };
    private static readonly short[] WalkSounds = { 0, 20, 18, 16, 0, 0, 0, 0 };
    private static readonly short[] LandingSounds = { 11, 21, 19, 17, 21, 0, 11, 0 };

    public PlayerAnimationEffectsTests()
    {
        GameRandom.Reset();
        GameState.Instance.ResetForTests();
    }

    public void Dispose()
    {
        NativeEffects.CreatedForTests = null;
        NativeEffects.StepDustCreatedForTests = null;
        PlayerAnimationEffects.StubCallsForTests = null;
        GameRandom.Reset();
        GameState.Instance.ResetForTests();
    }

    /// <summary>The hero rig with the recorder of the sounds, an effect stage over the bank of the map 163 (the global effects 6 and 7), and the dust of the stage told by the dedicated seam.</summary>
    private sealed class Bench
    {
        public required JumpHeroRig Rig { get; init; }

        public required RecordingSoundPlayer Sounds { get; init; }

        public required EffectStage Stage { get; init; }

        public List<(int Id, int X, int Y, int Z)> Dust { get; } = new();

        public EntityScriptProxy Hero => Rig.Hero;

        public static Bench Build(int dustEffect = 7)
        {
            var rig = JumpHeroRig.Build(freePad: true);
            var sounds = new RecordingSoundPlayer();
            rig.Host.SoundPlayer = sounds;
            var stage = new EffectStage();
            stage.Load(EffectGolden.BankOf(Root, 163));
            rig.Host.EffectStage = stage;
            rig.Host.DustEffectIndex = dustEffect;
            var bench = new Bench { Rig = rig, Sounds = sounds, Stage = stage };
            NativeEffects.StepDustCreatedForTests = slot => bench.Dust.Add((slot.TargetEffect, slot.X, slot.Y, slot.Z));
            return bench;
        }

        /// <summary>Poses the hero as the oracle's context says: the state, the slope, <c>+0x1C</c>, <c>+0xB0</c>, the forces, the ground.</summary>
        public void Pose(uint state, int slope = 0, int frameCounter = 0, int forceX = 0, int forceY = 0, int endCounter = 0, int forceZ = 0, bool onGround = true)
        {
            Hero.TargetAnimationId = state;
            Hero.Slope_18c = slope;
            Hero.FrameCounter = frameCounter;
            Hero.ForceX = forceX;
            Hero.ForceY = forceY;
            Hero.ForceZ = forceZ;
            Hero.AnimCompleteCounter = endCounter;
            Hero.IsOnGround = onGround ? 1 : 0;
            Hero.LandingLatch = 0;
        }

        /// <summary>The body, in the free mode; returns the sounds it asked.</summary>
        public List<int> Call(int mode = PlayerAnimationEffects.FreeMode)
        {
            Sounds.Requests.Clear();
            PlayerAnimationEffects.Create(Hero, mode);
            return Sounds.Requests.ToList();
        }

        /// <summary>The stage applies what was queued (one tick): the clouds are created and their numbers drawn; returns the dust of this application.</summary>
        public List<(int Id, int X, int Y, int Z)> Apply()
        {
            Dust.Clear();
            Stage.RunFrame(1, new bool[1]);
            return Dust.ToList();
        }
    }

    // ---------------------------------------------------------------------------------------------------------------------------------------------------------------
    // (c2) the creations are queued
    // ---------------------------------------------------------------------------------------------------------------------------------------------------------------

    [Fact]
    public void C2_TheCloudOfTheRun_IsQueued_TheBodyDrawsNothing_TheStageDrawsOneNumberAndCreatesIt()
    {
        var bench = Bench.Build();
        bench.Pose(0x03, frameCounter: 28, forceX: 193536);
        GameRandom.RandomSeed = Seed;

        bench.Call();

        Assert.Equal(Seed, (uint)GameRandom.RandomSeed); // CreateNow would have drawn the number at once.
        Assert.Equal(0, bench.Stage.Reservoir.ActiveCount);
        Assert.Empty(bench.Dust);

        var applied = bench.Apply();

        Assert.Equal(new[] { 7 }, applied.Select(d => d.Id));
        Assert.Equal(1, bench.Stage.Reservoir.ActiveCount);
        Assert.Equal(0xB806E07Fu, (uint)GameRandom.RandomSeed); // one number, at the application (X6/P-sprint tick 29).
    }

    [Fact]
    public void C2_TheCloudsOfTheLanding_AreQueued_TheBodyDrawsNothing_TheStageDrawsSixNumbersAndCreatesThree()
    {
        var bench = Bench.Build();
        bench.Pose(0x2C);
        GameRandom.RandomSeed = Seed;

        bench.Call();

        Assert.Equal(Seed, (uint)GameRandom.RandomSeed);
        Assert.Equal(0, bench.Stage.Reservoir.ActiveCount);
        Assert.Empty(bench.Dust);

        var applied = bench.Apply();

        Assert.Equal(new[] { 7, 7, 7 }, applied.Select(d => d.Id));
        Assert.Equal(3, bench.Stage.Reservoir.ActiveCount);
        Assert.Equal(0xA3E4185Eu, (uint)GameRandom.RandomSeed); // six numbers (P-jump tick 22).
    }

    [Fact]
    public void C2_ACreationOfTheTickIsAppliedAfterTheDirectDrawsOfTheSameTick_ThePositionOfTheStageDecidesTheOrder()
    {
        // ADR-0077 "Consequences": the draws of a queued creation happen at the application, AFTER a direct draw made by another entity of the same tick. The cloud of the run takes the SECOND number of the stream, not the first.
        var bench = Bench.Build();
        bench.Pose(0x03, frameCounter: 28, forceX: 193536);
        GameRandom.RandomSeed = Seed;

        bench.Call();
        var direct = (uint)GameRandom.Next(); // another entity of the tick draws first: 0xB806E07F.
        bench.Apply();

        Assert.Equal(0xB806E07Fu, direct);
        Assert.Equal(0x24D2C78Au, (uint)GameRandom.RandomSeed); // the cloud then drew the second number.
    }

    // ---------------------------------------------------------------------------------------------------------------------------------------------------------------
    // (s1) the sounds
    // ---------------------------------------------------------------------------------------------------------------------------------------------------------------

    [Fact]
    public void S1_TheSoundOfThePreparation_IsTheRunTableOfTheSlope_EveryEightTicks_WithoutAnyForce()
    {
        var bench = Bench.Build();
        for (var slope = 0; slope < 8; slope++)
        {
            for (var counter = 0; counter <= 24; counter++)
            {
                bench.Pose(0x29, slope, counter); // X1/X2: the sound 12, 21, 19... at the calls of +0x1C = 8, 16, 24, with the forces at zero.
                var asked = bench.Call();

                Assert.DoesNotContain(0, asked);
                var expected = counter % 8 == 0 && RunSounds[slope] > 0 ? new[] { (int)RunSounds[slope] } : Array.Empty<int>();
                Assert.True(expected.SequenceEqual(asked), $"preparation, slope {slope}, +0x1C {counter}: expected [{string.Join(",", expected)}], asked [{string.Join(",", asked)}]");
            }
        }
    }

    [Fact]
    public void S1_TheSoundOfTheRun_IsTheRunTableOfTheSlope_EveryEightTicks()
    {
        var bench = Bench.Build();
        for (var slope = 0; slope < 8; slope++)
        {
            for (var counter = 0; counter <= 24; counter++)
            {
                bench.Pose(0x03, slope, counter, forceX: 258048);
                var asked = bench.Call();

                Assert.DoesNotContain(0, asked);
                var expected = counter % 8 == 0 && RunSounds[slope] > 0 ? new[] { (int)RunSounds[slope] } : Array.Empty<int>();
                Assert.True(expected.SequenceEqual(asked), $"run, slope {slope}, +0x1C {counter}: expected [{string.Join(",", expected)}], asked [{string.Join(",", asked)}]");
            }
        }
    }

    [Theory]
    [InlineData(0x01u)]
    [InlineData(0x07u)]
    public void S1_TheSoundOfTheWalk_IsTheWalkTableOfTheSlope_EverySixteenTicks_OnlyWithAForce(uint state)
    {
        var bench = Bench.Build();
        for (var slope = 0; slope < 8; slope++)
        {
            for (var counter = 0; counter <= 32; counter++)
            {
                bench.Pose(state, slope, counter, forceX: 159744);
                var asked = bench.Call();

                Assert.DoesNotContain(0, asked); // P-walk: the binary calls PlaySound(0) at 16 and 32 on a flat ground: nothing is asked.
                var expected = counter % 16 == 0 && WalkSounds[slope] > 0 ? new[] { (int)WalkSounds[slope] } : Array.Empty<int>();
                Assert.True(expected.SequenceEqual(asked), $"walk {state:X2}, slope {slope}, +0x1C {counter}: expected [{string.Join(",", expected)}], asked [{string.Join(",", asked)}]");
            }

            bench.Pose(state, slope, 16, forceX: 0, forceY: 0); // no force on X or Y: the second dispatch is skipped (0x800301D8).
            Assert.Empty(bench.Call());
        }
    }

    [Fact]
    public void S1_TheSoundOfTheLanding_IsTheLandingTableOfTheSlope_AndTheSlopes5And7AskNothing()
    {
        var bench = Bench.Build();
        for (var slope = 0; slope < 8; slope++)
        {
            bench.Pose(0x2C, slope);
            var asked = bench.Call();

            Assert.DoesNotContain(0, asked);
            var expected = LandingSounds[slope] > 0 ? new[] { (int)LandingSounds[slope] } : Array.Empty<int>(); // X4: all 20 states of the table give the same result per slope.
            Assert.True(expected.SequenceEqual(asked), $"landing, slope {slope}: expected [{string.Join(",", expected)}], asked [{string.Join(",", asked)}]");
        }
    }

    [Theory]
    [InlineData(0x04u)]
    [InlineData(0x2Au)]
    [InlineData(0x28u)]
    [InlineData(0x23u)]
    [InlineData(0x24u)]
    public void S1_TheChargeTheSlideTheDiveAndTheSand_AskNoSound(uint state)
    {
        var bench = Bench.Build();
        for (var slope = 0; slope < 8; slope++)
        {
            for (var counter = 0; counter <= 16; counter++)
            {
                bench.Pose(state, slope, counter, forceX: 135168);
                Assert.Empty(bench.Call());
            }
        }
    }

    [Fact]
    public void S1_TheLockedMode_KeepsTheSounds_OfTheRunAndOfTheLanding()
    {
        // X5: a run locked from tick 40 to 59 keeps its sounds; a landing state locked asks its sound once (the latch), and once more after the unlock.
        var bench = Bench.Build();
        bench.Pose(0x03, 0, 8, forceX: 258048);
        Assert.Equal(new[] { 12 }, bench.Call(PlayerAnimationEffects.LockedMode));

        bench.Pose(0x2C, 0);
        Assert.Equal(new[] { 11 }, bench.Call(PlayerAnimationEffects.LockedMode));
        Assert.Empty(bench.Call(PlayerAnimationEffects.LockedMode)); // the latch: once under the lock...
        Assert.Equal(new[] { 11 }, bench.Call(PlayerAnimationEffects.FreeMode)); // ...and again in the free mode, which does not test the latch (X5-lock-landing-2C: the sound 11 at ticks 1 and 7).
    }

    // ---------------------------------------------------------------------------------------------------------------------------------------------------------------
    // (d1) the effect of the map is the one the bodies create
    // ---------------------------------------------------------------------------------------------------------------------------------------------------------------

    [Fact]
    public void D1_OnAHostWhoseDustIsNine_TheRunCreatesNines_TheLandingThreeNines_TheSplashesStaySix()
    {
        var bench = Bench.Build(dustEffect: 9);

        bench.Pose(0x03, 0, 28, forceX: 193536);
        bench.Call();
        Assert.Equal(new[] { 9 }, bench.Apply().Select(d => d.Id));

        bench.Pose(0x03, 1, 32, forceX: 258048); // the water: the splash.
        bench.Call();
        Assert.Equal(new[] { 6 }, bench.Apply().Select(d => d.Id));

        bench.Pose(0x29, 0, 32, endCounter: 1);
        bench.Call();
        Assert.Equal(new[] { 9 }, bench.Apply().Select(d => d.Id));

        bench.Pose(0x2C, 0);
        bench.Call();
        Assert.Equal(new[] { 9, 9, 9 }, bench.Apply().Select(d => d.Id));

        foreach (var slope in new[] { 1, 2, 4 })
        {
            bench.Pose(0x2C, slope);
            bench.Call();
            Assert.Equal(new[] { 6 }, bench.Apply().Select(d => d.Id));
        }

        bench.Pose(0x23, 0, 0, forceX: 100000);
        bench.Call();
        Assert.Equal(new[] { 9 }, bench.Apply().Select(d => d.Id)); // the sand takes the effect of the map without a test of zero.

        bench.Pose(0x28, 4, 24, forceX: 135168);
        bench.Call();
        Assert.Equal(new[] { 6 }, bench.Apply().Select(d => d.Id));
    }

    [Fact]
    public void D1_OnTheDefaultHost_TheCloudsAreSevens()
    {
        var bench = Bench.Build(); // 7, as on the 483 maps.

        bench.Pose(0x03, 0, 28, forceX: 193536);
        bench.Call();
        Assert.Equal(new[] { 7 }, bench.Apply().Select(d => d.Id));

        bench.Pose(0x2C, 0);
        bench.Call();
        Assert.Equal(new[] { 7, 7, 7 }, bench.Apply().Select(d => d.Id));
    }

    // ---------------------------------------------------------------------------------------------------------------------------------------------------------------
    // (z1) the Z of the effects: the floor under the feet in the binary's frame (+0x134)
    // ---------------------------------------------------------------------------------------------------------------------------------------------------------------

    [Fact]
    public void Z1_OnABareGround_TheZOfTheEffectsIsTheFloorPlusOne_TheTerrainOfTheBinaryAndNotTheTerrainOfTheDll()
    {
        var bench = Bench.Build();
        Assert.Equal(0, bench.Hero.FloorHeight); // the DLL's floor of a bare flat ground at the height 0 (P2: FloorHeight + 1 is the oracle's floor on 9 089 ticks).
        bench.Pose(0x03, 0, 28, forceX: 193536);

        bench.Call();
        var run = bench.Apply();
        bench.Pose(0x2C, 0);
        bench.Call();
        var landing = bench.Apply();

        Assert.Equal(new[] { 1 }, run.Select(d => d.Z)); // the oracle's z of every effect on the flat ground: 1.
        Assert.Equal(new[] { 1, 1, 1 }, landing.Select(d => d.Z));
        Assert.Equal(new[] { bench.Hero.PosX }, run.Select(d => d.X));
        Assert.Equal(new[] { bench.Hero.PosY }, run.Select(d => d.Y));
    }

    [Fact]
    public void Z1_OnASolidEntity_TheZOfTheEffectsIsStillTheFloorOfTheDllPlusOne_TheBinarysFloorOfTheOracle()
    {
        // e2_support.py: a solid target of map 14 at the ground, binary z = 0x1 and tsize_z = 0x7FFFF, under the hero: the binary's +0x134 is 0x80001 = z + tsize_z + 1 (docs/plan-e20-annexe/e20-e2/t0/replay/run1/support.txt). The DLL's entities carry
        // the binary's Z minus one as the hero does (ADR-0026; the +1 of the factory is swallowed by the root, probe E2ZProbe of T1: a Beannoid of the record 0 of the map 14 has PosZ = 0x500000 for the binary's 0x500001), so the platform at the ground has
        // PosZ = 0 and the DLL's floor on it (candidateTop + 1) is 0x80000: the effect takes this floor plus one, as on a bare ground. The plan's D-E2-7 (nothing is added on an entity) does not hold; the oracle's value is what this test pins.
        var bench = Bench.Build();
        var rig = bench.Rig;
        var platform = ContactWorld.AddEntity(rig.World, rig.Host, "Platform", 100, 92, 0, 44, 0, 0, 24, 16, 8);
        platform.LogicContextEntity = platform.OwnerEntity!;
        rig.Hero.PosX = 156 << 16;
        rig.Hero.PosY = 100 << 16;
        rig.Hero.PosZ = 16 << 16;
        rig.Hero.PushLogicalPositionToRoot();
        for (var settle = 0; settle < 4; settle++)
        {
            rig.Step();
        }

        Assert.Equal(0x7FFFF, platform.Depth);
        Assert.Equal(0x80000, rig.Hero.FloorHeight); // the precondition: the hero rests on the platform (candidateTop + 1).
        bench.Pose(0x2C, 0);

        bench.Call();
        var landing = bench.Apply();

        Assert.Equal(new[] { 0x80001, 0x80001, 0x80001 }, landing.Select(d => d.Z));
    }
}
