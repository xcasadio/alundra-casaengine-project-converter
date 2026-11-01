#nullable enable
using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Text.Json;
using Xunit;
using CasaEngine.Framework.Scene.Entities;
using Alundra.Ai;
using Alundra.Ai.Items;
using Alundra.Combat;
using Alundra.Entities;
using Alundra.Events;
using Alundra.Hero;
using Alundra.Maps;
using Alundra.Rendering.Effects;
using Alundra.Rng;
using Alundra.Session;
using Alundra.Tests.Audio;
using Alundra.Tests.Support;

namespace Alundra.Tests.Ai.Items;

/// <summary>
/// E20.h4f1 T1, phase A1 (docs/plan-e20-heros.md section 1.31.9, tests (t1), (k1), (k2), (c1), (c2) and the registrations of (e1); the signed words (t2) are in <c>TomeWordsTests</c>, the heal (h1) in <c>WaterTome1HealTests</c>, the birth and the life of an orb (e1) in <c>WaterTome1BirthTests</c>): the table of the pilot,
/// C75 (<c>0x8007BD8C</c>, the orb of the water tome 1) and the cancellation <c>0x80034C54</c>, on entities made by hand and on a registry of their own (the registry of production is not touched in the phase A1). The expected values are the vectors of the real code of the binary (2 323 comparable of C75, 338 of the cancellation), replayed word by word through the adapter of T0 (b)
/// (<c>t0/results.md</c> section 4: a pointer is a slot; the Z of the DLL is the binary's minus 1; the Circle is a halfword; the output arrays of the query are ignored), and hand cases next to them.
/// </summary>
[Collection(MusicPlayerSingletonCollection.Name)]
public sealed class WaterTome1AiTests : IDisposable
{
    private const ulong SentinelSeed = 0x5EED5EEDu;

    /// <summary>The word a push or a force holds before C75 runs: a value that is written is never this one, a value that is not written keeps it.</summary>
    private const int Intact = 0x5A5A5A5A;

    private const int Pixel = 1 << 16;
    private const int Orb = 19;

    public WaterTome1AiTests() => Reset();

    public void Dispose() => Reset();

    private static void Reset()
    {
        NativeEffects.CreatedForTests = null;
        GameState.Instance.ResetForTests();
        GameRandom.Reset();
    }

    // ------------------------------------------------------------------------------------------------------------------------------------------------------------------------
    // (t1) the table of the pilot against the executable.
    // ------------------------------------------------------------------------------------------------------------------------------------------------------------------------

    [Fact]
    public void T1_TheTable_IsTheExecutables_ThreeRecordsOfFourteenBytes_MeasuredWordForWord()
    {
        using var document = JsonDocument.Parse(File.ReadAllText(AnnexFiles.WaterTome1Annex("t1/table_exe.json")));
        var root = document.RootElement;
        Assert.Equal("a705f8dab665645af5dfaf8fb348c7926b5caa58", root.GetProperty("exe_sha1").GetString()); // ALUN_CD.EXE (France).
        Assert.Equal("0x80023544", root.GetProperty("address").GetString());
        var records = root.GetProperty("records").EnumerateArray().Select(r => r.EnumerateArray().Select(x => x.GetInt32()).ToArray()).ToList();
        Assert.Equal(4, records.Count);

        Assert.Equal(3, WaterTome1Ai.Table.Count);
        for (var i = 0; i < 3; i++)
        {
            var e = WaterTome1Ai.Table[i];
            Assert.Equal(records[i], new[] { e.Tick, e.P0, e.P1, e.P2, e.P3, e.Base, e.Duration });
        }

        // The fourth record is the sentinel: its tick is 0xFFFF (read signed, the loop of the pilot stops on it).
        Assert.Equal(WaterTome1Ai.TableSentinel, records[3][0]);
        Assert.Equal(0xFFFF, WaterTome1Ai.TableSentinel);
    }

    [Fact]
    public void T1_TheTable_HoldsTheTicks40_60_80_AndTheSameOrbitWords_TheBasesAreTheThirdsOfTheCircle()
    {
        Assert.Equal(new[] { 40, 60, 80 }, WaterTome1Ai.Table.Select(e => e.Tick).ToArray());
        Assert.All(WaterTome1Ai.Table, e => Assert.Equal((1024, 3072, 16, 7, 340), (e.P0, e.P1, e.P2, e.P3, e.Duration)));
        Assert.Equal(new[] { 0, 85, 170 }, WaterTome1Ai.Table.Select(e => e.Base).ToArray());
    }

    // ------------------------------------------------------------------------------------------------------------------------------------------------------------------------
    // Hand-made worlds.
    // ------------------------------------------------------------------------------------------------------------------------------------------------------------------------

    private static EntityScriptProxy Hero(int x = 100 * Pixel, int y = 90 * Pixel, int z = 5 * Pixel, int forceX = 0, int forceY = 0)
        => new()
        {
            Slot = 0,
            Status = EntityStatus.Normal,
            PosX = x,
            PosY = y,
            PosZ = z,
            ForceX = forceX,
            ForceY = forceY,
        };

    /// <summary>An orb in the slot 1 as the pilot leaves it at its birth (the first of the table: p0 1024, p1 3072, p2 16, p3 7, mode 1, radius 0, angle 24, duration 300), the sprite 19, the flags <c>0x32034</c>, the attack of the water (the type 9, the power 64).</summary>
    private static EntityScriptProxy NewOrb(int slot = 1, int x = 100 * Pixel, int y = 100 * Pixel, int z = 5 * Pixel)
    {
        var orb = new EntityScriptProxy
        {
            Slot = slot,
            Status = EntityStatus.Normal,
            SpriteType = Orb,
            Flags = 0x32034,
            PosX = x,
            PosY = y,
            PosZ = z,
            PreviousAdjustedForceX = Intact,
            PreviousAdjustedForceY = Intact,
            CurrentAttack = new BalanceAttack(9, 64),
        };
        TomeWords.Write274(orb, 1024);
        orb.DelayOrAngleOrEntityId = 3072;
        orb.ItemState = 16;
        TomeWords.WriteAiWord(orb, 0, 7);
        TomeWords.WriteAiWord(orb, 1, 1);
        TomeWords.WriteAiWord(orb, 2, 0);
        TomeWords.WriteAiWord(orb, 3, 24);
        TomeWords.WriteAiWord(orb, 4, 300);
        return orb;
    }

    private static EntityScriptProxy Enemy(int slot, int x, int y, uint flags = EntityFlags.ClassA)
        => new()
        {
            Slot = slot,
            Status = EntityStatus.Normal,
            Flags = flags,
            PosX = x,
            PosY = y,
            BalanceRecord = new BalanceRecord(0, 15, 0, new byte[11], Array.Empty<BalanceAttack>(), null),
        };

    /// <summary>One tick of C75 in the binary mode of the query (D-H4F1 table of the keys: the bound exclusive, the sort from three, the release as the binary does it), the Circle as given.</summary>
    private static void Tick(EntityScriptProxy orb, EntityScriptProxy hero, bool held = false, bool releaseOnce = false, params EntityScriptProxy[] others)
        => Tick(orb, hero, others, held, releaseOnce, inclusiveBound: false, sortThreshold: 3);

