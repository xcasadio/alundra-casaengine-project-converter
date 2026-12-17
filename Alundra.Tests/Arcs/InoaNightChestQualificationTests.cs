#nullable enable
using System.Collections.Generic;
using System.IO;
using System.Linq;
using Alundra.Dialogues;
using Alundra.Entities;
using Alundra.Events;
using Alundra.Hero;
using Alundra.Session;
using Alundra.Tests.Audio;
using Alundra.Tests.Support;
using CasaEngine.Framework.Assets;
using CasaEngine.Framework.Assets.TileMap;
using Xunit;
using Control = Alundra.Session.GameState.PlayerControlBits;

namespace Alundra.Tests.Arcs;

[Collection(MusicPlayerSingletonCollection.Name)]
public sealed class InoaNightChestQualificationTests
{
    private const int A = ScriptHelper.ProgramALoad, B = ScriptHelper.ProgramBMap;
    private const int C = ScriptHelper.ProgramCTick, F = ScriptHelper.ProgramFInteract;
    private const int ChestRecord = 3, ChestProgram = 132, MeiaRecord = 0;
    private const int Producer = 36, Birth = 108, MeiaTick = 144, ChestA = 32, ChestF = 236;
    private const int Complete = 0x0073, StartMeia = 0x800a, MeiaDone = 0x800b;

    [Theory]
    [InlineData(false)]
    [InlineData(true)]
    public void Map290NativeChestMatchesLegacyAroundMeiasBirthAndOnRevisit(bool declineFirst)
    {
        var export = DialogueTestAssets.FindExportRoot();
        var (document, _) = DialogueTestAssets.LoadExportedMap(export, 290);
        Assert.Equal(Producer, document.EventCodesBTable[1]);
        Assert.Equal(MeiaTick, document.EventCodesCTable[1]);
        Assert.Equal(ChestA, document.EventCodesATable[ChestProgram & 0x7f]);
        Assert.Equal(ChestF, document.EventCodesFTable[ChestProgram & 0x7f]);
        Assert.Equal(new[] { 0x1a, 2, 0xff }, document.Codes[ChestA..(ChestA + 3)]);
        Assert.Equal(new[] { 0x2d, MeiaRecord }, document.Codes[Birth..(Birth + 2)]);
        Assert.Equal(new[] { 0x0d, 2, 0, 0xff }, document.Codes[ChestF..(ChestF + 4)]);
        var yarn = Path.Combine(export, "Dialogues", "Shared");
        Assert.Contains("title: Shared_S002", File.ReadLines(yarn + ".yarn"));
        var shared = DialogueTestAssets.LoadFromDisk(yarn + ".dialogue");
        Assert.Contains("Shared_S002", global::Yarn.Program.Parser.ParseFrom(shared.ProgramBytes).Nodes.Keys);
        Assert.True(shared.TryGetLineText("line:Shared_S002_p0", out _));

        var legacy = RunVisits(export, declineFirst, native: false);
        var native = RunVisits(export, declineFirst, native: true);
        AssertSameVisit(legacy.First, native.First);
        AssertSameVisit(legacy.Revisit, native.Revisit);
        Assert.Equal(legacy.PersistentFlags, native.PersistentFlags);
        Assert.Equal(legacy.Scene.BeforeBirth, native.Scene.BeforeBirth);
        Assert.Equal(legacy.Scene.AfterBirth, native.Scene.AfterBirth);
        Assert.Equal(legacy.Scene.States, native.Scene.States);
        Assert.Equal(legacy.Scene.Boxes, native.Scene.Boxes);
        Assert.Equal(legacy.Scene.Choices, native.Scene.Choices);
    }

    private static (Visit First, Visit Revisit, Scene Scene, int[] PersistentFlags) RunVisits(
        string export, bool declineFirst, bool native)
    {
        ChestTake before;
        Visit first;
        Scene scene;
        int[] carriedFlags;
        using (var arc = Enter(export, []))
        {
            arc.ConfigureImmediateDialogueDispatch(native);
            var chest = FindChest(arc);
            Assert.False(HasFlag(Complete));
            Assert.Null(arc.EntityByRecord(MeiaRecord));
            Assert.Null(arc.EntityByRecord(1));
            before = OpenChest(arc, chest, native);
            Assert.DoesNotContain(arc.Trace, t => t.Slot == B && t.ProgramStart == Producer);
            scene = ReplayScene(arc, chest, declineFirst);
            Assert.Same(chest, FindChest(arc));
            var after = OpenChest(arc, chest, native);
            Assert.Equal(before.Page, after.Page);
            carriedFlags = new[] { Complete }.Where(HasFlag).ToArray();
            Assert.Equal(new[] { Complete }, carriedFlags);
            first = CaptureVisit(arc, [before, after]);
        }

        using var revisit = Enter(export, carriedFlags);
        revisit.ConfigureImmediateDialogueDispatch(native);
        var revisitedChest = FindChest(revisit);
        Assert.True(HasFlag(Complete));
        Assert.False(HasFlag(StartMeia));
        Assert.False(HasFlag(MeiaDone));
        revisit.PlaceHero(852, 152, 32);
        revisit.RunUntil(() => revisit.Has(B, 141, 0xff), "the completed producer ends without the scene");
        Assert.Equal(new[] { 36, 141 }, revisit.Trace.Where(t => t.Slot == B && t.ProgramStart == Producer).Select(t => t.Pc));
        Assert.Equal(0u, ArcRun.State.PlayerControlFlags);
        Assert.Null(revisit.EntityByRecord(MeiaRecord));
        var reopened = OpenChest(revisit, revisitedChest, native);
        Assert.Equal(before.Page, reopened.Page);
        return (first, CaptureVisit(revisit, [reopened]), scene, carriedFlags);
    }

