#nullable enable
using System;
using System.Collections.Generic;
using System.Linq;
using Alundra.Dialogues;
using Alundra.Entities;
using Alundra.Events;
using Alundra.Hero;
using Alundra.Maps;
using Alundra.Session;
using Alundra.Tests.Support;
using Alundra.UI.Shared;
using CasaEngine.Framework.AI.Navigation;
using CasaEngine.Framework.Dialogue.Runtime;
using Xunit;

namespace Alundra.Tests.Arcs;

public sealed class ShipSailorInteractionTests : IDisposable
{
    private const int Map = 389;
    private const int TickStart = 8;
    private const int LoadStart = 16;
    private const int FStart = 1636;
    private const int F = ScriptHelper.ProgramFInteract;
    private const int C = ScriptHelper.ProgramCTick;
    private const uint InitialDirection = 9;
    private const uint AllSailorsSpoken = 870;
    private const uint TickResumed = 0x8200;
    private const int DialogueMarkerBase = 0x8220;

    // Offsets and branches from docs/intro-programs-389.txt; the associated Yarn is entirely synthetic.
    private static readonly int[] Interactions =
    [
        /* 1636 */ 0x27, 0x30, 102, 3, 12, 0, 0x0D, 132, 0, 0x05, 93, 3, 0x00, 0x0D, 138, 0, 0xFF, 0xFF, 0xFF, 0xFF,
        /* 1656 */ 0x05, 12, 128, 0xFF,
        /* 1660 */ 0x27, 0x0D, 133, 0, 0x05, 94, 3, 0xFF,
        /* 1668 */ 0x27, 0x0D, 155, 0, 0x05, 96, 3, 0xFF,
        /* 1676 */ 0x27, 0x0D, 128, 0, 0xFF, 0xFF, 0xFF, 0xFF,
        /* 1684 */ 0x0D, 134, 0, 0x05, 99, 3, 0xFF, 0xFF,
        /* 1692 */ 0x30, 102, 3, 12, 0, 0x0D, 135, 0, 0x05, 100, 3, 0x00, 0x0D, 139, 0, 0xFF,
    ];

    private readonly DialogueDirector _dialogue = DialogueDirector.Instance;

    public void Dispose()
    {
        _dialogue.ResetForTests();
        EtcStringTable.ResetForTests();
    }

