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
using Alundra.Session;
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
public sealed class Inoa302NorthArrivalQualificationTests(ITestOutputHelper output)
{
    [Fact]
    public void Map302ReconstructedNorthArrivalWalksOnlyColumn5ToTheTurnBand()
    {
        const int one = 1 << 16, x = 132, startY = 296, z = 16, minY = 201, maxY = 206, budget = 60;
        const int A = ScriptHelper.ProgramALoad, B = ScriptHelper.ProgramBMap, C = ScriptHelper.ProgramCTick;
        const uint north = 0x10, mask = 0x10041, portalFloor = 0x8000;
        var arrival = new ArcArrival(x * one, startY * one, 0, 0x36, north);
        using var arc = new ArcRun(new ArcSpec("Inoa302-NorthColumn", "Inoa", "Inoa (inner, destroyed)-302", [],
            0, 0, 0, budget + 2, RealController: true, Prefabs: true, Arrival: arrival),
            beforeInitialize: world =>
                world.Game!.AssetContentManager.RegisterAssetLoader(typeof(TileSetData), new AssetLoader<TileSetData>()),
            exportRoot: DialogueTestAssets.FindExportRoot());
        var hero = arc.Hero;
        var host = (IScriptHost)arc.Proxy;
        var state = ArcRun.State;
        var warp = WarpDirector.Instance;
        var field = Assert.IsType<CellsCollisionField>(arc.RealWorld?.CollisionField);
        var controller = Assert.IsType<CharacterControllerComponent>(hero.Controller);
        var probe = Assert.IsType<MovementObstacleProbe>(arc.RealWorld?.MovementObstacleProbe);
        var effects = Assert.IsType<EffectStage>(arc.Proxy.EffectStage).Reservoir;
        var cells = Assert.IsType<CellStore>(arc.Proxy.CellMutator);
        var cellWrites = new List<int>();
        cells.CellsMutated += cellWrites.AddRange;
        var persistent = state.GameFlags.ToArray();
        var temporary = state.TemporaryFlags.ToArray();
        var inventory = state.NumberOfItems.ToArray();
        var table = state.MapIdToInternalMapIndexTable.ToArray();
        Assert.All(persistent, flag => Assert.Equal(0u, flag));
        Assert.All(temporary, flag => Assert.Equal(0u, flag));
        Assert.Equal(302, (int)table[302]);
        Assert.Equal(0, PlayerManager.BootsLevelOf(state));
        Assert.False(state.NewGameInventoryInitialized);
        Assert.Equal((5, 18), arc.HeroTileAtLoad);
        Assert.Equal((x, startY, z), Position(hero));
        Assert.Equal((north, ~north, 0u, ~0x36u),
            (hero.TargetDirection, hero.CurrentDirection, hero.TargetAnimationId, hero.CurrentAnimationId));
        var chest = Assert.IsType<EntityScriptProxy>(arc.EntityByRecord(9));
        Assert.Equal((133, 136), (chest.ProgramIndexes[A], chest.ProgramIndexes[ScriptHelper.ProgramFInteract]));
        var returnPortal = Assert.Single(host.Portals, portal => portal.X1 <= 5 && portal.X2 >= 5
            && portal.Y1 <= 18 && portal.Y2 >= 18);
        Assert.Equal((0, 301, 0u), (returnPortal.Index, returnPortal.DestMapId, returnPortal.RequiredFacingDirection));
        var portals = host.Portals.Select(portal => portal.Flags).ToArray();
        var bootRecords = Records();
        output.WriteLine($"At adoption: records [{string.Join(", ", bootRecords)}]");
        Assert.Equal(new[] { 0, 1, 2, 7, 9 }, bootRecords);
        AssertRules();

        for (int neutral = 0; neutral < 2; neutral++)
        {
            arc.OneFrame();
            output.WriteLine($"Neutral {arc.Frame}: {Position(hero)}; records [{string.Join(", ", Records())}]; "
                + $"ground {hero.IsOnGround}/{controller.IsGrounded}; animation {hero.CurrentAnimationId}/{hero.TargetAnimationId}; "
                + $"AND/OR 0x{hero.CombinedVramFlagsAND:X}/0x{hero.CombinedVramFlagsOR:X}");
            AssertRules();
            AssertSupport();
            Assert.Equal((x, startY, z), Position(hero));
            Assert.Equal((north, north, 0u, 0u, portalFloor, portalFloor),
                (hero.TargetDirection, hero.CurrentDirection, hero.TargetAnimationId, hero.CurrentAnimationId,
                    hero.CombinedVramFlagsAND, hero.CombinedVramFlagsOR));
            Assert.Equal(1, hero.AnimationDirection);
        }
        Assert.Equal(Enumerable.Range(0, 10), Records());
        var chestLoad = Assert.Single(arc.Trace, step => step.Slot == A && step.Pc == 116 && step.Opcode == 0x1A);
        Assert.Equal(0, chestLoad.Frame);
        Assert.Equal((2u, 2u), (chest.TargetAnimationId, chest.CurrentAnimationId));
        Assert.Equal(new[] { (0, 125), (0, 133), (0, 141), (0, 161), (0, 201) },
            arc.Trace.Where(step => step.Slot == B && step.Opcode == 0x2D).Select(step => (step.Frame, step.Pc)));
        Assert.Empty(arc.SkippedOrExceeded);
        Assert.DoesNotContain(arc.Trace, step => step.Slot == ScriptHelper.ProgramFInteract
            || step.Opcode is 0x0D or 0x10 or 0x38 or 0x52 or 0x53 or 0x54 or 0x55 or 0x85 or 0xA2);
        foreach (var group in arc.Trace.GroupBy(step => (step.Slot, step.ProgramStart)))
            output.WriteLine($"{group.Key}: {string.Join("; ", group.Select(step => $"{step.Opcode:X2}@{step.Pc}:{step.Kind}").Distinct())}");

        var box = Bounds(hero);
        Assert.Equal((122d, 289d, 16d, 143d, 304d, 48d), box);
        var sweep = box with { Y0 = box.Y0 - (startY - minY) };
        for (int px = (int)sweep.X0; px < sweep.X1; px++)
        for (int py = (int)sweep.Y0; py < sweep.Y1; py++)
        {
            var point = new Vector3(px, py, z + controller.Settings.StepHeight);
            Assert.True(field.TrySampleGround(point, float.MaxValue, mask, out var sample) && sample.IsWalkable,
                $"Unwalkable sweep at ({px},{py}).");
            Assert.Equal((16f, Vector3.UnitZ, 1, 0, py >= 288 ? 0x80 : 0),
                (sample.GroundHeight, sample.Normal, field.SampleRawCellHeight(point),
                    field.SampleRawWalkability(point), field.SampleGroundProperty(point)));
        }
        Assert.Equal(0, hero.Slope_18c);
        AssertSweepClear();
        var actors = arc.Entities.Where(actor => !actor.IsPlayer).ToDictionary(actor => actor, ActorState);
        var collidables = host.Collidables.Where(actor => actor != hero).ToHashSet();
        foreach (var actor in actors.Keys.OrderBy(actor => actor.EntityRefId))
            output.WriteLine($"Actor {actor.EntityRefId}: {actor.Status}, bounds {Bounds(actor)}, collidable={collidables.Contains(actor)}");

        var walk = Assert.IsAssignableFrom<IReadOnlyDictionary<int, AnimSetEntry>>(hero.AnimSetsByAnim)[1];
        uint padDirection = AnimationTables.DirectionByButtons[(int)(PadState.Up >> 12)];
        Assert.Equal(north, padDirection);
        Assert.Equal(0, AnimationTables.OffsetXList[(int)north]);
        int force = -AnimationTables.OffsetYList[(int)north] * walk.Speed;
        double initial = (force >> (walk.Acceleration & 0xF)) / (double)one, speed = force / (double)one;
        Assert.Equal((0.8125, 1.625), (initial, speed));
        Assert.Equal((0, 0), (hero.ForceX, hero.ForceY));

        (int Slot, int Root, int Pc, int Opcode)[] northTick =
        [
            (B, 120, 127, 0xFF), (B, 128, 135, 0xFF), (B, 136, 143, 0xFF), (B, 144, 145, 0xFF),
            (B, 148, 149, 0xFF), (B, 152, 153, 0xFF), (B, 156, 163, 0xFF),
            (B, 164, 165, 0x3B), (B, 164, 172, 0x04), (B, 164, 164, 0x00), (B, 196, 203, 0xFF),
            (C, 524, 528, 0x36), (C, 436, 440, 0x36), (C, 560, 564, 0x36), (C, 472, 476, 0x36), (C, 596, 600, 0x36),
        ];
        int ticks = 0;
        arc.HoldDirections(PadState.Up);
        while (ticks < budget && hero.PosY > maxY * one)
        {
            var before = Position(hero);
            double step = ticks == 0 ? initial : speed;
            Assert.True(before.Y - step >= minY);
            int traceStart = arc.Trace.Count;
            arc.OneFrame();
            ticks++;
            AssertRules();
            AssertSupport();
            Assert.Equal((x, before.Y - step, z), Position(hero));
            Assert.Equal((PadState.Up, ticks == 1 ? PadState.Up : 0u), (state.TickPad.ButtonsHold, state.TickPad.ButtonsJustPressed));
            Assert.Equal((north, north, 1u, 1u), (hero.CurrentDirection, hero.TargetDirection, hero.CurrentAnimationId, hero.TargetAnimationId));
            Assert.Equal((ticks == 1 ? portalFloor : 0u, ticks < 11 ? portalFloor : 0u),
                (hero.CombinedVramFlagsAND, hero.CombinedVramFlagsOR));
            Assert.Equal((0f, 0f, -step, -step),
                (controller.LastContact.RequestedH1Amount, controller.LastContact.ActualH1Amount,
                    controller.LastContact.RequestedH2Amount, controller.LastContact.ActualH2Amount));
            Assert.Equal(0, hero.ForceAdjusted);
            Assert.Equal(actors.Count, arc.Entities.Count(actor => !actor.IsPlayer));
            Assert.All(arc.Entities.Where(actor => !actor.IsPlayer), actor =>
            {
                Assert.True(actors.TryGetValue(actor, out var beforeState), $"New actor {actor.EntityRefId} on Up {ticks}.");
                Assert.Equal(beforeState, ActorState(actor));
            });
            Assert.True(collidables.SetEquals(host.Collidables.Where(actor => actor != hero)));
            Assert.Equal(northTick, arc.Trace.Skip(traceStart).Select(record => (record.Slot, record.ProgramStart, record.Pc, record.Opcode)));
        }
        arc.ReleaseDirections();
        output.WriteLine($"Up {ticks}: {Position(hero)}; AND/OR 0x{hero.CombinedVramFlagsAND:X}/0x{hero.CombinedVramFlagsOR:X}");
        Assert.Equal((56, 205.8125), (ticks, Position(hero).Y));
        Assert.InRange(hero.PosY, minY * one, maxY * one);
        Assert.Empty(arc.SkippedOrExceeded);

        int[] Records() => arc.Entities.Where(actor => !actor.IsPlayer).Select(actor => actor.EntityRefId).Order().ToArray();

        void AssertSupport()
        {
            Assert.Equal((5, 1, z * one, 0), (hero.TileX, hero.IsOnGround, hero.FloorHeight, hero.Slope_18c));
            Assert.True(controller.IsGrounded);
            Assert.Null(hero.PlatformEntity);
            Assert.Null(controller.GroundCollider);
            Assert.Equal(Vector3.UnitZ, controller.GroundNormal);
        }

        void AssertRules()
        {
            Assert.Equal(0u, state.PlayerControlFlags);
            Assert.False(state.IsWarpDisabled);
            Assert.False(warp.HasPendingArrival);
            Assert.False(warp.IsTransitionInProgress);
            Assert.False(DialogueDirector.Instance.IsOpen);
            Assert.Null(state.InteractLatchEntity);
            Assert.Null(host.ActiveCollisionEntity);
            Assert.Null(hero.XCollisionEntity);
            Assert.Equal((mask, 3f), (controller.Settings.WalkabilityMask, controller.Settings.StepHeight));
            Assert.False(controller.LastContact.H1Curtailed);
            Assert.False(controller.LastContact.H2Curtailed);
            Assert.Null(controller.LastContact.H1Obstacle);
            Assert.Null(controller.LastContact.H2Obstacle);
            Assert.False(probe.TryFindObstacle(arc.HeroEntity,
                new Vector3(hero.PosX / (float)one, hero.PosY / (float)one, hero.PosZ / (float)one), out _));
            Assert.Empty(cellWrites);
            Assert.Empty(effects.ActiveSlots);
            Assert.Equal(persistent, state.GameFlags);
            Assert.Equal(temporary, state.TemporaryFlags);
            Assert.Equal(inventory, state.NumberOfItems);
            Assert.Equal(table, state.MapIdToInternalMapIndexTable);
            Assert.Equal(portals, host.Portals.Select(portal => portal.Flags));
        }

        void AssertSweepClear()
        {
            foreach (var actor in host.Collidables.Where(actor => actor != hero))
            {
                var other = Bounds(actor);
                Assert.False(other.X0 < sweep.X1 && other.X1 > sweep.X0 && other.Y0 < sweep.Y1 && other.Y1 > sweep.Y0
                    && other.Z0 < sweep.Z1 && other.Z1 > sweep.Z0, $"Actor {actor.EntityRefId} intersects the north sweep.");
            }
        }
    }

    private static (double X, double Y, double Z) Position(EntityScriptProxy entity) =>
        (entity.PosX / 65536d, entity.PosY / 65536d, entity.PosZ / 65536d);

    private static (EntityStatus, (double, double, double, double, double, double), uint, uint, uint, uint, uint)
        ActorState(EntityScriptProxy actor) =>
        (actor.Status, Bounds(actor), actor.Flags, actor.TargetAnimationId, actor.CurrentAnimationId, actor.TargetDirection, actor.CurrentDirection);

    private static (double X0, double Y0, double Z0, double X1, double Y1, double Z1) Bounds(EntityScriptProxy entity)
    {
        const double one = 65536d;
        int x = entity.PosX + entity.ModX, y = entity.PosY + entity.ModY, z = entity.PosZ + entity.ModZ;
        return (x / one, y / one, z / one, (x + entity.Width + 1) / one, (y + entity.Height + 1) / one, (z + entity.Depth + 1) / one);
    }
}
