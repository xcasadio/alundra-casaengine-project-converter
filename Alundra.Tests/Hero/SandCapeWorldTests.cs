#nullable enable
using System;
using System.Collections.Generic;
using System.Linq;
using Xunit;
using Alundra.Entities;
using Alundra.Combat;
using Alundra.Hero;
using Alundra.Rendering.Effects;
using Alundra.Rng;
using Alundra.Session;
using Alundra.Tests.Audio;
using Alundra.Tests.Dialogues;
using Alundra.Tests.Support;
using static Alundra.Tests.Hero.SandCapeWorld;

namespace Alundra.Tests.Hero;

/// <summary>
/// E20.h2 T2 (docs/plan-e20-heros.md section 1.30.6, phase B): the world tests of the sand cape on the REAL controller of the hero (<see cref="SandCapeWorld"/>), the lifecycle: the plunge, the walk, the dash, the exit, the refusals, the lock. The expectations are the chronologies
/// C1 to C8 of the oracle (the emulated binary, replayed twice at T0: <c>docs/plan-e20-annexe/e20-h2/t0/replay/run1/C*.trace.txt</c>), tick for tick: the states, the item in use and its counter, the forces and positions in raw 16.16 units, the sounds. No seam of h0a is installed: the three
/// entries of the cape in <see cref="PlayerManager"/> and its five states alone run.
/// </summary>
[Collection(MusicPlayerSingletonCollection.Name)]
public sealed class SandCapeWorldTests : IDisposable
{
    public SandCapeWorldTests()
    {
        GameState.Instance.ResetForTests();
    }

    public void Dispose()
    {
        PlayerManager.ItemStartForTests = null;
        PlayerManager.ItemDriverForTests = null;
        PlayerManager.ItemCancelForTests = null;
        PlayerManager.ItemStubCallsForTests = null;
        NativeEffects.StepDustCreatedForTests = null;
        GameRandom.Reset();
        GameState.Instance.ResetForTests();
    }

    // -----------------------------------------------------------------------------------------
    // C1: the plunge.
    // -----------------------------------------------------------------------------------------

    /// <summary>C1: the Circle at the tick 1 on the sand: the state <c>0x20</c> from the tick 1 to the 72 (the sound 15 at the first), the cape in use with its counter 0 to 71, <c>0x22</c> from the tick 73 on; the hero does not move; the bit of the cape is on from the first tick.</summary>
    [Fact]
    public void C1_ThePlunge_IsSeventyTwoTicks_TheSound15_TheItemInUseAndItsCounter_ThenTheRest()
    {
        var w = Build(Sand);
        Assert.False(w.HasBit);

        w.Dive();
        w.IdleUntil(220);

        Assert.True(w.StateIs(0x20, 1, 72));
        Assert.True(w.StateIs(0x22, 73, 220));
        Assert.True(w.ItemIs(Cape, 1, 220));
        for (var tick = 1; tick <= 72; tick++)
        {
            Assert.Equal(tick - 1, w.Rows[tick].Counter);
        }

        Assert.Equal(new[] { (1, 15) }, w.Heard.Where(h => h.Sfx != 0).ToArray());
        Assert.All(w.Rows, row => Assert.Equal(w.Rows[0].PosX, row.PosX));
        Assert.All(w.Rows, row => Assert.Equal(w.Rows[0].PosY, row.PosY));
        Assert.True((w.Rows[1].Mask & Bit) != 0);
        Assert.All(w.Rows.Skip(1), row => Assert.NotEqual(0u, row.Mask & Bit));
    }

    // -----------------------------------------------------------------------------------------
    // C2, C7, C8: the walk, the stop and the exit; with and without the boots.
    // -----------------------------------------------------------------------------------------

