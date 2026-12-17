#nullable enable
using System.Collections.Generic;
using System.IO;
using System.Linq;
using Alundra.Dialogues;
using Alundra.Entities;
using Alundra.Events;
using Alundra.Hero;
using Alundra.Maps;
using Alundra.Session;
using Alundra.Tests.Audio;
using Alundra.Tests.Support;
using Alundra.Transitions;
using CasaEngine.Engine.Geometry;
using CasaEngine.Framework.Assets;
using CasaEngine.Framework.Assets.TileMap;
using CasaEngine.Framework.Scene.Entities.Components;
using Microsoft.Xna.Framework;
using Newtonsoft.Json.Linq;
using Xunit;
using Xunit.Abstractions;
using Control = Alundra.Session.GameState.PlayerControlBits;

namespace Alundra.Tests.Arcs;

[Collection(MusicPlayerSingletonCollection.Name)]
public sealed class Inoa221GateQualificationTests(ITestOutputHelper output)
{
    private const int A = ScriptHelper.ProgramALoad, B = ScriptHelper.ProgramBMap;
    private const int C = ScriptHelper.ProgramCTick, F = ScriptHelper.ProgramFInteract;
    private const uint Gate = 0x0037, Interact = 0x8002, TextCue = 0x83E7, Scene = 0x83E8, FacingCue = 0x83E9;
    private const int Map219DetourBudget = 140 + 14 + 170;
    private const int Map220WestRoomBudget = 860;

    [Fact]
    public void Map221LegacyRefusalWritesTheGateAndReturnsControl()
    {
        using var arc = StartArc("Inoa221-Gate");
        PlayRefusal(arc);
        int beforeRetreat = arc.Hero.PosY;
        arc.Press(PadState.Down);
        Assert.True(arc.Hero.PosY > beforeRetreat);
        Assert.Null(ArcRun.State.InteractLatchEntity);
        Assert.True(HasFlag(Gate));
        output.WriteLine($"Gate written at sample 914; control at 915; retreat at {arc.Frame}: {Position(arc.Hero)}.");
    }

    [Fact]
    public void Map221LegacyRefusalLeavesThroughTheEastPortalWithTheGateSet()
        => RunMap221Departure();

    [Fact]
    public void Map219ReconstructedArrivalFrom221StopsAtTheFirstEastRoadObstacle()
    {
        using var arc = StartMap219();
        ReachMap219Obstacle(arc);
        AssertMap219Trace(arc);
    }

    [Fact]
    public void Map219ReconstructedArrivalFrom221TakesTheSouthDetourAndStopsOnTheEastRoad()
    {
        using var arc = StartMap219(Map219DetourBudget);
        ReachMap219SouthRoadObstacle(arc);
        AssertMap219Trace(arc);
    }

    [Fact]
    public void Map219ReconstructedArrivalFrom221Requests220AroundTheSouthShoulder()
        => RunMap219Departure();

    [Fact]
    public void Map220ReconstructedArrivalFrom219StopsAtTheWestRoomActorContact()
    {
        using var arc = StartMap220("Inoa220-From219", 415);
        AssertMap220Arrival(arc);
        var (document, _) = DialogueTestAssets.LoadExportedMap(DialogueTestAssets.FindExportRoot(), 220);
        Assert.Equal(new[] { 32, 72, 116 }, document.EventCodesBTable[1..4]);
        var warp = WarpDirector.Instance;
        var director = DialogueDirector.Instance;

        var field = arc.Proxy.CollisionField;
        Assert.NotNull(field);
        foreach (var (x, y) in new[] { (5, 18), (5, 16), (13, 16), (13, 17), (13, 18) })
        {
            Assert.True(field.TryReadBinaryCell(x, y, out int height, out int walkability));
            Assert.Equal((1, 0), (height, walkability));
        }

        ReachMap220WestRoomLock(arc, approachX: 324, eastBudget: 95);
        Assert.Equal(110, arc.Frame);
        Assert.Equal((327d, 274.875d, 16d), Position(arc.Hero));
        var actor = Assert.IsType<EntityScriptProxy>(arc.EntityByRecord(0));
        var actorController = Assert.IsType<CharacterControllerComponent>(actor.Controller);
        for (int i = 0; i < 250; i++)
        {
            arc.OneFrameWithTheDialogueButton();
            var contact = actorController.LastContact;
            if (contact.H1Curtailed || contact.H2Curtailed || actor.XCollisionEntity is not null
                || warp.HasPendingArrival || arc.Has(B, 67, 0x11))
            {
                break;
            }
        }
        arc.LetGoOfTheDialogueButton();
        Assert.Equal(289, arc.Frame);
        Assert.Equal((327d, 194.03125d, 16d), Position(arc.Hero));
        Assert.Equal((326.25d, 180.03125d, 16d), Position(actor));
        Assert.Same(arc.Hero, actor.XCollisionEntity);
        Assert.Same(arc.HeroEntity, actorController.LastContact.H2Obstacle);
        Assert.Equal((1f, 0.53125f), (actorController.LastContact.RequestedH2Amount, actorController.LastContact.ActualH2Amount));
        Assert.Contains(arc.Trace, step => step is { Frame: 288, Slot: C, ProgramStart: 152, Pc: 177, Opcode: 0x0b });
        Assert.Contains(arc.Trace, step => step is { Frame: 288, Slot: B, ProgramStart: 32, Pc: 64, Opcode: 0x36 });
        Assert.True(arc.Has(B, 58, 0x05));
        Assert.True(HasFlag(0x8000));
        Assert.False(HasFlag(0x8003));
        Assert.Equal(new[] { (int)Gate }, ReadPersistentFlags());
        Assert.Equal(Control.ControlLocked, ArcRun.State.PlayerControlFlags);
        Assert.False(ArcRun.State.IsWarpDisabled);
        Assert.False(director.IsOpen);
        Assert.False(warp.HasPendingArrival);
        Assert.Null(arc.EntityByRecord(3));
        Assert.DoesNotContain(arc.Trace, step => step is { Slot: B, ProgramStart: 72 or 116 } || step.Slot == F);
        Assert.DoesNotContain(arc.Trace, step => step is { Slot: C, Pc: 185 or 210 or 213 } or { Slot: B, Pc: 67 });
        Assert.Empty(arc.SkippedOrExceeded);
    }

    [Fact]
    public void Map220ReconstructedArrivalFrom219OffsetsTheWestRoomApproach()
    {
        using var arc = StartMap220("Inoa220-From219-Offset", Map220WestRoomBudget);
        FinishMap220WestRoom(arc);
    }

    [Fact]
    public void Map220ReconstructedArrivalFrom219RequestsTheInternalPortalAfterTheWestRelay()
        => RunMap220InternalDeparture();

    [Fact]
    public void Map220ReconstructedInternalArrivalRequests358ThroughTheEastRelay()
        => RunMap220EastDeparture();

    [Fact]
    public void Map358ReconstructedArrivalFrom220StopsAtTheSouthAisleActor()
    {
        const int toEastAisle = 18, toCrossAisle = 86;
        using var arc = StartMap358From220("Inoa358-From220-South", 1 + toEastAisle + toCrossAisle);
        var warp = WarpDirector.Instance;
        var director = DialogueDirector.Instance;
        int serial = director.OpenSerial;
        var controller = Assert.IsType<CharacterControllerComponent>(arc.Hero.Controller);
        ObserveMap358Arrival(arc);
        AssertMap358Terrain(arc, (890, 935, 161, 176), (913, 935, 160, 303), (865, 935, 285, 302), (865, 887, 285, 377));

        Move(arc, PadState.Right, () => arc.Hero.PosX >= (923 << 16) || Stop(), toEastAisle, "align with the southbound aisle");
        Assert.False(Stop());
        Move(arc, PadState.Down, () => arc.Hero.PosY >= (292 << 16) || Stop(), toCrossAisle, "south to row 18");
        var actor = Assert.IsType<EntityScriptProxy>(arc.EntityByRecord(0));
        var motion = controller.LastContact;
        Assert.Equal(22, arc.Frame);
        Assert.Equal((924.375d, 185d, 32d), Position(arc.Hero));
        Assert.Equal((38, 11, 2), (arc.Hero.TileX, arc.Hero.TileY, arc.Hero.TileZ));
        Assert.Equal((912d, 200d, 32d), Position(actor));
        Assert.Same(actor, arc.Hero.XCollisionEntity);
        Assert.Same(actor.OwnerEntity, motion.H2Obstacle);
        Assert.False(motion.H1Curtailed);
        Assert.True(motion.H2Curtailed);
        Assert.Equal((1.625f, 1.5625f), (motion.RequestedH2Amount, motion.ActualH2Amount));
        Assert.False(warp.HasPendingArrival);
        AssertMap358SceneInactive(arc, serial, localBTicks: 22);

        bool Stop() => PadMovementStopped(arc, controller);
    }

    [Fact]
    public void Map358ReconstructedArrivalFrom220SkirtsJessAndStopsAtTheInternalPortalRim()
    {
        using var arc = StartMap358JessBypass("Inoa358-From220-ActorBypass");
        ReachMap358InternalPortalRim(arc);
    }

    [Fact]
    public void Map358ReconstructedArrivalFrom220RequestsTheInternalPortalOnTheNextTick()
        => RunMap358InternalDeparture();

    [Fact]
    public void Map358ReconstructedInternalArrivalRequests357ThroughTheWestPortal()
        => RunMap358WestDeparture();

    [Fact]
    public void Map357ReconstructedArrivalFrom358StopsAtTheRecord11ControlLock()
    {
        var departure = RunMap358WestDeparture();
        using var arc = StartMap357From358(departure, "Inoa357-From358", 2);
        ReachMap357Record11ControlLock(arc, departure.PersistentFlags);
    }

