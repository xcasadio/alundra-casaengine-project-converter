#nullable enable
using System;
using System.Collections.Generic;
using System.Linq;
using Xunit;
using Alundra.Entities;
using Alundra.Hero;
using Alundra.Physics;
using Alundra.Session;
using Alundra.Tests.Audio;
using Alundra.Tests.Support;
using static Alundra.Tests.Hero.SandCapeWorld;

namespace Alundra.Tests.Hero;

/// <summary>
/// E20.h2 T2 (docs/plan-e20-heros.md section 1.30.6, phase B, D-H2-1 and D-H2-6): the confinement of Alundra to the sand while the cape is in use, on the REAL controller of the hero (<see cref="SandCapeWorld"/>). The test of the walls of the hero in the binary (<c>0x80037488</c>) reads the cape in use
/// (<c>[0x80127164] == 0x20</c>, the item, not the state): a corner is a wall if it is not sand or not exactly at the level of the hero. The stops of the oracle on the four fields F1 to F4 (<c>cape_terrain.py</c>, replayed twice at T0), the mixed corner, the diagonals (<c>cape_t0_extra.py</c> X1, X4, X5), and what
/// the rule is NOT: the rule of the hero alone (an NPC, an enemy), of the item in use alone (the exit, the lock, the change of map free it), and the traversal of the entities.
/// </summary>
[Collection(MusicPlayerSingletonCollection.Name)]
public sealed class SandCapeTerrainTests : IDisposable
{
    public SandCapeTerrainTests()
    {
        GameState.Instance.ResetForTests();
    }

    public void Dispose()
    {
        PlayerManager.ItemStartForTests = null;
        PlayerManager.ItemDriverForTests = null;
        PlayerManager.ItemCancelForTests = null;
        GameState.Instance.ResetForTests();
    }

    private static Field FieldOf(string name) => name switch
    {
        "F1" => F1,
        "F2" => F2,
        "F3" => F3,
        "F4" => F4,
        "F2'" => F2Partial,
        _ => throw new ArgumentOutOfRangeException(nameof(name)),
    };

    /// <summary>The tick at which the position of the hero last changed (0 when it never did).</summary>
    private static int LastMoveTick(SandCapeWorld w)
    {
        var last = 0;
        for (var tick = 1; tick < w.Rows.Count; tick++)
        {
            if (w.Rows[tick].PosX != w.Rows[tick - 1].PosX || w.Rows[tick].PosY != w.Rows[tick - 1].PosY)
            {
                last = tick;
            }
        }

        return last;
    }

    // -----------------------------------------------------------------------------------------
    // F1 to F4.
    // -----------------------------------------------------------------------------------------

    /// <summary>
    /// The stops of the oracle after 300 ticks of the Right (the plunge, then the walk): F1 at the border of the sand (the right corner at 240), F2 before a step DOWN, F3 before a step UP, F4 at the end of the sand, x = 229.00 or 157.00 to the raw unit; the height is kept (F2: 16 px), the cape and the
    /// walk state go on. The tick at which the hero last moved is the oracle's.
    /// </summary>
    [Theory]
    [InlineData("F1", 229.0, 245)]
    [InlineData("F2", 157.0, 149)]
    [InlineData("F3", 157.0, 149)]
    [InlineData("F4", 157.0, 149)]
    public void TheHero_UnderTheSand_StopsAtTheEdgeOfTheSandAtItsLevel(string name, double stopX, int stopTick)
    {
        var w = Build(FieldOf(name));
        w.Dive();
        w.Hold(Right, 300 - 73);

        Assert.Equal(stopX, w.X, 3);
        Assert.Equal(w.Rows[0].PosY, w.Rows[^1].PosY);
        Assert.Equal(w.Rows[0].PosZ, w.Rows[^1].PosZ);
        Assert.Equal(0x23u, w.Rows[^1].State);
        Assert.Equal(Cape, w.Rows[^1].Item);
        Assert.Equal(stopTick, LastMoveTick(w));
    }

