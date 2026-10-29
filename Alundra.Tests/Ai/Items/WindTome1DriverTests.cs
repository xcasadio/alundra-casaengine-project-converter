#nullable enable
using System;
using System.Collections.Generic;
using System.Linq;
using CasaEngine.Framework.Scene.Entities;
using Xunit;
using Alundra.Ai;
using Alundra.Ai.Items;
using Alundra.Combat;
using Alundra.Entities;
using Alundra.Hero;
using Alundra.Rng;
using Alundra.Session;
using Alundra.Tests.Audio;

namespace Alundra.Tests.Ai.Items;

/// <summary>
/// E20.h4e1 T1, phase A (docs/plan-e20-heros.md section 1.31.7, tests (d1) to (d8)): the pilot <c>0x80035EB0</c> of the wind tome 1 (<see cref="WindTome1Ai.Drive(EntityScriptProxy, int, bool, bool, int)"/>) on a hero and entities made by hand. The expected values of (d1) are the 800 vectors of the real code of the binary (the query,
/// its sort, the guard and the cancel dispatcher being the real code, the births and the destructions journalled), replayed word by word through the adapter of T0 (b) (<c>t0/mapping.md</c>: a pointer is a slot; the Z of the DLL is the binary's minus 1; the word <c>+0x144</c> of a newborn is the RULE OF THE HOST of D-H4E1-5: the host gives
/// the newborn a position and a floor such that <c>PosZ &lt;= FloorHeight</c> equals the word, and <c>IsOnGround</c> is never read). The settings of the vectors are the binary's (InclusiveBound false, SortThreshold 3, StrikeDuringPose false; D-H4E1-7: parameters, nothing made mutable). The guard reaches the cancellation by
/// <see cref="PlayerManager.ItemCancelForTests"/> = <see cref="WindTome1Ai.Cancel"/> ONLY when the item in use is <c>0x31</c>, neutral otherwise (R-EL-4: the dispatcher of the binary). Each case without effect is set next to a case of the same front that acts.
/// </summary>
[Collection(MusicPlayerSingletonCollection.Name)]
public sealed class WindTome1DriverTests : IDisposable
{
    private const uint Tome = 0x31;
    private const uint Cast = PlayerManager.TomeCastAnimationId;
    private const uint Hold = PlayerManager.TomeHoldAnimationId;
    private const uint End = PlayerManager.TomeEndAnimationId;
    private const ulong SentinelSeed = 0x5EED5EEDu;
    private const uint SentinelAnimation = 0x7777;
    private const int SentinelSlot = 61;
    private const int StrikeSprite = 22;
    private const int Px = 1 << 16;

    public WindTome1DriverTests() => Reset();

    public void Dispose() => Reset();

    private static void Reset()
    {
        PlayerManager.ItemStartForTests = null;
        PlayerManager.ItemDriverForTests = null;
        PlayerManager.ItemCancelForTests = null;
        GameState.Instance.ResetForTests();
    }

    /// <summary>The cancellation of h0a for the tests: the one of the wind tome 1 only when the item in use is <c>0x31</c>, neutral otherwise, as the dispatcher of the binary (<c>0x800350C0</c>).</summary>
    private static void SeamCancel()
    {
        PlayerManager.ItemCancelForTests = (hero, item) =>
        {
            if (item == Tome)
            {
                WindTome1Ai.Cancel(hero);
            }
        };
    }

    /// <summary>A sheet whose <see cref="BalanceRecord.ByteAt"/> answers <paramref name="value"/> at the offset 13 (the response byte of the attack type 11); the other bytes are 0.</summary>
    private static BalanceRecord Sheet(byte value)
    {
        var responses = new byte[11];
        responses[10] = value;
        return new BalanceRecord(0, 15, 0, responses, Array.Empty<BalanceAttack>(), null);
    }

    // ------------------------------------------------------------------------------------------------------------------------------------------------------------------------
    // (d1) the pilot against the 800 vectors.
    // ------------------------------------------------------------------------------------------------------------------------------------------------------------------------

    private sealed class Tally
    {
        internal int TargetBirths;
        internal int RandomBirths;
        internal int Refused;
        internal int Destroyed;
        internal int Corner;
        internal int KeysChecked;
        internal int GuardCancelled;
    }

