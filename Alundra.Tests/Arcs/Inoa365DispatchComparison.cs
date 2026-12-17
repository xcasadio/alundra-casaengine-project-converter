#nullable enable
using System;
using System.Collections.Generic;
using System.Linq;
using System.Security.Cryptography;
using System.Text.Json;
using Alundra.Dialogues;
using Alundra.Entities;
using Alundra.Events;
using Alundra.Tests.Support;
using CasaEngine.Framework.Scene.Entities.Components;
using Xunit;
using Xunit.Abstractions;

namespace Alundra.Tests.Arcs;

internal sealed class Inoa365DispatchComparison
{
    private const string Expectation = "ALUNDRA_MAP365_CHEST_EXPECT_NATIVE";

    private sealed record EntitySample(int X, int Y, int Z, EntityStatus Status, int Type, uint Animation,
        uint Direction, int ForceAdjusted, int ProgramSlot, int? Contact, int EntityBlocks);
    private sealed record FlagWord(int Word, uint Bits);
    private sealed record MotionSample(float RequestedX, float RequestedY, float ActualX, float ActualY,
        bool XCurtailed, bool YCurtailed);
    private sealed record FrameSample(int Frame, EntitySample Hero, int Hp, int Floor, int? Latch,
        uint Control, bool DialogueOpen, long Opens, string? Page, bool G240, FlagWord[] Temporaries,
        EntitySample? Record0, EntitySample? Record1, EntitySample? Record2, EntitySample? Record3,
        EntitySample? Record4, EntitySample? Chest, MotionSample Motion);

    private readonly ArcRun _arc;
    private readonly CharacterControllerComponent _controller;
    private readonly long _initialSerial;
    private readonly List<FrameSample> _frames = [];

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
        var temporaries = Enumerable.Range(0, state.TemporaryFlags.Length)
            .Where(word => state.TemporaryFlags[word] != 0)
            .Select(word => new FlagWord(word, state.TemporaryFlags[word])).ToArray();
        _frames.Add(new FrameSample(_arc.Frame, Sample(_arc.Hero), state.PlayerStats.Hp, _arc.Hero.FloorHeight,
            state.InteractLatchEntity?.EntityRefId, state.PlayerControlFlags, director.IsOpen,
            director.OpenSerial - _initialSerial, director.CurrentLineForTests?.Text,
            (state.GetFlag(240) & (1u << (240 & 31))) != 0, temporaries,
            SampleRecord(0), SampleRecord(1), SampleRecord(2), SampleRecord(3), SampleRecord(4), SampleRecord(6),
            new MotionSample(motion.RequestedH1Amount, motion.RequestedH2Amount, motion.ActualH1Amount, motion.ActualH2Amount,
                motion.H1Curtailed, motion.H2Curtailed)));
    }

    public void WriteTakeDigest(ITestOutputHelper output, string route, int tick)
    {
        const int f = ScriptHelper.ProgramFInteract;
        ArcInstruction[] legacyTake =
        [
            new(tick, f, 460, 460, 0x0d, EventTraceKind.Implemented),
            new(tick, f, 460, 463, 0xff, EventTraceKind.End),
        ];
        var actual = _arc.Trace.Where(step => step.Slot == f);
        if (ExpectNative())
        {
            Assert.Empty(actual);
        }
        else
        {
            Assert.Equal(legacyTake, actual);
        }

        var trace = _arc.Trace.Where(step => !legacyTake.Contains(step));
        var digest = Convert.ToHexString(SHA256.HashData(JsonSerializer.SerializeToUtf8Bytes(
            new { Trace = trace, Frames = _frames })));
        output.WriteLine($"map365-chest-{route}={digest}");
    }

    private EntitySample? SampleRecord(int record) =>
        _arc.EntityByRecord(record) is { } entity ? Sample(entity) : null;

    private static EntitySample Sample(EntityScriptProxy entity) =>
        new(entity.PosX, entity.PosY, entity.PosZ, entity.Status, entity.SpriteType, entity.TargetAnimationId,
            entity.TargetDirection, entity.ForceAdjusted, entity.MapEventProgramId, entity.XCollisionEntity?.EntityRefId,
            entity.EntityBlockCount);

    private static bool ExpectNative() => Environment.GetEnvironmentVariable(Expectation) switch
    {
        null or "0" => false,
        "1" => true,
        _ => throw new InvalidOperationException($"{Expectation} must be 0 (legacy) or 1 (native)."),
    };
}
