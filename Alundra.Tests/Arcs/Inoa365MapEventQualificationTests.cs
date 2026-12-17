#nullable enable
using System.Collections.Generic;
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
using CasaEngine.Framework.Dialogue.Assets;
using CasaEngine.Framework.Dialogue.Yarn;
using CasaEngine.Framework.Scene.Entities.Components;
using Xunit;
using Xunit.Abstractions;
using Control = Alundra.Session.GameState.PlayerControlBits;

namespace Alundra.Tests.Arcs;

[Collection(MusicPlayerSingletonCollection.Name)]
public sealed class Inoa365MapEventQualificationTests(ITestOutputHelper output)
{
    private const int A = ScriptHelper.ProgramALoad, B = ScriptHelper.ProgramBMap;
    private const int C = ScriptHelper.ProgramCTick, F = ScriptHelper.ProgramFInteract;
    private const int EntryBudget = 12, SceneBudget = 3000;
    private const int MapPc = 68, AreaPc = 75, LockPc = 87, CompletePc = 169, ReleasePc = 172, EndPc = 175;
    private static readonly int[] Children = [1, 3, 4];

    [Fact]
    public void Map365SouthwardPadEntersTheLegacyLockedScene()
    {
        var export = DialogueTestAssets.FindExportRoot();
        var (document, _) = DialogueTestAssets.LoadExportedMap(export, 365);
        Assert.Equal(MapPc, document.EventCodesBTable[1]);
        Assert.Equal(new[] { 0x3b, 5, 5, 18, 18, 1, 1 }, document.Codes[AreaPc..(AreaPc + 7)]);

        using var arc = new ArcRun(new ArcSpec("Inoa365-B", "Inoa", "Inoa (inner)-365", [],
            0, 0, 0, EntryBudget + SceneBudget, RealController: true, Prefabs: true,
            Arrival: new ArcArrival(132 << 16, 280 << 16, 16 << 16, GameState.ResetAnimationId, 0)),
            beforeInitialize: world =>
                world.Game!.AssetContentManager.RegisterAssetLoader(typeof(TileSetData), new AssetLoader<TileSetData>()),
            exportRoot: export);
        var field = arc.Proxy.CollisionField;
        Assert.NotNull(field);
        foreach (int row in new[] { 17, 18 })
        {
            Assert.True(field.TryReadBinaryCell(5, row, out int height, out int walkability));
            Assert.Equal((1, 0), (height, walkability));
        }

        Assert.Equal((132d, 280d, 16d), Position(arc.Hero));
        Assert.Equal((5, 17, 1), Tile(arc.Hero));
        Assert.False(HasFlag(240));
        Assert.Equal(0u, Relays());
        Assert.Equal(0u, ArcRun.State.PlayerControlFlags);
        Assert.All(Children, record => Assert.Null(arc.EntityByRecord(record)));
        var actor = Assert.IsType<EntityScriptProxy>(arc.EntityByRecord(0));
        var neighbor = Assert.IsType<EntityScriptProxy>(arc.EntityByRecord(2));
        var chest = Assert.IsType<EntityScriptProxy>(arc.EntityByRecord(6));
        Assert.Equal((130, 129), (actor.ProgramIndexes[A], actor.ProgramIndexes[C]));
        Assert.Equal((129, 130, 129), (neighbor.ProgramIndexes[A], neighbor.ProgramIndexes[C], neighbor.ProgramIndexes[F]));
        Assert.Equal(130, chest.ProgramIndexes[F]);
        var controller = Assert.IsType<CharacterControllerComponent>(arc.Hero.Controller);
        var director = DialogueDirector.Instance;
        Assert.False(director.IsOpen);
        long serial = director.OpenSerial;
        var children = new Dictionary<int, EntityScriptProxy>();
        var normal = new Dictionary<int, int>();
        var gone = new Dictionary<int, int>();
        var flagWrites = new List<(int Tick, int Pc, uint Relays, bool G240)>();
        var openings = new List<(int Sample, uint Control, string? Page)>();
        arc.OnInstruction = step =>
        {
            if (step.Opcode is 0x05 or 0x06)
            {
                flagWrites.Add((step.Frame, step.Pc, Relays(), HasFlag(240)));
            }

            switch (step)
            {
                case { Slot: B, ProgramStart: MapPc, Pc: 85, Opcode: 0x00 }:
                    Assert.Equal((6, (5, 18, 1)), (step.Frame, Tile(arc.Hero)));
                    Assert.Equal((132d, 288.9375d, 16d), Position(arc.Hero));
                    break;
                case { Slot: B, ProgramStart: MapPc, Pc: LockPc, Opcode: 0x10 }:
                    Assert.Equal((7, (5, 18, 1)), (step.Frame, Tile(arc.Hero)));
                    Assert.Equal((132d, 290.5625d, 16d), Position(arc.Hero));
                    Assert.False(HasFlag(240));
                    Assert.Equal(Control.ControlLocked, ArcRun.State.PlayerControlFlags);
                    break;
                case { Slot: B, ProgramStart: MapPc, Pc: CompletePc, Opcode: 0x05 }:
                    Assert.True(HasFlag(240));
                    Assert.Equal(Control.ControlLocked, ArcRun.State.PlayerControlFlags);
                    break;
                case { Slot: B, ProgramStart: MapPc, Pc: ReleasePc, Opcode: 0x11 }:
                    Assert.True(HasFlag(240));
                    Assert.Equal(0u, ArcRun.State.PlayerControlFlags);
                    break;
                case { Slot: B, ProgramStart: MapPc, Pc: 135, Opcode: 0x2d }:
                    ObserveBirth(1, (228, 168, 32));
                    break;
                case { Slot: C, ProgramStart: 176, Pc: 294, Opcode: 0x2d }:
                    ObserveBirth(3, (228, 144, 32));
                    break;
                case { Slot: C, ProgramStart: 176, Pc: 323, Opcode: 0x2d }:
                    ObserveBirth(4, (108, 232, 16));
                    break;
                case { Slot: B, ProgramStart: MapPc, Pc: 152, Opcode: 0x2e }:
                    ObserveDestruction(1);
                    break;
                case { Slot: C, ProgramStart: 176, Pc: 309, Opcode: 0x2e }:
                    ObserveDestruction(3);
                    break;
                case { Slot: C, ProgramStart: 176, Pc: 361, Opcode: 0x2e }:
                    ObserveDestruction(4);
                    break;
                case { Slot: C, ProgramStart: 176, Pc: 366, Opcode: 0x19 }:
                    Assert.Same(actor, arc.EntityByRecord(0));
                    Assert.Equal(EntityStatus.Deactivated, actor.Status);
                    break;
                case { Slot: B, ProgramStart: MapPc, Pc: 105 }:
                    AssertScriptStop(step, arc.Hero, null);
                    break;
                case { Slot: B, ProgramStart: MapPc, Pc: 146 }:
                    AssertScriptStop(step, arc.Hero, children[1]);
                    break;
                case { Slot: C, ProgramStart: 176, Pc: 301 }:
                    AssertScriptStop(step, actor, children[3]);
                    break;
                case { Slot: C, ProgramStart: 176, Pc: 356 }:
                    AssertScriptStop(step, actor, children[4]);
                    break;
                case { Slot: C, ProgramStart: 372, Pc: 403 }:
                    AssertScriptStop(step, neighbor, children[3]);
                    break;
            }
        };
        arc.OnFrame = () =>
        {
            Assert.Null(ArcRun.State.InteractLatchEntity);
            Assert.False(HasFlag(0x8064));
            foreach (int record in Children)
            {
                var child = arc.EntityByRecord(record);
                if (child is not null)
                {
                    Assert.Same(children[record], child);
                    Assert.False(gone.ContainsKey(record));
                    if (child.Status == EntityStatus.Normal && normal.TryAdd(record, arc.Frame))
                    {
                        output.WriteLine($"Active at sample {arc.Frame}: {Describe(child)}.");
                    }
                }
                else if (children.ContainsKey(record))
                {
                    gone.TryAdd(record, arc.Frame);
                }
            }

            if (director.OpenSerial != serial)
            {
                Assert.Equal(serial + 1, director.OpenSerial);
                serial = director.OpenSerial;
                openings.Add((arc.Frame, ArcRun.State.PlayerControlFlags, director.CurrentLineForTests?.Text));
                output.WriteLine($"Dialogue opens at sample {arc.Frame}, control {ArcRun.State.PlayerControlFlags:X}.");
            }
        };

        try
        {
            arc.HoldDirections(PadState.Down);
            for (int i = 0; i < EntryBudget; i++)
            {
                arc.OneFrame();
                var contact = controller.LastContact;
                output.WriteLine($"Entry sample {arc.Frame}: {Position(arc.Hero)} tile {Tile(arc.Hero)}, "
                    + $"contact {arc.Hero.XCollisionEntity?.EntityRefId}, curtailed ({contact.H1Curtailed},{contact.H2Curtailed}).");
                if (arc.Has(B, LockPc, 0x10) || arc.Hero.XCollisionEntity is not null || contact.H1Curtailed || contact.H2Curtailed)
                {
                    break;
                }
            }

            arc.ReleaseDirections();
            Assert.True(arc.Has(B, LockPc, 0x10), "Down must reach the lock without a forced pose.");
            Assert.Equal(8, arc.Frame);
            Assert.Equal((132d, 292.1875d, 16d), Position(arc.Hero));
            Assert.Null(arc.Hero.XCollisionEntity);
            Assert.False(controller.LastContact.H1Curtailed);
            Assert.False(controller.LastContact.H2Curtailed);
            Assert.Equal(Control.ControlLocked, ArcRun.State.PlayerControlFlags);
            for (int i = 0; i < SceneBudget && !arc.Has(B, EndPc, 0xff); i++)
            {
                arc.OneFrameWithTheDialogueButton();
            }

            arc.LetGoOfTheDialogueButton();
            Assert.True(arc.Has(B, EndPc, 0xff), arc.StuckMessage("the map 365 B scene ends"));
            Assert.Equal(2729, arc.Frame);
            Assert.Equal((205d, 167.238037109375d, 16d), Position(arc.Hero));
            Assert.Equal((8, 10, 1), Tile(arc.Hero));
            Assert.Equal(0u, ArcRun.State.PlayerControlFlags);
            Assert.True(HasFlag(240));
            Assert.Equal(0u, Relays());
            Assert.False(director.IsOpen);
            Assert.Null(arc.EntityByRecord(0));
            Assert.All(Children, record => Assert.Null(arc.EntityByRecord(record)));
            Assert.Same(neighbor, arc.EntityByRecord(2));
            Assert.Equal((204d, 152d, 32d), Position(neighbor));
            Assert.Same(chest, arc.EntityByRecord(6));
            Assert.Equal((180d, 120d, 16d), Position(chest));
            Assert.DoesNotContain(arc.Trace, step => step.Slot == F);
            Assert.DoesNotContain(arc.Trace, step => step is { Slot: C, ProgramStart: 372, Opcode: 0x0d });
            Assert.Empty(arc.SkippedOrExceeded);

            Assert.Equal(new[] { (0, 68), (2, 75), (4, 75), (6, 75), (6, 85), (7, 87),
                    (1586, 135), (1625, 152), (2727, 169), (2727, 172), (2728, 175) },
                Visits(arc, B, MapPc, [68, 75, 85, 87, 135, 152, 169, 172, 175]));
            Assert.Equal(new[] { (1, 176), (1714, 294), (1794, 309), (2204, 323), (2725, 361), (2725, 366) },
                Visits(arc, C, 176, [176, 294, 309, 323, 361, 366]));
            Assert.Equal(new[] { (1, 372), (1697, 390), (1793, 412) }, Visits(arc, C, 372, [372, 390, 412]));
            Assert.Equal(new[] { (0, 60), (0, 66) }, Visits(arc, A, 60, [60, 66]));
            Assert.Equal(new[] { (0, 28), (0, 33), (0, 38), (0, 56) }, Visits(arc, A, 28, [28, 33, 38, 56]));
            Assert.Equal(new[] { (173, 114, 1u, false), (510, 234, 0u, false), (512, 121, 2u, false),
                    (1218, 248, 0u, false), (1220, 128, 4u, false), (1584, 259, 0u, false),
                    (1626, 155, 8u, false), (1697, 288, 0x18u, false), (1793, 412, 8u, false), (2202, 316, 0u, false),
                    (2204, 162, 0x20u, false), (2725, 363, 0u, false), (2727, 169, 0u, true) },
                flagWrites);
            Assert.Equal(new[] { 1587, 1716, 2206 }, Children.Select(record => normal[record]));
            Assert.Equal(new[] { 1626, 1796, 2727 }, Children.Select(record => gone[record]));

            const uint message = Control.ControlLocked | Control.MessageBox;
            const uint menu = Control.ControlLocked | Control.MenuOpen;
            Assert.Equal(new[] { (174, message), (513, message), (1221, message), (1796, menu), (2339, message) },
                openings.Select(open => (open.Sample, open.Control)));
            Assert.Equal(new[] { (173, 230), (512, 242), (1220, 255), (1795, 312), (2338, 347) },
                arc.Trace.Where(step => step is { Slot: C, ProgramStart: 176, Opcode: 0x0d }).Select(step => (step.Frame, step.Pc)));
            var dialogue = Assert.IsType<DialogueAsset>(arc.Runner.MapDialogueAsset);
            for (int node = 0; node < openings.Count; node++)
            {
                Assert.True(dialogue.TryGetLineText($"line:M365_S{node:000}_p0", out var rawPage));
                var page = DialogueCapturePresenter.ToFont3Text(YarnLineTextParser.Parse(rawPage));
                Assert.False(string.IsNullOrEmpty(page));
                Assert.Equal(page, openings[node].Page);
            }
        }
        finally
        {
            output.WriteLine($"Stop at sample {arc.Frame}: hero {Position(arc.Hero)} tile {Tile(arc.Hero)}, "
                + $"control {ArcRun.State.PlayerControlFlags:X}; G240={HasFlag(240)}, relays={Relays():X}; {Actors(arc)}.");
            foreach (var root in arc.Trace.GroupBy(step => (step.Slot, step.ProgramStart)))
            {
                output.WriteLine($"Slot {root.Key.Slot} root @{root.Key.ProgramStart}: "
                    + string.Join("; ", root.GroupBy(step => (step.Pc, step.Opcode, step.Kind))
                        .Select(g => $"{g.Key.Opcode:X2} @{g.Key.Pc} {g.Key.Kind} ({g.Count()} hit(s), ticks {g.First().Frame}..{g.Last().Frame})")));
            }
        }

        void ObserveBirth(int record, (double X, double Y, double Z) position)
        {
            var child = Assert.Single(arc.Entities, entity => entity.EntityRefId == record);
            Assert.True(children.TryAdd(record, child));
            Assert.Equal((25, EntityStatus.Loaded, position), (child.SpriteType, child.Status, Position(child)));
        }

        void ObserveDestruction(int record)
        {
            Assert.Same(children[record], arc.EntityByRecord(record));
            Assert.Equal(EntityStatus.FlagToDestroy, children[record].Status);
        }
    }

