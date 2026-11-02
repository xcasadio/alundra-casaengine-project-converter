#nullable enable
using System;
using System.Collections.Generic;
using System.Linq;
using Xunit;
using Alundra.Entities;
using Alundra.Events;
using Alundra.Hero;
using Alundra.Session;
using Alundra.Tests.Audio;
using Alundra.Tests.Support;

namespace Alundra.Tests.Arcs;

/// <summary>
/// E20.h3e0 (docs/plan-e20-heros.md section 1.30.4b1, D-H3E0-1 to D-H3E0-3, D-E20-104): two ports the sack of the secret rock of the map 10 shows, played on the real map with the real controller, one tick per frame, the pad and the ticks of the
/// keys of the oracle made with the slot index (docs/plan-e20-annexe/e20-h3e/h3e0b/keys/m10/, K = 245 in every key, one row of a key is the tick t on its line t + 2): the position the contacts read (<c>ModdedPos</c>, <c>+0x1D8</c>) is the one the move of the same
/// tick leaves, not the one of the tick before; and the object a script stops (<c>0x59 [137, 0]</c>) does not make one more step. Every expected value is recopied from a row of a key (the file and the line are written with it, see
/// docs/plan-e20-annexe/e20-h3e/h3e0/t0/results.md), never from the output of a test. Nothing is posed by the test: the rock, its program, the child and the bomb are the ones the load and the game make. The tick of the gain is the last
/// assertion of an arc (the DLL's box "gained" stops the entities, which the oracle does not model).
/// </summary>
[Collection(MusicPlayerSingletonCollection.Name)]
public sealed class ThrownObjectContactArcTests
{
    private const uint PRight = PadState.Right;
    private const uint PLeft = PadState.Left;
    private const uint PUp = PadState.Up;
    private const uint PDown = PadState.Down;
    private const uint PCircle = PadState.Circle;
    private const uint PSquare = PadState.Square;

    private const int BlockRecord = 104;
    private const int RockProgramStart = 6412;
    private const int Px = 65536;

    /// <summary>K: the tick where the bomb passes to the status 3, in every key used here.</summary>
    private const int K = 245;

    private sealed class Departure : IDisposable
    {
        internal readonly ArcRun A;
        internal int Tick;
        internal int? FirstDestinationTick;
        private readonly uint _dir;
        private readonly (int T0, uint Dir, int N)[] _walks;

        /// <summary>The arrival at the pixel, the regard written, the bomb at the Circle, the sword left in the chest; the pad is the key's: the press of 3 ticks towards the regard, Circle at the tick 4, Square at the tick 50, then the walks.</summary>
        internal Departure(int hx, int hy, uint dir, params (int T0, uint Dir, int N)[] walks)
        {
            _dir = dir;
            _walks = walks;
            var spec = new ArcSpec("h3e0-" + hx + "-" + hy, "Overworld", "Overworld 2,1-10", new[] { 215, 712 }, 0, 0, 0, 3000, RealController: true, Prefabs: true,
                Arrival: new ArcArrival(hx << 16, hy << 16, 0, GameState.ResetAnimationId, DirectionCode(dir)));
            A = new ArcRun(spec);
            A.Give(0x23);
            A.SetItem(0x23);
            A.OnInstruction = i =>
            {
                if (i.Opcode == 0x8E && i.ProgramStart == RockProgramStart)
                {
                    FirstDestinationTick ??= Tick;
                }
            };
        }

        private static uint DirectionCode(uint dir) => dir switch { PRight => 24u, PUp => 16u, PLeft => 8u, PDown => 0u, _ => dir };

        internal EntityScriptProxy Block => A.EntityByRecord(BlockRecord)!;

        internal EntityScriptProxy? Bomb => A.Entities.FirstOrDefault(e => e.SpriteType == 2);

        /// <summary>The object the rock gives birth to: the entity whose parent is the rock.</summary>
        internal EntityScriptProxy? Child => A.Entities.FirstOrDefault(e => e.ParentEntity != null && ReferenceEquals(e.ParentEntity, Block.LogicContextEntity));

        internal static int Money => GameState.Instance.PlayerStats.Money;

