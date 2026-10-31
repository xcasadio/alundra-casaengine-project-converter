#nullable enable
using System;
using System.Collections.Generic;
using System.Linq;
using Xunit;
using CasaEngine.Framework.Scene.Entities;
using Alundra.Ai;
using Alundra.Ai.Items;
using Alundra.Combat;
using Alundra.Entities;
using Alundra.Events;
using Alundra.Maps;
using Alundra.Rendering.Effects;
using Alundra.Rng;
using Alundra.Session;
using Alundra.Tests.Audio;
using Alundra.Tests.Support;

namespace Alundra.Tests.Ai.Items;

/// <summary>
/// E20.h4e2 T1, phase A1 (docs/plan-e20-heros.md section 1.31.8, tests (k1) to (k4), (c1), (c2) and the registrations of (e1); the tables (t1) are in <c>SpellSineTableTests</c>, the birth and the life of a tornado (e1) in <c>WindTome2BirthTests</c>): C65 (<c>0x8007AF20</c>, the tornado of the wind tome 2) and the
/// cancellation <c>0x80034EC4</c>, on entities made by hand and on a registry of their own (the registry of production is not touched in the phase A1). The expected values are the vectors of the real code of the binary (3 332 comparable of C65, 500 of the cancellation), replayed word by word through the adapter of T0 (b)
/// (<c>t0/results.md</c> section 3: a pointer is a slot; the Z of the DLL is the binary's minus 1; the output arrays of the query are ignored; the 108 vectors without an attack read the type at the address 0 and have no oracle), and hand cases next to them.
/// </summary>
[Collection(MusicPlayerSingletonCollection.Name)]
public sealed class WindTome2AiTests : IDisposable
{
    private const ulong SentinelSeed = 0x5EED5EEDu;

    /// <summary>The word the pushes hold before C65 runs: a push that is written is never this value, a push that is not written keeps it.</summary>
    private const int Intact = 0x5A5A5A5A;

    private const int Pixel = 1 << 16;
    private const int EastX = 0x1400000; // 320 px.
    private const int SouthY = 0xF00000; // 240 px.

    public WindTome2AiTests() => Reset();

    public void Dispose() => Reset();

    private static void Reset()
    {
        NativeEffects.CreatedForTests = null;
        GameState.Instance.ResetForTests();
    }

    // ------------------------------------------------------------------------------------------------------------------------------------------------------------------------
    // Hand-made worlds.
    // ------------------------------------------------------------------------------------------------------------------------------------------------------------------------

    private static EntityScriptProxy Enemy(int slot, int x, int y, uint flags = EntityFlags.ClassA)
        => new()
        {
            Slot = slot,
            Status = EntityStatus.Normal,
            Flags = flags,
            PosX = x,
            PosY = y,
            PreviousAdjustedForceX = Intact,
            PreviousAdjustedForceY = Intact,
            BalanceRecord = new BalanceRecord(0, 15, 0, new byte[11], Array.Empty<BalanceAttack>(), null),
        };

    /// <summary>A tornado in the slot 1 at (100, 100) px with the attack of the wind: the type 11, the power 128.</summary>
    private static EntityScriptProxy Tornado(int x = 100 * Pixel, int y = 100 * Pixel)
    {
        var tornado = Enemy(1, x, y, 0);
        tornado.SpriteType = 24;
        tornado.CurrentAttack = new BalanceAttack(0x0B, 128);
        return tornado;
    }

    /// <summary>The binary mode of the query (D-H4E2-8): the bound exclusive and the sort from three, so that two results keep the order of the slots.</summary>
    private static void BinaryTick(EntityScriptProxy tornado, params EntityScriptProxy[] others)
    {
        var world = new List<EntityScriptProxy> { tornado };
        world.AddRange(others);
        WindTome2Ai.TornadoTick(tornado, world, world.Max(e => e.Slot) + 1, inclusiveBound: false, sortThreshold: 3);
    }

    private static bool Pulled(EntityScriptProxy target) => target.PreviousAdjustedForceX != Intact || target.PreviousAdjustedForceY != Intact;

    private static (int X, int Y) Push(EntityScriptProxy target) => (target.PreviousAdjustedForceX, target.PreviousAdjustedForceY);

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
    // The adapter of the vectors of C65 (T0 (b)): a tornado and the entities the real code read.
    // ------------------------------------------------------------------------------------------------------------------------------------------------------------------------

    private sealed class TornadoCase
    {
        internal required WindTome2Vectors.Vector Vector;
        internal required int TornadoSlot;
        internal required EntityScriptProxy Tornado;
        internal required SortedDictionary<int, EntityScriptProxy> Entities;
        internal required int Count;

        internal List<EntityScriptProxy> Born => Entities.Values.ToList();
    }

