#nullable enable
using System;
using System.Collections.Generic;
using System.Globalization;
using System.IO;
using System.Linq;
using System.Text.RegularExpressions;
using Xunit;
using Alundra.Ai.Items;
using Alundra.Entities;
using Alundra.Events;
using Alundra.Hero;
using Alundra.Rendering.Effects;
using Alundra.Session;
using Alundra.Tests.Audio;
using Alundra.Tests.Support;
using Alundra.Transitions;
using Alundra.UI.Inventory;

namespace Alundra.Tests.Ai.Items;

/// <summary>
/// E20.h3c T1, phase A (docs/plan-e20-heros.md section 1.30.4a, the tests of the world (w1) to (w7)): the beans in the hands of the REAL hero, on the bench of the bomb (<see cref="BombHandsRun"/> with the item <c>0x1F</c> and the sprite type 1: the real world of map 14 emptied of its entities, the field of each
/// scenario, the beans given and equipped on the Circle, the Circle pressed by <see cref="ArcRun"/>). The start, the driver and the cancellation of the item are installed by the three seams of <see cref="PlayerManager"/> and (C, 73) and (E, 21) by <see cref="BeansAi.Register"/> on the registry of the run
/// (only when the registry does not hold them yet, so that the phase B, which enrols them in production, does not turn these tests red: they do not prove the enrolment, the tests of production (p1) to (p3) do). Every expected value is the oracle's, typed from its key or read from the file of the key under
/// <c>docs/plan-e20-annexe/</c> (the wording of each test says which): the keys were made by the real code of <c>ALUN_CD.EXE</c> (France) in the MIPS machine and replayed identically twice in the T0 of this slice (<c>docs/plan-e20-annexe/e20-h3c/t0/</c>), with NO tolerance of one tick. The Z of the entities is the
/// DLL's (the binary's minus 1, ADR-0026) where the key prints the binary's. The columns of a key that the DLL has no counterpart for (the slot numbers, the support pointer, the current animation) are left out; the sounds and the effects that belong to the hero (the dust of E20.e2, the sound 11 of his landing) are
/// left out by listing the ones compared. Two keys are not reachable from the hero in the DLL (the exit cell and the death: <see cref="PlayerManager.CancelItemMode"/>'s comment, E18 is not ported): their tests drive the bean's side only (W7b, W7c say how).
/// </summary>
[Collection(MusicPlayerSingletonCollection.Name)]
public sealed class BeansWorldTests : IDisposable
{
    private const uint Circle = BombHandsRun.Circle;
    private const uint Square = BombHandsRun.Square;
    private const uint Cross = BombHandsRun.Cross;
    private const uint Right = BombHandsRun.Right;
    private const uint Left = BombHandsRun.Left;
    private const uint Up = BombHandsRun.Up;
    private const uint Down = BombHandsRun.Down;
    private const uint Start = BombHandsRun.Start;

    private const int Normal = 2;
    private const int Deactivated = 3;
    private const int Dying = 4;

    private const uint BeansItem = 0x1F;
    private const int BeanType = 1;
    private const string KeyPot = "e20-h3/critic/results/beans_pot.txt";
    private const string KeyNoPot = "e20-h3/critic/results/beans_nopot.txt";

    public BeansWorldTests() => Reset();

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

    // -----------------------------------------------------------------------------------------
    // The helpers.
    // -----------------------------------------------------------------------------------------

    /// <summary>A run of the bench with the beans given and equipped (the sprite type 1 followed).</summary>
    private static BombHandsRun Beans(string name, int heroX = 100, int heroY = 100, Func<int, int, CutBench.Cell>? cell = null, uint heroDirection = 24, int[]? extraItems = null, bool nativeHandlers = true)
        => new("h3c-" + name, heroX, heroY, cell, heroDirection, extraItems, givenItem: (int)BeansItem, spriteType: BeanType, nativeHandlers: nativeHandlers);

    /// <summary>The seams and the registry of phase A: the start, the driver and the cancellation of the item <c>0x1F</c>, and (C, 73) and (E, 21) when the registry does not hold them.</summary>
    private sealed class Wiring : IDisposable
    {
        private readonly IDisposable? _registration;

        internal Wiring(BombHandsRun run)
        {
            PlayerManager.ItemStartForTests = (hero, item) => BeansAi.Start(hero);
            PlayerManager.ItemDriverForTests = (hero, item) => BeansAi.Drive(hero);
            PlayerManager.ItemCancelForTests = (hero, item) => BeansAi.Cancel(hero);
            var registry = run.Arc.Runner.NativeSprites;
            if (!registry.TryGet(ScriptHelper.ProgramCTick, BeansAi.TickCode, BeanType, out _))
            {
                _registration = BeansAi.Register(registry);
            }
        }

        public void Dispose()
        {
            _registration?.Dispose();
            PlayerManager.ItemStartForTests = null;
            PlayerManager.ItemDriverForTests = null;
            PlayerManager.ItemCancelForTests = null;
        }
    }

    /// <summary>The differences found against a key, listed whole so that a failure shows every column that moved.</summary>
    private sealed class Diffs
    {
        private readonly List<string> _list = new();

        internal void Eq<T>(string what, T expected, T actual)
        {
            if (!EqualityComparer<T>.Default.Equals(expected, actual))
            {
                _list.Add($"{what}: key {expected}, test {actual}");
            }
        }

        internal void Seq<T>(string what, IEnumerable<T> expected, IEnumerable<T> actual)
        {
            var e = expected.ToList();
            var a = actual.ToList();
            if (!e.SequenceEqual(a))
            {
                _list.Add($"{what}: key [{string.Join(", ", e)}], test [{string.Join(", ", a)}]");
            }
        }

        internal void None() => Assert.True(_list.Count == 0, $"{_list.Count} differences with the key; the first ones:{Environment.NewLine}{string.Join(Environment.NewLine, _list.Take(40))}");
    }

    /// <summary>A position as the scripts of the oracle print it: <c>'%.1f'</c> (Python rounds an exact tie to the even digit); a negative zero reads as zero.</summary>
    private static string P1(double value) => (Math.Round(value, 1, MidpointRounding.ToEven) + 0.0).ToString("F1", CultureInfo.InvariantCulture);

    private static string P2(double value) => (Math.Round(value, 2, MidpointRounding.ToEven) + 0.0).ToString("F2", CultureInfo.InvariantCulture);