    [Theory]
    [InlineData(11, 139, false, 4, 861u, true, EventTraceKind.Break)]
    [InlineData(11, 139, true, 10, 0u, true, EventTraceKind.End)]
    [InlineData(13, 141, false, 5, 862u, true, EventTraceKind.End)]
    [InlineData(14, 142, false, 27, 864u, true, EventTraceKind.End)]
    [InlineData(15, 143, false, 0, 0u, true, EventTraceKind.End)]
    [InlineData(16, 144, false, 6, 867u, false, EventTraceKind.End)]
    [InlineData(17, 145, false, 7, 868u, false, EventTraceKind.Break)]
    [InlineData(17, 145, true, 11, 0u, false, EventTraceKind.End)]
    public void Interaction_MatchesLegacy_ThroughBusyBoxFreshPickAndReturnToTick(
        int record, int program, bool completed, int dialogueSlot, uint wroteFlag, bool facesPlayer, EventTraceKind legacyTerminal)
    {
        Assert.Equal(Exercise(native: false), Exercise(native: true));

        Snapshot[] Exercise(bool native)
        {
            var scene = new Scene(native, record, program);
            _dialogue.ResetForTests();
            _dialogue.AttachToWorld(new DialogueService(), scene.State);
            _dialogue.InstallForMapEntry();
            EtcStringTable.SetEtcDialogueAssetForTests(DialogueTestAssets.BuildEtc((0, "Sailor")));
            scene.DialogueDirector = _dialogue;
            SetFlag(scene.State, AllSailorsSpoken | 0x8000);
            if (completed)
            {
                SetFlag(scene.State, AllSailorsSpoken);
            }

            var expectedFlags = (uint[])scene.State.GameFlags.Clone();
            scene.Runner.RunScript(scene.Sailor, ScriptHelper.ProgramALoad);
            var scratch = Assert.Single(scene.Trace).State;
            scratch.Result = 7;
            scene.Step();
            Assert.Equal(TickStart, scene.Sailor.EventProgramState.Parameters[1]);

            _dialogue.OpenComposed("BUSY", 1);
            var serialBeforeF = _dialogue.OpenSerial;
            var expectedDirection = facesPlayer
                ? ScriptHelper.GetDirectionToTarget(scene.PlayerEntity.PosX - scene.Sailor.PosX, 0)
                : InitialDirection;
            scene.Interact();
            Assert.Equal(expectedDirection, scene.Sailor.TargetDirection);
            Assert.Equal(InventoryPortrait.StateOpening, _dialogue.Portrait.State);
            Assert.Equal(serialBeforeF, _dialogue.OpenSerial);
            Assert.Equal(expectedFlags, scene.State.GameFlags);
            Assert.False(HasFlag(scene.State, (uint)(DialogueMarkerBase + dialogueSlot)));
            Assert.Equal(program == 144 ? LoadStart : 0, scratch.Parameters[1]);
            Assert.Equal(7, scratch.Result);
            Assert.Equal(TickStart, scene.Sailor.EventProgramState.Parameters[1]);
            if (native)
            {
                Assert.Empty(scene.Trace);
            }
            else
            {
                Assert.Equal(0x0D, scene.Trace[^1].Opcode);
                Assert.Equal(0, scene.Trace[^1].Size);
            }

            var busy = Observe();
            _dialogue.NotifyPresenterClosed();
            scene.Step();
            Assert.All(scene.Trace, trace => Assert.Equal(C, trace.ProgramSlot));
            Assert.Equal(InitialDirection, scene.Sailor.TargetDirection);
            Assert.Equal(serialBeforeF, _dialogue.OpenSerial);
            var afterBusy = Observe();

            scene.Interact();
            Assert.Equal(expectedDirection, scene.Sailor.TargetDirection);
            Assert.Equal(serialBeforeF + 1, _dialogue.OpenSerial);
            Assert.Equal(GameState.PlayerControlBits.MenuOpen, scene.State.PlayerControlFlags);
            Assert.False(_dialogue.IsAwaitingChoice);
            var text = Assert.IsType<string>(_dialogue.CurrentLineForTests?.Text);
            Assert.StartsWith($"D{dialogueSlot:D2}", text);
            if (wroteFlag != 0)
            {
                Assert.EndsWith("false", text, StringComparison.OrdinalIgnoreCase); // Yarn sees the pre-open flag.
                expectedFlags[wroteFlag >> 5] |= Mask(wroteFlag);
            }

            Assert.Equal(expectedFlags, scene.State.GameFlags);
            Assert.Equal(0, scratch.Parameters[1]);
            Assert.Equal(7, scratch.Result);
            if (native)
            {
                Assert.Empty(scene.Trace);
            }
            else
            {
                Assert.All(scene.Trace, trace => Assert.Equal(F, trace.ProgramSlot));
                Assert.Equal(legacyTerminal, scene.Trace[^1].Kind);
            }

            var opened = Observe();
            var dialogueMarker = (uint)(DialogueMarkerBase + dialogueSlot);
            for (var i = 0; i < 120 && !HasFlag(scene.State, dialogueMarker); i++)
            {
                _dialogue.Pass(squareHeld: true, squarePressed: true);
            }

            Assert.True(HasFlag(scene.State, dialogueMarker));
            _dialogue.NotifyPresenterClosed();
            scene.Step();
            Assert.All(scene.Trace, trace => Assert.Equal(C, trace.ProgramSlot));
            Assert.True(HasFlag(scene.State, TickResumed));
            Assert.Equal(InitialDirection, scene.Sailor.TargetDirection);
            Assert.Equal(serialBeforeF + 1, _dialogue.OpenSerial); // Neither F Break advances to the alternate.
            return [busy, afterBusy, opened, Observe()];

            Snapshot Observe() => new(scene.Sailor.MapEventProgramId, scene.Sailor.TargetDirection,
                scene.State.PlayerControlFlags, _dialogue.IsOpen, _dialogue.OpenSerial - serialBeforeF,
                _dialogue.CurrentLineForTests?.Text, scratch.Parameters[1], scene.Sailor.EventProgramState.CodeIndex);
        }
    }