    private static TornadoCase BuildTornado(WindTome2Vectors.Vector v)
    {
        var tornadoSlot = FireTome1Vectors.SlotOf(v.Argument);
        var slots = new SortedSet<int> { tornadoSlot };
        foreach (var address in v.Reads.Keys.Where(FireTome1Vectors.IsEntityWord))
        {
            slots.Add(FireTome1Vectors.SlotOf(address));
        }

        // The attack of the tornado: the pointer +0x1C8 and the byte at it; the type of the query is its low nibble.
        var attackPointer = v.ReadWord(FireTome1Vectors.Word(tornadoSlot, 0x1C8));
        Assert.True(attackPointer != 0 && v.Read(attackPointer), $"vector {v.Id}: the attack byte is read");
        var attackByte = (int)v.ReadWord(attackPointer);
        var type = attackByte & 0xF;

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
                DamagedTickCounter = v.ReadInt(FireTome1Vectors.Word(slot, 0x1CC)),
                FrameCollisionTickCounter = v.ReadInt(FireTome1Vectors.Word(slot, 0x1D0)),
                PreviousAdjustedForceX = Intact,
                PreviousAdjustedForceY = Intact,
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

        var tornado = entities[tornadoSlot];
        tornado.SpriteType = 24;
        tornado.CurrentAttack = new BalanceAttack(attackByte, 0);
        GameRandom.RandomSeed = SentinelSeed;
        return new TornadoCase { Vector = v, TornadoSlot = tornadoSlot, Tornado = tornado, Entities = entities, Count = v.ReadInt(FireTome1Vectors.CountWord) };
    }

    private static void RunAndCompare(WindTome2Vectors.Vector v)
    {
        var c = BuildTornado(v);
        var label = $"C65 vector {v.Id} ({v.Kind})";

        WindTome2Ai.TornadoTick(c.Tornado, c.Born, c.Count, inclusiveBound: false, sortThreshold: 3);

        // The pushes of every entity: written by the real code (the last value) or intact.
        foreach (var (slot, entity) in c.Entities)
        {
            var wordX = FireTome1Vectors.Word(slot, 0xCC);
            var wordY = FireTome1Vectors.Word(slot, 0xD0);
            Assert.True(v.Wrote(wordX) == v.Wrote(wordY), $"{label}: the two words of the push of {slot} are written together");
            var expectedX = v.Wrote(wordX) ? v.WroteInt(wordX) : Intact;
            var expectedY = v.Wrote(wordY) ? v.WroteInt(wordY) : Intact;
            Assert.True(expectedX == entity.PreviousAdjustedForceX && expectedY == entity.PreviousAdjustedForceY, $"{label}: push of {slot} is ({entity.PreviousAdjustedForceX}, {entity.PreviousAdjustedForceY}), vector ({expectedX}, {expectedY})");
        }

        // No draw, and nothing else moved: the statuses, the positions, the blockers of the born entities.
        Assert.True((uint)SentinelSeed == unchecked((uint)GameRandom.RandomSeed), $"{label}: the generator moved");
        foreach (var (slot, entity) in c.Entities)
        {
            Assert.True(v.ReadInt(FireTome1Vectors.Word(slot, 0x10)) == (int)entity.Status, $"{label}: status of {slot}");
            Assert.True(v.ReadInt(FireTome1Vectors.Word(slot, 0x114)) == entity.PosX && v.ReadInt(FireTome1Vectors.Word(slot, 0x118)) == entity.PosY, $"{label}: position of {slot}");
            Assert.True(v.ReadWord(FireTome1Vectors.Word(slot, 0x20)) != 0 == (entity.BlockedByEntity != null), $"{label}: blocker of {slot}");
        }
    }

    // ------------------------------------------------------------------------------------------------------------------------------------------------------------------------
    // (k1) C65 in the binary mode against the 3 332 comparable vectors.
    // ------------------------------------------------------------------------------------------------------------------------------------------------------------------------

    [Fact]
    public void K1_C65_InTheBinaryMode_TheThreeThousandThreeHundredAndThirtyTwoComparableVectors_AreReplayed_ThePushOfEveryEntityIsWrittenOrIntact_NoDrawAndNothingElseMoves()
    {
        var all = WindTome2Vectors.Tornado();
        var vectors = all.Where(v => !v.NoAttack).ToList();

        Assert.Equal(3440, all.Count);
        Assert.Equal(108, all.Count(v => v.NoAttack)); // the byte of the type is read at the address 0: no oracle.
        Assert.Equal(3332, vectors.Count);
        foreach (var v in vectors)
        {
            RunAndCompare(v);
        }

        // Both sides of every front are in the sample (counted on the files, T0).
        bool Pushed(WindTome2Vectors.Vector v) => v.Writes.Keys.Any(a => FireTome1Vectors.IsEntityWord(a) && (a - FireTome1Vectors.EntityBase) % FireTome1Vectors.EntityStride == 0xCC);
        Assert.Equal(1739, vectors.Count(Pushed)); // one candidate was drawn.
        Assert.Equal(1593, vectors.Count(v => !Pushed(v))); // nobody was drawn (nobody in the window, or nobody in the query).
        Assert.Equal(new[] { "direction", "random", "tiny", "window" }, vectors.Select(v => v.Kind!).Distinct().OrderBy(k => k).ToArray());

        // The candidates whose difference has the component int.MinValue are compared like the others, the port of the direction being the binary's (E20.h4e2a).
        var minimum = 0;
        foreach (var v in vectors.Where(Pushed))
        {
            var c = BuildTornado(v);
            var targetSlot = c.Entities.Keys.Single(s => v.Wrote(FireTome1Vectors.Word(s, 0xCC)));
            var target = c.Entities[targetSlot];
            minimum += unchecked(target.PosX - c.Tornado.PosX) == int.MinValue || unchecked(target.PosY - c.Tornado.PosY) == int.MinValue ? 1 : 0;
        }

        Assert.Equal(44, minimum); // the 44 pushed candidates of the vectors with a component int.MinValue (T0, P13b).
    }

