#nullable enable
using System;
using System.Collections.Generic;
using System.Globalization;
using System.Linq;
using Xunit;
using Alundra.Cameras;
using Alundra.Combat;
using Alundra.Dialogues;
using Alundra.Entities;
using Alundra.Events;
using Alundra.Hero;
using Alundra.Session;
using Alundra.Tests.Audio;
using Alundra.Tests.Support;

namespace Alundra.Tests.Arcs;

/// <summary>
/// E20.h3e1 (docs/plan-e20-heros.md section 1.30.4c, D-H3E-1 to D-H3E-5): the arcs of the bomb on the real map 10 ("Overworld 2,1-10"), played with the real controller and the real production path, one tick per frame, the pad and the ticks of the
/// keys of the oracle (the SEEDED keys of E20.h3e0b, docs/plan-e20-annexe/e20-h3e/h3e0b/keys/m10/ and m10-reload/, and the table docs/plan-e20-annexe/e20-h3e/h3e1/t0c/table_b.md that prevails; K = 245 in every key used here, one row of a key is the tick t on its line t + 2). The gift of the bomb by the automaton B[8],
/// the secret rock (the record 104 and its program C[75]) that opens when a bomb explodes in its rectangle (<c>0x95</c>), shakes the camera and throws a sack of 5 coins towards Alundra, the throws that open nothing, and Alundra hurt by her own bomb.
/// Every expected value is a row of a key written here BEFORE the run (the blocks <c>*Rows</c> are written by docs/plan-e20-annexe/e20-h3e/h3e1/t1/gen_rows.py from the keys, never from the output of a test); the tick of a gain is the last assertion of an
/// arc (the DLL's box "gained" stops the entities, which the oracle does not model). The one value not affirmed is the ground flag of the child at its tick of birth (<c>x</c> in the rows: 0 in the DLL, O-H3E0-1, no reader at that tick).
/// The rows hold: t, hero x y z, life, money, status of the bomb and its x y z, Result of the rock's program, the opcodes it ran (the watched ones), its pc, status of the child and its x y z and ground flag, the camera sway word.
/// </summary>
[Collection(MusicPlayerSingletonCollection.Name)]
public sealed class BombRockMap10ArcTests
{
    private const uint PRight = PadState.Right;
    private const uint PLeft = PadState.Left;
    private const uint PUp = PadState.Up;
    private const uint PDown = PadState.Down;
    private const uint PCircle = PadState.Circle;
    private const uint PSquare = PadState.Square;

    private const int BlockRecord = 104;
    private const int RockProgramStart = 6412;
    private const int GiftProgramStart = 980;
    private const int GiftPc = 995;
    private const int BombItem = 0x23;
    private const int ClothArmour = 0x11;
    private const int Px = 65536;

    /// <summary>K: the tick where the bomb passes to the status 3, in every key used here.</summary>
    private const int K = 245;

    // The rectangle of the 0x95 of C[75], [149, 9, 26, 0, 3, 3, 2, 8, 8, 3]: origin (216, 416, 0), 72 x 48 px, the mask 0x808, the bomb (type index 3: the attack nibble 4, a literal here, sword_north_252_480.txt:2).
    private const int RectX = (9 * 24) << 16, RectY = (26 * 16) << 16, RectZ = 0, RectSX = (3 * 24) << 16, RectSY = (3 * 16) << 16;
    private const int BombNibble = 4;

    private static readonly HashSet<int> WatchedOpcodes = new() { 0x2B, 0x62, 0x95, 0x4B, 0x8E, 0x8F, 0x8B, 0x5B, 0x5E, 0x8D, 0x59 };

    private sealed class Rock : IDisposable
    {
        internal readonly ArcRun A;
        internal readonly LeverStampedSounds Sounds;
        internal int Tick;
        internal readonly Dictionary<int, List<int>> RockOps = new();
        internal readonly List<(int Tick, int Result)> Gifts = new();
        private int _padOrigin;
        private readonly uint _dir;
        private readonly int _press;
        private readonly int _circleAt;
        private readonly int _squareAt;
        private readonly (int T0, uint Dir, int N)[] _walks;

        /// <summary>The arrival at the pixel, the regard written. The pad is the key's: the press of <c>press</c> ticks towards the regard, Circle at <c>circleAt</c>, Square at <c>squareAt</c> (-1: never), then the walks.</summary>
        internal Rock(string name, int[] flags, int hx, int hy, uint dir, bool bomb, bool sword = false, int[]? extra = null, int press = 3, int circleAt = 4, int squareAt = 50, params (int T0, uint Dir, int N)[] walks)
        {
            CameraSway.Instance.ResetForTests();
            _dir = dir;
            _press = press;
            _circleAt = circleAt;
            _squareAt = squareAt;
            _walks = walks;
            var spec = new ArcSpec("h3e1-" + name, "Overworld", "Overworld 2,1-10", flags, 0, 0, 0, 3000, RealController: true, Prefabs: true,
                Arrival: new ArcArrival(hx << 16, hy << 16, 0, GameState.ResetAnimationId, DirectionCode(dir)));
            A = new ArcRun(spec, exportRoot: DialogueTestAssets.FindConfiguredExportRoot());
            if (bomb)
            {
                A.Give(BombItem);
                A.SetItem(BombItem);
            }

            if (sword)
            {
                A.Give(1);
                A.Equip(1);
            }

            foreach (var item in extra ?? Array.Empty<int>())
            {
                A.Give(item);
            }

            Sounds = LeverStampedSounds.Inject(A);
            A.OnInstruction = i =>
            {
                if (i.ProgramStart == RockProgramStart)
                {
                    if (!RockOps.TryGetValue(Tick, out var list))
                    {
                        RockOps[Tick] = list = new List<int>();
                    }

                    list.Add(i.Opcode);
                }
                else if (i.ProgramStart == GiftProgramStart && i.Pc == GiftPc && i.Opcode == 0x82)
                {
                    Gifts.Add((Tick, A.Hero.EventProgramState.Result));
                }
            };
        }

        private static uint DirectionCode(uint dir) => dir switch { PRight => 24u, PUp => 16u, PLeft => 8u, PDown => 0u, _ => dir };

        internal EntityScriptProxy Block => A.EntityByRecord(BlockRecord)!;

        internal EntityScriptProxy? Bomb => A.Entities.FirstOrDefault(e => e.SpriteType == 2);

        /// <summary>The object the rock gives birth to: the entity whose parent is the rock.</summary>
        internal EntityScriptProxy? Child => A.Entities.FirstOrDefault(e => e.ParentEntity != null && ReferenceEquals(e.ParentEntity, Block.LogicContextEntity));

        /// <summary>The pad clock restarts: the next tick is the tick 1 of the pad again (r4d).</summary>
        internal void RestartPadClock() => _padOrigin = Tick;

        internal void Step()
        {
            Tick++;
            var pad = PadAt(Tick - _padOrigin);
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
            if (t <= _press)
            {
                h |= _dir;
            }

            if (t == _circleAt)
            {
                h |= PCircle;
            }

            if (t == _squareAt)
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

        /// <summary>The watched opcodes the rock's program ran at the tick, in order, comma separated ("." for none), as the column ops of the keys.</summary>
        internal string OpsAt(int tick)
            => RockOps.TryGetValue(tick, out var list) && list.Where(WatchedOpcodes.Contains).ToList() is { Count: > 0 } watched ? string.Join(",", watched.Select(o => o.ToString("X2"))) : ".";

        public void Dispose()
        {
            A.OnInstruction = null;
            A.Dispose();
            CameraSway.Instance.ResetForTests();
        }
    }

    private static bool FlagUp(int id) => (GameState.Instance.GetFlag((uint)id) & (1u << (id & 31))) != 0;

    private static int BombCount => PlayerManager.GetNumberOfItem(GameState.Instance, BombItem);

    private static int Money => GameState.Instance.PlayerStats.Money;

    private static double Pixels(int fixedValue) => fixedValue / (double)Px;

    /// <summary>One row of a key (the format of the blocks below) against the DLL at the end of the tick.</summary>
    private static void AssertRow(Rock d, string row, string arc)
    {
        var f = row.Split('|');
        var t = int.Parse(f[0], CultureInfo.InvariantCulture);
        Assert.Equal(t, d.Tick);
        var hero = d.A.Hero;
        var bomb = d.Bomb;
        var child = d.Child;
        var state = d.Block.EventProgramState;
        var diffs = new List<string>();

        void Pix(string what, string expected, int actualFixed)
        {
            var e = double.Parse(expected, CultureInfo.InvariantCulture);
            if (Math.Abs(Pixels(actualFixed) - e) >= 0.005)
            {
                diffs.Add($"{what} {Pixels(actualFixed):F2}, {expected} expected");
            }
        }

        void Int(string what, string expected, long actual)
        {
            if (actual != long.Parse(expected, CultureInfo.InvariantCulture))
            {
                diffs.Add($"{what} {actual}, {expected} expected");
            }
        }

        Pix("hero x", f[1], hero.PosX);
        Pix("hero y", f[2], hero.PosY);
        Pix("hero z", f[3], hero.PosZ);
        Int("life", f[4], hero.Hp);
        Int("money", f[5], Money);
        Int("bomb status", f[6], bomb == null ? 0 : (int)bomb.Status);
        Pix("bomb x", f[7], bomb?.PosX ?? 0);
        Pix("bomb y", f[8], bomb?.PosY ?? 0);
        Pix("bomb z", f[9], bomb?.PosZ ?? 0);
        Int("Result", f[10], state.Result);
        if (d.OpsAt(t) != f[11])
        {
            diffs.Add($"opcodes {d.OpsAt(t)}, {f[11]} expected");
        }

        Int("pc", f[12], state.CodeIndex);
        Int("child status", f[13], child == null ? 0 : (int)child.Status);
        if (f[13] != "0")
        {
            Pix("child x", f[14], child?.PosX ?? int.MinValue);
            Pix("child y", f[15], child?.PosY ?? int.MinValue);
            Pix("child z", f[16], child?.PosZ ?? int.MinValue);
            if (f[17] != "x")
            {
                Int("child on the ground", f[17], child?.IsOnGround ?? -1);
            }
        }

        Int("sway word", f[18], CameraSway.Instance.Flag);
        Assert.True(diffs.Count == 0, $"{arc} tick {t} (K{t - K:+0;-0;+0}): {string.Join("; ", diffs)}");
    }

    /// <summary>Plays the ticks 1 to <paramref name="last"/>, compares the rows of the keys at their ticks, calls <paramref name="each"/> at every tick.</summary>
    private static void Play(Rock d, string[] rows, int last, string arc, Action<int>? each = null)
    {
        var byTick = rows.ToDictionary(r => int.Parse(r.Split('|')[0], CultureInfo.InvariantCulture));
        Assert.True(byTick.ContainsKey(last), $"{arc}: the last tick {last} has a row");
        for (var t = 1; t <= last; t++)
        {
            d.Step();
            each?.Invoke(t);
            if (byTick.TryGetValue(t, out var row))
            {
                AssertRow(d, row, arc);
            }
        }
    }

    // ------------------------------------------------------------------------------------------------------------------ (g1) (g2) (g5): the gift of B[8]

    /// <summary>
    /// (g1) the gift, the bag empty, G215 and G712 up (gift_bag0_G215_G712.txt:3-6): the instruction 0x82 of B[8] runs at the tick 1, before the passes, Result 1, the count of the item 0x23 goes 0 to 1, the item of the Circle stays 0 (the bomb is
    /// not equipped); no 0x82 at the ticks 2 to 6; no sound and no box of dialogue (the binary takes the default branch 0x80033EC8 for the item 0x23).
    /// </summary>
    [Fact]
    public void G1_TheEmptyBagReceivesTheBombSilentlyAtTick1()
    {
        using var d = new Rock("g1", new[] { 215, 712 }, 156, 440, PRight, bomb: false, press: 0, circleAt: -1, squareAt: -1);
        Assert.True(FlagUp(215) && FlagUp(712), "G215 and G712 are raised");
        Assert.Equal(0, BombCount);
        Assert.Equal(0u, (uint)GameState.Instance.PlayerStats.ItemId);
        for (var t = 1; t <= 6; t++)
        {
            d.Step();
            if (t == 1)
            {
                Assert.Equal(new[] { (1, 1) }, d.Gifts.ToArray());
            }
            else
            {
                Assert.True(d.Gifts.Count == 1, $"tick {t}: no more 0x82 of B[8]");
            }

            Assert.True(BombCount == 1, $"tick {t}: the count of the bomb is {BombCount}, 1 expected");
            Assert.True(GameState.Instance.PlayerStats.ItemId == 0, $"tick {t}: the Circle item is {GameState.Instance.PlayerStats.ItemId}, 0 expected");
            Assert.False(DialogueDirector.Instance.IsOpen, $"tick {t}: no box of dialogue");
            Assert.True(d.Sounds.Requests.All(r => r.Id == 0), $"tick {t}: no sound ({string.Join(",", d.Sounds.Requests.Select(r => r.Id))})");
        }
    }

    /// <summary>
    /// (g2) four lines, no gift: G215 alone, G712 alone, G215 + G712 + G714, no flag (gift_bag0_G215_only.txt, gift_bag0_G712_only.txt, gift_bag0_G215_G712_G714.txt, gift_bag0_noflag.txt and, for the twelve ticks of the last,
    /// h3e1/t0/replay/keys/gift_bag0_noflag_12.txt): no 0x82 of B[8] at the ticks 1 to 6 (1 to 12 for no flag), the count of the bomb stays 0, the Circle item 0.
    /// </summary>
    [Theory]
    [InlineData("G215Only", new[] { 215 }, 6)]
    [InlineData("G712Only", new[] { 712 }, 6)]
    [InlineData("G215G712G714", new[] { 215, 712, 714 }, 6)]
    [InlineData("NoFlag", new int[0], 12)]
    public void G2_NothingIsGivenWithoutBothFlagsOrWithG714(string line, int[] flags, int ticks)
    {
        using var d = new Rock("g2-" + line, flags, 156, 440, PRight, bomb: false, press: 0, circleAt: -1, squareAt: -1);
        Assert.Equal(0, BombCount);
        for (var t = 1; t <= ticks; t++)
        {
            d.Step();
            Assert.True(d.Gifts.Count == 0, $"{line} tick {t}: no 0x82 of B[8]");
            Assert.True(BombCount == 0, $"{line} tick {t}: the count of the bomb is {BombCount}, 0 expected");
            Assert.True(GameState.Instance.PlayerStats.ItemId == 0, $"{line} tick {t}: the Circle item is {GameState.Instance.PlayerStats.ItemId}, 0 expected");
        }
    }

