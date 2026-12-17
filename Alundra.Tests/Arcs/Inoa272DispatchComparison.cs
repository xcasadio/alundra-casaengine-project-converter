#nullable enable
using System.Collections.Generic;
using System.Linq;
using Alundra.Dialogues;
using Alundra.Entities;
using Alundra.Events;
using Alundra.Tests.Support;
using Alundra.Transitions;
using Xunit;

namespace Alundra.Tests.Arcs;

internal sealed class Inoa272DispatchComparison
{
    public sealed record EntitySample(int X, int Y, int Z, EntityStatus Status, int Type, uint Animation,
        uint Direction, int ForceAdjusted, int ProgramSlot);

    public sealed record FrameSample(int Frame, EntitySample Hero, int Hp, int Floor, int? Contact, int? Latch,
        int EntityBlocks, uint Control, bool DialogueOpen, long Opens, string? Page, bool G75, uint Relays,
        EntitySample? Chest, EntitySample? Child0, EntitySample? Child1, bool PendingArrival);

    public sealed record Visit(ArcInstruction[] Trace, FrameSample[] Frames)
    {
        public void AssertMatches(Visit other)
        {
            Assert.Equal(Trace, other.Trace);
            Assert.Equal(Frames, other.Frames);
        }
    }

    private readonly ArcRun _arc;
    private readonly List<FrameSample> _frames = [];
    private readonly long _initialSerial;

    public Inoa272DispatchComparison(ArcRun arc)
    {
        _arc = arc;
        _initialSerial = DialogueDirector.Instance.OpenSerial;
        SampleFrame();
        arc.OnFrame += SampleFrame;
    }

    public Visit Capture() => new(_arc.Trace.ToArray(), _frames.ToArray());

    public Visit CaptureTake(int tick, bool native)
    {
        const int f = ScriptHelper.ProgramFInteract;
        ArcInstruction[] legacyTake =
        [
            new(tick, f, 224, 224, 0x0d, EventTraceKind.Implemented),
            new(tick, f, 224, 227, 0xff, EventTraceKind.End),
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

        return new(_arc.Trace.Where(step => !legacyTake.Contains(step)).ToArray(), _frames.ToArray());
    }

    private void SampleFrame()
    {
        var hero = _arc.Hero;
        var state = ArcRun.State;
        var director = DialogueDirector.Instance;
        _frames.Add(new FrameSample(_arc.Frame, Sample(hero), state.PlayerStats.Hp, hero.FloorHeight,
            hero.XCollisionEntity?.EntityRefId, state.InteractLatchEntity?.EntityRefId, hero.EntityBlockCount,
            state.PlayerControlFlags, director.IsOpen, director.OpenSerial - _initialSerial, director.CurrentLineForTests?.Text,
            (state.GetFlag(75) & (1u << (75 & 31))) != 0, state.GetFlag(0x8000) & 0x7f,
            SampleRecord(11), SampleRecord(0), SampleRecord(1), WarpDirector.Instance.HasPendingArrival));
    }

    private EntitySample? SampleRecord(int record) =>
        _arc.EntityByRecord(record) is { } entity ? Sample(entity) : null;

    private static EntitySample Sample(EntityScriptProxy entity) =>
        new(entity.PosX, entity.PosY, entity.PosZ, entity.Status, entity.SpriteType, entity.TargetAnimationId,
            entity.TargetDirection, entity.ForceAdjusted, entity.MapEventProgramId);
}