    // ------------------------------------------------------------------------------------------------------------------------------------------------------------------------
    // (k2) the named cases.
    // ------------------------------------------------------------------------------------------------------------------------------------------------------------------------

    [Theory]
    [InlineData(EastX, 0, true)] // 320 px east: pulled.
    [InlineData(EastX + 1, 0, false)] // one raw unit more: not.
    [InlineData(-EastX, 0, true)]
    [InlineData(-EastX - 1, 0, false)]
    [InlineData(0, SouthY, true)] // 240 px south.
    [InlineData(0, SouthY + 1, false)]
    [InlineData(0, -SouthY, true)]
    [InlineData(0, -SouthY - 1, false)]
    [InlineData(EastX, SouthY, true)] // both edges at once.
    [InlineData(EastX, SouthY + 1, false)]
    [InlineData(EastX + 1, SouthY, false)]
    public void K2_TheWindow_IsStrict_320PxOnX_240PxOnY_InRawUnits(int dx, int dy, bool pulled)
    {
        var tornado = Tornado();
        var target = Enemy(2, tornado.PosX + dx, tornado.PosY + dy);
        GameRandom.RandomSeed = SentinelSeed;

        BinaryTick(tornado, target);

        Assert.Equal(pulled, Pulled(target));
        Assert.False(Pulled(tornado)); // never the tornado itself.
        Assert.Equal((uint)SentinelSeed, unchecked((uint)GameRandom.RandomSeed)); // no draw.
    }

    [Theory]
    [InlineData(1, 0, 24, -139008, 92672)] // a target east: the direction 24.
    [InlineData(0, 1, 0, -139008, -92672)] // south: 0.
    [InlineData(-1, 0, 8, 139008, -92672)] // west: 8.
    [InlineData(0, -1, 16, 139008, 92672)] // north: 16.
    public void K2_TheFourCardinalDirections_GiveTheClockwisePushOfTheFact(int sx, int sy, int direction, int pushX, int pushY)
    {
        var tornado = Tornado();
        var target = Enemy(2, tornado.PosX + sx * 40 * Pixel, tornado.PosY + sy * 40 * Pixel);
        Assert.Equal((uint)direction, ScriptHelper.GetDirectionToTarget(sx * 40 * Pixel, sy * 40 * Pixel));

        BinaryTick(tornado, target);

        Assert.Equal((pushX, pushY), Push(target));
    }

    [Fact]
    public void K2_TheFirstOfTheQueryOutsideTheWindow_IsSkipped_AndTheSecondIsPulled_TheSearchDoesNotStop()
    {
        var tornado = Tornado();
        var outside = Enemy(2, tornado.PosX, tornado.PosY + SouthY + 1);
        var inside = Enemy(3, tornado.PosX + 100 * Pixel, tornado.PosY);

        BinaryTick(tornado, outside, inside);

        Assert.False(Pulled(outside));
        Assert.True(Pulled(inside));
    }

    [Fact]
    public void K2_TwoTargetsInTheWindow_TheFirstIsPulled_TheMarkerOfTheSecondIsIntact()
    {
        var tornado = Tornado();
        var first = Enemy(2, tornado.PosX + 40 * Pixel, tornado.PosY);
        var second = Enemy(3, tornado.PosX, tornado.PosY + 40 * Pixel);

        BinaryTick(tornado, first, second);

        Assert.True(Pulled(first));
        Assert.False(Pulled(second));
        Assert.Equal((Intact, Intact), Push(second));
    }

    [Fact]
    public void K2_ThePushIsAnAssignment_NeverAnAccumulation()
    {
        var tornado = Tornado();
        var target = Enemy(2, tornado.PosX + 40 * Pixel, tornado.PosY);
        target.PreviousAdjustedForceX = 1000;
        target.PreviousAdjustedForceY = -1000;

        BinaryTick(tornado, target);
        var first = Push(target);
        BinaryTick(tornado, target);

        Assert.Equal((-139008, 92672), first); // the value of the east, whatever the word held before.
        Assert.Equal(first, Push(target)); // a second tick writes the same value again.
    }

    [Fact]
    public void K2_AFirstCandidateAtDxIntMinValueFarOnY_IsSkippedWithoutException_TheSecondInTheWindowIsPulled_TheMarkerOfTheFirstIsIntact()
    {
        var tornado = Tornado(x: 0x40000000, y: 0);
        var first = Enemy(2, -0x40000000, 0x1000000); // dx = int.MinValue, |dy| = 256 px.
        var second = Enemy(3, tornado.PosX + 10 * Pixel, tornado.PosY + 10 * Pixel);
        Assert.Equal(int.MinValue, unchecked(first.PosX - tornado.PosX));

        BinaryTick(tornado, first, second);

        Assert.False(Pulled(first));
        Assert.True(Pulled(second));
    }