    private static Scene ReplayScene(ArcRun arc, EntityScriptProxy chest, bool declineFirst)
    {
        var director = DialogueDirector.Instance;
        int sceneStart = arc.Frame;
        Assert.False(HasFlag(StartMeia));
        Assert.False(HasFlag(MeiaDone));
        EntityScriptProxy? meia = null;
        (int X, int Y) birthPosition = default;
        var states = new List<SceneState>();
        var boxes = new List<(int Frame, uint Control, string? Page)>();
        long lastSerial = director.OpenSerial;
        arc.OnFrame = () =>
        {
            if (director.OpenSerial != lastSerial)
            {
                Assert.Equal(lastSerial + 1, director.OpenSerial);
                boxes.Add((arc.Frame - 1, ArcRun.State.PlayerControlFlags, director.CurrentLineForTests?.Text));
                lastSerial = director.OpenSerial;
            }
        };
        arc.OnInstruction = t =>
        {
            if (t is { Slot: B, ProgramStart: Producer, Pc: 49 or Birth or 112 or 133 or 135 or 137 or 140 }
                or { Slot: C, ProgramStart: MeiaTick, Pc: 147 or 173 or 191 or 199 or 208 or 231, Opcode: 0x06 or 0x0d or 0x05 })
            {
                var actor = arc.EntityByRecord(MeiaRecord);
                states.Add(new SceneState(t.Frame, t.Pc, Position(arc.Hero),
                    actor == null ? null : Position(actor), actor?.Status, ArcRun.State.PlayerControlFlags,
                    HasFlag(StartMeia), HasFlag(MeiaDone), HasFlag(Complete)));
            }

            switch (t)
            {
                case { Slot: B, ProgramStart: Producer, Pc: 49, Opcode: 0x10 }:
                    Assert.Equal((960, 152, 32), (arc.Hero.PosX >> 16, arc.Hero.PosY >> 16, arc.Hero.PosZ >> 16));
                    break;
                case { Slot: B, ProgramStart: Producer, Pc: Birth, Opcode: 0x2d }:
                    Assert.Null(meia);
                    meia = Assert.IsType<EntityScriptProxy>(arc.EntityByRecord(MeiaRecord));
                    Assert.Equal(0x12e, meia.SpriteType);
                    Assert.Equal(129, meia.ProgramIndexes[C]);
                    Assert.True(meia.JoinsBirthTick);
                    Assert.NotNull(meia.RenderProjection);
                    Assert.Equal(Control.ControlLocked, ArcRun.State.PlayerControlFlags);
                    birthPosition = (meia.PosX, meia.PosY);
                    break;
                case { Slot: B, ProgramStart: Producer, Pc: 112, Opcode: 0x05 }:
                    Assert.True(HasFlag(StartMeia));
                    break;
                case { Slot: C, ProgramStart: MeiaTick, Pc: 147, Opcode: 0x06 }:
                    Assert.False(HasFlag(StartMeia));
                    break;
                case { Slot: B, ProgramStart: Producer, Pc: 137, Opcode: 0x05 }:
                    Assert.True(HasFlag(Complete));
                    Assert.Equal(Control.ControlLocked, ArcRun.State.PlayerControlFlags);
                    break;
            }
        };
        arc.PlaceHero(852, 152, 32);
        arc.RunUntil(() => arc.Has(B, 49, 0x10), "the scene locks control");
        Assert.Null(arc.EntityByRecord(MeiaRecord));
        var beforeBirth = AssertNoTakeWhileLocked(arc, chest);
        arc.RunUntilPressingTheButtonOnEveryDialogueFrame(() => meia is not null, "B creates Meia");
        Assert.Same(meia, Assert.Single(arc.Entities, e => e.EntityRefId == MeiaRecord));
        var afterBirth = AssertNoTakeWhileLocked(arc, chest);

        var choices = new List<int>();
        while (!arc.Has(B, 140, 0x11))
        {
            if (arc.Frame >= arc.Spec.FrameLimit)
            {
                Assert.Fail(arc.StuckMessage("Meia signals B and the scene returns control"));
            }
            var choice = director.ChoiceBoxForTests;
            if (choice.AcceptsInputThisPass)
            {
                int wanted = declineFirst && choices.Count == 0 ? 1 : 0;
                arc.LetGoOfTheDialogueButton();
                if (choice.Selection != wanted)
                {
                    arc.Press(wanted == 1 ? PadState.Right : PadState.Left);
                    arc.RunUntil(() => choice.Selection == wanted, "the pad moves the choice cursor");
                }

                arc.Press(PadState.Cross);
                arc.RunUntil(() => !choice.AcceptsInputThisPass, "Cross confirms the choice");
                Assert.Equal(wanted + 1, choice.ResultAtPress);
                choices.Add(wanted);
                continue;
            }

            arc.OneFrameWithTheDialogueButton();
        }

        arc.LetGoOfTheDialogueButton();
        arc.OnInstruction = null;
        arc.OnFrame = null;
        Assert.Equal(declineFirst ? [1, 0] : new[] { 0 }, choices);
        Assert.Equal(declineFirst ? [191, 199] : new[] { 199 },
            arc.Trace.Where(t => t.Slot == C && t.Pc is 191 or 199).Select(t => t.Pc));
        Assert.NotEqual(birthPosition, (meia!.PosX, meia.PosY));
        Assert.True(arc.Has(B, 112, 0x05));
        Assert.True(arc.Has(C, 147, 0x06));
        Assert.True(arc.Has(C, 231, 0x05));
        Assert.True(HasFlag(MeiaDone));
        Assert.True(arc.Has(B, 133, 0x2e));
        Assert.True(arc.Has(B, 135, 0x2e));
        Assert.True(arc.Has(B, 137, 0x05));
        Assert.True(HasFlag(Complete));
        Assert.Null(arc.EntityByRecord(MeiaRecord));
        Assert.DoesNotContain(arc.Trace, t => t.Frame >= sceneStart && t.Slot == F);
        Assert.Equal(0u, ArcRun.State.PlayerControlFlags);
        return new Scene(beforeBirth, afterBirth, states.ToArray(), boxes.ToArray(), choices.ToArray());
    }

