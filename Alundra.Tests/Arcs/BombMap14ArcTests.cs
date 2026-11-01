#nullable enable
using System;
using System.Collections.Generic;
using System.Globalization;
using System.Linq;
using System.Reflection;
using Xunit;
using Alundra.Ai.Enemies;
using Alundra.Ai.Items;
using Alundra.Audio;
using Alundra.Cameras;
using Alundra.Entities;
using Alundra.Events;
using Alundra.Hero;
using Alundra.Maps;
using Alundra.Rng;
using Alundra.Session;
using Alundra.Tests.Ai.Projectiles;
using Alundra.Tests.Audio;
using Alundra.Tests.Support;

namespace Alundra.Tests.Arcs;

/// <summary>
/// E20.h3e2 (docs/plan-e20-heros.md section 1.30.4d, revision 1.4.1, D-H3E-6 to D-H3E-9): the arcs of the bomb on the real map 14 ("Overworld 3,1-14", the arena of the Beannoids), played with the real controller and the real production path, one tick per frame.
/// Every expected value is a line of the table written BEFORE any run (docs/plan-e20-annexe/e20-h3e/h3e2/t0/table_b.md, from the SEEDED keys of E20.h3e0b, docs/plan-e20-annexe/e20-h3e/h3e0b/keys/m14/), with the revision 1.3 (t0/addendum-rev13.md) that
/// prevails: the tick of the gain is the last assertion of the rock arcs (the DLL's box "gained" stops the entities, which the oracle does not model); the wound and the heal are read on <c>Hero.Hp</c>. A value printed by a key with n decimals is compared to
/// the half of its last digit (the printing of the key, not a tolerance of the game). K is the tick where the bomb is at the status 3: 4 for a bomb born by the interface with the fuse reduced to 2, 5 for the status 3 forced by the test at the end of
/// the tick 5, 245 for a throw. No test reads <c>Damage</c>, <c>EnemyHelpers</c>, <c>LootDrop</c> or <c>HitOpcodes.TypeNibbles</c>: the constants are the ticks, the positions, the statuses, the sounds and the cells of the table.
/// The one value not affirmed is the ground flag of the child of the rock at its tick of birth (O-H3E0-1).
/// Two expected values are the table's corrected by a decision already taken (revision 1.4, no production line changes): (1) the y of the recoil of the dying Beannoid (B1, B4) carries the one-tick lag of D-E19-13 (ADR-0018), y(D) = 552 then y(D + n) = key(D + n - 1), 569.0 at D + 12, O-H3E2-1 for the theme 4; (2) the z of the bomb at rest at the tick 72 (S1, H1) is 80.0 (raw 5242880), the value of the table minus one raw step (ADR-0026).
/// </summary>
[Collection(MusicPlayerSingletonCollection.Name)]
public sealed class BombMap14ArcTests
{
    private const uint PLeft = PadState.Left;
    private const uint PCircle = PadState.Circle;
    private const uint PSquare = PadState.Square;
    private const int BombItem = 0x23;
    private const int ClothArmour = 0x11;
    private const int Px = 65536;
    private const int RockProgramStart = 488;
    private const int BeanTarget = 1;

    private sealed class Sounds : ISoundPlayer
    {
        internal int Tick;
        internal readonly List<(int Tick, int Sfx)> Played = new();

        public void PlaySfx(int sfxId) => Played.Add((Tick, sfxId));

        public void RemixVoice(int sfxId, int left, int right)
        {
        }

        public void FlushFrameSounds()
        {
        }

        public void StopAllSfx()
        {
        }
    }

    private static bool FlagUp(int flag) => (GameState.Instance.GetFlag((uint)flag) & (1u << (flag & 0x1f))) != 0;

    /// <summary>How the bomb of the arc is born: by the interface with the fuse reduced to 2 (the status 3 at the tick 4), by the interface with the status 3 forced at the end of the tick 5, or by the real throw of the hero.</summary>
    private enum Birth
    {
        Interface,
        Forced,
        Thrown,
    }

    private sealed class Run : IDisposable
    {
        internal readonly ArcRun A;
        internal readonly Sounds Heard = new();
        internal int Tick;
        internal int? K;
        internal readonly List<(int Tick, ArcInstruction I)> Ops = new();
        internal readonly List<(int Tick, EntityScriptProxy E)> Born = new();
        internal readonly (int X, int Y, int Z)[] BeanHome;
        private readonly HashSet<EntityScriptProxy> _known;
        private readonly Birth _birth;
        private readonly uint? _seed;
        private readonly int _walkFrom;
        private readonly int _walkLength;
        private EntityScriptProxy? _bomb;
        private uint _seedState;

        /// <summary>The arrival at the pixel, the regard written; the bomb as <paramref name="birth"/> says; for a throw the pad of the key (Left held at the ticks 1 to 3, Circle at 4, Square at 50) and, for the walk, Left held from <paramref name="walkFrom"/> for <paramref name="walkLength"/> ticks.</summary>
        internal Run(string name, int hx, int hy, int level, uint dir, Birth birth, int bx, int by, int bz, uint? seed = null, int hp0 = 10, int[]? gifts = null, int walkFrom = 0, int walkLength = 0)
        {
            System.Globalization.CultureInfo.CurrentCulture = System.Globalization.CultureInfo.InvariantCulture;
            CameraSway.Instance.ResetForTests();
            _birth = birth;
            _seed = seed;
            _walkFrom = walkFrom;
            _walkLength = walkLength;
            var spec = new ArcSpec("h3e2-" + name, "Overworld", "Overworld 3,1-14", Array.Empty<int>(), 0, 0, 0, 100000, RealController: true, Prefabs: true,
                Arrival: new ArcArrival(hx << 16, hy << 16, level << 20, GameState.ResetAnimationId, dir));
            A = new ArcRun(spec);
            typeof(WorldProxy).GetField("<SoundPlayer>k__BackingField", BindingFlags.Instance | BindingFlags.NonPublic)!.SetValue(A.Proxy, Heard);
            A.OnInstruction = i => Ops.Add((Tick, i));
            if (hp0 != 10)
            {
                GameState.Instance.PlayerStats.Hp = (short)hp0;
                A.Hero.Hp = (short)hp0;
            }

            foreach (var item in gifts ?? Array.Empty<int>())
            {
                A.Give(item);
            }

            BeanHome = Enumerable.Range(0, 7).Select(i => A.EntityByRecord(i) is { } b ? (b.PosX, b.PosY, b.PosZ) : (0, 0, 0)).ToArray();
            _known = new HashSet<EntityScriptProxy>(A.Entities);
            if (birth == Birth.Thrown)
            {
                A.Give(BombItem);
                A.SetItem(BombItem);
            }
            else
            {
                _bomb = ((IEntityWorldContext)A.Proxy).SpawnEntityBySpriteIndex(A.Hero, false, 2, bx << 16, by << 16, bz << 16, 0) ?? throw new InvalidOperationException("the bomb was not born");
                BombAi.SetFuse(_bomb, birth == Birth.Interface ? 2 : 240);
                _known.Add(_bomb);
            }
        }