    /// <summary>
    /// C2 (no boots) and C8 (the boots #26): the Right from the tick 74 for 48 ticks, nothing, the Circle at the tick 138. The walk <c>0x23</c> 74 to 121 (the sound 11 every 32 ticks), then <c>0x22</c> while the force falls (by its fraction of 16) to 0 at 137, the exit <c>0x21</c> 138 to 209 (the
    /// sound 15), the Idle at 210; the cape is freed at 211. The force of the walk is half without boots (the bit <c>0x08</c> of the sand), full with the boots #26 to #28, which ramp up to it (the acceleration of the state).
    /// </summary>
    [Theory]
    [InlineData(0, 49152, 21504, 8912896, 9281536)]
    [InlineData(1, 98304, 43008, 11223040, 11960320)]
    [InlineData(2, 98304, 43008, 11223040, 11960320)]
    [InlineData(3, 98304, 43008, 11223040, 11960320)]
    public void C2_TheWalkTheStopAndTheExit_AreTheOracle_TickForTick(int boots, int steadyForce, int forceAt130, int posXAt121, int posXAt137)
    {
        var w = Build(Sand, boots: boots);
        w.Dive();
        w.Hold(Right, 48);
        w.IdleUntil(137);
        w.Step(Circle, Circle);
        w.IdleUntil(330);

        Assert.True(w.StateIs(0x23, 74, 121));
        Assert.True(w.StateIs(0x22, 122, 137));
        Assert.True(w.StateIs(0x21, 138, 209));
        Assert.True(w.StateIs(0, 210, 330));
        Assert.True(w.ItemIs(Cape, 1, 210));
        Assert.True(w.ItemIs(0, 211, 330));
        Assert.Equal(49152, w.Rows[74].FinalForceX);
        Assert.Equal(steadyForce, w.Rows[89].FinalForceX);
        Assert.Equal(steadyForce, w.Rows[121].FinalForceX);
        Assert.Equal(forceAt130, w.Rows[130].FinalForceX);
        Assert.Equal(0, w.Rows[137].FinalForceX);
        Assert.Equal(posXAt121, w.Rows[121].PosX);
        Assert.Equal(posXAt137, w.Rows[137].PosX);
        Assert.Equal(posXAt137, w.Rows[330].PosX);
        Assert.Equal(w.Rows[0].PosY, w.Rows[330].PosY);

        Assert.Equal(new[] { (1, 15), (74, 11), (106, 11), (138, 15) }, w.Heard.Where(h => h.Sfx != 0).ToArray());
        Assert.False(w.HasBit);
    }

    /// <summary>C2: the force of the walk decays by its sixteenth (3 072 a tick, then 6 912 for the dash) once the pad is released, and the exit waits for it to be nil: the Circle at the tick 125 is the sound 3, and the item and the state stay.</summary>
    [Fact]
    public void C2_TheExitIsRefused_WhileTheForceIsNotNil_TheSound3_NothingElse()
    {
        var w = Build(Sand);
        w.Dive();
        w.Hold(Right, 48);
        w.IdleUntil(124);
        w.Step(Circle, Circle);

        Assert.Equal(36864, w.Rows[125].FinalForceX); // the oracle's tick 125
        Assert.Equal(new[] { 3 }, w.SoundsAt(125));
        Assert.Equal(0x22u, w.Rows[125].State);
        Assert.Equal(Cape, w.Rows[125].Item);
        w.IdleUntil(137);
        w.Step(Circle, Circle);
        Assert.Equal(0x21u, w.Rows[138].State);
        Assert.Equal(new[] { 15 }, w.SoundsAt(138));
    }

    // -----------------------------------------------------------------------------------------
    // C3: the dash and the refusals.
    // -----------------------------------------------------------------------------------------