    [Fact]
    public void Map357Record11RelayReturnsControlAfterTheReconstructedArrival()
    {
        // The 18 timers include their entry ticks. Dialogue allows for four boxes and seven pages;
        // scripted motion allows for the four distance operands (328 px total) and the animation wait.
        const int timers = 450, dialogues = 1900, scriptedMotion = 400;
        var departure = RunMap358WestDeparture();
        using var arc = StartMap357From358(departure, "Inoa357-Record11Relay", 2 + timers + dialogues + scriptedMotion);
        ReachMap357Record11ControlLock(arc, departure.PersistentFlags);
        var actor = Assert.IsType<EntityScriptProxy>(arc.EntityByRecord(0));
        var relay = Assert.IsType<EntityScriptProxy>(arc.EntityByRecord(11));
        var controller = Assert.IsType<CharacterControllerComponent>(relay.Controller);
        var director = DialogueDirector.Instance;
        var warp = WarpDirector.Instance;
        var field = arc.Proxy.CollisionField;
        Assert.NotNull(field);
        var portalFloor = new Vector3(60, 359, 208);
        Assert.Equal(0x80, field.SampleGroundProperty(portalFloor));
        int[] unlockedFlags = [.. departure.PersistentFlags, 0x05fc];
        int serial = director.OpenSerial;
        int[] dialoguePcs = [1533, 1539, 1575, 1656];
        List<(int Pc, int Tick)> openings = [];
        bool wroteRelayFlag = false;
        int? actorDestroyedAt = null;
        int lastPc = 1518;
        arc.OnInstruction = step =>
        {
            if (step is { Slot: B, ProgramStart: 852, Pc: 909, Opcode: 0x55 })
            {
                Assert.Equal(2, step.Frame);
                Assert.Equal(0, field.SampleGroundProperty(portalFloor));
            }
            if (step is not { Slot: C, ProgramStart: 1508 })
            {
                return;
            }
            lastPc = step.Pc;
            switch (step.Pc)
            {
                case var pc when dialoguePcs.Contains(pc):
                    openings.Add((pc, step.Frame));
                    Assert.True(director.IsOpen);
                    Assert.Equal(serial + openings.Count, director.OpenSerial);
                    Assert.Equal(Control.ControlLocked | Control.MessageBox, ArcRun.State.PlayerControlFlags);
                    break;
                case 1528:
                    Assert.Equal((659.25d, 432d, 160d), Position(relay));
                    break;
                case 1668:
                    Assert.Equal((586d, 432d, 160d), Position(relay));
                    Assert.NotEqual(0, relay.ForceAdjusted);
                    Assert.Null(relay.XCollisionEntity);
                    break;
                case 1675:
                    Assert.Equal((586d, 464.9375d, 160d), Position(relay));
                    break;
                case 1682 when step.Opcode == 0x05:
                    Assert.Equal((513.25d, 465.4375d, 160d), Position(relay));
                    Assert.Equal(unlockedFlags, ReadPersistentFlags());
                    Assert.Equal(Control.ControlLocked, ArcRun.State.PlayerControlFlags);
                    wroteRelayFlag = true;
                    break;
                case 1685 when step.Opcode == 0x11:
                    Assert.True(wroteRelayFlag);
                    Assert.Equal(0u, ArcRun.State.PlayerControlFlags);
                    break;
            }
        };
        arc.OnFrame = () =>
        {
            Assert.Equal(0u, ArcRun.State.LastPadState.ButtonsHold & ~PadState.Square);
            Assert.False(director.IsAwaitingChoice);
            Assert.False(ArcRun.State.IsWarpDisabled);
            Assert.False(warp.HasPendingArrival);
            Assert.Null(ArcRun.State.InteractLatchEntity);
            Assert.Null(arc.Hero.XCollisionEntity);
            if (actor.Status == EntityStatus.Destroyed)
            {
                actorDestroyedAt ??= arc.Frame;
            }
            else
            {
                Assert.Equal(EntityStatus.Deactivated, actor.Status);
            }
            Assert.Equal(wroteRelayFlag ? unlockedFlags : departure.PersistentFlags, ReadPersistentFlags());
            Assert.All(ArcRun.State.TemporaryFlags, word => Assert.Equal(0u, word));
            if (lastPc is 1524 or 1671 or 1678)
            {
                Assert.False(controller.LastContact.H1Curtailed || controller.LastContact.H2Curtailed,
                    $"Record 11 radius wait @{lastPc} curtailed at sample {arc.Frame}: {Position(relay)}.");
            }
        };
        arc.RunUntilPressingTheButtonOnEveryDialogueFrame(() => arc.Has(C, 1685, 0x11), "record 11 returns control");

        Assert.Equal(1428, arc.Frame);
        Assert.Equal(new[] { (1533, 24), (1539, 304), (1575, 652), (1656, 1068) }, openings);
        Assert.Equal(serial + 4, director.OpenSerial);
        Assert.False(director.IsOpen);
        Assert.Equal((730.171875d, 432.125d, 160d), Position(arc.Hero));
        Assert.Equal((30, 27, 10), (arc.Hero.TileX, arc.Hero.TileY, arc.Hero.TileZ));
        Assert.Equal((0u, 0x08u), (arc.Hero.TargetAnimationId, arc.Hero.TargetDirection));
        Assert.Equal((511.75d, 465.4375d, 160d), Position(relay));
        Assert.Equal(3, actorDestroyedAt);
        Assert.Equal(new[] { -1, 11 }, arc.Entities.Select(e => e.EntityRefId).Order());
        Assert.All(arc.Trace.Where(step => step.Slot == C), step => Assert.Equal(1508, step.ProgramStart));
        Assert.Equal(arc.Frame, arc.Trace.Count(step => step is { Slot: B, ProgramStart: 112, Pc: 112, Opcode: 0x36 }));
        Assert.True(arc.Has(B, 909, 0x55));
        Assert.Equal(0, field.SampleGroundProperty(portalFloor));
        Assert.DoesNotContain(arc.Trace, step => step.Slot == F || step.Opcode is 0x2d or 0x52 or 0x53 or 0x8a or 0x8b
            || step is { Slot: C, ProgramStart: 1508, Pc: 1687 });
        Assert.Empty(arc.SkippedOrExceeded);
        AssertMap357WestRouteGeometry(arc, Assert.IsType<CharacterControllerComponent>(arc.Hero.Controller), actor: null, relay);
    }

    private static ArcRun StartMap357From358(MeasuredDeparture departure, string name, int frameLimit)
        => CreateInoaArc(departure, name, "Inoa (night, Kline Event)-357", frameLimit);

    private static void ReachMap357Record11ControlLock(ArcRun arc, int[] persistentFlags)
    {
        var warp = WarpDirector.Instance;
        var portal = Assert.Single(((IScriptHost)arc.Proxy).Portals, portal => portal.Index == 1);
        Assert.Equal((2, 22, 2, 22), (portal.X1, portal.Y1, portal.X2, portal.Y2));
        Assert.Equal((359, 38, 25, 0, 0x5001), (portal.DestMapId, portal.DestTileX, portal.DestTileY, portal.ZLevel, portal.Flags));
        Assert.Equal((1u, 1, 0), (portal.RequiredFacingDirection, portal.ArrivalDirectionIndex, portal.TransitionEffectId));
        Assert.Equal((732d, 424d, 160d), Position(arc.Hero));
        Assert.Equal((30, 26), arc.HeroTileAtLoad);
        Assert.Equal(0u, arc.Hero.TargetDirection);

        var (document, _) = DialogueTestAssets.LoadExportedMap(DialogueTestAssets.FindExportRoot(), 357);
        Assert.Equal((56, 920, 1508), (document.EventCodesATable[1], document.EventCodesCTable[1], document.EventCodesCTable[8]));
        Assert.Equal(new[] { 0x30, 0x22, 0, 15, 0, 0x30, 0x38, 0, 31, 0 }, document.Codes[56..66]);
        Assert.Equal(new[] { 0x30, 0x22, 0, 29, 0, 0x36, 0x38, 0 }, document.Codes[920..928]);
        Assert.Equal(new[] { 0x30, 0xfc, 0x05, 0xb3, 0, 0x10 }, document.Codes[1508..1514]);

        var actor = Assert.IsType<EntityScriptProxy>(arc.EntityByRecord(0));
        var relay = Assert.IsType<EntityScriptProxy>(arc.EntityByRecord(11));
        Assert.Equal(EntityStatus.Loaded, actor.Status);
        Assert.Equal((60d, 392d, 208d), Position(actor));
        Assert.Equal((684d, 432d, 160d), Position(relay));
        var controller = Assert.IsType<CharacterControllerComponent>(arc.Hero.Controller);
        AssertMap357WestRouteGeometry(arc, controller, actor, relay);
        var initialEntities = arc.Entities.ToArray();
        int serial = DialogueDirector.Instance.OpenSerial;
        Assert.Equal(persistentFlags, ReadPersistentFlags());
        Assert.False(PadMovementStopped(arc, controller));

        arc.HoldDirections(PadState.Left);
        arc.OneFrame();
        Assert.Equal((730.78125d, 424d, 160d), Position(arc.Hero));
        Assert.False(PadMovementStopped(arc, controller));
        Assert.Equal(EntityStatus.Deactivated, actor.Status);
        Assert.Equal(new[] { (56, 0x30), (61, 0x30), (66, 0x19), (67, 0x02), (111, 0xff) },
            arc.Trace.Where(step => step is { Slot: A, ProgramStart: 56 }).Select(step => (step.Pc, step.Opcode)));
        Assert.Equal(persistentFlags, ReadPersistentFlags());

        arc.OneFrame();
        arc.ReleaseDirections();
        Assert.Equal(2, arc.Frame);
        Assert.Equal((730.171875d, 424.8125d, 160d), Position(arc.Hero));
        Assert.Equal((30, 26, 10), (arc.Hero.TileX, arc.Hero.TileY, arc.Hero.TileZ));
        Assert.Equal(PadState.Left, ArcRun.State.LastPadState.ButtonsHold);
        Assert.Equal(0u, ArcRun.State.LastPadState.ButtonsJustPressed);
        Assert.Equal(Control.ControlLocked, ArcRun.State.PlayerControlFlags);
        Assert.False(ArcRun.State.IsWarpDisabled);
        Assert.Equal((1u, 0u), (arc.Hero.TargetAnimationId, arc.Hero.TargetDirection));
        Assert.Null(arc.Hero.XCollisionEntity);
        Assert.False(controller.LastContact.H1Curtailed);
        Assert.False(controller.LastContact.H2Curtailed);
        Assert.False(warp.HasPendingArrival);
        Assert.False(warp.IsTransitionInProgress);
        Assert.Equal(persistentFlags, ReadPersistentFlags());
        Assert.False(HasFlag(0x8003));
        Assert.False(HasFlag(0x8064));

        Assert.Equal(new[] { (1, 1508, 0x30), (1, 1513, 0x10), (1, 1514, 0x5b), (1, 1518, 0x37) },
            arc.Trace.Where(step => step.Slot == C).Select(step => (step.Frame, step.Pc, step.Opcode)));
        var controlLock = Assert.Single(arc.Trace, step => step.Opcode == 0x10);
        Assert.Equal((C, 1508), (controlLock.Slot, controlLock.ProgramStart));
        Assert.Equal(new[] { 112, 192, 336, 344, 540, 640, 752, 852 },
            arc.Trace.Where(step => step.Slot == B).Select(step => step.ProgramStart).Distinct().Order());
        Assert.Equal(new[] { (0, 112, 0x36), (1, 112, 0x36) },
            arc.Trace.Where(step => step is { Slot: B, ProgramStart: 112 }).Select(step => (step.Frame, step.Pc, step.Opcode)));
        Assert.Equal(new[] { (0, 344, 0x00), (1, 345, 0x2f), (1, 349, 0x04), (1, 344, 0x00) },
            arc.Trace.Where(step => step is { Slot: B, ProgramStart: 344 }).Select(step => (step.Frame, step.Pc, step.Opcode)));
        Assert.Equal(initialEntities, arc.Entities);
        Assert.Null(ArcRun.State.InteractLatchEntity);
        Assert.False(DialogueDirector.Instance.IsOpen);
        Assert.Equal(serial, DialogueDirector.Instance.OpenSerial);
        Assert.DoesNotContain(arc.Trace, step => step.Slot == F || step.Opcode is 0x52 or 0x53);
        Assert.Empty(arc.SkippedOrExceeded);
    }

