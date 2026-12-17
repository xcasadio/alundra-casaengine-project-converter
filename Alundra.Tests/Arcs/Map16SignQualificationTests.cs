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
    public void Map16SouthPadApproachOpensOnlyTheLegacySign5()
    {
        const int signRecord = 5, signProgram = 132, signPc = 580;
        const int approachBudget = 18, dialogueBudget = 600, callsToPause = 22, passesFromPauseToTest = 3;
        const double corridorLimit = 374d, maxNorthStep = 1.625d;
        const int A = ScriptHelper.ProgramALoad, B = ScriptHelper.ProgramBMap, F = ScriptHelper.ProgramFInteract;
        const uint switchFlag = 0x80b5, switchMask = 1u << (int)(switchFlag & 31);
        const uint dogRelay = 0x01c6, dogRelayMask = 1u << (int)(dogRelay & 31);
        const string expectation = "ALUNDRA_MAP16_SIGN5_EXPECT_NATIVE";
        bool expectNative = Environment.GetEnvironmentVariable(expectation) switch
        {
            null or "0" => false,
            "1" => true,
            _ => throw new InvalidOperationException($"{expectation} must be 0 (legacy) or 1 (native).")
        };
        var export = DialogueTestAssets.FindExportRoot();
        var (document, _) = DialogueTestAssets.LoadExportedMap(export, 16);
        Assert.Equal(signPc, document.EventCodesFTable[signProgram & 0x7f]);
        Assert.Equal(new[] { 0x0d, 0x2a, 0, 0xff }, document.Codes[signPc..(signPc + 4)]);

        using var arc = new ArcRun(new ArcSpec("Map16-SouthSign5", "Overworld", "Overworld 3,3-16", [],
            0, 0, 0, approachBudget + 1 + dialogueBudget + 2 + callsToPause + passesFromPauseToTest,
            RealController: true, Prefabs: true,
            Arrival: new ArcArrival(690 << 16, 383 << 16, 32 << 16, GameState.ResetAnimationId, 0)),
            beforeInitialize: world =>
                world.Game!.AssetContentManager.RegisterAssetLoader(typeof(TileSetData), new AssetLoader<TileSetData>()),
            exportRoot: export);
        Assert.Equal((690d, 383d, 32d), Position(arc.Hero));
        var sign = Assert.IsType<EntityScriptProxy>(arc.EntityByRecord(signRecord));
        Assert.Equal((684d, 360d, 32d), Position(sign));
        Assert.Equal((signProgram, EntityStatus.Loaded, 0u), (sign.ProgramIndexes[F], sign.Status, sign.TargetDirection));
        var balloonSwitch = Assert.IsType<EntityScriptProxy>(arc.EntityByRecord(2));
        Assert.Equal(130, balloonSwitch.ProgramIndexes[A]);
        var cells = Assert.IsType<CellStore>(arc.Proxy.CellMutator);
        Assert.Equal(0x90, cells.GetGroundProperty(45, 11));
        var controller = Assert.IsType<CharacterControllerComponent>(arc.Hero.Controller);
        var director = DialogueDirector.Instance;
        long serial = director.OpenSerial;
        var state = ArcRun.State;
        var gameFlags = state.GameFlags.ToArray();
        var temporaryFlags = state.TemporaryFlags.ToArray();
        Assert.Equal(0u, state.GetFlag(switchFlag) & switchMask);
        Assert.Null(state.InteractLatchEntity);
        Assert.False(director.IsOpen);
        Assert.Equal(0u, state.PlayerControlFlags);
        var frames = new List<byte[]> { SampleFrame(arc, sign, cells, controller, serial) };
        arc.OnFrame = () =>
        {
            Assert.False(WarpDirector.Instance.HasPendingArrival);
            Assert.False(WarpDirector.Instance.IsTransitionInProgress);
            Assert.Null(arc.EntityByRecord(0));
            Assert.Same(sign, arc.EntityByRecord(signRecord));
            Assert.Equal((0u, 0u), (sign.CurrentDirection, sign.TargetDirection));
            frames.Add(SampleFrame(arc, sign, cells, controller, serial));
        };

        arc.HoldDirections(PadState.Up);
        for (int tick = 0; tick < approachBudget && Position(arc.Hero).Y - maxNorthStep >= corridorLimit; tick++)
        {
            arc.OneFrame();
            var motion = controller.LastContact;
            output.WriteLine($"Sample {arc.Frame}: {Position(arc.Hero)}, contact {arc.Hero.XCollisionEntity?.EntityRefId}, "
                + $"H2 {motion.RequestedH2Amount} -> {motion.ActualH2Amount}, curtailed {motion.H1Curtailed}/{motion.H2Curtailed}, "
                + $"control 0x{state.PlayerControlFlags:X}, open={director.IsOpen}.");
            Assert.InRange(motion.RequestedH2Amount, -(float)maxNorthStep, 0f);
            if (arc.Hero.XCollisionEntity is not null || motion.H1Curtailed || motion.H2Curtailed
                || director.IsOpen || state.PlayerControlFlags != 0)
            {
                break;
            }
        }

        arc.ReleaseDirections();
        int contact = arc.Frame;
        var position = Position(arc.Hero);
        Assert.True(ReferenceEquals(sign, arc.Hero.XCollisionEntity), arc.StuckMessage("the first obstacle is sign 5"));
        Assert.Equal(6, contact);
        Assert.Equal((690d, 375d, 32d), position);
        Assert.Equal((28, 23, 2), (arc.Hero.TileX, arc.Hero.TileY, arc.Hero.TileZ));
        Assert.Same(sign.OwnerEntity, controller.LastContact.H2Obstacle);
        Assert.Null(controller.LastContact.H1Obstacle);
        Assert.True(controller.LastContact.H2Curtailed);
        Assert.False(controller.LastContact.H1Curtailed);
        Assert.Equal((-1.625f, -0.6875f),
            (controller.LastContact.RequestedH2Amount, controller.LastContact.ActualH2Amount));
        Assert.Equal(EntityStatus.Normal, sign.Status);
        Assert.Null(state.InteractLatchEntity);
        Assert.False(director.IsOpen);
        Assert.Equal(0u, state.PlayerControlFlags);
        Assert.DoesNotContain(arc.Trace, step => step.Slot == F);
        uint facingHero = ScriptHelper.GetDirectionToTarget(arc.Hero.PosX - sign.PosX, arc.Hero.PosY - sign.PosY);
        Assert.Equal((0u, 0u, 0x1eu), (sign.CurrentDirection, sign.TargetDirection, facingHero));

        var shared = Assert.IsType<DialogueAsset>(arc.Runner.SharedDialogueAsset);
        Assert.True(shared.TryGetLineText("line:Shared_S042_p0", out var rawPage));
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

        int closeDeadline = arc.Frame + dialogueBudget;
        arc.RunUntilPressingTheButtonOnEveryDialogueFrame(
            () => !director.IsOpen || arc.Frame >= closeDeadline, "the sign 5 menu closes from the pad");
        Assert.False(director.IsOpen, arc.StuckMessage("the sign 5 menu closes within its page budget"));
        Assert.Equal(65, arc.Frame);
        Assert.Equal(0u, state.PlayerControlFlags);
        arc.OneFrame();
        Assert.Equal(0u, state.PlayerControlFlags);
        Assert.Equal(position, Position(arc.Hero));
        arc.Press(PadState.Down);
        Assert.Equal((690d, 375.8125d, 32d), Position(arc.Hero));
        Assert.Null(state.InteractLatchEntity);
        Assert.False(director.IsOpen);
        Assert.Equal(0u, state.PlayerControlFlags);

        var wait = arc.Trace.Where(step => step is { Slot: B, ProgramStart: 220 }).ToArray();
        Assert.Equal(new[] { 0, 1, 2, 3, 4, 5, 6, 64, 65, 66 }, wait.Select(step => step.Frame));
        Assert.All(wait, step => Assert.Equal((220, 0x37), (step.Pc, step.Opcode)));
        int remaining = callsToPause - wait.Length + passesFromPauseToTest;
        Assert.Equal(0u, state.GetFlag(dogRelay) & dogRelayMask);
        int waitStart = arc.Frame;
        for (int tick = 0; tick < remaining && !arc.Has(B, 252, 0x06) && !arc.Has(B, 246, 0x05); tick++)
        {
            arc.OneFrame();
            Assert.Null(state.InteractLatchEntity);
            Assert.False(director.IsOpen);
            Assert.Equal(0u, state.PlayerControlFlags);
        }

        var tail = arc.Trace.Where(step => step is { Slot: B, ProgramStart: 220 } && step.Frame >= waitStart).ToArray();
        output.WriteLine($"Neutral wait through sample {arc.Frame}, hero {Position(arc.Hero)}: "
            + string.Join("; ", tail.Select(step => $"{step.Frame}:{step.Pc}/{step.Opcode:X2}")));
        Assert.Contains(tail, step => step is { Frame: 78, Pc: 222, Opcode: 0x00 });
        Assert.Equal(new[] { 223, 225, 233, 252, 255, 223 },
            tail.Where(step => step.Frame == 81).Select(step => step.Pc));
        Assert.Contains(tail, step => step is { Frame: 81, Pc: 252, Opcode: 0x06 });
        Assert.DoesNotContain(tail, step => step.Pc is 236 or 246);
        Assert.Equal(82, arc.Frame);
        Assert.Equal((690d, 376.21875d, 32d), Position(arc.Hero));
        Assert.Equal(0u, state.GetFlag(dogRelay) & dogRelayMask);
        Assert.Equal(serial + 1, director.OpenSerial);
        ArcInstruction[] legacyTake =
        [
            new(contact, F, signPc, signPc, 0x0d, EventTraceKind.Implemented),
            new(contact, F, signPc, signPc + 3, 0xff, EventTraceKind.End)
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

        Assert.Contains(arc.Trace, step => step is { Frame: 0, Slot: A, ProgramStart: 72, Pc: 74, Opcode: 0x05 });
        Assert.Equal(new[] { 128, 207, 220, 260, 315, 320, 325, 348 },
            arc.Trace.Where(step => step is { Frame: 0, Slot: B }).Select(step => step.Pc));
        Assert.Contains(arc.Trace, step => step is { Frame: 0, Slot: B, Pc: 320, Opcode: 0x55 });
        Assert.Equal(0x10, cells.GetGroundProperty(45, 11));
        Assert.DoesNotContain(arc.Trace, step => step.Opcode is 0x2d or 0x53);
        Assert.Equal(gameFlags, state.GameFlags);
        Assert.Equal(temporaryFlags.Select((word, i) => i == ((switchFlag & 0x7fff) >> 5) ? word | switchMask : word),
            state.TemporaryFlags);
        Assert.Empty(arc.SkippedOrExceeded);
        Assert.Equal(83, frames.Count);
        output.WriteLine($"map16-sign5-trace={Digest(arc.Trace.Where(step => !legacyTake.Contains(step)).ToArray())}");
        output.WriteLine($"map16-sign5-frames={Digest(frames)}");
    }

    [Fact]
    public void Map16AlignedSouthPadApproachMatchesLegacy() =>
        AssertMatchesLegacy(
            ReplaySouthApproach(276, facingHero: 0, observeNeutralWait: false, native: true),
            ReplaySouthApproach(276, facingHero: 0, observeNeutralWait: false, native: false));

    [Fact]
    public void Map16OffAxisSouthPadApproachMatchesLegacyThroughTheNeutralWait() =>
        AssertMatchesLegacy(
            ReplaySouthApproach(282, facingHero: 0x1e, observeNeutralWait: true, native: true),
            ReplaySouthApproach(282, facingHero: 0x1e, observeNeutralWait: true, native: false));

    private Replay ReplaySouthApproach(int arrivalX, uint facingHero, bool observeNeutralWait, bool native)
    {
        const int signRecord = 3, signProgram = 130, signPc = 572;
        const int approachBudget = 18, dialogueBudget = 600, maxNeutralWait = 15;
        const int A = ScriptHelper.ProgramALoad, B = ScriptHelper.ProgramBMap, F = ScriptHelper.ProgramFInteract;
        const uint switchFlag = 0x80b5, switchMask = 1u << (int)(switchFlag & 31);
        var export = DialogueTestAssets.FindExportRoot();
        var (document, _) = DialogueTestAssets.LoadExportedMap(export, 16);
        Assert.Equal(signPc, document.EventCodesFTable[signProgram & 0x7f]);
        Assert.Equal(new[] { 0x0d, 0x28, 0, 0xff }, document.Codes[signPc..(signPc + 4)]);

        using var arc = new ArcRun(new ArcSpec("Map16-SouthSign3", "Overworld", "Overworld 3,3-16", [],
            0, 0, 0, approachBudget + 1 + dialogueBudget + 2 + (observeNeutralWait ? maxNeutralWait : 0),
            RealController: true, Prefabs: true,
            Arrival: new ArcArrival(arrivalX << 16, 287 << 16, 64 << 16, GameState.ResetAnimationId, 0)),
            beforeInitialize: world =>
                world.Game!.AssetContentManager.RegisterAssetLoader(typeof(TileSetData), new AssetLoader<TileSetData>()),
            exportRoot: export);
        if (!native)
        {
            arc.ConfigureImmediateDialogueDispatch(native: false);
        }

        Assert.Equal(((double)arrivalX, 287d, 64d), Position(arc.Hero));
        var sign = Assert.IsType<EntityScriptProxy>(arc.EntityByRecord(signRecord));
        Assert.Equal((276d, 264d, 64d), Position(sign));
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
        Assert.Equal(0u, state.GetFlag(switchFlag) & switchMask);
        Assert.Null(state.InteractLatchEntity);
        Assert.False(director.IsOpen);
        Assert.Equal(0u, state.PlayerControlFlags);

        var frames = new List<byte[]> { SampleFrame(arc, sign, cells, controller, serial) };
        arc.OnFrame = () =>
        {
            Assert.Equal(0u, state.PlayerControlFlags & ~Control.MenuOpen);
            Assert.False(WarpDirector.Instance.HasPendingArrival);
            Assert.False(WarpDirector.Instance.IsTransitionInProgress);
            Assert.Null(arc.EntityByRecord(0));
            Assert.Same(sign, arc.EntityByRecord(signRecord));
            Assert.Equal((0u, 0u), (sign.CurrentDirection, sign.TargetDirection));
            frames.Add(SampleFrame(arc, sign, cells, controller, serial));
        };
        arc.HoldDirections(PadState.Up);
        for (int tick = 0; tick < approachBudget; tick++)
        {
            arc.OneFrame();
            var motion = controller.LastContact;
            output.WriteLine($"Sample {arc.Frame}: {Position(arc.Hero)}, contact {arc.Hero.XCollisionEntity?.EntityRefId}, "
                + $"H2 {motion.RequestedH2Amount} -> {motion.ActualH2Amount}, curtailed {motion.H1Curtailed}/{motion.H2Curtailed}, "
                + $"control 0x{state.PlayerControlFlags:X}, open={director.IsOpen}.");
            if (arc.Hero.XCollisionEntity is not null || motion.H1Curtailed || motion.H2Curtailed
                || director.IsOpen || state.PlayerControlFlags != 0 || WarpDirector.Instance.HasPendingArrival)
            {
                break;
            }
        }

        arc.ReleaseDirections();
        int contact = arc.Frame;
        var position = Position(arc.Hero);
        Assert.True(ReferenceEquals(sign, arc.Hero.XCollisionEntity), arc.StuckMessage("the first obstacle is sign 3"));
        Assert.Equal(6, contact);
        Assert.Equal(((double)arrivalX, 279d, 64d), position);
        Assert.Equal((11, 17, 4), (arc.Hero.TileX, arc.Hero.TileY, arc.Hero.TileZ));
        Assert.Same(sign.OwnerEntity, controller.LastContact.H2Obstacle);
        Assert.Null(controller.LastContact.H1Obstacle);
        Assert.True(controller.LastContact.H2Curtailed);
        Assert.False(controller.LastContact.H1Curtailed);
        Assert.Equal((-1.625f, -0.6875f),
            (controller.LastContact.RequestedH2Amount, controller.LastContact.ActualH2Amount));
        Assert.Equal(blocks + 1, arc.Hero.EntityBlockCount);
        Assert.Equal(EntityStatus.Normal, sign.Status);
        Assert.Null(state.InteractLatchEntity);
        Assert.False(director.IsOpen);
        Assert.Equal(serial, director.OpenSerial);
        Assert.Equal(0u, state.PlayerControlFlags);
        Assert.DoesNotContain(arc.Trace, step => step.Slot == F);
        uint directionToHero = ScriptHelper.GetDirectionToTarget(arc.Hero.PosX - sign.PosX, arc.Hero.PosY - sign.PosY);
        Assert.Equal((0u, 0u, facingHero), (sign.CurrentDirection, sign.TargetDirection, directionToHero));

        var shared = Assert.IsType<DialogueAsset>(arc.Runner.SharedDialogueAsset);
        Assert.True(shared.TryGetLineText("line:Shared_S040_p0", out var rawPage));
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

        int closeDeadline = arc.Frame + dialogueBudget;
        arc.RunUntilPressingTheButtonOnEveryDialogueFrame(
            () => !director.IsOpen || arc.Frame >= closeDeadline, "the sign 3 menu closes from the pad");
        Assert.False(director.IsOpen, arc.StuckMessage("the sign 3 menu closes within its page budget"));
        Assert.Equal(95, arc.Frame);
        Assert.Equal(0u, state.PlayerControlFlags);
        arc.OneFrame();
        Assert.Equal(0u, state.PlayerControlFlags);
        Assert.Equal(position, Position(arc.Hero));
        arc.Press(PadState.Down);
        Assert.Equal(((double)arrivalX, 279.8125d, 64d), Position(arc.Hero));
        Assert.Null(state.InteractLatchEntity);
        Assert.False(director.IsOpen);
        Assert.Equal(serial + 1, director.OpenSerial);
        Assert.Equal(0u, state.PlayerControlFlags);

        Assert.Contains(arc.Trace, step => step is { Frame: 0, Slot: A, ProgramStart: 72, Pc: 74, Opcode: 0x05 });
        Assert.Equal(switchMask, state.GetFlag(switchFlag) & switchMask);
        Assert.Equal(new[] { 128, 207, 220, 260, 315, 320, 325, 348 },
            arc.Trace.Where(step => step is { Frame: 0, Slot: B }).Select(step => step.Pc));
        Assert.Equal(0x10, cells.GetGroundProperty(45, 11));
        var wait = arc.Trace.Where(step => step is { Slot: B, ProgramStart: 220 }).ToArray();
        Assert.Equal(new[] { 0, 1, 2, 3, 4, 5, 6, 94, 95, 96 }, wait.Select(step => step.Frame));
        Assert.All(wait, step => Assert.Equal((220, 0x37), (step.Pc, step.Opcode)));
        if (observeNeutralWait)
        {
            const int callsToPause = 22, passesFromPauseToTest = 3;
            const uint dogRelay = 0x01c6, dogRelayMask = 1u << (int)(dogRelay & 31);
            Assert.Equal(0u, state.GetFlag(dogRelay) & dogRelayMask);
            int remaining = callsToPause - wait.Length + passesFromPauseToTest;
            Assert.Equal(maxNeutralWait, remaining);
            int waitStart = arc.Frame;
            for (int tick = 0; tick < remaining && !arc.Has(B, 252, 0x06) && !arc.Has(B, 246, 0x05); tick++)
            {
                arc.OneFrame();
                Assert.Null(state.InteractLatchEntity);
                Assert.False(director.IsOpen);
                Assert.Equal(0u, state.PlayerControlFlags);
            }

            var tail = arc.Trace.Where(step => step.Slot == B && step.ProgramStart == 220 && step.Frame >= waitStart)
                .ToArray();
            output.WriteLine($"Neutral wait through sample {arc.Frame}, hero {Position(arc.Hero)}: "
                + string.Join("; ", tail.Select(step => $"{step.Frame}:{step.Pc}/{step.Opcode:X2}")));
            Assert.True(arc.Has(B, 252, 0x06), arc.StuckMessage("the map 16 dog relay clears after the neutral wait"));
            Assert.Contains(tail, step => step is { Frame: 108, Pc: 222, Opcode: 0x00 });
            Assert.Equal(new[] { 223, 225, 233, 252, 255, 223 },
                tail.Where(step => step.Frame == 111).Select(step => step.Pc));
            Assert.DoesNotContain(tail, step => step.Pc is 236 or 246);
            Assert.Equal(112, arc.Frame);
            Assert.Equal(((double)arrivalX, 280.21875d, 64d), Position(arc.Hero));
            Assert.Equal(0u, state.GetFlag(dogRelay) & dogRelayMask);
            Assert.Equal(serial + 1, director.OpenSerial);
        }

        ArcInstruction[] legacyTake =
        [
            new(contact, F, signPc, signPc, 0x0d, EventTraceKind.Implemented),
            new(contact, F, signPc, signPc + 3, 0xff, EventTraceKind.End)
        ];
        var executedF = arc.Trace.Where(step => step.Slot == F);
        if (native)
        {
            Assert.Empty(executedF);
        }
        else
        {
            Assert.Equal(legacyTake, executedF);
        }

        Assert.DoesNotContain(arc.Trace, step => step.Opcode is 0x2d or 0x53);
        Assert.Null(arc.EntityByRecord(0));
        Assert.False(WarpDirector.Instance.HasPendingArrival);
        Assert.Equal(gameFlags, state.GameFlags);
        Assert.Equal(temporaryFlags.Select((word, i) => i == ((switchFlag & 0x7fff) >> 5) ? word | switchMask : word),
            state.TemporaryFlags);
        Assert.Empty(arc.SkippedOrExceeded);
        Assert.Equal(observeNeutralWait ? 113 : 98, frames.Count);
        return new Replay(arc.Trace.Where(step => !legacyTake.Contains(step)).ToArray(), frames);
    }

    [Fact]
    public void Map16WestPadApproachMatchesLegacyThroughTheNeutralWait() =>
        AssertMatchesLegacy(ReplayWestApproach(native: true), ReplayWestApproach(native: false));

    private static void AssertMatchesLegacy(Replay native, Replay legacy)
    {
        Assert.Equal(legacy.Trace, native.Trace);
        Assert.Equal(legacy.Frames.Count, native.Frames.Count);
        for (int sample = 0; sample < legacy.Frames.Count; sample++)
        {
            Assert.True(legacy.Frames[sample].SequenceEqual(native.Frames[sample]),
                $"Native and legacy state diverged at sample {sample}.");
        }
    }

    private Replay ReplayWestApproach(bool native)
    {
        const int signRecord = 4, signProgram = 131, signPc = 576;
        const int approachBudget = 18, dialogueBudget = 600, waitBudget = 16;
        const int A = ScriptHelper.ProgramALoad, B = ScriptHelper.ProgramBMap, F = ScriptHelper.ProgramFInteract;
        const int switchFlag = 0x00b5;
        const uint switchMask = 1u << (switchFlag & 31);
        const uint dogRelay = 0x01c6, dogRelayMask = 1u << (int)(dogRelay & 31);
        var export = DialogueTestAssets.FindExportRoot();
        var (document, _) = DialogueTestAssets.LoadExportedMap(export, 16);
        Assert.Equal(signPc, document.EventCodesFTable[signProgram & 0x7f]);
        Assert.Equal(new[] { 0x0d, 0x29, 0, 0xff }, document.Codes[signPc..(signPc + 4)]);
        Assert.Equal(new[] { 128, 220, 260, 320 }, document.EventCodesBTable[1..5]);

        using var arc = new ArcRun(new ArcSpec("Map16-WestSign", "Overworld", "Overworld 3,3-16", [],
            0, 0, 0, approachBudget + 1 + dialogueBudget + 2 + waitBudget, RealController: true, Prefabs: true,
            Arrival: new ArcArrival(246 << 16, 824 << 16, 16 << 16, GameState.ResetAnimationId, 0)),
            beforeInitialize: world =>
                world.Game!.AssetContentManager.RegisterAssetLoader(typeof(TileSetData), new AssetLoader<TileSetData>()),
            exportRoot: export);
        if (!native)
        {
            arc.ConfigureImmediateDialogueDispatch(native: false);
        }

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
        var frames = new List<byte[]> { SampleFrame(arc, sign, cells, controller, serial) };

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
            frames.Add(SampleFrame(arc, sign, cells, controller, serial));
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

        Assert.DoesNotContain(arc.Trace, step => step is { Slot: B, ProgramStart: 220, Pc: not 220 });
        Assert.Equal(0u, state.GetFlag(dogRelay) & dogRelayMask);
        for (int tick = 0; tick < waitBudget && !arc.Has(B, 252, 0x06) && !arc.Has(B, 246, 0x05); tick++)
        {
            arc.OneFrame();
            Assert.Null(state.InteractLatchEntity);
            Assert.Equal(0u, state.PlayerControlFlags);
            Assert.False(director.IsOpen);
        }

        var waitTail = arc.Trace.Where(step => step is { Slot: B, ProgramStart: 220, Frame: >= 103 }).ToArray();
        output.WriteLine($"{(native ? "Native" : "Legacy")} wait through sample {arc.Frame}, hero {Position(arc.Hero)}: "
            + string.Join("; ", waitTail.Select(step => $"{step.Frame}:{step.Pc}/{step.Opcode:X2}")));
        Assert.True(arc.Has(B, 252, 0x06), arc.StuckMessage("the map 16 dog relay clears after the neutral wait"));
        Assert.Contains(waitTail, step => step is { Frame: 115, Pc: 222, Opcode: 0x00 });
        Assert.Equal(new[] { 223, 225, 233, 252, 255, 223 },
            waitTail.Where(step => step.Frame == 118).Select(step => step.Pc));
        Assert.DoesNotContain(waitTail, step => step.Pc is 236 or 246);
        Assert.Equal(119, arc.Frame);
        Assert.Equal((253.171875d, 824d, 16d), Position(arc.Hero));
        Assert.Equal(0u, state.GetFlag(dogRelay) & dogRelayMask);

        ArcInstruction[] legacyTake =
        [
            new(5, F, signPc, signPc, 0x0d, EventTraceKind.Implemented),
            new(5, F, signPc, signPc + 3, 0xff, EventTraceKind.End)
        ];
        var executedF = arc.Trace.Where(step => step.Slot == F);
        if (native)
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
        Assert.Equal(gameFlags, state.GameFlags);
        Assert.Equal(temporaryFlags.Select((word, i) => i == (switchFlag >> 5) ? word | switchMask : word),
            state.TemporaryFlags);
        Assert.Empty(arc.SkippedOrExceeded);
        Assert.Equal(arc.Frame + 1, frames.Count);
        return new Replay(arc.Trace.Where(step => !legacyTake.Contains(step)).ToArray(), frames);
    }

    private static byte[] SampleFrame(ArcRun arc, EntityScriptProxy sign, CellStore cells,
        CharacterControllerComponent controller, long serial)
    {
        var state = ArcRun.State;
        var director = DialogueDirector.Instance;
        var motion = controller.LastContact;
        return JsonSerializer.SerializeToUtf8Bytes(new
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

    private static string Digest<T>(T value) =>
        Convert.ToHexString(SHA256.HashData(JsonSerializer.SerializeToUtf8Bytes(value)));

    private static object SampleActor(EntityScriptProxy actor) => new
    {
        actor.EntityRefId, actor.SpriteType, actor.Status, actor.PosX, actor.PosY, actor.PosZ, actor.FloorHeight,
        actor.TargetAnimationId, actor.CurrentDirection, actor.TargetDirection, actor.MapEventProgramId,
        Contact = actor.XCollisionEntity?.EntityRefId, actor.EntityBlockCount
    };

    private sealed record Replay(ArcInstruction[] Trace, IReadOnlyList<byte[]> Frames);

    private static (double X, double Y, double Z) Position(EntityScriptProxy entity) =>
        (entity.PosX / 65536d, entity.PosY / 65536d, entity.PosZ / 65536d);
}
