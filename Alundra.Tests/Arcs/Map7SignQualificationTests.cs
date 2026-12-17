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
using Alundra.Rendering.Effects;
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
public sealed class Map7SignQualificationTests(ITestOutputHelper output)
{
    private const int SignPc = 1796;

    [Fact]
    public void Map7BoundedOffAxisSouthApproachMatchesLegacyThroughTheRetreat()
    {
        var native = ReplaySign7();
        var legacy = ReplaySign7(native: false);

        const int F = ScriptHelper.ProgramFInteract;
        ArcInstruction[] legacyTake =
        [
            new(7, F, SignPc, SignPc, 0x0d, EventTraceKind.Implemented),
            new(7, F, SignPc, SignPc + 3, 0xff, EventTraceKind.End)
        ];
        Assert.Equal(legacyTake, legacy.Trace.Where(step => step.Slot == F));
        Assert.DoesNotContain(native.Trace, step => step.Slot == F);

        Assert.Equal(568, native.Trace.Length);
        Assert.Equal(legacy.Trace.Where(step => !legacyTake.Contains(step)), native.Trace);
        Assert.Equal(92, native.Frames.Count);
        Assert.Equal(native.Frames.Count, legacy.Frames.Count);
        for (int sample = 0; sample < native.Frames.Count; sample++)
        {
            Assert.True(legacy.Frames[sample].AsSpan().SequenceEqual(native.Frames[sample]),
                $"Native and legacy state diverged at sample {sample}.");
        }
    }