    private static void AssertMap357WestRouteGeometry(ArcRun arc, CharacterControllerComponent controller,
        EntityScriptProxy? actor, EntityScriptProxy relay)
    {
        var fixture = Assert.Single(Assert.IsType<CollisionComponent>(arc.HeroEntity.GetComponent<CollisionComponent>()).Fixtures);
        Assert.Equal(new Vector3(21, 15, 32), Assert.IsType<Box>(fixture.Shape).Size);
        Assert.Equal(new Vector3(0.5f, 0.5f, 16), fixture.LocalPosition);
        var field = arc.Proxy.CollisionField;
        Assert.NotNull(field);
        uint mask = controller.Settings.WalkabilityMask;

        // Bound the south bypass, lower landing, staircase, and upper terrace including the footprint and turn drift.
        foreach (var (left, right, top, bottom, height) in new[]
                 {
                     (697, 743, 417, 441, 160), (697, 720, 417, 466, 160),
                     (586, 720, 449, 466, 160), (586, 611, 368, 466, 160),
                     (312, 611, 368, 386, 160),
                     (240, 263, 309, 375, 208), (48, 263, 352, 375, 208),
                 })
        {
            for (int x = left; x <= right; x++)
            for (int y = top; y <= bottom; y++)
            {
                var ground = Ground(x, y);
                Assert.True(ground == height, $"terrain ({x}, {y}): expected {height}, got {ground}");
            }
        }

        for (int x = 312; x <= 335; x++)
        for (int y = 313; y < 385; y++)
            Assert.InRange(Ground(x, y) - Ground(x, y + 1), 0f, 1f);
        for (int x = 240; x <= 335; x++)
        {
            Assert.Equal(208, Ground(x, 312));
            Assert.InRange(Ground(x, 325), 203, 208);
        }
        var eastFixture = Assert.Single(Assert.IsType<CollisionComponent>(relay.OwnerEntity.GetComponent<CollisionComponent>()).Fixtures);
        var eastHalf = Assert.IsType<Box>(eastFixture.Shape).Size / 2f;
        double relayEast = Position(relay).X + eastFixture.LocalPosition.X + eastHalf.X;
        if (actor is null)
        {
            double relayNorth = Position(relay).Y + eastFixture.LocalPosition.Y - eastHalf.Y;
            Assert.True(586 - relayEast > controller.Settings.SkinWidth);
            Assert.True(relayNorth - 386 > controller.Settings.SkinWidth);
        }
        else
        {
            var actorFixture = Assert.Single(Assert.IsType<CollisionComponent>(actor.OwnerEntity.GetComponent<CollisionComponent>()).Fixtures);
            var actorHalf = Assert.IsType<Box>(actorFixture.Shape).Size / 2f;
            Assert.True(Position(actor).Y + actorFixture.LocalPosition.Y - actorHalf.Y - 375 > controller.Settings.SkinWidth);
            double relaySouth = Position(relay).Y + eastFixture.LocalPosition.Y + eastHalf.Y;
            Assert.True(697 - relayEast > controller.Settings.SkinWidth);
            Assert.True(449 - relaySouth > controller.Settings.SkinWidth);
        }

        float Ground(int x, int y)
        {
            Assert.True(field.TrySampleGround(new Vector3(x, y, 211), 52, mask, out var sample));
            Assert.True(sample.IsWalkable, $"terrain ({x}, {y})");
            return sample.GroundHeight;
        }
    }

    private MeasuredDeparture RunMap358WestDeparture()
    {
        const int rampBudget = 30, northBudget = 58, crossBudget = 90, southBudget = 27;
        using var arc = CreateInoaArc(RunMap358InternalDeparture(), "Inoa358-FromInternal", "Inoa (night, inner, Kline Event)-358",
            1 + rampBudget + northBudget + crossBudget + southBudget + 2);
        int[] persistentFlags = [0x0036, (int)Gate, 0x0039, 0x003a, 0x003b];
        Assert.Equal((276d, 344d, 47d), Position(arc.Hero));
        Assert.Equal((11, 21), arc.HeroTileAtLoad);
        Assert.Equal(0x18u, arc.Hero.TargetDirection);
        Assert.Equal(persistentFlags, ReadPersistentFlags());
        Assert.False(HasFlag(0x8003));

        var warp = WarpDirector.Instance;
        var controller = Assert.IsType<CharacterControllerComponent>(arc.Hero.Controller);
        var field = arc.Proxy.CollisionField;
        Assert.NotNull(field);
        uint mask = controller.Settings.WalkabilityMask;
        var portal = Assert.Single(((IScriptHost)arc.Proxy).Portals, portal => portal.Index == 0);
        Assert.Equal((5, 18, 5, 18), (portal.X1, portal.Y1, portal.X2, portal.Y2));
        Assert.Equal((357, 30, 26, 0, 1), (portal.DestMapId, portal.DestTileX, portal.DestTileY, portal.ZLevel, portal.Flags));

        var fixture = Assert.Single(Assert.IsType<CollisionComponent>(arc.HeroEntity.GetComponent<CollisionComponent>()).Fixtures);
        Assert.Equal(new Vector3(21, 15, 32), Assert.IsType<Box>(fixture.Shape).Size);
        Assert.Equal(new Vector3(0.5f, 0.5f, 16), fixture.LocalPosition);

        // Cover the swept footprint, including turn drift, down the ramp and through the flat corridor.
        for (int y = 337; y <= 352; y++)
        {
            float? previousHeight = null;
            for (int x = 266; x <= 346; x++)
            {
                Assert.True(field.TrySampleGround(new Vector3(x, y, 48), 32, mask, out var sample));
                Assert.True(sample.IsWalkable);
                if (previousHeight is { } height)
                {
                    Assert.InRange(height - sample.GroundHeight, 0f, 1f);
                }
                previousHeight = sample.GroundHeight;
            }
            Assert.Equal(16f, previousHeight);
        }

        foreach (var (left, right, top, bottom) in new[] { (323, 346, 254, 352), (120, 346, 254, 272), (120, 143, 254, 303) })
        {
            for (int x = left; x <= right; x++)
            for (int y = top; y <= bottom; y++)
            {
                Assert.True(field.TrySampleGround(new Vector3(x, y, 19), 4, mask, out var sample));
                Assert.True(sample.IsWalkable);
                Assert.Equal(16f, sample.GroundHeight);
            }
        }

        int serial = DialogueDirector.Instance.OpenSerial;
        var initialEntities = arc.Entities.ToArray();
        arc.OnFrame = () => Assert.Equal(persistentFlags, ReadPersistentFlags());
        arc.OneFrame();
        Assert.Equal(new[] { (168, 0x3b), (175, 0x04), (306, 0xff) },
            arc.Trace.Where(step => step.Slot == B).Select(step => (step.Pc, step.Opcode)));
        Assert.False(Stop());
        Move(arc, PadState.Right, () => arc.Hero.PosX >= (333 << 16) || Stop(), rampBudget, "east down the west-room ramp");
        Assert.False(Stop());
        Assert.Equal((25, (333.28125d, 344d, 16d)), (arc.Frame, Position(arc.Hero)));
        Move(arc, PadState.Up, () => arc.Hero.PosY <= (264 << 16) || Stop(), northBudget, "north through column 13");
        Assert.False(Stop());
        Assert.Equal((75, (334.5d, 263.5625d, 16d)), (arc.Frame, Position(arc.Hero)));
        Move(arc, PadState.Left, () => arc.Hero.PosX <= (134 << 16) || Stop(), crossBudget, "west to the portal axis");
        Assert.False(Stop());
        Assert.Equal((158, (133.40625d, 262.75d, 16d)), (arc.Frame, Position(arc.Hero)));
        Move(arc, PadState.Down, () => arc.Hero.PosY >= (294 << 16) || Stop(), southBudget, "south to the portal mouth");
        Assert.False(Stop());
        Assert.Equal((178, (132.1875d, 294.4375d, 16d)), (arc.Frame, Position(arc.Hero)));
        Assert.Equal(0u, arc.Hero.CombinedVramFlagsAND & 0x8004u);

        // Let the footprint enter the portal floor without taking a full step into the far wall.
        arc.OneFrame();
        Assert.False(Stop());
        Assert.Equal(179, arc.Frame);
        Assert.Equal((132.1875d, 295.25d, 16d), Position(arc.Hero));
        Assert.Equal((5, 18, 1), (arc.Hero.TileX, arc.Hero.TileY, arc.Hero.TileZ));
        Assert.Equal(0x8000u, arc.Hero.CombinedVramFlagsAND & 0x8004u);
        Assert.Equal(portal.RequiredFacingDirection, (uint)arc.Hero.AnimationDirection);

        arc.HoldDirections(PadState.Down);
        arc.OneFrame();
        arc.ReleaseDirections();
        Assert.Equal(180, arc.Frame);
        Assert.Equal((132.1875d, 296d, 16d), Position(arc.Hero));
        Assert.True(warp.HasPendingArrival);
        Assert.True(warp.IsTransitionInProgress);
        Assert.Equal((357u, 732 << 16, 424 << 16, 0, 0x36u, 0u, 0), warp.ArrivalRecordForTests);
        var motion = controller.LastContact;
        Assert.False(motion.H1Curtailed);
        Assert.True(motion.H2Curtailed);
        Assert.Equal((1.21875f, 0.75f), (motion.RequestedH2Amount, motion.ActualH2Amount));
        Assert.Null(motion.H2Obstacle);
        Assert.Null(arc.Hero.XCollisionEntity);
        Assert.Equal(initialEntities, arc.Entities);
        Assert.DoesNotContain(arc.Trace, step => step is { Slot: B, ProgramStart: 52 });
        AssertMap358SceneInactive(arc, serial, localBTicks: 0);

        var arrival = warp.ArrivalRecordForTests;
        return new MeasuredDeparture(new ArcArrival(arrival.PosX, arrival.PosY, arrival.PosZ, arrival.AnimationId, arrival.DirectionId),
            ReadPersistentFlags());

        bool Stop() => PadMovementStopped(arc, controller);
    }

    private ArcRun StartMap358JessBypass(string name)
        => StartMap358From220(name, frameLimit: 200);