    private static void Replay(WindTome1Vectors.Vector v, Tally tally)
    {
        var label = $"pilot vector {v.Id}";
        var bench = BombHandsBench.Create(effectStage: false);
        var hero = bench.Hero;
        hero.PosX = v.ReadInt(WindTome1Vectors.Word(0, 0x114), 100 << 16);
        hero.PosY = v.ReadInt(WindTome1Vectors.Word(0, 0x118), 100 << 16);
        hero.PosZ = v.ReadInt(WindTome1Vectors.Word(0, 0x11C), 1) - 1; // the DLL's Z is the binary's minus 1.
        hero.TargetAnimationId = v.Read(WindTome1Vectors.Word(0, 0x88)) ? (uint)v.ReadInt(WindTome1Vectors.Word(0, 0x88)) : SentinelAnimation;
        hero.Slope_18c = v.ReadInt(WindTome1Vectors.Word(0, 0x18C));
        var itemBefore = v.Read(WindTome1Vectors.ItemInUse) ? (uint)v.ReadInt(WindTome1Vectors.ItemInUse) : Tome;
        var phase = v.ReadInt(WindTome1Vectors.Phase);
        var lastBefore = v.Read(WindTome1Vectors.LastTarget) ? WindTome1Vectors.SlotOf(v.ReadWord(WindTome1Vectors.LastTarget)) : SentinelSlot;
        hero.ItemInUse = itemBefore;
        hero.ItemUsePhase = phase;
        hero.ItemUseCounter = v.ReadInt(WindTome1Vectors.Counter);
        hero.ItemLastTargetSlot = lastBefore;
        SeamCancel();
        GameRandom.RandomSeed = v.Read(WindTome1Vectors.GeneratorWord) ? (ulong)(uint)v.ReadWord(WindTome1Vectors.GeneratorWord) : SentinelSeed;

        // The entities of the table the code read (the query walks them): the status, the blocker, the flags, the hit-pass byte, the place, the two counters and the sheet. The slot of the newborn, of which only the word +0x144 is read, is no entity of the table.
        var newbornSlot = WindTome1Vectors.SlotOf(v.SpawnReturn);
        var table = new SortedDictionary<int, EntityScriptProxy>();
        foreach (var slot in v.Reads.Keys.Where(WindTome1Vectors.IsEntityWord).Select(WindTome1Vectors.SlotOf).Distinct().Where(s => s >= 1).OrderBy(s => s))
        {
            var offsets = v.Reads.Keys.Where(a => WindTome1Vectors.IsEntityWord(a) && WindTome1Vectors.SlotOf(a) == slot).Select(a => (a - WindTome1Vectors.EntityBase) % WindTome1Vectors.EntityStride).ToHashSet();
            if (slot == newbornSlot && offsets.SetEquals(new long[] { 0x144 }))
            {
                continue;
            }

            var entity = new EntityScriptProxy
            {
                Slot = slot,
                Status = (EntityStatus)v.ReadInt(WindTome1Vectors.Word(slot, 0x10)),
                Flags = (uint)v.ReadInt(WindTome1Vectors.Word(slot, 0x6C)),
                HitAnimByte = v.ReadInt(WindTome1Vectors.Word(slot, 0xB4)),
                PosX = v.ReadInt(WindTome1Vectors.Word(slot, 0x114)),
                PosY = v.ReadInt(WindTome1Vectors.Word(slot, 0x118)),
                PosZ = v.ReadInt(WindTome1Vectors.Word(slot, 0x11C), 1) - 1,
                DamagedTickCounter = v.ReadInt(WindTome1Vectors.Word(slot, 0x1CC)),
                FrameCollisionTickCounter = v.ReadInt(WindTome1Vectors.Word(slot, 0x1D0)),
            };
            if (v.ReadInt(WindTome1Vectors.Word(slot, 0x20)) != 0)
            {
                entity.BlockedByEntity = new Entity { Name = "blocker" };
            }

            var sheet = v.ReadWord(WindTome1Vectors.Word(slot, 0x1C4));
            if (sheet != 0)
            {
                entity.BalanceRecord = Sheet((byte)v.ReadWord(sheet + 13));
            }

            table[slot] = entity;
            bench.Host.Born.Add(entity);
        }

        // The birth: the stub of the binary answers a pointer (0 refuses); the host gives the newborn the place asked and a floor such that PosZ <= FloorHeight equals the word +0x144 the code read (D-H4E1-5).
        // The binary tests the word for non-zero (the vectors hold arbitrary words when the memory was random): a word read non-zero is a newborn ON its floor; unread, the pilot did not test it (the branch on a target) and the floor is below.
        int? floorWord = newbornSlot > 0 && v.Read(WindTome1Vectors.Word(newbornSlot, 0x144)) ? v.ReadInt(WindTome1Vectors.Word(newbornSlot, 0x144)) : null;
        bench.Host.RefuseCall = _ => v.SpawnReturn == 0;
        EntityScriptProxy? newborn = null;
        bench.Host.OnBirth = born =>
        {
            var call = bench.Host.SpawnCalls[^1];
            born.Slot = newbornSlot;
            born.Status = EntityStatus.Normal;
            born.PosX = call.X;
            born.PosY = call.Y;
            born.PosZ = call.Z;
            born.FloorHeight = floorWord is { } word && word != 0 ? call.Z : call.Z - 1;
            newborn = born;
        };

        var heroX = hero.PosX;
        var heroY = hero.PosY;
        var heroZ = hero.PosZ;
        var count = v.ReadInt(WindTome1Vectors.CountWord);
        var answer = WindTome1Ai.Drive(hero, count, strikeDuringPose: false, inclusiveBound: false, sortThreshold: 3);

        Assert.True(v.Return == answer, $"{label}: answer {answer}, vector {v.Return}");
        Assert.True((v.Wrote(WindTome1Vectors.Phase) ? v.WroteInt(WindTome1Vectors.Phase) : phase) == hero.ItemUsePhase, $"{label}: phase {hero.ItemUsePhase}");
        var animationWord = WindTome1Vectors.Word(0, 0x88);
        var animationBefore = v.Read(animationWord) ? (uint)v.ReadInt(animationWord) : SentinelAnimation;
        Assert.True((v.Wrote(animationWord) ? (uint)v.WroteInt(animationWord) : animationBefore) == hero.TargetAnimationId, $"{label}: animation {hero.TargetAnimationId:X}");
        Assert.True((v.Wrote(WindTome1Vectors.ItemInUse) ? (uint)v.WroteInt(WindTome1Vectors.ItemInUse) : itemBefore) == hero.ItemInUse, $"{label}: item {hero.ItemInUse:X}");
        Assert.True(v.ReadInt(WindTome1Vectors.Counter) == hero.ItemUseCounter, $"{label}: the counter {hero.ItemUseCounter} is the wrapper's, not the pilot's");
        Assert.True((hero.PosX, hero.PosY, hero.PosZ) == (heroX, heroY, heroZ), $"{label}: the hero is not moved");

        // The last target: a case number (0 for none), written by the strike and cleared by the phase 0, untouched otherwise.
        var lastAfter = v.Wrote(WindTome1Vectors.LastTarget) ? WindTome1Vectors.SlotOf(v.WroteWord(WindTome1Vectors.LastTarget)) : lastBefore;
        Assert.True(lastAfter == hero.ItemLastTargetSlot, $"{label}: last target {hero.ItemLastTargetSlot} (vector {lastAfter})");

        // The generator: the machine has 32 bits of state; a strike at random draws twice, one on a target draws nothing.
        var expectedSeed = v.Wrote(WindTome1Vectors.GeneratorWord) ? (uint)v.WroteWord(WindTome1Vectors.GeneratorWord) : (uint)(v.Read(WindTome1Vectors.GeneratorWord) ? v.ReadWord(WindTome1Vectors.GeneratorWord) : (long)SentinelSeed);
        Assert.True(expectedSeed == unchecked((uint)GameRandom.RandomSeed), $"{label}: generator {unchecked((uint)GameRandom.RandomSeed):X}, vector {expectedSeed:X}");

        // The births asked: SpawnWarpEntity(hero, global page, 22, x, y, z, 0); the Z of the vector is the binary's.
        Assert.True(v.SpawnCalls.Count == bench.Host.SpawnCalls.Count, $"{label}: {bench.Host.SpawnCalls.Count} births asked (vector {v.SpawnCalls.Count})");
        for (var k = 0; k < v.SpawnCalls.Count; k++)
        {
            var c = v.SpawnCalls[k];
            Assert.True((hero, c[1] != 0, (int)c[2], unchecked((int)c[3]), unchecked((int)c[4]), unchecked((int)c[5]) - 1, (int)c[6]) == bench.Host.SpawnCalls[k], $"{label}: birth {k} is {bench.Host.SpawnCalls[k]}");
        }

        // The ForceZ of the newborn: written (0xFFF80000) exactly where the vector wrote it, the default 0 otherwise (a refused birth has no newborn).
        if (v.SpawnCalls.Count > 0 && v.SpawnReturn != 0)
        {
            Assert.NotNull(newborn);
            var forceWord = WindTome1Vectors.Word(newbornSlot, 0xB8);
            Assert.True((v.Wrote(forceWord) ? v.WroteInt(forceWord) : 0) == newborn!.ForceZ, $"{label}: the force of the newborn {newborn.ForceZ}");
        }
        else
        {
            Assert.Null(newborn);
        }

        // The destruction at birth: the pointers the stub journalled, in order (the one-argument destruction; none with an effect).
        Assert.True(v.DestroyCalls.Select(WindTome1Vectors.SlotOf).SequenceEqual(bench.Host.DestroyedAlone.Select(e => e.Slot)), $"{label}: destroyed {string.Join(",", bench.Host.DestroyedAlone.Select(e => e.Slot))}");
        Assert.Empty(bench.Host.Destroyed);

        // The keys the real query wrote (D-H4E1-3): the pointer array and the key array at the same index.
        for (var k = 0; v.Wrote(0x800CC058 + 4 * k); k++)
        {
            var entity = table[WindTome1Vectors.SlotOf(v.WroteWord(0x800CC058 + 4 * k))];
            Assert.True(v.WroteInt(0x800CC158 + 4 * k) == TargetQuery.DistanceKey(hero, entity), $"{label}: key {k} {TargetQuery.DistanceKey(hero, entity)} (vector {v.WroteInt(0x800CC158 + 4 * k)})");
            tally.KeysChecked++;
        }

        // The tally of the fronts.
        if (v.SpawnCalls.Count > 0)
        {
            if (lastAfter != 0)
            {
                tally.TargetBirths++;
                var target = table[lastAfter];
                if (unchecked(target.PosX - heroX) >> 16 == -32768 && unchecked(target.PosY - heroY) >> 16 == -32768)
                {
                    tally.Corner++;
                }
            }
            else
            {
                tally.RandomBirths++;
            }

            if (v.SpawnReturn == 0)
            {
                tally.Refused++;
            }
        }

        tally.Destroyed += v.DestroyCalls.Count;
        if (v.Return == 1 && v.Wrote(WindTome1Vectors.ItemInUse) && v.WroteInt(WindTome1Vectors.ItemInUse) == 0)
        {
            tally.GuardCancelled++;
        }
    }

