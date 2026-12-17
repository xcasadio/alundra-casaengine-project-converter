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
public sealed class Inoa358ChestApproachTests(ITestOutputHelper output)
{
    private const int A = ScriptHelper.ProgramALoad, B = ScriptHelper.ProgramBMap, C = ScriptHelper.ProgramCTick;
    private const int F = ScriptHelper.ProgramFInteract;
    private const int Chest = 12, LocalB = 52, GlobalB = 168, ChestPc = 440, ApproachBudget = 18;

    [Fact]
    public void Map358SouthPadApproachOpensTheLegacyChestOutsideTheScene()
    {
        var export = DialogueTestAssets.FindExportRoot();
        var (document, _) = DialogueTestAssets.LoadExportedMap(export, 358);
        Assert.Equal(new[] { 32, 36 }, document.EventCodesATable[1..3]);
        Assert.Equal(new[] { LocalB, GlobalB }, document.EventCodesBTable[1..3]);
        Assert.Equal(new[] { 308, 360 }, document.EventCodesCTable[1..3]);
        Assert.Equal(new[] { 424, 432, ChestPc }, document.EventCodesFTable[1..4]);
        Assert.Equal(new[] { 0x0d, 9, 0, 0xff }, document.Codes[ChestPc..(ChestPc + 4)]);
        Assert.Equal(new[] { 0x3b, 39, 40, 8, 10, 0, 3 }, document.Codes[GlobalB..(GlobalB + 7)]);
        Assert.Equal(new[] { 0x2d, 1 }, document.Codes[69..71]);
        Assert.Equal(new[] { 0x2d, 2 }, document.Codes[117..119]);
        Assert.Equal(new[] { 0x2d, 1 }, document.Codes[220..222]);
        Assert.Equal(new[] { 0x2d, 2 }, document.Codes[268..270]);

        using var arc = new ArcRun(new ArcSpec("Inoa358-Chest", "Inoa", "Inoa (night, inner, Kline Event)-358", [],
            0, 0, 0, 200, RealController: true, Prefabs: true,
            Arrival: new ArcArrival(180 << 16, 136 << 16, 16 << 16, GameState.ResetAnimationId, 0)),
            beforeInitialize: world =>
                world.Game!.AssetContentManager.RegisterAssetLoader(typeof(TileSetData), new AssetLoader<TileSetData>()),
            exportRoot: export);
        Assert.Equal((180d, 136d, 16d), Position(arc.Hero));
        var actor = Assert.IsType<EntityScriptProxy>(arc.EntityByRecord(0));
        Assert.Equal((130, 130), (actor.ProgramIndexes[A], actor.ProgramIndexes[F]));
        var chest = Assert.IsType<EntityScriptProxy>(arc.EntityByRecord(Chest));
        Assert.Equal(131, chest.ProgramIndexes[F]);
        Assert.Equal((180d, 120d, 16d), Position(chest));
        var controller = Assert.IsType<CharacterControllerComponent>(arc.Hero.Controller);
        var director = DialogueDirector.Instance;
        long serial = director.OpenSerial;
        int blocks = arc.Hero.EntityBlockCount;
        Assert.Equal(0u, ArcRun.State.PlayerControlFlags);
        Assert.False(director.IsOpen);
        Assert.Null(ArcRun.State.InteractLatchEntity);
        AssertNoSceneBirthOrLock(arc);
        output.WriteLine($"Arrival: {Position(arc.Hero)}; {Actors(arc)}.");

        arc.HoldDirections(PadState.Up);
        for (int tick = 0; tick < ApproachBudget; tick++)
        {
            arc.OneFrame();
            var motion = controller.LastContact;
            output.WriteLine($"Sample {arc.Frame}: {Position(arc.Hero)}, tile ({arc.Hero.TileX},{arc.Hero.TileY},{arc.Hero.TileZ}), "
                + $"contact {arc.Hero.XCollisionEntity?.EntityRefId}, latch {ArcRun.State.InteractLatchEntity?.EntityRefId}, "
                + $"control 0x{ArcRun.State.PlayerControlFlags:X}, open={director.IsOpen}, "
                + $"requested ({motion.RequestedH1Amount},{motion.RequestedH2Amount}), actual ({motion.ActualH1Amount},{motion.ActualH2Amount}), "
                + $"curtailed ({motion.H1Curtailed},{motion.H2Curtailed}). {Actors(arc)}.");
            if (arc.Hero.XCollisionEntity is not null || ArcRun.State.PlayerControlFlags != 0 || director.IsOpen
                || motion.H1Curtailed || motion.H2Curtailed)
            {
                break;
            }

            AssertNoSceneBirthOrLock(arc);
        }

        arc.ReleaseDirections();
        ReportTrace(arc);
        int take = arc.Frame;
        Assert.Equal(2, take);
        Assert.Equal((180d, 135d, 16d), Position(arc.Hero));
        Assert.Same(chest, arc.Hero.XCollisionEntity);
        Assert.Same(chest.OwnerEntity, controller.LastContact.H2Obstacle);
        Assert.Null(controller.LastContact.H1Obstacle);
        Assert.False(controller.LastContact.H1Curtailed);
        Assert.True(controller.LastContact.H2Curtailed);
        Assert.Equal((-1.625f, -0.1875f), (controller.LastContact.RequestedH2Amount, controller.LastContact.ActualH2Amount));
        Assert.Equal(blocks + 1, arc.Hero.EntityBlockCount);
        Assert.Equal(EntityStatus.Normal, chest.Status);
        Assert.Null(ArcRun.State.InteractLatchEntity);
        Assert.Equal(0u, ArcRun.State.PlayerControlFlags);
        Assert.False(director.IsOpen);
        Assert.Equal(serial, director.OpenSerial);
        Assert.DoesNotContain(arc.Trace, step => step.Slot == F);
        AssertNoSceneBirthOrLock(arc);
        Assert.Equal(new[] { (0, GlobalB, 0x3b), (0, 175, 0x04), (0, 306, 0xff), (1, 306, 0xff) },
            arc.Trace.Where(step => step.Slot == B).Select(step => (step.Frame, step.Pc, (int)step.Opcode)));

        uint direction = chest.TargetDirection;
        uint towardHero = ScriptHelper.GetDirectionToTarget(arc.Hero.PosX - chest.PosX, arc.Hero.PosY - chest.PosY);
        Assert.Equal((0u, 0u), (direction, towardHero));
        output.WriteLine($"Contact at {take}: direction {direction}, toward hero {towardHero}.");
        var shared = Assert.IsType<DialogueAsset>(arc.Runner.SharedDialogueAsset);
        Assert.True(shared.TryGetLineText("line:Shared_S009_p0", out var rawPage));
        var page = DialogueCapturePresenter.ToFont3Text(YarnLineTextParser.Parse(rawPage));
        Assert.False(string.IsNullOrEmpty(page));
        arc.OnFrame = () => AssertNoSceneBirthOrLock(arc);
        arc.Press(PadState.Square);
        Assert.Same(chest, ArcRun.State.InteractLatchEntity);
        Assert.Equal(F, chest.MapEventProgramId);
        Assert.True(director.IsOpen);
        Assert.Equal(serial + 1, director.OpenSerial);
        Assert.Equal(page, director.CurrentLineForTests?.Text);
        Assert.Equal(Control.MenuOpen, ArcRun.State.PlayerControlFlags);
        Assert.Equal(0u, ArcRun.State.PlayerControlFlags & Control.MessageBox);
        Assert.Equal(direction, chest.TargetDirection);

        arc.RunUntilPressingTheButtonOnEveryDialogueFrame(() => !director.IsOpen, "the map 358 chest menu closes from the pad");
        int closed = arc.Frame;
        Assert.Equal(150, closed);
        arc.OneFrame();
        Assert.Equal(151, arc.Frame);
        Assert.Equal(0u, ArcRun.State.PlayerControlFlags);
        arc.Press(PadState.Down);
        Assert.Equal(152, arc.Frame);
        Assert.Equal((180d, 135.8125d, 16d), Position(arc.Hero));
        Assert.Null(ArcRun.State.InteractLatchEntity);
        Assert.False(director.IsOpen);
        Assert.Equal(0u, ArcRun.State.PlayerControlFlags);
        Assert.Equal(serial + 1, director.OpenSerial);
        Assert.Equal(direction, chest.TargetDirection);
        Assert.Same(actor, arc.EntityByRecord(0));
        Assert.Same(chest, arc.EntityByRecord(Chest));
        output.WriteLine($"Closed at {closed}; Down at {arc.Frame}: {Position(arc.Hero)}. {Actors(arc)}.");
        ReportTrace(arc);

        Assert.Equal(
            [new ArcInstruction(take, F, ChestPc, ChestPc, 0x0d, EventTraceKind.Implemented),
                new ArcInstruction(take, F, ChestPc, ChestPc + 3, 0xff, EventTraceKind.End)],
            arc.Trace.Where(step => step.Slot == F));
        Assert.Equal(new[] { (0, 36, 0x3b), (0, 43, 0x04), (0, 48, 0xff) },
            arc.Trace.Where(step => step.Slot == A).Select(step => (step.Frame, step.Pc, (int)step.Opcode)));
        Assert.DoesNotContain(arc.Trace, step => step.Slot == C || step is { Slot: B, ProgramStart: LocalB });
        var laterB = arc.Trace.Where(step => step.Slot == B && step.Frame >= take).ToArray();
        Assert.NotEmpty(laterB);
        Assert.All(laterB, step => Assert.Equal((GlobalB, 306, 0xff, EventTraceKind.End),
            (step.ProgramStart, step.Pc, (int)step.Opcode, step.Kind)));
        Assert.Empty(arc.SkippedOrExceeded);
    }

