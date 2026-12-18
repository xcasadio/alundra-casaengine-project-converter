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
public sealed class Inoa249NorthArrivalQualificationTests(ITestOutputHelper output)
{
    private enum ArrivalStop { FirstNeutral, SecondNeutral, NorthLeg, EastLeg }

    [Fact]
    public void Map249ReconstructedNorthArrivalStopsAfterOneNeutralTick() => MeasureArrival(ArrivalStop.FirstNeutral);

    [Fact]
    public void Map249ReconstructedNorthArrivalLoopsOnSecondNeutralTick() => MeasureArrival(ArrivalStop.SecondNeutral);

    [Fact]
    public void Map249ReconstructedNorthArrivalStopsAtFirstNorthLegBoundary() => MeasureArrival(ArrivalStop.NorthLeg);

    [Fact]
    public void Map249ReconstructedNorthArrivalStopsEastOnCompetingWaitExit() => MeasureArrival(ArrivalStop.EastLeg);

    private void MeasureArrival(ArrivalStop stop)
    {
        const int one = 1 << 16, column = 5, row = 18, height = 1, z = height * 16;
        const uint north = 0x10, mask = 0x10041, portalFloor = 0x8000;
        const uint g01e0 = 0x01E0, g01e1 = 0x01E1, g01e5 = 0x01E5;
        const int A = ScriptHelper.ProgramALoad, B = ScriptHelper.ProgramBMap, C = ScriptHelper.ProgramCTick;
        var departure = Inoa248PortalQualificationTests.MeasureNorthDeparture(output);
        var export = DialogueTestAssets.FindExportRoot();
        Assert.Equal(new WorldIndexTable(export).Resolve(249), departure.WorldPath);
        var (document, _) = DialogueTestAssets.LoadExportedMap(export, 249);
        Assert.Equal(249, document.MapIndex);
        Assert.Equal(new[] { 0, 40, 140, 380, 388, 428 }, document.EventCodesBTable);
        Assert.Equal(new[] { 0, 32 }, document.EventCodesATable);
        Assert.Equal(new[] { 0, 452 }, document.EventCodesCTable);
        Assert.Equal(new[] { 0x30, 0xE5, 1, 0xEF, 0, 0x31, 0xE0, 1, 0x20, 0 }, document.Codes[140..150]);
        Assert.Equal(new[] { 0x31, 0xE1, 1, 0xDD, 0 }, document.Codes[158..163]);
        Assert.Equal(new[] { 0x2D, 5, 0x64, 0, 0x6C, 0, 0x88, 0, 0x10, 0, 0x00 }, document.Codes[177..188]);
        Assert.Equal(new[] { 0x05, 0xE0, 1, 0x10 }, document.Codes[198..202]);
        Assert.Equal(new[] { 0xFF, 0x30, 0xE0, 1, 7, 0, 0xA6, 0, 0xFF, 0x00 }, document.Codes[379..389]);
        Assert.Equal(new[] { 0x30, 0xE0, 1, 0x1E, 0 }, document.Codes[397..402]);
        Assert.Equal(new[] { 0x02, 0x17, 0 }, document.Codes[428..431]);
        Assert.Equal(0xFF, document.Codes[451]);

        using var arc = new ArcRun(new ArcSpec("Inoa249-NorthArrival", "Inoa", "Inoa (inner)-249", [],
            0, 0, 0, 1, RealController: true, Prefabs: true, Arrival: departure.Arrival),
            beforeInitialize: world =>
                world.Game!.AssetContentManager.RegisterAssetLoader(typeof(TileSetData), new AssetLoader<TileSetData>()),
            exportRoot: export);
        var state = ArcRun.State;
        var hero = arc.Hero;
        var host = (IScriptHost)arc.Proxy;
        var world = Assert.IsType<CasaEngine.Framework.Scene.World.World>(arc.RealWorld);
        var tileMap = world.Entities.Select(entity => entity.RootComponent).OfType<TileMapComponent>().Single();
        var data = Assert.IsType<TileMapData>(tileMap.TileMapData);
        Assert.Equal("map_249.json", data.CustomProperties["SourceFileName"]);
        Assert.Equal("249", data.CustomProperties["MapIndex"]);
        Assert.Equal(new[]
        {
            (0, 24, 7, 43, 30, 129), (1, 0, 6, 19, 29, 130), (2, 0, 0, 51, 59, 131),
            (3, 0, 6, 43, 30, 132), (4, 0, 0, 51, 59, 133),
        }, data.ObjectLayers.Single(layer => layer.Name == "MapEvents").Objects.Select(entry =>
        {
            int Read(string key) => int.Parse(entry.CustomProperties[key], CultureInfo.InvariantCulture);
            return (Read("Index"), Read("X1"), Read("Y1"), Read("X2"), Read("Y2"), Read("EventCodesBIndex"));
        }));
        var controller = Assert.IsType<CharacterControllerComponent>(hero.Controller);
        var field = Assert.IsType<CellsCollisionField>(arc.RealWorld?.CollisionField);
        var probe = Assert.IsType<MovementObstacleProbe>(arc.RealWorld?.MovementObstacleProbe);
        var effects = Assert.IsType<EffectStage>(arc.Proxy.EffectStage).Reservoir;
        var dialogue = DialogueDirector.Instance;
        var warp = WarpDirector.Instance;
        int serial = dialogue.OpenSerial, writes = 0;
        Assert.IsType<CellStore>(arc.Proxy.CellMutator).CellsMutated += indices => writes += indices.Count();
        var locals = state.TemporaryFlags.ToArray();
        var inventory = state.NumberOfItems.ToArray();
        var portalFlags = host.Portals.Select(portal => portal.Flags).ToArray();
        var audio = AudioState();

        Assert.Equal(departure.GameFlags, state.GameFlags);
        Assert.Equal(new[] { 3, 35, 51 }, Enumerable.Range(0, departure.Inventory.Length).Where(slot => departure.Inventory[slot] != 0));
        Assert.False(state.NewGameInventoryInitialized);
        Assert.All(inventory, count => Assert.Equal(0, count));
        output.WriteLine("Nonzero source inventory slots 3, 35, 51 are not carried by the separate arrival arc.");
        Assert.Equal(departure.MapTable, state.MapIdToInternalMapIndexTable);
        Assert.Equal((false, false, false), ScenarioFlags());
        Assert.All(locals, word => Assert.Equal(0u, word));
        Assert.Equal((0, mask, 3f), (PlayerManager.BootsLevelOf(state), controller.Settings.WalkabilityMask, controller.Settings.StepHeight));
        Assert.Equal((column, row), arc.HeroTileAtLoad);
        var portal = Assert.Single(host.Portals, entry => entry.X1 <= column && entry.X2 >= column
            && entry.Y1 <= row && entry.Y2 >= row);
        Assert.Equal((0, column, row, column, row, 248, 30, 26, 0, 1),
            (portal.Index, portal.X1, portal.Y1, portal.X2, portal.Y2, portal.DestMapId, portal.DestTileX,
                portal.DestTileY, portal.ZLevel, portal.Flags));
        Assert.True(field.TryReadBinaryCell(column, row, out int centreHeight, out int walkability));
        Assert.Equal((height, 0), (centreHeight, walkability));
        Assert.Equal((0, 0x36u, north), (departure.Arrival.PosZ, departure.Arrival.AnimationId, departure.Arrival.DirectionId));
        Assert.Equal((0u, ~0x36u, north, ~north), (hero.TargetAnimationId, hero.CurrentAnimationId, hero.TargetDirection, hero.CurrentDirection));
        Assert.Empty(arc.Trace);
        Assert.Empty(effects.ActiveSlots);
        Assert.False(controller.IsGrounded);
        AssertNoTransitionOrDialogue();
        AssertSupportVolume();
        var bootActors = Actors().ToArray();
        Assert.Equal(new[] { 0, 4, 6, 7, 8 }, bootActors.Select(actor => actor.EntityRefId));
        Assert.All(bootActors, actor => Assert.Equal(EntityStatus.Loaded, actor.Status));
        Assert.Equal((204d, 136d, 16d), Position(bootActors[0]));
        var unchanged = bootActors.Skip(1).Select(actor => (Bounds(actor), actor.Flags)).ToArray();
        Report("Adoption");

        var branches = new List<(int Pc, int Advance, (bool, bool, bool) Flags)>();
        var firstBreak = -1;
        arc.Runner.TraceSink += entry =>
        {
            if (entry.ProgramSlot != B || arc.Frame != 0)
                return;
            if (entry.CodeIndex is 140 or 145 or 158 or 380 or 397)
                branches.Add((entry.CodeIndex, entry.Size, ScenarioFlags()));
            if (entry.CodeIndex == 187 && entry.Kind == EventTraceKind.Break)
            {
                firstBreak = entry.State.CodeIndex;
                var actor = Assert.IsType<EntityScriptProxy>(arc.EntityByRecord(5));
                Assert.Equal(EntityStatus.Loaded, actor.Status);
                Assert.Equal((108d, 136d, 16d), Position(bootActors[0]));
                Assert.Equal(0u, state.PlayerControlFlags);
            }
        };
        arc.OneFrame(0.02f);
        Report("First neutral");
        foreach (var step in arc.Trace)
            output.WriteLine($"Trace {step.Frame}/{step.Slot}:{step.ProgramStart} {step.Opcode:X2}@{step.Pc}:{step.Kind}");
        Assert.Equal(1, arc.Frame);
        AssertNeutralState();
        Assert.Equal(new[] { (140, 5, (false, false, false)), (145, 32, (false, false, false)), (380, 5, (false, false, false)) },
            branches);
        Assert.Equal(188, firstBreak);
        (int Slot, int Root, int Pc, int Opcode, EventTraceKind Kind)[] expected =
        [
            (B, 140, 140, 0x30, EventTraceKind.Implemented),
            (B, 140, 145, 0x31, EventTraceKind.Implemented),
            (B, 140, 177, 0x2D, EventTraceKind.Implemented),
            (B, 140, 179, 0x64, EventTraceKind.Implemented),
            (B, 140, 187, 0x00, EventTraceKind.Break),
            (B, 380, 380, 0x30, EventTraceKind.Implemented),
            (B, 380, 385, 0xA6, EventTraceKind.Implemented),
            (B, 380, 387, 0xFF, EventTraceKind.End),
            (B, 388, 388, 0x00, EventTraceKind.Break),
            (B, 428, 428, 0x02, EventTraceKind.Implemented),
            (B, 428, 451, 0xFF, EventTraceKind.End),
            (A, 32, 32, 0x63, EventTraceKind.Implemented),
            (A, 32, 36, 0xFF, EventTraceKind.End),
        ];
        Assert.Equal(expected.Select(step => new ArcInstruction(0, step.Slot, step.Root, step.Pc, step.Opcode, step.Kind)), arc.Trace);
        Assert.Empty(arc.SkippedOrExceeded);
        var born = Assert.IsType<EntityScriptProxy>(arc.EntityByRecord(5));
        Assert.Equal(bootActors.Append(born), Actors());
        Assert.Equal(Actors(), host.Collidables.Where(actor => actor != hero));
        Assert.All(Actors(), actor => Assert.Equal(EntityStatus.Normal, actor.Status));
        Assert.Equal((108d, 136d, 16d), Position(bootActors[0]));
        Assert.Equal((98d, 129d, 16d, 118d, 143d, 48d), Bounds(bootActors[0]));
        Assert.Equal(unchanged, bootActors.Skip(1).Select(actor => (Bounds(actor), actor.Flags)));
        Assert.Equal((129, 129, 0x230080u, 0), (born.ProgramIndexes[A], born.ProgramIndexes[C], born.Flags, born.EventProgramState.CodeIndex));
        Assert.Equal((108d, 152d, 32d), Position(born));
        Assert.Equal((96d, 144d, 32d, 120d, 160d, 48d), Bounds(born));

        if (stop != ArrivalStop.FirstNeutral)
        {
            // 3B tests the hero's inclusive tile box; 04 branches relative to its own PC when Result is false.
            Assert.Equal(new[] { 0x3B, 10, 13, 21, 22, 1, 3, 0x04, 0xF8, 0xFF }, document.Codes[188..198]);
            Assert.Equal(new[] { 0x3B, 39, 40, 8, 10, 2, 3, 0x4A, 0x30, 0xE0, 1, 0x1E, 0,
                0xBD, 0x1E, 0, 0xBF, 0x1E, 0, 0x3C, 0x3C, 0x37, 0x4B }, document.Codes[389..412]);
            Assert.Equal(new[] { 0x89, 0, 0x80, 0, 0, 16, 0, 20, 0, 0x00, 0x49, 0xFF }, document.Codes[452..464]);
            Assert.All(new[] { 0x1A, 0x1B, 0x1C }, id => Assert.Equal(0, departure.Inventory[id * 2 + 1]));

            var before = Actors().Select(actor => (actor, Bounds(actor), actor.Status, actor.Flags)).ToArray();
            var steps = new List<(int Pc, int Advance, int Result)>();
            var breakPcs = new List<int>();
            (int Pc, int WaitPc, int Counter) wait = default;
            int waitAdvance = 0;
            (int Pc, int WaitPc, int Counter, int Advance) nextWait = default;
            arc.Runner.TraceSink += entry =>
            {
                if (entry.CodeIndex is 188 or 195 or 389 or 396 or 397)
                    steps.Add((entry.CodeIndex, entry.Size, entry.State.Result));
                if (entry.Kind == EventTraceKind.Break)
                    breakPcs.Add(entry.State.CodeIndex);
                if (entry.CodeIndex == 410)
                {
                    wait = (entry.State.CodeIndex, entry.State.Parameters[1], entry.State.Parameters[2]);
                    waitAdvance = entry.Size;
                }
                if (entry.CodeIndex == 420)
                    nextWait = (entry.State.CodeIndex, entry.State.Parameters[1], entry.State.Parameters[2], entry.Size);
            };
            arc.OneFrame(0.02f);
            Assert.Equal(2, arc.Frame);
            Report("Second neutral");
            var secondTrace = arc.Trace.Skip(expected.Length).ToArray();
            foreach (var step in secondTrace)
                output.WriteLine($"Trace {step.Frame}/{step.Slot}:{step.ProgramStart} {step.Opcode:X2}@{step.Pc}:{step.Kind}");
            (int Slot, int Root, int Pc, int Opcode, EventTraceKind Kind)[] secondExpected =
            [
                (B, 140, 188, 0x3B, EventTraceKind.Implemented),
                (B, 140, 195, 0x04, EventTraceKind.Implemented),
                (B, 140, 187, 0x00, EventTraceKind.Break),
                (B, 380, 387, 0xFF, EventTraceKind.End),
                (B, 388, 389, 0x3B, EventTraceKind.Implemented),
                (B, 388, 396, 0x4A, EventTraceKind.Implemented),
                (B, 388, 397, 0x30, EventTraceKind.Implemented),
                (B, 388, 402, 0xBD, EventTraceKind.Degraded),
                (B, 388, 405, 0xBF, EventTraceKind.Degraded),
                (B, 388, 410, 0x37, EventTraceKind.Implemented),
                (B, 428, 451, 0xFF, EventTraceKind.End),
                (C, 452, 452, 0x89, EventTraceKind.Implemented),
                (C, 452, 461, 0x00, EventTraceKind.Break),
            ];
            Assert.Equal(secondExpected.Select(step => new ArcInstruction(1, step.Slot, step.Root, step.Pc, step.Opcode, step.Kind)), secondTrace);
            Assert.Equal(new[] { (188, 7, 0), (195, -8, 0), (389, 7, 0), (396, 1, 0), (397, 5, 0) }, steps);
            Assert.Equal(new[] { 188, 462 }, breakPcs);
            Assert.Equal((410, 410, 0), wait);
            AssertNeutralState();
            Assert.Empty(arc.SkippedOrExceeded);
            Assert.Equal(before.Select(entry => entry.actor), Actors());
            Assert.Equal(Actors(), host.Collidables.Where(actor => actor != hero));
            Assert.Equal(before.Where(entry => entry.actor != born),
                Actors().Where(actor => actor != born).Select(actor => (actor, Bounds(actor), actor.Status, actor.Flags)));
            Assert.Equal((108d, 152d, 36d), Position(born));
            Assert.Equal((96d, 144d, 36d, 120d, 160d, 52d), Bounds(born));
            Assert.Equal((EntityStatus.Normal, 0x230080u, 462), (born.Status, born.Flags, born.EventProgramState.CodeIndex));

            var body = Bounds(hero);
            var origin = Position(hero);
            const int turnY = 264;
            if (stop is ArrivalStop.NorthLeg or ArrivalStop.EastLeg)
                MeasureNorthLeg();
            else
                ProbeFullCorridor();

            void ProbeFullCorridor()
            {
                const int turnX = 324, thresholdY = 21 * 16;
                Assert.Equal((13, 21, 1), (turnX / 24, thresholdY / 16, z / 16));
                for (int y = (int)origin.Y; y >= turnY; y--)
                    ProbeCorridor((int)origin.X, y);
                for (int x = (int)origin.X + 1; x <= turnX; x++)
                    ProbeCorridor(x, turnY);
                for (int y = turnY + 1; y <= thresholdY; y++)
                    ProbeCorridor(turnX, y);
                AssertAtOrigin();
            }

            void AssertAtOrigin()
            {
                Assert.Equal(origin, Position(hero));
                Assert.Equal(2, arc.Frame);
            }

            void MeasureNorthLeg()
            {
                const int upBudget = 26;
                int x = (int)origin.X;
                var walk = Assert.IsAssignableFrom<IReadOnlyDictionary<int, AnimSetEntry>>(hero.AnimSetsByAnim)[1];
                int speed = AnimationTables.OffsetYList[north] * walk.Speed;
                int ramp = speed >> (walk.Acceleration & 0xF);
                Assert.Equal((0, 0, 0, -53248, -106496), (AnimationTables.OffsetXList[north], hero.ForceX, hero.ForceY, ramp, speed));
                int minY = turnY - (int)Math.Ceiling(-speed / (double)one);
                double sweptY0 = body.Y0 + minY - origin.Y;
                Assert.DoesNotContain(Actors(), actor =>
                {
                    var box = Bounds(actor);
                    return box.X0 < body.X1 && box.X1 > body.X0 && box.Y0 < body.Y1 && box.Y1 > sweptY0
                        && box.Z0 < body.Z1 && box.Z1 > body.Z0;
                });
                for (int y = (int)origin.Y; y >= minY; y--)
                    ProbeCorridor(x, y);
                Assert.Equal(0u, portal.RequiredFacingDirection);
                Assert.Equal(portal, PortalScanner.FindPortalAtTile(host.Portals, column, row));
                Assert.Null(PortalScanner.FindPortalAtTile(host.Portals, column, row - 1));
                Assert.Null(PortalScanner.FindPortalAtTile(host.Portals, column, row - 2));
                AssertAtOrigin();

                var actors = Actors().Select(actor => (actor, Bounds(actor), actor.Status, actor.Flags)).ToArray();
                var ups = new List<(double Y, uint And, uint Or)>();
                (int Slot, int Root, int Pc, int Opcode, EventTraceKind Kind)[] northExpected =
                [
                    (B, 140, 188, 0x3B, EventTraceKind.Implemented),
                    (B, 140, 195, 0x04, EventTraceKind.Implemented),
                    (B, 140, 187, 0x00, EventTraceKind.Break),
                    (B, 380, 387, 0xFF, EventTraceKind.End),
                    (B, 388, 410, 0x37, EventTraceKind.Implemented),
                    (B, 428, 451, 0xFF, EventTraceKind.End),
                    (C, 452, 462, 0x49, EventTraceKind.Implemented),
                    (C, 452, 452, 0x89, EventTraceKind.Implemented),
                    (C, 452, 461, 0x00, EventTraceKind.Break),
                ];
                string? interruption = null;
                arc.HoldDirections(PadState.Up);
                while (ups.Count < upBudget)
                {
                    var previous = Position(hero);
                    int traceStart = arc.Trace.Count;
                    steps.Clear();
                    breakPcs.Clear();
                    arc.OneFrame(0.02f);
                    var current = Position(hero);
                    var motion = controller.LastContact;
                    ups.Add((current.Y, hero.CombinedVramFlagsAND, hero.CombinedVramFlagsOR));
                    output.WriteLine($"Up {ups.Count}/{arc.Frame}: {current}, H2 {motion.RequestedH2Amount}/{motion.ActualH2Amount}, "
                        + $"force/step/final Y {hero.ForceY}/{hero.ForceStepY}/{hero.FinalForceY}, velocity {controller.Velocity}, "
                        + $"portal AND/OR {hero.CombinedVramFlagsAND:X}/{hero.CombinedVramFlagsOR:X}.");
                    var trace = arc.Trace.Skip(traceStart).ToArray();
                    foreach (var step in trace)
                        output.WriteLine($"Trace {step.Frame}/{step.Slot}:{step.ProgramStart} {step.Opcode:X2}@{step.Pc}:{step.Kind}");
                    bool contact = motion.H1Curtailed || motion.H2Curtailed || motion.SweepHit || motion.H1Obstacle is not null
                        || motion.H2Obstacle is not null || motion.WalkMeshObstacles.Count != 0 || hero.XCollisionEntity is not null;
                    bool lostSupport = !controller.IsGrounded || hero.IsOnGround != 1 || hero.PosZ != z * one || hero.FloorHeight != z * one;
                    interruption = contact ? "contact"
                        : lostSupport ? "support"
                        : warp.HasPendingArrival || warp.IsTransitionInProgress ? "warp"
                        : dialogue.IsOpen || serial != dialogue.OpenSerial || state.InteractLatchEntity is not null ? "dialogue"
                        : state.PlayerControlFlags != 0 || state.IsWarpDisabled ? "lock"
                        : hero.TileX != column ? "left column 5"
                        : null;
                    if (interruption is not null)
                        break;

                    Assert.Equal(northExpected.Select(step => new ArcInstruction(arc.Frame - 1, step.Slot, step.Root, step.Pc, step.Opcode, step.Kind)), trace);
                    Assert.Equal(new[] { (188, 7, 0), (195, -8, 0) }, steps);
                    Assert.Equal(new[] { 188, 462 }, breakPcs);
                    Assert.Equal((410, 410, ups.Count), wait);
                    Assert.Equal((PadState.Up, ups.Count == 1 ? PadState.Up : 0u, 0u),
                        (state.TickPad.ButtonsHold, state.TickPad.ButtonsJustPressed, state.TickPad.ButtonsReleased));
                    int forceY = ups.Count == 1 ? ramp : speed;
                    float delta = forceY / (float)one;
                    Assert.Equal((x, previous.Y + delta, (double)z), current);
                    Assert.Equal((0f, 0f, delta, delta),
                        (motion.RequestedH1Amount, motion.ActualH1Amount, motion.RequestedH2Amount, motion.ActualH2Amount));
                    Assert.Equal((0, forceY, -ramp, 0, forceY, Vector3.Zero),
                        (hero.ForceX, hero.ForceY, hero.ForceStepY, hero.FinalForceX, hero.FinalForceY, controller.Velocity));
                    Assert.Equal((north, north, 1, 1u, 1u), (hero.CurrentDirection, hero.TargetDirection, hero.AnimationDirection,
                        hero.CurrentAnimationId, hero.TargetAnimationId));
                    Assert.Equal(Vector3.UnitZ, controller.GroundNormal);
                    Assert.Null(controller.GroundCollider);
                    Assert.Null(hero.PlatformEntity);
                    AssertMapState();
                    AssertNoTransitionOrDialogue();
                    Assert.Equal(actors, Actors().Select(actor => (actor, Bounds(actor), actor.Status, actor.Flags)));
                    Assert.Equal(Actors(), host.Collidables.Where(actor => actor != hero));
                    if (current.Y <= turnY)
                        break;
                }
                arc.ReleaseDirections();
                Assert.True(interruption is null, $"Stopped on {interruption} at Y{ups[^1].Y}, Up {ups.Count}.");
                Assert.Equal((21, 23, (132d, 262.6875d, 16d)), (ups.Count, arc.Frame, Position(hero)));
                Assert.Equal(264.3125d, ups[^2].Y);
                Assert.All(ups.SkipLast(1), sample => Assert.True(sample.Y > turnY));
                Assert.Equal((295.1875d, portalFloor, portalFloor), ups[0]);
                Assert.Equal((293.5625d, 0u, portalFloor), ups[1]);
                Assert.All(ups.Skip(1).Take(9), sample => Assert.Equal((0u, portalFloor), (sample.And, sample.Or)));
                Assert.Equal((278.9375d, 0u, 0u), ups[10]);
                Assert.All(ups.Skip(10), sample => Assert.Equal((0u, 0u), (sample.And, sample.Or)));
                AssertNoTransitionOrDialogue();
                Assert.Empty(arc.SkippedOrExceeded);

                if (stop == ArrivalStop.EastLeg)
                    MeasureEastLeg(northExpected);
            }

            void MeasureEastLeg((int Slot, int Root, int Pc, int Opcode, EventTraceKind Kind)[] runningTrace)
            {
                const int neutralBudget = 8, eastBudget = 126, eastLimit = 324;
                const uint east = 0x18;
                var start = Position(hero);
                var walk = Assert.IsAssignableFrom<IReadOnlyDictionary<int, AnimSetEntry>>(hero.AnimSetsByAnim)[1];
                int speed = AnimationTables.OffsetXList[east] * walk.Speed;
                int ramp = speed >> (walk.Acceleration & 0xF);
                Assert.Equal((0, 79872, 159744), (AnimationTables.OffsetYList[east], ramp, speed));
                Assert.Equal((-106496, -106496, 0), (hero.ForceY, hero.FinalForceY, hero.ForceX));
                Assert.Equal((410, 410, 21, 0), (wait.Pc, wait.WaitPc, wait.Counter, waitAdvance));
                Assert.Equal(new[] { 0x37, 0x4B, 0xBD, 0x1E, 0, 0xBF, 0x1E, 0, 0x3C, 0x3C, 0x37, 0xB4, 0x02, 0xE7, 0xFF },
                    document.Codes[410..425]);
                Assert.Equal((false, false, false), ScenarioFlags());
                Assert.Equal(0, PlayerManager.BootsLevelOf(state));

                // Include one whole eastward step past the limit and the full possible north drift during the neutral budget.
                double northBound = Math.Floor(start.Y + neutralBudget * hero.FinalForceY / (double)one);
                for (double y = northBound; y < start.Y; y++)
                    ProbeCorridor(start.X, y, allowReciprocal: false);
                ProbeCorridor(start.X, start.Y, allowReciprocal: false);
                var stableActors = Actors().Select(actor => (actor, Bounds(actor), actor.Status, actor.Flags)).ToArray();
                var braking = new List<(double Y, int ForceY, int FinalY, int TargetY, float AppliedY)>();
                double laneY = start.Y;
                double previousX = start.X;
                int right = 0;
                string? stopReason = null;
                do
                {
                    stopReason = Step(0, 0);
                    braking.Add((Position(hero).Y, hero.ForceY, hero.FinalForceY, hero.TargetForceY, controller.LastContact.ActualH2Amount));
                } while (stopReason is null && braking.Count < neutralBudget && !NorthForcesZero());

                if (stopReason is null && NorthForcesZero())
                {
                    laneY = Position(hero).Y;
                    double eastBound = eastLimit + Math.Ceiling(speed / (double)one);
                    for (int x = (int)start.X; x <= eastBound; x++)
                        ProbeCorridor(x, laneY, allowReciprocal: false);
                    arc.HoldDirections(PadState.Right);
                    while (right < eastBudget && stopReason is null)
                    {
                        previousX = Position(hero).X;
                        right++;
                        stopReason = Step(PadState.Right, right == 1 ? PadState.Right : 0u);
                    }
                    arc.ReleaseDirections();
                }
                output.WriteLine($"Brake steps {string.Join("; ", braking)}, Right ticks {right}, stop {stopReason ?? "budget"} "
                    + $"at sample {arc.Frame}, wait {wait}, next wait {nextWait}.");
                Assert.Equal("wait exit", stopReason);
                Assert.Equal(new[] { (261.875d, -53248, -53248, 0, -0.8125f), (261.875d, 0, 0, 0, 0f) }, braking);
                Assert.Equal((53, 78, 257.53125d, (259.96875d, 261.875d, 16d)),
                    (right, arc.Frame, previousX, Position(hero)));
                Assert.Equal((159744, 159744, Vector3.Zero), (hero.ForceX, hero.FinalForceX, controller.Velocity));
                Assert.True(NorthForcesZero());
                Assert.Empty(arc.SkippedOrExceeded);

                bool NorthForcesZero() => hero.ForceY == 0 && hero.FinalForceY == 0
                    && hero.TargetForceY == 0 && hero.AdjustedForceY == 0 && hero.PreviousAdjustedForceY == 0;

                string? Step(uint held, uint pressed)
                {
                    var previous = Position(hero);
                    int traceStart = arc.Trace.Count;
                    int counter = wait.Counter;
                    steps.Clear();
                    breakPcs.Clear();
                    arc.OneFrame(0.02f);
                    var current = Position(hero);
                    var motion = controller.LastContact;
                    var trace = arc.Trace.Skip(traceStart).ToArray();
                    output.WriteLine($"Follow-on {arc.Frame}, pad {held:X4}: {current}, H1/H2 {motion.ActualH1Amount}/{motion.ActualH2Amount}, "
                        + $"forces X/Y {hero.ForceX}/{hero.ForceY}, final {hero.FinalForceX}/{hero.FinalForceY}, direction {hero.CurrentDirection:X}, "
                        + $"animation {hero.CurrentAnimationId}, wait {wait.Counter} advance {waitAdvance}, PC {nextWait.Pc}.");
                    if (motion.H1Curtailed || motion.H2Curtailed || motion.SweepHit || motion.H1Obstacle is not null
                        || motion.H2Obstacle is not null || motion.WalkMeshObstacles.Count != 0 || hero.XCollisionEntity is not null)
                        return "contact";
                    if (!controller.IsGrounded || hero.IsOnGround != 1 || hero.PosZ != z * one || hero.FloorHeight != z * one)
                        return "support";
                    if (warp.HasPendingArrival || warp.IsTransitionInProgress)
                        return "warp";
                    if (dialogue.IsOpen || serial != dialogue.OpenSerial || state.InteractLatchEntity is not null)
                        return "dialogue";
                    if (state.PlayerControlFlags != 0 || state.IsWarpDisabled)
                        return "lock";

                    Assert.Equal((held, pressed, held == 0 && braking.Count == 0 ? PadState.Up : 0u),
                        (state.TickPad.ButtonsHold, state.TickPad.ButtonsJustPressed, state.TickPad.ButtonsReleased));
                    Assert.Equal((previous.X + motion.ActualH1Amount, previous.Y + motion.ActualH2Amount, (double)z), current);
                    Assert.Equal((motion.RequestedH1Amount, motion.RequestedH2Amount), (motion.ActualH1Amount, motion.ActualH2Amount));
                    if (held == 0)
                    {
                        Assert.Equal((start.X, 0, 0, north, north, 1, 0u, 0u),
                            (current.X, hero.ForceX, hero.FinalForceX, hero.CurrentDirection, hero.TargetDirection,
                                hero.AnimationDirection, hero.CurrentAnimationId, hero.TargetAnimationId));
                    }
                    else
                    {
                        int forceX = right == 1 ? ramp : speed;
                        Assert.Equal(laneY, current.Y);
                        Assert.True(NorthForcesZero());
                        Assert.Equal((forceX, forceX, forceX / (float)one, 0f, east, east, 3, 1u, 1u),
                            (hero.ForceX, hero.FinalForceX, motion.ActualH1Amount, motion.ActualH2Amount, hero.CurrentDirection,
                                hero.TargetDirection, hero.AnimationDirection, hero.CurrentAnimationId, hero.TargetAnimationId));
                    }
                    Assert.Equal(Vector3.UnitZ, controller.GroundNormal);
                    Assert.Null(controller.GroundCollider);
                    Assert.Null(hero.PlatformEntity);
                    Assert.Equal((0u, 0u), (hero.CombinedVramFlagsAND, hero.CombinedVramFlagsOR));
                    AssertMapState();
                    AssertNoTransitionOrDialogue();
                    Assert.Equal(stableActors, Actors().Select(actor => (actor, Bounds(actor), actor.Status, actor.Flags)));
                    Assert.Equal(Actors(), host.Collidables.Where(actor => actor != hero));
                    Assert.Equal(new[] { (188, 7, 0), (195, -8, 0) }, steps);
                    Assert.Equal(new[] { 188, 462 }, breakPcs);
                    Assert.Equal((410, 410, counter + 1), wait);
                    if (waitAdvance == 0)
                    {
                        Assert.InRange(wait.Counter, 22, 75);
                        Assert.Equal(runningTrace.Select(step => new ArcInstruction(arc.Frame - 1, step.Slot, step.Root, step.Pc, step.Opcode, step.Kind)), trace);
                    }
                    else
                    {
                        foreach (var step in trace)
                            output.WriteLine($"Trace {step.Frame}/{step.Slot}:{step.ProgramStart} {step.Opcode:X2}@{step.Pc}:{step.Kind}");
                        Assert.Equal((75, 76, 2, (420, 420, 0, 0)), (counter, wait.Counter, waitAdvance, nextWait));
                        (int Slot, int Root, int Pc, int Opcode, EventTraceKind Kind)[] transition =
                        [
                            ..runningTrace.Take(5),
                            (B, 388, 412, 0xBD, EventTraceKind.Degraded),
                            (B, 388, 415, 0xBF, EventTraceKind.Degraded),
                            (B, 388, 420, 0x37, EventTraceKind.Implemented),
                            ..runningTrace.Skip(5),
                        ];
                        Assert.Equal(transition.Select(step => new ArcInstruction(arc.Frame - 1, step.Slot, step.Root, step.Pc, step.Opcode, step.Kind)), trace);
                        return "wait exit";
                    }
                    return current.X >= eastLimit ? "X boundary" : null;
                }
            }

            void ProbeCorridor(double x, double y, bool allowReciprocal = true)
            {
                Assert.False(probe.TryFindObstacle(arc.HeroEntity, new Vector3((float)x, (float)y, z), out _), $"Actor obstacle at ({x}, {y}).");
                if (!allowReciprocal)
                    Assert.DoesNotContain(Actors(), actor =>
                    {
                        var box = Bounds(actor);
                        return box.X0 < x + body.X1 - origin.X && box.X1 > x + body.X0 - origin.X
                            && box.Y0 < y + body.Y1 - origin.Y && box.Y1 > y + body.Y0 - origin.Y
                            && box.Z0 < body.Z1 && box.Z1 > body.Z0;
                    });
                for (int px = (int)Math.Floor(x + body.X0 - origin.X); px < x + body.X1 - origin.X; px++)
                for (int py = (int)Math.Floor(y + body.Y0 - origin.Y); py < y + body.Y1 - origin.Y; py++)
                {
                    var point = new Vector3(px, py, z + controller.Settings.StepHeight);
                    Assert.True(field.TrySampleGround(point, float.MaxValue, mask, out var sample));
                    Assert.Equal(((float)z, Vector3.UnitZ, true, 0),
                        (sample.GroundHeight, sample.Normal, sample.IsWalkable, field.SampleRawWalkability(point)));
                    if (!allowReciprocal)
                        Assert.Equal(0, field.SampleGroundProperty(point));
                }
                Assert.DoesNotContain(host.Portals, entry => (!allowReciprocal || entry.Index != portal.Index)
                    && (int)x / 24 >= entry.X1 && (int)x / 24 <= entry.X2 && (int)y / 16 >= entry.Y1 && (int)y / 16 <= entry.Y2);
            }
        }

        IEnumerable<EntityScriptProxy> Actors() => arc.Entities.Where(actor => actor != hero);
        (int, bool, bool, bool) AudioState() =>
            (BgmPlayer.Instance.CurrentMapSoundIndex, BgmPlayer.Instance.IsCurrentVoiceAlive,
                BgmPlayer.Instance.ResetSoundFlag, arc.Proxy.BgmFadeDirector.IsArmed);
        (bool E0, bool E1, bool E5) ScenarioFlags() => (FlagIsSet(g01e0), FlagIsSet(g01e1), FlagIsSet(g01e5));
        bool FlagIsSet(uint flag) => (state.GetFlag(flag) & (1u << (int)(flag & 31))) != 0;

        void AssertNeutralState()
        {
            Assert.Equal((0u, 0u, 0u), (state.TickPad.ButtonsHold, state.TickPad.ButtonsJustPressed, state.TickPad.ButtonsReleased));
            AssertMapState();
            AssertNoTransitionOrDialogue();
            AssertSupportVolume();
            var motion = controller.LastContact;
            Assert.False(motion.H1Curtailed);
            Assert.False(motion.H2Curtailed);
            Assert.Equal((0f, 0f, 0f, 0f), (motion.RequestedH1Amount, motion.ActualH1Amount, motion.RequestedH2Amount, motion.ActualH2Amount));
            Assert.Equal((portalFloor, portalFloor), (hero.CombinedVramFlagsAND, hero.CombinedVramFlagsOR));
            Assert.Equal((north, north, 1, 0u, 0u), (hero.CurrentDirection, hero.TargetDirection, hero.AnimationDirection,
                hero.CurrentAnimationId, hero.TargetAnimationId));
            Assert.Equal((1, z * one), (hero.IsOnGround, hero.FloorHeight));
            Assert.True(controller.IsGrounded);
            Assert.Equal(Vector3.UnitZ, controller.GroundNormal);
            Assert.Null(controller.GroundCollider);
        }

        void AssertMapState()
        {
            Assert.Equal((false, false, false), ScenarioFlags());
            Assert.Equal(departure.GameFlags, state.GameFlags);
            Assert.Equal(inventory, state.NumberOfItems);
            Assert.Equal(departure.MapTable, state.MapIdToInternalMapIndexTable);
            Assert.Equal(locals, state.TemporaryFlags);
            Assert.Equal(portalFlags, host.Portals.Select(entry => entry.Flags));
            Assert.Equal(0, writes);
            Assert.Empty(effects.ActiveSlots);
            Assert.Equal(audio, AudioState());
            Assert.Null(host.SoundPlayer);
        }

        void AssertSupportVolume()
        {
            Assert.Equal((departure.Arrival.PosX, departure.Arrival.PosY, z * one), (hero.PosX, hero.PosY, hero.PosZ));
            Assert.Equal((column, row, height), (hero.TileX, hero.TileY, hero.TileZ));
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
            Assert.False(probe.TryFindObstacle(arc.HeroEntity, new Vector3(hero.PosX / (float)one, hero.PosY / (float)one, z), out _));
            Assert.DoesNotContain(host.Collidables.Where(actor => actor != hero), actor =>
            {
                var other = Bounds(actor);
                return other.X0 < body.X1 && other.X1 > body.X0 && other.Y0 < body.Y1 && other.Y1 > body.Y0
                    && other.Z0 < body.Z1 && other.Z1 > body.Z0;
            });
            Assert.Null(hero.PlatformEntity);
            Assert.Null(hero.XCollisionEntity);
        }

        void AssertNoTransitionOrDialogue()
        {
            Assert.Equal(0u, state.PlayerControlFlags);
            Assert.False(state.IsWarpDisabled);
            Assert.False(warp.HasPendingArrival);
            Assert.False(warp.IsTransitionInProgress);
            Assert.Null(warp.PendingWorldPathForTests);
            Assert.False(dialogue.IsOpen);
            Assert.Equal(serial, dialogue.OpenSerial);
            Assert.Null(state.InteractLatchEntity);
        }

        void Report(string stage)
        {
            output.WriteLine($"{stage} {arc.Frame}: {Position(hero)}; directions {hero.CurrentDirection:X}/{hero.TargetDirection:X}/{hero.AnimationDirection}; "
                + $"animation {hero.CurrentAnimationId:X}/{hero.TargetAnimationId:X}; control 0x{state.PlayerControlFlags:X}; "
                + $"flags E0/E1/E5 {ScenarioFlags()}; {effects.ActiveSlots.Count()} effects, {writes} cell writes; "
                + $"BGM {BgmPlayer.Instance.CurrentMapSoundIndex}/{BgmPlayer.Instance.IsCurrentVoiceAlive}/{BgmPlayer.Instance.ResetSoundFlag}.");
            foreach (var actor in Actors())
            {
                output.WriteLine($"Record {actor.EntityRefId} {actor.Status} at {Position(actor)}, bounds {Bounds(actor)}, "
                    + $"collidable={host.Collidables.Contains(actor)}, A/C {actor.ProgramIndexes[A]}/{actor.ProgramIndexes[C]}, "
                    + $"flags 0x{actor.Flags:X}, continuation @{actor.EventProgramState.CodeIndex}.");
            }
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