    [Fact]
    public void K2_ASingleCandidateAtDx0AndDyIntMinValue_DoesNotThrow_AndIsPulled_ItsDirectionIsNotAsserted()
    {
        var tornado = Tornado(x: 0, y: 0x40000000);
        var target = Enemy(2, 0, -0x40000000); // dx = 0, dy = int.MinValue: |dy| stays negative and passes the window.
        Assert.Equal(int.MinValue, unchecked(target.PosY - tornado.PosY));

        BinaryTick(tornado, target);

        Assert.True(Pulled(target)); // the direction of this difference is the one of O-H4E2-1 and is not asserted here.
    }

    [Fact]
    public void K2_ATornadoWithoutAnAttack_AsksTheType0_AndDoesNotThrow()
    {
        var tornado = Tornado();
        tornado.CurrentAttack = null;
        var target = Enemy(2, tornado.PosX + 40 * Pixel, tornado.PosY);

        BinaryTick(tornado, target);

        Assert.Equal((-139008, 92672), Push(target));
    }

    // ------------------------------------------------------------------------------------------------------------------------------------------------------------------------
    // (k3) the settings of the registered handler; (k4) the type and the mask of the query.
    // ------------------------------------------------------------------------------------------------------------------------------------------------------------------------

    private static EntityScriptProxy Place(BombHandsBench bench, int slot, int x, int y, uint flags = EntityFlags.ClassA)
    {
        var enemy = bench.AddOther(150);
        enemy.Slot = slot;
        enemy.Flags = flags;
        enemy.PosX = x;
        enemy.PosY = y;
        enemy.PreviousAdjustedForceX = Intact;
        enemy.PreviousAdjustedForceY = Intact;
        enemy.BalanceRecord = new BalanceRecord(0, 15, 0, new byte[11], Array.Empty<BalanceAttack>(), null);
        return enemy;
    }

    [Fact]
    public void K3_TheHandlerRegisteredByRegister_AsksTheQueryWithTheProductionSettings_TheSortFromTwoAndTheBoundInclusive_AndTheCountOfTheWorld()
    {
        Assert.True(TargetQuery.InclusiveBound);
        Assert.Equal(2, TargetQuery.SortThreshold);
        var registry = new NativeSpriteRegistry();
        using var registration = WindTome2Ai.Register(registry);
        Assert.True(registry.TryGet(ScriptHelper.ProgramCTick, 65, 24, out var handler));

        // The sort runs from two results: of two targets the NEAREST in the world's second place is pulled (the binary would keep the order of the slots).
        var bench = BombHandsBench.Create(effectStage: false);
        var tornado = bench.AddOther(24);
        tornado.Slot = 1;
        tornado.Flags = 0;
        tornado.CurrentAttack = new BalanceAttack(0x0B, 128);
        tornado.PosX = 100 * Pixel;
        tornado.PosY = 100 * Pixel;
        var far = Place(bench, 2, tornado.PosX + 200 * Pixel, tornado.PosY);
        var near = Place(bench, 3, tornado.PosX + 20 * Pixel, tornado.PosY);
        handler!(tornado, bench.Host, GameState.Instance);
        Assert.True(Pulled(near));
        Assert.False(Pulled(far));

        // The bound is inclusive and the count is the one of the world: a lone target in the highest slot is a candidate (the binary misses it); a slot to destroy above it does not count.
        var bench2 = BombHandsBench.Create(effectStage: false);
        var tornado2 = bench2.AddOther(24);
        tornado2.Slot = 1;
        tornado2.Flags = 0;
        tornado2.CurrentAttack = new BalanceAttack(0x0B, 128);
        tornado2.PosX = 100 * Pixel;
        tornado2.PosY = 100 * Pixel;
        var top = Place(bench2, 2, tornado2.PosX + 20 * Pixel, tornado2.PosY);
        var dying = bench2.AddOther(150);
        dying.Slot = 9;
        dying.Status = EntityStatus.FlagToDestroy;
        handler(tornado2, bench2.Host, GameState.Instance);
        Assert.True(Pulled(top));
        Assert.Equal(2, TargetQuery.StoredCount(bench2.Host.SpawnedEntities));
    }

    [Fact]
    public void K3_TheBinaryModeByTheArgumentsOfTheOverload_KeepsTheOrderOfTheSlotsForTwoResults()
    {
        var tornado = Tornado();
        var far = Enemy(2, tornado.PosX + 200 * Pixel, tornado.PosY);
        var near = Enemy(3, tornado.PosX + 20 * Pixel, tornado.PosY);

        BinaryTick(tornado, far, near);

        Assert.True(Pulled(far)); // the order of the slots: the farther first.
        Assert.False(Pulled(near));

        // The production defaults of the overload sort the pair: the nearest.
        var far2 = Enemy(2, tornado.PosX + 200 * Pixel, tornado.PosY);
        var near2 = Enemy(3, tornado.PosX + 20 * Pixel, tornado.PosY);
        WindTome2Ai.TornadoTick(tornado, new List<EntityScriptProxy> { tornado, far2, near2 }, 3);
        Assert.True(Pulled(near2));
        Assert.False(Pulled(far2));
    }

