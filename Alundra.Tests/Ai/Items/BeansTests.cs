#nullable enable
using System;
using System.Collections.Generic;
using System.Linq;
using CasaEngine.Framework.Scene.Entities;
using Xunit;
using Alundra.Ai.Items;
using Alundra.Entities;
using Alundra.Hero;
using Alundra.Rng;
using Alundra.Session;
using Alundra.Tests.Audio;
using Alundra.Tests.Hero;

namespace Alundra.Tests.Ai.Items;

/// <summary>
/// E20.h3c T1, phase A (docs/plan-e20-heros.md section 1.30.4a, tests (c1) to (c5)): the start of the beans (<c>0x80034224</c>), their driver (<c>0x80035204</c>), their cancellation (<c>0x80034ACC</c>), C73 (<c>0x8007BB30</c>, the tick) and E21 (<c>0x8007F7CC</c>, the deactivation), called
/// directly on a hero, a bean and a world made by hand (<see cref="BombHandsBench"/>, the bench of the bomb). The expected values are the 25 vectors of each function that the critic of h3 made from the real code of the binary (<c>docs/plan-e20-annexe/e20-h3/critic/results/goldens_critic.json</c>, replayed in
/// the T0 of h3c from an empty memory and regenerated identical), replayed field by field, and hand cases next to them; each case without effect is set next to a positive case in the same test. The 25 vectors of E21 hold no waking of a pot (no support has the sprite type <c>0x199</c>): the waking cases are written
/// from the facts of the reading (F8, the critique confirmed them on 6 000 random vectors, 43 of 43 instructions) and say so. No production path calls these functions yet (the entries <c>0x1F</c> of the tables and the registry are the phase B).
/// </summary>
[Collection(MusicPlayerSingletonCollection.Name)]
public sealed class BeansTests : IDisposable
{
    private const string Goldens = "e20-h3/critic/results/goldens_critic.json";
    private const uint HeroBase = 0x80127D30;
    private const uint ItemInUseAddress = 0x80127164;
    private const int BeansItem = 0x1F;
    private const int BombItem = 0x23;
    private const int Px = CarryBench.Px;
    private const int PotType = 0x199;

    private readonly ulong _previousSeed = GameRandom.RandomSeed;

    public BeansTests() => Reset();

    public void Dispose()
    {
        GameRandom.RandomSeed = _previousSeed;
        Reset();
    }

    private static void Reset()
    {
        PlayerManager.ItemStartForTests = null;
        PlayerManager.ItemDriverForTests = null;
        PlayerManager.ItemCancelForTests = null;
        PlayerManager.ItemStubCallsForTests = null;
        GameState.Instance.ResetForTests();
    }

    private static int Raw(BombVector vector, uint address) => unchecked((int)vector.Word(address));

    /// <summary>The word read at <paramref name="offset"/> from the entity of the vector, as a signed number.</summary>
    private static int Off(BombVector vector, uint offset) => unchecked((int)vector.Read(offset));

    /// <summary>A bean the world lists (type 1) in the status <paramref name="status"/>, in nobody's hands.</summary>
    private static EntityScriptProxy AddBean(BombHandsBench bench, EntityStatus status = EntityStatus.Normal)
    {
        var bean = bench.AddBomb(status);
        bean.SpriteType = 1;
        return bean;
    }

    // ------------------------------------------------------------------------------------------------------------------------------------------------------------------------
    // (c1) the start.
    // ------------------------------------------------------------------------------------------------------------------------------------------------------------------------

    /// <summary>A hero and a world that hold the words one vector of the start read: the hero's position, ground, slope, item in use and carried entity, and the birth the stub handed back.</summary>
    private static BombHandsBench StartWorld(BombVector vector)
    {
        var bench = BombHandsBench.Create();
        var hero = bench.Hero;
        hero.PosX = Raw(vector, HeroBase + 0x114);
        hero.PosY = Raw(vector, HeroBase + 0x118);
        hero.PosZ = Raw(vector, HeroBase + 0x11C) - 1; // the DLL's frame of Z is one raw unit under the binary's.
        hero.HeroAirborne = vector.Word(HeroBase + 0x144) == 0;
        hero.Slope_18c = Raw(vector, HeroBase + 0x18C);
        hero.ItemInUse = vector.Word(ItemInUseAddress);
        if (vector.Word(HeroBase + 0x2C) != 0)
        {
            hero.CarriedEntity = new Entity { Name = "held" };
        }

        if (vector.SpawnReturn == 0)
        {
            bench.Host.TableIsFull = true;
            return bench;
        }

        bench.Host.OnBirth = entity =>
        {
            entity.LogicContextEntity = new Entity { Name = "born bean" };
            entity.PosX = Raw(vector, vector.SpawnReturn + 0x114);
            entity.PosY = Raw(vector, vector.SpawnReturn + 0x118);
            entity.PosZ = Raw(vector, vector.SpawnReturn + 0x11C) - 1;
        };
        return bench;
    }

