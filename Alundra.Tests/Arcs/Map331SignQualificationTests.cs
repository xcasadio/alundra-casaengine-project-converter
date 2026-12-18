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
public sealed class Map331SignQualificationTests(ITestOutputHelper output)
{
    [Fact]
    public void Map331Sign99CrossesTheWalkabilityBitAndReleasesLatchOnRetreat()
    {
        const int A = ScriptHelper.ProgramALoad, B = ScriptHelper.ProgramBMap, C = ScriptHelper.ProgramCTick,
            F = ScriptHelper.ProgramFInteract;
        const int record = 99, program = 141, pc = 6780, one = 1 << 16;
        const int x = 394, startY = 816, z = 0, approachBudget = 7, dialogueBudget = 600;
        const string expectation = "ALUNDRA_MAP331_SIGN99_EXPECT_NATIVE";
        bool expectNative = Environment.GetEnvironmentVariable(expectation) switch
        {
            null or "0" => false,
            "1" => true,
            _ => throw new InvalidOperationException($"{expectation} must be 0 (legacy) or 1 (native).")
        };
        var export = DialogueTestAssets.FindExportRoot();
        var (document, _) = DialogueTestAssets.LoadExportedMap(export, 331);
        Assert.Equal(pc, document.EventCodesFTable[program & 0x7f]);
        Assert.Equal(new[] { 0x0d, 0x1f, 0, 0xff }, document.Codes[pc..(pc + 4)]);

        using var arc = new ArcRun(new ArcSpec("Map331-SouthSign99", "Church _ Graveyard",
            "Church _ Graveyard (probably for events)-331", [], 0, 0, 0, approachBudget + dialogueBudget + 3,
            RealController: true, Prefabs: true,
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
        Assert.Equal((396d, 792d, 0d), Position(sign));
        Assert.Equal((program, EntityStatus.Loaded, uint.MaxValue, 0u),
            (sign.ProgramIndexes[F], sign.Status, sign.CurrentDirection, sign.TargetDirection));
        Assert.Contains(sign, host.Collidables);
        Assert.Null(state.InteractLatchEntity);
        Assert.Null(hero.XCollisionEntity);
        Assert.False(IsLocked());
        Assert.Equal((0, 0, 0, (sbyte)0, 0u),
            (hero.Slope_18c, hero.ForceX, hero.ForceY, hero.SlideEffectId, hero.TargetAnimationId));

        Assert.Equal((-10 * one, -7 * one, 0, 21 * one, 15 * one, 32 * one), Volume(hero));
        Assert.Equal((-10 * one, -6 * one, 0, 20 * one, 14 * one, 28 * one), Volume(sign));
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
        Assert.Equal((1.625f, 804.625f, 807f, 9f), (maxNorth, sweepEnd, flushY, startY - flushY));
        Assert.Equal(approachBudget, 1 + (int)MathF.Ceiling((startY - flushY - maxNorth / 2) / maxNorth));

        const int left = 384, right = 405;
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
        (int Sample, int Record, (double X, double Y, double Z) Position)[] loadBirths =
        [
            (1, 8, (1044, 248, 48)), (1, 23, (1068, 248, 48)), (1, 32, (732, 504, 16)),
            (1, 106, (1068, 480, 64)), (1, 35, (852, 504, 16))
        ];
        var effects = Assert.IsType<EffectStage>(arc.Proxy.EffectStage).Reservoir;
        Assert.Empty(effects.ActiveSlots);
        var seenEffects = new HashSet<int>();
        var effectBirths = new List<(int Sample, int Record, bool MapTable, int Effect, int Animation, double X, double Y, double Z)>();
        var gameFlags = state.GameFlags.ToArray();
        var temporaryFlags = state.TemporaryFlags.ToArray();
        var portalFlags = host.Portals.Select(portal => portal.Flags).ToArray();
        var cells = Assert.IsType<CellStore>(arc.Proxy.CellMutator);
        const int mutationX = 30, mutationY = 48;
        Assert.Equal((0, 0x90), (cells.GetWalkability(mutationX, mutationY), cells.GetGroundProperty(mutationX, mutationY)));
        var cellWrites = new List<(int Tick, int X, int Y, int Walkability, int GroundProperty)>();
        var frames = new List<byte[]>();
        cells.CellsMutated += indices => cellWrites.AddRange(indices.Select(index =>
        {
            int column = index % 52, row = index / 52;
            return (arc.Frame, column, row, cells.GetWalkability(column, row), cells.GetGroundProperty(column, row));
        }));
        Observe();
        arc.OnFrame = Observe;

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
            Assert.Equal(arc.Frame == 1 ? -maxNorth / 2 : -maxNorth, motion.RequestedH2Amount);
            approach.Add(Position(hero).Y);
            if (arc.Frame == 1)
            {
                Assert.Equal(loadBirths, births);
                Assert.False(IsLocked(), "the loading births must not lock control");
            }

            if (IsLocked() || hero.XCollisionEntity is not null || host.ActiveCollisionEntity is not null
                || motion.H1Obstacle is not null || motion.H2Obstacle is not null || motion.H1Curtailed || motion.H2Curtailed)
            {
                break;
            }
        }

        arc.ReleaseDirections();
        Assert.Equal(approachBudget, arc.Frame);
        Assert.Equal(new[] { 815.1875, 813.5625, 811.9375, 810.3125, 808.6875, 807.0625, 807 }, approach);
        Assert.False(IsLocked());
        Assert.Same(sign, hero.XCollisionEntity);
        Assert.Same(sign.OwnerEntity, controller.LastContact.H2Obstacle);
        Assert.Null(controller.LastContact.H1Obstacle);
        Assert.False(controller.LastContact.H1Curtailed);
        Assert.True(controller.LastContact.H2Curtailed);
        Assert.Equal((x, flushY, z), Position(hero));
        Assert.Equal(-0.0625f, controller.LastContact.ActualH2Amount);
        Assert.Null(state.InteractLatchEntity);
        Assert.DoesNotContain(arc.Trace, step => step.Slot == F);
        uint facingHero = ScriptHelper.GetDirectionToTarget(hero.PosX - sign.PosX, hero.PosY - sign.PosY);
        Assert.Equal((0u, 0u, 1u), (sign.CurrentDirection, sign.TargetDirection, facingHero));

        var shared = Assert.IsType<DialogueAsset>(arc.Runner.SharedDialogueAsset);
        Assert.True(shared.TryGetLineText("line:Shared_S031_p0", out var rawPage));
        var page = DialogueCapturePresenter.ToFont3Text(YarnLineTextParser.Parse(rawPage));
        Assert.False(string.IsNullOrEmpty(page));
        arc.Press(PadState.Square);
        Assert.Equal(8, arc.Frame);
        Assert.Same(sign, state.InteractLatchEntity);
        Assert.Equal(F, sign.MapEventProgramId);
        Assert.True(director.IsOpen);
        Assert.Equal(page, director.CurrentLineForTests?.Text);
        Assert.Equal(Control.MenuOpen, state.PlayerControlFlags);
        Assert.Equal((0u, 0u), (sign.CurrentDirection, sign.TargetDirection));

        int closeDeadline = arc.Frame + dialogueBudget;
        arc.RunUntilPressingTheButtonOnEveryDialogueFrame(
            () => !director.IsOpen || arc.Frame >= closeDeadline, "the map 331 sign 99 menu closes from the pad");
        Assert.False(IsLocked(), arc.StuckMessage("the map 331 sign 99 menu closes and releases control"));
        Assert.Equal(94, arc.Frame);
        Assert.Same(sign, state.InteractLatchEntity);
        Assert.Equal((x, flushY, z), Position(hero));
        arc.OneFrame();
        Assert.Equal((x, flushY, z), Position(hero));
        Assert.False(IsLocked());
        arc.Press(PadState.Down);
        Assert.Equal(96, arc.Frame);
        Assert.Equal((394d, 807.8125d, 0d), Position(hero));
        Assert.Null(hero.XCollisionEntity);
        Assert.Null(state.InteractLatchEntity);
        Assert.False(IsLocked());
        Assert.Equal((0u, 0u), (sign.CurrentDirection, sign.TargetDirection));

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
        var comparableTrace = arc.Trace.Where(step => !legacyTake.Contains(step)).ToArray();
        Assert.Equal(501, comparableTrace.Length);
        Assert.Equal(97, frames.Count);
        Assert.Equal(new[] { 296, 372 }, Roots(A));
        Assert.Equal(new[] { 380, 468, 648, 800, 820, 896, 960, 980, 1132, 1264, 1352, 1384, 1544, 1816, 2016, 2144,
            2164, 2208, 2356, 2416, 2476, 2684 }, Roots(B));
        Assert.Equal(new[] { 6376, 6412, 2828 }, Roots(C));
        AssertPath(A, 296, 296, 300, 304);
        AssertPath(A, 372, 372, 376);
        AssertPath(C, 6376, 6376, 6377);
        AssertPath(C, 6412, 6412, 6413, 6414, 6418, 6428);
        AssertPath(C, 2828, 2828, 2830);
        Assert.Equal(loadBirths, births);
        Assert.Equal(new[] { (0, B, 889, 0x2d, 8), (0, B, 891, 0x2d, 23), (0, B, 956, 0x2d, 32),
            (0, B, 1304, 0x2d, 106), (0, B, 1341, 0x2d, 35) },
            arc.Trace.Where(step => step.Opcode is 0x2d or 0x8a or 0x8b).Select(step =>
                (step.Frame, step.Slot, step.Pc, step.Opcode, document.Codes[step.Pc + 1])));
        Assert.Equal(new[] { (0, B, 2689, 0x90, 5), (1, C, 2828, 0x90, 0) },
            arc.Trace.Where(step => step.Opcode is 0x90 or 0xa2 or 0xa3).Select(step =>
                (step.Frame, step.Slot, step.Pc, step.Opcode, document.Codes[step.Pc + 1])));
        Assert.Equal(new[]
        {
            (1, 4, true, 1, 0, 1116d, 744d, 16d), (1, 5, true, 2, 0, 108d, 360d, 112d),
            (2, 0, true, 0, 0, 1056d, 232d, 48d)
        }, effectBirths);
        Assert.Equal((0, mutationX, mutationY, 0, 0x10), Assert.Single(cellWrites));
        Assert.Contains(arc.Trace, step => step is { Frame: 0, Slot: B, Pc: 421, Opcode: 0x55 });
        Assert.Equal(gameFlags, state.GameFlags);
        Assert.Equal(temporaryFlags, state.TemporaryFlags);
        Assert.Equal(portalFlags, host.Portals.Select(portal => portal.Flags));
        Assert.DoesNotContain(arc.Trace, step => step.Opcode is 0x12 or 0x75 or 0xa5 or 0xa6 or 0xa7
            or 0xab or 0xbd or 0xbe or 0xbf);
        Assert.DoesNotContain(arc.Trace, step => step.Kind == EventTraceKind.Degraded);
        Assert.Empty(arc.SkippedOrExceeded);
        output.WriteLine($"Map331Sign99 states ({frames.Count}) SHA256: {Digest(frames)}");
        output.WriteLine($"Map331Sign99 ordered trace ({comparableTrace.Length}) SHA256: {Digest(comparableTrace)}");

        bool IsLocked() => director.IsOpen || state.PlayerControlFlags != 0
            || WarpDirector.Instance.HasPendingArrival || WarpDirector.Instance.IsTransitionInProgress;

        void Observe()
        {
            foreach (var actor in arc.Entities)
            {
                if (known.Add(actor))
                {
                    births.Add((arc.Frame, actor.EntityRefId, Position(actor)));
                }
            }
            foreach (var slot in effects.ActiveSlots)
            {
                if (seenEffects.Add(slot.Generation))
                {
                    effectBirths.Add((arc.Frame, slot.RecordIndex, slot.TargetMapTable,
                        slot.TargetEffect, slot.TargetAnimation, slot.X / (double)one, slot.Y / (double)one, slot.Z / (double)one));
                }
            }
            Assert.False(WarpDirector.Instance.HasPendingArrival);
            Assert.False(WarpDirector.Instance.IsTransitionInProgress);
            Assert.Equal(0, hero.Slope_18c);
            Assert.True(hero.XCollisionEntity is null || hero.XCollisionEntity == sign);
            Assert.True(state.InteractLatchEntity is null || state.InteractLatchEntity == sign);
            Assert.True(host.ActiveCollisionEntity is null || host.ActiveCollisionEntity == sign);
            Assert.DoesNotContain(arc.Entities, actor => actor != sign && actor.MapEventProgramId == F);
            Assert.Equal(serial + (arc.Frame > approachBudget ? 1 : 0), director.OpenSerial);
            frames.Add(SampleFrame());
        }

        byte[] SampleFrame()
        {
            var motion = controller.LastContact;
            uint walkabilityMask = controller.Settings.WalkabilityMask;
            var cellPoint = new Vector3(x, 808, z + controller.Settings.StepHeight);
            Assert.True(field.TrySampleGround(cellPoint, float.MaxValue, walkabilityMask, out var ground));
            int rawWalkability = field.SampleRawWalkability(cellPoint);
            Assert.Equal((0x02, true, 0f, Vector3.UnitZ),
                (rawWalkability, ground.IsWalkable, ground.GroundHeight, ground.Normal));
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
                CellWrites = cellWrites.Select(write => new
                {
                    write.Tick, write.X, write.Y, write.Walkability, write.GroundProperty
                }).ToArray(),
                MutatedCell = new
                {
                    Walkability = cells.GetWalkability(mutationX, mutationY),
                    GroundProperty = cells.GetGroundProperty(mutationX, mutationY)
                },
                SweptCell = new
                {
                    RawWalkability = rawWalkability,
                    ground.IsWalkable,
                    ground.GroundHeight,
                    Normal = new { ground.Normal.X, ground.Normal.Y, ground.Normal.Z },
                    GroundProperty = field.SampleGroundProperty(cellPoint)
                },
                Births = births.Select(birth => new
                {
                    birth.Sample, birth.Record, birth.Position.X, birth.Position.Y, birth.Position.Z
                }).ToArray(),
                EffectBirths = effectBirths.Select(effect => new
                {
                    effect.Sample, effect.Record, effect.MapTable, effect.Effect, effect.Animation, effect.X, effect.Y, effect.Z
                }).ToArray(),
                Effects = effects.ActiveSlots.Select(slot => new
                {
                    slot.Index, slot.Generation, slot.RecordIndex, slot.Mode, slot.TargetMapTable,
                    slot.TargetEffect, slot.TargetAnimation, slot.CurrentAnimation, slot.CurrentImageSetIndex,
                    slot.X, slot.Y, slot.Z, slot.ForceX, slot.ForceY, slot.ForceZ, slot.Destroying
                }).ToArray(),
                WarpDirector.Instance.HasPendingArrival,
                WarpDirector.Instance.IsTransitionInProgress,
                Actors = arc.Entities.Select(actor => new
                {
                    actor.Slot, actor.EntityRefId, actor.Status, actor.PosX, actor.PosY, actor.PosZ, actor.FloorHeight,
                    actor.Flags, actor.TargetAnimationId, actor.CurrentDirection, actor.TargetDirection,
                    actor.MapEventProgramId, Contact = actor.XCollisionEntity?.EntityRefId, actor.EntityBlockCount
                }).ToArray(),
                Collidables = host.Collidables.Select(actor => actor.Slot).ToArray(),
                hero.CombinedVramFlagsOR,
                hero.Slope_18c,
                hero.ForceX,
                hero.ForceY,
                hero.PreviousAdjustedForceX,
                hero.PreviousAdjustedForceY,
                Riding = (hero.RidingEntity?.GameplayProxy as EntityScriptProxy)?.EntityRefId,
                Platform = (hero.PlatformEntity?.GameplayProxy as EntityScriptProxy)?.EntityRefId,
                WalkabilityMask = walkabilityMask,
                controller.Settings.StepHeight,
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

        void AssertSweepClear(float south)
        {
            for (int px = left; px <= right; px++)
            for (int py = (int)northEdge; py <= (int)south; py++)
            {
                var point = new Vector3(px, py, z + controller.Settings.StepHeight);
                Assert.True(field.TrySampleGround(point, float.MaxValue, mask, out var sample));
                int expectedWalkability = py / 16 == 50 ? 0x02 : 0;
                Assert.True(sample.IsWalkable, $"terrain ({px}, {py}) is blocked");
                Assert.Equal((0f, Vector3.UnitZ, 0, expectedWalkability, 0), (sample.GroundHeight, sample.Normal,
                    field.SampleRawCellHeight(point), field.SampleRawWalkability(point), field.SampleGroundProperty(point)));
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

    private static string Digest<T>(T value) =>
        Convert.ToHexString(SHA256.HashData(JsonSerializer.SerializeToUtf8Bytes(value)));

    private static bool Overlaps(int min, int size, int sweepMin, int sweepMax) =>
        min < sweepMax && min + size > sweepMin;

    private static (int X, int Y, int Z, int Width, int Height, int Depth) Volume(EntityScriptProxy entity) =>
        (entity.ModX, entity.ModY, entity.ModZ, entity.Width + 1, entity.Height + 1, entity.Depth + 1);

    private static (double X, double Y, double Z) Position(EntityScriptProxy entity) =>
        (entity.PosX / 65536d, entity.PosY / 65536d, entity.PosZ / 65536d);
}