    /// <summary>
    /// C3 (no boots): the Cross and the Right at the tick 74 give <c>0x24</c> (74 to 89, the sound 17, force 110 592), then <c>0x22</c> from 90 with the force falling by its sixteenth; the Circle at the tick 75 (in the dash) and at the even ticks 92 to 104 (the force not nil) is the sound 3 each time,
    /// the one at the tick 106 (force nil) is the exit (<c>0x21</c> 106 to 177, the sound 15), the Idle at 178, the cape freed at 179.
    /// </summary>
    [Fact]
    public void C3_TheDash_AndTheRefusalsOfTheExit_AreTheOracle_TickForTick()
    {
        var w = Build(Sand);
        w.Dive();
        w.Step(Right | Cross, Cross);
        w.Step(Circle, Circle);
        w.IdleUntil(91);
        for (var tick = 92; tick <= 104; tick += 2)
        {
            w.IdleUntil(tick - 1);
            w.Step(Circle, Circle);
        }

        w.IdleUntil(105);
        w.Step(Circle, Circle);
        w.IdleUntil(330);

        Assert.True(w.StateIs(0x24, 74, 89));
        Assert.True(w.StateIs(0x22, 90, 105));
        Assert.True(w.StateIs(0x21, 106, 177));
        Assert.True(w.StateIs(0, 178, 330));
        Assert.True(w.ItemIs(Cape, 1, 178));
        Assert.True(w.ItemIs(0, 179, 330));
        Assert.Equal(110592, w.Rows[74].FinalForceX);
        Assert.Equal(110592, w.Rows[89].FinalForceX);
        Assert.Equal(103680, w.Rows[90].FinalForceX);
        Assert.Equal(0, w.Rows[105].FinalForceX);
        Assert.Equal(6664192, w.Rows[74].PosX);
        Assert.Equal(8323072, w.Rows[89].PosX);
        Assert.Equal(9152512, w.Rows[105].PosX);
        Assert.Equal(9152512, w.Rows[330].PosX);

        Assert.Equal(new[] { (1, 15), (74, 17), (75, 3), (92, 3), (94, 3), (96, 3), (98, 3), (100, 3), (102, 3), (104, 3), (106, 15) }, w.Heard.Where(h => h.Sfx != 0).ToArray());
    }

    /// <summary>The speeds of the dash: 110 592 a tick without the boots (half of 221 184: the bit <c>0x08</c> of the sand), the full 221 184 with the boots #26 to #28.</summary>
    [Theory]
    [InlineData(0, 110592)]
    [InlineData(1, 221184)]
    [InlineData(2, 221184)]
    [InlineData(3, 221184)]
    public void TheDash_HasTheSpeedOfTheOracle_HalvedOnTheSandWithoutTheBoots(int boots, int expectedForce)
    {
        var w = Build(Sand, boots: boots);
        w.Dive();
        w.Step(Right | Cross, Cross);
        w.Hold(Right, 8);

        Assert.True(w.StateIs(0x24, 74, 82));
        Assert.Equal(expectedForce, w.Rows[82].FinalForceX);
    }

    // -----------------------------------------------------------------------------------------
    // C4, C5, C6: the other starts and refusals.
    // -----------------------------------------------------------------------------------------

    /// <summary>C4: from Moving (the Right held 13 ticks on the sand), the Circle at the tick 14 gives <c>0x20</c> AT ONCE; the force falls to nil and the hero does not move on that tick (the sound 15); <c>0x22</c> from the tick 86.</summary>
    [Fact]
    public void C4_TheCircleInMoving_PlungesAtOnce_TheForceFallsToNil_TheHeroDoesNotMove()
    {
        var w = Build(Sand);
        w.Hold(Right, 13);
        Assert.Equal(1u, w.Rows[13].State);
        Assert.Equal(79872, w.Rows[13].FinalForceX);
        Assert.Equal(7591936, w.Rows[13].PosX);

        w.Step(Right | Circle, Circle);
        w.IdleUntil(130);

        Assert.True(w.StateIs(0x20, 14, 85));
        Assert.True(w.StateIs(0x22, 86, 130));
        Assert.Equal(0, w.Rows[14].FinalForceX);
        Assert.Equal(7591936, w.Rows[14].PosX);
        Assert.Equal(7591936, w.Rows[130].PosX);
        // E20.e2: the walk (state 0x01, counter 0 at the tick 14: every 16 ticks) asks the sound of its slope first, 16 on the slope 3 of the sand (0x800227F4, HeroStepTables.WalkSoundBySlope), then the cape asks its 15.
        Assert.Equal(new[] { 16, 15 }, w.SoundsAt(14));
        Assert.True(w.ItemIs(0, 0, 13));
        Assert.True(w.ItemIs(Cape, 14, 130));
    }

