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
using Alundra.Maps;
using Alundra.Physics;
using Alundra.Session;
using Alundra.Tests.Audio;
using Alundra.Tests.Support;
using Alundra.Transitions;
using CasaEngine.Engine.Geometry;
using CasaEngine.Framework.Assets;
using CasaEngine.Framework.Assets.TileMap;
using CasaEngine.Framework.Dialogue.Assets;
using CasaEngine.Framework.Dialogue.Yarn;
using CasaEngine.Framework.Scene.Entities.Components;
using Microsoft.Xna.Framework;
using Xunit;
using Xunit.Abstractions;
using Control = Alundra.Session.GameState.PlayerControlBits;

namespace Alundra.Tests.Arcs;

[Collection(MusicPlayerSingletonCollection.Name)]
public sealed class Map12SignQualificationTests(ITestOutputHelper output)
{
    [Fact]
    public void Map12EastPadApproachReachesCorridorLimitWithoutContact()
    {
        const int signRecord = 2, signProgram = 130, signPc = 836;
        const int approachBudget = 18;
        const int A = ScriptHelper.ProgramALoad, B = ScriptHelper.ProgramBMap, C = ScriptHelper.ProgramCTick,
            F = ScriptHelper.ProgramFInteract;
        const double corridorLimit = 944d, maxWestStep = 2.4375d;
        const uint ambientFlag = 0x0585, ambientMask = 1u << (int)(ambientFlag & 31);
        var export = DialogueTestAssets.FindExportRoot();
        var (document, _) = DialogueTestAssets.LoadExportedMap(export, 12);
        Assert.Equal(signPc, document.EventCodesFTable[signProgram & 0x7f]);
        Assert.Equal(new[] { 0x0d, 0x23, 0, 0xff }, document.Codes[signPc..(signPc + 4)]);

        using var arc = new ArcRun(new ArcSpec("Map12-EastSign2", "Overworld", "Overworld 2,3-12", [],
            0, 0, 0, approachBudget, RealController: true, Prefabs: true,
            Arrival: new ArcArrival(955 << 16, 558 << 16, 96 << 16, GameState.ResetAnimationId, 0)),
            beforeInitialize: world =>
                world.Game!.AssetContentManager.RegisterAssetLoader(typeof(TileSetData), new AssetLoader<TileSetData>()),
            exportRoot: export);
        Assert.Equal((955d, 558d, 96d), Position(arc.Hero));
        var sign = Assert.IsType<EntityScriptProxy>(arc.EntityByRecord(signRecord));
        Assert.Equal((924d, 552d, 96d), Position(sign));
        Assert.Equal((signProgram, EntityStatus.Loaded), (sign.ProgramIndexes[F], sign.Status));
        var controller = Assert.IsType<CharacterControllerComponent>(arc.Hero.Controller);
        var director = DialogueDirector.Instance;
        long serial = director.OpenSerial;
        var state = ArcRun.State;
        var gameFlags = state.GameFlags.ToArray();
        var temporaryFlags = state.TemporaryFlags.ToArray();
        var portals = ((IScriptHost)arc.Proxy).Portals;
        var portalFlags = portals.Select(portal => portal.Flags).ToArray();
        var cells = Assert.IsType<CellStore>(arc.Proxy.CellMutator);
        int cellWrites = 0;
        cells.CellsMutated += indices => cellWrites += indices.Count;
        var actors = arc.Entities.ToArray();
        arc.OnFrame = () =>
        {
            Assert.Empty(arc.Entities.Except(actors));
            Assert.False(WarpDirector.Instance.HasPendingArrival);
            Assert.False(WarpDirector.Instance.IsTransitionInProgress);
            Assert.Equal(gameFlags, state.GameFlags);
            Assert.Equal(temporaryFlags, state.TemporaryFlags);
            Assert.Equal(portalFlags, portals.Select(portal => portal.Flags));
        };
        Assert.Null(arc.EntityByRecord(0));
        Assert.Null(arc.EntityByRecord(19));
        Assert.Equal(0u, state.GetFlag(ambientFlag) & ambientMask);
        Assert.Null(state.InteractLatchEntity);
        Assert.False(director.IsOpen);
        Assert.Equal(0u, state.PlayerControlFlags);

        arc.HoldDirections(PadState.Left);
        for (int tick = 0; tick < approachBudget && Position(arc.Hero).X - maxWestStep >= corridorLimit; tick++)
        {
            arc.OneFrame();
            var motion = controller.LastContact;
            output.WriteLine($"Sample {arc.Frame}: {Position(arc.Hero)}, contact {arc.Hero.XCollisionEntity?.EntityRefId}, "
                + $"H1 {motion.RequestedH1Amount} -> {motion.ActualH1Amount}, curtailed {motion.H1Curtailed}/{motion.H2Curtailed}, "
                + $"control 0x{state.PlayerControlFlags:X}, open={director.IsOpen}.");
            Assert.InRange(motion.RequestedH1Amount, -(float)maxWestStep, 0f);
            if (arc.Hero.XCollisionEntity is not null || motion.H1Curtailed || motion.H2Curtailed
                || director.IsOpen || state.PlayerControlFlags != 0
                || WarpDirector.Instance.HasPendingArrival || WarpDirector.Instance.IsTransitionInProgress)
            {
                break;
            }
        }

        arc.ReleaseDirections();
        var position = Position(arc.Hero);
        Assert.Equal(5, arc.Frame);
        Assert.Equal((944.03125d, 558d, 96d), position);
        Assert.Equal((39, 34, 6), (arc.Hero.TileX, arc.Hero.TileY, arc.Hero.TileZ));
        Assert.True(position.X - maxWestStep < corridorLimit);
        Assert.Null(arc.Hero.XCollisionEntity);
        Assert.Null(controller.LastContact.H1Obstacle);
        Assert.Null(controller.LastContact.H2Obstacle);
        Assert.False(controller.LastContact.H1Curtailed);
        Assert.False(controller.LastContact.H2Curtailed);
        Assert.Null(state.InteractLatchEntity);
        Assert.False(director.IsOpen);
        Assert.Equal(serial, director.OpenSerial);
        Assert.Equal(0u, state.PlayerControlFlags);
        Assert.DoesNotContain(arc.Trace, step => step.Slot is A or F || step.Opcode is 0x2d or 0x53 or 0x8b);
        Assert.Equal(new[] { 68, 192, 272, 328, 368, 404, 528 },
            arc.Trace.Where(step => step.Slot == B).Select(step => step.ProgramStart).Distinct());
        AssertPath(B, 68, 68, 70, 77, 105, 112, 132, 139, 142, 145, 150, 173);
        AssertPath(B, 192, 192, 269);
        AssertPath(B, 272, 272, 327);
        AssertPath(B, 328, 328);
        AssertPath(B, 368, 368, 370, 377);
        AssertPath(B, 404, 404, 406, 413, 441, 448, 468, 475, 478, 481, 486, 509);
        AssertPath(B, 528, 528, 531, 536, 539, 540, 542, 555, 564, 567, 576, 579, 588, 591);
        Assert.Contains(arc.Trace, step => step is { Frame: 0, Slot: B, Pc: 536, Opcode: 0x06 });
        Assert.Equal(0u, state.GetFlag(ambientFlag) & ambientMask);
        Assert.Equal(0, cellWrites);
        AssertPath(C, 780, 780, 781, 782, 792);
        Assert.Equal(new[] { (0, 528), (0, 531), (2, 142), (2, 145), (2, 478), (2, 481) },
            arc.Trace.Where(step => step.Kind == EventTraceKind.Degraded).Select(step => (step.Frame, step.Pc)));
        Assert.Empty(arc.SkippedOrExceeded);

        void AssertPath(int slot, int start, params int[] pcs) =>
            Assert.Equal(pcs, arc.Trace.Where(step => step.Slot == slot && step.ProgramStart == start)
                .Select(step => step.Pc).Distinct());
    }