    [Fact]
    public void D1_ThePilot_EightHundredVectorsOfTheOracle_AreReplayed_AnswerPhaseAnimationItemLastTargetBirthsGeneratorKeysAndTheCancellationOfTheGuard()
    {
        var vectors = WindTome1Vectors.Driver();

        Assert.Equal(800, vectors.Count);
        var tally = new Tally();
        foreach (var v in vectors)
        {
            Replay(v, tally);
            PlayerManager.ItemCancelForTests = null;
        }

        // Both sides of every front are in the sample (the discovery's own tally: 171 strikes on a target, 352 at random, 149 births refused, 55 newborns destroyed, the corner -32 768 px 22 times).
        Assert.Equal(171, tally.TargetBirths);
        Assert.Equal(352, tally.RandomBirths);
        Assert.Equal(149, tally.Refused);
        Assert.Equal(55, tally.Destroyed);
        Assert.Equal(22, tally.Corner);
        Assert.True(tally.GuardCancelled > 0, "the guard cancels");
        Assert.True(tally.KeysChecked > 500, $"{tally.KeysChecked} keys of the query checked");
        Assert.Contains(vectors, v => v.ReadInt(WindTome1Vectors.Phase) == 0 && v.Wrote(WindTome1Vectors.LastTarget) && v.WroteWord(WindTome1Vectors.LastTarget) == 0);
        Assert.Contains(vectors, v => v.ReadInt(WindTome1Vectors.Phase) == 1 && v.Return == 0 && v.Wrote(WindTome1Vectors.Word(0, 0x88)) && v.WroteInt(WindTome1Vectors.Word(0, 0x88)) == End);
        Assert.Contains(vectors, v => v.ReadInt(WindTome1Vectors.Phase) == 2 && v.Return == 0);
        Assert.Contains(vectors, v => v.ReadInt(WindTome1Vectors.Phase) == 2 && v.Return == 1);
        Assert.Contains(vectors, v => v.ReadInt(WindTome1Vectors.Phase) is < 0 or > 2 && v.Return == 0);
        Assert.Contains(vectors, v => v.ReadInt(WindTome1Vectors.Phase) == 1 && v.Return == 1 && v.Read(WindTome1Vectors.ItemInUse));
    }

