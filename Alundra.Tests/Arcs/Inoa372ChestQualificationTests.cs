#nullable enable
using System;
using System.Collections.Generic;
using System.Linq;
using System.Security.Cryptography;
using System.Text;
using System.Text.Json;
using Alundra.Audio;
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
using CasaEngine.Framework.AI.Navigation;
using CasaEngine.Framework.Assets;
using CasaEngine.Framework.Assets.TileMap;
using CasaEngine.Framework.Dialogue.Assets;
using CasaEngine.Framework.Dialogue.Runtime;
using CasaEngine.Framework.Dialogue.Yarn;
using CasaEngine.Framework.Scene.Entities.Components;
using Microsoft.Xna.Framework;
using Xunit;
using Control = Alundra.Session.GameState.PlayerControlBits;

namespace Alundra.Tests.Arcs;

[Collection(MusicPlayerSingletonCollection.Name)]
public sealed class Inoa372ChestQualificationTests
{
    [Fact]
    public void Map372Chest8BoundedSouthApproachStopsAtTheLoadingLock()
    {
        const int A = ScriptHelper.ProgramALoad, B = ScriptHelper.ProgramBMap, F = ScriptHelper.ProgramFInteract;
        const int one = 1 << 16, x = 178, startY = 144, z = 16, budget = 12;
        var export = DialogueTestAssets.FindExportRoot();
        var (document, _) = DialogueTestAssets.LoadExportedMap(export, 372);
        Assert.Equal(348, document.EventCodesFTable[133 & 0x7f]);
        Assert.Equal(new[] { 0x0d, 9, 0, 0xff }, document.Codes[348..352]);

        using var arc = new ArcRun(new ArcSpec("Inoa372-SouthChest8", "Inoa", "Inoa (inner)-372", [],
            0, 0, 0, budget, RealController: true, Prefabs: true,
            Arrival: new ArcArrival(x * one, startY * one, z * one, GameState.ResetAnimationId, 0)),
            beforeInitialize: world =>
                world.Game!.AssetContentManager.RegisterAssetLoader(typeof(TileSetData), new AssetLoader<TileSetData>()),
            exportRoot: export);
        var hero = arc.Hero;
        var chest = Assert.IsType<EntityScriptProxy>(arc.EntityByRecord(8));
        var jess = Assert.IsType<EntityScriptProxy>(arc.EntityByRecord(0));
        var host = (IScriptHost)arc.Proxy;
        var controller = Assert.IsType<CharacterControllerComponent>(hero.Controller);
        var field = Assert.IsType<CellsCollisionField>(arc.RealWorld?.CollisionField);
        var director = DialogueDirector.Instance;
        var state = ArcRun.State;
        long serial = director.OpenSerial;
        uint mask = controller.Settings.WalkabilityMask;
        Assert.Equal((x, startY, z), Position(hero));
        Assert.Equal((133, EntityStatus.Loaded), (chest.ProgramIndexes[F], chest.Status));
        Assert.Contains(chest, host.Collidables);
        Assert.Equal(EntityStatus.Loaded, jess.Status);
        Assert.Contains(jess, host.Collidables);
        AssertAbsentBlocks();
        Assert.Null(arc.EntityByRecord(6));
        Assert.False(IsLocked());
        Assert.Null(hero.XCollisionEntity);
        Assert.Null(state.InteractLatchEntity);
        Assert.Equal(0x10041u, mask);
        Assert.Equal(3f, controller.Settings.StepHeight);
        Assert.Equal(0, PlayerManager.BootsLevelOf(state));
        Assert.Equal((0, 0), (hero.ForceX, hero.ForceY));

        var heroBox = Bounds(hero);
        var chestBox = Bounds(chest);
        Assert.Equal((168d, 137d, 16d, 189d, 152d, 48d), heroBox);
        Assert.Equal((168d, 113d, 16d, 191d, 128d, 31d), chestBox);
        Assert.Equal((194d, 129d, 16d, 214d, 143d, 48d), Bounds(jess));
        uint slope = 0xe00, flags = 0;
        foreach (int px in new[] { (int)heroBox.X0, (int)heroBox.X1 - 1 })
        foreach (int py in new[] { (int)heroBox.Y0, (int)heroBox.Y1 - 1 })
        {
            TerrainProbe.ProbeSlopeCorner(field, px, py, hero.PosZ + hero.ModZ, ref slope);
            TerrainProbe.ProbeVramFlagsCorner(field, px, py, hero.PosZ + hero.ModZ, out uint cornerFlags);
            flags |= cornerFlags;
        }
        Assert.Equal((0u, 0u), (slope >> 9, flags));
        int north = (int)AnimationTables.DirectionByButtons[(int)(PadState.Up >> 12)];
        var walk = Assert.IsAssignableFrom<IReadOnlyDictionary<int, AnimSetEntry>>(hero.AnimSetsByAnim)[1];
        Assert.Equal(0, AnimationTables.OffsetXList[north]);
        int force = -AnimationTables.OffsetYList[north] * walk.Speed;
        float speed = force / (float)one, initialStep = (force >> (walk.Acceleration & 0xf)) / (float)one;
        float flushY = (float)(chestBox.Y1 - (heroBox.Y0 - startY));
        double northEdge = heroBox.Y0 - budget * speed;
        Assert.Equal((0.8125f, 1.625f, 135f, 117.5d), (initialStep, speed, flushY, northEdge));
        for (int px = (int)heroBox.X0; px < heroBox.X1; px++)
        for (int py = (int)northEdge; py < heroBox.Y1; py++)
        {
            var point = new Vector3(px, (float)Math.Max(northEdge, py), z + controller.Settings.StepHeight);
            Assert.True(field.TrySampleGround(point, float.MaxValue, mask, out var sample));
            Assert.True(sample.IsWalkable, $"terrain ({px}, {point.Y}) is blocked");
            Assert.Equal((16f, Vector3.UnitZ, 1, 0, 0),
                (sample.GroundHeight, sample.Normal, field.SampleRawCellHeight(point),
                    field.SampleRawWalkability(point), field.SampleGroundProperty(point)));
        }
        var probe = Assert.IsType<MovementObstacleProbe>(arc.RealWorld?.MovementObstacleProbe);
        Assert.False(probe.TryFindObstacle(arc.HeroEntity, new Vector3(x, startY, z), out _));
        Assert.False(probe.TryFindObstacle(arc.HeroEntity, new Vector3(x, flushY, z), out _));
        Assert.True(probe.TryFindObstacle(arc.HeroEntity, new Vector3(x, MathF.BitDecrement(flushY), z), out var obstacle));
        Assert.Same(chest.OwnerEntity, obstacle);
        AssertSweepVolumesClear();

        var known = arc.Entities.ToHashSet();
        var effects = Assert.IsType<EffectStage>(arc.Proxy.EffectStage).Reservoir;
        Assert.Empty(effects.ActiveSlots);
        var writes = new List<int>();
        Assert.IsType<CellStore>(arc.Proxy.CellMutator).CellsMutated += writes.AddRange;
        var gameFlags = state.GameFlags.ToArray();
        var tempFlags = state.TemporaryFlags.ToArray();
        var portals = host.Portals.Select(portal => portal.Flags).ToArray();

        arc.HoldDirections(PadState.Up);
        while (arc.Frame < budget)
        {
            arc.OneFrame();
            var motion = controller.LastContact;
            if (IsLocked() || hero.XCollisionEntity is not null || host.ActiveCollisionEntity is not null
                || motion.H1Obstacle is not null || motion.H2Obstacle is not null || motion.H1Curtailed || motion.H2Curtailed)
            {
                break;
            }
        }
        arc.ReleaseDirections();

        Assert.Equal(1, arc.Frame);
        Assert.Equal(Control.ControlLocked, state.PlayerControlFlags);
        Assert.Equal((178d, 143.1875d, 16d), Position(hero));
        Assert.Equal(8.1875d, Position(hero).Y - flushY);
        var contact = controller.LastContact;
        Assert.Equal((0f, 0f, -initialStep, -initialStep),
            (contact.RequestedH1Amount, contact.ActualH1Amount, contact.RequestedH2Amount, contact.ActualH2Amount));
        Assert.False(contact.H1Curtailed);
        Assert.False(contact.H2Curtailed);
        Assert.Null(contact.H1Obstacle);
        Assert.Null(contact.H2Obstacle);
        Assert.Null(hero.XCollisionEntity);
        Assert.Null(host.ActiveCollisionEntity);
        Assert.Null(state.InteractLatchEntity);
        Assert.False(director.IsOpen);
        Assert.Equal(serial, director.OpenSerial);
        Assert.Equal((0, 0u), (hero.Slope_18c, hero.CombinedVramFlagsOR));
        Assert.Equal(mask, controller.Settings.WalkabilityMask);
        Assert.False(WarpDirector.Instance.HasPendingArrival);
        Assert.False(WarpDirector.Instance.IsTransitionInProgress);

        var bouquet = Assert.Single(arc.Entities, actor => !known.Contains(actor));
        Assert.Equal((6, EntityStatus.Normal), (bouquet.EntityRefId, bouquet.Status));
        Assert.Equal((192d, 144d, 32d, 216d, 160d, 48d), Bounds(bouquet));
        Assert.Contains(bouquet, host.Collidables);
        Assert.Equal((194d, 129d, 16d, 214d, 143d, 48d), Bounds(jess));
        AssertAbsentBlocks();
        AssertSweepVolumesClear();
        Assert.Equal(new ArcInstruction[]
        {
            new(0, B, 40, 40, 0x30, EventTraceKind.Implemented),
            new(0, B, 40, 45, 0x10, EventTraceKind.Implemented),
            new(0, B, 40, 46, 0x2d, EventTraceKind.Implemented),
            new(0, B, 40, 48, 0x09, EventTraceKind.Implemented),
            new(0, B, 40, 50, 0x0b, EventTraceKind.Implemented),
            new(0, A, 36, 36, 0x00, EventTraceKind.Break)
        }, arc.Trace);
        const int gate = 0x00e9;
        Assert.Equal((gate, 6), (document.Codes[41] | (document.Codes[42] << 8), document.Codes[47]));
        Assert.Equal(0u, gameFlags[gate >> 5] & (1u << (gate & 31)));
        Assert.Empty(effects.ActiveSlots);
        Assert.Empty(writes);
        Assert.Equal(gameFlags, state.GameFlags);
        Assert.Equal(tempFlags, state.TemporaryFlags);
        Assert.Equal(portals, host.Portals.Select(portal => portal.Flags));
        Assert.Empty(arc.SkippedOrExceeded);

        bool IsLocked() => director.IsOpen || state.PlayerControlFlags != 0
            || WarpDirector.Instance.HasPendingArrival || WarpDirector.Instance.IsTransitionInProgress;

        void AssertAbsentBlocks()
        {
            Assert.Null(arc.EntityByRecord(4));
            Assert.Null(arc.EntityByRecord(5));
        }

        void AssertSweepVolumesClear()
        {
            foreach (var actor in host.Collidables.Where(actor => actor != hero && actor != chest))
            {
                var other = Bounds(actor);
                Assert.False(other.X0 < heroBox.X1 && other.X1 > heroBox.X0
                    && other.Y0 < heroBox.Y1 && other.Y1 > northEdge && other.Z0 < heroBox.Z1 && other.Z1 > heroBox.Z0,
                    $"record {actor.EntityRefId} overlaps the swept footprint");
            }
        }
    }

    [Fact]
    public void Map372NeutralContinuationStallsAtTheSameRadiusWait()
    {
        const int one = 1 << 16;
        const int A = ScriptHelper.ProgramALoad, B = ScriptHelper.ProgramBMap, C = ScriptHelper.ProgramCTick;
        double[] expectedY = [143.1875, 141.5625, 139.9375, 138.3125, 136.6875, 135.0625, 135, 135];
        var export = DialogueTestAssets.FindExportRoot();
        var (document, _) = DialogueTestAssets.LoadExportedMap(export, 372);
        Assert.Equal(40, document.EventCodesBTable[1]);
        Assert.Equal(new[]
        {
            0x09, 0x10, 0x0b, 0x01, 0x20, 0x00, 0x1a, 0x00, 0x00,
            0x05, 0x00, 0x80, 0x35, 0x00, 0x80, 0x00
        }, document.Codes[48..64]);

        using var arc = new ArcRun(new ArcSpec("Inoa372-NeutralLoadingLock", "Inoa", "Inoa (inner)-372", [],
            0, 0, 0, expectedY.Length, RealController: true, Prefabs: true,
            Arrival: new ArcArrival(178 * one, 144 * one, 16 * one, GameState.ResetAnimationId, 0)),
            beforeInitialize: world =>
                world.Game!.AssetContentManager.RegisterAssetLoader(typeof(TileSetData), new AssetLoader<TileSetData>()),
            exportRoot: export);
        var hero = arc.Hero;
        var chest = Assert.IsType<EntityScriptProxy>(arc.EntityByRecord(8));
        var jess = Assert.IsType<EntityScriptProxy>(arc.EntityByRecord(0));
        var controller = Assert.IsType<CharacterControllerComponent>(hero.Controller);
        var state = ArcRun.State;
        var host = (IScriptHost)arc.Proxy;
        var director = DialogueDirector.Instance;
        long serial = director.OpenSerial;
        var known = arc.Entities.ToHashSet();
        var effects = Assert.IsType<EffectStage>(arc.Proxy.EffectStage).Reservoir;
        var writes = new List<int>();
        Assert.IsType<CellStore>(arc.Proxy.CellMutator).CellsMutated += writes.AddRange;
        var gameFlags = state.GameFlags.ToArray();
        var temporaryFlags = state.TemporaryFlags.ToArray();
        var portals = host.Portals.Select(portal => portal.Flags).ToArray();
        Assert.Equal((178d, 144d, 16d), Position(hero));
        Assert.Equal(0, PlayerManager.BootsLevelOf(state));
        Assert.Equal(0u, state.PlayerControlFlags);
        Assert.Equal(0u, state.GetFlag(0x00e9) & (1u << (0xe9 & 31)));
        Assert.Equal(0u, state.GetFlag(0x8000) & 1u);
        Assert.Null(arc.EntityByRecord(6));

        arc.Runner.TraceSink += step =>
        {
            if (step.ProgramSlot == B && step.CodeIndex == 50)
            {
                Assert.Same(hero, hero.LogicEntity);
                Assert.Equal((0, 50, 178 * one, 144 * one),
                    (step.Size, step.State.Parameters[1], step.State.Parameters[2], step.State.Parameters[3]));
            }
        };

        arc.Press(PadState.Up);
        var bouquet = Assert.Single(arc.Entities, actor => !known.Contains(actor));
        Assert.Equal((6, EntityStatus.Normal, 129, 132),
            (bouquet.EntityRefId, bouquet.Status, bouquet.ProgramIndexes[A], bouquet.ProgramIndexes[C]));
        var bouquetStart = Position(bouquet);
        Assert.Equal(129, jess.ProgramIndexes[C]);
        for (int tick = 0; tick < expectedY.Length; tick++)
        {
            if (tick != 0)
            {
                arc.OneFrame();
            }

            Assert.Equal((178d, expectedY[tick], 16d), Position(hero));
            Assert.Equal((1u, 1u, 0x10u, 0x10u),
                (hero.TargetAnimationId, hero.CurrentAnimationId, hero.TargetDirection, hero.CurrentDirection));
            Assert.Equal(Control.ControlLocked, state.PlayerControlFlags);
            Assert.Equal((204d, 136d, 16d), Position(jess));
            Assert.Equal(bouquetStart, Position(bouquet));
            Assert.Same(bouquet, Assert.Single(arc.Entities, actor => !known.Contains(actor)));
            Assert.Null(arc.EntityByRecord(3));
            Assert.Null(arc.EntityByRecord(4));
            Assert.Null(arc.EntityByRecord(5));
            Assert.Null(hero.WalkDetourPath);
            Assert.False(hero.WalkDetourAttempted);

            var motion = controller.LastContact;
            float requested = tick == 0 ? -0.8125f : -1.625f;
            float actual = tick switch { 6 => -0.0625f, 7 => 0f, _ => requested };
            Assert.Equal((0f, 0f, requested, actual),
                (motion.RequestedH1Amount, motion.ActualH1Amount, motion.RequestedH2Amount, motion.ActualH2Amount));
            Assert.Same(tick < 6 ? null : chest.OwnerEntity, motion.H2Obstacle);
            Assert.Same(tick < 6 ? null : chest, hero.XCollisionEntity);
            Assert.Equal(tick == 7 ? 1 : 0, hero.ForceAdjusted);
            Assert.Null(state.InteractLatchEntity);
            Assert.False(director.IsOpen);
            Assert.Equal(serial, director.OpenSerial);
            Assert.False(WarpDirector.Instance.HasPendingArrival);
            Assert.False(WarpDirector.Instance.IsTransitionInProgress);
            Assert.Empty(effects.ActiveSlots);
            Assert.Equal(gameFlags, state.GameFlags);
            Assert.Equal(temporaryFlags, state.TemporaryFlags);
            Assert.Equal(portals, host.Portals.Select(portal => portal.Flags));
        }

        var expectedTrace = new List<ArcInstruction>
        {
            new(0, B, 40, 40, 0x30, EventTraceKind.Implemented),
            new(0, B, 40, 45, 0x10, EventTraceKind.Implemented),
            new(0, B, 40, 46, 0x2d, EventTraceKind.Implemented),
            new(0, B, 40, 48, 0x09, EventTraceKind.Implemented),
            new(0, B, 40, 50, 0x0b, EventTraceKind.Implemented),
            new(0, A, 36, 36, 0x00, EventTraceKind.Break)
        };
        for (int tick = 1; tick < expectedY.Length; tick++)
        {
            expectedTrace.Add(new(tick, B, 40, 50, 0x0b, EventTraceKind.Implemented));
            if (tick is 3 or 5 or 7)
            {
                expectedTrace.Add(new(tick, C, 144, 144, 0x37, EventTraceKind.Implemented));
                foreach (int pc in new[] { 146, 151, 156, 161 })
                {
                    expectedTrace.Add(new(tick, C, 144, pc, 0x30, EventTraceKind.Implemented));
                }

                expectedTrace.Add(new(tick, C, 144, 166, 0x02, EventTraceKind.Implemented));
            }

            expectedTrace.Add(new(tick, C, 144, 144, 0x37, EventTraceKind.Implemented));
            expectedTrace.Add(new(tick, C, 280, 280, 0x36, EventTraceKind.Implemented));
            expectedTrace.Add(new(tick, C, 304, 304, 0x36, EventTraceKind.Implemented));
            expectedTrace.Add(tick == 1
                ? new(tick, C, 328, 328, 0x00, EventTraceKind.Break)
                : new(tick, C, 328, 329, 0xff, EventTraceKind.End));
        }

        Assert.Equal(expectedTrace, arc.Trace);
        Assert.Empty(writes);
    }