    /// <summary>C5: a Circle in the plunge (the ticks 20 and 30) is the sound 3 and nothing else: the plunge goes on, the cape stays in use.</summary>
    [Fact]
    public void C5_TheCircleInThePlunge_IsTheSound3_NothingElse()
    {
        var w = Build(Sand);
        w.Step(Circle, Circle);
        w.IdleUntil(19);
        w.Step(Circle, Circle);
        w.IdleUntil(29);
        w.Step(Circle, Circle);
        w.IdleUntil(120);

        Assert.Equal(new[] { 3 }, w.SoundsAt(20));
        Assert.Equal(new[] { 3 }, w.SoundsAt(30));
        Assert.Equal(new[] { (1, 15), (20, 3), (30, 3) }, w.Heard.Where(h => h.Sfx != 0).ToArray());
        Assert.True(w.StateIs(0x20, 1, 72));
        Assert.True(w.StateIs(0x22, 73, 120));
        Assert.True(w.ItemIs(Cape, 1, 120));
    }

    /// <summary>C6: the Circle on the plain ground (the slope 0) is the sound 3 at once; the state stays Idle, nothing is in use, the bit is off.</summary>
    [Fact]
    public void C6_TheCircleOnTheGrass_IsTheSound3_TheHeroStaysIdle()
    {
        var w = Build(Grass);
        w.Step(Circle, Circle);
        w.IdleUntil(6);

        Assert.Equal(new[] { 3 }, w.SoundsAt(1));
        Assert.Equal(new[] { (1, 3) }, w.Heard.Where(h => h.Sfx != 0).ToArray());
        Assert.True(w.StateIs(0, 1, 6));
        Assert.True(w.ItemIs(0, 1, 6));
        Assert.False(w.HasBit);
    }

    /// <summary>The Circle with the cape on the Circle button but not owned is the refusal of the dispatcher (the sound 3): the start of the cape is not reached.</summary>
    [Fact]
    public void TheCapeNotOwned_IsTheRefusalOfTheDispatcher_NothingStarts()
    {
        var w = Build(Sand);
        w.State.NumberOfItems[(int)Cape * 2 + 1] = 0;
        w.Step(Circle, Circle);

        Assert.Equal(new[] { 3 }, w.SoundsAt(1));
        Assert.Equal(0u, w.Rows[1].Item);
        Assert.Equal(0u, w.Rows[1].State);
    }

    // -----------------------------------------------------------------------------------------
    // E20.e2 (w5): the dust of the sand states, through the real entries of the cape.
    // -----------------------------------------------------------------------------------------

    /// <summary>The dust created at each tick, as (tick, effect, X, Y, Z) in 16.16, told by the dedicated seam of the steps (never by the seam of the effects).</summary>
    private static List<(int Tick, int Id, int X, int Y, int Z)> RecordDust(SandCapeWorld w)
    {
        var dust = new List<(int Tick, int Id, int X, int Y, int Z)>();
        w.AttachEffectStage(SaveGameDirectorTestSupport.FindProjectRoot(), 163);
        GameRandom.RandomSeed = 0x12345678u;
        NativeEffects.StepDustCreatedForTests = slot => dust.Add((w.Tick, slot.TargetEffect, slot.X, slot.Y, slot.Z));
        return dust;
    }