    // ------------------------------------------------------------------------------------------------------------------------------------------------------------------------
    // The bench by hand.
    // ------------------------------------------------------------------------------------------------------------------------------------------------------------------------

    private sealed class Hand
    {
        internal BombHandsBench Bench = null!;
        internal EntityScriptProxy Hero => Bench.Hero;

        /// <summary>A class A candidate in the case <paramref name="slot"/> at the pixel (X, Y), at the height <paramref name="z"/> (raw), on the table the query walks.</summary>
        internal EntityScriptProxy Target(int slot, int x, int y, int z = 0)
        {
            var target = new EntityScriptProxy { Slot = slot, Status = EntityStatus.Normal, Flags = EntityFlags.ClassA, PosX = x << 16, PosY = y << 16, PosZ = z, BalanceRecord = Sheet(0) };
            Bench.Host.Born.Add(target);
            return target;
        }
    }

    /// <summary>A hero in the phase <paramref name="phase"/> with the counter <paramref name="counter"/> and the animation <paramref name="animation"/> at (100, 100, 0) px, the wind tome 1 in use, the births accepted (the newborn in the case 40, above its floor).</summary>
    private static Hand Hero(int phase, int counter, uint animation, int slope = 0, uint item = Tome, int last = 0)
    {
        var hand = new Hand { Bench = BombHandsBench.Create(effectStage: false) };
        var hero = hand.Hero;
        hero.PosX = 100 << 16;
        hero.PosY = 100 << 16;
        hero.PosZ = 0;
        hero.TargetAnimationId = animation;
        hero.Slope_18c = slope;
        hero.ItemInUse = item;
        hero.ItemUsePhase = phase;
        hero.ItemUseCounter = counter;
        hero.ItemLastTargetSlot = last;
        hand.Bench.Host.OnBirth = Newborn(hand.Bench, aboveFloor: true);
        SeamCancel();
        return hand;
    }

    /// <summary>The host's birth: the newborn in the case 40 at the place asked, one unit above its floor or exactly on it.</summary>
    private static Action<EntityScriptProxy> Newborn(BombHandsBench bench, bool aboveFloor)
        => born =>
        {
            var call = bench.Host.SpawnCalls[^1];
            born.Slot = 40;
            born.Status = EntityStatus.Normal;
            born.PosX = call.X;
            born.PosY = call.Y;
            born.PosZ = call.Z;
            born.FloorHeight = aboveFloor ? call.Z - 1 : call.Z;
        };

    /// <summary>The pilot with the settings of the keys' table (D-H4E1-7) and the count the production computes.</summary>
    private static int Drive(Hand hand, bool strike = false, bool inclusive = true, int sort = 2)
        => WindTome1Ai.Drive(hand.Hero, TargetQuery.StoredCount(hand.Bench.Host.SpawnedEntities), strike, inclusive, sort);

    /// <summary>The two draws of a strike at random from <paramref name="seed"/> (X below 0xC00001 first, then Y below 0x800001) and the state after them; the generator is put back at <paramref name="seed"/>.</summary>
    private static (int X, int Y, ulong After) Draws(ulong seed)
    {
        GameRandom.RandomSeed = seed;
        var x = EnemyHelpers.Below(0xC00001);
        var y = EnemyHelpers.Below(0x800001);
        var after = GameRandom.RandomSeed;
        GameRandom.RandomSeed = seed;
        return (x, y, after);
    }

    // ------------------------------------------------------------------------------------------------------------------------------------------------------------------------
    // (d2) a refused birth.
    // ------------------------------------------------------------------------------------------------------------------------------------------------------------------------

    [Fact]
    public void D2_ABirthRefused_WithATarget_StoresTheLastTarget_AndWritesNoForce_NextToTheBirthAccepted_ThatWritesTheForceOfTheStrike()
    {
        var accepted = Hero(1, 40, Hold);
        accepted.Target(1, 140, 100);
        GameRandom.RandomSeed = SentinelSeed;
        Assert.Equal(0, Drive(accepted));
        var born = Assert.Single(accepted.Bench.Host.Born, b => b.Slot == 40);
        Assert.Equal(unchecked((int)0xFFF80000), born.ForceZ);
        Assert.Equal(1, accepted.Hero.ItemLastTargetSlot);
        Assert.Equal(SentinelSeed, GameRandom.RandomSeed); // a strike on a target draws nothing.

        var refused = Hero(1, 40, Hold);
        var target = refused.Target(1, 140, 100);
        refused.Bench.Host.RefuseCall = _ => true;
        GameRandom.RandomSeed = SentinelSeed;
        Assert.Equal(0, Drive(refused));
        var call = Assert.Single(refused.Bench.Host.SpawnCalls);
        Assert.Equal((refused.Hero, false, StrikeSprite, target.PosX, target.PosY, 0x800000, 0), call);
        Assert.Equal(1, refused.Hero.ItemLastTargetSlot); // the last target is stored even if the birth fails.
        Assert.Equal(SentinelSeed, GameRandom.RandomSeed);
        Assert.Empty(refused.Bench.Host.Born.Where(b => b.Slot == 40));
        Assert.Empty(refused.Bench.Host.DestroyedAlone);
    }

