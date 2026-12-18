#nullable enable
using System;
using System.Collections.Generic;
using System.Globalization;
using System.Linq;
using Alundra.Ai.Objects;
using Alundra.Audio;
using Alundra.Cells;
using Alundra.Dialogues;
using Alundra.Dialogues.Yarn;
using Alundra.Entities;
using Alundra.Events;
using Alundra.Hero;
using Alundra.Maps;
using Alundra.Physics;
using Alundra.Rendering.Effects;
using Alundra.Tests.Audio;
using Alundra.Tests.Support;
using Alundra.Transitions;
using CasaEngine.Framework.Assets;
using CasaEngine.Framework.Assets.TileMap;
using CasaEngine.Framework.Dialogue.Assets;
using CasaEngine.Framework.Dialogue.Yarn;
using CasaEngine.Framework.Scene.Entities.Components;
using Microsoft.Xna.Framework;
using Xunit;
using Xunit.Abstractions;

namespace Alundra.Tests.Arcs;

[Collection(MusicPlayerSingletonCollection.Name)]
public sealed partial class Inoa298NorthArrivalQualificationTests(ITestOutputHelper output)
{
    private const int ChestFRoot = 1652, ChestTakeTick = 127, ChestEndFrame = 316;
    private const int ChestSlot = ScriptHelper.ProgramFInteract;
    private static readonly ArcInstruction[] LegacyChestTake =
    [
        new(ChestTakeTick, ChestSlot, ChestFRoot, ChestFRoot, 0x0D, EventTraceKind.Implemented),
        new(ChestTakeTick, ChestSlot, ChestFRoot, ChestFRoot + 3, 0xFF, EventTraceKind.End),
    ];

    private enum StopAt { FirstNeutral, FirstResumption, ChestApproach, ChestLatchRelease }

    [Fact]
    public void Map298ReconstructedNorthArrivalStopsAfterOneNeutralTick() => Replay(StopAt.FirstNeutral);

    [Fact]
    public void Map298ReconstructedNorthArrivalStopsAtTheFirstWaitResumption() => Replay(StopAt.FirstResumption);

    [Fact]
    public void Map298ReconstructedNorthArrivalStopsShortOfTheChestOnTheProbedRoute() => Replay(StopAt.ChestApproach);

    [Fact]
    public void Map298ReconstructedNorthArrivalClosesTheLegacyChestMenuAndStopsAtFirstLatchRelease() =>
        Replay(StopAt.ChestLatchRelease, native: false);

