#nullable enable
using System.Linq;
using Alundra.Dialogues;
using Alundra.Dialogues.Yarn;
using Alundra.Entities;
using Alundra.Events;
using Alundra.Hero;
using Alundra.Session;
using Alundra.Tests.Audio;
using Alundra.Tests.Support;
using CasaEngine.Framework.Assets;
using CasaEngine.Framework.Assets.TileMap;
using CasaEngine.Framework.Dialogue.Assets;
using CasaEngine.Framework.Dialogue.Yarn;
using CasaEngine.Framework.Scene.Entities.Components;
using Xunit;
using Xunit.Abstractions;
using Control = Alundra.Session.GameState.PlayerControlBits;

namespace Alundra.Tests.Arcs;

[Collection(MusicPlayerSingletonCollection.Name)]
public sealed class Inoa365ChestApproachTests(ITestOutputHelper output)
{
    private const int A = ScriptHelper.ProgramALoad, B = ScriptHelper.ProgramBMap, C = ScriptHelper.ProgramCTick;
    private const int F = ScriptHelper.ProgramFInteract;
    private const int Chest = 6, Neighbor = 2, ChestPc = 460, NeighborPc = 456, ApproachBudget = 18;

    [Fact]
    public void Map365ChestNativeMatchesLegacyOnTheSouthPadRoute()
    {
        var legacy = ReplaySouth(native: false);
        legacy.AssertMatches(ReplaySouth(native: true));
    }