    [Fact]
    public void D2_ABirthRefused_AtRandom_DrawsTwiceAllTheSame_ClearsTheLastTarget_AndRaisesNothing_NextToTheBirthAccepted()
    {
        var accepted = Hero(1, 50, Hold, last: 7);
        var (x, y, after) = Draws(SentinelSeed);
        Assert.Equal(0, Drive(accepted));
        var seedAfter = GameRandom.RandomSeed;
        Assert.Equal(after, seedAfter);
        Assert.Equal((accepted.Hero, false, StrikeSprite, accepted.Hero.PosX + x - 0x600000, accepted.Hero.PosY + y - 0x400000, 0x800000, 0), Assert.Single(accepted.Bench.Host.SpawnCalls));
        Assert.Equal(0, accepted.Hero.ItemLastTargetSlot);

        var refused = Hero(1, 50, Hold, last: 7);
        refused.Bench.Host.RefuseCall = _ => true;
        GameRandom.RandomSeed = SentinelSeed;
        Assert.Equal(0, Drive(refused));
        Assert.Equal(seedAfter, GameRandom.RandomSeed); // the two draws are made before the birth.
        Assert.NotEqual(SentinelSeed, GameRandom.RandomSeed);
        Assert.Equal(0, refused.Hero.ItemLastTargetSlot);
        Assert.Single(refused.Bench.Host.SpawnCalls);
        Assert.Empty(refused.Bench.Host.Born.Where(b => b.Slot == 40));
        Assert.Empty(refused.Bench.Host.DestroyedAlone);
    }

    // ------------------------------------------------------------------------------------------------------------------------------------------------------------------------
    // (d3) the guard and the gate.
    // ------------------------------------------------------------------------------------------------------------------------------------------------------------------------

    [Fact]
    public void D3_TheGuard_OnTheSlope4_OrInAnotherAnimation_CancelsTheItem_AnswersOne_AndDoesNothingElse_NextToTheStrikeItSavesFromCancelling()
    {
        foreach (var (phase, animation, slope) in new[] { (1, Hold, 4), (1, Cast, 4), (1, 0x31u, 0), (1, 0u, 0), (0, Hold, 4), (0, 0x31u, 0), (1, End, 0) })
        {
            var hand = Hero(phase, 40, animation, slope);
            hand.Target(1, 140, 100);
            GameRandom.RandomSeed = SentinelSeed;

            var answer = Drive(hand, strike: true);

            var label = $"phase {phase}, animation {animation:X}, slope {slope}";
            Assert.True(answer == 1, label);
            Assert.True(hand.Hero.ItemInUse == 0, label); // freed by the general cancellation, the cancellation of the tome being neutral.
            Assert.True(hand.Bench.Host.SpawnCalls.Count == 0 && SentinelSeed == GameRandom.RandomSeed, label);
            Assert.True(hand.Hero.TargetAnimationId == animation && hand.Hero.ItemUsePhase == (phase == 0 ? 1 : phase), label); // the phase 0 passes to the phase 1 before the guard.
            Assert.True(hand.Bench.Host.DestroyedAlone.Count == 0, label);
        }

        // Next to it, the same hero on the land in the cast: the strike is made and the item stays in use.
        var strike = Hero(1, 40, Hold);
        strike.Target(1, 140, 100);
        Assert.Equal(0, Drive(strike));
        Assert.Equal(Tome, strike.Hero.ItemInUse);
        Assert.Single(strike.Bench.Host.SpawnCalls);
    }

    [Fact]
    public void D3_TheGateOf0x33_InTheFaithfulMode_StopsTheStrikeInThePose0x32WithoutAQuery_NextToTheAnimation0x33ThatAsks_AndToTheSettingThatLetsThePoseStrike()
    {
        var pose = Hero(1, 40, Cast);
        pose.Target(1, 140, 100);
        GameRandom.RandomSeed = SentinelSeed;
        Assert.Equal(0, Drive(pose, strike: false));
        Assert.Empty(pose.Bench.Host.SpawnCalls); // no query, no birth, no draw.
        Assert.Equal(SentinelSeed, GameRandom.RandomSeed);
        Assert.Equal(0, pose.Hero.ItemLastTargetSlot);

        var hold = Hero(1, 40, Hold);
        hold.Target(1, 140, 100);
        Assert.Equal(0, Drive(hold, strike: false));
        Assert.Single(hold.Bench.Host.SpawnCalls);
        Assert.Equal(1, hold.Hero.ItemLastTargetSlot);

        var letting = Hero(1, 40, Cast);
        letting.Target(1, 140, 100);
        Assert.Equal(0, Drive(letting, strike: true));
        Assert.Single(letting.Bench.Host.SpawnCalls);
        Assert.Equal(1, letting.Hero.ItemLastTargetSlot);

        // A counter below the first entry of the table strikes nothing, whatever the setting; the counter 30 does (next to 29).
        foreach (var counter in new[] { 0, 29 })
        {
            var early = Hero(1, counter, Hold);
            early.Target(1, 140, 100);
            Assert.Equal(0, Drive(early, strike: true));
            Assert.Empty(early.Bench.Host.SpawnCalls);
        }

        var first = Hero(1, 30, Hold);
        first.Target(1, 140, 100);
        Assert.Equal(0, Drive(first));
        Assert.Single(first.Bench.Host.SpawnCalls);
    }

    // ------------------------------------------------------------------------------------------------------------------------------------------------------------------------
    // (d4) the phase 2, (d5) the phase 0, (d6) the end.
    // ------------------------------------------------------------------------------------------------------------------------------------------------------------------------