    private static void Tick(EntityScriptProxy orb, EntityScriptProxy hero, IEnumerable<EntityScriptProxy> others, bool held, bool releaseOnce, bool inclusiveBound, int sortThreshold)
    {
        var world = new List<EntityScriptProxy> { hero, orb };
        world.AddRange(others);
        WaterTome1Ai.OrbTick(orb, hero, world, world.Max(e => e.Slot) + 1, inclusiveBound, sortThreshold, held, releaseOnce);
    }

    private static int Radius(EntityScriptProxy orb) => TomeWords.ReadAiWord(orb, 2);

    private static int Mode(EntityScriptProxy orb) => TomeWords.ReadAiWord(orb, 1);

    private static int Angle(EntityScriptProxy orb) => TomeWords.ReadAiWord(orb, 3);

    private static int Duration(EntityScriptProxy orb) => TomeWords.ReadAiWord(orb, 4);

    private static (int X, int Y) Push(EntityScriptProxy orb) => (orb.PreviousAdjustedForceX, orb.PreviousAdjustedForceY);

    /// <summary>The draw below 32 of the generator seeded with <paramref name="seed"/>, by the multiply-high of the binary, independent of <see cref="EnemyHelpers.Below"/>; the generator is left as it was.</summary>
    private static int DrawBelow32(ulong seed)
    {
        var before = GameRandom.RandomSeed;
        GameRandom.RandomSeed = seed;
        var raw = (uint)GameRandom.Next();
        GameRandom.RandomSeed = before;
        return (int)(((ulong)raw * 32) >> 32);
    }

    /// <summary>The number of steps of the generator from <paramref name="from"/> to <paramref name="to"/> (at most 200), -1 when it is not reached.</summary>
    private static int Steps(uint from, uint to)
    {
        var before = GameRandom.RandomSeed;
        GameRandom.RandomSeed = from;
        for (var k = 0; k <= 200; k++)
        {
            if (unchecked((uint)GameRandom.RandomSeed) == to)
            {
                GameRandom.RandomSeed = before;
                return k;
            }

            GameRandom.Next();
        }

        GameRandom.RandomSeed = before;
        return -1;
    }

    /// <summary>A sheet whose <see cref="BalanceRecord.ByteAt"/> answers <paramref name="value"/> at <paramref name="offset"/> (2 to 13 are the bytes the query can read with a type of 0 to 11).</summary>
    private static BalanceRecord SheetWithByteAt(int offset, byte value)
    {
        Assert.InRange(offset, 2, 13);
        var responses = new byte[11];
        var maxHp = 0;
        if (offset == 2)
        {
            maxHp = value;
        }
        else
        {
            responses[offset - 3] = value;
        }

        return new BalanceRecord(0, 15, maxHp, responses, Array.Empty<BalanceAttack>(), null);
    }

    // ------------------------------------------------------------------------------------------------------------------------------------------------------------------------
    // The adapter of the vectors of C75 (T0 (b)): the orb, the hero (the slot 0) and the entities the real code read.
    // ------------------------------------------------------------------------------------------------------------------------------------------------------------------------

    private sealed class OrbCase
    {
        internal required WaterTome1Vectors.Vector Vector;
        internal required int OrbSlot;
        internal required EntityScriptProxy Orb;
        internal required EntityScriptProxy Hero;
        internal required SortedDictionary<int, EntityScriptProxy> Entities;
        internal required int Count;
        internal required bool Held;

        internal List<EntityScriptProxy> Born => Entities.Values.ToList();
    }

    private static OrbCase BuildOrb(WaterTome1Vectors.Vector v)
    {
        var orbSlot = FireTome1Vectors.SlotOf(v.Argument);
        var slots = new SortedSet<int> { 0, orbSlot };
        foreach (var address in v.Reads.Keys.Where(FireTome1Vectors.IsEntityWord))
        {
            slots.Add(FireTome1Vectors.SlotOf(address));
        }

        // The attack of the orb: the pointer +0x1C8 and the byte at it; the type of the query is its low nibble.
        var attackPointer = v.ReadWord(FireTome1Vectors.Word(orbSlot, 0x1C8));
        var attackRead = attackPointer != 0 && v.Read(attackPointer);
        var type = attackRead ? (int)(v.ReadWord(attackPointer) & 0xF) : 0;

        var entities = new SortedDictionary<int, EntityScriptProxy>();
        foreach (var slot in slots)
        {
            var proxy = new EntityScriptProxy
            {
                Slot = slot,
                Status = (EntityStatus)v.ReadInt(FireTome1Vectors.Word(slot, 0x10)),
                Flags = (uint)v.ReadInt(FireTome1Vectors.Word(slot, 0x6C)),
                HitAnimByte = v.ReadInt(FireTome1Vectors.Word(slot, 0xB4)),
                PosX = v.ReadInt(FireTome1Vectors.Word(slot, 0x114)),
                PosY = v.ReadInt(FireTome1Vectors.Word(slot, 0x118)),
                PosZ = v.ReadInt(FireTome1Vectors.Word(slot, 0x11C), 1) - 1, // the DLL's Z is the binary's minus 1.
                DamagedTickCounter = v.ReadInt(FireTome1Vectors.Word(slot, 0x1CC)),
                FrameCollisionTickCounter = v.ReadInt(FireTome1Vectors.Word(slot, 0x1D0)),
                PreviousAdjustedForceX = Intact,
                PreviousAdjustedForceY = Intact,
                ForceZ = Intact,
            };
            if (v.ReadWord(FireTome1Vectors.Word(slot, 0x20)) != 0)
            {
                proxy.BlockedByEntity = new Entity { Name = "blocker" };
            }

            var sheet = v.ReadWord(FireTome1Vectors.Word(slot, 0x1C4));
            if (sheet != 0)
            {
                // The only byte of the sheet the query reads is the one at sheet + type + 2.
                proxy.BalanceRecord = SheetWithByteAt(type + 2, (byte)v.ReadWord(sheet + type + 2));
            }

            entities[slot] = proxy;
        }

        var hero = entities[0];
        hero.ForceX = v.ReadInt(FireTome1Vectors.Word(0, 0xC4));
        hero.ForceY = v.ReadInt(FireTome1Vectors.Word(0, 0xC8));

        var orb = entities[orbSlot];
        orb.SpriteType = Orb;
        TomeWords.Write274(orb, v.ReadInt(FireTome1Vectors.Word(orbSlot, 0x274)));
        orb.DelayOrAngleOrEntityId = v.ReadInt(FireTome1Vectors.Word(orbSlot, 0x278));
        orb.ItemState = v.ReadInt(FireTome1Vectors.Word(orbSlot, 0x27C));
        for (var index = 0; index < 5; index++)
        {
            TomeWords.WriteAiWord(orb, index, v.ReadInt(FireTome1Vectors.Word(orbSlot, 0x280 + 4 * index)));
        }

        if (attackRead)
        {
            orb.CurrentAttack = new BalanceAttack((int)v.ReadWord(attackPointer), 0);
        }

        var seed = v.Read(FireTome1Vectors.GeneratorWord) ? (ulong)(uint)v.ReadWord(FireTome1Vectors.GeneratorWord) : SentinelSeed;
        GameRandom.RandomSeed = seed;
        return new OrbCase
        {
            Vector = v,
            OrbSlot = orbSlot,
            Orb = orb,
            Hero = hero,
            Entities = entities,
            Count = v.ReadInt(FireTome1Vectors.CountWord),
            Held = (v.ReadWord(WaterTome1Vectors.PadWord) & 0x20) != 0, // the halfword of the pad: the Circle is the bit 0x20.
        };
    }

