#nullable enable
using System.Collections.Generic;
using CasaEngine.Framework.Scene.Entities;
using Xunit;
using Alundra.Entities;
using Alundra.Hero;
using Alundra.Tests.Audio;

namespace Alundra.Tests.Hero;

/// <summary>
/// E20.h2 T1 (docs/plan-e20-heros.md section 1.30.6, D-H2-7, phase A): the loop of the exit of the sand cape (the second branch of <c>0x80034320</c>, <c>0x800343B0</c>-<c>0x80034504</c>), <see cref="SandCape.IsBlockedByEntity"/>, and the exit that asks it
/// (<see cref="SandCape.Start(EntityScriptProxy, IReadOnlyList{EntityScriptProxy}, int)"/>). The expectations are the bounds, the filters and the loop bounds the oracle replayed at T0 (<c>docs/plan-e20-annexe/e20-h2/t0/replay/run1/cape_units.stdout.txt</c>): the
/// overlap is on the modified position of both sides, asymmetric by axis (the hero's box on the side the entity is, the entity's own box on the other), the edge semi-open (blocked from -100, the entity's own box, to the hero's box width inclusive, free one raw unit
/// further); an entity counts only if its status is 2 or 3, nothing blocks it (+0x20), it is not carried (+0x28), it holds the flag <c>0x80</c> and the animation byte of the hit pass has no <c>0x80</c> - the byte of THE TICK (<see cref="EntityScriptProxy.HitAnimByte"/>),
/// never <see cref="EntityScriptProxy.AnimFlags"/>, which has a frame of delay (O-G3-2); slots 1 to the count included, the hero's slot 0 never.
/// </summary>
[Collection(MusicPlayerSingletonCollection.Name)]
public sealed class SandCapeOverlapTests
{
    private static bool Blocks(SandCapeRig rig, EntityScriptProxy entity, int count = 1)
        => SandCape.IsBlockedByEntity(rig.Hero, new[] { rig.Hero, entity }, count);

    // -----------------------------------------------------------------------------------------
    // The bounds of the overlap.
    // -----------------------------------------------------------------------------------------

    private static IEnumerable<object[]> BoundRows(int heroBox)
    {
        foreach (var delta in new[] { -102, -101, -100, -99, 0, 1, heroBox - 1, heroBox, heroBox + 1, heroBox + 2 })
        {
            yield return new object[] { delta, delta >= -100 && delta <= heroBox };
        }
    }

    public static IEnumerable<object[]> XRows() => BoundRows(SandCapeRig.HeroBoxX);

    public static IEnumerable<object[]> YRows() => BoundRows(SandCapeRig.HeroBoxY);

    public static IEnumerable<object[]> ZRows() => BoundRows(SandCapeRig.HeroBoxZ);

    /// <summary>X: the entity's box (100) on the side it is below the hero (blocked from -100, free at -101), the hero's box width above (blocked at the width, free one raw unit further).</summary>
    [Theory]
    [MemberData(nameof(XRows))]
    public void O1_TheOverlapOnX_IsAsymmetric_AndSemiOpen(int delta, bool blocked)
    {
        var rig = new SandCapeRig();

        Assert.Equal(blocked, Blocks(rig, rig.Entity(dx: delta)));
    }

    /// <summary>Y: the same bounds on the second axis, the hero's box 983039.</summary>
    [Theory]
    [MemberData(nameof(YRows))]
    public void O2_TheOverlapOnY_IsAsymmetric_AndSemiOpen(int delta, bool blocked)
    {
        var rig = new SandCapeRig();

        Assert.Equal(blocked, Blocks(rig, rig.Entity(dy: delta)));
    }

    /// <summary>Z: the same bounds on the third axis, the hero's box 2097151.</summary>
    [Theory]
    [MemberData(nameof(ZRows))]
    public void O3_TheOverlapOnZ_IsAsymmetric_AndSemiOpen(int delta, bool blocked)
    {
        var rig = new SandCapeRig();

        Assert.Equal(blocked, Blocks(rig, rig.Entity(dz: delta)));
    }

    /// <summary>The three axes must all overlap: an entity that overlaps on two of them and misses the third by one raw unit does not block (one case per axis; the same entity at 0 on that axis blocks).</summary>
    [Theory]
    [InlineData(0)]
    [InlineData(1)]
    [InlineData(2)]
    public void O4_TheThreeAxesMustAllOverlap(int missedAxis)
    {
        var rig = new SandCapeRig();
        var hit = rig.Entity();
        var miss = rig.Entity(dx: missedAxis == 0 ? -101 : 0, dy: missedAxis == 1 ? -101 : 0, dz: missedAxis == 2 ? -101 : 0);

        Assert.True(Blocks(rig, hit));
        Assert.False(Blocks(rig, miss));
    }