    private void Replay(StopAt stopAt, bool native = true, DispatchCapture? capture = null)
    {
        const int one = 1 << 16, column = 5, row = 18, height = 1, z = height * 16;
        const int hardLimit = 130, menuLimit = 220, retreatLimit = 1, chestPc = ChestFRoot, chestF = 136;
        const int A = ScriptHelper.ProgramALoad, B = ScriptHelper.ProgramBMap, C = ScriptHelper.ProgramCTick, F = ScriptHelper.ProgramFInteract;
        const uint north = 0x10, mask = 0x10041, floorBit = 0x8000;
        const string folder = "Inoa (inner, destroyed)-298";
        var departure = Inoa297PortalQualificationTests.MeasureNorthDeparture(output);
        var export = DialogueTestAssets.FindExportRoot();
        Assert.Equal(new WorldIndexTable(export).Resolve(298), departure.WorldPath);
        Assert.Equal((132 * one, 296 * one, 0, 0x36u, north),
            (departure.Arrival.PosX, departure.Arrival.PosY, departure.Arrival.PosZ, departure.Arrival.AnimationId, departure.Arrival.DirectionId));
        var (document, _) = DialogueTestAssets.LoadExportedMap(export, 298);
        Assert.Equal(298, document.MapIndex);
        Assert.Equal(new[] { 0, 112, 196, 320, 448, 576, 724, 1248, 1256, 1300, 1308 }, document.EventCodesBTable);
        Assert.Equal(new[] { 0, 72, 80, 88, 100, 108 }, document.EventCodesATable);
        Assert.Equal(new[] { 0, 1316, 1400, 1404, 1540, 1564, 1588 }, document.EventCodesCTable);
        foreach (var (pc, record) in new[] { (196, 3), (320, 4), (448, 5), (576, 6) })
        {
            AssertCode(pc, 0x37, 1, 0x07, record, 3, 7, 41, 43, 2, 2, 0x04, 0xF6, 0xFF,
                0x8D, record, 0x04, 0xF1, 0xFF, 0x10);
        }
        AssertCode(724, 0x37, 1, 0xB2, 3, 0x8B, 0x03, 0xAC, 1);
        AssertCode(1248, 0x30, 0x87, 5, 7, 0, 0x2D, 8, 0xFF);
        AssertCode(1256, 0x55, 5, 46, 4, 0x80, 0x00);
        AssertCode(1300, 0x30, 0xC4, 2, 7, 0, 0x2D, 6, 0xFF);
        AssertCode(88, 0x41, 0, 0, 0x65, 0x80, 0xFE, 0xFF, 0, 0, 0, 0, 0xFF);
        AssertCode(100, 0x62, 0x80, 0, 0x80, 0xFF);
        AssertCode(108, 0x1A, 2, 0xFF);
        AssertCode(1540, 0x62, 0x80, 0x80, 3, 0x70, 0x03, 0x0B, 0, 0xBD, 0x37, 0, 0x00,
            0x25, 0xBD, 0x18, 0, 0x41, 2, 4, 0x40, 2, 0, 0xFF);
        AssertCode(1564, 0x00, 0x31, 0, 0x80, 0xFF, 0xFF);
        AssertCode(1588, 0x00, 0x31, 1, 0x80, 0xFF, 0xFF);

        using var arc = new ArcRun(new ArcSpec("Inoa298-NorthArrival", "Inoa", folder, [],
            0, 0, 0, stopAt switch
            {
                StopAt.FirstNeutral => 1, StopAt.FirstResumption => 3,
                StopAt.ChestLatchRelease => hardLimit + menuLimit + retreatLimit, _ => hardLimit,
            },
            RealController: true, Prefabs: true, Arrival: departure.Arrival),
            beforeInitialize: world =>
                world.Game!.AssetContentManager.RegisterAssetLoader(typeof(TileSetData), new AssetLoader<TileSetData>()),
            exportRoot: export);
        if (!native)
            arc.ConfigureImmediateDialogueDispatch(native: false);
        var world = Assert.IsType<CasaEngine.Framework.Scene.World.World>(arc.RealWorld);
        var tile = Assert.IsType<TileMapData>(world.Entities.Select(entity => entity.RootComponent).OfType<TileMapComponent>().Single().TileMapData);
        Assert.Equal(("map_298.json", "298"), (tile.CustomProperties["SourceFileName"], tile.CustomProperties["MapIndex"]));
        Assert.Equal((52, 60), (tile.MapSize.Width, tile.MapSize.Height));
        Assert.True(CellsRecords.TryParse(tile.CustomProperties, folder, out var raw));
        int centreCell = row * tile.MapSize.Width + column, southCell = 46 * tile.MapSize.Width + 5;
        Assert.Equal((298, height, 0, 0x80, 4, -1), (raw.MapIndex, raw.Height[centreCell], raw.Walkability[centreCell],
            raw.GroundProperty[centreCell], raw.Slope[centreCell], raw.WallTilesOffset[centreCell]));
        Assert.Equal((1, 0, 0, 4, -1), (raw.Height[southCell], raw.Walkability[southCell], raw.GroundProperty[southCell],
            raw.Slope[southCell], raw.WallTilesOffset[southCell]));
        var zones = tile.ObjectLayers.Single(layer => layer.Name == "MapEvents").Objects.Select(entry =>
        {
            int Read(string key) => int.Parse(entry.CustomProperties[key], CultureInfo.InvariantCulture);
            return (Id: Read("Index"), X1: Read("X1"), Y1: Read("Y1"), X2: Read("X2"), Y2: Read("Y2"), Program: Read("EventCodesBIndex"));
        }).ToArray();
        Assert.Equal(new[] { (0, 23, 6, 44, 31, 129) }.Concat(Enumerable.Range(1, 8).Select(id => (id, 0, 0, 51, 59, 129 + id)))
            .Append((9, 0, 37, 18, 59, 138)), zones);
        Assert.Equal(Enumerable.Range(1, 8), zones.Where(zone => column >= zone.X1 && column <= zone.X2
            && row >= zone.Y1 && row <= zone.Y2).Select(zone => zone.Id));
        var records = tile.ObjectLayers.Single(layer => layer.Name == "Entities").Objects.ToArray();
        Assert.Equal(new[]
        {
            (0, 64, 132, 0), (1, 192, 0, 133), (2, 192, 0, 134), (3, 64, 131, 132), (4, 64, 131, 132),
            (5, 64, 131, 132), (6, 0, 131, 132), (8, 0, 131, 132), (9, 64, 133, 0),
        }, records.Select(entry =>
        {
            int Read(string key) => int.Parse(entry.CustomProperties[key], CultureInfo.InvariantCulture);
            return (Id: Read("Index"), Read("SpriteDirection"), Read("EventCodesA_LoadIndex"), Read("EventCodesC_TickIndex"));
        }).Where(entry => entry.Item3 != 0 || entry.Item4 != 0));

        var hero = arc.Hero;
        var host = (IScriptHost)arc.Proxy;
        var state = ArcRun.State;
        var warp = WarpDirector.Instance;
        var dialogue = DialogueDirector.Instance;
        var controller = Assert.IsType<CharacterControllerComponent>(hero.Controller);
        var field = Assert.IsType<CellsCollisionField>(world.CollisionField);
        var probe = Assert.IsType<MovementObstacleProbe>(world.MovementObstacleProbe);
        var effects = Assert.IsType<EffectStage>(arc.Proxy.EffectStage).Reservoir;
        var cells = Assert.IsType<CellStore>(arc.Proxy.CellMutator);
        var writes = new List<int>();
        cells.CellsMutated += ids => writes.AddRange(ids);
        var inventory = state.NumberOfItems.ToArray();
        var portals = host.Portals.Select(p => p.Flags).ToArray();
        var audio = AudioState();
        int opens = dialogue.OpenSerial, passes = dialogue.PassCountForTests;

        Assert.True(departure.NewGameInventoryInitialized);
        Assert.Equal(new[] { (3, (short)1), (35, (short)1), (51, (short)1) },
            departure.Inventory.Select((count, slot) => (slot, count)).Where(item => item.count != 0));
        Assert.False(state.NewGameInventoryInitialized);
        Assert.All(inventory, count => Assert.Equal(0, count));
        AssertUnchangedState();
        Assert.All(state.GameFlags, word => Assert.Equal(0u, word));
        Assert.All(state.TemporaryFlags, word => Assert.Equal(0u, word));
        Assert.Equal((0, mask, 3f), (PlayerManager.BootsLevelOf(state), controller.Settings.WalkabilityMask, controller.Settings.StepHeight));
        Assert.Equal((column, row), arc.HeroTileAtLoad);
        Assert.Equal(6, portals.Length);
        var portal = Assert.Single(host.Portals, p => p.X1 <= column && p.X2 >= column && p.Y1 <= row && p.Y2 >= row);
        Assert.Equal((0, column, row, column, row, 297, 30, 26, 0, 1),
            (portal.Index, portal.X1, portal.Y1, portal.X2, portal.Y2, portal.DestMapId, portal.DestTileX, portal.DestTileY, portal.ZLevel, portal.Flags));
        Assert.Equal((departure.Arrival.PosX, departure.Arrival.PosY, z * one), (hero.PosX, hero.PosY, hero.PosZ));
        Assert.Equal((~0x36u, 0u, ~north, north), (hero.CurrentAnimationId, hero.TargetAnimationId, hero.CurrentDirection, hero.TargetDirection));
        Assert.Equal(0x36u, hero.SpawnAnimationId);
        Assert.Empty(arc.Trace);
        Assert.False(controller.IsGrounded);
        AssertAnchorVolume();
        Assert.Equal((0, 0), SouthCellBits());
        capture?.Attach(arc, controller, effects, writes, SouthCellBits);
        var bootActors = Actors().ToArray();
        int[] bootIds = [0, 1, 2, 3, 4, 5, 7, 9, 10, 11];
        Assert.Equal(bootIds, bootActors.Select(actor => actor.EntityRefId));
        Assert.Equal(bootIds, CollidableIds());
        Assert.All(bootActors, actor => Assert.Equal(EntityStatus.Loaded, actor.Status));
        Assert.Null(arc.EntityByRecord(6));
        Assert.Null(arc.EntityByRecord(8));
        var bootVolumes = bootActors.ToDictionary(actor => actor.EntityRefId, Bounds);
        foreach (var actor in bootActors.Append(hero).Where(actor => (actor.ProgramIndexes[A] & 0x7F) == 0))
        {
            Assert.False(arc.Runner.NativeSprites.TryGet(A, actor.SpriteProgramIndexes[A], actor.SpriteType, out _),
                $"Unqualified sprite A handler at record {actor.EntityRefId}.");
        }

        // The adopted actors and the two scripted births pick A while Loaded; their C slots are not picked yet.
        var waits = new List<(int Pc, int Advance, int ResumePc, int Counter, int Result)>();
        var births = new List<(int Pc, int Record, EntityStatus Status)>();
        var shifts = new List<int>();
        var xByRecord = bootActors.ToDictionary(actor => actor.EntityRefId, actor => actor.PosX);
        arc.Runner.TraceSink += entry =>
        {
            if (entry.ProgramSlot == B && entry.Opcode == 0x37)
                waits.Add((entry.CodeIndex, entry.Size, entry.State.Parameters[1], entry.State.Parameters[2], entry.State.Result));
        };
        arc.OnInstruction = step =>
        {
            if (step.Slot == B && step.Opcode == 0x2D)
            {
                var born = Assert.Single(Actors(), actor => !xByRecord.ContainsKey(actor.EntityRefId));
                births.Add((step.Pc, born.EntityRefId, born.Status));
                xByRecord.Add(born.EntityRefId, born.PosX);
            }
            if (step.Slot == A && step.Opcode == 0x65)
            {
                var shifted = Assert.Single(Actors(), actor => actor.PosX != xByRecord[actor.EntityRefId]);
                Assert.Equal(xByRecord[shifted.EntityRefId] - 2 * one, shifted.PosX);
                Assert.Equal(0, shifted.SpriteProgramIndexes[A]);
                shifts.Add(shifted.EntityRefId);
                xByRecord[shifted.EntityRefId] = shifted.PosX;
            }
        };
        Report("Adoption");
        arc.OneFrame(0.02f);
        Report("First neutral");
        Assert.Equal((1, passes + 1, 0u, 0u, 0u), (arc.Frame, dialogue.PassCountForTests,
            state.TickPad.ButtonsHold, state.TickPad.ButtonsJustPressed, state.TickPad.ButtonsReleased));
        AssertUnchangedState();
        Assert.Equal((departure.Arrival.PosX, departure.Arrival.PosY, z * one), (hero.PosX, hero.PosY, hero.PosZ));
        Assert.Equal((0u, 0u, north, north, 1), (hero.CurrentAnimationId, hero.TargetAnimationId, hero.CurrentDirection,
            hero.TargetDirection, hero.AnimationDirection));
        Assert.Equal((column, row, height, 1, z * one, floorBit, floorBit),
            (hero.TileX, hero.TileY, hero.TileZ, hero.IsOnGround, hero.FloorHeight, hero.CombinedVramFlagsAND, hero.CombinedVramFlagsOR));
        Assert.True(controller.IsGrounded);
        Assert.Equal(Vector3.UnitZ, controller.GroundNormal);
        Assert.Null(hero.PlatformEntity);
        AssertAnchorVolume();
        Assert.Equal(new[] { southCell }, writes);
        Assert.Equal((0, 0), SouthCellBits());
        Assert.Equal(new[] { (1253, 8, EntityStatus.Loaded), (1305, 6, EntityStatus.Loaded) }, births);
        Assert.Equal(new[] { 3, 4, 5, 8, 6 }, shifts);
        int[] actorIds = [.. bootIds, 8, 6];
        Assert.Equal(actorIds, Actors().Select(actor => actor.EntityRefId));
        Assert.Equal(actorIds, CollidableIds());
        Assert.All(Actors(), actor => Assert.Equal(EntityStatus.Normal, actor.Status));
        foreach (var actor in bootActors)
        {
            var before = bootVolumes[actor.EntityRefId];
            int dx = shifts.Contains(actor.EntityRefId) ? -2 : 0;
            Assert.Equal((before.X0 + dx, before.Y0, before.Z0, before.X1 + dx, before.Y1, before.Z1), Bounds(actor));
        }
        Assert.Equal((192d, 625d, 32d, 213d, 640d, 48d), Bounds(Assert.IsType<EntityScriptProxy>(arc.EntityByRecord(8))));
        Assert.Equal((336d, 689d, 32d, 357d, 704d, 48d), Bounds(Assert.IsType<EntityScriptProxy>(arc.EntityByRecord(6))));
        Assert.NotEqual(0u, bootActors[0].Flags & 0x8000);
        var chest = Assert.IsType<EntityScriptProxy>(arc.EntityByRecord(9));
        Assert.Equal((168d, 113d, 16d, 191d, 128d, 31d), Bounds(chest));
        Assert.Equal((2u, 2u, 0u, 0u), (chest.CurrentAnimationId, chest.TargetAnimationId, chest.CurrentDirection, chest.TargetDirection));
        int[] waitRoots = [196, 320, 448, 576, 724];
        Assert.Equal(waitRoots.Select(pc => (pc, 0, pc, 0, 0)), waits);
        Assert.Equal((5, 0, 0), (arc.Runner.SpriteEventRunCount, arc.Runner.NativeHandlerRunCount, arc.Runner.SaveBookEventRunCount));
        const EventTraceKind I = EventTraceKind.Implemented, End = EventTraceKind.End, Break = EventTraceKind.Break;
        (int Slot, int Root, int Pc, int Op, EventTraceKind Kind)[] expectedTrace =
        [
            (B, 196, 196, 0x37, I), (B, 320, 320, 0x37, I), (B, 448, 448, 0x37, I), (B, 576, 576, 0x37, I), (B, 724, 724, 0x37, I),
            (B, 1248, 1248, 0x30, I), (B, 1248, 1253, 0x2D, I), (B, 1248, 1255, 0xFF, End),
            (B, 1256, 1256, 0x55, I), (B, 1256, 1261, 0x00, Break),
            (B, 1300, 1300, 0x30, I), (B, 1300, 1305, 0x2D, I), (B, 1300, 1307, 0xFF, End),
            (A, 100, 100, 0x62, I), (A, 100, 104, 0xFF, End),
            .. ShopA(), .. ShopA(), .. ShopA(),
            (A, 108, 108, 0x1A, I), (A, 108, 110, 0xFF, End),
            .. ShopA(), .. ShopA(),
        ];
        Assert.Equal(expectedTrace, arc.Trace.Select(step => (step.Slot, step.ProgramStart, step.Pc, step.Opcode, step.Kind)));
        Assert.All(arc.Trace, step => Assert.Equal(0, step.Frame));
        Assert.Empty(arc.SkippedOrExceeded);
        if (stopAt != StopAt.FirstNeutral)
            QualifyFirstResumption();

        void QualifyFirstResumption()
        {
            AssertCode(726, 0xB2, 3, 0x8B, 0x03, 0xAC, 1, 0xB2, 4, 0x8B, 0x03, 0xA6, 1,
                0xB2, 5, 0x8B, 0x03, 0xA0, 1, 0xB2, 5, 0x8B, 0x03, 0x9A, 1, 0xB2, 8, 0x8B, 0x03, 0xC2, 1,
                0x06, 0x90, 0x81, 0x3B, 5, 5, 46, 46, 1, 1, 0x03, 7, 0, 0x02, 0xD3, 0xFF);
            AssertCode(1262, 0x30, 0xF4, 0x81, 0xFF, 0xFF, 0x3B, 5, 5, 46, 46, 1, 1, 0x04, 0xF3, 0xFF);
            var articles = new[] { 3, 4, 5, 6, 8 }.Select(id => Assert.IsType<EntityScriptProxy>(arc.EntityByRecord(id))).ToArray();
            var book = Assert.IsType<EntityScriptProxy>(arc.EntityByRecord(7));
            var initialVolumes = Actors().ToDictionary(actor => actor.EntityRefId, Bounds);
            var initialFlags = Actors().ToDictionary(actor => actor.EntityRefId, actor => actor.Flags);
            var articleReads = new List<(int BRoot, int Pc, int Result, int Advance)>();
            var supportReads = new List<(int Tick, int Actor, int Pc, int Value)>();
            const EventTraceKind Skipped = EventTraceKind.UnknownSkipped;
            (int Slot, int Root, int Pc, int Op, EventTraceKind Kind)[] southAndEnds =
            [
                (B, 1248, 1255, 0xFF, End),
                (B, 1256, 1262, 0x30, I), (B, 1256, 1267, 0x3B, I), (B, 1256, 1274, 0x04, I), (B, 1256, 1261, 0x00, Break),
                (B, 1300, 1307, 0xFF, End),
            ];
            (int Slot, int Root, int Pc, int Op, EventTraceKind Kind)[] secondTrace =
            [
                .. waitRoots.Select(pc => (B, pc, pc, 0x37, I)),
                .. southAndEnds, (C, 1564, 1564, 0x00, Break), (C, 1588, 1588, 0x00, Break),
                .. Enumerable.Range(0, 5).SelectMany(_ => new[]
                {
                    (C, 1540, 1540, 0x62, I), (C, 1540, 1544, 0x70, I), (C, 1540, 1545, 0x03, I),
                    (C, 1540, 1556, 0x41, I), (C, 1540, 1559, 0x40, I), (C, 1540, 1562, 0xFF, End),
                }),
            ];
            int[] skippedB2Pcs = [726, 732, 738, 744, 750];
            (int Slot, int Root, int Pc, int Op, EventTraceKind Kind)[] resumedTrace =
            [
                .. waitRoots.Take(4).SelectMany(pc => new[]
                {
                    (B, pc, pc, 0x37, I), (B, pc, pc + 2, 0x07, I), (B, pc, pc + 10, 0x04, I), (B, pc, pc, 0x37, I),
                }),
                (B, 724, 724, 0x37, I),
                .. skippedB2Pcs.SelectMany(pc => new[] { (B, 724, pc, 0xB2, Skipped), (B, 724, pc + 3, 0x03, I) }),
                (B, 724, 756, 0x06, I), (B, 724, 759, 0x3B, I), (B, 724, 766, 0x03, I),
                (B, 724, 769, 0x02, I), (B, 724, 724, 0x37, I),
                .. southAndEnds,
                (C, 1564, 1565, 0x31, I), (C, 1564, 1564, 0x00, Break),
                (C, 1588, 1589, 0x31, I), (C, 1588, 1588, 0x00, Break),
            ];
            (int, int, int, int)[] southReads = [(1256, 1262, 0, 5), (1256, 1267, 0, 7), (1256, 1274, 0, -13)];
            (int, int, int, int)[] resumedReads =
            [
                .. waitRoots.Take(4).SelectMany(pc => new[] { (pc, pc + 2, 0, 8), (pc, pc + 10, 0, -10) }),
                .. skippedB2Pcs.SelectMany(pc => new[] { (724, pc, 0, 3), (724, pc + 3, 0, 3) }),
                (724, 759, 0, 7), (724, 766, 0, 3), .. southReads,
            ];
            arc.Runner.TraceSink += entry =>
            {
                if (entry.ProgramSlot == B && entry.Opcode is 0x07 or 0x8D or 0xB2 or 0x3B or 0x30 or 0x03 or 0x04)
                    articleReads.Add((entry.State.Parameters[0], entry.CodeIndex, entry.State.Result, entry.Size));
                if (entry.ProgramSlot == C && entry.Opcode is 0x70 or 0x25)
                {
                    var article = Assert.Single(articles, actor => ReferenceEquals(actor.EventProgramState, entry.State));
                    supportReads.Add((arc.Frame, article.EntityRefId, entry.CodeIndex, entry.State.Result));
                }
            };
            for (int tick = 1; tick <= 2; tick++)
            {
                VerifyReadInputs(tick);
                int start = arc.Trace.Count, waitStart = waits.Count;
                articleReads.Clear();
                supportReads.Clear();
                arc.OneFrame(0.02f);
                Report($"Neutral {tick + 1}", start);
                output.WriteLine($"Predicates: {string.Join("; ", articleReads)}. C support: {string.Join("; ", supportReads)}.");
                Assert.Equal((tick + 1, passes + tick + 1, 0u, 0u, 0u), (arc.Frame, dialogue.PassCountForTests,
                    state.TickPad.ButtonsHold, state.TickPad.ButtonsJustPressed, state.TickPad.ButtonsReleased));
                var steps = arc.Trace.Skip(start).ToArray();
                Assert.All(steps, step => Assert.Equal(tick, step.Frame));
                Assert.Equal(tick == 1 ? secondTrace : resumedTrace,
                    steps.Select(step => (step.Slot, step.ProgramStart, step.Pc, step.Opcode, step.Kind)));
                Assert.Equal(tick == 1 ? waitRoots.Select(pc => (pc, 0, pc, 1, 0))
                    : waitRoots.SelectMany(pc => new[] { (pc, 2, pc, 2, 0), (pc, 0, pc, 0, 0) }), waits.Skip(waitStart));
                Assert.Equal(tick == 1 ? southReads : resumedReads, articleReads);
                Assert.Equal(tick == 1 ? new[] { 3, 4, 5, 8, 6 }.Select(id => (1, id, 1544, 1))
                    : Enumerable.Empty<(int, int, int, int)>(), supportReads);
                Assert.Equal(2 * tick, arc.Runner.NativeHandlerRunCounts.GetValueOrDefault((C, 23)));
                Assert.Equal(tick == 1 ? 0 : 5, arc.Runner.NativeHandlerRunCounts.GetValueOrDefault((C, 4)));
                Assert.Equal((tick == 1 ? 10 : 20, tick == 1 ? 2 : 9, tick),
                    (arc.Runner.SpriteEventRunCount, arc.Runner.NativeHandlerRunCount, arc.Runner.SaveBookEventRunCount));
                Assert.Equal(0, SaveBook.ReadState(book));
                AssertUnchangedState();
                Assert.Equal(new[] { southCell }, writes);
                Assert.Equal((0, 0), SouthCellBits());
                Assert.Equal(actorIds, CollidableIds());
                Assert.Equal(initialVolumes, Actors().ToDictionary(actor => actor.EntityRefId, Bounds));
                Assert.All(Actors(), actor =>
                {
                    Assert.Equal(EntityStatus.Normal, actor.Status);
                    Assert.Equal(initialFlags[actor.EntityRefId] | (articles.Contains(actor) ? 0x380u : 0), actor.Flags);
                    Assert.Null(actor.PlatformEntity);
                });
                Assert.Equal((departure.Arrival.PosX, departure.Arrival.PosY, z * one, 0u, 0u, north, north),
                    (hero.PosX, hero.PosY, hero.PosZ, hero.CurrentAnimationId, hero.TargetAnimationId, hero.CurrentDirection, hero.TargetDirection));
                Assert.Equal((column, row, height, 1, z * one, floorBit, floorBit),
                    (hero.TileX, hero.TileY, hero.TileZ, hero.IsOnGround, hero.FloorHeight, hero.CombinedVramFlagsAND, hero.CombinedVramFlagsOR));
                Assert.True(controller.IsGrounded);
                AssertAnchorVolume();
            }
            ProbeNorthCorridor();
            Assert.Equal(3, arc.Frame);
            if (stopAt is StopAt.ChestApproach or StopAt.ChestLatchRelease)
                PlayNorthApproach();

            void PlayNorthApproach()
            {
                var suspendedTrace = waitRoots.Select(pc => (B, pc, pc, 0x37, I))
                    .Concat(southAndEnds).Concat(resumedTrace.TakeLast(4)).ToArray();
                var walk = Assert.IsAssignableFrom<IReadOnlyDictionary<int, AnimSetEntry>>(hero.AnimSetsByAnim)[1];
                int acceleration = walk.Acceleration & 0xF;
                Assert.Equal(1, acceleration);
                uint east = AnimationTables.DirectionByButtons[(int)(PadState.Right >> 12)];
                Assert.Equal((north, 0x18u, (short)0, (short)0), (AnimationTables.DirectionByButtons[(int)(PadState.Up >> 12)],
                    east, AnimationTables.OffsetXList[north], AnimationTables.OffsetYList[east]));
                double upSpeed = -AnimationTables.OffsetYList[north] * walk.Speed / (double)one;
                double rightSpeed = AnimationTables.OffsetXList[east] * walk.Speed / (double)one;
                Assert.Equal((1.625, 2.4375), (upSpeed, rightSpeed));
                var motionPivots = new List<(int Frame, double X, double Y)>();
                var floorChanges = new List<(int Frame, double Y, uint And, uint Or)>();
                var floor = (hero.CombinedVramFlagsAND, hero.CombinedVramFlagsOR);
                var heroFlags = hero.Flags;
                int blocks = hero.EntityBlockCount, slides = hero.SlideCount;
                int movementStart = arc.Frame, startTrace = arc.Trace.Count, activeTicks = 0;
                uint previousPad = 0;
                int predictedTotal = 0;
                double chestSouth = Bounds(chest).Y1;

                WalkLeg(PadState.Up, north, target: 216, speed: upSpeed, brake: true);
                WalkLeg(PadState.Right, east, target: 180, speed: rightSpeed, brake: true);
                WalkLeg(PadState.Up, north, target: chestSouth + 12, speed: upSpeed, brake: false);

                Assert.Equal(new[] { (54, 132d, 216.375d), (76, 180.75d, 216.375d) }, motionPivots);
                Assert.Equal((124, 121, 180.75d, 139.1875d, 4.1875d), (arc.Frame, predictedTotal, X(), Y(), Separation()));
                Assert.Equal(new[] { (5, 293.5625d, 0u, floorBit), (14, 278.9375d, 0u, 0u) }, floorChanges);
                Assert.Equal(3435, arc.Trace.Count - startTrace);
                Assert.Equal((0, -106496, 0, -106496, 0, -106496),
                    (hero.ForceX, hero.ForceY, hero.TargetForceX, hero.TargetForceY, hero.FinalForceX, hero.FinalForceY));
                output.WriteLine($"Stop frame {arc.Frame}: ({X()}, {Y()}, {z}), separation {Separation()}, force ({hero.ForceX}, {hero.ForceY}); "
                    + $"{arc.Trace.Count - startTrace} ordered local instructions; floor changes [{string.Join("; ", floorChanges)}].");
                if (stopAt == StopAt.ChestLatchRelease)
                    QualifyChest();

                void QualifyChest()
                {
                    VerifyReadInputs(2, atAnchor: false);
                    AssertUnchangedState();
                    var chestRecord = Assert.Single(records, record => record.CustomProperties["Index"] == "9").CustomProperties;
                    Assert.Equal(("227", "136", "0"), (chestRecord["SpriteTableIndex"], chestRecord["EventCodesF_InteractIndex"],
                        chestRecord["Contents"]));
                    Assert.Equal(chestPc, document.EventCodesFTable[chestF & 0x7F]);
                    AssertCode(chestPc, 0x0D, 0x02, 0x00, 0xFF);
                    Assert.Equal((227, chestF), (chest.SpriteType, chest.ProgramIndexes[F]));
                    Assert.NotEqual(0u, chest.Flags & EntityFlags.InteractRequiresButton);
                    Assert.Equal((0u, 0u, 2u, 2u), (chest.CurrentDirection, chest.TargetDirection, chest.CurrentAnimationId, chest.TargetAnimationId));
                    double flushY = Y() - Separation(), laneX = X();
                    int contactLimit = (int)Math.Ceiling(Separation() / upSpeed);
                    Assert.Equal(3, contactLimit);
                    Assert.True(arc.Frame + contactLimit <= hardLimit);
                    Assert.Equal(new[] { (7, 7), (7, 8), (7, 9) }, ProbeBand(laneX, Y(), laneX, Y() - contactLimit * upSpeed, chest).Order());
                    for (int held = 1; held <= contactLimit; held++)
                    {
                        Step(PadState.Up, north, 0, -upSpeed, held == contactLimit ? flushY : null);
                        if (hero.XCollisionEntity != null)
                            break;
                    }
                    Assert.Equal((ChestTakeTick, 180.75, 135d, 0d, 0u), (arc.Frame, X(), Y(), Separation(), state.PlayerControlFlags));
                    Assert.Equal((-106496, -106496, -106496), (hero.ForceY, hero.TargetForceY, hero.FinalForceY));
                    Assert.Same(chest, hero.XCollisionEntity);
                    Assert.Null(state.InteractLatchEntity);
                    Assert.DoesNotContain(arc.Trace, step => step.Slot == F);
                    arc.ReleaseDirections();

                    const int slideTicks = 18, scrollTicks = 18, neutralGlyphTicks = 4;
                    var asset = Assert.IsType<DialogueAsset>(arc.Runner.SharedDialogueAsset);
                    Assert.True(asset.TryGetLineText("line:Shared_S002_p0", out var rawPage));
                    Assert.False(asset.TryGetLineText("line:Shared_S002_p1", out _));
                    var page = YarnLineTextParser.Parse(rawPage);
                    var tokens = DialogueDirector.Tokenize(page).ToArray();
                    Assert.All(tokens, token => Assert.True(token.Kind is DialogueTokenKind.Character or DialogueTokenKind.MarkedGlyph
                        or DialogueTokenKind.NewLine || token is { Kind: DialogueTokenKind.Voice, Value: -1 }, "Unqualified dialogue token."));
                    int glyphs = tokens.Count(token => token.Kind is DialogueTokenKind.Character or DialogueTokenKind.MarkedGlyph);
                    int lines = tokens.Count(token => token.Kind == DialogueTokenKind.NewLine);
                    Assert.Equal((38, 37, 0), (tokens.Length, glyphs, lines));
                    int typingBudget = slideTicks + (tokens.Length + 1) * neutralGlyphTicks + (lines + 1) * scrollTicks;
                    int dialogueBudget = 1 + typingBudget + 2 + slideTicks;
                    Assert.InRange(dialogueBudget, 1, menuLimit);
                    string expectedPage = DialogueCapturePresenter.ToFont3Text(page);
                    uint towardHero = ScriptHelper.GetDirectionToTarget(hero.PosX - chest.PosX, hero.PosY - chest.PosY);
                    var chestFacing = (chest.CurrentDirection, chest.TargetDirection);
                    Assert.Equal((0.75, 0u), (laneX - chest.PosX / (double)one, towardHero));
                    Assert.True(ScreenFadeDirector.Instance.IsSettled);
                    output.WriteLine($"Contact frame {arc.Frame}: ({laneX}, {flushY}, {z}), chest facing {chestFacing}, "
                        + $"toward offset hero {towardHero:X}; dialogue metadata {tokens.Length}/{glyphs}/{lines}, budget {dialogueBudget}.");

                    uint south = AnimationTables.DirectionByButtons[(int)(PadState.Down >> 12)];
                    double retreat = ((walk.Speed * AnimationTables.OffsetYList[south]) >> acceleration) / (double)one;
                    Assert.Equal((0u, (short)0, 0.8125), (south, AnimationTables.OffsetXList[south], retreat));
                    Assert.Equal(new[] { (7, 8) }, ProbeBand(laneX, flushY, laneX, flushY + retreat).Order());

                    var box = dialogue.Box;
                    int takeTick = arc.Frame, openingStart = arc.Trace.Count, waitStart = waits.Count;
                    var taken = new List<(int Pc, int Size, byte[]? Parameters)>();
                    arc.Runner.TraceSink += RecordTake;
                    articleReads.Clear();
                    supportReads.Clear();
                    try
                    {
                        arc.Press(PadState.Square);
                    }
                    finally
                    {
                        arc.Runner.TraceSink -= RecordTake;
                    }
                    CheckPad(takeTick, PadState.Square);
                    Assert.Equal(native ? [] : LegacyChestTake, arc.Trace.Where(step => step.Slot == F));
                    CheckActiveTrace(takeTick, openingStart, waitStart, fTake: !native);
                    if (native)
                    {
                        Assert.Empty(taken);
                    }
                    else
                    {
                        Assert.Equal(new[] { (chestPc, 3), (chestPc + 3, 0) }, taken.Select(step => (step.Pc, step.Size)));
                        Assert.Equal(new byte[] { 0x02, 0x00 }, taken[0].Parameters);
                        Assert.Null(taken[1].Parameters);
                    }
                    Assert.Equal(F, chest.MapEventProgramId);
                    Assert.Equal("slide-in", box.Phase);
                    ObserveMenu(open: true);
                    AssertWorldActors();

                    int frozenAt = arc.Trace.Count;
                    int firstGlyph = 0;
                    for (int elapsed = 0; elapsed < typingBudget && !box.IsTypingDone; elapsed++)
                    {
                        int beforeGlyphs = box.GlyphCount;
                        MenuFrame(0);
                        Assert.Equal(frozenAt, arc.Trace.Count);
                        Assert.Contains(box.Phase, new[] { "slide-in", "typing", "scroll-wait", "scroll", "typed" });
                        Assert.Equal(box.IsTypingDone, box.IsWaitingForPress);
                        Assert.InRange(box.GlyphCount - beforeGlyphs, 0, 1);
                        if (firstGlyph == 0 && box.GlyphCount > 0)
                            firstGlyph = arc.Frame;
                    }
                    Assert.True(box.IsTypingDone && box.IsWaitingForPress);
                    Assert.Equal(glyphs, box.GlyphCount);
                    int ready = arc.Frame;
                    MenuFrame(PadState.Square);
                    int closeEdge = arc.Frame;
                    Assert.Equal("typed", box.Phase);
                    Assert.Equal(frozenAt, arc.Trace.Count);
                    MenuFrame(0);
                    int slideOut = arc.Frame;
                    Assert.Equal("slide-out", box.Phase);
                    Assert.Equal(frozenAt, arc.Trace.Count);
                    for (int slide = 1; slide <= slideTicks; slide++)
                    {
                        int tick = arc.Frame, slideWaitStart = waits.Count;
                        articleReads.Clear();
                        supportReads.Clear();
                        MenuFrame(0, closes: slide == slideTicks);
                        Assert.Equal(slide == slideTicks ? "closed" : "slide-out", box.Phase);
                        if (slide == slideTicks)
                            CheckActiveTrace(tick, frozenAt, slideWaitStart);
                        else
                            Assert.Equal(frozenAt, arc.Trace.Count);
                        AssertWorldActors();
                    }
                    int closed = arc.Frame;
                    Assert.Equal((128, 147, 295, 296, 297, 315), (takeTick + 1, firstGlyph, ready, closeEdge, slideOut, closed));
                    Assert.InRange(closed - takeTick, 1, dialogueBudget);
                    Assert.Equal(0u, hero.CurrentAnimationId);
                    AssertStopped();
                    Assert.Same(chest, state.InteractLatchEntity);
                    Assert.True(retreatLimit == 1 && arc.Frame + retreatLimit <= hardLimit + menuLimit + retreatLimit);
                    Step(PadState.Down, south, 0, retreat, retreat: true);
                    Assert.Equal((closed + retreatLimit, laneX, flushY + retreat, retreat, 0u), (arc.Frame, X(), Y(), Separation(), state.PlayerControlFlags));
                    Assert.Equal(ChestEndFrame, arc.Frame);
                    Assert.Equal((53248, 106496, 53248), (hero.ForceY, hero.TargetForceY, hero.FinalForceY));
                    Assert.Null(state.InteractLatchEntity);
                    Assert.Equal(native ? [] : LegacyChestTake, arc.Trace.Where(step => step.Slot == F));
                    Assert.Equal((3723 + (native ? 0 : LegacyChestTake.Length), 320),
                        (arc.Trace.Count, arc.SkippedOrExceeded.Count()));
                    output.WriteLine($"{(native ? "Native" : "Legacy")} F at tick {takeTick}, first glyph {firstGlyph}, ready {ready}, close edge {closeEdge}, "
                        + $"slide-out {slideOut}, closed {closed}, latch released {arc.Frame}; remaining gap {Separation()}, "
                        + $"trace {arc.Trace.Count}, skipped B2 {arc.SkippedOrExceeded.Count()}.");

                    void RecordTake(EventTraceRecord entry)
                    {
                        if (entry.ProgramSlot != F)
                            return;
                        Assert.Equal(takeTick, arc.Frame);
                        Assert.Same(chest, state.InteractLatchEntity);
                        Assert.Equal(F, chest.MapEventProgramId);
                        taken.Add((entry.CodeIndex, entry.Size, entry.Parameters));
                    }

                    void MenuFrame(uint pad, bool closes = false)
                    {
                        int tick = arc.Frame;
                        VerifyReadInputs(2, atAnchor: false);
                        Assert.InRange(tick - takeTick, 1, dialogueBudget - 1);
                        if (pad == 0)
                            arc.OneFrame(0.02f);
                        else
                            arc.Press(pad);
                        CheckPad(tick, pad);
                        ObserveMenu(!closes);
                        if (!closes)
                            AssertWorldActors();
                    }

                    void ObserveMenu(bool open)
                    {
                        AssertUnchangedState(menu: open, taken: true, latch: chest);
                        AssertPose(laneX, flushY);
                        Assert.Equal((north, north, 0u, 0u), (hero.CurrentDirection, hero.TargetDirection,
                            hero.CombinedVramFlagsAND, hero.CombinedVramFlagsOR));
                        Assert.Equal(chestFacing, (chest.CurrentDirection, chest.TargetDirection));
                        Assert.Equal((2u, 2u), (chest.CurrentAnimationId, chest.TargetAnimationId));
                        Assert.True(ScreenFadeDirector.Instance.IsSettled);
                        Assert.Null(controller.LastContact.H1Obstacle);
                        Assert.Null(controller.LastContact.H2Obstacle);
                        Assert.Equal((chest.PosX, chest.PosY, chest.PosZ, chest.Index2),
                            (state.InteractLatchEntityX, state.InteractLatchEntityY, state.InteractLatchEntityZ, state.InteractLatchFacing));
                        Assert.Equal((hero.PosX, hero.PosY, hero.PosZ, north),
                            (state.InteractLatchPlayerX, state.InteractLatchPlayerY, state.InteractLatchPlayerZ, state.InteractLatchDirection));
                        Assert.False(dialogue.IsAwaitingChoice);
                        if (open)
                        {
                            Assert.Equal((1, 0, 3), (dialogue.PageCountForTests, dialogue.PageIndexForTests, dialogue.CloseMaskForTests));
                            Assert.True(expectedPage == dialogue.CurrentLineForTests?.Text, "Unexpected page for Shared_S002.");
                            Assert.Empty(dialogue.ChoicesForTests);
                        }
                    }
                }

                void WalkLeg(uint pad, uint direction, double target, double speed, bool brake)
                {
                    VerifyReadInputs(2, atAnchor: false);
                    AssertStopped();
                    bool vertical = pad == PadState.Up;
                    double beforeX = X(), beforeY = Y();
                    double distance = vertical ? beforeY - target : target - beforeX;
                    double ramp = speed / (1 << acceleration);
                    const int brakeLimit = 2;
                    int heldLimit = brake ? (int)Math.Round(distance / speed, MidpointRounding.AwayFromZero)
                        : 1 + (int)Math.Ceiling((distance - ramp) / speed);
                    double drift = brake ? speed - ramp : 0;
                    double reach = ramp + (heldLimit - 1) * speed + drift;
                    double endX = vertical ? beforeX : beforeX + reach, endY = vertical ? beforeY - reach : beforeY;
                    int segmentLimit = heldLimit + (brake ? brakeLimit : 0);
                    predictedTotal += segmentLimit;
                    Assert.True(heldLimit >= 2 && movementStart + predictedTotal <= hardLimit);
                    var band = ProbeBand(beforeX, beforeY, endX, endY);
                    var expectedBand = !vertical
                        ? Enumerable.Range(5, 3).SelectMany(x => new[] { (x, 13), (x, 14) })
                        : brake ? Enumerable.Range(13, 6).Select(y => (5, y))
                        : Enumerable.Range(8, 7).Select(y => (7, y));
                    Assert.Equal(expectedBand.Order(), band.Order());
                    output.WriteLine($"Leg {direction:X}: ({beforeX},{beforeY}) -> ({endX},{endY}), "
                        + $"probe [{string.Join(", ", band.Order())}], budget {heldLimit}+{(brake ? brakeLimit : 0)}.");

                    arc.HoldDirections(pad);
                    double measuredRamp = 0, measuredSpeed = 0;
                    for (int held = 1; held <= heldLimit; held++)
                    {
                        double advance = held == 1 ? ramp : speed;
                        double applied = Step(pad, direction, vertical ? 0 : advance, vertical ? -advance : 0);
                        if (held == 1)
                            measuredRamp = applied;
                        if (held == 2)
                        {
                            measuredSpeed = applied;
                            int measuredBudget = brake ? (int)Math.Round(distance / measuredSpeed, MidpointRounding.AwayFromZero)
                                : 1 + (int)Math.Ceiling((distance - measuredRamp) / measuredSpeed);
                            Assert.Equal(heldLimit, measuredBudget);
                            output.WriteLine($"Measured ramp {measuredRamp}, speed {measuredSpeed}, held bound {measuredBudget}.");
                        }
                        if (!brake)
                        {
                            Assert.True(Separation() > 0);
                            if (Separation() <= 5 && X() >= Bounds(chest).X0 && X() < Bounds(chest).X1)
                            {
                                Assert.Equal(heldLimit, held);
                                Assert.True(Separation() + applied > 5);
                                return;
                            }
                        }
                    }
                    Assert.True(brake, "The final segment ended without an aligned positive gap of at most 5 px.");
                    arc.ReleaseDirections();
                    for (int neutral = 1; neutral <= brakeLimit; neutral++)
                    {
                        double coast = neutral == 1 ? measuredSpeed - measuredRamp : 0;
                        Step(0, direction, vertical ? 0 : coast, vertical ? -coast : 0);
                        if (Stopped())
                        {
                            Assert.Equal(brakeLimit, neutral);
                            break;
                        }
                    }
                    AssertStopped();
                    Assert.Equal((endX, endY), (X(), Y()));
                    motionPivots.Add((arc.Frame, X(), Y()));
                    output.WriteLine($"Pivot frame {arc.Frame}: ({X()}, {Y()}, {z}), all horizontal forces zero.");
                }

                double Step(uint pad, uint direction, double dx, double dy, double? contactY = null, bool retreat = false)
                {
                    VerifyReadInputs(2, atAnchor: false);
                    int tick = arc.Frame;
                    Assert.True(tick < (retreat ? hardLimit + menuLimit + retreatLimit : hardLimit));
                    int start = arc.Trace.Count, waitStart = waits.Count;
                    double nextX = X() + dx, nextY = Y() + dy;
                    Assert.Equal(contactY.HasValue, probe.TryFindObstacle(arc.HeroEntity, new Vector3((float)nextX, (float)nextY, z), out var obstacle));
                    if (contactY.HasValue)
                        Assert.Same(chest.OwnerEntity, obstacle);
                    double actualY = contactY - Y() ?? dy;
                    articleReads.Clear();
                    supportReads.Clear();
                    if (retreat)
                        arc.Press(pad);
                    else
                        arc.OneFrame(0.02f);
                    var motion = controller.LastContact;
                    output.WriteLine($"Frame {arc.Frame}, pad {pad:X}: ({X()}, {Y()}), requested ({motion.RequestedH1Amount}, {motion.RequestedH2Amount}), "
                        + $"actual ({motion.ActualH1Amount}, {motion.ActualH2Amount}), force ({hero.ForceX}, {hero.ForceY}), "
                        + $"ground {hero.CombinedVramFlagsAND:X}/{hero.CombinedVramFlagsOR:X}.");
                    CheckPad(tick, pad);
                    AssertUnchangedState(contact: contactY.HasValue ? chest : null, taken: retreat);
                    Assert.Equal((dx, dx, dy, actualY, false, contactY.HasValue), (motion.RequestedH1Amount, motion.ActualH1Amount,
                        motion.RequestedH2Amount, motion.ActualH2Amount, motion.H1Curtailed, motion.H2Curtailed));
                    Assert.Null(motion.H1Obstacle);
                    Assert.Same(contactY.HasValue ? chest.OwnerEntity : null, motion.H2Obstacle);
                    if (contactY.HasValue)
                        blocks++;
                    AssertPose(nextX, contactY ?? nextY);
                    Assert.Equal((direction, direction, pad == 0 ? 0u : 1u, pad == 0 ? 0u : 1u),
                        (hero.CurrentDirection, hero.TargetDirection, hero.CurrentAnimationId, hero.TargetAnimationId));
                    var actualFloor = (hero.CombinedVramFlagsAND, hero.CombinedVramFlagsOR);
                    Assert.True((actualFloor.Item2 & ~floorBit) == 0 && (actualFloor.Item1 & ~actualFloor.Item2) == 0);
                    if (actualFloor != floor)
                    {
                        floorChanges.Add((arc.Frame, Y(), actualFloor.Item1, actualFloor.Item2));
                        floor = actualFloor;
                    }
                    if (hero.TileY < row - 1)
                        Assert.Equal((0u, 0u), floor);

                    CheckActiveTrace(tick, start, waitStart);
                    AssertWorldActors();
                    return Math.Abs(dx == 0 ? motion.ActualH2Amount : motion.ActualH1Amount);
                }

                void CheckPad(int tick, uint pad)
                {
                    Assert.Equal((tick + 1, passes + tick + 1, pad, pad & ~previousPad, previousPad & ~pad), (arc.Frame,
                        dialogue.PassCountForTests, state.TickPad.ButtonsHold, state.TickPad.ButtonsJustPressed, state.TickPad.ButtonsReleased));
                    previousPad = pad;
                }

                void CheckActiveTrace(int tick, int start, int waitStart, bool fTake = false)
                {
                    var steps = arc.Trace.Skip(start).ToArray();
                    bool resumes = ((activeTicks + movementStart) & 1) == 0;
                    (int Slot, int Root, int Pc, int Op, EventTraceKind Kind)[] loop = resumes ? resumedTrace : suspendedTrace;
                    IEnumerable<(int Slot, int Root, int Pc, int Op, EventTraceKind Kind)> expected = fTake
                        ? [.. loop, (F, chestPc, chestPc, 0x0D, I), (F, chestPc, chestPc + 3, 0xFF, End)] : loop;
                    Assert.True(steps.Select(step => (step.Slot, step.ProgramStart, step.Pc, step.Opcode, step.Kind)).SequenceEqual(expected),
                        $"First loop change at trace tick {tick}: {string.Join("; ", steps.Select(step => $"{step.Slot}:{step.ProgramStart}/{step.Pc}:{step.Opcode:X2}:{step.Kind}"))}.");
                    Assert.All(steps, step => Assert.Equal(tick, step.Frame));
                    Assert.Equal(resumes ? resumedReads : southReads, articleReads);
                    Assert.Empty(supportReads);
                    Assert.Equal(resumes ? waitRoots.SelectMany(pc => new[] { (pc, 2, pc, 2, 0), (pc, 0, pc, 0, 0) })
                        : waitRoots.Select(pc => (pc, 0, pc, 1, 0)), waits.Skip(waitStart));
                    activeTicks++;
                }

                void AssertPose(double x, double y)
                {
                    Assert.Equal((x, y, z * one, 0, blocks, slides), (X(), Y(), hero.PosZ, hero.ForceAdjusted, hero.EntityBlockCount, hero.SlideCount));
                    Assert.Equal(((int)(x / 24), (int)(y / 16), height), (hero.TileX, hero.TileY, hero.TileZ));
                    Assert.Equal((x - 10, y - 7, (double)z, x + 11, y + 8, z + 32d), Bounds(hero));
                    Assert.Equal((mask, 3f), (controller.Settings.WalkabilityMask, controller.Settings.StepHeight));
                    Assert.Equal((1, z * one, true, Vector3.UnitZ, heroFlags),
                        (hero.IsOnGround, hero.FloorHeight, controller.IsGrounded, controller.GroundNormal, hero.Flags));
                    Assert.Null(hero.PlatformEntity);
                }

                void AssertWorldActors()
                {
                    Assert.Equal((5 + 5 * activeTicks, 4 + 2 * activeTicks, 2 + activeTicks),
                        (arc.Runner.NativeHandlerRunCounts.GetValueOrDefault((C, 4)),
                            arc.Runner.NativeHandlerRunCounts.GetValueOrDefault((C, 23)), arc.Runner.SaveBookEventRunCount));
                    Assert.Equal(initialVolumes, Actors().ToDictionary(actor => actor.EntityRefId, Bounds));
                    Assert.Equal(actorIds, CollidableIds());
                    Assert.All(Actors(), actor =>
                    {
                        Assert.Equal(EntityStatus.Normal, actor.Status);
                        Assert.Equal(initialFlags[actor.EntityRefId] | (articles.Contains(actor) ? 0x380u : 0), actor.Flags);
                        Assert.Null(actor.PlatformEntity);
                    });
                    Assert.Equal(new[] { southCell }, writes);
                    Assert.Equal((0, 0), SouthCellBits());
                }

                double X() => hero.PosX / (double)one;
                double Y() => hero.PosY / (double)one;
                double Separation() => Bounds(hero).Y0 - chestSouth;
                bool Stopped() => (hero.ForceX, hero.ForceY, hero.TargetForceX, hero.TargetForceY, hero.FinalForceX,
                    hero.FinalForceY, hero.AdjustedForceX, hero.AdjustedForceY, hero.PreviousAdjustedForceX,
                    hero.PreviousAdjustedForceY, controller.Velocity) == (0, 0, 0, 0, 0, 0, 0, 0, 0, 0, Vector3.Zero);
                void AssertStopped() => Assert.True(Stopped(), $"Horizontal force not zero at pivot frame {arc.Frame}.");
            }

            void VerifyReadInputs(int tick, bool atAnchor = true)
            {
                Assert.All(inventory, count => Assert.Equal(0, count));
                Assert.All(state.TemporaryFlags, word => Assert.Equal(0u, word));
                Assert.Equal((SaveBook.SpriteType, 0, SaveBook.TickCode, 0),
                    (book.SpriteType, book.ProgramIndexes[C] & 0x7F, book.SpriteProgramIndexes[C], SaveBook.ReadState(book)));
                Assert.Null(book.TouchingEntity);
                Assert.Empty(EntitySearchService.GetMatchingEntitiesBySearchType(hero, 0x8B, arc.Entities, hero));
                if (atAnchor)
                    Assert.Equal((5, 18, 1), (hero.TileX, hero.TileY, hero.TileZ));
                else
                    Assert.True(hero.TileZ == height && hero.TileX is >= 5 and <= 7 && hero.TileY is >= 8 and <= 18);
                Assert.Equal(new[] { (10, 39, 2), (12, 39, 2), (14, 41, 2), (14, 43, 2), (8, 39, 2) },
                    articles.Select(actor => (actor.TileX, actor.TileY, actor.TileZ)));
                foreach (var article in articles)
                {
                    Assert.Same(article, Assert.Single(EntitySearchService.GetMatchingEntitiesBySearchType(hero, article.EntityRefId, arc.Entities, hero)));
                    Assert.False(article.TileX is >= 3 and <= 7 && article.TileY is >= 41 and <= 43 && article.TileZ == 2);
                    Assert.Equal(EntityStatus.Normal, article.Status);
                    Assert.Null(article.PlatformEntity);
                    Assert.Null(article.TouchingEntity);
                    Assert.Equal(0u, article.TargetAnimationId);
                    Assert.True(field.TryReadBinaryCell(article.TileX, article.TileY, out int ground, out _));
                    Assert.Equal((2, 32 * one, 32 * one, 1, 1), (ground, article.PosZ, article.TerrainHeight,
                        article.IsOnGround, article.CollidedWithEntityZ));
                    Assert.Equal(tick == 1 ? (0x84, 0xFF) : (0, 4), (article.ProgramIndexes[C], article.SpriteProgramIndexes[C]));
                    if (atAnchor)
                        output.WriteLine($"Before tick {tick}: article {article.EntityRefId} tile ({article.TileX},{article.TileY},{article.TileZ}), "
                            + $"Z {article.PosZ}, terrain {article.TerrainHeight}, raw {ground}, on ground {article.IsOnGround}, "
                            + $"Z contact {article.CollidedWithEntityZ}, C {article.ProgramIndexes[C]:X2}/{article.SpriteProgramIndexes[C]:X2}.");
                }
                foreach (var actor in Actors().Where(actor => (actor.ProgramIndexes[C] & 0x7F) == 0))
                {
                    bool hasHandler = arc.Runner.NativeSprites.TryGet(C, actor.SpriteProgramIndexes[C], actor.SpriteType, out _);
                    bool idleLiftable = actor.EntityRefId is 10 or 11 && actor.SpriteType == 291 && actor.SpriteProgramIndexes[C] == 23
                        && actor.PlatformEntity == null;
                    Assert.True(hasHandler == (idleLiftable || articles.Contains(actor) && actor.SpriteProgramIndexes[C] == 4),
                        $"Unqualified native C: record {actor.EntityRefId}, sprite type {actor.SpriteType}, C{actor.SpriteProgramIndexes[C]}.");
                }
                foreach (var (id, program, root) in new[] { (1, 0x85, 1564), (2, 0x86, 1588) })
                {
                    var actor = Assert.IsType<EntityScriptProxy>(arc.EntityByRecord(id));
                    Assert.Equal(program, actor.ProgramIndexes[C]);
                    Assert.Null(actor.TouchingEntity);
                    if (tick == 1)
                        Assert.Null(actor.EventProgramState.Codes);
                    else
                        Assert.Equal(root + 1, actor.EventProgramState.CodeIndex);
                }
                Assert.All(waits.Where(wait => wait.Pc == 724), wait => Assert.Equal(0, wait.Result));
            }
        }

        void ProbeNorthCorridor()
        {
            AssertUnchangedState();
            Assert.Equal(0u, portal.RequiredFacingDirection);
            var chestBounds = Bounds(chest);
            int chestX = (int)Math.Ceiling((chestBounds.X0 + chestBounds.X1) / 2);
            const int turnY = 216, startX = 132, startY = 296;
            double stopY = chestBounds.Y1 + 12;
            var visitedCells = ProbeBand(startX, startY, startX, turnY);
            visitedCells.UnionWith(ProbeBand(startX, turnY, chestX, turnY));
            visitedCells.UnionWith(ProbeBand(chestX, turnY, chestX, stopY));
            Assert.Equal(Enumerable.Range(14, 5).Select(y => (5, y)).Concat(Enumerable.Range(5, 3).Select(x => (x, 13)))
                .Concat(Enumerable.Range(8, 5).Select(y => (7, y))).Order(), visitedCells.Order());
            output.WriteLine($"Probe only: ({startX},{startY}) -> ({startX},{turnY}) -> ({chestX},{turnY}) -> ({chestX},{stopY}), "
                + $"{visitedCells.Count} cells; {stopY - 7 - chestBounds.Y1} px clear of chest.");
        }

        HashSet<(int X, int Y)> ProbeBand(double startX, double startY, double endX, double endY, EntityScriptProxy? expectedObstacle = null)
        {
            Assert.True(startX == endX || startY == endY);
            double x0 = Math.Min(startX, endX), x1 = Math.Max(startX, endX);
            double y0 = Math.Min(startY, endY), y1 = Math.Max(startY, endY);
            int samples = (int)Math.Ceiling(x1 - x0 + y1 - y0);
            for (int i = 0; i <= samples; i++)
            {
                double rootX = Math.Min(x0 + i, x1), rootY = Math.Min(y0 + i, y1);
                int cx = (int)(rootX / 24), cy = (int)(rootY / 16);
                Assert.Equal(Enumerable.Range(1, 8), zones.Where(zone => cx >= zone.X1 && cx <= zone.X2
                    && cy >= zone.Y1 && cy <= zone.Y2).Select(zone => zone.Id));
                if (probe.TryFindObstacle(arc.HeroEntity, new Vector3((float)rootX, (float)rootY, z), out var obstacle))
                    Assert.Same(expectedObstacle?.OwnerEntity, obstacle);
            }
            var body = Bounds(hero);
            double left = x0 + body.X0 - hero.PosX / (double)one, right = x1 + body.X1 - hero.PosX / (double)one;
            double top = y0 + body.Y0 - hero.PosY / (double)one, bottom = y1 + body.Y1 - hero.PosY / (double)one;
            var overlaps = Actors().Where(actor =>
            {
                var other = Bounds(actor);
                return other.X0 < right && other.X1 > left && other.Y0 < bottom && other.Y1 > top && other.Z0 < body.Z1 && other.Z1 > body.Z0;
            });
            Assert.Equal(expectedObstacle == null ? [] : new[] { expectedObstacle }, overlaps);
            var visitedCells = new HashSet<(int X, int Y)>();
            for (int x = (int)Math.Floor(left); x < right; x++)
            for (int y = (int)Math.Floor(top); y < bottom; y++)
            {
                int cx = x / 24, cy = y / 16, cell = cy * tile.MapSize.Width + cx;
                bool atPortal = (cx, cy) == (column, row);
                if (visitedCells.Add((cx, cy)))
                {
                    Assert.Equal((1, 0, atPortal ? 0x80 : 0, 4, -1), (raw.Height[cell], raw.Walkability[cell],
                        raw.GroundProperty[cell], raw.Slope[cell], raw.WallTilesOffset[cell]));
                    Assert.Equal(atPortal ? new[] { 0 } : Array.Empty<int>(), host.Portals.Where(p =>
                        cx >= p.X1 && cx <= p.X2 && cy >= p.Y1 && cy <= p.Y2).Select(p => p.Index));
                }
                var point = new Vector3((float)Math.Max(x, left), (float)Math.Max(y, top), z + controller.Settings.StepHeight);
                Assert.True(field.TrySampleGround(point, float.MaxValue, mask, out var sample));
                Assert.Equal(((float)z, Vector3.UnitZ, true, 0, atPortal ? 0x80 : 0), (sample.GroundHeight, sample.Normal,
                    sample.IsWalkable, field.SampleRawWalkability(point), field.SampleGroundProperty(point)));
            }
            return visitedCells;
        }

        static (int, int, int, int, EventTraceKind)[] ShopA() =>
            [(A, 88, 88, 0x41, I), (A, 88, 91, 0x65, I), (A, 88, 99, 0xFF, End)];

        void AssertCode(int pc, params int[] bytes) => Assert.Equal(bytes, document.Codes[pc..(pc + bytes.Length)]);

        IEnumerable<EntityScriptProxy> Actors() => arc.Entities.Where(actor => actor != hero);

        IEnumerable<int> CollidableIds() => host.Collidables.Where(actor => actor != hero).Select(actor => actor.EntityRefId);

        (int Walk, int Floor) SouthCellBits()
        {
            Assert.True(field.TryReadBinaryCell(5, 46, out _, out int walk));
            return (walk, field.SampleGroundProperty(new Vector3(132, 744, z)));
        }

        void AssertAnchorVolume()
        {
            var body = Bounds(hero);
            Assert.Equal((122d, 289d, 16d, 143d, 304d, 48d), body);
            for (int x = (int)body.X0; x < body.X1; x++)
            for (int y = (int)body.Y0; y < body.Y1; y++)
            {
                var point = new Vector3(x, y, z + controller.Settings.StepHeight);
                Assert.True(field.TrySampleGround(point, float.MaxValue, mask, out var sample));
                Assert.Equal(((float)z, Vector3.UnitZ, true, 0, 0x80),
                    (sample.GroundHeight, sample.Normal, sample.IsWalkable, field.SampleRawWalkability(point), field.SampleGroundProperty(point)));
            }
            Assert.DoesNotContain(Actors(), actor =>
            {
                var other = Bounds(actor);
                return other.X0 < body.X1 && other.X1 > body.X0 && other.Y0 < body.Y1 && other.Y1 > body.Y0
                    && other.Z0 < body.Z1 && other.Z1 > body.Z0;
            });
            Assert.False(probe.TryFindObstacle(arc.HeroEntity, new Vector3(hero.PosX / (float)one, hero.PosY / (float)one, z), out _));
        }

        void AssertUnchangedState(EntityScriptProxy? contact = null, bool menu = false, bool taken = false, EntityScriptProxy? latch = null)
        {
            Assert.Equal(departure.GameFlags, state.GameFlags);
            Assert.Equal(departure.TemporaryFlags, state.TemporaryFlags);
            Assert.Equal(departure.MapTable, state.MapIdToInternalMapIndexTable);
            Assert.Equal(inventory, state.NumberOfItems);
            Assert.Equal(portals, host.Portals.Select(p => p.Flags));
            Assert.Equal((menu ? Alundra.Session.GameState.PlayerControlBits.MenuOpen : 0u, false, false, false, menu, opens + (taken ? 1 : 0)),
                (state.PlayerControlFlags, state.IsWarpDisabled, warp.HasPendingArrival, warp.IsTransitionInProgress, dialogue.IsOpen, dialogue.OpenSerial));
            Assert.Null(warp.PendingWorldPathForTests);
            Assert.Null(SaveGameDirectorTestSupport.GetPendingWorldToLoad(world.Game!.GameManager));
            Assert.Same(latch, state.InteractLatchEntity);
            Assert.Null(host.ActiveCollisionEntity);
            Assert.Null(hero.CarriedEntity);
            Assert.Same(contact, hero.XCollisionEntity);
            Assert.Same(hero, arc.Proxy.EntityFollowedByCamera);
            Assert.Empty(effects.ActiveSlots);
            Assert.Equal(audio, AudioState());
            Assert.Null(host.SoundPlayer);
        }

        (int, bool, bool, bool) AudioState() =>
            (BgmPlayer.Instance.CurrentMapSoundIndex, BgmPlayer.Instance.IsCurrentVoiceAlive,
                BgmPlayer.Instance.ResetSoundFlag, arc.Proxy.BgmFadeDirector.IsArmed);

        void Report(string stage, int start = 0)
        {
            output.WriteLine($"{stage} {arc.Frame}: ({hero.PosX / (double)one}, {hero.PosY / (double)one}, {hero.PosZ / (double)one}); "
                + $"animation {hero.CurrentAnimationId:X}/{hero.TargetAnimationId:X}, direction {hero.CurrentDirection:X}/{hero.TargetDirection:X}; "
                + $"control {state.PlayerControlFlags:X}, floor {hero.CombinedVramFlagsAND:X}/{hero.CombinedVramFlagsOR:X}, writes [{string.Join(", ", writes)}].");
            output.WriteLine($"Actors: {string.Join("; ", Actors().Select(actor => $"{actor.EntityRefId}:{actor.Status}:{Bounds(actor)}"))}.");
            output.WriteLine($"Collidables: {string.Join(", ", CollidableIds())}; sprite fallbacks: {arc.Runner.SpriteEventRunCount}.");
            output.WriteLine($"Trace: {string.Join("; ", arc.Trace.Skip(start).Select(step => $"{step.Slot}:{step.ProgramStart}/{step.Pc}:{step.Opcode:X2}:{step.Kind}"))}.");
        }
    }

    private static (double X0, double Y0, double Z0, double X1, double Y1, double Z1) Bounds(EntityScriptProxy entity)
    {
        const double one = 65536d;
        int x = entity.PosX + entity.ModX, y = entity.PosY + entity.ModY, z = entity.PosZ + entity.ModZ;
        return (x / one, y / one, z / one, (x + entity.Width + 1) / one, (y + entity.Height + 1) / one, (z + entity.Depth + 1) / one);
    }
}