    [Fact]
    public void D4_ThePhase2_AnswersZeroWhileTheAnimationIs0x34_OneOtherwise_WithNoGuard_AndAnyOtherPhaseAnswersZeroAndWritesNothing()
    {
        Assert.Equal(0, Drive(Hero(2, 120, End)));
        Assert.Equal(1, Drive(Hero(2, 120, 0)));
        Assert.Equal(1, Drive(Hero(2, 120, Hold)));

        // No guard: the slope 4 in the phase 2 does not free the item (the wrapper does, on the answer); next to the phase 1, where the same slope cancels.
        var swimming = Hero(2, 120, End, slope: 4);
        Assert.Equal(0, Drive(swimming));
        Assert.Equal(Tome, swimming.Hero.ItemInUse);
        var guarded = Hero(1, 120, End, slope: 4);
        Assert.Equal(1, Drive(guarded));
        Assert.Equal(0u, guarded.Hero.ItemInUse);

        foreach (var phase in new[] { 3, 4, 100, int.MaxValue, -1, int.MinValue })
        {
            var hand = Hero(phase, 40, Hold, last: 9);
            hand.Target(1, 140, 100);
            GameRandom.RandomSeed = SentinelSeed;
            Assert.True(Drive(hand) == 0, $"phase {phase}");
            Assert.Equal((Tome, phase, 40, Hold, 9), (hand.Hero.ItemInUse, hand.Hero.ItemUsePhase, hand.Hero.ItemUseCounter, hand.Hero.TargetAnimationId, hand.Hero.ItemLastTargetSlot));
            Assert.Empty(hand.Bench.Host.SpawnCalls);
            Assert.Equal(SentinelSeed, GameRandom.RandomSeed);
        }
    }

    [Fact]
    public void D5_ThePhase0_ClearsTheLastTarget_GoesToThePhase1_AndStrikesInTheSameCall_WithNoTestOfTheAnimation()
    {
        // No strike this tick (the counter 5): the phase 0 clears the last target and passes to the phase 1 with no test of the animation (the pose 0x32 and the hold 0x33 alike)...
        foreach (var animation in new[] { Cast, Hold })
        {
            var quiet = Hero(0, 5, animation, last: 7);
            Assert.Equal(0, Drive(quiet));
            Assert.True(quiet.Hero.ItemLastTargetSlot == 0 && quiet.Hero.ItemUsePhase == 1, $"animation {animation:X}");
            Assert.Empty(quiet.Bench.Host.SpawnCalls);
            Assert.Equal(Tome, quiet.Hero.ItemInUse);
        }

        // ...but the phase 1 it chains into has its guard: an animation outside 0x32 and 0x33 cancels the item at once, the last target cleared all the same.
        var cancelled = Hero(0, 5, 0u, last: 7);
        Assert.Equal(1, Drive(cancelled));
        Assert.True(cancelled.Hero.ItemLastTargetSlot == 0 && cancelled.Hero.ItemUsePhase == 1 && cancelled.Hero.ItemInUse == 0u);

        // The counter 40 with the animation 0x33: the strike is made in the SAME call, on the target found (the old last target was cleared first: the same case is a candidate again).
        var striking = Hero(0, 40, Hold, last: 1);
        striking.Target(1, 140, 100);
        Assert.Equal(0, Drive(striking));
        Assert.Equal(1, striking.Hero.ItemUsePhase);
        var call = Assert.Single(striking.Bench.Host.SpawnCalls);
        Assert.Equal(140 << 16, call.X);
        Assert.Equal(1, striking.Hero.ItemLastTargetSlot);

        // The same hero in the phase 1 with the same last target: the target is skipped, the strike is at random (the phase 0 above cleared it).
        var kept = Hero(1, 40, Hold, last: 1);
        kept.Target(1, 140, 100);
        Assert.Equal(0, Drive(kept));
        Assert.NotEqual(140 << 16, Assert.Single(kept.Bench.Host.SpawnCalls).X);
        Assert.Equal(0, kept.Hero.ItemLastTargetSlot);
    }

    [Fact]
    public void D6_TheEnd_AtTheCounter100_PosesThe0x34AndThePhase2_InTheSameCallAsTheStrike_AndTheCounter101WithoutAPassBy100PosesThemWithoutAStrike()
    {
        var last = Hero(1, 100, Hold);
        last.Target(1, 140, 100);
        Assert.Equal(0, Drive(last));
        Assert.Equal((End, 2), (last.Hero.TargetAnimationId, last.Hero.ItemUsePhase));
        Assert.Single(last.Bench.Host.SpawnCalls);

        var late = Hero(1, 101, Hold);
        late.Target(1, 140, 100);
        Assert.Equal(0, Drive(late));
        Assert.Equal((End, 2), (late.Hero.TargetAnimationId, late.Hero.ItemUsePhase));
        Assert.Empty(late.Bench.Host.SpawnCalls);

        // Next to them, the counters 99 and 31 end nothing and strike nothing; the counter 90 strikes (a multiple of ten of the table) and ends nothing.
        foreach (var counter in new[] { 99, 31 })
        {
            var between = Hero(1, counter, Hold);
            between.Target(1, 140, 100);
            Assert.Equal(0, Drive(between));
            Assert.Equal((Hold, 1), (between.Hero.TargetAnimationId, between.Hero.ItemUsePhase));
            Assert.Empty(between.Bench.Host.SpawnCalls);
        }

        var ninety = Hero(1, 90, Hold);
        ninety.Target(1, 140, 100);
        Assert.Equal(0, Drive(ninety));
        Assert.Equal((Hold, 1), (ninety.Hero.TargetAnimationId, ninety.Hero.ItemUsePhase));
        Assert.Single(ninety.Bench.Host.SpawnCalls);

        // Every counter of the table strikes, in a multiple of ten from 30 to 100, and no other counter of 0 to 130 does.
        var struck = new List<int>();
        for (var counter = 0; counter <= 130; counter++)
        {
            var hand = Hero(1, counter, Hold);
            Drive(hand);
            if (hand.Bench.Host.SpawnCalls.Count > 0)
            {
                struck.Add(counter);
            }
        }

        Assert.Equal(new[] { 30, 40, 50, 60, 70, 80, 90, 100 }, struck);
    }

    // ------------------------------------------------------------------------------------------------------------------------------------------------------------------------
    // (d7) the bounds of the choice of the target.
    // ------------------------------------------------------------------------------------------------------------------------------------------------------------------------

