#nullable enable
using System;
using System.Collections.Generic;
using System.Linq;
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
using Alundra.Tests.Support;
using Alundra.Transitions;
using CasaEngine.Framework.Dialogue.Assets;
using CasaEngine.Framework.Dialogue.Yarn;
using CasaEngine.Framework.Scene.Entities.Components;
using Microsoft.Xna.Framework;
using Xunit;

namespace Alundra.Tests.Arcs;

public sealed partial class Inoa253NorthArrivalQualificationTests
{
    private void CloseThirdMessageAndStopAtC0SecondRelay(ArcRun arc, EventProgramDocument document)
    {
        const int one = 1 << 16, B = ScriptHelper.ProgramBMap, C = ScriptHelper.ProgramCTick;
        const int slideTicks = 18, stepTicks = 4, scrollTicks = 8, scrollWaitTicks = 10, northRim = 128;
        const float tick50Hz = 0.02f;
        const uint locked = GameState.PlayerControlBits.ControlLocked, message = locked | GameState.PlayerControlBits.MessageBox;
        Assert.Equal(new[]
        {
            0x39, 0x37, 30, 0x00, 0x09, 0x10, 0x1A, 1, 0x24, 0x09, 0x08, 0x1E, 120, 0,
            0x09, 0, 0x1A, 0, 0x00, 0x05, 2, 0x80, 0x02, 0xBE, 0xFF,
        }, document.Codes[221..246]);
        const int nextWait = 243 + unchecked((short)0xFFBE);
        Assert.Equal(new[] { 0x36, 0x0A, 0x80 }, document.Codes[nextWait..(nextWait + 3)]);
        Assert.Equal(new[] { 0x36, 2, 0x80, 0x05, 0x47, 0, 0x11, 0xFF }, document.Codes[78..86]);

        var state = ArcRun.State;
        var hero = arc.Hero;
        var c0 = Assert.IsType<EntityScriptProxy>(arc.EntityByRecord(0));
        var c1 = Assert.IsType<EntityScriptProxy>(arc.EntityByRecord(1));
        var host = (IScriptHost)arc.Proxy;
        var controller = Assert.IsType<CharacterControllerComponent>(c0.Controller);
        var field = Assert.IsType<CellsCollisionField>(arc.RealWorld?.CollisionField);
        var effects = Assert.IsType<EffectStage>(arc.Proxy.EffectStage).Reservoir;
        var dialogue = DialogueDirector.Instance;
        var box = dialogue.Box;
        var asset = Assert.IsType<DialogueAsset>(arc.Runner.MapDialogueAsset);
        var records = arc.Entities.ToArray();
        var others = host.Collidables.Where(actor => actor != c0).ToDictionary(actor => actor, Bounds);
        var globals = state.GameFlags.ToArray();
        var temporary = state.TemporaryFlags.ToArray();
        var maps = state.MapIdToInternalMapIndexTable.ToArray();
        var inventory = state.NumberOfItems.ToArray();
        var portals = host.Portals.Select(portal => portal.Flags).ToArray();
        var audio = AudioState();
        int serial = dialogue.OpenSerial, writes = 0;
        Assert.IsType<CellStore>(arc.Proxy.CellMutator).CellsMutated += indices => writes += indices.Count();
        var origin = Position(c0);
        var originBox = Bounds(c0);
        Assert.Equal(1114, arc.Frame);
        Assert.Equal((327d, 425d, 16d), origin);
        Assert.Equal((3, 0, "slide-in", 3, 3, 3), (dialogue.PageCountForTests, dialogue.PageIndexForTests,
            box.Phase, box.TextFlags, box.CloseMode, box.ScrollMode));
        Assert.Equal((0x40u, 3f), (controller.Settings.WalkabilityMask, controller.Settings.StepHeight));
        Assert.Equal(11u, temporary[0]);
        var walk = Assert.IsAssignableFrom<IReadOnlyDictionary<int, AnimSetEntry>>(c0.AnimSetsByAnim)[1];
        var northSpeed = -AnimationTables.OffsetYList[0x10] * walk.Speed / (double)one;
        var westSpeed = -AnimationTables.OffsetXList[0x08] * walk.Speed / (double)one;
        var southSpeed = AnimationTables.OffsetYList[0] * walk.Speed / (double)one;
        Assert.Equal((1d, 1.5d, 1d), (northSpeed, westSpeed, southSpeed));
        int ramp = 1 << (walk.Acceleration & 0xF);
        int northBudget = (int)Math.Ceiling((originBox.Y0 - northRim) / northSpeed) + ramp + 3;
        int westDistance = document.Codes[233];
        double minWest = Enumerable.Range(7, 3).Min(direction => -AnimationTables.OffsetXList[direction] * walk.Speed / (double)one);
        int westBudget = (int)Math.Ceiling(westDistance / minWest) + ramp + 2;
        int waitBudget = document.Codes[223] + 1;
        int typingLimit = arc.Spec.FrameLimit - (waitBudget + northBudget + westBudget + 2 + slideTicks + 2);

        int glyphTotal = box.GlyphCount;
        for (int pageIndex = 0; pageIndex < 3; pageIndex++)
        {
            var lineId = $"line:M253_S002_p{pageIndex}";
            Assert.True(asset.TryGetLineText(lineId, out var rawPage));
            var page = YarnLineTextParser.Parse(rawPage);
            Assert.Equal(pageIndex, dialogue.PageIndexForTests);
            Assert.Equal(DialogueCapturePresenter.ToFont3Text(page), dialogue.CurrentLineForTests?.Text);
            Assert.Empty(dialogue.ChoicesForTests);
            var tokens = DialogueDirector.Tokenize(page);
            Assert.All(tokens, token => Assert.True(token.Kind is DialogueTokenKind.Character or DialogueTokenKind.MarkedGlyph
                or DialogueTokenKind.NewLine || token is { Kind: DialogueTokenKind.Voice, Value: 0 }));
            int glyphs = tokens.Count(token => token.Kind is DialogueTokenKind.Character or DialogueTokenKind.MarkedGlyph);
            int breaks = tokens.Count(token => token.Kind == DialogueTokenKind.NewLine);
            Assert.Equal(pageIndex switch { 0 => (59, 1, 1, 0), 1 => (69, 2, 0, 0), _ => (82, 2, 0, 1) },
                (glyphs, breaks, tokens.Count(token => token.Kind == DialogueTokenKind.Voice),
                    tokens.Count(token => token.Kind == DialogueTokenKind.MarkedGlyph)));
            int budget = (pageIndex == 0 ? slideTicks : scrollTicks) + (tokens.Count + 1) * stepTicks
                + (pageIndex == 0 ? 0 : breaks * (scrollWaitTicks + scrollTicks));
            Assert.True(arc.Frame + budget <= typingLimit);
            int end = arc.Frame + budget, firstGlyph = 0, previousGlyphAt = 0, blockedPasses = 0;
            while (arc.Frame < end && !box.IsWaitingForPress)
            {
                int before = box.GlyphCount;
                bool blocked = box.Phase is "scroll-wait" or "scroll" or "slide-in";
                Advance(message, [221]);
                Assert.Equal(origin, Position(c0));
                Assert.Equal(pageIndex, dialogue.PageIndexForTests);
                Assert.InRange(box.GlyphCount - before, 0, 1);
                if (blocked)
                {
                    Assert.Equal(before, box.GlyphCount);
                    blockedPasses++;
                }
                if (box.GlyphCount > before)
                {
                    if (firstGlyph == 0)
                        firstGlyph = arc.Frame;
                    else
                        Assert.True(arc.Frame - previousGlyphAt - blockedPasses >= stepTicks);
                    previousGlyphAt = arc.Frame;
                    blockedPasses = 0;
                }
            }
            glyphTotal += glyphs;
            Assert.Equal(glyphTotal, box.GlyphCount);
            Assert.True(box.IsWaitingForPress);
            Assert.Equal(pageIndex == 2, box.IsTypingDone);
            Assert.Equal(pageIndex == 2 ? "typed" : "wait-A", box.Phase);
            int ready = arc.Frame;
            Advance(message, [221], press: PadState.Square);
            int edge = arc.Frame;
            Assert.Equal(pageIndex, dialogue.PageIndexForTests);
            Assert.Equal(glyphTotal, box.GlyphCount);
            Assert.False(box.IsClosing);
            Advance(message, [221], release: PadState.Square);
            Assert.Equal(glyphTotal, box.GlyphCount);
            Assert.Equal(pageIndex switch
            {
                0 => (1133, 1373, 1374, 1375),
                1 => (1379, 1697, 1698, 1699),
                _ => (1711, 2081, 2082, 2083),
            }, (firstGlyph, ready, edge, arc.Frame));
            output.WriteLine($"0x182 page {pageIndex}: {glyphs} glyphs, budget {budget}, first {firstGlyph}, ready {ready}, Square {edge}, "
                + $"release {arc.Frame}, phase {box.Phase}.");
            if (pageIndex < 2)
            {
                Assert.Equal(pageIndex + 1, dialogue.PageIndexForTests);
                Assert.False(box.IsClosing);
            }
        }
        Assert.Equal("slide-out", box.Phase);
        for (int step = 1; step <= slideTicks; step++)
        {
            bool closed = step == slideTicks;
            Advance(closed ? locked : message, closed ? [221, 222] : [221]);
            Assert.Equal(closed ? "closed" : "slide-out", box.Phase);
            Assert.Equal(origin, Position(c0));
        }
        int closedAt = arc.Frame;

        for (int tick = 1; tick <= waitBudget; tick++)
        {
            Advance(locked, tick == waitBudget ? [222, 224] : [222]);
            Assert.Equal(origin, Position(c0));
        }
        AssertSweep(originBox with { Y0 = northRim - northSpeed }, allowNorthRim: true);
        Advance(locked, [225, 227, 229]);
        int northStart = arc.Frame;
        Assert.Equal(origin, Position(c0));
        int contactAt = 0;
        while (arc.Frame < northStart + northBudget - 1 && c0.ForceAdjusted == 0)
        {
            var before = Position(c0);
            Advance(locked, [229]);
            var motion = controller.LastContact;
            var after = Position(c0);
            Assert.Equal(origin.X, after.X);
            Assert.False(motion.H1Curtailed);
            Assert.Equal((0, (int)(-northSpeed * one)), (c0.TargetForceX, c0.TargetForceY));
            Assert.Equal(motion.ActualH2Amount, after.Y - before.Y);
            if (motion.H2Curtailed)
            {
                Assert.Equal(northRim, Bounds(c0).Y0);
                contactAt = contactAt == 0 ? arc.Frame : contactAt;
                output.WriteLine($"C0 north terrain {arc.Frame}: {before} -> {after}, H2 {motion.RequestedH2Amount}/{motion.ActualH2Amount}, force {c0.ForceAdjusted}.");
            }
            else
            {
                Assert.Equal(0, c0.ForceAdjusted);
                Assert.InRange(before.Y - after.Y, northSpeed / ramp, northSpeed);
            }
        }
        Assert.NotEqual(0, contactAt);
        Assert.Equal(1, c0.ForceAdjusted);
        Assert.Equal(0f, controller.LastContact.ActualH2Amount);
        int pinnedAt = arc.Frame;

        var turn = Position(c0);
        var turnBox = Bounds(c0);
        const int westLaneEnd = northRim + 16;
        double westRootLimit = westLaneEnd - (turnBox.Y1 - turn.Y);
        AssertSweep(turnBox with { X0 = turnBox.X0 - westSpeed, Y0 = turnBox.Y0 - northSpeed }, allowNorthRim: true);
        AssertSweep(turnBox with
        {
            X0 = turnBox.X0 - westDistance - westSpeed * (1 + ramp),
            Y1 = westLaneEnd,
        }, allowNorthRim: false);
        output.WriteLine($"C0 north budget {northBudget}, west budget {westBudget}, west speed {minWest}..{westSpeed}.");
        Advance(locked, [229, 230, 232]);
        int westStart = arc.Frame;
        Assert.Equal((-0.5f, 0f, 1),
            (controller.LastContact.RequestedH2Amount, controller.LastContact.ActualH2Amount, c0.ForceAdjusted));
        AssertWestStep(turn);
        LogMotion("west turn");
        int firstCorrection = 0;
        while (arc.Frame < westStart + westBudget - 1 && Position(c0).X > turn.X - westDistance)
        {
            var before = Position(c0);
            // The residual north force hits the preflighted rim on the turn; @232 then plans on row 8.
            Advance(locked, [232], allowRimDetour: true);
            AssertWestStep(before);
            Assert.False(controller.LastContact.H2Curtailed);
            Assert.Equal(0, c0.ForceAdjusted);
            if (firstCorrection == 0 && Position(c0).Y != before.Y)
            {
                firstCorrection = arc.Frame;
                LogMotion("first west steering correction");
            }
        }
        var threshold = Position(c0);
        Assert.InRange(threshold.X, turn.X - westDistance - westSpeed, turn.X - westDistance);
        Assert.NotEqual(0, firstCorrection);
        Assert.True(threshold.Y + southSpeed <= westRootLimit);
        var oldForces = (X: c0.ForceX, Y: c0.ForceY);
        LogMotion("west threshold");
        Advance(locked, [232, 235, 237, 239]);
        var idle = Position(c0);
        Assert.InRange(idle.Y, turn.Y, westRootLimit);
        Assert.Equal((c0.ForceX / (double)one, c0.ForceY / (double)one), (idle.X - threshold.X, idle.Y - threshold.Y));
        Assert.Equal((oldForces.X / ramp, oldForces.Y + ((int)(southSpeed * one) - oldForces.Y) / ramp), (c0.ForceX, c0.ForceY));
        Assert.Equal((0u, 0u, 0u, 0u), (c0.CurrentDirection, c0.TargetDirection, c0.CurrentAnimationId, c0.TargetAnimationId));
        Assert.False(controller.LastContact.H2Curtailed);
        Assert.False(controller.LastContact.H1Curtailed);
        LogMotion("idle yield");
        Advance(locked, [240, 243, nextWait], signaled: true);
        Assert.Equal(idle, Position(c0));
        Assert.Equal(nextWait, c0.EventProgramState.CodeIndex);
        Assert.Equal(78, hero.EventProgramState.CodeIndex);
        Assert.Equal(248, c1.EventProgramState.CodeIndex);
        Assert.Equal((2101, 2133, 2424, 2425, 2426, 2438, 2508),
            (closedAt, northStart, contactAt, pinnedAt, westStart, firstCorrection, arc.Frame));
        Assert.Empty(arc.SkippedOrExceeded);
        output.WriteLine($"0x182 closed {closedAt}; north start {northStart}, clipped {contactAt}, pinned {pinnedAt}; "
            + $"west start {westStart}; C0 relay and new wait @{nextWait} at {arc.Frame}; B still locked @{hero.EventProgramState.CodeIndex}.");

        void Advance(uint control, int[] c0Pcs, uint press = 0, uint release = 0, bool signaled = false, bool allowRimDetour = false)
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
            Assert.Equal((0x10u, 0x10u, 0u, 0u, 0, 0), (hero.CurrentDirection, hero.TargetDirection,
                hero.CurrentAnimationId, hero.TargetAnimationId, hero.ForceX, hero.ForceY));
            Assert.Equal((16 * one, 1), (hero.FloorHeight, hero.IsOnGround));
            Assert.Null(state.InteractLatchEntity);
            Assert.Equal((16d, 16 * one, 1), (Position(c0).Z, c0.FloorHeight, c0.IsOnGround));
            Assert.Null(c0.PlatformEntity);
            Assert.Null(c0.XCollisionEntity);
            Assert.Equal(allowRimDetour, c0.WalkDetourAttempted);
            if (allowRimDetour)
            {
                var path = c0.WalkDetourPath;
                Assert.NotNull(path);
                Assert.All(path.Points, point => Assert.Equal(8.5f, point.Z));
                Assert.True(path.Points.Zip(path.Points.Skip(1), (a, b) => a.X > b.X).All(west => west));
            }
            Assert.Null(controller.LastContact.H1Obstacle);
            Assert.Null(controller.LastContact.H2Obstacle);
            Assert.Equal(records, arc.Entities);
            Assert.Equal(others.Keys, host.Collidables.Where(actor => actor != c0));
            Assert.Contains(c0, host.Collidables);
            foreach (var actor in others)
                Assert.Equal(actor.Value, Bounds(actor.Key));
            Assert.Equal(globals, state.GameFlags);
            Assert.Equal(signaled ? 15u : 11u, state.TemporaryFlags[0]);
            Assert.Equal(temporary.Skip(1), state.TemporaryFlags.Skip(1));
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
            var order = new[] { (B, 28, 78) }.Concat(c0Pcs.Select(pc => (C, 172, pc))).Append((C, 248, 248));
            Assert.Equal(order, arc.Trace.Skip(traceStart).Select(step => (step.Slot, step.ProgramStart, step.Pc)));
        }