        internal void Step()
        {
            Tick++;
            var pad = PadAt(Tick);
            if (pad == PCircle || pad == PSquare)
            {
                A.HoldDirections(0);
                A.Press(pad);
            }
            else
            {
                A.HoldDirections(pad);
                A.OneFrame();
            }
        }

        private uint PadAt(int t)
        {
            uint h = 0;
            if (t <= 3)
            {
                h |= _dir;
            }

            if (t == 4)
            {
                h |= PCircle;
            }

            if (t == 50)
            {
                h |= PSquare;
            }

            foreach (var (t0, d, n) in _walks)
            {
                if (t >= t0 && t < t0 + n)
                {
                    h |= d;
                }
            }

            return h;
        }

        public void Dispose()
        {
            A.OnInstruction = null;
            A.Dispose();
        }
    }

    private static void AssertPx(double expected, int actualFixed, string what) => Assert.True(Math.Abs(actualFixed / (double)Px - expected) < 0.005, $"{what}: {actualFixed / (double)Px} px, {expected} px expected");

    /// <summary>The child of the rock at the tick, in the status 2 (the key's column cst).</summary>
    private static EntityScriptProxy TheChild(Departure d, int tick)
    {
        var child = d.Child;
        Assert.True(child != null, $"tick {tick}: the child of the rock exists");
        Assert.Equal(2, (int)child!.Status);
        return child;
    }

    // ------------------------------------------------------------------------------------------------------------------ (c1)

    /// <summary>
    /// (c1) (r3a), key dep_north_492.tsv: Alundra at (252, 492) facing up. The sack is picked up in the air: the money is 0 at K + 66 (tick 311, line 313) and 5 at K + 67 (tick 312, line 314), the child at (252, 488, z 22) at the tick of the gain
    /// (the pickup of the sack reads the boxes of the end of the previous tick, the moves of that tick included). The tick of the gain is the last assertion.
    /// </summary>
    [Fact]
    public void C1_R3a_TheSackIsPickedUpInTheAir_TheTickTheRuleSays()
    {
        using var d = new Departure(252, 492, PUp);
        for (var t = 1; t <= 311; t++)
        {
            d.Step();
            if (t == K)
            {
                Assert.Equal(3, (int)d.Bomb!.Status);
            }

            Assert.True(Departure.Money == 0, $"tick {t} (K + {t - K}): money {Departure.Money}, 0 expected");
        }

        d.Step();
        Assert.Equal(312, d.Tick);
        var child = TheChild(d, 312);
        AssertPx(252.00, child.PosX, "child x at the gain");
        AssertPx(488.00, child.PosY, "child y at the gain");
        AssertPx(22.00, child.PosZ, "child z at the gain");
        Assert.True(Departure.Money == 5, $"tick 312 (K + 67): money {Departure.Money}, 5 expected");
    }

    // ------------------------------------------------------------------------------------------------------------------ (c2)

    /// <summary>
    /// (c2) the child stops where it lands. <c>vu</c> is the tick of the first 0x8E of the rock's program; the child is on the ground at <c>vu</c> + 52 (the row of the key, in the position written), and the program's <c>0x59 [137, 0]</c> runs at
    /// <c>vu</c> + 53: the child is at the same point then, and at the last tick of the key (395). Lines: (r2a) dep_wa_east_156.tsv:324, :325, :397 (Alundra at (156, 440) facing right, walks away to the left from the tick 60 for 40 ticks);
    /// (r2c) dep_wa_north_492.tsv:317, :318, :397 (Alundra at (252, 492) facing up, walks away downwards from the tick 60 for 40 ticks).
    /// </summary>
    [Theory]
    [InlineData(156, 440, PadState.Right, PadState.Left, 270, 171.0, 440.0)]
    [InlineData(252, 492, PadState.Up, PadState.Down, 263, 252.0, 494.0)]
    public void C2_TheChildStopsWhereItLands_TheTickTheScriptAsksForTheAnimationZero(int hx, int hy, uint dir, uint away, int vu, double expectedX, double expectedY)
    {
        using var d = new Departure(hx, hy, dir, (60, away, 40));

        void AssertChildAt(int tick)
        {
            var child = TheChild(d, tick);
            AssertPx(expectedX, child.PosX, $"tick {tick} (vu + {tick - vu}): child x");
            AssertPx(expectedY, child.PosY, $"tick {tick} (vu + {tick - vu}): child y");
            AssertPx(0.0, child.PosZ, $"tick {tick} (vu + {tick - vu}): child z");
            Assert.Equal(1, (int)child.IsOnGround);
        }

        for (var t = 1; t <= 395; t++)
        {
            d.Step();
            if (t == vu)
            {
                Assert.Equal(vu, d.FirstDestinationTick);
            }

            if (t == vu + 52 || t == vu + 53 || t == 395)
            {
                AssertChildAt(t);
            }
        }
    }