    private static uint Relays() => ArcRun.State.GetFlag(0x8000) & 0x3f;

    private static bool HasFlag(uint id) => (ArcRun.State.GetFlag(id) & (1u << (int)(id & 31))) != 0;

    private static IEnumerable<(int Tick, int Pc)> Visits(ArcRun arc, int slot, int root, int[] sites) =>
        arc.Trace.Where(step => step.Slot == slot && step.ProgramStart == root && sites.Contains(step.Pc))
            .Select(step => (step.Frame, step.Pc));

    private static (int X, int Y, int Z) Tile(EntityScriptProxy entity) => (entity.TileX, entity.TileY, entity.TileZ);

    private static (double X, double Y, double Z) Position(EntityScriptProxy entity) =>
        (entity.PosX / 65536d, entity.PosY / 65536d, entity.PosZ / 65536d);

    private static string Describe(EntityScriptProxy entity) =>
        $"record {entity.EntityRefId} {Position(entity)} {entity.Status}/type {entity.SpriteType}, animation {entity.TargetAnimationId}, direction {entity.TargetDirection}";

    private void AssertScriptStop(ArcInstruction step, EntityScriptProxy entity, EntityScriptProxy? contact)
    {
        Assert.Equal(1, entity.ForceAdjusted);
        Assert.Same(contact, entity.XCollisionEntity);
        output.WriteLine($"Script stop @{step.Pc} tick {step.Frame}: {Describe(entity)}, "
            + $"forceAdjusted={entity.ForceAdjusted}, X contact={entity.XCollisionEntity?.EntityRefId}.");
    }

    private static string Actors(ArcRun arc) =>
        string.Join("; ", new[] { 0, 1, 2, 3, 4 }.Select(record =>
            arc.EntityByRecord(record) is { } entity ? Describe(entity) : $"record {record} absent"));
}