    [Fact]
    public void Map7Sign8BoundedSouthApproachReadsAndRetreats()
    {
        const int A = ScriptHelper.ProgramALoad, B = ScriptHelper.ProgramBMap, C = ScriptHelper.ProgramCTick,
            F = ScriptHelper.ProgramFInteract;
        const int signRecord = 8, signProgram = 133, signPc = 1800, one = 1 << 16;
        const int x = 666, z = 80, approachBudget = 2, dialogueBudget = 600;
        const float startY = 327.5f;
        const string expectation = "ALUNDRA_MAP7_SIGN8_EXPECT_NATIVE";
        bool expectNative = Environment.GetEnvironmentVariable(expectation) switch
        {
            null or "0" => false,
            "1" => true,
            _ => throw new InvalidOperationException($"{expectation} must be 0 (legacy) or 1 (native).")
        };
        var export = DialogueTestAssets.FindExportRoot();
        var (document, _) = DialogueTestAssets.LoadExportedMap(export, 7);
        Assert.Equal(signPc, document.EventCodesFTable[signProgram & 0x7f]);
        Assert.Equal(new[] { 0x0d, 0x18, 0, 0xff }, document.Codes[signPc..(signPc + 4)]);

        using var arc = new ArcRun(new ArcSpec("Map7-SouthSign8", "Overworld", "Overworld 1,2-7", [],
            0, 0, 0, approachBudget + 1 + dialogueBudget + 2, RealController: true, Prefabs: true,
            Arrival: new ArcArrival(x * one, (int)(startY * one), z * one, GameState.ResetAnimationId, 0)),
            beforeInitialize: world =>
                world.Game!.AssetContentManager.RegisterAssetLoader(typeof(TileSetData), new AssetLoader<TileSetData>()),
            exportRoot: export);
        var hero = arc.Hero;
        var sign = Assert.IsType<EntityScriptProxy>(arc.EntityByRecord(signRecord));
        var controller = Assert.IsType<CharacterControllerComponent>(hero.Controller);
        var director = DialogueDirector.Instance;
        var state = ArcRun.State;
        var host = (IScriptHost)arc.Proxy;
        long serial = director.OpenSerial;
        Assert.Equal((x, startY, z), Position(hero));
        Assert.Equal((660d, 312d, 80d), Position(sign));
        Assert.Equal((signProgram, EntityStatus.Loaded, uint.MaxValue, 0u),
            (sign.ProgramIndexes[F], sign.Status, sign.CurrentDirection, sign.TargetDirection));
        Assert.Null(state.InteractLatchEntity);
        Assert.False(director.IsOpen);
        Assert.Equal(0u, state.PlayerControlFlags);
        Assert.Null(hero.XCollisionEntity);
        Assert.Null(hero.PlatformEntity);
        Assert.Null(hero.RidingEntity);
        Assert.Equal((0, 0, 0, 0, (sbyte)0, 0u),
            (hero.ForceX, hero.ForceY, hero.PreviousAdjustedForceX, hero.PreviousAdjustedForceY,
            hero.SlideEffectId, hero.TargetAnimationId));

        int north = (int)AnimationTables.DirectionByButtons[(int)(PadState.Up >> 12)];
        var walk = Assert.IsAssignableFrom<IReadOnlyDictionary<int, AnimSetEntry>>(hero.AnimSetsByAnim)[1];
        Assert.Equal(0, AnimationTables.OffsetXList[north]);
        Assert.Equal(1, walk.Acceleration & 0xf);
        float maxNorth = -AnimationTables.OffsetYList[north] * walk.Speed / (float)one;
        float sweepEnd = startY - approachBudget * maxNorth;
        Assert.Equal(1.625f, maxNorth);
        Assert.Equal(324.25f, sweepEnd);
        Assert.Equal((-10 * one, -7 * one, 0, 21 * one, 15 * one, 32 * one),
            (hero.ModX, hero.ModY, hero.ModZ, hero.Width + 1, hero.Height + 1, hero.Depth + 1));
        Assert.Equal((-10 * one, -6 * one, 0, 20 * one, 14 * one, 28 * one),
            (sign.ModX, sign.ModY, sign.ModZ, sign.Width + 1, sign.Height + 1, sign.Depth + 1));
        Assert.Contains(sign, host.Collidables);
        var collider = Assert.IsType<CollisionComponent>(arc.HeroEntity.GetComponent<CollisionComponent>());
        var fixture = Assert.Single(collider.Fixtures);
        var root = Assert.IsAssignableFrom<SceneComponent>(arc.HeroEntity.RootComponent);
        Assert.Equal(new Vector3(21, 15, 32), Assert.IsType<Box>(fixture.Shape).Size);
        Assert.Equal(new Vector3(0.5f, 0.5f, 16), collider.Position - root.Position + fixture.LocalPosition);
        float flushY = (sign.PosY + sign.ModY + sign.Height + 1 - hero.ModY) / (float)one;
        Assert.Equal((327f, 0.5f), (flushY, startY - flushY));

        const int left = 656, right = 677;
        float northEdge = sweepEnd - 7, southEdge = startY + 8;
        Assert.Equal((317.25f, 335.5f), (northEdge, southEdge));
        var field = Assert.IsType<CellsCollisionField>(arc.RealWorld?.CollisionField);
        uint mask = controller.Settings.WalkabilityMask;
        Assert.Equal(0x10041u, mask);
        Assert.Equal(3f, controller.Settings.StepHeight);
        for (int px = left; px <= right; px++)
        for (int py = (int)northEdge; py <= (int)southEdge; py++)
        {
            var point = new Vector3(px, py, z + controller.Settings.StepHeight);
            Assert.True(field.TrySampleGround(point, float.MaxValue, mask, out var sample));
            Assert.True(sample.IsWalkable, $"terrain ({px}, {py}) is blocked");
            Assert.Equal(80f, sample.GroundHeight);
            Assert.Equal(0, field.SampleRawWalkability(point));
            Assert.Equal(0x10, field.SampleGroundProperty(point));
        }

        var probe = Assert.IsType<MovementObstacleProbe>(arc.RealWorld?.MovementObstacleProbe);
        Assert.False(probe.TryFindObstacle(arc.HeroEntity, new Vector3(x, startY, z), out _));
        Assert.False(probe.TryFindObstacle(arc.HeroEntity, new Vector3(x, flushY, z), out _));
        Assert.True(probe.TryFindObstacle(arc.HeroEntity, new Vector3(x, MathF.BitDecrement(flushY), z), out var first));
        Assert.Same(sign.OwnerEntity, first);
        Assert.True(probe.TryFindObstacle(arc.HeroEntity, new Vector3(x, sweepEnd, z), out var last));
        Assert.Same(sign.OwnerEntity, last);
        foreach (var actor in host.Collidables.Where(actor => actor != hero && actor != sign))
        {
            Assert.False(Overlaps(actor.PosX + actor.ModX, actor.Width + 1, left * one, right * one)
                && Overlaps(actor.PosY + actor.ModY, actor.Height + 1, (int)(northEdge * one), (int)(southEdge * one))
                && Overlaps(actor.PosZ + actor.ModZ, actor.Depth + 1, z * one, (z + 32) * one),
                $"record {actor.EntityRefId} overlaps the swept footprint");
        }

        var known = arc.Entities.ToHashSet();
        var births = new List<(int Sample, int Record)>();
        var effects = Assert.IsType<EffectStage>(arc.Proxy.EffectStage).Reservoir;
        var knownEffects = effects.ActiveSlots.Select(slot => (slot.Index, slot.Generation)).ToHashSet();
        var newEffects = new List<(int Sample, int Record, int Id)>();
        var gameFlags = state.GameFlags.ToArray();
        var temporaryFlags = state.TemporaryFlags.ToArray();
        var portalFlags = host.Portals.Select(portal => portal.Flags).ToArray();
        var cells = Assert.IsType<CellStore>(arc.Proxy.CellMutator);
        Assert.Equal((4, 0x80), (cells.GetWalkability(6, 47), cells.GetGroundProperty(6, 47)));
        Assert.Equal((0, 0x80), (cells.GetWalkability(35, 45), cells.GetGroundProperty(35, 45)));
        var cellWrites = new List<(int Tick, int Cell)>();
        cells.CellsMutated += indices => cellWrites.AddRange(indices.Select(index => (arc.Frame, index)));
        var sampleFrame = CreateFrameSampler(arc, serial, cellWrites, births, newEffects);
        var frames = new List<byte[]> { sampleFrame() };
        arc.OnFrame = () =>
        {
            Assert.False(WarpDirector.Instance.HasPendingArrival);
            Assert.False(WarpDirector.Instance.IsTransitionInProgress);
            Assert.True(hero.XCollisionEntity is null || hero.XCollisionEntity == sign);
            Assert.True(state.InteractLatchEntity is null || state.InteractLatchEntity == sign);
            Assert.True(host.ActiveCollisionEntity is null || host.ActiveCollisionEntity == sign);
            Assert.DoesNotContain(arc.Entities, actor => actor != sign && actor.MapEventProgramId == F);
            foreach (var actor in arc.Entities)
            {
                if (known.Add(actor))
                {
                    births.Add((arc.Frame, actor.EntityRefId));
                }
            }

            foreach (var slot in effects.ActiveSlots)
            {
                if (knownEffects.Add((slot.Index, slot.Generation)))
                {
                    newEffects.Add((arc.Frame, slot.RecordIndex, slot.TargetEffect));
                }
            }

            Assert.Equal(serial + (arc.Frame > 1 ? 1 : 0), director.OpenSerial);
            frames.Add(sampleFrame());
        };

        arc.HoldDirections(PadState.Up);
        while (arc.Frame < approachBudget && Position(hero).Y - maxNorth >= sweepEnd)
        {
            Assert.Equal(mask, controller.Settings.WalkabilityMask);
            Assert.Null(hero.RidingEntity);
            Assert.Null(hero.PlatformEntity);
            Assert.Equal((0, 0), (hero.PreviousAdjustedForceX, hero.PreviousAdjustedForceY));
            arc.OneFrame();
            var motion = controller.LastContact;
            Assert.Equal((x, z), (Position(hero).X, Position(hero).Z));
            Assert.Equal(0f, motion.RequestedH1Amount);
            Assert.InRange(motion.RequestedH2Amount, -maxNorth, 0);
            Assert.InRange(Position(hero).Y, sweepEnd, startY);
            if (hero.XCollisionEntity is not null || motion.H1Obstacle is not null || motion.H2Obstacle is not null
                || motion.H1Curtailed || motion.H2Curtailed
                || director.IsOpen || state.PlayerControlFlags != 0)
            {
                break;
            }
        }

        arc.ReleaseDirections();
        int contact = arc.Frame;
        Assert.Equal(1, contact);
        Assert.Same(sign, hero.XCollisionEntity);
        Assert.Same(sign.OwnerEntity, controller.LastContact.H2Obstacle);
        Assert.Null(controller.LastContact.H1Obstacle);
        Assert.True(controller.LastContact.H2Curtailed);
        Assert.False(controller.LastContact.H1Curtailed);
        Assert.Equal((x, flushY, z), Position(hero));
        Assert.Equal((-0.8125f, 0f),
            (controller.LastContact.RequestedH2Amount, controller.LastContact.ActualH2Amount));
        Assert.Null(state.InteractLatchEntity);
        Assert.False(director.IsOpen);
        Assert.Equal(0u, state.PlayerControlFlags);
        Assert.DoesNotContain(arc.Trace, step => step.Slot == F);
        uint facingHero = ScriptHelper.GetDirectionToTarget(hero.PosX - sign.PosX, hero.PosY - sign.PosY);
        Assert.Equal((0u, 0u, 0x1eu), (sign.CurrentDirection, sign.TargetDirection, facingHero));

        var shared = Assert.IsType<DialogueAsset>(arc.Runner.SharedDialogueAsset);
        Assert.True(shared.TryGetLineText("line:Shared_S024_p0", out var rawPage));
        var page = DialogueCapturePresenter.ToFont3Text(YarnLineTextParser.Parse(rawPage));
        Assert.False(string.IsNullOrEmpty(page));
        arc.Press(PadState.Square);
        Assert.Equal(contact + 1, arc.Frame);
        Assert.Same(sign, state.InteractLatchEntity);
        Assert.Equal(F, sign.MapEventProgramId);
        Assert.True(director.IsOpen);
        Assert.Equal(serial + 1, director.OpenSerial);
        Assert.Equal(page, director.CurrentLineForTests?.Text);
        Assert.Equal(Control.MenuOpen, state.PlayerControlFlags);
        Assert.Equal(0u, state.PlayerControlFlags & Control.MessageBox);
        Assert.Equal((0u, 0u), (sign.CurrentDirection, sign.TargetDirection));

        int closeDeadline = arc.Frame + dialogueBudget;
        arc.RunUntilPressingTheButtonOnEveryDialogueFrame(
            () => !director.IsOpen || arc.Frame >= closeDeadline, "the map 7 sign 8 menu closes from the pad");
        Assert.False(director.IsOpen, arc.StuckMessage("the map 7 sign 8 menu closes within its page budget"));
        Assert.Equal(166, arc.Frame);
        Assert.Equal((x, flushY, z), Position(hero));
        Assert.Equal(0u, state.PlayerControlFlags);
        Assert.Same(sign, state.InteractLatchEntity);
        arc.OneFrame();
        Assert.Equal((x, flushY, z), Position(hero));
        Assert.Equal(0u, state.PlayerControlFlags);
        arc.Press(PadState.Down);
        Assert.Equal(168, arc.Frame);
        Assert.Equal((666d, 327.8125d, 80d), Position(hero));
        Assert.Null(hero.XCollisionEntity);
        Assert.Null(state.InteractLatchEntity);
        Assert.False(director.IsOpen);
        Assert.Equal(serial + 1, director.OpenSerial);
        Assert.Equal(0u, state.PlayerControlFlags);
        Assert.Equal((0u, 0u), (sign.CurrentDirection, sign.TargetDirection));
        Assert.Equal(new[] { 92 }, Roots(A));
        AssertPath(A, 92, 92, 97, 102);
        Assert.Equal(new[] { 112, 300, 340, 604, 636, 820, 912, 1016, 1228, 1268 }, Roots(B));
        AssertPath(B, 636, 636, 638, 643, 648, 653, 655, 658, 663);
        AssertPath(B, 912, 912, 915, 920, 923, 926, 929, 930, 937, 940, 947, 960, 967, 980, 1002, 1005, 1008,
            1011, 1014, 983, 986, 988, 995);
        AssertPath(B, 1016, 1016, 1018, 1023, 1028, 1033, 1035);
        Assert.Equal(new[] { 1712, 1728 }, Roots(C));
        AssertPath(C, 1712, 1712, 1719);
        AssertPath(C, 1728, 1728, 1729, 1730, 1734, 1744);
        Assert.Empty(births);
        Assert.All(new[] { 26, 31 }, record => Assert.Null(arc.EntityByRecord(record)));
        Assert.DoesNotContain(arc.Trace, step => step.Opcode is 0x8a or 0x8b or 0x90 or 0xa2 or 0xa3);
        Assert.Equal(new[] { (1, 0, 0), (1, 1, 0), (1, 2, 1), (1, 6, 3) }, newEffects);
        Assert.Contains(arc.Trace, step => step is { Frame: 0, Slot: B, Pc: 604, Opcode: 0x55 });
        Assert.Contains(arc.Trace, step => step is { Frame: 0, Slot: A, Pc: 97, Opcode: 0x55 });
        Assert.Equal(new[] { (0, 2450), (0, 2375) }, cellWrites);
        Assert.Equal((0, 0), (cells.GetWalkability(6, 47), cells.GetGroundProperty(6, 47)));
        Assert.Equal((0, 0), (cells.GetWalkability(35, 45), cells.GetGroundProperty(35, 45)));
        Assert.Contains(arc.Trace, step => step is { Slot: B, Pc: 871, Opcode: 0x05 });
        Assert.Contains(arc.Trace, step => step is { Slot: B, Pc: 983, Opcode: 0x05 });
        ExpectFlagSet(gameFlags, 0x0583);
        ExpectFlagSet(temporaryFlags, 0x05e6);
        Assert.Equal(gameFlags, state.GameFlags);
        Assert.Equal(temporaryFlags, state.TemporaryFlags);
        Assert.Equal(portalFlags, host.Portals.Select(portal => portal.Flags));
        Assert.Equal(new[]
        {
            (0, 820, 0xbd, 0xe9), (0, 823, 0xbf, 0xe9), (0, 912, 0xbd, 0x93), (0, 915, 0xbf, 0x93),
            (165, 638, 0xbf, 0xe9), (165, 1018, 0xbf, 0x93), (167, 638, 0xbf, 0xe9),
            (167, 658, 0xbf, 0xe9), (167, 1018, 0xbf, 0x93)
        }, arc.Trace.Where(step => step.Kind == EventTraceKind.Degraded).Select(step =>
            (step.Frame, step.Pc, (int)step.Opcode, document.Codes[step.Pc + 1] | (document.Codes[step.Pc + 2] << 8))));
        Assert.Empty(arc.SkippedOrExceeded);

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

        Assert.Equal(169, frames.Count);
        var normalizedTrace = arc.Trace.Where(step => !legacyTake.Contains(step)).ToArray();
        output.WriteLine($"Compared {frames.Count} samples and {normalizedTrace.Length} ordered instructions.");
        output.WriteLine($"map7-sign8-frames={Digest(frames)}");
        output.WriteLine($"map7-sign8-trace={Digest(normalizedTrace)}");

        IEnumerable<int> Roots(int slot) => arc.Trace.Where(step => step.Slot == slot).Select(step => step.ProgramStart).Distinct();

        void AssertPath(int slot, int rootPc, params int[] pcs) =>
            Assert.Equal(pcs, arc.Trace.Where(step => step.Slot == slot && step.ProgramStart == rootPc)
                .Select(step => step.Pc).Distinct());
    }