        internal EntityScriptProxy? Bomb => _bomb != null && A.Entities.Contains(_bomb) ? _bomb : A.Entities.FirstOrDefault(e => e.SpriteType == 2);

        internal EntityScriptProxy? Bean(int i) => A.EntityByRecord(i);

        internal EntityScriptProxy? Lid => A.Entities.FirstOrDefault(e => e.SpriteType == 243);

        internal EntityScriptProxy? Block => A.EntityByRecord(14);

        internal EntityScriptProxy? Child => A.Entities.FirstOrDefault(e => e.SpriteType == 115);

        internal int Fx(int effect) => A.Proxy._effectStage.Reservoir.Slots.Count(s => s.Active && s.TargetEffect == effect);

        internal int Rel => K.HasValue ? Tick - K.Value : int.MinValue;

        private uint PadAt(int t)
        {
            uint h = 0;
            if (_birth != Birth.Thrown)
            {
                return h;
            }

            if (t <= 3)
            {
                h |= PLeft;
            }

            if (t == 4)
            {
                h |= PCircle;
            }

            if (t == 50)
            {
                h |= PSquare;
            }

            if (_walkLength > 0 && t >= _walkFrom && t < _walkFrom + _walkLength)
            {
                h |= PLeft;
            }

            return h;
        }

        /// <summary>One tick; at its end the status 3 forced (the grass), K noted and the seed posed at the end of the tick K (the rock and the grass), the entities born noted.</summary>
        internal void Step()
        {
            Tick++;
            Heard.Tick = Tick;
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

            var bomb = Bomb;
            if (_birth == Birth.Forced && Tick == 5 && bomb != null)
            {
                bomb.Status = EntityStatus.Deactivated;
            }

            if (K == null && bomb != null && (int)bomb.Status == 3)
            {
                K = Tick;
                if (_seed.HasValue)
                {
                    GameRandom.RandomSeed = _seed.Value;
                    _seedState = (uint)GameRandom.RandomSeed;
                }
            }

            foreach (var e in A.Entities.Where(e => !_known.Contains(e)).ToList())
            {
                _known.Add(e);
                Born.Add((Tick, e));
            }
        }

        /// <summary>The number of steps of the generator since the seed posed at the end of the tick K.</summary>
        internal int StepsSinceTheSeed() => ArrowRun.Steps(_seedState, (uint)GameRandom.RandomSeed);

        internal List<int> SoundsAt(int tick) => Heard.Played.Where(p => p.Tick == tick && p.Sfx != 0).Select(p => p.Sfx).ToList();

        internal bool OpAt(int tick, int opcode) => Ops.Any(o => o.Tick == tick && o.I.ProgramStart == RockProgramStart && o.I.Opcode == opcode);

        internal int? FirstOpTick(int opcode) => Ops.Where(o => o.I.ProgramStart == RockProgramStart && o.I.Opcode == opcode).Select(o => (int?)o.Tick).FirstOrDefault();

        internal bool Cuttable(int column, int row)
        {
            A.Proxy.CollisionField!.TryReadBinaryCell(column, row, out _, out var walkability);
            return (walkability & 2) != 0;
        }

        internal int CuttableCount()
        {
            var count = 0;
            for (var row = 0; row < 60; row++)
            {
                for (var column = 0; column < 52; column++)
                {
                    if (Cuttable(column, row))
                    {
                        count++;
                    }
                }
            }

            return count;
        }

        public void Dispose()
        {
            A.OnInstruction = null;
            A.Dispose();
            CameraSway.Instance.ResetForTests();
        }
    }

    // ------------------------------------------------------------------------------------------------------------------ the readings

    /// <summary>A value of the table (printed by a key with <paramref name="decimals"/> decimals) against the DLL's pixel: equal to the half of the last printed digit.</summary>
    private static void Pix(string arc, int t, string what, double expected, int decimals, int actualFixed)
    {
        var actual = actualFixed / (double)Px;
        Assert.True(Math.Abs(actual - expected) <= 0.5 * Math.Pow(10, -decimals) + 1e-9, $"{arc} tick {t}: {what} {actual.ToString("F6", CultureInfo.InvariantCulture)}, {expected.ToString(CultureInfo.InvariantCulture)} expected");
    }

    private static void Is(string arc, int t, string what, long expected, long actual) => Assert.True(expected == actual, $"{arc} tick {t}: {what} {actual}, {expected} expected");