    private void ReachMap358InternalPortalRim(ArcRun arc)
    {
        const int alignBudget = 18, turnBudget = 14, skirtBudget = 12, southBudget = 76;
        const int crossBudget = 34, rampBudget = 54, portalBudget = 43;
        var warp = WarpDirector.Instance;
        int serial = DialogueDirector.Instance.OpenSerial;
        var controller = Assert.IsType<CharacterControllerComponent>(arc.Hero.Controller);
        ObserveMap358Arrival(arc);

        var actor = Assert.IsType<EntityScriptProxy>(arc.EntityByRecord(0));
        var actorFixture = Assert.Single(Assert.IsType<CollisionComponent>(actor.OwnerEntity.GetComponent<CollisionComponent>()).Fixtures);
        var heroFixture = Assert.Single(Assert.IsType<CollisionComponent>(arc.HeroEntity.GetComponent<CollisionComponent>()).Fixtures);
        var actorHalf = Assert.IsType<Box>(actorFixture.Shape).Size / 2f;
        var heroHalf = Assert.IsType<Box>(heroFixture.Shape).Size / 2f;
        double actorNorth = Position(actor).Y + actorFixture.LocalPosition.Y - actorHalf.Y;
        double actorEast = Position(actor).X + actorFixture.LocalPosition.X + actorHalf.X;
        const double turnY = 183.4375d, turnWithDriftY = 184.25d, clearX = 938d;
        Assert.True(turnY + heroFixture.LocalPosition.Y - heroHalf.Y >= 176d);
        Assert.True(actorNorth - (turnWithDriftY + heroFixture.LocalPosition.Y + heroHalf.Y) > controller.Settings.SkinWidth);
        Assert.True(clearX + heroFixture.LocalPosition.X - heroHalf.X - actorEast > controller.Settings.SkinWidth);
        AssertMap358Terrain(arc, (890, 935, 161, 176), (913, 935, 161, 192), (913, 952, 176, 192),
            (928, 952, 176, 303), (865, 952, 285, 302), (865, 887, 285, 377));

        Move(arc, PadState.Right, () => arc.Hero.PosX >= (923 << 16) || Stop(), alignBudget, "align with the southbound aisle");
        Assert.False(Stop());
        Move(arc, PadState.Down, () => arc.Hero.PosY >= (183 << 16) || Stop(), turnBudget, "reach row 11 before Jess");
        Assert.False(Stop());
        Assert.Equal(turnY, Position(arc.Hero).Y);
        Move(arc, PadState.Right, () => Position(arc.Hero).X >= clearX || Stop(), skirtBudget, "skirt Jess along row 11");
        Assert.False(Stop());
        Assert.Equal(turnWithDriftY, Position(arc.Hero).Y);
        Move(arc, PadState.Down, () => arc.Hero.PosY >= (292 << 16) || Stop(), southBudget, "south past Jess to row 18");
        Assert.False(Stop());
        Move(arc, PadState.Left, () => arc.Hero.PosX <= (878 << 16) || Stop(), crossBudget, "align with column 36");
        Assert.False(Stop());
        Move(arc, PadState.Down, () => arc.Hero.PosY >= (367 << 16) || Stop(), rampBudget, "south to the internal portal ramp");
        Assert.False(Stop());
        uint previousVramFlags = arc.Hero.CombinedVramFlagsAND, lastVramFlags = previousVramFlags;
        arc.OnFrame += () => (previousVramFlags, lastVramFlags) = (lastVramFlags, arc.Hero.CombinedVramFlagsAND);
        Move(arc, PadState.Right, () => arc.Hero.PosX >= (950 << 16) || Stop(), portalBudget, "east down the internal portal ramp");

        var motion = controller.LastContact;
        Assert.Equal(199, arc.Frame);
        Assert.Equal((949d, 367.875d, 0d), Position(arc.Hero));
        Assert.Equal((39, 22, 0), (arc.Hero.TileX, arc.Hero.TileY, arc.Hero.TileZ));
        Assert.Equal((2.4375f, 1.46875f), (motion.RequestedH1Amount, motion.ActualH1Amount));
        Assert.True(motion.H1Curtailed);
        Assert.False(motion.H2Curtailed);
        Assert.Null(motion.H1Obstacle);
        Assert.Null(arc.Hero.XCollisionEntity);
        Assert.Equal((912d, 200d, 32d), Position(actor));
        Assert.Equal((0u, 0x8004u), (previousVramFlags & 0x4u, lastVramFlags));
        Assert.False(warp.HasPendingArrival);
        Assert.False(warp.IsTransitionInProgress);
        AssertMap358SceneInactive(arc, serial, localBTicks: 159);

        bool Stop() => PadMovementStopped(arc, controller);
    }

    private MeasuredDeparture RunMap358InternalDeparture()
    {
        using var arc = StartMap358JessBypass("Inoa358-From220-InternalPortal");
        int serial = DialogueDirector.Instance.OpenSerial;
        ReachMap358InternalPortalRim(arc);
        // Move released Right without advancing a frame: holding it here is continuous pad input.
        arc.HoldDirections(PadState.Right);
        arc.OneFrame();
        arc.ReleaseDirections();
        Assert.Equal(200, arc.Frame);
        var warp = WarpDirector.Instance;
        var arrival = warp.ArrivalRecordForTests;
        Assert.Equal((949d, 367.875d, 0d), Position(arc.Hero));
        Assert.True(warp.HasPendingArrival);
        Assert.True(warp.IsTransitionInProgress);
        Assert.Equal((358u, 276 << 16, 344 << 16, 0, 0x36u, 0x18u, 0), arrival);
        AssertMap358SceneInactive(arc, serial, localBTicks: 159);
        return new MeasuredDeparture(new ArcArrival(arrival.PosX, arrival.PosY, arrival.PosZ, arrival.AnimationId, arrival.DirectionId),
            ReadPersistentFlags());
    }

    private ArcRun StartMap358From220(string name, int frameLimit)
        => CreateInoaArc(RunMap220EastDeparture(), name, "Inoa (night, inner, Kline Event)-358", frameLimit);

    private static void ObserveMap358Arrival(ArcRun arc)
    {
        const int localB = 52, globalB = 168;
        int[] persistentFlags = [0x0036, (int)Gate, 0x0039, 0x003a, 0x003b];
        Assert.Equal((900d, 168d, 32d), Position(arc.Hero));
        Assert.Equal((37, 10, 2), (arc.Hero.TileX, arc.Hero.TileY, arc.Hero.TileZ));
        Assert.Equal((0u, 0u), (arc.Hero.TargetAnimationId, arc.Hero.TargetDirection));
        Assert.Equal(persistentFlags, ReadPersistentFlags());
        Assert.False(HasFlag(0x8003));

        var export = DialogueTestAssets.FindExportRoot();
        var (document, _) = DialogueTestAssets.LoadExportedMap(export, 358);
        Assert.Equal(new[] { localB, globalB }, document.EventCodesBTable[1..3]);
        Assert.Equal(new[] { 0x11, 0x36, 0x38, 0 }, document.Codes[localB..(localB + 4)]);
        Assert.Equal(new[] { 0x3b, 39, 40, 8, 10, 0, 3 }, document.Codes[globalB..(globalB + 7)]);
        var portals = ((IScriptHost)arc.Proxy).Portals;
        var exit = Assert.Single(portals, portal => portal.Index == 0);
        Assert.Equal((5, 18, 5, 18), (exit.X1, exit.Y1, exit.X2, exit.Y2));
        Assert.Equal((357, 30, 26, 0), (exit.DestMapId, exit.DestTileX, exit.DestTileY, exit.ZLevel));
        var intermediate = Assert.Single(portals, portal => portal.Index == 2);
        Assert.Equal((39, 22, 39, 23), (intermediate.X1, intermediate.Y1, intermediate.X2, intermediate.Y2));
        Assert.Equal((358, 11, 21, 0, 0xf007),
            (intermediate.DestMapId, intermediate.DestTileX, intermediate.DestTileY, intermediate.ZLevel, intermediate.Flags));

        var controller = Assert.IsType<CharacterControllerComponent>(arc.Hero.Controller);
        Assert.False(WarpDirector.Instance.HasPendingArrival);
        arc.OnFrame = () => Assert.Equal(persistentFlags, ReadPersistentFlags());
        arc.OneFrame();
        Assert.Equal(new[] { (localB, 0x11), (53, 0x36), (globalB, 0x3b), (175, 0x04), (306, 0xff) },
            arc.Trace.Where(step => step is { Frame: 0, Slot: B }).Select(step => (step.Pc, step.Opcode)));
        Assert.False(PadMovementStopped(arc, controller));
    }

    private static void AssertMap358Terrain(ArcRun arc, params (int Left, int Right, int Top, int Bottom)[] envelopes)
    {
        var field = arc.Proxy.CollisionField;
        Assert.NotNull(field);
        uint mask = Assert.IsType<CharacterControllerComponent>(arc.Hero.Controller).Settings.WalkabilityMask;
        foreach (var (left, right, top, bottom) in envelopes)
        {
            for (int x = left; x <= right; x++)
            for (int y = top; y <= bottom; y++)
            {
                Assert.True(field.TrySampleGround(new Vector3(x, y, 35), 4, mask, out var sample));
                Assert.True(sample.IsWalkable);
                Assert.Equal(32f, sample.GroundHeight);
            }
        }

        for (int y = 360; y <= 377; y++)
        {
            float previousHeight = 32f;
            for (int x = 865; x <= 959; x++)
            {
                Assert.True(field.TrySampleGround(new Vector3(x, y, 32), 32, mask, out var sample));
                Assert.True(sample.IsWalkable);
                Assert.InRange(previousHeight - sample.GroundHeight, 0f, 1f);
                previousHeight = sample.GroundHeight;
            }
            Assert.Equal(0f, previousHeight);
        }
        foreach (int row in new[] { 22, 23 })
        {
            Assert.True(field.TryReadBinaryCell(40, row, out int height, out int walkability));
            Assert.Equal(6, height);
            Assert.NotEqual(0u, (uint)walkability & mask);
        }
    }

    private static void AssertMap358SceneInactive(ArcRun arc, int dialogueSerial, int localBTicks)
    {
        const int localB = 52, globalB = 168;
        Assert.False(ArcRun.State.IsWarpDisabled);
        Assert.Equal(0u, ArcRun.State.PlayerControlFlags);
        Assert.False(DialogueDirector.Instance.IsOpen);
        Assert.Equal(dialogueSerial, DialogueDirector.Instance.OpenSerial);
        Assert.Null(ArcRun.State.InteractLatchEntity);
        Assert.False(HasFlag(0x8003));
        Assert.Null(arc.EntityByRecord(1));
        Assert.Null(arc.EntityByRecord(2));
        Assert.Equal(Enumerable.Range(0, localBTicks).Select(tick => (tick, 53, 0x36)),
            arc.Trace.Where(step => step is { Slot: B, ProgramStart: localB, Pc: not 52 })
                .Select(step => (step.Frame, step.Pc, step.Opcode)));
        Assert.Equal(Enumerable.Range(0, arc.Frame).Select(tick => (tick, 306, 0xff)),
            arc.Trace.Where(step => step is { Slot: B, ProgramStart: globalB, Pc: not (168 or 175) })
                .Select(step => (step.Frame, step.Pc, step.Opcode)));
        Assert.DoesNotContain(arc.Trace, step => step.Slot is C or F || step.Opcode == 0x2d);
        Assert.Empty(arc.SkippedOrExceeded);
    }

