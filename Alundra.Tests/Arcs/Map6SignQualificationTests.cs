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
public sealed class Map6SignQualificationTests(ITestOutputHelper output)
{
    private const int SignPc = 2424;

    [Fact]
    public void Map6Sign35BoundedSouthApproachReachesLegacyMenuAndReleasesLatchOnRetreat()
    {
        const int A = ScriptHelper.ProgramALoad, B = ScriptHelper.ProgramBMap, C = ScriptHelper.ProgramCTick,
            F = ScriptHelper.ProgramFInteract;
        const int record = 35, program = 134, pc = 2428, one = 1 << 16;
        const int x = 978, startY = 608, z = 176, approachBudget = 7, dialogueBudget = 600;
        const string expectation = "ALUNDRA_MAP6_SIGN35_EXPECT_NATIVE";
        bool expectNative = Environment.GetEnvironmentVariable(expectation) switch
        {
            null or "0" => false,
            "1" => true,
            _ => throw new InvalidOperationException($"{expectation} must be 0 (legacy) or 1 (native).")
        };
        var export = DialogueTestAssets.FindExportRoot();
        var (document, _) = DialogueTestAssets.LoadExportedMap(export, 6);
        Assert.Equal(pc, document.EventCodesFTable[program & 0x7f]);
        Assert.Equal(new[] { 0x0d, 0x14, 0, 0xff }, document.Codes[pc..(pc + 4)]);

        using var arc = new ArcRun(new ArcSpec("Map6-SouthSign35", "Overworld", "Overworld 1,1-6", [],
            0, 0, 0, approachBudget + 1 + dialogueBudget + 2, RealController: true, Prefabs: true,
            Arrival: new ArcArrival(x * one, startY * one, z * one, GameState.ResetAnimationId, 0)),
            beforeInitialize: world =>
                world.Game!.AssetContentManager.RegisterAssetLoader(typeof(TileSetData), new AssetLoader<TileSetData>()),
            exportRoot: export);
        var hero = arc.Hero;
        var sign = Assert.IsType<EntityScriptProxy>(arc.EntityByRecord(record));
        var controller = Assert.IsType<CharacterControllerComponent>(hero.Controller);
        var director = DialogueDirector.Instance;
        var state = ArcRun.State;
        var host = (IScriptHost)arc.Proxy;
        long serial = director.OpenSerial;
        Assert.Equal((x, startY, z), Position(hero));
        Assert.Equal((972d, 584d, 176d), Position(sign));
        Assert.Null(arc.EntityByRecord(31));
        Assert.Equal((program, EntityStatus.Loaded, uint.MaxValue, 0u),
            (sign.ProgramIndexes[F], sign.Status, sign.CurrentDirection, sign.TargetDirection));
        Assert.Contains(sign, host.Collidables);
        Assert.Null(state.InteractLatchEntity);
        Assert.Null(hero.XCollisionEntity);
        Assert.False(IsLocked());
        Assert.Equal((0, 0, (sbyte)0, 0u),
            (hero.ForceX, hero.ForceY, hero.SlideEffectId, hero.TargetAnimationId));
        Assert.Equal((-10 * one, -7 * one, 0, 21 * one, 15 * one, 32 * one),
            (hero.ModX, hero.ModY, hero.ModZ, hero.Width + 1, hero.Height + 1, hero.Depth + 1));
        Assert.Equal((-10 * one, -6 * one, 0, 20 * one, 14 * one, 28 * one),
            (sign.ModX, sign.ModY, sign.ModZ, sign.Width + 1, sign.Height + 1, sign.Depth + 1));
        var collider = Assert.IsType<CollisionComponent>(arc.HeroEntity.GetComponent<CollisionComponent>());
        var fixture = Assert.Single(collider.Fixtures);
        var root = Assert.IsAssignableFrom<SceneComponent>(arc.HeroEntity.RootComponent);
        Assert.Equal(new Vector3(21, 15, 32), Assert.IsType<Box>(fixture.Shape).Size);
        Assert.Equal(new Vector3(0.5f, 0.5f, 16), collider.Position - root.Position + fixture.LocalPosition);

        int north = (int)AnimationTables.DirectionByButtons[(int)(PadState.Up >> 12)];
        var walk = Assert.IsAssignableFrom<IReadOnlyDictionary<int, AnimSetEntry>>(hero.AnimSetsByAnim)[1];
        Assert.Equal(0, AnimationTables.OffsetXList[north]);
        Assert.Equal(1, walk.Acceleration & 0xf);
        float maxNorth = -AnimationTables.OffsetYList[north] * walk.Speed / (float)one;
        float sweepEnd = startY - approachBudget * maxNorth;
        float flushY = (sign.PosY + sign.ModY + sign.Height + 1 - hero.ModY) / (float)one;
        Assert.Equal((1.625f, 596.625f, 599f, 9f), (maxNorth, sweepEnd, flushY, startY - flushY));
        Assert.Equal(approachBudget, 1 + (int)MathF.Ceiling((startY - flushY - maxNorth / 2) / maxNorth));

        const int left = 968, right = 989;
        float northEdge = sweepEnd - 7;
        var field = Assert.IsType<CellsCollisionField>(arc.RealWorld?.CollisionField);
        uint mask = controller.Settings.WalkabilityMask;
        Assert.Equal(0x10041u, mask);
        Assert.Equal(3f, controller.Settings.StepHeight);
        AssertSweepClear(startY + 8);

        var probe = Assert.IsType<MovementObstacleProbe>(arc.RealWorld?.MovementObstacleProbe);
        Assert.False(probe.TryFindObstacle(arc.HeroEntity, new Vector3(x, startY, z), out _));
        Assert.False(probe.TryFindObstacle(arc.HeroEntity, new Vector3(x, flushY, z), out _));
        Assert.True(probe.TryFindObstacle(arc.HeroEntity, new Vector3(x, MathF.BitDecrement(flushY), z), out var first));
        Assert.Same(sign.OwnerEntity, first);
        Assert.True(probe.TryFindObstacle(arc.HeroEntity, new Vector3(x, sweepEnd, z), out var last));
        Assert.Same(sign.OwnerEntity, last);

        var known = arc.Entities.ToHashSet();
        var births = new List<(int Sample, int Record, (double X, double Y, double Z) Position)>();
        var effects = Assert.IsType<EffectStage>(arc.Proxy.EffectStage).Reservoir;
        Assert.Empty(effects.ActiveSlots);
        var gameFlags = state.GameFlags.ToArray();
        var temporaryFlags = state.TemporaryFlags.ToArray();
        var portalFlags = host.Portals.Select(portal => portal.Flags).ToArray();
        var cells = Assert.IsType<CellStore>(arc.Proxy.CellMutator);
        var cellWrites = new List<(int Tick, int Cell)>();
        cells.CellsMutated += indices => cellWrites.AddRange(indices.Select(index => (arc.Frame, index)));
        var frames = new List<byte[]> { SampleFrame(arc, controller, serial, effects, births, cellWrites) };
        arc.OnFrame = () =>
        {
            Assert.False(WarpDirector.Instance.HasPendingArrival);
            Assert.False(WarpDirector.Instance.IsTransitionInProgress);
            Assert.Empty(effects.ActiveSlots);
            foreach (var actor in arc.Entities)
            {
                if (known.Add(actor))
                {
                    births.Add((arc.Frame, actor.EntityRefId, Position(actor)));
                }
            }

            Assert.True(hero.XCollisionEntity is null || hero.XCollisionEntity == sign);
            Assert.True(state.InteractLatchEntity is null || state.InteractLatchEntity == sign);
            Assert.True(host.ActiveCollisionEntity is null || host.ActiveCollisionEntity == sign);
            Assert.DoesNotContain(arc.Entities, actor => actor != sign && actor.MapEventProgramId == F);
            Assert.Equal(serial + (arc.Frame > approachBudget ? 1 : 0), director.OpenSerial);
            frames.Add(SampleFrame(arc, controller, serial, effects, births, cellWrites));
        };

        var approach = new List<double>();
        arc.HoldDirections(PadState.Up);
        while (arc.Frame < approachBudget)
        {
            Assert.Equal(mask, controller.Settings.WalkabilityMask);
            Assert.Null(hero.RidingEntity);
            Assert.Null(hero.PlatformEntity);
            Assert.Equal((0, 0), (hero.PreviousAdjustedForceX, hero.PreviousAdjustedForceY));
            if (arc.Frame > 0)
            {
                AssertSweepClear((float)Position(hero).Y + 8);
            }

            arc.OneFrame();
            var motion = controller.LastContact;
            Assert.Equal((x, z), (Position(hero).X, Position(hero).Z));
            Assert.Equal(0f, motion.RequestedH1Amount);
            Assert.InRange(motion.RequestedH2Amount, -maxNorth, 0);
            Assert.InRange(Position(hero).Y, sweepEnd, startY);
            approach.Add(Position(hero).Y);
            if (arc.Frame == 1)
            {
                Assert.Equal((1, 31, (840d, 376d, 272d)), Assert.Single(births));
                Assert.False(IsLocked(), "the loading birth must not lock control");
            }

            if (IsLocked() || hero.XCollisionEntity is not null || motion.H1Obstacle is not null
                || motion.H2Obstacle is not null || motion.H1Curtailed || motion.H2Curtailed)
            {
                break;
            }
        }

        arc.ReleaseDirections();
        int contact = arc.Frame;
        Assert.Equal(7, contact);
        Assert.Equal(new[] { 607.1875, 605.5625, 603.9375, 602.3125, 600.6875, 599.0625, 599 }, approach);
        Assert.False(IsLocked());
        Assert.Same(sign, hero.XCollisionEntity);
        Assert.Same(sign.OwnerEntity, controller.LastContact.H2Obstacle);
        Assert.Null(controller.LastContact.H1Obstacle);
        Assert.True(controller.LastContact.H2Curtailed);
        Assert.False(controller.LastContact.H1Curtailed);
        Assert.Equal((x, flushY, z), Position(hero));
        Assert.Equal((-1.625f, -0.0625f),
            (controller.LastContact.RequestedH2Amount, controller.LastContact.ActualH2Amount));
        Assert.Null(state.InteractLatchEntity);
        Assert.DoesNotContain(arc.Trace, step => step.Slot == F);
        uint facingHero = ScriptHelper.GetDirectionToTarget(hero.PosX - sign.PosX, hero.PosY - sign.PosY);
        Assert.Equal((0u, 0u, 0x1eu), (sign.CurrentDirection, sign.TargetDirection, facingHero));

        var shared = Assert.IsType<DialogueAsset>(arc.Runner.SharedDialogueAsset);
        Assert.True(shared.TryGetLineText("line:Shared_S020_p0", out var rawPage));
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
            () => !director.IsOpen || arc.Frame >= closeDeadline, "the map 6 sign 35 menu closes from the pad");
        Assert.False(IsLocked(), arc.StuckMessage("the map 6 sign 35 menu closes and releases control"));
        Assert.Equal(95, arc.Frame);
        Assert.Equal((x, flushY, z), Position(hero));
        Assert.Same(sign, state.InteractLatchEntity);
        arc.OneFrame();
        Assert.Equal((x, flushY, z), Position(hero));
        Assert.False(IsLocked());
        arc.Press(PadState.Down);
        Assert.Equal(97, arc.Frame);
        Assert.Equal((978d, 599.8125d, 176d), Position(hero));
        Assert.Null(hero.XCollisionEntity);
        Assert.Null(state.InteractLatchEntity);
        Assert.False(IsLocked());
        Assert.Equal(serial + 1, director.OpenSerial);
        Assert.Equal((0u, 0u), (sign.CurrentDirection, sign.TargetDirection));