    private Inoa365DispatchComparison.Visit ReplaySouth(bool native)
    {
        var export = DialogueTestAssets.FindExportRoot();
        var (document, _) = DialogueTestAssets.LoadExportedMap(export, 365);
        Assert.Equal(68, document.EventCodesBTable[1]);
        Assert.Equal(new[] { NeighborPc, ChestPc }, document.EventCodesFTable[1..3]);
        Assert.Equal(new[] { 0x05, 0x64, 0x80, 0xff }, document.Codes[NeighborPc..(NeighborPc + 4)]);
        Assert.Equal(new[] { 0x0d, 9, 0, 0xff }, document.Codes[ChestPc..(ChestPc + 4)]);

        Assert.Equal(new[] { 0x30, 240, 0, 107, 0, 0x37, 1, 0x3b, 5, 5, 18, 18, 1, 1, 0x04, 0xf7, 0xff, 0, 0x46, 0x10 },
            document.Codes[68..88]);
        Assert.Equal(0xff, document.Codes[175]);
        Assert.Equal(new[] { 0x2d, 1 }, document.Codes[135..137]);
        Assert.Equal(new[] { 0x2d, 3 }, document.Codes[294..296]);
        Assert.Equal(new[] { 0x2d, 4 }, document.Codes[323..325]);

        using var arc = new ArcRun(new ArcSpec("Inoa365-Chest", "Inoa", "Inoa (inner)-365", [],
            0, 0, 0, 200, RealController: true, Prefabs: true,
            Arrival: new ArcArrival(180 << 16, 136 << 16, 16 << 16, GameState.ResetAnimationId, 0)),
            beforeInitialize: world =>
                world.Game!.AssetContentManager.RegisterAssetLoader(typeof(TileSetData), new AssetLoader<TileSetData>()),
            exportRoot: export);
        arc.ConfigureImmediateDialogueDispatch(native);
        var actor = Assert.IsType<EntityScriptProxy>(arc.EntityByRecord(0));
        var chest = Assert.IsType<EntityScriptProxy>(arc.EntityByRecord(Chest));
        var neighbor = Assert.IsType<EntityScriptProxy>(arc.EntityByRecord(Neighbor));
        Assert.Equal(130, chest.ProgramIndexes[F]);
        Assert.Equal((130, 129), (actor.ProgramIndexes[A], actor.ProgramIndexes[C]));
        Assert.Equal((129, 130, 129), (neighbor.ProgramIndexes[A], neighbor.ProgramIndexes[C], neighbor.ProgramIndexes[F]));
        Assert.Equal((180d, 136d, 16d), Position(arc.Hero));
        Assert.Equal((180d, 120d, 16d), Position(chest));
        Assert.Equal(227, chest.SpriteType);
        Assert.Equal(0u, ArcRun.State.PlayerControlFlags);
        Assert.Null(arc.Hero.XCollisionEntity);
        Assert.Null(ArcRun.State.InteractLatchEntity);
        AssertSceneStillWaiting(arc);
        arc.OnFrame = () => AssertSceneStillWaiting(arc);
        var controller = Assert.IsType<CharacterControllerComponent>(arc.Hero.Controller);
        var comparison = new Inoa365DispatchComparison(arc, controller);
        arc.OnFrame += comparison.SampleFrame;
        var director = DialogueDirector.Instance;
        Assert.False(director.IsOpen);
        long serial = director.OpenSerial;
        int blocks = arc.Hero.EntityBlockCount;
        output.WriteLine($"Arrival: {Describe(arc.Hero)}; actors: {Actors(arc)}.");

        arc.HoldDirections(PadState.Up);
        for (int tick = 0; tick < ApproachBudget; tick++)
        {
            arc.OneFrame();
            var motion = controller.LastContact;
            output.WriteLine($"Sample {arc.Frame}: hero {Describe(arc.Hero)}, tile ({arc.Hero.TileX},{arc.Hero.TileY},{arc.Hero.TileZ}), "
                + $"contact {arc.Hero.XCollisionEntity?.EntityRefId}, latch {ArcRun.State.InteractLatchEntity?.EntityRefId}, "
                + $"control 0x{ArcRun.State.PlayerControlFlags:X}, G240={G240()}, open={director.IsOpen}, "
                + $"requested ({motion.RequestedH1Amount},{motion.RequestedH2Amount}), actual ({motion.ActualH1Amount},{motion.ActualH2Amount}), "
                + $"curtailed ({motion.H1Curtailed},{motion.H2Curtailed}), terrain {Pixels(arc.Hero.TerrainHeight)}, floor {Pixels(arc.Hero.FloorHeight)}.");
            if (arc.Hero.XCollisionEntity is not null || ArcRun.State.PlayerControlFlags != 0 || director.IsOpen
                || motion.H1Curtailed || motion.H2Curtailed)
            {
                break;
            }
        }

        arc.ReleaseDirections();
        output.WriteLine($"At contact: {Actors(arc)}.");
        Assert.Equal(2, arc.Frame);
        Assert.Equal((180d, 135d, 16d), Position(arc.Hero));
        Assert.Same(chest, arc.Hero.XCollisionEntity);
        Assert.Same(chest.OwnerEntity, controller.LastContact.H2Obstacle);
        Assert.Null(controller.LastContact.H1Obstacle);
        Assert.False(controller.LastContact.H1Curtailed);
        Assert.True(controller.LastContact.H2Curtailed);
        Assert.Equal((-1.625f, -0.1875f), (controller.LastContact.RequestedH2Amount, controller.LastContact.ActualH2Amount));
        Assert.Equal(blocks + 1, arc.Hero.EntityBlockCount);
        Assert.Null(ArcRun.State.InteractLatchEntity);
        Assert.Equal(0u, ArcRun.State.PlayerControlFlags);
        Assert.Equal(EntityStatus.Normal, chest.Status);
        Assert.False(director.IsOpen);
        Assert.Equal(serial, director.OpenSerial);
        Assert.DoesNotContain(arc.Trace, step => step.Slot == F);
        Assert.Equal(new[] { (0, 68), (0, 73), (1, 73) },
            arc.Trace.Where(step => step.Slot == B).Select(step => (step.Frame, step.Pc)));

        uint direction = chest.TargetDirection;
        uint towardHero = ScriptHelper.GetDirectionToTarget(arc.Hero.PosX - chest.PosX, arc.Hero.PosY - chest.PosY);
        Assert.Equal((0u, 0u), (direction, towardHero));
        var shared = Assert.IsType<DialogueAsset>(arc.Runner.SharedDialogueAsset);
        Assert.True(shared.TryGetLineText("line:Shared_S009_p0", out var rawPage));
        var page = DialogueCapturePresenter.ToFont3Text(YarnLineTextParser.Parse(rawPage));
        Assert.False(string.IsNullOrEmpty(page));
        arc.Press(PadState.Square);
        Assert.Same(chest, ArcRun.State.InteractLatchEntity);
        Assert.Equal(F, chest.MapEventProgramId);
        Assert.True(director.IsOpen);
        Assert.Equal(serial + 1, director.OpenSerial);
        Assert.Equal(page, director.CurrentLineForTests?.Text);
        Assert.Equal(Control.MenuOpen, ArcRun.State.PlayerControlFlags);
        Assert.Equal(0u, ArcRun.State.PlayerControlFlags & Control.MessageBox);
        Assert.Equal(direction, chest.TargetDirection);

        arc.RunUntilPressingTheButtonOnEveryDialogueFrame(() => !director.IsOpen, "the map 365 chest menu closes from the pad");
        int closed = arc.Frame;
        Assert.Equal(150, closed);
        arc.OneFrame();
        Assert.Equal(151, arc.Frame);
        Assert.Equal(0u, ArcRun.State.PlayerControlFlags);
        int yBeforeRetreat = arc.Hero.PosY;
        arc.Press(PadState.Down);
        Assert.True(arc.Hero.PosY > yBeforeRetreat, "Down must move the hero after the menu closes.");
        Assert.Equal(152, arc.Frame);
        Assert.False(director.IsOpen);
        Assert.Equal(serial + 1, director.OpenSerial);
        Assert.Equal(direction, chest.TargetDirection);
        Assert.Equal(0u, ArcRun.State.PlayerControlFlags);
        Assert.Same(actor, arc.EntityByRecord(0));
        Assert.Same(neighbor, arc.EntityByRecord(Neighbor));
        Assert.Equal((260, EntityStatus.Normal, 11u), (actor.SpriteType, actor.Status, actor.TargetAnimationId));
        Assert.Equal((65, EntityStatus.Normal, 0u), (neighbor.SpriteType, neighbor.Status, neighbor.TargetAnimationId));
        output.WriteLine($"Closed at sample {closed}, Down at {arc.Frame}: {Describe(arc.Hero)}. {Actors(arc)}.");
        foreach (var root in arc.Trace.GroupBy(step => (step.Slot, step.ProgramStart)))
        {
            output.WriteLine($"Slot {root.Key.Slot} root @{root.Key.ProgramStart}: "
                + string.Join("; ", root.GroupBy(step => (step.Pc, step.Opcode, step.Kind))
                    .Select(g => $"{g.Key.Opcode:X2} @{g.Key.Pc} {g.Key.Kind} ({g.Count()} hit(s), ticks {g.First().Frame}..{g.Last().Frame})")));
        }

        Assert.Equal(new[] { (0, 60), (0, 66), (0, 28), (0, 33), (0, 38), (0, 56) },
            arc.Trace.Where(step => step.Slot == A).Select(step => (step.Frame, step.Pc)));
        Assert.Contains(arc.Trace, step => step is { Frame: 1, Slot: C, ProgramStart: 176, Pc: 176, Opcode: 0x1a });
        Assert.Contains(arc.Trace, step => step is { Frame: 1, Slot: C, ProgramStart: 372, Pc: 372, Opcode: 0x1a });
        Assert.Equal(new[] { (2, 75), (2, 82), (150, 75), (150, 82) },
            arc.Trace.Where(step => step is { Slot: B, ProgramStart: 68, Pc: 75 or 82 }).Select(step => (step.Frame, step.Pc)));
        Assert.DoesNotContain(arc.Trace, step => step is { Slot: B, ProgramStart: 68, Pc: 87 or 135 or 169 or 172 }
            or { Slot: C, ProgramStart: 176, Pc: 294 or 323 });
        Assert.Empty(arc.SkippedOrExceeded);
        return comparison.CaptureTake(2, native);
    }

    private static double Pixels(int fixedPoint) => fixedPoint / 65536d;

    private static (double X, double Y, double Z) Position(EntityScriptProxy entity) =>
        (Pixels(entity.PosX), Pixels(entity.PosY), Pixels(entity.PosZ));

    private static bool G240() => (ArcRun.State.GetFlag(240) & (1u << (240 & 31))) != 0;

    private static void AssertSceneStillWaiting(ArcRun arc)
    {
        Assert.Equal(0u, ArcRun.State.PlayerControlFlags & Control.ControlLocked);
        Assert.False(G240());
        Assert.Null(arc.EntityByRecord(1));
        Assert.Null(arc.EntityByRecord(3));
        Assert.Null(arc.EntityByRecord(4));
    }

    private static string Describe(EntityScriptProxy entity) =>
        $"{Position(entity)} {entity.Status}/type {entity.SpriteType}, animation {entity.TargetAnimationId}, direction {entity.TargetDirection}";

    private static string Actors(ArcRun arc) =>
        string.Join("; ", new[] { 0, 1, Neighbor, 3, 4, Chest }.Select(record =>
            $"record {record}: {(arc.EntityByRecord(record) is { } entity ? Describe(entity) : "absent")}"));
}