    /// <summary>
    /// (g5) the bomb already in the bag and on the Circle, G215 and G712 up (gift_bag1_G215_G712.txt:3-6): the 0x82 runs at the tick 1 (B[8] always runs), Result 0, the count stays 1, the Circle item stays 35 (0x23), nothing at the ticks 2 to 6.
    /// </summary>
    [Fact]
    public void G5_TheBombAlreadyInTheBag_GivesNothingMore()
    {
        using var d = new Rock("g5", new[] { 215, 712 }, 156, 440, PRight, bomb: true, press: 0, circleAt: -1, squareAt: -1);
        Assert.Equal(1, BombCount);
        Assert.Equal(BombItem, (int)GameState.Instance.PlayerStats.ItemId);
        for (var t = 1; t <= 6; t++)
        {
            d.Step();
            if (t == 1)
            {
                Assert.Equal(new[] { (1, 0) }, d.Gifts.ToArray());
            }
            else
            {
                Assert.True(d.Gifts.Count == 1, $"tick {t}: no more 0x82 of B[8]");
            }

            Assert.True(BombCount == 1, $"tick {t}: the count of the bomb is {BombCount}, 1 expected");
            Assert.True(GameState.Instance.PlayerStats.ItemId == BombItem, $"tick {t}: the Circle item is {GameState.Instance.PlayerStats.ItemId}, 35 expected");
        }
    }

    // ------------------------------------------------------------------------------------------------------------------ (r1) the block

    /// <summary>
    /// (r1) the rock's record 104 falls from z 160 to 64 and lands at the tick 22 without crossing the rock (h3e0b/keys/m10/block_first_ticks.txt:3-32): z 160.00, 160.00, 159.50, ... 65.00 at the tick 21, 64.00 at the tick 22 and after; its program
    /// at the pc offset 0 at the tick 1, then at 6413, running 2B, 62, 95, 4B from the tick 3; Result 0.
    /// </summary>
    [Fact]
    public void R1_TheRockBlockFallsTo64AndLandsAtTick22()
    {
        using var d = new Rock("r1", new[] { 215, 712 }, 156, 440, PRight, bomb: false, press: 0, circleAt: -1, squareAt: -1);
        for (var t = 1; t <= 30; t++)
        {
            d.Step();
            var f = R1Rows[t - 1].Split('|');
            Assert.Equal(t, int.Parse(f[0], CultureInfo.InvariantCulture));
            var block = d.Block;
            var diffs = new List<string>();
            if ((int)block.Status != int.Parse(f[1], CultureInfo.InvariantCulture))
            {
                diffs.Add($"status {(int)block.Status}, {f[1]} expected");
            }

            if (Math.Abs(Pixels(block.PosZ) - double.Parse(f[2], CultureInfo.InvariantCulture)) >= 0.005)
            {
                diffs.Add($"z {Pixels(block.PosZ):F2}, {f[2]} expected");
            }

            if (block.EventProgramState.CodeIndex != int.Parse(f[3], CultureInfo.InvariantCulture))
            {
                diffs.Add($"pc {block.EventProgramState.CodeIndex}, {f[3]} expected");
            }

            if (block.EventProgramState.Result != int.Parse(f[4], CultureInfo.InvariantCulture))
            {
                diffs.Add($"Result {block.EventProgramState.Result}, {f[4]} expected");
            }

            if (d.OpsAt(t) != f[5])
            {
                diffs.Add($"opcodes {d.OpsAt(t)}, {f[5]} expected");
            }

            Assert.True(diffs.Count == 0, $"R1 tick {t}: {string.Join("; ", diffs)}");
        }
    }

    // ------------------------------------------------------------------------------------------------------------------ (r2) the opening that does not hurt

    /// <summary>
    /// (r2) the opening without a wound, Alundra walking away (Left held at the ticks 60 to 99 by the east, Down by the south, so that the child is not picked up). The rows are the keys' (the lines t + 2): the bomb at rest, K, vu (the tick where
    /// 0x95 returns 1 and 0x8E starts), the sway word from vu to vu + 24, 0x8F and 0x8B at vu + 25, 0x5B and 0x5E at vu + 26, the child on the ground at vu + 52 in (171, 440) or (252, 494), 0x8D and 0x59 at vu + 53; the money 0 and the life 10 up to the
    /// tick 395. (r2a) dep_wa_east_156.tsv, vu K + 25; (r2b) dep_wa_east_163.tsv, vu K + 21; (r2c) dep_wa_north_492.tsv, vu K + 18.
    /// </summary>
    [Theory]
    [InlineData("R2a_East156", 156, 440, PadState.Right, PadState.Left, 270)]
    [InlineData("R2b_East163", 163, 440, PadState.Right, PadState.Left, 266)]
    [InlineData("R2c_South492", 252, 492, PadState.Up, PadState.Down, 263)]
    public void R2_AnOpeningThatDoesNotHurtShakesTheCameraAndThrowsTheChildToTheGround(string line, int hx, int hy, uint dir, uint away, int vu)
    {
        var rows = line.StartsWith("R2a", StringComparison.Ordinal) ? R2aRows : line.StartsWith("R2b", StringComparison.Ordinal) ? R2bRows : R2cRows;
        using var d = new Rock(line, new[] { 215, 712 }, hx, hy, dir, bomb: true, walks: (60, away, 40));
        Play(d, rows, 395, line, t =>
        {
            Assert.True(Money == 0, $"{line} tick {t}: money {Money}, 0 expected");
            Assert.True(d.A.Hero.Hp == 10, $"{line} tick {t}: life {d.A.Hero.Hp}, 10 expected");
            if (t < vu)
            {
                Assert.True(d.Block.EventProgramState.Result == 0, $"{line} tick {t}: Result before vu");
                Assert.True(CameraSway.Instance.Flag == 0, $"{line} tick {t}: no sway before vu");
            }
        });
    }

    // ------------------------------------------------------------------------------------------------------------------ (r3) Alundra picks the child up

    /// <summary>
    /// (r3) Alundra picks the child up. (r3a) dep_north_492.tsv: (252, 492) facing up, no walk: vu K + 18, the child picked up in the air, the money 0 to 5 at K + 67 (tick 312) with the child in (252, 488, z 22). (r3b) dep_wb_east_156.tsv:
    /// (156, 440), the walk away of (r2a) then Right held at the ticks 326 to 370 (the return of (r3b) is at the absolute tick 326, K + 81): the child on the ground at K + 77, 0x8D at K + 78, the money 0 to 5 at K + 108 (tick 354) with Alundra in (158.44, 440). The tick of the gain is the last assertion.
    /// </summary>
    [Theory]
    [InlineData("R3a_South492InFlight")]
    [InlineData("R3b_East156OnTheGround")]
    public void R3_AlundraPicksTheChildUp(string line)
    {
        var inFlight = line.StartsWith("R3a", StringComparison.Ordinal);
        using var d = inFlight
            ? new Rock(line, new[] { 215, 712 }, 252, 492, PUp, bomb: true)
            : new Rock(line, new[] { 215, 712 }, 156, 440, PRight, bomb: true, walks: new[] { (60, PLeft, 40), (326, PRight, 45) });
        var last = inFlight ? 312 : 354;
        Play(d, inFlight ? R3aRows : R3bRows, last, line, t =>
        {
            if (t < last)
            {
                Assert.True(Money == 0, $"{line} tick {t}: money {Money}, 0 expected");
            }
        });
        Assert.True(Money == 5, $"{line}: the gain, money {Money}, 5 expected");
    }

    // ------------------------------------------------------------------------------------------------------------------ (r4) nothing opens

    /// <summary>
    /// (r4a) the sword opens nothing (sword_north_252_480.txt:3-29): (252, 480) facing up, no press, Square at the tick 4. At each of the 21 ticks 4 to 24 the stored box of the sword (attribute 129, the quartet 1) overlaps the rectangle (the overlap
    /// function of the DLL) and the quartet differs from the bomb's 4: Result 0 at every tick and the program at the pc 6413 (the 0x95 loop) with no 0x8E; ticks 1 to 3: no frame box, attribute 0.
    /// </summary>
    [Fact]
    public void R4a_TheSwordOpensNothing()
    {
        using var d = new Rock("r4a", new[] { 215, 712 }, 252, 480, PUp, bomb: false, sword: true, press: 0, circleAt: -1, squareAt: 4);
        var overlapping = 0;
        for (var t = 1; t <= 24; t++)
        {
            d.Step();
            var f = R4aRows[t - 1].Split('|');
            Assert.Equal(t, int.Parse(f[0], CultureInfo.InvariantCulture));
            var hero = d.A.Hero;
            var attribute = hero.CurrentAttack?.Attribute ?? 0;
            Assert.True(hero.HasFrameBox == (f[1] == "yes"), $"R4a tick {t}: frame box {hero.HasFrameBox}, {f[1]} expected");
            Assert.True(attribute == int.Parse(f[2], CultureInfo.InvariantCulture), $"R4a tick {t}: attribute {attribute}, {f[2]} expected");
            double[] box = [Pixels(hero.HitBoxX), Pixels(hero.HitBoxY), Pixels(hero.HitBoxZ), Pixels(hero.CollisionWidth), Pixels(hero.CollisionDepth), Pixels(hero.CollisionHeight)];
            for (var i = 0; i < 6; i++)
            {
                Assert.True(Math.Abs(box[i] - double.Parse(f[3 + i], CultureInfo.InvariantCulture)) < 0.005, $"R4a tick {t}: stored box component {i} is {box[i]:F2}, {f[3 + i]} expected");
            }

            Assert.True(d.Block.EventProgramState.Result == int.Parse(f[9], CultureInfo.InvariantCulture), $"R4a tick {t}: Result {d.Block.EventProgramState.Result}, {f[9]} expected");
            Assert.DoesNotContain(0x8E, d.RockOps.GetValueOrDefault(t) ?? new List<int>());
            if (t >= 2)
            {
                Assert.True(d.Block.EventProgramState.CodeIndex == 6413, $"R4a tick {t}: pc {d.Block.EventProgramState.CodeIndex}, 6413 expected");
            }

            if (f[1] == "yes")
            {
                // The proof the sword is a candidate that the quartet alone refuses: its stored box overlaps the rectangle, its quartet is 1 and not 4.
                var overlaps = unchecked(HitPass.AxisOverlaps(hero.HitBoxX, hero.CollisionWidth, RectX, RectSX - 1)
                    && HitPass.AxisOverlaps(hero.HitBoxY, hero.CollisionDepth, RectY, RectSY - 1)
                    && HitPass.AxisOverlaps(hero.HitBoxZ + 1, hero.CollisionHeight, RectZ, RectSX - 1));
                Assert.True(overlaps, $"R4a tick {t}: the stored box of the sword overlaps the rectangle");
                Assert.Equal(1, attribute & 0xF);
                Assert.NotEqual(BombNibble, attribute & 0xF);
                overlapping++;
            }
        }

        Assert.Equal(21, overlapping);
    }

    /// <summary>
    /// (r4b) dep_east_150.tsv: (150, 440) facing east, no walk: the bomb falls short and rests in 191.34 at the tick 73, Result 0 at every tick, the rock stays shut; the bomb explodes all the same (status 4 at K + 53, the slot free at K + 54);
    /// the life 10 and the money 0 up to the tick 395.
    /// </summary>
    [Fact]
    public void R4b_East150_TheBombFallsShortAndOpensNothing()
    {
        using var d = new Rock("r4b", new[] { 215, 712 }, 150, 440, PRight, bomb: true);
        AssertShut(d, R4bRows, "R4b");
    }

    /// <summary>
    /// (r4c) dep_reb_198.tsv: (198, 440) facing east, no walk: the bomb rebounds on the face and rests in 168.25 at the tick 76, Result 0 at every tick, Alundra unhurt (life 10), the money 0, up to the tick 395.
    /// </summary>
    [Fact]
    public void R4c_East198_TheBombReboundsAndOpensNothing()
    {
        using var d = new Rock("r4c", new[] { 215, 712 }, 198, 440, PRight, bomb: true);
        AssertShut(d, R4cRows, "R4c");
    }

    private static void AssertShut(Rock d, string[] rows, string arc)
    {
        Play(d, rows, 395, arc, t =>
        {
            Assert.True(d.Block.EventProgramState.Result == 0, $"{arc} tick {t}: Result {d.Block.EventProgramState.Result}, 0 expected");
            Assert.DoesNotContain(0x8E, d.RockOps.GetValueOrDefault(t) ?? new List<int>());
            Assert.True(d.A.Hero.Hp == 10, $"{arc} tick {t}: life {d.A.Hero.Hp}, 10 expected");
            Assert.True(Money == 0, $"{arc} tick {t}: money {Money}, 0 expected");
        });
    }

    // ------------------------------------------------------------------------------------------------------------------ (r4d) (r5) the second bomb, the reload