    [Fact]
    public void K4_ATornadoWhoseAttackByteIs0x8B_AsksForTheType11AndTheMaskClassA()
    {
        var tornado = Tornado();
        tornado.CurrentAttack = new BalanceAttack(0x8B, 128);

        // The nearest is a ClassA enemy whose response to the type 11 is the 0x80 of the sheet (the query skips it for the type 11 only); then a body without the ClassA bit; then the right one.
        var immune = Enemy(2, tornado.PosX + 10 * Pixel, tornado.PosY);
        immune.BalanceRecord = SheetWithByteAt(13, 0x80);
        var notClassA = Enemy(3, tornado.PosX + 20 * Pixel, tornado.PosY, 0x2 | 0x4 | 0x100);
        var right = Enemy(4, tornado.PosX + 30 * Pixel, tornado.PosY);
        right.BalanceRecord = SheetWithByteAt(13, 0x40);

        WindTome2Ai.TornadoTick(tornado, new List<EntityScriptProxy> { tornado, immune, notClassA, right }, 4);

        Assert.True(Pulled(right));
        Assert.False(Pulled(immune));
        Assert.False(Pulled(notClassA));

        // The same world with the byte 0x8A: the type is the low nibble (10), for which the immune enemy is not immune.
        var other = Tornado();
        other.CurrentAttack = new BalanceAttack(0x8A, 128);
        immune.PreviousAdjustedForceX = immune.PreviousAdjustedForceY = Intact;
        right.PreviousAdjustedForceX = right.PreviousAdjustedForceY = Intact;
        WindTome2Ai.TornadoTick(other, new List<EntityScriptProxy> { other, immune, notClassA, right }, 4);
        Assert.True(Pulled(immune));
        Assert.False(Pulled(right));
        Assert.False(Pulled(notClassA));
    }

    // ------------------------------------------------------------------------------------------------------------------------------------------------------------------------
    // (c1) the cancellation against the 500 vectors; (c2) by hand.
    // ------------------------------------------------------------------------------------------------------------------------------------------------------------------------

    private sealed record Call(bool MapTable, int Effect, int Animation, int X, int Y, int Z);

    private static void RunCancelAndCompare(WindTome2Vectors.Vector v, ref int deactivated, ref int created, ref int refused)
    {
        var count = v.ReadInt(FireTome1Vectors.CountWord);
        var entities = new SortedDictionary<int, EntityScriptProxy>();
        var blocker = new Entity { Name = "blocker" };
        foreach (var slot in v.Reads.Keys.Where(FireTome1Vectors.IsEntityWord).Select(FireTome1Vectors.SlotOf).Distinct().OrderBy(s => s))
        {
            entities[slot] = new EntityScriptProxy
            {
                Slot = slot,
                SpriteType = v.ReadInt(FireTome1Vectors.Word(slot, 0x68)),
                Status = v.Read(FireTome1Vectors.Word(slot, 0x10)) ? (EntityStatus)v.ReadInt(FireTome1Vectors.Word(slot, 0x10)) : EntityStatus.Normal, // the status is read for the type 24 alone.
                PosX = v.ReadInt(FireTome1Vectors.Word(slot, 0x114)),
                PosY = v.ReadInt(FireTome1Vectors.Word(slot, 0x118)),
                PosZ = v.ReadInt(FireTome1Vectors.Word(slot, 0x11C), 1) - 1, // the DLL's Z is the binary's minus 1.
                BlockedByEntity = blocker,
            };
        }

        GameRandom.RandomSeed = v.Read(FireTome1Vectors.GeneratorWord) ? (ulong)(uint)v.ReadWord(FireTome1Vectors.GeneratorWord) : SentinelSeed;
        var calls = new List<Call>();
        var slots = new List<EffectSlot>();
        EffectSlot? Create(bool mapTable, int effect, int animation, int x, int y, int z)
        {
            calls.Add(new Call(mapTable, effect, animation, x, y, z));
            var index = calls.Count - 1;
            // The stub answers the list of the vector, then a pointer (an effect) once the list is spent (0 is a refused creation).
            if (index < v.StubEffectReturns.Count && v.StubEffectReturns[index] == 0)
            {
                return null;
            }

            var slot = new EffectSlot(slots.Count);
            slots.Add(slot);
            return slot;
        }

        WindTome2Ai.Cancel(new EntityScriptProxy(), entities.Values.ToList(), count, Create);

        var label = $"cancellation vector {v.Id}";
        foreach (var (slot, entity) in entities)
        {
            var wroteStatus = v.Wrote(FireTome1Vectors.Word(slot, 0x10));
            var expectedStatus = wroteStatus ? v.WroteInt(FireTome1Vectors.Word(slot, 0x10)) : v.ReadInt(FireTome1Vectors.Word(slot, 0x10), (int)EntityStatus.Normal);
            Assert.True(expectedStatus == (int)entity.Status, $"{label}: entity {slot} status {entity.Status}, vector {expectedStatus}");
            Assert.True(v.Wrote(FireTome1Vectors.Word(slot, 0x20)) == (entity.BlockedByEntity is null), $"{label}: entity {slot} blocker {(entity.BlockedByEntity is null ? "cleared" : "kept")}");
            deactivated += wroteStatus ? 1 : 0;
        }

        Assert.Equal(v.Journal.Count, calls.Count);
        for (var k = 0; k < v.Journal.Count; k++)
        {
            Assert.Equal("effect_3BDD8", v.Journal[k].Name);
            var a = v.Journal[k].Arguments; // CreateEffectEntity(bank, effect, animation, X, Y, Z): the bank 0 is the global table, the raw position in the binary's frame.
            Assert.True(new Call(a[0] != 0, (int)a[1], (int)a[2], unchecked((int)a[3]), unchecked((int)a[4]), unchecked((int)a[5])) == calls[k], $"{label}: effect call {k} is {calls[k]}");
        }

        created += slots.Count;
        refused += calls.Count - slots.Count;

        // The forces of the LAST effect created are the words the stub keeps; none created, none written.
        Assert.True(v.Wrote(WindTome2Vectors.EffectForceX) == (slots.Count > 0), $"{label}: forces written iff an effect was created");
        if (slots.Count > 0)
        {
            var last = slots[^1];
            Assert.True(v.WroteInt(WindTome2Vectors.EffectForceX) == last.ForceX && v.WroteInt(WindTome2Vectors.EffectForceY) == last.ForceY && v.WroteInt(WindTome2Vectors.EffectForceZ) == last.ForceZ, $"{label}: the forces of the last effect are ({last.ForceX}, {last.ForceY}, {last.ForceZ})");
        }

        var expectedSeed = v.Wrote(FireTome1Vectors.GeneratorWord) ? (uint)v.WroteWord(FireTome1Vectors.GeneratorWord) : v.Read(FireTome1Vectors.GeneratorWord) ? (uint)v.ReadWord(FireTome1Vectors.GeneratorWord) : (uint)SentinelSeed;
        Assert.True(expectedSeed == unchecked((uint)GameRandom.RandomSeed), $"{label}: generator {unchecked((uint)GameRandom.RandomSeed):X}, vector {expectedSeed:X}"); // the machine has 32 bits of state.
    }

