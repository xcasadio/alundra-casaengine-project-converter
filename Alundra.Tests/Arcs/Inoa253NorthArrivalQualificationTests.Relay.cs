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
using CasaEngine.Framework.Dialogue.Runtime;
using CasaEngine.Framework.Scene.Entities.Components;
using Microsoft.Xna.Framework;
using Xunit;

namespace Alundra.Tests.Arcs;

public sealed partial class Inoa253NorthArrivalQualificationTests
{
    private void CloseSecondMessageAndStopAtC0Wait(ArcRun arc, EventProgramDocument document, DialogueLine page)
    {
        const int one = 1 << 16, B = ScriptHelper.ProgramBMap, C = ScriptHelper.ProgramCTick;
        const int slideTicks = 18, stepTicks = 4;
        const float tick50Hz = 0.02f;
        const uint locked = GameState.PlayerControlBits.ControlLocked, message = locked | GameState.PlayerControlBits.MessageBox;
        Assert.Equal(new[]
        {
            0x39, 0x37, 30, 0x09, 0, 0x1A, 1, 0x1E, 64, 0,
            0x09, 8, 0x1E, 72, 0, 0x05, 1, 0x80, 0x2E, 2, 0x00,
        }, document.Codes[281..302]);
        Assert.Equal(new[]
        {
            0x36, 1, 0x80, 0x00, 0x37, 30, 0x09, 0x18, 0x1A, 1, 0x1F, 120, 0, 0x00, 0x05, 3, 0x80,
        }, document.Codes[194..211]);

        var state = ArcRun.State;
        var hero = arc.Hero;
        var host = (IScriptHost)arc.Proxy;
        var dialogue = DialogueDirector.Instance;
        var box = dialogue.Box;
        var effects = Assert.IsType<EffectStage>(arc.Proxy.EffectStage).Reservoir;
        var field = Assert.IsType<CellsCollisionField>(arc.RealWorld?.CollisionField);
        var ground = Assert.IsType<CharacterControllerComponent>(hero.Controller);
        var speaker = Assert.IsType<EntityScriptProxy>(arc.EntityByRecord(2));
        var mover = Assert.IsType<CharacterControllerComponent>(speaker.Controller);
        var initialBox = Bounds(speaker);
        var origin = Position(speaker);
        var globals = state.GameFlags.ToArray();
        var locals = state.TemporaryFlags.ToArray();
        var inventory = state.NumberOfItems.ToArray();
        var maps = state.MapIdToInternalMapIndexTable.ToArray();
        var portals = host.Portals.Select(portal => portal.Flags).ToArray();
        var audio = AudioState();
        var records = arc.Entities.Where(actor => actor != speaker).ToArray();
        var stationary = host.Collidables.Where(actor => actor != speaker).ToDictionary(actor => actor, Bounds);
        int writes = 0;
        Assert.IsType<CellStore>(arc.Proxy.CellMutator).CellsMutated += indices => writes += indices.Count();
        int serial = dialogue.OpenSerial, baselineGlyphs = box.GlyphCount;
        bool relayed = false;
        var walk = Assert.IsAssignableFrom<IReadOnlyDictionary<int, AnimSetEntry>>(speaker.AnimSetsByAnim)[1];
        Assert.Equal((0x40u, 3f, 128, 1), (mover.Settings.WalkabilityMask, mover.Settings.StepHeight, walk.Speed, walk.Acceleration));
        var southSpeed = AnimationTables.OffsetYList[0] * walk.Speed / (double)one;
        var westSpeed = -AnimationTables.OffsetXList[8] * walk.Speed / (double)one;
        int ramp = 1 << (walk.Acceleration & 0xF);
        double southLength = document.Codes[289], westLength = document.Codes[294];
        Assert.True(southSpeed > 0 && westSpeed > 0);
        Assert.Equal((0, 0), (AnimationTables.OffsetXList[0], AnimationTables.OffsetYList[8]));
        int southBudget = (int)Math.Ceiling(southLength / southSpeed) + ramp + 2;
        int westBudget = (int)Math.Ceiling(westLength / westSpeed) + ramp + 2;
        output.WriteLine($"C2 origin {origin}, box {initialBox}, mask {mover.Settings.WalkabilityMask:X}, step {mover.Settings.StepHeight}; "
            + $"south {southSpeed}, west {westSpeed}, ramp {ramp}, budgets {southBudget}/{westBudget}.");

        Assert.Equal(275, arc.Frame);
        Assert.Equal((1, 0, "slide-in", 3, 3), (dialogue.PageCountForTests, dialogue.PageIndexForTests,
            box.Phase, box.TextFlags, box.CloseMode));
        Assert.True(dialogue.IsOpen);
        var tokens = DialogueDirector.Tokenize(page);
        Assert.Equal(55, tokens.Count);
        Assert.Single(tokens, token => token.Kind == DialogueTokenKind.NewLine);
        Assert.Single(tokens, token => token is { Kind: DialogueTokenKind.Voice, Value: 0 });
        Assert.All(tokens, token => Assert.True(token.Kind is DialogueTokenKind.Character or DialogueTokenKind.NewLine or DialogueTokenKind.Voice));
        var glyphSteps = tokens.Where(token => token.Kind != DialogueTokenKind.Voice)
            .Select((token, index) => (token, index)).Where(step => step.token.Kind == DialogueTokenKind.Character)
            .Select(step => step.index).ToArray();
        Assert.Equal(53, glyphSteps.Length);
        int typingBudget = slideTicks + (tokens.Count + 1) * stepTicks;
        int waitBudget = document.Codes[283] + 1;
        Assert.True(arc.Frame + typingBudget + 2 + slideTicks + waitBudget + southBudget + westBudget + 2 <= arc.Spec.FrameLimit);
        int firstGlyph = 0;
        int end = arc.Frame + typingBudget;
        while (arc.Frame < end && !box.IsTypingDone)
        {
            int previous = box.GlyphCount;
            Advance(message, [281]);
            Assert.True(dialogue.IsOpen);
            Assert.Equal(0, dialogue.PageIndexForTests);
            Assert.Equal(initialBox, Bounds(speaker));
            Assert.InRange(box.GlyphCount - previous, 0, 1);
            if (box.GlyphCount > previous)
            {
                if (firstGlyph == 0)
                    firstGlyph = arc.Frame;
                Assert.Equal(firstGlyph + glyphSteps[box.GlyphCount - baselineGlyphs - 1] * stepTicks, arc.Frame);
            }
        }
        Assert.True(box.IsTypingDone && box.IsWaitingForPress);
        Assert.Equal(53, box.GlyphCount - baselineGlyphs);
        Assert.Equal(1, box.LineIndex);
        int typed = arc.Frame;
        Advance(message, [281], press: PadState.Square);
        Assert.Equal("typed", box.Phase);
        int edge = arc.Frame;
        Advance(message, [281], release: PadState.Square);
        Assert.Equal("slide-out", box.Phase);
        int slide = arc.Frame;
        for (int step = 1; step <= slideTicks; step++)
        {
            if (step == slideTicks)
                Advance(locked, [281, 282]);
            else
                Advance(message, [281]);
            Assert.Equal(step == slideTicks ? "closed" : "slide-out", box.Phase);
            Assert.Equal(initialBox, Bounds(speaker));
        }
        int closed = arc.Frame;
        Assert.Equal((294, 510, 511, 512, 530), (firstGlyph, typed, edge, slide, closed));

        for (int step = 1; step < waitBudget; step++)
        {
            Advance(locked, [282]);
            Assert.Equal(initialBox, Bounds(speaker));
        }

        var southSweep = initialBox with { Y1 = initialBox.Y1 + southLength + southSpeed };
        AssertSweep(southSweep);
        Advance(locked, [282, 284, 286, 288]);
        int southStart = arc.Frame;
        LogMotion("south start");
        end = southStart + southBudget - 1;
        var moving = Position(speaker);
        AssertNpcMotion();
        while (arc.Frame < end && moving.Y < origin.Y + southLength)
        {
            var before = moving;
            Advance(locked, [288]);
            moving = Position(speaker);
            AssertNpcMotion();
            Assert.Equal(origin.X, moving.X);
            Assert.Equal((0, (int)(southSpeed * one)), (speaker.TargetForceX, speaker.TargetForceY));
            Assert.Equal(speaker.ForceY / (double)one, moving.Y - before.Y);
            Assert.InRange(moving.Y - before.Y, southSpeed / ramp, southSpeed);
        }
        var turn = moving;
        Assert.Equal((204d, 232.5d, 16d), turn);
        Assert.Equal((0u, 0u, 1u, 1u), (speaker.CurrentDirection, speaker.TargetDirection, speaker.CurrentAnimationId, speaker.TargetAnimationId));
        LogMotion("south threshold");

        var turnBox = Bounds(speaker);
        var westSweep = turnBox with { X0 = turnBox.X0 - westLength - westSpeed, Y1 = turnBox.Y1 + southSpeed * ramp };
        AssertSweep(westSweep);
        Advance(locked, [288, 291, 293]);
        int westStart = arc.Frame;
        LogMotion("west turn");
        end = westStart + westBudget - 1;
        moving = Position(speaker);
        AssertNpcMotion();
        while (arc.Frame < end && moving.X > turn.X - westLength)
        {
            var before = moving;
            Advance(locked, [293]);
            moving = Position(speaker);
            AssertNpcMotion();
            Assert.InRange(moving.Y, turn.Y, turn.Y + southSpeed * ramp);
            Assert.Equal(((int)(-westSpeed * one), 0), (speaker.TargetForceX, speaker.TargetForceY));
            Assert.Equal((speaker.ForceX / (double)one, speaker.ForceY / (double)one), (moving.X - before.X, moving.Y - before.Y));
            Assert.InRange(before.X - moving.X, westSpeed / ramp, westSpeed);
        }
        var relay = moving;
        Assert.Equal((131.25d, 233d, 16d), relay);
        Assert.Equal((8u, 8u, 1u, 1u), (speaker.CurrentDirection, speaker.TargetDirection, speaker.CurrentAnimationId, speaker.TargetAnimationId));
        LogMotion("west threshold");

        relayed = true;
        Advance(locked, [293, 296, 299, 301]);
        int signal = arc.Frame;
        Assert.Equal(3u, state.GetFlag(0x8001));
        Assert.Equal(EntityStatus.FlagToDestroy, speaker.Status);
        Assert.Same(speaker, arc.EntityByRecord(2));
        Assert.DoesNotContain(speaker, host.Collidables);
        Advance(locked, [], c0Pc: [194, 197]);
        Assert.Null(arc.EntityByRecord(2));
        var c0 = Assert.IsType<EntityScriptProxy>(arc.EntityByRecord(0));
        Assert.Equal(198, c0.EventProgramState.CodeIndex);
        Advance(locked, [], c0Pc: [198]);
        Assert.Equal(198, c0.EventProgramState.CodeIndex);
        Assert.Equal((561, 627, 676, 678), (southStart, westStart, signal, arc.Frame));
        Assert.Empty(arc.SkippedOrExceeded);
        output.WriteLine($"Second glyph start {firstGlyph}; typed {typed}; edge {edge}; slide {slide}; closed {closed}. "
            + $"South start {southStart}; west start {westStart} from {turn}; relay {signal} from {relay}; C0 waits at sample {arc.Frame}.");

        void Advance(uint control, int[] c2Pc, int[]? c0Pc = null, uint press = 0, uint release = 0)
        {
            Assert.True(arc.Frame < arc.Spec.FrameLimit);
            int pass = dialogue.PassCountForTests, traceStart = arc.Trace.Count;
            if (press == 0)
                arc.OneFrame(tick50Hz);
            else
                arc.Press(press, tick50Hz);
            Assert.Equal(pass + 1, dialogue.PassCountForTests);
            Assert.Equal((press, press, release), (state.TickPad.ButtonsHold, state.TickPad.ButtonsJustPressed, state.TickPad.ButtonsReleased));
            Assert.Equal(control, state.PlayerControlFlags);
            Assert.Equal(control == message, dialogue.IsOpen);
            Assert.Equal(serial, dialogue.OpenSerial);
            Assert.Equal((133d, 199d, 16d), Position(hero));
            Assert.Equal((8u, 8u, 0u, 0u, 0, 0), (hero.CurrentDirection, hero.TargetDirection,
                hero.CurrentAnimationId, hero.TargetAnimationId, hero.ForceX, hero.ForceY));
            Assert.Equal((0x10041u, 16 * one, 1), (ground.Settings.WalkabilityMask, hero.FloorHeight, hero.IsOnGround));
            Assert.True(ground.IsGrounded);
            Assert.Equal(Vector3.UnitZ, ground.GroundNormal);
            Assert.Null(hero.XCollisionEntity);
            Assert.Null(hero.PlatformEntity);
            Assert.Null(state.InteractLatchEntity);
            Assert.Equal(records, arc.Entities.Where(actor => actor != speaker));
            Assert.Equal(stationary.Keys, host.Collidables.Where(actor => actor != speaker));
            Assert.Equal(!relayed, host.Collidables.Contains(speaker));
            foreach (var actor in stationary)
                Assert.Equal(actor.Value, Bounds(actor.Key));
            Assert.Equal(globals, state.GameFlags);
            Assert.Equal(relayed ? 3u : 1u, state.TemporaryFlags[0]);
            Assert.Equal(locals.Skip(1), state.TemporaryFlags.Skip(1));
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
            Assert.Equal(72, hero.EventProgramState.CodeIndex);
            var order = new[] { (B, 28, 72) }.Concat((c0Pc ?? [194]).Select(pc => (C, 172, pc)))
                .Append((C, 248, 248)).Concat(c2Pc.Select(pc => (C, 264, pc)));
            Assert.Equal(order, arc.Trace.Skip(traceStart).Select(step => (step.Slot, step.ProgramStart, step.Pc)));
        }

        void AssertNpcMotion()
        {
            Assert.Equal((16d, 16 * one, 1, 0), (Position(speaker).Z, speaker.FloorHeight, speaker.IsOnGround, speaker.ForceAdjusted));
            Assert.Null(speaker.XCollisionEntity);
            Assert.Null(speaker.PlatformEntity);
            Assert.False(speaker.WalkDetourAttempted);
            Assert.False(mover.LastContact.H1Curtailed);
            Assert.False(mover.LastContact.H2Curtailed);
        }

        void LogMotion(string phase) =>
            output.WriteLine($"C2 {phase} at {arc.Frame}: {Position(speaker)}, box {Bounds(speaker)}, "
                + $"axes {speaker.ForceX / (double)one}/{speaker.ForceY / (double)one}, "
                + $"direction {speaker.CurrentDirection:X}/{speaker.TargetDirection:X}, animation {speaker.CurrentAnimationId}/{speaker.TargetAnimationId}.");

        void AssertSweep((double X0, double Y0, double Z0, double X1, double Y1, double Z1) sweep)
        {
            for (int x = (int)Math.Floor(sweep.X0); x < sweep.X1; x++)
                for (int y = (int)Math.Floor(sweep.Y0); y < sweep.Y1; y++)
                {
                    var point = new Vector3(x, y, 16f + mover.Settings.StepHeight);
                    Assert.True(field.TrySampleGround(point, float.MaxValue, mover.Settings.WalkabilityMask, out var sample) && sample.IsWalkable);
                    Assert.Equal((16f, Vector3.UnitZ), (sample.GroundHeight, sample.Normal));
                }
            foreach (var (actor, body) in stationary)
                Assert.False(body.X0 < sweep.X1 && body.X1 > sweep.X0 && body.Y0 < sweep.Y1 && body.Y1 > sweep.Y0
                    && body.Z0 < sweep.Z1 && body.Z1 > sweep.Z0, $"Actor {actor.EntityRefId} intersects C2's sweep.");
            output.WriteLine($"C2 sweep {sweep}.");
        }

        (int, bool, bool, bool) AudioState() =>
            (BgmPlayer.Instance.CurrentMapSoundIndex, BgmPlayer.Instance.IsCurrentVoiceAlive,
                BgmPlayer.Instance.ResetSoundFlag, arc.Proxy.BgmFadeDirector.IsArmed);

        static (double X, double Y, double Z) Position(EntityScriptProxy entity) =>
            (entity.PosX / (double)one, entity.PosY / (double)one, entity.PosZ / (double)one);
    }
}