    private static void RunAndCompare(WaterTome1Vectors.Vector v)
    {
        var c = BuildOrb(v);
        var label = $"C75 vector {v.Id} ({v.Kind})";
        var heroBefore = (c.Hero.PosX, c.Hero.PosY, c.Hero.PosZ, c.Hero.ForceX, c.Hero.ForceY);

        WaterTome1Ai.OrbTick(c.Orb, c.Hero, c.Born, c.Count, inclusiveBound: false, sortThreshold: 3, c.Held, releaseOnce: false);

        // The words of the orb: written by the real code (the last value) or as read (0 when the code did not read them).
        int Expected(int offset)
        {
            var word = FireTome1Vectors.Word(c.OrbSlot, offset);
            return v.Wrote(word) ? v.WroteInt(word) : v.ReadInt(word);
        }

        Assert.True(Expected(0x274) == TomeWords.Read274(c.Orb), $"{label}: +0x274 is {TomeWords.Read274(c.Orb)}, vector {Expected(0x274)}");
        Assert.True(Expected(0x278) == c.Orb.DelayOrAngleOrEntityId, $"{label}: +0x278 is {c.Orb.DelayOrAngleOrEntityId}, vector {Expected(0x278)}");
        Assert.True(Expected(0x27C) == c.Orb.ItemState, $"{label}: +0x27C is {c.Orb.ItemState}, vector {Expected(0x27C)}");
        for (var index = 0; index < 5; index++)
        {
            Assert.True(Expected(0x280 + 4 * index) == TomeWords.ReadAiWord(c.Orb, index), $"{label}: +0x{0x280 + 4 * index:X} is {TomeWords.ReadAiWord(c.Orb, index)}, vector {Expected(0x280 + 4 * index)}");
        }

        // The push (+0xCC, +0xD0), the Z force (+0xB8) and the flags (+0x6C): written or intact.
        var pushX = FireTome1Vectors.Word(c.OrbSlot, 0xCC);
        var pushY = FireTome1Vectors.Word(c.OrbSlot, 0xD0);
        Assert.True(v.Wrote(pushX) == v.Wrote(pushY), $"{label}: the two words of the push are written together");
        var expectedX = v.Wrote(pushX) ? v.WroteInt(pushX) : Intact;
        var expectedY = v.Wrote(pushY) ? v.WroteInt(pushY) : Intact;
        Assert.True(expectedX == c.Orb.PreviousAdjustedForceX && expectedY == c.Orb.PreviousAdjustedForceY, $"{label}: push ({c.Orb.PreviousAdjustedForceX}, {c.Orb.PreviousAdjustedForceY}), vector ({expectedX}, {expectedY})");
        var forceZ = FireTome1Vectors.Word(c.OrbSlot, 0xB8);
        Assert.True((v.Wrote(forceZ) ? v.WroteInt(forceZ) : Intact) == c.Orb.ForceZ, $"{label}: Z force {c.Orb.ForceZ}");
        Assert.True(Expected(0x6C) == unchecked((int)c.Orb.Flags), $"{label}: flags {c.Orb.Flags:X}, vector {Expected(0x6C):X}");

        // The generator (the machine has 32 bits of state) and the nothing-else-moved: the hero, the positions and the statuses.
        var expectedSeed = v.Wrote(FireTome1Vectors.GeneratorWord) ? (uint)v.WroteWord(FireTome1Vectors.GeneratorWord) : v.Read(FireTome1Vectors.GeneratorWord) ? (uint)v.ReadWord(FireTome1Vectors.GeneratorWord) : (uint)SentinelSeed;
        Assert.True(expectedSeed == unchecked((uint)GameRandom.RandomSeed), $"{label}: generator {unchecked((uint)GameRandom.RandomSeed):X}, vector {expectedSeed:X}");
        Assert.True(heroBefore == (c.Hero.PosX, c.Hero.PosY, c.Hero.PosZ, c.Hero.ForceX, c.Hero.ForceY), $"{label}: the hero moved");
        foreach (var (slot, entity) in c.Entities)
        {
            Assert.True(v.ReadInt(FireTome1Vectors.Word(slot, 0x10)) == (int)entity.Status, $"{label}: status of {slot}");
            Assert.True(v.ReadInt(FireTome1Vectors.Word(slot, 0x114)) == entity.PosX && v.ReadInt(FireTome1Vectors.Word(slot, 0x118)) == entity.PosY, $"{label}: position of {slot}");
        }
    }

    // ------------------------------------------------------------------------------------------------------------------------------------------------------------------------
    // (k1) C75 in the binary mode against the 2 323 comparable vectors.
    // ------------------------------------------------------------------------------------------------------------------------------------------------------------------------

    [Fact]
    public void K1_C75_InTheBinaryMode_TheTwoThousandThreeHundredAndTwentyThreeComparableVectors_AreReplayed_OrbitReleaseAndFlight_TheAimedAndTheRandomDirection_TheCornerAndTheRangeIncluded()
    {
        var all = WaterTome1Vectors.Orb();
        var vectors = all.Where(v => !v.BinaryOnly).ToList();

        Assert.Equal(4050, all.Count);
        Assert.Equal(2323, vectors.Count);
        foreach (var v in vectors)
        {
            RunAndCompare(v);
        }

        // Both sides of every front are in the sample (counted on the files, T0).
        Assert.Equal(new[] { "flight", "orbit", "release", "release-range" }, vectors.Select(v => v.Kind!).Distinct().OrderBy(k => k).ToArray());
        Assert.Equal(1014, vectors.Count(v => v.Kind == "orbit"));
        Assert.Equal(424, vectors.Count(v => v.Kind == "flight"));
        Assert.Equal(835, vectors.Count(v => v.Kind == "release"));
        Assert.Equal(50, vectors.Count(v => v.Kind == "release-range")); // the 120 px edge, both sides.

        bool Released(WaterTome1Vectors.Vector v) => v.Wrote(FireTome1Vectors.Word(FireTome1Vectors.SlotOf(v.Argument), 0x278)) && v.Wrote(FireTome1Vectors.Word(FireTome1Vectors.SlotOf(v.Argument), 0x274)) && v.Wrote(FireTome1Vectors.Word(FireTome1Vectors.SlotOf(v.Argument), 0x6C));
        var released = vectors.Where(Released).ToList();
        var aimed = released.Where(v => !v.Wrote(FireTome1Vectors.GeneratorWord)).ToList(); // an aimed release draws no number.
        Assert.Equal(515, released.Count); // the duration reached zero: 484 of the kinds release and release-range, 31 of the kind orbit (its last tick of the orbit).
        Assert.Equal(231, aimed.Count);
        Assert.Equal(200, aimed.Count(v => v.Kind is "release" or "release-range")); // T0's 200 aimed vectors (the key below 0x3840, signed), 16 of them by range.
        Assert.Equal(16, aimed.Count(v => v.Kind == "release-range"));
        Assert.Equal(284, released.Count(v => v.Wrote(FireTome1Vectors.GeneratorWord))); // the random direction: no result or a result too far.

        // The corner (-32 768 px on both axes): the key is 2^31, negative as an int, and the target is kept (two vectors, both aimed).
        var corner = new List<int>();
        foreach (var v in released)
        {
            var c = BuildOrb(v);
            if (c.Entities.Values.Any(e => e.Slot >= 1 && e.Slot != c.OrbSlot && unchecked(e.PosX - c.Orb.PosX) == int.MinValue && unchecked(e.PosY - c.Orb.PosY) == int.MinValue))
            {
                corner.Add(v.Id);
                Assert.False(v.Wrote(FireTome1Vectors.GeneratorWord), $"vector {v.Id}: the corner is aimed");
            }
        }

        Assert.Equal(new[] { 4030, 4031 }, corner.ToArray());
    }

