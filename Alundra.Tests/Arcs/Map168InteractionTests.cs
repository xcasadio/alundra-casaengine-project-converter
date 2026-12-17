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
using CasaEngine.Framework.AI.Navigation;
using CasaEngine.Framework.Dialogue.Assets;
using CasaEngine.Framework.Scene.Entities;
using Xunit;

namespace Alundra.Tests.Arcs;

public sealed class Map168InteractionTests
{
    private const int Map = 168, Record = 2, Local = 131;
    private const int C = ScriptHelper.ProgramCTick, F = ScriptHelper.ProgramFInteract;
    private const uint Latch = 0x8002, LatchMask = 1u << 2, NeighborMask = 1u << 3;
    private const uint Locked = GameState.PlayerControlBits.ControlLocked, Box = GameState.PlayerControlBits.MessageBox;
    private const uint OtherControl = GameState.PlayerControlBits.ForcedWeapon;
    private const int WaitPc = 1, LockPc = 4, AnimationPc = 5, FacePc = 8, DialoguePc = 10;
    private const int ClearPc = 13, UnlockPc = 16, JumpPc = 17, InteractPc = 24, EndPc = 32;
    private const string LocalNode = "M168_S002";

    [Fact]
    public void NativeInteractionMatchesLegacyTicksAndRetriesOnlyTheBusyDialogue()
    {
        var legacy = new Scene(false);
        var native = new Scene(true);
        Scene[] pair = [legacy, native];
        foreach (var scene in pair)
        {
            scene.GameState.AddFlag(2, LatchMask); // The same index in the persistent bank is not the latch.
            scene.GameState.AddFlag(0x8003, NeighborMask);
            scene.GameState.PlayerControlFlags = OtherControl;
            scene.Runner.SharedProgramStateForTests.Result = 41;
        }

        Step();
        Assert.Equal(new[] { (C, 0), (C, WaitPc) }, legacy.Trace);
        Assert.False(native.Requested);
        Step();
        Assert.Equal((C, WaitPc), Assert.Single(legacy.Trace));
        foreach (var scene in pair)
        {
            scene.Dialogue.IsOpen = true;
            scene.RequestInteraction();
            scene.Runner.SharedProgramStateForTests.Parameters[1] = 42;
        }

        Step(F);
        Assert.True(native.Requested);
        Assert.Equal((F, InteractPc), legacy.Trace[0]);
        Assert.Equal(WaitPc, legacy.Actor.EventProgramState.CodeIndex);
        foreach (var scene in pair)
        {
            Assert.Null(scene.ActiveCollisionEntity);
            Assert.Equal((0, 0, 0, 0, 5), scene.PlayerForces);
            Assert.Equal(91, scene.Actor.ForceX);
            Assert.Equal(0, scene.Runner.SharedProgramStateForTests.Parameters[1]);
            Assert.Equal(41, scene.Runner.SharedProgramStateForTests.Result);
            scene.Actor.TargetAnimationId = 99;
            scene.Actor.TargetDirection = 24;
        }

        Step();
        Assert.Equal(new[] { (C, WaitPc), (C, LockPc), (C, AnimationPc), (C, FacePc), (C, 9), (C, DialoguePc) }, legacy.Trace);
        var facing = ScriptHelper.GetDirectionToTarget(native.PlayerEntity.PosX, native.PlayerEntity.PosY);
        Assert.Equal(73u, native.Actor.TargetAnimationId);
        Assert.Equal(facing, native.Actor.TargetDirection);
        Assert.Equal(0u, native.PlayerEntity.TargetAnimationId);
        Assert.Equal(OtherControl | Locked, native.GameState.PlayerControlFlags);
        Assert.Equal((1, 0), (native.SpeakerCalls, native.OpenCalls));
        Assert.True(native.Requested);

        foreach (var scene in pair)
        {
            scene.PlayerEntity.PosY = -scene.PlayerEntity.PosY;
            scene.PlayerEntity.TargetAnimationId = 63;
            scene.RequestInteraction();
        }

        Step(F);
        Assert.Equal(DialoguePc, legacy.Actor.EventProgramState.CodeIndex);
        Assert.Equal((1, 0), (native.SpeakerCalls, native.OpenCalls));
        foreach (var scene in pair)
        {
            scene.Actor.TargetDirection = 24;
        }

        Step();
        Assert.Equal((C, DialoguePc), Assert.Single(legacy.Trace));
        Assert.Equal((2, 0), (native.SpeakerCalls, native.OpenCalls));
        Assert.Equal(facing, native.Actor.TargetDirection);
        Assert.Equal(63u, native.PlayerEntity.TargetAnimationId);

        foreach (var scene in pair)
        {
            scene.Dialogue.IsOpen = false;
        }

        Step();
        Assert.Equal(new[] { (C, DialoguePc), (C, ClearPc), (C, UnlockPc), (C, JumpPc), (C, WaitPc) }, legacy.Trace);
        Assert.Equal((3, 1), (native.SpeakerCalls, native.OpenCalls));
        Assert.Equal((LocalNode, 1, true, OtherControl | Locked), native.LastOpen);
        Assert.True(native.Dialogue.IsOpen);
        Assert.Equal(OtherControl | Box, native.GameState.PlayerControlFlags);
        Assert.False(native.Requested);
        Step();
        Assert.Equal((C, WaitPc), Assert.Single(legacy.Trace));
        Assert.Equal(LatchMask, native.GameState.GetFlag(2) & LatchMask);
        Assert.Equal(NeighborMask, native.GameState.GetFlag(0x8003) & NeighborMask);

        foreach (var scene in pair)
        {
            scene.CloseDialogue();
            scene.RequestInteraction();
        }

        Step(F);
        Step();
        Assert.False(native.Requested);
        Assert.Equal((C, WaitPc), legacy.Trace[0]);
        Assert.Equal((4, 2), (native.SpeakerCalls, native.OpenCalls));
        Assert.Equal(0u, native.PlayerEntity.TargetAnimationId);
        Assert.NotEqual(facing, native.Actor.TargetDirection);

        void Step(int slot = C)
        {
            foreach (var scene in pair)
            {
                scene.Step();
                Assert.Equal(slot, scene.Actor.MapEventProgramId);
            }

            Assert.Equal(legacy.Observe(), native.Observe());
            Assert.Empty(native.Trace);
        }
    }

