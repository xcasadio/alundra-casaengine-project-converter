#nullable enable
using System;
using System.Collections.Generic;
using System.Linq;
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
public sealed class Map15SignQualificationTests(ITestOutputHelper output)
{
    [Fact]
    public void Map15Sign3OffAxisSouthPadApproachMatchesLegacyThroughTheRetreat()
    {
        var native = ReplaySign3SouthApproach(native: true);
        var legacy = ReplaySign3SouthApproach(native: false);
        Assert.Equal(legacy.Trace, native.Trace);
        Assert.Equal(legacy.Frames.Count, native.Frames.Count);
        for (int sample = 0; sample < legacy.Frames.Count; sample++)
        {
            Assert.True(legacy.Frames[sample].SequenceEqual(native.Frames[sample]),
                $"Native and legacy state diverged at sample {sample}.");
        }
    }

    private Replay ReplaySign3SouthApproach(bool native)
    {
        const int signRecord = 3, signProgram = 132, signPc = 1056, one = 1 << 16;
        const int approachBudget = 7, dialogueBudget = 600;
        const int A = ScriptHelper.ProgramALoad, B = ScriptHelper.ProgramBMap, C = ScriptHelper.ProgramCTick,
            F = ScriptHelper.ProgramFInteract;
        const int x = 834, startY = 384, z = 112;
        var export = DialogueTestAssets.FindExportRoot();
        var (document, _) = DialogueTestAssets.LoadExportedMap(export, 15);
        Assert.Equal(signPc, document.EventCodesFTable[signProgram & 0x7f]);
        Assert.Equal(new[] { 0x0d, 0x26, 0, 0xff }, document.Codes[signPc..(signPc + 4)]);

        using var arc = new ArcRun(new ArcSpec("Map15-SouthSign3", "Overworld", "Overworld 3,2-15", [],
            0, 0, 0, approachBudget + 1 + dialogueBudget + 2, RealController: true, Prefabs: true,
            Arrival: new ArcArrival(x * one, startY * one, z * one, GameState.ResetAnimationId, 0)),
            beforeInitialize: world =>
                world.Game!.AssetContentManager.RegisterAssetLoader(typeof(TileSetData), new AssetLoader<TileSetData>()),
            exportRoot: export);
        if (!native)
        {
            arc.ConfigureImmediateDialogueDispatch(native: false);
        }

        var sign = Assert.IsType<EntityScriptProxy>(arc.EntityByRecord(signRecord));
        var hero = arc.Hero;
        var controller = Assert.IsType<CharacterControllerComponent>(hero.Controller);
        var host = (IScriptHost)arc.Proxy;
        var field = Assert.IsType<CellsCollisionField>(arc.RealWorld?.CollisionField);
        var probe = Assert.IsType<MovementObstacleProbe>(arc.RealWorld?.MovementObstacleProbe);
        var director = DialogueDirector.Instance;
        var state = ArcRun.State;
        long serial = director.OpenSerial;
        Assert.Equal((x, startY, z), Position(hero));
        Assert.Equal((840d, 360d, 112d), Position(sign));
        Assert.Equal((signProgram, EntityStatus.Loaded, uint.MaxValue, 0u),
            (sign.ProgramIndexes[F], sign.Status, sign.CurrentDirection, sign.TargetDirection));
        Assert.Null(state.InteractLatchEntity);
        Assert.False(director.IsOpen);
        Assert.Equal(0u, state.PlayerControlFlags);
        Assert.Null(hero.PlatformEntity);
        Assert.Equal((0, 0, 0, 0, 0, (sbyte)0, 0u),
            (hero.ForceX, hero.ForceY, hero.PreviousAdjustedForceX, hero.PreviousAdjustedForceY,
                hero.TileAttributes & 0xf, hero.SlideEffectId, hero.TargetAnimationId));

        int north = (int)AnimationTables.DirectionByButtons[(int)(PadState.Up >> 12)];
        var walk = Assert.IsAssignableFrom<IReadOnlyDictionary<int, AnimSetEntry>>(hero.AnimSetsByAnim)[1];
        Assert.Equal(0, AnimationTables.OffsetXList[north]);
        Assert.Equal(1, walk.Acceleration & 0xf);
        float maxNorth = -AnimationTables.OffsetYList[north] * walk.Speed / (float)one;
        Assert.Equal(1.625f, maxNorth);
        float sweepEnd = startY - approachBudget * maxNorth;
        Assert.Equal(372.625f, sweepEnd);

        Assert.Equal((-10 * one, -7 * one, 0, 21 * one, 15 * one, 32 * one),
            (hero.ModX, hero.ModY, hero.ModZ, hero.Width + 1, hero.Height + 1, hero.Depth + 1));
        Assert.Equal((-10 * one, -6 * one, 0, 20 * one, 14 * one, 28 * one),
            (sign.ModX, sign.ModY, sign.ModZ, sign.Width + 1, sign.Height + 1, sign.Depth + 1));
        Assert.Contains(sign, host.Collidables);
        var collision = Assert.IsType<CollisionComponent>(arc.HeroEntity.GetComponent<CollisionComponent>());
        var fixture = Assert.Single(collision.Fixtures);
        Assert.Equal(new Vector3(21, 15, 32), Assert.IsType<Box>(fixture.Shape).Size);
        var root = Assert.IsAssignableFrom<SceneComponent>(arc.HeroEntity.RootComponent);
        Assert.Equal(new Vector3(0.5f, 0.5f, 16), collision.Position - root.Position + fixture.LocalPosition);
        float flushY = (sign.PosY + sign.ModY + sign.Height + 1 - hero.ModY) / (float)one;
        Assert.Equal(375f, flushY);
        Assert.InRange(flushY, sweepEnd, startY);
        Assert.False(probe.TryFindObstacle(arc.HeroEntity, new Vector3(x, startY, z), out _));
        Assert.False(probe.TryFindObstacle(arc.HeroEntity, new Vector3(x, flushY, z), out _));
        Assert.True(probe.TryFindObstacle(arc.HeroEntity, new Vector3(x, MathF.BitDecrement(flushY), z), out var first));
        Assert.Same(sign.OwnerEntity, first);
        Assert.True(probe.TryFindObstacle(arc.HeroEntity, new Vector3(x, sweepEnd, z), out var last));
        Assert.Same(sign.OwnerEntity, last);
        foreach (var actor in host.Collidables.Where(actor => actor != hero && actor != sign))
        {
            Assert.False(Overlaps(actor.PosX + actor.ModX, actor.Width + 1, 824 * one, 845 * one)
                && Overlaps(actor.PosY + actor.ModY, actor.Height + 1, (int)((sweepEnd - 7) * one), 392 * one)
                && Overlaps(actor.PosZ + actor.ModZ, actor.Depth + 1, 112 * one, 144 * one));
        }

        // Include the whole uncurtailed seventh step, even below the initial Y=373 bound.
        for (int px = 824; px <= 845; px++)
        for (int py = (int)(sweepEnd - 7); py <= 392; py++)
        {
            var point = new Vector3(px, py, z + controller.Settings.StepHeight);
            Assert.True(field.TrySampleGround(point, float.MaxValue, controller.Settings.WalkabilityMask, out var sample));
            Assert.True(sample.IsWalkable, $"terrain ({px}, {py}) is blocked");
            Assert.Equal(112f, sample.GroundHeight);
            Assert.Equal(0, field.SampleRawWalkability(point));
            Assert.Equal(0, field.SampleGroundProperty(point));
        }

        var known = arc.Entities.ToHashSet();
        var births = new List<(int Sample, int Record)>();
        var gameFlags = state.GameFlags.ToArray();
        var temporaryFlags = state.TemporaryFlags.ToArray();
        var portalFlags = host.Portals.Select(portal => portal.Flags).ToArray();
        int cellWrites = 0;
        Assert.IsType<CellStore>(arc.Proxy.CellMutator).CellsMutated += indices => cellWrites += indices.Count;
        var effects = Assert.IsType<EffectStage>(arc.Proxy.EffectStage).Reservoir;
        var seenEffects = effects.ActiveSlots.Select(slot => (slot.Index, slot.Generation)).ToHashSet();
        var newEffects = new List<(int Sample, int Record, int Id)>();
        Assert.All(new[] { 0, 1, 2, 8, 10, 24 }, record => Assert.Null(arc.EntityByRecord(record)));
        var frames = new List<byte[]> { SampleFrame() };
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
                if (seenEffects.Add((slot.Index, slot.Generation)))
                {
                    newEffects.Add((arc.Frame, slot.RecordIndex, slot.TargetEffect));
                }
            }

