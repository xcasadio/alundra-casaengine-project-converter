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
    private void ConfirmControlReturnedAndReadChestCorridor(ArcRun arc, EventProgramDocument document)
    {
        const int one = 1 << 16, B = ScriptHelper.ProgramBMap, C = ScriptHelper.ProgramCTick;
        const uint locked = GameState.PlayerControlBits.ControlLocked, gate = 0x0047, relay = 0x8002;
        const uint gateBit = 1u << (int)(gate & 31);
        Assert.Equal(new[] { 0x30, 0x47, 0, 0x39, 0 }, document.Codes[28..33]);
        Assert.Equal(new[] { 0x36, 2, 0x80, 0x05, 0x47, 0, 0x11, 0xFF }, document.Codes[78..86]);
        Assert.Equal((2508, 78), (arc.Frame, arc.Hero.EventProgramState.CodeIndex));

        var state = ArcRun.State;
        var hero = arc.Hero;
        var c0 = Assert.IsType<EntityScriptProxy>(arc.EntityByRecord(0));
        var c1 = Assert.IsType<EntityScriptProxy>(arc.EntityByRecord(1));
        var host = (IScriptHost)arc.Proxy;
        var controller = Assert.IsType<CharacterControllerComponent>(hero.Controller);
        var field = Assert.IsType<CellsCollisionField>(arc.RealWorld?.CollisionField);
        var dialogue = DialogueDirector.Instance;
        var effects = Assert.IsType<EffectStage>(arc.Proxy.EffectStage).Reservoir;
        var actors = arc.Entities.ToArray();
        var volumes = host.Collidables.ToDictionary(actor => actor, Bounds);
        var globals = state.GameFlags.ToArray();
        var locals = state.TemporaryFlags.ToArray();
        var maps = state.MapIdToInternalMapIndexTable.ToArray();
        var inventory = state.NumberOfItems.ToArray();
        var portals = host.Portals.Select(portal => portal.Flags).ToArray();
        var audio = AudioState();
        int serial = dialogue.OpenSerial, pass = dialogue.PassCountForTests, writes = 0;
        Assert.IsType<CellStore>(arc.Proxy.CellMutator).CellsMutated += indices => writes += indices.Count();
        uint initialGate = state.GetFlag(gate);
        var c0Pose = Position(c0);
        var c1Pose = Position(c1);
        Assert.Equal((205.52197265625d, 135.646484375d, 16d), c0Pose);
        Assert.Equal((133d, 199d, 16d), Position(hero));
        Assert.Equal((locked, 15u, 0u, 177, 248),
            (state.PlayerControlFlags, state.GetFlag(relay), initialGate & gateBit, c0.EventProgramState.CodeIndex, c1.EventProgramState.CodeIndex));
        Assert.False(dialogue.IsOpen);

        var steps = new List<(int Pc, int Size, uint TemporaryWord, uint GlobalWord, uint Control)>();
        var sink = arc.Runner.TraceSink;
        arc.Runner.TraceSink = trace =>
        {
            sink?.Invoke(trace);
            if (trace.ProgramSlot == B)
                steps.Add((trace.CodeIndex, trace.Size, state.GetFlag(relay), state.GetFlag(gate), state.PlayerControlFlags));
        };
        int traceStart = arc.Trace.Count;
        arc.OneFrame(0.02f);
        Assert.Equal(2509, arc.Frame);
        Assert.Equal(new[]
        {
            (78, 3, 15u, initialGate, locked),
            (81, 3, 15u, initialGate | gateBit, locked),
            (84, 1, 15u, initialGate | gateBit, 0u),
            (85, 0, 15u, initialGate | gateBit, 0u),
        }, steps);
        Assert.Equal(new[]
        {
            (B, 28, 78), (B, 28, 81), (B, 28, 84), (B, 28, 85), (C, 172, 177), (C, 248, 248),
        }, arc.Trace.Skip(traceStart).Select(step => (step.Slot, step.ProgramStart, step.Pc)));
        Assert.Equal((0u, 0u, 0u), (state.TickPad.ButtonsHold, state.TickPad.ButtonsJustPressed, state.TickPad.ButtonsReleased));
        Assert.Equal(0u, state.PlayerControlFlags);
        Assert.Equal((133d, 199d, 16d), Position(hero));
        Assert.Equal((0x10u, 0x10u, 0u, 0u, 0, 0), (hero.CurrentDirection, hero.TargetDirection,
            hero.CurrentAnimationId, hero.TargetAnimationId, hero.ForceX, hero.ForceY));
        Assert.Equal((0x10041u, 3f, 16 * one, 1), (controller.Settings.WalkabilityMask, controller.Settings.StepHeight, hero.FloorHeight, hero.IsOnGround));
        Assert.True(controller.IsGrounded);
        Assert.Equal(Vector3.UnitZ, controller.GroundNormal);
        Assert.Equal((0f, 0f), (controller.LastContact.RequestedH1Amount, controller.LastContact.RequestedH2Amount));
        Assert.Null(hero.XCollisionEntity);
        Assert.Null(hero.PlatformEntity);
        Assert.Null(state.InteractLatchEntity);
        Assert.Equal((c0Pose, c1Pose, 177, 248), (Position(c0), Position(c1), c0.EventProgramState.CodeIndex, c1.EventProgramState.CodeIndex));
        Assert.Equal(actors, arc.Entities);
        Assert.Equal(volumes.Keys, host.Collidables);
        foreach (var actor in volumes)
            Assert.Equal(actor.Value, Bounds(actor.Key));
        globals[gate >> 5] |= gateBit;
        Assert.Equal(globals, state.GameFlags);
        Assert.Equal(locals, state.TemporaryFlags);
        Assert.Equal(inventory, state.NumberOfItems);
        Assert.Equal(maps, state.MapIdToInternalMapIndexTable);
        Assert.Equal(portals, host.Portals.Select(portal => portal.Flags));
        Assert.Equal(0, writes);
        Assert.Empty(effects.ActiveSlots);
        Assert.Equal(audio, AudioState());
        Assert.Equal((serial, pass + 1, false), (dialogue.OpenSerial, dialogue.PassCountForTests, dialogue.IsOpen));
        Assert.False(state.IsWarpDisabled);
        Assert.False(WarpDirector.Instance.HasPendingArrival);
        Assert.False(WarpDirector.Instance.IsTransitionInProgress);
        Assert.Null(WarpDirector.Instance.PendingWorldPathForTests);
        Assert.True(ScreenFadeDirector.Instance.IsSettled);
        Assert.Empty(arc.SkippedOrExceeded);
        output.WriteLine($"First free sample {arc.Frame}: {Position(hero)}, C0 {c0Pose}, C1 {c1Pose}, actors "
            + $"{string.Join(",", actors.Where(actor => !actor.IsPlayer).Select(actor => actor.EntityRefId))}, G0047 word {initialGate:X}->{state.GetFlag(gate):X}.");

        // Read-only envelopes for a future approach, not movement instructions to the harness.
        var chest = Assert.IsType<EntityScriptProxy>(arc.EntityByRecord(7));
        Assert.Equal((180d, 120d, 16d), Position(chest));
        Assert.Contains(chest, host.Collidables);
        var chestBox = Bounds(chest);
        Assert.Equal((168d, 113d, 16d, 191d, 128d, 31d), chestBox);
        Assert.Equal(320, document.EventCodesFTable[131 & 0x7F]);
        Assert.Equal(new[] { 0x0D, 9, 0, 0xFF }, document.Codes[320..324]);
        var body = Bounds(hero);
        Assert.Equal((123d, 192d, 16d, 144d, 207d, 48d), body);
        var anims = Assert.IsAssignableFrom<IReadOnlyDictionary<int, AnimSetEntry>>(hero.AnimSetsByAnim);
        var moving = anims[1];
        var idle = anims.GetValueOrDefault(0);
        var east = AnimationTables.OffsetXList[0x18] * moving.Speed / (double)one;
        var north = -AnimationTables.OffsetYList[0x10] * moving.Speed / (double)one;
        Assert.Equal((2.4375d, 1.625d, 1, 0, 1), (east, north, moving.Acceleration & 0xF, idle.Speed, idle.Acceleration & 0xF));
        const double turnMin = 178, turnMax = 181;
        int eastTicks = (int)Math.Ceiling((turnMin - 133 + east / 2) / east);
        Assert.Equal(19, eastTicks);
        var eastAtRelease = 133 + eastTicks * east - east / 2;
        var eastAtRest = eastAtRelease + east / 2;
        Assert.Equal((178.09375d, 179.3125d), (eastAtRelease, eastAtRest));
        Assert.InRange(eastAtRelease, turnMin, turnMax);
        Assert.InRange(eastAtRest, turnMin, turnMax);
        double targetY = chestBox.Y1 + 199 - body.Y0;
        int northTicks = (int)Math.Ceiling((199 - targetY) / north) + 2;
        Assert.Equal((135d, 42), (targetY, northTicks));
        AssertCorridor(body with { X1 = turnMax + body.X1 - 133 }, allowed: null);
        AssertCorridor((168d, chestBox.Y1 - north, body.Z0, 192d, body.Y1, body.Z1), allowed: chest);
        AssertRaisedGround(133, 191);
        AssertRaisedGround(167, 127);
        AssertRaisedGround(192, 152);
        output.WriteLine($"Static corridor only: chest {chestBox}; east {eastTicks} ticks, X {eastAtRelease}, two neutral ticks to X {eastAtRest}; "
            + $"north at X {turnMin}..{turnMax}, up to {northTicks} ticks, south face Y {targetY}.");
        Assert.Equal(2509, arc.Frame);

        void AssertCorridor((double X0, double Y0, double Z0, double X1, double Y1, double Z1) sweep, EntityScriptProxy? allowed)
        {
            for (int x = (int)Math.Floor(sweep.X0); x < sweep.X1; x++)
                for (int y = (int)Math.Floor(sweep.Y0); y < sweep.Y1; y++)
                {
                    var point = new Vector3(x, y, 16f + controller.Settings.StepHeight);
                    Assert.True(field.TrySampleGround(point, float.MaxValue, controller.Settings.WalkabilityMask, out var sample));
                    Assert.Equal((true, 16f, Vector3.UnitZ), (sample.IsWalkable, sample.GroundHeight, sample.Normal));
                    Assert.Equal((0, 0), (field.SampleRawWalkability(point), field.SampleGroundProperty(point)));
                }
            Assert.Equal(allowed is null ? [] : new[] { allowed }, volumes.Where(pair =>
            {
                var b = pair.Value;
                return pair.Key != hero && b.X0 < sweep.X1 && b.X1 > sweep.X0 && b.Y0 < sweep.Y1 && b.Y1 > sweep.Y0
                    && b.Z0 < sweep.Z1 && b.Z1 > sweep.Z0;
            }).Select(pair => pair.Key));
        }

        void AssertRaisedGround(int x, int y)
        {
            var point = new Vector3(x, y, 16f + controller.Settings.StepHeight);
            Assert.True(field.TrySampleGround(point, float.MaxValue, controller.Settings.WalkabilityMask, out var sample));
            Assert.Equal(32f, sample.GroundHeight);
        }

        (int, bool, bool, bool) AudioState() =>
            (BgmPlayer.Instance.CurrentMapSoundIndex, BgmPlayer.Instance.IsCurrentVoiceAlive,
                BgmPlayer.Instance.ResetSoundFlag, arc.Proxy.BgmFadeDirector.IsArmed);

        static (double X, double Y, double Z) Position(EntityScriptProxy entity) =>
            (entity.PosX / (double)one, entity.PosY / (double)one, entity.PosZ / (double)one);
    }
}