    [Fact]
    public void B1_Start_TheTwentyFiveVectorsOfTheOracle_AreReplayedWordForWord_TheRefusalsTheNullBirthAndTheStart()
    {
        var vectors = BombVector.Load(Goldens, "start_beans");

        Assert.Equal(25, vectors.Count);
        int started = 0, refused = 0, nullBirth = 0;
        foreach (var vector in vectors)
        {
            var bench = StartWorld(vector);
            var hero = bench.Hero;
            var heldBefore = hero.CarriedEntity;
            var spawned = vector.Journal.SingleOrDefault(j => j.Kind == "spawn");

            var answer = BeansAi.Start(hero);

            var bornEntity = bench.Host.Born.Skip(1).SingleOrDefault();
            Assert.Equal((int)vector.Return!.Value, answer);
            if (vector.Journal.Any(j => j.Kind == "sound"))
            {
                // a refusal: the sound 3, no birth, nothing written.
                Assert.Equal(new[] { 3 }, bench.Sounds);
                Assert.Empty(bench.Host.SpawnCalls);
                Assert.Same(heldBefore, hero.CarriedEntity);
                Assert.Equal(99u, hero.TargetAnimationId);
                refused++;
                continue;
            }

            Assert.Empty(bench.Sounds); // a birth, successful or not, is silent.
            var call = Assert.Single(bench.Host.SpawnCalls);
            Assert.Equal((hero, false, 1, hero.PosX, hero.PosY, hero.PosZ, 0), call);
            Assert.Equal((unchecked((int)spawned.Arguments[3]), unchecked((int)spawned.Arguments[4]), unchecked((int)spawned.Arguments[5]) - 1), (call.X, call.Y, call.Z));
            if (answer == 1)
            {
                // the table was full: nothing more happens.
                Assert.Null(bornEntity);
                Assert.Same(heldBefore, hero.CarriedEntity);
                Assert.Equal(99u, hero.TargetAnimationId);
                nullBirth++;
                continue;
            }

            Assert.NotNull(bornEntity);
            Assert.Same(bornEntity!.LogicContextEntity, hero.CarriedEntity);
            Assert.Same(hero.LogicContextEntity, bornEntity.PlatformEntity);
            Assert.Equal(unchecked(vector.Word(vector.SpawnReturn + 0x114) - vector.Word(HeroBase + 0x114)), unchecked((uint)hero.RelativeWarpOffsetX));
            Assert.Equal(unchecked(vector.Word(vector.SpawnReturn + 0x118) - vector.Word(HeroBase + 0x118)), unchecked((uint)hero.RelativeWarpOffsetY));
            Assert.Equal(unchecked(vector.Word(vector.SpawnReturn + 0x11C) - vector.Word(HeroBase + 0x11C)), unchecked((uint)hero.RelativeWarpOffsetZ));
            foreach (var (address, actual) in new[] { (HeroBase + 0x30, hero.RelativeWarpOffsetX), (HeroBase + 0x34, hero.RelativeWarpOffsetY), (HeroBase + 0x38, hero.RelativeWarpOffsetZ) })
            {
                if (vector.Writes.TryGetValue(address, out var written))
                {
                    Assert.Equal(written, unchecked((uint)actual));
                }
            }

            Assert.Equal(vector.Word(HeroBase + 0x144) != 0 ? 5u : 0xBu, hero.TargetAnimationId);
            if (vector.Writes.TryGetValue(HeroBase + 0x88, out var animation))
            {
                Assert.Equal(animation, hero.TargetAnimationId);
            }

            started++;
        }

        Assert.Equal((3, 18, 4), (started, refused, nullBirth)); // the three outcomes are in the sample.
    }

    private static int Start(BombHandsBench bench) => BeansAi.Start(bench.Hero);

    [Fact]
    public void B1_Start_ARefusal_PlaysTheSound3_BornNothing_AndLeavesTheHeroAlone_NextToTheStartThatSucceeds()
    {
        // the positive case: nothing in the hands, slope 0, no item in use: a birth, no sound.
        var fine = BombHandsBench.Create();
        fine.BornAtAnOffset();
        Assert.Equal(0, Start(fine));
        Assert.Empty(fine.Sounds);
        Assert.Single(fine.Host.SpawnCalls);

        var cases = new (string Name, Action<BombHandsBench> Arrange)[]
        {
            ("already carrying", b => b.Carry(spriteType: 2)),
            ("slope 4", b => b.Hero.Slope_18c = 4),
            ("an item in use", b => b.Hero.ItemInUse = BombItem),
            ("the beans themselves in use", b => b.Hero.ItemInUse = BeansItem),
        };
        foreach (var (name, arrange) in cases)
        {
            var bench = BombHandsBench.Create();
            bench.BornAtAnOffset();
            arrange(bench);
            var held = bench.Hero.CarriedEntity;

            Assert.True(1 == Start(bench), name);

            Assert.Equal(new[] { 3 }, bench.Sounds);
            Assert.Empty(bench.Host.SpawnCalls);
            Assert.Same(held, bench.Hero.CarriedEntity);
            Assert.Equal(99u, bench.Hero.TargetAnimationId);
        }
    }

    [Theory]
    [InlineData(0)]
    [InlineData(1)]
    [InlineData(2)]
    [InlineData(3)]
    [InlineData(5)]
    [InlineData(7)]
    public void B1_Start_AnySlopeButTheDeepWater4_Starts(int slope)
    {
        var bench = BombHandsBench.Create();
        bench.BornAtAnOffset();
        bench.Hero.Slope_18c = slope;

        Assert.Equal(0, Start(bench));
        Assert.Empty(bench.Sounds);
    }

    [Fact]
    public void B1_Start_HasNoLimit_ThreeBeansAlreadyInTheWorldOfAnyStatusAreNoObstacle_AndTheBombLimitOfThreeIsNotTheirs()
    {
        foreach (var status in new[] { EntityStatus.Normal, EntityStatus.Deactivated, EntityStatus.FlagToDestroy })
        {
            // three beans, and ten more: a bean is born all the same (the bomb is refused at three), with no sound.
            var crowded = BombHandsBench.Create();
            crowded.BornAtAnOffset();
            for (var i = 0; i < 13; i++)
            {
                AddBean(crowded, status);
            }

            Assert.True(0 == Start(crowded), $"thirteen beans of status {status}");
            Assert.Empty(crowded.Sounds);
            Assert.Single(crowded.Host.SpawnCalls);
            Assert.NotNull(crowded.Hero.CarriedEntity);

            // next to it, the refusal that does hold with the same crowd: an item in use.
            var refused = BombHandsBench.Create();
            refused.BornAtAnOffset();
            for (var i = 0; i < 3; i++)
            {
                AddBean(refused, status);
            }

            refused.Hero.ItemInUse = BombItem;
            Assert.True(1 == Start(refused), $"three beans of status {status}, an item in use");
            Assert.Equal(new[] { 3 }, refused.Sounds);
        }
    }

    [Fact]
    public void B1_Start_ANullBirth_Answers1_WithNoSound_NoLink_AndTheHeroDoesNotMove()
    {
        var bench = BombHandsBench.Create();
        bench.Host.TableIsFull = true;

        Assert.Equal(1, Start(bench));

        Assert.Empty(bench.Sounds);
        Assert.Null(bench.Hero.CarriedEntity);
        Assert.Equal(99u, bench.Hero.TargetAnimationId);
        var call = Assert.Single(bench.Host.SpawnCalls);
        Assert.Equal((1, false), (call.Index, call.IsMapPage));
        Assert.Empty(bench.Host.Born.Where(e => e != bench.Hero));
    }

