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
    public void Map302ReconstructedNorthArrivalWalksOnlyColumn5ToTheTurnBand() =>
        RunReconstructedArrival(continueToContact: false);

    [Fact]
    public void Map302ReconstructedNorthArrivalStopsAtFirstContactWithChest9() =>
        RunReconstructedArrival(continueToContact: true);

    private void RunReconstructedArrival(bool continueToContact)
    {
        const int one = 1 << 16, x = 132, startY = 296, z = 16, minY = 201, maxY = 206, budget = 60;
        const int movementLimit = 240;
        const int A = ScriptHelper.ProgramALoad, B = ScriptHelper.ProgramBMap, C = ScriptHelper.ProgramCTick;
        const uint north = 0x10, mask = 0x10041, portalFloor = 0x8000;
        var arrival = new ArcArrival(x * one, startY * one, 0, 0x36, north);
        using var arc = new ArcRun(new ArcSpec("Inoa302-NorthColumn", "Inoa", "Inoa (inner, destroyed)-302", [],
            0, 0, 0, (continueToContact ? movementLimit : budget) + 2, RealController: true, Prefabs: true, Arrival: arrival),
            beforeInitialize: world =>
                world.Game!.AssetContentManager.RegisterAssetLoader(typeof(TileSetData), new AssetLoader<TileSetData>()),
            exportRoot: DialogueTestAssets.FindExportRoot());
        var hero = arc.Hero;
        var host = (IScriptHost)arc.Proxy;
        var state = ArcRun.State;
        var warp = WarpDirector.Instance;
        var dialogue = DialogueDirector.Instance;
        int opens = dialogue.OpenSerial;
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
            AssertSupport(5);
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

        (int Slot, int Root, int Pc, int Opcode)[] walkTick =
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
            AssertSupport(5);
            Assert.Equal((x, before.Y - step, z), Position(hero));
            Assert.Equal((PadState.Up, ticks == 1 ? PadState.Up : 0u), (state.TickPad.ButtonsHold, state.TickPad.ButtonsJustPressed));
            Assert.Equal((north, north, 1u, 1u), (hero.CurrentDirection, hero.TargetDirection, hero.CurrentAnimationId, hero.TargetAnimationId));
            Assert.Equal((ticks == 1 ? portalFloor : 0u, ticks < 11 ? portalFloor : 0u),
                (hero.CombinedVramFlagsAND, hero.CombinedVramFlagsOR));
            Assert.Equal((0f, 0f, -step, -step),
                (controller.LastContact.RequestedH1Amount, controller.LastContact.ActualH1Amount,
                    controller.LastContact.RequestedH2Amount, controller.LastContact.ActualH2Amount));
            Assert.Equal(0, hero.ForceAdjusted);
            AssertActorsAndTrace(traceStart);
        }
        arc.ReleaseDirections();
        output.WriteLine($"Up {ticks}: {Position(hero)}; AND/OR 0x{hero.CombinedVramFlagsAND:X}/0x{hero.CombinedVramFlagsOR:X}");
        Assert.Equal((56, 205.8125), (ticks, Position(hero).Y));
        Assert.InRange(hero.PosY, minY * one, maxY * one);
        Assert.Empty(arc.SkippedOrExceeded);

        if (continueToContact)
            ContinueToChest();

        int[] Records() => arc.Entities.Where(actor => !actor.IsPlayer).Select(actor => actor.EntityRefId).Order().ToArray();

        void AssertSupport(int tileX)
        {
            Assert.Equal((tileX, 1, z * one, 0), (hero.TileX, hero.IsOnGround, hero.FloorHeight, hero.Slope_18c));
            Assert.True(controller.IsGrounded);
            Assert.Null(hero.PlatformEntity);
            Assert.Null(controller.GroundCollider);
            Assert.Equal(Vector3.UnitZ, controller.GroundNormal);
        }

        void AssertRules(bool chestContact = false)
        {
            Assert.Equal(0u, state.PlayerControlFlags);
            Assert.False(state.IsWarpDisabled);
            Assert.False(warp.HasPendingArrival);
            Assert.False(warp.IsTransitionInProgress);
            Assert.False(dialogue.IsOpen);
            Assert.Equal(opens, dialogue.OpenSerial);
            Assert.Null(state.InteractLatchEntity);
            Assert.Null(host.ActiveCollisionEntity);
            Assert.Same(chestContact ? chest : null, hero.XCollisionEntity);
            Assert.Equal((mask, 3f), (controller.Settings.WalkabilityMask, controller.Settings.StepHeight));
            Assert.False(controller.LastContact.H1Curtailed);
            Assert.Equal(chestContact, controller.LastContact.H2Curtailed);
            Assert.Null(controller.LastContact.H1Obstacle);
            Assert.Same(chestContact ? chest.OwnerEntity : null, controller.LastContact.H2Obstacle);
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

        void AssertActorsAndTrace(int traceStart)
        {
            Assert.Equal(actors.Count, arc.Entities.Count(actor => !actor.IsPlayer));
            Assert.All(arc.Entities.Where(actor => !actor.IsPlayer), actor =>
            {
                Assert.True(actors.TryGetValue(actor, out var beforeState), $"New actor {actor.EntityRefId} at sample {arc.Frame}.");
                Assert.Equal(beforeState, ActorState(actor));
            });
            Assert.True(collidables.SetEquals(host.Collidables.Where(actor => actor != hero)));
            Assert.Equal(walkTick, arc.Trace.Skip(traceStart).Select(record => (record.Slot, record.ProgramStart, record.Pc, record.Opcode)));
            Assert.Empty(arc.SkippedOrExceeded);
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

        void ContinueToChest()
        {
            const double turnMinX = 178, turnMaxX = 181, stopY = 130;
            var origin = Position(hero);
            var footprint = Bounds(hero);
            var chestBox = Bounds(chest);
            Assert.Equal((58, (132d, 205.8125, 16d)), (arc.Frame, origin));
            Assert.Equal((122d, 198.8125, 16d, 143d, 213.8125, 48d), footprint);
            Assert.Equal((168d, 113d, 16d, 191d, 128d, 31d), chestBox);
            Assert.Contains(chest, collidables);
            Assert.True((chest.Flags & EntityFlags.InteractRequiresButton) != 0);
            AssertRules();
            AssertSupport(5);

            uint east = AnimationTables.DirectionByButtons[(int)(PadState.Right >> 12)];
            int acceleration = walk.Acceleration & 0xF;
            int eastForce = AnimationTables.OffsetXList[east] * walk.Speed;
            double eastSpeed = eastForce / (double)one, eastInitial = (eastForce >> acceleration) / (double)one;
            double carryY = speed - initial, carryX = eastSpeed - eastInitial;
            Assert.Equal((0x18u, 1, (short)0, 2.4375, 1.21875),
                (east, acceleration, AnimationTables.OffsetYList[east], eastSpeed, eastInitial));
            Assert.Equal((0, -force), (hero.ForceX, hero.ForceY));

            int eastTicks = 1 + (int)Math.Ceiling((turnMinX - origin.X - eastInitial) / eastSpeed);
            double turnX = origin.X + eastInitial + (eastTicks - 1) * eastSpeed;
            double turnY = origin.Y - carryY;
            Assert.True(turnX >= turnMinX && turnX < turnMaxX);
            Assert.Equal((20, 179.53125, 205d), (eastTicks, turnX, turnY));
            Assert.True(ticks + eastTicks <= movementLimit);
            CheckSweep("east", footprint.X0, footprint.Y0 - carryY, footprint.X1 + turnX - origin.X, footprint.Y1);

            int blocks = hero.EntityBlockCount;
            arc.HoldDirections(PadState.Right);
            for (int tick = 1; tick <= eastTicks; tick++)
                Step(PadState.Right, east, tick == 1, tick == 1 ? eastInitial : eastSpeed, tick == 1 ? -carryY : 0);

            Assert.Equal((turnX, turnY, origin.Z), Position(hero));
            AssertRules();
            AssertSupport(7);
            Assert.Equal((eastForce, 0), (hero.ForceX, hero.ForceY));
            var corner = Bounds(hero);
            double laneX = turnX + carryX;
            double flushY = chestBox.Y1 - (corner.Y0 - turnY);
            int northTicks = 2 + (int)Math.Floor((turnY - initial - flushY) / speed);
            double requestY = turnY - initial - (northTicks - 1) * speed;
            Assert.Equal((180.75, 135d, 44, 134.3125), (laneX, flushY, northTicks, requestY));
            Assert.True(laneX >= turnMinX && laneX < turnMaxX);
            Assert.True(requestY >= stopY && ticks + eastTicks + northTicks <= movementLimit);
            CheckSweep("turn H1", corner.X0, corner.Y0, corner.X1 + carryX, corner.Y1);
            CheckSweep("north to flush", corner.X0 + carryX, chestBox.Y1, corner.X1 + carryX, corner.Y1);
            CheckSweep("last north request", corner.X0 + carryX, chestBox.Y1 + requestY - flushY,
                corner.X1 + carryX, chestBox.Y1, chest);
            Assert.False(probe.TryFindObstacle(arc.HeroEntity, new Vector3((float)laneX, (float)flushY, z), out _));
            Assert.True(probe.TryFindObstacle(arc.HeroEntity, new Vector3((float)laneX, (float)requestY, z), out var obstacle));
            Assert.Same(chest.OwnerEntity, obstacle);

            arc.HoldDirections(PadState.Up);
            for (int tick = 1; tick <= northTicks; tick++)
                Step(PadState.Up, north, tick == 1, tick == 1 ? carryX : 0, tick == 1 ? -initial : -speed,
                    contactY: tick == northTicks ? flushY : null);
            arc.ReleaseDirections();
            Assert.Equal((122, (laneX, flushY, origin.Z)), (arc.Frame, Position(hero)));
            Assert.Equal(blocks + 1, hero.EntityBlockCount);

            void Step(uint pad, uint direction, bool first, double dx, double dy, double? contactY = null)
            {
                var before = Position(hero);
                int traceStart = arc.Trace.Count;
                arc.OneFrame();
                var motion = controller.LastContact;
                output.WriteLine($"Sample {arc.Frame}: {Position(hero)}; request ({motion.RequestedH1Amount}, {motion.RequestedH2Amount}); "
                    + $"actual ({motion.ActualH1Amount}, {motion.ActualH2Amount}); contact {hero.XCollisionEntity?.EntityRefId}; "
                    + $"latch {state.InteractLatchEntity?.EntityRefId}; flags {hero.CombinedVramFlagsOR:X}/{hero.CombinedVramFlagsAND:X}");
                AssertRules(contactY.HasValue);
                double actualY = contactY - before.Y ?? dy;
                Assert.Equal((dx, dx, dy, actualY),
                    (motion.RequestedH1Amount, motion.ActualH1Amount, motion.RequestedH2Amount, motion.ActualH2Amount));
                var now = Position(hero);
                Assert.Equal((before.X + dx, before.Y + actualY, origin.Z), now);
                Assert.Equal((now.X - 10, now.Y - 7, now.Z, now.X + 11, now.Y + 8, now.Z + 32), Bounds(hero));
                AssertSupport((int)((before.X + dx) / 24));
                Assert.Equal((pad, first ? pad : 0u), (state.TickPad.ButtonsHold, state.TickPad.ButtonsJustPressed));
                Assert.Equal((direction, direction, 1u, 1u, 0u, 0u, 0),
                    (hero.CurrentDirection, hero.TargetDirection, hero.CurrentAnimationId, hero.TargetAnimationId,
                        hero.CombinedVramFlagsAND, hero.CombinedVramFlagsOR, hero.ForceAdjusted));
                Assert.Equal(blocks + (contactY.HasValue ? 1 : 0), hero.EntityBlockCount);
                AssertActorsAndTrace(traceStart);
            }

            void CheckSweep(string segment, double left, double top, double right, double bottom, EntityScriptProxy? expected = null)
            {
                for (int px = (int)left; px < right; px++)
                    for (int py = (int)top; py < bottom; py++)
                    {
                        var point = new Vector3((float)Math.Max(px, left), (float)Math.Max(py, top), z + controller.Settings.StepHeight);
                        Assert.True(field.TrySampleGround(point, float.MaxValue, mask, out var sample) && sample.IsWalkable
                            && (sample.GroundHeight, sample.Normal, field.SampleRawCellHeight(point), field.SampleRawWalkability(point),
                                field.SampleGroundProperty(point)) == (16f, Vector3.UnitZ, 1, 0, 0),
                            $"{segment}: unqualified terrain at ({point.X}, {point.Y}), sample {arc.Frame}.");
                    }
                var hits = host.Collidables.Where(actor => actor != hero).Where(actor =>
                {
                    var b = Bounds(actor);
                    return b.X0 < right && b.X1 > left && b.Y0 < bottom && b.Y1 > top
                        && b.Z0 < footprint.Z1 && b.Z1 > footprint.Z0;
                }).ToArray();
                Assert.True(expected is null ? hits.Length == 0 : hits.Length == 1 && hits[0] == expected,
                    $"{segment}: unqualified volumes [{string.Join(", ", hits.Select(actor => actor.EntityRefId))}], sample {arc.Frame}.");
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
