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
using CasaEngine.Framework.Scene.Entities;
using Xunit;

namespace Alundra.Tests.Arcs;

public sealed class TemporaryInteractionSignalTests
{
    private const int B = ScriptHelper.ProgramBMap, C = ScriptHelper.ProgramCTick, F = ScriptHelper.ProgramFInteract;
    private const int WaitPc = 1, PausePc = 4, ClearPc = 5, OpenPc = 14, ClosePc = 17, TriggerPc = 24, EndPc = 29;
    private const int BirthPc = EndPc + 1, NeighborEventProgram = 130;
    private const string NeighborDialogue = "Shared_S000";
    private const uint OtherControl = GameState.PlayerControlBits.ForcedWeapon, Lock = GameState.PlayerControlBits.ControlLocked;
    private const uint Neighbor = 1u << 7;
    private const uint ChurchSceneSignal = 1u << 1;

    [Theory]
    [InlineData(135, 28, 139, 135, 3, 127)]
    [InlineData(162, 4, 131, 130, 3, 2)]
    [InlineData(162, 13, 135, 134, 13, 7)]
    [InlineData(169, 0, 131, 129, 0, 4)]
    [InlineData(170, 3, 131, 132, 0, 0)]
    [InlineData(175, 1, 131, 130, 1, 2)]
    [InlineData(176, 13, 131, 133, 13, 10)]
    [InlineData(183, 3, 135, 132, 8, 0)]
    [InlineData(183, 13, 136, 136, 13, 7)]
    [InlineData(194, 0, 129, 129, 0, 0)]
    [InlineData(194, 2, 131, 131, 2, 1)]
    [InlineData(195, 0, 129, 129, 0, 0)]
    [InlineData(195, 1, 130, 130, 1, 1)]
    [InlineData(195, 2, 131, 131, 2, 2)]
    [InlineData(364, 0, 129, 130, 0, 0)]
    [InlineData(373, 0, 129, 129, 0, 0)]
    [InlineData(373, 1, 130, 130, 1, 1)]
    [InlineData(373, 2, 131, 131, 2, 2)]
    [InlineData(374, 0, 129, 129, 0, 0)]
    [InlineData(374, 1, 130, 130, 1, 1)]
    [InlineData(374, 2, 131, 131, 2, 3)]
    [InlineData(374, 3, 132, 132, 3, 4)]
    [InlineData(374, 4, 133, 133, 4, 2)]
    [InlineData(375, 0, 129, 129, 0, 0)]
    [InlineData(375, 2, 131, 131, 2, 2)]
    [InlineData(375, 3, 132, 132, 3, 3)]
    [InlineData(376, 0, 129, 129, 0, 0)]
    [InlineData(376, 1, 130, 130, 1, 1)]
    [InlineData(376, 2, 131, 131, 2, 2)]
    [InlineData(376, 3, 132, 132, 3, 3)]
    [InlineData(377, 0, 129, 129, 0, 0)]
    [InlineData(377, 1, 131, 131, 2, 2)]
    [InlineData(377, 2, 130, 130, 1, 1)]
    public void NativePairMatchesLegacyThroughCloseAndMapReentry(
        int map, int record, int tickProgram, int interactProgram, int flag, int node)
    {
        bool useProducer = map is 135 or 176;
        var legacy = new Scene(false, map, record, tickProgram, interactProgram, flag, node, useProducer: useProducer);
        var native = new Scene(true, map, record, tickProgram, interactProgram, flag, node, useProducer: useProducer);
        Scene[] scenes = [legacy, native];
        PrepareActor(arm: true);
        OnBoth(s =>
        {
            s.GameState.PlayerControlFlags = OtherControl;
            s.GameState.AddFlag((uint)flag, 1u << flag);
            s.GameState.AddFlag(0x8007, Neighbor);
            s.Runner.SharedProgramStateForTests.Result = 41;
        });
        Step(C);
        Assert.Equal(new[] { (C, 0), (C, WaitPc) }, legacy.Trace);
        Assert.False(native.Requested);

        OnBoth(s =>
        {
            s.Actor.BlockedByEntity = new Entity();
            s.OfferInteraction();
        });
        int callsBeforeBlockedTick = native.Runner.ScriptRunCount;
        Step(C);
        Assert.Empty(legacy.Trace);
        Assert.Equal(callsBeforeBlockedTick, native.Runner.ScriptRunCount);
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
        Assert.Equal(WaitPc, legacy.Actor.EventProgramState.CodeIndex);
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
        Assert.Equal(new[] { (C, WaitPc), (C, PausePc) }, legacy.Trace);
        Assert.True(native.Requested);
        Assert.Equal(ClearPc, legacy.Actor.EventProgramState.CodeIndex);
        Assert.Equal(OtherControl, native.GameState.PlayerControlFlags);
        Assert.Equal(15u, native.Actor.TargetDirection);
        Assert.Equal(42u, native.Player.TargetAnimationId);

        OnBoth(s =>
        {
            if (map is 135 or 162)
            {
                s.RunNeighborEvent();
            }
            else
            {
                s.Dialogue.IsOpen = true;
            }

            s.OfferInteraction();
        });
        Assert.Equal(legacy.Observe(), native.Observe());
        Step(F);
        Assert.Equal(ClearPc, legacy.Actor.EventProgramState.CodeIndex);
        Step(C);
        Assert.Equal((C, ClearPc), legacy.Trace[0]);
        Assert.Equal((C, OpenPc), legacy.Trace[^1]);
        Assert.False(native.Requested);
        Assert.Equal(OtherControl | Lock, native.GameState.PlayerControlFlags);
        Assert.Equal(0u, native.Player.TargetAnimationId);
        Assert.Empty(native.Opens);
        uint facing = ScriptHelper.GetDirectionToTarget(native.Player.PosX - native.Actor.PosX, native.Player.PosY - native.Actor.PosY);
        Assert.NotEqual(15u, facing);
        Assert.Equal((false, OtherControl | Lock, facing, 0u), Assert.Single(native.Attempts));

        OnBoth(s =>
        {
            s.Player.TargetAnimationId = 63;
            s.Player.PosY = -s.Player.PosY;
        });
        Step(C);
        Assert.Equal((C, OpenPc), Assert.Single(legacy.Trace));
        Assert.Equal((false, OtherControl | Lock, facing, 63u), native.Attempts[1]);
        Assert.Equal(63u, native.Player.TargetAnimationId);
        OnBoth(s => s.Dialogue.IsOpen = false);
        Step(C);
        Assert.Equal(new[] { (C, OpenPc), (C, ClosePc) }, legacy.Trace);
        Assert.Equal(($"M{map}_S{node:000}", 1, false, OtherControl | Lock), Assert.Single(native.Opens));
        Step(C);
        Assert.Equal((C, ClosePc), Assert.Single(legacy.Trace));
        Assert.Equal(3, native.Attempts.Count);
        Assert.Equal(OtherControl | Lock, native.GameState.PlayerControlFlags);
        OnBoth(s => s.Dialogue.IsOpen = false);
        Step(C);
        Assert.Equal((C, WaitPc), legacy.Trace[^1]);
        Assert.Equal(OtherControl, native.GameState.PlayerControlFlags);
        Assert.False(native.Requested);
        Assert.Equal(Neighbor | (map == 135 ? ChurchSceneSignal : 0), native.GameState.GetFlag(0x8007));
        Assert.Equal(1u << flag, native.GameState.GetFlag((uint)flag));

        OnBoth(s => s.OfferInteraction());
        Step(F);
        Step(C);
        Assert.Equal((C, PausePc), legacy.Trace[^1]);
        Assert.True(native.Requested);
        Assert.Equal(OtherControl, native.GameState.PlayerControlFlags);

        OnBoth(s => s.GameState.InstallForMapEntry());
        legacy = new Scene(false, map, record, tickProgram, interactProgram, flag, node, legacy.GameState, useProducer);
        native = new Scene(true, map, record, tickProgram, interactProgram, flag, node, native.GameState, useProducer);
        scenes = [legacy, native];
        PrepareActor(arm: false);
        Step(C);
        Assert.Equal(new[] { (C, 0), (C, WaitPc) }, legacy.Trace);
        Assert.False(native.Requested);
        Assert.Equal(0u, native.GameState.GetFlag(0x8007));
        Assert.Equal(1u << flag, native.GameState.GetFlag((uint)flag));
        Assert.Equal(OtherControl, native.GameState.PlayerControlFlags);
        Assert.Empty(native.Attempts);

        OnBoth(s => s.OfferInteraction());
        Step(F);
        Step(C);
        Assert.True(native.Requested);
        Assert.Empty(native.Attempts);
        Step(C);
        Assert.Equal(($"M{map}_S{node:000}", 1, false, OtherControl | Lock), Assert.Single(native.Opens));
        OnBoth(s => s.Dialogue.IsOpen = false);
        Step(C);
        Assert.Equal((C, WaitPc), legacy.Trace[^1]);
        Assert.Equal(OtherControl, native.GameState.PlayerControlFlags);

        void PrepareActor(bool arm)
        {
            if (!useProducer)
            {
                return;
            }

            OnBoth(s =>
            {
                if (arm)
                {
                    s.SetBirthGate();
                }

                s.RunProducer(51, 59);
                Assert.Equal(EntityStatus.Loaded, s.Actor.Status);
                Assert.True(s.Actor.JoinsBirthTick);
                s.Step();
                Assert.Equal(EntityStatus.Normal, s.Actor.Status);
                Assert.Equal(1, s.Runner.SpriteEventRunCount);
                Assert.Equal(0, s.Runner.NativeHandlerRunCount);
                Assert.Empty(s.Trace);
            });
        }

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
            Assert.Equal(legacy.Attempts, native.Attempts);
            Assert.Equal(legacy.PlayerForces, native.PlayerForces);
            Assert.Empty(native.Trace);
            if (slot == F)
            {
                Assert.Equal(new[] { (F, TriggerPc), (F, 27), (F, 28) }, legacy.Trace);
            }
        }
    }

    [Theory]
    [InlineData(135, 28, 139, 135, 3, 127)]
    [InlineData(176, 13, 131, 133, 13, 10)]
    public void BirthIsGatedAndCannotRepeatUntilTheProducerRearms(
        int map, int record, int tickProgram, int interactProgram, int flag, int node)
    {
        var legacy = new Scene(false, map, record, tickProgram, interactProgram, flag, node, useProducer: true);
        var native = new Scene(true, map, record, tickProgram, interactProgram, flag, node, useProducer: true);
        Scene[] scenes = [legacy, native];
        Pass(0, 0, 0);
        foreach (var scene in scenes)
        {
            scene.SetBirthGate();
        }

        Pass(51, 59, 0); // Completed B will not retry after the flag changes in bounds.
        Pass(52, 59, 0);
        Assert.Empty(native.Trace);
        Pass(51, 59, 1);
        var first = native.Actor;
        if (map == 135)
        {
            Assert.Equal((12 << 16, 34 << 16, 8 << 16), (first.PosX, first.PosY, first.PosZ));
        }

        foreach (var scene in scenes)
        {
            scene.Step();
            Assert.Equal(EntityStatus.Normal, scene.Actor.Status);
        }

        Pass(0, 0, 1);
        Pass(51, 59, 1);
        Pass(51, 60, 1);
        Assert.Empty(native.Trace);
        Pass(0, 0, 2);
        Pass(0, 0, 2);
        Assert.Same(first, native.Actor);
        Assert.Equal(EntityStatus.Normal, first.Status);
        Assert.NotSame(first, native.Spawned[^1]);
        Assert.Equal(EntityStatus.Loaded, native.Spawned[^1].Status);
        Assert.True(native.Spawned[^1].JoinsBirthTick);

        void Pass(int x, int y, int count)
        {
            foreach (var scene in scenes)
            {
                scene.RunProducer(x, y);
                Assert.Equal(count, scene.Spawned.Count(e => e.EntityRefId == record));
                Assert.Equal(map == 135 ? count : 0, scene.Spawned.Skip(1).Count(e => e.EntityRefId == 0));
                Assert.False(scene.Requested);
                Assert.Equal(0u, scene.GameState.PlayerControlFlags);
            }

            Assert.Equal(legacy.Trace, native.Trace);
            Assert.Equal(Snapshot(legacy), Snapshot(native));
        }

        static IEnumerable<(int, EntityStatus, bool, int, int, int, int, int)> Snapshot(Scene scene) =>
            scene.Spawned.Skip(1).Select(e =>
                (e.EntityRefId, e.Status, e.JoinsBirthTick, e.ProgramIndexes[C], e.ProgramIndexes[F], e.PosX, e.PosY, e.PosZ));
    }

    [Theory]
    [InlineData(187, 0, 129, 129, 0, 0)]
    [InlineData(188, 1, 130, 130, 1, 3)]
    [InlineData(188, 2, 132, 131, 3, 5)]
    [InlineData(188, 3, 131, 132, 2, 7)]
    public void TimedPairMatchesLegacyAtPollBoundariesThroughContentionAndReentry(
        int map, int record, int tickProgram, int interactProgram, int flag, int node)
    {
        var legacy = CreateScene(false);
        var native = CreateScene(true);
        uint mask = 1u << flag;
        OnBoth(s =>
        {
            s.GameState.PlayerControlFlags = OtherControl;
            s.GameState.AddFlag((uint)flag, mask);
            s.GameState.AddFlag(0x8007, Neighbor);
            s.Dialogue.IsOpen = true;
        });

        Signal();
        Step(C);
        Assert.Equal((C, legacy.TickStart), Assert.Single(legacy.Trace));
        AssertWaiting();
        Step(C);
        Assert.Equal((C, legacy.TickStart), Assert.Single(legacy.Trace));
        AssertWaiting();
        Step(C);
        Assert.Equal((C, legacy.TickStart + 19), legacy.Trace[^1]);
        Assert.False(native.Requested);
        uint facing = ScriptHelper.GetDirectionToTarget(
            native.Player.PosX - native.Actor.PosX, native.Player.PosY - native.Actor.PosY);
        Assert.NotEqual(15u, facing);
        Assert.Equal((false, OtherControl | Lock, facing, 0u), Assert.Single(native.Attempts));
        Assert.Empty(native.Opens);

        Signal();
        OnBoth(s =>
        {
            s.Player.TargetAnimationId = 63;
            s.Player.PosY = -s.Player.PosY;
        });
        Step(C);
        Assert.Equal((C, legacy.TickStart + 19), Assert.Single(legacy.Trace));
        Assert.Equal((true, OtherControl | Lock, facing, 63u), native.Attempts[1]);
        Assert.Empty(native.Opens);
        OnBoth(s => s.Dialogue.IsOpen = false);
        Step(C);
        Assert.Equal(($"M{map}_S{node:000}", 1, true, OtherControl | Lock), Assert.Single(native.Opens));
        Step(C);
        Assert.Equal((C, legacy.TickStart + 22), Assert.Single(legacy.Trace));
        Assert.Equal(3, native.Attempts.Count);

        OnBoth(s => s.Dialogue.IsOpen = false);
        Step(C);
        Assert.Equal((C, legacy.TickStart), legacy.Trace[^1]);
        Assert.Equal(OtherControl, native.GameState.PlayerControlFlags);
        Assert.True(native.Requested);
        Step(C);
        Assert.True(native.Requested);
        Assert.Single(native.Opens);
        Step(C);
        Assert.False(native.Requested);
        Assert.Equal(2, native.Opens.Count);
        Assert.Equal((false, OtherControl | Lock, native.Actor.TargetDirection, 0u), native.Attempts[^1]);

        Signal();
        OnBoth(s => s.Dialogue.IsOpen = false);
        Step(C);
        Step(C);
        Assert.Equal(OtherControl, native.GameState.PlayerControlFlags);
        Assert.Equal(Neighbor | mask, native.GameState.GetFlag(0x8007));

        OnBoth(s => s.GameState.InstallForMapEntry());
        legacy = CreateScene(false, legacy.GameState);
        native = CreateScene(true, native.GameState);
        OnBoth(s => s.Actor.Status = EntityStatus.Loaded);
        Step(ScriptHelper.ProgramALoad);
        Assert.Equal(EntityStatus.Normal, native.Actor.Status);
        Assert.False(native.Requested);
        Assert.Equal(0u, native.GameState.GetFlag(0x8007));
        Assert.Equal(mask, native.GameState.GetFlag((uint)flag));
        Step(C);
        Step(C);
        Step(C);
        Assert.Equal(new[] { (C, legacy.TickStart), (C, legacy.TickStart + 2), (C, legacy.TickStart + 7), (C, legacy.TickStart) }, legacy.Trace);
        Assert.Empty(native.Attempts);

        Step(C);
        Assert.False(native.Requested);
        Assert.Empty(native.Attempts);
        Signal();
        Step(C);
        Assert.Equal(($"M{map}_S{node:000}", 1, false, OtherControl | Lock), Assert.Single(native.Opens));
        OnBoth(s => s.Dialogue.IsOpen = false);
        Step(C);
        Assert.Equal(OtherControl, native.GameState.PlayerControlFlags);
        Assert.False(native.Requested);

        Scene CreateScene(bool enabled, GameState? gameState = null) =>
            new(enabled, map, record, tickProgram, interactProgram, flag, node, gameState, timedPolling: true);

        void OnBoth(Action<Scene> action)
        {
            action(legacy);
            action(native);
        }

        void Step(int slot)
        {
            OnBoth(s =>
            {
                s.Step();
                if (slot != ScriptHelper.ProgramALoad)
                {
                    Assert.Equal(slot, s.Actor.MapEventProgramId);
                }
            });
            Assert.Equal(legacy.Observe(), native.Observe());
            Assert.Equal(legacy.Opens, native.Opens);
            Assert.Equal(legacy.Attempts, native.Attempts);
            Assert.Equal(legacy.PlayerForces, native.PlayerForces);
            Assert.Empty(native.Trace);
        }

        void Signal()
        {
            OnBoth(s => s.OfferInteraction());
            Step(F);
            Assert.Equal(new[] { (F, TriggerPc), (F, 27), (F, 28) }, legacy.Trace);
            Assert.True(native.Requested);
            Assert.Null(native.ActiveCollisionEntity);
            Assert.Equal((0, 0, 0, 0, 5), native.PlayerForces);
            Assert.Equal(mask, native.GameState.GetFlag((uint)flag));
        }

        void AssertWaiting()
        {
            Assert.True(native.Requested);
            Assert.Equal(OtherControl, native.GameState.PlayerControlFlags);
            Assert.Empty(native.Attempts);
        }
    }

    [Theory]
    [InlineData(373, 0, 130, F)]
    [InlineData(374, 5, 133, F)]
    [InlineData(374, 4, 5, F)]
    [InlineData(376, 3, 133, F)]
    [InlineData(377, 1, 130, F)]
    [InlineData(377, 2, 131, F)]
    [InlineData(168, 2, 131, F)]
    [InlineData(389, 12, 140, F)]
    [InlineData(299, 3, 132, F)]
    [InlineData(187, 3, 131, F)]
    [InlineData(187, 0, 130, C)]
    [InlineData(187, 0, 130, F)]
    [InlineData(373, 0, 130, C)]
    [InlineData(374, 5, 133, C)]
    [InlineData(374, 4, 5, C)]
    [InlineData(376, 3, 133, C)]
    [InlineData(377, 1, 130, C)]
    [InlineData(377, 2, 131, C)]
    [InlineData(168, 2, 131, C)]
    [InlineData(389, 12, 140, C)]
    [InlineData(299, 3, 132, C)]
    [InlineData(374, 4, 133, ScriptHelper.ProgramALoad)]
    [InlineData(374, 4, 133, ScriptHelper.ProgramBMap)]
    [InlineData(374, 4, 133, ScriptHelper.ProgramDTouch)]
    [InlineData(374, 4, 133, ScriptHelper.ProgramEDeactivate)]
    public void NewSelectorDoesNotCaptureOtherMapsRecordsSlotsOrBytes(int map, int record, int program, int slot)
    {
        var scene = new Scene(true, map, record, program, program, 0, 0);
        scene.Actor.ProgramIndexes[slot] = program;
        scene.Runner.RunScript(scene.Actor, slot);
        Assert.Equal((slot, slot == C ? 0 : slot == F ? TriggerPc : EndPc), scene.Trace[0]);
    }

    [Theory]
    [InlineData(8, 9, 130, 131)]
    [InlineData(135, 1, 130, 129)]
    [InlineData(135, 2, 131, 129)]
    [InlineData(135, 3, 132, 129)]
    [InlineData(135, 4, 133, 129)]
    [InlineData(135, 5, 132, 129)]
    [InlineData(135, 6, 133, 129)]
    [InlineData(135, 0, 139, 135)]
    [InlineData(135, 28, 135, 139)]
    [InlineData(135, 28, 11, 7)]
    [InlineData(162, 0, 132, 131)]
    [InlineData(162, 1, 133, 132)]
    [InlineData(162, 2, 134, 133)]
    [InlineData(162, 4, 130, 131)]
    [InlineData(162, 13, 134, 135)]
    [InlineData(169, 0, 129, 131)]
    [InlineData(170, 3, 132, 131)]
    [InlineData(175, 1, 130, 131)]
    [InlineData(176, 14, 131, 133)]
    [InlineData(176, 13, 133, 131)]
    [InlineData(176, 13, 3, 5)]
    [InlineData(183, 3, 132, 135)]
    [InlineData(187, 1, 130, 130)]
    [InlineData(188, 0, 129, 129)]
    [InlineData(188, 2, 131, 132)]
    [InlineData(188, 3, 132, 131)]
    [InlineData(194, 1, 130, 130)]
    [InlineData(195, 3, 132, 132)]
    [InlineData(364, 0, 130, 129)]
    [InlineData(372, 1, 130, 129)]
    [InlineData(372, 2, 131, 130)]
    [InlineData(375, 1, 130, 130)]
    [InlineData(375, 4, 133, 130)]
    [InlineData(377, 0, 1, 1)]
    public void SwappedOctetsAndUnportedPairsStayInterpreted(int map, int record, int tickProgram, int interactProgram)
    {
        var scene = new Scene(true, map, record, tickProgram, interactProgram, map == 135 ? 1 : 0, 0);
        scene.Step();
        Assert.Equal((C, 0), scene.Trace[0]);
        scene.OfferInteraction();
        scene.Step();
        Assert.Equal((F, TriggerPc), scene.Trace[0]);
        Assert.True(scene.Requested);
    }

    [Fact]
    public void ChurchRecord7StillUsesSpriteCAndLegacyFWithoutRequestingThePortedDialogue()
    {
        foreach (bool native in new[] { false, true })
        {
            var scene = new Scene(native, 135, 7, 128, 129, 1, 0);
            scene.Step();
            Assert.Equal(1, scene.Runner.SpriteEventRunCount);
            Assert.Equal(0, scene.Runner.NativeHandlerRunCount);
            Assert.Empty(scene.Trace);
            scene.OfferInteraction();
            scene.Step();
            Assert.Equal(new[] { (F, TriggerPc), (F, 27), (F, 28) }, scene.Trace);
            Assert.Equal(ChurchSceneSignal, scene.GameState.GetFlag(0x8003));
            Assert.Empty(scene.Opens);
        }
    }

    private sealed class Scene : IScriptHost, IEntityWorldContext
    {
        private readonly uint _temporaryFlag;
        private readonly List<EntityScriptProxy> _spawned;
        private readonly (int Record, int TickProgram, int InteractProgram) _owner;
        private readonly MapEvent? _producer;
        private readonly uint _birthGate;
        private EntityScriptProxy? _actor;
        private int _neighborDialogueOpens;

        public Scene(bool native, int map, int record, int tickProgram, int interactProgram, int flag, int node,
            GameState? gameState = null, bool useProducer = false, bool timedPolling = false)
        {
            GameState = gameState ?? new GameState();
            _temporaryFlag = 0x8000u | (uint)flag;
            _owner = (record, tickProgram, interactProgram);
            _spawned = [Player];
            if (!useProducer)
            {
                _actor = CreateActor(EntityStatus.Normal);
                _spawned.Add(_actor);
            }

            bool churchNeighbor = useProducer && map == 135;
            bool useNeighborEvent = churchNeighbor || map == 162;
            int producerProgram = useProducer ? (map == 135 ? 129 : 137) : 0;
            int count = Math.Max(Math.Max(tickProgram & 0x7f, interactProgram & 0x7f),
                Math.Max(NeighborEventProgram & 0x7f, producerProgram & 0x7f)) + 1;
            var ends = new int[count];
            var triggers = new int[count];
            Array.Fill(ends, EndPc);
            Array.Fill(triggers, TriggerPc);
            var mapEvents = (int[])ends.Clone();
            if (useNeighborEvent)
            {
                mapEvents[NeighborEventProgram & 0x7f] = BirthPc;
            }

            // Synthetic bodies with extra no-ops and distinct offsets.
            int[] neighbor = churchNeighbor
                ? [0x43, 0, 0x05, 1, 0x80, 0x0D, 0, 1, 0xFF]
                : [0x01, 0x2D, 0, 0x2D, 1, 0x2D, 2, 0x0D, 0, 1, 0xFF];
            int[] codes =
            [
                0x01, 0x36, flag, 0x80, 0x00, 0x06, flag, 0x80, 0x10, 0x27, 0x59, 0x81, 0, 0x01,
                0x0D, 0x80 | node, 1, 0x39, 0x11, 0x02, 238, 255, 0xFF, 0xFF,
                0x05, flag, 0x80, 0x01, 0xFF, 0xFF,
                .. neighbor,
            ];
            if (useProducer)
            {
                _birthGate = map == 135 ? 203u : 1660u;
                _producer = new MapEvent
                {
                    Id = map == 135 ? 0 : 8, X2 = 51, Y2 = 59,
                    ProgramBMap = producerProgram, OriginalProgramBMap = producerProgram,
                };
                int[] births = map == 135
                    ? [0x2D, 0, 0x8A, record, 12, 0, 34, 0, 8, 0, 0x00]
                    : [0x2D, record];
                mapEvents[producerProgram & 0x7f] = codes.Length;
                codes = [.. codes, 0x01, 0x31, (int)(_birthGate & 255), (int)(_birthGate >> 8),
                    5 + births.Length, 0, .. births, 0xFF];
            }

            var ticks = new int[count];
            if (timedPolling)
            {
                TickStart = codes.Length;
                Array.Fill(ticks, TickStart);
                codes = [.. codes,
                    0x37, 1, 0x30, flag, 0x80, 9, 0, 0x02, 249, 255, 0x00,
                    0x06, flag, 0x80, 0x10, 0x27, 0x59, 0x81, 0,
                    0x0D, 0x80 | node, 1, 0x39, 0x11, 0x02, 232, 255, 0xFF];
            }

            string localNode = $"M{map}_S{node:000}";
            Runner = new EventProgramRunner(new EventProgramDocument
            {
                MapIndex = map,
                EventCodesATable = ends,
                EventCodesBTable = mapEvents,
                EventCodesCTable = ticks,
                EventCodesDTable = ends,
                EventCodesETable = ends,
                EventCodesFTable = triggers,
                Codes = codes,
            }, GameState, this)
            {
                TemporaryInteractionDialoguesEnabled = native,
                MapDialogueAsset = DialogueTestAssets.SinglePage("Fixture", "Synthetic", localNode),
                SharedDialogueAsset = useNeighborEvent ? DialogueTestAssets.SinglePage("Neighbor", "Synthetic", NeighborDialogue) : null,
            };
            Runner.TraceSink = step => Trace.Add((step.ProgramSlot, step.CodeIndex));
            Dialogue = new FakeDialogueDirector
            {
                OnOpenSpeaker = speaker =>
                {
                    if (churchNeighbor && speaker?.EntityRefId == 0)
                    {
                        Assert.Same(_spawned.First(e => e.EntityRefId == 0 && !e.IsPlayer), speaker);
                    }
                    else if (!ReferenceEquals(Player, speaker))
                    {
                        Assert.Same(Actor, speaker);
                        Attempts.Add((Requested, GameState.PlayerControlFlags, Actor.TargetDirection, Player.TargetAnimationId));
                    }
                },
                OnOpen = (asset, title, mode) =>
                {
                    if (title == NeighborDialogue)
                    {
                        Assert.Same(Runner.SharedDialogueAsset, asset);
                        Assert.Equal(1, mode);
                        _neighborDialogueOpens++;
                    }
                    else
                    {
                        Assert.Same(Runner.MapDialogueAsset, asset);
                        Opens.Add((title, mode, Requested, GameState.PlayerControlFlags));
                    }

                    Dialogue.IsOpen = true;
                },
            };
        }

        public EventProgramRunner Runner { get; }
        public int TickStart { get; }
        IEventProgramRunner IScriptHost.Runner => Runner;
        public GameState GameState { get; }
        public EntityScriptProxy Actor => _actor ?? throw new InvalidOperationException("The fixture's owner has not been born.");
        public IReadOnlyList<EntityScriptProxy> Spawned => _spawned;
            public EntityScriptProxy Player { get; } = new() { IsPlayer = true, EntityRefId = -1, PosY = 0x100000, TargetAnimationId = 42 };
        public FakeDialogueDirector Dialogue { get; }
        public List<(bool Requested, uint Control, uint Facing, uint Animation)> Attempts { get; } = new();
        public List<(string? Node, int Mode, bool Requested, uint Control)> Opens { get; } = new();
        public List<(int Slot, int Pc)> Trace { get; } = new();
        public EntityScriptProxy? ActiveCollisionEntity { get; set; }
        public HeroController? PlayerController => null;
        public IReadOnlyList<EntityScriptProxy> Collidables => Array.Empty<EntityScriptProxy>();
        IReadOnlyList<EntityScriptProxy> IEntityWorldContext.SpawnedEntities => _spawned;
        EntityScriptProxy IEntityWorldContext.PlayerEntity => Player;
        EntityScriptProxy? IEntityWorldContext.EntityFollowedByCamera { get; set; }
        NavigationGrid2D? IEntityWorldContext.NavigationGrid => null;
        IDialogueDirector IEntityWorldContext.DialogueDirector => Dialogue;
        public bool Requested => (GameState.GetFlag(_temporaryFlag) & (1u << (int)(_temporaryFlag & 31))) != 0;
        public (int, int, int, int, int) PlayerForces => (Player.ForceStepY, Player.ForceStepX, Player.ForceY, Player.ForceX, Player.ForceZ);

        public (uint TemporaryFlags, uint PersistentFlags, uint Control, int Calls, uint Direction, uint PlayerAnimation) Observe() =>
            (GameState.GetFlag(_temporaryFlag), GameState.GetFlag(_temporaryFlag & 31u),
                GameState.PlayerControlFlags, Runner.ScriptRunCount,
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

        public void SetBirthGate() => GameState.AddFlag(_birthGate, 1u << (int)(_birthGate & 31));

        public void RunProducer(int tileX, int tileY)
        {
            Player.TileX = tileX;
            Player.TileY = tileY;
            Trace.Clear();
            WorldProxy.RunMapEventsPass(Player, [_producer ?? throw new InvalidOperationException("No fixture producer.")],
                Runner, GameState.PlayerControlFlags);
        }

        public void RunNeighborEvent()
        {
            var mapEvent = new MapEvent
            {
                Id = 1, X2 = int.MaxValue, Y2 = int.MaxValue,
                ProgramBMap = NeighborEventProgram, OriginalProgramBMap = NeighborEventProgram,
            };
            Trace.Clear();
            WorldProxy.RunMapEventsPass(Player, [mapEvent], Runner, GameState.PlayerControlFlags);
            Assert.All(Trace, step => Assert.Equal(B, step.Slot));
            if (_producer == null)
            {
                Assert.Equal(5, _spawned.Count);
                for (var i = 0; i < 3; i++)
                {
                    var newborn = _spawned[i + 2];
                    Assert.Equal(i, newborn.EntityRefId);
                    Assert.Equal(EntityStatus.Loaded, newborn.Status);
                    Assert.True(newborn.JoinsBirthTick);
                }
            }
            else
            {
                Assert.Equal(ChurchSceneSignal, GameState.GetFlag(0x8001) & ChurchSceneSignal);
            }

            Assert.Equal(1, _neighborDialogueOpens);
            Assert.True(Dialogue.IsOpen);
        }

        EntityScriptProxy IEntityWorldContext.SpawnEntityByRecordId(EntityScriptProxy logicEntity, int entityRecordId)
        {
            Assert.Same(Player, logicEntity);
            bool isOwnerBirth = _producer != null && entityRecordId == _owner.Record;
            var newborn = isOwnerBirth
                ? CreateActor(EntityStatus.Loaded)
                : new EntityScriptProxy { EntityRefId = entityRecordId, Status = EntityStatus.Loaded };
            if (isOwnerBirth)
            {
                _actor ??= newborn;
            }

            _spawned.Add(newborn);
            return newborn;
        }

        private EntityScriptProxy CreateActor(EntityStatus status)
        {
            var actor = new EntityScriptProxy
            {
                ScriptHost = this, Status = status, EntityRefId = _owner.Record, ForceX = 91, TargetDirection = 15,
            };
            actor.ProgramIndexes[C] = _owner.TickProgram;
            actor.ProgramIndexes[F] = _owner.InteractProgram;
            return actor;
        }

        void IEntityWorldContext.SetForcedCameraLookAt(int x, int y, int z) => throw new NotSupportedException();
        void IEntityWorldContext.DestroyEntity(EntityScriptProxy entity) => throw new NotSupportedException();
        public int LogicTicksThisFrame(float elapsedTime) => 1;
        public void DestroyEntity(EntityScriptProxy entity, int effectId) => throw new NotSupportedException();
    }
}
