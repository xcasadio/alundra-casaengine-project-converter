#nullable enable
using System.Collections.Generic;
using System.IO;
using System.Linq;
using Alundra.Cameras;
using Alundra.Dialogues;
using Alundra.Dialogues.Yarn;
using Alundra.Entities;
using Alundra.Events;
using Alundra.Hero;
using Alundra.Session;
using Alundra.Tests.Audio;
using Alundra.Tests.Support;
using CasaEngine.Framework.Assets;
using CasaEngine.Framework.Assets.TileMap;
using CasaEngine.Framework.Dialogue.Yarn;
using Xunit;
using Xunit.Abstractions;
using Control = Alundra.Session.GameState.PlayerControlBits;

namespace Alundra.Tests.Arcs;

[Collection(MusicPlayerSingletonCollection.Name)]
public sealed class Overworld13SignQualificationTests(ITestOutputHelper output)
{
    private const int B = ScriptHelper.ProgramBMap, C = ScriptHelper.ProgramCTick, F = ScriptHelper.ProgramFInteract;
    private const int Sign = 21, SignPc = 720, Rock = 19, RockPc = 664, PredicatePc = 670;
    private const int RockChild = 20, MapChild = 27;
    private const uint MapFlag = 0x06b2, AreaFlag = 0x8000;
    private const int X = 828, Y = 808, Z = 32;