    // ------------------------------------------------------------------------------------------------------------------------------------------------------------------------
    // (k2) the named cases.
    // ------------------------------------------------------------------------------------------------------------------------------------------------------------------------

    [Fact]
    public void K2_TheRadiusGrowsBy80UntilTheFirstTarget_ThenBy16_TurnsAtTheEnd_AndComesBackBy16_TheModeFlipsAtEachEnd()
    {
        var hero = Hero();
        var orb = NewOrb();
        var radius = new List<int> { Radius(orb) };
        var mode = new List<int> { Mode(orb) };
        for (var tick = 1; tick <= 270; tick++)
        {
            Tick(orb, hero);
            radius.Add(Radius(orb));
            mode.Add(Mode(orb));
        }

        // Born with the mode 1 (the target p1 = 3072): below p0 = 1024 the step is 16 + 64 = 80.
        Assert.Equal(80, radius[1]);
        Assert.Equal(960, radius[12]);
        Assert.Equal(1040, radius[13]); // 13 * 80, the first value above p0.
        Assert.Equal(1056, radius[14]); // then 16 per tick.
        Assert.Equal(3056, radius[139]);
        Assert.Equal((3072, 0), (radius[140], mode[140])); // the arrival: the radius is set to the target and the mode is flipped.
        Assert.Equal(1, mode[139]);
        Assert.Equal(3056, radius[141]); // the way back, by 16 (the target p0 is the one of the mode 0).
        Assert.Equal(1040, radius[267]);
        Assert.Equal((1024, 1), (radius[268], mode[268]));
        Assert.Equal(1040, radius[269]); // out again, 16 per tick (the radius is not below p0 any more).
        Assert.Equal(1056, radius[270]);
    }

    [Theory]
    [InlineData(250, 1)] // 257 & 255.
    [InlineData(249, 0)] // 256 & 255.
    [InlineData(24, 31)] // no wrap.
    [InlineData(200, 207)] // the high bit of the byte is kept: 0xFF, not 0x7F.
    [InlineData(255, 6)]
    public void K2_TheAngleAdvancesByTheStep_AndIsMaskedTo255(int before, int after)
    {
        var orb = NewOrb();
        TomeWords.WriteAiWord(orb, 3, before);

        Tick(orb, Hero());

        Assert.Equal(after, Angle(orb));
    }

    [Fact]
    public void K2_ThePush_IsTheEllipse3To2_TheSineOnXTimes3_TheCosineOnYTimes2_WithTheForceOfTheHeroAndTheDifferenceOfTheOrigins()
    {
        // The angle after the tick is 64 (sin 256, cos 0): the radius after the tick is 80.
        var hero = Hero(x: 120 * Pixel, y: 80 * Pixel, forceX: 5000, forceY: -7000);
        var orb = NewOrb(x: 100 * Pixel, y: 110 * Pixel);
        TomeWords.WriteAiWord(orb, 3, 57);

        Tick(orb, hero);

        Assert.Equal((64, 80), (Angle(orb), Radius(orb)));
        Assert.Equal((hero.PosX + 3 * 256 * 80 + 5000 - orb.PosX, hero.PosY + 2 * 0 * 80 - 7000 - orb.PosY), Push(orb));

        // The angle after the tick is 0 (sin 0, cos 256).
        var other = NewOrb(x: 100 * Pixel, y: 110 * Pixel);
        TomeWords.WriteAiWord(other, 3, 249);

        Tick(other, hero);

        Assert.Equal((0, 80), (Angle(other), Radius(other)));
        Assert.Equal((hero.PosX + 3 * 0 * 80 + 5000 - other.PosX, hero.PosY + 2 * 256 * 80 - 7000 - other.PosY), Push(other));
    }

    [Fact]
    public void K2_ThePushIsAnAssignment_NeverAnAccumulation_AndTheForceOfTheOrbIsLeftAlone()
    {
        var hero = Hero();
        var orb = NewOrb();
        orb.PreviousAdjustedForceX = 1000;
        orb.PreviousAdjustedForceY = -1000;
        orb.ForceX = 77;
        orb.ForceY = -88;

        Tick(orb, hero);
        var first = Push(orb);
        Tick(orb, hero);

        Assert.NotEqual((1000, -1000), first);
        Assert.NotEqual(first, Push(orb)); // the second tick has a new radius and angle: a new value, not a sum.
        Assert.Equal((77, -88), (orb.ForceX, orb.ForceY));
        Assert.Equal((100 * Pixel, 100 * Pixel), (orb.PosX, orb.PosY)); // the orb is not moved by C75: the physics of the same tick consumes the push.
    }

    [Fact]
    public void K2_TheZForce_FollowsTheZOfTheHero_PlusEightPixels()
    {
        var orb = NewOrb(z: 3 * Pixel);

        Tick(orb, Hero(z: 10 * Pixel));

        Assert.Equal(10 * Pixel - 3 * Pixel + 0x80000, orb.ForceZ);
    }

    [Fact]
    public void K2_TheCircleHeld_FreezesTheDuration_NextToTheCircleReleasedThatCountsItDown()
    {
        var held = NewOrb();
        var released = NewOrb();

        Tick(held, Hero(), held: true);
        Tick(released, Hero(), held: false);

        Assert.Equal(300, Duration(held)); // frozen: the orb keeps its orbit.
        Assert.Equal(80, Radius(held));
        Assert.Equal(299, Duration(released));
        Assert.Equal(80, Radius(released));
        for (var tick = 0; tick < 20; tick++)
        {
            Tick(held, Hero(), held: true);
        }

        Assert.Equal(300, Duration(held));
    }

    [Fact]
    public void K2_TheLastTickOfTheOrbit_TheCircleHeldOnTheLastOne_KeepsTheOrbit_TheCircleReleasedReleasesIt()
    {
        var kept = NewOrb();
        TomeWords.WriteAiWord(kept, 4, 1);
        var gone = NewOrb();
        TomeWords.WriteAiWord(gone, 4, 1);
        GameRandom.RandomSeed = SentinelSeed;

        Tick(kept, Hero(), held: true);
        Tick(gone, Hero(), held: false);

        Assert.Equal((1, 80), (Duration(kept), Radius(kept))); // still orbiting.
        Assert.Equal(0x32034u, kept.Flags);
        Assert.Equal(0, Duration(gone)); // released.
        Assert.Equal(0x32134u, gone.Flags);
    }

    // ---- the release ----

    private static EntityScriptProxy ReadyToRelease()
    {
        var orb = NewOrb();
        TomeWords.WriteAiWord(orb, 4, 1); // one tick left: the decrement brings it to 0, the release.
        return orb;
    }