    private static Replay ReplaySign7(bool native = true)
    {
        const int signRecord = 7, signProgram = 132, one = 1 << 16;
        const int approachBudget = 7, dialogueBudget = 600;
        const int A = ScriptHelper.ProgramALoad, B = ScriptHelper.ProgramBMap, C = ScriptHelper.ProgramCTick,
            F = ScriptHelper.ProgramFInteract;
        const int x = 138, startY = 144, z = 48;
        var export = DialogueTestAssets.FindExportRoot();
        var (document, _) = DialogueTestAssets.LoadExportedMap(export, 7);
        Assert.Equal(SignPc, document.EventCodesFTable[signProgram & 0x7f]);
        Assert.Equal(new[] { 0x0d, 0x17, 0, 0xff }, document.Codes[SignPc..(SignPc + 4)]);

        using var arc = new ArcRun(new ArcSpec("Map7-SouthSign7", "Overworld", "Overworld 1,2-7", [],
            0, 0, 0, approachBudget + 1 + dialogueBudget + 2, RealController: true, Prefabs: true,
            Arrival: new ArcArrival(x * one, startY * one, z * one, GameState.ResetAnimationId, 0)),
            beforeInitialize: world =>
                world.Game!.AssetContentManager.RegisterAssetLoader(typeof(TileSetData), new AssetLoader<TileSetData>()),
            exportRoot: export);
        if (!native)
        {
            arc.ConfigureImmediateDialogueDispatch(native: false);
        }

        var hero = arc.Hero;
        var sign = Assert.IsType<EntityScriptProxy>(arc.EntityByRecord(signRecord));
        var controller = Assert.IsType<CharacterControllerComponent>(hero.Controller);
        var director = DialogueDirector.Instance;
        var state = ArcRun.State;
        var host = (IScriptHost)arc.Proxy;
        long serial = director.OpenSerial;
        Assert.Equal((x, startY, z), Position(hero));
        Assert.Equal((132d, 120d, 48d), Position(sign));
        Assert.Equal((signProgram, EntityStatus.Loaded, uint.MaxValue, 0u),
            (sign.ProgramIndexes[F], sign.Status, sign.CurrentDirection, sign.TargetDirection));
        Assert.Null(state.InteractLatchEntity);
        Assert.False(director.IsOpen);
        Assert.Equal(0u, state.PlayerControlFlags);
        Assert.Null(hero.PlatformEntity);
        Assert.Null(hero.RidingEntity);
        Assert.Equal((0, 0, 0, 0, 0, (sbyte)0, 0u),
            (hero.ForceX, hero.ForceY, hero.PreviousAdjustedForceX, hero.PreviousAdjustedForceY,
            hero.TileAttributes & 0xf, hero.SlideEffectId, hero.TargetAnimationId));

        int north = (int)AnimationTables.DirectionByButtons[(int)(PadState.Up >> 12)];
        var walk = Assert.IsAssignableFrom<IReadOnlyDictionary<int, AnimSetEntry>>(hero.AnimSetsByAnim)[1];
        Assert.Equal(0, AnimationTables.OffsetXList[north]);
        Assert.Equal(1, walk.Acceleration & 0xf);
        float maxNorth = -AnimationTables.OffsetYList[north] * walk.Speed / (float)one;
        float sweepEnd = startY - approachBudget * maxNorth;
        Assert.Equal(1.625f, maxNorth);
        Assert.Equal(132.625f, sweepEnd);
        Assert.Equal((-10 * one, -7 * one, 0, 21 * one, 15 * one, 32 * one),
            (hero.ModX, hero.ModY, hero.ModZ, hero.Width + 1, hero.Height + 1, hero.Depth + 1));
        Assert.Equal((-10 * one, -6 * one, 0, 20 * one, 14 * one, 28 * one),
            (sign.ModX, sign.ModY, sign.ModZ, sign.Width + 1, sign.Height + 1, sign.Depth + 1));
        Assert.Contains(sign, host.Collidables);
        var collider = Assert.IsType<CollisionComponent>(arc.HeroEntity.GetComponent<CollisionComponent>());
        var fixture = Assert.Single(collider.Fixtures);
        var root = Assert.IsAssignableFrom<SceneComponent>(arc.HeroEntity.RootComponent);
        Assert.Equal(new Vector3(21, 15, 32), Assert.IsType<Box>(fixture.Shape).Size);
        Assert.Equal(new Vector3(0.5f, 0.5f, 16), collider.Position - root.Position + fixture.LocalPosition);
        float flushY = (sign.PosY + sign.ModY + sign.Height + 1 - hero.ModY) / (float)one;
        Assert.Equal(135f, flushY);
        Assert.InRange(flushY, sweepEnd, startY);

        var field = Assert.IsType<CellsCollisionField>(arc.RealWorld?.CollisionField);
        uint mask = controller.Settings.WalkabilityMask;
        Assert.Equal(0x10041u, mask);
        Assert.Equal(3f, controller.Settings.StepHeight);
        for (int px = 128; px <= 149; px++)
        for (int py = (int)(sweepEnd - 7); py <= 152; py++)
        {
            var point = new Vector3(px, py, z + controller.Settings.StepHeight);
            Assert.True(field.TrySampleGround(point, float.MaxValue, mask, out var sample));
            Assert.True(sample.IsWalkable, $"terrain ({px}, {py}) is blocked");
            Assert.Equal(48f, sample.GroundHeight);
            Assert.Equal(0, field.SampleRawWalkability(point));
            Assert.Equal(0, field.SampleGroundProperty(point));
        }

        var probe = Assert.IsType<MovementObstacleProbe>(arc.RealWorld?.MovementObstacleProbe);
        Assert.False(probe.TryFindObstacle(arc.HeroEntity, new Vector3(x, startY, z), out _));
        Assert.False(probe.TryFindObstacle(arc.HeroEntity, new Vector3(x, flushY, z), out _));
        Assert.True(probe.TryFindObstacle(arc.HeroEntity, new Vector3(x, MathF.BitDecrement(flushY), z), out var first));
        Assert.Same(sign.OwnerEntity, first);
        Assert.True(probe.TryFindObstacle(arc.HeroEntity, new Vector3(x, sweepEnd, z), out var last));
        Assert.Same(sign.OwnerEntity, last);
        var nearby = Assert.IsType<EntityScriptProxy>(arc.EntityByRecord(25));
        Assert.Equal((108d, 152d, 48d), Position(nearby));
        Assert.DoesNotContain(nearby, host.Collidables);
        foreach (var actor in host.Collidables.Where(actor => actor != hero && actor != sign))
        {
            Assert.False(Overlaps(actor.PosX + actor.ModX, actor.Width + 1, 128 * one, 149 * one)
                && Overlaps(actor.PosY + actor.ModY, actor.Height + 1, (int)((sweepEnd - 7) * one), 152 * one)
                && Overlaps(actor.PosZ + actor.ModZ, actor.Depth + 1, 48 * one, 80 * one),
                $"record {actor.EntityRefId} overlaps the swept footprint");
        }

        var known = arc.Entities.ToHashSet();
        var births = new List<(int Sample, int Record)>();
        var effects = Assert.IsType<EffectStage>(arc.Proxy.EffectStage).Reservoir;
        var knownEffects = effects.ActiveSlots.Select(slot => (slot.Index, slot.Generation)).ToHashSet();
        var newEffects = new List<(int Sample, int Record, int Id)>();
        var gameFlags = state.GameFlags.ToArray();
        var temporaryFlags = state.TemporaryFlags.ToArray();
        var portalFlags = host.Portals.Select(portal => portal.Flags).ToArray();
        var cells = Assert.IsType<CellStore>(arc.Proxy.CellMutator);
        Assert.Equal((4, 0x80), (cells.GetWalkability(6, 47), cells.GetGroundProperty(6, 47)));
        Assert.Equal((0, 0x80), (cells.GetWalkability(35, 45), cells.GetGroundProperty(35, 45)));
        var cellWrites = new List<(int Tick, int Cell)>();
        cells.CellsMutated += indices => cellWrites.AddRange(indices.Select(index => (arc.Frame, index)));
        Assert.All(new[] { 26, 31 }, record => Assert.Null(arc.EntityByRecord(record)));
        var sampleFrame = CreateFrameSampler(arc, serial, cellWrites, births, newEffects);
        var frames = new List<byte[]> { sampleFrame() };
        arc.OnFrame = () =>
        {
            Assert.False(WarpDirector.Instance.HasPendingArrival);
            Assert.False(WarpDirector.Instance.IsTransitionInProgress);
            foreach (var actor in arc.Entities)
            {
                if (known.Add(actor))
                {
                    births.Add((arc.Frame, actor.EntityRefId));
                }
            }

            foreach (var slot in effects.ActiveSlots)
            {
                if (knownEffects.Add((slot.Index, slot.Generation)))
                {
                    newEffects.Add((arc.Frame, slot.RecordIndex, slot.TargetEffect));
                }
            }

            Assert.True(hero.XCollisionEntity is null || hero.XCollisionEntity == sign);
            Assert.True(state.InteractLatchEntity is null || state.InteractLatchEntity == sign);
            Assert.True(host.ActiveCollisionEntity is null || host.ActiveCollisionEntity == sign);
            Assert.DoesNotContain(arc.Entities, actor => actor != sign && actor.MapEventProgramId == F);
            Assert.Equal(serial + (arc.Frame > approachBudget ? 1 : 0), director.OpenSerial);
            frames.Add(sampleFrame());
        };

        var approach = new List<double>();
        arc.HoldDirections(PadState.Up);
        for (int tick = 0; tick < approachBudget && Position(hero).Y - maxNorth >= sweepEnd; tick++)
        {
            Assert.Equal(mask, controller.Settings.WalkabilityMask);
            Assert.Null(hero.RidingEntity);
            Assert.Null(hero.PlatformEntity);
            Assert.Equal((0, 0, 0), (hero.PreviousAdjustedForceX, hero.PreviousAdjustedForceY, hero.TileAttributes & 0xf));
            arc.OneFrame();
            var motion = controller.LastContact;
            Assert.Equal((x, z), (Position(hero).X, Position(hero).Z));
            Assert.Equal(0f, motion.RequestedH1Amount);
            Assert.InRange(motion.RequestedH2Amount, -maxNorth, 0);
            Assert.InRange(Position(hero).Y, sweepEnd, startY);
            approach.Add(Position(hero).Y);
            if (hero.XCollisionEntity is not null || motion.H1Obstacle is not null || motion.H2Obstacle is not null
                || motion.H1Curtailed || motion.H2Curtailed
                || director.IsOpen || state.PlayerControlFlags != 0)
            {
                break;
            }
        }

        arc.ReleaseDirections();
        int contact = arc.Frame;
        Assert.Equal(7, contact);
        Assert.Equal(new[] { 143.1875, 141.5625, 139.9375, 138.3125, 136.6875, 135.0625, 135 }, approach);
        Assert.Same(sign, hero.XCollisionEntity);
        Assert.Same(sign.OwnerEntity, controller.LastContact.H2Obstacle);
        Assert.Null(controller.LastContact.H1Obstacle);
        Assert.True(controller.LastContact.H2Curtailed);
        Assert.False(controller.LastContact.H1Curtailed);
        Assert.Equal((-1.625f, -0.0625f),
            (controller.LastContact.RequestedH2Amount, controller.LastContact.ActualH2Amount));
        Assert.Null(state.InteractLatchEntity);
        Assert.False(director.IsOpen);
        Assert.Equal(0u, state.PlayerControlFlags);
        Assert.DoesNotContain(arc.Trace, step => step.Slot == F);
        uint facingHero = ScriptHelper.GetDirectionToTarget(hero.PosX - sign.PosX, hero.PosY - sign.PosY);
        Assert.Equal((0u, 0u, 0x1eu), (sign.CurrentDirection, sign.TargetDirection, facingHero));

        var shared = Assert.IsType<DialogueAsset>(arc.Runner.SharedDialogueAsset);
        Assert.True(shared.TryGetLineText("line:Shared_S023_p0", out var rawPage));
        var page = DialogueCapturePresenter.ToFont3Text(YarnLineTextParser.Parse(rawPage));
        Assert.False(string.IsNullOrEmpty(page));
        arc.Press(PadState.Square);
        Assert.Equal(8, arc.Frame);
        Assert.Same(sign, state.InteractLatchEntity);
        Assert.Equal(F, sign.MapEventProgramId);
        Assert.True(director.IsOpen);
        Assert.Equal(serial + 1, director.OpenSerial);
        Assert.Equal(page, director.CurrentLineForTests?.Text);
        Assert.Equal(Control.MenuOpen, state.PlayerControlFlags);
        Assert.Equal(0u, state.PlayerControlFlags & Control.MessageBox);
        Assert.Equal((0u, 0u), (sign.CurrentDirection, sign.TargetDirection));

        int closeDeadline = arc.Frame + dialogueBudget;
        arc.RunUntilPressingTheButtonOnEveryDialogueFrame(
            () => !director.IsOpen || arc.Frame >= closeDeadline, "the map 7 sign menu closes from the pad");
        Assert.False(director.IsOpen, arc.StuckMessage("the map 7 sign menu closes within its page budget"));
        Assert.Equal(89, arc.Frame);
        Assert.Equal((x, flushY, z), Position(hero));
        Assert.Equal(0u, state.PlayerControlFlags);
        Assert.Same(sign, state.InteractLatchEntity);
        arc.OneFrame();
        Assert.Equal((x, flushY, z), Position(hero));
        Assert.Equal(0u, state.PlayerControlFlags);
        arc.Press(PadState.Down);
        Assert.Equal(91, arc.Frame);
        Assert.Equal((138d, 135.8125d, 48d), Position(hero));
        Assert.Null(hero.XCollisionEntity);
        Assert.Null(state.InteractLatchEntity);
        Assert.False(director.IsOpen);
        Assert.Equal(serial + 1, director.OpenSerial);
        Assert.Equal(0u, state.PlayerControlFlags);
        Assert.Equal((0u, 0u), (sign.CurrentDirection, sign.TargetDirection));
        Assert.Equal(new[] { 92 }, Roots(A));
        AssertPath(A, 92, 92, 97, 102);
        Assert.Equal(new[] { 112, 300, 340, 604, 636, 820, 912, 1016, 1228, 1268 }, Roots(B));
        AssertPath(B, 112, 112, 119, 126, 128, 135);
        AssertPath(B, 300, 300, 307, 314, 316, 323);
        AssertPath(B, 340, 340, 345, 347, 354, 357, 364, 367, 374, 377, 384, 387, 394, 397, 404, 407, 414, 417, 424,
            427, 434, 437);
        AssertPath(B, 604, 604, 609, 632);
        AssertPath(B, 636, 636, 638, 643, 648, 653, 655, 658, 663, 665, 670, 672, 677);
        AssertPath(B, 820, 820, 823, 828, 831, 834, 837, 839, 846, 858, 865, 868, 899, 902, 905, 908, 871, 874);
        AssertPath(B, 912, 912, 915, 920, 923, 926, 929, 930, 937, 940, 947, 960, 967, 970, 1002, 1005, 1008, 1011,
            1014, 973, 976);
        AssertPath(B, 1016, 1016, 1018, 1023, 1038, 1043, 1045, 1050, 1052, 1057);
        AssertPath(B, 1228, 1228, 1229, 1234, 1241);
        AssertPath(B, 1268, 1268);
        Assert.Equal(new[] { 1712, 1728 }, Roots(C));
        AssertPath(C, 1712, 1712, 1719);
        AssertPath(C, 1728, 1728, 1729, 1730, 1734, 1744);
        Assert.Empty(births);
        Assert.All(new[] { 26, 31 }, record => Assert.Null(arc.EntityByRecord(record)));
        Assert.DoesNotContain(arc.Trace, step => step.Opcode is 0x90 or 0xa2 or 0xa3);
        Assert.Equal(new[] { (1, 0, 0), (1, 1, 0), (1, 2, 1), (1, 6, 3) }, newEffects);
        Assert.Contains(arc.Trace, step => step is { Frame: 0, Slot: B, Pc: 604, Opcode: 0x55 });
        Assert.Contains(arc.Trace, step => step is { Frame: 0, Slot: A, Pc: 97, Opcode: 0x55 });
        Assert.Equal(new[] { (0, 2450), (0, 2375) }, cellWrites);
        Assert.Equal((0, 0), (cells.GetWalkability(6, 47), cells.GetGroundProperty(6, 47)));
        Assert.Equal((0, 0), (cells.GetWalkability(35, 45), cells.GetGroundProperty(35, 45)));
        Assert.Contains(arc.Trace, step => step is { Frame: 2, Slot: B, Pc: 871, Opcode: 0x05 });
        Assert.Contains(arc.Trace, step => step is { Frame: 1, Slot: B, Pc: 973, Opcode: 0x05 });
        ExpectFlagSet(gameFlags, 0x0583);
        ExpectFlagSet(temporaryFlags, 0x05e7);
        Assert.Equal(gameFlags, state.GameFlags);
        Assert.Equal(temporaryFlags, state.TemporaryFlags);
        Assert.Equal(portalFlags, host.Portals.Select(portal => portal.Flags));
        Assert.Equal(new[]
        {
            (0, 820, 0xbd, 0xe9), (0, 823, 0xbf, 0xe9), (0, 912, 0xbd, 0x93), (0, 915, 0xbf, 0x93),
            (2, 638, 0xbf, 0xe9), (2, 1018, 0xbf, 0x93), (2, 1038, 0xbf, 0x93), (4, 638, 0xbf, 0xe9),
            (4, 658, 0xbf, 0xe9), (5, 1045, 0xbf, 0x93), (7, 665, 0xbf, 0xe9), (88, 1052, 0xbf, 0x93),
            (90, 672, 0xbf, 0xe9)
        }, arc.Trace.Where(step => step.Kind == EventTraceKind.Degraded).Select(step =>
            (step.Frame, step.Pc, (int)step.Opcode, document.Codes[step.Pc + 1] | (document.Codes[step.Pc + 2] << 8))));
        Assert.Empty(arc.SkippedOrExceeded);

        return new Replay(arc.Trace.ToArray(), frames);

        IEnumerable<int> Roots(int slot) => arc.Trace.Where(step => step.Slot == slot).Select(step => step.ProgramStart).Distinct();

        void AssertPath(int slot, int rootPc, params int[] pcs) =>
            Assert.Equal(pcs, arc.Trace.Where(step => step.Slot == slot && step.ProgramStart == rootPc)
                .Select(step => step.Pc).Distinct());
    }