    /// <summary>
    /// (r4d) a second bomb does not reopen the rock (reload_nopick_noreload_A.txt:1-4, phase 1 = (r2a)): the phase 1 of (r2a) to the tick 395 (no gain: the child on the ground at K + 77, 0x8D at K + 78, the program on 0xFF at the pc 6464, Alundra
    /// stopped in (88.97, 440)); then, without a reload, the reference pad again with the clock restarted at 1 (the press of 3 ticks to the east, Circle at 4, Square at 50, Left at 60 to 99), for 150 ticks after its K (K = 245): 0x95 is never run by
    /// the program, which stays at the pc 6464, no 0x8E, no new child, the money 0, Alundra in (82.00, 440) at the end.
    /// </summary>
    [Fact]
    public void R4d_ASecondBombDoesNotReopenTheRock()
    {
        using var d = new Rock("r4d", new[] { 215, 712 }, 156, 440, PRight, bomb: true, walks: (60, PLeft, 40));
        Play(d, R2aRows, 395, "R4d phase 1");
        var child = d.Child;
        Assert.NotNull(child);
        Assert.Equal(6464, d.Block.EventProgramState.CodeIndex);
        var phase1 = d.Tick;

        d.RestartPadClock();
        int? k2 = null;
        for (var u = 1; u <= 395; u++)
        {
            d.Step();
            if (k2 == null && d.Bomb is { } bomb && (int)bomb.Status == 3)
            {
                k2 = u;
            }

            Assert.False(d.RockOps.GetValueOrDefault(d.Tick)?.Contains(0x95) ?? false, $"R4d phase 2 tick {u}: the program ran 0x95");
            Assert.False(d.RockOps.GetValueOrDefault(d.Tick)?.Contains(0x8E) ?? false, $"R4d phase 2 tick {u}: the program ran 0x8E");
            Assert.True(d.Block.EventProgramState.CodeIndex == 6464, $"R4d phase 2 tick {u}: pc {d.Block.EventProgramState.CodeIndex}, 6464 expected");
            Assert.True(Money == 0, $"R4d phase 2 tick {u}: money {Money}, 0 expected");
            Assert.True(ReferenceEquals(d.Child, child), $"R4d phase 2 tick {u}: still the one child");
            if (k2 != null && u == k2 + 150)
            {
                break;
            }
        }

        Assert.Equal(245, k2);
        Assert.True(d.Tick - phase1 == 245 + 150, $"R4d: the phase 2 ended {d.Tick - phase1} ticks after its start, {245 + 150} expected");
        Assert.True(Math.Abs(Pixels(d.A.Hero.PosX) - 82.00) < 0.005 && Math.Abs(Pixels(d.A.Hero.PosY) - 440.00) < 0.005, $"R4d: Alundra in ({Pixels(d.A.Hero.PosX):F2}, {Pixels(d.A.Hero.PosY):F2}), (82.00, 440.00) expected");
    }

    /// <summary>
    /// (r5) after the reload the rock opens again (reload_nopick_reload_A.txt:1-5; phase 2 = the rows of reload_nopick_reload_phase2.tsv, whose return follows K at K + 80, tick 325, and no longer those of dep_wb_east_156.tsv, h3e1/t0c/cmp_phase2.md): the phase 1 of (r2a) to the tick 395; the map reloaded by
    /// ArcRun (the block born again at z 160 with its program at the start, the flags kept, Alundra on her pixel facing east, no box open, nothing stopped); then the pad of the key (the walk away, then Right held at the ticks 325 to 369), the ticks of the phase 2 relative to the reload (K = 245, vu K + 25, 0x8B at K + 50, 0x5E at K + 51, the child on the ground at K + 77, 0x8D at K + 78), a second child, the money 0 to 5 at K + 108, the last assertion.
    /// </summary>
    [Fact]
    public void R5_AfterTheReloadTheRockOpensAgain()
    {
        using (var first = new Rock("r5a", new[] { 215, 712 }, 156, 440, PRight, bomb: true, walks: (60, PLeft, 40)))
        {
            Play(first, R2aRows, 395, "R5 phase 1");
            Assert.Equal(6464, first.Block.EventProgramState.CodeIndex);
            Assert.Equal(0, Money);
        }

        using var d = new Rock("r5b", new[] { 215, 712 }, 156, 440, PRight, bomb: true, walks: new[] { (60, PLeft, 40), (325, PRight, 45) });
        Assert.True(FlagUp(215) && FlagUp(712), "the flags are kept");
        Assert.NotNull(d.A.EntityByRecord(BlockRecord));
        Assert.Equal(160.00, Pixels(d.Block.PosZ), 2);
        Assert.False(DialogueDirector.Instance.IsOpen, "no box open after the reload");
        Assert.Equal(0, (int)GameState.Instance.PlayerControlFlags);
        Assert.Null(d.Child);
        Play(d, R5Rows, 353, "R5 phase 2", t =>
        {
            if (t < 353)
            {
                Assert.True(Money == 0, $"R5 phase 2 tick {t}: money {Money}, 0 expected");
            }
        });
        Assert.True(Money == 5, $"R5: the gain, money {Money}, 5 expected");
    }

    // ------------------------------------------------------------------------------------------------------------------ (h1) the wound

    /// <summary>
    /// (h1) dep_east_176.tsv: (176, 440) facing east, no walk, the cloth armour 0x11 given (Give(0x11): the hero of the oracle carries it, without it the wound is 10 to 9): the bomb rests against the face in 205.00, vu and the wound at K + 21
    /// (life 10 to 5, the animation 49), the recoil to 149.00, 0x8B at K + 46, 0x5B and 0x5E at K + 47, the child on the ground in (171, 440) at K + 73, 0x8D at K + 74, never picked up (the money 0), the life 5 to the tick 395 (one blow).
    /// </summary>
    [Fact]
    public void H1_East176_TheBombHurtsAlundraAndStillOpensTheRock()
    {
        using var d = new Rock("h1", new[] { 215, 712 }, 176, 440, PRight, bomb: true, extra: new[] { ClothArmour });
        Play(d, H1Rows, 395, "H1", t =>
        {
            Assert.True(Money == 0, $"H1 tick {t}: money {Money}, 0 expected");
            if (t >= K + 21)
            {
                Assert.True(d.A.Hero.Hp == 5, $"H1 tick {t}: life {d.A.Hero.Hp}, 5 expected");
            }

            if (t == K + 21)
            {
                Assert.True(d.A.Hero.TargetAnimationId == 49, $"H1 tick {t}: animation {d.A.Hero.TargetAnimationId}, 49 expected");
            }
        });
    }

    // ------------------------------------------------------------------------------------------------------------------ the rows of the keys (t1/gen_rows.py)

    // R2a: dep_wa_east_156.tsv, K = 245, vu = 270, one row per tick listed (the line of a key is t + 2).
    private static readonly string[] R2aRows =
    [
        "1|157.22|440.00|0.00|10|0|0|0.00|0.00|0.00|0|.|0|0|-|-|-|-|0",
        "2|159.66|440.00|0.00|10|0|0|0.00|0.00|0.00|0|.|6413|0|-|-|-|-|0",
        "3|162.09|440.00|0.00|10|0|0|0.00|0.00|0.00|0|2B,62,95,4B|6413|0|-|-|-|-|0",
        "4|162.09|440.00|0.00|10|0|2|162.09|440.00|0.00|0|2B,62,95,4B|6413|0|-|-|-|-|0",
        "73|153.56|440.00|0.00|10|0|2|197.34|440.00|0.00|0|2B,62,95,4B|6413|0|-|-|-|-|0",
        "245|88.97|440.00|0.00|10|0|3|197.34|440.00|0.00|0|2B,62,95,4B|6413|0|-|-|-|-|0",
        "269|88.97|440.00|0.00|10|0|3|197.34|440.00|0.00|0|2B,62,95,4B|6413|0|-|-|-|-|0",
        "270|88.97|440.00|0.00|10|0|3|197.34|440.00|0.00|1|2B,62,95,4B,8E|6434|0|-|-|-|-|1",
        "271|88.97|440.00|0.00|10|0|3|197.34|440.00|0.00|1|.|6434|0|-|-|-|-|1",
        "272|88.97|440.00|0.00|10|0|3|197.34|440.00|0.00|1|.|6434|0|-|-|-|-|1",
        "273|88.97|440.00|0.00|10|0|3|197.34|440.00|0.00|1|.|6434|0|-|-|-|-|1",
        "274|88.97|440.00|0.00|10|0|3|197.34|440.00|0.00|1|.|6434|0|-|-|-|-|1",
        "275|88.97|440.00|0.00|10|0|3|197.34|440.00|0.00|1|.|6434|0|-|-|-|-|1",
        "276|88.97|440.00|0.00|10|0|3|197.34|440.00|0.00|1|.|6434|0|-|-|-|-|1",
        "277|88.97|440.00|0.00|10|0|3|197.34|440.00|0.00|1|.|6434|0|-|-|-|-|1",
        "278|88.97|440.00|0.00|10|0|3|197.34|440.00|0.00|1|.|6434|0|-|-|-|-|1",
        "279|88.97|440.00|0.00|10|0|3|197.34|440.00|0.00|1|.|6434|0|-|-|-|-|1",
        "280|88.97|440.00|0.00|10|0|3|197.34|440.00|0.00|1|.|6434|0|-|-|-|-|1",
        "281|88.97|440.00|0.00|10|0|3|197.34|440.00|0.00|1|.|6434|0|-|-|-|-|1",
        "282|88.97|440.00|0.00|10|0|3|197.34|440.00|0.00|1|.|6434|0|-|-|-|-|1",
        "283|88.97|440.00|0.00|10|0|3|197.34|440.00|0.00|1|.|6434|0|-|-|-|-|1",
        "284|88.97|440.00|0.00|10|0|3|197.34|440.00|0.00|1|.|6434|0|-|-|-|-|1",
        "285|88.97|440.00|0.00|10|0|3|197.34|440.00|0.00|1|.|6434|0|-|-|-|-|1",
        "286|88.97|440.00|0.00|10|0|3|197.34|440.00|0.00|1|.|6434|0|-|-|-|-|1",
        "287|88.97|440.00|0.00|10|0|3|197.34|440.00|0.00|1|.|6434|0|-|-|-|-|1",
        "288|88.97|440.00|0.00|10|0|3|197.34|440.00|0.00|1|.|6434|0|-|-|-|-|1",
        "289|88.97|440.00|0.00|10|0|3|197.34|440.00|0.00|1|.|6434|0|-|-|-|-|1",
        "290|88.97|440.00|0.00|10|0|3|197.34|440.00|0.00|1|.|6434|0|-|-|-|-|1",
        "291|88.97|440.00|0.00|10|0|3|197.34|440.00|0.00|1|.|6434|0|-|-|-|-|1",
        "292|88.97|440.00|0.00|10|0|3|197.34|440.00|0.00|1|.|6434|0|-|-|-|-|1",
        "293|88.97|440.00|0.00|10|0|3|197.34|440.00|0.00|1|.|6434|0|-|-|-|-|1",
        "294|88.97|440.00|0.00|10|0|3|197.34|440.00|0.00|1|.|6434|0|-|-|-|-|1",
        "295|88.97|440.00|0.00|10|0|3|197.34|440.00|0.00|1|8F,8B|6447|1|252.00|440.00|64.00|x|0",
        "296|88.97|440.00|0.00|10|0|3|197.34|440.00|0.00|1|5B,5E|6456|2|249.00|440.00|68.00|0|0",
        "297|88.97|440.00|0.00|10|0|3|197.34|440.00|0.00|0|8D|6456|2|246.00|440.00|71.50|0|0",
        "298|88.97|440.00|0.00|10|0|4|197.34|440.00|0.00|0|8D|6456|2|243.00|440.00|74.50|0|0",
        "299|88.97|440.00|0.00|10|0|0|0.00|0.00|0.00|0|8D|6456|2|240.00|440.00|77.00|0|0",
        "300|88.97|440.00|0.00|10|0|0|0.00|0.00|0.00|0|8D|6456|2|237.00|440.00|79.00|0|0",
        "301|88.97|440.00|0.00|10|0|0|0.00|0.00|0.00|0|8D|6456|2|234.00|440.00|80.50|0|0",
        "302|88.97|440.00|0.00|10|0|0|0.00|0.00|0.00|0|8D|6456|2|231.00|440.00|81.50|0|0",
        "303|88.97|440.00|0.00|10|0|0|0.00|0.00|0.00|0|8D|6456|2|228.00|440.00|82.00|0|0",
        "304|88.97|440.00|0.00|10|0|0|0.00|0.00|0.00|0|8D|6456|2|225.00|440.00|82.00|0|0",
        "305|88.97|440.00|0.00|10|0|0|0.00|0.00|0.00|0|8D|6456|2|222.00|440.00|81.50|0|0",
        "306|88.97|440.00|0.00|10|0|0|0.00|0.00|0.00|0|8D|6456|2|219.00|440.00|80.50|0|0",
        "307|88.97|440.00|0.00|10|0|0|0.00|0.00|0.00|0|8D|6456|2|216.00|440.00|79.00|0|0",
        "308|88.97|440.00|0.00|10|0|0|0.00|0.00|0.00|0|8D|6456|2|213.00|440.00|77.00|0|0",
        "309|88.97|440.00|0.00|10|0|0|0.00|0.00|0.00|0|8D|6456|2|210.00|440.00|74.50|0|0",
        "310|88.97|440.00|0.00|10|0|0|0.00|0.00|0.00|0|8D|6456|2|207.00|440.00|71.50|0|0",
        "311|88.97|440.00|0.00|10|0|0|0.00|0.00|0.00|0|8D|6456|2|204.00|440.00|68.00|0|0",
        "312|88.97|440.00|0.00|10|0|0|0.00|0.00|0.00|0|8D|6456|2|201.00|440.00|64.00|0|0",
        "313|88.97|440.00|0.00|10|0|0|0.00|0.00|0.00|0|8D|6456|2|198.00|440.00|59.50|0|0",
        "314|88.97|440.00|0.00|10|0|0|0.00|0.00|0.00|0|8D|6456|2|195.00|440.00|54.50|0|0",
        "315|88.97|440.00|0.00|10|0|0|0.00|0.00|0.00|0|8D|6456|2|192.00|440.00|49.00|0|0",
        "316|88.97|440.00|0.00|10|0|0|0.00|0.00|0.00|0|8D|6456|2|189.00|440.00|43.00|0|0",
        "317|88.97|440.00|0.00|10|0|0|0.00|0.00|0.00|0|8D|6456|2|186.00|440.00|36.50|0|0",
        "318|88.97|440.00|0.00|10|0|0|0.00|0.00|0.00|0|8D|6456|2|183.00|440.00|29.50|0|0",
        "319|88.97|440.00|0.00|10|0|0|0.00|0.00|0.00|0|8D|6456|2|180.00|440.00|22.00|0|0",
        "320|88.97|440.00|0.00|10|0|0|0.00|0.00|0.00|0|8D|6456|2|177.00|440.00|14.00|0|0",
        "321|88.97|440.00|0.00|10|0|0|0.00|0.00|0.00|0|8D|6456|2|174.00|440.00|5.50|0|0",
        "322|88.97|440.00|0.00|10|0|0|0.00|0.00|0.00|0|8D|6456|2|171.00|440.00|0.00|1|0",
        "323|88.97|440.00|0.00|10|0|0|0.00|0.00|0.00|1|8D,59|6464|2|171.00|440.00|0.00|1|0",
        "324|88.97|440.00|0.00|10|0|0|0.00|0.00|0.00|1|.|6464|2|171.00|440.00|0.00|1|0",
        "325|88.97|440.00|0.00|10|0|0|0.00|0.00|0.00|1|.|6464|2|171.00|440.00|0.00|1|0",
        "395|88.97|440.00|0.00|10|0|0|0.00|0.00|0.00|1|.|6464|2|171.00|440.00|0.00|1|0",
    ];