    [Fact]
    public void Map372DocumentedDestinationReachesFirstTemporaryFlagWait()
    {
        const int one = 1 << 16, x = 132, y = 296, z = 16, radius = 32, limit = 24;
        const int A = ScriptHelper.ProgramALoad, B = ScriptHelper.ProgramBMap, C = ScriptHelper.ProgramCTick;
        var export = DialogueTestAssets.FindExportRoot();
        using var arc = new ArcRun(new ArcSpec("Inoa372-DocumentedDestination", "Inoa", "Inoa (inner)-372", [],
            0, 0, 0, limit, RealController: true, Prefabs: true,
            Arrival: new ArcArrival(x * one, y * one, z * one, GameState.ResetAnimationId, GameState.ResetDirectionId)),
            beforeInitialize: world =>
                world.Game!.AssetContentManager.RegisterAssetLoader(typeof(TileSetData), new AssetLoader<TileSetData>()),
            exportRoot: export);
        var hero = arc.Hero;
        var host = (IScriptHost)arc.Proxy;
        var jess = Assert.IsType<EntityScriptProxy>(arc.EntityByRecord(0));
        var chest = Assert.IsType<EntityScriptProxy>(arc.EntityByRecord(8));
        var controller = Assert.IsType<CharacterControllerComponent>(hero.Controller);
        var field = Assert.IsType<CellsCollisionField>(arc.RealWorld?.CollisionField);
        var director = DialogueDirector.Instance;
        var state = ArcRun.State;
        Assert.Equal((x, y, z), Position(hero));
        Assert.Equal(0u, state.GetFlag(0x00e9) & (1u << (0xe9 & 31)));
        Assert.Equal(0u, state.GetFlag(0x8000) & 1u);
        Assert.Equal(0u, state.PlayerControlFlags);
        Assert.Equal(0, PlayerManager.BootsLevelOf(state));
        Assert.Equal((0, 0), (hero.ForceX, hero.ForceY));

        uint mask = controller.Settings.WalkabilityMask;
        Assert.Equal((0x10041u, 3f), (mask, controller.Settings.StepHeight));
        var box = Bounds(hero);
        Assert.Equal((122d, 289d, 16d, 143d, 304d, 48d), box);
        Assert.Equal((194d, 129d, 16d, 214d, 143d, 48d), Bounds(jess));
        Assert.Equal((168d, 113d, 16d, 191d, 128d, 31d), Bounds(chest));
        Assert.Contains(jess, host.Collidables);
        Assert.Contains(chest, host.Collidables);
        Assert.Null(arc.EntityByRecord(6));

        const int north = 0x10;
        var walk = Assert.IsAssignableFrom<IReadOnlyDictionary<int, AnimSetEntry>>(hero.AnimSetsByAnim)[1];
        Assert.Equal(0, AnimationTables.OffsetXList[north]);
        int force = -AnimationTables.OffsetYList[north] * walk.Speed;
        float speed = force / (float)one, firstStep = (force >> (walk.Acceleration & 0xf)) / (float)one;
        Assert.Equal((1.625f, 0.8125f), (speed, firstStep));
        int walkingTicks = 1 + (int)Math.Ceiling((radius - firstStep) / speed);
        int budget = walkingTicks + 2;
        Assert.InRange(budget, 1, limit);
        // Include one threshold overshoot and the two ticks needed to break and reach the flag wait.
        double northEdge = box.Y0 - radius - 3 * speed;
        for (int px = (int)box.X0; px < box.X1; px++)
        for (int py = (int)northEdge; py < box.Y1; py++)
        {
            var point = new Vector3(px, (float)Math.Max(northEdge, py), z + controller.Settings.StepHeight);
            Assert.True(field.TrySampleGround(point, float.MaxValue, mask, out var sample));
            Assert.True(sample.IsWalkable, $"terrain ({px}, {point.Y}) is blocked");
            Assert.Equal((16f, Vector3.UnitZ, 1, 0, py >= 288 ? 0x80 : 0),
                (sample.GroundHeight, sample.Normal, field.SampleRawCellHeight(point),
                    field.SampleRawWalkability(point), field.SampleGroundProperty(point)));
        }
        AssertSweepClear();

        var known = arc.Entities.ToHashSet();
        var effects = Assert.IsType<EffectStage>(arc.Proxy.EffectStage).Reservoir;
        var writes = new List<int>();
        Assert.IsType<CellStore>(arc.Proxy.CellMutator).CellsMutated += writes.AddRange;
        var gameFlags = state.GameFlags.ToArray();
        var expectedTemporaryFlags = state.TemporaryFlags.ToArray();
        var portals = host.Portals.Select(portal => portal.Flags).ToArray();
        long serial = director.OpenSerial;
        bool reachedWait = false;
        arc.Runner.TraceSink += step =>
        {
            if (step.ProgramSlot == B && step.CodeIndex == 50)
            {
                Assert.Same(hero, hero.LogicEntity);
                Assert.Equal((arc.Frame < walkingTicks ? 0 : 4, 50, x * one, y * one, (uint)north, 1u),
                    (step.Size, step.State.Parameters[1], step.State.Parameters[2], step.State.Parameters[3],
                        hero.TargetDirection, hero.TargetAnimationId));
            }
            if (step.ProgramSlot == B && step.CodeIndex == 60)
            {
                Assert.Equal(0, step.Size);
                Assert.Equal(1u, state.GetFlag(0x8000) & 1u);
                reachedWait = true;
            }
        };

        for (int tick = 0; tick < budget && !reachedWait; tick++)
        {
            int before = arc.Trace.Count;
            var previous = Position(hero);
            arc.OneFrame();
            var motion = controller.LastContact;
            var instructions = arc.Trace.Skip(before).ToArray();
            int[] mapPcs = tick switch
            {
                0 => [40, 45, 46, 48, 50],
                _ when tick < walkingTicks => [50],
                _ when tick == walkingTicks => [50, 54, 56],
                _ => [57, 60]
            };
            int[] entityPcs = tick switch
            {
                0 => [36],
                1 => [144, 280, 304, 328],
                _ when tick % 2 == 1 => [144, 146, 151, 156, 161, 166, 144, 280, 304, 329],
                _ => [144, 280, 304, 329]
            };
            Assert.Equal(mapPcs.Select(pc => (B, pc)).Concat(entityPcs.Select(pc => (tick == 0 ? A : C, pc))),
                instructions.Select(i => (i.Slot, i.Pc)));
            Assert.Equal((0u, 0u), (state.TickPad.ButtonsHold, state.TickPad.ButtonsJustPressed));
            Assert.Equal((x, z), (Position(hero).X, Position(hero).Z));
            Assert.Equal((uint)north, hero.TargetDirection);
            Assert.Equal(tick < walkingTicks ? 1u : 0u, hero.TargetAnimationId);
            float distance = tick == 0 || tick == walkingTicks ? firstStep : tick < walkingTicks ? speed : 0;
            Assert.Equal(distance, previous.Y - Position(hero).Y);
            Assert.Equal((0f, 0f, -distance, -distance),
                (motion.RequestedH1Amount, motion.ActualH1Amount, motion.RequestedH2Amount, motion.ActualH2Amount));
            Assert.Null(motion.H1Obstacle);
            Assert.Null(motion.H2Obstacle);
            Assert.Null(hero.XCollisionEntity);
            Assert.Null(host.ActiveCollisionEntity);
            Assert.False(motion.H1Curtailed);
            Assert.False(motion.H2Curtailed);
            Assert.False(hero.WalkDetourAttempted);
            Assert.Equal(Control.ControlLocked, state.PlayerControlFlags);
            Assert.Equal((204d, 136d, 16d), Position(jess));
            Assert.Null(state.InteractLatchEntity);
            Assert.False(director.IsOpen);
            Assert.Equal(serial, director.OpenSerial);
            Assert.False(WarpDirector.Instance.HasPendingArrival);
            Assert.False(WarpDirector.Instance.IsTransitionInProgress);
            Assert.Empty(effects.ActiveSlots);
            Assert.Equal(gameFlags, state.GameFlags);
            if (reachedWait)
            {
                expectedTemporaryFlags[0] |= 1;
            }
            Assert.Equal(expectedTemporaryFlags, state.TemporaryFlags);
            Assert.Equal(portals, host.Portals.Select(portal => portal.Flags));
            Assert.Equal(mask, controller.Settings.WalkabilityMask);
            var bouquet = Assert.Single(arc.Entities, actor => !known.Contains(actor));
            Assert.Equal((6, EntityStatus.Normal), (bouquet.EntityRefId, bouquet.Status));
            Assert.Equal((192d, 144d, 32d, 216d, 160d, 48d), Bounds(bouquet));
            Assert.Contains(bouquet, host.Collidables);
            AssertSweepClear();
            Assert.Empty(writes);
        }

        Assert.True(reachedWait);
        Assert.Equal(23, arc.Frame);
        Assert.Equal((132d, 261.875d, 16d), Position(hero));
        Assert.Equal(new ArcInstruction(0, A, 36, 36, 0x00, EventTraceKind.Break),
            Assert.Single(arc.Trace, i => i.Slot == A));
        Assert.All(arc.Trace, i => Assert.True(i.Kind is EventTraceKind.Implemented or EventTraceKind.Break or EventTraceKind.End,
            $"unexpected dispatch at {i}"));

        void AssertSweepClear()
        {
            foreach (var actor in host.Collidables.Where(actor => actor != hero))
            {
                var other = Bounds(actor);
                Assert.False(other.X0 < box.X1 && other.X1 > box.X0
                    && other.Y0 < box.Y1 && other.Y1 > northEdge && other.Z0 < box.Z1 && other.Z1 > box.Z0,
                    $"record {actor.EntityRefId} overlaps the swept footprint");
            }
        }
    }

    [Fact]
    public void Map372DocumentedDestinationBoundsJessFirstWestWalk()
    {
        const int one = 1 << 16, prelude = 23, limit = 50;
        const int A = ScriptHelper.ProgramALoad, B = ScriptHelper.ProgramBMap, C = ScriptHelper.ProgramCTick;
        const int west = 0x08, radius = 36;
        var export = DialogueTestAssets.FindExportRoot();
        var (document, _) = DialogueTestAssets.LoadExportedMap(export, 372);
        Assert.Equal(144, document.EventCodesCTable[1]);
        Assert.Equal(new[] { 0x37, 1, 0x30, 0, 0x80, 0x60, 0 }, document.Codes[144..151]);
        Assert.Equal(new[] { 0x09, west, 0x0b, 1, radius, 0 }, document.Codes[242..248]);

        using var arc = new ArcRun(new ArcSpec("Inoa372-JessFirstWestWalk", "Inoa", "Inoa (inner)-372", [],
            0, 0, 0, limit, RealController: true, Prefabs: true,
            Arrival: new ArcArrival(132 * one, 296 * one, 16 * one, GameState.ResetAnimationId, GameState.ResetDirectionId)),
            beforeInitialize: world =>
                world.Game!.AssetContentManager.RegisterAssetLoader(typeof(TileSetData), new AssetLoader<TileSetData>()),
            exportRoot: export);
        var hero = arc.Hero;
        var jess = Assert.IsType<EntityScriptProxy>(arc.EntityByRecord(0));
        var chest = Assert.IsType<EntityScriptProxy>(arc.EntityByRecord(8));
        var controller = Assert.IsType<CharacterControllerComponent>(jess.Controller);
        var field = Assert.IsType<CellsCollisionField>(arc.RealWorld?.CollisionField);
        var host = (IScriptHost)arc.Proxy;
        var state = ArcRun.State;
        var director = DialogueDirector.Instance;
        long serial = director.OpenSerial;
        var effects = Assert.IsType<EffectStage>(arc.Proxy.EffectStage).Reservoir;
        var writes = new List<int>();
        Assert.IsType<CellStore>(arc.Proxy.CellMutator).CellsMutated += writes.AddRange;
        var initial = arc.Entities.ToHashSet();
        var gameFlags = state.GameFlags.ToArray();
        var expectedTemporaryFlags = state.TemporaryFlags.ToArray();
        var portalFlags = host.Portals.Select(portal => portal.Flags).ToArray();
        Assert.Equal((132d, 296d, 16d), Position(hero));
        Assert.Equal(0u, state.GetFlag(0x00e9) & (1u << (0xe9 & 31)));
        Assert.Equal(0u, state.GetFlag(0x8000) & 1u);
        Assert.Equal(0u, state.PlayerControlFlags);

        for (int tick = 0; tick < prelude; tick++)
        {
            TickNeutral();
            Assert.Equal((204d, 136d, 16d), Position(jess));
        }

        var heroRest = Position(hero);
        Assert.Equal((132d, 261.875d, 16d), heroRest);
        Assert.Equal(new[] { (B, 57), (B, 60), (C, 144), (C, 280), (C, 304), (C, 329) },
            arc.Trace.Where(i => i.Frame == prelude - 1).Select(i => (i.Slot, i.Pc)));
        Assert.Equal(179, arc.Trace.Count);
        var bouquet = Assert.Single(arc.Entities, actor => !initial.Contains(actor));
        Assert.Equal((6, EntityStatus.Normal), (bouquet.EntityRefId, bouquet.Status));
        Assert.Equal((0, 0), (jess.ForceX, jess.ForceY));

        uint mask = controller.Settings.WalkabilityMask;
        float stepHeight = controller.Settings.StepHeight;
        Assert.Equal((0x40u, 3f), (mask, stepHeight));
        var box = Bounds(jess);
        Assert.Equal((194d, 129d, 16d, 214d, 143d, 48d), box);
        Assert.Equal((168d, 113d, 16d, 191d, 128d, 31d), Bounds(chest));
        Assert.Equal((192d, 144d, 32d, 216d, 160d, 48d), Bounds(bouquet));
        Assert.Contains(chest, host.Collidables);
        Assert.Contains(bouquet, host.Collidables);
        var walk = Assert.IsAssignableFrom<IReadOnlyDictionary<int, AnimSetEntry>>(jess.AnimSetsByAnim)[1];
        Assert.Equal(0, AnimationTables.OffsetYList[west]);
        int force = -AnimationTables.OffsetXList[west] * walk.Speed;
        float speed = force / (float)one, firstStep = (force >> (walk.Acceleration & 0xf)) / (float)one;
        Assert.Equal((1.5f, 0.75f), (speed, firstStep));
        int walkingTicks = 1 + (int)Math.Ceiling((radius - firstStep) / speed);
        // One frame publishes the animation; eligibility is checked before motion on the tick after the crossing.
        int budget = walkingTicks + 2;
        Assert.InRange(prelude + budget, prelude + 1, limit);
        double westEdge = box.X0 - radius - speed;
        for (int px = (int)westEdge; px < box.X1; px++)
        for (int py = (int)box.Y0; py < box.Y1; py++)
        {
            var point = new Vector3((float)Math.Max(westEdge, px), py, 16 + stepHeight);
            Assert.True(field.TrySampleGround(point, float.MaxValue, mask, out var sample));
            Assert.True(sample.IsWalkable, $"terrain ({point.X}, {py}) is blocked");
            Assert.Equal((16f, Vector3.UnitZ, 1, 0, 0),
                (sample.GroundHeight, sample.Normal, field.SampleRawCellHeight(point),
                    field.SampleRawWalkability(point), field.SampleGroundProperty(point)));
        }
        foreach (var actor in host.Collidables.Where(actor => actor != jess))
        {
            var other = Bounds(actor);
            Assert.False(other.X0 < box.X1 && other.X1 > westEdge && other.Y0 < box.Y1 && other.Y1 > box.Y0
                && other.Z0 < box.Z1 && other.Z1 > box.Z0, $"record {actor.EntityRefId} overlaps Jess's sweep");
        }

        var (startX, startY, startZ) = Position(jess);
        double finishX = startX - firstStep - (walkingTicks - 1) * speed;
        bool completed = false;
        arc.Runner.TraceSink += step =>
        {
            if (step.ProgramSlot == B)
            {
                Assert.Equal((60, 0), (step.CodeIndex, step.Size));
            }
            if (step.ProgramSlot != C || step.State.Parameters[0] != 144)
            {
                return;
            }

            Assert.Same(jess.EventProgramState, step.State);
            switch (step.CodeIndex)
            {
                case 144:
                    Assert.Equal(2, step.Size);
                    break;
                case 146:
                    Assert.Equal(96, step.Size);
                    break;
                case 244:
                    Assert.Equal((244, 204 * one, 136 * one, (uint)west, 1u),
                        (step.State.Parameters[1], step.State.Parameters[2], step.State.Parameters[3],
                            jess.TargetDirection, jess.TargetAnimationId));
                    var (x, y, z) = Position(jess);
                    Assert.Equal((startY, startZ), (y, z));
                    completed = step.Size == 4;
                    if (completed)
                    {
                        Assert.Equal(finishX, x);
                    }
                    else
                    {
                        Assert.Equal(0, step.Size);
                        Assert.InRange(startX - x, 0, radius - 1d / one);
                    }
                    break;
                case 250:
                    // This first suspension is dispatched atomically with the return from @244.
                    Assert.True(completed);
                    Assert.Equal((0, 250, (int)(finishX * one), 136 * one, 0u, 1u),
                        (step.Size, step.State.Parameters[1], step.State.Parameters[2], step.State.Parameters[3],
                            jess.TargetDirection, jess.TargetAnimationId));
                    break;
            }
        };
        for (int tick = 0; tick < budget && !completed; tick++)
        {
            int before = arc.Trace.Count;
            var previous = Position(jess);
            TickNeutral();
            var motion = controller.LastContact;
            int[] entityPcs = tick switch
            {
                0 => [144, 146, 242, 244, 280, 304, 329],
                _ when tick == budget - 1 => [244, 248, 250, 280, 304, 329],
                _ => [244, 280, 304, 329]
            };
            Assert.Equal(new[] { (B, 60) }.Concat(entityPcs.Select(pc => (C, pc))),
                arc.Trace.Skip(before).Select(i => (i.Slot, i.Pc)));

            var (dx, dy) = tick switch
            {
                0 => (0f, 0f),
                1 => (-firstStep, 0f),
                _ when completed => (-0.75f, 0.5f),
                _ => (-speed, 0f)
            };
            Assert.Equal((previous.X + dx, previous.Y + dy, startZ), Position(jess));
            Assert.Equal((dx, dx, dy, dy),
                (motion.RequestedH1Amount, motion.ActualH1Amount, motion.RequestedH2Amount, motion.ActualH2Amount));
            Assert.Null(motion.H1Obstacle);
            Assert.Null(motion.H2Obstacle);
            Assert.False(motion.H1Curtailed);
            Assert.False(motion.H2Curtailed);
            Assert.Null(jess.XCollisionEntity);
            Assert.Null(host.ActiveCollisionEntity);
            Assert.False(jess.WalkDetourAttempted);
            uint direction = completed ? 0u : west;
            Assert.Equal((direction, direction, 1u, 1u, EntityStatus.Normal),
                (jess.TargetDirection, jess.CurrentDirection, jess.TargetAnimationId, jess.CurrentAnimationId, jess.Status));
            Assert.Same(bouquet, Assert.Single(arc.Entities, actor => !initial.Contains(actor)));
            Assert.Equal(heroRest, Position(hero));
            Assert.Equal((0, 0, 0x10u, 0u), (hero.ForceX, hero.ForceY, hero.TargetDirection, hero.TargetAnimationId));
        }

        Assert.True(completed);
        Assert.Equal(50, arc.Frame);
        Assert.Equal((166.5d, 136.5d, 16d), Position(jess));
        Assert.Equal(0, jess.EntityBlockCount);
        Assert.Equal(new[] { (A, 1), (B, 57), (C, 261) },
            arc.Trace.GroupBy(i => i.Slot).OrderBy(g => g.Key).Select(g => (g.Key, g.Count())));

        void TickNeutral()
        {
            arc.OneFrame();
            Assert.Equal((0u, 0u), (state.TickPad.ButtonsHold, state.TickPad.ButtonsJustPressed));
            Assert.Equal(Control.ControlLocked, state.PlayerControlFlags);
            Assert.Null(state.InteractLatchEntity);
            Assert.False(director.IsOpen);
            Assert.Equal(serial, director.OpenSerial);
            Assert.False(WarpDirector.Instance.HasPendingArrival);
            Assert.False(WarpDirector.Instance.IsTransitionInProgress);
            Assert.Empty(effects.ActiveSlots);
            Assert.Empty(writes);
            Assert.Equal(gameFlags, state.GameFlags);
            if (arc.Frame == prelude)
            {
                expectedTemporaryFlags[0] |= 1;
            }
            Assert.Equal(expectedTemporaryFlags, state.TemporaryFlags);
            Assert.Equal(portalFlags, host.Portals.Select(portal => portal.Flags));
        }
    }

    [Fact]
    public void Map372DocumentedDestinationBoundsJessFirstDialogue() => ReplayJessFirstDialogue();

    [Fact]
    public void Map372DocumentedDestinationClosesJessMessageAndBoundsFirstRelay() =>
        ReplayJessFirstDialogue(arc => BoundFirstRelay(arc));

    [Fact]
    public void Map372DocumentedDestinationBoundsFirstTwoHeroContacts() =>
        ReplayJessFirstDialogue(arc => BoundFirstRelay(arc, run => BoundHeroContacts(run)));

