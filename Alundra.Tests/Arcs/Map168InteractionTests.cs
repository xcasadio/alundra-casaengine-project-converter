#nullable enable
using System;
using System.Collections.Generic;
using Alundra.Dialogues;
using Alundra.Entities;
using Alundra.Events;
using Alundra.Hero;
using Alundra.Maps;
using Alundra.Session;
using Alundra.Tests.Support;
using CasaEngine.Framework.AI.Navigation;
using CasaEngine.Framework.Scene.Entities;
using Xunit;

namespace Alundra.Tests.Arcs;

public sealed class Map168InteractionTests
{
    private const int Map = 168, Record = 2, Local = 131;
    private const int C = ScriptHelper.ProgramCTick, F = ScriptHelper.ProgramFInteract;
    private const uint Latch = 0x8002, LatchMask = 1u << 2, NeighborMask = 1u << 3;
    private const int WaitPc = 2, DialoguePc = 5, ClearPc = 8, JumpPc = 11, InteractPc = 16, EndPc = 24;

    [Fact]
    public void InteractionResumesTheSameLegacyWaitAndRetriesABusyDialogueWithoutAnotherPick()
    {
        var legacy = new Scene(false);
        var native = new Scene(true);
        Scene[] pair = [legacy, native];
        foreach (var scene in pair)
        {
            scene.GameState.AddFlag(2, LatchMask); // The same index in the persistent bank is not the latch.
            scene.GameState.AddFlag(0x8003, NeighborMask);
            scene.Runner.SharedProgramStateForTests.Result = 41;
        }

        Step();
        Assert.Equal(new[] { (C, 0), (C, WaitPc) }, native.Trace);
        Assert.False(native.Requested);
        Step();
        Assert.Equal((C, WaitPc), Assert.Single(native.Trace));
        foreach (var scene in pair)
        {
            scene.Dialogue.IsOpen = true;
            scene.RequestInteraction();
            scene.Runner.SharedProgramStateForTests.Parameters[1] = 42;
        }

        Step(F);
        Assert.True(native.Requested);
        Assert.Equal((F, InteractPc), legacy.Trace[0]);
        Assert.Empty(native.Trace);
        Assert.Equal(WaitPc, native.Actor.EventProgramState.CodeIndex);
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
        Assert.Equal(new[] { (C, WaitPc), (C, DialoguePc) }, native.Trace);
        Assert.Equal(73u, native.Actor.TargetAnimationId);
        Assert.Equal(8u, native.Actor.TargetDirection);
        Assert.True(native.Requested);

        foreach (var scene in pair)
        {
            scene.RequestInteraction();
        }

        Step(F);
        Assert.Equal(DialoguePc, native.Actor.EventProgramState.CodeIndex);
        Step();
        Assert.Equal((C, DialoguePc), Assert.Single(native.Trace));
        Assert.True(native.Requested);

        foreach (var scene in pair)
        {
            scene.Dialogue.IsOpen = false;
        }

        Step();
        Assert.Equal(new[] { (C, DialoguePc), (C, ClearPc), (C, JumpPc), (C, 0), (C, WaitPc) }, native.Trace);
        Assert.False(native.Requested);
        Step();
        Assert.Equal((C, WaitPc), Assert.Single(native.Trace));
        Assert.Equal(LatchMask, native.GameState.GetFlag(2) & LatchMask);
        Assert.Equal(NeighborMask, native.GameState.GetFlag(0x8003) & NeighborMask);

        foreach (var scene in pair)
        {
            scene.RequestInteraction();
        }

        Step(F);
        Step();
        Assert.False(native.Requested);
        Assert.Equal((C, WaitPc), native.Trace[0]);

        void Step(int slot = C)
        {
            foreach (var scene in pair)
            {
                scene.Step();
                Assert.Equal(slot, scene.Actor.MapEventProgramId);
            }

            Assert.Equal(legacy.Observe(), native.Observe());
            if (slot == C)
            {
                Assert.Equal(legacy.Trace, native.Trace);
            }
        }
    }

    [Fact]
    public void AnIneligiblePickCannotSetTheLatchAndMapEntryClearsAnUnconsumedRequest()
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
            scene.GameState.AddFlag(2, LatchMask);
            scene.GameState.InteractLatchEntity = scene.Actor;
            scene.GameState.InstallForMapEntry();
            Assert.False(scene.Requested);
            Assert.Equal(LatchMask, scene.GameState.GetFlag(2) & LatchMask);
            Assert.Null(scene.GameState.InteractLatchEntity);

            var revisit = new Scene(enabled, gameState: scene.GameState);
            revisit.Step();
            Assert.Equal(new[] { (C, 0), (C, WaitPc) }, revisit.Trace);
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
    [InlineData(Map, Record, C, Local, 0)]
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

    private sealed class Scene : IScriptHost, IEntityWorldContext
    {
        public Scene(bool native, int map = Map, int record = Record, GameState? gameState = null)
        {
            GameState = gameState ?? new GameState();
            const int low = (int)(Latch & 0xFF), high = (int)(Latch >> 8);
            // Synthetic loop and interaction, not copies of either source program.
            int[] codes =
            [
                0x1A, 73, 0x36, low, high, 0x0D, 0x87, 0, 0x06, low, high, 0x02, 245, 255, 0xFF, 0xFF,
                0x05, low, high, 0x02, 4, 0, 0xFF, 0xFF, 0xFF,
            ];
            var sentinelTable = new[] { EndPc, EndPc, EndPc, EndPc };
            Runner = new EventProgramRunner(new EventProgramDocument
            {
                MapIndex = map,
                EventCodesATable = sentinelTable,
                EventCodesBTable = sentinelTable,
                EventCodesCTable = [0, 0, 0, 0],
                EventCodesDTable = sentinelTable,
                EventCodesETable = sentinelTable,
                EventCodesFTable = [EndPc, EndPc, EndPc, InteractPc, EndPc],
                Codes = codes,
            }, GameState, this)
            {
                Map168InteractionEnabled = native,
                ShipSailorsEnabled = native,
                Sailor12Enabled = native,
            };
            Runner.TraceSink = step => Trace.Add((step.ProgramSlot, step.CodeIndex));
            Actor = new EntityScriptProxy
            {
                ScriptHost = this,
                EntityRefId = record,
                Status = EntityStatus.Normal,
                TargetDirection = 8,
                ForceX = 91,
            };
            Actor.ProgramIndexes[C] = Actor.ProgramIndexes[F] = Local;
        }

        public EventProgramRunner Runner { get; }
        IEventProgramRunner IScriptHost.Runner => Runner;
        public GameState GameState { get; }
        public EntityScriptProxy Actor { get; }
        public EntityScriptProxy PlayerEntity { get; } = new() { IsPlayer = true };
        public FakeDialogueDirector Dialogue { get; } = new();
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

        public (bool Requested, int COffset, int ScriptCalls, uint Control, uint Animation, uint Direction) Observe() =>
            (Requested, Actor.EventProgramState.CodeIndex, Runner.ScriptRunCount, GameState.PlayerControlFlags,
                Actor.TargetAnimationId, Actor.TargetDirection);

        public int LogicTicksThisFrame(float elapsedTime) => 1;
        public EntityScriptProxy? SpawnEntityByRecordId(EntityScriptProxy logicEntity, int entityRecordId) => throw new NotSupportedException();
        public void SetForcedCameraLookAt(int x, int y, int z) => throw new NotSupportedException();
        public void DestroyEntity(EntityScriptProxy entity) => throw new NotSupportedException();
        public void DestroyEntity(EntityScriptProxy entity, int effectId) => throw new NotSupportedException();
    }
}