    private static LockedPress AssertNoTakeWhileLocked(ArcRun arc, EntityScriptProxy chest)
    {
        Assert.Equal(Control.ControlLocked, ArcRun.State.PlayerControlFlags);
        Assert.NotSame(chest, arc.Hero.XCollisionEntity);
        var latch = ArcRun.State.InteractLatchEntity;
        int slot = chest.MapEventProgramId;
        int frame = arc.Frame;
        var position = Position(arc.Hero);
        arc.Press(PadState.Square);
        Assert.Same(latch, ArcRun.State.InteractLatchEntity);
        Assert.Equal(slot, chest.MapEventProgramId);
        Assert.DoesNotContain(arc.Trace, t => t.Frame == frame && t.Slot == F);
        return new LockedPress(frame, position, latch?.EntityRefId, slot);
    }

    private static ChestTake OpenChest(ArcRun arc, EntityScriptProxy chest, bool native)
    {
        Assert.Equal(0u, ArcRun.State.PlayerControlFlags);
        arc.PlaceHero((chest.PosX >> 16) - 11, (chest.PosY >> 16) + 30, chest.PosZ >> 16);
        int blocks = arc.Hero.EntityBlockCount;
        arc.HoldDirections(PadState.Up);
        for (int tick = 0; tick < 30 && !ReferenceEquals(arc.Hero.XCollisionEntity, chest); tick++)
        {
            arc.OneFrame();
        }

        arc.ReleaseDirections();
        Assert.Same(chest, arc.Hero.XCollisionEntity);
        Assert.True(arc.Hero.EntityBlockCount > blocks);
        var director = DialogueDirector.Instance;
        long serial = director.OpenSerial;
        uint direction = chest.TargetDirection;
        Assert.NotEqual(direction,
            ScriptHelper.GetDirectionToTarget(arc.Hero.PosX - chest.PosX, arc.Hero.PosY - chest.PosY));
        int frame = arc.Frame;
        var contact = Position(arc.Hero);
        int contactBlocks = arc.Hero.EntityBlockCount - blocks;
        arc.Press(PadState.Square);
        Assert.Same(chest, ArcRun.State.InteractLatchEntity);
        Assert.Equal(F, chest.MapEventProgramId);
        Assert.Null(chest.LogicEntity);
        Assert.Equal(native ? [] : [(ChestF, ChestF, 0x0d), (ChestF, ChestF + 3, 0xff)],
            arc.Trace.Where(t => t.Frame == frame && t.Slot == F).Select(t => (t.ProgramStart, t.Pc, t.Opcode)));
        Assert.Equal(direction, chest.TargetDirection);
        Assert.Equal(serial + 1, director.OpenSerial);
        Assert.Equal(Control.MenuOpen, ArcRun.State.PlayerControlFlags);
        var page = director.CurrentLineForTests?.Text;
        Assert.False(string.IsNullOrEmpty(page));
        arc.RunUntilPressingTheButtonOnEveryDialogueFrame(() => !director.IsOpen, "the chest menu closes from the pad");
        int closed = arc.Frame;
        arc.OneFrame();
        Assert.False(director.IsOpen);
        Assert.Equal(serial + 1, director.OpenSerial);
        Assert.Equal(0u, ArcRun.State.PlayerControlFlags);
        return new ChestTake(frame, closed, chest.EntityRefId, contact, contactBlocks, direction, page);
    }