    [Fact]
    public void Map372DocumentedDestinationBoundsJessSecondFlagRelay() =>
        ReplayJessFirstDialogue(arc => BoundFirstRelay(arc, run => BoundHeroContacts(run, settled => BoundSecondFlagRelay(settled))));

    [Fact]
    public void Map372DocumentedDestinationClosesJessFourPagesAndBoundsMapDialogue() =>
        ReplayJessFirstDialogue(arc => BoundFirstRelay(arc,
            run => BoundHeroContacts(run, settled => BoundSecondFlagRelay(settled, map => BoundMapDialogue(map)))));

    [Fact]
    public void Map372DocumentedDestinationBoundsScriptCloseAndControlReturn() =>
        ReplayJessFirstDialogue(arc => BoundFirstRelay(arc, run => BoundHeroContacts(run,
            settled => BoundSecondFlagRelay(settled, map => BoundMapDialogue(map, unlocked => BoundControlReturn(unlocked))))));

    [Fact]
    public void Map372DocumentedDestinationBoundsSouthChestContactAfterControlReturn() =>
        ReplayJessFirstDialogue(arc => BoundFirstRelay(arc, run => BoundHeroContacts(run,
            settled => BoundSecondFlagRelay(settled, map => BoundMapDialogue(map, unlocked => BoundControlReturn(unlocked, BoundSouthChest))))));

    [Fact]
    public void Map372DocumentedDestinationBoundsChestMenuAndLatchRelease() =>
        ReplayChestVisit(arc => BoundChestMenu(arc, expectNative: false),
            arc => arc.ConfigureImmediateDialogueDispatch(native: false));

    [Fact]
    public void Map372DocumentedDestinationChest8NativeMatchesLegacyThroughTheRetreat()
    {
        const int F = ScriptHelper.ProgramFInteract;
        var native = Replay();
        var legacy = Replay(native: false);

        // BoundChestMenu proves the exact legacy pair and no native F before filtering.
        Assert.Equal(7475, native.Trace.Length);
        Assert.Equal(legacy.Trace.Where(entry => entry.Step.Slot != F), native.Trace);
        Assert.Equal(1478, native.Frames.Count);
        Assert.Equal(native.Frames.Count, legacy.Frames.Count);
        for (int sample = 0; sample < native.Frames.Count; sample++)
        {
            if (!legacy.Frames[sample].AsSpan().SequenceEqual(native.Frames[sample]))
            {
                using var legacyState = JsonDocument.Parse(legacy.Frames[sample]);
                using var nativeState = JsonDocument.Parse(native.Frames[sample]);
                var fields = legacyState.RootElement.EnumerateObject()
                    .Where(field => field.Value.GetRawText() != nativeState.RootElement.GetProperty(field.Name).GetRawText())
                    .Select(field => field.Name);
                Assert.Fail($"Native and legacy state diverged at sample {sample}: {string.Join(", ", fields)}.");
            }
        }

        ((ArcInstruction Step, int Size)[] Trace, List<byte[]> Frames) Replay(bool native = true)
        {
            var frames = new List<byte[]>();
            var sizes = new List<int>();
            (ArcInstruction Step, int Size)[] trace = [];
            ReplayChestVisit(arc =>
            {
                BoundChestMenu(arc, expectNative: native);
                Assert.Equal(arc.Trace.Count, sizes.Count);
                trace = arc.Trace.Zip(sizes).ToArray();
            }, arc =>
            {
                if (!native)
                {
                    arc.ConfigureImmediateDialogueDispatch(native: false);
                }
                ObserveChestVisit(arc, frames, sizes);
            });
            return (trace, frames);
        }
    }

    private static void ReplayChestVisit(Action<ArcRun> finish, Action<ArcRun>? beforeFirstSample = null) =>
        ReplayJessFirstDialogue(arc => BoundFirstRelay(arc, run => BoundHeroContacts(run,
            settled => BoundSecondFlagRelay(settled, map => BoundMapDialogue(map,
                unlocked => BoundControlReturn(unlocked, approach => BoundSouthChest(approach, finish)))))), beforeFirstSample);

    private static void ObserveChestVisit(ArcRun arc, List<byte[]> frames, List<int> sizes)
    {
        const int F = ScriptHelper.ProgramFInteract;
        var state = ArcRun.State;
        var director = DialogueDirector.Instance;
        long serialAtArrival = director.OpenSerial;
        var box = director.Box;
        var hero = arc.Hero;
        var host = (IScriptHost)arc.Proxy;
        var controller = Assert.IsType<CharacterControllerComponent>(hero.Controller);
        var field = Assert.IsType<CellsCollisionField>(arc.RealWorld?.CollisionField);
        var effects = Assert.IsType<EffectStage>(arc.Proxy.EffectStage).Reservoir;
        var writes = new List<int[]>();
        Assert.IsType<CellStore>(arc.Proxy.CellMutator).CellsMutated += indices => writes.Add(indices.ToArray());
        arc.Runner.TraceSink += step => sizes.Add(step.Size);
        arc.OnFrame = Observe;
        Observe();

        void Observe()
        {
            Assert.Equal(frames.Count, arc.Frame);
            Assert.DoesNotContain(arc.Entities, actor => actor.MapEventProgramId == F &&
                (actor.EntityRefId != 8 || arc.Frame < 1329));
            var motion = controller.LastContact;
            var groundPoint = new Vector3(hero.PosX / 65536f, hero.PosY / 65536f, hero.PosZ / 65536f);
            frames.Add(JsonSerializer.SerializeToUtf8Bytes(new
            {
                arc.Frame,
                state.TickPad.ButtonsHold, state.TickPad.ButtonsJustPressed,
                state.PlayerControlFlags, state.PlayerStats.Hp,
                state.GameFlags, state.TemporaryFlags, state.NumberOfItems,
                Latch = state.InteractLatchEntity?.Slot,
                state.InteractLatchFacing, state.InteractLatchDirection,
                state.InteractLatchEntityX, state.InteractLatchEntityY, state.InteractLatchEntityZ,
                state.InteractLatchPlayerX, state.InteractLatchPlayerY, state.InteractLatchPlayerZ,
                ActiveCollision = host.ActiveCollisionEntity?.Slot,
                director.IsOpen, Opens = director.OpenSerial - serialAtArrival,
                director.PassCountForTests, director.PageCountForTests, director.PageIndexForTests,
                Page = director.CurrentLineForTests is { } line ? TextHash(line.Text) : null,
                Choices = director.ChoicesForTests.Select(TextHash).ToArray(),
                box.Phase, box.Y, box.CloseMode, box.TextFlags, box.IsWaitingForPress, box.IsTypingDone, box.CursorImage,
                box.GlyphCount,
                TextProgress = box.IsActive ? new { box.ScrollPixels, box.LineIndex } : null,
                Draw = box.Drawn ? new { box.ClipTop, box.ClipHeight, box.RowOffset, Rows = box.Lines.Select(TextHash).ToArray() } : null,
                Hero = Actor(hero),
                Actors = arc.Entities.Select(Actor).ToArray(),
                Collidables = host.Collidables.Select(actor => actor.Slot).ToArray(),
                FollowedByCamera = arc.Proxy.EntityFollowedByCamera?.Slot,
                CameraKicks = arc.Proxy.CameraKickOfTickForTests,
                controller.Settings.WalkabilityMask, controller.Settings.StepHeight, controller.IsGrounded,
                motion.RequestedUpAmount, motion.ActualUpAmount, motion.RequestedH1Amount, motion.ActualH1Amount,
                motion.RequestedH2Amount, motion.ActualH2Amount, motion.H1Curtailed, motion.H2Curtailed,
                H1Obstacle = (motion.H1Obstacle?.GameplayProxy as EntityScriptProxy)?.Slot,
                H2Obstacle = (motion.H2Obstacle?.GameplayProxy as EntityScriptProxy)?.Slot,
                Ground = new
                {
                    Height = field.SampleRawCellHeight(groundPoint), Walkability = field.SampleRawWalkability(groundPoint),
                    Property = field.SampleGroundProperty(groundPoint)
                },
                CellWrites = writes,
                PortalFlags = host.Portals.Select(portal => portal.Flags).ToArray(),
                WarpDirector.Instance.HasPendingArrival, WarpDirector.Instance.IsTransitionInProgress,
                Effects = effects.ActiveSlots.Select(slot => new
                {
                    slot.Index, slot.Generation, slot.RecordIndex, slot.Mode, slot.TargetMapTable, slot.TargetEffect,
                    slot.TargetAnimation, slot.CurrentAnimation, slot.CurrentImageSetIndex,
                    slot.X, slot.Y, slot.Z, slot.ForceX, slot.ForceY, slot.ForceZ, slot.Destroying
                }).ToArray(),
                BgmPlayer.Instance.CurrentMapSoundIndex, BgmPlayer.Instance.IsCurrentVoiceAlive,
                BgmPlayer.Instance.ResetSoundFlag, arc.Proxy.BgmFadeDirector.IsArmed
            }));
            writes.Clear();
        }

        static object Actor(EntityScriptProxy actor) => new
        {
            actor.Slot, actor.EntityRefId, actor.Index2, actor.Status, actor.Flags,
            actor.PosX, actor.PosY, actor.PosZ, actor.TileX, actor.TileY, actor.TileZ,
            actor.ModX, actor.ModY, actor.ModZ, actor.Width, actor.Height, actor.Depth, actor.FloorHeight, actor.IsOnGround,
            actor.CurrentDirection, actor.TargetDirection, actor.CurrentAnimationId, actor.TargetAnimationId,
            actor.ForceX, actor.ForceY, actor.ForceZ, actor.ForceStepX, actor.ForceStepY, actor.ForceAdjusted,
            actor.PreviousAdjustedForceX, actor.PreviousAdjustedForceY, actor.EntityBlockCount, actor.SlideCount,
            Contact = actor.XCollisionEntity?.Slot,
            Riding = (actor.RidingEntity?.GameplayProxy as EntityScriptProxy)?.Slot,
            Platform = (actor.PlatformEntity?.GameplayProxy as EntityScriptProxy)?.Slot,
            actor.MapEventProgramId,
            Script = new { actor.EventProgramState.CodeIndex, actor.EventProgramState.Sp, actor.EventProgramState.Result, actor.EventProgramState.Parameters }
        };

        static string TextHash(string text) => Convert.ToHexString(SHA256.HashData(Encoding.UTF8.GetBytes(text)));
    }

    private static void ReplayJessFirstDialogue(Action<ArcRun>? continuation = null, Action<ArcRun>? beforeFirstSample = null)
    {
        const int one = 1 << 16, prelude = 50, limit = 174;
        const uint south = 0, west = 8;
        const int A = ScriptHelper.ProgramALoad, B = ScriptHelper.ProgramBMap, C = ScriptHelper.ProgramCTick;
        var export = DialogueTestAssets.FindExportRoot();
        var (document, _) = DialogueTestAssets.LoadExportedMap(export, 372);
        Assert.Equal(new[]
        {
            0x09, 0x00, 0x0b, 1, 0x50, 0, 0x09, 0x08, 0x0b, 1, 0x24, 0,
            0x09, 0x00, 0x0b, 1, 0x10, 0, 0x1a, 0, 0x00, 0x0d, 0x80, 1, 0x39
        }, document.Codes[248..273]);

        using var arc = new ArcRun(new ArcSpec("Inoa372-JessFirstDialogue", "Inoa", "Inoa (inner)-372", [],
            0, 0, 0, limit, RealController: true, Prefabs: true,
            Arrival: new ArcArrival(132 * one, 296 * one, 16 * one, GameState.ResetAnimationId, GameState.ResetDirectionId)),
            beforeInitialize: world =>
                world.Game!.AssetContentManager.RegisterAssetLoader(typeof(TileSetData), new AssetLoader<TileSetData>()),
            exportRoot: export);
        beforeFirstSample?.Invoke(arc);
        var hero = arc.Hero;
        var jess = Assert.IsType<EntityScriptProxy>(arc.EntityByRecord(0));
        var controller = Assert.IsType<CharacterControllerComponent>(jess.Controller);
        var field = Assert.IsType<CellsCollisionField>(arc.RealWorld?.CollisionField);
        var host = (IScriptHost)arc.Proxy;
        var state = ArcRun.State;
        var director = DialogueDirector.Instance;
        int serial = director.OpenSerial;
        var initial = arc.Entities.ToHashSet();
        var gameFlags = state.GameFlags.ToArray();
        var temporaryFlags = state.TemporaryFlags.ToArray();
        var portalFlags = host.Portals.Select(portal => portal.Flags).ToArray();
        var effects = Assert.IsType<EffectStage>(arc.Proxy.EffectStage).Reservoir;
        var writes = new List<int>();
        Assert.IsType<CellStore>(arc.Proxy.CellMutator).CellsMutated += writes.AddRange;
        var mapAsset = Assert.IsType<DialogueAsset>(arc.Runner.MapDialogueAsset);
        Assert.True(mapAsset.TryGetLineText("line:M372_S000_p0", out var rawPage));
        var firstPage = DialogueCapturePresenter.ToFont3Text(YarnLineTextParser.Parse(rawPage));
        Assert.False(string.IsNullOrEmpty(firstPage));
        Assert.Equal((132d, 296d, 16d), Position(hero));
        Assert.Equal(0u, state.GetFlag(0x00e9) & (1u << (0xe9 & 31)));
        Assert.Equal(0u, state.GetFlag(0x8000) & 1);
        Assert.Equal(0u, state.PlayerControlFlags);

        var centers = new Dictionary<int, (int X, int Y)>();
        var lastSize = new Dictionary<int, int>();
        arc.Runner.TraceSink += RecordOpening;
        void RecordOpening(EventTraceRecord step)
        {
            if (step.ProgramSlot == B && arc.Frame >= prelude)
            {
                Assert.Equal((60, 0), (step.CodeIndex, step.Size));
            }
            if (step.ProgramSlot == C && arc.Frame >= prelude && step.CodeIndex is 280 or 304 or 329)
            {
                Assert.Equal(0, step.Size);
            }
            if (step.ProgramSlot != C || step.State.Parameters[0] != 144)
            {
                return;
            }
            Assert.Same(jess.EventProgramState, step.State);
            lastSize[step.CodeIndex] = step.Size;
            if (step.CodeIndex is 250 or 256 or 262)
            {
                var center = (step.State.Parameters[2], step.State.Parameters[3]);
                Assert.Equal(step.CodeIndex, step.State.Parameters[1]);
                if (!centers.TryAdd(step.CodeIndex, center))
                {
                    Assert.Equal(centers[step.CodeIndex], center);
                }
            }
        }

        for (int sample = 1; sample <= prelude; sample++)
        {
            TickNeutral();
            double heroY = sample <= 21 ? 296 - 0.8125 - (sample - 1) * 1.625 : 261.875;
            Assert.Equal((132d, heroY, 16d), Position(hero));
            var jessPosition = sample switch
            {
                <= 24 => (204d, 136d, 16d),
                < 50 => (204 - 0.75 - (sample - 25) * 1.5, 136d, 16d),
                _ => (166.5, 136.5, 16d)
            };
            Assert.Equal(jessPosition, Position(jess));
        }
        Assert.Equal(319, arc.Trace.Count);
        Assert.Equal(new[] { 60, 244, 248, 250, 280, 304, 329 },
            arc.Trace.Where(i => i.Frame == prelude - 1).Select(i => i.Pc));
        var bouquet = Assert.Single(arc.Entities, actor => !initial.Contains(actor));
        Assert.Equal((6, EntityStatus.Normal), (bouquet.EntityRefId, bouquet.Status));

        var anim = Assert.IsAssignableFrom<IReadOnlyDictionary<int, AnimSetEntry>>(jess.AnimSetsByAnim);
        Assert.Equal((128, 1, 0, 0), ((int)anim[1].Speed, (int)anim[1].Acceleration, (int)anim[0].Speed, (int)anim[0].Acceleration));
        var southStep = Velocity(south);
        var westStep = Velocity(west);
        Assert.Equal((new Vector2(0, 1), new Vector2(-1.5f, 0)), (southStep, westStep));
        Vector2 turn = (southStep + westStep) / 2;
        Walk(250, south, 80, new Vector2(167.25f, 136), turn, southStep, turn, [254, 256]);
        Assert.Equal((131, (165.75d, 217d, 16d)), (arc.Frame, Position(jess)));
        Walk(256, west, 36, new Vector2(166.5f, 216.5f), turn, westStep, turn, [260, 262]);
        Assert.Equal((156, (129d, 217.5d, 16d)), (arc.Frame, Position(jess)));
        Walk(262, south, 16, new Vector2(129.75f, 217), turn, southStep, southStep, [266, 268]);
        Assert.Equal((173, (129d, 234.5d, 16d)), (arc.Frame, Position(jess)));
        Assert.Equal((0u, 0u), (jess.TargetAnimationId, jess.CurrentAnimationId));
        Assert.Equal((2, 1), (lastSize[266], lastSize[268]));
        Assert.Equal(269, jess.EventProgramState.CodeIndex);

        TakeStep(Vector2.Zero, [269, 272], opening: true);
        Assert.Equal(limit, arc.Frame);
        Assert.Equal((3, 0), (lastSize[269], lastSize[272]));
        Assert.Equal(firstPage, director.CurrentLineForTests?.Text);
        Assert.Equal((0, 0, south, EntityStatus.Normal), (jess.ForceX, jess.ForceY, jess.CurrentDirection, jess.Status));
        Assert.Equal(0, jess.EntityBlockCount);
        Assert.Equal(new[] { (A, 1), (B, 181), (C, 764) },
            arc.Trace.GroupBy(i => i.Slot).OrderBy(g => g.Key).Select(g => (g.Key, g.Count())));
        arc.Runner.TraceSink -= RecordOpening;
        continuation?.Invoke(arc);

        Vector2 Velocity(uint direction) =>
            new Vector2(AnimationTables.OffsetXList[direction], AnimationTables.OffsetYList[direction]) * (anim[1].Speed / (float)one);

        void Walk(int pc, uint direction, int radius, Vector2 center, Vector2 entry, Vector2 cruise, Vector2 exit, int[] exitPcs)
        {
            Assert.Equal((0, ((int)(center.X * one), (int)(center.Y * one))), (lastSize[pc], centers[pc]));
            Assert.Equal((direction, direction, 1u, 1u), (jess.TargetDirection, jess.CurrentDirection, jess.TargetAnimationId, jess.CurrentAnimationId));
            Assert.Equal(((int)(entry.X * one), (int)(entry.Y * one)), (jess.ForceX, jess.ForceY));
            Assert.Equal((center.X + entry.X, center.Y + entry.Y, 16d), Position(jess));
            float accrued = direction == south ? entry.Y : -entry.X;
            float rate = direction == south ? cruise.Y : -cruise.X;
            int movementTicks = (int)Math.Ceiling((radius - accrued) / rate);
            // The first half-force is already applied; include the threshold-check tick and its residual motion.
            AssertSweep(movementTicks * cruise, exit);
            for (int tick = 0; tick < movementTicks; tick++)
            {
                TakeStep(cruise, [pc]);
                Assert.Equal(0, lastSize[pc]);
            }
            TakeStep(exit, new[] { pc }.Concat(exitPcs).ToArray());
            Assert.Equal(4, lastSize[pc]);
        }

        void AssertSweep(Vector2 movement, Vector2 exit)
        {
            uint mask = controller.Settings.WalkabilityMask;
            Assert.Equal((0x40u, 3f), (mask, controller.Settings.StepHeight));
            var box = Bounds(jess);
            double left = box.X0 + Math.Min(0, Math.Min(movement.X, movement.X + exit.X));
            double right = box.X1 + Math.Max(0, Math.Max(movement.X, movement.X + exit.X));
            double top = box.Y0 + Math.Min(0, Math.Min(movement.Y, movement.Y + exit.Y));
            double bottom = box.Y1 + Math.Max(0, Math.Max(movement.Y, movement.Y + exit.Y));
            for (int px = (int)left; px < right; px++)
            for (int py = (int)top; py < bottom; py++)
            {
                var point = new Vector3((float)Math.Max(px, left), (float)Math.Max(py, top), 16 + controller.Settings.StepHeight);
                Assert.True(field.TrySampleGround(point, float.MaxValue, mask, out var sample));
                Assert.True(sample.IsWalkable, $"terrain {point} is blocked at sample {arc.Frame}");
                Assert.Equal((16f, Vector3.UnitZ, 1, 0, 0),
                    (sample.GroundHeight, sample.Normal, field.SampleRawCellHeight(point),
                        field.SampleRawWalkability(point), field.SampleGroundProperty(point)));
            }
            foreach (var actor in host.Collidables.Where(actor => actor != jess))
            {
                var other = Bounds(actor);
                Assert.False(other.X0 < right && other.X1 > left && other.Y0 < bottom && other.Y1 > top
                    && other.Z0 < box.Z1 && other.Z1 > box.Z0, $"record {actor.EntityRefId} overlaps Jess's sweep at sample {arc.Frame}");
            }
        }

        void TakeStep(Vector2 expected, int[] jessPcs, bool opening = false)
        {
            int before = arc.Trace.Count;
            var (x, y, z) = Position(jess);
            TickNeutral(opening);
            Assert.Equal(new[] { (B, 60) }.Concat(jessPcs.Concat(new[] { 280, 304, 329 }).Select(pc => (C, pc))),
                arc.Trace.Skip(before).Select(i => (i.Slot, i.Pc)));
            var motion = controller.LastContact;
            Assert.Null(motion.H1Obstacle);
            Assert.Null(motion.H2Obstacle);
            Assert.False(motion.H1Curtailed);
            Assert.False(motion.H2Curtailed);
            Assert.Null(jess.XCollisionEntity);
            Assert.False(jess.WalkDetourAttempted);
            Assert.Equal((expected.X, expected.X, expected.Y, expected.Y),
                (motion.RequestedH1Amount, motion.ActualH1Amount, motion.RequestedH2Amount, motion.ActualH2Amount));
            Assert.Equal((x + expected.X, y + expected.Y, z), Position(jess));
            Assert.Equal((132d, 261.875d, 16d), Position(hero));
            Assert.Equal((0, 0, 0x10u, 0u), (hero.ForceX, hero.ForceY, hero.TargetDirection, hero.TargetAnimationId));
            Assert.Same(bouquet, Assert.Single(arc.Entities, actor => !initial.Contains(actor)));
        }

        void TickNeutral(bool opening = false)
        {
            arc.OneFrame();
            Assert.Equal((0u, 0u), (state.TickPad.ButtonsHold, state.TickPad.ButtonsJustPressed));
            Assert.Equal(Control.ControlLocked | (opening ? Control.MessageBox : 0u), state.PlayerControlFlags);
            Assert.Equal(opening, director.IsOpen);
            Assert.Equal(serial + (opening ? 1 : 0), director.OpenSerial);
            Assert.Null(state.InteractLatchEntity);
            Assert.Null(host.ActiveCollisionEntity);
            Assert.False(WarpDirector.Instance.HasPendingArrival);
            Assert.False(WarpDirector.Instance.IsTransitionInProgress);
            Assert.Empty(effects.ActiveSlots);
            Assert.Empty(writes);
            Assert.Equal(gameFlags, state.GameFlags);
            if (arc.Frame == 23)
            {
                temporaryFlags[0] |= 1;
            }
            Assert.Equal(temporaryFlags, state.TemporaryFlags);
            Assert.Equal(portalFlags, host.Portals.Select(portal => portal.Flags));
        }
    }