    /// <summary>The pad of the scripts of the reading (<c>sc_misc.basic_holds</c>): the hero turns right for the ticks 1 to 3, the Circle at 4, the Square at <paramref name="squareAt"/>.</summary>
    internal static Func<int, uint> Reading(int squareAt = 0, Func<int, uint>? extra = null)
        => t => (t <= 3 ? Right : 0u) | (t == 4 ? Circle : 0u) | (squareAt != 0 && t == squareAt ? Square : 0u) | (extra?.Invoke(t) ?? 0u);

    private static Func<int, int, CutBench.Cell> DeepWaterFrom(int column) => (c, _) => c >= column ? new CutBench.Cell(0, 0, null, 0x08) : default;

    /// <summary>Runs <paramref name="action"/> once, at the head of the pass of the hero of the tick that is starting (the pass <c>movePlayer</c>, after the recycling of the destroyed entities, where the lock of the control acts): what the hero's own branches would do.</summary>
    private static void AtThePassOfTheHero(BombHandsRun run, Action action)
    {
        var previous = run.Arc.Proxy.TickTraceForTests;
        run.Arc.Proxy.TickTraceForTests = pass =>
        {
            previous?.Invoke(pass);
            if (pass == "movePlayer")
            {
                run.Arc.Proxy.TickTraceForTests = previous;
                action();
            }
        };
    }

    private static (string X, string Y, string Z) At(BombHandsRun.BombTick bean) => (P1(bean.X), P1(bean.Y), P1(bean.Z));

    /// <summary>The effects of the identifier <paramref name="id"/> first held at the end of each tick, as (tick, x, y, z).</summary>
    private static List<(int Tick, int X, int Y, int Z)> EffectsOf(BombHandsRun run, int id) => run.Effects.Where(e => e.Id == id).Select(e => (e.Tick, e.X, e.Y, e.Z)).ToList();

    // -----------------------------------------------------------------------------------------
    // (w1) the chronology of the beans started by the Circle and thrown by the Square (the reading: beans_basic.txt)
    // -----------------------------------------------------------------------------------------

    [Fact]
    public void W1_TheCircle_BornsTheBeanInTheHands_TheSquareThrowsIt_ItLandsAt72_IsStatus3At73_BreaksWithTheEffect8At75_AndLeavesItsSlotAt76_TickByTickTheKey()
    {
        using var run = Beans("w1", 200, 200);
        using var wiring = new Wiring(run);
        run.Go(80, Reading(squareAt: 50));
        AssertTheBasicKey(run);
    }

    /// <summary>The whole key of <c>beans_basic.txt</c> (the Circle at the tick 4, the Square at the tick 50, 80 ticks played from the hero at (200, 200) walking right for three ticks) read on a finished run: shared by (w1), which wires the seams and the registry itself, and by (p1) of the phase B, which wires nothing.</summary>
    internal static void AssertTheBasicKey(BombHandsRun run)
    {
        var d = new Diffs();

        // The key's file says what the data says: the bean is at the status 2 on the row of its birth (the tick 4) and the next printed row is the tick 40.
        var keyLines = File.ReadAllLines(AnnexFiles.BombAnnex("e20-h3e/h3e0b/keys/h3c/beans_basic.txt"));
        Assert.Contains("E1(ty1) st=2 ta=0", keyLines.Single(l => l.StartsWith("t004 ", StringComparison.Ordinal)));
        Assert.DoesNotContain(keyLines, l => l.StartsWith("t005 ", StringComparison.Ordinal));

        // t001 H ta=0x1 hp=10 inuse=0x0 x=201.2 (the hero walks right for three ticks)
        d.Eq("t1 hero", (1u, 10, 0u, "201.2", false), (run.Hero[1].State, run.Hero[1].Hp, run.Hero[1].ItemInUse, P1(run.Hero[1].X), run.Hero[1].Carrying));
        d.Eq("t1 beans in the world", 0, run.PresentAt(1).Count);

        // t004 H ta=0x5 c2c=link inuse=0x1f x=206.1 | E1(ty1) st=2 ta=0 c28=link fl=3351424 pos=(206.1,200.0,0.0) | snd 44 (docs/plan-e20-annexe/e20-h3e/h3e0b/keys/h3c/beans_basic.txt:2: the bean is born in the pass of the hero and takes part in the tick of its birth, the slot index being written, D-H3E0B-1)
        var h4 = run.Hero[4];
        d.Eq("t4 hero", (5u, 10, BeansItem, "206.1", true), (h4.State, h4.Hp, h4.ItemInUse, P1(h4.X), h4.Carrying));
        var b4 = run.BombAt(0, 4);
        d.Eq("t4 bean", (Normal, 0u, true, 0x332380u, "206.1", "200.0", "0.0"), (b4.Status, b4.TargetAnimation, b4.Linked, b4.Flags, P1(b4.X), P1(b4.Y), P1(b4.Z)));
        d.Eq("t4 beans in the world", 1, run.PresentAt(4).Count);

        // t005 E1(ty1) st=2 ta=0 c28=link fl=3351424 pos=(206.1,200.0,1.0): the seeded key prints no row at the tick 5 (it prints the changes, and only the Z changes); the row is read from the seeded oracle (docs/plan-e20-annexe/e20-h3e/h3e0b/t1/probe_bean_t5.txt).
        var b5 = run.BombAt(0, 5);
        d.Eq("t5 bean", (Normal, 0u, true, 0x332380u, "206.1", "200.0", "1.0"), (b5.Status, b5.TargetAnimation, b5.Linked, b5.Flags, P1(b5.X), P1(b5.Y), P1(b5.Z)));

        // t040 H ta=0xc c2c=link inuse=0x1f; the beans have no timer: the same until the Square.
        d.Eq("t40 hero", (0xCu, true, BeansItem), (run.Hero[40].State, run.Hero[40].Carrying, run.Hero[40].ItemInUse));
        for (var t = 5; t <= 49; t++)
        {
            var b = run.BombAt(0, t);
            d.Eq($"t{t} bean carried", (Normal, 0u, true, 0x332380u), (b.Status, b.TargetAnimation, b.Linked, b.Flags));
            d.Eq($"t{t} item in use", BeansItem, run.Hero[t].ItemInUse);
        }

        // t050 H ta=0x9 c2c=0 inuse=0x1f | E1 st=2 ta=2 c28=0 fl=3351440 pos=(207.6,200.0,36.0) | snd 26
        var h50 = run.Hero[50];
        d.Eq("t50 hero", (9u, false, BeansItem), (h50.State, h50.Carrying, h50.ItemInUse));
        var b50 = run.BombAt(0, 50);
        d.Eq("t50 bean", (Normal, 2u, false, 0x332390u, "207.6", "200.0", "36.0"), (b50.Status, b50.TargetAnimation, b50.Linked, b50.Flags, P1(b50.X), P1(b50.Y), P1(b50.Z)));

        // t051 H ta=0x9 inuse=0x0: the item is freed the tick after the throw; t069 H ta=0x0.
        d.Eq("t51 hero", (9u, 0u), (run.Hero[51].State, run.Hero[51].ItemInUse));
        d.Eq("t69 hero", 0u, run.Hero[69].State);

        // t072 st=2 ta=2 gr=1 fl=3351440 pos=(240.6,200.0,0.0): the landing; t073 st=3 ta=1 fl=3351488; t074 aend=1; t075 st=4 and the effect 8; t076 gone.
        var b72 = run.BombAt(0, 72);
        d.Eq("t72 bean", (Normal, 2u, 1, 0, 0x332390u, "240.6", "200.0", "0.0"), (b72.Status, b72.TargetAnimation, b72.OnGround, b72.End, b72.Flags, P1(b72.X), P1(b72.Y), P1(b72.Z)));
        for (var t = 51; t <= 71; t++)
        {
            d.Eq($"t{t} bean in flight", (Normal, 2u, false, 0x332390u, 0), (run.BombAt(0, t).Status, run.BombAt(0, t).TargetAnimation, run.BombAt(0, t).Linked, run.BombAt(0, t).Flags, run.BombAt(0, t).OnGround));
        }

        var b73 = run.BombAt(0, 73);
        d.Eq("t73 bean", (Deactivated, 1u, 1, 0, 0x3323C0u, "240.6", "0.0"), (b73.Status, b73.TargetAnimation, b73.OnGround, b73.End, b73.Flags, P1(b73.X), P1(b73.Z)));
        var b74 = run.BombAt(0, 74);
        d.Eq("t74 bean", (Deactivated, 1u, 1, 1, 0x3323C0u), (b74.Status, b74.TargetAnimation, b74.OnGround, b74.End, b74.Flags));
        var b75 = run.BombAt(0, 75);
        d.Eq("t75 bean", (Dying, 1u, 1, 1), (b75.Status, b75.TargetAnimation, b75.OnGround, b75.End));
        d.Eq("t76 bean present", false, run.BombAt(0, 76).Present);
        d.Eq("t80 bean present", false, run.BombAt(0, 80).Present);
        d.Eq("beans born", 1, run.Births);

        // journal (non-sound): [(75, 'effect_3BE74', [0, 8, ...])]; the sounds 44 (the Circle) and 26 (the throw).
        d.Seq("the effect 8", new[] { 75 }, run.Effects.Where(e => e.Id == 8).Select(e => e.Tick));
        d.Seq("sounds of the beans", new[] { (4, 44), (50, 26) }, run.AllSounds().Where(s => s.Sfx is 44 or 26 or 3));
        d.None();
    }