    internal static void CompareExportedDialogueWithLegacy(string root)
    {
        Assert.Equal<Observation>(Run(native: false), Run(native: true));

        List<Observation> Run(bool native)
        {
            var (document, asset) = DialogueTestAssets.LoadExportedMap(root, Map);
            Assert.True(global::Yarn.Program.Parser.ParseFrom(asset.ProgramBytes).Nodes.ContainsKey(LocalNode));
            Assert.True(asset.TryGetLineText($"line:{LocalNode}_p0", out _));
            var scene = new Scene(native, document: document, mapAsset: asset);
            scene.GameState.PlayerControlFlags = OtherControl;
            int cStart = document.EventCodesCTable[Local & 0x7f], fStart = document.EventCodesFTable[Local & 0x7f];
            var observations = new List<Observation>();

            Step(C, cStart);
            scene.Dialogue.IsOpen = true;
            scene.RequestInteraction();
            Step(F, fStart, fStart + 3);
            Assert.True(scene.Requested);
            Assert.Equal((0, 0, 0, 0, 5), scene.PlayerForces);
            Step(C, cStart, cStart + 3, cStart + 4, cStart + 7, cStart + 8);
            Assert.True(scene.Requested);
            Assert.Equal(OtherControl | Locked, scene.GameState.PlayerControlFlags);
            Assert.Equal(0u, scene.PlayerEntity.TargetAnimationId);
            Assert.Equal(0, scene.OpenCalls);

            scene.PlayerEntity.PosY = -scene.PlayerEntity.PosY;
            scene.PlayerEntity.TargetAnimationId = 63;
            Step(C, cStart + 8);
            Assert.Equal(63u, scene.PlayerEntity.TargetAnimationId);
            Assert.Equal((2, 0), (scene.SpeakerCalls, scene.OpenCalls));
            scene.CloseDialogue();
            Step(C, cStart + 8, cStart + 11, cStart + 14, cStart + 15, cStart);
            Assert.Equal((LocalNode, 1, true, OtherControl | Locked), scene.LastOpen);
            Assert.False(scene.Requested);
            Assert.Equal(OtherControl | Box, scene.GameState.PlayerControlFlags);
            Step(C, cStart);
            scene.CloseDialogue();
            Assert.Equal(OtherControl, scene.GameState.PlayerControlFlags);
            scene.RequestInteraction();
            Step(F, fStart, fStart + 3);
            Step(C, cStart, cStart + 3, cStart + 4, cStart + 7, cStart + 8, cStart + 11, cStart + 14, cStart + 15, cStart);
            Assert.Equal(2, scene.OpenCalls);
            if (native)
            {
                Assert.Null(scene.Actor.EventProgramState.Codes);
            }

            return observations;

            void Step(int slot, params int[] pcs)
            {
                scene.Step();
                Assert.Equal(slot, scene.Actor.MapEventProgramId);
                if (native)
                {
                    Assert.Empty(scene.Trace);
                }
                else
                {
                    Assert.Equal(pcs.Select(pc => (slot, pc)), scene.Trace);
                }

                observations.Add(scene.Observe());
            }
        }
    }