        Assert.Empty(Roots(A));
        Assert.Equal(new[] { 168, 172, 252, 280, 320, 360, 420, 436, 440, 532, 624, 688, 828, 832, 1212, 1216, 1308, 1492 },
            Roots(B));
        Assert.Equal(new[] { 2092, 2324, 2300 }, Roots(C));
        AssertPath(C, 2092, 2092, 2096);
        AssertPath(C, 2324, 2324, 2325, 2326, 2330, 2340);
        AssertPath(C, 2300, 2300, 2308);
        AssertPath(B, 1492, 1492, 1497, 1499);
        Assert.Single(births);
        Assert.Null(arc.EntityByRecord(36));
        Assert.Equal(new ArcInstruction(0, B, 1492, 1497, 0x2d, EventTraceKind.Implemented),
            Assert.Single(arc.Trace, step => step.Opcode is 0x2d or 0x8a or 0x8b));
        Assert.Equal(31, document.Codes[1498]);
        Assert.Empty(cellWrites);
        Assert.Equal(new[] { (0, 436), (0, 696), (0, 1224), (2, 792), (2, 1276) },
            arc.Trace.Where(step => step is { Slot: B, Opcode: 0x05 }).Select(step => (step.Frame, step.Pc)));
        ExpectFlagSet(gameFlags, 0x0128);
        ExpectFlagSet(gameFlags, 0x02bc);
        ExpectFlagSet(gameFlags, 0x0582);
        Assert.Equal(gameFlags, state.GameFlags);
        Assert.Equal(temporaryFlags, state.TemporaryFlags);
        Assert.Equal(portalFlags, host.Portals.Select(portal => portal.Flags));
        Assert.Equal(new[]
        {
            (0, 688, 0xbd, 0xd8), (0, 691, 0xbf, 0xd8), (0, 1216, 0xbd, 0xe9), (0, 1219, 0xbf, 0xe9),
            (2, 834, 0xbf, 0xd8), (2, 1310, 0xbf, 0xe9), (4, 834, 0xbf, 0xd8), (4, 1310, 0xbf, 0xe9),
            (6, 834, 0xbf, 0xd8), (6, 1310, 0xbf, 0xe9), (94, 834, 0xbf, 0xd8), (94, 1310, 0xbf, 0xe9),
            (96, 834, 0xbf, 0xd8), (96, 1310, 0xbf, 0xe9)
        }, arc.Trace.Where(step => step.Kind == EventTraceKind.Degraded).Select(step =>
            (step.Frame, step.Pc, (int)step.Opcode, document.Codes[step.Pc + 1] | (document.Codes[step.Pc + 2] << 8))));
        Assert.Empty(arc.SkippedOrExceeded);