    // ------------------------------------------------------------------------------------------------------------------ (c3)

    /// <summary>
    /// (c3) (r3b), key dep_wb_east_156.tsv: Alundra at (156, 440) facing right walks away to the left from the tick 60 for 40 ticks, and comes back to the right from the tick 326 for 45 ticks. The child rests at (171, 440); the money is 0 at
    /// K + 108 (tick 353, line 355) and 5 at K + 109 (tick 354, line 356), Alundra at (158.44, 440) at the tick of the gain, which is the last assertion.
    /// </summary>
    [Fact]
    public void C3_R3b_TheSackOfTheChildAtRestIsPickedUpWhenTheHeroTouchesIt()
    {
        using var d = new Departure(156, 440, PRight, (60, PLeft, 40), (326, PRight, 45));
        for (var t = 1; t <= 353; t++)
        {
            d.Step();
            Assert.True(Departure.Money == 0, $"tick {t} (K + {t - K}): money {Departure.Money}, 0 expected");
        }

        d.Step();
        Assert.Equal(354, d.Tick);
        AssertPx(158.44, d.A.Hero.PosX, "Alundra x at the gain");
        AssertPx(440.00, d.A.Hero.PosY, "Alundra y at the gain");
        Assert.True(Departure.Money == 5, $"tick 354 (K + 109): money {Departure.Money}, 5 expected");
    }

    // ------------------------------------------------------------------------------------------------------------------ (c5)

    /// <summary>
    /// (c5) the position the contacts read is the position the move of the tick leaves (the binary writes +0x1D8/+0x1DC/+0x1E0 = Pos + Mod at the one exit of its move, 0x80037DC0-0x80037DF4, docs/plan-e20-annexe/e20-h3e/h3e0/disc/stores.txt):
    /// the departure of (r3a) read at K + 66 (tick 311), at the end of the frame, the child in the air at (252, 486, z 29.5) (dep_north_492.tsv:313). The relation holds for the child, which moves, and for the hero.
    /// </summary>
    [Fact]
    public void C5_R3a_AtTheEndOfTheTick_TheModdedPositionIsThePositionPlusTheOffset_ForTheChildAndForTheHero()
    {
        using var d = new Departure(252, 492, PUp);
        for (var t = 1; t <= 311; t++)
        {
            d.Step();
        }

        var child = TheChild(d, 311);
        AssertPx(252.00, child.PosX, "child x in flight");
        AssertPx(486.00, child.PosY, "child y in flight");
        AssertPx(29.50, child.PosZ, "child z in flight");
        Assert.Equal(0, (int)child.IsOnGround);

        foreach (var (name, e) in new[] { ("hero", d.A.Hero), ("child", child) })
        {
            Assert.True(e.ModdedPosX == unchecked(e.PosX + e.ModX), $"{name}: ModdedPosX {e.ModdedPosX}, Pos + Mod {unchecked(e.PosX + e.ModX)} expected");
            Assert.True(e.ModdedPosY == unchecked(e.PosY + e.ModY), $"{name}: ModdedPosY {e.ModdedPosY}, Pos + Mod {unchecked(e.PosY + e.ModY)} expected");
            Assert.True(e.ModdedPosZ == unchecked(e.PosZ + e.ModZ), $"{name}: ModdedPosZ {e.ModdedPosZ}, Pos + Mod {unchecked(e.PosZ + e.ModZ)} expected");
        }
    }
}
