#nullable enable
using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using Alundra.Audio;
using Alundra.Cells;
using Alundra.Dialogues;
using Alundra.Entities;
using Alundra.Events;
using Alundra.Hero;
using Alundra.Items;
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
public sealed class Inoa248PortalQualificationTests(ITestOutputHelper output)
{
    [Fact]
    public void Map248NorthPortalStopsAtTheFirstWarpOrObstacleFromTheExportedCenter() => MeasureNorthDeparture(output);

    internal sealed record NorthDeparture(ArcArrival Arrival, string WorldPath, uint[] GameFlags, short[] Inventory, ushort[] MapTable,
        bool NewGameInventoryInitialized, int? GloveCapacity, int? GloveDropField3, bool LocalGate8065);

    internal static NorthDeparture MeasureNorthDeparture(ITestOutputHelper output)
    {
        const int one = 1 << 16, column = 30, row = 26, upBudget = 8;
        const int gloveId = 59, capacityColumn = 3;
        const int A = ScriptHelper.ProgramALoad, B = ScriptHelper.ProgramBMap, C = ScriptHelper.ProgramCTick;
        const uint floorBit = 0x8000, mask = 0x10041, north = 0x10;
        const string source = @"Maps\Inoa\Inoa-248\Inoa-248.world";
        const string destination = @"Maps\Inoa\Inoa (inner)-249\Inoa (inner)-249.world";
        var export = DialogueTestAssets.FindExportRoot();
        var index = new WorldIndexTable(export);
        Assert.Equal(source, index.Resolve(248));
        Assert.Equal(destination, index.Resolve(249));
        Assert.True(File.Exists(Path.Combine(export, source)));
        Assert.True(File.Exists(Path.Combine(export, destination)));
        var (document, _) = DialogueTestAssets.LoadExportedMap(export, 248);
        Assert.Equal(248, document.MapIndex);
        Assert.Equal(new[] { 0, 52, 176, 304, 336, 372, 396, 428, 488, 588, 700, 800 }, document.EventCodesBTable);
        Assert.Equal(new[] { 0x36, 0x65, 0x80 }, document.Codes[428..431]);

        const int height = 10, x = column * 24 + 12, y = row * 16 + 8, z = height * 16, rim = row * 16;
        using var arc = new ArcRun(new ArcSpec("Inoa248-NorthPortal", "Inoa", "Inoa-248", [],
            column, row, height, upBudget + 1, RealController: true, Prefabs: true),
            beforeInitialize: world =>
                world.Game!.AssetContentManager.RegisterAssetLoader(typeof(TileSetData), new AssetLoader<TileSetData>()),
            exportRoot: export);
        var host = (IScriptHost)arc.Proxy;
        var hero = arc.Hero;
        var state = ArcRun.State;
        var warp = WarpDirector.Instance;
        var controller = Assert.IsType<CharacterControllerComponent>(hero.Controller);
        var field = Assert.IsType<CellsCollisionField>(arc.RealWorld?.CollisionField);
        var probe = Assert.IsType<MovementObstacleProbe>(arc.RealWorld?.MovementObstacleProbe);
        var effects = Assert.IsType<EffectStage>(arc.Proxy.EffectStage).Reservoir;
        var dialogue = DialogueDirector.Instance;
        var cells = Assert.IsType<CellStore>(arc.Proxy.CellMutator);
        int writes = 0;
        cells.CellsMutated += indices => writes += indices.Count();
        Assert.True(warp.IsGameManagerAttached);
        Assert.Null(host.SoundPlayer);

        var portal = Assert.Single(host.Portals, p => p.X1 <= column && p.X2 >= column && p.Y1 <= row && p.Y2 >= row);
        Assert.Equal((0, column, row, column, row), (portal.Index, portal.X1, portal.Y1, portal.X2, portal.Y2));
        Assert.Equal((249, 5, 18, 0, 0x5001), (portal.DestMapId, portal.DestTileX, portal.DestTileY, portal.ZLevel, portal.Flags));
        Assert.Equal((1u, 1, 0x1000u, north, north), (portal.RequiredFacingDirection, portal.ArrivalDirectionIndex, PadState.Up,
            AnimationTables.DirectionByButtons[(int)(PadState.Up >> 12)], AnimationTables.CardinalDirectionTable[portal.ArrivalDirectionIndex]));
        var globals = state.GameFlags.ToArray();
        var locals = state.TemporaryFlags.ToArray();
        var inventory = state.NumberOfItems.ToArray();
        var table = state.MapIdToInternalMapIndexTable.ToArray();
        var portalFlags = host.Portals.Select(p => p.Flags).ToArray();
        var audio = AudioState();
        Assert.All(globals, flag => Assert.Equal(0u, flag));
        Assert.All(locals, flag => Assert.Equal(0u, flag));
        AssertResolution();
        Assert.Equal(((double)x, (double)y, (double)z), Position(hero));
        Assert.True(field.TryReadBinaryCell(column, row, out int centreHeight, out int centreWalk));
        Assert.Equal((height, 0), (centreHeight, centreWalk));
        Assert.True(field.TryReadBinaryCell(column, row - 1, out int rimHeight, out int rimWalk));
        Assert.Equal((16, 0), (rimHeight, rimWalk));
        Assert.Empty(effects.ActiveSlots);
        AssertReady();
        Report("Adoption", 0);

        arc.OneFrame(0.02f);
        Report("Neutral anchor", 0);
        AssertReady();
        Assert.False(ScreenFadeDirector.Instance.IsSettled);
        AssertResolution();
        AssertUnchangedFlags();
        Assert.Equal(0u, state.GetFlag(0x8065));
        Assert.Equal(((double)x, (double)y, (double)z), Position(hero));
        Assert.Equal((0u, 0u, 0u, 0u, 0), (hero.CurrentDirection, hero.TargetDirection, hero.CurrentAnimationId,
            hero.TargetAnimationId, hero.AnimationDirection));
        AssertSupport();
        Assert.Equal((floorBit, floorBit), (hero.CombinedVramFlagsAND, hero.CombinedVramFlagsOR));
        Assert.Equal(new[] { 0 }.Concat(Enumerable.Range(3, 14)),
            arc.Entities.Where(actor => actor != hero).Select(actor => actor.EntityRefId));
        Assert.All(arc.Entities.Where(actor => actor != hero), actor => Assert.Equal(EntityStatus.Normal, actor.Status));
        var anchorActors = arc.Entities.ToArray();
        var anchorVolumes = CollidableVolumes();
        Assert.Equal(new[] { (0, (626d, 865d, 16d, 646d, 879d, 48d)) }, anchorVolumes);
        Assert.Equal(document.EventCodesBTable.Skip(1), arc.Trace.Where(step => step.Slot == B).Select(step => step.ProgramStart).Distinct());
        var anchorEffects = EffectStates();
        Assert.Equal(new[] { 0, 1, 2, 3, 4, 6, 5, 5, 5, 5 }, anchorEffects.Select(effect => effect.Record));
        Assert.Equal(new[]
        {
            (732 * one, 424 * one, 160 * one + 1), (1116 * one, 344 * one, 160 * one + 1),
            (300 * one, 536 * one, 160 * one + 1), (636 * one, 872 * one, 16 * one + 1),
        }, anchorEffects.Where(effect => effect.Record == 5).Select(effect => (effect.X, effect.Y, effect.Z)));

        var body = Bounds(hero);
        double stopY = rim - (body.Y0 - y);
        Assert.Equal((722d, 417d, 160d, 743d, 432d, 192d), body);
        Assert.Equal(423d, stopY);
        float minRim = float.PositiveInfinity, maxRim = float.NegativeInfinity;
        for (int px = (int)body.X0; px < body.X1; px++)
        {
            for (int py = rim; py < body.Y1; py++)
            {
                var point = new Vector3(px, py, z + controller.Settings.StepHeight);
                Assert.True(field.TrySampleGround(point, float.MaxValue, mask, out var sample));
                Assert.Equal(((float)z, Vector3.UnitZ, true, 0, 0x80),
                    (sample.GroundHeight, sample.Normal, sample.IsWalkable, field.SampleRawWalkability(point), field.SampleGroundProperty(point)));
            }
            Assert.True(field.TrySampleGround(new Vector3(px, rim - 1, z), float.MaxValue, mask, out var upper));
            Assert.True(upper.GroundHeight > z + controller.Settings.StepHeight);
            minRim = Math.Min(minRim, upper.GroundHeight);
            maxRim = Math.Max(maxRim, upper.GroundHeight);
        }
        Assert.Equal((242f, 256f), (minRim, maxRim));
        output.WriteLine($"Portal support Z={z}; north rim Y={rim}, Z={minRim}..{maxRim}; first possible terrain stop Y={stopY}.");

        var walk = Assert.IsAssignableFrom<IReadOnlyDictionary<int, AnimSetEntry>>(hero.AnimSetsByAnim)[1];
        int speed = AnimationTables.OffsetYList[north] * walk.Speed;
        int ramp = speed >> (walk.Acceleration & 0xF);
        Assert.Equal((0, 0, 0, -53248, -106496), (AnimationTables.OffsetXList[north], hero.ForceX, hero.ForceY, ramp, speed));
        int up = 0, firstInstruction = arc.Trace.Count;
        arc.HoldDirections(PadState.Up);
        while (up < upBudget)
        {
            AssertReady();
            AssertResolution();
            var before = Position(hero);
            var footprint = Bounds(hero);
            double step = (up == 0 ? ramp : speed) / (double)one;
            double sweepY = footprint.Y0 + step;
            Assert.DoesNotContain(host.Collidables.Where(actor => actor != hero), actor =>
            {
                var other = Bounds(actor);
                return other.X0 < footprint.X1 && other.X1 > footprint.X0 && other.Y0 < footprint.Y1 && other.Y1 > sweepY
                    && other.Z0 < footprint.Z1 && other.Z1 > footprint.Z0;
            });
            Assert.False(probe.TryFindObstacle(arc.HeroEntity, new Vector3(x, (float)Math.Max(before.Y + step, stopY), z), out _));
            arc.OneFrame(0.02f);
            Report($"Up {++up}", firstInstruction);
            firstInstruction = arc.Trace.Count;
            var motion = controller.LastContact;
            Assert.Equal((PadState.Up, up == 1 ? PadState.Up : 0u, 0u),
                (state.TickPad.ButtonsHold, state.TickPad.ButtonsJustPressed, state.TickPad.ButtonsReleased));
            Assert.Equal((north, north, 1u, 1u, 1), (hero.CurrentDirection, hero.TargetDirection, hero.CurrentAnimationId,
                hero.TargetAnimationId, hero.AnimationDirection));
            Assert.Equal((0d, 0d, step), (motion.RequestedH1Amount, motion.ActualH1Amount, motion.RequestedH2Amount));
            AssertUnchangedFlags();
            Assert.Equal(anchorActors, arc.Entities);
            Assert.Equal(anchorVolumes, CollidableVolumes());
            Assert.Equal(anchorEffects, EffectStates());
            Assert.Equal(audio, AudioState());
            if (warp.HasPendingArrival || warp.IsTransitionInProgress || state.PlayerControlFlags != 0
                || state.IsWarpDisabled || dialogue.IsOpen || state.InteractLatchEntity is not null || hero.XCollisionEntity is not null
                || motion.H1Obstacle is not null || motion.H2Obstacle is not null
                || motion.H1Curtailed || motion.H2Curtailed || hero.TileX != column || hero.TileY != row)
                break;
            Assert.Equal((x, before.Y + step, z), Position(hero));
            AssertSupport();
            Assert.Equal((floorBit, floorBit), (hero.CombinedVramFlagsAND, hero.CombinedVramFlagsOR));
        }
        arc.ReleaseDirections();

        Assert.True(warp.HasPendingArrival, $"No request at first stop after {up} ticks Up.");
        Assert.True(warp.IsTransitionInProgress);
        Assert.False(ScreenFadeDirector.Instance.IsSettled);
        var arrival = warp.ArrivalRecordForTests;
        var worldPath = Assert.IsType<string>(warp.PendingWorldPathForTests);
        Assert.Equal((249u, 132 * one, 296 * one, 0, 0x36u, north, 0), arrival);
        Assert.Equal(destination, worldPath);
        Assert.Single(arc.Log!.Infos, line => line.StartsWith("WarpDirector: departure through portal 0 to map 249,", StringComparison.Ordinal));
        Assert.Equal((2, 3, (x, stopY, (double)z)), (up, arc.Frame, Position(hero)));
        var last = controller.LastContact;
        Assert.Equal((0f, 0f, -1.625f, -0.1875f, false, true), (last.RequestedH1Amount, last.ActualH1Amount,
            last.RequestedH2Amount, last.ActualH2Amount, last.H1Curtailed, last.H2Curtailed));
        Assert.Null(last.H1Obstacle);
        Assert.Null(last.H2Obstacle);
        AssertSupport();
        Assert.Equal((floorBit, floorBit), (hero.CombinedVramFlagsAND, hero.CombinedVramFlagsOR));
        Assert.Equal(0u, state.PlayerControlFlags);
        Assert.False(state.IsWarpDisabled);
        Assert.False(dialogue.IsOpen);
        Assert.Null(state.InteractLatchEntity);
        Assert.Null(hero.XCollisionEntity);
        Assert.Equal(0, writes);
        Assert.Empty(arc.SkippedOrExceeded);
        Assert.Equal(new[] { A, B, C }, arc.Trace.Select(step => step.Slot).Distinct().Order());
        Assert.Equal(new[] { 488, 491, 588, 591 }, arc.Trace.Where(step => step.Kind == EventTraceKind.Degraded).Select(step => step.Pc));
        Assert.Equal(Enumerable.Range(0, 4).Select(i => (0, B, 800, 800 + i * 8, EventTraceKind.Implemented)),
            arc.Trace.Where(step => step.Opcode == 0xA2).Select(step => (step.Frame, step.Slot, step.ProgramStart, step.Pc, step.Kind)));
        Assert.Equal(new[] { (0, 0x36), (1, 0x36), (2, 0x36) },
            arc.Trace.Where(step => step is { Slot: B, ProgramStart: 428 })
                .Select(step => (step.Frame, step.Opcode)));
        Assert.DoesNotContain(arc.Trace, step => step.Opcode is 0x10 or 0x30 or 0x38 or 0x52 or 0x53 or 0x9B or 0x9C);
        return new NorthDeparture(new ArcArrival(arrival.PosX, arrival.PosY, arrival.PosZ, arrival.AnimationId, arrival.DirectionId),
            worldPath, state.GameFlags.ToArray(), state.NumberOfItems.ToArray(), state.MapIdToInternalMapIndexTable.ToArray(),
            state.NewGameInventoryInitialized, host.ItemTables?.ItemsProperties[gloveId * ItemTables.ItemColumnCount + capacityColumn],
            host.ItemTables?.DropField3[gloveId], (state.GetFlag(0x8065) & (1u << 5)) != 0);

        void AssertResolution()
        {
            Assert.Equal((0, 248, 249, mask, 3f),
                (PlayerManager.BootsLevelOf(state), (int)state.MapIdToInternalMapIndexTable[248],
                    (int)state.MapIdToInternalMapIndexTable[portal.DestMapId], controller.Settings.WalkabilityMask, controller.Settings.StepHeight));
        }

        void AssertReady()
        {
            Assert.Equal((false, false, false, 0u, false), (warp.HasPendingArrival, warp.IsTransitionInProgress,
                state.IsWarpDisabled, state.PlayerControlFlags, dialogue.IsOpen));
            Assert.Null(warp.PendingWorldPathForTests);
            Assert.Null(state.InteractLatchEntity);
            Assert.Null(hero.XCollisionEntity);
        }

        void AssertSupport()
        {
            Assert.Equal((column, row, height, 1, z * one), (hero.TileX, hero.TileY, hero.TileZ, hero.IsOnGround, hero.FloorHeight));
            Assert.True(controller.IsGrounded);
            Assert.Null(hero.PlatformEntity);
            Assert.Null(controller.GroundCollider);
            Assert.Equal(Vector3.UnitZ, controller.GroundNormal);
        }

        void AssertUnchangedFlags()
        {
            Assert.Equal(globals, state.GameFlags);
            Assert.Equal(locals, state.TemporaryFlags);
            Assert.Equal(inventory, state.NumberOfItems);
            Assert.Equal(table, state.MapIdToInternalMapIndexTable);
            Assert.Equal(portalFlags, host.Portals.Select(p => p.Flags));
        }

        (int Record, (double X0, double Y0, double Z0, double X1, double Y1, double Z1) Box)[] CollidableVolumes() =>
            host.Collidables.Where(actor => actor != hero).Select(actor => (actor.EntityRefId, Bounds(actor))).ToArray();

        (int, bool, bool, bool) AudioState() =>
            (BgmPlayer.Instance.CurrentMapSoundIndex, BgmPlayer.Instance.IsCurrentVoiceAlive,
                BgmPlayer.Instance.ResetSoundFlag, arc.Proxy.BgmFadeDirector.IsArmed);

        (int Record, int Generation, int X, int Y, int Z, int Animation)[] EffectStates() =>
            effects.ActiveSlots.Select(effect => (effect.RecordIndex, effect.Generation, effect.X, effect.Y, effect.Z,
                effect.CurrentAnimation)).ToArray();

        void Report(string name, int traceStart)
        {
            var motion = controller.LastContact;
            output.WriteLine($"{name} {arc.Frame}: {Position(hero)}; direction {hero.CurrentDirection:X}/{hero.TargetDirection:X}/{hero.AnimationDirection}; "
                + $"animation {hero.CurrentAnimationId:X}/{hero.TargetAnimationId:X}; control 0x{state.PlayerControlFlags:X}; "
                + $"AND/OR 0x{hero.CombinedVramFlagsAND:X}/0x{hero.CombinedVramFlagsOR:X}; "
                + $"H2 requested/actual {motion.RequestedH2Amount}/{motion.ActualH2Amount}; pending={warp.HasPendingArrival}, "
                + $"fade settled={ScreenFadeDirector.Instance.IsSettled}, "
                + $"BGM {BgmPlayer.Instance.CurrentMapSoundIndex}/{BgmPlayer.Instance.IsCurrentVoiceAlive}/{BgmPlayer.Instance.ResetSoundFlag}.");
            output.WriteLine($"Actors: {string.Join("; ", arc.Entities.Select(actor => $"{actor.EntityRefId}:{actor.Status}"))}. "
                + $"Collidables: {string.Join("; ", host.Collidables.Where(actor => actor != hero).Select(actor => $"{actor.EntityRefId}:{Bounds(actor)}"))}.");
            output.WriteLine($"Effects: {string.Join("; ", EffectStates().Select(effect =>
                $"{effect.Record}#{effect.Generation}:({effect.X / (double)one},{effect.Y / (double)one},{effect.Z / (double)one}) anim {effect.Animation}"))}.");
            foreach (var group in arc.Trace.Skip(traceStart).GroupBy(entry => (entry.Slot, entry.ProgramStart)))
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