            frames.Add(SampleFrame());
        };

        arc.HoldDirections(PadState.Up);
        var approach = new List<double>();
        for (int tick = 0; tick < approachBudget && Position(hero).Y - maxNorth >= sweepEnd; tick++)
        {
            arc.OneFrame();
            var motion = controller.LastContact;
            output.WriteLine($"Sample {arc.Frame}: {Position(hero)}; contact {hero.XCollisionEntity?.EntityRefId}; "
                + $"H2 {motion.RequestedH2Amount} -> {motion.ActualH2Amount}; control {state.PlayerControlFlags:X}.");
            Assert.Equal((x, z), (Position(hero).X, Position(hero).Z));
            Assert.Equal(0f, motion.RequestedH1Amount);
            Assert.InRange(motion.RequestedH2Amount, -maxNorth, 0);
            Assert.InRange(Position(hero).Y, sweepEnd, startY);
            approach.Add(Position(hero).Y);
            if (hero.XCollisionEntity is not null || motion.H1Curtailed || motion.H2Curtailed
                || director.IsOpen || state.PlayerControlFlags != 0
                || WarpDirector.Instance.HasPendingArrival || WarpDirector.Instance.IsTransitionInProgress)
            {
                break;
            }
        }

        arc.ReleaseDirections();
        int contact = arc.Frame;
        var position = Position(hero);
        Assert.Equal(7, contact);
        Assert.Equal(new[] { 383.1875, 381.5625, 379.9375, 378.3125, 376.6875, 375.0625, 375 }, approach);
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
        Assert.Equal((0u, 0u, 0x02u), (sign.CurrentDirection, sign.TargetDirection, facingHero));

        var shared = Assert.IsType<DialogueAsset>(arc.Runner.SharedDialogueAsset);
        Assert.True(shared.TryGetLineText("line:Shared_S038_p0", out var rawPage));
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
        Assert.Equal((0u, 0u), (sign.CurrentDirection, sign.TargetDirection));

        int closeDeadline = arc.Frame + dialogueBudget;
        arc.RunUntilPressingTheButtonOnEveryDialogueFrame(
            () => !director.IsOpen || arc.Frame >= closeDeadline, "the sign 3 menu closes from the pad");
        Assert.False(director.IsOpen, arc.StuckMessage("the sign 3 menu closes within its page budget"));
        Assert.Equal(90, arc.Frame);
        Assert.Equal(0u, state.PlayerControlFlags);
        Assert.Same(sign, state.InteractLatchEntity);
        arc.OneFrame();
        Assert.Equal(position, Position(hero));
        Assert.Equal(0u, state.PlayerControlFlags);
        arc.Press(PadState.Down);
        Assert.Equal(92, arc.Frame);
        Assert.Equal((834d, 375.8125d, 112d), Position(hero));
        Assert.Null(hero.XCollisionEntity);
        Assert.Null(state.InteractLatchEntity);
        Assert.False(director.IsOpen);
        Assert.Equal(serial + 1, director.OpenSerial);
        Assert.Equal(0u, state.PlayerControlFlags);
        Assert.Equal((0u, 0u), (sign.CurrentDirection, sign.TargetDirection));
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

        Assert.Equal(new[] { 72, 124, 136, 156, 248 }, Roots(B));
        AssertPath(B, 72, 72, 77, 78, 85);
        AssertPath(B, 124, 124, 129, 131, 133);
        AssertPath(B, 136, 136);
        AssertPath(B, 156, 156, 159, 164, 167, 170, 173, 175, 182, 194, 201, 204, 235, 238, 241, 244, 207, 210);
        AssertPath(B, 248, 248, 250, 255, 270, 275, 277, 282, 284, 289);
        Assert.Equal(new[] { 56 }, Roots(A));
        Assert.Equal(129, Assert.IsType<EntityScriptProxy>(arc.EntityByRecord(8)).ProgramIndexes[A]);
        AssertPath(A, 56, 56, 60, 63);
        Assert.Equal(new[] { 896 }, Roots(C));
        AssertPath(C, 896, 896, 897, 898, 902, 912);
        Assert.DoesNotContain(arc.Trace, step => step.Opcode is 0x53 or 0x8b);
        Assert.Equal(new[] { (1, 8) }, births);
        Assert.Equal(new[] { (1, 1, 0) }, newEffects);
        Assert.All(new[] { 0, 1, 2, 10, 24 }, record => Assert.Null(arc.EntityByRecord(record)));
        Assert.Equal(0, cellWrites);
        const int netFlag = 0x0583;
        Assert.Equal(0u, gameFlags[netFlag >> 5] & (1u << (netFlag & 31)));
        gameFlags[netFlag >> 5] |= 1u << (netFlag & 31);
        Assert.Equal(gameFlags, state.GameFlags);
        Assert.Equal(temporaryFlags, state.TemporaryFlags);
        Assert.Equal(portalFlags, host.Portals.Select(portal => portal.Flags));
        var degraded = arc.Trace.Where(step => step.Kind == EventTraceKind.Degraded).ToArray();
        Assert.Equal(new[] { (0, 156, 0xbd), (0, 159, 0xbf), (2, 250, 0xbf), (2, 270, 0xbf), (5, 277, 0xbf), (89, 284, 0xbf) },
            degraded.Select(step => (step.Frame, step.Pc, (int)step.Opcode)));
        Assert.All(degraded, step => Assert.Equal(new[] { 0xe9, 0 }, document.Codes[(step.Pc + 1)..(step.Pc + 3)]));
        Assert.Empty(arc.SkippedOrExceeded);
        Assert.Equal(93, frames.Count);
        return new Replay(arc.Trace.Where(step => !legacyTake.Contains(step)).ToArray(), frames);

        byte[] SampleFrame()
        {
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
                PortalFlags = host.Portals.Select(portal => portal.Flags).ToArray(),
                CellWrites = cellWrites,
                WarpDirector.Instance.HasPendingArrival,
                WarpDirector.Instance.IsTransitionInProgress,
                Births = births.Select(birth => new { birth.Sample, birth.Record }).ToArray(),
                Actors = arc.Entities.Select(actor => new
                {
                    actor.EntityRefId, actor.Status, actor.PosX, actor.PosY, actor.PosZ, actor.FloorHeight,
                    actor.Flags, actor.TargetAnimationId, actor.CurrentDirection, actor.TargetDirection,
                    actor.MapEventProgramId, Contact = actor.XCollisionEntity?.EntityRefId, actor.EntityBlockCount
                }).ToArray(),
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

        IEnumerable<int> Roots(int slot) => arc.Trace.Where(step => step.Slot == slot).Select(step => step.ProgramStart).Distinct();

        void AssertPath(int slot, int rootPc, params int[] pcs) =>
            Assert.Equal(pcs, arc.Trace.Where(step => step.Slot == slot && step.ProgramStart == rootPc)
                .Select(step => step.Pc).Distinct());
    }

    private sealed record Replay(ArcInstruction[] Trace, IReadOnlyList<byte[]> Frames);

    private static bool Overlaps(int min, int size, int sweepMin, int sweepMax) =>
        min < sweepMax && min + size > sweepMin;

    private static (double X, double Y, double Z) Position(EntityScriptProxy entity) =>
        (entity.PosX / 65536d, entity.PosY / 65536d, entity.PosZ / 65536d);
}