    private MeasuredDeparture RunMap220EastDeparture()
    {
        const int toCrossAisle = 68, crossAisle = 26, toDoorway = 85, toActor = 18, relayBudget = 110;
        int[] arrivalFlags = [0x0036, (int)Gate];
        int[] departureFlags = [.. arrivalFlags, 0x0039, 0x003a, 0x003b];
        using var arc = CreateInoaArc(RunMap220InternalDeparture(), "Inoa220-FromInternalPortal", "Inoa (inner)-220",
            1 + toCrossAisle + crossAisle + toDoorway + toActor + relayBudget);
        Assert.Equal((876d, 376d, 32d), Position(arc.Hero));
        Assert.Equal((36, 23), arc.HeroTileAtLoad);
        Assert.Equal(0x08u, arc.Hero.TargetDirection);
        Assert.Equal(arrivalFlags, ReadPersistentFlags());
        Assert.False(HasFlag(0x8003));
        Assert.Null(arc.EntityByRecord(3));
        Assert.Null(ArcRun.State.InteractLatchEntity);

        var warp = WarpDirector.Instance;
        var director = DialogueDirector.Instance;
        var controller = Assert.IsType<CharacterControllerComponent>(arc.Hero.Controller);
        var field = arc.Proxy.CollisionField;
        Assert.NotNull(field);
        Assert.False(warp.HasPendingArrival);
        int dialogueSerial = director.OpenSerial;
        arc.OnFrame = () =>
        {
            Assert.True(HasFlag(0x0036) && HasFlag(Gate));
            Assert.False(HasFlag(0x0038));
            Assert.False(ArcRun.State.IsWarpDisabled);
        };
        List<int> writes = [];
        arc.OnInstruction = step =>
        {
            switch (step)
            {
                case { Slot: B, ProgramStart: 72, Pc: 76, Opcode: 0x2d }:
                    var born = Assert.IsType<EntityScriptProxy>(arc.EntityByRecord(3));
                    Assert.True(born.JoinsBirthTick);
                    Assert.Equal(132, born.ProgramIndexes[F]);
                    Assert.Equal(0u, born.Flags & EntityFlags.InteractRequiresButton);
                    break;
                case { Slot: F, ProgramStart: 252, Pc: 252, Opcode: 0x64 }:
                    var actor = Assert.IsType<EntityScriptProxy>(arc.EntityByRecord(3));
                    Assert.Same(actor, arc.Hero.XCollisionEntity);
                    Assert.Equal(F, actor.EventTrigger);
                    Assert.Equal((960d, 192d, 32d), Position(actor));
                    Assert.Equal((937d, 151.75d, 32d), Position(arc.Hero));
                    Assert.False(HasFlag(0x8003));
                    break;
                case { Slot: B, ProgramStart: 72, Pc: 96 or 99 or 102, Opcode: 0x05 }:
                    writes.Add(step.Pc);
                    Assert.Equal(departureFlags.Take(arrivalFlags.Length + writes.Count), ReadPersistentFlags());
                    Assert.True(HasFlag(0x8003));
                    break;
            }
        };
        arc.OneFrame();
        Assert.Equal((876d, 376d, 32d), Position(arc.Hero));
        Assert.Equal(new[] { (72, 0x11), (73, 0x36), (76, 0x2d), (78, 0x36) },
            arc.Trace.Where(step => step is { Frame: 0, Slot: B, ProgramStart: 72 }).Select(step => (step.Pc, step.Opcode)));
        var newborn = Assert.IsType<EntityScriptProxy>(arc.EntityByRecord(3));
        Assert.Equal((960d, 152d, 32d), Position(newborn));
        Assert.False(HasFlag(0x8003));
        Assert.False(Stop());

        foreach (var (left, right, top, bottom) in new[] { (866, 887, 271, 384), (866, 935, 270, 288),
                     (911, 935, 145, 288), (911, 950, 144, 159) })
        {
            for (int x = left; x <= right; x++)
            for (int y = top; y <= bottom; y++)
            {
                Assert.True(field.TrySampleGround(new Vector3(x, y, 35), 4, controller.Settings.WalkabilityMask, out var sample));
                Assert.True(sample.IsWalkable);
                Assert.Equal(32f, sample.GroundHeight);
            }
        }

        Move(arc, PadState.Up, () => arc.Hero.PosY <= (280 << 16) || Stop(), toCrossAisle, "north to the east-room cross aisle");
        Assert.False(Stop());
        Move(arc, PadState.Right, () => arc.Hero.PosX >= (921 << 16) || Stop(), crossAisle, "align with column 38");
        Assert.False(Stop());
        Move(arc, PadState.Up, () => arc.Hero.PosY <= (153 << 16) || Stop(), toDoorway, "north to the east-room doorway");
        Assert.False(Stop());
        Move(arc, PadState.Right, () => arc.Hero.PosX >= (945 << 16) || Stop(), toActor, "east toward record 3");
        Assert.Equal(165, arc.Frame);
        Assert.Equal((937d, 151.75d, 32d), Position(arc.Hero));
        Assert.Same(newborn, arc.Hero.XCollisionEntity);
        Assert.True(controller.LastContact.H1Curtailed);
        Assert.False(HasFlag(0x8003));
        Assert.False(warp.HasPendingArrival);
        Assert.Equal(arrivalFlags, ReadPersistentFlags());

        int contactFrame = arc.Frame;
        arc.OneFrame();
        Assert.Null(ArcRun.State.InteractLatchEntity);
        Assert.True(HasFlag(0x8003));
        Assert.Equal(Control.ControlLocked, ArcRun.State.PlayerControlFlags);
        Assert.Equal(new[] { (B, 78, 0x36), (F, 252, 0x64), (F, 260, 0x10), (F, 261, 0x05), (F, 264, 0xff) },
            arc.Trace.Where(step => step.Frame == contactFrame && (step is { Slot: B, ProgramStart: 72 } || step.Slot == F))
                .Select(step => (step.Slot, step.Pc, step.Opcode)));
        int end = contactFrame + relayBudget;
        while (arc.Frame < end && !warp.HasPendingArrival)
        {
            arc.OneFrame();
            Assert.False(controller.LastContact.H1Curtailed || controller.LastContact.H2Curtailed,
                $"East relay hero curtailed at {arc.Frame}: {Position(arc.Hero)}.");
            Assert.False(director.IsOpen);
        }
        Assert.Contains(arc.Trace, step => step is { Slot: B, ProgramStart: 72, Pc: 81, Opcode: 0x1a } && step.Frame == contactFrame + 1);
        Assert.Equal(new[] { 96, 99, 102 }, writes);
        Assert.True(warp.HasPendingArrival, arc.StuckMessage("east relay requests 358"));
        Assert.Equal(237, arc.Frame);
        Assert.Contains(arc.Trace, step => step is { Frame: 236, Slot: B, ProgramStart: 72, Pc: 105, Opcode: 0x53 });
        Assert.Equal((956.5d, 151.75d, 32d), Position(arc.Hero));
        var arrival = warp.ArrivalRecordForTests;
        Assert.Equal((358u, 900 << 16, 168 << 16, 32 << 16, 0u, 0u, 0), arrival);
        Assert.Equal(departureFlags, ReadPersistentFlags());
        Assert.True(HasFlag(0x8003));
        Assert.Equal(dialogueSerial, director.OpenSerial);
        Assert.DoesNotContain(arc.Trace, step => step.Slot == F && step.ProgramStart != 252);
        Assert.Empty(arc.SkippedOrExceeded);
        return new MeasuredDeparture(new ArcArrival(arrival.PosX, arrival.PosY, arrival.PosZ, arrival.AnimationId, arrival.DirectionId),
            ReadPersistentFlags());

        bool Stop() => PadMovementStopped(arc, controller);
    }

    private MeasuredDeparture RunMap220InternalDeparture()
    {
        const int alignBudget = 20, southBudget = 106, portalBudget = 52;
        using var arc = StartMap220("Inoa220-From219-InternalPortal", Map220WestRoomBudget + alignBudget + southBudget + portalBudget);
        FinishMap220WestRoom(arc);

        var portal = Assert.Single(((IScriptHost)arc.Proxy).Portals, portal => portal.Index == 2);
        Assert.Equal((10, 21, 10, 22), (portal.X1, portal.Y1, portal.X2, portal.Y2));
        Assert.Equal((220, 36, 22, 0, 0xa007), (portal.DestMapId, portal.DestTileX, portal.DestTileY, portal.ZLevel, portal.Flags));
        var field = arc.Proxy.CollisionField;
        Assert.NotNull(field);
        var controller = Assert.IsType<CharacterControllerComponent>(arc.Hero.Controller);
        uint mask = controller.Settings.WalkabilityMask;
        Assert.Equal(3f, controller.Settings.StepHeight);
        for (int y = 6; y <= 29; y++)
        {
            Assert.True(field.TryReadBinaryCell(17, y, out _, out int walkability));
            Assert.NotEqual(0u, (uint)walkability & mask);
        }

        foreach (var (left, right, top, bottom) in new[] { (321, 365, 186, 203), (319, 347, 186, 362) })
        {
            for (int x = left; x <= right; x++)
            for (int y = top; y <= bottom; y++)
            {
                Assert.True(field.TrySampleGround(new Vector3(x, y, 19), 4, mask, out var sample));
                Assert.True(sample.IsWalkable);
                Assert.Equal(16f, sample.GroundHeight);
            }
        }

        for (int y = 344; y <= 362; y++)
        {
            float previousHeight = 16f;
            for (int x = 347; x >= 240; x--)
            {
                Assert.True(field.TrySampleGround(new Vector3(x, y, 48), 32, mask, out var sample));
                Assert.True(sample.IsWalkable);
                Assert.InRange(sample.GroundHeight - previousHeight, 0f, 1f);
                previousHeight = sample.GroundHeight;
            }
            Assert.Equal(48f, previousHeight);
        }

        arc.OnFrame = () => Assert.True(HasFlag(0x0036) && HasFlag(Gate));
        Move(arc, PadState.Left, () => arc.Hero.PosX <= (334 << 16) || Stop(), alignBudget, "align with the south aisle");
        Assert.False(Stop());
        Move(arc, PadState.Down, () => arc.Hero.PosY >= (351 << 16) || Stop(), southBudget, "south to the portal stairs");
        Assert.False(Stop());
        Move(arc, PadState.Left, () => arc.Hero.PosX <= (249 << 16) || Stop(), portalBudget, "west up the portal stairs");

        var warp = WarpDirector.Instance;
        var motion = controller.LastContact;
        Assert.True(warp.HasPendingArrival);
        Assert.True(warp.IsTransitionInProgress);
        Assert.Equal(947, arc.Frame);
        Assert.Equal((250.21875d, 353.28125d, 48d), Position(arc.Hero));
        Assert.Equal((10, 22), (arc.Hero.TileX, arc.Hero.TileY));
        Assert.Equal((2, 0x08u, 0x8004u), (arc.Hero.AnimationDirection, arc.Hero.TargetDirection, arc.Hero.CombinedVramFlagsAND));
        Assert.Equal((-2.4375f, -2.4375f), (motion.RequestedH1Amount, motion.ActualH1Amount));
        Assert.False(motion.H1Curtailed || motion.H2Curtailed);
        Assert.Null(arc.Hero.XCollisionEntity);
        var arrival = warp.ArrivalRecordForTests;
        Assert.Equal((220u, 876 << 16, 376 << 16, 0, 0x36u, 0x08u, 0), arrival);
        Assert.Equal(0u, ArcRun.State.PlayerControlFlags);
        Assert.False(ArcRun.State.IsWarpDisabled);
        Assert.False(DialogueDirector.Instance.IsOpen);
        Assert.Null(ArcRun.State.InteractLatchEntity);
        Assert.Equal(new[] { 0x0036, (int)Gate }, ReadPersistentFlags());
        Assert.False(HasFlag(0x8003));
        Assert.Null(arc.EntityByRecord(3));
        Assert.DoesNotContain(arc.Trace, step => step is { Slot: B, ProgramStart: 72 or 116 } || step.Slot == F);
        Assert.Empty(arc.SkippedOrExceeded);
        return new MeasuredDeparture(new ArcArrival(arrival.PosX, arrival.PosY, arrival.PosZ, arrival.AnimationId, arrival.DirectionId),
            ReadPersistentFlags());

        bool Stop() => PadMovementStopped(arc, controller);
    }