    // -----------------------------------------------------------------------------------------
    // (w2) the throw in the four directions, standing and walking (the reading: beans_throw_4dirs.txt)
    // -----------------------------------------------------------------------------------------

    public static TheoryData<string, uint, uint, string, string, string, string, string, string, bool> Throws => new()
    {
        // name, the direction bit, the direction of the entity (+0x8C), the bean at the tick 4 (x, y), at the tick 50 (x, y; z 36), at the tick 72 (x, y; z 0), walking
        { "right", Right, 24u, "206.09", "200.00", "207.59", "200.00", "240.59", "200.00", false },
        { "right", Right, 24u, "206.09", "200.00", "207.59", "200.00", "240.59", "200.00", true },
        { "left", Left, 8u, "193.91", "200.00", "192.41", "200.00", "159.41", "200.00", false },
        { "left", Left, 8u, "193.91", "200.00", "192.41", "200.00", "159.41", "200.00", true },
        { "up", Up, 16u, "200.00", "195.94", "200.00", "194.94", "200.00", "172.94", false },
        { "up", Up, 16u, "200.00", "195.94", "200.00", "194.94", "200.00", "172.94", true },
        { "down", Down, 0u, "200.00", "204.06", "200.00", "205.06", "200.00", "227.06", false },
        { "down", Down, 0u, "200.00", "204.06", "200.00", "205.06", "200.00", "227.06", true },
    };

