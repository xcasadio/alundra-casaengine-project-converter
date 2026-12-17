#nullable enable
using System;
using System.Collections.Generic;
using System.Linq;
using System.Security.Cryptography;
using System.Text.Json;
using Alundra.Cells;
using Alundra.Dialogues;
using Alundra.Dialogues.Yarn;
using Alundra.Entities;
using Alundra.Events;
using Alundra.Hero;
using Alundra.Session;
using Alundra.Tests.Audio;
using Alundra.Tests.Support;
using Alundra.Transitions;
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
public sealed class Map16SignQualificationTests(ITestOutputHelper output)
{
    [Fact]
    public void Map16WestPadApproachQualifiesTheSignDispatch()
    {
        const int signRecord = 4, signProgram = 131, signPc = 576;
        const int approachBudget = 18, dialogueBudget = 600;
        const int A = ScriptHelper.ProgramALoad, B = ScriptHelper.ProgramBMap, F = ScriptHelper.ProgramFInteract;
        const int switchFlag = 0x00b5;
        const uint switchMask = 1u << (switchFlag & 31);
        bool expectNative = Environment.GetEnvironmentVariable("ALUNDRA_MAP16_SIGN_EXPECT_NATIVE") == "1";
        var export = DialogueTestAssets.FindExportRoot();
        var (document, _) = DialogueTestAssets.LoadExportedMap(export, 16);
        Assert.Equal(signPc, document.EventCodesFTable[signProgram & 0x7f]);
        Assert.Equal(new[] { 0x0d, 0x29, 0, 0xff }, document.Codes[signPc..(signPc + 4)]);
        Assert.Equal(new[] { 128, 220, 260, 320 }, document.EventCodesBTable[1..5]);

        using var arc = new ArcRun(new ArcSpec("Map16-WestSign", "Overworld", "Overworld 3,3-16", [],
            0, 0, 0, approachBudget + 1 + dialogueBudget + 2, RealController: true, Prefabs: true,
            Arrival: new ArcArrival(246 << 16, 824 << 16, 16 << 16, GameState.ResetAnimationId, 0)),
            beforeInitialize: world =>
                world.Game!.AssetContentManager.RegisterAssetLoader(typeof(TileSetData), new AssetLoader<TileSetData>()),
            exportRoot: export);
        Assert.Equal((246d, 824d, 16d), Position(arc.Hero));
        var sign = Assert.IsType<EntityScriptProxy>(arc.EntityByRecord(signRecord));
        Assert.Equal((276d, 824d, 16d), Position(sign));
        Assert.Equal((signProgram, EntityStatus.Loaded, 0u), (sign.ProgramIndexes[F], sign.Status, sign.TargetDirection));
        var balloonSwitch = Assert.IsType<EntityScriptProxy>(arc.EntityByRecord(2));
        Assert.Equal(130, balloonSwitch.ProgramIndexes[A]);
        var cells = Assert.IsType<CellStore>(arc.Proxy.CellMutator);
        Assert.Equal(0x90, cells.GetGroundProperty(45, 11));
        var controller = Assert.IsType<CharacterControllerComponent>(arc.Hero.Controller);
        var director = DialogueDirector.Instance;
        long serial = director.OpenSerial;
        int blocks = arc.Hero.EntityBlockCount;
        var state = ArcRun.State;
        var gameFlags = state.GameFlags.ToArray();
        var temporaryFlags = state.TemporaryFlags.ToArray();
        var frames = new List<object>();
        SampleFrame();

        Assert.Null(state.InteractLatchEntity);
        Assert.False(director.IsOpen);
        Assert.Equal(0u, state.PlayerControlFlags);
        Assert.Equal(0u, temporaryFlags[switchFlag >> 5] & switchMask);
        arc.OnFrame = () =>
        {
            Assert.Equal(0u, state.PlayerControlFlags & ~Control.MenuOpen);
            Assert.False(WarpDirector.Instance.HasPendingArrival);
            Assert.Null(arc.EntityByRecord(0)); // The map's unspawned dog.
            Assert.Same(sign, arc.EntityByRecord(signRecord));
            Assert.Equal((0u, 0u), (sign.CurrentDirection, sign.TargetDirection));
            Assert.Equal(switchMask, state.TemporaryFlags[switchFlag >> 5] & switchMask);
            Assert.Equal(0x10, cells.GetGroundProperty(45, 11));
            SampleFrame();
        };
        arc.HoldDirections(PadState.Right);
        for (int tick = 0; tick < approachBudget; tick++)
        {
            arc.OneFrame();
            var motion = controller.LastContact;
            output.WriteLine($"Sample {arc.Frame}: {Position(arc.Hero)}, contact {arc.Hero.XCollisionEntity?.EntityRefId}, "
                + $"H1 {motion.RequestedH1Amount} -> {motion.ActualH1Amount}, curtailed {motion.H1Curtailed}/{motion.H2Curtailed}.");
            if (arc.Hero.XCollisionEntity is not null || motion.H1Curtailed || motion.H2Curtailed
                || director.IsOpen || state.PlayerControlFlags != 0)
            {
                break;
            }
        }

        arc.ReleaseDirections();
        int contact = arc.Frame;
        var position = Position(arc.Hero);
        Assert.True(ReferenceEquals(sign, arc.Hero.XCollisionEntity), arc.StuckMessage("the first obstacle is sign 4"));
        Assert.Equal(5, contact);
        Assert.Equal(((255d, 824d, 16d), (10, 51, 1)), (position, (arc.Hero.TileX, arc.Hero.TileY, arc.Hero.TileZ)));
        Assert.Same(sign.OwnerEntity, controller.LastContact.H1Obstacle);
        Assert.Null(controller.LastContact.H2Obstacle);
        Assert.True(controller.LastContact.H1Curtailed);
        Assert.False(controller.LastContact.H2Curtailed);
        Assert.Equal((2.4375f, 0.46875f),
            (controller.LastContact.RequestedH1Amount, controller.LastContact.ActualH1Amount));
        Assert.Equal(blocks + 1, arc.Hero.EntityBlockCount);
        Assert.Equal(EntityStatus.Normal, sign.Status);
        Assert.False(director.IsOpen);
        Assert.Equal(serial, director.OpenSerial);
        Assert.Null(state.InteractLatchEntity);
        Assert.DoesNotContain(arc.Trace, step => step.Slot == F);
        uint facingHero = ScriptHelper.GetDirectionToTarget(arc.Hero.PosX - sign.PosX, arc.Hero.PosY - sign.PosY);
        Assert.Equal(0x08u, facingHero);

        var shared = Assert.IsType<DialogueAsset>(arc.Runner.SharedDialogueAsset);
        Assert.True(shared.TryGetLineText("line:Shared_S041_p0", out var rawPage));
        var page = DialogueCapturePresenter.ToFont3Text(YarnLineTextParser.Parse(rawPage));
        Assert.False(string.IsNullOrEmpty(page));
        arc.Press(PadState.Square);
        Assert.Same(sign, state.InteractLatchEntity);
        Assert.Equal(F, sign.MapEventProgramId);
        Assert.True(director.IsOpen);
        Assert.Equal(serial + 1, director.OpenSerial);
        Assert.Equal(page, director.CurrentLineForTests?.Text);
        Assert.Equal(Control.MenuOpen, state.PlayerControlFlags);
        Assert.Equal(0u, state.PlayerControlFlags & Control.MessageBox);
        Assert.Equal(0u, sign.TargetDirection);

        int closeDeadline = arc.Frame + dialogueBudget;
        arc.RunUntilPressingTheButtonOnEveryDialogueFrame(
            () => !director.IsOpen || arc.Frame >= closeDeadline, "the sign menu closes from the pad");
        Assert.False(director.IsOpen, arc.StuckMessage("the sign menu closes within its page budget"));
        int closed = arc.Frame;
        Assert.Equal(101, closed);
        Assert.Equal(0u, state.PlayerControlFlags);
        arc.OneFrame();
        Assert.Equal(0u, state.PlayerControlFlags);
        Assert.Equal(position, Position(arc.Hero));
        arc.Press(PadState.Left);
        Assert.Equal((253.78125d, 824d, 16d), Position(arc.Hero));
        Assert.Null(state.InteractLatchEntity);
        Assert.False(director.IsOpen);
        Assert.Equal(serial + 1, director.OpenSerial);
        Assert.Equal(0u, state.PlayerControlFlags);

        ArcInstruction[] legacyTake =
        [
            new(5, F, signPc, signPc, 0x0d, EventTraceKind.Implemented),
            new(5, F, signPc, signPc + 3, 0xff, EventTraceKind.End)
        ];
        var executedF = arc.Trace.Where(step => step.Slot == F);
        if (expectNative)
        {
            Assert.Empty(executedF);
        }
        else
        {
            Assert.Equal(legacyTake, executedF);
        }

        Assert.DoesNotContain(arc.Trace, step => step.Opcode is 0x2d or 0x53);
        Assert.Contains(arc.Trace, step => step is { Frame: 0, Slot: A, ProgramStart: 72, Pc: 74, Opcode: 0x05 });
        Assert.Contains(arc.Trace, step => step is { Frame: 0, Slot: B, Pc: 320, Opcode: 0x55 });
        Assert.DoesNotContain(arc.Trace, step => step is { Slot: B, ProgramStart: 220, Pc: not 220 });
        foreach (var group in arc.Trace.Where(step => step.Slot == B).GroupBy(step => step.ProgramStart))
        {
            output.WriteLine($"B @{group.Key}: "
                + string.Join("; ", group.GroupBy(step => (step.Pc, step.Opcode))
                    .Select(g => $"{g.Key.Opcode:X2} @{g.Key.Pc} ({g.Count()}x, {g.First().Frame}..{g.Last().Frame})")));
        }

        Assert.Equal(gameFlags, state.GameFlags);
        Assert.Equal(temporaryFlags.Select((word, i) => i == (switchFlag >> 5) ? word | switchMask : word),
            state.TemporaryFlags);
        Assert.Empty(arc.SkippedOrExceeded);
        Assert.Equal(104, frames.Count);
        output.WriteLine($"map16-trace={Digest(arc.Trace.Where(step => !legacyTake.Contains(step)).ToArray())}");
        output.WriteLine($"map16-frames={Digest(frames)}");

        void SampleFrame()
        {
            var motion = controller.LastContact;
            frames.Add(new
            {
                arc.Frame,
                Hero = SampleActor(arc.Hero),
                state.PlayerStats.Hp,
                Latch = state.InteractLatchEntity?.EntityRefId,
                state.PlayerControlFlags,
                director.IsOpen,
                Opens = director.OpenSerial - serial,
                Page = director.CurrentLineForTests?.Text,
                director.Box.IsWaitingForPress,
                director.Box.IsSliding,
                GameFlags = state.GameFlags.ToArray(),
                TemporaryFlags = state.TemporaryFlags.ToArray(),
                Ground = cells.GetGroundProperty(45, 11),
                WarpDirector.Instance.HasPendingArrival,
                WarpDirector.Instance.IsTransitionInProgress,
                Actors = arc.Entities.Select(SampleActor).ToArray(),
                motion.RequestedH1Amount,
                motion.RequestedH2Amount,
                motion.ActualH1Amount,
                motion.ActualH2Amount,
                motion.H1Curtailed,
                motion.H2Curtailed,
                H1Sign = ReferenceEquals(sign.OwnerEntity, motion.H1Obstacle),
                H2Sign = ReferenceEquals(sign.OwnerEntity, motion.H2Obstacle)
            });
        }
    }

    private static object SampleActor(EntityScriptProxy actor) => new
    {
        actor.EntityRefId, actor.SpriteType, actor.Status, actor.PosX, actor.PosY, actor.PosZ, actor.FloorHeight,
        actor.TargetAnimationId, actor.CurrentDirection, actor.TargetDirection, actor.MapEventProgramId,
        Contact = actor.XCollisionEntity?.EntityRefId, actor.EntityBlockCount
    };

    private static string Digest<T>(T sample) =>
        Convert.ToHexString(SHA256.HashData(JsonSerializer.SerializeToUtf8Bytes(sample)));

    private static (double X, double Y, double Z) Position(EntityScriptProxy entity) =>
        (entity.PosX / 65536d, entity.PosY / 65536d, entity.PosZ / 65536d);
}