    [Fact]
    public void Map12EastPadOneBoundedStepReadsSign2()
    {
        const int signRecord = 2, signProgram = 130, signPc = 836;
        const int approachBudget = 6, dialogueBudget = 600;
        const int A = ScriptHelper.ProgramALoad, B = ScriptHelper.ProgramBMap, C = ScriptHelper.ProgramCTick,
            F = ScriptHelper.ProgramFInteract;
        const float corridorEnd = 944.03125f, westStep = 2.4375f, fullStepEnd = corridorEnd - westStep;
        const uint ambientFlag = 0x0585, ambientMask = 1u << (int)(ambientFlag & 31);
        const string expectation = "ALUNDRA_MAP12_SIGN2_EXPECT_NATIVE";
        bool expectNative = Environment.GetEnvironmentVariable(expectation) switch
        {
            null or "0" => false,
            "1" => true,
            _ => throw new InvalidOperationException($"{expectation} must be 0 (legacy) or 1 (native).")
        };
        var export = DialogueTestAssets.FindExportRoot();
        var (document, _) = DialogueTestAssets.LoadExportedMap(export, 12);
        Assert.Equal(signPc, document.EventCodesFTable[signProgram & 0x7f]);
        Assert.Equal(new[] { 0x0d, 0x23, 0, 0xff }, document.Codes[signPc..(signPc + 4)]);

        using var arc = new ArcRun(new ArcSpec("Map12-EastSign2Contact", "Overworld", "Overworld 2,3-12", [],
            0, 0, 0, approachBudget + 1 + dialogueBudget + 2, RealController: true, Prefabs: true,
            Arrival: new ArcArrival(955 << 16, 558 << 16, 96 << 16, GameState.ResetAnimationId, 0)),
            beforeInitialize: world =>
                world.Game!.AssetContentManager.RegisterAssetLoader(typeof(TileSetData), new AssetLoader<TileSetData>()),
            exportRoot: export);
        var sign = Assert.IsType<EntityScriptProxy>(arc.EntityByRecord(signRecord));
        var controller = Assert.IsType<CharacterControllerComponent>(arc.Hero.Controller);
        var host = (IScriptHost)arc.Proxy;
        var field = Assert.IsType<CellsCollisionField>(arc.RealWorld?.CollisionField);
        var probe = Assert.IsType<MovementObstacleProbe>(arc.RealWorld?.MovementObstacleProbe);
        var director = DialogueDirector.Instance;
        long serial = director.OpenSerial;
        var state = ArcRun.State;
        var gameFlags = state.GameFlags.ToArray();
        var temporaryFlags = state.TemporaryFlags.ToArray();
        var portalFlags = host.Portals.Select(portal => portal.Flags).ToArray();
        var cells = Assert.IsType<CellStore>(arc.Proxy.CellMutator);
        int cellWrites = 0;
        cells.CellsMutated += indices => cellWrites += indices.Count;
        Assert.Null(arc.EntityByRecord(0));
        Assert.Null(arc.EntityByRecord(19));
        Assert.Equal(0u, state.GetFlag(ambientFlag) & ambientMask);
        var actors = arc.Entities.ToArray();
        var frames = new List<byte[]> { SampleFrame(arc, sign, controller, serial, cellWrites) };
        arc.OnFrame = () =>
        {
            Assert.Empty(arc.Entities.Except(actors));
            Assert.False(WarpDirector.Instance.HasPendingArrival);
            Assert.False(WarpDirector.Instance.IsTransitionInProgress);
            Assert.Equal(gameFlags, state.GameFlags);
            Assert.Equal(temporaryFlags, state.TemporaryFlags);
            Assert.Equal(portalFlags, host.Portals.Select(portal => portal.Flags));
            Assert.Equal((0u, 0u), (sign.CurrentDirection, sign.TargetDirection));
            frames.Add(SampleFrame(arc, sign, controller, serial, cellWrites));
        };

        Assert.Equal((955d, 558d, 96d), Position(arc.Hero));
        Assert.Equal((signProgram, EntityStatus.Loaded), (sign.ProgramIndexes[F], sign.Status));
        AssertExtensionGeometry();

        arc.HoldDirections(PadState.Left);
        foreach (double x in new[] { 953.78125d, 951.34375d, 948.90625d, 946.46875d, corridorEnd })
        {
            arc.OneFrame();
            Assert.Equal((x, 558d, 96d), Position(arc.Hero));
            Assert.Null(arc.Hero.XCollisionEntity);
            Assert.False(controller.LastContact.H1Curtailed);
            Assert.False(controller.LastContact.H2Curtailed);
            Assert.Null(state.InteractLatchEntity);
            Assert.False(director.IsOpen);
            Assert.Equal(0u, state.PlayerControlFlags);
        }

        AssertExtensionGeometry();
        arc.OneFrame();
        arc.ReleaseDirections();
        Assert.Equal(approachBudget, arc.Frame);
        var position = Position(arc.Hero);
        Assert.Equal((944d, 558d, 96d), position);
        Assert.Same(sign, arc.Hero.XCollisionEntity);
        Assert.Same(sign.OwnerEntity, controller.LastContact.H1Obstacle);
        Assert.True(controller.LastContact.H1Curtailed);
        Assert.Null(controller.LastContact.H2Obstacle);
        Assert.False(controller.LastContact.H2Curtailed);
        Assert.Equal((-westStep, 944f - corridorEnd),
            (controller.LastContact.RequestedH1Amount, controller.LastContact.ActualH1Amount));
        Assert.Null(state.InteractLatchEntity);
        Assert.False(director.IsOpen);
        Assert.Equal(0u, state.PlayerControlFlags);
        Assert.DoesNotContain(arc.Trace, step => step.Slot == F);
        uint facingHero = ScriptHelper.GetDirectionToTarget(arc.Hero.PosX - sign.PosX, arc.Hero.PosY - sign.PosY);
        Assert.Equal((0u, 0u, 0x19u), (sign.CurrentDirection, sign.TargetDirection, facingHero));

        var shared = Assert.IsType<DialogueAsset>(arc.Runner.SharedDialogueAsset);
        Assert.True(shared.TryGetLineText("line:Shared_S035_p0", out var rawPage));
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
            () => !director.IsOpen || arc.Frame >= closeDeadline, "the sign 2 menu closes from the pad");
        Assert.False(director.IsOpen, arc.StuckMessage("the sign 2 menu closes within its page budget"));
        Assert.Equal(86, arc.Frame);
        Assert.Equal(0u, state.PlayerControlFlags);
        Assert.Same(sign, state.InteractLatchEntity);
        arc.OneFrame();
        Assert.Equal(position, Position(arc.Hero));
        Assert.Equal(0u, state.PlayerControlFlags);
        arc.Press(PadState.Right);
        Assert.Equal(88, arc.Frame);
        Assert.Equal((945.21875d, 558d, 96d), Position(arc.Hero));
        Assert.Equal(1.21875f, controller.LastContact.ActualH1Amount);
        Assert.Null(arc.Hero.XCollisionEntity);
        Assert.Null(state.InteractLatchEntity);
        Assert.False(director.IsOpen);
        Assert.Equal(serial + 1, director.OpenSerial);
        Assert.Equal(0u, state.PlayerControlFlags);
        ArcInstruction[] legacyTake =
        [
            new(approachBudget, F, signPc, signPc, 0x0d, EventTraceKind.Implemented),
            new(approachBudget, F, signPc, signPc + 3, 0xff, EventTraceKind.End)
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

        Assert.DoesNotContain(arc.Trace, step => step.Slot == A || step.Opcode is 0x2d or 0x53 or 0x8b);
        Assert.Equal(new[] { 68, 192, 272, 328, 368, 404, 528 },
            arc.Trace.Where(step => step.Slot == B).Select(step => step.ProgramStart).Distinct());
        AssertPath(B, 68, 68, 70, 77, 105, 112, 132, 139, 142, 145, 150, 173);
        AssertPath(B, 192, 192, 269);
        AssertPath(B, 272, 272, 327);
        var wait = arc.Trace.Where(step => step is { Slot: B, ProgramStart: 328 }).ToArray();
        Assert.Equal(new[] { 0, 1, 2, 3, 4, 5, 6, 85, 86, 87 }, wait.Select(step => step.Frame));
        Assert.All(wait, step => Assert.Equal((328, 0x37), (step.Pc, (int)step.Opcode)));
        AssertPath(B, 368, 368, 370, 377);
        AssertPath(B, 404, 404, 406, 413, 441, 448, 468, 475, 478, 481, 486, 509);
        AssertPath(B, 528, 528, 531, 536, 539, 540, 542, 555, 564, 567, 576, 579, 588, 591);
        AssertPath(C, 780, 780, 781, 782, 792);
        Assert.Contains(arc.Trace, step => step is { Frame: 0, Slot: B, Pc: 536, Opcode: 0x06 });
        Assert.Equal(0u, state.GetFlag(ambientFlag) & ambientMask);
        Assert.Equal(0, cellWrites);
        Assert.Equal(new[] { (0, 528, 0xbd), (0, 531, 0xbf), (2, 142, 0xbd), (2, 145, 0xbf),
                (2, 478, 0xbd), (2, 481, 0xbf) },
            arc.Trace.Where(step => step.Kind == EventTraceKind.Degraded)
                .Select(step => (step.Frame, step.Pc, (int)step.Opcode)));
        Assert.Empty(arc.SkippedOrExceeded);
        Assert.Equal(89, frames.Count);
        output.WriteLine($"map12-sign2-trace={Digest(arc.Trace.Where(step => !legacyTake.Contains(step)).ToArray())}");
        output.WriteLine($"map12-sign2-frames={Digest(frames)}");

        void AssertPath(int slot, int start, params int[] pcs) =>
            Assert.Equal(pcs, arc.Trace.Where(step => step.Slot == slot && step.ProgramStart == start)
                .Select(step => step.Pc).Distinct());

        void AssertExtensionGeometry()
        {
            const int one = 1 << 16;
            Assert.Equal((924d, 552d, 96d), Position(sign));
            Assert.Equal((-10 * one, -6 * one, 0, 20 * one, 14 * one, 28 * one),
                (sign.ModX, sign.ModY, sign.ModZ, sign.Width + 1, sign.Height + 1, sign.Depth + 1));
            Assert.Contains(sign, host.Collidables);
            Assert.Equal((-10 * one, -7 * one, 0, 21 * one, 15 * one, 32 * one),
                (arc.Hero.ModX, arc.Hero.ModY, arc.Hero.ModZ, arc.Hero.Width + 1, arc.Hero.Height + 1, arc.Hero.Depth + 1));
            var collision = Assert.IsType<CollisionComponent>(arc.HeroEntity.GetComponent<CollisionComponent>());
            var fixture = Assert.Single(collision.Fixtures);
            Assert.Equal(new Vector3(21, 15, 32), Assert.IsType<Box>(fixture.Shape).Size);
            var root = Assert.IsAssignableFrom<SceneComponent>(arc.HeroEntity.RootComponent);
            Assert.Equal(new Vector3(0.5f, 0.5f, 16), collision.Position - root.Position + fixture.LocalPosition);

            float flushX = (sign.PosX + sign.ModX + sign.Width + 1 - arc.Hero.ModX) / (float)one;
            Assert.Equal(0.03125f, corridorEnd - flushX);
            Assert.False(probe.TryFindObstacle(arc.HeroEntity, new Vector3(corridorEnd, 558, 96), out _));
            Assert.False(probe.TryFindObstacle(arc.HeroEntity, new Vector3(flushX, 558, 96), out _));
            Assert.True(probe.TryFindObstacle(arc.HeroEntity, new Vector3(MathF.BitDecrement(flushX), 558, 96), out var first));
            Assert.Same(sign.OwnerEntity, first);
            Assert.True(probe.TryFindObstacle(arc.HeroEntity, new Vector3(fullStepEnd, 558, 96), out var last));
            Assert.Same(sign.OwnerEntity, last);

            // Check the whole uncurtailed sweep, not just the corners at the predicted stop.
            foreach (var actor in host.Collidables.Where(actor => actor != arc.Hero && actor != sign))
            {
                Assert.False(Overlaps(actor.PosX + actor.ModX, actor.Width + 1, (int)(fullStepEnd * one) - 10 * one,
                        (int)(corridorEnd * one) + 11 * one)
                    && Overlaps(actor.PosY + actor.ModY, actor.Height + 1, 551 * one, 566 * one)
                    && Overlaps(actor.PosZ + actor.ModZ, actor.Depth + 1, 96 * one, 128 * one));
            }

            for (int x = (int)fullStepEnd - 10; x <= (int)corridorEnd + 11; x++)
            for (int y = 551; y <= 566; y++)
            {
                var point = new Vector3(x, y, 96 + controller.Settings.StepHeight);
                Assert.True(field.TrySampleGround(point, float.MaxValue, controller.Settings.WalkabilityMask, out var sample));
                Assert.True(sample.IsWalkable, $"terrain ({x}, {y}) is blocked");
                Assert.Equal(96f, sample.GroundHeight);
                Assert.Equal(0, field.SampleRawWalkability(point));
                Assert.True(field.SampleGroundProperty(point) is 0x00 or 0x10);
            }

            static bool Overlaps(int min, int size, int sweepMin, int sweepMax) =>
                min < sweepMax && min + size > sweepMin;
        }
    }