    /// <summary>The six (seven) Beannoids that nothing touches: present, normal, life 9, the animation 2, not touching, at their pixel (P17); the target of the arc is left out.</summary>
    private static void AssertDormant(Run d, string arc, int target)
    {
        for (var i = 0; i < 7; i++)
        {
            if (i == target)
            {
                continue;
            }

            var b = d.Bean(i);
            Assert.True(b != null, $"{arc} tick {d.Tick}: the Beannoid {i} is in the world");
            Assert.True(b!.SpriteType == BeannoideAi.SpriteType && b.Status == EntityStatus.Normal && b.Hp == 9 && b.TargetAnimationId == 2 && b.TouchingEntity == null && (b.PosX, b.PosY, b.PosZ) == d.BeanHome[i],
                $"{arc} tick {d.Tick}: the Beannoid {i} is dormant (sprite {b.SpriteType}, status {(int)b.Status}, life {b.Hp}, animation {b.TargetAnimationId}, touching {b.TouchingEntity != null}, at ({b.PosX / (double)Px:F2}, {b.PosY / (double)Px:F2}))");
        }
    }

    /// <summary>The lid is never touched by the bombs of the arcs that are not its own (lid_arcs.txt:1-9): present, status 2, 1786 down.</summary>
    private static void AssertLidAside(Run d, string arc)
    {
        var lid = d.Lid;
        Assert.True(lid == null || (lid.Status == EntityStatus.Normal && lid.TouchingEntity == null), $"{arc} tick {d.Tick}: the lid is not touched");
        Assert.False(FlagUp(1786), $"{arc} tick {d.Tick}: the flag 1786 stays down");
    }

    private static void AssertHeroLife(Run d, string arc, int expected) => Is(arc, d.Tick, "Alundra's life", expected, d.A.Hero.Hp);

    private static void AssertHeroAndBeansAside(Run d, string arc, int target, int heroLife = 10)
    {
        AssertHeroLife(d, arc, heroLife);
        AssertDormant(d, arc, target);
    }

    // ------------------------------------------------------------------------------------------------------------------ (b1) the Beannoid in one blast

    // The recoil lines, from the tick of D1 (D): the y of the Beannoid and its target animation (b1: K + 18 to K + 30; b4: K + 21 to K + 33). The x stays 540, the z 48.
    // The y follows the rule of the revision 1.4 of the plan, deduced from the key and not from a test output: the DLL keeps for the entities of the map the animation key of the last image (D-E19-13, ADR-0018,
    // "Arc values include the lag"), so the recoil starts one tick after the key: y(D) = 552 (still at its place), y(D + n) = key(D + n - 1) for n = 1 to 11 (554, 556, 558, 560, 561.25, 562.5, 563.75, 565, 566.25, 567.5, 568.75),
    // y(D + 12) = 569.0 = key(D + 12). The line 568.999985 of the key (D + 11) has no counterpart. The animations (5 then 7) stay those of the table at their tick: the animation column is independent of the y column. O-H3E2-1 carries the lag to the theme 4.
    private static readonly (double Y, int Animation)[] BeanRecoil =
    [
        (552.0, 5), (554.0, 5), (556.0, 5), (558.0, 5), (560.0, 7), (561.25, 7), (562.5, 7), (563.75, 7), (565.0, 7), (566.25, 7), (567.5, 7), (568.75, 7), (569.0, 7),
    ];

    /// <summary>The Beannoid in its death from the tick of D1 (<paramref name="d1"/>, relative to K) to its status 4 (<paramref name="status4"/>): the life 0, the recoil to the south, the animations 5, 7 then 6 (from <paramref name="six"/>), the status 2 up to the tick before the status 4.</summary>
    private static void AssertBeanDying(Run d, string arc, EntityScriptProxy bean, int d1, int six, int status4)
    {
        var rel = d.Rel;
        var n = rel - d1;
        Is(arc, d.Tick, "the Beannoid's life", 0, bean.Hp);
        Pix(arc, d.Tick, "the Beannoid's x", 540.0, 6, bean.PosX);
        Pix(arc, d.Tick, "the Beannoid's z", 48.0, 6, bean.PosZ);
        if (n < BeanRecoil.Length)
        {
            Pix(arc, d.Tick, "the Beannoid's y", BeanRecoil[n].Y, 6, bean.PosY);
            Is(arc, d.Tick, "the Beannoid's animation", BeanRecoil[n].Animation, bean.TargetAnimationId);
        }
        else
        {
            Pix(arc, d.Tick, "the Beannoid's y", 569.0, 6, bean.PosY);
            Is(arc, d.Tick, "the Beannoid's animation", rel >= six ? 6 : 7, bean.TargetAnimationId);
        }

        Is(arc, d.Tick, "the Beannoid's status", rel == status4 ? 4 : 2, (int)bean.Status);
    }