    [Fact]
    public void AnIneligiblePickCannotSetTheLatchAndRevisitDoesNotResumeAPendingDialogue()
    {
        foreach (var enabled in new[] { false, true })
        {
            var scene = new Scene(enabled);
            scene.Step();
            scene.RequestInteraction();
            scene.Actor.BlockedByEntity = new Entity();
            scene.Step();
            Assert.Empty(scene.Trace);
            Assert.False(scene.Requested);
            Assert.Equal((1, 2, 3, 4, 5), scene.PlayerForces);
            Assert.Equal(1, scene.Runner.ScriptRunCount);

            scene.Actor.BlockedByEntity = null;
            scene.RequestInteraction();
            scene.Step();
            Assert.True(scene.Requested);
            Assert.Equal(F, scene.Actor.MapEventProgramId);
            scene.Dialogue.IsOpen = true;
            scene.Step();
            Assert.Equal((1, 0), (scene.SpeakerCalls, scene.OpenCalls));
            Assert.True(scene.Requested);
            scene.GameState.AddFlag(2, LatchMask);
            scene.GameState.InteractLatchEntity = scene.Actor;
            scene.GameState.InstallForMapEntry();
            Assert.False(scene.Requested);
            Assert.Equal(LatchMask, scene.GameState.GetFlag(2) & LatchMask);
            Assert.Null(scene.GameState.InteractLatchEntity);

            var revisit = new Scene(enabled, gameState: scene.GameState);
            revisit.Step();
            Assert.Equal(0, revisit.SpeakerCalls);
            Assert.False(revisit.Requested);
            revisit.RequestInteraction();
            revisit.Step();
            revisit.Step();
            Assert.Equal((1, 1), (revisit.SpeakerCalls, revisit.OpenCalls));
            Assert.False(revisit.Requested);
        }
    }

    [Theory]
    [InlineData(167, Record, F, Local, InteractPc)]
    [InlineData(389, Record, F, Local, InteractPc)]
    [InlineData(Map, 1, F, Local, InteractPc)]
    [InlineData(Map, 3, F, Local, InteractPc)]
    [InlineData(Map, Record, F, 3, InteractPc)]
    [InlineData(Map, Record, F, 132, EndPc)]
    [InlineData(167, Record, C, Local, 0)]
    [InlineData(389, Record, C, Local, 0)]
    [InlineData(Map, 1, C, Local, 0)]
    [InlineData(Map, 3, C, Local, 0)]
    [InlineData(Map, Record, C, 3, 0)]
    [InlineData(Map, Record, C, 132, EndPc)]
    [InlineData(Map, Record, ScriptHelper.ProgramALoad, Local, EndPc)]
    [InlineData(Map, Record, ScriptHelper.ProgramBMap, Local, EndPc)]
    [InlineData(Map, Record, ScriptHelper.ProgramDTouch, Local, EndPc)]
    [InlineData(Map, Record, ScriptHelper.ProgramEDeactivate, Local, EndPc)]
    public void NativeInteractionDoesNotCaptureOtherMapsRecordsSlotsOrBytes(int map, int record, int slot, int program, int pc)
    {
        var scene = new Scene(true, map, record);
        scene.Actor.ProgramIndexes[slot] = program;
        scene.Runner.RunScript(scene.Actor, slot);
        Assert.Equal((slot, pc), scene.Trace[0]);
        Assert.Equal(slot == F && pc == InteractPc, scene.Requested);
    }

    private readonly record struct Observation(bool Requested, int Calls, uint Control, uint Animation, uint Direction,
        uint HeroAnimation, int Speakers, int Opens, (string? Node, int Mode, bool Requested, uint Control) LastOpen);