    [Fact]
    public void K2_TheRelease_AimsAtTheFirstResultOnly_ALongOneInFrontOfACloseOne_DrawsALuckyDirection_NextToTheCloseOneFirstThatIsAimed()
    {
        // The binary mode of the query keeps the order of the slots for two results (the sort from three): the far enemy of the slot 2 comes first.
        var hero = Hero();
        const ulong seed = 0x2468ACE1;
        var random = DrawBelow32(seed);
        var near = Enemy(3, 100 * Pixel + 20 * Pixel, 100 * Pixel);
        var far = Enemy(2, 100 * Pixel + 130 * Pixel, 100 * Pixel);
        Assert.NotEqual(24, random); // precondition: the lucky direction is not the east, where the close enemy stands.
        var orb = ReadyToRelease();
        GameRandom.RandomSeed = seed;

        Tick(orb, hero, false, false, far, near);

        Assert.Equal(1, Steps((uint)seed, unchecked((uint)GameRandom.RandomSeed))); // one draw.
        Assert.Equal((AnimationTables.OffsetXList[random] << 8, AnimationTables.OffsetYList[random] << 8), (TomeWords.Read274(orb), orb.DelayOrAngleOrEntityId));

        // Next to it: the close one first (the slot 2): aimed, east (24), no draw.
        var aimed = ReadyToRelease();
        GameRandom.RandomSeed = seed;
        var first = Enemy(2, 100 * Pixel + 20 * Pixel, 100 * Pixel);
        var second = Enemy(3, 100 * Pixel + 130 * Pixel, 100 * Pixel);

        Tick(aimed, hero, false, false, first, second);

        Assert.Equal(0, Steps((uint)seed, unchecked((uint)GameRandom.RandomSeed)));
        Assert.Equal((AnimationTables.OffsetXList[24] << 8, AnimationTables.OffsetYList[24] << 8), (TomeWords.Read274(aimed), aimed.DelayOrAngleOrEntityId));
    }

    [Theory]
    [InlineData(120, 0, false)] // the key 14 400 = 0x3840: it does not pass.
    [InlineData(0, 120, false)]
    [InlineData(119, 0, true)] // 14 161: it passes.
    [InlineData(0, -119, true)]
    [InlineData(84, 84, true)] // 14 112.
    [InlineData(85, 85, false)] // 14 450.
    [InlineData(120, 1, false)] // 14 401.
    public void K2_TheKeyOf120PixelsExactly_DoesNotPass_NextToASmallerKeyThatDoes(int dx, int dy, bool aimed)
    {
        var hero = Hero();
        var orb = ReadyToRelease();
        var target = Enemy(2, orb.PosX + dx * Pixel, orb.PosY + dy * Pixel);
        const ulong seed = 0x13579BDF;
        GameRandom.RandomSeed = seed;

        Tick(orb, hero, false, false, target);

        var draws = Steps((uint)seed, unchecked((uint)GameRandom.RandomSeed));
        Assert.Equal(aimed ? 0 : 1, draws);
        var direction = aimed ? (int)ScriptHelper.GetDirectionToTarget(dx * Pixel, dy * Pixel) : DrawBelow32(seed);
        Assert.Equal((AnimationTables.OffsetXList[direction] << 8, AnimationTables.OffsetYList[direction] << 8), (TomeWords.Read274(orb), orb.DelayOrAngleOrEntityId));
    }

    [Fact]
    public void K2_TheCorner_DifferencesIntMinValuePlusOneOnBothAxes_TheKeyIs2To31_NegativeAsAnInt_TheTargetIsKept_NoDraw()
    {
        var hero = Hero();
        var orb = ReadyToRelease();
        orb.PosX = 0x40000000;
        orb.PosY = 0x40000000;
        var target = Enemy(2, unchecked(orb.PosX + (int.MinValue + 1)), unchecked(orb.PosY + (int.MinValue + 1)));
        Assert.Equal(int.MinValue, TargetQuery.DistanceKey(orb, target)); // 2^31, negative as an int.
        const ulong seed = 0x13579BDF;
        GameRandom.RandomSeed = seed;

        Tick(orb, hero, false, false, target);

        var direction = (int)ScriptHelper.GetDirectionToTarget(int.MinValue + 1, int.MinValue + 1);
        Assert.Equal(0, Steps((uint)seed, unchecked((uint)GameRandom.RandomSeed)));
        Assert.Equal((AnimationTables.OffsetXList[direction] << 8, AnimationTables.OffsetYList[direction] << 8), (TomeWords.Read274(orb), orb.DelayOrAngleOrEntityId));
    }

    [Fact]
    public void K2_TheRelease_WithoutAnyResult_DrawsOneNumberBelow32_NextToAResultThatDrawsNone()
    {
        const ulong seed = 0x0BADF00D;
        var empty = ReadyToRelease();
        GameRandom.RandomSeed = seed;

        Tick(empty, Hero());

        var direction = DrawBelow32(seed);
        Assert.Equal(1, Steps((uint)seed, unchecked((uint)GameRandom.RandomSeed)));
        Assert.Equal((AnimationTables.OffsetXList[direction] << 8, AnimationTables.OffsetYList[direction] << 8), (TomeWords.Read274(empty), empty.DelayOrAngleOrEntityId));

        var withOne = ReadyToRelease();
        GameRandom.RandomSeed = seed;
        Tick(withOne, Hero(), false, false, Enemy(2, withOne.PosX + 10 * Pixel, withOne.PosY));
        Assert.Equal(0, Steps((uint)seed, unchecked((uint)GameRandom.RandomSeed)));
    }

    [Fact]
    public void K2_TheRelease_OnlyTargetsTheEnemiesOfTheClassA_TheQueryIsAskedTheTypeOfTheAttackOfTheOrb()
    {
        var orb = ReadyToRelease();
        var classB = Enemy(2, orb.PosX + 10 * Pixel, orb.PosY, EntityFlags.ClassB);
        const ulong seed = 0x13579BDF;
        GameRandom.RandomSeed = seed;

        Tick(orb, Hero(), false, false, classB);

        Assert.Equal(1, Steps((uint)seed, unchecked((uint)GameRandom.RandomSeed))); // nobody to aim at: a lucky direction.
    }

    [Fact]
    public void K2_TheRelease_TheMaskOfTheQueryIsTheClassABitAlone_AnEntityOfTheBit4WithoutTheClassABitIsNotAimedAt_NextToTheClassAThatIs()
    {
        const ulong seed = 0x13579BDF;

        var orb = ReadyToRelease();
        var hitsClassA = Enemy(2, orb.PosX + 10 * Pixel, orb.PosY, EntityFlags.HitsClassA);
        GameRandom.RandomSeed = seed;
        Tick(orb, Hero(), false, false, hitsClassA);
        Assert.Equal(1, Steps((uint)seed, unchecked((uint)GameRandom.RandomSeed))); // the bit 4 alone does not pass the mask: a lucky direction.

        var next = ReadyToRelease();
        var classA = Enemy(2, next.PosX + 10 * Pixel, next.PosY, EntityFlags.ClassA | EntityFlags.HitsClassA);
        GameRandom.RandomSeed = seed;
        Tick(next, Hero(), false, false, classA);
        Assert.Equal(0, Steps((uint)seed, unchecked((uint)GameRandom.RandomSeed))); // the bit 1 passes: aimed, no number drawn.
    }