    [Theory]
    [MemberData(nameof(Throws))]
    public void W2_TheSquare_ThrowsTheBean_34Point5PixelsEastAndWest_23NorthAndSouth_ItLandsAt72_StandingOrWalking_TheKey(string name, uint bit, uint direction, string x4, string y4, string x50, string y50, string x72, string y72, bool walking)
    {
        // The key's file is the source of the values typed here: it must say what the data says (the block of the direction and of the pace, the rows of the ticks 4, 50 and 72).
        var lines = File.ReadAllLines(AnnexFiles.BombAnnex("e20-h3e/h3e0b/keys/h3c/beans_throw_4dirs.txt"));
        var start = Array.FindIndex(lines, l => l == $"=== item 0x1f facing {name} {(walking ? "walking" : "standing")}");
        Assert.True(start >= 0, "the block of the key");
        var block = lines.Skip(start + 1).TakeWhile(l => !l.StartsWith("===", StringComparison.Ordinal)).ToList();
        Assert.Contains($"pos=({x4},{y4},0.00)", block.Single(l => l.StartsWith("  t004", StringComparison.Ordinal)));
        Assert.Contains($"pos=({x50},{y50},36.00)", block.Single(l => l.StartsWith("  t050", StringComparison.Ordinal)));
        Assert.Contains($"pos=({x72},{y72},0.00)", block.Single(l => l.StartsWith("  t072", StringComparison.Ordinal)));
        Assert.Contains($"dr={direction}", block.Single(l => l.StartsWith("  t050", StringComparison.Ordinal)));
        Assert.Contains("st=2", block.Single(l => l.StartsWith("  t004", StringComparison.Ordinal)));

        using var run = Beans("w2-" + name + walking, 200, 200);
        using var wiring = new Wiring(run);
        run.Go(80, t => t <= 3 ? bit : t == 4 ? Circle : t == 50 ? Square | (walking ? bit : 0u) : walking && t > 50 ? bit : 0u);
        var d = new Diffs();

        // t004: st=2 (the bean takes part in the tick of its birth) ta=0 c28=link at the hero's place, the hero in the state 5 with the link; t005 one unit above the hero's Z.
        var b4 = run.BombAt(0, 4);
        d.Eq("t4 bean", (Normal, 0u, true, x4, y4, "0.00"), (b4.Status, b4.TargetAnimation, b4.Linked, P2(b4.X), P2(b4.Y), P2(b4.Z)));
        d.Eq("t4 hero", (5u, true), (run.Hero[4].State, run.Hero[4].Carrying));
        d.Eq("t5 bean", (Normal, 0u, true, x4, y4, "1.00"), (run.BombAt(0, 5).Status, run.BombAt(0, 5).TargetAnimation, run.BombAt(0, 5).Linked, P2(run.BombAt(0, 5).X), P2(run.BombAt(0, 5).Y), P2(run.BombAt(0, 5).Z)));

        // t050: let go with the animation 2 at 36 px, one pixel in front of the hero, the direction of the hero; the hero in the state 9.
        var b50 = run.BombAt(0, 50);
        d.Eq("t50 bean", (Normal, 2u, false, direction, x50, y50, "36.00"), (b50.Status, b50.TargetAnimation, b50.Linked, b50.Direction, P2(b50.X), P2(b50.Y), P2(b50.Z)));
        d.Eq("t50 hero state", 9u, run.Hero[50].State);

        // t072: on the ground at the key's place, in flight still; t073 status 3 and the animation 1 (no bounce, no sound 24 of the bomb); t075 status 4; t076 gone.
        var b72 = run.BombAt(0, 72);
        d.Eq("t72 bean", (Normal, 2u, 1, direction, x72, y72, "0.00"), (b72.Status, b72.TargetAnimation, b72.OnGround, b72.Direction, P2(b72.X), P2(b72.Y), P2(b72.Z)));
        var b73 = run.BombAt(0, 73);
        d.Eq("t73 bean", (Deactivated, 1u, 1, direction, x72, y72), (b73.Status, b73.TargetAnimation, b73.OnGround, b73.Direction, P2(b73.X), P2(b73.Y)));
        var b75 = run.BombAt(0, 75);
        d.Eq("t75 bean", (Dying, 1u, x72, y72), (b75.Status, b75.TargetAnimation, P2(b75.X), P2(b75.Y)));
        d.Eq("t76 bean present", false, run.BombAt(0, 76).Present);
        for (var t = 6; t <= 49; t++)
        {
            d.Eq($"t{t} bean held", (Normal, 0u, true, x4, y4), (run.BombAt(0, t).Status, run.BombAt(0, t).TargetAnimation, run.BombAt(0, t).Linked, P2(run.BombAt(0, t).X), P2(run.BombAt(0, t).Y)));
        }

        d.Seq("the effect 8", new[] { 75 }, run.Effects.Where(e => e.Id == 8).Select(e => e.Tick));
        d.Seq("sounds of the beans", new[] { (4, 44), (50, 26) }, run.AllSounds().Where(s => s.Sfx is 44 or 26 or 3 or 24));
        d.None();
    }

    // -----------------------------------------------------------------------------------------
    // (w3) the beans carried into the deep water: the cancellation of the driver (the reading: beans_water.txt)
    // -----------------------------------------------------------------------------------------

    [Fact]
    public void W3_TheBeansCarriedIntoTheDeepWater_AreDestroyedAt80ByTheCancellationOfTheDriver_WithTheEffect8_TheItemIsFreed_TheKey()
    {
        using var run = Beans("w3", 200, 200, DeepWaterFrom(10), extraItems: new[] { 0x1B });
        using var wiring = new Wiring(run);
        run.Go(120, Reading(extra: t => t > 60 ? Right : 0u));
        var d = new Diffs();

        // t004 ta=0x5, inuse=0x1f, st=2 (keys/h3c/beans_water.txt:2); t040 ta=0xc; t061 ta=0x7 x=208.5 carrying.
        d.Eq("t4 bean", (Normal, true), (run.BombAt(0, 4).Status, run.BombAt(0, 4).Linked));
        d.Eq("t40 hero state", 0x0Cu, run.Hero[40].State);
        d.Eq("t61 hero", (0x07u, "208.5", true, BeansItem), (run.Hero[61].State, P1(run.Hero[61].X), run.Hero[61].Carrying, run.Hero[61].ItemInUse));
        d.Eq("t79 bean status", Normal, run.BombAt(0, 79).Status);

        // t080 H ta=0x1d c2c=0 inuse=0x0 x=254.5 | E1 st=4 ta=0 c28=link pos=(252.4,200.0,32.0) | fx [0, 8, 0, 16541696, 13107200, 2097153]
        var h80 = run.Hero[80];
        d.Eq("t80 hero", (0x1Du, "254.5", false, 0u), (h80.State, P1(h80.X), h80.Carrying, h80.ItemInUse));
        var b80 = run.BombAt(0, 80);
        d.Eq("t80 bean", (Dying, 0u, true, "252.4", "200.0", "32.0"), (b80.Status, b80.TargetAnimation, b80.Linked, P1(b80.X), P1(b80.Y), P1(b80.Z))); // the bean's own link is left as it is.
        d.Seq("the effect 8", new[] { (80, 16541696, 13107200, 2097153) }, EffectsOf(run, 8));

        // t081 H ta=0xf x=256.6 | E1 gone | snd 22
        d.Eq("t81 bean present", false, run.BombAt(0, 81).Present);
        d.Eq("t81 hero", (0x0Fu, "256.6"), (run.Hero[81].State, P1(run.Hero[81].X)));
        d.Seq("sounds", new[] { (4, 44), (81, 22) }, run.AllSounds());
        d.Eq("beans born", 1, run.Births);
        d.None();
    }

