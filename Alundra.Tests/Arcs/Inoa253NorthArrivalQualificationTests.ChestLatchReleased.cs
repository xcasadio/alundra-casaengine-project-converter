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
using Control = Alundra.Session.GameState.PlayerControlBits;

namespace Alundra.Tests.Arcs;

public sealed partial class Inoa253NorthArrivalQualificationTests
{
    private void TakeChest7AndStopAtLatchRelease(ArcRun arc, EventProgramDocument document, bool expectNative)
    {
        const int one = 1 << 16, B = ScriptHelper.ProgramBMap, C = ScriptHelper.ProgramCTick, F = ScriptHelper.ProgramFInteract;
        const int slideTicks = 18, stepTicks = 4, scrollBound = 18;
        const uint north = 0x10, south = 0, mask = 0x10041;
        Assert.Equal(320, document.EventCodesFTable[131 & 0x7F]);
        Assert.Equal(new[] { 0x0D, 9, 0, 0xFF }, document.Codes[320..324]);
        var state = ArcRun.State;
        var hero = arc.Hero;
        var chest = Assert.IsType<EntityScriptProxy>(arc.EntityByRecord(7));
        var host = (IScriptHost)arc.Proxy;
        var controller = Assert.IsType<CharacterControllerComponent>(hero.Controller);
        var field = Assert.IsType<CellsCollisionField>(arc.RealWorld?.CollisionField);
        var probe = Assert.IsType<MovementObstacleProbe>(arc.RealWorld?.MovementObstacleProbe);
        var effects = Assert.IsType<EffectStage>(arc.Proxy.EffectStage).Reservoir;
        var dialogue = DialogueDirector.Instance;
        var box = dialogue.Box;
        var asset = Assert.IsType<DialogueAsset>(arc.Runner.SharedDialogueAsset);
        const string pageId = "line:Shared_S009_p0";
        Assert.Equal(pageId, Assert.Single(asset.LineTexts.Keys, key => key.StartsWith("line:Shared_S009_p", StringComparison.Ordinal)));
        Assert.True(asset.TryGetLineText(pageId, out var rawPage));
        var page = YarnLineTextParser.Parse(rawPage);
        string pageText = DialogueCapturePresenter.ToFont3Text(page);
        var tokens = DialogueDirector.Tokenize(page);
        Assert.All(tokens, token => Assert.True(token.Kind is DialogueTokenKind.Character or DialogueTokenKind.MarkedGlyph or DialogueTokenKind.NewLine
            || token is { Kind: DialogueTokenKind.Voice, Value: -1 or 0 }));
        int glyphCount = tokens.Count(token => token.Kind is DialogueTokenKind.Character or DialogueTokenKind.MarkedGlyph);
        int breaks = tokens.Count(token => token.Kind == DialogueTokenKind.NewLine);
        Assert.Equal((108, 105, 2), (tokens.Count, glyphCount, breaks));
        int typingBudget = slideTicks + (tokens.Count + 1) * stepTicks + breaks * scrollBound;
        int endBudget = arc.Frame + 1 + 1 + typingBudget + 2 + slideTicks + 1;
        Assert.True(endBudget <= arc.Spec.FrameLimit);
        output.WriteLine($"Shared_S009 preflight: {tokens.Count} tokens, {glyphCount} glyphs, {breaks} breaks; typing budget {typingBudget}, final cap {endBudget}.");

        var records = arc.Entities.ToArray();
        var volumes = host.Collidables.Where(actor => actor != hero).ToDictionary(actor => actor, Bounds);
        var globals = state.GameFlags.ToArray();
        var locals = state.TemporaryFlags.ToArray();
        var maps = state.MapIdToInternalMapIndexTable.ToArray();
        var inventory = state.NumberOfItems.ToArray();
        var portals = host.Portals.Select(portal => portal.Flags).ToArray();
        var audio = AudioState();
        int serial = dialogue.OpenSerial, writes = 0, blocks = hero.EntityBlockCount;
        Assert.IsType<CellStore>(arc.Proxy.CellMutator).CellsMutated += indices => writes += indices.Count();
        var origin = Position(hero);
        var chestBox = Bounds(chest);
        var chestDirection = (chest.CurrentDirection, chest.TargetDirection);
        var chestAnimation = (chest.CurrentAnimationId, chest.TargetAnimationId);
        Assert.Equal((2569, (179.3125d, 136.4375d, 16d)), (arc.Frame, origin));
        Assert.Equal((180d, 120d, 16d), Position(chest));
        Assert.Equal((168d, 113d, 16d, 191d, 128d, 31d), chestBox);
        Assert.Equal((0, -106496, north, north, 1u), (hero.ForceX, hero.ForceY, hero.CurrentDirection, hero.TargetDirection, hero.CurrentAnimationId));
        Assert.NotEqual(0u, chest.Flags & EntityFlags.InteractRequiresButton);
        Assert.Equal(131, chest.ProgramIndexes[F]);
        Assert.Equal((0x80u, 15u), (state.GetFlag(0x0047), state.GetFlag(0x8002)));
        Assert.Null(state.InteractLatchEntity);
        Assert.Null(host.SoundPlayer);
        AssertSupport();
        var before = Bounds(hero);
        double requestY = origin.Y + hero.ForceY / (double)one;
        double flushY = chestBox.Y1 + origin.Y - before.Y0;
        Assert.Equal((134.8125d, 135d), (requestY, flushY));
        var sweep = before with { Y0 = before.Y0 + requestY - origin.Y };
        AssertSweep("only remaining Up", sweep, chest);
        Assert.False(probe.TryFindObstacle(arc.HeroEntity, new Vector3((float)origin.X, (float)flushY, 16f), out _));
        Assert.True(probe.TryFindObstacle(arc.HeroEntity, new Vector3((float)origin.X, (float)requestY, 16f), out var obstacle));
        Assert.Same(chest.OwnerEntity, obstacle);

        arc.HoldDirections(PadState.Up);
        int traceStart = arc.Trace.Count, pass = dialogue.PassCountForTests;
        arc.OneFrame(0.02f);
        arc.ReleaseDirections();
        Assert.Equal(pass + 1, dialogue.PassCountForTests);
        AssertPad(PadState.Up);
        AssertTrace(traceStart, RunTick());
        var contact = Position(hero);
        Assert.Equal((2570, (origin.X, flushY, origin.Z)), (arc.Frame, contact));
        var motion = controller.LastContact;
        Assert.Equal((0f, 0f, -1.625f, -1.4375f, false, true), (motion.RequestedH1Amount, motion.ActualH1Amount,
            motion.RequestedH2Amount, motion.ActualH2Amount, motion.H1Curtailed, motion.H2Curtailed));
        Assert.Null(motion.H1Obstacle);
        Assert.Same(chest.OwnerEntity, motion.H2Obstacle);
        Assert.Same(chest, hero.XCollisionEntity);
        Assert.Null(state.InteractLatchEntity);
        Assert.Equal(blocks + 1, hero.EntityBlockCount);
        Assert.Equal((0u, false, serial, 0), (state.PlayerControlFlags, dialogue.IsOpen, dialogue.OpenSerial, hero.ForceAdjusted));
        Assert.DoesNotContain(arc.Trace, step => step.Slot == F);
        uint towardHero = ScriptHelper.GetDirectionToTarget(hero.PosX - chest.PosX, hero.PosY - chest.PosY);
        Assert.Equal((south, south, south), (chestDirection.CurrentDirection, chestDirection.TargetDirection, towardHero));
        output.WriteLine($"Exclusive chest 7 contact {arc.Frame}: {contact}, H2 -1.625/-1.4375, "
            + $"ForceAdjusted {hero.ForceAdjusted}, chest direction {chestDirection}, toward hero {towardHero:X}.");
        AssertWorld();

        int glyphBaseline = box.GlyphCount;
        var sizes = new List<int>();
        traceStart = arc.Trace.Count;
        int contactAt = arc.Frame;
        arc.Runner.TraceSink += ObserveF;
        Step(PadState.Square);
        arc.Runner.TraceSink -= ObserveF;
        int opened = arc.Frame;
        Assert.Equal(2571, opened);
        AssertPad(PadState.Square, PadState.Square, PadState.Up);
        ArcInstruction[] legacyTake =
        {
            new ArcInstruction(contactAt, F, 320, 320, 0x0D, EventTraceKind.Implemented),
            new ArcInstruction(contactAt, F, 320, 323, 0xFF, EventTraceKind.End),
        };
        var fSteps = arc.Trace.Where(step => step.Slot == F).ToArray();
        if (expectNative)
        {
            Assert.True(fSteps.Length == 0, "Native 253/7 must emit no F instructions; observed "
                + string.Join(", ", fSteps.Select(step => $"@{step.Pc} at trace tick {step.Frame}")) + ".");
            Assert.Empty(sizes);
            AssertTrace(traceStart, RunTick());
        }
        else
        {
            Assert.Equal(legacyTake, fSteps);
            Assert.Equal(new[] { 3, 0 }, sizes);
            AssertTrace(traceStart, [.. RunTick(), (F, 320, 320), (F, 320, 323)]);
        }
        Assert.Equal(F, chest.MapEventProgramId);
        Assert.Null(host.ActiveCollisionEntity);
        Assert.Equal("slide-in", box.Phase);
        Observe(open: true, latched: true, north, contact);
        int frozenAt = arc.Trace.Count;

        int firstGlyph = 0, scrolls = 0, typingEnd = opened + typingBudget;
        string phase = box.Phase;
        while (arc.Frame < typingEnd && !box.IsTypingDone)
        {
            int previous = box.GlyphCount;
            Step();
            AssertPad(0, release: arc.Frame == opened + 1 ? PadState.Square : 0);
            Observe(open: true, latched: true, north, contact);
            Assert.Equal(frozenAt, arc.Trace.Count);
            Assert.Contains(box.Phase, new[] { "slide-in", "typing", "scroll-wait", "scroll", "typed" });
            Assert.Equal(box.IsTypingDone, box.IsWaitingForPress);
            Assert.InRange(box.GlyphCount - previous, 0, 1);
            if (firstGlyph == 0 && box.GlyphCount > glyphBaseline)
                firstGlyph = arc.Frame;
            if (box.Phase != phase)
            {
                if (box.Phase == "scroll")
                    scrolls++;
                output.WriteLine($"Sample {arc.Frame}: {phase} -> {box.Phase}; glyphs {box.GlyphCount - glyphBaseline}.");
                phase = box.Phase;
            }
        }
        Assert.True(box.IsTypingDone && box.IsWaitingForPress, $"Page not ready in {typingBudget} ticks.");
        Assert.Equal(glyphCount, box.GlyphCount - glyphBaseline);
        int ready = arc.Frame;
        Assert.Equal((2590, 3018, 0), (firstGlyph, ready, scrolls));
        Step(PadState.Square);
        AssertPad(PadState.Square, PadState.Square);
        Assert.Equal("typed", box.Phase);
        Observe(open: true, latched: true, north, contact);
        Assert.Equal(frozenAt, arc.Trace.Count);
        int closeEdge = arc.Frame;
        Step();
        AssertPad(0, release: PadState.Square);
        Assert.Equal("slide-out", box.Phase);
        Observe(open: true, latched: true, north, contact);
        Assert.Equal(frozenAt, arc.Trace.Count);
        int slide = arc.Frame;
        for (int tick = 1; tick <= slideTicks; tick++)
        {
            bool stillOpen = tick < slideTicks;
            Step();
            AssertPad(0);
            Assert.Equal(stillOpen ? "slide-out" : "closed", box.Phase);
            Observe(stillOpen, latched: true, north, contact);
            AssertTrace(frozenAt, stillOpen ? [] : RunTick());
        }
        int closed = arc.Frame;
        Assert.Equal((3019, 3020, 3038), (closeEdge, slide, closed));
        Assert.Equal((0u, 0u, 0, 0), (hero.CurrentAnimationId, hero.TargetAnimationId, hero.ForceX, hero.ForceY));

        var walk = Assert.IsAssignableFrom<IReadOnlyDictionary<int, AnimSetEntry>>(hero.AnimSetsByAnim)[1];
        double retreat = (AnimationTables.OffsetYList[south] * walk.Speed >> (walk.Acceleration & 0xF)) / (double)one;
        Assert.Equal((0, 0.8125d), (AnimationTables.OffsetXList[south], retreat));
        var pinned = Bounds(hero);
        Assert.Equal(chestBox.Y1, pinned.Y0);
        AssertSweep("one Down", pinned with { Y1 = pinned.Y1 + retreat }, allowed: null);
        var back = (contact.X, Y: contact.Y + retreat, contact.Z);
        Assert.False(probe.TryFindObstacle(arc.HeroEntity, new Vector3((float)back.X, (float)back.Y, 16f), out _));
        traceStart = arc.Trace.Count;
        Step(PadState.Down);
        AssertPad(PadState.Down, PadState.Down);
        Observe(open: false, latched: false, south, back);
        AssertTrace(traceStart, RunTick());
        motion = controller.LastContact;
        Assert.Equal((0f, 0f, (float)retreat, (float)retreat, false, false), (motion.RequestedH1Amount, motion.ActualH1Amount,
            motion.RequestedH2Amount, motion.ActualH2Amount, motion.H1Curtailed, motion.H2Curtailed));
        Assert.Equal((3039, 1u, 1u, 0, 53248), (arc.Frame, hero.CurrentAnimationId, hero.TargetAnimationId, hero.ForceX, hero.ForceY));
        Assert.Equal(towardHero, ScriptHelper.GetDirectionToTarget(hero.PosX - chest.PosX, hero.PosY - chest.PosY));
        Assert.Equal(expectNative ? [] : legacyTake, arc.Trace.Where(step => step.Slot == F));
        Assert.Empty(arc.SkippedOrExceeded);
        output.WriteLine($"Take {opened}, first glyph {firstGlyph}, ready {ready}, close edge {closeEdge}, slide {slide}, "
            + $"closed {closed}, cleared latch {arc.Frame} at {back}; {scrolls} scrolls, chest direction {chestDirection}, toward hero {towardHero:X}.");
        output.WriteLine($"Latch facing {chest.Index2}, chest animation {chestAnimation}, BGM {audio}; "
            + $"{fSteps.Length} interpreted F instructions at {opened}.");

        void ObserveF(EventTraceRecord record)
        {
            if (record.ProgramSlot != F)
                return;
            Assert.Equal(contactAt, arc.Frame);
            Assert.Equal(F, chest.MapEventProgramId);
            Assert.Same(chest, state.InteractLatchEntity);
            sizes.Add(record.Size);
            if (record.Opcode == 0x0D)
                Assert.Equal(new byte[] { 9, 0 }, record.Parameters);
        }

        void Step(uint pad = 0)
        {
            Assert.True(arc.Frame < endBudget);
            int beforePass = dialogue.PassCountForTests;
            if (pad == 0)
                arc.OneFrame(0.02f);
            else
                arc.Press(pad, 0.02f);
            Assert.Equal(beforePass + 1, dialogue.PassCountForTests);
        }

        void Observe(bool open, bool latched, uint direction, (double X, double Y, double Z) point)
        {
            Assert.Equal((open ? Control.MenuOpen : 0u, open, serial + 1), (state.PlayerControlFlags, dialogue.IsOpen, dialogue.OpenSerial));
            Assert.Equal(0u, state.PlayerControlFlags & Control.MessageBox);
            if (open)
            {
                Assert.Equal((1, 0, 3), (dialogue.PageCountForTests, dialogue.PageIndexForTests, dialogue.CloseMaskForTests));
                Assert.True(pageText == dialogue.CurrentLineForTests?.Text, "Unexpected page for Shared_S009.");
                Assert.Empty(dialogue.ChoicesForTests);
            }
            Assert.Equal(point, Position(hero));
            Assert.Equal((direction, direction), (hero.CurrentDirection, hero.TargetDirection));
            Assert.Same(latched ? chest : null, state.InteractLatchEntity);
            if (latched)
            {
                Assert.Equal((chest.PosX, chest.PosY, chest.PosZ, chest.Index2),
                    (state.InteractLatchEntityX, state.InteractLatchEntityY, state.InteractLatchEntityZ, state.InteractLatchFacing));
                Assert.Equal((contact.X, contact.Y, contact.Z, north), (state.InteractLatchPlayerX / (double)one,
                    state.InteractLatchPlayerY / (double)one, state.InteractLatchPlayerZ / (double)one, state.InteractLatchDirection));
            }
            Assert.Null(hero.XCollisionEntity);
            Assert.Null(controller.LastContact.H1Obstacle);
            Assert.Null(controller.LastContact.H2Obstacle);
            Assert.Equal(blocks + 1, hero.EntityBlockCount);
            AssertWorld();
        }

        void AssertWorld()
        {
            AssertSupport();
            Assert.Equal(chestDirection, (chest.CurrentDirection, chest.TargetDirection));
            Assert.Equal(chestAnimation, (chest.CurrentAnimationId, chest.TargetAnimationId));
            Assert.Equal(records, arc.Entities);
            Assert.Equal(volumes.Keys, host.Collidables.Where(actor => actor != hero));
            foreach (var actor in volumes)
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
        }

        void AssertSupport()
        {
            Assert.Equal((16d, mask, 3f, 16 * one, 1), (Position(hero).Z, controller.Settings.WalkabilityMask,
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
            Assert.Equal(allowed is null ? [] : new[] { allowed }, host.Collidables.Where(actor =>
            {
                var b = Bounds(actor);
                return actor != hero && b.X0 < sweep.X1 && b.X1 > sweep.X0 && b.Y0 < sweep.Y1 && b.Y1 > sweep.Y0
                    && b.Z0 < sweep.Z1 && b.Z1 > sweep.Z0;
            }));
            output.WriteLine($"{segment} sweep {sweep}.");
        }

        void AssertPad(uint hold, uint pressed = 0, uint release = 0) =>
            Assert.Equal((hold, pressed, release), (state.TickPad.ButtonsHold, state.TickPad.ButtonsJustPressed, state.TickPad.ButtonsReleased));

        void AssertTrace(int start, (int Slot, int Program, int Pc)[] expected) =>
            Assert.Equal(expected, arc.Trace.Skip(start).Select(step => (step.Slot, step.ProgramStart, step.Pc)));

        static (int, int, int)[] RunTick() => [(B, 28, 85), (C, 172, 177), (C, 248, 248)];

        (int, bool, bool, bool) AudioState() =>
            (BgmPlayer.Instance.CurrentMapSoundIndex, BgmPlayer.Instance.IsCurrentVoiceAlive,
                BgmPlayer.Instance.ResetSoundFlag, arc.Proxy.BgmFadeDirector.IsArmed);

        static (double X, double Y, double Z) Position(EntityScriptProxy entity) =>
            (entity.PosX / (double)one, entity.PosY / (double)one, entity.PosZ / (double)one);
    }
}