    /// <summary>The position is the MODIFIED one on both sides (position plus offset): moving the offset of an entity or of the hero moves the overlap exactly as moving its position does.</summary>
    [Fact]
    public void O5_TheOverlap_ReadsThePositionPlusTheOffset_OnBothSides()
    {
        var rig = new SandCapeRig();
        var viaOffset = rig.Entity(dx: -101);
        viaOffset.PosX += 50;
        viaOffset.ModX = -50;
        var heroOffset = new SandCapeRig();
        heroOffset.Hero.PosX -= 7;
        heroOffset.Hero.ModX = 7;
        var inside = heroOffset.Entity(dx: SandCapeRig.HeroBoxX);
        var outside = heroOffset.Entity(dx: SandCapeRig.HeroBoxX + 1);

        Assert.False(Blocks(rig, viaOffset));
        Assert.True(Blocks(rig, rig.Entity(dx: -100)));
        Assert.True(Blocks(heroOffset, inside));
        Assert.False(Blocks(heroOffset, outside));
    }

    // -----------------------------------------------------------------------------------------
    // The filters (one attribute changed at a time, the baseline blocks).
    // -----------------------------------------------------------------------------------------

    [Fact]
    public void F0_TheBaselineEntity_Blocks()
    {
        var rig = new SandCapeRig();

        Assert.True(Blocks(rig, rig.Entity()));
    }

    /// <summary>The status: 2 (normal) and 3 (deactivated) count; 0, 1, 4 and 5 do not.</summary>
    [Theory]
    [InlineData(EntityStatus.Destroyed, false)]
    [InlineData(EntityStatus.Loaded, false)]
    [InlineData(EntityStatus.Normal, true)]
    [InlineData(EntityStatus.Deactivated, true)]
    [InlineData(EntityStatus.FlagToDestroy, false)]
    [InlineData(EntityStatus.Unknown, false)]
    public void F1_OnlyTheStatus2And3Count(EntityStatus status, bool blocks)
    {
        var rig = new SandCapeRig();
        var entity = rig.Entity();
        entity.Status = status;

        Assert.Equal(blocks, Blocks(rig, entity));
    }

    /// <summary>An entity blocked by another (<c>+0x20</c>) or carried (<c>+0x28</c>) is not counted.</summary>
    [Fact]
    public void F2_AnEntityBlockedByAnother_OrCarried_IsNotCounted()
    {
        var rig = new SandCapeRig();
        var blocked = rig.Entity();
        blocked.BlockedByEntity = new Entity { Name = "blocker" };
        var carried = rig.Entity();
        carried.PlatformEntity = new Entity { Name = "carrier" };

        Assert.False(Blocks(rig, blocked));
        Assert.False(Blocks(rig, carried));
        Assert.True(Blocks(rig, rig.Entity()));
    }

    /// <summary>The flag <c>0x80</c> (collidable) is needed; the flag <c>0x100</c> alone does not do, with <c>0x80</c> it does.</summary>
    [Theory]
    [InlineData(0u, false)]
    [InlineData(0x100u, false)]
    [InlineData(0x80u, true)]
    [InlineData(0x180u, true)]
    public void F3_TheFlag0x80_IsNeeded(uint flags, bool blocks)
    {
        var rig = new SandCapeRig();
        var entity = rig.Entity();
        entity.Flags = flags;

        Assert.Equal(blocks, Blocks(rig, entity));
    }

    /// <summary>The animation byte of the hit pass (D-H2-7): the bit <c>0x80</c> exempts the entity; <c>0x40</c> and <c>0x10</c> do not.</summary>
    [Theory]
    [InlineData(0x80, false)]
    [InlineData(0x40, true)]
    [InlineData(0x10, true)]
    [InlineData(0x00, true)]
    public void F4_TheHitAnimByteBit0x80_ExemptsTheEntity(int hitAnimByte, bool blocks)
    {
        var rig = new SandCapeRig();
        var entity = rig.Entity();
        entity.HitAnimByte = hitAnimByte;

        Assert.Equal(blocks, Blocks(rig, entity));
    }

    /// <summary>D-H2-7 and O-G3-2: the loop reads the byte of the tick, not <c>AnimFlags</c> (which has a frame of delay): an entity whose <c>AnimFlags</c> holds <c>0x80</c> and whose byte does not still blocks; one whose byte holds it and whose <c>AnimFlags</c> does not is free.</summary>
    [Fact]
    public void F5_TheLoop_ReadsHitAnimByte_NotAnimFlags()
    {
        var rig = new SandCapeRig();
        var lateFlags = rig.Entity();
        lateFlags.AnimFlags = 0x80;
        lateFlags.HitAnimByte = 0;
        var freshByte = rig.Entity();
        freshByte.AnimFlags = 0;
        freshByte.HitAnimByte = 0x80;

        Assert.True(Blocks(rig, lateFlags));
        Assert.False(Blocks(rig, freshByte));
    }