    [Fact]
    public void B1_Start_BirthsTheBeanByTheInterfaceAtTheHero_IndexOneOfTheGlobalPage_LinksBothWays_AndTheStartItselfRaisesNoBirthTickMarker()
    {
        var bench = BombHandsBench.Create();
        bench.BornAtAnOffset();
        var heroLogic = bench.Hero.LogicContextEntity;

        Assert.Equal(0, Start(bench));

        var call = Assert.Single(bench.Host.SpawnCalls);
        Assert.Equal((bench.Hero, false, 1, bench.Hero.PosX, bench.Hero.PosY, bench.Hero.PosZ, 0), call);
        var bean = Assert.Single(bench.Host.Born, e => e != bench.Hero);
        Assert.Same(bean.LogicContextEntity, bench.Hero.CarriedEntity);
        Assert.Same(heroLogic, bean.PlatformEntity);
        Assert.Equal((3 * Px, -5 * Px, 7 * Px), (bench.Hero.RelativeWarpOffsetX, bench.Hero.RelativeWarpOffsetY, bench.Hero.RelativeWarpOffsetZ));
        Assert.Equal(0, bean.Flags2); // not thrown.
        // O-H3E0B-1: the start itself writes no JoinsBirthTick. This pins nothing of production: the bean takes part in the tick of its birth (status 2 at the tick of the Circle, ADR-0121) because the apparition by the interface of the world raises the marker, and this hand bench's interface does not.
        Assert.False(bean.JoinsBirthTick);
        Assert.Equal(0u, bench.Hero.ItemInUse); // the item is put in use by the caller of the start (the answer 0), not by the start.
    }

    [Fact]
    public void B1_Start_TheHeroTakesTheLiftAnimation5OnTheGround_AndTheAirOne0x0B_InTheAir()
    {
        var ground = BombHandsBench.Create();
        ground.BornAtAnOffset();
        ground.Hero.HeroAirborne = false;
        Assert.Equal(0, Start(ground));
        Assert.Equal(5u, ground.Hero.TargetAnimationId);

        var air = BombHandsBench.Create();
        air.BornAtAnOffset();
        air.Hero.HeroAirborne = true;
        Assert.Equal(0, Start(air));
        Assert.Equal(0x0Bu, air.Hero.TargetAnimationId);
    }

    [Fact]
    public void B1_Start_ThroughTheSeamsOfTheFrame_TheStartAnswers0AndPutsTheItemInUseBy_TheFrame_NotByTheFunction()
    {
        // the function has the shape of the seam of the frame (the start answers 0 to put the item in use).
        var bench = BombHandsBench.Create();
        bench.BornAtAnOffset();
        PlayerManager.ItemStartForTests = (hero, item) => BeansAi.Start(hero);

        var answer = PlayerManager.ItemStartForTests(bench.Hero, BeansItem);

        Assert.Equal(0, answer);
        Assert.NotNull(bench.Hero.CarriedEntity);
    }

    // ------------------------------------------------------------------------------------------------------------------------------------------------------------------------
    // (c2) the driver.
    // ------------------------------------------------------------------------------------------------------------------------------------------------------------------------

    [Fact]
    public void B2_Drive_TheTwentyFiveVectorsOfTheOracle_AreReplayedWordForWord_Answer1OrWhileTheBeanIsCarried0_AndTheOneDeepWaterVectorCancels()
    {
        var vectors = BombVector.Load(Goldens, "drv_beans");

        Assert.Equal(25, vectors.Count);
        int finished = 0, running = 0, cancelledVectors = 0;
        foreach (var vector in vectors)
        {
            var bench = BombHandsBench.Create();
            var carried = vector.Word(HeroBase + 0x2C);
            EntityScriptProxy? held = null;
            if (carried != 0)
            {
                held = bench.Carry(Raw(vector, carried + 0x68));
                held.Flags2 = Raw(vector, carried + 0x24);
                held.PosX = Raw(vector, carried + 0x114);
                held.PosY = Raw(vector, carried + 0x118);
                held.PosZ = Raw(vector, carried + 0x11C) - 1;
            }

            bench.Hero.Slope_18c = Raw(vector, HeroBase + 0x18C);
            bench.Hero.ItemInUse = vector.Word(ItemInUseAddress); // 0 when the vector did not read it: the cancellation of the driver then frees nothing (one vector of the sample).
            var cancelled = new List<uint>();
            PlayerManager.ItemCancelForTests = (hero, item) =>
            {
                cancelled.Add(item);
                BeansAi.Cancel(hero);
            };

            var answer = BeansAi.Drive(bench.Hero);

            Assert.Equal((int)vector.Return!.Value, answer);
            if (vector.Journal.Any(j => j.Kind == "destroy1"))
            {
                // the deep water with a bean in the hands: the cancellation of the item, the effect 8 at the bean, the single-argument destruction, the link and the item cleared.
                var effect = vector.Journal.Single(j => j.Kind == "effect");
                Assert.Equal(new[] { (uint)BeansItem }, cancelled);
                Assert.Equal(0u, bench.Hero.ItemInUse);
                Assert.Null(bench.Hero.CarriedEntity);
                Assert.Equal(new[] { held! }, bench.Host.DestroyedAlone);
                var slot = Assert.Single(bench.Effects());
                Assert.Equal((false, (int)effect.Arguments[1], (int)effect.Arguments[2], unchecked((int)effect.Arguments[3]), unchecked((int)effect.Arguments[4]), unchecked((int)effect.Arguments[5])), (slot.TargetMapTable, slot.TargetEffect, slot.TargetAnimation, slot.X, slot.Y, slot.Z));
                Assert.Equal(8, slot.TargetEffect);
                cancelledVectors++;
            }
            else
            {
                Assert.Empty(cancelled);
                Assert.Empty(bench.Host.DestroyedAlone);
                Assert.Equal(held?.LogicContextEntity, bench.Hero.CarriedEntity);
                Assert.Equal(vector.Word(ItemInUseAddress), bench.Hero.ItemInUse);
            }

            Assert.Empty(bench.Sounds);
            if (answer == 0)
            {
                running++;
            }
            else
            {
                finished++;
            }
        }

        Assert.Equal((23, 2, 1), (finished, running, cancelledVectors)); // both answers and the cancellation are in the sample.
    }