    [Fact]
    public void K2_TheRelease_RaisesTheFlagsBy0x2130_SetsTheZForceTo0xA0000_AndPushesTheFlightAtTheSameTick()
    {
        var orb = ReadyToRelease();
        orb.ForceZ = 1234;

        Tick(orb, Hero(), false, false, Enemy(2, orb.PosX + 50 * Pixel, orb.PosY));

        Assert.Equal(0x32034u | 0x2130u, orb.Flags);
        Assert.Equal(0x32134u, orb.Flags);
        Assert.Equal(0xA0000, orb.ForceZ);
        Assert.Equal(AnimationTables.OffsetXList[24] << 8, TomeWords.Read274(orb));
        Assert.Equal((TomeWords.Read274(orb), orb.DelayOrAngleOrEntityId), Push(orb)); // the flight is the same call: the push is the velocity.
        Assert.Equal(0, Duration(orb)); // the binary mode leaves the duration at 0.
        Assert.Equal((EntityStatus.Normal, 5 * Pixel), (orb.Status, orb.PosZ));
    }

    [Fact]
    public void K2_TheFlight_CopiesTheVelocityIntoThePush_AtEveryTick_AndDrawsNothing()
    {
        var orb = NewOrb();
        TomeWords.WriteAiWord(orb, 4, -5);
        TomeWords.Write274(orb, 181760);
        orb.DelayOrAngleOrEntityId = -50176;
        orb.Flags = 0x32134;
        orb.ForceZ = 4321;
        const ulong seed = 0x13579BDF;
        GameRandom.RandomSeed = seed;

        Tick(orb, Hero());
        Tick(orb, Hero());

        Assert.Equal((181760, -50176), Push(orb));
        Assert.Equal(0, Steps((uint)seed, unchecked((uint)GameRandom.RandomSeed)));
        Assert.Equal((0x32134u, 4321), (orb.Flags, orb.ForceZ)); // neither the flags nor the Z force are written again.
        Assert.Equal(-7, Duration(orb)); // the duration keeps counting down.
        Assert.Equal((0, 7, 24), (Radius(orb), TomeWords.ReadAiWord(orb, 0), Angle(orb))); // no orbit.
    }

    [Fact]
    public void K2_ReleaseOnce_WritesMinusOneAtTheRelease_SoTheCircleHeldAfterwardsDoesNotReleaseAgain_NextToTheBinaryThatDoes()
    {
        const ulong seed = 0x13579BDF;

        // The binary: the duration stays 0 and the Circle held does not count it down: the next tick releases again (a new number, the Z force reset).
        var binary = ReadyToRelease();
        GameRandom.RandomSeed = seed;
        Tick(binary, Hero(), false, releaseOnce: false);
        Assert.Equal(0, Duration(binary));
        binary.ForceZ = 4321;
        Tick(binary, Hero(), held: true, releaseOnce: false);
        Assert.Equal(0, Duration(binary));
        Assert.Equal(0xA0000, binary.ForceZ);
        Assert.Equal(2, Steps((uint)seed, unchecked((uint)GameRandom.RandomSeed)));

        // The corrected release: -1 is written, the Circle held afterwards leaves the flight alone.
        var once = ReadyToRelease();
        GameRandom.RandomSeed = seed;
        Tick(once, Hero(), false, releaseOnce: true);
        Assert.Equal(-1, Duration(once));
        once.ForceZ = 4321;
        Tick(once, Hero(), held: true, releaseOnce: true);
        Assert.Equal(-1, Duration(once));
        Assert.Equal(4321, once.ForceZ);
        Assert.Equal(1, Steps((uint)seed, unchecked((uint)GameRandom.RandomSeed))); // the one release only.
        Assert.Equal((TomeWords.Read274(once), once.DelayOrAngleOrEntityId), Push(once));
    }

    [Fact]
    public void K2_TheOrbitTouchesNeitherTheHeroNorTheOthers_TheRelease_NeitherTheirStatusNorTheirPosition()
    {
        var hero = Hero(forceX: 3, forceY: 4);
        var enemy = Enemy(2, 130 * Pixel, 100 * Pixel);
        var orb = NewOrb();

        Tick(orb, hero, false, false, enemy);
        var released = ReadyToRelease();
        Tick(released, hero, false, false, enemy);

        Assert.Equal((100 * Pixel, 90 * Pixel, 5 * Pixel, 3, 4), (hero.PosX, hero.PosY, hero.PosZ, hero.ForceX, hero.ForceY));
        Assert.Equal((EntityStatus.Normal, 130 * Pixel, 100 * Pixel, 0), (enemy.Status, enemy.PosX, enemy.PosY, enemy.PreviousAdjustedForceX));
        Assert.Equal((80, 0x32134u), (Radius(orb), released.Flags)); // and the two orbs did act.
    }

    // ---- the handler of the registry (the production overload) ----

    private static PickupHost HostWith(EntityScriptProxy hero, params EntityScriptProxy[] others)
    {
        var host = new PickupHost { Hero = hero };
        host.Spawned.Add(hero);
        host.Spawned.AddRange(others);
        return host;
    }

    [Fact]
    public void K3_TheRegisteredHandler_TakesTheHeroOfTheWorldAndTheCircleOfTheState_TheOrbitIsThePortOfTheBinary()
    {
        var registry = new NativeSpriteRegistry();
        using var registration = WaterTome1Ai.Register(registry);
        var hero = Hero(forceX: 5000, forceY: -7000);
        var orb = NewOrb();
        var host = HostWith(hero, orb);
        var state = new GameState();
        Assert.True(registry.TryGet(ScriptHelper.ProgramCTick, 75, Orb, out var handler));

        state.TickPad.Update(0);
        handler!(orb, host, state);
        Assert.Equal((80, 299), (Radius(orb), Duration(orb)));

        state.TickPad.Update(PadState.Circle);
        handler(orb, host, state);
        Assert.Equal((160, 299), (Radius(orb), Duration(orb))); // the Circle is held: the duration is frozen.
        Assert.Equal(hero.PosX + 3 * SpellSineTable.Sin[Angle(orb)] * 160 + 5000 - orb.PosX, orb.PreviousAdjustedForceX);
    }

    [Fact]
    public void K3_TheRegisteredHandler_UsesTheSettingsOfProduction_TheNearestFirstAndTheReleaseOnce()
    {
        var registry = new NativeSpriteRegistry();
        using var registration = WaterTome1Ai.Register(registry);
        var hero = Hero();
        var orb = ReadyToRelease();
        // The far enemy has the lower slot: the binary mode would aim at it (and draw); the production sort puts the near one first (P19).
        var far = Enemy(2, orb.PosX + 130 * Pixel, orb.PosY);
        var near = Enemy(3, orb.PosX + 20 * Pixel, orb.PosY);
        var host = HostWith(hero, orb, far, near);
        const ulong seed = 0x13579BDF;
        GameRandom.RandomSeed = seed;
        Assert.True(registry.TryGet(ScriptHelper.ProgramCTick, 75, Orb, out var handler));

        var state = new GameState();
        state.TickPad.Update(0);
        handler!(orb, host, state);

        Assert.Equal(0, Steps((uint)seed, unchecked((uint)GameRandom.RandomSeed)));
        Assert.Equal(AnimationTables.OffsetXList[24] << 8, TomeWords.Read274(orb));
        Assert.Equal(-1, Duration(orb)); // the corrected release (Q-H4F1-1, A): once.

        orb.ForceZ = 4321;
        state.TickPad.Update(PadState.Circle);
        handler(orb, host, state);
        Assert.Equal(4321, orb.ForceZ); // the Circle held after the release does not release again.
    }

