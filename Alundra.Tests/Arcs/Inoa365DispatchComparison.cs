#nullable enable
using System.Collections.Generic;
using System.Linq;
using Alundra.Dialogues;
using Alundra.Entities;
using Alundra.Events;
using Alundra.Tests.Support;
using CasaEngine.Framework.Scene.Entities.Components;
using Xunit;

namespace Alundra.Tests.Arcs;

internal sealed class Inoa365DispatchComparison
{
    public sealed record EntitySample(int X, int Y, int Z, EntityStatus Status, int Type, uint Animation,
        uint Direction, int ForceAdjusted, int ProgramSlot, int? Contact, int EntityBlocks);
    public sealed record TemporaryWordSample(int Frame, int Word, uint Bits);
    public sealed record MotionSample(float RequestedX, float RequestedY, float ActualX, float ActualY,
        bool XCurtailed, bool YCurtailed);
    public sealed record FrameSample(int Frame, EntitySample Hero, int Hp, int Floor, int? Latch,
        uint Control, bool DialogueOpen, long Opens, string? Page, bool G240,
        EntitySample? Record0, EntitySample? Record1, EntitySample? Record2, EntitySample? Record3,
        EntitySample? Record4, EntitySample? Chest, MotionSample Motion);

    public sealed record Visit(ArcInstruction[] Trace, FrameSample[] Frames, TemporaryWordSample[] Temporaries)
    {
        public void AssertMatches(Visit other)
        {
            Assert.Equal(Trace, other.Trace);
            Assert.Equal(Frames, other.Frames);
            Assert.Equal(Temporaries, other.Temporaries);
        }
    }

    private readonly ArcRun _arc;
    private readonly CharacterControllerComponent _controller;
    private readonly long _initialSerial;
    private readonly List<FrameSample> _frames = [];
    private readonly List<TemporaryWordSample> _temporaries = [];

    public Inoa365DispatchComparison(ArcRun arc, CharacterControllerComponent controller)
    {
        _arc = arc;
        _controller = controller;
        _initialSerial = DialogueDirector.Instance.OpenSerial;
        SampleFrame();
    }

    public void SampleFrame()
    {
        var state = ArcRun.State;
        var director = DialogueDirector.Instance;
        var motion = _controller.LastContact;
        for (int word = 0; word < state.TemporaryFlags.Length; word++)
        {
            uint bits = state.TemporaryFlags[word];
            if (bits != 0)
            {
                _temporaries.Add(new TemporaryWordSample(_arc.Frame, word, bits));
            }
        }

        _frames.Add(new FrameSample(_arc.Frame, Sample(_arc.Hero), state.PlayerStats.Hp, _arc.Hero.FloorHeight,
            state.InteractLatchEntity?.EntityRefId, state.PlayerControlFlags, director.IsOpen,
            director.OpenSerial - _initialSerial, director.CurrentLineForTests?.Text,
            (state.GetFlag(240) & (1u << (240 & 31))) != 0,
            SampleRecord(0), SampleRecord(1), SampleRecord(2), SampleRecord(3), SampleRecord(4), SampleRecord(6),
            new MotionSample(motion.RequestedH1Amount, motion.RequestedH2Amount, motion.ActualH1Amount, motion.ActualH2Amount,
                motion.H1Curtailed, motion.H2Curtailed)));
    }

    public Visit CaptureTake(int tick, bool native)
    {
        const int f = ScriptHelper.ProgramFInteract;
        ArcInstruction[] legacyTake =
        [
            new(tick, f, 460, 460, 0x0d, EventTraceKind.Implemented),
            new(tick, f, 460, 463, 0xff, EventTraceKind.End),
        ];
        var actual = _arc.Trace.Where(step => step.Slot == f);
        if (native)
        {
            Assert.Empty(actual);
        }
        else
        {
            Assert.Equal(legacyTake, actual);
        }

        return new(_arc.Trace.Where(step => !legacyTake.Contains(step)).ToArray(), _frames.ToArray(),
            _temporaries.ToArray());
    }

    private EntitySample? SampleRecord(int record) =>
        _arc.EntityByRecord(record) is { } entity ? Sample(entity) : null;

    private static EntitySample Sample(EntityScriptProxy entity) =>
        new(entity.PosX, entity.PosY, entity.PosZ, entity.Status, entity.SpriteType, entity.TargetAnimationId,
            entity.TargetDirection, entity.ForceAdjusted, entity.MapEventProgramId, entity.XCollisionEntity?.EntityRefId,
            entity.EntityBlockCount);
}