    [Fact]
    public void B2_Drive_WithNothingInTheHandsOrAnotherTypeInThem_Answers1_AndDoesNothing_EvenInTheDeepWater_NextToTheBeanThatIsHeld()
    {
        foreach (var slope in new[] { 0, 4 })
        {
            var journal = new List<uint>();
            PlayerManager.ItemCancelForTests = (hero, item) => journal.Add(item);

            var nothing = BombHandsBench.Create();
            nothing.Hero.Slope_18c = slope;
            nothing.Hero.ItemInUse = BeansItem;
            Assert.True(1 == BeansAi.Drive(nothing.Hero), $"nothing, slope {slope}");

            var bombs = BombHandsBench.Create();
            var bomb = bombs.Carry(spriteType: 2);
            bombs.Hero.Slope_18c = slope;
            bombs.Hero.ItemInUse = BeansItem;
            Assert.True(1 == BeansAi.Drive(bombs.Hero), $"a bomb, slope {slope}");
            Assert.Same(bomb.LogicContextEntity, bombs.Hero.CarriedEntity);
            Assert.Empty(bombs.Host.DestroyedAlone);
            Assert.Equal(BeansItem, (int)bombs.Hero.ItemInUse);
            Assert.Empty(journal);

            // the same hero with a bean in the hands: still in use out of the water; cancelled in it.
            var beans = BombHandsBench.Create();
            beans.Carry(spriteType: 1);
            beans.Hero.Slope_18c = slope;
            beans.Hero.ItemInUse = BeansItem;
            Assert.True(slope == 4 ? 1 == BeansAi.Drive(beans.Hero) : 0 == BeansAi.Drive(beans.Hero), $"a bean, slope {slope}");
            Assert.Equal(slope == 4 ? 1 : 0, journal.Count);
        }
    }

    [Theory]
    [InlineData(0)]
    [InlineData(1)]
    [InlineData(2)]
    [InlineData(3)]
    [InlineData(5)]
    public void B2_Drive_ABeanCarriedOutOfTheDeepWater_Answers0_ItIsStillInUse_ThereIsNoTimer(int slope)
    {
        var bench = BombHandsBench.Create();
        var bean = bench.Carry(spriteType: 1);
        bench.Hero.Slope_18c = slope;
        bench.Hero.ItemInUse = BeansItem;
        var journal = new List<uint>();
        PlayerManager.ItemCancelForTests = (hero, item) => journal.Add(item);

        // many ticks of the driver: always still in use (the bomb frees itself after 243 ticks; the beans never do).
        for (var tick = 0; tick < 1000; tick++)
        {
            Assert.Equal(0, BeansAi.Drive(bench.Hero));
        }

        Assert.Same(bean.LogicContextEntity, bench.Hero.CarriedEntity);
        Assert.Equal(BeansItem, (int)bench.Hero.ItemInUse);
        Assert.Empty(journal);
        Assert.Empty(bench.Host.DestroyedAlone);
    }

    [Fact]
    public void B2_Drive_ABeanCarriedIntoTheDeepWater4_CancelsTheItem_Answers1_TheBeanIsDestroyedWithTheEffect8_TheItemIsFreed()
    {
        var bench = BombHandsBench.Create();
        var bean = bench.Carry(spriteType: 1);
        bean.PosX = 7 * Px;
        bean.PosY = 8 * Px;
        bean.PosZ = 9 * Px;
        bench.Hero.Slope_18c = 4;
        bench.Hero.ItemInUse = BeansItem;
        var journal = new List<(uint Item, bool StillInUse)>();
        PlayerManager.ItemCancelForTests = (hero, item) =>
        {
            journal.Add((item, hero.ItemInUse != 0));
            BeansAi.Cancel(hero);
        };

        Assert.Equal(1, BeansAi.Drive(bench.Hero));

        Assert.Equal(new[] { ((uint)BeansItem, true) }, journal); // the cancellation of the item runs while it is still in use, then it is freed.
        Assert.Equal(0u, bench.Hero.ItemInUse);
        Assert.Null(bench.Hero.CarriedEntity);
        Assert.Equal(new[] { bean }, bench.Host.DestroyedAlone);
        var effect = Assert.Single(bench.Effects());
        Assert.Equal((false, 8, 0, 7 * Px, 8 * Px, 9 * Px + 1), (effect.TargetMapTable, effect.TargetEffect, effect.TargetAnimation, effect.X, effect.Y, effect.Z));
    }

    // ------------------------------------------------------------------------------------------------------------------------------------------------------------------------
    // (c3) the cancellation.
    // ------------------------------------------------------------------------------------------------------------------------------------------------------------------------

    [Fact]
    public void B3_Cancel_TheTwentyFiveVectorsOfTheOracle_AreReplayedWordForWord_NoneOfThemHoldsABean_AllTwentyFiveLeaveTheHeroAlone()
    {
        var vectors = BombVector.Load(Goldens, "cancel_beans");

        Assert.Equal(25, vectors.Count);
        int withALink = 0;
        foreach (var vector in vectors)
        {
            var bench = BombHandsBench.Create();
            var carried = vector.Word(HeroBase + 0x2C);
            EntityScriptProxy? held = null;
            if (carried != 0)
            {
                held = bench.Carry(Raw(vector, carried + 0x68));
                held.Flags2 = Raw(vector, carried + 0x24);
                withALink++;
            }

            BeansAi.Cancel(bench.Hero);

            Assert.False(vector.Journal.Any(j => j.Kind == "destroy1")); // the sample holds no cancellation of a bean (the one of the driver vectors is in B2).
            Assert.Equal(held?.LogicContextEntity, bench.Hero.CarriedEntity);
            Assert.Empty(bench.Host.DestroyedAlone);
            Assert.Empty(bench.Effects());
            Assert.Empty(bench.Sounds);
        }

        Assert.Equal(5, withALink); // a link to something that is not a bean is in the sample.

        // next to them, the same hero with a bean in the hands: the one cancellation the sample does not hold.
        var positive = BombHandsBench.Create();
        var bean = positive.Carry(spriteType: 1);
        BeansAi.Cancel(positive.Hero);
        Assert.Null(positive.Hero.CarriedEntity);
        Assert.Equal(new[] { bean }, positive.Host.DestroyedAlone);
        Assert.Single(positive.Effects());
    }