        ArcInstruction[] legacyTake =
        [
            new(7, F, pc, pc, 0x0d, EventTraceKind.Implemented),
            new(7, F, pc, pc + 3, 0xff, EventTraceKind.End)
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

        var normalizedTrace = arc.Trace.Where(step => !legacyTake.Contains(step)).ToArray();
        Assert.Equal(98, frames.Count);
        Assert.Equal(417, normalizedTrace.Length);
        output.WriteLine($"Compared {frames.Count} samples and {normalizedTrace.Length} ordered instructions.");
        output.WriteLine($"map6-sign35-frames={Digest(frames)}");
        output.WriteLine($"map6-sign35-trace={Digest(normalizedTrace)}");

        bool IsLocked() => director.IsOpen || state.PlayerControlFlags != 0
            || WarpDirector.Instance.HasPendingArrival || WarpDirector.Instance.IsTransitionInProgress;

        void AssertSweepClear(float south)
        {
            for (int px = left; px <= right; px++)
            for (int py = (int)northEdge; py <= (int)south; py++)
            {
                var point = new Vector3(px, py, z + controller.Settings.StepHeight);
                Assert.True(field.TrySampleGround(point, float.MaxValue, mask, out var sample));
                Assert.True(sample.IsWalkable, $"terrain ({px}, {py}) is blocked");
                Assert.Equal((176f, 11, 0, 0), (sample.GroundHeight, field.SampleRawCellHeight(point),
                    field.SampleRawWalkability(point), field.SampleGroundProperty(point)));
            }

            foreach (var actor in host.Collidables.Where(actor => actor != hero && actor != sign))
            {
                Assert.False(Overlaps(actor.PosX + actor.ModX, actor.Width + 1, left * one, right * one)
                    && Overlaps(actor.PosY + actor.ModY, actor.Height + 1, (int)(northEdge * one), (int)(south * one))
                    && Overlaps(actor.PosZ + actor.ModZ, actor.Depth + 1, z * one, (z + 32) * one),
                    $"record {actor.EntityRefId} overlaps the swept footprint");
            }
        }

        IEnumerable<int> Roots(int slot) => arc.Trace.Where(step => step.Slot == slot).Select(step => step.ProgramStart).Distinct();

        void AssertPath(int slot, int rootPc, params int[] pcs) =>
            Assert.Equal(pcs, arc.Trace.Where(step => step.Slot == slot && step.ProgramStart == rootPc)
                .Select(step => step.Pc).Distinct());
    }