    // R2b: dep_wa_east_163.tsv, K = 245, vu = 266, one row per tick listed (the line of a key is t + 2).
    private static readonly string[] R2bRows =
    [
        "1|164.22|440.00|0.00|10|0|0|0.00|0.00|0.00|0|.|0|0|-|-|-|-|0",
        "2|166.66|440.00|0.00|10|0|0|0.00|0.00|0.00|0|.|6413|0|-|-|-|-|0",
        "3|169.09|440.00|0.00|10|0|0|0.00|0.00|0.00|0|2B,62,95,4B|6413|0|-|-|-|-|0",
        "4|169.09|440.00|0.00|10|0|2|169.09|440.00|0.00|0|2B,62,95,4B|6413|0|-|-|-|-|0",
        "73|160.56|440.00|0.00|10|0|2|204.34|440.00|0.00|0|2B,62,95,4B|6413|0|-|-|-|-|0",
        "245|95.97|440.00|0.00|10|0|3|204.34|440.00|0.00|0|2B,62,95,4B|6413|0|-|-|-|-|0",
        "265|95.97|440.00|0.00|10|0|3|204.34|440.00|0.00|0|2B,62,95,4B|6413|0|-|-|-|-|0",
        "266|95.97|440.00|0.00|10|0|3|204.34|440.00|0.00|1|2B,62,95,4B,8E|6434|0|-|-|-|-|1",
        "267|95.97|440.00|0.00|10|0|3|204.34|440.00|0.00|1|.|6434|0|-|-|-|-|1",
        "268|95.97|440.00|0.00|10|0|3|204.34|440.00|0.00|1|.|6434|0|-|-|-|-|1",
        "269|95.97|440.00|0.00|10|0|3|204.34|440.00|0.00|1|.|6434|0|-|-|-|-|1",
        "270|95.97|440.00|0.00|10|0|3|204.34|440.00|0.00|1|.|6434|0|-|-|-|-|1",
        "271|95.97|440.00|0.00|10|0|3|204.34|440.00|0.00|1|.|6434|0|-|-|-|-|1",
        "272|95.97|440.00|0.00|10|0|3|204.34|440.00|0.00|1|.|6434|0|-|-|-|-|1",
        "273|95.97|440.00|0.00|10|0|3|204.34|440.00|0.00|1|.|6434|0|-|-|-|-|1",
        "274|95.97|440.00|0.00|10|0|3|204.34|440.00|0.00|1|.|6434|0|-|-|-|-|1",
        "275|95.97|440.00|0.00|10|0|3|204.34|440.00|0.00|1|.|6434|0|-|-|-|-|1",
        "276|95.97|440.00|0.00|10|0|3|204.34|440.00|0.00|1|.|6434|0|-|-|-|-|1",
        "277|95.97|440.00|0.00|10|0|3|204.34|440.00|0.00|1|.|6434|0|-|-|-|-|1",
        "278|95.97|440.00|0.00|10|0|3|204.34|440.00|0.00|1|.|6434|0|-|-|-|-|1",
        "279|95.97|440.00|0.00|10|0|3|204.34|440.00|0.00|1|.|6434|0|-|-|-|-|1",
        "280|95.97|440.00|0.00|10|0|3|204.34|440.00|0.00|1|.|6434|0|-|-|-|-|1",
        "281|95.97|440.00|0.00|10|0|3|204.34|440.00|0.00|1|.|6434|0|-|-|-|-|1",
        "282|95.97|440.00|0.00|10|0|3|204.34|440.00|0.00|1|.|6434|0|-|-|-|-|1",
        "283|95.97|440.00|0.00|10|0|3|204.34|440.00|0.00|1|.|6434|0|-|-|-|-|1",
        "284|95.97|440.00|0.00|10|0|3|204.34|440.00|0.00|1|.|6434|0|-|-|-|-|1",
        "285|95.97|440.00|0.00|10|0|3|204.34|440.00|0.00|1|.|6434|0|-|-|-|-|1",
        "286|95.97|440.00|0.00|10|0|3|204.34|440.00|0.00|1|.|6434|0|-|-|-|-|1",
        "287|95.97|440.00|0.00|10|0|3|204.34|440.00|0.00|1|.|6434|0|-|-|-|-|1",
        "288|95.97|440.00|0.00|10|0|3|204.34|440.00|0.00|1|.|6434|0|-|-|-|-|1",
        "289|95.97|440.00|0.00|10|0|3|204.34|440.00|0.00|1|.|6434|0|-|-|-|-|1",
        "290|95.97|440.00|0.00|10|0|3|204.34|440.00|0.00|1|.|6434|0|-|-|-|-|1",
        "291|95.97|440.00|0.00|10|0|3|204.34|440.00|0.00|1|8F,8B|6447|1|252.00|440.00|64.00|x|0",
        "292|95.97|440.00|0.00|10|0|3|204.34|440.00|0.00|1|5B,5E|6456|2|249.00|440.00|68.00|0|0",
        "293|95.97|440.00|0.00|10|0|3|204.34|440.00|0.00|0|8D|6456|2|246.00|440.00|71.50|0|0",
        "294|95.97|440.00|0.00|10|0|3|204.34|440.00|0.00|0|8D|6456|2|243.00|440.00|74.50|0|0",
        "295|95.97|440.00|0.00|10|0|3|204.34|440.00|0.00|0|8D|6456|2|240.00|440.00|77.00|0|0",
        "296|95.97|440.00|0.00|10|0|3|204.34|440.00|0.00|0|8D|6456|2|237.00|440.00|79.00|0|0",
        "297|95.97|440.00|0.00|10|0|3|204.34|440.00|0.00|0|8D|6456|2|234.00|440.00|80.50|0|0",
        "298|95.97|440.00|0.00|10|0|4|204.34|440.00|0.00|0|8D|6456|2|231.00|440.00|81.50|0|0",
        "299|95.97|440.00|0.00|10|0|0|0.00|0.00|0.00|0|8D|6456|2|228.00|440.00|82.00|0|0",
        "300|95.97|440.00|0.00|10|0|0|0.00|0.00|0.00|0|8D|6456|2|225.00|440.00|82.00|0|0",
        "301|95.97|440.00|0.00|10|0|0|0.00|0.00|0.00|0|8D|6456|2|222.00|440.00|81.50|0|0",
        "302|95.97|440.00|0.00|10|0|0|0.00|0.00|0.00|0|8D|6456|2|219.00|440.00|80.50|0|0",
        "303|95.97|440.00|0.00|10|0|0|0.00|0.00|0.00|0|8D|6456|2|216.00|440.00|79.00|0|0",
        "304|95.97|440.00|0.00|10|0|0|0.00|0.00|0.00|0|8D|6456|2|213.00|440.00|77.00|0|0",
        "305|95.97|440.00|0.00|10|0|0|0.00|0.00|0.00|0|8D|6456|2|210.00|440.00|74.50|0|0",
        "306|95.97|440.00|0.00|10|0|0|0.00|0.00|0.00|0|8D|6456|2|207.00|440.00|71.50|0|0",
        "307|95.97|440.00|0.00|10|0|0|0.00|0.00|0.00|0|8D|6456|2|204.00|440.00|68.00|0|0",
        "308|95.97|440.00|0.00|10|0|0|0.00|0.00|0.00|0|8D|6456|2|201.00|440.00|64.00|0|0",
        "309|95.97|440.00|0.00|10|0|0|0.00|0.00|0.00|0|8D|6456|2|198.00|440.00|59.50|0|0",
        "310|95.97|440.00|0.00|10|0|0|0.00|0.00|0.00|0|8D|6456|2|195.00|440.00|54.50|0|0",
        "311|95.97|440.00|0.00|10|0|0|0.00|0.00|0.00|0|8D|6456|2|192.00|440.00|49.00|0|0",
        "312|95.97|440.00|0.00|10|0|0|0.00|0.00|0.00|0|8D|6456|2|189.00|440.00|43.00|0|0",
        "313|95.97|440.00|0.00|10|0|0|0.00|0.00|0.00|0|8D|6456|2|186.00|440.00|36.50|0|0",
        "314|95.97|440.00|0.00|10|0|0|0.00|0.00|0.00|0|8D|6456|2|183.00|440.00|29.50|0|0",
        "315|95.97|440.00|0.00|10|0|0|0.00|0.00|0.00|0|8D|6456|2|180.00|440.00|22.00|0|0",
        "316|95.97|440.00|0.00|10|0|0|0.00|0.00|0.00|0|8D|6456|2|177.00|440.00|14.00|0|0",
        "317|95.97|440.00|0.00|10|0|0|0.00|0.00|0.00|0|8D|6456|2|174.00|440.00|5.50|0|0",
        "318|95.97|440.00|0.00|10|0|0|0.00|0.00|0.00|0|8D|6456|2|171.00|440.00|0.00|1|0",
        "319|95.97|440.00|0.00|10|0|0|0.00|0.00|0.00|1|8D,59|6464|2|171.00|440.00|0.00|1|0",
        "320|95.97|440.00|0.00|10|0|0|0.00|0.00|0.00|1|.|6464|2|171.00|440.00|0.00|1|0",
        "321|95.97|440.00|0.00|10|0|0|0.00|0.00|0.00|1|.|6464|2|171.00|440.00|0.00|1|0",
        "395|95.97|440.00|0.00|10|0|0|0.00|0.00|0.00|1|.|6464|2|171.00|440.00|0.00|1|0",
    ];