    private static void BoundFirstRelay(ArcRun arc, Action<ArcRun>? continuation = null)
    {
        const int one = 1 << 16, A = ScriptHelper.ProgramALoad, B = ScriptHelper.ProgramBMap, C = ScriptHelper.ProgramCTick;
        const uint east = 0x18;
        var export = DialogueTestAssets.FindExportRoot();
        var (document, _) = DialogueTestAssets.LoadExportedMap(export, 372);
        Assert.Equal(new[] { 0x35, 0, 0x80, 0, 0x05, 1, 0x80, 0x2d, 3, 0x2d, 4, 0x09, 0x18, 0x1a, 1, 0x24 },
            document.Codes[60..76]);
        Assert.Equal(new[] { 0x39, 0x06, 0, 0x80, 0x02, 0x7c, 0xff }, document.Codes[272..279]);
        Assert.Equal(new[] { 0x2d, 5, 0x09, 0x18, 0x0b, 1, 0x18, 0 }, document.Codes[212..220]);

        var director = DialogueDirector.Instance;
        var mapAsset = Assert.IsType<DialogueAsset>(arc.Runner.MapDialogueAsset);
        var pages = Enumerable.Range(0, 2).Select(index =>
        {
            Assert.True(mapAsset.TryGetLineText($"line:M372_S000_p{index}", out var rawPage));
            return YarnLineTextParser.Parse(rawPage);
        }).ToArray();
        var tokens = pages.SelectMany(DialogueDirector.Tokenize).ToArray();
        Assert.DoesNotContain(tokens, t => t.Kind == DialogueTokenKind.Flag);
        // A held Square steps a token each tick; allow the full scroll wait and its eight steps
        // per line break, two 18-tick slides, the page/close edges and the final typing pass.
        int closeBudget = tokens.Length + (tokens.Count(t => t.Kind == DialogueTokenKind.NewLine) + 1) * 18 + 2 * 18 + 8;
        int serial = director.OpenSerial;
        Assert.Equal((2, 0, 3), (director.PageCountForTests, director.PageIndexForTests, director.CloseMaskForTests));
        Assert.Equal("slide-in", director.Box.Phase);

        var state = ArcRun.State;
        var hero = arc.Hero;
        var jess = Assert.IsType<EntityScriptProxy>(arc.EntityByRecord(0));
        var host = (IScriptHost)arc.Proxy;
        var heroRest = Position(hero);
        var jessRest = Position(jess);
        var known = arc.Entities.ToHashSet();
        var gameFlags = state.GameFlags.ToArray();
        var temporaryFlags = state.TemporaryFlags.ToArray();
        var portalFlags = host.Portals.Select(portal => portal.Flags).ToArray();
        var effects = Assert.IsType<EffectStage>(arc.Proxy.EffectStage).Reservoir;
        var writes = new List<int>();
        Assert.IsType<CellStore>(arc.Proxy.CellMutator).CellsMutated += writes.AddRange;
        Assert.Equal(1u, temporaryFlags[0] & 3);
        foreach (int record in new[] { 3, 4, 5 })
        {
            Assert.Null(arc.EntityByRecord(record));
        }

        var relay = new List<(int Slot, int Pc, int Size, uint Flags)>();
        arc.Runner.TraceSink += RecordRelay;
        void RecordRelay(EventTraceRecord step) =>
            relay.Add((step.ProgramSlot, step.CodeIndex, step.Size, state.TemporaryFlags[0] & 3));
        bool priorEdge = false;
        int pageTurn = 0, closeRequest = 0;
        for (int tick = 0; tick < closeBudget && director.IsOpen; tick++)
        {
            bool slidingOut = director.Box.IsClosing;
            relay.Clear();
            if (slidingOut)
            {
                arc.LetGoOfTheDialogueButton();
                arc.OneFrame();
            }
            else
            {
                arc.OneFrameWithTheDialogueButton();
            }
            if (director.IsOpen)
            {
                AssertRelay((B, 60, 0, 1u), (C, 272, 0, 1u));
                if (director.PageIndexForTests == 1 && pageTurn == 0)
                {
                    Assert.True(priorEdge);
                    Assert.Equal(DialogueCapturePresenter.ToFont3Text(pages[1]), director.CurrentLineForTests?.Text);
                    pageTurn = arc.Frame;
                }
                if (!slidingOut && director.Box.IsClosing)
                {
                    Assert.True(priorEdge);
                    Assert.NotEqual(0, pageTurn);
                    Assert.True(director.Box.IsTypingDone);
                    closeRequest = arc.Frame;
                }
            }
            else
            {
                Assert.True(slidingOut);
                AssertRelay((B, 60, 0, 1u), (C, 272, 1, 1u), (C, 273, 3, 0u),
                    (C, 276, -132, 0u), (C, 144, 0, 0u));
                temporaryFlags[0] &= ~1u;
            }
            priorEdge = (state.TickPad.ButtonsJustPressed & PadState.Square) != 0;
            ObserveStable();
        }
        Assert.False(director.IsOpen, $"message still open after {closeBudget} ticks");
        Assert.Equal((312, 458, 476), (pageTurn, closeRequest, arc.Frame));
        int closed = arc.Frame;

        arc.LetGoOfTheDialogueButton();
        relay.Clear();
        arc.OneFrame();
        Assert.Equal(0u, state.TickPad.ButtonsHold);
        AssertRelay((B, 60, 3, 0u), (B, 63, 1, 0u), (C, 144, 0, 0u));
        ObserveStable();

        var controller = Assert.IsType<CharacterControllerComponent>(hero.Controller);
        var field = Assert.IsType<CellsCollisionField>(arc.RealWorld?.CollisionField);
        var walk = Assert.IsAssignableFrom<IReadOnlyDictionary<int, AnimSetEntry>>(hero.AnimSetsByAnim)[1];
        int force = AnimationTables.OffsetXList[east] * walk.Speed;
        float firstStep = (force >> (walk.Acceleration & 0x0f)) / (float)one;
        Assert.Equal(1.21875f, firstStep);
        Assert.Equal(0, AnimationTables.OffsetYList[east]);
        Assert.Equal((0, 0, 0), (hero.ForceX, hero.ForceY, hero.ForceAdjusted));
        var box = Bounds(hero);
        double right = box.X1 + firstStep;
        uint mask = controller.Settings.WalkabilityMask;
        Assert.Equal((0x10041u, 3f), (mask, controller.Settings.StepHeight));
        for (int px = (int)box.X0; px < right; px++)
        for (int py = (int)box.Y0; py < box.Y1; py++)
        {
            var point = new Vector3(px, (float)Math.Max(py, box.Y0), 16 + controller.Settings.StepHeight);
            Assert.True(field.TrySampleGround(point, float.MaxValue, mask, out var sample));
            Assert.True(sample.IsWalkable);
            Assert.Equal((16f, Vector3.UnitZ), (sample.GroundHeight, sample.Normal));
        }
        AssertNoOverlap();

        relay.Clear();
        arc.OneFrame();
        Assert.Equal(0u, state.TickPad.ButtonsHold);
        AssertRelay((B, 64, 3, 2u), (B, 67, 2, 2u), (B, 69, 2, 2u), (B, 71, 2, 2u),
            (B, 73, 2, 2u), (B, 75, 0, 2u), (C, 144, 2, 2u), (C, 146, 5, 2u),
            (C, 151, 61, 2u), (C, 212, 2, 2u), (C, 214, 2, 2u), (C, 216, 0, 2u));
        Assert.Equal(closed + 2, arc.Frame);
        Assert.Equal((heroRest.X + firstStep, heroRest.Y, heroRest.Z), Position(hero));
        Assert.Equal((east, 1u, 0), (hero.TargetDirection, hero.TargetAnimationId, hero.ForceAdjusted));
        var motion = controller.LastContact;
        Assert.Equal((firstStep, firstStep, 0f, 0f),
            (motion.RequestedH1Amount, motion.ActualH1Amount, motion.RequestedH2Amount, motion.ActualH2Amount));
        Assert.False(motion.H1Curtailed);
        Assert.False(motion.H2Curtailed);
        Assert.Null(motion.H1Obstacle);
        Assert.Null(motion.H2Obstacle);
        Assert.Null(hero.XCollisionEntity);
        Assert.Equal((east, 1u), (jess.TargetDirection, jess.TargetAnimationId));
        Assert.Equal(new[]
        {
            (3, EntityStatus.Normal, (228d, 264d, 16d)),
            (4, EntityStatus.Normal, (204d, 168d, 16d)),
            (5, EntityStatus.Loaded, (180d, 88d, 16d))
        }, arc.Entities.Where(actor => !known.Contains(actor)).OrderBy(actor => actor.EntityRefId)
            .Select(actor => (actor.EntityRefId, actor.Status, Position(actor))));
        AssertNoOverlap();
        temporaryFlags[0] |= 2;
        ObserveStable(final: true);
        Assert.Equal(new[] { (A, 1), (B, 491), (C, 1988) },
            arc.Trace.GroupBy(i => i.Slot).OrderBy(g => g.Key).Select(g => (g.Key, g.Count())));
        arc.Runner.TraceSink -= RecordRelay;
        continuation?.Invoke(arc);

        void AssertRelay(params (int Slot, int Pc, int Size, uint Flags)[] expected)
        {
            Assert.Equal(expected.Concat(new[]
            {
                (C, 280, 0, expected[^1].Flags), (C, 304, 0, expected[^1].Flags), (C, 329, 0, expected[^1].Flags)
            }), relay);
        }

        void AssertNoOverlap()
        {
            foreach (var actor in host.Collidables.Where(actor => actor != hero))
            {
                var other = Bounds(actor);
                Assert.False(other.X0 < right && other.X1 > box.X0 && other.Y0 < box.Y1 && other.Y1 > box.Y0
                    && other.Z0 < box.Z1 && other.Z1 > box.Z0, $"record {actor.EntityRefId} overlaps the first east step");
            }
        }

        void ObserveStable(bool final = false)
        {
            Assert.Equal(serial, director.OpenSerial);
            Assert.Empty(director.ChoicesForTests);
            Assert.Equal(Control.ControlLocked | (director.IsOpen ? Control.MessageBox : 0u), state.PlayerControlFlags);
            Assert.Equal(jessRest, Position(jess));
            if (!final)
            {
                Assert.Equal(heroRest, Position(hero));
                Assert.True(known.SetEquals(arc.Entities));
            }
            Assert.Equal(gameFlags, state.GameFlags);
            Assert.Equal(temporaryFlags, state.TemporaryFlags);
            Assert.Equal(portalFlags, host.Portals.Select(portal => portal.Flags));
            Assert.Null(state.InteractLatchEntity);
            Assert.Null(host.ActiveCollisionEntity);
            Assert.False(WarpDirector.Instance.HasPendingArrival);
            Assert.False(WarpDirector.Instance.IsTransitionInProgress);
            Assert.Empty(effects.ActiveSlots);
            Assert.Empty(writes);
        }
    }