    [Fact]
    public void Map6Sign34BoundedSouthApproachMatchesLegacyThroughTheRetreat()
    {
        var native = ReplaySign34();
        var legacy = ReplaySign34(native: false);

        const int F = ScriptHelper.ProgramFInteract;
        ArcInstruction[] legacyTake =
        [
            new(7, F, SignPc, SignPc, 0x0d, EventTraceKind.Implemented),
            new(7, F, SignPc, SignPc + 3, 0xff, EventTraceKind.End)
        ];
        Assert.Equal(legacyTake, legacy.Trace.Where(step => step.Slot == F));
        Assert.DoesNotContain(native.Trace, step => step.Slot == F);

        Assert.Equal(477, native.Trace.Length);
        Assert.Equal(legacy.Trace.Where(step => !legacyTake.Contains(step)), native.Trace);
        Assert.Equal(82, native.Frames.Count);
        Assert.Equal(native.Frames.Count, legacy.Frames.Count);
        for (int sample = 0; sample < native.Frames.Count; sample++)
        {
            Assert.True(legacy.Frames[sample].AsSpan().SequenceEqual(native.Frames[sample]),
                $"Native and legacy state diverged at sample {sample}.");
        }
    }

    private static Replay ReplaySign34(bool native = true)
    {
        const int A = ScriptHelper.ProgramALoad, B = ScriptHelper.ProgramBMap, C = ScriptHelper.ProgramCTick,
            F = ScriptHelper.ProgramFInteract;
        const int signRecord = 34, signProgram = 133, one = 1 << 16;
        const int x = 150, startY = 848, z = 32, approachBudget = 7, dialogueBudget = 600;
        var export = DialogueTestAssets.FindExportRoot();
        var (document, _) = DialogueTestAssets.LoadExportedMap(export, 6);
        Assert.Equal(SignPc, document.EventCodesFTable[signProgram & 0x7f]);
        Assert.Equal(new[] { 0x0d, 0x15, 0, 0xff }, document.Codes[SignPc..(SignPc + 4)]);

        using var arc = new ArcRun(new ArcSpec("Map6-SouthSign34", "Overworld", "Overworld 1,1-6", [],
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
        Assert.Equal(new[] { -1, 6, 16, 17, 18, 19, 20, 21, 22, 23, 30, 32, 33, 34, 35, 37 },
            arc.Entities.Select(actor => actor.EntityRefId).Order());
        Assert.Equal((x, startY, z), Position(hero));
        Assert.Equal((156d, 824d, 32d), Position(sign));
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
        Assert.False(WarpDirector.Instance.HasPendingArrival);
        Assert.False(WarpDirector.Instance.IsTransitionInProgress);

        int north = (int)AnimationTables.DirectionByButtons[(int)(PadState.Up >> 12)];
        var walk = Assert.IsAssignableFrom<IReadOnlyDictionary<int, AnimSetEntry>>(hero.AnimSetsByAnim)[1];
        Assert.Equal(0, AnimationTables.OffsetXList[north]);
        Assert.Equal(1, walk.Acceleration & 0xf);
        float maxNorth = -AnimationTables.OffsetYList[north] * walk.Speed / (float)one;
        float sweepEnd = startY - approachBudget * maxNorth;
        Assert.Equal((1.625f, 836.625f), (maxNorth, sweepEnd));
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
        Assert.Equal((839f, 9f), (flushY, startY - flushY));
        Assert.InRange(flushY, sweepEnd, startY);

        const int left = 140, right = 161, southEdge = 856;
        float northEdge = sweepEnd - 7;
        var field = Assert.IsType<CellsCollisionField>(arc.RealWorld?.CollisionField);
        uint mask = controller.Settings.WalkabilityMask;
        Assert.Equal(0x10041u, mask);
        Assert.Equal(3f, controller.Settings.StepHeight);
        AssertSweepClear(southEdge);

        var probe = Assert.IsType<MovementObstacleProbe>(arc.RealWorld?.MovementObstacleProbe);
        Assert.False(probe.TryFindObstacle(arc.HeroEntity, new Vector3(x, startY, z), out _));
        Assert.False(probe.TryFindObstacle(arc.HeroEntity, new Vector3(x, flushY, z), out _));
        Assert.True(probe.TryFindObstacle(arc.HeroEntity, new Vector3(x, MathF.BitDecrement(flushY), z), out var first));
        Assert.Same(sign.OwnerEntity, first);
        Assert.True(probe.TryFindObstacle(arc.HeroEntity, new Vector3(x, sweepEnd, z), out var last));
        Assert.Same(sign.OwnerEntity, last);

        var known = arc.Entities.ToHashSet();
        var births = new List<(int Sample, int Record, (double X, double Y, double Z) Position)>();
        var effects = Assert.IsType<EffectStage>(arc.Proxy.EffectStage).Reservoir;
        Assert.Empty(effects.ActiveSlots);
        var gameFlags = state.GameFlags.ToArray();
        var temporaryFlags = state.TemporaryFlags.ToArray();
        var portalFlags = host.Portals.Select(portal => portal.Flags).ToArray();
        var cells = Assert.IsType<CellStore>(arc.Proxy.CellMutator);
        var cellWrites = new List<(int Tick, int Cell)>();
        cells.CellsMutated += indices => cellWrites.AddRange(indices.Select(index => (arc.Frame, index)));
        var frames = new List<byte[]> { SampleFrame(arc, controller, serial, effects, births, cellWrites) };
        arc.OnFrame = () =>
        {
            Assert.False(WarpDirector.Instance.HasPendingArrival);
            Assert.False(WarpDirector.Instance.IsTransitionInProgress);
            Assert.Empty(effects.ActiveSlots);
            foreach (var actor in arc.Entities)
            {
                if (known.Add(actor))
                {
                    births.Add((arc.Frame, actor.EntityRefId, Position(actor)));
                }
            }

            Assert.True(hero.XCollisionEntity is null || hero.XCollisionEntity == sign);
            Assert.True(state.InteractLatchEntity is null || state.InteractLatchEntity == sign);
            Assert.True(host.ActiveCollisionEntity is null || host.ActiveCollisionEntity == sign);
            Assert.DoesNotContain(arc.Entities, actor => actor != sign && actor.MapEventProgramId == F);
            Assert.Equal(serial + (arc.Frame > approachBudget ? 1 : 0), director.OpenSerial);
            frames.Add(SampleFrame(arc, controller, serial, effects, births, cellWrites));
        };

        var approach = new List<double>();
        arc.HoldDirections(PadState.Up);
        while (arc.Frame < approachBudget && Position(hero).Y - maxNorth >= sweepEnd)
        {
            Assert.Equal(mask, controller.Settings.WalkabilityMask);
            Assert.Null(hero.RidingEntity);
            Assert.Null(hero.PlatformEntity);
            Assert.Equal((0, 0), (hero.PreviousAdjustedForceX, hero.PreviousAdjustedForceY));
            if (arc.Frame > 0)
            {
                AssertSweepClear((float)Position(hero).Y + 8);
            }

            arc.OneFrame();
            var motion = controller.LastContact;
            Assert.Equal((x, z), (Position(hero).X, Position(hero).Z));
            Assert.Equal(0f, motion.RequestedH1Amount);
            Assert.InRange(motion.RequestedH2Amount, -maxNorth, 0);
            Assert.InRange(Position(hero).Y, sweepEnd, startY);
            approach.Add(Position(hero).Y);
            if (arc.Frame == 1)
            {
                Assert.Equal((1, 31, (840d, 376d, 272d)), Assert.Single(births));
                Assert.Contains(arc.Trace, step => step is { Frame: 0, Slot: B, ProgramStart: 1492, Pc: 1497, Opcode: 0x2d });
            }

            if (hero.XCollisionEntity is not null || motion.H1Obstacle is not null || motion.H2Obstacle is not null
                || motion.H1Curtailed || motion.H2Curtailed || director.IsOpen || state.PlayerControlFlags != 0)
            {
                break;
            }
        }

        arc.ReleaseDirections();
        int contact = arc.Frame;
        Assert.Equal(7, contact);
        Assert.Equal(new[] { 847.1875, 845.5625, 843.9375, 842.3125, 840.6875, 839.0625, 839 }, approach);
        Assert.Same(sign, hero.XCollisionEntity);
        Assert.Same(sign.OwnerEntity, controller.LastContact.H2Obstacle);
        Assert.Null(controller.LastContact.H1Obstacle);
        Assert.True(controller.LastContact.H2Curtailed);
        Assert.False(controller.LastContact.H1Curtailed);
        Assert.Equal((x, flushY, z), Position(hero));
        Assert.Equal((-1.625f, -0.0625f),
            (controller.LastContact.RequestedH2Amount, controller.LastContact.ActualH2Amount));
        Assert.Null(state.InteractLatchEntity);
        Assert.False(director.IsOpen);
        Assert.Equal(0u, state.PlayerControlFlags);
        Assert.DoesNotContain(arc.Trace, step => step.Slot == F);
        uint facingHero = ScriptHelper.GetDirectionToTarget(hero.PosX - sign.PosX, hero.PosY - sign.PosY);
        Assert.Equal((0u, 0u, 0x02u), (sign.CurrentDirection, sign.TargetDirection, facingHero));

        var shared = Assert.IsType<DialogueAsset>(arc.Runner.SharedDialogueAsset);
        Assert.True(shared.TryGetLineText("line:Shared_S021_p0", out var rawPage));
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
            () => !director.IsOpen || arc.Frame >= closeDeadline, "the map 6 sign 34 menu closes from the pad");
        Assert.False(director.IsOpen, arc.StuckMessage("the map 6 sign 34 menu closes within its page budget"));
        Assert.Equal(79, arc.Frame);
        Assert.Equal((x, flushY, z), Position(hero));
        Assert.Equal(0u, state.PlayerControlFlags);
        Assert.Same(sign, state.InteractLatchEntity);
        arc.OneFrame();
        Assert.Equal((x, flushY, z), Position(hero));
        Assert.Equal(0u, state.PlayerControlFlags);
        arc.Press(PadState.Down);
        Assert.Equal(81, arc.Frame);
        Assert.Equal((150d, 839.8125d, 32d), Position(hero));
        Assert.Null(hero.XCollisionEntity);
        Assert.Null(state.InteractLatchEntity);
        Assert.False(director.IsOpen);
        Assert.Equal(serial + 1, director.OpenSerial);
        Assert.Equal(0u, state.PlayerControlFlags);
        Assert.Equal((0u, 0u), (sign.CurrentDirection, sign.TargetDirection));
        Assert.Empty(Roots(A));
        Assert.Equal(new[] { 168, 172, 252, 280, 320, 360, 420, 436, 440, 532, 624, 688, 828, 832, 1212, 1216, 1308, 1492 },
            Roots(B));
        AssertPath(B, 1492, 1492, 1497, 1499);
        Assert.Equal(new[] { 2092, 2324, 2300 }, Roots(C));
        AssertPath(C, 2092, 2092, 2096);
        AssertPath(C, 2324, 2324, 2325, 2326, 2330, 2340);
        AssertPath(C, 2300, 2300, 2308);
        Assert.Single(births);
        Assert.Null(arc.EntityByRecord(36));
        Assert.Equal(new ArcInstruction(0, B, 1492, 1497, 0x2d, EventTraceKind.Implemented),
            Assert.Single(arc.Trace.Where(step => step.Opcode is 0x2d or 0x8a or 0x8b)));
        Assert.Equal(31, document.Codes[1498]);
        Assert.DoesNotContain(arc.Trace, step => step.Opcode is 0x90 or 0xa2 or 0xa3);
        Assert.Empty(cellWrites);
        Assert.Contains(arc.Trace, step => step is { Frame: 0, Slot: B, Pc: 436, Opcode: 0x05 });
        Assert.Contains(arc.Trace, step => step is { Frame: 2, Slot: B, Pc: 764, Opcode: 0x05 });
        Assert.Contains(arc.Trace, step => step is { Frame: 2, Slot: B, Pc: 1267, Opcode: 0x05 });
        ExpectFlagSet(gameFlags, 0x0128);
        ExpectFlagSet(gameFlags, 0x02be);
        ExpectFlagSet(gameFlags, 0x0583);
        Assert.Equal(gameFlags, state.GameFlags);
        Assert.Equal(temporaryFlags, state.TemporaryFlags);
        Assert.Equal(portalFlags, host.Portals.Select(portal => portal.Flags));
        Assert.Equal(new[]
        {
            (0, 688, 0xbd, 0xd8), (0, 691, 0xbf, 0xd8), (0, 1216, 0xbd, 0xe9), (0, 1219, 0xbf, 0xe9),
            (2, 834, 0xbf, 0xd8), (2, 890, 0xbf, 0xd8), (2, 953, 0xbf, 0xd8), (2, 1310, 0xbf, 0xe9),
            (2, 1330, 0xbf, 0xe9), (5, 1337, 0xbf, 0xe9), (6, 960, 0xbf, 0xd8),
            (78, 1344, 0xbf, 0xe9), (80, 967, 0xbf, 0xd8)
        }, arc.Trace.Where(step => step.Kind == EventTraceKind.Degraded).Select(step =>
            (step.Frame, step.Pc, (int)step.Opcode, document.Codes[step.Pc + 1] | (document.Codes[step.Pc + 2] << 8))));
        Assert.Empty(arc.SkippedOrExceeded);

        return new Replay(arc.Trace.ToArray(), frames);

        void AssertSweepClear(float south)
        {
            for (int px = left; px <= right; px++)
            for (int py = (int)northEdge; py <= (int)south; py++)
            {
                var point = new Vector3(px, py, z + controller.Settings.StepHeight);
                Assert.True(field.TrySampleGround(point, float.MaxValue, mask, out var sample));
                Assert.True(sample.IsWalkable, $"terrain ({px}, {py}) is blocked");
                Assert.Equal(32f, sample.GroundHeight);
                Assert.Equal(0, field.SampleRawWalkability(point));
                Assert.Equal(0, field.SampleGroundProperty(point));
            }

            foreach (var actor in host.Collidables.Where(actor => actor != hero && actor != sign))
            {
                Assert.False(Overlaps(actor.PosX + actor.ModX, actor.Width + 1, left * one, right * one)
                    && Overlaps(actor.PosY + actor.ModY, actor.Height + 1, (int)(northEdge * one), (int)(south * one))
                    && Overlaps(actor.PosZ + actor.ModZ, actor.Depth + 1, z * one, (z + 32) * one),
                    $"record {actor.EntityRefId} overlaps the swept footprint");
            }
        }

        IEnumerable<int> Roots(int slot) => arc.Trace.Where(step => step.Slot == slot).Select(step => step.ProgramStart).Distinct();

        void AssertPath(int slot, int rootPc, params int[] pcs) =>
            Assert.Equal(pcs, arc.Trace.Where(step => step.Slot == slot && step.ProgramStart == rootPc)
                .Select(step => step.Pc).Distinct());
    }

    private sealed record Replay(ArcInstruction[] Trace, IReadOnlyList<byte[]> Frames);

    private static byte[] SampleFrame(ArcRun arc, CharacterControllerComponent controller, long serial,
        EffectReservoir effects, List<(int Sample, int Record, (double X, double Y, double Z) Position)> births,
        List<(int Tick, int Cell)> cellWrites)
    {
        var hero = arc.Hero;
        var host = (IScriptHost)arc.Proxy;
        var director = DialogueDirector.Instance;
        var state = ArcRun.State;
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
            Effects = effects.ActiveSlots.Count(),
            WarpDirector.Instance.HasPendingArrival,
            WarpDirector.Instance.IsTransitionInProgress,
            Births = births.Select(birth => new
            {
                birth.Sample, birth.Record,
                birth.Position.X, birth.Position.Y, birth.Position.Z
            }).ToArray(),
            Actors = arc.Entities.Select(actor => new
            {
                actor.Slot, actor.EntityRefId, actor.Status, actor.PosX, actor.PosY, actor.PosZ, actor.FloorHeight,
                actor.Flags, actor.TargetAnimationId, actor.CurrentDirection, actor.TargetDirection,
                actor.MapEventProgramId, Contact = actor.XCollisionEntity?.EntityRefId, actor.EntityBlockCount
            }).ToArray(),
            hero.CombinedVramFlagsOR,
            hero.ForceX,
            hero.ForceY,
            hero.PreviousAdjustedForceX,
            hero.PreviousAdjustedForceY,
            Riding = (hero.RidingEntity?.GameplayProxy as EntityScriptProxy)?.EntityRefId,
            Platform = (hero.PlatformEntity?.GameplayProxy as EntityScriptProxy)?.EntityRefId,
            controller.Settings.WalkabilityMask,
            motion.RequestedUpAmount,
            motion.RequestedH1Amount,
            motion.RequestedH2Amount,
            motion.ActualUpAmount,
            motion.ActualH1Amount,
            motion.ActualH2Amount,
            motion.H1Curtailed,
            motion.H2Curtailed,
            H1Obstacle = (motion.H1Obstacle?.GameplayProxy as EntityScriptProxy)?.EntityRefId,
            H2Obstacle = (motion.H2Obstacle?.GameplayProxy as EntityScriptProxy)?.EntityRefId
        });
    }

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