    // R2c: dep_wa_north_492.tsv, K = 245, vu = 263, one row per tick listed (the line of a key is t + 2).
    private static readonly string[] R2cRows =
    [
        "1|252.00|491.19|0.00|10|0|0|0.00|0.00|0.00|0|.|0|0|-|-|-|-|0",
        "2|252.00|489.56|0.00|10|0|0|0.00|0.00|0.00|0|.|6413|0|-|-|-|-|0",
        "3|252.00|487.94|0.00|10|0|0|0.00|0.00|0.00|0|2B,62,95,4B|6413|0|-|-|-|-|0",
        "4|252.00|487.94|0.00|10|0|2|252.00|487.94|0.00|0|2B,62,95,4B|6413|0|-|-|-|-|0",
        "73|252.00|493.62|0.00|10|0|2|252.00|464.44|0.00|0|2B,62,95,4B|6413|0|-|-|-|-|0",
        "245|252.00|536.69|0.00|10|0|3|252.00|464.44|0.00|0|2B,62,95,4B|6413|0|-|-|-|-|0",
        "262|252.00|536.69|0.00|10|0|3|252.00|464.44|0.00|0|2B,62,95,4B|6413|0|-|-|-|-|0",
        "263|252.00|536.69|0.00|10|0|3|252.00|464.44|0.00|1|2B,62,95,4B,8E|6434|0|-|-|-|-|1",
        "264|252.00|536.69|0.00|10|0|3|252.00|464.44|0.00|1|.|6434|0|-|-|-|-|1",
        "265|252.00|536.69|0.00|10|0|3|252.00|464.44|0.00|1|.|6434|0|-|-|-|-|1",
        "266|252.00|536.69|0.00|10|0|3|252.00|464.44|0.00|1|.|6434|0|-|-|-|-|1",
        "267|252.00|536.69|0.00|10|0|3|252.00|464.44|0.00|1|.|6434|0|-|-|-|-|1",
        "268|252.00|536.69|0.00|10|0|3|252.00|464.44|0.00|1|.|6434|0|-|-|-|-|1",
        "269|252.00|536.69|0.00|10|0|3|252.00|464.44|0.00|1|.|6434|0|-|-|-|-|1",
        "270|252.00|536.69|0.00|10|0|3|252.00|464.44|0.00|1|.|6434|0|-|-|-|-|1",
        "271|252.00|536.69|0.00|10|0|3|252.00|464.44|0.00|1|.|6434|0|-|-|-|-|1",
        "272|252.00|536.69|0.00|10|0|3|252.00|464.44|0.00|1|.|6434|0|-|-|-|-|1",
        "273|252.00|536.69|0.00|10|0|3|252.00|464.44|0.00|1|.|6434|0|-|-|-|-|1",
        "274|252.00|536.69|0.00|10|0|3|252.00|464.44|0.00|1|.|6434|0|-|-|-|-|1",
        "275|252.00|536.69|0.00|10|0|3|252.00|464.44|0.00|1|.|6434|0|-|-|-|-|1",
        "276|252.00|536.69|0.00|10|0|3|252.00|464.44|0.00|1|.|6434|0|-|-|-|-|1",
        "277|252.00|536.69|0.00|10|0|3|252.00|464.44|0.00|1|.|6434|0|-|-|-|-|1",
        "278|252.00|536.69|0.00|10|0|3|252.00|464.44|0.00|1|.|6434|0|-|-|-|-|1",
        "279|252.00|536.69|0.00|10|0|3|252.00|464.44|0.00|1|.|6434|0|-|-|-|-|1",
        "280|252.00|536.69|0.00|10|0|3|252.00|464.44|0.00|1|.|6434|0|-|-|-|-|1",
        "281|252.00|536.69|0.00|10|0|3|252.00|464.44|0.00|1|.|6434|0|-|-|-|-|1",
        "282|252.00|536.69|0.00|10|0|3|252.00|464.44|0.00|1|.|6434|0|-|-|-|-|1",
        "283|252.00|536.69|0.00|10|0|3|252.00|464.44|0.00|1|.|6434|0|-|-|-|-|1",
        "284|252.00|536.69|0.00|10|0|3|252.00|464.44|0.00|1|.|6434|0|-|-|-|-|1",
        "285|252.00|536.69|0.00|10|0|3|252.00|464.44|0.00|1|.|6434|0|-|-|-|-|1",
        "286|252.00|536.69|0.00|10|0|3|252.00|464.44|0.00|1|.|6434|0|-|-|-|-|1",
        "287|252.00|536.69|0.00|10|0|3|252.00|464.44|0.00|1|.|6434|0|-|-|-|-|1",
        "288|252.00|536.69|0.00|10|0|3|252.00|464.44|0.00|1|8F,8B|6447|1|252.00|440.00|64.00|x|0",
        "289|252.00|536.69|0.00|10|0|3|252.00|464.44|0.00|1|5B,5E|6456|2|252.00|442.00|68.00|0|0",
        "290|252.00|536.69|0.00|10|0|3|252.00|464.44|0.00|0|8D|6456|2|252.00|444.00|71.50|0|0",
        "291|252.00|536.69|0.00|10|0|3|252.00|464.44|0.00|0|8D|6456|2|252.00|446.00|74.50|0|0",
        "292|252.00|536.69|0.00|10|0|3|252.00|464.44|0.00|0|8D|6456|2|252.00|448.00|77.00|0|0",
        "293|252.00|536.69|0.00|10|0|3|252.00|464.44|0.00|0|8D|6456|2|252.00|450.00|79.00|0|0",
        "294|252.00|536.69|0.00|10|0|3|252.00|464.44|0.00|0|8D|6456|2|252.00|452.00|80.50|0|0",
        "295|252.00|536.69|0.00|10|0|3|252.00|464.44|0.00|0|8D|6456|2|252.00|454.00|81.50|0|0",
        "296|252.00|536.69|0.00|10|0|3|252.00|464.44|0.00|0|8D|6456|2|252.00|456.00|82.00|0|0",
        "297|252.00|536.69|0.00|10|0|3|252.00|464.44|0.00|0|8D|6456|2|252.00|458.00|82.00|0|0",
        "298|252.00|536.69|0.00|10|0|4|252.00|464.44|0.00|0|8D|6456|2|252.00|460.00|81.50|0|0",
        "299|252.00|536.69|0.00|10|0|0|0.00|0.00|0.00|0|8D|6456|2|252.00|462.00|80.50|0|0",
        "300|252.00|536.69|0.00|10|0|0|0.00|0.00|0.00|0|8D|6456|2|252.00|464.00|79.00|0|0",
        "301|252.00|536.69|0.00|10|0|0|0.00|0.00|0.00|0|8D|6456|2|252.00|466.00|77.00|0|0",
        "302|252.00|536.69|0.00|10|0|0|0.00|0.00|0.00|0|8D|6456|2|252.00|468.00|74.50|0|0",
        "303|252.00|536.69|0.00|10|0|0|0.00|0.00|0.00|0|8D|6456|2|252.00|470.00|71.50|0|0",
        "304|252.00|536.69|0.00|10|0|0|0.00|0.00|0.00|0|8D|6456|2|252.00|472.00|68.00|0|0",
        "305|252.00|536.69|0.00|10|0|0|0.00|0.00|0.00|0|8D|6456|2|252.00|474.00|64.00|0|0",
        "306|252.00|536.69|0.00|10|0|0|0.00|0.00|0.00|0|8D|6456|2|252.00|476.00|59.50|0|0",
        "307|252.00|536.69|0.00|10|0|0|0.00|0.00|0.00|0|8D|6456|2|252.00|478.00|54.50|0|0",
        "308|252.00|536.69|0.00|10|0|0|0.00|0.00|0.00|0|8D|6456|2|252.00|480.00|49.00|0|0",
        "309|252.00|536.69|0.00|10|0|0|0.00|0.00|0.00|0|8D|6456|2|252.00|482.00|43.00|0|0",
        "310|252.00|536.69|0.00|10|0|0|0.00|0.00|0.00|0|8D|6456|2|252.00|484.00|36.50|0|0",
        "311|252.00|536.69|0.00|10|0|0|0.00|0.00|0.00|0|8D|6456|2|252.00|486.00|29.50|0|0",
        "312|252.00|536.69|0.00|10|0|0|0.00|0.00|0.00|0|8D|6456|2|252.00|488.00|22.00|0|0",
        "313|252.00|536.69|0.00|10|0|0|0.00|0.00|0.00|0|8D|6456|2|252.00|490.00|14.00|0|0",
        "314|252.00|536.69|0.00|10|0|0|0.00|0.00|0.00|0|8D|6456|2|252.00|492.00|5.50|0|0",
        "315|252.00|536.69|0.00|10|0|0|0.00|0.00|0.00|0|8D|6456|2|252.00|494.00|0.00|1|0",
        "316|252.00|536.69|0.00|10|0|0|0.00|0.00|0.00|1|8D,59|6464|2|252.00|494.00|0.00|1|0",
        "317|252.00|536.69|0.00|10|0|0|0.00|0.00|0.00|1|.|6464|2|252.00|494.00|0.00|1|0",
        "318|252.00|536.69|0.00|10|0|0|0.00|0.00|0.00|1|.|6464|2|252.00|494.00|0.00|1|0",
        "395|252.00|536.69|0.00|10|0|0|0.00|0.00|0.00|1|.|6464|2|252.00|494.00|0.00|1|0",
    ];

    // R3a: dep_north_492.tsv, K = 245, vu = 263, one row per tick listed (the line of a key is t + 2).
    private static readonly string[] R3aRows =
    [
        "1|252.00|491.19|0.00|10|0|0|0.00|0.00|0.00|0|.|0|0|-|-|-|-|0",
        "2|252.00|489.56|0.00|10|0|0|0.00|0.00|0.00|0|.|6413|0|-|-|-|-|0",
        "3|252.00|487.94|0.00|10|0|0|0.00|0.00|0.00|0|2B,62,95,4B|6413|0|-|-|-|-|0",
        "4|252.00|487.94|0.00|10|0|2|252.00|487.94|0.00|0|2B,62,95,4B|6413|0|-|-|-|-|0",
        "245|252.00|487.94|0.00|10|0|3|252.00|464.44|0.00|0|2B,62,95,4B|6413|0|-|-|-|-|0",
        "262|252.00|487.94|0.00|10|0|3|252.00|464.44|0.00|0|2B,62,95,4B|6413|0|-|-|-|-|0",
        "263|252.00|487.94|0.00|10|0|3|252.00|464.44|0.00|1|2B,62,95,4B,8E|6434|0|-|-|-|-|1",
        "264|252.00|487.94|0.00|10|0|3|252.00|464.44|0.00|1|.|6434|0|-|-|-|-|1",
        "287|252.00|487.94|0.00|10|0|3|252.00|464.44|0.00|1|.|6434|0|-|-|-|-|1",
        "288|252.00|487.94|0.00|10|0|3|252.00|464.44|0.00|1|8F,8B|6447|1|252.00|440.00|64.00|x|0",
        "289|252.00|487.94|0.00|10|0|3|252.00|464.44|0.00|1|5B,5E|6456|2|252.00|442.00|68.00|0|0",
        "290|252.00|487.94|0.00|10|0|3|252.00|464.44|0.00|0|8D|6456|2|252.00|444.00|71.50|0|0",
        "291|252.00|487.94|0.00|10|0|3|252.00|464.44|0.00|0|8D|6456|2|252.00|446.00|74.50|0|0",
        "292|252.00|487.94|0.00|10|0|3|252.00|464.44|0.00|0|8D|6456|2|252.00|448.00|77.00|0|0",
        "293|252.00|487.94|0.00|10|0|3|252.00|464.44|0.00|0|8D|6456|2|252.00|450.00|79.00|0|0",
        "294|252.00|487.94|0.00|10|0|3|252.00|464.44|0.00|0|8D|6456|2|252.00|452.00|80.50|0|0",
        "295|252.00|487.94|0.00|10|0|3|252.00|464.44|0.00|0|8D|6456|2|252.00|454.00|81.50|0|0",
        "296|252.00|487.94|0.00|10|0|3|252.00|464.44|0.00|0|8D|6456|2|252.00|456.00|82.00|0|0",
        "297|252.00|487.94|0.00|10|0|3|252.00|464.44|0.00|0|8D|6456|2|252.00|458.00|82.00|0|0",
        "298|252.00|487.94|0.00|10|0|4|252.00|464.44|0.00|0|8D|6456|2|252.00|460.00|81.50|0|0",
        "299|252.00|487.94|0.00|10|0|0|0.00|0.00|0.00|0|8D|6456|2|252.00|462.00|80.50|0|0",
        "300|252.00|487.94|0.00|10|0|0|0.00|0.00|0.00|0|8D|6456|2|252.00|464.00|79.00|0|0",
        "301|252.00|487.94|0.00|10|0|0|0.00|0.00|0.00|0|8D|6456|2|252.00|466.00|77.00|0|0",
        "302|252.00|487.94|0.00|10|0|0|0.00|0.00|0.00|0|8D|6456|2|252.00|468.00|74.50|0|0",
        "303|252.00|487.94|0.00|10|0|0|0.00|0.00|0.00|0|8D|6456|2|252.00|470.00|71.50|0|0",
        "304|252.00|487.94|0.00|10|0|0|0.00|0.00|0.00|0|8D|6456|2|252.00|472.00|68.00|0|0",
        "305|252.00|487.94|0.00|10|0|0|0.00|0.00|0.00|0|8D|6456|2|252.00|474.00|64.00|0|0",
        "306|252.00|487.94|0.00|10|0|0|0.00|0.00|0.00|0|8D|6456|2|252.00|476.00|59.50|0|0",
        "307|252.00|487.94|0.00|10|0|0|0.00|0.00|0.00|0|8D|6456|2|252.00|478.00|54.50|0|0",
        "308|252.00|487.94|0.00|10|0|0|0.00|0.00|0.00|0|8D|6456|2|252.00|480.00|49.00|0|0",
        "309|252.00|487.94|0.00|10|0|0|0.00|0.00|0.00|0|8D|6456|2|252.00|482.00|43.00|0|0",
        "310|252.00|487.94|0.00|10|0|0|0.00|0.00|0.00|0|8D|6456|2|252.00|484.00|36.50|0|0",
        "311|252.00|487.94|0.00|10|0|0|0.00|0.00|0.00|0|8D|6456|2|252.00|486.00|29.50|0|0",
        "312|252.00|487.94|0.00|10|5|0|0.00|0.00|0.00|0|8D|6456|2|252.00|488.00|22.00|0|0",
    ];