    [Fact]
    public void Map12Sign1OffAxisSouthPadApproachMatchesLegacyThroughTheNeutralWait()
    {
        var native = ReplaySign1SouthApproach(native: true);
        var legacy = ReplaySign1SouthApproach(native: false);
        Assert.Equal(legacy.Trace, native.Trace);
        Assert.Equal(legacy.Frames.Count, native.Frames.Count);
        for (int sample = 0; sample < legacy.Frames.Count; sample++)
        {
            Assert.True(legacy.Frames[sample].SequenceEqual(native.Frames[sample]),
                $"Native and legacy state diverged at sample {sample}.");
        }
    }

    private Replay ReplaySign1SouthApproach(bool native)
    {
        const int signRecord = 1, signProgram = 129, signPc = 832;
        const int approachBudget = 18, dialogueBudget = 600, callsToPause = 22;
        const int waitPc = 328, pausePc = 330, maxNeutralWait = 12;
        const double corridorLimit = 358d, maxNorthStep = 1.625d;
        const int A = ScriptHelper.ProgramALoad, B = ScriptHelper.ProgramBMap, C = ScriptHelper.ProgramCTick,
            F = ScriptHelper.ProgramFInteract;
        const uint ambientFlag = 0x0585, ambientMask = 1u << (int)(ambientFlag & 31);
        var export = DialogueTestAssets.FindExportRoot();
        var (document, _) = DialogueTestAssets.LoadExportedMap(export, 12);
        Assert.Equal(signPc, document.EventCodesFTable[signProgram & 0x7f]);
        Assert.Equal(new[] { 0x0d, 0x22, 0, 0xff }, document.Codes[signPc..(signPc + 4)]);
        Assert.Equal(new[] { 68, 192, 272, 328, 368, 404, 528 }, document.EventCodesBTable[1..8]);
        Assert.Equal(new[] { 0x37, 0x14, 0x00 }, document.Codes[waitPc..(pausePc + 1)]);

        using var arc = new ArcRun(new ArcSpec("Map12-SouthSign1", "Overworld", "Overworld 2,3-12", [],
            0, 0, 0, approachBudget + 1 + dialogueBudget + 2 + maxNeutralWait, RealController: true, Prefabs: true,
            Arrival: new ArcArrival(186 << 16, 367 << 16, 96 << 16, GameState.ResetAnimationId, 0)),
            beforeInitialize: world =>
                world.Game!.AssetContentManager.RegisterAssetLoader(typeof(TileSetData), new AssetLoader<TileSetData>()),
            exportRoot: export);
        if (!native)
        {
            arc.ConfigureImmediateDialogueDispatch(native: false);
        }

        Assert.Equal((186d, 367d, 96d), Position(arc.Hero));
        var sign = Assert.IsType<EntityScriptProxy>(arc.EntityByRecord(signRecord));
        Assert.Equal((180d, 344d, 96d), Position(sign));
        Assert.Equal((signProgram, EntityStatus.Loaded), (sign.ProgramIndexes[F], sign.Status));
        var controller = Assert.IsType<CharacterControllerComponent>(arc.Hero.Controller);
        var director = DialogueDirector.Instance;
        long serial = director.OpenSerial;
        var state = ArcRun.State;
        var gameFlags = state.GameFlags.ToArray();
        var temporaryFlags = state.TemporaryFlags.ToArray();
        var portals = ((IScriptHost)arc.Proxy).Portals;
        var portalFlags = portals.Select(portal => portal.Flags).ToArray();
        var cells = Assert.IsType<CellStore>(arc.Proxy.CellMutator);
        int cellWrites = 0;
        cells.CellsMutated += indices => cellWrites += indices.Count;
        var actors = arc.Entities.ToArray();
        Assert.Null(arc.EntityByRecord(0));
        Assert.Null(arc.EntityByRecord(19));
        Assert.Equal(0u, state.GetFlag(ambientFlag) & ambientMask);
        var frames = new List<byte[]> { SampleFrame(arc, sign, controller, serial, cellWrites) };
        arc.OnFrame = () =>
        {
            Assert.Empty(arc.Entities.Except(actors));
            Assert.False(WarpDirector.Instance.HasPendingArrival);
            Assert.False(WarpDirector.Instance.IsTransitionInProgress);
            Assert.Equal(gameFlags, state.GameFlags);
            Assert.Equal(temporaryFlags, state.TemporaryFlags);
            Assert.Equal(portalFlags, portals.Select(portal => portal.Flags));
            Assert.Equal((0u, 0u), (sign.CurrentDirection, sign.TargetDirection));
            frames.Add(SampleFrame(arc, sign, controller, serial, cellWrites));
        };
        Assert.Null(state.InteractLatchEntity);
        Assert.False(director.IsOpen);
        Assert.Equal(0u, state.PlayerControlFlags);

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
                || director.IsOpen || state.PlayerControlFlags != 0
                || WarpDirector.Instance.HasPendingArrival || WarpDirector.Instance.IsTransitionInProgress)
            {
                break;
            }
        }

        arc.ReleaseDirections();
        int contact = arc.Frame;
        var position = Position(arc.Hero);
        Assert.True(ReferenceEquals(sign, arc.Hero.XCollisionEntity), arc.StuckMessage("the first obstacle is sign 1"));
        Assert.Equal(6, contact);
        Assert.Equal((186d, 359d, 96d), position);
        Assert.Equal((7, 22, 6), (arc.Hero.TileX, arc.Hero.TileY, arc.Hero.TileZ));
        Assert.Same(sign.OwnerEntity, controller.LastContact.H2Obstacle);
        Assert.Null(controller.LastContact.H1Obstacle);
        Assert.True(controller.LastContact.H2Curtailed);
        Assert.False(controller.LastContact.H1Curtailed);
        Assert.Equal((-1.625f, -0.6875f),
            (controller.LastContact.RequestedH2Amount, controller.LastContact.ActualH2Amount));
        Assert.Null(state.InteractLatchEntity);
        Assert.False(director.IsOpen);
        Assert.Equal(0u, state.PlayerControlFlags);
        Assert.DoesNotContain(arc.Trace, step => step.Slot == F);
        uint facingHero = ScriptHelper.GetDirectionToTarget(arc.Hero.PosX - sign.PosX, arc.Hero.PosY - sign.PosY);
        Assert.Equal((0u, 0u, 0x1eu), (sign.CurrentDirection, sign.TargetDirection, facingHero));

        var shared = Assert.IsType<DialogueAsset>(arc.Runner.SharedDialogueAsset);
        Assert.True(shared.TryGetLineText("line:Shared_S034_p0", out var rawPage));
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
            () => !director.IsOpen || arc.Frame >= closeDeadline, "the sign 1 menu closes from the pad");
        Assert.False(director.IsOpen, arc.StuckMessage("the sign 1 menu closes within its page budget"));
        Assert.Equal(71, arc.Frame);
        Assert.Equal(0u, state.PlayerControlFlags);
        arc.OneFrame();
        Assert.Equal(0u, state.PlayerControlFlags);
        Assert.Equal(position, Position(arc.Hero));
        arc.Press(PadState.Down);
        Assert.Equal((186d, 359.8125d, 96d), Position(arc.Hero));
        Assert.Null(state.InteractLatchEntity);
        Assert.False(director.IsOpen);
        Assert.Equal(serial + 1, director.OpenSerial);
        Assert.Equal(0u, state.PlayerControlFlags);

        var wait = arc.Trace.Where(step => step is { Slot: B, ProgramStart: waitPc }).ToArray();
        Assert.All(wait, step => Assert.Equal((waitPc, 0x37), (step.Pc, step.Opcode)));
        int remaining = callsToPause - wait.Length;
        Assert.Equal(maxNeutralWait, remaining);
        for (int tick = 0; tick < remaining && !arc.Has(B, pausePc, 0x00); tick++)
        {
            arc.OneFrame();
            Assert.Null(state.InteractLatchEntity);
            Assert.False(director.IsOpen);
            Assert.Equal(0u, state.PlayerControlFlags);
        }

        Assert.Contains(arc.Trace, step => step is { Frame: 84, Slot: B, ProgramStart: waitPc,
            Pc: pausePc, Opcode: 0x00, Kind: EventTraceKind.Break });
        Assert.Equal(85, arc.Frame);
        Assert.Equal((186d, 360.21875d, 96d), Position(arc.Hero));
        Assert.Equal(serial + 1, director.OpenSerial);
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

        Assert.DoesNotContain(arc.Trace, step => step.Slot == A);
        Assert.Equal(new[] { 68, 192, 272, 328, 368, 404, 528 },
            arc.Trace.Where(step => step.Slot == B).Select(step => step.ProgramStart).Distinct());
        AssertPath(B, 68, 68, 70, 77, 105, 112, 132, 139, 154, 161, 164, 167, 172, 173);
        AssertPath(B, 192, 192, 269);
        AssertPath(B, 272, 272, 327);
        AssertPath(B, waitPc, waitPc, pausePc);
        AssertPath(B, 368, 368, 370, 377);
        AssertPath(B, 404, 404, 406, 413, 441, 448, 468, 475, 490, 497, 500, 503, 508, 509);
        AssertPath(B, 528, 528, 531, 536, 539, 540, 542, 555, 564, 567, 576, 579, 588, 591);
        Assert.Contains(arc.Trace, step => step is { Frame: 0, Slot: B, Pc: 536, Opcode: 0x06 });
        Assert.Equal(0u, state.GetFlag(ambientFlag) & ambientMask);
        Assert.Equal(0, cellWrites);
        AssertPath(C, 780, 780, 781, 782, 792);
        Assert.DoesNotContain(arc.Trace, step => step.Opcode is 0x2d or 0x53 or 0x8b);
        Assert.Equal(new[] { (0, 528), (0, 531), (2, 164), (2, 167), (2, 500), (2, 503) },
            arc.Trace.Where(step => step.Kind == EventTraceKind.Degraded).Select(step => (step.Frame, step.Pc)));
        Assert.Empty(arc.SkippedOrExceeded);
        Assert.Equal(86, frames.Count);
        return new Replay(arc.Trace.Where(step => !legacyTake.Contains(step)).ToArray(), frames);

        void AssertPath(int slot, int start, params int[] pcs) =>
            Assert.Equal(pcs, arc.Trace.Where(step => step.Slot == slot && step.ProgramStart == start)
                .Select(step => step.Pc).Distinct());
    }

    private sealed record Replay(ArcInstruction[] Trace, IReadOnlyList<byte[]> Frames);

    private static byte[] SampleFrame(ArcRun arc, EntityScriptProxy sign, CharacterControllerComponent controller,
        long serial, int cellWrites)
    {
        var state = ArcRun.State;
        var director = DialogueDirector.Instance;
        var motion = controller.LastContact;
        return JsonSerializer.SerializeToUtf8Bytes(new
        {
            arc.Frame,
            state.PlayerStats.Hp,
            Latch = state.InteractLatchEntity?.EntityRefId,
            state.PlayerControlFlags,
            director.IsOpen,
            Opens = director.OpenSerial - serial,
            Page = director.CurrentLineForTests?.Text,
            director.Box.IsWaitingForPress,
            director.Box.IsSliding,
            state.GameFlags,
            state.TemporaryFlags,
            PortalFlags = ((IScriptHost)arc.Proxy).Portals.Select(portal => portal.Flags).ToArray(),
            CellWrites = cellWrites,
            WarpDirector.Instance.HasPendingArrival,
            WarpDirector.Instance.IsTransitionInProgress,
            Actors = arc.Entities.Select(actor => new
            {
                actor.EntityRefId, actor.Status, actor.PosX, actor.PosY, actor.PosZ, actor.FloorHeight,
                actor.Flags, actor.TargetAnimationId, actor.CurrentDirection, actor.TargetDirection,
                actor.MapEventProgramId, Contact = actor.XCollisionEntity?.EntityRefId, actor.EntityBlockCount
            }).ToArray(),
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

    private static (double X, double Y, double Z) Position(EntityScriptProxy entity) =>
        (entity.PosX / 65536d, entity.PosY / 65536d, entity.PosZ / 65536d);
}