    /// <summary>Hero at (300, 300) px; one candidate at the offset (<paramref name="dx"/>, <paramref name="dy"/>) px: the strike goes ON it (true) or at random (false).</summary>
    private static bool Retained(int dx, int dy)
    {
        var hand = Hero(1, 40, Hold);
        hand.Hero.PosX = 300 << 16;
        hand.Hero.PosY = 300 << 16;
        var target = hand.Target(1, 300 + dx, 300 + dy);
        Drive(hand);
        var call = Assert.Single(hand.Bench.Host.SpawnCalls);
        var onTarget = call.X == target.PosX && call.Y == target.PosY;
        Assert.Equal(onTarget ? 1 : 0, hand.Hero.ItemLastTargetSlot);
        return onTarget;
    }

    [Theory]
    [InlineData(160, 0)]
    [InlineData(-160, 0)]
    [InlineData(0, 160)]
    [InlineData(0, -160)]
    [InlineData(128, 96)]
    public void D7a_TheKey25600Passes_InTheFourDirections_AndTheKey25601Stops(int dx, int dy)
    {
        Assert.Equal(25600, dx * dx + dy * dy);
        Assert.True(Retained(dx, dy), $"({dx}, {dy}) is {dx * dx + dy * dy}");

        // The same directions one pixel off the edge on the other axis: the key is 25 601 (160, 1), and 25 921 (161, 0): no target, the strike is at random.
        if (dx == 160 || dx == -160)
        {
            Assert.False(Retained(dx, 1), "25601 east/west");
            Assert.False(Retained(dx + Math.Sign(dx), 0), "25921 east/west");
        }
        else if (dy == 160 || dy == -160)
        {
            Assert.False(Retained(1, dy), "25601 north/south");
            Assert.False(Retained(0, dy + Math.Sign(dy)), "25921 north/south");
        }
    }

    [Fact]
    public void D7b_TheHeightOfTheTarget_Hero80PixelsPasses_OneRawUnitMoreSkipsItAndTheSearchGoesOn()
    {
        // The target exactly 0x500000 above the hero passes; one raw unit more is skipped (signed, strict).
        var pass = Hero(1, 40, Hold);
        var ok = pass.Target(1, 140, 100, z: 0x500000);
        Drive(pass);
        Assert.Equal((ok.PosX, ok.PosY), (Assert.Single(pass.Bench.Host.SpawnCalls).X, Assert.Single(pass.Bench.Host.SpawnCalls).Y));
        Assert.Equal(1, pass.Hero.ItemLastTargetSlot);

        var skip = Hero(1, 40, Hold);
        var high = skip.Target(1, 140, 100, z: 0x500001);
        Drive(skip);
        var atRandom = Assert.Single(skip.Bench.Host.SpawnCalls);
        Assert.NotEqual((high.PosX, high.PosY), (atRandom.X, atRandom.Y));
        Assert.Equal(0, skip.Hero.ItemLastTargetSlot);

        // The search goes on after a skip: the nearer too-high candidate first, then the farther one that passes is the target.
        var onward = Hero(1, 40, Hold);
        onward.Target(1, 120, 100, z: 0x500001);
        var good = onward.Target(2, 150, 100);
        Drive(onward);
        Assert.Equal((good.PosX, good.PosY), (Assert.Single(onward.Bench.Host.SpawnCalls).X, Assert.Single(onward.Bench.Host.SpawnCalls).Y));
        Assert.Equal(2, onward.Hero.ItemLastTargetSlot);

        // And a negative height (the hero above) passes: the comparison is signed.
        var below = Hero(1, 40, Hold);
        below.Hero.PosZ = 0x400000;
        var low = below.Target(1, 140, 100, z: unchecked((int)0xF0000000));
        Drive(below);
        Assert.Equal((low.PosX, low.PosY), (Assert.Single(below.Bench.Host.SpawnCalls).X, Assert.Single(below.Bench.Host.SpawnCalls).Y));
    }

    [Fact]
    public void D7c_D8_UnderTheSortFromThreeAndFewerThanThreeResults_AFarCandidateInFrontStopsTheSearch_NextToTheNearOneInFront()
    {
        // The results stay in the order of the cases (no sort under 3): the far candidate (case 1) is the first not skipped; it is too far, the search stops and the strike is at random.
        var far = Hero(1, 40, Hold);
        var farTarget = far.Target(1, 350, 100);
        far.Target(2, 140, 100);
        Drive(far, inclusive: true, sort: 3);
        Assert.NotEqual((farTarget.PosX, farTarget.PosY), (Assert.Single(far.Bench.Host.SpawnCalls).X, Assert.Single(far.Bench.Host.SpawnCalls).Y));
        Assert.Equal(0, far.Hero.ItemLastTargetSlot);

        // The near candidate in front: it is the target.
        var near = Hero(1, 40, Hold);
        var nearTarget = near.Target(1, 140, 100);
        near.Target(2, 350, 100);
        Drive(near, inclusive: true, sort: 3);
        Assert.Equal((nearTarget.PosX, nearTarget.PosY), (Assert.Single(near.Bench.Host.SpawnCalls).X, Assert.Single(near.Bench.Host.SpawnCalls).Y));
        Assert.Equal(1, near.Hero.ItemLastTargetSlot);

        // With the sort from two (production), the far one in front is sorted behind the near one: D8 has no effect, the near one is the target.
        var sorted = Hero(1, 40, Hold);
        sorted.Target(1, 350, 100);
        var nearAfter = sorted.Target(2, 140, 100);
        Drive(sorted, inclusive: true, sort: 2);
        Assert.Equal((nearAfter.PosX, nearAfter.PosY), (Assert.Single(sorted.Bench.Host.SpawnCalls).X, Assert.Single(sorted.Bench.Host.SpawnCalls).Y));
        Assert.Equal(2, sorted.Hero.ItemLastTargetSlot);
    }