    private static void BoundHeroContacts(ArcRun arc, Action<ArcRun>? continuation = null)
    {
        const int one = 1 << 16, A = ScriptHelper.ProgramALoad, B = ScriptHelper.ProgramBMap, C = ScriptHelper.ProgramCTick;
        const uint east = 0x18, north = 0x10;
        var export = DialogueTestAssets.FindExportRoot();
        var (document, _) = DialogueTestAssets.LoadExportedMap(export, 372);
        Assert.Equal(new[] { 0x24, 0x09, 0x10, 0x37, 5, 0x2e, 3, 0x24, 0x1a, 0, 0x2e, 4, 0, 0x35, 1, 0x80 },
            document.Codes[75..91]);
        Assert.Equal(new[] { 0x0b, 1, 0x18, 0, 0x09, 0x10, 0x24 }, document.Codes[216..223]);

        var hero = arc.Hero;
        var jess = Assert.IsType<EntityScriptProxy>(arc.EntityByRecord(0));
        var block3 = Assert.IsType<EntityScriptProxy>(arc.EntityByRecord(3));
        var block4 = Assert.IsType<EntityScriptProxy>(arc.EntityByRecord(4));
        var block5 = Assert.IsType<EntityScriptProxy>(arc.EntityByRecord(5));
        var bouquet = Assert.IsType<EntityScriptProxy>(arc.EntityByRecord(6));
        var heroController = Assert.IsType<CharacterControllerComponent>(hero.Controller);
        var jessController = Assert.IsType<CharacterControllerComponent>(jess.Controller);
        var field = Assert.IsType<CellsCollisionField>(arc.RealWorld?.CollisionField);
        var host = (IScriptHost)arc.Proxy;
        var state = ArcRun.State;
        var director = DialogueDirector.Instance;
        int serial = director.OpenSerial;
        var gameFlags = state.GameFlags.ToArray();
        var temporaryFlags = state.TemporaryFlags.ToArray();
        var portalFlags = host.Portals.Select(portal => portal.Flags).ToArray();
        var initial = arc.Entities.ToHashSet();
        var effects = Assert.IsType<EffectStage>(arc.Proxy.EffectStage).Reservoir;
        var writes = new List<int>();
        Assert.IsType<CellStore>(arc.Proxy.CellMutator).CellsMutated += writes.AddRange;
        Assert.Equal(2u, temporaryFlags[0] & 7);
        Assert.Equal(478, arc.Frame);
        Assert.Equal((0x10041u, 3f), (heroController.Settings.WalkabilityMask, heroController.Settings.StepHeight));
        Assert.Equal((0x40u, 3f), (jessController.Settings.WalkabilityMask, jessController.Settings.StepHeight));
        Assert.Equal((216d, 256d, 16d, 240d, 272d, 48d), Bounds(block3));
        Assert.Equal((192d, 160d, 16d, 216d, 176d, 48d), Bounds(block4));
        Assert.Equal((168d, 80d, 16d, 192d, 96d, 48d), Bounds(block5));
        Assert.Contains(block3, host.Collidables);
        Assert.Contains(block4, host.Collidables);
        var h0 = Position(hero);
        var j0 = Position(jess);
        var hbox = Bounds(hero);
        var jbox = Bounds(jess);
        double hEast = Speed(hero, east, xAxis: true), hNorth = Speed(hero, north, xAxis: false);
        double jEast = Speed(jess, east, xAxis: true), jNorth = Speed(jess, north, xAxis: false);
        Assert.Equal((2.4375, 1.625, 1.5, 1d), (hEast, hNorth, jEast, jNorth));
        Assert.Equal(((int)(hEast / 2 * one), 0, 0), (hero.ForceX, hero.ForceY, hero.ForceAdjusted));
        Assert.Equal((0, 0, 0), (jess.ForceX, jess.ForceY, jess.ForceAdjusted));

        double eastLimit = h0.X + Bounds(block3).X0 - hbox.X1;
        double northLimit = h0.Y + Bounds(block4).Y1 - hbox.Y0;
        int eastBlocked = arc.Frame + (int)Math.Ceiling((eastLimit - h0.X) / hEast) + 1;
        int turn = eastBlocked + 1;
        int clearEast = turn + 5 + 1; // @78 initializes the wait, then compares the previous counter to 5.
        int northBlocked = turn + (int)Math.Ceiling((h0.Y - northLimit - hNorth / 2) / hNorth) + 1;
        int stop = northBlocked + 2;
        int jessTurn = arc.Frame + 2 + (int)Math.Ceiling((24 - jEast / 2) / jEast);
        double jessTurnX = j0.X + jEast / 2 + (jessTurn - arc.Frame - 2) * jEast;
        Assert.Equal((205d, 183d, 509, 560, 562, 496), (eastLimit, northLimit, eastBlocked, northBlocked, stop, jessTurn));
        Sweep(hero, heroController, hbox.X0, hbox.Y0, Bounds(block3).X0 + hEast, hbox.Y1, block3);
        Sweep(jess, jessController, jbox.X0, jbox.Y0, jbox.X1 + jessTurnX - j0.X, jbox.Y1);

        var trace = new List<(int Slot, int Pc, int Size)>();
        arc.Runner.TraceSink += RecordContacts;
        void RecordContacts(EventTraceRecord step)
        {
            trace.Add((step.ProgramSlot, step.CodeIndex, step.Size));
            if (step.ProgramSlot == B && step.CodeIndex is 75 or 82)
            {
                Assert.Equal(step.Size, hero.ForceAdjusted == 0 ? 0 : 1);
            }
            if (step.ProgramSlot == C && step.CodeIndex == 216)
            {
                Assert.Same(jess.EventProgramState, step.State);
                Assert.Equal((216, 129 * one, (int)(234.5 * one)),
                    (step.State.Parameters[1], step.State.Parameters[2], step.State.Parameters[3]));
            }
        }
        for (int sample = arc.Frame + 1; sample <= stop; sample++)
        {
            var h = Position(hero);
            var j = Position(jess);
            if (sample == jessTurn)
            {
                var box = Bounds(jess);
                // The controller applies H1 before H2; the north sweep starts after the residual east step.
                Sweep(jess, jessController, box.X0, box.Y0, box.X1 + jEast / 2, box.Y1);
                Sweep(jess, jessController, box.X0 + jEast / 2, box.Y0 - jNorth / 2 - (stop - jessTurn) * jNorth,
                    box.X1 + jEast / 2, box.Y1);
            }
            if (sample == turn)
            {
                var box = Bounds(hero);
                Sweep(hero, heroController, box.X0, box.Y0, box.X1 + hEast / 2, box.Y1, block3);
                Sweep(hero, heroController, box.X0, Bounds(block4).Y1 - hNorth, box.X1, box.Y1, block4);
            }

            var (hRequestX, hRequestY) = sample switch
            {
                _ when sample < turn => (hEast, 0d),
                _ when sample == turn => (hEast / 2, -hNorth / 2),
                _ when sample <= northBlocked => (0d, -hNorth),
                _ when sample == northBlocked + 1 => (0d, -hNorth / 2),
                _ => (0d, 0d)
            };
            double hx = Math.Min(hRequestX, eastLimit - h.X);
            double hy = sample <= northBlocked ? Math.Max(hRequestY, northLimit - h.Y) : hRequestY;
            var hitX = hx != hRequestX ? block3 : null;
            var hitY = hy != hRequestY ? block4 : null;
            int adjusted = (hitX != null && hx == 0) || (hitY != null && hy == 0) ? 1 : 0;
            var (jx, jy) = sample switch
            {
                479 => (jEast / 2, 0d),
                _ when sample < jessTurn => (jEast, 0d),
                _ when sample == jessTurn => (jEast / 2, -jNorth / 2),
                _ => (0d, -jNorth)
            };

            trace.Clear();
            arc.OneFrame();
            Assert.Equal((0u, 0u), (state.TickPad.ButtonsHold, state.TickPad.ButtonsJustPressed));
            Assert.True((h.X + hx, h.Y + hy, h.Z) == Position(hero),
                $"hero at {sample}: before {h}, expected {(h.X + hx, h.Y + hy, h.Z)}, measured {Position(hero)}; "
                + $"H2 {heroController.LastContact.RequestedH2Amount}/{heroController.LastContact.ActualH2Amount}; {string.Join(", ", trace)}");
            Assert.Equal((j.X + jx, j.Y + jy, j.Z), Position(jess));
            AssertStep(heroController, hRequestX, hx, hRequestY, hy, hitX, hitY);
            AssertStep(jessController, jx, jx, jy, jy);
            Assert.Same(hitY ?? hitX, hero.XCollisionEntity);
            Assert.Equal(adjusted, hero.ForceAdjusted);
            Assert.Null(jess.XCollisionEntity);
            Assert.Equal(0, jess.ForceAdjusted);
            Assert.False(jess.WalkDetourAttempted);

            (int, int, int)[] map = sample switch
            {
                _ when sample < turn => [(B, 75, 0)],
                _ when sample == turn => [(B, 75, 1), (B, 76, 2), (B, 78, 0)],
                _ when sample < clearEast => [(B, 78, 0)],
                _ when sample == clearEast => [(B, 78, 2), (B, 80, 2), (B, 82, 0)],
                _ when sample <= northBlocked => [(B, 82, 0)],
                _ when sample == northBlocked + 1 => [(B, 82, 1), (B, 83, 2), (B, 85, 2), (B, 87, 1)],
                _ => [(B, 88, 0)]
            };
            (int, int, int)[] npc = sample switch
            {
                _ when sample < jessTurn => [(C, 216, 0)],
                _ when sample == jessTurn => [(C, 216, 4), (C, 220, 2), (C, 222, 0)],
                _ => [(C, 222, 0)]
            };
            Assert.Equal(map.Concat(npc).Concat(new[] { (C, 280, 0), (C, 304, 0), (C, 329, 0) }), trace);
            Assert.True(arc.Entities.ToHashSet().SetEquals(initial.Where(actor =>
                (actor != block3 || sample < clearEast) && (actor != block4 || sample <= northBlocked))));
            Assert.Same(block5, arc.EntityByRecord(5));
            Assert.Same(bouquet, arc.EntityByRecord(6));
            Assert.Equal(Control.ControlLocked, state.PlayerControlFlags);
            Assert.Equal(serial, director.OpenSerial);
            Assert.False(director.IsOpen);
            Assert.Null(state.InteractLatchEntity);
            Assert.False(WarpDirector.Instance.HasPendingArrival);
            Assert.False(WarpDirector.Instance.IsTransitionInProgress);
            Assert.Equal(gameFlags, state.GameFlags);
            Assert.Equal(temporaryFlags, state.TemporaryFlags);
            Assert.Equal(portalFlags, host.Portals.Select(portal => portal.Flags));
            Assert.Empty(effects.ActiveSlots);
            Assert.Empty(writes);
        }

        Assert.Equal((562, (205d, 182.1875d, 16d), (154.5d, 168d, 16d)), (arc.Frame, Position(hero), Position(jess)));
        Assert.Equal((north, 0u, 0, 0), (hero.CurrentDirection, hero.CurrentAnimationId, hero.ForceX, hero.ForceY));
        Assert.Equal((north, 1u, 0, -one), (jess.CurrentDirection, jess.CurrentAnimationId, jess.ForceX, jess.ForceY));
        Assert.Equal((EntityStatus.Normal, EntityStatus.Normal), (block5.Status, bouquet.Status));
        Assert.Equal(new[] { (A, 1), (B, 582), (C, 2326) },
            arc.Trace.GroupBy(i => i.Slot).OrderBy(g => g.Key).Select(g => (g.Key, g.Count())));
        arc.Runner.TraceSink -= RecordContacts;
        continuation?.Invoke(arc);

        static double Speed(EntityScriptProxy actor, uint direction, bool xAxis)
        {
            var walk = Assert.IsAssignableFrom<IReadOnlyDictionary<int, AnimSetEntry>>(actor.AnimSetsByAnim)[1];
            Assert.Equal(1, walk.Acceleration);
            int offset = xAxis ? AnimationTables.OffsetXList[direction] : AnimationTables.OffsetYList[direction];
            return Math.Abs(walk.Speed * offset) / (double)one;
        }

        void Sweep(EntityScriptProxy actor, CharacterControllerComponent controller, double left, double top,
            double right, double bottom, params EntityScriptProxy[] expectedObstacles)
        {
            var box = Bounds(actor);
            uint mask = controller.Settings.WalkabilityMask;
            for (int px = (int)left; px < right; px++)
            for (int py = (int)top; py < bottom; py++)
            {
                var point = new Vector3((float)Math.Max(px, left), (float)Math.Max(py, top), 16 + controller.Settings.StepHeight);
                Assert.True(field.TrySampleGround(point, float.MaxValue, mask, out var sample));
                Assert.True(sample.IsWalkable, $"terrain {point}, record {actor.EntityRefId}, sample {arc.Frame}");
                Assert.True(sample.GroundHeight == 16f && sample.Normal == Vector3.UnitZ && field.SampleRawCellHeight(point) == 1,
                    $"uneven terrain {point}, record {actor.EntityRefId}, sample {arc.Frame}: ground {sample.GroundHeight}");
            }
            foreach (var other in host.Collidables.Where(other => other != actor && !expectedObstacles.Contains(other)))
            {
                var b = Bounds(other);
                Assert.False(b.X0 < right && b.X1 > left && b.Y0 < bottom && b.Y1 > top
                    && b.Z0 < box.Z1 && b.Z1 > box.Z0, $"record {other.EntityRefId} overlaps record {actor.EntityRefId}'s sweep at {arc.Frame}");
            }
        }

        static void AssertStep(CharacterControllerComponent controller, double requestX, double actualX, double requestY, double actualY,
            EntityScriptProxy? hitX = null, EntityScriptProxy? hitY = null)
        {
            var motion = controller.LastContact;
            Assert.Equal((requestX, actualX, requestY, actualY),
                (motion.RequestedH1Amount, motion.ActualH1Amount, motion.RequestedH2Amount, motion.ActualH2Amount));
            Assert.Equal((hitX != null, hitY != null), (motion.H1Curtailed, motion.H2Curtailed));
            Assert.Same(hitX?.OwnerEntity, motion.H1Obstacle);
            Assert.Same(hitY?.OwnerEntity, motion.H2Obstacle);
        }
    }

    private static void BoundSecondFlagRelay(ArcRun arc, Action<ArcRun>? continuation = null)
    {
        const int one = 1 << 16, A = ScriptHelper.ProgramALoad, B = ScriptHelper.ProgramBMap, C = ScriptHelper.ProgramCTick;
        const uint south = 0, north = 0x10, east = 0x18;
        var export = DialogueTestAssets.FindExportRoot();
        var (document, _) = DialogueTestAssets.LoadExportedMap(export, 372);
        Assert.Equal(new[] { 0x35, 1, 0x80, 0, 0x05, 2, 0x80, 0x35, 2, 0x80 }, document.Codes[88..98]);
        Assert.Equal(new[] { 0x24, 0x09, 0x18, 0x0b, 1, 0x30, 0, 0x1a, 0, 0x09, 0, 0x2e, 5, 0x06, 1, 0x80, 0x02, 0xa2, 0xff },
            document.Codes[222..241]);
        Assert.Equal(new[] { 0x0d, 0x81, 1, 0x39 }, document.Codes[201..205]);

        var hero = arc.Hero;
        var jess = Assert.IsType<EntityScriptProxy>(arc.EntityByRecord(0));
        var block5 = Assert.IsType<EntityScriptProxy>(arc.EntityByRecord(5));
        var bouquet = Assert.IsType<EntityScriptProxy>(arc.EntityByRecord(6));
        var controller = Assert.IsType<CharacterControllerComponent>(jess.Controller);
        var field = Assert.IsType<CellsCollisionField>(arc.RealWorld?.CollisionField);
        var host = (IScriptHost)arc.Proxy;
        var state = ArcRun.State;
        var director = DialogueDirector.Instance;
        int serial = director.OpenSerial;
        var gameFlags = state.GameFlags.ToArray();
        var temporaryFlags = state.TemporaryFlags.ToArray();
        var portalFlags = host.Portals.Select(portal => portal.Flags).ToArray();
        var initial = arc.Entities.ToHashSet();
        var effects = Assert.IsType<EffectStage>(arc.Proxy.EffectStage).Reservoir;
        var writes = new List<int>();
        var cellStore = Assert.IsType<CellStore>(arc.Proxy.CellMutator);
        cellStore.CellsMutated += writes.AddRange;
        Assert.Equal((562, 2u), (arc.Frame, temporaryFlags[0] & 7));
        Assert.Null(arc.EntityByRecord(3));
        Assert.Null(arc.EntityByRecord(4));
        Assert.Equal((168d, 80d, 16d, 192d, 96d, 48d), Bounds(block5));
        Assert.Equal((0x40u, 3f), (controller.Settings.WalkabilityMask, controller.Settings.StepHeight));
        var mapAsset = Assert.IsType<DialogueAsset>(arc.Runner.MapDialogueAsset);
        Assert.True(mapAsset.TryGetLineText("line:M372_S001_p0", out var rawPage));
        var firstPage = DialogueCapturePresenter.ToFont3Text(YarnLineTextParser.Parse(rawPage));
        Assert.False(string.IsNullOrEmpty(firstPage));

        var anim = Assert.IsAssignableFrom<IReadOnlyDictionary<int, AnimSetEntry>>(jess.AnimSetsByAnim);
        Assert.Equal((128, 1, 0, 0), ((int)anim[1].Speed, (int)anim[1].Acceleration, (int)anim[0].Speed, (int)anim[0].Acceleration));
        double northSpeed = -AnimationTables.OffsetYList[north] * anim[1].Speed / (double)one;
        double eastSpeed = AnimationTables.OffsetXList[east] * anim[1].Speed / (double)one;
        double southSpeed = AnimationTables.OffsetYList[south] * anim[1].Speed / (double)one;
        Assert.Equal((1d, 1.5d, 1d), (northSpeed, eastSpeed, southSpeed));
        var start = Position(jess);
        var box = Bounds(jess);
        const int ledgeY = 128;
        double contactY = start.Y + ledgeY - box.Y0;
        int northContact = arc.Frame + (int)Math.Ceiling((start.Y - contactY) / northSpeed) + 1;
        int turn = northContact + 1;
        double angledEast = Math.Min(AnimationTables.OffsetXList[east - 1], AnimationTables.OffsetXList[east + 1])
            * anim[1].Speed / (double)one;
        int eastBudget = 1 + (int)Math.Ceiling((48 - eastSpeed / 2) / angledEast);
        // Half-step acceleration bounds the cumulative X speed deficit by the initial gap plus fixed-point rounding.
        Assert.True(eastSpeed / 2 + eastBudget * angledEast - (angledEast - eastSpeed / 2) - eastBudget / (double)one >= 48);
        int clearFlag = turn + eastBudget + 1;
        int stop = clearFlag + 2;
        bool reachedRadius = false;
        Assert.Equal((135d, 596, 597, 34), (contactY, northContact, turn, eastBudget));
        CheckSweep(box.X0, ledgeY - northSpeed, box.X1, box.Y1, touchesLedge: true);

        var trace = new List<(int Slot, int Pc, int Size)>();
        arc.Runner.TraceSink += RecordRelay;
        void RecordRelay(EventTraceRecord step)
        {
            trace.Add((step.ProgramSlot, step.CodeIndex, step.Size));
            uint flags = state.TemporaryFlags[0] & 7;
            if (step.ProgramSlot == B && step.CodeIndex == 88)
            {
                Assert.Equal((step.Size == 0 ? 2u : 0u), flags);
            }
            if (step.ProgramSlot == B && step.CodeIndex == 95)
            {
                Assert.Equal((0, 4u), (step.Size, flags));
            }
            if (step.ProgramSlot == C && step.CodeIndex == 222)
            {
                Assert.Equal(jess.ForceAdjusted == 0 ? 0 : 1, step.Size);
            }
            if (step.ProgramSlot == C && step.CodeIndex == 225)
            {
                Assert.Same(jess.EventProgramState, step.State);
                Assert.Equal((225, (int)(start.X * one), (int)(contactY * one)),
                    (step.State.Parameters[1], step.State.Parameters[2], step.State.Parameters[3]));
            }
            if (step.ProgramSlot == C && step.CodeIndex is 233 or 235 or 201)
            {
                Assert.Equal(step.CodeIndex switch { 233 => 2u, 235 => 0u, _ => 4u }, flags);
            }
        }
        int? navigationAttempt = null;
        Point[] waypoints = [];
        var terrainContacts = new List<(int Sample, float Requested, float Actual)>();
        for (int sample = arc.Frame + 1; sample <= stop; sample++)
        {
            var before = Position(jess);
            if (sample > turn && !reachedRadius && before.X - start.X >= 48)
            {
                clearFlag = sample;
                stop = sample + 2;
                reachedRadius = true;
            }
            Assert.True(sample != clearFlag || reachedRadius, $"Jess did not reach 48 px within {eastBudget} east ticks");
            if (sample == turn + 1)
            {
                var grid = Assert.IsType<NavigationGrid2D>(arc.Proxy.NavigationGrid);
                Assert.True(grid.TryFindPath(grid.GetWorldPosition(6, 8), grid.GetWorldPosition(9, 8), new NavigationQuery(), out var path));
                waypoints = path.Points.Select(WaypointPixels).ToArray();
                Assert.Equal(new[] { new Point(156, 136), new Point(180, 136), new Point(204, 136), new Point(228, 136) }, waypoints);
            }

            uint direction = sample switch
            {
                _ when sample < turn => north,
                _ when sample == turn => east,
                _ when sample < clearFlag => NextEastDirection(waypoints),
                _ => south
            };
            var (dx, requestY) = sample <= clearFlag ? MovingStep(direction) : (0d, 0d);
            var currentBox = Bounds(jess);
            double left = currentBox.X0 + dx;
            double right = currentBox.X1 + dx;
            bool touchesLedge = requestY < 0 && currentBox.Y0 + requestY < ledgeY && left >= 144 && right <= 168;
            double dy = touchesLedge ? Math.Max(requestY, ledgeY - currentBox.Y0) : requestY;
            // Preflight H1 first, then H2 from the shifted box, as the live controller does.
            CheckSweep(currentBox.X0, currentBox.Y0, right, currentBox.Y1);
            CheckSweep(left, currentBox.Y0 + Math.Min(0, requestY), right,
                currentBox.Y1 + Math.Max(0, requestY), touchesLedge);
            (int, int, int)[] map = sample switch
            {
                _ when sample <= clearFlag => [(B, 88, 0)],
                _ when sample == clearFlag + 1 => [(B, 88, 3), (B, 91, 1)],
                _ => [(B, 92, 3), (B, 95, 0)]
            };
            (int, int, int)[] npc = sample switch
            {
                _ when sample < turn => [(C, 222, 0)],
                _ when sample == turn => [(C, 222, 1), (C, 223, 2), (C, 225, 0)],
                _ when sample < clearFlag => [(C, 225, 0)],
                _ when sample == clearFlag => [(C, 225, 4), (C, 229, 2), (C, 231, 2), (C, 233, 2), (C, 235, 3), (C, 238, -94), (C, 144, 0)],
                _ when sample == clearFlag + 1 => [(C, 144, 0)],
                _ => [(C, 144, 2), (C, 146, 5), (C, 151, 5), (C, 156, 45), (C, 201, 3), (C, 204, 0)]
            };

            trace.Clear();
            arc.OneFrame();
            if (jess.WalkDetourAttempted && navigationAttempt == null)
            {
                var path = Assert.IsType<NavigationPath>(jess.WalkDetourPath);
                Assert.Equal(waypoints, path.Points.Select(WaypointPixels));
                navigationAttempt = sample;
            }
            Assert.Equal((0u, 0u), (state.TickPad.ButtonsHold, state.TickPad.ButtonsJustPressed));
            Assert.True((before.X + dx, before.Y + dy, before.Z) == Position(jess),
                $"Jess at {sample}: before {before}, expected {(before.X + dx, before.Y + dy, before.Z)}, measured {Position(jess)}; "
                + $"H2 {controller.LastContact.RequestedH2Amount}/{controller.LastContact.ActualH2Amount}, direction {jess.TargetDirection}, nav={arc.Proxy.NavigationGrid != null}");
            var motion = controller.LastContact;
            Assert.Equal((dx, dx, requestY, dy),
                (motion.RequestedH1Amount, motion.ActualH1Amount, motion.RequestedH2Amount, motion.ActualH2Amount));
            Assert.Equal((false, requestY != dy), (motion.H1Curtailed, motion.H2Curtailed));
            if (motion.H2Curtailed)
            {
                terrainContacts.Add((sample, motion.RequestedH2Amount, motion.ActualH2Amount));
            }
            Assert.Null(motion.H1Obstacle);
            Assert.Null(motion.H2Obstacle);
            Assert.Null(jess.XCollisionEntity);
            Assert.Equal(requestY == dy ? 0 : 1, jess.ForceAdjusted);
            Assert.Equal(direction, jess.CurrentDirection);
            Assert.Equal(map.Concat(npc).Concat(new[] { (C, 280, 0), (C, 304, 0), (C, 329, 0) }), trace);
            Assert.Equal((205d, 182.1875d, 16d), Position(hero));
            Assert.Equal((0, 0, north, 0u), (hero.ForceX, hero.ForceY, hero.CurrentDirection, hero.CurrentAnimationId));
            Assert.True(arc.Entities.ToHashSet().SetEquals(initial.Where(actor => actor != block5 || sample <= clearFlag)));
            Assert.Equal(sample < clearFlag ? EntityStatus.Normal : sample == clearFlag ? EntityStatus.FlagToDestroy : EntityStatus.Destroyed,
                block5.Status);
            Assert.Same(bouquet, arc.EntityByRecord(6));
            Assert.Equal(Control.ControlLocked | (sample == stop ? Control.MessageBox : 0u), state.PlayerControlFlags);
            Assert.Equal(serial + (sample == stop ? 1 : 0), director.OpenSerial);
            Assert.Equal(sample == stop, director.IsOpen);
            Assert.Null(state.InteractLatchEntity);
            Assert.False(WarpDirector.Instance.HasPendingArrival);
            Assert.False(WarpDirector.Instance.IsTransitionInProgress);
            Assert.Equal(gameFlags, state.GameFlags);
            if (sample == clearFlag)
            {
                temporaryFlags[0] &= ~2u;
            }
            if (sample == stop)
            {
                temporaryFlags[0] |= 4;
            }
            Assert.Equal(temporaryFlags, state.TemporaryFlags);
            Assert.Equal(portalFlags, host.Portals.Select(portal => portal.Flags));
            Assert.Empty(effects.ActiveSlots);
            Assert.Empty(writes);
        }

        arc.Runner.TraceSink -= RecordRelay;
        cellStore.CellsMutated -= writes.AddRange;
        Assert.Equal(new[] { (596, -1f, 0f), (597, -0.5f, 0f) }, terrainContacts);
        Assert.Equal((598, 630, 632), (navigationAttempt, clearFlag, arc.Frame));
        Assert.Equal((203.97802734375d, 135.646484375d, 16d), Position(jess));
        Assert.Equal((south, 0u, 0, 0), (jess.CurrentDirection, jess.CurrentAnimationId, jess.ForceX, jess.ForceY));
        Assert.Equal((4, 0), (director.PageCountForTests, director.PageIndexForTests));
        Assert.Equal(firstPage, director.CurrentLineForTests?.Text);
        Assert.Equal(new[] { (A, 1), (B, 654), (C, 2619) },
            arc.Trace.GroupBy(i => i.Slot).OrderBy(g => g.Key).Select(g => (g.Key, g.Count())));
        continuation?.Invoke(arc);

        static Point WaypointPixels(Vector3 p) => new((int)p.X * 24 + 12, (int)p.Z * 16 + 8);

        uint NextEastDirection(Point[] path)
        {
            int index = jess.WalkDetourPath?.CurrentPointIndex ?? 0;
            Assert.InRange(index, 0, path.Length - 1);
            var point = path[index];
            var (x, y, _) = Position(jess);
            double dx = point.X - x, dy = point.Y - y;
            if (dx * dx + dy * dy <= 64)
            {
                Assert.True(++index < path.Length, "navigation finished before the east walk reached its threshold");
                point = path[index];
            }
            uint next = ScriptHelper.GetDirectionToTarget((point.X * one) - jess.PosX, (point.Y * one) - jess.PosY);
            Assert.InRange(next, east - 1, east + 1);
            return next;
        }

        (double X, double Y) MovingStep(uint direction)
        {
            if (direction == jess.CurrentDirection)
            {
                return (ScriptedMotion.IncrementForce(jess.ForceX, jess.TargetForceX, jess.ForceStepX) / (double)one,
                    ScriptedMotion.IncrementForce(jess.ForceY, jess.TargetForceY, jess.ForceStepY) / (double)one);
            }

            int x = AnimationTables.OffsetXList[direction] * anim[1].Speed;
            int y = AnimationTables.OffsetYList[direction] * anim[1].Speed;
            return (ScriptedMotion.IncrementForce(jess.ForceX, x, Math.Abs(x - jess.ForceX) >> 1) / (double)one,
                ScriptedMotion.IncrementForce(jess.ForceY, y, Math.Abs(y - jess.ForceY) >> 1) / (double)one);
        }

        void CheckSweep(double left, double top, double right, double bottom, bool touchesLedge = false)
        {
            for (int px = (int)left; px < right; px++)
            for (int py = (int)top; py < bottom; py++)
            {
                var point = new Vector3((float)Math.Max(px, left), (float)Math.Max(py, top), 16 + controller.Settings.StepHeight);
                bool raised = touchesLedge && point.Y < ledgeY;
                Assert.True(field.TrySampleGround(point, float.MaxValue, controller.Settings.WalkabilityMask, out var ground));
                Assert.Equal((raised ? 32f : 16f, Vector3.UnitZ, raised ? 2 : 1, raised ? 1 : 0),
                    (ground.GroundHeight, ground.Normal, field.SampleRawCellHeight(point), field.SampleRawWalkability(point)));
                Assert.True(ground.IsWalkable);
            }
            foreach (var actor in host.Collidables.Where(actor => actor != jess))
            {
                var other = Bounds(actor);
                Assert.False(other.X0 < right && other.X1 > left && other.Y0 < bottom && other.Y1 > top
                    && other.Z0 < box.Z1 && other.Z1 > box.Z0, $"record {actor.EntityRefId} overlaps Jess's sweep at {arc.Frame}");
            }
        }
    }