    /// <summary>
    /// W5 under the cape (the walk): the cape walk (0x23, the ticks 74 to 121) creates the sand cloud (the effect 7 of the map, at the floor + 1) every 8th value of the frame counter, so at the ticks 81, 89, ..., 121; none in the plunge (0x20), none in the rest (0x22). The cloud is born within 0xC0000 on X and 0x80000 on Y of the hero, its upward force is 0x10000 to 0x20000. The probe of the verifier of E20.e2 and the real entries
    /// of the cape (the Circle, then the Right) give these ticks; the numbers drawn are the oracle's business (the forced states of <c>HeroStepEffectsTests.W5</c>).
    /// </summary>
    [Fact]
    public void W5_TheCapeWalk_CreatesTheSandCloud_EveryEightTicks_NoneInThePlungeNorInTheRest()
    {
        var w = Build(Sand);
        var dust = RecordDust(w);

        w.Dive();
        w.Hold(Right, 48);
        w.IdleUntil(140);

        Assert.True(w.StateIs(0x23, 74, 121));
        Assert.Equal(new[] { 81, 89, 97, 105, 113, 121 }, dust.Select(d => d.Tick).ToArray());
        Assert.All(dust, d =>
        {
            Assert.Equal(7, d.Id);
            Assert.Equal(1, d.Z); // the floor (0) + 1, as every effect of the steps (D-E2-7, corrected by T1)
            Assert.Equal(0x23u, w.Rows[d.Tick].State);
            var xs = new[] { w.Rows[d.Tick - 1].PosX, w.Rows[d.Tick].PosX };
            Assert.InRange(d.X, xs.Min() - 0xC0000, xs.Max() + 0xC0000);
            Assert.InRange(d.Y, w.Rows[d.Tick].PosY - 0x80000, w.Rows[d.Tick].PosY + 0x80000);
        });
    }

    /// <summary>W5 under the cape (the dash): the dash (0x24, the ticks 74 to 89) creates the sand cloud every 4th value of the frame counter, so at the ticks 77, 81, 85 and 89 (the frame counter is the tick - 1).</summary>
    [Fact]
    public void W5_TheCapeDash_CreatesTheSandCloud_EveryFourTicks()
    {
        var w = Build(Sand);
        var dust = RecordDust(w);

        w.Dive();
        w.Step(Right | Cross, Cross);
        w.Hold(Right, 15);
        w.IdleUntil(100);

        Assert.True(w.StateIs(0x24, 74, 89));
        Assert.Equal(new[] { 77, 81, 85, 89 }, dust.Select(d => d.Tick).ToArray());
        Assert.All(dust, d => Assert.Equal(7, d.Id));
        Assert.All(dust, d => Assert.Equal(1, d.Z));
    }

    // -----------------------------------------------------------------------------------------
    // The refusal of the exit under an entity.
    // -----------------------------------------------------------------------------------------

    /// <summary>The exit is refused (the sound 3, the state <c>0x22</c> and the cape kept) while an entity covers the hero's box, accepted once it is gone.</summary>
    [Fact]
    public void TheExit_IsRefused_WhileAnEntityCoversTheBox_AndAcceptedOnceItIsGone()
    {
        EntityScriptProxy? npc = null;
        var w = Build(Sand, configure: (world, host) =>
        {
            npc = ContactWorld.AddEntity(world, host, "Npc", 100, 100, 0, -10, -7, 0, 21, 15, 32);
            npc.Slot = 1;
        });
        w.Dive();
        w.IdleUntil(79);
        w.Step(Circle, Circle);

        Assert.Equal(new[] { 3 }, w.SoundsAt(80));
        Assert.Equal(0x22u, w.Rows[80].State);
        Assert.Equal(Cape, w.Rows[80].Item);

        npc!.PosX = 300 * Px;
        npc.OwnerEntity!.RootComponent!.LocalTransform.Position = new Microsoft.Xna.Framework.Vector3(300f, 100f, 0f); // the engine drives the position of the entity: its root moves too
        w.IdleUntil(89);
        w.Step(Circle, Circle);

        Assert.Equal(0x21u, w.Rows[90].State);
        Assert.Equal(new[] { 15 }, w.SoundsAt(90));
    }