    [Fact]
    public void C1_TheCancellation_FiveHundredVectorsOfTheOracle_AreReplayed_TheTornadoAtTheStatus2IsDeactivatedAndUnblocked_TheSixteenEffectsTheirForcesAndTheGeneratorAreTheBinarys()
    {
        var vectors = WindTome2Vectors.Cancel();

        Assert.Equal(500, vectors.Count);
        int deactivated = 0, created = 0, refused = 0;
        foreach (var v in vectors)
        {
            RunCancelAndCompare(v, ref deactivated, ref created, ref refused);
        }

        // Both sides of every front are in the sample (counted on the files, T0): the tornadoes cancelled, the effects created and refused, the worlds left alone.
        Assert.Equal(699, deactivated);
        Assert.Equal(699 * 16, created + refused);
        Assert.Equal(7392, created);
        Assert.Equal(3792, refused);
        Assert.Equal(277, vectors.Count(v => v.Writes.Count == 0 && v.Journal.Count == 0));
        Assert.Equal(223, vectors.Count(v => v.Journal.Count > 0));
    }

    private static List<EntityScriptProxy> World(BombHandsBench bench) => bench.Host.SpawnedEntities.Where(e => e.Slot >= 1).ToList();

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

    private sealed record Made(int Effect, bool MapTable, int Animation, int X, int Y, int Z);

    private static List<Made> RecordEffects()
    {
        var made = new List<Made>();
        NativeEffects.CreatedForTests = slot => made.Add(new Made(slot.TargetEffect, slot.TargetMapTable, slot.TargetAnimation, slot.X, slot.Y, slot.Z));
        return made;
    }

    /// <summary>The number of steps of the generator from <paramref name="from"/> to <paramref name="to"/> (at most 200), -1 when it is not reached.</summary>
    private static int Steps(uint from, uint to)
    {
        var s = from;
        for (var k = 0; k <= 200; k++)
        {
            if (s == to)
            {
                return k;
            }

            s = unchecked(s * 0x7D2B89DDu + 0xE06A02E7u);
        }

        return -1;
    }

    /// <summary>The successive draws of the generator from <paramref name="seed"/>, the low 32 bits of each state.</summary>
    private static IEnumerable<uint> Draws(uint seed)
    {
        var s = seed;
        while (true)
        {
            s = unchecked(s * 0x7D2B89DDu + 0xE06A02E7u);
            yield return s;
        }
    }

    private static int High(uint draw, uint bound) => (int)(((ulong)draw * bound) >> 32);