    /// <summary>
    /// (b1) b1_main_heroN.txt and bean_main_dllcontent.txt (the content the DLL draws at the creation, 0x47): Alundra in (540, 472, 96), the Beannoid of the record 1 at its pixel (540, 552, 48), the bomb born by the interface at the same pixel with the fuse reduced to 2.
    /// The status 3 at K = 4, the sound 46 at K + 1; the first contact at K + 17 (the life still 9), D1 at K + 18 (the life 0, the animation 5, the sound 65, the recoil to the south with the one-tick lag of D-E19-13, see BeanRecoil: 552 at D1, then 2 px per tick, 1,25 with the animation 7, to 569 at K + 30),
    /// the animation 6 and the sound 64 at K + 31, the status 4 at K + 40 with the sound 84, the break effect 8 and the object of the type 101 in (540, 569, 48), the slot free at K + 41, the bomb in the status 4 at K + 53 and free at K + 54; the other six Beannoids
    /// dormant at the life 9 and Alundra at 10 on every tick.
    /// </summary>
    [Fact]
    public void B1_TheBeannoideDies_InOneBlast_TickByTick()
    {
        using var d = new Run("b1", 540, 472, 6, 0, Birth.Interface, 540, 552, 48);
        var bean = d.Bean(BeanTarget)!;
        Assert.NotNull(bean);
        Assert.Equal(BeannoideAi.SpriteType, bean.SpriteType);
        Is("B1", 0, "the contents drawn at the creation (P22)", 0x47, bean.ContentsItemId);
        Assert.Null(d.Lid);
        for (var t = 1; t <= 58; t++)
        {
            d.Step();
            var rel = d.Rel;
            AssertHeroAndBeansAside(d, "B1", BeanTarget);
            AssertLidAside(d, "B1");
            var bomb = d.Bomb;
            if (t == 1)
            {
                Is("B1", t, "the bomb's status", 2, (int)bomb!.Status);
                Pix("B1", t, "the bomb's x", 540.0, 6, bomb.PosX);
                Pix("B1", t, "the bomb's y", 552.0, 6, bomb.PosY);
                Pix("B1", t, "the bomb's z", 48.0, 6, bomb.PosZ);
            }

            if (t == 4)
            {
                Is("B1", t, "K, the first tick of the status 3", 4, d.K ?? -1);
            }

            if (d.K == null)
            {
                continue;
            }

            // the bomb: the status 3 from K to K + 52, the status 4 at K + 53, free at K + 54.
            if (rel is >= 0 and <= 52)
            {
                Is("B1", t, "the bomb's status", 3, (int)bomb!.Status);
            }
            else if (rel == 53)
            {
                Is("B1", t, "the bomb's status", 4, (int)bomb!.Status);
            }
            else if (rel == 54)
            {
                Assert.True(bomb == null, $"B1 tick {t}: the bomb's slot is free");
            }

            // the Beannoid: the contact at K + 17 alone, D1 at K + 18, the status 4 at K + 40, the slot free at K + 41.
            if (rel <= 40)
            {
                Assert.True((bean.TouchingEntity != null) == (rel == 17), $"B1 tick {t} (K{rel:+0;-0;+0}): the contact is {bean.TouchingEntity != null}, {rel == 17} expected");
            }

            if (rel <= 17)
            {
                Is("B1", t, "the Beannoid's life", 9, bean.Hp);
                Is("B1", t, "the Beannoid's animation", 2, bean.TargetAnimationId);
                Pix("B1", t, "the Beannoid's x", 540.0, 6, bean.PosX);
                Pix("B1", t, "the Beannoid's y", 552.0, 6, bean.PosY);
            }
            else if (rel <= 40)
            {
                AssertBeanDying(d, "B1", bean, 18, 31, 40);
            }
            else if (rel == 41)
            {
                Assert.True(d.Bean(BeanTarget) == null, $"B1 tick {t}: the Beannoid's slot is free");
            }

            // the sounds: 46 at K + 1, 65 at K + 18, 64 at K + 31, 84 at K + 40, each at its tick only.
            foreach (var (sound, at) in new[] { (46, 1), (65, 18), (64, 31), (84, 40) })
            {
                Assert.True(d.SoundsAt(t).Contains(sound) == (rel == at), $"B1 tick {t} (K{rel:+0;-0;+0}): the sound {sound} {(rel == at ? "is asked" : "is not asked")}");
            }

            // the break effect 8 and the object of the type 101: at K + 40.
            if (rel < 40)
            {
                Is("B1", t, "the break effects 8", 0, d.Fx(8));
            }
            else if (rel == 40)
            {
                Is("B1", t, "the break effects 8", 1, d.Fx(8));
            }

            var objects = d.Born.Where(b => b.Tick >= d.K.Value).ToList();
            if (rel < 40)
            {
                Assert.True(objects.Count == 0, $"B1 tick {t}: no object is born before K + 40");
            }
            else
            {
                Assert.True(objects.Count == 1 && objects[0].Tick == d.K.Value + 40, $"B1 tick {t} (K{rel:+0;-0;+0}): one object, born at K + 40 ({objects.Count} born)");
                var o = objects[0].E;
                Is("B1", t, "the object's type", 101, o.SpriteType);
                if (rel == 40)
                {
                    Is("B1", t, "the object's status", 1, (int)o.Status);
                    Is("B1", t, "the object's kind (+0x274)", 1, o.Bytes[0]);
                    Pix("B1", t, "the object's x", 540.0, 2, o.PosX);
                    Pix("B1", t, "the object's y", 569.0, 2, o.PosY);
                    Pix("B1", t, "the object's z", 48.0, 2, o.PosZ);
                }
            }
        }

        Assert.Equal(58, d.Tick);
    }

    // ------------------------------------------------------------------------------------------------------------------ (b2) the edges of the zone

    /// <summary>
    /// (b2) bean/SUMMARY.txt:9-39, the fourteen lines of the table (Alundra to the north at (540, 472); the bomb = the Beannoid (540, 552) + (dx, dy)): touched, the contact at the tick of the line (K + 26, K + 24 for the north at -17) and D1 (the life 0) one tick later; untouched, no
    /// contact at any tick and the life 9 up to K + 60. Nothing else is read.
    /// </summary>
    [Theory]
    [InlineData("E33", 33, 0, 26)]
    [InlineData("E34", 34, 0, -1)]
    [InlineData("W33", -33, 0, 26)]
    [InlineData("W34", -34, 0, -1)]
    [InlineData("S22", 0, 22, 26)]
    [InlineData("S23", 0, 23, -1)]
    [InlineData("SE33S22", 33, 22, 26)]
    [InlineData("SW33S22", -33, 22, 26)]
    [InlineData("SE34S22", 34, 22, -1)]
    [InlineData("SW34S22", -34, 22, -1)]
    [InlineData("SE33S23", 33, 23, -1)]
    [InlineData("SW33S23", -33, 23, -1)]
    [InlineData("N17", 0, -17, 24)]
    [InlineData("N18", 0, -18, -1)]
    public void B2_TheEdgesOfTheZone(string line, int dx, int dy, int contact)
    {
        using var d = new Run("b2-" + line, 540, 472, 6, 0, Birth.Interface, 540 + dx, 552 + dy, 48);
        var bean = d.Bean(BeanTarget)!;
        Assert.NotNull(bean);
        var arc = "B2 " + line;
        for (var t = 1; t <= 64; t++)
        {
            d.Step();
            if (d.K == null)
            {
                continue;
            }

            var rel = d.Rel;
            if (contact < 0)
            {
                Assert.True(bean.TouchingEntity == null, $"{arc} tick {t} (K{rel:+0;-0;+0}): no contact");
                Is(arc, t, "the Beannoid's life", 9, bean.Hp);
                continue;
            }

            if (rel > contact + 20)
            {
                continue;
            }

            Assert.True((bean.TouchingEntity != null) == (rel == contact), $"{arc} tick {t} (K{rel:+0;-0;+0}): the contact is {bean.TouchingEntity != null}, {rel == contact} expected");
            Is(arc, t, "the Beannoid's life", rel <= contact ? 9 : 0, bean.Hp);
        }

        Assert.Equal(64, d.Tick);
        Assert.Equal(4, d.K);
    }