    /// <summary>The control: the same walk without the cape leaves the sand (F1, F4: out on the plain ground) or the ledge (F2: down the step), so the stop is the cape's.</summary>
    [Theory]
    [InlineData("F1")]
    [InlineData("F2")]
    [InlineData("F4")]
    public void TheSameWalk_WithoutTheCape_LeavesTheSand(string name)
    {
        var w = Build(FieldOf(name));
        w.Hold(Right, 300);

        Assert.True(w.X > 250f, $"x = {w.X}");
    }

    // -----------------------------------------------------------------------------------------
    // The mixed corner (X1).
    // -----------------------------------------------------------------------------------------

    /// <summary>
    /// A sand corner against deep water at the same level: the start succeeds (the slope of the ground is the MINIMUM of the four corners, 3 for the sand, and it is not 4 in either variant: A, one deep corner among three of sand; B, one corner of sand among three deep), and the hero does not move in any of
    /// the four directions (the cape: a deep corner is not sand).
    /// </summary>
    [Theory]
    [InlineData("A", Right)]
    [InlineData("A", Left)]
    [InlineData("A", Up)]
    [InlineData("A", Down)]
    [InlineData("B", Right)]
    [InlineData("B", Left)]
    [InlineData("B", Up)]
    [InlineData("B", Down)]
    public void TheMixedCorner_StartsTheCape_AndTheHeroCannotMove(string variant, uint direction)
    {
        var w = Build(MixedCorner(variant));
        w.Dive();
        w.Hold(direction, 150);

        Assert.True(w.StateIs(0x20, 1, 72));
        Assert.Equal(Cape, w.Rows[^1].Item);
        Assert.Equal(w.Rows[0].PosX, w.Rows[^1].PosX);
        Assert.Equal(w.Rows[0].PosY, w.Rows[^1].PosY);
    }

    // -----------------------------------------------------------------------------------------
    // The diagonals (X4) and the slide (X5): the corners of the slide.
    // -----------------------------------------------------------------------------------------

    /// <summary>
    /// The diagonal walks against F1 (the east border of the patch) and F2 (the step down), 300 ticks including the plunge, against the oracle (X4, raw 16.16 units). The slide of the movement along the wall (<c>BlockedCorners</c>) judges the corners with the rule of the cape: the hero
    /// goes on along the border (F1) or along the foot of the step (F2). The positions are the oracle's, to the raw unit, up to the tick where the unblocked axis meets the wall; at that one tick the DLL's mover and the binary's differ by the step the halving search of the binary loses (O-E19-42,
    /// D-E20-80, the gap that <c>HeroDeepWaterWallTests</c> (t2) already pins for the wall of the water: the binary halves both axes together, the DLL only the blocked one), then the offset stays constant: the cape is not in it.
    /// </summary>
    [Theory]
    [InlineData("F1", false, 265, 13225984, 11001856, 14419840, 11010048, 22464, 0)]
    [InlineData("F1", true, 200, 10967104, 3611264, 14417721, 3604480, 24583, 0)]
    [InlineData("F2", false, 180, 10272064, 9032576, 10289152, 11800960, 0, 11776)]
    [InlineData("F2", true, 180, 10272064, 4074624, 10289152, 1306235, 0, -11771)]
    public void TheDiagonalWalk_AgainstTheEdge_IsTheOracle_UpToTheOneStepOfTheWallSlide(string name, bool up, int lastEqualTick, int xThen, int yThen, int endX, int endY, int offsetX, int offsetY)
    {
        var w = Build(FieldOf(name));
        w.Dive();
        w.Hold(Right | (up ? Up : Down), 300 - 73);

        Assert.Equal(xThen, w.Rows[lastEqualTick].PosX);
        Assert.Equal(yThen, w.Rows[lastEqualTick].PosY);
        Assert.Equal(endX + offsetX, w.Rows[300].PosX);
        Assert.Equal(endY + offsetY, w.Rows[300].PosY);
    }