    [Fact]
    public void B3_Cancel_ABeanInTheHandsWithNoCodeOfThrow_ClearsTheHerosLink_PutsTheEffect8AtTheBean_AndDestroysItWithOneArgument()
    {
        var bench = BombHandsBench.Create();
        var bean = bench.Carry(spriteType: 1);
        bean.PosX = 31 * Px;
        bean.PosY = 41 * Px;
        bean.PosZ = 5 * Px;
        bean.Status = EntityStatus.Normal;

        BeansAi.Cancel(bench.Hero);

        Assert.Null(bench.Hero.CarriedEntity);
        Assert.Equal(new[] { bean }, bench.Host.DestroyedAlone);
        Assert.Empty(bench.Host.Destroyed); // the two-argument destruction (the loot, the break effect) is not the one called.
        Assert.Same(bench.Hero.LogicContextEntity, bean.PlatformEntity); // the bean's own link is NOT cleared here (the binary's one-argument destruction does not clear it either).
        var effect = Assert.Single(bench.Effects());
        Assert.Equal((8, 0, 31 * Px, 41 * Px, 5 * Px + 1), (effect.TargetEffect, effect.TargetAnimation, effect.X, effect.Y, effect.Z));
        Assert.Empty(bench.Sounds);
    }

    [Fact]
    public void B3_Cancel_DoesNothing_WithoutABeanInTheHands_OnAnotherType_OrWhenTheBeanHasACodeOfThrow()
    {
        var empty = BombHandsBench.Create();
        BeansAi.Cancel(empty.Hero);
        Assert.Empty(empty.Host.DestroyedAlone);
        Assert.Empty(empty.Effects());

        var bombs = BombHandsBench.Create();
        var bomb = bombs.Carry(spriteType: 2);
        BeansAi.Cancel(bombs.Hero);
        Assert.Same(bomb.LogicContextEntity, bombs.Hero.CarriedEntity);
        Assert.Empty(bombs.Host.DestroyedAlone);
        Assert.Empty(bombs.Effects());

        foreach (var code in new[] { 1, 2, 3, -1, 0x55 })
        {
            var thrown = BombHandsBench.Create();
            var bean = thrown.Carry(spriteType: 1);
            bean.Flags2 = code;
            BeansAi.Cancel(thrown.Hero);
            Assert.Same(bean.LogicContextEntity, thrown.Hero.CarriedEntity);
            Assert.Empty(thrown.Host.DestroyedAlone);
            Assert.Empty(thrown.Effects());
        }

        // next to them, the same bean with the code at 0 is cancelled.
        var released = BombHandsBench.Create();
        var carried = released.Carry(spriteType: 1);
        carried.Flags2 = 0;
        BeansAi.Cancel(released.Hero);
        Assert.Equal(new[] { carried }, released.Host.DestroyedAlone);
    }

    [Fact]
    public void B3_Cancel_ReadsTheCodeOfThrowAt0x24_NotTheBlockerAt0x20_TheBinaryAgainstTheDecompilation()
    {
        // the decompilation tests +0x20; the binary tests +0x24. A blocker with no code of throw: the bean is cancelled; a code with no blocker: it is not.
        var blocked = BombHandsBench.Create();
        var bean = blocked.Carry(spriteType: 1);
        bean.BlockedByEntity = new Entity { Name = "blocker" };
        bean.Flags2 = 0;
        BeansAi.Cancel(blocked.Hero);
        Assert.Equal(new[] { bean }, blocked.Host.DestroyedAlone);

        var thrown = BombHandsBench.Create();
        var other = thrown.Carry(spriteType: 1);
        other.BlockedByEntity = null;
        other.Flags2 = 2;
        BeansAi.Cancel(thrown.Hero);
        Assert.Empty(thrown.Host.DestroyedAlone);
        Assert.Same(other.LogicContextEntity, thrown.Hero.CarriedEntity);
    }

    [Fact]
    public void B3_Cancel_WithoutAWorld_ClearsTheLinkAndHasNothingToDestroy_NextToTheWorldThatDestroys()
    {
        var withWorld = BombHandsBench.Create();
        var destroyed = withWorld.Carry(spriteType: 1);
        BeansAi.Cancel(withWorld.Hero);
        Assert.Equal(new[] { destroyed }, withWorld.Host.DestroyedAlone);

        var bench = BombHandsBench.Create();
        var bean = bench.Carry(spriteType: 1);
        bench.Hero.ScriptHost = null;

        BeansAi.Cancel(bench.Hero);

        Assert.Null(bench.Hero.CarriedEntity);
        Assert.Empty(bench.Host.DestroyedAlone);
        Assert.Same(bench.Hero.LogicContextEntity, bean.PlatformEntity);
    }

    // ------------------------------------------------------------------------------------------------------------------------------------------------------------------------
    // (c4) C73.
    // ------------------------------------------------------------------------------------------------------------------------------------------------------------------------

    private const uint BeanFlags = 0x332380;
    private const uint Sentinel = 77;

    /// <summary>The flags of a thrown bean (C73 added DeactivateOnImpact) and the ones E21 leaves it with, <c>(flags | 0x40) &amp; ~0x30</c>: the key prints 3351440 then 3351488.</summary>
    private const uint AfterTheThrow = 0x332390;

    private const uint AfterTheBreak = 0x3323C0;

    /// <summary>A bean of the type 1 in the status Normal, free, at (166, 100, 4) px, with the flags of its sheet; the animation asked is a sentinel so that a write of 0 shows.</summary>
    private static EntityScriptProxy Bean(uint animation = Sentinel)
    {
        var bean = CarryBench.Make("bean", 166 * Px, 100 * Px, 4 * Px);
        bean.SpriteType = 1;
        bean.TargetAnimationId = animation;
        bean.Flags = BeanFlags;
        return bean;
    }