    // ------------------------------------------------------------------------------------------------------------------ (b4) the bomb 20 px west of the Beannoid

    /// <summary>
    /// (b4) the bomb 20 px west of the Beannoid (520, 552, 48), Alundra to the north (critic/bean_bomb_west20_heroN_A.txt): the contact at K + 20, D1 at K + 21 (the life 0), the recoil always to the south (the x stays 540; 2 px per tick with the animation 5 for K + 21 to K + 24, 1,25 from K + 25
    /// with the animation 7, to 569 at K + 33; the y carries the one-tick lag of D-E19-13, see BeanRecoil), the status 4 at K + 43, the slot free at K + 44 and the bomb free at K + 54.
    /// </summary>
    [Fact]
    public void B4_TheBombAt20PxWest_RecoilsToTheSouth()
    {
        using var d = new Run("b4", 540, 472, 6, 0, Birth.Interface, 520, 552, 48);
        var bean = d.Bean(BeanTarget)!;
        Assert.NotNull(bean);
        for (var t = 1; t <= 58; t++)
        {
            d.Step();
            if (d.K == null)
            {
                continue;
            }

            var rel = d.Rel;
            var bomb = d.Bomb;
            AssertHeroAndBeansAside(d, "B4", BeanTarget);
            AssertLidAside(d, "B4");
            if (rel <= 43)
            {
                Assert.True((bean.TouchingEntity != null) == (rel == 20), $"B4 tick {t} (K{rel:+0;-0;+0}): the contact is {bean.TouchingEntity != null}, {rel == 20} expected");
            }

            if (rel <= 20)
            {
                Is("B4", t, "the Beannoid's life", 9, bean.Hp);
                Pix("B4", t, "the Beannoid's x", 540.0, 6, bean.PosX);
                Pix("B4", t, "the Beannoid's y", 552.0, 6, bean.PosY);
            }
            else if (rel <= 43)
            {
                AssertBeanDying(d, "B4", bean, 21, 34, 43);
            }
            else if (rel == 44)
            {
                Assert.True(d.Bean(BeanTarget) == null, $"B4 tick {t}: the Beannoid's slot is free");
            }

            if (rel is >= 0 and <= 52)
            {
                Is("B4", t, "the bomb's status", 3, (int)bomb!.Status);
            }
            else if (rel == 53)
            {
                Is("B4", t, "the bomb's status", 4, (int)bomb!.Status);
            }
            else if (rel == 54)
            {
                Assert.True(bomb == null, $"B4 tick {t}: the bomb's slot is free");
            }
        }

        Assert.Equal(4, d.K);
    }

    // ------------------------------------------------------------------------------------------------------------------ (l1) the lid

    /// <summary>
    /// (l1) lid_arcs.txt:10 and the key of E20.h3a (OlenBombLidArcTests, k_w5_lid.txt): the lid 243 is born at the tick 1 in (480, 184, 80) and is placed in (476, 180, 80) from the tick 2 (B[6], C[2]), the flag 1786 down; Alundra in (100, 100), the bomb born by the interface 10 px south of the lid in
    /// (476, 190, 80), K = 4; the lid is touched at K + 17, its program D[1] (<c>0x87</c> at the pc 544) runs at K + 18 with the flag 1786 raised and the lid in the status 3, the status 4 comes at K + 19 with the sound 230 once and ONE break effect 11, the lid is out of the world at K + 20.
    /// </summary>
    [Fact]
    public void L1_TheLidIsDestroyedByTheBomb()
    {
        using var d = new Run("l1", 100, 100, 0, 0, Birth.Interface, 476, 190, 80);
        Assert.Null(d.Lid);
        Assert.False(FlagUp(1786));
        for (var t = 1; t <= 40; t++)
        {
            d.Step();
            var rel = d.Rel;
            var lid = d.Lid;
            var dOps = d.Ops.Where(o => o.Tick == t && o.I.Slot == ScriptHelper.ProgramDTouch).Select(o => (o.I.Opcode, o.I.Pc)).ToList();
            if (t == 1)
            {
                Assert.True(lid != null, "L1 tick 1: the lid is born");
                Is("L1", t, "the lid's status", 2, (int)lid!.Status);
                Pix("L1", t, "the lid's x", 480.0, 6, lid.PosX);
                Pix("L1", t, "the lid's y", 184.0, 6, lid.PosY);
                Pix("L1", t, "the lid's z", 80.0, 6, lid.PosZ);
            }

            if (t is >= 2 and <= 21)
            {
                Assert.True(lid != null, $"L1 tick {t}: the lid is in the world");
                Is("L1", t, "the lid's status", 2, (int)lid!.Status);
                Pix("L1", t, "the lid's x", 476.0, 6, lid.PosX);
                Pix("L1", t, "the lid's y", 180.0, 6, lid.PosY);
                Pix("L1", t, "the lid's z", 80.0, 6, lid.PosZ);
            }

            Assert.True((lid?.TouchingEntity != null) == (rel == 17), $"L1 tick {t} (K{rel:+0;-0;+0}): the lid's contact is {lid?.TouchingEntity != null}, {rel == 17} expected");
            Assert.True(dOps.Any(o => o.Opcode == 0x87 && o.Pc == 544) == (rel == 18), $"L1 tick {t} (K{rel:+0;-0;+0}): the opcode 0x87 of D[1] {(rel == 18 ? "runs" : "does not run")}");
            Assert.True(FlagUp(1786) == (rel >= 18), $"L1 tick {t} (K{rel:+0;-0;+0}): the flag 1786 is {(rel >= 18 ? "up" : "down")}");
            if (rel == 18)
            {
                Is("L1", t, "the lid's status", 3, (int)lid!.Status);
            }

            if (rel == 19)
            {
                Is("L1", t, "the lid's status", 4, (int)lid!.Status);
            }

            if (rel >= 20)
            {
                Assert.True(lid == null, $"L1 tick {t} (K{rel:+0;-0;+0}): the lid is out of the world");
            }

            Assert.True(d.SoundsAt(t).Count(s => s == 230) == (rel == 19 ? 1 : 0), $"L1 tick {t} (K{rel:+0;-0;+0}): the sound 230 {(rel == 19 ? "once" : "not asked")}");
            Is("L1", t, "the break effects 11", rel >= 19 ? 1 : 0, d.Fx(11));
            Assert.True(d.SoundsAt(t).Contains(46) == (rel == 1), $"L1 tick {t} (K{rel:+0;-0;+0}): the sound 46 {(rel == 1 ? "is asked" : "is not asked")}");
            AssertHeroLife(d, "L1", 10);
        }

        Assert.Equal(4, d.K);
    }