    private static Visit CaptureVisit(ArcRun arc, ChestTake[] takes)
    {
        Assert.Empty(arc.SkippedOrExceeded);
        Assert.Equal(new[] { (ChestA, 0x1a), (ChestA + 2, 0xff) },
            arc.Trace.Where(t => t.Slot == A && t.ProgramStart == ChestA).Select(t => (t.Pc, t.Opcode)));
        bool IsChestF(ArcInstruction t) => t.Slot == F && t.ProgramStart == ChestF;
        bool IsTakeFrame(ArcInstruction t) => takes.Any(take => t.Frame == t.Frame);
        Assert.DoesNotContain(arc.Trace, t => IsChestF(t) && !IsTakeFrame(t));
        return new Visit(takes, arc.Frame, arc.Runner.ScriptRunCount,
            arc.Trace.Where(t => !(IsChestF(t) && IsTakeFrame(t))).ToArray());
    }

    private static void AssertSameVisit(Visit legacy, Visit native)
    {
        Assert.Equal((legacy.Frame, legacy.ScriptRuns), (native.Frame, native.ScriptRuns));
        Assert.Equal(legacy.Takes, native.Takes);
        Assert.Equal(legacy.RemainingTrace, native.RemainingTrace);
    }

    private sealed record Visit(ChestTake[] Takes, int Frame, int ScriptRuns, ArcInstruction[] RemainingTrace);
    private sealed record ChestTake(int Frame, int ClosedFrame, int Owner, (int X, int Y, int Z) Contact,
        int ContactBlocks, uint Direction, string Page);
    private sealed record LockedPress(int Frame, (int X, int Y, int Z) Position, int? Latch, int Slot);
    private sealed record SceneState(int Frame, int Pc, (int X, int Y, int Z) Hero, (int X, int Y, int Z)? Meia,
        EntityStatus? Status, uint Control, bool StartMeia, bool MeiaDone, bool Complete);
    private sealed record Scene(LockedPress BeforeBirth, LockedPress AfterBirth, SceneState[] States,
        (int Frame, uint Control, string? Page)[] Boxes, int[] Choices);

    private static (int X, int Y, int Z) Position(EntityScriptProxy entity) => (entity.PosX, entity.PosY, entity.PosZ);

    private static EntityScriptProxy FindChest(ArcRun arc)
    {
        var chest = Assert.IsType<EntityScriptProxy>(arc.EntityByRecord(ChestRecord));
        Assert.Equal(ChestProgram, chest.ProgramIndexes[A]);
        Assert.Equal(ChestProgram, chest.ProgramIndexes[F]);
        Assert.Equal(227, chest.SpriteType);
        Assert.NotNull(chest.RenderProjection);
        Assert.Equal(EntityFlags.Collidable | EntityFlags.InteractRequiresButton,
            chest.Flags & (EntityFlags.Collidable | EntityFlags.InteractRequiresButton));
        return chest;
    }

    private static bool HasFlag(int flag) => (ArcRun.State.GetFlag((uint)flag) & (1u << (flag & 31))) != 0;

    private static ArcRun Enter(string export, int[] flags) =>
        new(new ArcSpec("InoaNight-Chest", "Inoa", "Inoa (inner, night)-290", flags,
            0, 0, 0, 4500, RealController: true, Prefabs: true,
            Arrival: new ArcArrival(168 << 16, 136 << 16, 16 << 16, GameState.ResetAnimationId, 0)),
            beforeInitialize: world =>
                world.Game!.AssetContentManager.RegisterAssetLoader(typeof(TileSetData), new AssetLoader<TileSetData>()),
            exportRoot: export);
}