    private void FinishMap220WestRoom(ArcRun arc)
    {
        AssertMap220Arrival(arc);
        var field = arc.Proxy.CollisionField;
        Assert.NotNull(field);
        var controller = Assert.IsType<CharacterControllerComponent>(arc.Hero.Controller);
        foreach (var (left, right, top, bottom) in new[] { (122, 143, 253, 303),
                     (122, 367, 253, 271), (341, 368, 186, 283) })
        {
            for (int x = left; x <= right; x++)
            for (int y = top; y <= bottom; y++)
            {
                Assert.True(field.TrySampleGround(new Vector3(x, y, 19), 4, controller.Settings.WalkabilityMask, out var sample));
                Assert.True(sample.IsWalkable);
                Assert.Equal(16f, sample.GroundHeight);
            }
        }

        ReachMap220WestRoomLock(arc, approachX: 352, eastBudget: 105);
        Assert.Equal(121, arc.Frame);
        Assert.Equal((353.8125d, 274.875d, 16d), Position(arc.Hero));
        var actor = Assert.IsType<EntityScriptProxy>(arc.EntityByRecord(0));
        var actorController = Assert.IsType<CharacterControllerComponent>(actor.Controller);
        var director = DialogueDirector.Instance;
        var warp = WarpDirector.Instance;
        int serial = director.OpenSerial;
        (double X, double Y, double Z)? southStart = null;
        bool wroteWestFlag = false;
        arc.OnInstruction = step =>
        {
            switch (step)
            {
                case { Slot: B, ProgramStart: 32, Pc: 56 }:
                    Assert.Equal((353.8125d, 194.84375d, 16d), Position(arc.Hero));
                    Assert.Equal(0, arc.Hero.ForceAdjusted);
                    break;
                case { Slot: C, ProgramStart: 152, Pc: 177 } when southStart is null:
                    southStart = Position(actor);
                    Assert.Equal((326.25d, 136d, 16d), southStart.Value);
                    Assert.True(HasFlag(0x8000));
                    break;
                case { Slot: C, ProgramStart: 152, Pc: 181 }:
                    Assert.NotNull(southStart);
                    Assert.Equal(48.5d, Position(actor).Y - southStart.Value.Y);
                    Assert.Null(actor.XCollisionEntity);
                    break;
                case { Slot: C, ProgramStart: 152, Pc: 185, Opcode: 0x0d }:
                    Assert.True(director.IsOpen);
                    Assert.Equal(serial + 1, director.OpenSerial);
                    Assert.False(HasFlag(0x0036));
                    break;
                case { Slot: C, ProgramStart: 152, Pc: 213, Opcode: 0x05 }:
                    Assert.False(director.IsOpen);
                    Assert.False(HasFlag(0x8000));
                    Assert.True(HasFlag(0x0036));
                    Assert.Equal(Control.ControlLocked, ArcRun.State.PlayerControlFlags);
                    wroteWestFlag = true;
                    break;
            }
        };
        while (arc.Frame < Map220WestRoomBudget && !arc.Has(B, 67, 0x11))
        {
            arc.OneFrameWithTheDialogueButton();
            Assert.False(actorController.LastContact.H1Curtailed || actorController.LastContact.H2Curtailed,
                $"West relay actor curtailed at {arc.Frame}: {Position(actor)}, contact {actor.XCollisionEntity?.EntityRefId}.");
            Assert.False(ArcRun.State.IsWarpDisabled);
            Assert.False(warp.HasPendingArrival);
        }
        arc.LetGoOfTheDialogueButton();
        arc.OnInstruction = null;
        Assert.True(arc.Has(B, 67, 0x11), arc.StuckMessage("west relay returns control"));
        Assert.True(wroteWestFlag);
        Assert.Equal(0u, ArcRun.State.PlayerControlFlags);
        Assert.Equal((353.8125d, 194.03125d, 16d), Position(arc.Hero));
        Assert.Equal(new[] { 0x0036, (int)Gate }, ReadPersistentFlags());
        Assert.False(HasFlag(0x8003));
        Assert.Null(arc.EntityByRecord(3));
        Assert.DoesNotContain(arc.Trace, step => step is { Slot: B, ProgramStart: 72 or 116 } || step.Slot == F);
        Assert.Empty(arc.SkippedOrExceeded);
        foreach (var (slot, pc) in new[] { (B, 53), (B, 56), (C, 177), (C, 181), (C, 185), (C, 189), (C, 213), (B, 67) })
        {
            var step = arc.Trace.First(step => step.Slot == slot && step.Pc == pc);
            output.WriteLine($"West relay slot {slot} @{pc}: tick {step.Frame}.");
        }
    }

    private ArcRun StartMap220(string name, int frameLimit)
        => CreateInoaArc(RunMap219Departure(), name, "Inoa (inner)-220", frameLimit);

    private static ArcRun CreateInoaArc(MeasuredDeparture departure, string name, string worldName, int frameLimit)
        => new(new ArcSpec(name, "Inoa", worldName, departure.PersistentFlags,
            0, 0, 0, frameLimit, RealController: true, Prefabs: true, Arrival: departure.Arrival),
            beforeInitialize: world =>
                world.Game!.AssetContentManager.RegisterAssetLoader(typeof(TileSetData), new AssetLoader<TileSetData>()),
            exportRoot: DialogueTestAssets.FindExportRoot());

    private static void AssertMap220Arrival(ArcRun arc)
    {
        arc.ConfigureImmediateDialogueDispatch(native: false);
        Assert.Equal((132d, 296d, 16d), Position(arc.Hero));
        Assert.Equal((5, 18), arc.HeroTileAtLoad);
        Assert.Equal(0x10u, arc.Hero.TargetDirection);
        Assert.Equal(new[] { (int)Gate }, ReadPersistentFlags());
        Assert.Null(arc.EntityByRecord(3));
        Assert.False(HasFlag(0x8003));
        arc.OnFrame = () => Assert.True(HasFlag(Gate));
    }

    private void ReachMap220WestRoomLock(ArcRun arc, int approachX, int eastBudget)
    {
        var controller = Assert.IsType<CharacterControllerComponent>(arc.Hero.Controller);
        Move(arc, PadState.Up, () => arc.Hero.PosY <= (264 << 16) || Stop(), 30, "north into west room");
        Assert.False(Stop());
        Move(arc, PadState.Right, () => arc.Hero.PosX >= (approachX << 16) || Stop(), eastBudget, "east toward the inner aisle");
        Assert.False(Stop());
        Move(arc, PadState.Down, () => arc.Hero.PosY >= (320 << 16) || Stop(), 40, "south into the west room scene");
        Assert.False(WarpDirector.Instance.HasPendingArrival);
        Assert.True(arc.Has(B, 45, 0x10));
        Assert.Equal(Control.ControlLocked, ArcRun.State.PlayerControlFlags);

        bool Stop() => PadMovementStopped(arc, controller);
    }

