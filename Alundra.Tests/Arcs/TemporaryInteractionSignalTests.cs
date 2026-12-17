#nullable enable
using System;
using System.Collections.Generic;
using Alundra.Entities;
using Alundra.Events;
using Alundra.Hero;
using Alundra.Maps;
using Alundra.Session;
using Alundra.Tests.Support;
using CasaEngine.Framework.Scene.Entities;
using Xunit;

namespace Alundra.Tests.Arcs;

public sealed class TemporaryInteractionSignalTests
{
    private const int C = ScriptHelper.ProgramCTick, F = ScriptHelper.ProgramFInteract;
    private const int WaitPc = 1, PausePc = 4, ClearPc = 5, OpenPc = 14, ClosePc = 17, TriggerPc = 24, EndPc = 29;
    private const uint OtherControl = GameState.PlayerControlBits.ForcedWeapon, Lock = GameState.PlayerControlBits.ControlLocked;
    private const uint Neighbor = 1u << 7;

    [Theory]
    [InlineData(373, 0, 129, 0, 0)]
    [InlineData(373, 1, 130, 1, 1)]
    [InlineData(373, 2, 131, 2, 2)]
    [InlineData(374, 0, 129, 0, 0)]
    [InlineData(374, 1, 130, 1, 1)]
    [InlineData(374, 2, 131, 2, 3)]
    [InlineData(374, 3, 132, 3, 4)]
    [InlineData(374, 4, 133, 4, 2)]
    [InlineData(376, 0, 129, 0, 0)]
    [InlineData(376, 1, 130, 1, 1)]
    [InlineData(376, 2, 131, 2, 2)]
    [InlineData(376, 3, 132, 3, 3)]
    public void NativeSignalKeepsTheLegacyConsumerOnTheSameSchedule(int map, int record, int program, int flag, int node)
    {
        var legacy = new Scene(false, map, record, program, flag, node);
        var native = new Scene(true, map, record, program, flag, node);
        Scene[] scenes = [legacy, native];
        OnBoth(s =>
        {
            s.GameState.PlayerControlFlags = OtherControl;
            s.GameState.AddFlag((uint)flag, 1u << flag);
            s.GameState.AddFlag(0x8007, Neighbor);
            s.Runner.SharedProgramStateForTests.Result = 41;
        });
        Step(C);
        Assert.Equal((C, WaitPc), native.Trace[^1]);
        Assert.False(native.Requested);

        OnBoth(s =>
        {
            s.Actor.BlockedByEntity = new Entity();
            s.OfferInteraction();
        });
        Step(C);
        Assert.Empty(native.Trace);
        Assert.Equal(1, native.Runner.ScriptRunCount);
        Assert.Equal((1, 2, 3, 4, 5), native.PlayerForces);
        Assert.False(native.Requested);

        OnBoth(s =>
        {
            s.Actor.BlockedByEntity = null;
            s.OfferInteraction();
            s.Runner.SharedProgramStateForTests.Parameters[1] = 42;
        });
        Step(F);
        Assert.Equal((F, TriggerPc), legacy.Trace[0]);
        Assert.Equal(WaitPc, native.Actor.EventProgramState.CodeIndex);
        Assert.True(native.Requested);
        Assert.Equal(Neighbor | (1u << flag), native.GameState.GetFlag(0x8007));
        Assert.Equal(1u << flag, native.GameState.GetFlag((uint)flag));
        Assert.Null(native.ActiveCollisionEntity);
        Assert.Equal(OtherControl, native.GameState.PlayerControlFlags);
        Assert.Equal((0, 0, 0, 0, 5), native.PlayerForces);
        Assert.Equal(91, native.Actor.ForceX);
        Assert.Equal(0, native.Runner.SharedProgramStateForTests.Parameters[1]);
        Assert.Equal(41, native.Runner.SharedProgramStateForTests.Result);

        Step(C);
        Assert.Equal(new[] { (C, WaitPc), (C, PausePc) }, native.Trace);
        Assert.True(native.Requested);
        Assert.Equal(ClearPc, native.Actor.EventProgramState.CodeIndex);
        Assert.Equal(OtherControl, native.GameState.PlayerControlFlags);

        OnBoth(s =>
        {
            s.Dialogue.IsOpen = true;
            s.OfferInteraction();
        });
        Step(F);
        Assert.Equal(ClearPc, native.Actor.EventProgramState.CodeIndex);
        Step(C);
        Assert.Equal((C, ClearPc), native.Trace[0]);
        Assert.Equal((C, OpenPc), native.Trace[^1]);
        Assert.False(native.Requested);
        Assert.Equal(OtherControl | Lock, native.GameState.PlayerControlFlags);
        Assert.Equal(0u, native.Player.TargetAnimationId);
        Assert.Empty(native.Opens);

        OnBoth(s => s.Player.TargetAnimationId = 63);
        Step(C);
        Assert.Equal((C, OpenPc), Assert.Single(native.Trace));
        Assert.Equal(63u, native.Player.TargetAnimationId);
        OnBoth(s => s.Dialogue.IsOpen = false);
        Step(C);
        Assert.Equal(new[] { (C, OpenPc), (C, ClosePc) }, native.Trace);
        Assert.Equal(($"M{map}_S{node:000}", 1, false, OtherControl | Lock), Assert.Single(native.Opens));
        Step(C);
        Assert.Equal((C, ClosePc), Assert.Single(native.Trace));
        Assert.Equal(OtherControl | Lock, native.GameState.PlayerControlFlags);
        OnBoth(s => s.Dialogue.IsOpen = false);
        Step(C);
        Assert.Equal((C, WaitPc), native.Trace[^1]);
        Assert.Equal(OtherControl, native.GameState.PlayerControlFlags);
        Assert.False(native.Requested);
        Assert.Equal(Neighbor, native.GameState.GetFlag(0x8007));
        Assert.Equal(1u << flag, native.GameState.GetFlag((uint)flag));

        void OnBoth(Action<Scene> action)
        {
            foreach (var scene in scenes)
            {
                action(scene);
            }
        }

        void Step(int slot)
        {
            OnBoth(s =>
            {
                s.Step();
                Assert.Equal(slot, s.Actor.MapEventProgramId);
            });
            Assert.Equal(legacy.Observe(), native.Observe());
            Assert.Equal(legacy.Opens, native.Opens);
            if (slot == F)
            {
                Assert.Empty(native.Trace);
                Assert.Equal(new[] { (F, TriggerPc), (F, 27), (F, 28) }, legacy.Trace);
            }
            else
            {
                Assert.Equal(legacy.Trace, native.Trace);
            }
        }
    }

