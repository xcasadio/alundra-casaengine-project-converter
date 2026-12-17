#nullable enable
using System.IO;
using System.Linq;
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
using CasaEngine.Framework.Scene.Entities.Components;
using Xunit;
using Xunit.Abstractions;
using Control = Alundra.Session.GameState.PlayerControlBits;

namespace Alundra.Tests.Arcs;

[Collection(MusicPlayerSingletonCollection.Name)]
public sealed class InoaChestApproachTests(ITestOutputHelper output)
{
    private const int A = ScriptHelper.ProgramALoad, B = ScriptHelper.ProgramBMap;
    private const int C = ScriptHelper.ProgramCTick, F = ScriptHelper.ProgramFInteract;
    private const int Chest = 11, LoadPc = 24, ProducerPc = 28, ChestPc = 224;
    private const int X = 180, Y = 136, Z = 16, ApproachBudget = 12;

    [Fact]
    public void Map272ChestNativeMatchesLegacyOnTheSouthPadRoute()
    {
        var legacy = ReplaySouth(native: false);
        legacy.AssertMatches(ReplaySouth(native: true));
    }

    private Inoa272DispatchComparison.Visit ReplaySouth(bool native)
    {
        var export = DialogueTestAssets.FindExportRoot();
        var (document, _) = DialogueTestAssets.LoadExportedMap(export, 272);
        Assert.Equal(LoadPc, document.EventCodesATable[1]);
        Assert.Equal(ProducerPc, document.EventCodesBTable[1]);
        Assert.Equal(new[] { 136, 188 }, document.EventCodesCTable[1..3]);
        Assert.Equal(ChestPc, document.EventCodesFTable[1]);
        Assert.Equal(new[] { 0x1a, 2, 0xff }, document.Codes[LoadPc..(LoadPc + 3)]);
        Assert.Equal(new[] { 0x30, 75, 0 }, document.Codes[ProducerPc..(ProducerPc + 3)]);
        Assert.Equal(new[] { 0x2d, 0, 0, 0x05, 0, 0x80 }, document.Codes[71..77]);
        Assert.Equal(new[] { 0x2d, 1, 0, 0x05, 2, 0x80 }, document.Codes[83..89]);
        Assert.Equal(new[] { 0x36, 0, 0x80 }, document.Codes[136..139]);
        Assert.Equal(new[] { 0x36, 2, 0x80 }, document.Codes[188..191]);
        Assert.Equal(new[] { 0x0d, 9, 0, 0xff }, document.Codes[ChestPc..(ChestPc + 4)]);
        var shared = Path.Combine(export, "Dialogues", "Shared");
        Assert.Contains("title: Shared_S009", File.ReadLines(shared + ".yarn"));
        var asset = DialogueTestAssets.LoadFromDisk(shared + ".dialogue");
        Assert.Contains("Shared_S009", global::Yarn.Program.Parser.ParseFrom(asset.ProgramBytes).Nodes.Keys);
        Assert.True(asset.TryGetLineText("line:Shared_S009_p0", out var rawPage));
        var page = DialogueCapturePresenter.ToFont3Text(YarnLineTextParser.Parse(rawPage));
        Assert.False(string.IsNullOrEmpty(page));

        using var arc = new ArcRun(new ArcSpec("Inoa272-Chest", "Inoa", "Inoa (inner)-272", [],
            0, 0, 0, 600, RealController: true, Prefabs: true,
            Arrival: new ArcArrival(X << 16, Y << 16, Z << 16, GameState.ResetAnimationId, 0)),
            beforeInitialize: world =>
                world.Game!.AssetContentManager.RegisterAssetLoader(typeof(TileSetData), new AssetLoader<TileSetData>()),
            exportRoot: export);
        arc.ConfigureImmediateDialogueDispatch(native);
        var chest = Assert.IsType<EntityScriptProxy>(arc.EntityByRecord(Chest));
        Assert.Equal((129, 129), (chest.ProgramIndexes[A], chest.ProgramIndexes[F]));
        Assert.Equal(227, chest.SpriteType);
        Assert.NotNull(chest.RenderProjection);
        Assert.Equal((X, Y, Z), Position(arc.Hero));
        Assert.Equal((180, 120, 16), Position(chest));
        Assert.Equal(EntityStatus.Loaded, chest.Status);
        Assert.Null(arc.Hero.XCollisionEntity);
        Assert.Null(ArcRun.State.InteractLatchEntity);
        Assert.Equal(0u, ArcRun.State.PlayerControlFlags);
        var controller = Assert.IsType<CharacterControllerComponent>(arc.Hero.Controller);
        var director = DialogueDirector.Instance;
        Assert.False(director.IsOpen);
        long serial = director.OpenSerial;
        int blocksBefore = arc.Hero.EntityBlockCount;
        output.WriteLine($"Arrival: hero {Position(arc.Hero)}, chest {Position(chest)}. {Dependencies(arc)}.");

        try
        {
            AssertProducersDormant(arc);
            arc.OnFrame = () => AssertProducersDormant(arc);
            var comparison = new Inoa272DispatchComparison(arc);
            arc.HoldDirections(PadState.Up);
            for (int tick = 0; tick < ApproachBudget; tick++)
            {
                arc.OneFrame();
                var motion = controller.LastContact;
                output.WriteLine($"Sample {arc.Frame}: hero {Position(arc.Hero)}, terrain {Pixels(arc.Hero.TerrainHeight)}, "
                    + $"floor {Pixels(arc.Hero.FloorHeight)}, facing {arc.Hero.TargetDirection}, control 0x{ArcRun.State.PlayerControlFlags:X}, "
                    + $"contact {arc.Hero.XCollisionEntity?.EntityRefId}, latch {ArcRun.State.InteractLatchEntity?.EntityRefId}, "
                    + $"requested ({motion.RequestedH1Amount}, {motion.RequestedH2Amount}), "
                    + $"actual ({motion.ActualH1Amount}, {motion.ActualH2Amount}), curtailed ({motion.H1Curtailed}, {motion.H2Curtailed}).");
                if (arc.Hero.XCollisionEntity is not null || motion.H1Curtailed || motion.H2Curtailed
                    || ArcRun.State.PlayerControlFlags != 0 || director.IsOpen)
                {
                    break;
                }
            }

            arc.ReleaseDirections();
            Assert.Equal(2, arc.Frame);
            Assert.Same(chest, arc.Hero.XCollisionEntity);
            Assert.Equal(blocksBefore + 1, arc.Hero.EntityBlockCount);
            Assert.Same(chest.OwnerEntity, controller.LastContact.H2Obstacle);
            Assert.False(controller.LastContact.H1Curtailed);
            Assert.True(controller.LastContact.H2Curtailed);
            Assert.Equal((180, 135, 16), Position(arc.Hero));
            Assert.Equal(16u, arc.Hero.TargetDirection);
            Assert.Equal(0u, ArcRun.State.PlayerControlFlags);
            Assert.False(director.IsOpen);
            Assert.Null(ArcRun.State.InteractLatchEntity);
            Assert.DoesNotContain(arc.Trace, step => step.Slot == F);
            Assert.Equal(EntityStatus.Normal, chest.Status);
            Assert.Equal(2u, chest.TargetAnimationId);
            int opened = arc.Frame;
            uint direction = chest.TargetDirection;
            Assert.Equal(0u, direction);
            arc.Press(PadState.Square);
            Assert.Same(chest, ArcRun.State.InteractLatchEntity);
            Assert.Equal(F, chest.MapEventProgramId);
            Assert.True(director.IsOpen);
            Assert.Equal(serial + 1, director.OpenSerial);
            Assert.Equal(page, director.CurrentLineForTests?.Text);
            Assert.Equal(Control.MenuOpen, ArcRun.State.PlayerControlFlags);
            Assert.Equal(0u, ArcRun.State.PlayerControlFlags & Control.MessageBox);
            Assert.Equal(direction, chest.TargetDirection);

            arc.RunUntilPressingTheButtonOnEveryDialogueFrame(() => !director.IsOpen, "the map 272 chest menu closes from the pad");
            int closed = arc.Frame;
            Assert.Equal(150, closed);
            arc.OneFrame();
            Assert.Equal(0u, ArcRun.State.PlayerControlFlags);
            int yBeforeRetreat = arc.Hero.PosY;
            arc.HoldDirections(PadState.Down);
            arc.OneFrame();
            arc.ReleaseDirections();
            Assert.True(arc.Hero.PosY > yBeforeRetreat, "Down must move the hero away after the menu closes.");
            Assert.Equal(152, arc.Frame);
            Assert.False(director.IsOpen);
            Assert.Equal(serial + 1, director.OpenSerial);
            Assert.Equal(direction, chest.TargetDirection);
            Assert.Equal(0u, ArcRun.State.PlayerControlFlags);
            Assert.Equal(new[] { (0, LoadPc, 0x1a), (0, LoadPc + 2, 0xff) },
                arc.Trace.Where(t => t is { Slot: A, ProgramStart: LoadPc }).Select(t => (t.Frame, t.Pc, t.Opcode)));
            Assert.DoesNotContain(arc.Trace, t => t is { Slot: B, ProgramStart: ProducerPc }
                or { Slot: C, ProgramStart: 136 or 188 });
            Assert.Empty(arc.SkippedOrExceeded);
            output.WriteLine($"Chest opened at tick {opened}, direction {direction}, closed at sample {closed}, "
                + $"Down moves the hero to {Position(arc.Hero)} at sample {arc.Frame}.");
            return comparison.CaptureTake(opened, native);
        }
        finally
        {
            output.WriteLine($"After sample {arc.Frame}: {Dependencies(arc)}.");
            foreach (var root in arc.Trace.GroupBy(step => (step.Slot, step.ProgramStart)))
            {
                output.WriteLine($"Slot {root.Key.Slot} root @{root.Key.ProgramStart}: "
                    + string.Join("; ", root.GroupBy(step => (step.Pc, step.Opcode))
                        .Select(g => $"{g.Key.Opcode:X2} @{g.Key.Pc} ({g.Count()} hit(s), ticks {g.First().Frame}..{g.Last().Frame})")));
            }
        }
    }