    // -----------------------------------------------------------------------------------------
    // The lock of the control.
    // -----------------------------------------------------------------------------------------

    /// <summary>
    /// D-H2-5: a lock of the control (a dialogue, a scene) frees the cape at its tick (the locked branch of <c>MovePlayer</c> cancels the item), the state stays <c>0x22</c> during the lock, and at the first free tick Alundra goes Idle WITHOUT the animation of the exit (no <c>0x21</c>, no sound 15).
    /// </summary>
    [Fact]
    public void TheLockOfTheControl_RaisesAlundra_WithoutTheAnimationOfTheExit()
    {
        var w = Build(Sand);
        w.Dive();
        w.IdleUntil(79);
        w.State.PlayerControlFlags |= GameState.PlayerControlBits.ControlLocked;
        w.Hold(0, 5);
        w.State.PlayerControlFlags &= ~GameState.PlayerControlBits.ControlLocked;
        w.IdleUntil(120);

        Assert.True(w.ItemIs(Cape, 73, 79));
        Assert.True(w.ItemIs(0, 80, 120));
        Assert.True(w.StateIs(0x22, 73, 84));
        Assert.True(w.StateIs(0, 85, 120));
        Assert.DoesNotContain(w.Rows, row => row.State == 0x21);
        Assert.Equal(new[] { (1, 15) }, w.Heard.Where(h => h.Sfx != 0).ToArray());
        Assert.False(w.Rows[80].Mask != 0 && (w.Rows[80].Mask & Bit) != 0);
    }

    // -----------------------------------------------------------------------------------------
    // The bit of the cape follows the item in use, at the same tick.
    // -----------------------------------------------------------------------------------------

    /// <summary>The bit is posed in the tick of the start (the item taken in the movement of that tick) and dropped in the tick the wrapper frees the item.</summary>
    [Fact]
    public void TheBit_IsPosedAtTheTickOfTheStart_AndDroppedAtTheTickOfTheRelease()
    {
        var w = Build(Sand);
        Assert.Equal(0u, w.Rows[0].Mask & Bit);
        w.Step(Circle, Circle);
        Assert.Equal(Cape, w.Rows[1].Item);
        Assert.NotEqual(0u, w.Rows[1].Mask & Bit);

        w.IdleUntil(73);
        w.Step(Circle, Circle); // the exit at the tick 74: 0x21 for 72 ticks (74 to 145), Idle at 146
        w.IdleUntil(146);
        Assert.Equal(0u, w.Rows[146].State);
        Assert.Equal(Cape, w.Rows[146].Item);
        Assert.NotEqual(0u, w.Rows[146].Mask & Bit);
        w.Step();

        Assert.Equal(0u, w.Rows[147].Item);
        Assert.Equal(0u, w.Rows[147].Mask & Bit);
    }

    // -----------------------------------------------------------------------------------------
    // The gravity of the hero stays the engine's.
    // -----------------------------------------------------------------------------------------

    /// <summary>
    /// (r6 of the cape) The function of the tick that writes the bit leaves the gravity and the fall speed of the controller alone: unchanged through the plunge, the walk and the exit (no dash: before the cape the Cross is a jump, which suspends the gravity by itself), on the ground and just after a climb (the climb gives them back from the map's values). It would not if
    /// the bit were written by <c>ResyncControllerFromFlags</c>, which puts both to 0 for an entity whose gravity is led by the DLL.
    /// </summary>
    [Theory]
    [InlineData(1250f, 800f)]
    [InlineData(123f, 456f)]
    public void TheGravityAndTheMaxFallSpeedOfTheHero_AreUntouched_ThroughTheWholeCape(float gravity, float maxFallSpeed)
    {
        var w = Build(Sand);
        var settings = w.Hero.Controller!.Settings;
        settings.Gravity = gravity;
        settings.MaxFallSpeed = maxFallSpeed;

        void Check()
        {
            Assert.Equal(gravity, settings.Gravity);
            Assert.Equal(maxFallSpeed, settings.MaxFallSpeed);
        }

        w.Step(Circle, Circle);
        Check();
        w.IdleUntil(73);
        Check();
        for (var i = 0; i < 40; i++)
        {
            w.Step(Right);
            Check();
        }

        w.IdleUntil(130);
        w.Step(Circle, Circle);
        for (var i = 0; i < 100; i++)
        {
            w.Step();
            Check();
        }

        Assert.Equal(0u, w.Rows[^1].Item);
    }