    [Theory]
    [InlineData(373, 0, 130, F)]
    [InlineData(374, 5, 133, F)]
    [InlineData(374, 4, 5, F)]
    [InlineData(376, 3, 133, F)]
    [InlineData(377, 0, 129, F)]
    [InlineData(168, 2, 131, F)]
    [InlineData(389, 12, 140, F)]
    [InlineData(299, 3, 132, F)]
    [InlineData(374, 4, 133, ScriptHelper.ProgramALoad)]
    [InlineData(374, 4, 133, ScriptHelper.ProgramBMap)]
    [InlineData(374, 4, 133, ScriptHelper.ProgramDTouch)]
    [InlineData(374, 4, 133, ScriptHelper.ProgramEDeactivate)]
    public void NewSelectorDoesNotCaptureOtherMapsRecordsSlotsOrBytes(int map, int record, int program, int slot)
    {
        var scene = new Scene(true, map, record, program, 0, 0);
        scene.Actor.ProgramIndexes[slot] = program;
        scene.Runner.RunScript(scene.Actor, slot);
        Assert.Equal((slot, slot == F ? TriggerPc : EndPc), scene.Trace[0]);
    }

    private sealed class Scene : IScriptHost
    {
        private readonly uint _temporaryFlag;

        public Scene(bool native, int map, int record, int program, int flag, int node)
        {
            _temporaryFlag = 0x8000u | (uint)flag;
            Actor = new EntityScriptProxy { ScriptHost = this, Status = EntityStatus.Normal, EntityRefId = record, ForceX = 91 };
            Actor.ProgramIndexes[C] = Actor.ProgramIndexes[F] = program;
            var world = new SpeakerRig.Context { PlayerEntity = Player };
            world.Spawned.AddRange([Player, Actor]);
            int count = (program & 0x7f) + 1;
            var ends = new int[count];
            var triggers = new int[count];
            Array.Fill(ends, EndPc);
            Array.Fill(triggers, TriggerPc);
            string localNode = $"M{map}_S{node:000}";
            Runner = new EventProgramRunner(new EventProgramDocument
            {
                MapIndex = map,
                EventCodesATable = ends,
                EventCodesBTable = ends,
                EventCodesCTable = new int[count],
                EventCodesDTable = ends,
                EventCodesETable = ends,
                EventCodesFTable = triggers,
                // Synthetic bodies with extra no-ops and distinct offsets.
                Codes =
                [
                    0x01, 0x36, flag, 0x80, 0x00, 0x06, flag, 0x80, 0x10, 0x27, 0x59, 0x81, 0, 0x01,
                    0x0D, 0x80 | node, 1, 0x39, 0x11, 0x02, 238, 255, 0xFF, 0xFF,
                    0x05, flag, 0x80, 0x01, 0xFF, 0xFF,
                ],
            }, GameState, world)
            {
                TemporaryInteractionSignalsEnabled = native,
                MapDialogueAsset = DialogueTestAssets.SinglePage("Fixture", "Synthetic", localNode),
            };
            Runner.TraceSink = step => Trace.Add((step.ProgramSlot, step.CodeIndex));
            Dialogue = new FakeDialogueDirector
            {
                OnOpen = (asset, title, mode) =>
                {
                    Assert.Same(Runner.MapDialogueAsset, asset);
                    Opens.Add((title, mode, Requested, GameState.PlayerControlFlags));
                    Dialogue.IsOpen = true;
                },
            };
            world.DialogueDirector = Dialogue;
        }