    /// <summary>The bean carried by a hero: both links set; <paramref name="throwCode"/> is the code <c>+0x24</c>.</summary>
    private static (EntityScriptProxy Bean, EntityScriptProxy Hero) Carried(int throwCode = 0)
    {
        var bean = Bean();
        var hero = CarryBench.Make("hero", 160 * Px, 100 * Px, 0);
        hero.IsPlayer = true;
        hero.CarriedEntity = bean.LogicContextEntity;
        bean.PlatformEntity = hero.LogicContextEntity;
        bean.Flags2 = throwCode;
        return (bean, hero);
    }

    [Fact]
    public void B4_C73_TheTwentyFiveVectorsOfTheOracle_AreReplayedWordForWord_TheCarriedTheThrownTheLandedAndTheFlyingBean()
    {
        var vectors = BombVector.Load(Goldens, "C73");
        var seed = GameRandom.RandomSeed;

        Assert.Equal(25, vectors.Count);
        int carriedNoCode = 0, thrown = 0, landed = 0, flying = 0;
        foreach (var vector in vectors)
        {
            var bean = Bean();
            bean.Flags2 = Off(vector, 0x24);
            bean.Flags = vector.Read(0x6C);
            bean.IsOnGround = Off(vector, 0x144);
            EntityScriptProxy? carrier = null;
            if (vector.Read(0x28) != 0)
            {
                carrier = CarryBench.Make("carrier");
                carrier.CarriedEntity = bean.LogicContextEntity;
                bean.PlatformEntity = carrier.LogicContextEntity;
            }

            BeansAi.Tick(bean);

            Assert.Equal(vector.After(0x6C), bean.Flags);
            Assert.Equal(vector.After(0x24), unchecked((uint)bean.Flags2));
            Assert.Equal(vector.After(0x28) == 0, bean.PlatformEntity == null);
            // a free bean on the ground is in the status 3 (the oracle lists the write only when the word changed: one vector of the sample was in the status 3 already).
            var expectedStatus = carrier == null && vector.Read(0x144) != 0 ? EntityStatus.Deactivated : EntityStatus.Normal;
            Assert.True(expectedStatus == bean.Status, $"self {vector.Entity:X}: status {expectedStatus} expected, {bean.Status} found (ground {bean.IsOnGround}, link {bean.PlatformEntity != null})");
            if (carrier != null)
            {
                if (vector.Read(0x24) == 0)
                {
                    // carried with no code: the animation asked is 0, nothing else moves.
                    Assert.Equal(0u, bean.TargetAnimationId);
                    Assert.Same(bean.LogicContextEntity, carrier.CarriedEntity);
                    Assert.NotNull(bean.PlatformEntity);
                    carriedNoCode++;
                }
                else
                {
                    // carried with a code: the flight, both links let go.
                    Assert.Equal(2u, bean.TargetAnimationId);
                    Assert.Null(carrier.CarriedEntity);
                    thrown++;
                }
            }
            else
            {
                Assert.Equal(Sentinel, bean.TargetAnimationId); // a free bean asks for no animation.
                if (vector.Read(0x144) != 0)
                {
                    landed++;
                }
                else
                {
                    flying++;
                }
            }

            Assert.Equal(seed, GameRandom.RandomSeed); // no draw of the generator.
        }

        Assert.Equal((6, 11, 7, 1), (carriedNoCode, thrown, landed, flying)); // the four cases are in the sample.
    }

    [Fact]
    public void B4_C73_ABeanCarriedWithNoCodeOfThrow_AsksForTheAnimation0_AndNothingElseMoves_NextToTheOneWithACode()
    {
        var (bean, hero) = Carried(throwCode: 0);
        var flags = bean.Flags;

        BeansAi.Tick(bean);

        Assert.Equal(0u, bean.TargetAnimationId);
        Assert.Same(hero.LogicContextEntity, bean.PlatformEntity);
        Assert.Same(bean.LogicContextEntity, hero.CarriedEntity);
        Assert.Equal(flags, bean.Flags);
        Assert.Equal(EntityStatus.Normal, bean.Status);

        var (thrownBean, thrower) = Carried(throwCode: 2);
        BeansAi.Tick(thrownBean);
        Assert.Equal(2u, thrownBean.TargetAnimationId);
        Assert.Null(thrower.CarriedEntity);
    }

    [Theory]
    [InlineData(1)]
    [InlineData(2)]
    [InlineData(3)]
    [InlineData(-1)]
    [InlineData(0x55)]
    public void B4_C73_ABeanCarriedWithACodeOfThrow_FliesWithTheAnimation2_ClearsTheCodeAndBothLinks_AndGetsDeactivateOnImpactWithoutLosingCollidable(int code)
    {
        var (bean, hero) = Carried(throwCode: code);

        BeansAi.Tick(bean);

        Assert.Equal(2u, bean.TargetAnimationId);
        Assert.Equal(0, bean.Flags2);
        Assert.Null(hero.CarriedEntity);
        Assert.Null(bean.PlatformEntity);
        Assert.Equal(BeanFlags | EntityFlags.DeactivateOnImpact, bean.Flags); // 0x332380 -> 0x332390 as the key prints.
        Assert.NotEqual(0u, bean.Flags & EntityFlags.Collidable); // C73 does NOT clear Collidable (C23 does).
        Assert.Equal(EntityStatus.Normal, bean.Status);
    }

    [Fact]
    public void B4_C73_AFreeBeanOnTheGround_GoesToTheStatus3_AFreeBeanInTheAirDoesNothing()
    {
        var landed = Bean();
        landed.IsOnGround = 1;
        BeansAi.Tick(landed);
        Assert.Equal(EntityStatus.Deactivated, landed.Status);
        Assert.Equal(Sentinel, landed.TargetAnimationId);
        Assert.Equal(BeanFlags, landed.Flags);

        var flying = Bean();
        flying.IsOnGround = 0;
        flying.Flags2 = 0;
        BeansAi.Tick(flying);
        Assert.Equal(EntityStatus.Normal, flying.Status);
        Assert.Equal(Sentinel, flying.TargetAnimationId);
    }