    private static void BoundMapDialogue(ArcRun arc, Action<ArcRun>? continuation = null)
    {
        const int A = ScriptHelper.ProgramALoad, B = ScriptHelper.ProgramBMap, C = ScriptHelper.ProgramCTick;
        const int slideTicks = 18, scrollTicks = 10 + 8;
        var (document, _) = DialogueTestAssets.LoadExportedMap(DialogueTestAssets.FindExportRoot(), 372);
        Assert.Equal(new[] { 0x39, 0x06, 2, 0x80, 0x02, 0xc0, 0xff }, document.Codes[204..211]);
        Assert.Equal(new[] { 0x35, 2, 0x80, 0, 0xa6, 0, 0x0d, 0x85, 1, 0x50, 4, 0xb9, 0x0b, 0, 0xba, 0x03, 0xfe, 0xff, 0x51, 0x39 },
            document.Codes[95..115]);
        Assert.Equal(new[] { 0x37, 1, 0x30, 0, 0x80, 0x60, 0, 0x30, 1, 0x80, 0x3d, 0, 0x30, 2, 0x80, 0x2d, 0,
            0x30, 3, 0x80, 9, 0, 0x02, 0xea, 0xff }, document.Codes[144..169]);

        var state = ArcRun.State;
        var director = DialogueDirector.Instance;
        var mapAsset = Assert.IsType<DialogueAsset>(arc.Runner.MapDialogueAsset);
        var hero = arc.Hero;
        var jess = Assert.IsType<EntityScriptProxy>(arc.EntityByRecord(0));
        var bouquet = Assert.IsType<EntityScriptProxy>(arc.EntityByRecord(6));
        var heroMotion = Assert.IsType<CharacterControllerComponent>(hero.Controller);
        var jessMotion = Assert.IsType<CharacterControllerComponent>(jess.Controller);
        var host = (IScriptHost)arc.Proxy;
        var gameFlags = state.GameFlags.ToArray();
        var temporaryFlags = state.TemporaryFlags.ToArray();
        var portalFlags = host.Portals.Select(portal => portal.Flags).ToArray();
        var initial = arc.Entities.ToDictionary(actor => actor, actor => actor.Status);
        var effects = Assert.IsType<EffectStage>(arc.Proxy.EffectStage).Reservoir;
        var cellStore = Assert.IsType<CellStore>(arc.Proxy.CellMutator);
        var writes = new List<int>();
        cellStore.CellsMutated += writes.AddRange;
        var heroRest = Position(hero);
        var jessRest = Position(jess);
        int serial = director.OpenSerial;
        Assert.Equal((632, 4u, 4, 0, 3), (arc.Frame, temporaryFlags[0] & 15, director.PageCountForTests,
            director.PageIndexForTests, director.CloseMaskForTests));
        Assert.Equal("slide-in", director.Box.Phase);
        foreach (int record in new[] { 3, 4, 5 })
        {
            Assert.Null(arc.EntityByRecord(record));
        }

        var pages = Enumerable.Range(0, 4).Select(page => ReadPage($"line:M372_S001_p{page}")).ToArray();
        var tokens = pages.Select(page => DialogueDirector.Tokenize(page).ToArray()).ToArray();
        Assert.DoesNotContain(tokens.SelectMany(page => page), token => token.Kind is DialogueTokenKind.Flag or DialogueTokenKind.CursorWait);
        var mapPage = DialogueCapturePresenter.ToFont3Text(ReadPage("line:M372_S005_p0"));
        Assert.False(string.IsNullOrEmpty(mapPage));
        var seen = new List<(int FirstGlyph, int Ready, int Accepted, int Glyphs)>();
        var relay = new List<(int Slot, int Pc, int Size, uint Flags)>();
        bool priorHold = false, priorEdge = false;
        arc.Runner.TraceSink += RecordRelay;
        void RecordRelay(EventTraceRecord step)
        {
            relay.Add((step.ProgramSlot, step.CodeIndex, step.Size, state.TemporaryFlags[0] & 15));
            if (step.ProgramSlot != B)
            {
                return;
            }
            if (step.CodeIndex == 99)
            {
                Assert.False(BgmPlayer.Instance.ResetSoundFlag);
                Assert.False(BgmPlayer.Instance.IsCurrentVoiceAlive);
            }
            if (step.CodeIndex == 106)
            {
                Assert.Equal(EventTraceKind.UnknownSkipped, step.Kind);
            }
            if (step.CodeIndex == 109)
            {
                Assert.Equal(0, step.State.Result);
            }
        }

        for (int page = 0; page < pages.Length; page++)
        {
            Assert.Equal(page, director.PageIndexForTests);
            Assert.True(DialogueCapturePresenter.ToFont3Text(pages[page]) == director.CurrentLineForTests?.Text,
                $"Unexpected text for M372_S001 page {page}");
            int glyphsBefore = director.Box.GlyphCount;
            int firstGlyph = 0, ready = 0, accepted = 0;
            // A held Square steps at most one glyph each tick; allow the full scroll wait and pass
            // per break, one possible carry-in scroll, slide-in, and release / edge / consumption.
            int budget = tokens[page].Length + (tokens[page].Count(token => token.Kind == DialogueTokenKind.NewLine) + 1)
                * scrollTicks + (page == 0 ? slideTicks : 0) + 4;
            for (int tick = 0; tick < budget && accepted == 0; tick++)
            {
                var previousPhase = director.Box.Phase;
                bool edgeConsumed = priorEdge;
                int previousGlyphs = director.Box.GlyphCount;
                Step(pad: true);
                AssertRelay((B, 95, 0, 4), (C, 204, 0, 4));
                Assert.True(director.IsOpen);
                ObserveStable(Control.ControlLocked | Control.MessageBox);
                Assert.Equal(serial, director.OpenSerial);
                Assert.InRange(director.Box.GlyphCount - previousGlyphs, 0, 1);
                if (director.Box.GlyphCount > glyphsBefore && firstGlyph == 0)
                {
                    firstGlyph = arc.Frame;
                }
                switch (director.Box.Phase)
                {
                    case "slide-in" or "typing" or "scroll-wait" or "scroll":
                        break;
                    case "wait-A" when page < pages.Length - 1:
                    case "typed" when page == pages.Length - 1:
                        if (ready == 0)
                        {
                            ready = arc.Frame;
                            Assert.True(firstGlyph > 0);
                            Assert.Equal(tokens[page].Count(token => token.Kind is DialogueTokenKind.Character or DialogueTokenKind.MarkedGlyph),
                                director.Box.GlyphCount - glyphsBefore);
                        }
                        break;
                    case "slide-out" when page == pages.Length - 1:
                        break;
                    default:
                        Assert.Fail($"Unexpected dialogue phase {director.Box.Phase} at sample {arc.Frame}, page {page}");
                        break;
                }
                if (director.PageIndexForTests != page || director.Box.IsClosing)
                {
                    Assert.True(edgeConsumed && ready > 0);
                    Assert.Equal(page == pages.Length - 1 ? "typed" : "wait-A", previousPhase);
                    Assert.Equal(Math.Min(page + 1, pages.Length - 1), director.PageIndexForTests);
                    Assert.Equal(page == pages.Length - 1, director.Box.IsClosing);
                    accepted = arc.Frame;
                }
                else if (ready > 0)
                {
                    Assert.InRange(arc.Frame - ready, 0, 2);
                }
            }
            Assert.True(accepted > 0, $"No qualified pad advance on page {page} within {budget} ticks");
            seen.Add((firstGlyph, ready, accepted, director.Box.GlyphCount - glyphsBefore));
        }

        for (int slide = 1; slide <= slideTicks; slide++)
        {
            Assert.True(director.Box.IsClosing);
            Step(pad: false);
            if (slide < slideTicks)
            {
                AssertRelay((B, 95, 0, 4), (C, 204, 0, 4));
                Assert.True(director.IsOpen);
                ObserveStable(Control.ControlLocked | Control.MessageBox);
            }
            else
            {
                AssertRelay((B, 95, 0, 4), (C, 204, 1, 4), (C, 205, 3, 0), (C, 208, -64, 0), (C, 144, 0, 0));
                Assert.False(director.IsOpen);
                temporaryFlags[0] &= ~4u;
                ObserveStable(Control.ControlLocked);
            }
            Assert.Equal(serial, director.OpenSerial);
        }
        int closed = arc.Frame;

        Step(pad: false);
        AssertRelay((B, 95, 3, 0), (B, 98, 1, 0), (C, 144, 0, 0));
        Assert.False(director.IsOpen);
        Assert.Equal(serial, director.OpenSerial);
        ObserveStable(Control.ControlLocked);

        Step(pad: false);
        AssertRelay((B, 99, 2, 0), (B, 101, 3, 0), (B, 104, 2, 0), (B, 106, 2, 0), (B, 108, 1, 0),
            (C, 144, 2, 0), (C, 146, 5, 0), (C, 151, 5, 0), (C, 156, 5, 0), (C, 161, 5, 0), (C, 166, -22, 0), (C, 144, 0, 0));
        ObserveMapBox();

        Step(pad: false);
        AssertRelay((B, 109, 1, 0), (B, 110, 3, 0), (B, 113, 1, 0), (B, 114, 0, 0), (C, 144, 0, 0));
        ObserveMapBox();
        Assert.Equal((1085, 1088), (closed, arc.Frame));
        cellStore.CellsMutated -= writes.AddRange;
        arc.Runner.TraceSink -= RecordRelay;
        Assert.Equal(new[] { (651, 719, 722, 66), (731, 840, 843, 73), (852, 964, 967, 76), (976, 1064, 1067, 52) }, seen);
        Assert.Equal(new[] { (A, 1), (B, 1118), (C, 4452) },
            arc.Trace.GroupBy(step => step.Slot).OrderBy(group => group.Key).Select(group => (group.Key, group.Count())));
        continuation?.Invoke(arc);

        DialogueLine ReadPage(string id)
        {
            Assert.True(mapAsset.TryGetLineText(id, out var rawPage), $"Missing {id}");
            return YarnLineTextParser.Parse(rawPage);
        }

        void Step(bool pad)
        {
            relay.Clear();
            bool held = pad && !(director.Box.IsWaitingForPress && priorHold);
            if (pad)
            {
                arc.OneFrameWithTheDialogueButton();
            }
            else
            {
                arc.LetGoOfTheDialogueButton();
                arc.OneFrame();
            }
            priorEdge = held && !priorHold;
            priorHold = held;
            Assert.Equal((held ? PadState.Square : 0u, priorEdge ? PadState.Square : 0u),
                (state.TickPad.ButtonsHold, state.TickPad.ButtonsJustPressed));
        }

        void AssertRelay(params (int Slot, int Pc, int Size, uint Flags)[] expected) =>
            Assert.Equal(expected.Concat(new[] { (C, 280, 0, expected[^1].Flags), (C, 304, 0, expected[^1].Flags),
                (C, 329, 0, expected[^1].Flags) }), relay);

        void ObserveStable(uint control)
        {
            Assert.Equal(control, state.PlayerControlFlags);
            Assert.Empty(director.ChoicesForTests);
            Assert.Equal(heroRest, Position(hero));
            Assert.Equal(jessRest, Position(jess));
            Assert.Equal((0x10u, 0u), (hero.CurrentDirection, jess.CurrentDirection));
            foreach (var actor in new[] { hero, jess })
            {
                Assert.Equal((0u, 0u, 0, 0, 0), (actor.CurrentAnimationId, actor.TargetAnimationId, actor.ForceX, actor.ForceY, actor.ForceAdjusted));
                Assert.Null(actor.XCollisionEntity);
            }
            Assert.Equal((0f, 0f, 0f, 0f), (heroMotion.LastContact.RequestedH1Amount, heroMotion.LastContact.RequestedH2Amount,
                jessMotion.LastContact.RequestedH1Amount, jessMotion.LastContact.RequestedH2Amount));
            Assert.True(initial.Keys.ToHashSet().SetEquals(arc.Entities));
            Assert.All(arc.Entities, actor => Assert.Equal(initial[actor], actor.Status));
            Assert.Same(bouquet, arc.EntityByRecord(6));
            Assert.Equal(gameFlags, state.GameFlags);
            Assert.Equal(temporaryFlags, state.TemporaryFlags);
            Assert.Equal(portalFlags, host.Portals.Select(portal => portal.Flags));
            Assert.Null(state.InteractLatchEntity);
            Assert.Null(host.ActiveCollisionEntity);
            Assert.False(WarpDirector.Instance.HasPendingArrival);
            Assert.False(WarpDirector.Instance.IsTransitionInProgress);
            Assert.Empty(effects.ActiveSlots);
            Assert.Empty(writes);
        }

        void ObserveMapBox()
        {
            ObserveStable(Control.ControlLocked | Control.MessageBox);
            Assert.Equal(serial + 1, director.OpenSerial);
            Assert.Equal((2, 0, 4), (director.PageCountForTests, director.PageIndexForTests, director.CloseMaskForTests));
            Assert.Equal("slide-in", director.Box.Phase);
            Assert.True(mapPage == director.CurrentLineForTests?.Text, "Unexpected first page for M372_S005");
        }
    }