    // ------------------------------------------------------------------------------------------------------------------ (s1) and (h1) the rock of the 14, from the east

    private const int K = 245;

    /// <summary>The cell of the bush (12, 24) that the same bomb cuts near the rock.</summary>
    private const int BushColumn = 12, BushRow = 24;

    /// <summary>
    /// The two arcs of the rock (arc_rock_combined_A.txt, rock/rock_x*_*.txt, t0/table_b.md, t0/addendum-rev13.md), one tick per frame to <paramref name="last"/>: the throw of the key (Left held at the ticks 1 to 3, Circle at 4, Square at 50), the seed 0x12345678 posed at the end of the tick K = 245,
    /// the bomb at rest at the tick 72 and at K, the 0x95 sees the bomb at K + <paramref name="vu"/> (the Result 1 and the opcode 0x8E, the sway word 1 from that tick), the bush (12, 24) cut at K + <paramref name="bush"/> with no object, the child born at 0x8B at K + <paramref name="birth"/> in (228, 408, 144)
    /// and alone among the entities born from K on, 0x5B and 0x5E one tick later; <paramref name="life"/> is Alundra's life as a function of the tick relative to K (the last tick is the tick of the gain); for the arc of the wound, the child on the ground at K + 73 and 0x59 at K + 74.
    /// </summary>
    private static void PlayRock(Run d, string arc, int last, double bombAtK, int bombAtKDecimals, double bombAtRest, int vu, int bush, int birth, Func<int, int> life, bool wounded)
    {
        Assert.True(d.Cuttable(BushColumn, BushRow), $"{arc}: the bush (12, 24) is there at the start");
        var block = d.Block!;
        Assert.NotNull(block);
        for (var t = 1; t <= last; t++)
        {
            d.Step();
            var rel = t - K;
            AssertLidAside(d, arc);
            AssertDormant(d, arc, -1);
            if (t < K)
            {
                Assert.True(d.K == null, $"{arc} tick {t}: the bomb is not yet at the status 3");
            }

            if (t == 72)
            {
                var rest = d.Bomb!;
                Pix(arc, t, "the bomb at rest, x", bombAtRest, 5, rest.PosX);
                Pix(arc, t, "the bomb at rest, y", 408.0, 6, rest.PosY);
                // ADR-0026: the floor of the binary is T + 1, the one of the DLL is T: the 80.00001525878906 of the table (raw 5242881) reads 80.0 (raw 5242880), the value of the table minus one raw step.
                Pix(arc, t, "the bomb at rest, z", 80.0, 12, rest.PosZ);
            }

            if (t == K)
            {
                Is(arc, t, "K, the first tick of the status 3", K, d.K ?? -1);
                var bomb = d.Bomb!;
                Pix(arc, t, "the bomb at K, x", bombAtK, bombAtKDecimals, bomb.PosX);
                Pix(arc, t, "the bomb at K, y", 408.0, 6, bomb.PosY);
                Pix(arc, t, "the bomb at K, z", 80.0, 6, bomb.PosZ);
            }

            // the program of the rock: the Result of the 0x95 (0 until the tick it is seen, 1 at that tick), the sway, the opcodes.
            if (rel <= vu)
            {
                Is(arc, t, "the Result of the 0x95", rel == vu ? 1 : 0, block.EventProgramState.Result);
            }

            Is(arc, t, "the sway word", rel >= vu && rel < birth ? 1 : 0, CameraSway.Instance.Flag);
            Assert.True(d.OpAt(t, 0x8E) == (rel == vu), $"{arc} tick {t} (K{rel:+0;-0;+0}): the opcode 0x8E {(rel == vu ? "runs" : "does not run")}");
            Assert.True(d.OpAt(t, 0x8B) == (rel == birth), $"{arc} tick {t} (K{rel:+0;-0;+0}): the opcode 0x8B {(rel == birth ? "runs" : "does not run")}");
            Assert.True(d.OpAt(t, 0x5B) == (rel == birth + 1) && d.OpAt(t, 0x5E) == (rel == birth + 1), $"{arc} tick {t} (K{rel:+0;-0;+0}): the opcodes 0x5B and 0x5E {(rel == birth + 1 ? "run" : "do not run")}");

            // the bush (12, 24): cut at the tick of the table, and no object born by the cut.
            Assert.True(d.Cuttable(BushColumn, BushRow) == (rel < bush), $"{arc} tick {t} (K{rel:+0;-0;+0}): the bush (12, 24) is {(rel < bush ? "there" : "cut")}");

            // the child of the rock: born at 0x8B in (228, 408, 144), alone among the entities born from K on.
            var born = d.Born.Where(b => b.Tick >= K).ToList();
            if (rel < birth)
            {
                Assert.True(born.Count == 0 && d.Child == null, $"{arc} tick {t} (K{rel:+0;-0;+0}): nothing is born before the child ({born.Count})");
            }
            else
            {
                Assert.True(born.Count == 1 && born[0].Tick == K + birth && born[0].E.SpriteType == 115, $"{arc} tick {t} (K{rel:+0;-0;+0}): the child is the only entity born from K on ({born.Count})");
            }

            if (rel == birth)
            {
                var child = d.Child!;
                Assert.NotNull(child);
                Pix(arc, t, "the child at its birth, x", 228.0, 6, child.PosX);
                Pix(arc, t, "the child at its birth, y", 408.0, 6, child.PosY);
                Pix(arc, t, "the child at its birth, z", 144.0, 2, child.PosZ);
                Pix(arc, t, "the rock's block, z", 144.0, 6, block.PosZ);
            }

            if (wounded)
            {
                if (rel == 72)
                {
                    Is(arc, t, "the child on the ground", 0, d.Child!.IsOnGround);
                }

                if (rel == 73)
                {
                    var child = d.Child!;
                    Is(arc, t, "the child on the ground", 1, child.IsOnGround);
                    Pix(arc, t, "the child on the ground, x", 309.0, 6, child.PosX);
                    Pix(arc, t, "the child on the ground, y", 408.0, 6, child.PosY);
                    Pix(arc, t, "the child on the ground, z", 80.0, 6, child.PosZ);
                }

                Assert.True(d.OpAt(t, 0x59) == (rel == 74), $"{arc} tick {t} (K{rel:+0;-0;+0}): the opcode 0x59 of 0x8D {(rel == 74 ? "runs" : "does not run")}");

                // the walk (the key's hero path, two decimals), Left held at the ticks 320 to 326.
                if (t == 320)
                {
                    Pix(arc, t, "Alundra's x", 325.78, 2, d.A.Hero.PosX);
                }

                if (t == 321)
                {
                    Pix(arc, t, "Alundra's x", 323.34, 2, d.A.Hero.PosX);
                }

                if (t == 322)
                {
                    Pix(arc, t, "Alundra's x", 320.91, 2, d.A.Hero.PosX);
                }
            }

            Is(arc, t, "Alundra's life", life(rel), d.A.Hero.Hp);
        }

        Assert.Equal(last, d.Tick);
    }