    [Theory]
    [InlineData(11, 139, 4, 861u)]
    [InlineData(16, 144, 6, 867u)]
    public void WithoutPresenter_PlaysYarnFlagMarkerAndWritesOnlyTheDocumentedProgressFlag(
        int record, int program, int slot, uint wroteFlag)
    {
        var legacy = new Scene(false, record, program);
        var native = new Scene(true, record, program);
        legacy.Interact();
        native.Interact();
        Assert.NotEmpty(legacy.Trace);
        Assert.Empty(native.Trace);
        Assert.Equal(legacy.State.GameFlags, native.State.GameFlags);
        Assert.Equal(legacy.State.TemporaryFlags, native.State.TemporaryFlags);
        Assert.True(HasFlag(native.State, (uint)(DialogueMarkerBase + slot)));
        Assert.True(HasFlag(native.State, wroteFlag));
        Assert.Equal(0u, native.State.PlayerControlFlags);
    }

    [Theory]
    [InlineData(390, 11, F, 139, 1636)]
    [InlineData(Map, 18, F, 139, 1636)]
    [InlineData(Map, 11, F, 141, 1660)]
    [InlineData(Map, 11, F, 11, 1636)]
    [InlineData(Map, 12, F, 140, 1656)]
    [InlineData(Map, 11, ScriptHelper.ProgramALoad, 139, LoadStart)]
    [InlineData(Map, 11, ScriptHelper.ProgramBMap, 139, TickStart)]
    [InlineData(Map, 11, C, 139, TickStart)]
    [InlineData(Map, 11, ScriptHelper.ProgramDTouch, 139, TickStart)]
    [InlineData(Map, 11, ScriptHelper.ProgramEDeactivate, 139, TickStart)]
    public void OtherEntrypoints_KeepLegacyDispatch(int map, int record, int slot, int program, int legacyStart)
    {
        var scene = new Scene(true, record, program, map);
        scene.Runner.RunScript(scene.Sailor, slot);

        Assert.Equal(legacyStart, scene.Trace[0].CodeIndex);
        Assert.All(scene.Trace, trace => Assert.Equal(slot, trace.ProgramSlot));
        if (program == 140)
        {
            Assert.True(HasFlag(scene.State, 0x800C));
        }
    }

    [Fact]
    public void WithPilotEnabled_F140StillRaisesOnlyItsLatch()
    {
        var scene = new Scene(true, 12, 140, enablePilot: true);
        scene.Interact();
        Assert.Empty(scene.Trace);
        Assert.True(HasFlag(scene.State, 0x800C));
        Assert.All(scene.State.GameFlags, word => Assert.Equal(0u, word));
    }

    private static bool HasFlag(GameState state, uint flag) => (state.GetFlag(flag) & Mask(flag)) != 0;
    private static void SetFlag(GameState state, uint flag) => state.AddFlag(flag, Mask(flag));
    private static uint Mask(uint flag) => 1u << (int)(flag & 31);

    private sealed record Snapshot(int Slot, uint Direction, uint Control, bool Open, int Openings, string? Line, int ScratchMarker, int TickPc);

    private sealed class Scene : IScriptHost, IEntityWorldContext
    {
        private static readonly (int Slot, uint Flag)[] Pages =
            [(0, 0), (4, 861), (5, 862), (6, 867), (7, 868), (10, 0), (11, 0), (27, 864)];