    // ------------------------------------------------------------------------------------------------------------------------------------------------------------------------
    // (c1) the cancellation against the 338 comparable vectors; (c2) by hand.
    // ------------------------------------------------------------------------------------------------------------------------------------------------------------------------

    private sealed record Made(int Effect, bool MapTable, int Animation, int X, int Y, int Z);

    private static List<Made> RecordEffects()
    {
        var made = new List<Made>();
        NativeEffects.CreatedForTests = slot => made.Add(new Made(slot.TargetEffect, slot.TargetMapTable, slot.TargetAnimation, slot.X, slot.Y, slot.Z));
        return made;
    }

    private static EntityScriptProxy Make(BombHandsBench bench, int slot, int type, EntityStatus status, int x = 100 * Pixel, int y = 90 * Pixel, int z = 5)
    {
        var entity = bench.AddOther(type);
        entity.Slot = slot;
        entity.Status = status;
        entity.PosX = x;
        entity.PosY = y;
        entity.PosZ = z;
        entity.BlockedByEntity = bench.Hero.LogicContextEntity;
        return entity;
    }

    [Fact]
    public void C1_TheCancellation_ThreeHundredAndThirtyEightVectorsOfTheOracle_AreReplayed_TheOrbAtTheStatus2GivesTheEffect26ThenIsDestroyed_TheOthersAreLeftAlone()
    {
        var all = WaterTome1Vectors.Cancel();
        var vectors = all.Where(v => !v.BinaryOnly).ToList();

        Assert.Equal(500, all.Count);
        Assert.Equal(338, vectors.Count);
        var destroyedOrbs = 0;
        var effects = 0;
        var left = 0;
        foreach (var v in vectors)
        {
            var bench = BombHandsBench.Create(effectStage: true);
            var made = RecordEffects();
            var entities = new Dictionary<int, EntityScriptProxy>();
            foreach (var slot in v.Reads.Keys.Where(FireTome1Vectors.IsEntityWord).Select(FireTome1Vectors.SlotOf).Distinct().OrderBy(s => s))
            {
                var entity = bench.AddOther(v.ReadInt(FireTome1Vectors.Word(slot, 0x68)));
                entity.Slot = slot;
                entity.Status = (EntityStatus)v.ReadInt(FireTome1Vectors.Word(slot, 0x10));
                entity.PosX = v.ReadInt(FireTome1Vectors.Word(slot, 0x114));
                entity.PosY = v.ReadInt(FireTome1Vectors.Word(slot, 0x118));
                entity.PosZ = v.ReadInt(FireTome1Vectors.Word(slot, 0x11C), 1) - 1; // the DLL's Z is the binary's minus 1.
                entity.BlockedByEntity = bench.Hero.LogicContextEntity;
                entities[slot] = entity;
            }

            WaterTome1Ai.Cancel(bench.Hero, bench.Host.SpawnedEntities, v.ReadInt(FireTome1Vectors.CountWord));

            // The effect is created at once (before the stage runs a frame): the journal of the creations is the list of the orbs destroyed, in order.
            var label = $"cancellation vector {v.Id}";
            Assert.Equal(v.Journal.Count, made.Count);
            for (var k = 0; k < v.Journal.Count; k++)
            {
                Assert.Equal("effect_3BDD8", v.Journal[k].Name);
                var a = v.Journal[k].Arguments; // CreateEffectEntity(0, 26, 0, X, Y, Z): the bank, the effect, the animation, the raw position in the binary's frame.
                Assert.True(new Made((int)a[1], a[0] != 0, (int)a[2], unchecked((int)a[3]), unchecked((int)a[4]), unchecked((int)a[5])) == made[k], $"{label}: effect {k} is {made[k]}");
            }

            foreach (var (slot, entity) in entities)
            {
                var status = FireTome1Vectors.Word(slot, 0x10);
                var destroyed = v.Wrote(status) && v.WroteInt(status) == 4; // DestroyEntityNoFx writes the status 4 and +0x228 = -1.
                Assert.True(destroyed == v.Wrote(FireTome1Vectors.Word(slot, 0x228)), $"{label}: entity {slot} the two writes of the destruction go together");
                Assert.True(destroyed == bench.Host.DestroyedAlone.Contains(entity), $"{label}: entity {slot} destroyed {destroyed}");
                Assert.Equal(v.ReadInt(status), (int)entity.Status); // the destruction goes through the world: the status is its business, here it is read back unchanged.
                destroyedOrbs += destroyed ? 1 : 0;
                left += destroyed ? 0 : 1;
            }

            Assert.Equal(v.Journal.Count, bench.Host.DestroyedAlone.Count);
            Assert.Empty(bench.Host.Destroyed); // the one-argument destruction: no break effect.
            effects += made.Count;
        }

        // Both sides of every front are in the sample (counted on the files, T0).
        Assert.Equal(destroyedOrbs, effects);
        Assert.Equal(103, destroyedOrbs); // the orbs cancelled, each with its effect 26.
        Assert.Equal(1257, left); // the entities left alone: the other statuses and types, the slots above the count.
        Assert.Contains(vectors, v => v.Journal.Count == 0 && v.Writes.Count == 0);
    }

    [Fact]
    public void C2_TheOrbAtTheStatus2_GivesTheEffect26AtItsRawPositionInTheBinarysFrameOfZ_AtOnce_BeforeItsDestruction_ThenIsDestroyedWithoutABreakEffect_TheItemIsNotFreed()
    {
        var bench = BombHandsBench.Create(effectStage: true);
        var madeWhenDestroyed = new List<int>();
        var made = new List<Made>();
        NativeEffects.CreatedForTests = slot =>
        {
            made.Add(new Made(slot.TargetEffect, slot.TargetMapTable, slot.TargetAnimation, slot.X, slot.Y, slot.Z));
            madeWhenDestroyed.Add(bench.Host.DestroyedAlone.Count);
        };
        var orb = Make(bench, 1, Orb, EntityStatus.Normal, 0x00640000 + 5, 0x00370000 + 7, 0x00120000);
        bench.Hero.ItemInUse = 0x2D;
        bench.Hero.ItemUsePhase = 1;
        bench.Hero.ItemUseCounter = 50;

        WaterTome1Ai.Cancel(bench.Hero); // no frame of the stage is run: an Emit would not have created anything yet.

        Assert.Equal(new[] { new Made(26, false, 0, 0x00640000 + 5, 0x00370000 + 7, 0x00120000 + 1) }, made); // the DLL's Z plus one: the binary's frame (ADR-0026).
        Assert.Equal(new[] { 0 }, madeWhenDestroyed.ToArray()); // the effect first, THEN the destruction.
        Assert.Equal(new[] { orb }, bench.Host.DestroyedAlone);
        Assert.Empty(bench.Host.Destroyed);
        Assert.Equal((0x2Du, 1, 50), (bench.Hero.ItemInUse, bench.Hero.ItemUsePhase, bench.Hero.ItemUseCounter)); // the item is freed by the general cancellation, not by this one.
        Assert.Equal((0x00640000 + 5, 0x00370000 + 7, 0x00120000), (orb.PosX, orb.PosY, orb.PosZ));
    }