    /// <summary>
    /// (s1) rock/rock_x324_hp5_nowalk.txt, arc_rock_combined_A.txt:5: Alundra at (324, 408) facing west, level 5, life 5 (PVmax 10), no walk: the bomb in (282,6562, 408, 80) at K and at rest in (283,40625, 408, 80,0 at the tick 72: the table's 80,0000153 minus one raw step, ADR-0026); the 0x95 sees the bomb at K + 25 (270, the Result 1, the sway 1);
    /// the bush (12, 24) is cut at K + 21 (266) with no object; the child is born at K + 50 (295) in (228, 408, 144), 0x5B and 0x5E run at K + 51; Alundra is never wounded (the life 5), the child is picked up in flight and the life goes from 5 to 7 at K + 76 (321), read on <c>Hero.Hp</c>:
    /// the last assertion (revision 1.3).
    /// </summary>
    [Fact]
    public void S1_TheRockFromTheEast_PicksTheChildUpInFlight()
    {
        using var d = new Run("s1", 324, 408, 5, 8, Birth.Thrown, 0, 0, 0, seed: 0x12345678, hp0: 5);
        Assert.Equal(5, d.A.Hero.Hp);
        PlayRock(d, "S1", K + 76, 282.6562, 4, 283.40625, vu: 25, bush: 21, birth: 50, life: rel => rel < 76 ? 5 : 7, wounded: false);
    }

    /// <summary>
    /// (h1) rock/rock_x300_walk_K74_K80.txt, arc_rock_combined_A.txt:2 (D-H3E-7): Alundra at (300, 408) facing west, level 5, life 10, the cloth armour 0x11 given, Left held at the ticks 320 to 326: the bomb in (274,0, 408, 80) at K and at rest in the same place at the tick 72; the 0x95 sees the bomb at K + 21
    /// (266, the Result 1, the sway 1) and Alundra is wounded at that tick, the life 10 to 5; the bush (12, 24) is cut at K + 25 with no object; the child is born at K + 46 (291) in (228, 408, 144), 0x5B and 0x5E run at K + 47, the child is on the ground in (309, 408, 80) at K + 73 (318), 0x8D passes
    /// at K + 74 (319, with 0x59); Alundra walks west (the x of the key at 320, 321, 322); the life goes from 5 to 7 at K + 77 (322), read on <c>Hero.Hp</c>: the last assertion (revision 1.3).
    /// </summary>
    [Fact]
    public void H1_Wounded_ThenThePickedUpHeart()
    {
        using var d = new Run("h1", 300, 408, 5, 8, Birth.Thrown, 0, 0, 0, seed: 0x12345678, gifts: [ClothArmour], walkFrom: 320, walkLength: 7);
        Assert.Equal(10, d.A.Hero.Hp);
        PlayRock(d, "H1", K + 77, 274.0, 6, 274.0, vu: 21, bush: 25, birth: 46, life: rel => rel < 21 ? 10 : (rel < 77 ? 5 : 7), wounded: true);
    }

    // ------------------------------------------------------------------------------------------------------------------ (g1) and (g2) the grass