    [Fact]
    public void W3b_TheBeansThrownIntoTheDeepWater_MakeTheEffect6AtTheLanding_AreStatus4_AndLeaveTheNextTick_NotTheEffect8_TheKey()
    {
        // keys/water_thrown_bomb_and_beans.txt, the 0x1F half: t60 (st 2, ta 2, 128.5, 22.5), t61 (130.0, 17.0), t65 (st 4, ta 2, 134.5, 0.0) with the effect 6, t66 gone.
        var key = File.ReadAllText(AnnexFiles.WaterDropAnnex("e20-h3c/t0/keys/water_thrown_bomb_and_beans.txt"));
        var half = key.Substring(key.IndexOf("item 1f thrown", StringComparison.Ordinal));
        Assert.Contains("t65 ents {1: (4, 2, 134.5, 0.0)} journal [('effect_3BE74', [0, 6])]", half);

        using var run = Beans("w3b", 100, 100, DeepWaterFrom(5));
        using var wiring = new Wiring(run);
        run.Go(90, t => t == 1 ? Circle : t == 42 ? Square : 0);
        var d = new Diffs();

        d.Eq("t60 bean", (Normal, 2u, "128.5", "22.5"), (run.BombAt(0, 60).Status, run.BombAt(0, 60).TargetAnimation, P1(run.BombAt(0, 60).X), P1(run.BombAt(0, 60).Z)));
        d.Eq("t61 bean", (Normal, 2u, "130.0", "17.0"), (run.BombAt(0, 61).Status, run.BombAt(0, 61).TargetAnimation, P1(run.BombAt(0, 61).X), P1(run.BombAt(0, 61).Z)));
        d.Eq("t65 bean", (Dying, 2u, "134.5", "0.0"), (run.BombAt(0, 65).Status, run.BombAt(0, 65).TargetAnimation, P1(run.BombAt(0, 65).X), P1(run.BombAt(0, 65).Z)));
        d.Seq("the effect 6", new[] { 65 }, run.Effects.Where(e => e.Id == 6).Select(e => e.Tick));
        d.Eq("the effect 8", 0, run.Effects.Count(e => e.Id == 8));
        d.Eq("t66 bean present", false, run.BombAt(0, 66).Present);
        d.None();
    }

    // -----------------------------------------------------------------------------------------
    // (w4) the hero hurt while he carries the beans (the reading: beans_hurt.txt)
    // -----------------------------------------------------------------------------------------

    [Fact]
    public void W4_TheHeroHurtWhileHeCarriesTheBeans_DropsThemInTheTick83_TheItemIsFreedAt84_TheyLandAt105AndBreakAt108_TickByTickTheKey()
    {
        using var run = Beans("w4", 200, 200);
        using var wiring = new Wiring(run);
        EntityScriptProxy? bomb = null;

        // The harness of the key: after 60 ticks a bomb (the global sprite 2) is born at (215, 200) with a fuse of 3, next to the hero.
        run.Go(125, Reading(), beforeTick: t =>
        {
            if (t == 61)
            {
                bomb = run.Arc.Proxy.SpawnEntityBySpriteIndex(null, false, 2, 215 << 16, 200 << 16, 0, 0);
                Assert.NotNull(bomb);
                BombAi.SetFuse(bomb!, 3);
            }
        });
        var d = new Diffs();

        // t061 H ta=0xc c2c=link hp=10 inuse=0x1f | E1 st=2 ta=0 c28=link pos=(206.1,200.0,32.0) | E2(ty2) st=2 ta=0 gr=1 pos=(215.0,200.0,0.0)
        d.Eq("t61 hero", (0x0Cu, true, 10, BeansItem), (run.Hero[61].State, run.Hero[61].Carrying, run.Hero[61].Hp, run.Hero[61].ItemInUse));
        d.Eq("t61 bean", (Normal, 0u, true, "206.1", "200.0", "32.0"), (run.BombAt(0, 61).Status, run.BombAt(0, 61).TargetAnimation, run.BombAt(0, 61).Linked, P1(run.BombAt(0, 61).X), P1(run.BombAt(0, 61).Y), P1(run.BombAt(0, 61).Z)));


        // t065 E2 st=3; t066 E2 ta=1, snd 46: the bomb explodes (BombAi, the code of h3a).
        d.Seq("sound 46 and the sound 23 of the wound", new[] { (66, 46), (83, 23) }, run.AllSounds().Where(s => s.Sfx is 46 or 23));

        // t082 fx x3 [0, 9, 0, 13896703, 13107199, 360448]: the three sparks of the hit at the centre (the seam hands over the DLL's Z, one unit under the binary's).
        d.Seq("t82 centre of the hit", new[] { (13896703, 13107199, 360447) }, run.HitSparks.TryGetValue(82, out var hits) ? hits : new List<(int X, int Y, int Z)>());

        // t083 H ta=0x31 c2c=0 hp=5 inuse=0x1f x=203.1 | E1 st=2 ta=2 c28=0 pos=(204.6,200.0,36.0): the bean is let go in the tick of the wound.
        var h83 = run.Hero[83];
        d.Eq("t83 hero", (0x31u, false, 5, BeansItem, "203.1"), (h83.State, h83.Carrying, h83.Hp, h83.ItemInUse, P1(h83.X)));
        d.Eq("t82 hero hp", 10, run.Hero[82].Hp);
        var b83 = run.BombAt(0, 83);
        d.Eq("t83 bean", (Normal, 2u, false, "204.6", "200.0", "36.0"), (b83.Status, b83.TargetAnimation, b83.Linked, P1(b83.X), P1(b83.Y), P1(b83.Z)));

        // t084 H ta=0x31 hp=5 inuse=0x0 x=200.1; t087 H ta=0x1c x=191.3; t098 H ta=0x0 x=173.0
        d.Eq("t84 hero", (0x31u, 5, 0u, "200.1"), (run.Hero[84].State, run.Hero[84].Hp, run.Hero[84].ItemInUse, P1(run.Hero[84].X)));
        d.Eq("t87 hero", (0x1Cu, "191.3"), (run.Hero[87].State, P1(run.Hero[87].X)));
        d.Eq("t98 hero", (0u, "173.0"), (run.Hero[98].State, P1(run.Hero[98].X)));

        // t105 E1 st=2 ta=2 gr=1 pos=(237.6,200.0,0.0); t106 st=3 ta=1; t108 st=4 and the effect 8; t109 gone.
        var b105 = run.BombAt(0, 105);
        d.Eq("t105 bean", (Normal, 2u, 1, "237.6", "200.0", "0.0"), (b105.Status, b105.TargetAnimation, b105.OnGround, P1(b105.X), P1(b105.Y), P1(b105.Z)));
        d.Eq("t106 bean", (Deactivated, 1u), (run.BombAt(0, 106).Status, run.BombAt(0, 106).TargetAnimation));
        d.Eq("t108 bean", (Dying, 1u), (run.BombAt(0, 108).Status, run.BombAt(0, 108).TargetAnimation));
        d.Eq("t109 bean present", false, run.BombAt(0, 109).Present);
        d.Seq("the effect 8", new[] { 108 }, run.Effects.Where(e => e.Id == 8).Select(e => e.Tick));
        d.None();
    }