    [Fact]
    public void Map13Record21OpensFromTheWestWithTheRealPad()
    {
        var export = DialogueTestAssets.FindExportRoot();
        var (document, _) = DialogueTestAssets.LoadExportedMap(export, 13);
        Assert.Equal(SignPc, document.EventCodesFTable[1]);
        Assert.Equal(new[] { 0x0d, 0x24, 0, 0xff }, document.Codes[SignPc..(SignPc + 4)]);
        var shared = Path.Combine(export, "Dialogues", "Shared");
        Assert.Contains("title: Shared_S036", File.ReadLines(shared + ".yarn"));
        var asset = DialogueTestAssets.LoadFromDisk(shared + ".dialogue");
        Assert.Contains("Shared_S036", global::Yarn.Program.Parser.ParseFrom(asset.ProgramBytes).Nodes.Keys);
        Assert.True(asset.TryGetLineText("line:Shared_S036_p0", out var rawPage));
        var page = DialogueCapturePresenter.ToFont3Text(YarnLineTextParser.Parse(rawPage));

        CameraSway.Instance.ResetForTests();
        using var arc = new ArcRun(new ArcSpec("Overworld13-Sign", "Overworld", "Overworld 3,0-13", [],
            0, 0, 0, 600, RealController: true, Prefabs: true,
            Arrival: new ArcArrival(X << 16, Y << 16, Z << 16, GameState.ResetAnimationId, 0)),
            beforeInitialize: world =>
                world.Game!.AssetContentManager.RegisterAssetLoader(typeof(TileSetData), new AssetLoader<TileSetData>()),
            exportRoot: export);
        var checks = new List<(int Tick, int Result)>();
        arc.OnInstruction = step =>
        {
            if (step is { Slot: C, ProgramStart: RockPc, Pc: PredicatePc, Opcode: 0x95 }
                && arc.EntityByRecord(Rock) is { } rock)
            {
                checks.Add((step.Frame, rock.EventProgramState.Result));
            }
        };
        output.WriteLine($"Arrival: {Dependencies(arc)}.");

        try
        {
            Assert.Null(arc.EntityByRecord(MapChild));
            Assert.Null(arc.EntityByRecord(RockChild));
            Assert.False(IsFlagSet(AreaFlag));
            var sign = Assert.IsType<EntityScriptProxy>(arc.EntityByRecord(Sign));
            Assert.Equal(254, sign.SpriteType);
            Assert.Equal((852d, 808d, 32d), Position(sign));
            Assert.Equal(129, sign.ProgramIndexes[F]);
            Assert.NotNull(sign.RenderProjection);
            Assert.Equal((X, Y, Z), Position(arc.Hero));
            Assert.Equal(0u, ArcRun.State.PlayerControlFlags);
            Assert.Null(arc.Hero.XCollisionEntity);
            int blocks = arc.Hero.EntityBlockCount;
            arc.HoldDirections(PadState.Right);
            for (int tick = 0; tick < 30 && arc.Hero.XCollisionEntity is null; tick++)
            {
                arc.OneFrame();
            }
            arc.ReleaseDirections();

            var contact = Position(arc.Hero);
            Assert.True(ReferenceEquals(sign, arc.Hero.XCollisionEntity),
                $"Frame {arc.Frame}: record {Sign} at {Position(sign)}, hero at {contact}, contact "
                + $"{arc.Hero.XCollisionEntity?.EntityRefId}, latch {ArcRun.State.InteractLatchEntity?.EntityRefId}, "
                + $"terrain {Pixels(arc.Hero.TerrainHeight)}, floor {Pixels(arc.Hero.FloorHeight)}, "
                + $"direction {arc.Hero.TargetDirection}, control 0x{ArcRun.State.PlayerControlFlags:X}, "
                + $"blocked ticks {arc.Hero.EntityBlockCount - blocks}.");
            Assert.True(arc.Hero.EntityBlockCount > blocks);
            Assert.Equal((831d, 808d, 32d), contact);
            var summoned = Assert.IsType<EntityScriptProxy>(arc.EntityByRecord(MapChild));
            Assert.Equal((238, EntityStatus.Normal, (192d, 720d, 32d)),
                (summoned.SpriteType, summoned.Status, Position(summoned)));
            var director = DialogueDirector.Instance;
            Assert.False(director.IsOpen);
            Assert.Null(ArcRun.State.InteractLatchEntity);
            Assert.Equal(0u, ArcRun.State.PlayerControlFlags);
            long serial = director.OpenSerial;
            uint direction = sign.TargetDirection;
            Assert.Equal(0u, direction);
            int opened = arc.Frame;
            output.WriteLine($"Frame {opened}: contact with record {Sign} at {contact}, hero direction {arc.Hero.TargetDirection}, "
                + $"panel direction {direction}, {arc.Hero.EntityBlockCount - blocks} blocked tick(s); {Dependencies(arc)}.");

            arc.Press(PadState.Square);
            Assert.Same(sign, ArcRun.State.InteractLatchEntity);
            Assert.Equal(F, sign.MapEventProgramId);
            Assert.Equal(serial + 1, director.OpenSerial);
            Assert.Equal(page, director.CurrentLineForTests?.Text);
            Assert.Equal(Control.MenuOpen, ArcRun.State.PlayerControlFlags);
            Assert.Equal(0u, ArcRun.State.PlayerControlFlags & Control.MessageBox);
            Assert.Equal(direction, sign.TargetDirection);
            Assert.True(IsFlagSet(AreaFlag));

            arc.RunUntilPressingTheButtonOnEveryDialogueFrame(() => !director.IsOpen, "the map 13 panel closes from the pad");
            int closed = arc.Frame;
            arc.OneFrame();
            Assert.False(director.IsOpen);
            Assert.Equal(serial + 1, director.OpenSerial);
            Assert.Equal(direction, sign.TargetDirection);
            Assert.Equal(0u, ArcRun.State.PlayerControlFlags);
            Assert.Equal((2, 117, 118), (opened, closed, arc.Frame));
            Assert.Equal(new[] { (opened, SignPc, SignPc, 0x0d), (opened, SignPc, SignPc + 3, 0xff) },
                arc.Trace.Where(t => t.Slot == F).Select(t => (t.Frame, t.ProgramStart, t.Pc, t.Opcode)));
            Assert.Contains(arc.Trace, t => t is { Frame: 0, Slot: B, ProgramStart: 124, Pc: 129, Opcode: 0x2d });
            Assert.Contains(arc.Trace, t => t is { Slot: B, ProgramStart: 124, Pc: 132, Opcode: 0x87 });
            Assert.Same(summoned, arc.EntityByRecord(MapChild));
            Assert.False(IsFlagSet(MapFlag));
            Assert.True(IsFlagSet(AreaFlag));
            Assert.NotEmpty(checks);
            Assert.All(checks, check => Assert.Equal(0, check.Result));
            Assert.DoesNotContain(arc.Trace, t => t is { Slot: C, ProgramStart: RockPc, Pc: 689, Opcode: 0x8b });
            Assert.Null(arc.EntityByRecord(RockChild));
            Assert.Empty(arc.SkippedOrExceeded);
            output.WriteLine($"Panel opened at {opened}, closed at {closed}, control checked at {arc.Frame}.");
        }
        finally
        {
            output.WriteLine($"Frame {arc.Frame}: {Dependencies(arc)}; HP {ArcRun.State.PlayerStats.Hp}.");
            foreach (var group in arc.Trace.GroupBy(t => (t.Slot, t.ProgramStart)))
            {
                var hits = group.GroupBy(t => (t.Pc, t.Opcode, t.Kind))
                    .Select(g => $"{g.Key.Opcode:X2} @{g.Key.Pc} {g.Key.Kind}: {g.Count()} hit(s), {g.First().Frame}..{g.Last().Frame}");
                output.WriteLine($"Slot {group.Key.Slot} root @{group.Key.ProgramStart}: {string.Join("; ", hits)}.");
            }
            foreach (var group in checks.GroupBy(check => check.Result))
            {
                output.WriteLine($"C:147 @670 result {group.Key}: {group.Count()} hit(s), {group.First().Tick}..{group.Last().Tick}.");
            }
        }
    }

    private static string Dependencies(ArcRun arc) =>
        $"G1714={IsFlagSet(MapFlag)}, T0={IsFlagSet(AreaFlag)}, record {MapChild}: {Describe(arc, MapChild)}, "
        + $"rock {Rock}: {Describe(arc, Rock)}, record {RockChild}: {Describe(arc, RockChild)}";

    private static bool IsFlagSet(uint id) => (ArcRun.State.GetFlag(id) & (1u << (int)(id & 31))) != 0;

    private static string Describe(ArcRun arc, int record) =>
        arc.EntityByRecord(record) is { } entity ? $"{entity.Status} at {Position(entity)}" : "absent";

    private static double Pixels(int fixedPoint) => fixedPoint / 65536d;

    private static (double X, double Y, double Z) Position(EntityScriptProxy entity) =>
        (Pixels(entity.PosX), Pixels(entity.PosY), Pixels(entity.PosZ));
}