    private MeasuredDeparture RunMap219Departure()
    {
        using var arc = StartMap219(Map219DetourBudget + 12 + 48 + 48 + 22);
        ReachMap219SouthRoadObstacle(arc);

        var field = arc.Proxy.CollisionField;
        Assert.NotNull(field);
        var controller = Assert.IsType<CharacterControllerComponent>(arc.Hero.Controller);
        uint mask = controller.Settings.WalkabilityMask;
        Assert.Equal(3f, controller.Settings.StepHeight);
        foreach (var (left, right, top, bottom) in new[] { (640, 671, 370, 385), (640, 666, 370, 449),
                     (640, 743, 430, 449), (719, 743, 416, 449) })
        {
            for (int x = left; x <= right; x++)
            for (int y = top; y <= bottom; y++)
            {
                Assert.True(field.TrySampleGround(new Vector3(x, y, 163), 4, mask, out var sample));
                Assert.True(sample.IsWalkable);
                Assert.Equal(160f, sample.GroundHeight);
            }
        }

        var warp = WarpDirector.Instance;
        MoveBeforePortal(PadState.Left, () => arc.Hero.PosX <= (655 << 16), 12, "west away from the shoulder");
        MoveBeforePortal(PadState.Down, () => arc.Hero.PosY >= (439 << 16), 48, "south past the shoulder");
        MoveBeforePortal(PadState.Right, () => arc.Hero.PosX >= (729 << 16), 48, "east toward the portal axis");

        MoveBeforePortal(PadState.Up, () => arc.Hero.PosY <= (425 << 16), 20, "north to the portal mouth");
        Assert.Equal((730.46875d, 424.1171875d, 160d), Position(arc.Hero));
        // Brake before the one-pixel-deep window where all four logical corners are on the portal.
        arc.OneFrame();
        Assert.False(PadMovementStopped(arc, controller));
        Assert.Equal((730.46875d, 423.3046875d, 160d), Position(arc.Hero));
        Assert.Equal(0x8000u, arc.Hero.CombinedVramFlagsAND);
        arc.Press(PadState.Up);

        Assert.True(warp.HasPendingArrival);
        Assert.Equal(348, arc.Frame);
        Assert.Equal((730.46875d, 423d, 160d), Position(arc.Hero));
        Assert.Equal((30, 26), (arc.Hero.TileX, arc.Hero.TileY));
        Assert.Equal((1, 0x10u), (arc.Hero.AnimationDirection, arc.Hero.TargetDirection));
        Assert.Equal(0x8000u, arc.Hero.CombinedVramFlagsAND);
        var arrival = warp.ArrivalRecordForTests;
        Assert.Equal((220u, 132 << 16, 296 << 16, 0, 0x36u, 0x10u, 0), arrival);
        Assert.False(ArcRun.State.IsWarpDisabled);
        Assert.Equal(0u, ArcRun.State.PlayerControlFlags);
        Assert.Null(arc.Hero.XCollisionEntity);
        Assert.Null(ArcRun.State.InteractLatchEntity);
        Assert.False(controller.LastContact.H1Curtailed);
        Assert.True(controller.LastContact.H2Curtailed);
        Assert.Equal((-1.21875f, -0.3046875f),
            (controller.LastContact.RequestedH2Amount, controller.LastContact.ActualH2Amount));
        AssertMap219Trace(arc);
        return new MeasuredDeparture(new ArcArrival(arrival.PosX, arrival.PosY, arrival.PosZ, arrival.AnimationId, arrival.DirectionId),
            ReadPersistentFlags());

        void MoveBeforePortal(uint pad, System.Func<bool> target, int budget, string phase)
        {
            int begin = arc.Frame;
            Move(arc, pad, () => target() || (arc.Frame > begin && PadMovementStopped(arc, controller)), budget, phase);
            Assert.False(PadMovementStopped(arc, controller));
        }
    }

    private void ReachMap219SouthRoadObstacle(ArcRun arc)
    {
        const int southBudget = 14, eastBudget = 170;
        ReachMap219Obstacle(arc);
        var field = arc.Proxy.CollisionField;
        Assert.NotNull(field);
        Assert.True(field.TryReadBinaryCell(13, 23, out int height, out int walkability));
        Assert.Equal((10, 0), (height, walkability));

        var controller = Assert.IsType<CharacterControllerComponent>(arc.Hero.Controller);
        int start = arc.Frame;
        arc.HoldDirections(PadState.Down);
        do
        {
            arc.OneFrame();
        }
        while (arc.Frame - start < southBudget && arc.Hero.PosY < (376 << 16) && !PadMovementStopped(arc, controller));
        arc.ReleaseDirections();
        ReportMotion("South");
        Assert.False(PadMovementStopped(arc, controller));
        Assert.Equal(121, arc.Frame);
        Assert.Equal((326.1484375d, 377.015625d, 175.5d), Position(arc.Hero));
        Assert.Equal((13, 23), (arc.Hero.TileX, arc.Hero.TileY));

        for (int x = 14; x <= 29; x++)
        {
            Assert.True(field.TryReadBinaryCell(x, 23, out int eastHeight, out int eastWalkability));
            Assert.Equal((x == 29 ? 15 : 10, 0), (eastHeight, eastWalkability));
        }

        Assert.True(field.TryReadBinaryCell(28, 24, out int shoulderHeight, out int shoulderWalkability));
        Assert.Equal((14, 0), (shoulderHeight, shoulderWalkability));
        Move(arc, PadState.Right, () => arc.Hero.PosX >= (696 << 16) || PadMovementStopped(arc, controller), eastBudget, "east down row 23");
        ReportMotion("East");
        Assert.Equal(260, arc.Frame);
        Assert.Equal((661d, 377.8046875d, 160d), Position(arc.Hero));
        Assert.Equal((27, 23), (arc.Hero.TileX, arc.Hero.TileY));
        var obstacle = controller.LastContact;
        Assert.True(obstacle.H1Curtailed);
        Assert.False(obstacle.H2Curtailed);
        Assert.Equal((2.4375f, 0.6796875f), (obstacle.RequestedH1Amount, obstacle.ActualH1Amount));
        Assert.Null(obstacle.H1Obstacle);
        Assert.Null(arc.Hero.XCollisionEntity);
        Assert.Null(ArcRun.State.InteractLatchEntity);
        Assert.False(ArcRun.State.IsWarpDisabled);
        Assert.False(DialogueDirector.Instance.IsOpen);
        Assert.Equal(0u, ArcRun.State.PlayerControlFlags);
        Assert.False(WarpDirector.Instance.HasPendingArrival);
        Assert.Equal(new[] { (28, 49), (28, 68), (128, 215), (128, 223) },
            arc.Trace.Where(step => step.Frame >= start && step.Slot == B && step.Pc is 49 or 68 or 215 or 223)
                .Select(step => (step.ProgramStart, step.Pc)).Distinct().Order());

        void ReportMotion(string segment)
        {
            var motion = controller.LastContact;
            output.WriteLine($"{segment} at {arc.Frame}: {Position(arc.Hero)}, tile ({arc.Hero.TileX},{arc.Hero.TileY}), "
                + $"requested ({motion.RequestedH1Amount},{motion.RequestedH2Amount}), actual ({motion.ActualH1Amount},{motion.ActualH2Amount}), "
                + $"curtailed ({motion.H1Curtailed},{motion.H2Curtailed}), contact {arc.Hero.XCollisionEntity?.EntityRefId}, "
                + $"control 0x{ArcRun.State.PlayerControlFlags:X}, pending warp {WarpDirector.Instance.HasPendingArrival}.");
        }
    }

    private ArcRun StartMap219(int frameLimit = 140)
    {
        var departure = RunMap221Departure();
        return new ArcRun(new ArcSpec("Inoa219-From221", "Inoa", "Inoa-219", departure.PersistentFlags,
            0, 0, 0, frameLimit, RealController: true, Prefabs: true, Arrival: departure.Arrival),
            beforeInitialize: world =>
                world.Game!.AssetContentManager.RegisterAssetLoader(typeof(TileSetData), new AssetLoader<TileSetData>()),
            exportRoot: DialogueTestAssets.FindExportRoot());
    }

    private void ReachMap219Obstacle(ArcRun arc)
    {
        var warp = WarpDirector.Instance;
        var controller = Assert.IsType<CharacterControllerComponent>(arc.Hero.Controller);
        var portal = Assert.Single(((IScriptHost)arc.Proxy).Portals, portal => portal.Index == 0);
        Assert.Equal((30, 26, 30, 26), (portal.X1, portal.Y1, portal.X2, portal.Y2));
        Assert.Equal((220, 5, 18, 0, 1u, 1), (portal.DestMapId, portal.DestTileX, portal.DestTileY,
            portal.ZLevel, portal.RequiredFacingDirection, portal.ArrivalDirectionIndex));
        Assert.Equal((60d, 360d, 208d), Position(arc.Hero));
        Assert.Equal((2, 22), arc.HeroTileAtLoad);
        Assert.Equal(0u, arc.Hero.TargetDirection);
        Assert.False(warp.HasPendingArrival);
        Assert.Equal(new[] { (int)Gate }, ReadPersistentFlags());
        Assert.False(HasFlag(Scene));

        var field = arc.Proxy.CollisionField;
        Assert.NotNull(field);
        foreach (var (x, height) in new[] { (11, 13), (12, 11), (13, 11), (14, 11) })
        {
            Assert.True(field.TryReadBinaryCell(x, 22, out int actualHeight, out int walkability));
            Assert.Equal((height, 0), (actualHeight, walkability));
        }

        arc.OnFrame = () => Assert.True(HasFlag(Gate));
        Move(arc, PadState.Right, () => PadMovementStopped(arc, controller), 140, "east down row 22");
        Assert.Equal(110, arc.Frame);
        Assert.Equal((325d, 360d, 175d), Position(arc.Hero));
        Assert.Equal((13, 22), (arc.Hero.TileX, arc.Hero.TileY));
        var obstacle = controller.LastContact;
        Assert.True(obstacle.H1Curtailed);
        Assert.False(obstacle.H2Curtailed);
        Assert.Equal((2.296875f, 1.8671875f), (obstacle.RequestedH1Amount, obstacle.ActualH1Amount));
        Assert.Null(obstacle.H1Obstacle);
        Assert.Null(arc.Hero.XCollisionEntity);
        Assert.Null(ArcRun.State.InteractLatchEntity);
        Assert.False(ArcRun.State.IsWarpDisabled);
        Assert.False(DialogueDirector.Instance.IsOpen);
        Assert.Equal(0u, ArcRun.State.PlayerControlFlags);
        Assert.False(warp.HasPendingArrival);
    }

    private static bool PadMovementStopped(ArcRun arc, CharacterControllerComponent controller)
        => arc.Hero.XCollisionEntity is not null || controller.LastContact.H1Curtailed || controller.LastContact.H2Curtailed
            || ArcRun.State.PlayerControlFlags != 0 || ArcRun.State.IsWarpDisabled || DialogueDirector.Instance.IsOpen
            || WarpDirector.Instance.HasPendingArrival;

    private void AssertMap219Trace(ArcRun arc)
    {
        Assert.Equal(new[] { (int)Gate }, ReadPersistentFlags());
        Assert.Equal(new[] { 28, 128, 240, 340 },
            arc.Trace.Where(step => step.Slot == B).Select(step => step.ProgramStart).Distinct().Order());
        Assert.DoesNotContain(arc.Trace, step => step.Opcode is 0x38 or 0x52 or 0x53 or 0x9b or 0x9c);
        Assert.Empty(arc.SkippedOrExceeded);
        foreach (var root in arc.Trace.Where(step => step.Slot == B).GroupBy(step => step.ProgramStart))
        {
            output.WriteLine($"B @{root.Key}: "
                + string.Join("; ", root.Select(step => $"{step.Opcode:X2}@{step.Pc}").Distinct()));
        }
    }