    private static double Pixels(int fixedPoint) => fixedPoint / 65536d;

    private static (double X, double Y, double Z) Position(EntityScriptProxy entity) =>
        (Pixels(entity.PosX), Pixels(entity.PosY), Pixels(entity.PosZ));

    private static void AssertProducersDormant(ArcRun arc)
    {
        Assert.Null(arc.EntityByRecord(0));
        Assert.Null(arc.EntityByRecord(1));
        Assert.False(HasFlag(75));
        Assert.False(HasFlag(0x8000));
        Assert.False(HasFlag(0x8002));
    }

    private static string Dependencies(ArcRun arc) =>
        $"G75={HasFlag(75)}, T0={HasFlag(0x8000)}, T2={HasFlag(0x8002)}, "
        + $"record 0: {Describe(arc, 0)}, record 1: {Describe(arc, 1)}, record {Chest}: {Describe(arc, Chest)}";

    private static bool HasFlag(uint id) => (ArcRun.State.GetFlag(id) & (1u << (int)(id & 31))) != 0;

    private static string Describe(ArcRun arc, int record) =>
        arc.EntityByRecord(record) is { } entity
            ? $"{entity.Status} at {Position(entity)} (animation {entity.TargetAnimationId}, direction {entity.TargetDirection})" : "absent";
}
