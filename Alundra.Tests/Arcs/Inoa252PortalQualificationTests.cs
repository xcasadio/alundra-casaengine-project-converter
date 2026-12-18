#nullable enable
using System;
using System.Collections.Generic;
using System.Linq;
using Alundra.Cells;
using Alundra.Dialogues;
using Alundra.Entities;
using Alundra.Events;
using Alundra.Hero;
using Alundra.Maps;
using Alundra.Physics;
using Alundra.Rendering.Effects;
using Alundra.Tests.Audio;
using Alundra.Tests.Support;
using Alundra.Transitions;
using CasaEngine.Framework.Assets;
using CasaEngine.Framework.Assets.TileMap;
using CasaEngine.Framework.Scene.Entities.Components;
using Microsoft.Xna.Framework;
using Xunit;
using Xunit.Abstractions;

namespace Alundra.Tests.Arcs;

[Collection(MusicPlayerSingletonCollection.Name)]
public sealed class Inoa252PortalQualificationTests(ITestOutputHelper output)
{
    [Fact]
    public void Map252NorthPortalStopsAtTheFirstWarpOrObstacleFromTheExportedCenter()
    {
        const int one = 1 << 16, column = 30, row = 26, height = 10, z = height * 16;
        const int x = column * 24 + 12, y = row * 16 + 8, upBudget = 8;
        const uint floorBit = 0x8000, mask = 0x10041, north = 0x10;
        using var arc = new ArcRun(new ArcSpec("Inoa252-NorthPortal", "Inoa", "Inoa-252", [],
            column, row, height, upBudget + 1, RealController: true, Prefabs: true),
            beforeInitialize: world =>
                world.Game!.AssetContentManager.RegisterAssetLoader(typeof(TileSetData), new AssetLoader<TileSetData>()),
            exportRoot: DialogueTestAssets.FindExportRoot());
        var host = (IScriptHost)arc.Proxy;
        var hero = arc.Hero;
        var state = ArcRun.State;
        var warp = WarpDirector.Instance;
        var controller = Assert.IsType<CharacterControllerComponent>(hero.Controller);
        var field = Assert.IsType<CellsCollisionField>(arc.RealWorld?.CollisionField);
        var probe = Assert.IsType<MovementObstacleProbe>(arc.RealWorld?.MovementObstacleProbe);
        var effects = Assert.IsType<EffectStage>(arc.Proxy.EffectStage).Reservoir;
        var cells = Assert.IsType<CellStore>(arc.Proxy.CellMutator);
        int cellWrites = 0;
        cells.CellsMutated += indices => cellWrites += indices.Count();

        var portal = Assert.Single(host.Portals, p => p.X1 <= column && p.X2 >= column && p.Y1 <= row && p.Y2 >= row);
        Assert.Equal((0, column, row, column, row), (portal.Index, portal.X1, portal.Y1, portal.X2, portal.Y2));
        Assert.Equal((253, 5, 18, 0, 0x5001), (portal.DestMapId, portal.DestTileX, portal.DestTileY, portal.ZLevel, portal.Flags));
        Assert.Equal((1u, 1, north), (portal.RequiredFacingDirection, portal.ArrivalDirectionIndex,
            AnimationTables.DirectionByButtons[(int)(PadState.Up >> 12)]));
        Assert.Equal(north, AnimationTables.CardinalDirectionTable[portal.ArrivalDirectionIndex]);
        Assert.True(warp.IsGameManagerAttached);
        Assert.Equal((0, 253, mask, 3f),
            (PlayerManager.BootsLevelOf(state), (int)state.MapIdToInternalMapIndexTable[portal.DestMapId],
                controller.Settings.WalkabilityMask, controller.Settings.StepHeight));
        var gameFlags = state.GameFlags.ToArray();
        var localFlags = state.TemporaryFlags.ToArray();
        var inventory = state.NumberOfItems.ToArray();
        var table = state.MapIdToInternalMapIndexTable.ToArray();
        var portalFlags = host.Portals.Select(p => p.Flags).ToArray();
        Assert.All(gameFlags, flag => Assert.Equal(0u, flag));
        Assert.All(localFlags, flag => Assert.Equal(0u, flag));
        Assert.Equal((x, y, z), Position(hero));
        Assert.True(field.TryReadBinaryCell(column, row, out int rawHeight, out int walkability));
        Assert.Equal((height, 0), (rawHeight, walkability));
        Assert.True(field.TryReadBinaryCell(column, row - 1, out int rimHeight, out int rimWalkability));
        Assert.Equal((16, 0), (rimHeight, rimWalkability));
        Assert.Empty(effects.ActiveSlots);
        AssertReady();
        Observe("At adoption");

        arc.OneFrame();
        Observe("Neutral");
        AssertReady();
        Assert.Equal((x, y, z), Position(hero));
        Assert.Equal((0u, 0u, 0u, 0u, 0), (hero.CurrentDirection, hero.TargetDirection, hero.CurrentAnimationId,
            hero.TargetAnimationId, hero.AnimationDirection));
        AssertSupport();
        Assert.Equal((floorBit, floorBit), (hero.CombinedVramFlagsAND, hero.CombinedVramFlagsOR));
        Assert.Equal(253, (int)state.MapIdToInternalMapIndexTable[portal.DestMapId]);
        var volumes = CollidableVolumes();
        Assert.Equal(Enumerable.Range(0, 6), volumes.Select(entry => entry.EntityRefId));
        var activeEffects = EffectStates();
        Assert.Equal(Enumerable.Range(0, 5).Concat(Enumerable.Repeat(5, 10)), activeEffects.Select(effect => effect.RecordIndex));
        Assert.Single(activeEffects, effect => (effect.RecordIndex, effect.X, effect.Y, effect.Z) == (5, x * one, y * one, z * one + 1));

        var box = Bounds(hero);
        int rim = row * 16;
        double stopY = rim - (box.Y0 - y);
        Assert.Equal((722d, 417d, 160d, 743d, 432d, 192d), box);
        Assert.Equal(423d, stopY);
        for (int px = (int)box.X0; px < box.X1; px++)
        {
            for (int py = rim; py < box.Y1; py++)
            {
                var point = new Vector3(px, py, z + controller.Settings.StepHeight);
                Assert.True(field.TrySampleGround(point, float.MaxValue, mask, out var sample) && sample.IsWalkable);
                Assert.Equal(((float)z, Vector3.UnitZ, 0, 0x80),
                    (sample.GroundHeight, sample.Normal, field.SampleRawWalkability(point), field.SampleGroundProperty(point)));
            }
            Assert.True(field.TrySampleGround(new Vector3(px, rim - 1, z), float.MaxValue, mask, out var upper));
            Assert.InRange(upper.GroundHeight, 242f, 256f);
        }
        AssertSweepClear();

        var walk = Assert.IsAssignableFrom<IReadOnlyDictionary<int, AnimSetEntry>>(hero.AnimSetsByAnim)[1];
        int speed = AnimationTables.OffsetYList[north] * walk.Speed;
        Assert.Equal(0, AnimationTables.OffsetXList[north]);
        Assert.Equal((0, 0), (hero.ForceX, hero.ForceY));
        int up = 0;
        arc.HoldDirections(PadState.Up);
        while (up < upBudget)
        {
            AssertSweepClear();
            var before = Position(hero);
            var step = (up == 0 ? speed >> (walk.Acceleration & 0xF) : speed) / (double)one;
            arc.OneFrame();
            Observe($"Up {++up}");
            var motion = controller.LastContact;
            Assert.Equal((0d, 0d, step), (motion.RequestedH1Amount, motion.ActualH1Amount, motion.RequestedH2Amount));
            Assert.Equal((x, before.Y + motion.ActualH2Amount, z), Position(hero));
            Assert.InRange(Position(hero).Y, stopY, y);
            Assert.Equal((PadState.Up, up == 1 ? PadState.Up : 0u), (state.TickPad.ButtonsHold, state.TickPad.ButtonsJustPressed));
            Assert.Equal((north, north, 1u, 1u, 1), (hero.CurrentDirection, hero.TargetDirection, hero.CurrentAnimationId,
                hero.TargetAnimationId, hero.AnimationDirection));
            Assert.Equal(volumes, CollidableVolumes());
            Assert.Equal(activeEffects, EffectStates());
            Assert.Equal((floorBit, floorBit), (hero.CombinedVramFlagsAND, hero.CombinedVramFlagsOR));
            if (warp.HasPendingArrival || warp.IsTransitionInProgress || state.PlayerControlFlags != 0
                || state.IsWarpDisabled || DialogueDirector.Instance.IsOpen || hero.XCollisionEntity is not null
                || motion.H1Curtailed || motion.H2Curtailed || hero.TileX != column || hero.TileY != row)
                break;
            AssertSupport();
            if (up == 1)
                Assert.Equal((x, 423.1875, z), Position(hero));
        }
        arc.ReleaseDirections();

        foreach (var group in arc.Trace.GroupBy(step => (step.Slot, step.ProgramStart)))
            output.WriteLine($"{group.Key}: {string.Join("; ", group.Select(step => $"{step.Opcode:X2}@{step.Pc}:{step.Kind}").Distinct())}");
        Assert.Equal(gameFlags, state.GameFlags);
        Assert.Equal(localFlags, state.TemporaryFlags);
        Assert.Equal(inventory, state.NumberOfItems);
        Assert.Equal(table, state.MapIdToInternalMapIndexTable);
        Assert.Equal(portalFlags, host.Portals.Select(p => p.Flags));
        Assert.Equal(0, cellWrites);
        Assert.Empty(arc.SkippedOrExceeded);
        const int B = ScriptHelper.ProgramBMap, C = ScriptHelper.ProgramCTick;
        Assert.All(arc.Trace, step => Assert.Contains(step.Slot, new[] { B, C }));
        Assert.Equal(new[] { 48, 108, 208, 320, 420, 504 },
            arc.Trace.Where(step => step.Slot == B).Select(step => step.ProgramStart).Distinct());
        Assert.Equal(Enumerable.Range(0, 10).Select(index => (0, B, 420, 420 + 8 * index, EventTraceKind.Implemented)),
            arc.Trace.Where(step => step.Opcode == 0xA2).Select(step => (step.Frame, step.Slot, step.ProgramStart, step.Pc, step.Kind)));
        Assert.Equal(new[] { 108, 111, 208, 211 }, arc.Trace.Where(step => step.Kind == EventTraceKind.Degraded).Select(step => step.Pc));
        Assert.Equal(new[] { (532, 532, 0x1A), (532, 534, 0x36) },
            arc.Trace.Where(step => step.Slot == C).Select(step => (step.ProgramStart, step.Pc, step.Opcode)).Distinct());
        Assert.True(warp.HasPendingArrival, $"No portal request at the first stop ({up} ticks Up).");
        Assert.True(warp.IsTransitionInProgress);
        Assert.False(ScreenFadeDirector.Instance.IsSettled);
        Assert.Equal((2, 3, (x, stopY, (double)z)), (up, arc.Frame, Position(hero)));
        Assert.Equal(0u, state.PlayerControlFlags);
        Assert.False(state.IsWarpDisabled);
        Assert.False(DialogueDirector.Instance.IsOpen);
        Assert.Null(state.InteractLatchEntity);
        Assert.Null(hero.XCollisionEntity);
        Assert.Null(controller.LastContact.H1Obstacle);
        Assert.Null(controller.LastContact.H2Obstacle);
        Assert.False(controller.LastContact.H1Curtailed);
        Assert.True(controller.LastContact.H2Curtailed);
        Assert.Equal((-1.625f, -0.1875f), (controller.LastContact.RequestedH2Amount, controller.LastContact.ActualH2Amount));
        AssertSupport();
        Assert.Equal((253u, 132 * one, 296 * one, 0, 0x36u, north, 0), warp.ArrivalRecordForTests);
        Assert.Equal(@"Maps\Inoa\Inoa (inner)-253\Inoa (inner)-253.world", warp.PendingWorldPathForTests);
        Assert.Single(arc.Log!.Infos, line => line.StartsWith("WarpDirector: departure through portal 0 to map 253,", StringComparison.Ordinal));

        (int RecordIndex, int Generation, int X, int Y, int Z, int Animation)[] EffectStates() =>
            effects.ActiveSlots.Select(effect => (effect.RecordIndex, effect.Generation, effect.X, effect.Y, effect.Z,
                effect.CurrentAnimation)).ToArray();

        (int EntityRefId, (double X0, double Y0, double Z0, double X1, double Y1, double Z1) Box)[] CollidableVolumes() =>
            host.Collidables.Where(actor => actor != hero).Select(actor => (actor.EntityRefId, Bounds(actor))).ToArray();

        void AssertReady()
        {
            Assert.False(warp.HasPendingArrival);
            Assert.False(warp.IsTransitionInProgress);
            Assert.False(state.IsWarpDisabled);
            Assert.Equal(0u, state.PlayerControlFlags);
            Assert.False(DialogueDirector.Instance.IsOpen);
            Assert.Null(state.InteractLatchEntity);
            Assert.Null(hero.XCollisionEntity);
        }

        void AssertSupport()
        {
            Assert.Equal((column, row, height, 1, z * one), (hero.TileX, hero.TileY, hero.TileZ, hero.IsOnGround, hero.FloorHeight));
            Assert.True(controller.IsGrounded);
            Assert.Null(hero.PlatformEntity);
            Assert.Null(controller.GroundCollider);
            Assert.Equal(Vector3.UnitZ, controller.GroundNormal);
        }

        void AssertSweepClear()
        {
            foreach (var actor in host.Collidables.Where(actor => actor != hero))
            {
                var other = Bounds(actor);
                Assert.False(other.X0 < box.X1 && other.X1 > box.X0 && other.Y0 < box.Y1 && other.Y1 > rim
                    && other.Z0 < box.Z1 && other.Z1 > box.Z0, $"Actor {actor.EntityRefId} intersects the portal sweep.");
            }
            Assert.False(probe.TryFindObstacle(arc.HeroEntity, new Vector3(x, (float)stopY, z), out _));
        }

        void Observe(string step)
        {
            var motion = controller.LastContact;
            output.WriteLine($"{step} ({arc.Frame}): {Position(hero)}; directions {hero.CurrentDirection:X}/{hero.TargetDirection:X}/{hero.AnimationDirection}; "
                + $"animations {hero.CurrentAnimationId:X}/{hero.TargetAnimationId:X}; control 0x{state.PlayerControlFlags:X}; "
                + $"AND/OR 0x{hero.CombinedVramFlagsAND:X}/0x{hero.CombinedVramFlagsOR:X}; "
                + $"H2 requested/actual {motion.RequestedH2Amount}/{motion.ActualH2Amount}; pending={warp.HasPendingArrival}.");
            output.WriteLine($"Collidables: {string.Join("; ", host.Collidables.Where(actor => actor != hero).Select(actor => $"{actor.EntityRefId}:{Bounds(actor)}"))}.");
            output.WriteLine($"Effects: {string.Join("; ", effects.ActiveSlots.Select(effect =>
                $"{effect.RecordIndex}#{effect.Generation}:({effect.X / (double)one},{effect.Y / (double)one},{effect.Z / (double)one}), anim {effect.CurrentAnimation}"))}.");
        }
    }

    private static (double X, double Y, double Z) Position(EntityScriptProxy entity) =>
        (entity.PosX / 65536d, entity.PosY / 65536d, entity.PosZ / 65536d);

    private static (double X0, double Y0, double Z0, double X1, double Y1, double Z1) Bounds(EntityScriptProxy entity)
    {
        const double one = 65536d;
        int x = entity.PosX + entity.ModX, y = entity.PosY + entity.ModY, z = entity.PosZ + entity.ModZ;
        return (x / one, y / one, z / one, (x + entity.Width + 1) / one, (y + entity.Height + 1) / one, (z + entity.Depth + 1) / one);
    }
}