    // -----------------------------------------------------------------------------------------
    // The deep water.
    // -----------------------------------------------------------------------------------------

    /// <summary>In deep water (the slope 4) the swim table sends the five states to the floating <c>0x1D</c> and the driver of the cape cancels it: the cape is freed, the hero floats, the bit is dropped.</summary>
    [Fact]
    public void InTheDeepWater_TheCapeIsCancelled_AndTheHeroFloats()
    {
        var field = new Field("sand then deep water", (c, _) => c <= 6 ? 0x18 : 0, (_, _) => 0, (c, _) => c <= 6 ? 6 : 8, null, 0f);
        var w = Build(field, boots: 2);
        w.Dive();
        w.IdleUntil(80);
        Assert.Equal(Cape, w.Rows[80].Item);
        w.Teleport(300f, 100f);
        w.IdleUntil(86);

        Assert.Equal(0u, w.Rows[86].Item);
        Assert.Equal(0x1Du, w.Rows[86].State);
        Assert.Equal(0u, w.Rows[86].Mask & Bit);
        Assert.DoesNotContain(w.Rows.Skip(82), row => row.State is >= 0x20 and <= 0x24); // the tick 81 still is the one of the warp (the slope of the ground is read at its end)
    }

    // -----------------------------------------------------------------------------------------
    // The invulnerability, the byte of the animations.
    // -----------------------------------------------------------------------------------------

    /// <summary>
    /// The five states carry the byte of the animation <c>0xD0</c> (<c>0xD4</c> at rest, <c>0xD1</c> in the walk): the bit <c>0x40</c> (the hit pass skips the target: <see cref="HitPass.InvulnerableAnimationBit"/>), the bit <c>0x80</c> (out of the collisions of entities) and the bit <c>0x10</c> (no shadow);
    /// Idle carries none. The byte is the one of the tick (<c>HitAnimByte</c>), loaded one tick after the switch of the state.
    /// </summary>
    [Fact]
    public void TheFiveStates_AreInvulnerable_OutOfTheCollisions_AndWithoutAShadow()
    {
        var w = Build(Sand);
        w.Dive();
        w.Hold(Right, 10);
        w.Step(Right | Cross, Cross);
        w.Hold(0, 20);
        w.IdleUntil(130);
        w.Step(Circle, Circle);
        w.IdleUntil(220);

        Assert.Equal(0u, w.Rows[0].HitAnimByte & 0xD0u);
        foreach (var state in new uint[] { 0x20, 0x21, 0x22, 0x23, 0x24 })
        {
            Assert.Contains(w.Rows, r => r.State == state);
        }

        foreach (var row in w.Rows.Where(r => r.State is >= 0x20 and <= 0x24 && r.Tick > 1))
        {
            Assert.True((row.HitAnimByte & HitPass.InvulnerableAnimationBit) != 0, $"tick {row.Tick}, state 0x{row.State:X}: the byte 0x{row.HitAnimByte:X} is not invulnerable");
            Assert.True((row.HitAnimByte & 0x80) != 0, $"tick {row.Tick}, state 0x{row.State:X}: the byte 0x{row.HitAnimByte:X} collides with entities");
            Assert.True((row.HitAnimByte & 0x10) != 0, $"tick {row.Tick}, state 0x{row.State:X}: the byte 0x{row.HitAnimByte:X} has a shadow");
        }

        Assert.Equal(0u, w.Rows[^1].HitAnimByte & 0xD0u);
    }
}
