#nullable enable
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
    private const int B = ScriptHelper.ProgramBMap, C = ScriptHelper.ProgramCTick, F = ScriptHelper.ProgramFInteract;
    private const int ChestRecord = 3, ChestProgram = 132, MeiaRecord = 0;
    private const int Producer = 36, Birth = 108, MeiaTick = 144, ChestF = 236;
    private const int Complete = 0x0073, StartMeia = 0x800a, MeiaDone = 0x800b;

    [Fact]
    public void Map290ChestStaysInterpretedAroundMeiasBirthAndOnRevisit()
    {
        var export = DialogueTestAssets.FindExportRoot();
        var (document, _) = DialogueTestAssets.LoadExportedMap(export, 290);
        Assert.Equal(Producer, document.EventCodesBTable[1]);
        Assert.Equal(MeiaTick, document.EventCodesCTable[1]);
        Assert.Equal(ChestF, document.EventCodesFTable[ChestProgram & 0x7f]);
        Assert.Equal(new[] { 0x2d, MeiaRecord }, document.Codes[Birth..(Birth + 2)]);
        Assert.Equal(new[] { 0x0d, 2, 0, 0xff }, document.Codes[ChestF..(ChestF + 4)]);
        var yarn = Path.Combine(export, "Dialogues", "Shared");
        Assert.Contains("title: Shared_S002", File.ReadLines(yarn + ".yarn"));
        var shared = DialogueTestAssets.LoadFromDisk(yarn + ".dialogue");
        Assert.Contains("Shared_S002", global::Yarn.Program.Parser.ParseFrom(shared.ProgramBytes).Nodes.Keys);
        Assert.True(shared.TryGetLineText("line:Shared_S002_p0", out _));

        string page;
        int[] carriedFlags;
        using (var arc = Enter(export, []))
        {
            var chest = FindChest(arc);
            Assert.False(HasFlag(Complete));
            Assert.Null(arc.EntityByRecord(MeiaRecord));
            Assert.Null(arc.EntityByRecord(1));
            page = OpenChest(arc, chest);
            Assert.DoesNotContain(arc.Trace, t => t.Slot == B && t.ProgramStart == Producer);
            ReplayScene(arc, chest);
            Assert.Same(chest, FindChest(arc));
            Assert.Equal(page, OpenChest(arc, chest));
            carriedFlags = new[] { Complete }.Where(HasFlag).ToArray();
            Assert.Equal(new[] { Complete }, carriedFlags);
            Assert.Empty(arc.SkippedOrExceeded);
        }

        using var revisit = Enter(export, carriedFlags);
        var revisitedChest = FindChest(revisit);
        Assert.True(HasFlag(Complete));
        Assert.False(HasFlag(StartMeia));
        Assert.False(HasFlag(MeiaDone));
        revisit.PlaceHero(852, 152, 32);
        revisit.RunUntil(() => revisit.Has(B, 141, 0xff), "the completed producer ends without the scene");
        Assert.Equal(new[] { 36, 141 }, revisit.Trace.Where(t => t.Slot == B && t.ProgramStart == Producer).Select(t => t.Pc));
        Assert.Equal(0u, ArcRun.State.PlayerControlFlags);
        Assert.Null(revisit.EntityByRecord(MeiaRecord));
        Assert.Equal(page, OpenChest(revisit, revisitedChest));
        Assert.Empty(revisit.SkippedOrExceeded);
    }

    private static void ReplayScene(ArcRun arc, EntityScriptProxy chest)
    {
        var director = DialogueDirector.Instance;
        int sceneStart = arc.Frame;
        Assert.False(HasFlag(StartMeia));
        Assert.False(HasFlag(MeiaDone));
        EntityScriptProxy? meia = null;
        (int X, int Y) birthPosition = default;
        arc.OnInstruction = t =>
        {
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
        AssertNoTakeWhileLocked(arc, chest);
        arc.RunUntilPressingTheButtonOnEveryDialogueFrame(() => meia is not null, "B creates Meia");
        Assert.Same(meia, Assert.Single(arc.Entities, e => e.EntityRefId == MeiaRecord));
        AssertNoTakeWhileLocked(arc, chest);

        bool answered = false;
        while (!arc.Has(B, 140, 0x11))
        {
            if (arc.Frame >= arc.Spec.FrameLimit)
            {
                Assert.Fail(arc.StuckMessage("Meia signals B and the scene returns control"));
            }
            if (!answered && director.ChoicesForTests.Count == 2)
            {
                Assert.True(director.SelectChoiceForTests(0));
                answered = true;
            }

            arc.OneFrameWithTheDialogueButton();
        }

        arc.LetGoOfTheDialogueButton();
        arc.OnInstruction = null;
        Assert.True(answered);
        Assert.True(arc.Has(C, 199, 0x0d));
        Assert.DoesNotContain(arc.Trace, t => t.Slot == C && t.Pc == 191);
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
    }

    private static void AssertNoTakeWhileLocked(ArcRun arc, EntityScriptProxy chest)
    {
        Assert.Equal(Control.ControlLocked, ArcRun.State.PlayerControlFlags);
        Assert.NotSame(chest, arc.Hero.XCollisionEntity);
        var latch = ArcRun.State.InteractLatchEntity;
        int slot = chest.MapEventProgramId;
        int frame = arc.Frame;
        arc.Press(PadState.Square);
        Assert.Same(latch, ArcRun.State.InteractLatchEntity);
        Assert.Equal(slot, chest.MapEventProgramId);
        Assert.DoesNotContain(arc.Trace, t => t.Frame == frame && t.Slot == F);
    }

    private static string OpenChest(ArcRun arc, EntityScriptProxy chest)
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
        arc.Press(PadState.Square);
        Assert.Same(chest, ArcRun.State.InteractLatchEntity);
        Assert.Equal(F, chest.MapEventProgramId);
        Assert.Null(chest.LogicEntity);
        Assert.Equal(new[] { (ChestF, ChestF, 0x0d), (ChestF, ChestF + 3, 0xff) },
            arc.Trace.Where(t => t.Frame == frame && t.Slot == F).Select(t => (t.ProgramStart, t.Pc, t.Opcode)));
        Assert.Equal(direction, chest.TargetDirection);
        Assert.Equal(serial + 1, director.OpenSerial);
        Assert.Equal(Control.MenuOpen, ArcRun.State.PlayerControlFlags);
        var page = director.CurrentLineForTests?.Text;
        Assert.False(string.IsNullOrEmpty(page));
        arc.RunUntilPressingTheButtonOnEveryDialogueFrame(() => !director.IsOpen, "the chest menu closes from the pad");
        arc.OneFrame();
        Assert.False(director.IsOpen);
        Assert.Equal(serial + 1, director.OpenSerial);
        Assert.Equal(0u, ArcRun.State.PlayerControlFlags);
        return page;
    }

    private static EntityScriptProxy FindChest(ArcRun arc)
    {
        var chest = Assert.IsType<EntityScriptProxy>(arc.EntityByRecord(ChestRecord));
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