    /// <summary>
    /// X5, the partial step down F2' (the lower block east of the column 6 AND south of the row 6): walking east along the line of the rows 6 and 7 the leading corners straddle a lower corner; the cape SLIDES north along the step and goes on east (x = 264.25, y = 104.00 at the tick 300),
    /// where a slide that did not judge the level of the corners would hold the hero at the step (this is what <c>BlockedCorners</c> without the condition of level does: no slide, <c>ForceAdjusted</c> at 1).
    /// </summary>
    [Fact]
    public void TheWalkAlongAPartialStepDown_SlidesNorthAlongTheStep_AndGoesOn()
    {
        var w = Build(F2Partial, 100f, 108f);
        w.Dive();
        w.Hold(Right, 300 - 73);

        Assert.Equal(17317888, w.Rows[^1].PosX);
        Assert.Equal(6815744, w.Rows[^1].PosY);
        Assert.True(w.Hero.SlideCount > 0);
    }

    // -----------------------------------------------------------------------------------------
    // The rule is the item's, and the hero's.
    // -----------------------------------------------------------------------------------------

    /// <summary>
    /// After the exit Alundra walks from the sand onto the grass and is not stopped: the rule is read from the item in use at every tick, not posed at the start and lifted by the cancellation alone (the exit frees the item through the wrapper, with no cancellation). The Right is held IN the tick that frees the item:
    /// the hero already leaves the sand in that tick (the bit follows the item at the same tick).
    /// </summary>
    [Fact]
    public void AfterTheExit_AlundraWalksFromTheSandOntoTheGrass_AndTheRightHeldAtTheReleaseTickMovesAtOnce()
    {
        var w = Build(F1);
        w.Dive();
        while (w.X < 229f && w.Tick < 400)
        {
            w.Step(Right);
        }

        Assert.Equal(229.0, w.X, 3);
        w.Hold(0, 30);
        w.Step(Circle, Circle);
        Assert.Equal(0x21u, w.Rows[^1].State);
        while (w.Hero.TargetAnimationId != 0)
        {
            w.Step();
            Assert.Equal(Cape, w.Rows[^1].Item);
        }

        var before = w.X;
        var release = w.Step(Right);

        Assert.Equal(0u, release.Item);
        Assert.False(w.HasBit);
        Assert.True(w.X > before, $"the hero did not move at the release tick: {before} -> {w.X}");
        w.Hold(Right, 100);
        Assert.True(w.X > 260f, $"x = {w.X}");
        Assert.Equal(0, w.Hero.Slope_18c);
    }

    /// <summary>
    /// A lock of the control while Alundra stands at the border walking east: the locked branch of <c>MovePlayer</c> cancels the item at that tick, and the hero, moved by the force the walk left in the same tick, is NOT held back by the rule: it leaves the sand at that very tick (the bit is posed after
    /// <c>MovePlayer</c> and before the movement of the tick).
    /// </summary>
    [Fact]
    public void ALockOfTheControl_AtTheBorder_FreesTheHeroAtTheSameTick()
    {
        var w = Build(F1);
        w.Dive();
        while (w.X < 229f && w.Tick < 400)
        {
            w.Step(Right);
        }

        Assert.Equal(229.0, w.X, 3);
        var force = w.Hero.ForceX;
        Assert.True(force > 0);

        w.State.PlayerControlFlags |= GameState.PlayerControlBits.ControlLocked;
        var row = w.Step();

        Assert.Equal(0u, row.Item);
        Assert.Equal(0u, row.Mask & Bit);
        Assert.Equal(229.0 + force / (double)Px, w.X, 3);
    }

    /// <summary>An opcode of flags aimed at the hero (<c>0x16</c>, <c>0x17</c>, <c>0x62</c>, <c>0x63</c>: the one resync point) keeps the bit of the cape: the confinement goes on, the hero still stops at the border.</summary>
    [Fact]
    public void AnOpcodeOfFlags_AimedAtTheHero_KeepsTheConfinement()
    {
        var w = Build(F1);
        w.Dive();
        w.Hold(Right, 20);
        Assert.True(w.HasBit);

        w.Hero.ResyncControllerFromFlags();

        Assert.True(w.HasBit);
        Assert.Equal(CellsCollisionField.WalkabilityMaskFor(w.Hero.Flags) | Bit | CellsCollisionField.DeepWaterWallMaskBit, w.Mask);
        w.Hold(Right, 250);
        Assert.Equal(229.0, w.X, 3);
    }