    private static Func<byte[]> CreateFrameSampler(ArcRun arc, long serial,
        IReadOnlyList<(int Tick, int Cell)> cellWrites, IReadOnlyList<(int Sample, int Record)> births,
        IReadOnlyList<(int Sample, int Record, int Id)> newEffects)
    {
        var state = ArcRun.State;
        var hero = arc.Hero;
        var controller = Assert.IsType<CharacterControllerComponent>(hero.Controller);
        var host = (IScriptHost)arc.Proxy;
        var director = DialogueDirector.Instance;
        var cells = Assert.IsType<CellStore>(arc.Proxy.CellMutator);
        var effects = Assert.IsType<EffectStage>(arc.Proxy.EffectStage).Reservoir;
        return SampleFrame;

        byte[] SampleFrame()
        {
            var motion = controller.LastContact;
            return JsonSerializer.SerializeToUtf8Bytes(new
            {
                arc.Frame,
                state.PlayerStats.Hp,
                Latch = state.InteractLatchEntity?.EntityRefId,
                LatchTarget = new { state.InteractLatchEntityX, state.InteractLatchEntityY, state.InteractLatchEntityZ },
                LatchPlayer = new { state.InteractLatchPlayerX, state.InteractLatchPlayerY, state.InteractLatchPlayerZ },
                state.InteractLatchFacing,
                state.InteractLatchDirection,
                ActiveCollision = host.ActiveCollisionEntity?.EntityRefId,
                state.PlayerControlFlags,
                director.IsOpen,
                Opens = director.OpenSerial - serial,
                Page = director.CurrentLineForTests?.Text,
                director.Box.IsWaitingForPress,
                director.Box.IsSliding,
                state.GameFlags,
                state.TemporaryFlags,
                PortalFlags = host.Portals.Select(portal => portal.Flags).ToArray(),
                CellWrites = cellWrites.Select(write => new { write.Tick, write.Cell }).ToArray(),
                Cells = new[] { (X: 6, Y: 47), (X: 35, Y: 45) }.Select(cell => new
                {
                    cell.X, cell.Y,
                    Walkability = cells.GetWalkability(cell.X, cell.Y),
                    GroundProperty = cells.GetGroundProperty(cell.X, cell.Y)
                }).ToArray(),
                WarpDirector.Instance.HasPendingArrival,
                WarpDirector.Instance.IsTransitionInProgress,
                Births = births.Select(birth => new { birth.Sample, birth.Record }).ToArray(),
                Actors = arc.Entities.Select(actor => new
                {
                    actor.EntityRefId, actor.Status, actor.PosX, actor.PosY, actor.PosZ, actor.FloorHeight,
                    actor.Flags, actor.TargetAnimationId, actor.CurrentDirection, actor.TargetDirection,
                    actor.MapEventProgramId, Contact = actor.XCollisionEntity?.EntityRefId, actor.EntityBlockCount
                }).ToArray(),
                hero.CombinedVramFlagsOR,
                hero.ForceX,
                hero.ForceY,
                controller.Settings.WalkabilityMask,
                EffectBirths = newEffects.Select(effect => new { effect.Sample, effect.Record, effect.Id }).ToArray(),
                Effects = effects.ActiveSlots.Select(slot => new
                {
                    slot.Index, slot.Generation, slot.RecordIndex, slot.Mode, slot.TargetMapTable,
                    slot.TargetEffect, slot.TargetAnimation, slot.CurrentAnimation, slot.CurrentImageSetIndex,
                    slot.X, slot.Y, slot.Z, slot.ForceX, slot.ForceY, slot.ForceZ, slot.Destroying
                }).ToArray(),
                motion.RequestedH1Amount,
                motion.RequestedH2Amount,
                motion.ActualH1Amount,
                motion.ActualH2Amount,
                motion.H1Curtailed,
                motion.H2Curtailed,
                H1Obstacle = (motion.H1Obstacle?.GameplayProxy as EntityScriptProxy)?.EntityRefId,
                H2Obstacle = (motion.H2Obstacle?.GameplayProxy as EntityScriptProxy)?.EntityRefId
            });
        }
    }

    private sealed record Replay(ArcInstruction[] Trace, IReadOnlyList<byte[]> Frames);

    private static string Digest<T>(T value) =>
        Convert.ToHexString(SHA256.HashData(JsonSerializer.SerializeToUtf8Bytes(value)));

    private static bool Overlaps(int min, int size, int sweepMin, int sweepMax) =>
        min < sweepMax && min + size > sweepMin;

    private static void ExpectFlagSet(uint[] words, int flag)
    {
        uint bit = 1u << (flag & 31);
        Assert.Equal(0u, words[flag >> 5] & bit);
        words[flag >> 5] |= bit;
    }

    private static (double X, double Y, double Z) Position(EntityScriptProxy entity) =>
        (entity.PosX / 65536d, entity.PosY / 65536d, entity.PosZ / 65536d);
}