    private MeasuredDeparture RunMap221Departure()
    {
        using var arc = StartArc("Inoa221-GateExit");
        var portal = Assert.Single(((IScriptHost)arc.Proxy).Portals, portal => portal.Index == 1);
        Assert.Equal((38, 25, 38, 25), (portal.X1, portal.Y1, portal.X2, portal.Y2));
        Assert.Equal((219, 2, 22, 0, 0u, 0), (portal.DestMapId, portal.DestTileX, portal.DestTileY,
            portal.ZLevel, portal.RequiredFacingDirection, portal.ArrivalDirectionIndex));

        PlayRefusal(arc);
        Assert.False(ArcRun.State.IsWarpDisabled);
        var director = WarpDirector.Instance;
        var controller = Assert.IsType<CharacterControllerComponent>(arc.Hero.Controller);
        bool obstructed = false;
        arc.OnFrame = () =>
        {
            Assert.True(HasFlag(Gate));
            if (director.HasPendingArrival)
            {
                return;
            }

            var contact = controller.LastContact;
            obstructed = arc.Hero.XCollisionEntity is not null || contact.H1Curtailed || contact.H2Curtailed;
            Assert.Equal(0u, ArcRun.State.PlayerControlFlags);
        };

        Move(arc, PadState.Down, () => Position(arc.Hero).Y >= 328 || obstructed || director.HasPendingArrival, 30, "south to the aisle");
        Assert.False(obstructed);
        Assert.False(director.HasPendingArrival);
        // Turn before the center line: the remaining westward motion carries the hero into the one-tile doorway.
        Move(arc, PadState.Left, () => Position(arc.Hero).X <= 926 || obstructed || director.HasPendingArrival, 90, "west to the entrance");
        Assert.False(obstructed);
        Assert.False(director.HasPendingArrival);
        Move(arc, PadState.Down, () => obstructed || director.HasPendingArrival, 55, "south to portal 1");
        Assert.False(obstructed);
        Assert.True(director.HasPendingArrival);
        Assert.True(HasFlag(Gate));
        Assert.Equal(1066, arc.Frame);
        Assert.Equal((924.1875d, 408d, 16d), Position(arc.Hero));
        Assert.Equal((38, 25), (arc.Hero.TileX, arc.Hero.TileY));
        var arrival = director.ArrivalRecordForTests;
        Assert.Equal((219u, 60 << 16, 360 << 16, 0, 0x36u, 0u, 0), arrival);
        Assert.DoesNotContain(arc.Trace, step => step.Opcode is 0x52 or 0x53);
        Assert.Empty(arc.SkippedOrExceeded);
        var persistentFlags = ReadPersistentFlags();
        Assert.Equal(new[] { (int)Gate }, persistentFlags);
        return new MeasuredDeparture(new ArcArrival(arrival.PosX, arrival.PosY, arrival.PosZ, arrival.AnimationId, arrival.DirectionId), persistentFlags);
    }

    private sealed record MeasuredDeparture(ArcArrival Arrival, int[] PersistentFlags);

    private static int[] ReadPersistentFlags() => ArcRun.State.GameFlags
        .SelectMany((word, index) => Enumerable.Range(0, 32)
            .Where(bit => (word & (1u << bit)) != 0).Select(bit => index * 32 + bit))
        .ToArray();

    private static ArcRun StartArc(string name)
    {
        var export = DialogueTestAssets.FindExportRoot();
        var (document, _) = DialogueTestAssets.LoadExportedMap(export, 221);
        Assert.Equal(new[] { 0x05, 0x37, 0 }, document.Codes[324..327]);
        return new ArcRun(new ArcSpec(name, "Inoa", "Inoa (inner)-221", [],
            0, 0, 0, 3200, RealController: true, Prefabs: true,
            Arrival: EastEntrance(export)),
            beforeInitialize: world =>
                world.Game!.AssetContentManager.RegisterAssetLoader(typeof(TileSetData), new AssetLoader<TileSetData>()),
            exportRoot: export);
    }

    private void PlayRefusal(ArcRun arc)
    {
        arc.ConfigureImmediateDialogueDispatch(native: false);
        Assert.Equal((924d, 408d, 16d), Position(arc.Hero));
        Assert.Equal(0x10u, arc.Hero.TargetDirection);
        Assert.Equal((38, 25), arc.HeroTileAtLoad);
        Assert.Equal((ushort)221, ArcRun.State.MapIdToInternalMapIndexTable[221]);
        var owner = Assert.IsType<EntityScriptProxy>(arc.EntityByRecord(2));
        Assert.Equal((1116d, 280d, 16d), Position(owner));
        Assert.Equal((129, 129, 130), (owner.ProgramIndexes[A], owner.ProgramIndexes[C], owner.ProgramIndexes[F]));
        var director = DialogueDirector.Instance;
        var choices = new List<(int Selection, int Sample)>();
        Assert.False(HasFlag(Gate));
        Assert.False(HasFlag(Interact));
        Assert.False(HasFlag(Scene));
        Assert.False(HasFlag(TextCue));
        Assert.False(HasFlag(FacingCue));
        arc.OnFrame = () => Assert.False(WarpDirector.Instance.HasPendingArrival);

        Move(arc, PadState.Up, () => Position(arc.Hero).Y <= 328, 70, "entrance aisle");
        Move(arc, PadState.Right, () => arc.Hero.PosX >= owner.PosX, 130, "east approach");
        Move(arc, PadState.Up, () => arc.Hero.XCollisionEntity is not null, 130, "north approach");
        Assert.Equal((1116.75d, 293d, 16d), Position(arc.Hero));
        Assert.Same(owner, arc.Hero.XCollisionEntity);
        Assert.Null(ArcRun.State.InteractLatchEntity);
        Assert.Equal(0u, ArcRun.State.PlayerControlFlags);
        Assert.False(HasFlag(Gate));

        arc.Press(PadState.Square);
        Assert.Same(owner, ArcRun.State.InteractLatchEntity);
        Assert.NotEqual(0u, ArcRun.State.PlayerControlFlags & Control.ControlLocked);
        Assert.False(HasFlag(Gate));
        int written = 0;
        while (!arc.Has(C, 334, 0x11))
        {
            if (arc.Frame >= arc.Spec.FrameLimit)
            {
                Assert.Fail(arc.StuckMessage("refusal returns control"));
            }

            var choice = director.ChoiceBoxForTests;
            if (choice.AcceptsInputThisPass)
            {
                int wanted = choices.Count == 0 ? 0 : 1;
                arc.LetGoOfTheDialogueButton();
                if (choice.Selection != wanted)
                {
                    arc.Press(wanted == 1 ? PadState.Right : PadState.Left);
                    arc.RunUntil(() => choice.Selection == wanted, "the pad moves the choice cursor");
                }

                arc.Press(PadState.Cross);
                arc.RunUntil(() => !choice.AcceptsInputThisPass, "Cross confirms the choice");
                Assert.Equal(wanted + 1, choice.ResultAtPress);
                choices.Add((wanted, arc.Frame));
                continue;
            }

            arc.OneFrameWithTheDialogueButton();
            if (written == 0 && HasFlag(Gate))
            {
                written = arc.Frame;
                Assert.True(arc.Has(C, 324, 0x05));
                Assert.Equal(2, choices.Count);
                Assert.NotEqual(0u, ArcRun.State.PlayerControlFlags & Control.ControlLocked);
            }
        }

        arc.LetGoOfTheDialogueButton();
        Assert.Equal(new[] { (0, 213), (1, 796) }, choices);
        Assert.Equal(arc.Trace.Single(step => step.Slot == C && step.Pc == 324).Frame + 1, written);
        Assert.Equal((914, 915), (written, arc.Frame));
        Assert.True(HasFlag(Gate));
        Assert.True(HasFlag(Scene));
        Assert.False(HasFlag(Interact));
        Assert.False(HasFlag(TextCue));
        Assert.False(HasFlag(FacingCue));
        Assert.False(HasFlag(0x0022));
        Assert.False(HasFlag(0x0038));
        Assert.False(director.IsOpen);
        Assert.Equal(0u, ArcRun.State.PlayerControlFlags);
        Assert.Same(arc.Hero, arc.Proxy.EntityFollowedByCamera);
        Assert.Equal(new[] { 348, 351, 352 }, arc.Trace.Where(step => step.Slot == F).Select(step => step.Pc));
        Assert.Equal(new[] { (C, 87), (C, 109), (C, 122), (C, 126), (C, 193), (B, 53), (C, 212),
                (C, 216), (C, 218), (C, 221), (C, 320), (C, 324), (C, 327), (C, 334) },
            arc.Trace.Where(step => step is { Slot: B, Pc: 53 }
                    or { Slot: C, Pc: 87 or 109 or 122 or 126 or 193 or 212 or 216 or 218 or 221 or 320 or 324 or 327 or 334 })
                .Select(step => (step.Slot, step.Pc)));
        Assert.DoesNotContain(arc.Trace, step => step.Slot == C && step.Pc is 234 or 254 or 256 or 258 or 304 or 307);
        Assert.Empty(arc.SkippedOrExceeded);
    }

    private static ArcArrival EastEntrance(string export)
    {
        const string source = "Inoa-219";
        var tileMap = new TileMapData();
        tileMap.Load(JObject.Parse(File.ReadAllText(Path.Combine(export, "Maps", "Inoa", source, "tilemap", source + ".tileMap"))));
        var sourceMap = new WorldProxy();
        sourceMap.BuildPortals(Assert.Single(tileMap.ObjectLayers, layer => layer.Name == "Portals"));
        var portal = Assert.Single(((IScriptHost)sourceMap).Portals, portal => portal.Index == 8);
        Assert.Equal((2, 22, 2, 22), (portal.X1, portal.Y1, portal.X2, portal.Y2));
        Assert.Equal((221, 38, 25, 0, 1), (portal.DestMapId, portal.DestTileX, portal.DestTileY, portal.ZLevel, portal.ArrivalDirectionIndex));

        // BeginDeparture snaps a one-cell portal's arrival to the destination tile center.
        return new ArcArrival((portal.DestTileX * 24 + 12) << 16, (portal.DestTileY * 16 + 8) << 16,
            portal.ZLevel << 20, GameState.ResetAnimationId, AnimationTables.CardinalDirectionTable[portal.ArrivalDirectionIndex]);
    }

    private void Move(ArcRun arc, uint pad, System.Func<bool> done, int budget, string phase)
    {
        int end = arc.Frame + budget;
        arc.HoldDirections(pad);
        while (!done() && arc.Frame < end)
        {
            arc.OneFrame();
        }
        arc.ReleaseDirections();
        output.WriteLine($"{phase} at {arc.Frame}: pose {Position(arc.Hero)}, contact {arc.Hero.XCollisionEntity?.EntityRefId}, "
            + $"control 0x{ArcRun.State.PlayerControlFlags:X}, pending warp {WarpDirector.Instance.HasPendingArrival}.");
        Assert.True(done(), arc.StuckMessage(phase));
    }

    private static bool HasFlag(uint flag) => (ArcRun.State.GetFlag(flag) & (1u << (int)(flag & 31))) != 0;

    private static (double X, double Y, double Z) Position(EntityScriptProxy entity)
        => (entity.PosX / 65536d, entity.PosY / 65536d, entity.PosZ / 65536d);
}