    // R3b: dep_wb_east_156.tsv, K = 245, vu = 270, one row per tick listed (the line of a key is t + 2).
    private static readonly string[] R3bRows =
    [
        "1|157.22|440.00|0.00|10|0|0|0.00|0.00|0.00|0|.|0|0|-|-|-|-|0",
        "2|159.66|440.00|0.00|10|0|0|0.00|0.00|0.00|0|.|6413|0|-|-|-|-|0",
        "3|162.09|440.00|0.00|10|0|0|0.00|0.00|0.00|0|2B,62,95,4B|6413|0|-|-|-|-|0",
        "4|162.09|440.00|0.00|10|0|2|162.09|440.00|0.00|0|2B,62,95,4B|6413|0|-|-|-|-|0",
        "73|153.56|440.00|0.00|10|0|2|197.34|440.00|0.00|0|2B,62,95,4B|6413|0|-|-|-|-|0",
        "245|88.97|440.00|0.00|10|0|3|197.34|440.00|0.00|0|2B,62,95,4B|6413|0|-|-|-|-|0",
        "269|88.97|440.00|0.00|10|0|3|197.34|440.00|0.00|0|2B,62,95,4B|6413|0|-|-|-|-|0",
        "270|88.97|440.00|0.00|10|0|3|197.34|440.00|0.00|1|2B,62,95,4B,8E|6434|0|-|-|-|-|1",
        "271|88.97|440.00|0.00|10|0|3|197.34|440.00|0.00|1|.|6434|0|-|-|-|-|1",
        "272|88.97|440.00|0.00|10|0|3|197.34|440.00|0.00|1|.|6434|0|-|-|-|-|1",
        "273|88.97|440.00|0.00|10|0|3|197.34|440.00|0.00|1|.|6434|0|-|-|-|-|1",
        "274|88.97|440.00|0.00|10|0|3|197.34|440.00|0.00|1|.|6434|0|-|-|-|-|1",
        "275|88.97|440.00|0.00|10|0|3|197.34|440.00|0.00|1|.|6434|0|-|-|-|-|1",
        "276|88.97|440.00|0.00|10|0|3|197.34|440.00|0.00|1|.|6434|0|-|-|-|-|1",
        "277|88.97|440.00|0.00|10|0|3|197.34|440.00|0.00|1|.|6434|0|-|-|-|-|1",
        "278|88.97|440.00|0.00|10|0|3|197.34|440.00|0.00|1|.|6434|0|-|-|-|-|1",
        "279|88.97|440.00|0.00|10|0|3|197.34|440.00|0.00|1|.|6434|0|-|-|-|-|1",
        "280|88.97|440.00|0.00|10|0|3|197.34|440.00|0.00|1|.|6434|0|-|-|-|-|1",
        "281|88.97|440.00|0.00|10|0|3|197.34|440.00|0.00|1|.|6434|0|-|-|-|-|1",
        "282|88.97|440.00|0.00|10|0|3|197.34|440.00|0.00|1|.|6434|0|-|-|-|-|1",
        "283|88.97|440.00|0.00|10|0|3|197.34|440.00|0.00|1|.|6434|0|-|-|-|-|1",
        "284|88.97|440.00|0.00|10|0|3|197.34|440.00|0.00|1|.|6434|0|-|-|-|-|1",
        "285|88.97|440.00|0.00|10|0|3|197.34|440.00|0.00|1|.|6434|0|-|-|-|-|1",
        "286|88.97|440.00|0.00|10|0|3|197.34|440.00|0.00|1|.|6434|0|-|-|-|-|1",
        "287|88.97|440.00|0.00|10|0|3|197.34|440.00|0.00|1|.|6434|0|-|-|-|-|1",
        "288|88.97|440.00|0.00|10|0|3|197.34|440.00|0.00|1|.|6434|0|-|-|-|-|1",
        "289|88.97|440.00|0.00|10|0|3|197.34|440.00|0.00|1|.|6434|0|-|-|-|-|1",
        "290|88.97|440.00|0.00|10|0|3|197.34|440.00|0.00|1|.|6434|0|-|-|-|-|1",
        "291|88.97|440.00|0.00|10|0|3|197.34|440.00|0.00|1|.|6434|0|-|-|-|-|1",
        "292|88.97|440.00|0.00|10|0|3|197.34|440.00|0.00|1|.|6434|0|-|-|-|-|1",
        "293|88.97|440.00|0.00|10|0|3|197.34|440.00|0.00|1|.|6434|0|-|-|-|-|1",
        "294|88.97|440.00|0.00|10|0|3|197.34|440.00|0.00|1|.|6434|0|-|-|-|-|1",
        "295|88.97|440.00|0.00|10|0|3|197.34|440.00|0.00|1|8F,8B|6447|1|252.00|440.00|64.00|x|0",
        "296|88.97|440.00|0.00|10|0|3|197.34|440.00|0.00|1|5B,5E|6456|2|249.00|440.00|68.00|0|0",
        "297|88.97|440.00|0.00|10|0|3|197.34|440.00|0.00|0|8D|6456|2|246.00|440.00|71.50|0|0",
        "298|88.97|440.00|0.00|10|0|4|197.34|440.00|0.00|0|8D|6456|2|243.00|440.00|74.50|0|0",
        "299|88.97|440.00|0.00|10|0|0|0.00|0.00|0.00|0|8D|6456|2|240.00|440.00|77.00|0|0",
        "300|88.97|440.00|0.00|10|0|0|0.00|0.00|0.00|0|8D|6456|2|237.00|440.00|79.00|0|0",
        "301|88.97|440.00|0.00|10|0|0|0.00|0.00|0.00|0|8D|6456|2|234.00|440.00|80.50|0|0",
        "302|88.97|440.00|0.00|10|0|0|0.00|0.00|0.00|0|8D|6456|2|231.00|440.00|81.50|0|0",
        "303|88.97|440.00|0.00|10|0|0|0.00|0.00|0.00|0|8D|6456|2|228.00|440.00|82.00|0|0",
        "304|88.97|440.00|0.00|10|0|0|0.00|0.00|0.00|0|8D|6456|2|225.00|440.00|82.00|0|0",
        "305|88.97|440.00|0.00|10|0|0|0.00|0.00|0.00|0|8D|6456|2|222.00|440.00|81.50|0|0",
        "306|88.97|440.00|0.00|10|0|0|0.00|0.00|0.00|0|8D|6456|2|219.00|440.00|80.50|0|0",
        "307|88.97|440.00|0.00|10|0|0|0.00|0.00|0.00|0|8D|6456|2|216.00|440.00|79.00|0|0",
        "308|88.97|440.00|0.00|10|0|0|0.00|0.00|0.00|0|8D|6456|2|213.00|440.00|77.00|0|0",
        "309|88.97|440.00|0.00|10|0|0|0.00|0.00|0.00|0|8D|6456|2|210.00|440.00|74.50|0|0",
        "310|88.97|440.00|0.00|10|0|0|0.00|0.00|0.00|0|8D|6456|2|207.00|440.00|71.50|0|0",
        "311|88.97|440.00|0.00|10|0|0|0.00|0.00|0.00|0|8D|6456|2|204.00|440.00|68.00|0|0",
        "312|88.97|440.00|0.00|10|0|0|0.00|0.00|0.00|0|8D|6456|2|201.00|440.00|64.00|0|0",
        "313|88.97|440.00|0.00|10|0|0|0.00|0.00|0.00|0|8D|6456|2|198.00|440.00|59.50|0|0",
        "314|88.97|440.00|0.00|10|0|0|0.00|0.00|0.00|0|8D|6456|2|195.00|440.00|54.50|0|0",
        "315|88.97|440.00|0.00|10|0|0|0.00|0.00|0.00|0|8D|6456|2|192.00|440.00|49.00|0|0",
        "316|88.97|440.00|0.00|10|0|0|0.00|0.00|0.00|0|8D|6456|2|189.00|440.00|43.00|0|0",
        "317|88.97|440.00|0.00|10|0|0|0.00|0.00|0.00|0|8D|6456|2|186.00|440.00|36.50|0|0",
        "318|88.97|440.00|0.00|10|0|0|0.00|0.00|0.00|0|8D|6456|2|183.00|440.00|29.50|0|0",
        "319|88.97|440.00|0.00|10|0|0|0.00|0.00|0.00|0|8D|6456|2|180.00|440.00|22.00|0|0",
        "320|88.97|440.00|0.00|10|0|0|0.00|0.00|0.00|0|8D|6456|2|177.00|440.00|14.00|0|0",
        "321|88.97|440.00|0.00|10|0|0|0.00|0.00|0.00|0|8D|6456|2|174.00|440.00|5.50|0|0",
        "322|88.97|440.00|0.00|10|0|0|0.00|0.00|0.00|0|8D|6456|2|171.00|440.00|0.00|1|0",
        "323|88.97|440.00|0.00|10|0|0|0.00|0.00|0.00|1|8D,59|6464|2|171.00|440.00|0.00|1|0",
        "324|88.97|440.00|0.00|10|0|0|0.00|0.00|0.00|1|.|6464|2|171.00|440.00|0.00|1|0",
        "325|88.97|440.00|0.00|10|0|0|0.00|0.00|0.00|1|.|6464|2|171.00|440.00|0.00|1|0",
        "326|90.19|440.00|0.00|10|0|0|0.00|0.00|0.00|1|.|6464|2|171.00|440.00|0.00|1|0",
        "327|92.62|440.00|0.00|10|0|0|0.00|0.00|0.00|1|.|6464|2|171.00|440.00|0.00|1|0",
        "328|95.06|440.00|0.00|10|0|0|0.00|0.00|0.00|1|.|6464|2|171.00|440.00|0.00|1|0",
        "329|97.50|440.00|0.00|10|0|0|0.00|0.00|0.00|1|.|6464|2|171.00|440.00|0.00|1|0",
        "330|99.94|440.00|0.00|10|0|0|0.00|0.00|0.00|1|.|6464|2|171.00|440.00|0.00|1|0",
        "331|102.38|440.00|0.00|10|0|0|0.00|0.00|0.00|1|.|6464|2|171.00|440.00|0.00|1|0",
        "332|104.81|440.00|0.00|10|0|0|0.00|0.00|0.00|1|.|6464|2|171.00|440.00|0.00|1|0",
        "333|107.25|440.00|0.00|10|0|0|0.00|0.00|0.00|1|.|6464|2|171.00|440.00|0.00|1|0",
        "334|109.69|440.00|0.00|10|0|0|0.00|0.00|0.00|1|.|6464|2|171.00|440.00|0.00|1|0",
        "335|112.12|440.00|0.00|10|0|0|0.00|0.00|0.00|1|.|6464|2|171.00|440.00|0.00|1|0",
        "336|114.56|440.00|0.00|10|0|0|0.00|0.00|0.00|1|.|6464|2|171.00|440.00|0.00|1|0",
        "337|117.00|440.00|0.00|10|0|0|0.00|0.00|0.00|1|.|6464|2|171.00|440.00|0.00|1|0",
        "338|119.44|440.00|0.00|10|0|0|0.00|0.00|0.00|1|.|6464|2|171.00|440.00|0.00|1|0",
        "339|121.88|440.00|0.00|10|0|0|0.00|0.00|0.00|1|.|6464|2|171.00|440.00|0.00|1|0",
        "340|124.31|440.00|0.00|10|0|0|0.00|0.00|0.00|1|.|6464|2|171.00|440.00|0.00|1|0",
        "341|126.75|440.00|0.00|10|0|0|0.00|0.00|0.00|1|.|6464|2|171.00|440.00|0.00|1|0",
        "342|129.19|440.00|0.00|10|0|0|0.00|0.00|0.00|1|.|6464|2|171.00|440.00|0.00|1|0",
        "343|131.62|440.00|0.00|10|0|0|0.00|0.00|0.00|1|.|6464|2|171.00|440.00|0.00|1|0",
        "344|134.06|440.00|0.00|10|0|0|0.00|0.00|0.00|1|.|6464|2|171.00|440.00|0.00|1|0",
        "345|136.50|440.00|0.00|10|0|0|0.00|0.00|0.00|1|.|6464|2|171.00|440.00|0.00|1|0",
        "346|138.94|440.00|0.00|10|0|0|0.00|0.00|0.00|1|.|6464|2|171.00|440.00|0.00|1|0",
        "347|141.38|440.00|0.00|10|0|0|0.00|0.00|0.00|1|.|6464|2|171.00|440.00|0.00|1|0",
        "348|143.81|440.00|0.00|10|0|0|0.00|0.00|0.00|1|.|6464|2|171.00|440.00|0.00|1|0",
        "349|146.25|440.00|0.00|10|0|0|0.00|0.00|0.00|1|.|6464|2|171.00|440.00|0.00|1|0",
        "350|148.69|440.00|0.00|10|0|0|0.00|0.00|0.00|1|.|6464|2|171.00|440.00|0.00|1|0",
        "351|151.12|440.00|0.00|10|0|0|0.00|0.00|0.00|1|.|6464|2|171.00|440.00|0.00|1|0",
        "352|153.56|440.00|0.00|10|0|0|0.00|0.00|0.00|1|.|6464|2|171.00|440.00|0.00|1|0",
        "353|156.00|440.00|0.00|10|0|0|0.00|0.00|0.00|1|.|6464|2|171.00|440.00|0.00|1|0",
        "354|158.44|440.00|0.00|10|5|0|0.00|0.00|0.00|1|.|6464|2|171.00|440.00|0.00|1|0",
    ];

    // R4b: dep_east_150.tsv, K = 245, one row per tick listed (the line of a key is t + 2).
    private static readonly string[] R4bRows =
    [
        "1|151.22|440.00|0.00|10|0|0|0.00|0.00|0.00|0|.|0|0|-|-|-|-|0",
        "2|153.66|440.00|0.00|10|0|0|0.00|0.00|0.00|0|.|6413|0|-|-|-|-|0",
        "3|156.09|440.00|0.00|10|0|0|0.00|0.00|0.00|0|2B,62,95,4B|6413|0|-|-|-|-|0",
        "4|156.09|440.00|0.00|10|0|2|156.09|440.00|0.00|0|2B,62,95,4B|6413|0|-|-|-|-|0",
        "50|156.09|440.00|0.00|10|0|2|157.59|440.00|36.00|0|2B,62,95,4B|6413|0|-|-|-|-|0",
        "73|156.09|440.00|0.00|10|0|2|191.34|440.00|0.00|0|2B,62,95,4B|6413|0|-|-|-|-|0",
        "245|156.09|440.00|0.00|10|0|3|191.34|440.00|0.00|0|2B,62,95,4B|6413|0|-|-|-|-|0",
        "294|156.09|440.00|0.00|10|0|3|191.34|440.00|0.00|0|2B,62,95,4B|6413|0|-|-|-|-|0",
        "295|156.09|440.00|0.00|10|0|3|191.34|440.00|0.00|0|2B,62,95,4B|6413|0|-|-|-|-|0",
        "296|156.09|440.00|0.00|10|0|3|191.34|440.00|0.00|0|2B,62,95,4B|6413|0|-|-|-|-|0",
        "297|156.09|440.00|0.00|10|0|3|191.34|440.00|0.00|0|2B,62,95,4B|6413|0|-|-|-|-|0",
        "298|156.09|440.00|0.00|10|0|4|191.34|440.00|0.00|0|2B,62,95,4B|6413|0|-|-|-|-|0",
        "299|156.09|440.00|0.00|10|0|0|0.00|0.00|0.00|0|2B,62,95,4B|6413|0|-|-|-|-|0",
        "300|156.09|440.00|0.00|10|0|0|0.00|0.00|0.00|0|2B,62,95,4B|6413|0|-|-|-|-|0",
        "301|156.09|440.00|0.00|10|0|0|0.00|0.00|0.00|0|2B,62,95,4B|6413|0|-|-|-|-|0",
        "302|156.09|440.00|0.00|10|0|0|0.00|0.00|0.00|0|2B,62,95,4B|6413|0|-|-|-|-|0",
        "395|156.09|440.00|0.00|10|0|0|0.00|0.00|0.00|0|2B,62,95,4B|6413|0|-|-|-|-|0",
    ];