    [Fact]
    public void C2_ATornadoAtTheStatus2_IsDeactivatedAndUnblocked_GivesSixteenEffects18_AtItsPlace_48Draws_ReadableAtTheReturn_AndTheItemIsNotFreed()
    {
        var bench = BombHandsBench.Create(effectStage: true);
        var made = RecordEffects();
        var tornado = Make(bench, 1, 24, EntityStatus.Normal, 0x00640000 + 5, 0x00370000 + 7, 0x00120000);
        bench.Hero.ItemInUse = 0x32;
        bench.Hero.ItemUsePhase = 1;
        bench.Hero.ItemUseCounter = 50;
        const uint seed = 0x12345678;
        GameRandom.RandomSeed = seed;

        WindTome2Ai.Cancel(bench.Hero);

        // Read BEFORE the stage runs a frame: the effects were created at once (CreateNow), not queued.
        Assert.Equal(16, made.Count);
        Assert.Equal((EntityStatus.Deactivated, true), (tornado.Status, tornado.BlockedByEntity is null));
        Assert.Empty(bench.Host.DestroyedAlone); // the E1 in line destroys it in the pass of the events, not the cancellation.
        Assert.Empty(bench.Host.Destroyed);
        Assert.Equal(48, Steps(seed, unchecked((uint)GameRandom.RandomSeed)));
        Assert.Equal((0x32u, 1, 50), (bench.Hero.ItemInUse, bench.Hero.ItemUsePhase, bench.Hero.ItemUseCounter)); // the item is freed by the general cancellation, not by this one.
        Assert.Equal((0x00640000 + 5, 0x00370000 + 7, 0x00120000), (tornado.PosX, tornado.PosY, tornado.PosZ));

        // Each effect: the effect 18, the animation 0, the global table, the raw position of the tornado, Z in the binary's frame plus the second draw; the forces from the first and the third draw.
        var draws = Draws(seed).Take(48).ToList();
        for (var k = 0; k < 16; k++)
        {
            var r1 = High(draws[3 * k], 0x20);
            var r2 = High(draws[3 * k + 1], 0x600001);
            Assert.Equal(new Made(0x12, false, 0, 0x00640000 + 5, 0x00370000 + 7, 0x00120000 + 1 + r2), made[k]);
            Assert.InRange(r1, 0, 31);
        }

        var reservoir = bench.Host.EffectStage!.Reservoir;
        Assert.Equal(16, reservoir.ActiveSlots.Count());
        var forces = reservoir.ActiveSlots.OrderBy(s => s.Index).Select(s => (s.ForceX, s.ForceY, s.ForceZ)).ToList();
        for (var k = 0; k < 16; k++)
        {
            var r1 = High(draws[3 * k], 0x20);
            var r3 = High(draws[3 * k + 2], 0x10001);
            Assert.Equal((AnimationTables.OffsetXList[r1] << 9, AnimationTables.OffsetYList[r1] << 9, r3 - 0x8000), forces[k]);
        }
    }

    [Fact]
    public void C2_AFullReservoir_CreatesNoEffect_AndTakes32Draws_TheThirdDrawIsForTheCreatedEffectsOnly_TheTornadoIsCancelledAllTheSame()
    {
        var bench = BombHandsBench.Create(effectStage: true);
        var made = RecordEffects();
        var tornado = Make(bench, 1, 24, EntityStatus.Normal);
        while (bench.Host.EffectStage!.Reservoir.Create(false, 14, 0, 0, 0, 0) is not null)
        {
        }

        const uint seed = 0x0BADF00D;
        GameRandom.RandomSeed = seed;

        WindTome2Ai.Cancel(bench.Hero);

        Assert.Empty(made);
        Assert.Equal(32, Steps(seed, unchecked((uint)GameRandom.RandomSeed))); // two draws per refused effect.
        Assert.Equal((EntityStatus.Deactivated, true), (tornado.Status, tornado.BlockedByEntity is null));
    }

    [Fact]
    public void C2_TheTornadoInTheLastSlot_TheCountIncluded_IsCancelled_TheEntityBeyondItIsNot()
    {
        var bench = BombHandsBench.Create(effectStage: true);
        var made = RecordEffects();
        var inside = Make(bench, 1, 24, EntityStatus.Normal);
        var last = Make(bench, 2, 24, EntityStatus.Normal);
        var above = Make(bench, 3, 24, EntityStatus.FlagToDestroy); // the count is 2: the status 4 does not count.
        var blocker = bench.Hero.LogicContextEntity;

        WindTome2Ai.Cancel(bench.Hero);

        Assert.Equal((EntityStatus.Deactivated, true), (inside.Status, inside.BlockedByEntity is null));
        Assert.Equal((EntityStatus.Deactivated, true), (last.Status, last.BlockedByEntity is null));
        Assert.Equal(32, made.Count);
        Assert.Equal((EntityStatus.FlagToDestroy, blocker), (above.Status, above.BlockedByEntity));
    }

    [Fact]
    public void C2_TheStatusesOtherThan2AreLeftAlone_ForTheType24_NextToTheStatus2ThatActs()
    {
        var bench = BombHandsBench.Create(effectStage: true);
        var made = RecordEffects();
        var blocker = bench.Hero.LogicContextEntity;
        var left = new List<(EntityScriptProxy Entity, EntityStatus Status)>();
        var slot = 1;
        foreach (var status in new[] { EntityStatus.Destroyed, EntityStatus.Loaded, EntityStatus.Deactivated, EntityStatus.FlagToDestroy })
        {
            left.Add((Make(bench, slot++, 24, status), status));
        }

        var acted = Make(bench, slot++, 24, EntityStatus.Normal);

        WindTome2Ai.Cancel(bench.Hero);

        Assert.All(left, e => Assert.Equal((e.Status, blocker), (e.Entity.Status, e.Entity.BlockedByEntity)));
        Assert.Equal((EntityStatus.Deactivated, true), (acted.Status, acted.BlockedByEntity is null));
        Assert.Equal(16, made.Count); // the one tornado that acted.
    }

