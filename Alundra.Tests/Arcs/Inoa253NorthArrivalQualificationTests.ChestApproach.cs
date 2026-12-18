#nullable enable
using System;
using System.Collections.Generic;
using System.Linq;
using Alundra.Audio;
using Alundra.Cells;
using Alundra.Dialogues;
using Alundra.Entities;
using Alundra.Events;
using Alundra.Hero;
using Alundra.Maps;
using Alundra.Physics;
using Alundra.Rendering.Effects;
using Alundra.Session;
using Alundra.Tests.Support;
using Alundra.Transitions;
using CasaEngine.Framework.Scene.Entities.Components;
using Microsoft.Xna.Framework;
using Xunit;

namespace Alundra.Tests.Arcs;

public sealed partial class Inoa253NorthArrivalQualificationTests
{
    private void WalkChestCorridorToFirstApproach(ArcRun arc)
    {
        const int one = 1 << 16, B = ScriptHelper.ProgramBMap, C = ScriptHelper.ProgramCTick;
        const int rightBudget = 19, brakeBudget = 2, upBudget = 42;
        const uint east = 0x18, north = 0x10, mask = 0x10041;
        const double turnMin = 178, turnMax = 181, laneLeft = 168, laneRight = 192;
        var state = ArcRun.State;
        var hero = arc.Hero;
        var c0 = Assert.IsType<EntityScriptProxy>(arc.EntityByRecord(0));
        var c1 = Assert.IsType<EntityScriptProxy>(arc.EntityByRecord(1));
        var chest = Assert.IsType<EntityScriptProxy>(arc.EntityByRecord(7));
        var host = (IScriptHost)arc.Proxy;
        var controller = Assert.IsType<CharacterControllerComponent>(hero.Controller);
        var field = Assert.IsType<CellsCollisionField>(arc.RealWorld?.CollisionField);
        var effects = Assert.IsType<EffectStage>(arc.Proxy.EffectStage).Reservoir;
        var dialogue = DialogueDirector.Instance;
        var records = arc.Entities.ToArray();
        var others = host.Collidables.Where(actor => actor != hero).ToDictionary(actor => actor, Bounds);
        var globals = state.GameFlags.ToArray();
        var locals = state.TemporaryFlags.ToArray();
        var maps = state.MapIdToInternalMapIndexTable.ToArray();
        var inventory = state.NumberOfItems.ToArray();
        var portals = host.Portals.Select(portal => portal.Flags).ToArray();
        var audio = AudioState();
        int serial = dialogue.OpenSerial, writes = 0, blocks = hero.EntityBlockCount;
        Assert.IsType<CellStore>(arc.Proxy.CellMutator).CellsMutated += indices => writes += indices.Count();
        var body = Bounds(hero);
        var chestBox = Bounds(chest);
        var origin = Position(hero);
        var anims = Assert.IsAssignableFrom<IReadOnlyDictionary<int, AnimSetEntry>>(hero.AnimSetsByAnim);
        var walk = anims[1];
        var idle = anims.GetValueOrDefault(0);
        double eastSpeed = AnimationTables.OffsetXList[east] * walk.Speed / (double)one;
        double northSpeed = -AnimationTables.OffsetYList[north] * walk.Speed / (double)one;
        Assert.Equal((2509, (133d, 199d, 16d)), (arc.Frame, origin));
        Assert.Equal((2.4375d, 1.625d, 1, 0, 1), (eastSpeed, northSpeed, walk.Acceleration & 0xF, idle.Speed, idle.Acceleration & 0xF));
        Assert.Equal((0, 0), (AnimationTables.OffsetYList[east], AnimationTables.OffsetXList[north]));
        Assert.Equal(0x80u, state.GetFlag(0x0047));
        Assert.Equal(15u, state.GetFlag(0x8002));
        Assert.Equal((0, 0), (hero.ForceX, hero.ForceY));
        Assert.True(arc.Frame + rightBudget + brakeBudget + upBudget <= arc.Spec.FrameLimit);
        AssertPose();
        AssertSweep("east", body with { X1 = laneRight }, allowed: null);

        arc.HoldDirections(PadState.Right);
        int right = 0;
        while (right < rightBudget && Position(hero).X < turnMin)
        {
            double dx = right == 0 ? eastSpeed / 2 : eastSpeed;
            Assert.True(Position(hero).X + dx <= turnMax);
            Advance(PadState.Right, right == 0 ? PadState.Right : 0, 0, east, 1, dx, 0);
            right++;
        }
        arc.ReleaseDirections();
        var released = Position(hero);
        Assert.InRange(released.X, turnMin, turnMax);
        Assert.Equal((19, (178.09375d, 199d, 16d)), (right, released));
        int releasedAt = arc.Frame;
        double coast = hero.ForceX / (2d * one);
        Assert.Equal((eastSpeed / 2, 0), (coast, hero.ForceY));
        Assert.True(released.X + coast <= turnMax);
        var brakeBox = Bounds(hero);
        AssertPose();
        AssertSweep("brake", brakeBox with { X1 = brakeBox.X1 + coast }, allowed: null);

        int brake = 0;
        while (brake < brakeBudget && (hero.ForceX != 0 || hero.ForceY != 0))
        {
            Advance(0, 0, brake == 0 ? PadState.Right : 0, east, 0, brake == 0 ? coast : 0, 0);
            brake++;
        }
        Assert.Equal((0, 0, 0, 0), (hero.ForceX, hero.ForceY, hero.TargetForceX, hero.TargetForceY));
        var aligned = Position(hero);
        Assert.InRange(aligned.X, turnMin, turnMax);
        Assert.Equal((2, (179.3125d, 199d, 16d)), (brake, aligned));
        int alignedAt = arc.Frame;
        AssertPose();
        var lane = Bounds(hero);
        Assert.True(lane.X0 >= laneLeft && lane.X1 <= laneRight);
        double front = chestBox.Y1;
        double face = front + aligned.Y - lane.Y0;
        double approach = face + northSpeed;
        Assert.Equal((135d, 136.625d), (face, approach));
        AssertSweep("north", lane with { Y0 = front - northSpeed }, allowed: chest);
        output.WriteLine($"C0 side margin {others[c0].X0 - lane.X1}px; lane margins {lane.X0 - laneLeft}px/{laneRight - lane.X1}px.");

        arc.HoldDirections(PadState.Up);
        int up = 0;
        bool contact = false;
        while (up < upBudget && !contact && Position(hero).Y > approach)
        {
            double dy = up == 0 ? -northSpeed / 2 : -northSpeed;
            Assert.True(Bounds(hero).Y0 + dy >= front - northSpeed);
            contact = Advance(PadState.Up, up == 0 ? PadState.Up : 0, 0, north, 1, 0, dy, chest);
            up++;
        }
        arc.ReleaseDirections();
        Assert.True(contact || Position(hero).Y <= approach, "The north budget ended before the bounded approach.");
        Assert.False(contact);
        Assert.Equal((39, 2569, (179.3125d, 136.4375d, 16d)), (up, arc.Frame, Position(hero)));
        Assert.Equal(1.4375d, Bounds(hero).Y0 - chestBox.Y1);
        Assert.Equal((177, 248), (c0.EventProgramState.CodeIndex, c1.EventProgramState.CodeIndex));
        Assert.Empty(arc.SkippedOrExceeded);
        output.WriteLine($"Released at {releasedAt}: {released}; braked at {alignedAt}: {aligned}; "
            + $"first chest approach {arc.Frame}: {Position(hero)}, distance from front {Bounds(hero).Y0 - front}, contact {contact}.");

        bool Advance(uint pad, uint pressed, uint releasedPad, uint direction, uint animation, double dx, double dy,
            EntityScriptProxy? expectedContact = null)
        {
            Assert.True(arc.Frame < arc.Spec.FrameLimit);
            var before = Position(hero);
            int pass = dialogue.PassCountForTests, traceStart = arc.Trace.Count;
            arc.OneFrame(0.02f);
            var after = Position(hero);
            var motion = controller.LastContact;
            output.WriteLine($"Sample {arc.Frame}: {after}, direction {hero.CurrentDirection:X}/{hero.TargetDirection:X}, "
                + $"animation {hero.CurrentAnimationId}/{hero.TargetAnimationId}, H1 {motion.RequestedH1Amount}/{motion.ActualH1Amount}, "
                + $"H2 {motion.RequestedH2Amount}/{motion.ActualH2Amount}, contact {hero.XCollisionEntity?.EntityRefId}, "
                + $"force {hero.ForceX / (double)one}/{hero.ForceY / (double)one}, lock {state.PlayerControlFlags:X}.");
            Assert.Equal((pad, pressed, releasedPad), (state.TickPad.ButtonsHold, state.TickPad.ButtonsJustPressed, state.TickPad.ButtonsReleased));
            Assert.Equal((serial, pass + 1, false), (dialogue.OpenSerial, dialogue.PassCountForTests, dialogue.IsOpen));
            Assert.Equal(0u, state.PlayerControlFlags);
            Assert.Equal((direction, direction, animation, animation),
                (hero.CurrentDirection, hero.TargetDirection, hero.CurrentAnimationId, hero.TargetAnimationId));
            AssertPose();
            Assert.Equal((dx, dy), (motion.RequestedH1Amount, motion.RequestedH2Amount));
            Assert.Equal((dx, dy), (hero.ForceX / (double)one, hero.ForceY / (double)one));
            Assert.Equal((motion.ActualH1Amount, motion.ActualH2Amount), (after.X - before.X, after.Y - before.Y));
            Assert.Null(motion.H1Obstacle);
            Assert.False(motion.H1Curtailed);
            bool hit = motion.H2Obstacle != null;
            if (hit)
            {
                Assert.NotNull(expectedContact);
                Assert.Same(expectedContact.OwnerEntity, motion.H2Obstacle);
                Assert.Same(expectedContact, hero.XCollisionEntity);
                Assert.True(motion.H2Curtailed);
            }
            else
            {
                Assert.Null(hero.XCollisionEntity);
                Assert.Null(state.InteractLatchEntity);
                Assert.False(motion.H2Curtailed);
                Assert.Equal((dx, dy, 0), (after.X - before.X, after.Y - before.Y, hero.ForceAdjusted));
            }
            Assert.Equal(blocks + (hit ? 1 : 0), hero.EntityBlockCount);
            Assert.Equal(records, arc.Entities);
            Assert.Equal(others.Keys, host.Collidables.Where(actor => actor != hero));
            foreach (var actor in others)
                Assert.Equal(actor.Value, Bounds(actor.Key));
            Assert.Equal(globals, state.GameFlags);
            Assert.Equal(locals, state.TemporaryFlags);
            Assert.Equal(inventory, state.NumberOfItems);
            Assert.Equal(maps, state.MapIdToInternalMapIndexTable);
            Assert.Equal(portals, host.Portals.Select(portal => portal.Flags));
            Assert.Equal(0, writes);
            Assert.Empty(effects.ActiveSlots);
            Assert.Equal(audio, AudioState());
            Assert.False(state.IsWarpDisabled);
            Assert.False(WarpDirector.Instance.HasPendingArrival);
            Assert.False(WarpDirector.Instance.IsTransitionInProgress);
            Assert.Null(WarpDirector.Instance.PendingWorldPathForTests);
            Assert.True(ScreenFadeDirector.Instance.IsSettled);
            Assert.Equal(new[] { (B, 28, 85), (C, 172, 177), (C, 248, 248) },
                arc.Trace.Skip(traceStart).Select(step => (step.Slot, step.ProgramStart, step.Pc)));
            return hit;
        }

        void AssertPose()
        {
            var now = Position(hero);
            Assert.Equal((now.X - 10, now.Y - 7, 16d, now.X + 11, now.Y + 8, 48d), Bounds(hero));
            Assert.Equal((16d, mask, 3f, 16 * one, 1), (now.Z, controller.Settings.WalkabilityMask,
                controller.Settings.StepHeight, hero.FloorHeight, hero.IsOnGround));
            Assert.True(controller.IsGrounded);
            Assert.Equal(Vector3.UnitZ, controller.GroundNormal);
            Assert.Null(hero.PlatformEntity);
        }

        void AssertSweep(string segment, (double X0, double Y0, double Z0, double X1, double Y1, double Z1) sweep, EntityScriptProxy? allowed)
        {
            for (int x = (int)Math.Floor(sweep.X0); x < sweep.X1; x++)
                for (int y = (int)Math.Floor(sweep.Y0); y < sweep.Y1; y++)
                {
                    var point = new Vector3(x, y, 16f + controller.Settings.StepHeight);
                    Assert.True(field.TrySampleGround(point, float.MaxValue, mask, out var sample));
                    Assert.Equal((true, 16f, Vector3.UnitZ), (sample.IsWalkable, sample.GroundHeight, sample.Normal));
                    Assert.Equal((0, 0), (field.SampleRawWalkability(point), field.SampleGroundProperty(point)));
                }
            var intersections = host.Collidables.Where(actor => actor != hero).Where(actor =>
            {
                var b = Bounds(actor);
                return b.X0 < sweep.X1 && b.X1 > sweep.X0 && b.Y0 < sweep.Y1 && b.Y1 > sweep.Y0
                    && b.Z0 < sweep.Z1 && b.Z1 > sweep.Z0;
            });
            Assert.Equal(allowed is null ? [] : new[] { allowed }, intersections);
            output.WriteLine($"{segment} sweep {sweep}.");
        }

        (int, bool, bool, bool) AudioState() =>
            (BgmPlayer.Instance.CurrentMapSoundIndex, BgmPlayer.Instance.IsCurrentVoiceAlive,
                BgmPlayer.Instance.ResetSoundFlag, arc.Proxy.BgmFadeDirector.IsArmed);

        static (double X, double Y, double Z) Position(EntityScriptProxy entity) =>
            (entity.PosX / (double)one, entity.PosY / (double)one, entity.PosZ / (double)one);
    }
}
