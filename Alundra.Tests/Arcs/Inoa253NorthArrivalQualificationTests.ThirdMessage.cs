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
    private void ContinueC0SouthToThirdMessage(ArcRun arc, EventProgramDocument document)
    {
        const int one = 1 << 16, B = ScriptHelper.ProgramBMap, C = ScriptHelper.ProgramCTick;
        const int rim = 27 * 16;
        const float tick50Hz = 0.02f;
        const uint locked = GameState.PlayerControlBits.ControlLocked, message = locked | GameState.PlayerControlBits.MessageBox;
        Assert.Equal(new[] { 0x24, 0x1A, 0, 0x37, 30, 0x0D, 0x82, 1, 0x39 }, document.Codes[213..222]);

        var state = ArcRun.State;
        var hero = arc.Hero;
        var c0 = Assert.IsType<EntityScriptProxy>(arc.EntityByRecord(0));
        var c1 = Assert.IsType<EntityScriptProxy>(arc.EntityByRecord(1));
        var host = (IScriptHost)arc.Proxy;
        var controller = Assert.IsType<CharacterControllerComponent>(c0.Controller);
        var heroController = Assert.IsType<CharacterControllerComponent>(hero.Controller);
        var field = Assert.IsType<CellsCollisionField>(arc.RealWorld?.CollisionField);
        var effects = Assert.IsType<EffectStage>(arc.Proxy.EffectStage).Reservoir;
        var dialogue = DialogueDirector.Instance;
        var asset = Assert.IsType<DialogueAsset>(arc.Runner.MapDialogueAsset);
        const string pageId = "line:M253_S002_p0";
        Assert.True(asset.TryGetLineText(pageId, out var rawPage));
        var page = YarnLineTextParser.Parse(rawPage);
        var records = arc.Entities.ToArray();
        var others = host.Collidables.Where(actor => actor != c0).ToDictionary(actor => actor, Bounds);
        var globals = state.GameFlags.ToArray();
        var temporary = state.TemporaryFlags.ToArray();
        var maps = state.MapIdToInternalMapIndexTable.ToArray();
        var inventory = state.NumberOfItems.ToArray();
        var portals = host.Portals.Select(portal => portal.Flags).ToArray();
        var audio = AudioState();
        int serial = dialogue.OpenSerial, writes = 0, glyphs = dialogue.Box.GlyphCount;
        Assert.IsType<CellStore>(arc.Proxy.CellMutator).CellsMutated += indices => writes += indices.Count();
        var origin = Position(c0);
        var box = Bounds(c0);
        var walk = Assert.IsAssignableFrom<IReadOnlyDictionary<int, AnimSetEntry>>(c0.AnimSetsByAnim)[1];
        var speed = AnimationTables.OffsetYList[0] * walk.Speed / (double)one;
        Assert.Equal(0, AnimationTables.OffsetXList[0]);
        Assert.Equal(1d, speed);
        Assert.Equal(794, arc.Frame);
        Assert.Equal((327d, 138.5d, 16d), origin);
        Assert.Equal((317d, 131.5d, 16d, 337d, 145.5d, 48d), box);
        Assert.Equal((0x40u, 3f), (controller.Settings.WalkabilityMask, controller.Settings.StepHeight));
        Assert.Equal((0, one, 0, one), (c0.ForceX, c0.ForceY, c0.TargetForceX, c0.TargetForceY));
        Assert.Equal((0u, 0u, 1u, 1u), (c0.CurrentDirection, c0.TargetDirection, c0.CurrentAnimationId, c0.TargetAnimationId));
        Assert.False(dialogue.IsOpen);
        Assert.Equal(11u, temporary[0]);
        Assert.Equal(0, c0.ForceAdjusted);

        var sweep = box with { Y1 = rim + speed };
        for (int x = (int)box.X0; x < box.X1; x++)
            for (int y = (int)Math.Floor(box.Y0); y < sweep.Y1; y++)
            {
                var point = new Vector3(x, y, 16f + controller.Settings.StepHeight);
                bool open = y < rim;
                Assert.True(field.TrySampleGround(point, float.MaxValue, controller.Settings.WalkabilityMask, out var ground));
                Assert.Equal((16f, Vector3.UnitZ, open), (ground.GroundHeight, ground.Normal, ground.IsWalkable));
                Assert.Equal(open ? 0x00 : 0x41, field.SampleRawWalkability(point));
            }
        foreach (var (actor, body) in others)
            Assert.False(body.X0 < sweep.X1 && body.X1 > sweep.X0 && body.Y0 < sweep.Y1 && body.Y1 > sweep.Y0
                && body.Z0 < sweep.Z1 && body.Z1 > sweep.Z0, $"Actor {actor.EntityRefId} intersects C0's southern sweep.");

        int contactBudget = (int)Math.Ceiling((rim - box.Y1) / speed) + 2;
        int waitBudget = document.Codes[217] + 1;
        Assert.True(arc.Frame + contactBudget + 1 + waitBudget <= arc.Spec.FrameLimit);
        output.WriteLine($"C0 south origin {origin}, box {box}, sweep {sweep}, rim {rim}, mask {controller.Settings.WalkabilityMask:X}, "
            + $"step {controller.Settings.StepHeight}, speed {speed}; budgets {contactBudget}/1/{waitBudget}.");

        int guardSize = -1;
        var sink = arc.Runner.TraceSink;
        arc.Runner.TraceSink = trace =>
        {
            sink?.Invoke(trace);
            if (trace is { ProgramSlot: C, CodeIndex: 213, Opcode: 0x24 })
            {
                Assert.Equal(-1, guardSize);
                guardSize = trace.Size;
            }
        };
        int firstContact = 0, end = arc.Frame + contactBudget;
        double rimRoot = rim - (box.Y1 - origin.Y);
        while (arc.Frame < end && c0.ForceAdjusted == 0)
        {
            var before = Position(c0);
            Advance(locked, [213], expectedGuardSize: 0);
            Assert.Equal(213, c0.EventProgramState.CodeIndex);
            var after = Position(c0);
            var contact = controller.LastContact;
            Assert.Equal((0, one), (c0.ForceX, c0.ForceY));
            Assert.Equal((0f, 0f, (float)speed), (contact.RequestedH1Amount, contact.ActualH1Amount, contact.RequestedH2Amount));
            Assert.Equal(contact.ActualH2Amount, after.Y - before.Y);
            if (contact.H2Curtailed)
            {
                Assert.InRange(before.Y, rimRoot - speed, rimRoot);
                Assert.InRange(after.Y, rimRoot - speed, rimRoot);
                if (firstContact == 0)
                {
                    firstContact = arc.Frame;
                    Assert.Equal((0.5f, 0), (contact.ActualH2Amount, c0.ForceAdjusted));
                }
                else
                {
                    Assert.Equal(firstContact + 1, arc.Frame);
                    Assert.Equal((0f, 1), (contact.ActualH2Amount, c0.ForceAdjusted));
                }
                output.WriteLine($"C0 terrain at {arc.Frame}: {before} -> {after}; H2 {contact.RequestedH2Amount}/{contact.ActualH2Amount}, "
                    + $"ForceAdjusted {c0.ForceAdjusted}, guard returned {guardSize}.");
            }
            else
            {
                Assert.Equal(0, firstContact);
                Assert.Equal(speed, after.Y - before.Y);
                Assert.Equal(0, c0.ForceAdjusted);
            }
        }
        Assert.NotEqual(0, firstContact);
        Assert.Equal(1, c0.ForceAdjusted);
        int forceAt = arc.Frame;
        var pin = Position(c0);
        Advance(locked, [213, 214, 216], expectedGuardSize: 1);
        int resumed = arc.Frame;
        Assert.Equal(216, c0.EventProgramState.CodeIndex);
        Assert.Equal(0u, c0.TargetAnimationId);
        Assert.Equal(pin, Position(c0));
        for (int step = 1; step < waitBudget; step++)
        {
            Advance(locked, [216]);
            Assert.Equal(pin, Position(c0));
        }
        Advance(message, [216, 218, 221]);
        Assert.Equal(pin, Position(c0));
        Assert.Equal((0u, 0u, 0, 0), (c0.CurrentAnimationId, c0.TargetAnimationId, c0.ForceX, c0.ForceY));
        Assert.Equal(221, c0.EventProgramState.CodeIndex);
        Assert.Equal(78, hero.EventProgramState.CodeIndex);
        Assert.Equal(248, c1.EventProgramState.CodeIndex);
        Assert.Equal("slide-in", dialogue.Box.Phase);
        Assert.Equal(DialogueCapturePresenter.ToFont3Text(page), dialogue.CurrentLineForTests?.Text);
        Assert.Empty(dialogue.ChoicesForTests);
        Assert.Equal(0, dialogue.PageIndexForTests);
        Assert.Equal(3, dialogue.PageCountForTests);
        Assert.Equal(glyphs, dialogue.Box.GlyphCount);
        Assert.Equal((327d, 425d, 16d), pin);
        Assert.Equal((1081, 1082, 1083, 1114), (firstContact, forceAt, resumed, arc.Frame));
        Assert.Empty(arc.SkippedOrExceeded);
        output.WriteLine($"C0 first contact {firstContact}, force posted {forceAt}, @213 returned 1 at {resumed}, 0x182 opened at {arc.Frame}; "
            + $"{dialogue.PageCountForTests} pages, C0 {pin}, hero {Position(hero)}.");

        void Advance(uint control, int[] c0Pcs, int expectedGuardSize = -1)
        {
            Assert.True(arc.Frame < arc.Spec.FrameLimit);
            int pass = dialogue.PassCountForTests, traceStart = arc.Trace.Count;
            guardSize = -1;
            arc.OneFrame(tick50Hz);
            Assert.Equal(expectedGuardSize, guardSize);
            Assert.Equal(pass + 1, dialogue.PassCountForTests);
            Assert.Equal((0u, 0u, 0u), (state.TickPad.ButtonsHold, state.TickPad.ButtonsJustPressed, state.TickPad.ButtonsReleased));
            Assert.Equal(control, state.PlayerControlFlags);
            Assert.Equal(control == message, dialogue.IsOpen);
            Assert.Equal(serial + (control == message ? 1 : 0), dialogue.OpenSerial);
            Assert.Equal((133d, 199d, 16d), Position(hero));
            Assert.Equal((0x10u, 0x10u, 0u, 0u, 0, 0), (hero.CurrentDirection, hero.TargetDirection,
                hero.CurrentAnimationId, hero.TargetAnimationId, hero.ForceX, hero.ForceY));
            Assert.True(heroController.IsGrounded);
            Assert.Equal((16 * one, 1, Vector3.UnitZ), (hero.FloorHeight, hero.IsOnGround, heroController.GroundNormal));
            Assert.Null(hero.XCollisionEntity);
            Assert.Null(hero.PlatformEntity);
            Assert.Null(state.InteractLatchEntity);
            Assert.Equal((origin.X, origin.Z), (Position(c0).X, Position(c0).Z));
            Assert.Equal((16 * one, 1), (c0.FloorHeight, c0.IsOnGround));
            Assert.Null(c0.PlatformEntity);
            Assert.Null(c0.XCollisionEntity);
            Assert.False(c0.WalkDetourAttempted);
            var motion = controller.LastContact;
            Assert.False(motion.H1Curtailed);
            Assert.Null(motion.H1Obstacle);
            Assert.Null(motion.H2Obstacle);
            Assert.Equal(records, arc.Entities);
            Assert.Equal(others.Keys, host.Collidables.Where(actor => actor != c0));
            Assert.Contains(c0, host.Collidables);
            foreach (var actor in others)
                Assert.Equal(actor.Value, Bounds(actor.Key));
            Assert.Equal(globals, state.GameFlags);
            Assert.Equal(temporary, state.TemporaryFlags);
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

        (int, bool, bool, bool) AudioState() =>
            (BgmPlayer.Instance.CurrentMapSoundIndex, BgmPlayer.Instance.IsCurrentVoiceAlive,
                BgmPlayer.Instance.ResetSoundFlag, arc.Proxy.BgmFadeDirector.IsArmed);

        static (double X, double Y, double Z) Position(EntityScriptProxy entity) =>
            (entity.PosX / (double)one, entity.PosY / (double)one, entity.PosZ / (double)one);
    }
}