    [Fact]
    public void B4_C73_MakesNoBounceNoSparkNoSoundAndNoDraw_InAnyOfItsCases()
    {
        var seed = GameRandom.RandomSeed;
        var bench = BombHandsBench.Create();
        foreach (var (arrange, status) in new (Action<EntityScriptProxy> Arrange, EntityStatus Status)[]
                 {
                     (b => b.IsOnGround = 1, EntityStatus.Deactivated), // the landing: the one thing C73 does to a free bean.
                     (b => { b.IsOnGround = 0; b.ForceAdjusted = 1; b.ForceZ = 5; }, EntityStatus.Normal),
                     (b => b.HitCounter = 3, EntityStatus.Normal),
                     (b => b.CombinedVramFlagsAND = 4, EntityStatus.Normal),
                 })
        {
            var bean = AddBean(bench);
            bean.TargetAnimationId = 2;
            bean.Flags = BeanFlags;
            arrange(bean);
            var direction = bean.TargetDirection;

            BeansAi.Tick(bean);

            Assert.Equal(status, bean.Status);
            Assert.Equal(direction, bean.TargetDirection); // no half turn: nothing bounces.
            Assert.Equal(2u, bean.TargetAnimationId); // no stop of the flight animation.
            Assert.Equal(0, bean.DelayOrAngleOrEntityId);
        }

        Assert.Equal(seed, GameRandom.RandomSeed);
        Assert.Empty(bench.Sounds);
        Assert.Empty(bench.Effects());
        Assert.Empty(bench.Host.DestroyedAlone);
        Assert.Empty(bench.Host.Destroyed);
    }

    // ------------------------------------------------------------------------------------------------------------------------------------------------------------------------
    // (c5) E21.
    // ------------------------------------------------------------------------------------------------------------------------------------------------------------------------

    /// <summary>A bean of the type 1 in the status Deactivated that the world lists, with its animation asked <paramref name="animation"/>, its end flag <paramref name="end"/>, and resting on <paramref name="support"/> when given.</summary>
    private static EntityScriptProxy RestingBean(BombHandsBench bench, uint animation, int end, EntityScriptProxy? support)
    {
        var bean = AddBean(bench, EntityStatus.Deactivated);
        bean.TargetAnimationId = animation;
        bean.ForceResetAnimationFlag = end;
        bean.Flags = AfterTheThrow;
        bean.RidingEntity = support?.LogicContextEntity;
        return bean;
    }

    private static EntityScriptProxy Pot(BombHandsBench bench, int spriteType = PotType, uint animation = 0)
    {
        var pot = bench.AddBomb();
        pot.SpriteType = spriteType;
        pot.TargetAnimationId = animation;
        return pot;
    }

    [Fact]
    public void B5_E21_TheTwentyFiveVectorsOfTheOracle_AreReplayedWordForWord_TheFlagsTheAnimationAndNoDestruction_ThePotIsNeverWokenBecauseNoSupportOfTheSampleIsOne()
    {
        var vectors = BombVector.Load(Goldens, "E21");

        Assert.Equal(25, vectors.Count);
        int free = 0, supported = 0;
        foreach (var vector in vectors)
        {
            var bench = BombHandsBench.Create();
            var bean = AddBean(bench, EntityStatus.Deactivated);
            bean.TargetAnimationId = vector.Read(0x88);
            bean.Flags = vector.Read(0x6C);
            bean.ForceResetAnimationFlag = Off(vector, 0xAC);
            EntityScriptProxy? support = null;
            var supportAddress = vector.Read(0x12C);
            if (supportAddress == vector.Entity)
            {
                // a bean that rests on itself: the type read at the support is its own.
                bean.SpriteType = Off(vector, 0x68);
                bean.RidingEntity = bean.LogicContextEntity;
                supported++;
            }
            else if (supportAddress != 0)
            {
                support = Pot(bench, Raw(vector, supportAddress + 0x68), vector.Word(supportAddress + 0x88));
                bean.RidingEntity = support.LogicContextEntity;
                supported++;
            }
            else
            {
                free++;
            }

            var supportAnimation = support?.TargetAnimationId;

            BeansAi.Deactivate(bean);

            Assert.Equal(vector.After(0x88), bean.TargetAnimationId);
            Assert.Equal(vector.After(0x6C), bean.Flags);
            Assert.Equal(supportAnimation, support?.TargetAnimationId); // no pot of the sample is woken.
            Assert.Empty(bench.Host.DestroyedAlone);
            Assert.Empty(bench.Host.Destroyed);
            Assert.Empty(bench.Sounds);
            Assert.Empty(bench.Effects());
        }

        Assert.Equal((16, 9), (free, supported)); // with and without a support.
    }

    [Fact]
    public void B5_E21_ASleepingPotUnderTheBean_IsWoken_TheBeanIsDestroyedWithOneArgumentAndNoEffect_ThenTheCommonPathRuns_NextToThePotsThatAreNotWoken()
    {
        // F8 of the reading: S = +0x12C; S.+0x68 == 0x199 and S.+0x88 == 0: S.+0x88 = 1, DestroyEntity(E) with one argument; then the path of E12.
        var bench = BombHandsBench.Create();
        var pot = Pot(bench);
        var bean = RestingBean(bench, animation: 1, end: 0, support: pot);

        BeansAi.Deactivate(bean);

        Assert.Equal(1u, pot.TargetAnimationId); // the pot wakes.
        Assert.Equal(new[] { bean }, bench.Host.DestroyedAlone); // the bean is destroyed with one argument,
        Assert.Empty(bench.Host.Destroyed); // not with the break effect,
        Assert.Empty(bench.Effects());
        Assert.Empty(bench.Sounds); // and the sound 31 of the waking is the pot's own, not E21's.
        Assert.Equal(1u, bean.TargetAnimationId); // the common path ran after the destruction:
        Assert.Equal(AfterTheBreak, bean.Flags); // (0x332390 | 0x40) & ~0x30
    }