        void AssertWestStep((double X, double Y, double Z) before)
        {
            var after = Position(c0);
            var motion = controller.LastContact;
            Assert.InRange(after.Y, turn.Y, westRootLimit);
            Assert.InRange(c0.CurrentDirection, 7u, 9u);
            Assert.Equal((c0.CurrentDirection, 1u, 1u), (c0.TargetDirection, c0.CurrentAnimationId, c0.TargetAnimationId));
            Assert.InRange(-c0.TargetForceX / (double)one, minWest, westSpeed);
            Assert.False(motion.H1Curtailed);
            Assert.Equal(c0.ForceX / (double)one, after.X - before.X);
            Assert.InRange(before.X - after.X, minWest / ramp, westSpeed);
            if (motion.H2Curtailed)
                Assert.Equal((northRim, 0f), (Bounds(c0).Y0, motion.ActualH2Amount));
            else
                Assert.Equal(c0.ForceY / (double)one, after.Y - before.Y);
        }

        void AssertSweep((double X0, double Y0, double Z0, double X1, double Y1, double Z1) sweep, bool allowNorthRim)
        {
            for (int x = (int)Math.Floor(sweep.X0); x < sweep.X1; x++)
                for (int y = (int)Math.Floor(sweep.Y0); y < sweep.Y1; y++)
                {
                    var point = new Vector3(x, y, 16f + controller.Settings.StepHeight);
                    Assert.True(field.TrySampleGround(point, float.MaxValue, controller.Settings.WalkabilityMask, out var sample));
                    if (allowNorthRim && y < northRim)
                        Assert.True(!sample.IsWalkable || sample.GroundHeight > point.Z, $"No expected rim at ({x},{y}).");
                    else
                        Assert.Equal((true, 16f, Vector3.UnitZ), (sample.IsWalkable, sample.GroundHeight, sample.Normal));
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
                + $"axes {c0.ForceX / (double)one}/{c0.ForceY / (double)one}, H2 {controller.LastContact.RequestedH2Amount}/{controller.LastContact.ActualH2Amount}.");

        static (double X, double Y, double Z) Position(EntityScriptProxy entity) =>
            (entity.PosX / (double)one, entity.PosY / (double)one, entity.PosZ / (double)one);
    }
}
