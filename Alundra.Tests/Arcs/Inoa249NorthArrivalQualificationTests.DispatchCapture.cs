#nullable enable
using System;
using System.Collections.Generic;
using System.Linq;
using System.Reflection;
using System.Security.Cryptography;
using System.Text;
using System.Text.Json;
using Alundra.Audio;
using Alundra.Cells;
using Alundra.Dialogues;
using Alundra.Entities;
using Alundra.Events;
using Alundra.Maps;
using Alundra.Rendering.Effects;
using Alundra.Tests.Support;
using Alundra.Transitions;
using CasaEngine.Framework.Scene.Entities.Components;
using Xunit;

namespace Alundra.Tests.Arcs;

public sealed partial class Inoa249NorthArrivalQualificationTests
{
    private const int ChestSlot = ScriptHelper.ProgramFInteract;
    private const int ChestTakeTick = 3226;
    private const int ChestFRoot = 480;
    private static readonly ArcInstruction[] LegacyChestTake =
    [
        new(ChestTakeTick, ChestSlot, ChestFRoot, ChestFRoot, 0x0D, EventTraceKind.Implemented),
        new(ChestTakeTick, ChestSlot, ChestFRoot, ChestFRoot + 3, 0xFF, EventTraceKind.End),
    ];

    [Fact]
    public void Map249NorthChest6NativeMatchesLegacyThroughTheRetreat()
    {
        var native = new DispatchCapture();
        MeasureArrival(ArrivalStop.ChestLatchRelease, capture: native);
        var legacy = new DispatchCapture();
        MeasureArrival(ArrivalStop.ChestLatchRelease, native: false, capture: legacy);
        var (nativeFrames, nativeTrace) = native.Complete(native: true);
        var (legacyFrames, legacyTrace) = legacy.Complete(native: false);
        for (int sample = 0; sample < nativeFrames.Count; sample++)
        {
            if (nativeFrames[sample].AsSpan().SequenceEqual(legacyFrames[sample]))
                continue;
            using var actual = JsonDocument.Parse(nativeFrames[sample]);
            using var expected = JsonDocument.Parse(legacyFrames[sample]);
            var changed = expected.RootElement.EnumerateObject()
                .Where(field => field.Value.GetRawText() != actual.RootElement.GetProperty(field.Name).GetRawText())
                .Select(field => field.Name);
            Assert.Fail($"Native and legacy state diverged at sample {sample}: {string.Join(", ", changed)}.");
        }
        for (int index = 0; index < nativeTrace.Count; index++)
        {
            var actual = nativeTrace[index];
            var expected = legacyTrace[index];
            if (!actual.Detail.AsSpan().SequenceEqual(expected.Detail))
                Assert.Fail($"Native and legacy trace diverged at instruction {index}: {actual.Step} vs {expected.Step}.");
        }
        output.WriteLine($"{nativeFrames.Count} samples and {nativeTrace.Count} instructions match after removing only the legacy F pair.");
    }

    private static List<MapEvent> MapEvents(ArcRun arc) => Assert.IsType<List<MapEvent>>(typeof(WorldProxy)
        .GetField("_mapEvents", BindingFlags.Instance | BindingFlags.NonPublic)?.GetValue(arc.Proxy));

    private sealed class DispatchCapture
    {
        private readonly List<byte[]> _frames = [];
        private readonly List<(ArcInstruction Step, int Size, string? Operands, byte[] Detail)> _instructions = [];

        public (IReadOnlyList<byte[]> Frames, IReadOnlyList<(ArcInstruction Step, byte[] Detail)> Trace) Complete(bool native)
        {
            const int sharedInstructionCount = 16680;
            Assert.Equal(3696, _frames.Count);
            Assert.Equal(native ? sharedInstructionCount : sharedInstructionCount + LegacyChestTake.Length, _instructions.Count);
            var f = _instructions.Where(entry => entry.Step.Slot == ChestSlot).ToArray();
            if (native)
            {
                Assert.Empty(f);
            }
            else
            {
                Assert.Equal(LegacyChestTake, f.Select(entry => entry.Step));
                Assert.Equal(((3, "0900"), (0, (string?)null)), ((f[0].Size, f[0].Operands), (f[1].Size, f[1].Operands)));
                int first = _instructions.FindIndex(entry => entry.Step == LegacyChestTake[0]);
                Assert.Equal(LegacyChestTake[1], _instructions[first + 1].Step);
                _instructions.RemoveRange(first, LegacyChestTake.Length);
            }
            return (_frames, _instructions.Select(entry => (entry.Step, entry.Detail)).ToArray());
        }