    private sealed class Scene : IScriptHost, IEntityWorldContext
    {
        public Scene(bool native, int map = Map, int record = Record, GameState? gameState = null,
            EventProgramDocument? document = null, DialogueAsset? mapAsset = null)
        {
            GameState = gameState ?? new GameState();
            const int low = (int)(Latch & 0xFF), high = (int)(Latch >> 8);
            // Synthetic layout with extra no-ops and distinct offsets.
            int[] codes =
            [
                0x01, 0x36, low, high, 0x10, 0x59, 0x81, 0, 0x27, 0x01, 0x0D, 0x82, 1, 0x06, low, high,
                0x11, 0x02, 240, 255, 0xFF, 0xFF, 0xFF, 0xFF,
                0x05, low, high, 0x02, 4, 0, 0xFF, 0xFF, 0xFF,
            ];
            var sentinelTable = new[] { EndPc, EndPc, EndPc, EndPc };
            Runner = new EventProgramRunner(document ?? new EventProgramDocument
            {
                MapIndex = map,
                EventCodesATable = sentinelTable,
                EventCodesBTable = sentinelTable,
                EventCodesCTable = [EndPc, EndPc, EndPc, 0, EndPc],
                EventCodesDTable = sentinelTable,
                EventCodesETable = sentinelTable,
                EventCodesFTable = [EndPc, EndPc, EndPc, InteractPc, EndPc],
                Codes = codes,
            }, GameState, this)
            {
                Map168InteractionEnabled = native,
                ShipSailorsEnabled = native,
                Sailor12Enabled = native,
                MapDialogueAsset = mapAsset ?? DialogueTestAssets.BuildMultiNode("Synthetic", (LocalNode, ["Fixture"])),
            };
            Runner.TraceSink = step => Trace.Add((step.ProgramSlot, step.CodeIndex));
            Actor = new EntityScriptProxy
            {
                ScriptHost = this,
                EntityRefId = record,
                Status = EntityStatus.Normal,
                TargetDirection = 8,
                TargetAnimationId = 73,
                ForceX = 91,
            };
            Actor.ProgramIndexes[C] = Actor.ProgramIndexes[F] = Local;
            Dialogue = new FakeDialogueDirector
            {
                OnOpenSpeaker = speaker =>
                {
                    Assert.Same(Actor, speaker);
                    SpeakerCalls++;
                },
                OnOpen = (asset, node, mode) =>
                {
                    Assert.Same(Runner.MapDialogueAsset, asset);
                    OpenCalls++;
                    LastOpen = (node, mode, Requested, GameState.PlayerControlFlags);
                    Dialogue.IsOpen = true;
                    GameState.PlayerControlFlags |= Box;
                },
            };
        }

        public EventProgramRunner Runner { get; }
        IEventProgramRunner IScriptHost.Runner => Runner;
        public GameState GameState { get; }
        public EntityScriptProxy Actor { get; }
        public EntityScriptProxy PlayerEntity { get; } = new() { IsPlayer = true, PosY = 0x100000, TargetAnimationId = 42 };
        public FakeDialogueDirector Dialogue { get; }
        public int SpeakerCalls { get; private set; }
        public int OpenCalls { get; private set; }
        public (string? Node, int Mode, bool Requested, uint Control) LastOpen { get; private set; }
        IDialogueDirector IEntityWorldContext.DialogueDirector => Dialogue;
        public List<(int Slot, int Pc)> Trace { get; } = new();
        public EntityScriptProxy? ActiveCollisionEntity { get; set; }
        public EntityScriptProxy? EntityFollowedByCamera { get; set; }
        public HeroController? PlayerController => null;
        public NavigationGrid2D? NavigationGrid => null;
        public IReadOnlyList<EntityScriptProxy> SpawnedEntities => [PlayerEntity, Actor];
        public IReadOnlyList<EntityScriptProxy> Collidables => Array.Empty<EntityScriptProxy>();
        public bool Requested => (GameState.GetFlag(Latch) & LatchMask) != 0;
        public (int, int, int, int, int) PlayerForces =>
            (PlayerEntity.ForceStepY, PlayerEntity.ForceStepX, PlayerEntity.ForceY, PlayerEntity.ForceX, PlayerEntity.ForceZ);

        public void RequestInteraction()
        {
            PlayerEntity.ForceStepY = 1;
            PlayerEntity.ForceStepX = 2;
            PlayerEntity.ForceY = 3;
            PlayerEntity.ForceX = 4;
            PlayerEntity.ForceZ = 5;
            ActiveCollisionEntity = Actor;
        }

        public void Step()
        {
            Trace.Clear();
            Actor.TickPrograms();
        }

        public void CloseDialogue()
        {
            Dialogue.IsOpen = false;
            GameState.PlayerControlFlags &= ~Box;
        }

        public Observation Observe() =>
            new(Requested, Runner.ScriptRunCount, GameState.PlayerControlFlags, Actor.TargetAnimationId,
                Actor.TargetDirection, PlayerEntity.TargetAnimationId, SpeakerCalls, OpenCalls, LastOpen);

        public int LogicTicksThisFrame(float elapsedTime) => 1;
        public EntityScriptProxy? SpawnEntityByRecordId(EntityScriptProxy logicEntity, int entityRecordId) => throw new NotSupportedException();
        public void SetForcedCameraLookAt(int x, int y, int z) => throw new NotSupportedException();
        public void DestroyEntity(EntityScriptProxy entity) => throw new NotSupportedException();
        public void DestroyEntity(EntityScriptProxy entity, int effectId) => throw new NotSupportedException();
    }
}