    // -----------------------------------------------------------------------------------------
    // (w5) the beans have no timer (the reading: beans_carry_long.txt) and the menu Start stays closed while they are held (P3)
    // -----------------------------------------------------------------------------------------

    [Fact]
    public void W5_TheBeansCarriedForSevenHundredTicks_AreStillInTheHands_TheKeyPrintsNothingAfterTheTick40()
    {
        using var run = Beans("w5", 200, 200);
        using var wiring = new Wiring(run);
        run.Go(700, Reading());
        var d = new Diffs();

        // t040 H ta=0xc c2c=link inuse=0x1f | E1 st=2 ta=0 c28=link: and no row after it, to the tick 700.
        d.Eq("t40 hero", (0x0Cu, true, BeansItem), (run.Hero[40].State, run.Hero[40].Carrying, run.Hero[40].ItemInUse));
        foreach (var t in new[] { 40, 100, 243, 244, 300, 500, 699, 700 })
        {
            var b = run.BombAt(0, t);
            d.Eq($"t{t} hero", (0x0Cu, true, BeansItem), (run.Hero[t].State, run.Hero[t].Carrying, run.Hero[t].ItemInUse));
            d.Eq($"t{t} bean", (Normal, 0u, true, "32.0"), (b.Status, b.TargetAnimation, b.Linked, P1(b.Z)));
        }

        d.Eq("beans born", 1, run.Births);
        d.Seq("sounds", new[] { (4, 44) }, run.AllSounds());
        d.Eq("effects of the beans", 0, run.Effects.Count(e => e.Id is 8 or 9 or 12));
        d.None();
    }

    [Theory]
    [InlineData(2)]
    [InlineData(100)]
    [InlineData(243)]
    [InlineData(244)]
    [InlineData(500)]
    public void W5_TheStartMenu_IsRefusedWhileTheBeansAreHeld_AtAnyTick_NoTimerOpensItLikeTheBombsTick244_NextToTheSameStartWithNothingInUse(int startAt)
    {
        using var run = Beans("w5-" + startAt);
        using var wiring = new Wiring(run);
        run.Go(startAt, t => t == 1 ? Circle : t == startAt ? Start : 0);
        var d = new Diffs();

        d.Eq("the Circle of the tick 1 puts the beans in use", BeansItem, run.Hero[1].ItemInUse);
        d.Eq($"the item in use at the tick {startAt}", BeansItem, run.Hero[startAt].ItemInUse);
        d.Eq($"the menu open after the Start of the tick {startAt}", false, InventoryDirector.Instance.IsActive);
        d.None();

        // the control: the same Start with no Circle (nothing in use) opens the menu.
        InventoryDirector.Instance.ResetForTests();
        using var control = Beans("w5-control-" + startAt);
        control.Go(startAt, t => t == startAt ? Start : 0);
        Assert.Equal(0u, control.Hero[startAt].ItemInUse);
        Assert.True(InventoryDirector.Instance.IsActive);
    }

    // -----------------------------------------------------------------------------------------
    // (w6) the beans thrown on a magic pot and on nothing (the critique: beans_pot.txt, beans_nopot.txt)
    // -----------------------------------------------------------------------------------------

    /// <summary>One printed row of a key of the critic: the tick, the bean (status, animation asked, x, z, end flag) if there is one, the pot's animation asked if there is one.</summary>
    private sealed record PotRow(int Tick, (int Status, int Animation, string X, string Z, int End)? Bean, int? PotAnimation);

    private static readonly Regex PotLine = new(@"^ t\s*(\d+) beans \{(.*?)\} pot \{(.*?)\} \[", RegexOptions.Compiled);
    private static readonly Regex PotBean = new(@"\d+: \((\d+), (\d+), (\d+), (-?[\d.]+), (-?[\d.]+), (\d+), '0x[0-9a-f]+'\)", RegexOptions.Compiled);
    private static readonly Regex PotPot = new(@"\d+: \((\d+), (\d+), (\d+), (-?[\d.]+)\)", RegexOptions.Compiled);

    private static List<PotRow> ReadPotKey(string annexPath)
    {
        var rows = new List<PotRow>();
        foreach (var text in File.ReadAllLines(AnnexFiles.BombAnnex(annexPath)))
        {
            var m = PotLine.Match(text);
            if (!m.Success)
            {
                continue;
            }

            var bean = PotBean.Match(m.Groups[2].Value);
            var pot = PotPot.Match(m.Groups[3].Value);
            rows.Add(new PotRow(
                int.Parse(m.Groups[1].Value, CultureInfo.InvariantCulture),
                bean.Success ? (int.Parse(bean.Groups[1].Value, CultureInfo.InvariantCulture), int.Parse(bean.Groups[2].Value, CultureInfo.InvariantCulture), bean.Groups[4].Value, bean.Groups[5].Value, int.Parse(bean.Groups[6].Value, CultureInfo.InvariantCulture)) : null,
                pot.Success ? int.Parse(pot.Groups[2].Value, CultureInfo.InvariantCulture) : null));
        }

        return rows;
    }

    /// <summary>The bench of (w6): the native handlers of the sprite type 1 ALONE (the registry of production is not narrowed, the filter of the runner is: the pot's own programs, A20 and C74 of E20.h3d, stay off), the hero at (100, 100) facing east.</summary>
    private static BombHandsRun PotBench(string name)
    {
        EventProgramRunner.NativeSpriteTypeFilterForTests = new HashSet<int> { BeanType };
        return Beans(name, 100, 100, nativeHandlers: false);
    }