    // R4c: dep_reb_198.tsv, K = 245, one row per tick listed (the line of a key is t + 2).
    private static readonly string[] R4cRows =
    [
        "1|199.22|440.00|0.00|10|0|0|0.00|0.00|0.00|0|.|0|0|-|-|-|-|0",
        "2|201.66|440.00|0.00|10|0|0|0.00|0.00|0.00|0|.|6413|0|-|-|-|-|0",
        "3|204.09|440.00|0.00|10|0|0|0.00|0.00|0.00|0|2B,62,95,4B|6413|0|-|-|-|-|0",
        "4|204.09|440.00|0.00|10|0|2|204.09|440.00|0.00|0|2B,62,95,4B|6413|0|-|-|-|-|0",
        "50|204.09|440.00|0.00|10|0|2|205.00|440.00|36.00|0|2B,62,95,4B|6413|0|-|-|-|-|0",
        "76|204.09|440.00|0.00|10|0|2|168.25|440.00|0.00|0|2B,62,95,4B|6413|0|-|-|-|-|0",
        "245|204.09|440.00|0.00|10|0|3|168.25|440.00|0.00|0|2B,62,95,4B|6413|0|-|-|-|-|0",
        "395|204.09|440.00|0.00|10|0|0|0.00|0.00|0.00|0|2B,62,95,4B|6413|0|-|-|-|-|0",
    ];

    // R5: reload_nopick_reload_phase2.tsv, K = 245, vu = 270, one row per tick listed (the line of a key is t + 2).
    private static readonly string[] R5Rows =
    [
        "1|157.22|440.00|0.00|10|0|0|0.00|0.00|0.00|0|.|0|0|-|-|-|-|0",
        "2|159.66|440.00|0.00|10|0|0|0.00|0.00|0.00|0|.|6413|0|-|-|-|-|0",
        "3|162.09|440.00|0.00|10|0|0|0.00|0.00|0.00|0|2B,62,95,4B|6413|0|-|-|-|-|0",
        "4|162.09|440.00|0.00|10|0|2|162.09|440.00|0.00|0|2B,62,95,4B|6413|0|-|-|-|-|0",
        "73|153.56|440.00|0.00|10|0|2|197.34|440.00|0.00|0|2B,62,95,4B|6413|0|-|-|-|-|0",
        "245|88.97|440.00|0.00|10|0|3|197.34|440.00|0.00|0|2B,62,95,4B|6413|0|-|-|-|-|0",
        "269|88.97|440.00|0.00|10|0|3|197.34|440.00|0.00|0|2B,62,95,4B|6413|0|-|-|-|-|0",
        "270|88.97|440.00|0.00|10|0|3|197.34|440.00|0.00|1|2B,62,95,4B,8E|6434|0|-|-|-|-|1",
        "271|88.97|440.00|0.00|10|0|3|197.34|440.00|0.00|1|.|6434|0|-|-|-|-|1",
        "272|88.97|440.00|0.00|10|0|3|197.34|440.00|0.00|1|.|6434|0|-|-|-|-|1",
        "273|88.97|440.00|0.00|10|0|3|197.34|440.00|0.00|1|.|6434|0|-|-|-|-|1",
        "274|88.97|440.00|0.00|10|0|3|197.34|440.00|0.00|1|.|6434|0|-|-|-|-|1",
        "275|88.97|440.00|0.00|10|0|3|197.34|440.00|0.00|1|.|6434|0|-|-|-|-|1",
        "276|88.97|440.00|0.00|10|0|3|197.34|440.00|0.00|1|.|6434|0|-|-|-|-|1",
        "277|88.97|440.00|0.00|10|0|3|197.34|440.00|0.00|1|.|6434|0|-|-|-|-|1",
        "278|88.97|440.00|0.00|10|0|3|197.34|440.00|0.00|1|.|6434|0|-|-|-|-|1",
        "279|88.97|440.00|0.00|10|0|3|197.34|440.00|0.00|1|.|6434|0|-|-|-|-|1",
        "280|88.97|440.00|0.00|10|0|3|197.34|440.00|0.00|1|.|6434|0|-|-|-|-|1",
        "281|88.97|440.00|0.00|10|0|3|197.34|440.00|0.00|1|.|6434|0|-|-|-|-|1",
        "282|88.97|440.00|0.00|10|0|3|197.34|440.00|0.00|1|.|6434|0|-|-|-|-|1",
        "283|88.97|440.00|0.00|10|0|3|197.34|440.00|0.00|1|.|6434|0|-|-|-|-|1",
        "284|88.97|440.00|0.00|10|0|3|197.34|440.00|0.00|1|.|6434|0|-|-|-|-|1",
        "285|88.97|440.00|0.00|10|0|3|197.34|440.00|0.00|1|.|6434|0|-|-|-|-|1",
        "286|88.97|440.00|0.00|10|0|3|197.34|440.00|0.00|1|.|6434|0|-|-|-|-|1",
        "287|88.97|440.00|0.00|10|0|3|197.34|440.00|0.00|1|.|6434|0|-|-|-|-|1",
        "288|88.97|440.00|0.00|10|0|3|197.34|440.00|0.00|1|.|6434|0|-|-|-|-|1",
        "289|88.97|440.00|0.00|10|0|3|197.34|440.00|0.00|1|.|6434|0|-|-|-|-|1",
        "290|88.97|440.00|0.00|10|0|3|197.34|440.00|0.00|1|.|6434|0|-|-|-|-|1",
        "291|88.97|440.00|0.00|10|0|3|197.34|440.00|0.00|1|.|6434|0|-|-|-|-|1",
        "292|88.97|440.00|0.00|10|0|3|197.34|440.00|0.00|1|.|6434|0|-|-|-|-|1",
        "293|88.97|440.00|0.00|10|0|3|197.34|440.00|0.00|1|.|6434|0|-|-|-|-|1",
        "294|88.97|440.00|0.00|10|0|3|197.34|440.00|0.00|1|.|6434|0|-|-|-|-|1",
        "295|88.97|440.00|0.00|10|0|3|197.34|440.00|0.00|1|8F,8B|6447|1|252.00|440.00|64.00|x|0",
        "296|88.97|440.00|0.00|10|0|3|197.34|440.00|0.00|1|5B,5E|6456|2|249.00|440.00|68.00|0|0",
        "297|88.97|440.00|0.00|10|0|3|197.34|440.00|0.00|0|8D|6456|2|246.00|440.00|71.50|0|0",
        "298|88.97|440.00|0.00|10|0|4|197.34|440.00|0.00|0|8D|6456|2|243.00|440.00|74.50|0|0",
        "299|88.97|440.00|0.00|10|0|0|0.00|0.00|0.00|0|8D|6456|2|240.00|440.00|77.00|0|0",
        "300|88.97|440.00|0.00|10|0|0|0.00|0.00|0.00|0|8D|6456|2|237.00|440.00|79.00|0|0",
        "301|88.97|440.00|0.00|10|0|0|0.00|0.00|0.00|0|8D|6456|2|234.00|440.00|80.50|0|0",
        "302|88.97|440.00|0.00|10|0|0|0.00|0.00|0.00|0|8D|6456|2|231.00|440.00|81.50|0|0",
        "303|88.97|440.00|0.00|10|0|0|0.00|0.00|0.00|0|8D|6456|2|228.00|440.00|82.00|0|0",
        "304|88.97|440.00|0.00|10|0|0|0.00|0.00|0.00|0|8D|6456|2|225.00|440.00|82.00|0|0",
        "305|88.97|440.00|0.00|10|0|0|0.00|0.00|0.00|0|8D|6456|2|222.00|440.00|81.50|0|0",
        "306|88.97|440.00|0.00|10|0|0|0.00|0.00|0.00|0|8D|6456|2|219.00|440.00|80.50|0|0",
        "307|88.97|440.00|0.00|10|0|0|0.00|0.00|0.00|0|8D|6456|2|216.00|440.00|79.00|0|0",
        "308|88.97|440.00|0.00|10|0|0|0.00|0.00|0.00|0|8D|6456|2|213.00|440.00|77.00|0|0",
        "309|88.97|440.00|0.00|10|0|0|0.00|0.00|0.00|0|8D|6456|2|210.00|440.00|74.50|0|0",
        "310|88.97|440.00|0.00|10|0|0|0.00|0.00|0.00|0|8D|6456|2|207.00|440.00|71.50|0|0",
        "311|88.97|440.00|0.00|10|0|0|0.00|0.00|0.00|0|8D|6456|2|204.00|440.00|68.00|0|0",
        "312|88.97|440.00|0.00|10|0|0|0.00|0.00|0.00|0|8D|6456|2|201.00|440.00|64.00|0|0",
        "313|88.97|440.00|0.00|10|0|0|0.00|0.00|0.00|0|8D|6456|2|198.00|440.00|59.50|0|0",
        "314|88.97|440.00|0.00|10|0|0|0.00|0.00|0.00|0|8D|6456|2|195.00|440.00|54.50|0|0",
        "315|88.97|440.00|0.00|10|0|0|0.00|0.00|0.00|0|8D|6456|2|192.00|440.00|49.00|0|0",
        "316|88.97|440.00|0.00|10|0|0|0.00|0.00|0.00|0|8D|6456|2|189.00|440.00|43.00|0|0",
        "317|88.97|440.00|0.00|10|0|0|0.00|0.00|0.00|0|8D|6456|2|186.00|440.00|36.50|0|0",
        "318|88.97|440.00|0.00|10|0|0|0.00|0.00|0.00|0|8D|6456|2|183.00|440.00|29.50|0|0",
        "319|88.97|440.00|0.00|10|0|0|0.00|0.00|0.00|0|8D|6456|2|180.00|440.00|22.00|0|0",
        "320|88.97|440.00|0.00|10|0|0|0.00|0.00|0.00|0|8D|6456|2|177.00|440.00|14.00|0|0",
        "321|88.97|440.00|0.00|10|0|0|0.00|0.00|0.00|0|8D|6456|2|174.00|440.00|5.50|0|0",
        "322|88.97|440.00|0.00|10|0|0|0.00|0.00|0.00|0|8D|6456|2|171.00|440.00|0.00|1|0",
        "323|88.97|440.00|0.00|10|0|0|0.00|0.00|0.00|1|8D,59|6464|2|171.00|440.00|0.00|1|0",
        "324|88.97|440.00|0.00|10|0|0|0.00|0.00|0.00|1|.|6464|2|171.00|440.00|0.00|1|0",
        "325|90.19|440.00|0.00|10|0|0|0.00|0.00|0.00|1|.|6464|2|171.00|440.00|0.00|1|0",
        "326|92.62|440.00|0.00|10|0|0|0.00|0.00|0.00|1|.|6464|2|171.00|440.00|0.00|1|0",
        "327|95.06|440.00|0.00|10|0|0|0.00|0.00|0.00|1|.|6464|2|171.00|440.00|0.00|1|0",
        "328|97.50|440.00|0.00|10|0|0|0.00|0.00|0.00|1|.|6464|2|171.00|440.00|0.00|1|0",
        "329|99.94|440.00|0.00|10|0|0|0.00|0.00|0.00|1|.|6464|2|171.00|440.00|0.00|1|0",
        "330|102.38|440.00|0.00|10|0|0|0.00|0.00|0.00|1|.|6464|2|171.00|440.00|0.00|1|0",
        "331|104.81|440.00|0.00|10|0|0|0.00|0.00|0.00|1|.|6464|2|171.00|440.00|0.00|1|0",
        "332|107.25|440.00|0.00|10|0|0|0.00|0.00|0.00|1|.|6464|2|171.00|440.00|0.00|1|0",
        "333|109.69|440.00|0.00|10|0|0|0.00|0.00|0.00|1|.|6464|2|171.00|440.00|0.00|1|0",
        "334|112.12|440.00|0.00|10|0|0|0.00|0.00|0.00|1|.|6464|2|171.00|440.00|0.00|1|0",
        "335|114.56|440.00|0.00|10|0|0|0.00|0.00|0.00|1|.|6464|2|171.00|440.00|0.00|1|0",
        "336|117.00|440.00|0.00|10|0|0|0.00|0.00|0.00|1|.|6464|2|171.00|440.00|0.00|1|0",
        "337|119.44|440.00|0.00|10|0|0|0.00|0.00|0.00|1|.|6464|2|171.00|440.00|0.00|1|0",
        "338|121.88|440.00|0.00|10|0|0|0.00|0.00|0.00|1|.|6464|2|171.00|440.00|0.00|1|0",
        "339|124.31|440.00|0.00|10|0|0|0.00|0.00|0.00|1|.|6464|2|171.00|440.00|0.00|1|0",
        "340|126.75|440.00|0.00|10|0|0|0.00|0.00|0.00|1|.|6464|2|171.00|440.00|0.00|1|0",
        "341|129.19|440.00|0.00|10|0|0|0.00|0.00|0.00|1|.|6464|2|171.00|440.00|0.00|1|0",
        "342|131.62|440.00|0.00|10|0|0|0.00|0.00|0.00|1|.|6464|2|171.00|440.00|0.00|1|0",
        "343|134.06|440.00|0.00|10|0|0|0.00|0.00|0.00|1|.|6464|2|171.00|440.00|0.00|1|0",
        "344|136.50|440.00|0.00|10|0|0|0.00|0.00|0.00|1|.|6464|2|171.00|440.00|0.00|1|0",
        "345|138.94|440.00|0.00|10|0|0|0.00|0.00|0.00|1|.|6464|2|171.00|440.00|0.00|1|0",
        "346|141.38|440.00|0.00|10|0|0|0.00|0.00|0.00|1|.|6464|2|171.00|440.00|0.00|1|0",
        "347|143.81|440.00|0.00|10|0|0|0.00|0.00|0.00|1|.|6464|2|171.00|440.00|0.00|1|0",
        "348|146.25|440.00|0.00|10|0|0|0.00|0.00|0.00|1|.|6464|2|171.00|440.00|0.00|1|0",
        "349|148.69|440.00|0.00|10|0|0|0.00|0.00|0.00|1|.|6464|2|171.00|440.00|0.00|1|0",
        "350|151.12|440.00|0.00|10|0|0|0.00|0.00|0.00|1|.|6464|2|171.00|440.00|0.00|1|0",
        "351|153.56|440.00|0.00|10|0|0|0.00|0.00|0.00|1|.|6464|2|171.00|440.00|0.00|1|0",
        "352|156.00|440.00|0.00|10|0|0|0.00|0.00|0.00|1|.|6464|2|171.00|440.00|0.00|1|0",
        "353|158.44|440.00|0.00|10|5|0|0.00|0.00|0.00|1|.|6464|2|171.00|440.00|0.00|1|0",
    ];