        public Scene(bool native, int record, int program, int map = Map, bool enablePilot = false)
        {
            var codes = new int[FStart + Interactions.Length];
            int[] tick = [0x37, 1, 0x05, 0, 0x82, 0xFF]; // A pending C wait and a distinguishable resumed action.
            int[] load = [0x37, 1, 0xFF]; // Leaves a pending wait marker in the shared A/D/E/F scratch.
            tick.CopyTo(codes, TickStart);
            load.CopyTo(codes, LoadStart);
            Interactions.CopyTo(codes, FStart);
            var document = new EventProgramDocument
            {
                MapIndex = map,
                EventCodesATable = Enumerable.Repeat(LoadStart, 18).ToArray(),
                EventCodesBTable = Enumerable.Repeat(TickStart, 18).ToArray(),
                EventCodesCTable = Enumerable.Repeat(TickStart, 18).ToArray(),
                EventCodesDTable = Enumerable.Repeat(TickStart, 18).ToArray(),
                EventCodesETable = Enumerable.Repeat(TickStart, 18).ToArray(),
                EventCodesFTable = [0, 0, 0, 0, 0, 0, 0, 0, 0, 0, 0, 1636, 1656, 1660, 1668, 1676, 1684, 1692],
                Codes = codes,
            };
            Runner = new EventProgramRunner(document, State, this)
            {
                ShipSailorsEnabled = native,
                Sailor12Enabled = enablePilot,
                MapDialogueAsset = DialogueTestAssets.BuildMultiNode("ShipSailors", Pages.Select(page =>
                    ($"M{map}_S{page.Slot:D3}", new[]
                    {
                        (page.Flag == 0 ? "" : $"<<declare $flag_{page.Flag} = false>>\n")
                            + $"D{page.Slot:D2}" + (page.Flag == 0 ? "" : $" {{$flag_{page.Flag}}}")
                            + $"[flag id={DialogueMarkerBase + page.Slot}/]",
                    })).ToArray()),
            };
            Runner.TraceSink = Trace.Add;
            Sailor = new EntityScriptProxy
            {
                ScriptHost = this,
                EntityRefId = record,
                Status = EntityStatus.Normal,
                TargetDirection = InitialDirection,
                Flags = EntityFlags.HasPortrait,
                DialoguePortrait = new DialoguePortraitRef(Guid.NewGuid(), 48, 56),
            };
            Array.Fill(Sailor.ProgramIndexes, program);
        }

        public EventProgramRunner Runner { get; }
        IEventProgramRunner IScriptHost.Runner => Runner;
        GameState IScriptHost.GameState => State;
        public GameState State { get; } = new();
        public EntityScriptProxy Sailor { get; }
        public EntityScriptProxy PlayerEntity { get; } = new() { IsPlayer = true, PosX = 20 << 16 };
        public HeroController? PlayerController => null;
        public NavigationGrid2D? NavigationGrid => null;
        public IReadOnlyList<EntityScriptProxy> SpawnedEntities => [Sailor];
        public IReadOnlyList<EntityScriptProxy> Collidables => Array.Empty<EntityScriptProxy>();
        public EntityScriptProxy? ActiveCollisionEntity { get; set; }
        public EntityScriptProxy? EntityFollowedByCamera { get; set; }
        public IDialogueDirector? DialogueDirector { get; set; }
        public List<EventTraceRecord> Trace { get; } = new();

        public void Interact()
        {
            var runsBeforeF = Runner.ScriptRunCount;
            PlayerEntity.ForceStepY = 1;
            PlayerEntity.ForceStepX = 2;
            PlayerEntity.ForceY = 3;
            PlayerEntity.ForceX = 4;
            ActiveCollisionEntity = Sailor;
            Step();
            Sailor.RunPickedEvent(Runner);
            Assert.Null(ActiveCollisionEntity);
            Assert.Equal(runsBeforeF + 1, Runner.ScriptRunCount);
            Assert.Equal(F, Sailor.MapEventProgramId);
            Assert.Equal((0, 0, 0, 0), (PlayerEntity.ForceStepY, PlayerEntity.ForceStepX, PlayerEntity.ForceY, PlayerEntity.ForceX));
        }

        public void Step()
        {
            Trace.Clear();
            Sailor.PickEventTrigger();
            Sailor.RunPickedEvent(Runner);
        }

        public int LogicTicksThisFrame(float elapsedTime) => 1;
        public EntityScriptProxy SpawnEntityByRecordId(EntityScriptProxy logicEntity, int entityRecordId) => throw new NotSupportedException();
        public void SetForcedCameraLookAt(int x, int y, int z) => throw new NotSupportedException();
        public void DestroyEntity(EntityScriptProxy entity) => throw new NotSupportedException();
        public void DestroyEntity(EntityScriptProxy entity, int effectId) => throw new NotSupportedException();
    }
}
