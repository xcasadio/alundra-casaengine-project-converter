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

public sealed class CloseGatedDialogueTests
{
    private const int C = ScriptHelper.ProgramCTick, F = ScriptHelper.ProgramFInteract;
    private const uint Lock = GameState.PlayerControlBits.ControlLocked, Box = GameState.PlayerControlBits.MessageBox;
    private const uint OtherControl = GameState.PlayerControlBits.ForcedWeapon;
    private const int WaitPc = 1, YieldPc = 8, OpenPc = 9, ClosePc = 12, TriggerPc = 24, EndPc = 30;

    [Theory]
    [InlineData(252, 1, 130, 1, 1)]
    [InlineData(252, 2, 131, 2, 2)]
    [InlineData(252, 3, 132, 3, 3)]
    [InlineData(252, 4, 133, 4, 4)]
    [InlineData(252, 5, 134, 5, 5)]
    [InlineData(254, 0, 129, 0, 0)]
    [InlineData(254, 1, 130, 1, 1)]
    [InlineData(254, 2, 131, 2, 2)]
    [InlineData(254, 3, 132, 3, 3)]
    [InlineData(255, 0, 129, 0, 0)]
    [InlineData(255, 1, 130, 1, 1)]
    [InlineData(256, 3, 132, 3, 3)]
    [InlineData(257, 0, 129, 0, 2)]
    [InlineData(297, 0, 129, 0, 0)]
    [InlineData(297, 1, 130, 1, 1)]
    [InlineData(299, 0, 129, 0, 0)]
    [InlineData(299, 1, 130, 1, 1)]
    [InlineData(299, 2, 131, 2, 2)]
    [InlineData(299, 4, 133, 4, 4)]
    [InlineData(299, 6, 135, 6, 6)]
    public void NativeAndLegacyRefuseAndResumeAtTheSamePoints(int map, int record, int program, int flag, int node)
    {
        var legacy = new Scene(false, map, record, program, flag, node);
        var native = new Scene(true, map, record, program, flag, node);
        Scene[] scenes = [legacy, native];
        OnBoth(s =>
        {
            s.GameState.PlayerControlFlags = OtherControl;
            s.GameState.AddFlag((uint)flag, s.Mask);
            s.GameState.AddFlag(0x8007, 1 << 7);
        });
        Step(C);
        Assert.Equal((C, WaitPc), legacy.Trace[^1]);
        Assert.False(native.Requested);

        OnBoth(s =>
        {
            s.Actor.BlockedByEntity = new Entity();
            s.OfferInteraction();
        });
        Step(C); // No dispatch; the last slot remains C.
        Assert.Empty(legacy.Trace);
        Assert.Equal(1, native.Runner.ScriptRunCount);
        Assert.False(native.Requested);
        Assert.Equal(17, native.Player.ForceX);

        OnBoth(s =>
        {
            s.Actor.BlockedByEntity = null;
            s.Dialogue.IsOpen = true;
            s.OfferInteraction();
        });
        Step(F);
        Assert.Equal((F, TriggerPc), legacy.Trace[0]);
        Assert.True(native.Requested);
        Assert.Null(native.ActiveCollisionEntity);
        Assert.Equal(0, native.Player.ForceX);
        Assert.Equal(OtherControl | Lock, native.GameState.PlayerControlFlags);

        Step(C);
        var facing = ScriptHelper.GetDirectionToTarget(native.Player.PosX, native.Player.PosY);
        Assert.Equal(facing, native.Actor.TargetDirection);
        Assert.Equal((C, OpenPc), legacy.Trace[^1]);
        Assert.Equal((1, 0), (native.SpeakerAttempts, native.Opens.Count));
        Assert.False(native.Requested);
        Assert.Equal(OtherControl | Lock, native.GameState.PlayerControlFlags);

        OnBoth(s =>
        {
            s.Player.PosY = -s.Player.PosY;
            s.OfferInteraction(); // Inject a second scheduler signal while C is suspended.
        });
        Step(F);
        Assert.True(native.Requested);
        OnBoth(s => s.Actor.TargetDirection = 24);
        Step(C);
        Assert.Equal(facing, native.Actor.TargetDirection);
        Assert.Equal((C, OpenPc), Assert.Single(legacy.Trace));
        Assert.Equal((2, 0), (native.SpeakerAttempts, native.Opens.Count));
        Assert.True(native.Requested);

        OnBoth(s => s.SetBoxClosed());
        Step(C);
        Assert.Equal(new[] { (C, OpenPc), (C, ClosePc) }, legacy.Trace);
        Assert.Equal(($"M{map}_S{node:000}", 1, OtherControl | Lock, true), Assert.Single(native.Opens));
        Assert.Equal(OtherControl | Lock | Box, native.GameState.PlayerControlFlags);
        Assert.True(native.Requested);
        Step(C);
        Assert.Equal((C, ClosePc), Assert.Single(legacy.Trace));
        Assert.Equal((3, 1), (native.SpeakerAttempts, native.Opens.Count));
        Assert.Equal(OtherControl | Lock | Box, native.GameState.PlayerControlFlags);

        OnBoth(s => s.SetBoxClosed());
        Step(C);
        Assert.Equal((C, ClosePc), legacy.Trace[0]);
        Assert.Equal(($"M{map}_S{node:000}", 1, OtherControl, false), native.Opens[1]);
        Assert.NotEqual(facing, native.Actor.TargetDirection);
        Assert.False(native.Requested);
        OnBoth(s => s.SetBoxClosed());
        Step(C);
        Assert.Equal(2, native.Opens.Count);
        Assert.Equal(OtherControl, native.GameState.PlayerControlFlags);
        Assert.Equal(native.Mask, native.GameState.GetFlag((uint)flag) & native.Mask);
        Assert.Equal(1u << 7, native.GameState.GetFlag(0x8007) & (1u << 7));

        OnBoth(s => s.OfferInteraction());
        Step(F);
        foreach (var previous in scenes)
        {
            previous.GameState.InstallForMapEntry();
            var revisit = new Scene(ReferenceEquals(previous, native), map, record, program, flag, node, previous.GameState);
            revisit.Step();
            Assert.False(revisit.Requested);
            Assert.Equal(0, revisit.SpeakerAttempts);
            Assert.Equal(C, revisit.Actor.MapEventProgramId);
        }

        void OnBoth(Action<Scene> action)
        {
            foreach (var s in scenes)
            {
                action(s);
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
            Assert.Empty(native.Trace);
        }
    }

    [Theory]
    [InlineData(3, 132, 3)]
    [InlineData(5, 134, 5)]
    public void DeferredVariantConsumesRequestThenResumesAtOpenAndClose(int record, int program, int flag)
    {
        var legacy = new Scene(false, 299, record, program, flag, flag, yieldBeforeOpening: true);
        var native = new Scene(true, 299, record, program, flag, flag, yieldBeforeOpening: true);
        Scene[] scenes = [legacy, native];
        OnBoth(s => s.GameState.PlayerControlFlags = OtherControl);
        Step(C);
        Assert.Equal((C, WaitPc), legacy.Trace[^1]);
        OnBoth(s =>
        {
            s.Actor.BlockedByEntity = new Entity();
            s.OfferInteraction();
        });
        Step(C);
        Assert.Empty(legacy.Trace);
        Assert.False(native.Requested);
        Assert.Equal(OtherControl, native.GameState.PlayerControlFlags);

        OnBoth(s =>
        {
            s.Actor.BlockedByEntity = null;
            s.Dialogue.IsOpen = true;
            s.OfferInteraction();
        });
        Step(F);
        Assert.Equal((F, TriggerPc), legacy.Trace[0]);
        Assert.True(native.Requested);
        Assert.Null(native.ActiveCollisionEntity);
        Assert.Equal(OtherControl | Lock, native.GameState.PlayerControlFlags);
        Step(C);
        Assert.Equal((C, YieldPc), legacy.Trace[^1]);
        Assert.Equal(OpenPc, legacy.Actor.EventProgramState.CodeIndex);
        Assert.False(native.Requested);
        Assert.Equal(0, native.SpeakerAttempts);
        Assert.Equal(OtherControl | Lock, native.GameState.PlayerControlFlags);

        OnBoth(s => s.Actor.BlockedByEntity = new Entity());
        Step(C);
        Assert.Empty(legacy.Trace);
        Assert.Equal(0, native.SpeakerAttempts);
        OnBoth(s => s.Actor.BlockedByEntity = null);

        Step(C);
        Assert.Equal((C, OpenPc), Assert.Single(legacy.Trace));
        Assert.Equal(1, native.SpeakerAttempts);
        Assert.Empty(native.Opens);
        Assert.False(native.Requested);
        Assert.Equal(OtherControl | Lock, native.GameState.PlayerControlFlags);

        OnBoth(s =>
        {
            s.Player.PosY = -s.Player.PosY;
            s.OfferInteraction();
        });
        Step(F);
        Step(C);
        Assert.Equal((C, OpenPc), Assert.Single(legacy.Trace));
        Assert.Equal(2, native.SpeakerAttempts);
        Assert.True(native.Requested);
        Assert.Equal(OtherControl | Lock, native.GameState.PlayerControlFlags);

        OnBoth(s => s.SetBoxClosed());
        Step(C);
        Assert.Equal(new[] { (C, OpenPc), (C, ClosePc) }, legacy.Trace);
        string node = $"M299_S{flag:000}";
        Assert.Equal((node, 1, OtherControl | Lock, true), Assert.Single(native.Opens));
        Step(C);
        Assert.Equal((C, ClosePc), Assert.Single(legacy.Trace));
        Assert.Equal(OtherControl | Lock | Box, native.GameState.PlayerControlFlags);
        Assert.Equal(3, native.SpeakerAttempts);

        OnBoth(s => s.SetBoxClosed());
        Step(C);
        Assert.Equal((C, ClosePc), legacy.Trace[0]);
        Assert.Equal((C, YieldPc), legacy.Trace[^1]);
        Assert.False(native.Requested);
        Assert.Equal(OtherControl, native.GameState.PlayerControlFlags);
        Assert.Single(native.Opens);
        Step(C);
        Assert.Equal(new[] { (C, OpenPc), (C, ClosePc) }, legacy.Trace);
        Assert.Equal((node, 1, OtherControl, false), native.Opens[1]);
        Assert.Equal(OtherControl | Box, native.GameState.PlayerControlFlags);
        OnBoth(s => s.SetBoxClosed());
        Step(C);
        Assert.Equal((C, WaitPc), legacy.Trace[^1]);
        Assert.Equal(OtherControl, native.GameState.PlayerControlFlags);
        Assert.Equal(2, native.Opens.Count);

        void OnBoth(Action<Scene> action)
        {
            foreach (var s in scenes)
            {
                action(s);
            }
        }

        void Step(int slot)
        {
            OnBoth(s =>
            {
                s.Step();
                Assert.Equal(slot, s.Actor.MapEventProgramId);
                Assert.Equal(8u, s.Actor.TargetDirection);
            });
            Assert.Equal(legacy.Observe(), native.Observe());
            Assert.Equal(legacy.Opens, native.Opens);
            Assert.Empty(native.Trace);
        }
    }

    [Theory]
    [InlineData(252, 6, 134, C)]
    [InlineData(252, 6, 134, F)]
    [InlineData(252, 1, 131, C)]
    [InlineData(252, 1, 131, F)]
    [InlineData(253, 1, 130, C)]
    [InlineData(253, 1, 130, F)]
    [InlineData(254, 1, 129, C)]
    [InlineData(254, 1, 129, F)]
    [InlineData(257, 0, 1, C)]
    [InlineData(257, 0, 1, F)]
    [InlineData(259, 0, 129, C)]
    [InlineData(259, 0, 129, F)]
    [InlineData(259, 1, 130, C)]
    [InlineData(259, 1, 130, F)]
    [InlineData(259, 4, 133, C)]
    [InlineData(259, 4, 133, F)]
    [InlineData(260, 1, 130, C)]
    [InlineData(260, 1, 130, F)]
    [InlineData(295, 13, 142, C)]
    [InlineData(295, 13, 142, F)]
    [InlineData(295, 14, 143, C)]
    [InlineData(295, 14, 143, F)]
    [InlineData(295, 15, 144, C)]
    [InlineData(295, 15, 144, F)]
    [InlineData(295, 16, 145, C)]
    [InlineData(295, 16, 145, F)]
    [InlineData(295, 17, 146, C)]
    [InlineData(295, 17, 146, F)]
    [InlineData(299, 3, 134, C)]
    [InlineData(299, 3, 134, F)]
    [InlineData(299, 5, 132, C)]
    [InlineData(299, 5, 132, F)]
    [InlineData(299, 0, 130, C)]
    [InlineData(299, 0, 130, F)]
    [InlineData(299, 3, 131, C)]
    [InlineData(299, 3, 131, F)]
    [InlineData(299, 6, 7, C)]
    [InlineData(299, 6, 7, F)]
    [InlineData(254, 0, 129, ScriptHelper.ProgramALoad)]
    [InlineData(254, 0, 129, ScriptHelper.ProgramBMap)]
    [InlineData(254, 0, 129, ScriptHelper.ProgramDTouch)]
    [InlineData(254, 0, 129, ScriptHelper.ProgramEDeactivate)]
    public void UnselectedTuplesStillUseLegacy(int map, int record, int program, int slot)
    {
        var scene = new Scene(true, map, record, program, 0, 0);
        scene.Actor.ProgramIndexes[slot] = program;
        scene.Runner.RunScript(scene.Actor, slot);
        Assert.Equal((slot, slot == C ? 0 : slot == F ? TriggerPc : EndPc), scene.Trace[0]);
    }

    private sealed class Scene : IScriptHost
    {
        private readonly uint _flag;

        public Scene(bool native, int map, int record, int program, int flag, int node, GameState? gameState = null,
            bool yieldBeforeOpening = false)
        {
            GameState = gameState ?? new GameState();
            _flag = 0x8000u | (uint)flag;
            Mask = 1u << flag;
            Actor = new EntityScriptProxy { ScriptHost = this, Status = EntityStatus.Normal, EntityRefId = record, TargetDirection = 8 };
            Actor.ProgramIndexes[C] = Actor.ProgramIndexes[F] = program;
            var world = new SpeakerRig.Context { PlayerEntity = Player };
            world.Spawned.AddRange([Player, Actor]);
            string localNode = $"M{map}_S{node:000}";
            int programCount = (program & 0x7f) + 1;
            var sentinel = new int[programCount];
            var interactions = new int[programCount];
            Array.Fill(sentinel, EndPc);
            Array.Fill(interactions, TriggerPc);
            Runner = new EventProgramRunner(new EventProgramDocument
            {
                MapIndex = map,
                EventCodesATable = sentinel,
                EventCodesBTable = sentinel,
                EventCodesCTable = new int[programCount],
                EventCodesDTable = sentinel,
                EventCodesETable = sentinel,
                EventCodesFTable = interactions,
                // Synthetic bodies: extra no-ops, a jump to the wait after the initial no-op, and padded slots.
                Codes =
                [
                    0x01, 0x36, flag, 0x80, 0x06, flag, 0x80, yieldBeforeOpening ? 0x01 : 0x27,
                    yieldBeforeOpening ? 0x00 : 0x01, 0x0D, 0x80 | node, 1,
                    0x39, 0x11, 0x02, 243, 255, 0xFF, 0xFF, 0xFF, 0xFF, 0xFF, 0xFF, 0xFF,
                    0x10, 0x01, 0x05, flag, 0x80, 0xFF, 0xFF,
                ],
            }, GameState, world)
            {
                CloseGatedDialoguesEnabled = native,
                MapDialogueAsset = DialogueTestAssets.SinglePage("Fixture", "Synthetic", localNode),
            };
            Runner.TraceSink = step => Trace.Add((step.ProgramSlot, step.CodeIndex));
            Dialogue = new FakeDialogueDirector
            {
                OnOpenSpeaker = speaker =>
                {
                    Assert.Same(Actor, speaker);
                    SpeakerAttempts++;
                },
                OnOpen = (asset, title, mode) =>
                {
                    Assert.Same(Runner.MapDialogueAsset, asset);
                    Opens.Add((title, mode, GameState.PlayerControlFlags, Requested));
                    Dialogue.IsOpen = true;
                    GameState.PlayerControlFlags |= Box;
                },
            };
            world.DialogueDirector = Dialogue;
        }

        public EventProgramRunner Runner { get; }
        IEventProgramRunner IScriptHost.Runner => Runner;
        public GameState GameState { get; }
        public EntityScriptProxy Actor { get; }
        public EntityScriptProxy Player { get; } = new() { IsPlayer = true, PosY = 0x100000 };
        public FakeDialogueDirector Dialogue { get; }
        public int SpeakerAttempts { get; private set; }
        public List<(string? Node, int Mode, uint Control, bool Requested)> Opens { get; } = new();
        public List<(int Slot, int Pc)> Trace { get; } = new();
        public EntityScriptProxy? ActiveCollisionEntity { get; set; }
        public HeroController? PlayerController => null;
        public IReadOnlyList<EntityScriptProxy> Collidables => Array.Empty<EntityScriptProxy>();
        public uint Mask { get; }
        public bool Requested => (GameState.GetFlag(_flag) & Mask) != 0;

        public (bool Requested, uint Control, uint Facing, int HeroForce, int Speakers, int Calls) Observe() =>
            (Requested, GameState.PlayerControlFlags, Actor.TargetDirection, Player.ForceX, SpeakerAttempts, Runner.ScriptRunCount);

        public void OfferInteraction()
        {
            Player.ForceX = 17;
            ActiveCollisionEntity = Actor;
        }

        public void SetBoxClosed()
        {
            Dialogue.IsOpen = false;
            GameState.PlayerControlFlags &= ~Box;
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