    private static void AssertNoSceneBirthOrLock(ArcRun arc)
    {
        Assert.Null(arc.EntityByRecord(1));
        Assert.Null(arc.EntityByRecord(2));
        Assert.Equal(0u, ArcRun.State.PlayerControlFlags & Control.ControlLocked);
    }

    private void ReportTrace(ArcRun arc)
    {
        foreach (var root in arc.Trace.GroupBy(step => (step.Slot, step.ProgramStart)))
        {
            output.WriteLine($"Slot {root.Key.Slot} root @{root.Key.ProgramStart}: "
                + string.Join("; ", root.GroupBy(step => (step.Pc, step.Opcode, step.Kind))
                    .Select(g => $"{g.Key.Opcode:X2} @{g.Key.Pc} {g.Key.Kind} ({g.Count()} hit(s), ticks {g.First().Frame}..{g.Last().Frame})")));
        }
    }

    private static string Actors(ArcRun arc) =>
        string.Join("; ", new[] { 0, 1, 2, Chest }.Select(record =>
            $"record {record}: {(arc.EntityByRecord(record) is { } entity
                ? $"{Position(entity)} {entity.Status}/type {entity.SpriteType}, animation {entity.TargetAnimationId}, direction {entity.TargetDirection}"
                : "absent")}"));

    private static (double X, double Y, double Z) Position(EntityScriptProxy entity) =>
        (entity.PosX / 65536d, entity.PosY / 65536d, entity.PosZ / 65536d);
}