        public EventProgramRunner Runner { get; }
        IEventProgramRunner IScriptHost.Runner => Runner;
        public GameState GameState { get; } = new();
        public EntityScriptProxy Actor { get; }
        public EntityScriptProxy Player { get; } = new() { IsPlayer = true, PosY = 0x100000, TargetAnimationId = 42 };
        public FakeDialogueDirector Dialogue { get; }
        public List<(string? Node, int Mode, bool Requested, uint Control)> Opens { get; } = new();
        public List<(int Slot, int Pc)> Trace { get; } = new();
        public EntityScriptProxy? ActiveCollisionEntity { get; set; }
        public HeroController? PlayerController => null;
        public IReadOnlyList<EntityScriptProxy> Collidables => Array.Empty<EntityScriptProxy>();
        public bool Requested => (GameState.GetFlag(_temporaryFlag) & (1u << (int)(_temporaryFlag & 31))) != 0;
        public (int, int, int, int, int) PlayerForces => (Player.ForceStepY, Player.ForceStepX, Player.ForceY, Player.ForceX, Player.ForceZ);

        public (uint TemporaryFlags, uint PersistentFlags, uint Control, int COffset, int Calls, uint Direction, uint PlayerAnimation) Observe() =>
            (GameState.GetFlag(_temporaryFlag), GameState.GetFlag(_temporaryFlag & 31u),
                GameState.PlayerControlFlags, Actor.EventProgramState.CodeIndex, Runner.ScriptRunCount,
                Actor.TargetDirection, Player.TargetAnimationId);

        public void OfferInteraction()
        {
            Player.ForceStepY = 1;
            Player.ForceStepX = 2;
            Player.ForceY = 3;
            Player.ForceX = 4;
            Player.ForceZ = 5;
            ActiveCollisionEntity = Actor;
        }

        public void Step()
        {
            Trace.Clear();
            Actor.TickPrograms();
        }

        public int LogicTicksThisFrame(float elapsedTime) => 1;
        public void DestroyEntity(EntityScriptProxy entity, int effectId) => throw new NotSupportedException();
    }
}