        public void Attach(ArcRun arc)
        {
            var hero = arc.Hero;
            var state = ArcRun.State;
            var host = (IScriptHost)arc.Proxy;
            var controller = Assert.IsType<CharacterControllerComponent>(hero.Controller);
            var mapEvents = MapEvents(arc);
            var dialogue = DialogueDirector.Instance;
            var box = dialogue.Box;
            var warp = WarpDirector.Instance;
            var effects = Assert.IsType<EffectStage>(arc.Proxy.EffectStage).Reservoir;
            var writes = new List<int[]>();
            var stats = state.PlayerStats;
            int opens = dialogue.OpenSerial, passes = dialogue.PassCountForTests;
            Assert.Empty(arc.Trace);
            Assert.IsType<CellStore>(arc.Proxy.CellMutator).CellsMutated += indices => writes.Add(indices.ToArray());
            arc.Runner.TraceSink += record =>
            {
                var step = arc.Trace[^1];
                string? operands = record.Parameters is { } bytes ? Convert.ToHexString(bytes) : null;
                _instructions.Add((step, record.Size, operands, JsonSerializer.SerializeToUtf8Bytes(new
                {
                    Step = step, record.Size, Operands = operands,
                    Logic = hero.LogicEntity?.Slot, Script = Script(record.State)
                })));
            };
            arc.OnFrame += Observe;
            Observe();

            void Observe()
            {
                Assert.Equal(arc.Frame, _frames.Count);
                Assert.Equal(arc.Trace.Count, _instructions.Count);
                Assert.All(arc.Entities.Where(actor => actor.MapEventProgramId == ChestSlot), actor =>
                {
                    Assert.True(arc.Frame > ChestTakeTick, $"Unexpected F actor at sample {arc.Frame}.");
                    Assert.Same(arc.EntityByRecord(6), actor);
                });
                var motion = controller.LastContact;
                var cameraPosition = arc.Proxy._cameraDirector.ResolvedCamera?.LocalPosition;
                _frames.Add(JsonSerializer.SerializeToUtf8Bytes(new
                {
                    arc.Frame, state.TickPad.ButtonsHold, state.TickPad.ButtonsJustPressed, state.TickPad.ButtonsReleased,
                    state.PlayerControlFlags, state.GameFlags, state.TemporaryFlags, state.NumberOfItems, state.MapIdToInternalMapIndexTable,
                    state.NewGameInventoryInitialized,
                    Stats = new { stats.Hp, stats.HpMax, stats.Mp, stats.MpMax, stats.Money, stats.WeaponId, stats.ItemId, stats.Falcon, stats.FalconTemp },
                    Latch = state.InteractLatchEntity?.Slot,
                    state.InteractLatchFacing, state.InteractLatchDirection,
                    state.InteractLatchEntityX, state.InteractLatchEntityY, state.InteractLatchEntityZ,
                    state.InteractLatchPlayerX, state.InteractLatchPlayerY, state.InteractLatchPlayerZ,
                    ActiveCollision = host.ActiveCollisionEntity?.Slot,
                    CameraTarget = arc.Proxy.EntityFollowedByCamera?.Slot,
                    CameraPosition = cameraPosition is { } view ? new { view.X, view.Y, view.Z } : null,
                    dialogue.IsOpen, Opens = dialogue.OpenSerial - opens, Passes = dialogue.PassCountForTests - passes,
                    dialogue.PageCountForTests, dialogue.PageIndexForTests, dialogue.CloseMaskForTests,
                    Speaker = dialogue.PortraitSpeaker?.Slot,
                    Page = dialogue.CurrentLineForTests is { } line ? TextHash(line.Text) : null,
                    Choices = dialogue.ChoicesForTests.Select(TextHash).ToArray(),
                    box.Phase, box.Y, box.TextFlags, box.ScrollMode, box.CloseMode, box.IsWaitingForPress, box.IsTypingDone, box.CursorImage, box.GlyphCount,
                    TextProgress = box.IsActive ? new { box.ScrollPixels, box.LineIndex } : null,
                    Draw = box.Drawn ? new { box.ClipTop, box.ClipHeight, box.RowOffset, Rows = box.Lines.Select(TextHash).ToArray() } : null,
                    Hero = Actor(hero),
                    Actors = arc.Entities.Select(Actor).ToArray(),
                    Collidables = host.Collidables.Select(actor => actor.Slot).ToArray(),
                    MapEvents = mapEvents.Select(entry => new
                    {
                        entry.Id, entry.ProgramBMap, Logic = entry.Entity?.Slot, Script = Script(entry.EventData)
                    }).ToArray(),
                    controller.Settings.WalkabilityMask, controller.Settings.StepHeight, controller.IsGrounded,
                    Normal = new { controller.GroundNormal.X, controller.GroundNormal.Y, controller.GroundNormal.Z },
                    motion.RequestedUpAmount, motion.ActualUpAmount, motion.RequestedH1Amount, motion.ActualH1Amount,
                    motion.RequestedH2Amount, motion.ActualH2Amount, motion.H1Curtailed, motion.H2Curtailed,
                    H1Obstacle = (motion.H1Obstacle?.GameplayProxy as EntityScriptProxy)?.Slot,
                    H2Obstacle = (motion.H2Obstacle?.GameplayProxy as EntityScriptProxy)?.Slot,
                    CellWrites = writes,
                    PortalFlags = host.Portals.Select(portal => portal.Flags).ToArray(),
                    state.IsWarpDisabled, warp.HasPendingArrival, warp.IsTransitionInProgress, warp.PendingArrivalEffectId,
                    warp.PendingWorldPathForTests, FadeSettled = ScreenFadeDirector.Instance.IsSettled,
                    Effects = effects.ActiveSlots.Select(slot => new
                    {
                        slot.Index, slot.Generation, slot.RecordIndex, slot.Mode, slot.TargetEffect, slot.TargetAnimation,
                        slot.CurrentAnimation, slot.CurrentImageSetIndex, slot.X, slot.Y, slot.Z, slot.ForceX, slot.ForceY, slot.ForceZ, slot.Destroying
                    }).ToArray(),
                    BgmPlayer.Instance.CurrentMapSoundIndex, BgmPlayer.Instance.IsCurrentVoiceAlive,
                    BgmPlayer.Instance.ResetSoundFlag, arc.Proxy.BgmFadeDirector.IsArmed, HasSoundPlayer = host.SoundPlayer is not null
                }));
                writes.Clear();
            }
        }