    [Fact]
    public void C2_TheOrbOfTheLastSlot_TheCountIncluded_IsCancelled_TheOrbAboveTheCountIsNot_NextToTheCountThatReachesIt()
    {
        var bench = BombHandsBench.Create(effectStage: true);
        var made = RecordEffects();
        var inside = Make(bench, 1, Orb, EntityStatus.Normal);
        var last = Make(bench, 2, Orb, EntityStatus.Normal);
        var above = Make(bench, 3, Orb, EntityStatus.Normal);

        WaterTome1Ai.Cancel(bench.Hero, bench.Host.SpawnedEntities, 2);

        Assert.Equal(new[] { inside, last }, bench.Host.DestroyedAlone);
        Assert.Equal(2, made.Count);

        WaterTome1Ai.Cancel(bench.Hero, bench.Host.SpawnedEntities, 3);

        Assert.Equal(new[] { inside, last, inside, last, above }, bench.Host.DestroyedAlone); // the world has not recycled the first two.
        Assert.Equal(5, made.Count);
    }

    [Fact]
    public void C2_AnOrbIsCancelledWhateverTheCountWordHolds_ZeroOrMinusOneCancelsNobody()
    {
        var bench = BombHandsBench.Create(effectStage: true);
        var made = RecordEffects();
        Make(bench, 1, Orb, EntityStatus.Normal);

        WaterTome1Ai.Cancel(bench.Hero, bench.Host.SpawnedEntities, 0);
        WaterTome1Ai.Cancel(bench.Hero, bench.Host.SpawnedEntities, -1);

        Assert.Empty(made);
        Assert.Empty(bench.Host.DestroyedAlone);

        WaterTome1Ai.Cancel(bench.Hero, bench.Host.SpawnedEntities, 1);

        Assert.Single(made); // and the count of 1 reaches it.
    }

    [Fact]
    public void C2_TheStatusesOtherThan2AreLeftAlone_ForTheOrb_NextToTheStatus2ThatActs()
    {
        var bench = BombHandsBench.Create(effectStage: true);
        var made = RecordEffects();
        var blocker = bench.Hero.LogicContextEntity;
        var left = new List<(EntityScriptProxy Entity, EntityStatus Status)>();
        var slot = 1;
        foreach (var status in new[] { EntityStatus.Destroyed, EntityStatus.Loaded, EntityStatus.Deactivated, EntityStatus.FlagToDestroy })
        {
            left.Add((Make(bench, slot++, Orb, status), status));
        }

        var acted = Make(bench, slot, Orb, EntityStatus.Normal);

        WaterTome1Ai.Cancel(bench.Hero);

        Assert.All(left, e => Assert.Equal((e.Status, blocker), (e.Entity.Status, e.Entity.BlockedByEntity)));
        Assert.Equal(new[] { acted }, bench.Host.DestroyedAlone);
        Assert.Single(made);
    }

    [Fact]
    public void C2_TheOtherTypesAtTheStatus2AndTheEntityOfTheMapOfIndex19_AreLeftAlone_NextToTheOrbThatActs()
    {
        var bench = BombHandsBench.Create(effectStage: true);
        var made = RecordEffects();
        var blocker = bench.Hero.LogicContextEntity;
        // The types 17, 20 to 24 (the rock, the column, the ball, the tornado: the other tomes), 25 (the block), 16, 150, 0, and the entity of the map of index 19 (the sprite type is 0x100 + index).
        var slot = 1;
        var others = new[] { 17, 20, 21, 22, 23, 24, 25, 16, 150, 0x113, 0 }.Select(type => Make(bench, slot++, type, EntityStatus.Normal)).ToList();
        var orb = Make(bench, slot, Orb, EntityStatus.Normal);

        WaterTome1Ai.Cancel(bench.Hero);

        Assert.All(others, e => Assert.Equal((EntityStatus.Normal, blocker), (e.Status, e.BlockedByEntity)));
        Assert.Equal(new[] { orb }, bench.Host.DestroyedAlone);
        Assert.Single(made);
    }

    [Fact]
    public void C2_SeveralOrbs_GiveTheirEffectsInTheOrderOfTheSlots_AndTheHeroIsNeverTouched()
    {
        var bench = BombHandsBench.Create(effectStage: true);
        var made = RecordEffects();
        bench.Hero.Status = EntityStatus.Normal;
        var first = Make(bench, 1, Orb, EntityStatus.Normal, 10 << 16, 20 << 16, 3);
        var second = Make(bench, 2, Orb, EntityStatus.Normal, 30 << 16, 40 << 16, 6);
        var third = Make(bench, 3, Orb, EntityStatus.Normal, 50 << 16, 60 << 16, 9);

        WaterTome1Ai.Cancel(bench.Hero);

        Assert.Equal(new[] { new Made(26, false, 0, 10 << 16, 20 << 16, 4), new Made(26, false, 0, 30 << 16, 40 << 16, 7), new Made(26, false, 0, 50 << 16, 60 << 16, 10) }, made);
        Assert.Equal(new[] { first, second, third }, bench.Host.DestroyedAlone);
        Assert.Equal(EntityStatus.Normal, bench.Hero.Status);
    }

    [Fact]
    public void C2_AFullReservoir_CreatesNoEffect_ButTheOrbIsDestroyedAllTheSame()
    {
        var bench = BombHandsBench.Create(effectStage: true);
        var made = RecordEffects();
        var orb = Make(bench, 1, Orb, EntityStatus.Normal);
        while (bench.Host.EffectStage!.Reservoir.Create(false, 14, 0, 0, 0, 0) is not null)
        {
        }

        WaterTome1Ai.Cancel(bench.Hero);

        Assert.Empty(made);
        Assert.Equal(new[] { orb }, bench.Host.DestroyedAlone);
    }

    // ------------------------------------------------------------------------------------------------------------------------------------------------------------------------
    // (e1) the registrations on a fresh registry.
    // ------------------------------------------------------------------------------------------------------------------------------------------------------------------------

    [Fact]
    public void E1_TheRegistrationsOnAFreshRegistry_C75IsRegisteredForTheType19Only_NotTheEntityOfTheMapOfIndex19_NorTheType430_AndA254AndE0AreAbsent()
    {
        var registry = new NativeSpriteRegistry();
        Assert.False(registry.TryGet(ScriptHelper.ProgramCTick, 75, Orb, out _)); // nothing before.

        using (WaterTome1Ai.Register(registry))
        {
            Assert.True(registry.TryGet(ScriptHelper.ProgramCTick, 75, Orb, out _));
            Assert.False(registry.TryGet(ScriptHelper.ProgramCTick, 75, 0x113, out _)); // the entity of the map of index 19.
            Assert.False(registry.TryGet(ScriptHelper.ProgramCTick, 75, 430, out _)); // the pillar's neighbour: the key is the type's.
            Assert.False(registry.TryGet(ScriptHelper.ProgramCTick, 75, 18, out _));
            Assert.False(registry.TryGet(ScriptHelper.ProgramALoad, 254, Orb, out _)); // the load program is empty.
            Assert.False(registry.TryGet(ScriptHelper.ProgramEDeactivate, 0, Orb, out _)); // E0 is in line in the runner.
            Assert.Equal(new[] { (ScriptHelper.ProgramCTick, 75) }, WaterTome1Ai.Keys.ToArray());
            Assert.Equal(new[] { 19 }, WaterTome1Ai.SpriteTypes);
        }

        Assert.False(registry.TryGet(ScriptHelper.ProgramCTick, 75, Orb, out _)); // the disposable takes the key off.
    }
}
