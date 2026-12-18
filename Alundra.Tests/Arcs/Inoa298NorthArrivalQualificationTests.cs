#nullable enable
using System;
using System.Collections.Generic;
using System.Globalization;
using System.Linq;
using Alundra.Audio;
using Alundra.Cells;
using Alundra.Dialogues;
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
using CasaEngine.Framework.Scene.Entities.Components;
using Microsoft.Xna.Framework;
using Xunit;
using Xunit.Abstractions;

namespace Alundra.Tests.Arcs;

[Collection(MusicPlayerSingletonCollection.Name)]
public sealed class Inoa298NorthArrivalQualificationTests(ITestOutputHelper output)
{
    [Fact]
    public void Map298ReconstructedNorthArrivalStopsAfterOneNeutralTick()
    {
        const int one = 1 << 16, column = 5, row = 18, height = 1, z = height * 16;
        const int A = ScriptHelper.ProgramALoad, B = ScriptHelper.ProgramBMap;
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
            0, 0, 0, 1, RealController: true, Prefabs: true, Arrival: departure.Arrival),
            beforeInitialize: world =>
                world.Game!.AssetContentManager.RegisterAssetLoader(typeof(TileSetData), new AssetLoader<TileSetData>()),
            exportRoot: export);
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
        var waits = new List<(int Pc, int Advance, int ResumePc)>();
        var births = new List<(int Pc, int Record, EntityStatus Status)>();
        var shifts = new List<int>();
        var xByRecord = bootActors.ToDictionary(actor => actor.EntityRefId, actor => actor.PosX);
        arc.Runner.TraceSink += entry =>
        {
            if (entry.ProgramSlot == B && entry.Opcode == 0x37)
                waits.Add((entry.CodeIndex, entry.Size, entry.State.Parameters[1]));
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
        Assert.Equal(new[] { 196, 320, 448, 576, 724 }.Select(pc => (pc, 0, pc)), waits);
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

        void AssertUnchangedState()
        {
            Assert.Equal(departure.GameFlags, state.GameFlags);
            Assert.Equal(departure.TemporaryFlags, state.TemporaryFlags);
            Assert.Equal(departure.MapTable, state.MapIdToInternalMapIndexTable);
            Assert.Equal(inventory, state.NumberOfItems);
            Assert.Equal(portals, host.Portals.Select(p => p.Flags));
            Assert.Equal((0u, false, false, false, false, opens), (state.PlayerControlFlags, state.IsWarpDisabled, warp.HasPendingArrival,
                warp.IsTransitionInProgress, dialogue.IsOpen, dialogue.OpenSerial));
            Assert.Null(warp.PendingWorldPathForTests);
            Assert.Null(SaveGameDirectorTestSupport.GetPendingWorldToLoad(world.Game!.GameManager));
            Assert.Null(state.InteractLatchEntity);
            Assert.Null(host.ActiveCollisionEntity);
            Assert.Null(hero.CarriedEntity);
            Assert.Null(hero.XCollisionEntity);
            Assert.Same(hero, arc.Proxy.EntityFollowedByCamera);
            Assert.Empty(effects.ActiveSlots);
            Assert.Equal(audio, AudioState());
            Assert.Null(host.SoundPlayer);
        }

        (int, bool, bool, bool) AudioState() =>
            (BgmPlayer.Instance.CurrentMapSoundIndex, BgmPlayer.Instance.IsCurrentVoiceAlive,
                BgmPlayer.Instance.ResetSoundFlag, arc.Proxy.BgmFadeDirector.IsArmed);

        void Report(string stage)
        {
            output.WriteLine($"{stage} {arc.Frame}: ({hero.PosX / (double)one}, {hero.PosY / (double)one}, {hero.PosZ / (double)one}); "
                + $"animation {hero.CurrentAnimationId:X}/{hero.TargetAnimationId:X}, direction {hero.CurrentDirection:X}/{hero.TargetDirection:X}; "
                + $"control {state.PlayerControlFlags:X}, floor {hero.CombinedVramFlagsAND:X}/{hero.CombinedVramFlagsOR:X}, writes [{string.Join(", ", writes)}].");
            output.WriteLine($"Actors: {string.Join("; ", Actors().Select(actor => $"{actor.EntityRefId}:{actor.Status}:{Bounds(actor)}"))}.");
            output.WriteLine($"Collidables: {string.Join(", ", CollidableIds())}; sprite fallbacks: {arc.Runner.SpriteEventRunCount}.");
            output.WriteLine($"Trace: {string.Join("; ", arc.Trace.Select(step => $"{step.Slot}:{step.ProgramStart}/{step.Pc}:{step.Opcode:X2}:{step.Kind}"))}.");
        }
    }

    private static (double X0, double Y0, double Z0, double X1, double Y1, double Z1) Bounds(EntityScriptProxy entity)
    {
        const double one = 65536d;
        int x = entity.PosX + entity.ModX, y = entity.PosY + entity.ModY, z = entity.PosZ + entity.ModZ;
        return (x / one, y / one, z / one, (x + entity.Width + 1) / one, (y + entity.Height + 1) / one, (z + entity.Depth + 1) / one);
    }
}
