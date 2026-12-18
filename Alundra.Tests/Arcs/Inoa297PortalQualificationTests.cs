#nullable enable
using System;
using System.Collections.Generic;
using System.Globalization;
using System.IO;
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
public sealed class Inoa297PortalQualificationTests(ITestOutputHelper output)
{
    [Fact]
    public void Map297NorthPortalStopsAtTheFirstWarpOrObstacleFromTheExportedCenter() => MeasureNorthDeparture(output);

    internal sealed record NorthDeparture(ArcArrival Arrival, string WorldPath, uint[] GameFlags, uint[] TemporaryFlags,
        short[] Inventory, ushort[] MapTable, bool NewGameInventoryInitialized);

    internal static NorthDeparture MeasureNorthDeparture(ITestOutputHelper output)
    {
        const int one = 1 << 16, column = 30, row = 26, height = 10, rim = row * 16;
        const int x = column * 24 + 12, y = rim + 8, z = height * 16, upBudget = 8;
        const int A = ScriptHelper.ProgramALoad, B = ScriptHelper.ProgramBMap, C = ScriptHelper.ProgramCTick;
        const uint floorBit = 0x8000, mask = 0x10041, north = 0x10;
        const string folder = "Inoa (destroyed)-297";
        const string source = @"Maps\Inoa\Inoa (destroyed)-297\Inoa (destroyed)-297.world";
        const string destination = @"Maps\Inoa\Inoa (inner, destroyed)-298\Inoa (inner, destroyed)-298.world";
        var export = DialogueTestAssets.FindExportRoot();
        var index = new WorldIndexTable(export);
        Assert.Equal(source, index.Resolve(297));
        Assert.Equal(destination, index.Resolve(298));
        Assert.True(File.Exists(Path.Combine(export, source)));
        Assert.True(File.Exists(Path.Combine(export, destination)));
        var (document, _) = DialogueTestAssets.LoadExportedMap(export, 297);
        Assert.Equal(297, document.MapIndex);
        Assert.Equal(new[] { 0, 84, 88, 92, 96, 132 }, document.EventCodesBTable);
        Assert.Equal(new[] { 0x02, 0x78, 0 }, document.Codes[132..135]);
        Assert.Equal(0xFF, document.Codes[252]);

        using var arc = new ArcRun(new ArcSpec("Inoa297-NorthPortal", "Inoa", folder, [],
            column, row, height, upBudget + 1, RealController: true, Prefabs: true),
            beforeInitialize: world =>
                world.Game!.AssetContentManager.RegisterAssetLoader(typeof(TileSetData), new AssetLoader<TileSetData>()),
            exportRoot: export);
        var world = Assert.IsType<CasaEngine.Framework.Scene.World.World>(arc.RealWorld);
        var tile = Assert.IsType<TileMapData>(world.Entities.Select(entity => entity.RootComponent).OfType<TileMapComponent>().Single().TileMapData);
        Assert.Equal(("map_297.json", "297"), (tile.CustomProperties["SourceFileName"], tile.CustomProperties["MapIndex"]));
        Assert.True(CellsRecords.TryParse(tile.CustomProperties, folder, out var raw));
        int centreCell = row * tile.MapSize.Width + column, rimCell = centreCell - tile.MapSize.Width;
        Assert.Equal((297, height, 0, 0x80, 4, -1), (raw.MapIndex, raw.Height[centreCell], raw.Walkability[centreCell],
            raw.GroundProperty[centreCell], raw.Slope[centreCell], raw.WallTilesOffset[centreCell]));
        Assert.Equal((16, 0, 0x10, 0x67, 1200), (raw.Height[rimCell], raw.Walkability[rimCell], raw.GroundProperty[rimCell],
            raw.Slope[rimCell], raw.WallTilesOffset[rimCell]));
        Assert.Equal(Enumerable.Range(0, 5).Select(id => (id, 0, 0, 51, 59, 129 + id)),
            tile.ObjectLayers.Single(layer => layer.Name == "MapEvents").Objects.Select(entry =>
            {
                int Read(string key) => int.Parse(entry.CustomProperties[key], CultureInfo.InvariantCulture);
                return (Read("Index"), Read("X1"), Read("Y1"), Read("X2"), Read("Y2"), Read("EventCodesBIndex"));
            }));

        var hero = arc.Hero;
        var host = (IScriptHost)arc.Proxy;
        var state = ArcRun.State;
        var warp = WarpDirector.Instance;
        var dialogue = DialogueDirector.Instance;
        var controller = Assert.IsType<CharacterControllerComponent>(hero.Controller);
        var field = Assert.IsType<CellsCollisionField>(world.CollisionField);
        var probe = Assert.IsType<MovementObstacleProbe>(world.MovementObstacleProbe);
        var effects = Assert.IsType<EffectStage>(arc.Proxy.EffectStage).Reservoir;
        var portal = Assert.Single(host.Portals, p => p.X1 <= column && p.X2 >= column && p.Y1 <= row && p.Y2 >= row);
        Assert.Equal((0, column, row, column, row, 298, 5, 18, 0, 0x5001),
            (portal.Index, portal.X1, portal.Y1, portal.X2, portal.Y2, portal.DestMapId, portal.DestTileX, portal.DestTileY, portal.ZLevel, portal.Flags));
        Assert.Equal((1u, 1, 0x1000u, north, north), (portal.RequiredFacingDirection, portal.ArrivalDirectionIndex, PadState.Up,
            AnimationTables.DirectionByButtons[(int)(PadState.Up >> 12)], AnimationTables.CardinalDirectionTable[portal.ArrivalDirectionIndex]));
        Assert.True(warp.IsGameManagerAttached);
        Assert.Null(host.SoundPlayer);

        var globals = state.GameFlags.ToArray();
        var locals = state.TemporaryFlags.ToArray();
        var inventory = state.NumberOfItems.ToArray();
        var mapTable = state.MapIdToInternalMapIndexTable.ToArray();
        var portalFlags = host.Portals.Select(p => p.Flags).ToArray();
        var audio = AudioState();
        int writes = 0, opens = dialogue.OpenSerial;
        Assert.IsType<CellStore>(arc.Proxy.CellMutator).CellsMutated += indices => writes += indices.Count();
        Assert.All(globals, value => Assert.Equal(0u, value));
        Assert.All(locals, value => Assert.Equal(0u, value));
        Assert.Equal(new[] { (3, (short)1), (35, (short)1), (51, (short)1) },
            inventory.Select((count, slot) => (slot, count)).Where(item => item.count != 0));
        Assert.True(field.TryReadBinaryCell(column, row, out int centreHeight, out int walkability));
        Assert.Equal((height, 0), (centreHeight, walkability));
        Assert.Equal((x, y, z), Position(hero));
        Assert.Empty(effects.ActiveSlots);
        AssertCanPlay();

        arc.OneFrame(0.02f);
        Report("Neutral anchor", 0);
        AssertCanPlay();
        AssertUnchangedState();
        Assert.Equal((x, y, z), Position(hero));
        Assert.Equal((0u, 0u, 0u, 0u), (hero.CurrentDirection, hero.TargetDirection, hero.CurrentAnimationId, hero.TargetAnimationId));
        AssertSupport();
        int anchorTrace = arc.Trace.Count;
        var anchorEffects = EffectStates();
        var anchorBodies = CollidableVolumes();
        var anchorActors = arc.Entities.ToArray();
        Assert.Equal(new ArcInstruction[]
        {
            new(0, B, 84, 84, 0x00, EventTraceKind.Break),
            new(0, B, 88, 88, 0x00, EventTraceKind.Break),
            new(0, B, 92, 92, 0x00, EventTraceKind.Break),
            new(0, B, 96, 96, 0xA2, EventTraceKind.Implemented),
            new(0, B, 96, 104, 0xA2, EventTraceKind.Implemented),
            new(0, B, 96, 112, 0xA2, EventTraceKind.Implemented),
            new(0, B, 96, 120, 0xA2, EventTraceKind.Implemented),
            new(0, B, 96, 128, 0xFF, EventTraceKind.End),
            new(0, B, 132, 132, 0x02, EventTraceKind.Implemented),
            new(0, B, 132, 252, 0xFF, EventTraceKind.End),
            new(0, A, 80, 80, 0x41, EventTraceKind.Implemented),
            new(0, A, 80, 83, 0xFF, EventTraceKind.End),
        }, arc.Trace);
        Assert.Equal(new[]
        {
            (0, 1, 492 * one, 296 * one, 160 * one + 1, 0), (0, 2, 732 * one, 424 * one, 160 * one + 1, 0),
            (0, 3, 756 * one, 552 * one, 128 * one + 1, 0), (0, 4, 132 * one, 728 * one, 48 * one + 1, 0),
        }, anchorEffects);

        var anchorBody = Bounds(hero);
        Assert.Equal((722d, 417d, 160d, 743d, 432d, 192d), anchorBody);
        double stopY = y + rim - anchorBody.Y0;
        float minRim = float.PositiveInfinity, maxRim = float.NegativeInfinity;
        for (int px = (int)anchorBody.X0; px < anchorBody.X1; px++)
        {
            for (int py = rim; py < anchorBody.Y1; py++)
            {
                var point = new Vector3(px, py, z + controller.Settings.StepHeight);
                Assert.True(field.TrySampleGround(point, float.MaxValue, mask, out var sample));
                Assert.Equal(((float)z, Vector3.UnitZ, true, 0, 0x80),
                    (sample.GroundHeight, sample.Normal, sample.IsWalkable, field.SampleRawWalkability(point), field.SampleGroundProperty(point)));
            }
            Assert.True(field.TrySampleGround(new Vector3(px, rim - 1, z), float.MaxValue, mask, out var border));
            Assert.True(border.GroundHeight > z + controller.Settings.StepHeight);
            minRim = Math.Min(minRim, border.GroundHeight);
            maxRim = Math.Max(maxRim, border.GroundHeight);
        }
        Assert.Equal((242f, 256f), (minRim, maxRim));
        output.WriteLine($"Support Z={z}; north rim Y={rim}, Z={minRim}..{maxRim}; first possible terrain stop Y={stopY}.");

        var walk = Assert.IsAssignableFrom<IReadOnlyDictionary<int, AnimSetEntry>>(hero.AnimSetsByAnim)[1];
        int speed = AnimationTables.OffsetYList[north] * walk.Speed, ramp = speed >> (walk.Acceleration & 0xF);
        Assert.Equal((0, 0, 0, -53248, -106496), (AnimationTables.OffsetXList[north], hero.ForceX, hero.ForceY, ramp, speed));
        int up = 0, firstInstruction = anchorTrace;
        arc.HoldDirections(PadState.Up);
        try
        {
            while (up < upBudget)
            {
                AssertCanPlay();
                var body = Bounds(hero);
                double step = (up == 0 ? ramp : speed) / (double)one;
                double beforeY = Position(hero).Y, nextY = Math.Max(beforeY + step, stopY);
                Assert.DoesNotContain(CollidableVolumes(), volume =>
                {
                    var box = volume.Box;
                    return box.X0 < body.X1 && box.X1 > body.X0 && box.Y0 < body.Y1 && box.Y1 > body.Y0 + nextY - beforeY
                        && box.Z0 < body.Z1 && box.Z1 > body.Z0;
                });
                Assert.False(probe.TryFindObstacle(arc.HeroEntity, new Vector3(x, (float)nextY, z), out _));

                arc.OneFrame(0.02f);
                Report($"Up {++up}", firstInstruction);
                firstInstruction = arc.Trace.Count;
                var motion = controller.LastContact;
                Assert.Equal((PadState.Up, up == 1 ? PadState.Up : 0u, 0u),
                    (state.TickPad.ButtonsHold, state.TickPad.ButtonsJustPressed, state.TickPad.ButtonsReleased));
                Assert.Equal((north, north, 1u, 1u, 1), (hero.CurrentDirection, hero.TargetDirection, hero.CurrentAnimationId,
                    hero.TargetAnimationId, hero.AnimationDirection));
                Assert.Equal((0f, 0f, (float)step), (motion.RequestedH1Amount, motion.ActualH1Amount, motion.RequestedH2Amount));
                AssertUnchangedState();
                Assert.Equal(anchorActors, arc.Entities);
                Assert.Equal(anchorBodies, CollidableVolumes());
                Assert.Equal(anchorEffects, EffectStates());
                if (warp.HasPendingArrival || warp.IsTransitionInProgress || state.PlayerControlFlags != 0
                    || state.IsWarpDisabled || dialogue.IsOpen || state.InteractLatchEntity is not null || hero.XCollisionEntity is not null
                    || motion.H1Obstacle is not null || motion.H2Obstacle is not null || motion.H1Curtailed || motion.H2Curtailed
                    || hero.TileX != column || hero.TileY != row || !controller.IsGrounded)
                {
                    break;
                }
                Assert.Equal((x, beforeY + step, z), Position(hero));
                AssertSupport();
            }
        }
        finally
        {
            arc.ReleaseDirections();
        }

        Assert.True(warp.HasPendingArrival, $"No warp request at the first stop after {up} ticks Up.");
        Assert.True(warp.IsTransitionInProgress);
        Assert.False(ScreenFadeDirector.Instance.IsSettled);
        Assert.Equal(destination, warp.PendingWorldPathForTests);
        int arrivalX = (portal.DestTileX * 24 + 12) * one, arrivalY = (portal.DestTileY * 16 + 8) * one;
        Assert.Equal((298u, arrivalX, arrivalY, 0, 0x36u, north, 0), warp.ArrivalRecordForTests);
        Assert.Single(arc.Log!.Infos, line => line.StartsWith("WarpDirector: departure through portal 0 to map 298,", StringComparison.Ordinal));
        Assert.Equal((2, 3, (x, stopY, z)), (up, arc.Frame, Position(hero)));
        var last = controller.LastContact;
        Assert.Equal((0f, 0f, -1.625f, -0.1875f, false, true), (last.RequestedH1Amount, last.ActualH1Amount,
            last.RequestedH2Amount, last.ActualH2Amount, last.H1Curtailed, last.H2Curtailed));
        Assert.Null(last.H1Obstacle);
        Assert.Null(last.H2Obstacle);
        AssertSupport();
        AssertClearControl();
        Assert.Null(SaveGameDirectorTestSupport.GetPendingWorldToLoad(world.Game!.GameManager));
        Assert.Empty(arc.SkippedOrExceeded);
        var terminalRoots = new[] { (84, 85), (88, 89), (92, 93), (96, 128), (132, 252) };
        ArcInstruction[] padTrace =
        [
            ..terminalRoots.Select(root => new ArcInstruction(1, B, root.Item1, root.Item2, 0xFF, EventTraceKind.End)),
            new(1, C, 288, 288, 0x36, EventTraceKind.Implemented),
            new(1, C, 304, 304, 0x00, EventTraceKind.Break),
            ..terminalRoots.Select(root => new ArcInstruction(2, B, root.Item1, root.Item2, 0xFF, EventTraceKind.End)),
            new(2, C, 288, 288, 0x36, EventTraceKind.Implemented),
            new(2, C, 304, 305, 0x78, EventTraceKind.Implemented),
            new(2, C, 304, 194, 0xAD, EventTraceKind.Implemented),
            new(2, C, 304, 203, 0x7E, EventTraceKind.Implemented),
            new(2, C, 304, 204, 0x58, EventTraceKind.Implemented),
            new(2, C, 304, 218, 0x5A, EventTraceKind.Implemented),
            new(2, C, 304, 221, 0x7D, EventTraceKind.Implemented),
            new(2, C, 304, 308, 0x31, EventTraceKind.Implemented),
            new(2, C, 304, 304, 0x00, EventTraceKind.Break),
        ];
        Assert.Equal(padTrace, arc.Trace.Skip(anchorTrace));
        var arrival = warp.ArrivalRecordForTests;
        return new NorthDeparture(new ArcArrival(arrival.PosX, arrival.PosY, arrival.PosZ, arrival.AnimationId, arrival.DirectionId),
            Assert.IsType<string>(warp.PendingWorldPathForTests), state.GameFlags.ToArray(), state.TemporaryFlags.ToArray(),
            state.NumberOfItems.ToArray(), state.MapIdToInternalMapIndexTable.ToArray(), state.NewGameInventoryInitialized);

        void AssertCanPlay()
        {
            Assert.Equal((false, false, (string?)null), (warp.HasPendingArrival, warp.IsTransitionInProgress, warp.PendingWorldPathForTests));
            Assert.Equal((0, 297, 298, mask, 3f),
                (PlayerManager.BootsLevelOf(state), (int)state.MapIdToInternalMapIndexTable[297],
                    (int)state.MapIdToInternalMapIndexTable[portal.DestMapId], controller.Settings.WalkabilityMask, controller.Settings.StepHeight));
            AssertClearControl();
        }

        void AssertClearControl()
        {
            Assert.Equal((0u, false, false, opens), (state.PlayerControlFlags, state.IsWarpDisabled, dialogue.IsOpen, dialogue.OpenSerial));
            Assert.Null(state.InteractLatchEntity);
            Assert.Null(hero.XCollisionEntity);
        }

        void AssertSupport()
        {
            Assert.Equal((column, row, height, 1, z * one, floorBit, floorBit),
                (hero.TileX, hero.TileY, hero.TileZ, hero.IsOnGround, hero.FloorHeight, hero.CombinedVramFlagsAND, hero.CombinedVramFlagsOR));
            Assert.True(controller.IsGrounded);
            Assert.Equal(Vector3.UnitZ, controller.GroundNormal);
            Assert.Null(hero.PlatformEntity);
            Assert.Null(controller.GroundCollider);
        }

        void AssertUnchangedState()
        {
            Assert.Equal(globals, state.GameFlags);
            Assert.Equal(locals, state.TemporaryFlags);
            Assert.Equal(inventory, state.NumberOfItems);
            Assert.Equal(mapTable, state.MapIdToInternalMapIndexTable);
            Assert.Equal(portalFlags, host.Portals.Select(p => p.Flags));
            Assert.Equal(0, writes);
            Assert.Equal(audio, AudioState());
        }

        (int Record, (double X0, double Y0, double Z0, double X1, double Y1, double Z1) Box)[] CollidableVolumes() =>
            host.Collidables.Where(actor => actor != hero).Select(actor => (actor.EntityRefId, Bounds(actor))).ToArray();

        (int, bool, bool, bool) AudioState() =>
            (BgmPlayer.Instance.CurrentMapSoundIndex, BgmPlayer.Instance.IsCurrentVoiceAlive,
                BgmPlayer.Instance.ResetSoundFlag, arc.Proxy.BgmFadeDirector.IsArmed);

        (int Record, int Generation, int X, int Y, int Z, int Animation)[] EffectStates() =>
            effects.ActiveSlots.Select(effect => (effect.RecordIndex, effect.Generation, effect.X, effect.Y, effect.Z,
                effect.CurrentAnimation)).ToArray();

        void Report(string stage, int first)
        {
            var motion = controller.LastContact;
            output.WriteLine($"{stage} {arc.Frame}: {Position(hero)}; facing {hero.CurrentDirection:X}/{hero.TargetDirection:X}; "
                + $"animation {hero.CurrentAnimationId:X}/{hero.TargetAnimationId:X}; control 0x{state.PlayerControlFlags:X}; "
                + $"AND/OR 0x{hero.CombinedVramFlagsAND:X}/0x{hero.CombinedVramFlagsOR:X}; "
                + $"H2 {motion.RequestedH2Amount}/{motion.ActualH2Amount}; pending={warp.HasPendingArrival}; fade settled={ScreenFadeDirector.Instance.IsSettled}.");
            output.WriteLine($"Collidables: {string.Join("; ", CollidableVolumes())}; inventory: "
                + string.Join(", ", Enumerable.Range(0, inventory.Length).Where(slot => state.NumberOfItems[slot] != 0)
                    .Select(slot => $"{slot}={state.NumberOfItems[slot]}")));
            output.WriteLine($"Effects: {string.Join("; ", EffectStates().Select(effect =>
                $"{effect.Record}#{effect.Generation}:({effect.X / (double)one},{effect.Y / (double)one},{effect.Z / (double)one}) anim {effect.Animation}"))}.");
            foreach (var group in arc.Trace.Skip(first).GroupBy(entry => (entry.Slot, entry.ProgramStart)))
                output.WriteLine($"Slot {group.Key.Slot} @{group.Key.ProgramStart}: "
                    + string.Join("; ", group.Select(entry => $"{entry.Opcode:X2}@{entry.Pc}:{entry.Kind}")));
        }
    }

    private static (double X, double Y, double Z) Position(EntityScriptProxy entity) =>
        (entity.PosX / 65536d, entity.PosY / 65536d, entity.PosZ / 65536d);

    private static (double X0, double Y0, double Z0, double X1, double Y1, double Z1) Bounds(EntityScriptProxy entity)
    {
        const double one = 65536d;
        int x = entity.PosX + entity.ModX, y = entity.PosY + entity.ModY, z = entity.PosZ + entity.ModZ;
        return (x / one, y / one, z / one, (x + entity.Width + 1) / one, (y + entity.Height + 1) / one, (z + entity.Depth + 1) / one);
    }
}