    /// <summary>
    /// The change of map rebuilds the hero without the item in use (the load of a map writes it to 0, binary <c>0x80032964</c>): nothing confines the hero any more. The item zeroed by anything but the cancellation (the state is still <c>0x22</c>) drops the bit at the next tick and the hero walks off the
    /// sand.
    /// </summary>
    [Fact]
    public void AfterAChangeOfMap_TheItemInUseIsGone_AndNothingConfinesTheHero()
    {
        var w = Build(F1);
        w.Dive();
        Assert.True(w.HasBit);

        w.Hero.ItemInUse = 0;
        w.Hold(Right, 300);

        Assert.False(w.HasBit);
        Assert.True(w.X > 260f, $"x = {w.X}");
    }

    /// <summary>
    /// While Alundra is under the sand, an NPC (or an enemy: class A) that has a controller, on the same sand, walks from the sand onto a cell that is not sand (F1) and down a step (F2) without being stopped; Alundra stays stopped at the borders. The bit is the hero's own: the controller of the NPC
    /// does not carry it.
    /// </summary>
    [Theory]
    [InlineData("F1", false)]
    [InlineData("F1", true)]
    [InlineData("F2", false)]
    [InlineData("F2", true)]
    public void AnNpcOrAnEnemy_OnTheSameSand_IsNotConfined_WhileAlundraIsUnderTheSand(string name, bool enemy)
    {
        var field = FieldOf(name);
        var startX = name == "F1" ? 225 : 150;
        EntityScriptProxy? npc = null;
        var w = Build(field, configure: (world, host) =>
        {
            npc = ContactWorld.AddEntity(world, host, enemy ? "Enemy" : "Npc", startX, 160, (int)field.Z, -10, -7, 0, 21, 15, 32);
            if (enemy)
            {
                npc.Flags |= EntityFlags.ClassA;
                npc.ResyncControllerFromFlags();
            }
        });
        w.Dive();
        Assert.True(w.HasBit);
        Assert.Equal(0u, npc!.Controller!.Settings.WalkabilityMask & Bit);

        for (var i = 0; i < 40; i++)
        {
            npc.MoveControllerAndPullPosition(1f, 0f);
            w.Step();
        }

        Assert.True(npc.PosX >= (startX + 39) * Px, $"the entity was stopped at {npc.PosX / (double)Px}");
        Assert.Equal(0u, npc.Controller.Settings.WalkabilityMask & Bit);
        w.Hold(Right, 260);
        Assert.Equal(name == "F1" ? 229.0 : 157.0, w.X, 3);
        Assert.True(w.HasBit);
    }

    // -----------------------------------------------------------------------------------------
    // The traversal of the entities.
    // -----------------------------------------------------------------------------------------

    /// <summary>
    /// The byte <c>0xD0</c> (the bit <c>0x80</c>: out of the collisions of entities) lets Alundra walk THROUGH a collidable entity in her way (the sweep of the controller and the probe of obstacles ignore her: the hero is not a subject of the entity collisions); the control without the cape is stopped by it
    /// (x = 229, the entity occupying 240 to 264).
    /// </summary>
    [Fact]
    public void UnderTheSand_AlundraWalksThroughAnEntity_WhereWithoutTheCapeSheIsStopped()
    {
        void Wall(CasaEngine.Framework.Scene.World.World world, ContactHost host) => ContactWorld.AddEntity(world, host, "Wall", 250, 167, 0, -10, -7, 0, 24, 16, 32);

        var cape = Build(Sand, 200f, 167f, obstacleProbe: true, configure: Wall);
        cape.Dive();
        cape.Hold(Right, 260);
        Assert.True(cape.X > 300f, $"x = {cape.X}");
        Assert.Null(cape.Hero.XCollisionEntity);

        var plain = Build(Sand, 200f, 167f, obstacleProbe: true, configure: Wall);
        plain.Hold(Right, 300);
        Assert.Equal(229.0, plain.X, 3);
        Assert.NotNull(plain.Hero.XCollisionEntity);
    }
}
