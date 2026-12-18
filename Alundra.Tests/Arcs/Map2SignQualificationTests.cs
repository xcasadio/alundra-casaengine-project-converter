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
public sealed class Map2SignQualificationTests(ITestOutputHelper output)
{
    [Fact]
    public void Map2Sign29BoundedSouthApproachReachesLegacyMenuAndReleasesLatchOnRetreat()
    {
        const int A = ScriptHelper.ProgramALoad, B = ScriptHelper.ProgramBMap, C = ScriptHelper.ProgramCTick,
            F = ScriptHelper.ProgramFInteract;
        const int record = 29, program = 130, pc = 1388, one = 1 << 16;
        const int x = 1210, startY = 848, z = 32, approachBudget = 7, dialogueBudget = 600;
        const string expectation = "ALUNDRA_MAP2_SIGN29_EXPECT_NATIVE";
        bool expectNative = Environment.GetEnvironmentVariable(expectation) switch
        {
            null or "0" => false,
            "1" => true,
            _ => throw new InvalidOperationException($"{expectation} must be 0 (legacy) or 1 (native).")
        };
        var export = DialogueTestAssets.FindExportRoot();
        var (document, _) = DialogueTestAssets.LoadExportedMap(export, 2);
        Assert.Equal(pc, document.EventCodesFTable[program & 0x7f]);
        Assert.Equal(new[] { 0x0d, 0x16, 0, 0xff }, document.Codes[pc..(pc + 4)]);

        using var arc = new ArcRun(new ArcSpec("Map2-SouthSign29", "Overworld", "Overworld 0,1-2", [],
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
        Assert.Equal((1212d, 824d, 32d), Position(sign));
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
        Assert.Equal((1.625f, 836.625f, 839f, 9f), (maxNorth, sweepEnd, flushY, startY - flushY));
        Assert.Equal(approachBudget, 1 + (int)MathF.Ceiling((startY - flushY - maxNorth / 2) / maxNorth));

        const int left = 1200, right = 1221;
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
        var stage = Assert.IsType<EffectStage>(arc.Proxy.EffectStage);
        Assert.True(stage.HeroTileCaptured);
        Assert.Equal((50, 53), arc.HeroTileAtLoad);
        var effects = stage.Reservoir;
        Assert.Empty(effects.ActiveSlots);
        var seenEffects = new HashSet<int>();
        var effectBirths = new List<(int Sample, int Record, bool MapTable, int Effect, int Animation, int X, int Y, int Z)>();
        var gameFlags = state.GameFlags.ToArray();
        var temporaryFlags = state.TemporaryFlags.ToArray();
        var portalFlags = host.Portals.Select(portal => portal.Flags).ToArray();
        var cells = Assert.IsType<CellStore>(arc.Proxy.CellMutator);
        Assert.Equal((4, 0x80), (cells.GetWalkability(20, 28), cells.GetGroundProperty(20, 28)));
        Assert.Equal(new[] { 0, 0, 0x10, 0x10, 0x10 },
            Enumerable.Range(51, 5).Select(row => cells.GetGroundProperty(47, row)));
        var trackedCells = Enumerable.Range(51, 5).Select(row => (X: 47, Y: row)).Prepend((X: 20, Y: 28)).ToArray();
        var cellWrites = new List<(int Tick, int X, int Y, int Walkability, int GroundProperty)>();
        cells.CellsMutated += indices => cellWrites.AddRange(indices.Select(index =>
        {
            int column = index % 52, row = index / 52;
            return (arc.Frame, column, row, cells.GetWalkability(column, row), cells.GetGroundProperty(column, row));
        }));
        var frames = new List<byte[]>();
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
            Assert.InRange(motion.RequestedH2Amount, -maxNorth, 0);
            Assert.InRange(Position(hero).Y, sweepEnd, startY);
            approach.Add(Position(hero).Y);
            if (IsLocked() || hero.XCollisionEntity is not null || motion.H1Obstacle is not null
                || motion.H2Obstacle is not null || motion.H1Curtailed || motion.H2Curtailed)
            {
                break;
            }
        }

        arc.ReleaseDirections();
        int contact = arc.Frame;
        Assert.Equal(7, contact);
        Assert.Equal(new[] { 847.1875, 845.5625, 843.9375, 842.3125, 840.6875, 839.0625, 839 }, approach);
        Assert.False(IsLocked());
        Assert.Same(sign, hero.XCollisionEntity);
        Assert.Same(sign.OwnerEntity, controller.LastContact.H2Obstacle);
        Assert.Null(controller.LastContact.H1Obstacle);
        Assert.False(controller.LastContact.H1Curtailed);
        Assert.True(controller.LastContact.H2Curtailed);
        Assert.Equal((x, flushY, z), Position(hero));
        Assert.Equal((-1.625f, -0.0625f),
            (controller.LastContact.RequestedH2Amount, controller.LastContact.ActualH2Amount));
        Assert.Null(state.InteractLatchEntity);
        Assert.DoesNotContain(arc.Trace, step => step.Slot == F);
        uint facingHero = ScriptHelper.GetDirectionToTarget(hero.PosX - sign.PosX, hero.PosY - sign.PosY);
        Assert.Equal((0u, 0u, 1u), (sign.CurrentDirection, sign.TargetDirection, facingHero));

        var shared = Assert.IsType<DialogueAsset>(arc.Runner.SharedDialogueAsset);
        Assert.True(shared.TryGetLineText("line:Shared_S022_p0", out var rawPage));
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
            () => !director.IsOpen || arc.Frame >= closeDeadline, "the map 2 sign 29 menu closes from the pad");
        Assert.False(IsLocked(), arc.StuckMessage("the map 2 sign 29 menu closes and releases control"));
        Assert.Equal(98, arc.Frame);
        Assert.Equal((x, flushY, z), Position(hero));
        Assert.Same(sign, state.InteractLatchEntity);
        arc.OneFrame();
        Assert.Equal((x, flushY, z), Position(hero));
        Assert.False(IsLocked());
        arc.Press(PadState.Down);
        Assert.Equal(100, arc.Frame);
        Assert.Equal((1210d, 839.8125d, 32d), Position(hero));
        Assert.Null(hero.XCollisionEntity);
        Assert.Null(state.InteractLatchEntity);
        Assert.False(IsLocked());
        Assert.Equal(serial + 1, director.OpenSerial);
        Assert.Equal((0u, 0u), (sign.CurrentDirection, sign.TargetDirection));

        Assert.Equal(new[] { 208, 224, 240, 276 }, Roots(A));
        Assert.Equal(new[] { 284, 304, 396, 468, 508 }, Roots(B));
        Assert.Equal(new[] { 780, 812, 1244, 1296, 1328 }, Roots(C));
        AssertPath(A, 240, 240, 245, 250, 255, 260, 265, 272);
        AssertPath(B, 468, 468, 473, 504);
        AssertPath(B, 508, 508);
        AssertPath(C, 780, 780);
        AssertPath(C, 812, 812);
        AssertPath(C, 1244, 1244);
        AssertPath(C, 1296, 1296);
        AssertPath(C, 1328, 1328, 1329, 1330, 1340);
        Assert.DoesNotContain(arc.Trace, step => step.Opcode is 0x2d or 0x8a or 0x8b);
        Assert.DoesNotContain(arc.Trace, step => step.Opcode is 0x90 or 0xa2 or 0xa3);
        Assert.Equal((1, 2, true, 0, 0, 1080 * one, 888 * one, 32 * one), Assert.Single(effectBirths));
        Assert.Equal(new[]
        {
            (0, 20, 28, 0, 0), (0, 47, 51, 0, 0x10), (0, 47, 52, 0, 0x10),
            (0, 47, 53, 0, 0x10), (0, 47, 54, 0, 0x10), (0, 47, 55, 0, 0x10),
            (0, 47, 51, 0, 0x10), (0, 47, 52, 0, 0x10), (0, 47, 53, 0, 0x10),
            (0, 47, 54, 0, 0x10), (0, 47, 55, 0, 0x10)
        }, cellWrites);
        Assert.Equal(gameFlags, state.GameFlags);
        Assert.Equal(temporaryFlags, state.TemporaryFlags);
        Assert.Equal(portalFlags, host.Portals.Select(portal => portal.Flags));
        Assert.DoesNotContain(arc.Trace, step => step.Opcode is 0x12 or 0x75 or 0xa5 or 0xa6 or 0xa7
            or 0xab or 0xbd or 0xbe or 0xbf);
        Assert.DoesNotContain(arc.Trace, step => step.Kind == EventTraceKind.Degraded);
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
        Assert.Equal(101, frames.Count);
        Assert.Equal(197, normalizedTrace.Length);
        output.WriteLine($"Compared {frames.Count} samples and {normalizedTrace.Length} ordered instructions.");
        output.WriteLine($"map2-sign29-frames={Digest(frames)}");
        output.WriteLine($"map2-sign29-trace={Digest(normalizedTrace)}");

        bool IsLocked() => director.IsOpen || state.PlayerControlFlags != 0
            || WarpDirector.Instance.HasPendingArrival || WarpDirector.Instance.IsTransitionInProgress;

        void AssertRock(int id, int y, int height)
        {
            var rock = Assert.IsType<EntityScriptProxy>(arc.EntityByRecord(id));
            Assert.Equal((1152d, y, height), Position(rock));
            Assert.Equal(arc.Frame == 0 ? EntityStatus.Loaded : EntityStatus.Normal, rock.Status);
            Assert.Contains(rock, host.Collidables);
            Assert.Equal((-24 * one, -16 * one, 0, 48 * one, 32 * one, 32 * one),
                (rock.ModX, rock.ModY, rock.ModZ, rock.Width + 1, rock.Height + 1, rock.Depth + 1));
        }

        void Observe()
        {
            AssertRock(18, 840, 32);
            AssertRock(19, 872, 32);
            AssertRock(20, 800, 80);
            Assert.DoesNotContain(arc.Entities, actor => !known.Contains(actor));
            foreach (var slot in effects.ActiveSlots)
            {
                if (seenEffects.Add(slot.Generation))
                {
                    effectBirths.Add((arc.Frame, slot.RecordIndex, slot.TargetMapTable,
                        slot.TargetEffect, slot.TargetAnimation, slot.X, slot.Y, slot.Z));
                }
            }

            Assert.False(WarpDirector.Instance.HasPendingArrival);
            Assert.False(WarpDirector.Instance.IsTransitionInProgress);
            if (arc.Frame <= approachBudget)
            {
                Assert.False(IsLocked());
            }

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
                Cells = trackedCells.Select(cell => new
                {
                    cell.X, cell.Y,
                    Walkability = cells.GetWalkability(cell.X, cell.Y),
                    GroundProperty = cells.GetGroundProperty(cell.X, cell.Y)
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

        void AssertSweepClear(float south)
        {
            for (int px = left; px <= right; px++)
            for (int py = (int)northEdge; py <= (int)south; py++)
            {
                var point = new Vector3(px, py, z + controller.Settings.StepHeight);
                Assert.True(field.TrySampleGround(point, float.MaxValue, mask, out var sample));
                Assert.True(sample.IsWalkable, $"terrain ({px}, {py}) is blocked");
                Assert.Equal((32f, 2, 0, py < 848 ? 0 : 0x10), (sample.GroundHeight, field.SampleRawCellHeight(point),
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

    private static string Digest<T>(T value) =>
        Convert.ToHexString(SHA256.HashData(JsonSerializer.SerializeToUtf8Bytes(value)));

    private static bool Overlaps(int min, int size, int sweepMin, int sweepMax) =>
        min < sweepMax && min + size > sweepMin;

    private static (double X, double Y, double Z) Position(EntityScriptProxy entity) =>
        (entity.PosX / 65536d, entity.PosY / 65536d, entity.PosZ / 65536d);
}
