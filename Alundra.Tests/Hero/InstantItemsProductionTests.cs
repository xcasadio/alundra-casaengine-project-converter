#nullable enable
using System;
using System.Collections.Generic;
using Alundra.Entities;
using Alundra.Hero;
using Alundra.Items;
using Alundra.Session;
using Alundra.Tests.Audio;
using Alundra.Tests.Support;
using Xunit;

namespace Alundra.Tests.Hero;

/// <summary>
/// E20.h1 T2 (docs/plan-e20-heros.md section 1.30.5, phase B): the five instant items through the TABLE OF PRODUCTION, with no seam (<c>ItemStartForTests</c> empty): one test per object, ONE KEY each (p1 to p5), replayed tick by tick on the real world of map 14
/// as the world tests of phase A are (<see cref="InstantItemsWorldTests.AssertReplayed"/>), and the table itself (p7): the five entries (<c>0x24</c> to <c>0x27</c> and <c>0x29</c>) are the five starts and no stub, the entries that another slice carries are not stubs
/// (the bomb, the tomes) or stay the silent stubs of h0a (<c>0x1F</c>, <c>0x2D</c>, <c>0x2E</c>, <c>0x32</c>; T0 (i); the cape <c>0x20</c> is wired since E20.h2), the four holes refuse with the sound 3.
/// </summary>
[Collection(MusicPlayerSingletonCollection.Name)]
public sealed class InstantItemsProductionTests : IDisposable
{
    public InstantItemsProductionTests() => Reset();

    public void Dispose() => Reset();

    private static void Reset()
    {
        PlayerManager.ItemStartForTests = null;
        PlayerManager.ItemDriverForTests = null;
        PlayerManager.ItemCancelForTests = null;
        PlayerManager.ItemStubCallsForTests = null;
    }

    [Fact]
    public void P1_TheHerb_IsDrunkByTheTableOfProduction_AsTheKey() => InstantItemsWorldTests.AssertReplayed("herb_hp3of10", production: true);

    [Fact]
    public void P2_TheLargePotion_IsDrunkByTheTableOfProduction_AsTheKey() => InstantItemsWorldTests.AssertReplayed("lpotion_hp3of10", production: true);

    [Fact]
    public void P3_TheMagicExtract_IsDrunkByTheTableOfProduction_AsTheKey() => InstantItemsWorldTests.AssertReplayed("elixir_mp1of4", production: true);

    [Fact]
    public void P4_TheBrew_IsDrunkByTheTableOfProduction_AsTheKey() => InstantItemsWorldTests.AssertReplayed("cureale_hp3_mp1", production: true);

    [Fact]
    public void P5_TheSmallPotion_IsDrunkByTheTableOfProduction_AsTheKey() => InstantItemsWorldTests.AssertReplayed("spotion_hp3of10", production: true);

    // -----------------------------------------------------------------------------------------
    // (p7) the table.
    // -----------------------------------------------------------------------------------------

    private const uint Circle = PadState.Circle;

    private sealed class Rig
    {
        public required GameState State { get; init; }

        public required ContactHost Host { get; init; }

        public required EntityScriptProxy Hero { get; init; }

        public required RecordingSoundPlayer Sounds { get; init; }
    }

    /// <summary>A bare hero with a host that hands the real item tables and a recording sound player (as <c>HeroItemUseTests</c>), the object owned once and equipped on the Circle, the production table (no seam).</summary>
    private static Rig NewRig(uint item)
    {
        var host = new ContactHost { ItemTables = ItemTables.GetOrCreate(ProjectRootFinder.Find()) };
        var sounds = new RecordingSoundPlayer();
        host.SoundPlayer = sounds;
        var hero = new EntityScriptProxy { TargetAnimationId = 0, TargetDirection = 0x18, AnimationDirection = 3, IsOnGround = 1, Slope_18c = 0, ScriptHost = host };
        hero.HeroAirborne = false;
        host.GameState.NumberOfItems[item * 2 + 1] = 1;
        host.GameState.PlayerStats.ItemId = (short)item;
        return new Rig { State = host.GameState, Host = host, Hero = hero, Sounds = sounds };
    }

    private static void Front(Rig rig)
    {
        var pad = new PadState { ButtonsHold = Circle, ButtonsJustPressed = Circle };
        PlayerManager.MovePlayer(rig.Hero, in pad, rig.State, rig.Host);
    }

    /// <summary>The five entries of h1 are no stub: the journal of the stubs stays empty and nothing is in use (an instant item is never in use).</summary>
    [Theory]
    [InlineData(0x24u)]
    [InlineData(0x25u)]
    [InlineData(0x26u)]
    [InlineData(0x27u)]
    [InlineData(0x29u)]
    public void P7_TheFiveEntriesOfH1_AreTheirStart_NoStub_AndTheItemIsNeverInUse(uint item)
    {
        var rig = NewRig(item);
        var journal = new List<string>();
        PlayerManager.ItemStubCallsForTests = journal;

        Front(rig);

        Assert.Empty(journal);
        Assert.Equal(0u, rig.Hero.ItemInUse);
    }

    /// <summary>The entries that h1 does not carry stay what they were: the three silent stubs of h0a that remain (<c>0x2D</c>, <c>0x2E</c>, <c>0x32</c>) journal their start (the paired positive of the test above); the beans (E20.h3c, <c>0x1F</c>), the cape (E20.h2), the bomb and the tomes are wired and journal no stub.</summary>
    [Theory]
    [InlineData(0x1Fu, false)]
    [InlineData(0x2Du, true)]
    [InlineData(0x2Eu, true)]
    [InlineData(0x32u, true)]
    [InlineData(0x20u, false)]
    [InlineData(0x23u, false)]
    [InlineData(0x2Bu, false)]
    [InlineData(0x2Cu, false)]
    [InlineData(0x2Fu, false)]
    [InlineData(0x30u, false)]
    [InlineData(0x31u, false)]
    public void P7_TheEntriesOfTheOtherSlices_StayTheirs_TheStubsAreStillSilent(uint item, bool isStub)
    {
        var rig = NewRig(item);
        var journal = new List<string>();
        PlayerManager.ItemStubCallsForTests = journal;

        Front(rig);

        if (isStub)
        {
            Assert.Equal(new[] { $"start 0x{item:X2}" }, journal);
            Assert.Empty(rig.Sounds.Requests); // a stub plays no sound
            Assert.Equal(0u, rig.Hero.ItemInUse);
        }
        else
        {
            Assert.DoesNotContain(journal, entry => entry.StartsWith("start", StringComparison.Ordinal));
        }
    }

    /// <summary>The four holes of the table refuse with the sound 3 and start nothing, with no seam; <c>0x2A</c> is owned WITHOUT <c>0x26</c> (else the promotion would swap it before the refusal).</summary>
    [Theory]
    [InlineData(0x21u)]
    [InlineData(0x22u)]
    [InlineData(0x28u)]
    [InlineData(0x2Au)]
    public void P7_TheFourHoles_RefuseWithTheSound3_InProduction(uint item)
    {
        var rig = NewRig(item);
        var journal = new List<string>();
        PlayerManager.ItemStubCallsForTests = journal;

        Front(rig);

        Assert.Equal(new[] { 3 }, rig.Sounds.Requests);
        Assert.Empty(journal);
        Assert.Equal(0u, rig.Hero.ItemInUse);
        Assert.Equal(1, (int)rig.State.NumberOfItems[(int)item * 2 + 1]);
    }
}