    private static void BoundControlReturn(ArcRun arc, Action<ArcRun>? continuation = null)
    {
        const int A = ScriptHelper.ProgramALoad, B = ScriptHelper.ProgramBMap, C = ScriptHelper.ProgramCTick;
        const int reward = 0x4a, flag = 0xe9, stepDelay = 4, slideTicks = 18, scrollTicks = 10 + 8;
        const uint flagMask = 1u << (flag & 31);
        var (document, _) = DialogueTestAssets.LoadExportedMap(DialogueTestAssets.FindExportRoot(), 372);
        Assert.Equal(new[] { 0x50, 4, 0xb9, 0x0b, 0, 0xba, 0x03, 0xfe, 0xff, 0x51, 0x39, 0xa5, 0x2e, 6,
            0x82, reward, 0, 0, 0, 0, 0x05, 0xe9, 0, 0x11, 0 }, document.Codes[104..129]);

        var state = ArcRun.State;
        var director = DialogueDirector.Instance;
        var hero = arc.Hero;
        var jess = Assert.IsType<EntityScriptProxy>(arc.EntityByRecord(0));
        var bouquet = Assert.IsType<EntityScriptProxy>(arc.EntityByRecord(6));
        var remaining = arc.Entities.Where(actor => actor != bouquet).ToHashSet();
        var heroRest = Position(hero);
        var jessRest = Position(jess);
        var host = (IScriptHost)arc.Proxy;
        var cells = Assert.IsType<CellStore>(arc.Proxy.CellMutator);
        var effects = Assert.IsType<EffectStage>(arc.Proxy.EffectStage).Reservoir;
        var writes = new List<int>();
        cells.CellsMutated += writes.AddRange;
        var gameFlags = state.GameFlags.ToArray();
        var temporaryFlags = state.TemporaryFlags.ToArray();
        var portalFlags = host.Portals.Select(portal => portal.Flags).ToArray();
        var inventory = state.NumberOfItems.ToArray();
        int serial = director.OpenSerial;
        Assert.Equal((1088, 2, 0, 4, "slide-in"), (arc.Frame, director.PageCountForTests, director.PageIndexForTests,
            director.CloseMaskForTests, director.Box.Phase));
        Assert.Equal((0u, 0u), (gameFlags[flag >> 5] & flagMask, temporaryFlags[0] & 15));
        Assert.Equal(0, PlayerManager.GetNumberOfItem(state, reward));
        var itemTables = Assert.IsType<Alundra.Items.ItemTables>(host.ItemTables);
        Assert.Equal(1, itemTables.ItemsProperties[reward * 5 + 3]);
        Assert.Equal(EntityStatus.Normal, bouquet.Status);

        var mapAsset = Assert.IsType<DialogueAsset>(arc.Runner.MapDialogueAsset);
        var pages = Enumerable.Range(0, 2).Select(index =>
        {
            Assert.True(mapAsset.TryGetLineText($"line:M372_S005_p{index}", out var rawPage));
            return YarnLineTextParser.Parse(rawPage);
        }).ToArray();
        var relay = new List<(int Slot, int Pc, int Size)>();
        arc.Runner.TraceSink += Record;
        void Record(EventTraceRecord step)
        {
            relay.Add((step.ProgramSlot, step.CodeIndex, step.Size));
            if (step.ProgramSlot == C && step.CodeIndex == 329)
            {
                Assert.Same(bouquet.EventProgramState, step.State);
            }
            if (step.ProgramSlot != B)
            {
                return;
            }
            switch (step.CodeIndex)
            {
                case 114:
                    Assert.Equal(director.IsOpen ? 0 : 1, step.Size);
                    Assert.Equal(Control.ControlLocked | (director.IsOpen ? Control.MessageBox : 0u), state.PlayerControlFlags);
                    break;
                case 115:
                    Assert.Equal(EventTraceKind.Implemented, step.Kind);
                    AssertAudioState();
                    break;
                case 116:
                    Assert.Equal(1, step.State.Result);
                    Assert.Equal(EntityStatus.FlagToDestroy, bouquet.Status);
                    break;
                case 118:
                    Assert.Equal(1, step.State.Result);
                    Assert.Equal(1, PlayerManager.GetNumberOfItem(state, reward));
                    break;
                case 124:
                    Assert.Equal(flagMask, state.GetFlag(flag) & flagMask);
                    Assert.Equal(Control.ControlLocked, state.PlayerControlFlags);
                    break;
                case 127:
                    Assert.Equal(flagMask, state.GetFlag(flag) & flagMask);
                    Assert.Equal(0u, state.PlayerControlFlags);
                    break;
            }
        }

        var seen = new List<(int FirstGlyph, int Ready, int Advanced, int Glyphs)>();
        int pageEdge = 0;
        for (int page = 0; page < pages.Length; page++)
        {
            Assert.Equal(page, director.PageIndexForTests);
            Assert.True(DialogueCapturePresenter.ToFont3Text(pages[page]) == director.CurrentLineForTests?.Text,
                $"Unexpected text for M372_S005 page {page}");
            var tokens = DialogueDirector.Tokenize(pages[page]);
            Assert.DoesNotContain(tokens, token => token.Kind is DialogueTokenKind.Flag or DialogueTokenKind.CursorWait);
            int glyphs = tokens.Count(token => token.Kind is DialogueTokenKind.Character or DialogueTokenKind.MarkedGlyph);
            int breaks = tokens.Count(token => token.Kind == DialogueTokenKind.NewLine);
            int slow = tokens.Count(token => token.Kind == DialogueTokenKind.Slow);
            int yields = tokens.Count(token => token.Kind == DialogueTokenKind.Yield);
            // Count the timed steps plus cursor/end, and at most one carry-in scroll after the turn.
            int budget = stepDelay * (glyphs + breaks + 2 * slow + yields + 1)
                + scrollTicks * (breaks + (page > 0 ? 1 : 0))
                + (page == 0 ? slideTicks + 2 : 1);
            int firstGlyph = 0, ready = 0, advanced = 0, lastGlyph = 0;
            int glyphsBefore = director.Box.GlyphCount;
            for (int tick = 0; tick < budget && advanced == 0; tick++)
            {
                string previousPhase = director.Box.Phase;
                bool press = previousPhase == "wait-A" && page == 0 && pageEdge == 0;
                if (press)
                {
                    Assert.True(director.Box.IsCursorShown && director.Box.IsWaitingForPress && ready == arc.Frame);
                    Assert.Equal(glyphs, director.Box.GlyphCount - glyphsBefore);
                    pageEdge = arc.Frame + 1;
                }
                else if (previousPhase == "wait-A")
                {
                    Assert.Equal((0, arc.Frame), (page, pageEdge));
                }
                int previousGlyphs = director.Box.GlyphCount;
                Step(press ? PadState.Square : 0u, (B, 114, 0));
                Observe(Control.ControlLocked | Control.MessageBox);
                if (director.Box.GlyphCount != previousGlyphs)
                {
                    Assert.Equal(previousGlyphs + 1, director.Box.GlyphCount);
                    Assert.True(lastGlyph == 0 || arc.Frame - lastGlyph >= stepDelay);
                    lastGlyph = arc.Frame;
                    if (firstGlyph == 0)
                    {
                        firstGlyph = arc.Frame;
                    }
                }
                string phase = director.Box.Phase;
                if (phase == (page == 0 ? "wait-A" : "typed") && ready == 0)
                {
                    Assert.True(firstGlyph > 0);
                    Assert.Equal(glyphs, director.Box.GlyphCount - glyphsBefore);
                    ready = arc.Frame;
                }
                if (director.PageIndexForTests != page || director.Box.IsClosing)
                {
                    Assert.Equal(1, director.PageIndexForTests);
                    Assert.True(ready > 0);
                    Assert.Equal(page == 0 ? ("wait-A", pageEdge + 1) : ("typed", ready + 1), (previousPhase, arc.Frame));
                    Assert.Equal(page == 1, director.Box.IsClosing);
                    advanced = arc.Frame;
                }
                else
                {
                    Assert.Contains(phase, new[] { "slide-in", "typing", "scroll-wait", "scroll", page == 0 ? "wait-A" : "typed" });
                }
            }
            Assert.True(advanced > 0, $"M372_S005 page {page} did not advance naturally within {budget} ticks");
            seen.Add((firstGlyph, ready, advanced, glyphs));
        }

        for (int slide = 1; slide < slideTicks; slide++)
        {
            Assert.True(director.Box.IsClosing);
            Step(0, (B, 114, 0));
            Observe(Control.ControlLocked | Control.MessageBox);
        }
        Assert.True(director.Box.IsClosing);
        Step(0, (B, 114, 1), (B, 115, 1), (B, 116, 2), (B, 118, 2), (B, 120, 1));
        int closed = arc.Frame;
        inventory[reward * 2 + 1] = 1;
        Observe(Control.ControlLocked, rewarded: true);
        for (int pc = 121; pc <= 123; pc++)
        {
            Step(0, (B, pc, 1));
            Observe(Control.ControlLocked, rewarded: true);
        }
        Step(0, (B, 124, 3), (B, 127, 1), (B, 128, 1));
        gameFlags[flag >> 5] |= flagMask;
        Observe(0, rewarded: true);
        Assert.Equal((1163, 1283, 1287), (pageEdge, closed, arc.Frame));
        arc.Runner.TraceSink -= Record;
        cells.CellsMutated -= writes.AddRange;
        Assert.Equal(new[] { (1106, 1162, 1164, 14), (1168, 1264, 1265, 24) }, seen);
        Assert.Equal(new[] { (A, 1), (B, 1323), (C, 5843) },
            arc.Trace.GroupBy(step => step.Slot).OrderBy(group => group.Key).Select(group => (group.Key, group.Count())));
        continuation?.Invoke(arc);

        void Step(uint pad, params (int Slot, int Pc, int Size)[] map)
        {
            relay.Clear();
            if (pad == 0)
            {
                arc.OneFrame();
            }
            else
            {
                arc.Press(pad);
            }
            Assert.Equal((pad, pad), (state.TickPad.ButtonsHold, state.TickPad.ButtonsJustPressed));
            (int, int, int)[] npc = (arc.Frame & 1) == 1
                ? [(C, 144, 2), (C, 146, 5), (C, 151, 5), (C, 156, 5), (C, 161, 5), (C, 166, -22), (C, 144, 0)]
                : [(C, 144, 0)];
            (int, int, int)[] neighbors = map[0] == (B, 114, 0)
                ? [(C, 280, 0), (C, 304, 0), (C, 329, 0)]
                : [(C, 280, 0), (C, 304, 0)];
            Assert.Equal(map.Concat(npc).Concat(neighbors), relay);
        }

        void Observe(uint control, bool rewarded = false)
        {
            Assert.Equal(control, state.PlayerControlFlags);
            Assert.Equal((control & Control.MessageBox) != 0, director.IsOpen);
            Assert.Equal(serial, director.OpenSerial);
            Assert.Empty(director.ChoicesForTests);
            Assert.Equal((heroRest, jessRest), (Position(hero), Position(jess)));
            Assert.Equal((0x10u, 0u), (hero.CurrentDirection, jess.CurrentDirection));
            foreach (var actor in new[] { hero, jess })
            {
                Assert.Equal((0u, 0, 0, 0), (actor.CurrentAnimationId, actor.ForceX, actor.ForceY, actor.ForceAdjusted));
                var motion = Assert.IsType<CharacterControllerComponent>(actor.Controller).LastContact;
                Assert.Equal((0f, 0f), (motion.RequestedH1Amount, motion.RequestedH2Amount));
                Assert.Null(actor.XCollisionEntity);
            }
            Assert.True(remaining.SetEquals(arc.Entities.Where(actor => actor != bouquet)));
            if (rewarded)
            {
                Assert.Null(arc.EntityByRecord(6));
                Assert.Equal(EntityStatus.Destroyed, bouquet.Status);
            }
            else
            {
                Assert.Same(bouquet, arc.EntityByRecord(6));
                Assert.Equal(EntityStatus.Normal, bouquet.Status);
            }
            Assert.Equal(gameFlags, state.GameFlags);
            Assert.Equal(temporaryFlags, state.TemporaryFlags);
            Assert.Equal(inventory, state.NumberOfItems);
            AssertAudioState();
            Assert.Equal(portalFlags, host.Portals.Select(portal => portal.Flags));
            Assert.Null(state.InteractLatchEntity);
            Assert.Null(host.ActiveCollisionEntity);
            Assert.False(WarpDirector.Instance.HasPendingArrival);
            Assert.False(WarpDirector.Instance.IsTransitionInProgress);
            Assert.Empty(effects.ActiveSlots);
            Assert.Empty(writes);
        }

        void AssertAudioState() => Assert.Equal((0, false, false, false),
            (BgmPlayer.Instance.CurrentMapSoundIndex, BgmPlayer.Instance.IsCurrentVoiceAlive,
                BgmPlayer.Instance.ResetSoundFlag, arc.Proxy.BgmFadeDirector.IsArmed));
    }

    private static void BoundSouthChest(ArcRun arc) => BoundSouthChest(arc, null);

    private static void BoundSouthChest(ArcRun arc, Action<ArcRun>? continuation)
    {
        const int A = ScriptHelper.ProgramALoad, B = ScriptHelper.ProgramBMap, C = ScriptHelper.ProgramCTick, F = ScriptHelper.ProgramFInteract;
        const int one = 1 << 16;
        var (document, _) = DialogueTestAssets.LoadExportedMap(DialogueTestAssets.FindExportRoot(), 372);
        Assert.All(document.Codes[129..140], opcode => Assert.Equal(0, opcode));
        Assert.Equal(0xff, document.Codes[140]);
        Assert.Equal(348, document.EventCodesFTable[133 & 0x7f]);
        Assert.Equal(new[] { 0x0d, 9, 0, 0xff }, document.Codes[348..352]);

        var state = ArcRun.State;
        var hero = arc.Hero;
        var chest = Assert.IsType<EntityScriptProxy>(arc.EntityByRecord(8));
        var jess = Assert.IsType<EntityScriptProxy>(arc.EntityByRecord(0));
        var host = (IScriptHost)arc.Proxy;
        var controller = Assert.IsType<CharacterControllerComponent>(hero.Controller);
        var field = Assert.IsType<CellsCollisionField>(arc.RealWorld?.CollisionField);
        var probe = Assert.IsType<MovementObstacleProbe>(arc.RealWorld?.MovementObstacleProbe);
        var director = DialogueDirector.Instance;
        int serial = director.OpenSerial;
        var entities = arc.Entities.ToDictionary(actor => actor, actor => actor.Status);
        var volumes = host.Collidables.Where(actor => actor != hero).ToDictionary(actor => actor, Bounds);
        var directions = (jess.CurrentDirection, jess.TargetDirection, chest.CurrentDirection, chest.TargetDirection);
        var skippedBefore = arc.SkippedOrExceeded.ToArray();
        var gameFlags = state.GameFlags.ToArray();
        var temporaryFlags = state.TemporaryFlags.ToArray();
        var inventory = state.NumberOfItems.ToArray();
        var portals = host.Portals.Select(portal => portal.Flags).ToArray();
        var cells = Assert.IsType<CellStore>(arc.Proxy.CellMutator);
        var effects = Assert.IsType<EffectStage>(arc.Proxy.EffectStage).Reservoir;
        var writes = new List<int>();
        cells.CellsMutated += writes.AddRange;
        Assert.Equal((1287, 0u), (arc.Frame, state.PlayerControlFlags));
        Assert.Equal(1u << (0xe9 & 31), state.GetFlag(0xe9) & (1u << (0xe9 & 31)));
        Assert.Equal(0u, temporaryFlags[0] & 15);
        Assert.Equal((205d, 182.1875d, 16d), Position(hero));
        Assert.Equal((0, 0, 0, 0u), (hero.ForceX, hero.ForceY, hero.ForceAdjusted, hero.CurrentAnimationId));
        Assert.Equal((203.97802734375d, 135.646484375d, 16d), Position(jess));
        Assert.Equal((0x10041u, 3f, 0), (controller.Settings.WalkabilityMask, controller.Settings.StepHeight, PlayerManager.BootsLevelOf(state)));
        Assert.Equal(133, chest.ProgramIndexes[F]);
        Assert.True((chest.Flags & EntityFlags.InteractRequiresButton) != 0);
        Assert.Equal((168d, 113d, 16d, 191d, 128d, 31d), volumes[chest]);
        Assert.Equal((193.97802734375d, 128.646484375d, 16d, 213.97802734375d, 142.646484375d, 48d), volumes[jess]);

        var origin = Position(hero);
        var box = Bounds(hero);
        const double turnThreshold = 180;
        uint west = AnimationTables.DirectionByButtons[(int)(PadState.Left >> 12)];
        uint north = AnimationTables.DirectionByButtons[(int)(PadState.Up >> 12)];
        var walk = Assert.IsAssignableFrom<IReadOnlyDictionary<int, AnimSetEntry>>(hero.AnimSetsByAnim)[1];
        int acceleration = walk.Acceleration & 0xf;
        int westForce = -AnimationTables.OffsetXList[west] * walk.Speed, northForce = -AnimationTables.OffsetYList[north] * walk.Speed;
        double westSpeed = westForce / (double)one, northSpeed = northForce / (double)one;
        double westHalf = (westForce >> acceleration) / (double)one, northHalf = (northForce >> acceleration) / (double)one;
        Assert.Equal((8u, 0x10u, 1, (short)0, (short)0, 2.4375d, 1.625d),
            (west, north, acceleration, AnimationTables.OffsetYList[west], AnimationTables.OffsetXList[north], westSpeed, northSpeed));
        int westTicks = 1 + (int)Math.Ceiling((origin.X - turnThreshold - westHalf) / westSpeed);
        double turnX = origin.X - westHalf - (westTicks - 1) * westSpeed;
        double finalX = turnX - (westSpeed - westHalf);
        double flushY = volumes[chest].Y1 - (box.Y0 - origin.Y);
        int northTicks = 1 + (int)Math.Floor((origin.Y - northHalf - flushY) / northSpeed) + 1;
        double requestY = origin.Y - northHalf - (northTicks - 1) * northSpeed;
        int stop = arc.Frame + westTicks + northTicks;
        Assert.Equal((11, 179.40625d, 178.1875d, 135d, 30, 134.25d), (westTicks, turnX, finalX, flushY, northTicks, requestY));

        double turnLeft = box.X0 + turnX - origin.X, turnRight = box.X1 + turnX - origin.X;
        double northLeft = box.X0 + finalX - origin.X, northRight = box.X1 + finalX - origin.X;
        CheckSweep("west", turnLeft, box.Y0, box.X1, box.Y1);
        CheckSweep("turn H1", northLeft, box.Y0, turnRight, box.Y1);
        CheckSweep("north to flush", northLeft, volumes[chest].Y1, northRight, box.Y1);
        CheckSweep("last north request", northLeft, box.Y0 + requestY - origin.Y, northRight, box.Y0, chest);
        Assert.True(northLeft >= volumes[chest].X0 && northRight <= volumes[chest].X1);
        Assert.Equal(4.79052734375d, volumes[jess].X0 - northRight);
        Assert.False(probe.TryFindObstacle(arc.HeroEntity, new Vector3((float)finalX, (float)flushY, 16), out _));
        Assert.True(probe.TryFindObstacle(arc.HeroEntity, new Vector3((float)finalX, (float)requestY, 16), out var obstacle));
        Assert.Same(chest.OwnerEntity, obstacle);
        Assert.DoesNotContain(host.Portals, portal => portal.X1 <= 8 && portal.X2 >= 7 && portal.Y1 <= 11 && portal.Y2 >= 8);

        var trace = new List<(int Slot, int Pc, int Size)>();
        arc.Runner.TraceSink += Record;
        void Record(EventTraceRecord step)
        {
            Assert.NotEqual(F, step.ProgramSlot);
            trace.Add((step.ProgramSlot, step.CodeIndex, step.Size));
        }

        int elapsed = 0;
        arc.HoldDirections(PadState.Left);
        while (arc.Frame < stop)
        {
            bool turn = elapsed == westTicks;
            if (turn)
            {
                Assert.Equal((turnX, origin.Y, origin.Z), Position(hero));
                arc.HoldDirections(PadState.Up);
            }
            bool movingWest = elapsed < westTicks;
            uint pad = movingWest ? PadState.Left : PadState.Up;
            var before = Position(hero);
            double dx = movingWest ? -(elapsed == 0 ? westHalf : westSpeed) : turn ? -(westSpeed - westHalf) : 0;
            double dy = movingWest ? 0 : -(turn ? northHalf : northSpeed);
            bool contactExpected = arc.Frame + 1 == stop;

            var live = Bounds(hero);
            CheckSweep("live H1", live.X0 + dx, live.Y0, live.X1, live.Y1);
            CheckSweep("live H2", live.X0 + dx, live.Y0 + dy, live.X1 + dx, live.Y1, contactExpected ? chest : null);

            trace.Clear();
            arc.OneFrame();
            elapsed++;
            Assert.Equal((pad, elapsed == 1 || turn ? pad : 0u), (state.TickPad.ButtonsHold, state.TickPad.ButtonsJustPressed));
            Assert.Equal(0u, state.PlayerControlFlags);
            Assert.False(director.IsOpen);
            Assert.Equal(serial, director.OpenSerial);
            Assert.False(WarpDirector.Instance.HasPendingArrival);
            Assert.False(WarpDirector.Instance.IsTransitionInProgress);
            Assert.Null(host.ActiveCollisionEntity);
            Assert.Null(state.InteractLatchEntity);
            Assert.Equal((movingWest ? west : north, 1u, 0, 0u, 0u),
                (hero.CurrentDirection, hero.CurrentAnimationId, hero.Slope_18c, hero.CombinedVramFlagsOR, hero.CombinedVramFlagsAND));
            Assert.Equal((0x10041u, 3f), (controller.Settings.WalkabilityMask, controller.Settings.StepHeight));
            Assert.Equal(directions, (jess.CurrentDirection, jess.TargetDirection, chest.CurrentDirection, chest.TargetDirection));
            var motion = controller.LastContact;
            double clippedY = contactExpected ? flushY - before.Y : dy;
            Assert.Equal((before.X + dx, before.Y + clippedY, before.Z), Position(hero));
            Assert.Equal((dx, dx, dy, clippedY), (motion.RequestedH1Amount, motion.ActualH1Amount, motion.RequestedH2Amount, motion.ActualH2Amount));
            Assert.False(motion.H1Curtailed);
            Assert.Null(motion.H1Obstacle);
            Assert.Equal(contactExpected, motion.H2Curtailed);
            Assert.Same(contactExpected ? chest.OwnerEntity : null, motion.H2Obstacle);
            Assert.Same(contactExpected ? chest : null, hero.XCollisionEntity);
            Assert.Equal(0, hero.ForceAdjusted);
            Assert.True(entities.Keys.ToHashSet().SetEquals(arc.Entities));
            Assert.All(arc.Entities, actor => Assert.Equal(entities[actor], actor.Status));
            Assert.True(volumes.Keys.ToHashSet().SetEquals(host.Collidables.Where(actor => actor != hero)));
            Assert.All(volumes, pair => Assert.Equal(pair.Value, Bounds(pair.Key)));
            Assert.Equal(gameFlags, state.GameFlags);
            Assert.Equal(temporaryFlags, state.TemporaryFlags);
            Assert.Equal(inventory, state.NumberOfItems);
            Assert.Equal(portals, host.Portals.Select(portal => portal.Flags));
            Assert.Equal((0, false, false, false), (BgmPlayer.Instance.CurrentMapSoundIndex, BgmPlayer.Instance.IsCurrentVoiceAlive,
                BgmPlayer.Instance.ResetSoundFlag, arc.Proxy.BgmFadeDirector.IsArmed));
            Assert.Empty(effects.ActiveSlots);
            Assert.Empty(writes);
            (int, int, int)[] npc = (arc.Frame & 1) == 1
                ? [(C, 144, 2), (C, 146, 5), (C, 151, 5), (C, 156, 5), (C, 161, 5), (C, 166, -22), (C, 144, 0)]
                : [(C, 144, 0)];
            Assert.Equal(new[] { (B, Math.Min(128 + elapsed, 140), elapsed <= 11 ? 1 : 0) }.Concat(npc)
                .Concat(new[] { (C, 280, 0), (C, 304, 0) }), trace);
        }
        arc.ReleaseDirections();
        arc.Runner.TraceSink -= Record;
        cells.CellsMutated -= writes.AddRange;
        Assert.Equal((1328, (178.1875d, 135d, 16d)), (arc.Frame, Position(hero)));
        Assert.Equal(skippedBefore, arc.SkippedOrExceeded);
        Assert.Equal(new[] { (A, 1), (B, 1364), (C, 6086) },
            arc.Trace.GroupBy(step => step.Slot).OrderBy(group => group.Key).Select(group => (group.Key, group.Count())));
        continuation?.Invoke(arc);

        void CheckSweep(string segment, double left, double top, double right, double bottom, EntityScriptProxy? expected = null)
        {
            uint mask = controller.Settings.WalkabilityMask;
            for (int px = (int)left; px < right; px++)
            for (int py = (int)top; py < bottom; py++)
            {
                var point = new Vector3((float)Math.Max(px, left), (float)Math.Max(py, top), 16 + controller.Settings.StepHeight);
                Assert.True(field.TrySampleGround(point, float.MaxValue, mask, out var sample) && sample.IsWalkable
                    && (sample.GroundHeight, sample.Normal, field.SampleRawCellHeight(point), field.SampleRawWalkability(point),
                        field.SampleGroundProperty(point)) == (16f, Vector3.UnitZ, 1, 0, 0),
                    $"{segment}: unqualified terrain at ({point.X}, {point.Y}), sample {arc.Frame}");
            }
            var hits = host.Collidables.Where(actor => actor != hero).Where(actor =>
            {
                var other = Bounds(actor);
                return other.X0 < right && other.X1 > left && other.Y0 < bottom && other.Y1 > top
                    && other.Z0 < box.Z1 && other.Z1 > box.Z0;
            }).ToArray();
            Assert.True(expected == null ? hits.Length == 0 : hits.Length == 1 && hits[0] == expected,
                $"{segment}: contacts [{string.Join(", ", hits.Select(actor => actor.EntityRefId))}], sample {arc.Frame}");
        }
    }