    /// <summary>
    /// The grass (g_hero780_seed12345679.txt, g_hero780_seed12345678.txt, grass/SUMMARY.txt): Alundra at (780, 696, 16) facing west, the bomb born by the interface in (684, 696, 16), its status 3 forced and the seed posed at the end of the tick 5 = K; the seven Beannoids dormant, Alundra's life 10.
    /// The cell (28, 43) is cut at K + 18 with one draw and the sound 31, the cells (27, 42), (27, 44), (29, 42) at K + 21 (three more cuts, the sounds 31 three times); <paramref name="drawsAtK21"/> is the number of draws made by the cuts of K + 21; the number of steps of the generator from the posed seed is the
    /// ticks since K plus the draws so far (P18: 21 + d at K + 21, d = 5 and 4); the bomb is in the status 3 up to K + 52, in the status 4 at K + 53 and free at K + 54.
    /// </summary>
    private static void PlayGrass(Run d, string arc, int drawsAtK21, bool object101)
    {
        Assert.True(d.Cuttable(28, 43) && d.Cuttable(27, 42) && d.Cuttable(27, 44) && d.Cuttable(29, 42), $"{arc}: the four cells are cuttable at the start");
        Is(arc, 0, "the cuttable cells", 179, d.CuttableCount());
        for (var t = 1; t <= 59; t++)
        {
            d.Step();
            AssertHeroAndBeansAside(d, arc, -1);
            AssertLidAside(d, arc);
            if (t == 1)
            {
                Is(arc, t, "the bomb's status", 2, (int)d.Bomb!.Status);
                Pix(arc, t, "the bomb's x", 684.0, 6, d.Bomb!.PosX);
                Pix(arc, t, "the bomb's y", 696.0, 6, d.Bomb!.PosY);
                Pix(arc, t, "the bomb's z", 16.0, 6, d.Bomb!.PosZ);
            }

            if (t < 5)
            {
                Assert.True(d.K == null, $"{arc} tick {t}: the status 3 is forced at the end of the tick 5");
                continue;
            }

            var rel = d.Rel;
            if (t == 5)
            {
                Is(arc, t, "K", 5, d.K ?? -1);
            }

            var bomb = d.Bomb;
            if (rel is >= 0 and <= 52)
            {
                Is(arc, t, "the bomb's status", 3, (int)bomb!.Status);
            }
            else if (rel == 53)
            {
                Is(arc, t, "the bomb's status", 4, (int)bomb!.Status);
            }
            else if (rel == 54)
            {
                Assert.True(bomb == null, $"{arc} tick {t}: the bomb's slot is free");
            }

            // the cells.
            Assert.True(d.Cuttable(28, 43) == (rel < 18), $"{arc} tick {t} (K{rel:+0;-0;+0}): the cell (28, 43) is {(rel < 18 ? "there" : "cut")}");
            foreach (var (column, row) in new[] { (27, 42), (27, 44), (29, 42) })
            {
                Assert.True(d.Cuttable(column, row) == (rel < 21), $"{arc} tick {t} (K{rel:+0;-0;+0}): the cell ({column}, {row}) is {(rel < 21 ? "there" : "cut")}");
            }

            Is(arc, t, "the cuttable cells", rel < 18 ? 179 : (rel < 21 ? 178 : 175), d.CuttableCount());

            // the sounds: 46 at K + 1, 31 at K + 18, [84,] 31, 31, 31 at K + 21.
            if (rel == 1)
            {
                Assert.Equal(new[] { 46 }, d.SoundsAt(t).ToArray());
            }

            if (rel == 18)
            {
                Assert.Equal(new[] { 31 }, d.SoundsAt(t).ToArray());
            }

            if (rel == 21)
            {
                Assert.Equal(object101 ? new[] { 84, 31, 31, 31 } : new[] { 31, 31, 31 }, d.SoundsAt(t).ToArray());
            }

            // the generator: one step per frame, plus the draws of the cuts (1 at K + 18, drawsAtK21 more at K + 21).
            if (rel is >= 1 and <= 21)
            {
                var draws = rel < 18 ? 0 : (rel < 21 ? 1 : 1 + drawsAtK21);
                Is(arc, t, "the steps of the generator since the seed", rel + draws, d.StepsSinceTheSeed());
            }

            // the object of the type 101 at K + 21 (g1), nothing born from K on (g2).
            var born = d.Born.Where(b => b.Tick >= 5 + 1).ToList();
            if (object101 && rel >= 21)
            {
                Assert.True(born.Count == 1 && born[0].Tick == 5 + 21, $"{arc} tick {t} (K{rel:+0;-0;+0}): one object, born at K + 21 ({born.Count} born)");
                var o = born[0].E;
                Is(arc, t, "the object's type", 101, o.SpriteType);
                if (rel == 21)
                {
                    Is(arc, t, "the object's status", 1, (int)o.Status);
                    Is(arc, t, "the object's kind (+0x274)", 1, o.Bytes[0]);
                    Pix(arc, t, "the object's x", 660.0, 1, o.PosX);
                    Pix(arc, t, "the object's y", 680.0, 1, o.PosY);
                    Pix(arc, t, "the object's z", 16.0, 1, o.PosZ);
                }
            }
            else
            {
                Assert.True(born.Count == 0, $"{arc} tick {t} (K{rel:+0;-0;+0}): no object is born ({born.Count})");
            }
        }
    }

    [Fact]
    public void G1_TheGrassSeed12345679_GivesTheObject101()
    {
        using var d = new Run("g1", 780, 696, 1, 8, Birth.Forced, 684, 696, 16, seed: 0x12345679);
        PlayGrass(d, "G1", 4, object101: true);
    }

    [Fact]
    public void G2_TheGrassSeed12345678_GivesNoObject()
    {
        using var d = new Run("g2", 780, 696, 1, 8, Birth.Forced, 684, 696, 16, seed: 0x12345678);
        PlayGrass(d, "G2", 3, object101: false);
    }
}