    [Fact]
    public void W6_TheBeansThrownOnAMagicPot_WakeItAtTheTick64_AreDestroyedWithNoEffect8_AndNothingElseOfThePotIsDone_TheCriticKey()
    {
        var key = ReadPotKey(KeyPot);
        Assert.Equal(42, key[0].Tick);
        using var run = PotBench("w6-pot");
        using var wiring = new Wiring(run);

        // The real pot of the record 153 (the sprite type 0x199) at (134.5, 100, 0), born before the first tick.
        var pot = run.Arc.Proxy.SpawnEntityBySpriteIndex(null, true, 153, (int)(134.5 * 65536), 100 << 16, 0, 0x10);
        Assert.NotNull(pot);
        Assert.Equal(0x199, pot!.SpriteType);
        var potAnimation = new Dictionary<int, uint>();
        run.Go(95, t => t == 1 ? Circle : t == 42 ? Square : 0, beforeTick: t => potAnimation[t - 1] = pot.TargetAnimationId);
        potAnimation[95] = pot.TargetAnimationId;
        var d = new Diffs();

        // A tick without a row holds the columns of the row before it.
        for (var t = 42; t <= 66; t++)
        {
            var row = key.Last(r => r.Tick <= t);
            var bean = run.BombAt(0, t);
            if (row.Bean is { } expected)
            {
                d.Eq($"t{t} bean", (expected.Status, (uint)expected.Animation, expected.X, expected.Z, expected.End), (bean.Present ? bean.Status : -1, bean.TargetAnimation, P1(bean.X), P1(bean.Z), bean.End));
            }
            else
            {
                d.Eq($"t{t} bean present", false, bean.Present);
            }
        }

        // The pot, from the key: asleep (the animation asked 0) up to the tick 63, woken (1) from the tick 64 (the bean found its support at the tick after its landing at 62, E21 woke the pot at the tick after), then the chain of its sheet takes it
        // to the animation 2 at the tick 86 by itself (22 ticks: the sparks every four ticks and the sound 31 at 64 are C74's and the sheet's; C74 is E20.h3d's and stays off here).
        for (var t = 42; t <= 87; t++)
        {
            d.Eq($"t{t} pot animation asked", (uint)key.Last(r => r.Tick <= t).PotAnimation!.Value, potAnimation[t]);
        }

        d.Eq("t63 pot animation asked", 0u, potAnimation[63]);
        d.Eq("t64 pot animation asked", 1u, potAnimation[64]);
        d.Eq("t85 pot animation asked", 1u, potAnimation[85]);
        d.Eq("t86 pot animation asked", 2u, potAnimation[86]);

        d.Eq("t62 bean on the pot", ("131.5", "16.0"), (P1(run.BombAt(0, 62).X), P1(run.BombAt(0, 62).Z)));
        d.Eq("t64 bean", (Dying, 1u), (run.BombAt(0, 64).Status, run.BombAt(0, 64).TargetAnimation));
        d.Eq("t65 bean present", false, run.BombAt(0, 65).Present);
        d.Eq("the effect 8 (the bean disappears with no effect)", 0, run.Effects.Count(e => e.Id == 8));
        d.Eq("beans born", 1, run.Births);
        d.Seq("sounds of the beans and of the waking", new[] { (1, 44), (42, 26), (64, 31) }, run.AllSounds().Where(s => s.Sfx is 44 or 26 or 3 or 31));
        d.None();
    }

    [Fact]
    public void W6_TheBeansThrownOnNothing_LandAt64_AreStatus3At65_Aend1At66_BreakWithTheEffect8At67_AndLeaveAt68_TheCriticKey()
    {
        var key = ReadPotKey(KeyNoPot);
        Assert.Equal(42, key[0].Tick);
        using var run = PotBench("w6-nopot");
        using var wiring = new Wiring(run);
        run.Go(80, t => t == 1 ? Circle : t == 42 ? Square : 0);
        var d = new Diffs();

        for (var t = 42; t <= 68; t++)
        {
            var row = key.Last(r => r.Tick <= t);
            var bean = run.BombAt(0, t);
            if (row.Bean is { } expected)
            {
                d.Eq($"t{t} bean", (expected.Status, (uint)expected.Animation, expected.X, expected.Z, expected.End), (bean.Present ? bean.Status : -1, bean.TargetAnimation, P1(bean.X), P1(bean.Z), bean.End));
            }
            else
            {
                d.Eq($"t{t} bean present", false, bean.Present);
            }
        }

        d.Seq("the effect 8", new[] { 67 }, run.Effects.Where(e => e.Id == 8).Select(e => e.Tick));
        d.Eq("beans born", 1, run.Births);
        d.None();
    }

    // -----------------------------------------------------------------------------------------
    // (w7) the cancellation by the lock of the control, by the exit cell and by the death (keys: cancels_beans_lock20, cancels_beans_exitcell, cancels_beans_death)
    // -----------------------------------------------------------------------------------------

    [Fact]
    public void W7a_TheLockOfTheControl_WhileTheBeansAreCarried_PutsThemOutAtTheNextTick_TheEffect8AtTheirPlace_TheHeroKeepsTheCarryAnimation_TheKey()
    {
        // keys/cancels_beans_lock20.txt: t58 hero tanim 12 link item 1f | t61 hero tanim 12 link 0 item 0 hp 10 {1: (4, 0, 0, 0, 32.0)} effect 8 at (6553600, 6553600, 2097153) | t62 {}
        var key = File.ReadAllText(AnnexFiles.WaterDropAnnex("e20-h3c/t0/keys/cancels_beans_lock20.txt"));
        Assert.Contains("t 61 hero tanim 12 link 0 item 0 hp 10 {1: (4, 0, 0, 0, 32.0)} [('effect_3BDD8', [0, 8, 0, 6553600, 6553600, 2097153", key);

        using var run = Beans("w7a", 100, 100);
        using var wiring = new Wiring(run);
        run.Go(70, t => t == 1 ? Circle : 0, beforeTick: t =>
        {
            if (t == 61)
            {
                GameState.Instance.PlayerControlFlags = GameState.PlayerControlBits.ForcedSequence;
            }
        });
        var d = new Diffs();

        d.Eq("t58 hero", (0x0Cu, true, BeansItem), (run.Hero[58].State, run.Hero[58].Carrying, run.Hero[58].ItemInUse));
        d.Eq("t58 bean", (Normal, "32.0"), (run.BombAt(0, 58).Status, P1(run.BombAt(0, 58).Z)));
        d.Eq("t60 bean status", Normal, run.BombAt(0, 60).Status);
        d.Eq("t61 hero", (0x0Cu, 10, false, 0u), (run.Hero[61].State, run.Hero[61].Hp, run.Hero[61].Carrying, run.Hero[61].ItemInUse));
        d.Eq("t61 bean", (Dying, 0u, "100.0", "100.0", "32.0"), (run.BombAt(0, 61).Status, run.BombAt(0, 61).TargetAnimation, P1(run.BombAt(0, 61).X), P1(run.BombAt(0, 61).Y), P1(run.BombAt(0, 61).Z)));
        d.Seq("the effect 8", new[] { (61, 6553600, 6553600, 2097153) }, EffectsOf(run, 8));
        d.Eq("t62 bean present", false, run.BombAt(0, 62).Present);
        d.Eq("beans born", 1, run.Births);
        d.Eq("effects 9 and 12", 0, run.Effects.Count(e => e.Id is 9 or 12));
        d.None();
    }