    private static void BoundChestMenu(ArcRun arc, bool expectNative)
    {
        const int A = ScriptHelper.ProgramALoad, B = ScriptHelper.ProgramBMap, C = ScriptHelper.ProgramCTick, F = ScriptHelper.ProgramFInteract;
        const int pc = 348, one = 1 << 16, slideTicks = 18, scrollTicks = 10 + 8;
        const int firstGlyphSample = 1348, typedSample = 1455, edgeSample = 1457, closeRequestSample = 1458;
        uint south = AnimationTables.DirectionByButtons[(int)(PadState.Down >> 12)];
        (int Slot, int Pc, int Size)[] shortPass = [(B, 140, 0), (C, 144, 0), (C, 280, 0), (C, 304, 0)];
        (int Slot, int Pc, int Size)[] longPass =
            [(B, 140, 0), (C, 144, 2), (C, 146, 5), (C, 151, 5), (C, 156, 5), (C, 161, 5), (C, 166, -22),
                (C, 144, 0), (C, 280, 0), (C, 304, 0)];

        var asset = Assert.IsType<DialogueAsset>(arc.Runner.SharedDialogueAsset);
        Assert.True(asset.TryGetLineText("line:Shared_S009_p0", out var rawPage));
        var page = YarnLineTextParser.Parse(rawPage);
        var text = DialogueCapturePresenter.ToFont3Text(page);
        var tokens = DialogueDirector.Tokenize(page).ToArray();
        Assert.False(string.IsNullOrEmpty(text));
        Assert.True(tokens.All(token => token.Kind is DialogueTokenKind.Character or DialogueTokenKind.MarkedGlyph or DialogueTokenKind.NewLine
            || token is { Kind: DialogueTokenKind.Voice, Value: -1 }), "Unexpected wait, side effect or timing token in Shared_S009");
        int glyphs = tokens.Count(token => token.Kind is DialogueTokenKind.Character or DialogueTokenKind.MarkedGlyph);
        int newLines = tokens.Count(token => token.Kind == DialogueTokenKind.NewLine);
        Assert.Equal((105, 2, 108), (glyphs, newLines, tokens.Length));
        int budget = slideTicks + tokens.Length + (newLines + 1) * scrollTicks + 4;

        var state = ArcRun.State;
        var hero = arc.Hero;
        var chest = Assert.IsType<EntityScriptProxy>(arc.EntityByRecord(8));
        var jess = Assert.IsType<EntityScriptProxy>(arc.EntityByRecord(0));
        var host = (IScriptHost)arc.Proxy;
        var director = DialogueDirector.Instance;
        var box = director.Box;
        var controller = Assert.IsType<CharacterControllerComponent>(hero.Controller);
        var field = Assert.IsType<CellsCollisionField>(arc.RealWorld?.CollisionField);
        var probe = Assert.IsType<MovementObstacleProbe>(arc.RealWorld?.MovementObstacleProbe);
        var effects = Assert.IsType<EffectStage>(arc.Proxy.EffectStage).Reservoir;
        var cells = Assert.IsType<CellStore>(arc.Proxy.CellMutator);
        var writes = new List<int>();
        cells.CellsMutated += writes.AddRange;
        var gameFlags = state.GameFlags.ToArray();
        var temporaryFlags = state.TemporaryFlags.ToArray();
        var inventory = state.NumberOfItems.ToArray();
        var portals = host.Portals.Select(portal => portal.Flags).ToArray();
        var entities = arc.Entities.ToDictionary(actor => actor, actor => actor.Status);
        var skippedBefore = arc.SkippedOrExceeded.ToArray();
        var origin = Position(hero);
        var chestPosition = Position(chest);
        var jessPosition = Position(jess);
        var towardHero = ScriptHelper.GetDirectionToTarget(hero.PosX - chest.PosX, hero.PosY - chest.PosY);
        uint chestFacing = chest.CurrentDirection, chestTarget = chest.TargetDirection;
        var directorSerial = director.OpenSerial;
        int glyphBaseline = box.GlyphCount;
        int take = arc.Frame;
        Assert.Equal((1328, (178.1875d, 135d, 16d), (180d, 120d, 16d)), (take, origin, chestPosition));
        Assert.Equal((0u, 0u, 0u), (chestFacing, chestTarget, towardHero));
        Assert.Equal((0u, 0x10u, 0x10u), (state.PlayerControlFlags, hero.CurrentDirection, hero.TargetDirection));
        Assert.Equal(1u << (0xe9 & 31), state.GetFlag(0xe9) & (1u << (0xe9 & 31)));
        Assert.Equal(0u, temporaryFlags[0] & 15);
        Assert.Equal(1, PlayerManager.GetNumberOfItem(state, 0x4a));
        Assert.Same(chest, hero.XCollisionEntity);
        Assert.Same(chest.OwnerEntity, controller.LastContact.H2Obstacle);
        Assert.Null(controller.LastContact.H1Obstacle);
        Assert.True((chest.Flags & EntityFlags.InteractRequiresButton) != 0);
        Assert.Equal(133, chest.ProgramIndexes[F]);
        Assert.Null(state.InteractLatchEntity);
        Assert.Null(host.ActiveCollisionEntity);
        Assert.Null(host.SoundPlayer);
        Assert.False(director.IsOpen);

        var trace = new List<(int Slot, int Pc, int Size)>();
        arc.Runner.TraceSink += Record;
        void Record(EventTraceRecord step)
        {
            trace.Add((step.ProgramSlot, step.CodeIndex, step.Size));
            if (step.ProgramSlot == F)
            {
                Assert.Equal(take, arc.Frame);
                Assert.Equal(F, chest.MapEventProgramId);
                Assert.Same(chest, state.InteractLatchEntity);
                Assert.Null(host.ActiveCollisionEntity);
            }
        }

        arc.Press(PadState.Square);
        Assert.Equal(1329, arc.Frame);
        Assert.Equal((PadState.Square, PadState.Square), (state.TickPad.ButtonsHold, state.TickPad.ButtonsJustPressed));
        ArcInstruction[] legacyTake =
        [
            new(take, F, pc, pc, 0x0d, EventTraceKind.Implemented),
            new(take, F, pc, pc + 3, 0xff, EventTraceKind.End)
        ];
        if (expectNative)
        {
            Assert.DoesNotContain(arc.Trace, step => step.Slot == F);
            Assert.Equal(longPass, trace);
        }
        else
        {
            Assert.Equal(legacyTake, arc.Trace.Where(step => step.Slot == F));
            Assert.Equal([.. longPass, (F, pc, 3), (F, pc + 3, 0)], trace);
        }
        Assert.Equal(F, chest.MapEventProgramId);
        Assert.Equal((1, 0, 3, "slide-in"), (director.PageCountForTests, director.PageIndexForTests,
            director.CloseMaskForTests, box.Phase));
        Assert.True(text == director.CurrentLineForTests?.Text, "Unexpected first page for Shared_S009");
        Observe(Control.MenuOpen, origin, latched: true);

        Assert.InRange(closeRequestSample - arc.Frame, 1, budget);
        int firstGlyph = 0;
        bool priorHold = true, priorEdge = true;
        while (arc.Frame < closeRequestSample)
        {
            string previousPhase = box.Phase;
            int previousGlyphs = box.GlyphCount;
            bool consumedEdge = priorEdge;
            bool held = !(box.IsWaitingForPress && priorHold);
            trace.Clear();
            arc.OneFrameWithTheDialogueButton();
            priorEdge = held && !priorHold;
            priorHold = held;
            Assert.Equal((held ? PadState.Square : 0u, priorEdge ? PadState.Square : 0u),
                (state.TickPad.ButtonsHold, state.TickPad.ButtonsJustPressed));
            Assert.Empty(trace);
            Assert.Equal((1, 0, 3), (director.PageCountForTests, director.PageIndexForTests, director.CloseMaskForTests));
            Observe(Control.MenuOpen, origin, latched: true);
            Assert.InRange(box.GlyphCount - previousGlyphs, 0, 1);
            if (box.GlyphCount > glyphBaseline && firstGlyph == 0)
            {
                firstGlyph = arc.Frame;
            }
            if (arc.Frame >= firstGlyphSample)
            {
                Assert.Equal(firstGlyphSample, firstGlyph);
            }
            Assert.Equal(arc.Frame == edgeSample, priorEdge);
            Assert.Equal(arc.Frame == closeRequestSample, box.IsClosing);
            if (box.IsClosing)
            {
                Assert.True(consumedEdge);
                Assert.Equal("typed", previousPhase);
            }
            else
            {
                Assert.Contains(box.Phase, new[] { "slide-in", "typing", "scroll-wait", "scroll", "typed" });
                Assert.Equal(arc.Frame >= typedSample, box.IsTypingDone);
                if (arc.Frame >= typedSample)
                {
                    Assert.Equal(glyphs, box.GlyphCount - glyphBaseline);
                }
            }
        }

        arc.LetGoOfTheDialogueButton();
        for (int slide = 1; slide <= slideTicks; slide++)
        {
            Assert.True(box.IsClosing);
            trace.Clear();
            arc.OneFrame();
            Assert.Equal((0u, 0u), (state.TickPad.ButtonsHold, state.TickPad.ButtonsJustPressed));
            if (slide < slideTicks)
            {
                Assert.Empty(trace);
                Observe(Control.MenuOpen, origin, latched: true);
            }
        }
        Assert.Equal(1476, arc.Frame);
        Assert.Equal(shortPass, trace);
        Observe(0, origin, latched: true);
        Assert.Equal((0u, 0, 0), (hero.CurrentAnimationId, hero.ForceX, hero.ForceY));

        var walk = Assert.IsAssignableFrom<IReadOnlyDictionary<int, AnimSetEntry>>(hero.AnimSetsByAnim)[1];
        double retreat = ((walk.Speed * AnimationTables.OffsetYList[south]) >> (walk.Acceleration & 0xf)) / (double)one;
        Assert.Equal((0u, (short)0, 0.8125d), (south, AnimationTables.OffsetXList[south], retreat));
        var heroBounds = Bounds(hero);
        uint mask = controller.Settings.WalkabilityMask;
        Assert.Equal((0x10041u, 3f), (mask, controller.Settings.StepHeight));
        for (int px = (int)heroBounds.X0; px < heroBounds.X1; px++)
        for (int py = (int)heroBounds.Y0; py < heroBounds.Y1 + retreat; py++)
        {
            var point = new Vector3((float)Math.Max(px, heroBounds.X0), (float)Math.Max(py, heroBounds.Y0), 16 + controller.Settings.StepHeight);
            Assert.True(field.TrySampleGround(point, float.MaxValue, mask, out var sample) && sample.IsWalkable);
            Assert.Equal((16f, Vector3.UnitZ, 1, 0, 0), (sample.GroundHeight, sample.Normal, field.SampleRawCellHeight(point),
                field.SampleRawWalkability(point), field.SampleGroundProperty(point)));
        }
        Assert.Equal(Bounds(chest).Y1, heroBounds.Y0);
        Assert.DoesNotContain(host.Collidables.Where(actor => actor != hero).Select(Bounds), other =>
            other.X0 < heroBounds.X1 && other.X1 > heroBounds.X0 && other.Y0 < heroBounds.Y1 + retreat && other.Y1 > heroBounds.Y0
                && other.Z0 < heroBounds.Z1 && other.Z1 > heroBounds.Z0);
        var destination = (origin.X, Y: origin.Y + retreat, origin.Z);
        Assert.False(probe.TryFindObstacle(arc.HeroEntity, new Vector3((float)destination.X, (float)destination.Y, (float)destination.Z), out _));

        trace.Clear();
        arc.Press(PadState.Down);
        Assert.Equal(1477, arc.Frame);
        Assert.Equal(longPass, trace);
        Observe(0, destination, latched: false);
        Assert.Equal((PadState.Down, PadState.Down), (state.TickPad.ButtonsHold, state.TickPad.ButtonsJustPressed));
        Assert.Equal(1u, hero.CurrentAnimationId);
        Assert.Null(controller.LastContact.H1Obstacle);
        Assert.Null(controller.LastContact.H2Obstacle);
        Assert.Equal((0d, 0d, retreat, retreat, false, false),
            (controller.LastContact.RequestedH1Amount, controller.LastContact.ActualH1Amount, controller.LastContact.RequestedH2Amount,
                controller.LastContact.ActualH2Amount, controller.LastContact.H1Curtailed, controller.LastContact.H2Curtailed));
        Assert.Equal(skippedBefore, arc.SkippedOrExceeded);
        arc.Runner.TraceSink -= Record;
        cells.CellsMutated -= writes.AddRange;
        Assert.Equal(expectNative ? [] : legacyTake, arc.Trace.Where(step => step.Slot == F));
        (int Slot, int Count)[] counts = expectNative ? [(A, 1), (B, 1367), (C, 6107)] : [(A, 1), (B, 1367), (C, 6107), (F, 2)];
        Assert.Equal(counts,
            arc.Trace.GroupBy(step => step.Slot).OrderBy(group => group.Key).Select(group => (group.Key, group.Count())));

        void Observe(uint control, (double X, double Y, double Z) heroPosition, bool latched)
        {
            Assert.Equal(control, state.PlayerControlFlags);
            Assert.Equal(control == Control.MenuOpen, director.IsOpen);
            Assert.Equal(directorSerial + 1, director.OpenSerial);
            Assert.Empty(director.ChoicesForTests);
            Assert.Equal((heroPosition, chestPosition, jessPosition), (Position(hero), Position(chest), Position(jess)));
            Assert.Equal((chestFacing, chestTarget), (chest.CurrentDirection, chest.TargetDirection));
            uint heroDirection = latched ? 0x10u : south;
            Assert.Equal((heroDirection, heroDirection), (hero.CurrentDirection, hero.TargetDirection));
            Assert.Null(hero.XCollisionEntity);
            Assert.Same(latched ? chest : null, state.InteractLatchEntity);
            Assert.Null(host.ActiveCollisionEntity);
            if (latched)
            {
                Assert.Equal((chest.PosX, chest.PosY, chest.PosZ, chest.Index2),
                    (state.InteractLatchEntityX, state.InteractLatchEntityY, state.InteractLatchEntityZ, state.InteractLatchFacing));
                Assert.Equal((origin, 0x10u),
                    ((state.InteractLatchPlayerX / (double)one, state.InteractLatchPlayerY / (double)one, state.InteractLatchPlayerZ / (double)one),
                        state.InteractLatchDirection));
            }
            Assert.True(entities.Keys.ToHashSet().SetEquals(arc.Entities));
            Assert.All(arc.Entities, actor => Assert.Equal(entities[actor], actor.Status));
            Assert.Equal(gameFlags, state.GameFlags);
            Assert.Equal(temporaryFlags, state.TemporaryFlags);
            Assert.Equal(inventory, state.NumberOfItems);
            Assert.Equal(portals, host.Portals.Select(portal => portal.Flags));
            Assert.Equal((0, false, false, false), (BgmPlayer.Instance.CurrentMapSoundIndex, BgmPlayer.Instance.IsCurrentVoiceAlive,
                BgmPlayer.Instance.ResetSoundFlag, arc.Proxy.BgmFadeDirector.IsArmed));
            Assert.Empty(effects.ActiveSlots);
            Assert.Empty(writes);
            Assert.False(WarpDirector.Instance.HasPendingArrival);
            Assert.False(WarpDirector.Instance.IsTransitionInProgress);
        }
    }

    private static (double X0, double Y0, double Z0, double X1, double Y1, double Z1) Bounds(EntityScriptProxy entity)
    {
        const double one = 65536d;
        int x = entity.PosX + entity.ModX, y = entity.PosY + entity.ModY, z = entity.PosZ + entity.ModZ;
        return (x / one, y / one, z / one, (x + entity.Width + 1) / one, (y + entity.Height + 1) / one, (z + entity.Depth + 1) / one);
    }

    private static (double X, double Y, double Z) Position(EntityScriptProxy entity) =>
        (entity.PosX / 65536d, entity.PosY / 65536d, entity.PosZ / 65536d);
}