    // -----------------------------------------------------------------------------------------
    // The bounds of the loop.
    // -----------------------------------------------------------------------------------------

    /// <summary>The loop goes from the slot 1 to the count INCLUDED: the blocker in the slot k counts only if k &lt;= count (the oracle: slot 1 with count 1 blocks, with count 0 it does not; slot 2 with count 1 does not; slot 5 with count 5 does, with 4 it does not; slot 63 with 63 does).</summary>
    [Theory]
    [InlineData(1, 1, true)]
    [InlineData(1, 0, false)]
    [InlineData(2, 1, false)]
    [InlineData(2, 2, true)]
    [InlineData(3, 2, false)]
    [InlineData(5, 5, true)]
    [InlineData(5, 4, false)]
    [InlineData(63, 63, true)]
    public void L1_TheLoopRunsFromTheSlot1ToTheCountIncluded(int slot, int count, bool blocks)
    {
        var rig = new SandCapeRig();
        var table = new List<EntityScriptProxy> { rig.Hero };
        for (var s = 1; s < slot; s++)
        {
            table.Add(rig.Entity(s, dx: 1_000_000_000));
        }

        table.Add(rig.Entity(slot));

        Assert.Equal(blocks, SandCape.IsBlockedByEntity(rig.Hero, table, count));
    }

    /// <summary>A clear entity in the slot 1 does not end the loop: the blocker in the slot 2 with the count 2 blocks (the oracle's last line).</summary>
    [Fact]
    public void L2_AClearSlot1_DoesNotStopTheLoop()
    {
        var rig = new SandCapeRig();
        var table = new List<EntityScriptProxy> { rig.Hero, rig.Entity(1, dx: 1_000_000_000), rig.Entity(2) };

        Assert.True(SandCape.IsBlockedByEntity(rig.Hero, table, 2));
    }

    /// <summary>The hero's slot 0 is never tested, although it overlaps itself and sits in the list: with the count 0 and with a count that reaches no other entity, nothing blocks.</summary>
    [Fact]
    public void L3_TheSlot0_TheHeroItself_IsNeverTested()
    {
        var rig = new SandCapeRig();

        Assert.False(SandCape.IsBlockedByEntity(rig.Hero, new[] { rig.Hero }, 0));
        Assert.False(SandCape.IsBlockedByEntity(rig.Hero, new[] { rig.Hero }, 5));
    }

    /// <summary>The slot is the entity's own, not its index in the list (a compact list with a free cell): an entity in the slot 3 listed second is judged by 3.</summary>
    [Fact]
    public void L4_TheSlotIsJudgedByTheEntity_NotByTheIndexInTheList()
    {
        var rig = new SandCapeRig();
        var table = new List<EntityScriptProxy> { rig.Hero, rig.Entity(3) };

        Assert.False(SandCape.IsBlockedByEntity(rig.Hero, table, 2));
        Assert.True(SandCape.IsBlockedByEntity(rig.Hero, table, 3));
    }

    // -----------------------------------------------------------------------------------------
    // The exit that asks the loop.
    // -----------------------------------------------------------------------------------------

    /// <summary>The exit with an entity on the box: the sound 3, the answer 1, the state <c>0x22</c> kept; with the entity one raw unit off the box the exit goes through (answer 0, state <c>0x21</c>, no sound).</summary>
    [Fact]
    public void E1_TheExit_IsRefusedByAnEntityOnTheBox_AndGoesThroughWhenItIsOff()
    {
        var blockedRig = new SandCapeRig();
        var blocker = blockedRig.Entity(dx: -100);
        var freeRig = new SandCapeRig();
        var clear = freeRig.Entity(dx: -101);

        var refused = blockedRig.Exit(new[] { blockedRig.Hero, blocker }, 1);
        var exited = freeRig.Exit(new[] { freeRig.Hero, clear }, 1);

        Assert.Equal(1, refused);
        Assert.Equal(0x22u, blockedRig.Hero.TargetAnimationId);
        Assert.Equal(new[] { SandCapeRig.RefusalSound }, blockedRig.Sounds.Requests);
        Assert.Equal(0, exited);
        Assert.Equal(0x21u, freeRig.Hero.TargetAnimationId);
        Assert.Empty(freeRig.Sounds.Requests);
    }

    /// <summary>A refused exit plays the sound 3 once, whichever condition refuses it (here the state, with an entity on the box as well).</summary>
    [Fact]
    public void E2_ARefusedExit_PlaysTheSound3Once()
    {
        var rig = new SandCapeRig(0x23);
        var blocker = rig.Entity();

        var answer = rig.Exit(new[] { rig.Hero, blocker }, 1);

        Assert.Equal(1, answer);
        Assert.Equal(new[] { SandCapeRig.RefusalSound }, rig.Sounds.Requests);
    }
}