        private static object Actor(EntityScriptProxy entity) => new
        {
            entity.Slot, entity.EntityRefId, entity.Index2, entity.Status, entity.Flags, entity.ProgramIndexes,
            entity.PosX, entity.PosY, entity.PosZ, entity.TileX, entity.TileY, entity.TileZ, entity.FloorHeight, entity.IsOnGround,
            entity.ModX, entity.ModY, entity.ModZ, entity.Width, entity.Height, entity.Depth, entity.Slope_18c,
            entity.CurrentDirection, entity.TargetDirection, entity.CurrentAnimationId, entity.TargetAnimationId, entity.AnimationDirection,
            entity.ForceX, entity.ForceY, entity.ForceZ, entity.TargetForceX, entity.TargetForceY,
            entity.ForceStepX, entity.ForceStepY, entity.ForceAdjusted, entity.FinalForceX, entity.FinalForceY,
            entity.PreviousAdjustedForceX, entity.PreviousAdjustedForceY, entity.EntityBlockCount, entity.SlideCount,
            entity.LastTickDeltaX, entity.LastTickDeltaY, entity.MotionTickCount,
            entity.CombinedVramFlagsAND, entity.CombinedVramFlagsOR,
            Contact = entity.XCollisionEntity?.Slot,
            Platform = (entity.PlatformEntity?.GameplayProxy as EntityScriptProxy)?.Slot,
            Logic = entity.LogicEntity?.Slot, entity.MapEventProgramId,
            Script = Script(entity.EventProgramState)
        };

        private static object Script(EventProgramState script) => new
        {
            script.CodeIndex, script.Sp, script.Result, script.Parameters, script._30, script._34, HasCode = script.Codes is not null
        };

        private static string TextHash(string text) => Convert.ToHexString(SHA256.HashData(Encoding.UTF8.GetBytes(text)));
    }
}