    [Fact]
    public void D7d_TheLastTarget_IsSkippedByCase_AnEntityBornInTheSameCaseToo_NextToTheTargetThatWasNotTheLastOne()
    {
        // The last target (case 1) is skipped, the next candidate (case 2) is retained.
        var skipped = Hero(1, 50, Hold, last: 1);
        skipped.Target(1, 140, 100);
        var second = skipped.Target(2, 100, 150);
        Drive(skipped);
        Assert.Equal((second.PosX, second.PosY), (Assert.Single(skipped.Bench.Host.SpawnCalls).X, Assert.Single(skipped.Bench.Host.SpawnCalls).Y));
        Assert.Equal(2, skipped.Hero.ItemLastTargetSlot);

        // Next to it, the last target was another case (2): the near one (case 1) is retained.
        var other = Hero(1, 50, Hold, last: 2);
        var first = other.Target(1, 140, 100);
        other.Target(2, 100, 150);
        Drive(other);
        Assert.Equal((first.PosX, first.PosY), (Assert.Single(other.Bench.Host.SpawnCalls).X, Assert.Single(other.Bench.Host.SpawnCalls).Y));
        Assert.Equal(1, other.Hero.ItemLastTargetSlot);

        // An entity born in the case of the old target, another object: skipped as the old one is (the pointers of the binary are cases).
        var reborn = Hero(1, 50, Hold, last: 1);
        var newcomer = reborn.Target(1, 140, 100);
        newcomer.Slot = 1;
        reborn.Target(2, 100, 150);
        Drive(reborn);
        Assert.Equal(2, reborn.Hero.ItemLastTargetSlot);

        // The only candidate is the last target: nothing else, the strike is at random.
        var alone = Hero(1, 50, Hold, last: 1);
        alone.Target(1, 140, 100);
        Drive(alone);
        Assert.Equal(0, alone.Hero.ItemLastTargetSlot);
        Assert.NotEqual(140 << 16, Assert.Single(alone.Bench.Host.SpawnCalls).X);
    }

    // ------------------------------------------------------------------------------------------------------------------------------------------------------------------------
    // (d8) the test of the birth floor.
    // ------------------------------------------------------------------------------------------------------------------------------------------------------------------------

    [Fact]
    public void D8_ARandomNewbornAtItsFloorOrBelow_IsDestroyedWithoutAnEffect_NoForceIsWritten_TwoDrawsAreMade_AndTheLastTargetIsCleared_NextToTheNewbornAboveItsFloor_ThatReceivesTheForce()
    {
        foreach (var below in new[] { 0, 1, 1000 })
        {
            var hand = Hero(1, 50, Hold, last: 7);
            hand.Bench.Host.OnBirth = born =>
            {
                var call = hand.Bench.Host.SpawnCalls[^1];
                born.Slot = 40;
                born.Status = EntityStatus.Normal;
                born.PosZ = call.Z;
                born.FloorHeight = call.Z + below;
            };
            var (x, y, seedAfterTwo) = Draws(SentinelSeed);

            Assert.Equal(0, Drive(hand));

            var label = $"floor {below} above the newborn";
            var born = Assert.Single(hand.Bench.Host.Born, b => b.Slot == 40);
            Assert.True(0 == born.ForceZ, label);
            Assert.True(hand.Bench.Host.DestroyedAlone.SequenceEqual(new[] { born }) && hand.Bench.Host.Destroyed.Count == 0, label);
            Assert.True(seedAfterTwo == GameRandom.RandomSeed, label); // two draws.
            Assert.True(hand.Hero.ItemLastTargetSlot == 0, label);
            Assert.Equal((hand.Hero.PosX + x - 0x600000, hand.Hero.PosY + y - 0x400000), (hand.Bench.Host.SpawnCalls[0].X, hand.Bench.Host.SpawnCalls[0].Y));
        }

        // The same newborn one unit above its floor: not destroyed, the force of the strike; and an IsOnGround posed on it changes nothing (the word is never read).
        foreach (var onGround in new[] { 0, 1 })
        {
            var hand = Hero(1, 50, Hold, last: 7);
            hand.Bench.Host.OnBirth = born =>
            {
                var call = hand.Bench.Host.SpawnCalls[^1];
                born.Slot = 40;
                born.Status = EntityStatus.Normal;
                born.PosZ = call.Z;
                born.FloorHeight = call.Z - 1;
                born.IsOnGround = onGround;
            };
            Assert.Equal(0, Drive(hand));
            var born = Assert.Single(hand.Bench.Host.Born, b => b.Slot == 40);
            Assert.Equal(unchecked((int)0xFFF80000), born.ForceZ);
            Assert.Empty(hand.Bench.Host.DestroyedAlone);
            Assert.Equal(0, hand.Hero.ItemLastTargetSlot);
        }

        // On the contrary a newborn at its floor on a posed IsOnGround 0 is destroyed all the same: the test is PosZ <= FloorHeight.
        var onFloor = Hero(1, 50, Hold);
        onFloor.Bench.Host.OnBirth = born =>
        {
            var call = onFloor.Bench.Host.SpawnCalls[^1];
            born.Slot = 40;
            born.Status = EntityStatus.Normal;
            born.PosZ = call.Z;
            born.FloorHeight = call.Z;
            born.IsOnGround = 0;
        };
        Drive(onFloor);
        Assert.Single(onFloor.Bench.Host.DestroyedAlone);
    }

    [Fact]
    public void D8_ThePilotDoesNotTestTheFloorOfAStrikeOnATarget_TheForceIsWrittenWhateverTheFloorOfTheNewborn()
    {
        var hand = Hero(1, 40, Hold);
        hand.Target(1, 140, 100);
        hand.Bench.Host.OnBirth = Newborn(hand.Bench, aboveFloor: false);
        Assert.Equal(0, Drive(hand));
        var born = Assert.Single(hand.Bench.Host.Born, b => b.Slot == 40);
        Assert.Equal(unchecked((int)0xFFF80000), born.ForceZ);
        Assert.Empty(hand.Bench.Host.DestroyedAlone);
        Assert.Equal(1, hand.Hero.ItemLastTargetSlot);
    }
}