    [Theory]
    [InlineData(1u)]
    [InlineData(2u)]
    [InlineData(11u)]
    public void B5_E21_AnAlreadyWokenPot_IsLeftAlone_TheBeanBreaksTheNormalWay(uint potAnimation)
    {
        var bench = BombHandsBench.Create();
        var pot = Pot(bench, animation: potAnimation);
        var bean = RestingBean(bench, animation: 1, end: 1, support: pot);

        BeansAi.Deactivate(bean);

        Assert.Equal(potAnimation, pot.TargetAnimationId); // not touched.
        Assert.Empty(bench.Host.DestroyedAlone); // no destruction with one argument,
        var destroyed = Assert.Single(bench.Host.Destroyed); // the break of E12: DestroyEntity(e, -1).
        Assert.Equal((bean, -1), destroyed);

        // the same bean on a sleeping pot, in the same state, is destroyed with one argument as well.
        var other = BombHandsBench.Create();
        var asleep = Pot(other);
        var woken = RestingBean(other, animation: 1, end: 1, support: asleep);
        BeansAi.Deactivate(woken);
        Assert.Equal(1u, asleep.TargetAnimationId);
        Assert.Equal(new[] { woken }, other.Host.DestroyedAlone);
    }

    [Fact]
    public void B5_E21_ASupportOfAnotherType_OrNone_WakesNothing_TheBeanDoesTheCommonPath_NextToTheMagicPot()
    {
        foreach (var type in new[] { 0, 1, 2, 3, 153, 0x198, 0x19A })
        {
            var bench = BombHandsBench.Create();
            var support = Pot(bench, type);
            var bean = RestingBean(bench, animation: 5, end: 0, support: support);

            BeansAi.Deactivate(bean);

            Assert.True(0u == support.TargetAnimationId, $"type {type}");
            Assert.Empty(bench.Host.DestroyedAlone);
            Assert.Empty(bench.Host.Destroyed);
            Assert.Equal(1u, bean.TargetAnimationId);
            Assert.Equal(AfterTheBreak, bean.Flags);
        }

        var nobody = BombHandsBench.Create();
        var free = RestingBean(nobody, animation: 0, end: 0, support: null);
        BeansAi.Deactivate(free);
        Assert.Equal(1u, free.TargetAnimationId);
        Assert.Equal(AfterTheBreak, free.Flags);
        Assert.Empty(nobody.Host.DestroyedAlone);

        var magic = BombHandsBench.Create();
        var pot = Pot(magic);
        var onThePot = RestingBean(magic, animation: 5, end: 0, support: pot);
        BeansAi.Deactivate(onThePot);
        Assert.Equal(1u, pot.TargetAnimationId);
        Assert.Equal(new[] { onThePot }, magic.Host.DestroyedAlone);
    }

    [Fact]
    public void B5_E21_TheCommonPath_BreaksWithTheEffectOfTheSheetWhenTheAnimation1HasEnded_OtherwiseAsksForIt_NextToEachOther()
    {
        // the animation asked is 1 and its end flag 1: DestroyEntity(e, -1), nothing else is written.
        var ended = BombHandsBench.Create();
        var bean = RestingBean(ended, animation: 1, end: 1, support: null);
        BeansAi.Deactivate(bean);
        Assert.Equal(new[] { (bean, -1) }, ended.Host.Destroyed);
        Assert.Equal(AfterTheThrow, bean.Flags); // the break destroys and writes nothing else.

        // the animation 1 has not ended, or the animation asked is not 1: the animation 1 is asked and the flags are (flags | 0x40) & ~0x30.
        foreach (var (animation, end) in new[] { (1u, 0), (0u, 1), (2u, 1), (0u, 0) })
        {
            var bench = BombHandsBench.Create();
            var waiting = RestingBean(bench, animation, end, support: null);
            BeansAi.Deactivate(waiting);
            Assert.Empty(bench.Host.Destroyed);
            Assert.Equal(1u, waiting.TargetAnimationId);
            Assert.Equal(AfterTheBreak, waiting.Flags);
        }
    }

    [Fact]
    public void B5_E21_AWokenPotAndTheEndOfTheAnimation_RunBothDestructions_InTheOrderOfTheBinary()
    {
        // F8: after the waking and the destruction with one argument the function goes on at the path of E12, so a bean whose animation 1 has just ended breaks as well.
        var bench = BombHandsBench.Create();
        var pot = Pot(bench);
        var bean = RestingBean(bench, animation: 1, end: 1, support: pot);

        BeansAi.Deactivate(bean);

        Assert.Equal(1u, pot.TargetAnimationId);
        Assert.Equal(new[] { bean }, bench.Host.DestroyedAlone);
        Assert.Equal(new[] { (bean, -1) }, bench.Host.Destroyed);
    }

    [Fact]
    public void B5_E21_WithoutAWorld_WritesItsFieldsAndWakesThePot_ButDestroysNothing_NextToTheWorldThatDestroys()
    {
        var bench = BombHandsBench.Create();
        var pot = Pot(bench);
        var bean = RestingBean(bench, animation: 5, end: 0, support: pot);
        bean.ScriptHost = null;

        BeansAi.Deactivate(bean);

        Assert.Equal(1u, pot.TargetAnimationId);
        Assert.Empty(bench.Host.DestroyedAlone);
        Assert.Equal(1u, bean.TargetAnimationId);
        Assert.Equal(AfterTheBreak, bean.Flags);
    }

    // ------------------------------------------------------------------------------------------------------------------------------------------------------------------------
    // The keys.
    // ------------------------------------------------------------------------------------------------------------------------------------------------------------------------

    [Fact]
    public void B6_TheKeysAreC73AndE21_ForTheSpriteType1Alone()
    {
        Assert.Equal(new[] { (Alundra.Events.ScriptHelper.ProgramCTick, 73), (Alundra.Events.ScriptHelper.ProgramEDeactivate, 21) }, BeansAi.Keys.ToArray());
        Assert.Equal(new[] { 1 }, BeansAi.SpriteTypes);
        Assert.Equal(0x199, BeansAi.PotSpriteType);

        var registry = new Alundra.Ai.NativeSpriteRegistry();
        using (BeansAi.Register(registry))
        {
            Assert.Equal(2, registry.Count);
            foreach (var (slot, code) in BeansAi.Keys)
            {
                Assert.True(registry.TryGet(slot, code, 1, out _));
                foreach (var other in new[] { 0, 2, 3, 153, 0x199 })
                {
                    Assert.False(registry.TryGet(slot, code, other, out _));
                }
            }

            Assert.Throws<InvalidOperationException>(() => BeansAi.Register(registry));
        }

        Assert.Equal(0, registry.Count);
    }
}