    [Fact]
    public void C2_TheOtherTypesAtTheStatus2AndTheEntityOfTheMapOfIndex24_AreLeftAlone_NextToTheTornadoThatActs()
    {
        var bench = BombHandsBench.Create(effectStage: true);
        var made = RecordEffects();
        var blocker = bench.Hero.LogicContextEntity;
        // The types 17 (the rock of the earth tome 2), 19, 20 (the column of the fire tome 1), 21, 22, 23 (the fire ball), 25, 16, 150, and the entity of the map of index 24 (the sprite type is 0x100 + index).
        var slot = 1;
        var others = new[] { 17, 19, 20, 21, 22, 23, 25, 16, 150, 0x118, 0 }.Select(type => Make(bench, slot++, type, EntityStatus.Normal)).ToList();
        var tornado = Make(bench, slot, 24, EntityStatus.Normal);

        WindTome2Ai.Cancel(bench.Hero);

        Assert.All(others, e => Assert.Equal((EntityStatus.Normal, blocker), (e.Status, e.BlockedByEntity)));
        Assert.Equal((EntityStatus.Deactivated, true), (tornado.Status, tornado.BlockedByEntity is null));
        Assert.Equal(16, made.Count);
    }

    [Fact]
    public void C2_SeveralTornadoes_GiveTheirEffectsInTheOrderOfTheSlots_AndTheHeroIsNeverTouched()
    {
        var bench = BombHandsBench.Create(effectStage: true);
        var made = RecordEffects();
        bench.Hero.Status = EntityStatus.Normal;
        var first = Make(bench, 1, 24, EntityStatus.Normal, 10 * Pixel, 20 * Pixel, 3);
        var second = Make(bench, 2, 24, EntityStatus.Normal, 30 * Pixel, 40 * Pixel, 6);

        WindTome2Ai.Cancel(bench.Hero);

        Assert.Equal(32, made.Count);
        Assert.All(made.Take(16), m => Assert.Equal((10 * Pixel, 20 * Pixel), (m.X, m.Y)));
        Assert.All(made.Skip(16), m => Assert.Equal((30 * Pixel, 40 * Pixel), (m.X, m.Y)));
        Assert.Equal((EntityStatus.Deactivated, EntityStatus.Deactivated), (first.Status, second.Status));
        Assert.Equal(EntityStatus.Normal, bench.Hero.Status);
        Assert.Equal(new[] { 1, 2 }, World(bench).Select(e => e.Slot).ToArray());
    }

    // ------------------------------------------------------------------------------------------------------------------------------------------------------------------------
    // (e1) the registrations on a fresh registry.
    // ------------------------------------------------------------------------------------------------------------------------------------------------------------------------

    [Fact]
    public void E1_TheRegistrationsOnAFreshRegistry_C65IsRegisteredForTheType24Only_NotThe154_AndA254AndE1AreAbsent()
    {
        var registry = new NativeSpriteRegistry();
        Assert.False(registry.TryGet(ScriptHelper.ProgramCTick, 65, 24, out _)); // nothing before.

        using (WindTome2Ai.Register(registry))
        {
            Assert.True(registry.TryGet(ScriptHelper.ProgramCTick, 65, 24, out _));
            Assert.False(registry.TryGet(ScriptHelper.ProgramCTick, 65, 154, out _)); // the second tornado stays inert (D-H4E2-9).
            Assert.False(registry.TryGet(ScriptHelper.ProgramALoad, 254, 24, out _)); // the load program is empty.
            Assert.False(registry.TryGet(ScriptHelper.ProgramEDeactivate, 1, 24, out _)); // E1 is in line in the runner.
            Assert.Equal(new[] { (ScriptHelper.ProgramCTick, 65) }, WindTome2Ai.Keys.ToArray());
            Assert.Equal(new[] { 24 }, WindTome2Ai.SpriteTypes);
        }

        Assert.False(registry.TryGet(ScriptHelper.ProgramCTick, 65, 24, out _)); // the disposable takes the key off.
    }

    [Fact]
    public void E1_TheRegisteredHandlerOfC65_IsTheTornadosTick_ForTheType24()
    {
        var registry = new NativeSpriteRegistry();
        using var registration = WindTome2Ai.Register(registry);
        var bench = BombHandsBench.Create(effectStage: false);
        var tornado = bench.AddOther(24);
        tornado.Slot = 1;
        tornado.Flags = 0;
        tornado.CurrentAttack = new BalanceAttack(0x0B, 128);
        tornado.PosX = 100 * Pixel;
        tornado.PosY = 100 * Pixel;
        var target = Place(bench, 2, tornado.PosX + 40 * Pixel, tornado.PosY);

        Assert.True(registry.TryGet(ScriptHelper.ProgramCTick, 65, 24, out var handler));
        handler!(tornado, bench.Host, GameState.Instance);

        Assert.Equal((-139008, 92672), Push(target));
    }
}
