#nullable enable
using System;
using System.Collections.Generic;
using System.Linq;
using Alundra.Audio;
using Alundra.Cells;
using Alundra.Dialogues;
using Alundra.Entities;
using Alundra.Events;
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
    private void ContinueC0WalkAndStopAtBSecondFlag(ArcRun arc, EventProgramDocument document)
    {
        const int one = 1 << 16, B = ScriptHelper.ProgramBMap, C = ScriptHelper.ProgramCTick;
        const float tick50Hz = 0.02f;
        const uint locked = GameState.PlayerControlBits.ControlLocked;
        Assert.Equal(new[]
        {
            0x37, 30, 0x09, 0x18, 0x1A, 1, 0x1F, 120, 0, 0x00, 0x05, 3, 0x80,
            0x09, 0, 0x24, 0x1A, 0, 0x37, 30, 0x0D, 0x82, 1, 0x39,
        }, document.Codes[198..222]);
        Assert.Equal(new[] { 0x36, 3, 0x80, 0x00, 0x09, 0x10, 0x36, 2, 0x80, 0x05, 0x47, 0, 0x11, 0xFF },
            document.Codes[72..86]);

        var state = ArcRun.State;
        var hero = arc.Hero;
        var c0 = Assert.IsType<EntityScriptProxy>(arc.EntityByRecord(0));
        var c1 = Assert.IsType<EntityScriptProxy>(arc.EntityByRecord(1));
        var host = (IScriptHost)arc.Proxy;
        var heroController = Assert.IsType<CharacterControllerComponent>(hero.Controller);
        var controller = Assert.IsType<CharacterControllerComponent>(c0.Controller);
        var field = Assert.IsType<CellsCollisionField>(arc.RealWorld?.CollisionField);
        var effects = Assert.IsType<EffectStage>(arc.Proxy.EffectStage).Reservoir;
        var dialogue = DialogueDirector.Instance;
        var records = arc.Entities.ToArray();
        var others = host.Collidables.Where(actor => actor != c0).ToDictionary(actor => actor, Bounds);
        var globals = state.GameFlags.ToArray();
        var temporary = state.TemporaryFlags.ToArray();
        var mapTable = state.MapIdToInternalMapIndexTable.ToArray();
        var inventory = state.NumberOfItems.ToArray();
        var portals = host.Portals.Select(portal => portal.Flags).ToArray();
        var audio = AudioState();
        int writes = 0, openSerial = dialogue.OpenSerial;
        Assert.IsType<CellStore>(arc.Proxy.CellMutator).CellsMutated += indices => writes += indices.Count();
        var origin = Position(c0);
        var originBox = Bounds(c0);
        Assert.Equal(678, arc.Frame);
        Assert.Equal((204d, 136d, 16d), origin);
        Assert.Equal((194d, 129d, 16d, 214d, 143d, 48d), originBox);
        Assert.Equal((0, 0, 0u, 0u), (c0.ForceX, c0.ForceY, c0.CurrentAnimationId, c0.TargetAnimationId));
        Assert.Equal((0x40u, 3f), (controller.Settings.WalkabilityMask, controller.Settings.StepHeight));
        Assert.Equal(3u, temporary[0]);
        Assert.False(dialogue.IsOpen);
        AssertNpcGround();
        var walk = Assert.IsAssignableFrom<IReadOnlyDictionary<int, AnimSetEntry>>(c0.AnimSetsByAnim)[1];
        Assert.Equal((128, 1), (walk.Speed, walk.Acceleration));
        Assert.Equal((0, 0), (AnimationTables.OffsetYList[0x18], AnimationTables.OffsetXList[0]));
        var eastSpeed = AnimationTables.OffsetXList[0x18] * walk.Speed / (double)one;
        var southSpeed = AnimationTables.OffsetYList[0] * walk.Speed / (double)one;
        int ramp = 1 << (walk.Acceleration & 0xF);
        double distance = document.Codes[205];
        int eastBudget = (int)Math.Ceiling(distance / eastSpeed) + ramp + 2;
        int wait = document.Codes[199];
        const int southBudget = 3; // Signal tick, B's yield, then B's next wait.
        Assert.True(arc.Frame + wait + eastBudget + 1 + southBudget <= arc.Spec.FrameLimit);
        output.WriteLine($"C0 origin {origin}, box {originBox}, mask {controller.Settings.WalkabilityMask:X}, step {controller.Settings.StepHeight}, "
            + $"east {eastSpeed}, south {southSpeed}, ramp {ramp}, budgets {wait}/{eastBudget}/1/{southBudget}.");

        for (int step = 0; step < wait; step++)
        {
            Advance([72], [198]);
            Assert.Equal(origin, Position(c0));
        }

        // Include both threshold overshoot and the extra eastward step on the @207 yield.
        AssertSweep(originBox with { X1 = originBox.X1 + distance + 2 * eastSpeed });
        Advance([72], [198, 200, 202, 204]);
        int eastStart = arc.Frame;
        LogMotion("east start");
        Assert.Equal(origin, Position(c0));
        int end = eastStart + eastBudget - 1;
        var current = origin;
        while (arc.Frame < end && current.X < origin.X + distance)
        {
            var before = current;
            Advance([72], [204]);
            current = Position(c0);
            Assert.Equal(origin.Y, current.Y);
            Assert.Equal(((int)(eastSpeed * one), 0), (c0.TargetForceX, c0.TargetForceY));
            Assert.Equal(c0.ForceX / (double)one, current.X - before.X);
            Assert.InRange(current.X - before.X, eastSpeed / ramp, eastSpeed);
        }
        Assert.Equal((324.75d, 136d, 16d), current);
        int eastThreshold = arc.Frame;
        LogMotion("east threshold");
        Advance([72], [204, 207]);
        var southOrigin = Position(c0);
        Assert.Equal((eastSpeed, 0d), (southOrigin.X - current.X, southOrigin.Y - current.Y));
        Assert.Equal((0x18u, 0x18u, 1u, 1u), (c0.CurrentDirection, c0.TargetDirection, c0.CurrentAnimationId, c0.TargetAnimationId));
        LogMotion("east yield");

        var southBox = Bounds(c0);
        AssertSweep(southBox with { X1 = southBox.X1 + eastSpeed * ramp, Y1 = southBox.Y1 + southSpeed * southBudget });
        var beforeTurn = southOrigin;
        Advance([72], [208, 211, 213], signal: true);
        int signalAt = arc.Frame;
        AssertSouthStep(ref beforeTurn);
        LogMotion("signal and south turn");
        Assert.Equal(213, c0.EventProgramState.CodeIndex);
        Assert.Equal(72, hero.EventProgramState.CodeIndex);
        Advance([72, 75], [213], signal: true);
        AssertSouthStep(ref beforeTurn);
        Assert.Equal(76, hero.EventProgramState.CodeIndex);
        Advance([76, 78], [213], signal: true, turnHero: true);
        AssertSouthStep(ref beforeTurn);
        Assert.Equal(78, hero.EventProgramState.CodeIndex);
        Assert.Equal(213, c0.EventProgramState.CodeIndex);
        Assert.Equal(248, c1.EventProgramState.CodeIndex);
        Assert.Equal((327d, 138.5d, 16d), Position(c0));
        Assert.Equal((709, 790, 792, 794), (eastStart, eastThreshold, signalAt, arc.Frame));
        Assert.Empty(arc.SkippedOrExceeded);
        LogMotion("B second flag wait");
        output.WriteLine($"C0 east start {eastStart}, threshold {eastThreshold}, T8003 at {signalAt}, B awaits T8002 at {arc.Frame}.");

        void Advance(int[] bPcs, int[] c0Pcs, bool signal = false, bool turnHero = false)
        {
            Assert.True(arc.Frame < arc.Spec.FrameLimit);
            int pass = dialogue.PassCountForTests, traceStart = arc.Trace.Count;
            arc.OneFrame(tick50Hz);
            Assert.Equal(pass + 1, dialogue.PassCountForTests);
            Assert.Equal((0u, 0u, 0u), (state.TickPad.ButtonsHold, state.TickPad.ButtonsJustPressed, state.TickPad.ButtonsReleased));
            Assert.Equal(locked, state.PlayerControlFlags);
            Assert.False(dialogue.IsOpen);
            Assert.Equal(openSerial, dialogue.OpenSerial);
            Assert.Equal((133d, 199d, 16d), Position(hero));
            uint heroDirection = turnHero ? 0x10u : 0x08u;
            Assert.Equal((heroDirection, heroDirection, 0u, 0u, 0, 0), (hero.CurrentDirection, hero.TargetDirection,
                hero.CurrentAnimationId, hero.TargetAnimationId, hero.ForceX, hero.ForceY));
            Assert.Equal((0x10041u, 16 * one, 1), (heroController.Settings.WalkabilityMask, hero.FloorHeight, hero.IsOnGround));
            Assert.True(heroController.IsGrounded);
            Assert.Equal(Vector3.UnitZ, heroController.GroundNormal);
            Assert.Null(hero.XCollisionEntity);
            Assert.Null(hero.PlatformEntity);
            Assert.Null(state.InteractLatchEntity);
            Assert.Equal(records, arc.Entities);
            Assert.Equal(others.Keys, host.Collidables.Where(actor => actor != c0));
            Assert.Contains(c0, host.Collidables);
            foreach (var actor in others)
                Assert.Equal(actor.Value, Bounds(actor.Key));
            Assert.Equal(globals, state.GameFlags);
            Assert.Equal(signal ? 11u : 3u, state.TemporaryFlags[0]);
            Assert.Equal(temporary.Skip(1), state.TemporaryFlags.Skip(1));
            Assert.Equal(inventory, state.NumberOfItems);
            Assert.Equal(mapTable, state.MapIdToInternalMapIndexTable);
            Assert.Equal(portals, host.Portals.Select(portal => portal.Flags));
            Assert.Equal(0, writes);
            Assert.Empty(effects.ActiveSlots);
            Assert.Equal(audio, AudioState());
            Assert.False(state.IsWarpDisabled);
            Assert.False(WarpDirector.Instance.HasPendingArrival);
            Assert.False(WarpDirector.Instance.IsTransitionInProgress);
            Assert.Null(WarpDirector.Instance.PendingWorldPathForTests);
            Assert.True(ScreenFadeDirector.Instance.IsSettled);
            var order = bPcs.Select(pc => (B, 28, pc)).Concat(c0Pcs.Select(pc => (C, 172, pc))).Append((C, 248, 248));
            Assert.Equal(order, arc.Trace.Skip(traceStart).Select(step => (step.Slot, step.ProgramStart, step.Pc)));
            AssertNpcGround();
        }

        void AssertSouthStep(ref (double X, double Y, double Z) before)
        {
            var after = Position(c0);
            Assert.Equal((0u, 0u, 1u, 1u), (c0.CurrentDirection, c0.TargetDirection, c0.CurrentAnimationId, c0.TargetAnimationId));
            Assert.Equal((0, (int)(southSpeed * one)), (c0.TargetForceX, c0.TargetForceY));
            Assert.Equal((c0.ForceX / (double)one, c0.ForceY / (double)one), (after.X - before.X, after.Y - before.Y));
            Assert.InRange(after.X, southOrigin.X, southOrigin.X + eastSpeed * ramp);
            Assert.InRange(after.Y - before.Y, southSpeed / ramp, southSpeed);
            before = after;
        }

        void AssertNpcGround()
        {
            Assert.Equal((16d, 16 * one, 1, 0), (Position(c0).Z, c0.FloorHeight, c0.IsOnGround, c0.ForceAdjusted));
            Assert.Null(c0.PlatformEntity);
            Assert.Null(c0.XCollisionEntity);
            Assert.False(c0.WalkDetourAttempted);
            Assert.False(controller.LastContact.H1Curtailed);
            Assert.False(controller.LastContact.H2Curtailed);
        }

        void AssertSweep((double X0, double Y0, double Z0, double X1, double Y1, double Z1) sweep)
        {
            for (int x = (int)Math.Floor(sweep.X0); x < sweep.X1; x++)
                for (int y = (int)Math.Floor(sweep.Y0); y < sweep.Y1; y++)
                {
                    var point = new Vector3(x, y, 16f + controller.Settings.StepHeight);
                    Assert.True(field.TrySampleGround(point, float.MaxValue, controller.Settings.WalkabilityMask, out var sample) && sample.IsWalkable,
                        $"C0's sweep has no walkable ground at ({x},{y}).");
                    Assert.Equal((16f, Vector3.UnitZ), (sample.GroundHeight, sample.Normal));
                }
            foreach (var (actor, body) in others)
                Assert.False(body.X0 < sweep.X1 && body.X1 > sweep.X0 && body.Y0 < sweep.Y1 && body.Y1 > sweep.Y0
                    && body.Z0 < sweep.Z1 && body.Z1 > sweep.Z0, $"Actor {actor.EntityRefId} intersects C0's sweep.");
            output.WriteLine($"C0 sweep {sweep}.");
        }

        (int, bool, bool, bool) AudioState() =>
            (BgmPlayer.Instance.CurrentMapSoundIndex, BgmPlayer.Instance.IsCurrentVoiceAlive,
                BgmPlayer.Instance.ResetSoundFlag, arc.Proxy.BgmFadeDirector.IsArmed);

        void LogMotion(string phase) =>
            output.WriteLine($"C0 {phase} at {arc.Frame}: {Position(c0)}, box {Bounds(c0)}, "
                + $"axes {c0.ForceX / (double)one}/{c0.ForceY / (double)one}, "
                + $"direction {c0.CurrentDirection:X}/{c0.TargetDirection:X}, animation {c0.CurrentAnimationId}/{c0.TargetAnimationId}.");

        static (double X, double Y, double Z) Position(EntityScriptProxy entity) =>
            (entity.PosX / (double)one, entity.PosY / (double)one, entity.PosZ / (double)one);
    }
}