    // H1: dep_east_176.tsv, K = 245, vu = 266, one row per tick listed (the line of a key is t + 2).
    private static readonly string[] H1Rows =
    [
        "1|177.22|440.00|0.00|10|0|0|0.00|0.00|0.00|0|.|0|0|-|-|-|-|0",
        "2|179.66|440.00|0.00|10|0|0|0.00|0.00|0.00|0|.|6413|0|-|-|-|-|0",
        "3|182.09|440.00|0.00|10|0|0|0.00|0.00|0.00|0|2B,62,95,4B|6413|0|-|-|-|-|0",
        "4|182.09|440.00|0.00|10|0|2|182.09|440.00|0.00|0|2B,62,95,4B|6413|0|-|-|-|-|0",
        "50|182.09|440.00|0.00|10|0|2|183.59|440.00|36.00|0|2B,62,95,4B|6413|0|-|-|-|-|0",
        "72|182.09|440.00|0.00|10|0|2|205.00|440.00|0.00|0|2B,62,95,4B|6413|0|-|-|-|-|0",
        "245|182.09|440.00|0.00|10|0|3|205.00|440.00|0.00|0|2B,62,95,4B|6413|0|-|-|-|-|0",
        "265|182.09|440.00|0.00|10|0|3|205.00|440.00|0.00|0|2B,62,95,4B|6413|0|-|-|-|-|0",
        "266|179.09|440.00|0.00|5|0|3|205.00|440.00|0.00|1|2B,62,95,4B,8E|6434|0|-|-|-|-|1",
        "267|176.09|440.00|0.00|5|0|3|205.00|440.00|0.00|1|.|6434|0|-|-|-|-|1",
        "268|173.09|440.00|0.00|5|0|3|205.00|440.00|0.00|1|.|6434|0|-|-|-|-|1",
        "269|170.09|440.00|0.00|5|0|3|205.00|440.00|0.00|1|.|6434|0|-|-|-|-|1",
        "270|167.28|440.00|0.00|5|0|3|205.00|440.00|0.00|1|.|6434|0|-|-|-|-|1",
        "271|164.66|440.00|0.00|5|0|3|205.00|440.00|0.00|1|.|6434|0|-|-|-|-|1",
        "272|162.22|440.00|0.00|5|0|3|205.00|440.00|0.00|1|.|6434|0|-|-|-|-|1",
        "273|159.97|440.00|0.00|5|0|3|205.00|440.00|0.00|1|.|6434|0|-|-|-|-|1",
        "274|157.91|440.00|0.00|5|0|3|205.00|440.00|0.00|1|.|6434|0|-|-|-|-|1",
        "275|156.03|440.00|0.00|5|0|3|205.00|440.00|0.00|1|.|6434|0|-|-|-|-|1",
        "276|154.34|440.00|0.00|5|0|3|205.00|440.00|0.00|1|.|6434|0|-|-|-|-|1",
        "277|152.84|440.00|0.00|5|0|3|205.00|440.00|0.00|1|.|6434|0|-|-|-|-|1",
        "278|151.53|440.00|0.00|5|0|3|205.00|440.00|0.00|1|.|6434|0|-|-|-|-|1",
        "279|150.41|440.00|0.00|5|0|3|205.00|440.00|0.00|1|.|6434|0|-|-|-|-|1",
        "280|149.47|440.00|0.00|5|0|3|205.00|440.00|0.00|1|.|6434|0|-|-|-|-|1",
        "281|149.00|440.00|0.00|5|0|3|205.00|440.00|0.00|1|.|6434|0|-|-|-|-|1",
        "282|149.00|440.00|0.00|5|0|3|205.00|440.00|0.00|1|.|6434|0|-|-|-|-|1",
        "283|149.00|440.00|0.00|5|0|3|205.00|440.00|0.00|1|.|6434|0|-|-|-|-|1",
        "284|149.00|440.00|0.00|5|0|3|205.00|440.00|0.00|1|.|6434|0|-|-|-|-|1",
        "285|149.00|440.00|0.00|5|0|3|205.00|440.00|0.00|1|.|6434|0|-|-|-|-|1",
        "286|149.00|440.00|0.00|5|0|3|205.00|440.00|0.00|1|.|6434|0|-|-|-|-|1",
        "287|149.00|440.00|0.00|5|0|3|205.00|440.00|0.00|1|.|6434|0|-|-|-|-|1",
        "288|149.00|440.00|0.00|5|0|3|205.00|440.00|0.00|1|.|6434|0|-|-|-|-|1",
        "289|149.00|440.00|0.00|5|0|3|205.00|440.00|0.00|1|.|6434|0|-|-|-|-|1",
        "290|149.00|440.00|0.00|5|0|3|205.00|440.00|0.00|1|.|6434|0|-|-|-|-|1",
        "291|149.00|440.00|0.00|5|0|3|205.00|440.00|0.00|1|8F,8B|6447|1|252.00|440.00|64.00|x|0",
        "292|149.00|440.00|0.00|5|0|3|205.00|440.00|0.00|1|5B,5E|6456|2|249.00|440.00|68.00|0|0",
        "293|149.00|440.00|0.00|5|0|3|205.00|440.00|0.00|0|8D|6456|2|246.00|440.00|71.50|0|0",
        "294|149.00|440.00|0.00|5|0|3|205.00|440.00|0.00|0|8D|6456|2|243.00|440.00|74.50|0|0",
        "295|149.00|440.00|0.00|5|0|3|205.00|440.00|0.00|0|8D|6456|2|240.00|440.00|77.00|0|0",
        "296|149.00|440.00|0.00|5|0|3|205.00|440.00|0.00|0|8D|6456|2|237.00|440.00|79.00|0|0",
        "297|149.00|440.00|0.00|5|0|3|205.00|440.00|0.00|0|8D|6456|2|234.00|440.00|80.50|0|0",
        "298|149.00|440.00|0.00|5|0|4|205.00|440.00|0.00|0|8D|6456|2|231.00|440.00|81.50|0|0",
        "299|149.00|440.00|0.00|5|0|0|0.00|0.00|0.00|0|8D|6456|2|228.00|440.00|82.00|0|0",
        "300|149.00|440.00|0.00|5|0|0|0.00|0.00|0.00|0|8D|6456|2|225.00|440.00|82.00|0|0",
        "301|149.00|440.00|0.00|5|0|0|0.00|0.00|0.00|0|8D|6456|2|222.00|440.00|81.50|0|0",
        "302|149.00|440.00|0.00|5|0|0|0.00|0.00|0.00|0|8D|6456|2|219.00|440.00|80.50|0|0",
        "303|149.00|440.00|0.00|5|0|0|0.00|0.00|0.00|0|8D|6456|2|216.00|440.00|79.00|0|0",
        "304|149.00|440.00|0.00|5|0|0|0.00|0.00|0.00|0|8D|6456|2|213.00|440.00|77.00|0|0",
        "305|149.00|440.00|0.00|5|0|0|0.00|0.00|0.00|0|8D|6456|2|210.00|440.00|74.50|0|0",
        "306|149.00|440.00|0.00|5|0|0|0.00|0.00|0.00|0|8D|6456|2|207.00|440.00|71.50|0|0",
        "307|149.00|440.00|0.00|5|0|0|0.00|0.00|0.00|0|8D|6456|2|204.00|440.00|68.00|0|0",
        "308|149.00|440.00|0.00|5|0|0|0.00|0.00|0.00|0|8D|6456|2|201.00|440.00|64.00|0|0",
        "309|149.00|440.00|0.00|5|0|0|0.00|0.00|0.00|0|8D|6456|2|198.00|440.00|59.50|0|0",
        "310|149.00|440.00|0.00|5|0|0|0.00|0.00|0.00|0|8D|6456|2|195.00|440.00|54.50|0|0",
        "311|149.00|440.00|0.00|5|0|0|0.00|0.00|0.00|0|8D|6456|2|192.00|440.00|49.00|0|0",
        "312|149.00|440.00|0.00|5|0|0|0.00|0.00|0.00|0|8D|6456|2|189.00|440.00|43.00|0|0",
        "313|149.00|440.00|0.00|5|0|0|0.00|0.00|0.00|0|8D|6456|2|186.00|440.00|36.50|0|0",
        "314|149.00|440.00|0.00|5|0|0|0.00|0.00|0.00|0|8D|6456|2|183.00|440.00|29.50|0|0",
        "315|149.00|440.00|0.00|5|0|0|0.00|0.00|0.00|0|8D|6456|2|180.00|440.00|22.00|0|0",
        "316|149.00|440.00|0.00|5|0|0|0.00|0.00|0.00|0|8D|6456|2|177.00|440.00|14.00|0|0",
        "317|149.00|440.00|0.00|5|0|0|0.00|0.00|0.00|0|8D|6456|2|174.00|440.00|5.50|0|0",
        "318|149.00|440.00|0.00|5|0|0|0.00|0.00|0.00|0|8D|6456|2|171.00|440.00|0.00|1|0",
        "319|149.00|440.00|0.00|5|0|0|0.00|0.00|0.00|1|8D,59|6464|2|171.00|440.00|0.00|1|0",
        "320|149.00|440.00|0.00|5|0|0|0.00|0.00|0.00|1|.|6464|2|171.00|440.00|0.00|1|0",
        "321|149.00|440.00|0.00|5|0|0|0.00|0.00|0.00|1|.|6464|2|171.00|440.00|0.00|1|0",
        "395|149.00|440.00|0.00|5|0|0|0.00|0.00|0.00|1|.|6464|2|171.00|440.00|0.00|1|0",
    ];

    // R1: h3e0b/keys/m10/block_first_ticks.txt lines 3-32 (t, status, z, pc offset, Result, opcodes run).
    private static readonly string[] R1Rows =
    [
        "1|2|160.00|0|0|.",
        "2|2|160.00|6413|0|.",
        "3|2|159.50|6413|0|2B,62,95,4B",
        "4|2|158.50|6413|0|2B,62,95,4B",
        "5|2|157.00|6413|0|2B,62,95,4B",
        "6|2|155.00|6413|0|2B,62,95,4B",
        "7|2|152.50|6413|0|2B,62,95,4B",
        "8|2|149.50|6413|0|2B,62,95,4B",
        "9|2|146.00|6413|0|2B,62,95,4B",
        "10|2|142.00|6413|0|2B,62,95,4B",
        "11|2|137.50|6413|0|2B,62,95,4B",
        "12|2|132.50|6413|0|2B,62,95,4B",
        "13|2|127.00|6413|0|2B,62,95,4B",
        "14|2|121.00|6413|0|2B,62,95,4B",
        "15|2|114.50|6413|0|2B,62,95,4B",
        "16|2|107.50|6413|0|2B,62,95,4B",
        "17|2|100.00|6413|0|2B,62,95,4B",
        "18|2|92.00|6413|0|2B,62,95,4B",
        "19|2|83.50|6413|0|2B,62,95,4B",
        "20|2|74.50|6413|0|2B,62,95,4B",
        "21|2|65.00|6413|0|2B,62,95,4B",
        "22|2|64.00|6413|0|2B,62,95,4B",
        "23|2|64.00|6413|0|2B,62,95,4B",
        "24|2|64.00|6413|0|2B,62,95,4B",
        "25|2|64.00|6413|0|2B,62,95,4B",
        "26|2|64.00|6413|0|2B,62,95,4B",
        "27|2|64.00|6413|0|2B,62,95,4B",
        "28|2|64.00|6413|0|2B,62,95,4B",
        "29|2|64.00|6413|0|2B,62,95,4B",
        "30|2|64.00|6413|0|2B,62,95,4B",
    ];

    // R4a: h3e0b/keys/m10/sword_north_252_480.txt lines 3-26 (t, box_on, attribute, stored box x y z +w +d +h, program Result).
    private static readonly string[] R4aRows =
    [
        "1|no|0|0.00|0.00|0.00|0.00|0.00|0.00|0",
        "2|no|0|0.00|0.00|0.00|0.00|0.00|0.00|0",
        "3|no|0|0.00|0.00|0.00|0.00|0.00|0.00|0",
        "4|yes|129|228.00|455.00|0.00|23.00|19.00|15.00|0",
        "5|yes|129|228.00|455.00|0.00|23.00|19.00|15.00|0",
        "6|yes|129|228.00|455.00|0.00|23.00|19.00|15.00|0",
        "7|yes|129|228.00|455.00|0.00|23.00|19.00|15.00|0",
        "8|yes|129|240.00|444.00|0.00|23.00|19.00|15.00|0",
        "9|yes|129|240.00|444.00|0.00|23.00|19.00|15.00|0",
        "10|yes|129|255.00|446.00|0.00|23.00|15.00|15.00|0",
        "11|yes|129|255.00|446.00|0.00|23.00|15.00|15.00|0",
        "12|yes|129|258.00|450.00|0.00|23.00|15.00|15.00|0",
        "13|yes|129|258.00|450.00|0.00|23.00|15.00|15.00|0",
        "14|yes|129|258.00|450.00|0.00|23.00|15.00|15.00|0",
        "15|yes|129|258.00|461.00|0.00|23.00|15.00|15.00|0",
        "16|yes|129|258.00|461.00|0.00|23.00|15.00|15.00|0",
        "17|yes|129|258.00|461.00|0.00|23.00|15.00|15.00|0",
        "18|yes|129|258.00|461.00|0.00|23.00|15.00|15.00|0",
        "19|yes|129|258.00|461.00|0.00|23.00|15.00|15.00|0",
        "20|yes|129|258.00|461.00|0.00|23.00|15.00|15.00|0",
        "21|yes|129|258.00|461.00|0.00|23.00|15.00|15.00|0",
        "22|yes|129|258.00|461.00|0.00|23.00|15.00|15.00|0",
        "23|yes|129|258.00|461.00|0.00|23.00|15.00|15.00|0",
        "24|yes|129|258.00|461.00|0.00|23.00|15.00|15.00|0",
    ];
}