    [Fact]
    public void W7b_TheCancellationOfTheExitCell_TheBeansSideOnly_TheEffect8AtTheirPlaceAtTheTick61_TheSlotFreeAt62_TheKey()
    {
        // keys/cancels_beans_exitcell.txt: t58 hero tanim 12 link item 1f | t61 hero tanim 0 link 0 item 0 hp 10 {1: (4, 0, 0, 0, 32.0)} effect 8 at (6553600, 6553600, 2097153) | t62 {}.
        // The exit cell of the hero (<c>0x80032770</c>) is not ported (no cell attribute is ever written): the cancellation is called at the head of the tick 61 as that branch does (<see cref="PlayerManager.CancelItemMode"/>),
        // and the columns of the BEANS are compared; the hero's animation 0 of the key is the branch's own and is left out.
        var key = File.ReadAllText(AnnexFiles.WaterDropAnnex("e20-h3c/t0/keys/cancels_beans_exitcell.txt"));
        Assert.Contains("t 61 hero tanim 0 link 0 item 0 hp 10 {1: (4, 0, 0, 0, 32.0)} [('effect_3BDD8', [0, 8, 0, 6553600, 6553600, 2097153", key);

        using var run = Beans("w7b", 100, 100);
        using var wiring = new Wiring(run);
        run.Go(70, t => t == 1 ? Circle : 0, beforeTick: t =>
        {
            if (t == 61)
            {
                AtThePassOfTheHero(run, () => PlayerManager.CancelItemMode(run.HeroProxy));
            }
        });
        var d = new Diffs();

        d.Eq("t60 hero", (true, BeansItem), (run.Hero[60].Carrying, run.Hero[60].ItemInUse));
        d.Eq("t60 bean status", Normal, run.BombAt(0, 60).Status);
        d.Eq("t61 hero link and item", (false, 0u, 10), (run.Hero[61].Carrying, run.Hero[61].ItemInUse, run.Hero[61].Hp));
        d.Eq("t61 bean", (Dying, 0u, "32.0"), (run.BombAt(0, 61).Status, run.BombAt(0, 61).TargetAnimation, P1(run.BombAt(0, 61).Z)));
        d.Seq("the effect 8", new[] { (61, 6553600, 6553600, 2097153) }, EffectsOf(run, 8));
        d.Eq("t62 bean present", false, run.BombAt(0, 62).Present);
        d.Eq("beans born", 1, run.Births);
        d.None();
    }

    [Fact]
    public void W7c_TheHeroWhoDies_LetsTheBeansGo_TheyFallLandAt84_AreStatus3AndBreakWithTheEffect8At86_TheBeansSideOfTheKey()
    {
        // keys (e20-h3/critic/results/cancels_beans_death.txt): t58 hero tanim 12 link item 1f {1: (2, 0, 0, 0, 32.0)} | t61 hero tanim 57 link 0 item 0 hp 0 {1: (2, 2, 0, 0, 36.0)} | t84 {1: (3, 1, 0, 0, 0.0)} | t86 {1: (4, 1, 0, 0, 0.0)} effect 8 | t87 {}.
        // The death (E18, 0x800327AC) is not ported, and the beans do not go through the cancellation (they are let go, then break by the path of E12, the key says): the harness lets them go at the head of the tick 61 the way
        // the wound does (the mode 2 of <c>UpdatePlayerCarriedEntity</c>: the code of throw, the position of the head), and the columns of the BEANS from there on are compared; the hero's death is left out.
        var key = File.ReadAllText(AnnexFiles.BombAnnex("e20-h3/critic/results/cancels_beans_death.txt"));
        Assert.Contains("t 61 hero tanim 57 link 0 item 0 hp 0 {1: (2, 2, 0, 0, 36.0)}", key);
        Assert.Contains("t 84 hero tanim 57 link 0 item 0 hp 0 {1: (3, 1, 0, 0, 0.0)}", key);

        using var run = Beans("w7c", 100, 100);
        using var wiring = new Wiring(run);
        run.Go(95, t => t == 1 ? Circle : 0, beforeTick: t =>
        {
            if (t == 61)
            {
                AtThePassOfTheHero(run, () => CarryRules.UpdateCarried(run.HeroProxy, 2, (Alundra.Maps.IEntityWorldContext)run.Arc.Proxy));
            }
        });
        var d = new Diffs();

        d.Eq("t58 bean", (Normal, 0u, true, "32.0"), (run.BombAt(0, 58).Status, run.BombAt(0, 58).TargetAnimation, run.BombAt(0, 58).Linked, P1(run.BombAt(0, 58).Z)));
        d.Eq("t60 hero carries", true, run.Hero[60].Carrying);
        d.Eq("t61 bean", (Normal, 2u, false, "36.0"), (run.BombAt(0, 61).Status, run.BombAt(0, 61).TargetAnimation, run.BombAt(0, 61).Linked, P1(run.BombAt(0, 61).Z)));
        d.Eq("t61 hero link", false, run.Hero[61].Carrying);
        d.Eq("t83 bean", Normal, run.BombAt(0, 83).Status);
        d.Eq("t84 bean", (Deactivated, 1u, "0.0"), (run.BombAt(0, 84).Status, run.BombAt(0, 84).TargetAnimation, P1(run.BombAt(0, 84).Z)));
        d.Eq("t86 bean", (Dying, 1u, "0.0"), (run.BombAt(0, 86).Status, run.BombAt(0, 86).TargetAnimation, P1(run.BombAt(0, 86).Z)));
        d.Eq("t87 bean present", false, run.BombAt(0, 87).Present);
        d.Seq("the effect 8", new[] { 86 }, run.Effects.Where(e => e.Id == 8).Select(e => e.Tick));
        d.None();
    }
}
