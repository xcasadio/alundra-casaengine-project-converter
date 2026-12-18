#nullable enable
using System;
using System.Collections.Generic;
using System.Globalization;
using System.IO;
using System.Linq;
using System.Text.Json;
using Alundra.Audio;
using Alundra.Cells;
using Alundra.Dialogues;
using Alundra.Dialogues.Yarn;
using Alundra.Entities;
using Alundra.Entities.Spawning;
using Alundra.Events;
using Alundra.Hero;
using Alundra.Items;
using Alundra.Maps;
using Alundra.Physics;
using Alundra.Rendering.Effects;
using Alundra.Session;
using Alundra.Tests.Audio;
using Alundra.Tests.Support;
using Alundra.Transitions;
using Alundra.UI.Shared;
using CasaEngine.Engine.Geometry;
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
public sealed partial class Inoa249NorthArrivalQualificationTests(ITestOutputHelper output)
{
    private enum ArrivalStop
    {
        FirstNeutral, SecondNeutral, NorthLeg, EastLeg, SouthThreshold, LockedWalk, LockedNorth,
        JessWalk, JessTurn, JessSouth, JessMessage, JessLastSouth, JessLinkedRemoval, JessGloveMessage, JessGloveReturn,
        JessPostGloveDelay, JessPostGloveMessage, JessBlockBirth, JessBlockForceWait, JessBlockContact, JessBlockDelay,
        SeptimusNorth, SeptimusEast, SeptimusBlockExit, SeptimusMessageResume, SeptimusJessMessage, SeptimusSecondMessage,
        SeptimusSecondMessageResume, SeptimusSceneEnd, ChestApproach, ChestLatchRelease
    }

    [Fact]
    public void Map249ReconstructedNorthArrivalStopsAfterOneNeutralTick() => MeasureArrival(ArrivalStop.FirstNeutral);

    [Fact]
    public void Map249ReconstructedNorthArrivalLoopsOnSecondNeutralTick() => MeasureArrival(ArrivalStop.SecondNeutral);

    [Fact]
    public void Map249ReconstructedNorthArrivalStopsAtFirstNorthLegBoundary() => MeasureArrival(ArrivalStop.NorthLeg);

    [Fact]
    public void Map249ReconstructedNorthArrivalStopsEastOnCompetingWaitExit() => MeasureArrival(ArrivalStop.EastLeg);

    [Fact]
    public void Map249ReconstructedNorthArrivalStopsAtFirstTrueSouthPredicate() => MeasureArrival(ArrivalStop.SouthThreshold);

    [Fact]
    public void Map249ReconstructedNorthArrivalStopsAtFirstLockedWalkBoundary() => MeasureArrival(ArrivalStop.LockedWalk);

    [Fact]
    public void Map249ReconstructedNorthArrivalStopsAtLockedRowThirteen() => MeasureArrival(ArrivalStop.LockedNorth);

    [Fact]
    public void Map249ReconstructedNorthArrivalStopsJessAtCompetingWaitReturn() => MeasureArrival(ArrivalStop.JessWalk);

    [Fact]
    public void Map249ReconstructedNorthArrivalStopsAtJessEastWalkExit() => MeasureArrival(ArrivalStop.JessTurn);

    [Fact]
    public void Map249ReconstructedNorthArrivalStopsAtJessFirstSouthWalkMessage() => MeasureArrival(ArrivalStop.JessSouth);

    [Fact]
    public void Map249ReconstructedNorthArrivalStopsAtJessFirstMessageResume() => MeasureArrival(ArrivalStop.JessMessage);

    [Fact]
    public void Map249ReconstructedNorthArrivalStopsAtJessFinalSouthWalkExit() => MeasureArrival(ArrivalStop.JessLastSouth);

    [Fact]
    public void Map249ReconstructedNorthArrivalStopsAtLinkedRecordRemovalAndWait() => MeasureArrival(ArrivalStop.JessLinkedRemoval);

    [Fact]
    public void Map249ReconstructedNorthArrivalStopsAtGloveMessageOpening() => MeasureArrival(ArrivalStop.JessGloveMessage);

    [Fact]
    public void Map249ReconstructedNorthArrivalStopsAtGloveGrantAndWaitAfterScriptClose() => MeasureArrival(ArrivalStop.JessGloveReturn);

    [Fact]
    public void Map249ReconstructedNorthArrivalStopsAtBreakAfterGloveDelay() => MeasureArrival(ArrivalStop.JessPostGloveDelay);

    [Fact]
    public void Map249ReconstructedNorthArrivalStopsAtBreakAfterPostGloveMessage() => MeasureArrival(ArrivalStop.JessPostGloveMessage);

    [Fact]
    public void Map249ReconstructedNorthArrivalStopsAtBlockBirthAndForceWait() => MeasureArrival(ArrivalStop.JessBlockBirth);

    [Fact]
    public void Map249ReconstructedNorthArrivalBoundsBlockForceWait() => MeasureArrival(ArrivalStop.JessBlockForceWait);

    [Fact]
    public void Map249ReconstructedNorthArrivalStopsAtBlockContactWaitResume() => MeasureArrival(ArrivalStop.JessBlockContact);

    [Fact]
    public void Map249ReconstructedNorthArrivalStopsAtBreakAfterBlockDelay() => MeasureArrival(ArrivalStop.JessBlockDelay);

    [Fact]
    public void Map249ReconstructedNorthArrivalStopsAtSeptimusNorthThreshold() => MeasureArrival(ArrivalStop.SeptimusNorth);

    [Fact]
    public void Map249ReconstructedNorthArrivalStopsAtSeptimusEastThreshold() => MeasureArrival(ArrivalStop.SeptimusEast);

    [Fact]
    public void Map249ReconstructedNorthArrivalStopsAtBlockRemovalAndSeptimusMessage() => MeasureArrival(ArrivalStop.SeptimusBlockExit);

    [Fact]
    public void Map249ReconstructedNorthArrivalStopsAtBreakAfterSeptimusMessage() => MeasureArrival(ArrivalStop.SeptimusMessageResume);

    [Fact]
    public void Map249ReconstructedNorthArrivalStopsAtJessMessageAfterSeptimus() => MeasureArrival(ArrivalStop.SeptimusJessMessage);

    [Fact]
    public void Map249ReconstructedNorthArrivalStopsAtSeptimusMessageAfterJess() => MeasureArrival(ArrivalStop.SeptimusSecondMessage);

    [Fact]
    public void Map249ReconstructedNorthArrivalStopsAtWaitAfterSecondSeptimusMessage() => MeasureArrival(ArrivalStop.SeptimusSecondMessageResume);

    [Fact]
    public void Map249ReconstructedNorthArrivalStopsWhenSceneReturnsControl() => MeasureArrival(ArrivalStop.SeptimusSceneEnd);

    [Fact]
    public void Map249ReconstructedNorthArrivalStopsBeforeTouchingChest() => MeasureArrival(ArrivalStop.ChestApproach);

    [Fact]
    public void Map249ReconstructedNorthArrivalTakesLegacyChestOnceAndStopsAtLatchRelease() =>
        MeasureArrival(ArrivalStop.ChestLatchRelease, native: false);

    private void MeasureArrival(ArrivalStop stop, bool native = true, DispatchCapture? capture = null)
    {
        bool measureChestLatchRelease = stop == ArrivalStop.ChestLatchRelease;
        bool measureChestApproach = stop == ArrivalStop.ChestApproach || measureChestLatchRelease;
        bool measureSeptimusSceneEnd = stop == ArrivalStop.SeptimusSceneEnd || measureChestApproach;
        bool measureSeptimusSecondMessageResume = stop == ArrivalStop.SeptimusSecondMessageResume || measureSeptimusSceneEnd;
        bool measureSeptimusSecondMessage = stop == ArrivalStop.SeptimusSecondMessage || measureSeptimusSecondMessageResume;
        bool measureSeptimusJessMessage = stop == ArrivalStop.SeptimusJessMessage || measureSeptimusSecondMessage;
        bool measureSeptimusMessageResume = stop == ArrivalStop.SeptimusMessageResume || measureSeptimusJessMessage;
        bool measureSeptimusBlockExit = stop == ArrivalStop.SeptimusBlockExit || measureSeptimusMessageResume;
        bool measureSeptimusEast = stop == ArrivalStop.SeptimusEast || measureSeptimusBlockExit;
        bool measureSeptimus = stop == ArrivalStop.SeptimusNorth || measureSeptimusEast;
        bool measureBlockDelay = stop == ArrivalStop.JessBlockDelay || measureSeptimus;
        bool measureBlockContact = stop == ArrivalStop.JessBlockContact || measureBlockDelay;
        bool measureBlockForceWait = stop == ArrivalStop.JessBlockForceWait || measureBlockContact;
        if (measureBlockForceWait)
            stop = ArrivalStop.JessBlockBirth;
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
        if (!native)
            arc.ConfigureImmediateDialogueDispatch(native: false);
        capture?.Attach(arc);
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
        var bootChest = bootActors[2];
        var bootChestFacing = (bootChest.CurrentDirection, bootChest.TargetDirection);
        if (measureChestLatchRelease)
            Assert.Equal((uint.MaxValue, 0u), bootChestFacing);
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
            if (stop != ArrivalStop.SecondNeutral)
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

                if (stop is ArrivalStop.EastLeg or ArrivalStop.SouthThreshold or ArrivalStop.LockedWalk or ArrivalStop.LockedNorth
                    or ArrivalStop.JessWalk or ArrivalStop.JessTurn or ArrivalStop.JessSouth
                    or ArrivalStop.JessMessage or ArrivalStop.JessLastSouth
                    or ArrivalStop.JessLinkedRemoval or ArrivalStop.JessGloveMessage or ArrivalStop.JessGloveReturn
                    or ArrivalStop.JessPostGloveDelay or ArrivalStop.JessPostGloveMessage or ArrivalStop.JessBlockBirth)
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

                if (stop is ArrivalStop.SouthThreshold or ArrivalStop.LockedWalk or ArrivalStop.LockedNorth
                    or ArrivalStop.JessWalk or ArrivalStop.JessTurn or ArrivalStop.JessSouth
                    or ArrivalStop.JessMessage or ArrivalStop.JessLastSouth
                    or ArrivalStop.JessLinkedRemoval or ArrivalStop.JessGloveMessage or ArrivalStop.JessGloveReturn
                    or ArrivalStop.JessPostGloveDelay or ArrivalStop.JessPostGloveMessage or ArrivalStop.JessBlockBirth)
                    MeasureSouthThreshold(runningTrace);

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

            void MeasureSouthThreshold((int Slot, int Root, int Pc, int Opcode, EventTraceKind Kind)[] runningTrace)
            {
                const int eastLimit = 324, eastBudget = 28, brakeBudget = 8, turnColumn = 13, southLimit = 336, southBudget = 52;
                const uint east = 0x18, south = 0;
                Assert.Equal(new[] { 0x05, 0xE0, 1, 0x10, 0x5B, 0x81, 1, 0x43, 0x00, 0x3B },
                    document.Codes[198..208]);
                Assert.Equal(new[] { 0x37, 0xB4, 0x02, 0xE7, 0xFF }, document.Codes[420..425]);
                Assert.Equal((420, 420, 0, 0), nextWait);
                Assert.Equal(0, PlayerManager.BootsLevelOf(state));

                var start = Position(hero);
                var animations = Assert.IsAssignableFrom<IReadOnlyDictionary<int, AnimSetEntry>>(hero.AnimSetsByAnim);
                int eastForce = AnimationTables.OffsetXList[east] * animations[1].Speed;
                int southForce = AnimationTables.OffsetYList[south] * animations[1].Speed;
                Assert.Equal((0, 1, 159744, 106496), (animations[0].Speed, animations[0].Acceleration & 0xF, eastForce, southForce));
                double eastStep = eastForce / (double)one;
                double eastArrival = start.X + Math.Ceiling((eastLimit - start.X) / eastStep) * eastStep;
                double parkedX = eastArrival + eastStep / 2;
                int southSweepEnd = southLimit + (int)Math.Ceiling(2 * southForce / (double)one);
                Assert.Equal(turnColumn, (int)parkedX / 24);
                for (int x = (int)start.X; x <= Math.Ceiling(parkedX); x++)
                    ProbeCorridor(x, start.Y, allowReciprocal: false);
                for (int y = (int)start.Y; y <= southSweepEnd; y++)
                    ProbeCorridor(parkedX, y, allowReciprocal: false);
                // The true branch can turn east while the last southward force is still live.
                for (int x = (int)parkedX + 1; x <= Math.Ceiling(parkedX + eastStep); x++)
                for (int y = southLimit; y <= southSweepEnd; y++)
                    ProbeCorridor(x, y, allowReciprocal: false);
                Assert.Equal((78, start), (arc.Frame, Position(hero)));

                var stableActors = Actors().Select(ActorState).ToArray();
                var checks = new List<(int Pc, int Value, int Advance, int Column, int Row, double Y)>();
                (uint Direction, uint Animation, uint Control)? turn = null;
                arc.Runner.TraceSink += entry =>
                {
                    if (entry.ProgramSlot != B)
                        return;
                    if (entry.CodeIndex is 188 or 195)
                        checks.Add((entry.CodeIndex, entry.State.Result, entry.Size, hero.TileX, hero.TileY, Position(hero).Y));
                    if (entry.CodeIndex == 202)
                        turn = (hero.TargetDirection, hero.TargetAnimationId, state.PlayerControlFlags);
                };
                int right = 0, braking = 0, down = 0;
                (int Sample, double YBefore, double YAfter, int Result)? crossing = null;
                string? stopReason = null;
                arc.HoldDirections(PadState.Right);
                while (right < eastBudget && Position(hero).X < eastLimit && stopReason is null)
                {
                    right++;
                    stopReason = Step(PadState.Right, 0, 0);
                }
                arc.ReleaseDirections();
                if (stopReason is null && Position(hero).X >= eastLimit)
                {
                    Assert.Equal(eastArrival, Position(hero).X);
                    while (braking < brakeBudget && !EastForcesZero() && stopReason is null)
                    {
                        braking++;
                        stopReason = Step(0, 0, braking == 1 ? PadState.Right : 0u);
                    }
                }
                if (stopReason is null && EastForcesZero() && Position(hero).X == parkedX)
                {
                    arc.HoldDirections(PadState.Down);
                    while (down < southBudget && stopReason is null)
                    {
                        down++;
                        double beforeY = Position(hero).Y;
                        stopReason = Step(PadState.Down, down == 1 ? PadState.Down : 0u, 0);
                        if (Position(hero).Y >= southLimit)
                            crossing ??= (arc.Frame, beforeY, Position(hero).Y, checks[0].Value);
                    }
                    arc.ReleaseDirections();
                }
                output.WriteLine($"Right {right}, brake {braking}, Down {down}; crossing sample {crossing}; stop {stopReason ?? "budget"} "
                    + $"at sample {arc.Frame}, wait {nextWait}, scripted turn {turn}, position {Position(hero)}.");
                Assert.Equal("predicate", stopReason);
                Assert.Equal((27, 2, 48, 155), (right, braking, down, arc.Frame));
                Assert.Equal((154, 335.8125d, 337.4375d, 0), crossing);
                Assert.Equal((328.21875d, 338.25d, 16d), Position(hero));
                Assert.Empty(arc.SkippedOrExceeded);

                if (stop is ArrivalStop.LockedWalk or ArrivalStop.LockedNorth
                    or ArrivalStop.JessWalk or ArrivalStop.JessTurn or ArrivalStop.JessSouth
                    or ArrivalStop.JessMessage or ArrivalStop.JessLastSouth
                    or ArrivalStop.JessLinkedRemoval or ArrivalStop.JessGloveMessage or ArrivalStop.JessGloveReturn
                    or ArrivalStop.JessPostGloveDelay or ArrivalStop.JessPostGloveMessage or ArrivalStop.JessBlockBirth)
                    MeasureLockedWalk(runningTrace);

                bool EastForcesZero() => hero.ForceX == 0 && hero.FinalForceX == 0 && hero.TargetForceX == 0
                    && hero.AdjustedForceX == 0 && hero.PreviousAdjustedForceX == 0;

                string? Step(uint held, uint pressed, uint released)
                {
                    int traceStart = arc.Trace.Count;
                    int counter = nextWait.Counter;
                    var previous = Position(hero);
                    checks.Clear();
                    steps.Clear();
                    breakPcs.Clear();
                    arc.OneFrame(0.02f);
                    var current = Position(hero);
                    var motion = controller.LastContact;
                    var trace = arc.Trace.Skip(traceStart).ToArray();
                    bool predicate = checks.Exists(check => check is { Pc: 188, Value: 1 });
                    output.WriteLine($"Threshold sample {arc.Frame}, pad {held:X4}: {current}, H1/H2 {motion.ActualH1Amount}/{motion.ActualH2Amount}, "
                        + $"forces X/Y {hero.ForceX}/{hero.ForceY}, final {hero.FinalForceX}/{hero.FinalForceY}, direction {hero.CurrentDirection:X}/{hero.TargetDirection:X}, "
                        + $"animation {hero.CurrentAnimationId}/{hero.TargetAnimationId}, control {state.PlayerControlFlags:X}, wait {nextWait}; {string.Join("; ", checks)}.");
                    if (predicate)
                        foreach (var step in trace)
                            output.WriteLine($"Trace {step.Frame}/{step.Slot}:{step.ProgramStart} {step.Opcode:X2}@{step.Pc}:{step.Kind}");
                    if (motion.H1Curtailed || motion.H2Curtailed || motion.SweepHit || motion.H1Obstacle is not null
                        || motion.H2Obstacle is not null || motion.WalkMeshObstacles.Count != 0 || hero.XCollisionEntity is not null)
                        return "contact";
                    if (!controller.IsGrounded || hero.IsOnGround != 1 || hero.PosZ != z * one || hero.FloorHeight != z * one)
                        return "support";
                    if (warp.HasPendingArrival || warp.IsTransitionInProgress)
                        return "warp";
                    if (dialogue.IsOpen || serial != dialogue.OpenSerial || state.InteractLatchEntity is not null)
                        return "dialogue";
                    if ((!predicate && state.PlayerControlFlags != 0) || state.IsWarpDisabled)
                        return "lock";
                    if (nextWait.Advance != 0 || !trace.Any(step => step.ProgramStart == 388 && step.Pc == 420))
                        return "wait exit";
                    if (held != PadState.Right && hero.TileX != turnColumn)
                        return "column";

                    Assert.Equal((held, pressed, released), (state.TickPad.ButtonsHold, state.TickPad.ButtonsJustPressed, state.TickPad.ButtonsReleased));
                    Assert.Equal((previous.X + motion.ActualH1Amount, previous.Y + motion.ActualH2Amount, (double)z), current);
                    Assert.Equal((motion.RequestedH1Amount, motion.RequestedH2Amount), (motion.ActualH1Amount, motion.ActualH2Amount));
                    Assert.Equal(Vector3.UnitZ, controller.GroundNormal);
                    Assert.Null(controller.GroundCollider);
                    Assert.Null(hero.PlatformEntity);
                    Assert.Equal((0u, 0u), (hero.CombinedVramFlagsAND, hero.CombinedVramFlagsOR));
                    AssertMapState(predicate);
                    AssertNoTransitionOrDialogue(predicate ? GameState.PlayerControlBits.ControlLocked : 0u);
                    Assert.Equal(stableActors, Actors().Select(ActorState));
                    Assert.Equal(Actors(), host.Collidables.Where(actor => actor != hero));
                    Assert.Equal((420, 420, counter + 1, 0), nextWait);
                    if (!predicate)
                    {
                        Assert.Equal(runningTrace.Select(step => new ArcInstruction(arc.Frame - 1, step.Slot, step.Root,
                            step.Pc == 410 ? 420 : step.Pc, step.Opcode, step.Kind)), trace);
                        Assert.Equal(new[] { (188, 7, 0), (195, -8, 0) }, steps);
                        Assert.Equal(new[] { 188, 462 }, breakPcs);
                        int projectedX = held == PadState.Right ? eastForce : held == 0 && braking == 1 ? eastForce / 2 : 0;
                        int projectedY = held == PadState.Down ? down == 1 ? southForce / 2 : southForce : 0;
                        Assert.Equal((projectedX, projectedY, projectedX, projectedY, projectedX / (float)one, projectedY / (float)one),
                            (hero.ForceX, hero.ForceY, hero.FinalForceX, hero.FinalForceY, motion.ActualH1Amount, motion.ActualH2Amount));
                        Assert.Equal(held == PadState.Down ? south : east, hero.CurrentDirection);
                        Assert.Equal(held == 0 ? 0u : 1u, hero.CurrentAnimationId);
                    }
                    else
                    {
                        (int Slot, int Root, int Pc, int Opcode, EventTraceKind Kind)[] taken =
                        [
                            ..runningTrace.Take(2),
                            (B, 140, 198, 0x05, EventTraceKind.Implemented),
                            (B, 140, 201, 0x10, EventTraceKind.Implemented),
                            (B, 140, 202, 0x5B, EventTraceKind.Implemented),
                            (B, 140, 206, 0x00, EventTraceKind.Break),
                            (B, 380, 387, 0xFF, EventTraceKind.End),
                            (B, 388, 420, 0x37, EventTraceKind.Implemented),
                            ..runningTrace.Skip(5),
                        ];
                        Assert.Equal(taken.Select(step => new ArcInstruction(arc.Frame - 1, step.Slot, step.Root, step.Pc, step.Opcode, step.Kind)), trace);
                        Assert.Equal(new[] { (188, 1, 7, 13, 21, 337.4375d), (195, 1, 3, 13, 21, 337.4375d) }, checks);
                        Assert.Equal(new[] { 207, 462 }, breakPcs);
                        Assert.Equal((east, 1u, GameState.PlayerControlBits.ControlLocked), turn);
                        Assert.Equal((420, 420, 77, 0), nextWait);
                        Assert.Equal((1.21875f, 0.8125f, 79872, 53248, 79872, 53248, Vector3.Zero),
                            (motion.ActualH1Amount, motion.ActualH2Amount, hero.ForceX, hero.ForceY, hero.FinalForceX, hero.FinalForceY, controller.Velocity));
                        Assert.Equal((east, east, 3, 1u, 1u), (hero.CurrentDirection, hero.TargetDirection, hero.AnimationDirection,
                            hero.CurrentAnimationId, hero.TargetAnimationId));
                        Assert.Equal((318.21875d, 331.25d, 16d, 339.21875d, 346.25d, 48d), Bounds(hero));
                    }
                    return predicate ? "predicate" : null;
                }
            }

            void MeasureLockedWalk((int Slot, int Root, int Pc, int Opcode, EventTraceKind Kind)[] runningTrace)
            {
                const int neutralBudget = 64, requiredColumn = 14;
                const uint east = 0x18;
                Assert.Equal(new[] { 0x3B, 14, 14, 20, 26, 1, 1, 0x04, 0xF8, 0xFF, 0x5B, 0x81, 1, 0x41, 0x00,
                    0x3B, 4, 15, 13, 13, 1, 1, 0x04, 0xF8, 0xFF }, document.Codes[207..232]);
                Assert.Equal(new[] { 0x37, 0xB4, 0x02, 0xE7, 0xFF }, document.Codes[420..425]);
                Assert.Equal((420, 420, 77, 0), nextWait);
                AssertMapState(thresholdTaken: true);
                AssertNoTransitionOrDialogue(GameState.PlayerControlBits.ControlLocked);

                var start = Position(hero);
                var walk = Assert.IsAssignableFrom<IReadOnlyDictionary<int, AnimSetEntry>>(hero.AnimSetsByAnim)[1];
                int eastForce = AnimationTables.OffsetXList[east] * walk.Speed;
                int northForce = AnimationTables.OffsetYList[north] * walk.Speed;
                Assert.Equal((159744, -106496, 79872, 53248), (eastForce, northForce, hero.FinalForceX, hero.FinalForceY));
                Assert.Equal(0, PlayerManager.BootsLevelOf(state));
                int west = (int)Math.Floor(start.X);
                int eastBound = requiredColumn * 24 + (int)Math.Ceiling((eastForce + eastForce / 2) / (double)one);
                int northBound = (int)Math.Floor(start.Y + northForce / (double)one);
                int southBound = (int)Math.Ceiling(start.Y + hero.FinalForceY / (double)one);
                for (int x = west; x <= eastBound; x++)
                for (int y = northBound; y <= southBound; y++)
                    ProbeCorridor(x, y, allowReciprocal: false);
                Assert.Equal((155, start), (arc.Frame, Position(hero)));

                var actors = Actors().Select(ActorState).ToArray();
                var decisions = new List<(int Pc, int Value, int Advance, int Column, int Row, int Height, double X, double Y, int Adjusted)>();
                arc.Runner.TraceSink += entry =>
                {
                    if (entry.ProgramSlot == B && entry.CodeIndex is 207 or 214)
                    {
                        var pose = Position(hero);
                        decisions.Add((entry.CodeIndex, entry.State.Result, entry.Size, hero.TileX, hero.TileY, hero.TileZ,
                            pose.X, pose.Y, hero.ForceAdjusted));
                    }
                };
                int neutral = 0;
                (int Frame, double X)? crossing = null;
                string? stopReason = null;
                while (neutral < neutralBudget && stopReason is null)
                {
                    neutral++;
                    stopReason = Step();
                }
                output.WriteLine($"Locked walk stop {stopReason ?? "budget"} after {neutral} neutrals, sample {arc.Frame}, crossing {crossing}, position {Position(hero)}.");
                Assert.Equal("predicate", stopReason);
                Assert.Equal((5, 160, (339.1875d, 337.4375d, 16d)), (neutral, arc.Frame, Position(hero)));
                Assert.Equal((159, 337.96875d), crossing);
                Assert.Equal((329.1875d, 330.4375d, 16d, 350.1875d, 345.4375d, 48d), Bounds(hero));
                Assert.Equal((420, 420, 82, 0), nextWait);
                Assert.Empty(arc.SkippedOrExceeded);

                if (stop is ArrivalStop.LockedNorth or ArrivalStop.JessWalk or ArrivalStop.JessTurn
                    or ArrivalStop.JessSouth or ArrivalStop.JessMessage or ArrivalStop.JessLastSouth
                    or ArrivalStop.JessLinkedRemoval or ArrivalStop.JessGloveMessage or ArrivalStop.JessGloveReturn
                    or ArrivalStop.JessPostGloveDelay or ArrivalStop.JessPostGloveMessage or ArrivalStop.JessBlockBirth)
                    MeasureLockedNorth(runningTrace);

                string? Step()
                {
                    int traceStart = arc.Trace.Count, counter = nextWait.Counter;
                    var previous = Position(hero);
                    breakPcs.Clear();
                    decisions.Clear();
                    arc.OneFrame(0.02f);
                    var current = Position(hero);
                    var motion = controller.LastContact;
                    var trace = arc.Trace.Skip(traceStart).ToArray();
                    bool predicate = decisions.Exists(decision => decision is { Pc: 207, Value: 1 });
                    if (current.X >= requiredColumn * 24)
                        crossing ??= (arc.Frame, current.X);
                    output.WriteLine($"Locked sample {arc.Frame}: {current}, H1 {motion.RequestedH1Amount}/{motion.ActualH1Amount}, "
                        + $"H2 {motion.RequestedH2Amount}/{motion.ActualH2Amount}, force {hero.ForceX}/{hero.ForceY}, "
                        + $"final {hero.FinalForceX}/{hero.FinalForceY}, adjusted {hero.ForceAdjusted}, "
                        + $"direction {hero.CurrentDirection:X}/{hero.TargetDirection:X}, animation {hero.CurrentAnimationId}/{hero.TargetAnimationId}, "
                        + $"control {state.PlayerControlFlags:X}, wait {nextWait}, decisions {string.Join("; ", decisions)}.");
                    foreach (var step in trace)
                        output.WriteLine($"Trace {step.Frame}/{step.Slot}:{step.ProgramStart} {step.Opcode:X2}@{step.Pc}:{step.Kind}");
                    if (motion.RequestedH1Amount != motion.ActualH1Amount || motion.RequestedH2Amount != motion.ActualH2Amount
                        || motion.H1Curtailed || motion.H2Curtailed || motion.SweepHit || motion.H1Obstacle is not null || motion.H2Obstacle is not null
                        || motion.WalkMeshObstacles.Count != 0 || hero.XCollisionEntity is not null || hero.ForceAdjusted != 0)
                        return "contact";
                    if (!controller.IsGrounded || hero.IsOnGround != 1 || hero.PosZ != z * one || hero.FloorHeight != z * one)
                        return "support";
                    if (warp.HasPendingArrival || warp.IsTransitionInProgress)
                        return "warp";
                    if (dialogue.IsOpen || serial != dialogue.OpenSerial || state.InteractLatchEntity is not null)
                        return "dialogue";
                    if (state.PlayerControlFlags != GameState.PlayerControlBits.ControlLocked || state.IsWarpDisabled)
                        return "control";
                    if (nextWait.Advance != 0 || !trace.Any(step => step.ProgramStart == 388 && step.Pc == 420))
                        return "competing wait exit";
                    if (!actors.Select(actor => actor.Actor).SequenceEqual(Actors()))
                        return "actor set changed";
                    if (!predicate && (hero.TargetDirection != east || hero.TargetAnimationId != 1))
                        return "new movement order";

                    Assert.Equal((0u, 0u, neutral == 1 ? PadState.Down : 0u),
                        (state.TickPad.ButtonsHold, state.TickPad.ButtonsJustPressed, state.TickPad.ButtonsReleased));
                    Assert.Equal((previous.X + motion.ActualH1Amount, previous.Y + motion.ActualH2Amount, (double)z), current);
                    Assert.Equal((0u, 0u), (hero.CombinedVramFlagsAND, hero.CombinedVramFlagsOR));
                    Assert.Equal(Vector3.UnitZ, controller.GroundNormal);
                    Assert.Null(controller.GroundCollider);
                    Assert.Null(hero.PlatformEntity);
                    AssertMapState(thresholdTaken: true);
                    AssertNoTransitionOrDialogue(GameState.PlayerControlBits.ControlLocked);
                    Assert.Equal(actors, Actors().Select(ActorState));
                    Assert.Equal(Actors(), host.Collidables.Where(actor => actor != hero));
                    Assert.Equal((420, 420, counter + 1, 0), nextWait);

                    int columnBefore = (int)previous.X / 24;
                    Assert.Equal(predicate, columnBefore == requiredColumn);
                    int result = predicate ? 1 : 0;
                    Assert.Equal(new[]
                    {
                        (207, result, 7, columnBefore, 21, 1, previous.X, previous.Y, 0),
                        (214, result, predicate ? 3 : -8, columnBefore, 21, 1, previous.X, previous.Y, 0),
                    }, decisions);
                    if (predicate)
                        Assert.Equal((337.96875d, 338.25d, 16d), previous);

                    (int Slot, int Root, int Pc, int Opcode, EventTraceKind Kind)[] lead = predicate
                        ? [(B, 140, 217, 0x5B, EventTraceKind.Implemented), (B, 140, 221, 0x00, EventTraceKind.Break)]
                        : [(B, 140, 206, 0x00, EventTraceKind.Break)];
                    (int Slot, int Root, int Pc, int Opcode, EventTraceKind Kind)[] expected =
                    [
                        (B, 140, 207, 0x3B, EventTraceKind.Implemented),
                        (B, 140, 214, 0x04, EventTraceKind.Implemented),
                        ..lead,
                        ..runningTrace.Skip(3).Select(step => step.Pc == 410 ? (B, 388, 420, 0x37, EventTraceKind.Implemented) : step),
                    ];
                    Assert.Equal(expected.Select(step => new ArcInstruction(arc.Frame - 1, step.Slot, step.Root, step.Pc, step.Opcode, step.Kind)), trace);
                    Assert.Equal(new[] { predicate ? 222 : 207, 462 }, breakPcs);

                    int forceX = predicate ? eastForce / 2 : eastForce;
                    int forceY = predicate ? northForce / 2 : 0;
                    uint direction = predicate ? north : east;
                    Assert.Equal((forceX, forceY, forceX, forceY, forceX / (float)one, forceY / (float)one, Vector3.Zero),
                        (hero.ForceX, hero.ForceY, hero.FinalForceX, hero.FinalForceY, motion.ActualH1Amount, motion.ActualH2Amount, controller.Velocity));
                    Assert.Equal((direction, direction, predicate ? 1 : 3, 1u, 1u),
                        (hero.CurrentDirection, hero.TargetDirection, hero.AnimationDirection, hero.CurrentAnimationId, hero.TargetAnimationId));
                    return predicate ? "predicate" : null;
                }
            }

            void MeasureLockedNorth((int Slot, int Root, int Pc, int Opcode, EventTraceKind Kind)[] runningTrace)
            {
                const int neutralBudget = 80, requiredRow = 13, rowEdge = (requiredRow + 1) * 16;
                Assert.Equal(new[] { 0x3B, 4, 15, 13, 13, 1, 1, 0x04, 0xF8, 0xFF,
                    0x1A, 0, 0x00, 0x43, 0, 0x09, 0x18, 0x0B, 0x09, 0xE4, 0 }, document.Codes[222..243]);
                Assert.Equal(new[] { 0x37, 0xB4, 0x02, 0xE7, 0xFF }, document.Codes[420..425]);
                Assert.Equal((420, 420, 82, 0), nextWait);
                AssertMapState(thresholdTaken: true);
                AssertNoTransitionOrDialogue(GameState.PlayerControlBits.ControlLocked);
                Assert.Equal(0, PlayerManager.BootsLevelOf(state));

                var start = Position(hero);
                var animations = Assert.IsAssignableFrom<IReadOnlyDictionary<int, AnimSetEntry>>(hero.AnimSetsByAnim);
                int northForce = AnimationTables.OffsetYList[north] * animations[1].Speed;
                Assert.Equal((-106496, 79872, -53248, 0, 1), (northForce, hero.FinalForceX, hero.FinalForceY,
                    animations[0].Speed, animations[0].Acceleration & 0xF));
                int west = (int)Math.Floor(start.X);
                int eastBound = (int)Math.Ceiling(start.X + hero.FinalForceX / (double)one);
                int northBound = rowEdge - (int)Math.Ceiling(-2 * northForce / (double)one);
                for (int x = west; x <= eastBound; x++)
                for (int y = northBound; y <= Math.Ceiling(start.Y); y++)
                    ProbeCorridor(x, y, allowReciprocal: false);
                Assert.Equal((160, start), (arc.Frame, Position(hero)));

                var actors = Actors().Select(ActorState).ToArray();
                var decisions = new List<(int Pc, int Value, int Advance, int Column, int Row, int Height, double Y, int Adjusted)>();
                arc.Runner.TraceSink += entry =>
                {
                    if (entry.ProgramSlot == B && entry.CodeIndex is 222 or 229)
                        decisions.Add((entry.CodeIndex, entry.State.Result, entry.Size, hero.TileX, hero.TileY, hero.TileZ,
                            Position(hero).Y, hero.ForceAdjusted));
                };
                int neutral = 0;
                (int Frame, double FromY, double ToY)? crossing = null;
                string? stopReason = null;
                while (neutral < neutralBudget && stopReason is null)
                {
                    neutral++;
                    stopReason = Step();
                }
                output.WriteLine($"Locked north stop {stopReason ?? "budget"} after {neutral} neutrals, sample {arc.Frame}, crossing {crossing}, position {Position(hero)}.");
                Assert.Equal("predicate", stopReason);
                Assert.Equal((71, 231, (339.1875d, 222.875d, 16d)), (neutral, arc.Frame, Position(hero)));
                Assert.Equal((230, 225.3125d, 223.6875d), crossing);
                Assert.Equal((329.1875d, 215.875d, 16d, 350.1875d, 230.875d, 48d), Bounds(hero));
                Assert.Equal((420, 420, 153, 0), nextWait);
                Assert.Equal(0, hero.TargetForceY);
                Assert.Empty(arc.SkippedOrExceeded);

                if (stop is ArrivalStop.JessWalk or ArrivalStop.JessTurn or ArrivalStop.JessSouth
                    or ArrivalStop.JessMessage or ArrivalStop.JessLastSouth
                    or ArrivalStop.JessLinkedRemoval or ArrivalStop.JessGloveMessage or ArrivalStop.JessGloveReturn
                    or ArrivalStop.JessPostGloveDelay or ArrivalStop.JessPostGloveMessage or ArrivalStop.JessBlockBirth)
                    MeasureJessWalk();

                string? Step()
                {
                    int traceStart = arc.Trace.Count, counter = nextWait.Counter;
                    var previous = Position(hero);
                    breakPcs.Clear();
                    decisions.Clear();
                    arc.OneFrame(0.02f);
                    var current = Position(hero);
                    var motion = controller.LastContact;
                    var trace = arc.Trace.Skip(traceStart).ToArray();
                    bool predicate = decisions.Exists(decision => decision is { Pc: 222, Value: 1 });
                    if (hero.TileY == requiredRow)
                        crossing ??= (arc.Frame, previous.Y, current.Y);
                    output.WriteLine($"Locked north sample {arc.Frame}: {current}, H1 {motion.RequestedH1Amount}/{motion.ActualH1Amount}, "
                        + $"H2 {motion.RequestedH2Amount}/{motion.ActualH2Amount}, force {hero.ForceX}/{hero.ForceY}, "
                        + $"final {hero.FinalForceX}/{hero.FinalForceY}, adjusted {hero.ForceAdjusted}, "
                        + $"direction {hero.CurrentDirection:X}/{hero.TargetDirection:X}, animation {hero.CurrentAnimationId}/{hero.TargetAnimationId}, "
                        + $"control {state.PlayerControlFlags:X}, wait {nextWait}, decisions {string.Join("; ", decisions)}.");
                    if (predicate)
                        foreach (var step in trace)
                            output.WriteLine($"Trace {step.Frame}/{step.Slot}:{step.ProgramStart} {step.Opcode:X2}@{step.Pc}:{step.Kind}");
                    if (motion.RequestedH1Amount != motion.ActualH1Amount || motion.RequestedH2Amount != motion.ActualH2Amount
                        || motion.H1Curtailed || motion.H2Curtailed || motion.SweepHit || motion.H1Obstacle is not null || motion.H2Obstacle is not null
                        || motion.WalkMeshObstacles.Count != 0 || hero.XCollisionEntity is not null || hero.ForceAdjusted != 0)
                        return "contact";
                    if (!controller.IsGrounded || hero.IsOnGround != 1 || hero.PosZ != z * one || hero.FloorHeight != z * one)
                        return "support";
                    if (warp.HasPendingArrival || warp.IsTransitionInProgress)
                        return "warp";
                    if (dialogue.IsOpen || serial != dialogue.OpenSerial || state.InteractLatchEntity is not null)
                        return "dialogue";
                    if (state.PlayerControlFlags != GameState.PlayerControlBits.ControlLocked || state.IsWarpDisabled)
                        return "control";
                    if (nextWait.Advance != 0 || !trace.Any(step => step.ProgramStart == 388 && step.Pc == 420))
                        return "competing wait exit";
                    if (!actors.Select(actor => actor.Actor).SequenceEqual(Actors()))
                        return "actor set changed";
                    if (hero.TargetDirection != north || (!predicate && hero.TargetAnimationId != 1))
                        return "new movement order";

                    Assert.Equal((0u, 0u, 0u), (state.TickPad.ButtonsHold, state.TickPad.ButtonsJustPressed, state.TickPad.ButtonsReleased));
                    Assert.Equal((previous.X + motion.ActualH1Amount, previous.Y + motion.ActualH2Amount, (double)z), current);
                    Assert.Equal((0u, 0u), (hero.CombinedVramFlagsAND, hero.CombinedVramFlagsOR));
                    Assert.Equal(Vector3.UnitZ, controller.GroundNormal);
                    Assert.Null(controller.GroundCollider);
                    Assert.Null(hero.PlatformEntity);
                    AssertMapState(thresholdTaken: true);
                    AssertNoTransitionOrDialogue(GameState.PlayerControlBits.ControlLocked);
                    Assert.Equal(actors, Actors().Select(ActorState));
                    Assert.Equal(Actors(), host.Collidables.Where(actor => actor != hero));
                    Assert.Equal((420, 420, counter + 1, 0), nextWait);

                    int rowBefore = (int)previous.Y / 16;
                    Assert.Equal(predicate, rowBefore == requiredRow);
                    int result = predicate ? 1 : 0;
                    Assert.Equal(new[]
                    {
                        (222, result, 7, 14, rowBefore, 1, previous.Y, 0),
                        (229, result, predicate ? 3 : -8, 14, rowBefore, 1, previous.Y, 0),
                    }, decisions);
                    if (predicate)
                        Assert.Equal((339.1875d, 223.6875d, 16d), previous);

                    (int Slot, int Root, int Pc, int Opcode, EventTraceKind Kind)[] lead = predicate
                        ? [(B, 140, 232, 0x1A, EventTraceKind.Implemented), (B, 140, 234, 0x00, EventTraceKind.Break)]
                        : [(B, 140, 221, 0x00, EventTraceKind.Break)];
                    (int Slot, int Root, int Pc, int Opcode, EventTraceKind Kind)[] expected =
                    [
                        (B, 140, 222, 0x3B, EventTraceKind.Implemented),
                        (B, 140, 229, 0x04, EventTraceKind.Implemented),
                        ..lead,
                        ..runningTrace.Skip(3).Select(step => step.Pc == 410 ? (B, 388, 420, 0x37, EventTraceKind.Implemented) : step),
                    ];
                    Assert.Equal(expected.Select(step => new ArcInstruction(arc.Frame - 1, step.Slot, step.Root, step.Pc, step.Opcode, step.Kind)), trace);
                    Assert.Equal(new[] { predicate ? 235 : 222, 462 }, breakPcs);

                    int forceY = predicate ? northForce / 2 : northForce;
                    uint animation = predicate ? 0u : 1u;
                    Assert.Equal((start.X, 0, forceY, 0, forceY, 0f, forceY / (float)one, Vector3.Zero),
                        (current.X, hero.ForceX, hero.ForceY, hero.FinalForceX, hero.FinalForceY,
                            motion.ActualH1Amount, motion.ActualH2Amount, controller.Velocity));
                    Assert.Equal((north, north, 1, animation, animation),
                        (hero.CurrentDirection, hero.TargetDirection, hero.AnimationDirection, hero.CurrentAnimationId, hero.TargetAnimationId));
                    return predicate ? "predicate" : null;
                }
            }

            void MeasureJessWalk()
            {
                const int neutralBudget = 28, radius = 228;
                const uint east = 0x18;
                var jess = bootActors[0];
                Assert.Equal(0, jess.EntityRefId);
                Assert.Equal(new[] { 0x43, 0, 0x09, 0x18, 0x0B, 9, radius, 0, 0x09, 0,
                    0x0B, 9, 0x20, 0, 0x1A, 0, 0x0D, 0x80, 1 }, document.Codes[235..254]);
                Assert.Equal(new[] { 0x30, 0xE0, 1, 0x1E, 0, 0xBD }, document.Codes[397..403]);
                Assert.Equal(new[] { 0x37, 0xB4, 0x02, 0xE7, 0xFF, 0x00, 0x00, 0xFF }, document.Codes[420..428]);
                Assert.Equal((420, 420, 153, 0), nextWait);
                AssertMapState(thresholdTaken: true);
                AssertNoTransitionOrDialogue(GameState.PlayerControlBits.ControlLocked);
                var jessController = Assert.IsType<CharacterControllerComponent>(jess.Controller);
                var linkedController = Assert.IsType<CharacterControllerComponent>(born.Controller);
                Assert.Equal((0, 0, 0, 0), (jess.ForceX, jess.ForceY, born.ForceX, born.ForceY));

                var start = Position(jess);
                var linkedStart = Position(born);
                var heroStart = Position(hero);
                Assert.Equal(((108d, 136d, 16d), (108d, 152d, 36d), (339.1875d, 222.875d, 16d)), (start, linkedStart, heroStart));
                Assert.Equal(((98d, 129d, 16d, 118d, 143d, 48d), (96d, 144d, 36d, 120d, 160d, 52d)), (Bounds(jess), Bounds(born)));
                Assert.Equal((true, true, 16 * one, 32 * one, 0, 0u),
                    (jessController.IsGrounded, linkedController.IsGrounded, jess.FloorHeight, born.FloorHeight, born.IsOnGround,
                        born.Flags & EntityFlags.Gravity));
                Assert.Equal((0, -53248, 0, -53248), (hero.ForceX, hero.ForceY, hero.FinalForceX, hero.FinalForceY));
                var walk = Assert.IsAssignableFrom<IReadOnlyDictionary<int, AnimSetEntry>>(jess.AnimSetsByAnim)[9];
                int speed = AnimationTables.OffsetXList[east] * walk.Speed;
                Assert.Equal(159744, speed);
                Assert.Equal(speed, speed >> (walk.Acceleration & 0xF));
                Assert.True(speed / (double)one * neutralBudget < radius);
                Assert.Equal(0, AnimationTables.OffsetYList[east]);
                int end = (int)Math.Ceiling(start.X + speed / (double)one * neutralBudget);
                var linkedGround = new HashSet<float>();
                ProbeActorBand(jess, end, onGround: true);
                ProbeActorBand(born, end, onGround: false);
                ProbeCorridor(heroStart.X, heroStart.Y + hero.FinalForceY / (double)one, allowReciprocal: false);
                ProbeCorridor(heroStart.X, heroStart.Y, allowReciprocal: false);
                Assert.Equal((231, start, linkedStart, heroStart), (arc.Frame, Position(jess), Position(born), Position(hero)));
                Assert.Equal(new[] { 16f, 32f }, linkedGround.Order());

                var actorSet = Actors().ToArray();
                var stableOtherActors = Actors().Where(actor => actor != jess && actor != born).Select(ActorState).ToArray();
                var stableLinkedState = ActorState(born);
                var jessFlags = (jess.Status, jess.Flags);
                var motionCounts = (jess.EntityBlockCount, jess.SlideCount, born.EntityBlockCount, born.SlideCount);
                (int Pc, int Marker, int AnchorX, int AnchorY, int Advance, EntityScriptProxy? Logic, double X, double Y) walkState = default;
                var returnTrace = new List<(int Pc, int Advance)>();
                (double X, double Y, double Z) linkedAtC = default;
                bool linkedRan = false;
                arc.Runner.TraceSink += entry =>
                {
                    if (entry.ProgramSlot == B && entry.CodeIndex == 239)
                    {
                        var pose = Position(jess);
                        walkState = (entry.State.CodeIndex, entry.State.Parameters[1], entry.State.Parameters[2], entry.State.Parameters[3],
                            entry.Size, hero.LogicEntity, pose.X, pose.Y);
                    }
                    if (entry.ProgramSlot == B && entry.CodeIndex is 422 or 397 or 427)
                    {
                        returnTrace.Add((entry.State.CodeIndex, entry.Size));
                    }
                    if (entry.ProgramSlot == C && entry.CodeIndex == 452)
                    {
                        linkedAtC = Position(born);
                        linkedRan = true;
                    }
                };
                int firstTrace = arc.Trace.Count;
                int neutral = 0;
                string? stopReason = null;
                while (neutral < neutralBudget && stopReason is null)
                {
                    neutral++;
                    stopReason = Step();
                }
                output.WriteLine($"Jess walk stop {stopReason ?? "budget"} after {neutral} neutrals, sample {arc.Frame}, wait {nextWait}, "
                    + $"hero {Position(hero)}, Jess {Position(jess)} dir/anim {jess.CurrentDirection:X}/{jess.CurrentAnimationId}, "
                    + $"linked {Position(born)}, grounds {jessController.IsGrounded}/{linkedController.IsGrounded}, linked floor {born.FloorHeight / one}.");
                Assert.Equal("competing wait exit", stopReason);
                Assert.Equal((28, 259, 173.8125d, 171d, 201),
                    (neutral, arc.Frame, Position(jess).X, Position(born).X, arc.Trace.Count - firstTrace));
                Assert.Equal((63, 65), ((int)(walkState.X - start.X), (int)(Position(jess).X - start.X)));
                Assert.Equal((east, 9u, false, z * one), (jess.CurrentDirection, jess.CurrentAnimationId, linkedController.IsGrounded, born.FloorHeight));
                Assert.Equal(((163.8125d, 129d, 16d, 183.8125d, 143d, 48d), (159d, 144d, 36d, 183d, 160d, 52d)),
                    (Bounds(jess), Bounds(born)));
                Assert.Empty(arc.SkippedOrExceeded);

                if (stop is ArrivalStop.JessTurn or ArrivalStop.JessSouth or ArrivalStop.JessMessage
                    or ArrivalStop.JessLastSouth or ArrivalStop.JessLinkedRemoval
                    or ArrivalStop.JessGloveMessage or ArrivalStop.JessGloveReturn
                    or ArrivalStop.JessPostGloveDelay or ArrivalStop.JessPostGloveMessage or ArrivalStop.JessBlockBirth)
                    MeasureJessTurn();

                void MeasureJessTurn()
                {
                    const int turnBudget = 72;
                    const uint south = 0;
                    var begin = Position(jess);
                    var linkedBegin = Position(born);
                    int stepsToEdge = (int)Math.Ceiling((start.X + radius - begin.X) / (speed / (double)one));
                    double edgePoseX = begin.X + stepsToEdge * speed / (double)one;
                    int acceleration = walk.Acceleration & 0xF;
                    int turnForceX = speed - (speed >> acceleration);
                    int turnForceY = (AnimationTables.OffsetYList[south] * walk.Speed) >> acceleration;
                    Assert.Equal(0, AnimationTables.OffsetXList[south]);
                    Assert.Equal((0x40u, 0x40u), (jessController.Settings.WalkabilityMask, linkedController.Settings.WalkabilityMask));
                    Assert.Equal((67, 337.125d, 0, 106496), (stepsToEdge, edgePoseX, turnForceX, turnForceY));
                    Assert.True(stepsToEdge + 1 <= turnBudget);
                    Assert.Equal((420, 420, 181, 2), nextWait);
                    Assert.Equal((0, 0, 0, 0), (hero.ForceX, hero.ForceY, hero.FinalForceX, hero.FinalForceY));
                    linkedGround.Clear();
                    ProbeActorBand(jess, (int)Math.Ceiling(edgePoseX), onGround: true);
                    ProbeActorBand(born, (int)Math.Ceiling(edgePoseX), onGround: false);
                    double proposedX = edgePoseX + turnForceX / (double)one;
                    double proposedY = begin.Y + turnForceY / (double)one;
                    ProbeActorBand(jess, (int)Math.Ceiling(proposedX), onGround: true,
                        toY: (int)Math.Ceiling(proposedY), fromX: (int)edgePoseX);
                    var jessBox = Bounds(jess);
                    var linkedBox = Bounds(born);
                    // The linked volume moves with the pre-physics pose, so compare both translated boxes.
                    Assert.Equal((true, 0.625d, 12d),
                        (edgePoseX + linkedBox.X0 - linkedBegin.X < proposedX + jessBox.X1 - begin.X
                            && edgePoseX + linkedBox.X1 - linkedBegin.X > proposedX + jessBox.X0 - begin.X,
                            proposedY + jessBox.Y1 - begin.Y - linkedBox.Y0, jessBox.Z1 - linkedBox.Z0));
                    Assert.Equal(new[] { 16f, 32f }, linkedGround.Order());
                    Assert.Equal((259, begin, heroStart), (arc.Frame, Position(jess), Position(hero)));

                    var jessOwner = Assert.IsType<CasaEngine.Framework.Scene.Entities.Entity>(jess.OwnerEntity);
                    bool detectsLinkedObstacle = false;
                    (int Pc, int Marker, int X, int Y, int Advance, uint Direction) southWait = default;
                    arc.Runner.TraceSink += entry =>
                    {
                        if (entry.ProgramSlot == B && entry.CodeIndex == 245)
                            southWait = (entry.State.CodeIndex, entry.State.Parameters[1], entry.State.Parameters[2], entry.State.Parameters[3],
                                entry.Size, jess.TargetDirection);
                        if (entry.ProgramSlot == C && entry.CodeIndex == 452 && walkState.Advance == 4)
                            detectsLinkedObstacle = probe.TryFindObstacle(jessOwner, new Vector3((float)proposedX, (float)proposedY, z), out var obstacle)
                                && ReferenceEquals(obstacle, born.OwnerEntity);
                    };
                    int firstTurnTrace = arc.Trace.Count;
                    int steps = 0;
                    string? boundary = null;
                    while (steps < turnBudget && boundary is null)
                    {
                        steps++;
                        int beforeCount = arc.Trace.Count;
                        var before = Position(jess);
                        var previousHero = Position(hero);
                        linkedRan = false;
                        breakPcs.Clear();
                        returnTrace.Clear();
                        arc.OneFrame(0.02f);

                        bool exit = walkState.Advance != 0;
                        var after = Position(jess);
                        var actorContact = jessController.LastContact;
                        bool contact = IsBlocked(jess, jessController) || IsBlocked(hero, controller) || IsBlocked(born, linkedController)
                            || (jess.EntityBlockCount, jess.SlideCount, born.EntityBlockCount, born.SlideCount) != motionCounts;
                        bool lostSupport = !jessController.IsGrounded || jess.IsOnGround != 1 || jess.PosZ != start.Z * one
                            || born.IsOnGround != 0 || born.PosZ != 36 * one || !controller.IsGrounded || hero.IsOnGround != 1;
                        bool interrupted = lostSupport || dialogue.IsOpen || serial != dialogue.OpenSerial || state.InteractLatchEntity is not null
                            || !actorSet.SequenceEqual(Actors()) || warp.HasPendingArrival || warp.IsTransitionInProgress
                            || state.PlayerControlFlags != GameState.PlayerControlBits.ControlLocked || state.IsWarpDisabled;
                        boundary = exit ? (contact ? "walk exit and contact" : "walk exit")
                            : contact ? "contact" : interrupted ? "interruption" : null;
                        if (boundary is not null)
                        {
                            output.WriteLine($"Jess sample {arc.Frame}, {boundary}: {before} -> {after}; desired H1/H2 "
                                + $"{actorContact.RequestedH1Amount}/{actorContact.RequestedH2Amount}, actual {actorContact.ActualH1Amount}/{actorContact.ActualH2Amount}, "
                                + $"adjusted {jess.ForceAdjusted}, obstacle {jess.XCollisionEntity?.EntityRefId}, "
                                + $"forces {jess.ForceX}/{jess.ForceY}, final {jess.FinalForceX}/{jess.FinalForceY}, walk {walkState}, south {southWait}; "
                                + $"linked C {linkedAtC} -> {Position(born)}, support {jess.IsOnGround}/{jess.FloorHeight}/{born.FloorHeight}.");
                            foreach (var instruction in arc.Trace.Skip(beforeCount))
                                output.WriteLine(instruction.ToString());
                        }
                        Assert.False(interrupted);
                        Assert.Equal((0u, 0u, 0u), (state.TickPad.ButtonsHold, state.TickPad.ButtonsJustPressed, state.TickPad.ButtonsReleased));
                        AssertMapState(thresholdTaken: true);
                        AssertNoTransitionOrDialogue(GameState.PlayerControlBits.ControlLocked);
                        Assert.Equal(stableOtherActors, Actors().Where(actor => actor != jess && actor != born).Select(ActorState));
                        Assert.Equal(Actors(), host.Collidables.Where(actor => actor != hero));
                        Assert.Equal((heroStart, 0, 0, 0, 0), (previousHero, hero.ForceX, hero.ForceY, hero.FinalForceX, hero.FinalForceY));
                        Assert.Equal(heroStart, Position(hero));
                        Assert.Equal((0f, 0f, 0f, 0f), Displacements(controller));
                        Assert.Equal((jessFlags, stableLinkedState with { Volume = Bounds(born) }), ((jess.Status, jess.Flags), ActorState(born)));
                        Assert.Equal((239, 239, 108 * one, 136 * one, exit ? 4 : 0, jess, before.X, before.Y), walkState);
                        Assert.Equal(exit, (int)Math.Abs(before.X - start.X) >= radius);
                        Assert.True(linkedRan);
                        Assert.Equal((before.X, before.Y + 16, before.Z + 20), linkedAtC);
                        Assert.Equal((Math.Truncate(linkedAtC.X), linkedAtC.Y, linkedAtC.Z), Position(born));
                        Assert.Equal((0f, 0f, 0f, 0f), Displacements(linkedController));
                        Assert.Equal((0, 0, 0, 0, 0), (born.ForceX, born.ForceY, born.FinalForceX, born.FinalForceY, born.IsOnGround));
                        Assert.Null(jess.PlatformEntity);
                        Assert.Null(born.PlatformEntity);
                        Assert.Empty(arc.SkippedOrExceeded);
                        if (boundary is null)
                        {
                            Assert.Equal((begin.X + steps * speed / (double)one, begin.Y, begin.Z), after);
                            Assert.Equal((speed, 0, speed, 0, east, 9u), (jess.ForceX, jess.ForceY, jess.FinalForceX, jess.FinalForceY,
                                jess.TargetDirection, jess.TargetAnimationId));
                            float eastStep = speed / (float)one;
                            Assert.Equal((eastStep, eastStep, 0f, 0f), Displacements(jessController));
                        }
                        if (steps == stepsToEdge)
                            Assert.Equal((334.6875d, 226, 337.125d, 229, false),
                                (before.X, (int)(before.X - start.X), after.X, (int)(after.X - start.X), exit));
                        int tick = arc.Frame - 1;
                        ArcInstruction[] expected =
                        [
                            new(tick, B, 140, 239, 0x0B, EventTraceKind.Implemented),
                            ..(exit ? new ArcInstruction[]
                            {
                                new(tick, B, 140, 243, 0x09, EventTraceKind.Implemented),
                                new(tick, B, 140, 245, 0x0B, EventTraceKind.Implemented),
                            } : []),
                            new(tick, B, 380, 387, 0xFF, EventTraceKind.End),
                            new(tick, B, 388, 427, 0xFF, EventTraceKind.End),
                            new(tick, B, 428, 451, 0xFF, EventTraceKind.End),
                            new(tick, C, 452, 462, 0x49, EventTraceKind.Implemented),
                            new(tick, C, 452, 452, 0x89, EventTraceKind.Implemented),
                            new(tick, C, 452, 461, 0x00, EventTraceKind.Break),
                        ];
                        Assert.Equal(expected, arc.Trace.Skip(beforeCount));
                        Assert.Equal(new[] { 462 }, breakPcs);
                    }
                    Assert.Equal((68, 327, 478), (steps, arc.Frame, arc.Trace.Count - firstTurnTrace));
                    Assert.Equal("walk exit and contact", boundary);
                    Assert.True(detectsLinkedObstacle);
                    Assert.Equal((245, 245, (int)(edgePoseX * one), 136 * one, 0, south), southWait);
                    Assert.Equal((337.125d, 137d, 16d), Position(jess));
                    Assert.Equal((337d, 152d, 36d), Position(born));
                    Assert.Equal(((327.125d, 130d, 16d, 347.125d, 144d, 48d), (325d, 144d, 36d, 349d, 160d, 52d)),
                        (Bounds(jess), Bounds(born)));
                    Assert.Equal((0f, 0f, 1.625f, 1f), Displacements(jessController));
                    Assert.Equal((0, 106496, 0, 106496, 0, south, south, 9u, z * one),
                        (jess.ForceX, jess.ForceY, jess.FinalForceX, jess.FinalForceY, jess.ForceAdjusted, jess.CurrentDirection,
                            jess.TargetDirection, jess.CurrentAnimationId, jess.FloorHeight));
                    Assert.Same(born, jess.XCollisionEntity);
                    Assert.Same(born.OwnerEntity, jessController.LastContact.H2Obstacle);
                    Assert.True(jessController.LastContact.H2Curtailed);
                    Assert.False(jessController.LastContact.H1Curtailed);
                    Assert.Equal(0, born.ForceAdjusted);
                    Assert.Equal(z * one, born.FloorHeight);
                    Assert.False(linkedController.IsGrounded);

                    if (stop is ArrivalStop.JessSouth or ArrivalStop.JessMessage or ArrivalStop.JessLastSouth
                        or ArrivalStop.JessLinkedRemoval or ArrivalStop.JessGloveMessage or ArrivalStop.JessGloveReturn
                        or ArrivalStop.JessPostGloveDelay or ArrivalStop.JessPostGloveMessage or ArrivalStop.JessBlockBirth)
                        MeasureJessSouth(turnForceY);
                }

                void MeasureJessSouth(int forceSouth)
                {
                    const int southBudget = 40, southRadius = 32;
                    const uint locked = GameState.PlayerControlBits.ControlLocked, message = GameState.PlayerControlBits.MessageBox;
                    var resume = Position(jess);
                    var linkedResume = Position(born);
                    Assert.Equal(new[] { 0x0B, 9, southRadius, 0, 0x1A, 0, 0x0D, 0x80, 1, 0x39, 0x0B, 1, 0x10, 0 },
                        document.Codes[245..259]);
                    Assert.Equal((327, (337.125d, 137d, 16d), (337d, 152d, 36d)), (arc.Frame, resume, linkedResume));
                    AssertNoTransitionOrDialogue(locked);
                    AssertMapState(thresholdTaken: true);
                    var mapDialogue = Assert.IsType<DialogueAsset>(arc.Runner.MapDialogueAsset);
                    const string lineId = "line:M249_S000_p0";
                    Assert.True(mapDialogue.TryGetLineText(lineId, out var rawPage), $"Missing {lineId}.");
                    string firstPage = DialogueCapturePresenter.ToFont3Text(YarnLineTextParser.Parse(rawPage));

                    const int startY = 136;
                    int targetY = startY + southRadius;
                    int sweepY = (int)Math.Ceiling(targetY + forceSouth / (double)one);
                    var jessBox = Bounds(jess);
                    var linkedBox = Bounds(born);
                    Assert.Equal((1d, 0.625d),
                        (linkedBox.Y0 + 1 - jessBox.Y1, jessBox.Y1 + forceSouth / (double)one - (linkedBox.Y0 + 1)));
                    linkedGround.Clear();
                    ProbeActorBand(jess, (int)Math.Ceiling(resume.X), onGround: true, toY: sweepY, movingPeer: born);
                    ProbeActorBand(born, (int)Math.Ceiling(resume.X), onGround: false, toY: sweepY + 16, movingPeer: jess);
                    Assert.Equal(new[] { 16f }, linkedGround.Order());
                    Assert.Equal((327, resume, linkedResume, heroStart), (arc.Frame, Position(jess), Position(born), Position(hero)));

                    (int Pc, int Marker, int X, int Y, int Advance, int Adjusted, EntityScriptProxy? Logic) southWalk = default;
                    (int Pc, int Advance, EntityScriptProxy? Logic, uint Animation) messageWait = default;
                    arc.Runner.TraceSink += entry =>
                    {
                        if (entry.ProgramSlot != B)
                            return;
                        if (entry.CodeIndex == 245)
                            southWalk = (entry.State.CodeIndex, entry.State.Parameters[1], entry.State.Parameters[2], entry.State.Parameters[3],
                                entry.Size, jess.ForceAdjusted, hero.LogicEntity);
                        if (entry.CodeIndex == 254)
                            messageWait = (entry.State.CodeIndex, entry.Size, hero.LogicEntity, jess.TargetAnimationId);
                    };
                    int startTrace = arc.Trace.Count;
                    int steps = 0;
                    string? boundary = null;
                    while (steps < southBudget && boundary is null)
                    {
                        steps++;
                        int beforeCount = arc.Trace.Count;
                        var before = Position(jess);
                        int preAdjusted = jess.ForceAdjusted;
                        linkedRan = false;
                        breakPcs.Clear();
                        arc.OneFrame(0.02f);

                        bool exit = southWalk.Advance != 0;
                        var after = Position(jess);
                        var report = jessController.LastContact;
                        bool linkedContact = report.H2Curtailed && ReferenceEquals(report.H2Obstacle, born.OwnerEntity)
                            && ReferenceEquals(jess.XCollisionEntity, born);
                        bool unexpectedContact = (IsBlocked(jess, jessController) && !linkedContact)
                            || report.H1Curtailed || report.SweepHit || report.WalkMeshObstacles.Count != 0
                            || IsBlocked(hero, controller) || IsBlocked(born, linkedController);
                        bool lostSupport = !jessController.IsGrounded || jess.IsOnGround != 1 || jess.FloorHeight != z * one
                            || after.Z != z || born.IsOnGround != 0 || born.PosZ != 36 * one
                            || !controller.IsGrounded || hero.IsOnGround != 1;
                        bool unexpectedWorld = !actorSet.SequenceEqual(Actors()) || warp.HasPendingArrival || warp.IsTransitionInProgress
                            || warp.PendingWorldPathForTests is not null || state.IsWarpDisabled || state.InteractLatchEntity is not null
                            || state.PlayerControlFlags != (exit ? locked | message : locked);
                        bool opened = dialogue.IsOpen || serial != dialogue.OpenSerial;
                        boundary = exit ? "walk exit" : lostSupport ? "support" : unexpectedContact ? "obstacle"
                            : after.Y <= before.Y ? "no progress" : opened ? "dialogue" : unexpectedWorld ? "world changed" : null;
                        if (steps == 1 || before.Y == targetY - 1 || boundary is not null)
                        {
                            output.WriteLine($"Jess sample {arc.Frame}, {boundary ?? "progress"}: {before} -> {after}; H1/H2 {Displacements(jessController)}; "
                                + $"H2 record {(report.H2Obstacle?.GameplayProxy as EntityScriptProxy)?.EntityRefId}, XCollision {jess.XCollisionEntity?.EntityRefId}, "
                                + $"adjusted {preAdjusted}/{jess.ForceAdjusted}, force {jess.ForceX}/{jess.ForceY}, final {jess.FinalForceX}/{jess.FinalForceY}; "
                                + $"C ran {linkedRan} {linkedAtC} -> {Position(born)}, B {southWalk}, wait {messageWait}; "
                                + $"animation {jess.CurrentAnimationId}/{jess.TargetAnimationId}, control {state.PlayerControlFlags:X}.");
                            foreach (var instruction in arc.Trace.Skip(beforeCount))
                                output.WriteLine(instruction.ToString());
                        }

                        Assert.False(lostSupport);
                        Assert.False(unexpectedContact);
                        Assert.False(unexpectedWorld);
                        Assert.Equal(exit, opened);
                        Assert.Equal((0u, 0u, 0u), (state.TickPad.ButtonsHold, state.TickPad.ButtonsJustPressed, state.TickPad.ButtonsReleased));
                        AssertMapState(thresholdTaken: true);
                        Assert.Equal(stableOtherActors, Actors().Where(actor => actor != jess && actor != born).Select(ActorState));
                        Assert.Equal(Actors(), host.Collidables.Where(actor => actor != hero));
                        Assert.Equal((heroStart, 0, 0, 0, 0), (Position(hero), hero.ForceX, hero.ForceY, hero.FinalForceX, hero.FinalForceY));
                        Assert.Equal((0f, 0f, 0f, 0f), Displacements(controller));
                        Assert.Equal((jessFlags, stableLinkedState with { Volume = Bounds(born) }), ((jess.Status, jess.Flags), ActorState(born)));
                        Assert.Equal((245, 245, (int)(resume.X * one), startY * one, exit ? 4 : 0, 0, jess), southWalk);
                        Assert.Equal((0, 0), (preAdjusted, jess.ForceAdjusted));
                        Assert.Equal(exit, (int)(before.Y - startY) >= southRadius);
                        Assert.True(linkedContact);
                        Assert.Equal((resume.X, before.Y + 1, resume.Z), after);
                        Assert.Equal((0f, 0f, 1.625f, 1f), Displacements(jessController));
                        Assert.Equal((0, forceSouth, 0, forceSouth), (jess.ForceX, jess.ForceY, jess.FinalForceX, jess.FinalForceY));
                        Assert.Equal((0u, 0u, exit ? 0u : 9u), (jess.CurrentDirection, jess.TargetDirection, jess.TargetAnimationId));
                        Assert.True(linkedRan);
                        Assert.Equal((before.X, before.Y + 16, before.Z + 20), linkedAtC);
                        Assert.Equal((Math.Truncate(linkedAtC.X), Math.Truncate(linkedAtC.Y), linkedAtC.Z), Position(born));
                        Assert.Equal(Bounds(jess).Y1, Bounds(born).Y0);
                        Assert.Equal((0f, 0f, 0f, 0f), Displacements(linkedController));
                        Assert.Equal((0, 0, 0, 0, 0, z * one, false), (born.ForceX, born.ForceY, born.FinalForceX, born.FinalForceY, born.IsOnGround,
                            born.FloorHeight, linkedController.IsGrounded));
                        Assert.Null(jess.PlatformEntity);
                        Assert.Null(born.PlatformEntity);
                        Assert.Empty(arc.SkippedOrExceeded);
                        int tick = arc.Frame - 1;
                        ArcInstruction[] expected =
                        [
                            new(tick, B, 140, 245, 0x0B, EventTraceKind.Implemented),
                            ..(exit ? new ArcInstruction[]
                            {
                                new(tick, B, 140, 249, 0x1A, EventTraceKind.Implemented),
                                new(tick, B, 140, 251, 0x0D, EventTraceKind.Implemented),
                                new(tick, B, 140, 254, 0x39, EventTraceKind.Implemented),
                            } : []),
                            new(tick, B, 380, 387, 0xFF, EventTraceKind.End),
                            new(tick, B, 388, 427, 0xFF, EventTraceKind.End),
                            new(tick, B, 428, 451, 0xFF, EventTraceKind.End),
                            new(tick, C, 452, 462, 0x49, EventTraceKind.Implemented),
                            new(tick, C, 452, 452, 0x89, EventTraceKind.Implemented),
                            new(tick, C, 452, 461, 0x00, EventTraceKind.Break),
                        ];
                        Assert.Equal(expected, arc.Trace.Skip(beforeCount));
                        Assert.Equal(new[] { 462 }, breakPcs);
                    }
                    Assert.Equal("walk exit", boundary);
                    Assert.Equal((32, 359, 227), (steps, arc.Frame, arc.Trace.Count - startTrace));
                    Assert.Equal((254, 0, jess, 0u), messageWait);
                    Assert.Equal((true, serial + 1, false, 0, 2),
                        (dialogue.IsOpen, dialogue.OpenSerial, dialogue.IsAwaitingChoice, dialogue.PageIndexForTests, dialogue.PageCountForTests));
                    Assert.True(firstPage == dialogue.CurrentLineForTests?.Text, "Unexpected first page for M249_S000.");
                    Assert.Equal(((337.125d, 169d, 16d), (337d, 184d, 36d)), (Position(jess), Position(born)));
                    Assert.Equal(((327.125d, 162d, 16d, 347.125d, 176d, 48d), (325d, 176d, 36d, 349d, 192d, 52d)),
                        (Bounds(jess), Bounds(born)));
                    if (stop is ArrivalStop.JessMessage or ArrivalStop.JessLastSouth or ArrivalStop.JessLinkedRemoval
                        or ArrivalStop.JessGloveMessage or ArrivalStop.JessGloveReturn
                        or ArrivalStop.JessPostGloveDelay or ArrivalStop.JessPostGloveMessage or ArrivalStop.JessBlockBirth)
                        MeasureJessMessage(mapDialogue);
                }

                void MeasureJessMessage(DialogueAsset asset)
                {
                    const int openedAt = 359, slideTicks = 18, stepTicks = 4, scrollTicks = 8, scrollWaitTicks = 10;
                    const uint locked = GameState.PlayerControlBits.ControlLocked, message = locked | GameState.PlayerControlBits.MessageBox;
                    Assert.Equal(new[] { 0x39, 0x0B, 1, 16, 0, 0x1A, 0, 0, 0x2E, 5, 0x78, 0xA8, 0 },
                        document.Codes[254..267]);
                    var box = dialogue.Box;
                    Assert.Equal((openedAt, message, "slide-in", 3, 3, 3, 3),
                        (arc.Frame, state.PlayerControlFlags, box.Phase, box.TextFlags, box.ScrollMode, box.CloseMode, dialogue.CloseMaskForTests));
                    var pages = Enumerable.Range(0, 2).Select(index =>
                    {
                        string id = $"line:M249_S000_p{index}";
                        Assert.True(asset.TryGetLineText(id, out var rawPage), $"Missing {id}.");
                        var page = YarnLineTextParser.Parse(rawPage);
                        var tokens = DialogueDirector.Tokenize(page);
                        Assert.All(tokens, token => Assert.True(token.Kind is DialogueTokenKind.Character or DialogueTokenKind.MarkedGlyph
                            or DialogueTokenKind.NewLine or DialogueTokenKind.Voice));
                        int breaks = tokens.Count(token => token.Kind == DialogueTokenKind.NewLine);
                        int glyphs = tokens.Count(token => token.Kind is DialogueTokenKind.Character or DialogueTokenKind.MarkedGlyph);
                        int bound = (glyphs + breaks + 1) * stepTicks + (breaks + 1) * (scrollWaitTicks + scrollTicks);
                        return (Page: DialogueCapturePresenter.ToFont3Text(page), Glyphs: glyphs, Breaks: breaks, Bound: bound,
                            Voices: tokens.Count(token => token.Kind == DialogueTokenKind.Voice),
                            Marked: tokens.Count(token => token.Kind == DialogueTokenKind.MarkedGlyph));
                    }).ToArray();
                    int padBudget = 2 * slideTicks + pages.Sum(page => page.Bound) + 4 + 1;
                    Assert.Equal(new[] { (83, 2, 1, 0, 398), (65, 2, 0, 1, 326) },
                        pages.Select(page => (page.Glyphs, page.Breaks, page.Voices, page.Marked, page.Bound)));
                    Assert.Equal(765, padBudget);
                    output.WriteLine($"Pad budget at 50 Hz: {padBudget}; pages "
                        + string.Join("; ", pages.Select(page => (page.Glyphs, page.Breaks, page.Voices, page.Marked, page.Bound))));
                    var jessPhaseStart = Position(jess);
                    var linkedIdlePose = (337d, 185d, 36d);
                    linkedGround.Clear();
                    var nextWalk = Assert.IsAssignableFrom<IReadOnlyDictionary<int, AnimSetEntry>>(jess.AnimSetsByAnim)[1];
                    double firstSouthStep = AnimationTables.OffsetYList[0] * nextWalk.Speed / (double)one;
                    Assert.Equal(1d, firstSouthStep);
                    int sweepEnd = (int)Math.Ceiling(jessPhaseStart.Y + Math.Max(0, jess.FinalForceY) / (double)one + firstSouthStep);
                    ProbeActorBand(jess, (int)Math.Ceiling(jessPhaseStart.X), onGround: true, toY: sweepEnd, movingPeer: born);
                    ProbeActorBand(born, (int)Math.Ceiling(jessPhaseStart.X), onGround: false, toY: sweepEnd + 16, movingPeer: jess);
                    Assert.Equal(new[] { 16f }, linkedGround.Order());

                    (int Pc, int Advance, bool Open, uint Control) releaseWait = default;
                    (int Pc, int Marker, int X, int Y, int Advance, uint Direction, uint Animation) nextSouthWait = default;
                    arc.Runner.TraceSink += entry =>
                    {
                        if (entry.ProgramSlot != B)
                            return;
                        if (entry.CodeIndex == 254)
                            releaseWait = (entry.State.CodeIndex, entry.Size, dialogue.IsOpen, state.PlayerControlFlags);
                        if (entry.CodeIndex == 255)
                            nextSouthWait = (entry.State.CodeIndex, entry.State.Parameters[1], entry.State.Parameters[2], entry.State.Parameters[3],
                                entry.Size, jess.TargetDirection, jess.TargetAnimationId);
                    };
                    int closedAt = 0, resumedAt = 0, glyphTotal = box.GlyphCount, edges = 0;
                    int firstTrace = arc.Trace.Count;
                    for (int pageIndex = 0; pageIndex < pages.Length; pageIndex++)
                    {
                        var page = pages[pageIndex];
                        Assert.Equal(pageIndex, dialogue.PageIndexForTests);
                        Assert.True(page.Page == dialogue.CurrentLineForTests?.Text, $"Unexpected page {pageIndex}.");
                        int firstGlyph = 0, lastGlyph = 0, waitPasses = 0, scrollPasses = 0, openSlidePasses = 0;
                        int limit = arc.Frame + page.Bound + (pageIndex == 0 ? slideTicks : 0);
                        while (!box.IsWaitingForPress && arc.Frame < limit)
                        {
                            int previousGlyphs = box.GlyphCount;
                            string phase = box.Phase;
                            Advance();
                            Assert.Equal(pageIndex, dialogue.PageIndexForTests);
                            Assert.InRange(box.GlyphCount - previousGlyphs, 0, 1);
                            if (phase == "slide-in")
                                openSlidePasses++;
                            if (phase == "scroll-wait" && box.ScrollPixels == 0)
                                waitPasses++;
                            if (box.ScrollPixels > 0)
                                scrollPasses++;
                            if (box.GlyphCount > previousGlyphs)
                            {
                                if (firstGlyph == 0)
                                    firstGlyph = arc.Frame;
                                lastGlyph = arc.Frame;
                            }
                        }
                        glyphTotal += page.Glyphs;
                        Assert.Equal(glyphTotal, box.GlyphCount);
                        Assert.True(box.IsWaitingForPress);
                        Assert.Equal(pageIndex == 1, box.IsTypingDone);
                        Assert.Equal(pageIndex == 1 ? "typed" : "wait-A", box.Phase);
                        int ready = arc.Frame;
                        Advance(PadState.Square);
                        Assert.Equal(pageIndex, dialogue.PageIndexForTests);
                        Assert.False(box.IsClosing);
                        int edge = arc.Frame;
                        Advance();
                        Assert.Equal(1, dialogue.PageIndexForTests);
                        Assert.Equal(pageIndex == 1, box.IsClosing);
                        Assert.Equal(glyphTotal, box.GlyphCount);
                        Assert.Equal(pageIndex == 0 ? (18, 378, 714, 0, 0, 718, 719, 720) : (0, 732, 1009, 18, 24, 1034, 1035, 1036),
                            (openSlidePasses, firstGlyph, lastGlyph, waitPasses, scrollPasses, ready, edge, arc.Frame));
                        output.WriteLine($"Page {pageIndex}: open slide {openSlidePasses}, first/last glyph {firstGlyph}/{lastGlyph}, "
                            + $"scroll waiting/moving {waitPasses}/{scrollPasses}, ready/edge/accepted {ready}/{edge}/{arc.Frame}, phase {box.Phase}.");
                    }
                    int closingStarted = arc.Frame;
                    while (resumedAt == 0 && arc.Frame < openedAt + padBudget)
                        Advance();
                    Assert.Equal((2, 1054, 1054, 4866), (edges, closedAt, resumedAt, arc.Trace.Count - firstTrace));
                    Assert.Equal(closingStarted + slideTicks, closedAt);
                    Assert.Equal((254, 1, false, locked), releaseWait);
                    Assert.Equal((255, 255, (int)(jessPhaseStart.X * one), (int)(jessPhaseStart.Y * one), 0, 0u, 1u), nextSouthWait);
                    output.WriteLine($"Close trigger {closingStarted}, release {closedAt}, B resume {resumedAt}; "
                        + $"first south speed {firstSouthStep}, added trace {arc.Trace.Count - firstTrace}.");
                    if (stop is ArrivalStop.JessLastSouth or ArrivalStop.JessLinkedRemoval
                        or ArrivalStop.JessGloveMessage or ArrivalStop.JessGloveReturn
                        or ArrivalStop.JessPostGloveDelay or ArrivalStop.JessPostGloveMessage or ArrivalStop.JessBlockBirth)
                        MeasureJessLastSouth(firstSouthStep);

                    void Advance(uint press = 0)
                    {
                        Assert.True(arc.Frame < openedAt + padBudget, "Dialogue exceeded the precomputed pad budget.");
                        Assert.Equal(0, resumedAt);
                        bool wasOpen = dialogue.IsOpen;
                        uint held = state.TickPad.ButtonsHold;
                        var before = Position(jess);
                        var previousObstacle = jess.XCollisionEntity;
                        int traceStart = arc.Trace.Count, pass = dialogue.PassCountForTests;
                        linkedRan = false;
                        breakPcs.Clear();
                        if (press == PadState.Square)
                        {
                            Assert.True(box.IsWaitingForPress);
                            Assert.Equal(0u, held);
                            edges++;
                            arc.Press(press, 0.02f);
                        }
                        else
                        {
                            Assert.Equal(0u, press);
                            arc.OneFrame(0.02f);
                        }
                        if (wasOpen && !dialogue.IsOpen)
                            closedAt = arc.Frame;
                        if (releaseWait.Advance != 0)
                            resumedAt = arc.Frame;
                        if (arc.Frame <= openedAt + 3 || resumedAt != 0)
                        {
                            output.WriteLine($"Sample {arc.Frame}: Jess {before} -> {Position(jess)}, force {jess.ForceX}/{jess.ForceY}, "
                                + $"final {jess.FinalForceX}/{jess.FinalForceY}; H1/H2 {Displacements(jessController)}, "
                                + $"owner {jess.XCollisionEntity?.EntityRefId}, adjusted {jess.ForceAdjusted}, "
                                + $"current/target animation {jess.CurrentAnimationId}/{jess.TargetAnimationId}, "
                                + $"C {linkedAtC} -> {Position(born)}, B {releaseWait}/{nextSouthWait}.");
                        }
                        Assert.Equal(pass + 1, dialogue.PassCountForTests);
                        Assert.Equal((press, press, press == 0 ? held : 0), (state.TickPad.ButtonsHold, state.TickPad.ButtonsJustPressed,
                            state.TickPad.ButtonsReleased));
                        Assert.Equal((serial + 1, false, dialogue.IsOpen ? message : locked),
                            (dialogue.OpenSerial, dialogue.IsAwaitingChoice, state.PlayerControlFlags));
                        Assert.Equal((254, resumedAt == 0 ? 0 : 1, dialogue.IsOpen, state.PlayerControlFlags), releaseWait);
                        AssertMapState(thresholdTaken: true);
                        Assert.Equal((false, false, false), (warp.HasPendingArrival, warp.IsTransitionInProgress, state.IsWarpDisabled));
                        Assert.Null(warp.PendingWorldPathForTests);
                        Assert.Null(state.InteractLatchEntity);
                        Assert.Equal(actorSet, Actors());
                        Assert.Equal(stableOtherActors, Actors().Where(actor => actor != jess && actor != born).Select(ActorState));
                        Assert.Equal(Actors(), host.Collidables.Where(actor => actor != hero));
                        Assert.Equal((heroStart, 0, 0, 0, 0), (Position(hero), hero.ForceX, hero.ForceY, hero.FinalForceX, hero.FinalForceY));
                        Assert.Equal((0f, 0f, 0f, 0f), Displacements(controller));
                        Assert.Equal((jessPhaseStart, 0, 0, 0, 0), (Position(jess), jess.ForceX, jess.ForceY, jess.FinalForceX, jess.FinalForceY));
                        Assert.Equal((0f, 0f, 0f, 0f), Displacements(jessController));
                        Assert.Equal(arc.Frame == openedAt + 1 ? born : null, previousObstacle);
                        Assert.False(IsBlocked(jess, jessController));
                        Assert.False(IsBlocked(born, linkedController));
                        Assert.Equal((0u, 0u, resumedAt == 0 ? 0u : 1u, resumedAt == 0 ? 0u : 1u),
                            (jess.CurrentDirection, jess.TargetDirection, jess.CurrentAnimationId, jess.TargetAnimationId));
                        Assert.Equal((jessFlags, stableLinkedState with { Volume = Bounds(born) }), ((jess.Status, jess.Flags), ActorState(born)));
                        Assert.True(linkedRan);
                        Assert.Equal((before.X, before.Y + 16, before.Z + 20), linkedAtC);
                        Assert.Equal((linkedIdlePose, 0, 0, 0, 0), (Position(born), born.ForceX, born.ForceY, born.FinalForceX, born.FinalForceY));
                        Assert.Equal((0f, 0f, 0f, 0f), Displacements(linkedController));
                        Assert.Equal((z * one, 1, z * one, 1, z * one, 0), (hero.FloorHeight, hero.IsOnGround,
                            jess.FloorHeight, jess.IsOnGround, born.FloorHeight, born.IsOnGround));
                        Assert.True(jessController.IsGrounded);
                        Assert.Null(jess.PlatformEntity);
                        Assert.Null(born.PlatformEntity);
                        Assert.Empty(arc.SkippedOrExceeded);
                        int tick = arc.Frame - 1;
                        ArcInstruction[] expected =
                        [
                            new(tick, B, 140, 254, 0x39, EventTraceKind.Implemented),
                            ..(resumedAt != 0 ? new ArcInstruction[] { new(tick, B, 140, 255, 0x0B, EventTraceKind.Implemented) } : []),
                            new(tick, B, 380, 387, 0xFF, EventTraceKind.End),
                            new(tick, B, 388, 427, 0xFF, EventTraceKind.End),
                            new(tick, B, 428, 451, 0xFF, EventTraceKind.End),
                            new(tick, C, 452, 462, 0x49, EventTraceKind.Implemented),
                            new(tick, C, 452, 452, 0x89, EventTraceKind.Implemented),
                            new(tick, C, 452, 461, 0x00, EventTraceKind.Break),
                        ];
                        Assert.Equal(expected, arc.Trace.Skip(traceStart));
                        Assert.Equal(new[] { 462 }, breakPcs);
                    }
                }

                void MeasureJessLastSouth(double southStep)
                {
                    const int neutralLimit = 22, distance = 16;
                    const uint locked = GameState.PlayerControlBits.ControlLocked;
                    Assert.Equal(new[] { 0x0B, 1, distance, 0, 0x1A, 0, 0, 0x2E, 5 }, document.Codes[255..264]);
                    var origin = Position(jess);
                    var linkedOrigin = Position(born);
                    Assert.Equal((1054, (337.125d, 169d, 16d), (337d, 185d, 36d), false, serial + 1, locked),
                        (arc.Frame, origin, linkedOrigin, dialogue.IsOpen, dialogue.OpenSerial, state.PlayerControlFlags));
                    Assert.Equal((0, 0, 0, 0, 0u, 1u), (jess.ForceX, jess.ForceY, jess.FinalForceX, jess.FinalForceY,
                        jess.TargetDirection, jess.TargetAnimationId));
                    Assert.Equal((0x40u, 0x40u), (jessController.Settings.WalkabilityMask, linkedController.Settings.WalkabilityMask));
                    Assert.Equal(1d, southStep);
                    // Bound both the overshoot at the crossing and the next tick's movement before the stop.
                    int sweepEnd = (int)Math.Ceiling(origin.Y + distance + 2 * southStep);
                    linkedGround.Clear();
                    ProbeActorBand(jess, (int)Math.Ceiling(origin.X), onGround: true, toY: sweepEnd, movingPeer: born);
                    ProbeActorBand(born, (int)Math.Ceiling(origin.X), onGround: false, toY: sweepEnd + 16, movingPeer: jess);
                    Assert.Equal(new[] { 16f }, linkedGround.Order());
                    Assert.Equal((1054, origin, linkedOrigin, heroStart), (arc.Frame, Position(jess), Position(born), Position(hero)));
                    AssertMapState(thresholdTaken: true);

                    (int Pc, int Marker, int X, int Y, int Advance, int Adjusted, EntityScriptProxy? Logic) wait = default;
                    arc.Runner.TraceSink += entry =>
                    {
                        if (entry.ProgramSlot == B && entry.CodeIndex == 255)
                            wait = (entry.State.CodeIndex, entry.State.Parameters[1], entry.State.Parameters[2], entry.State.Parameters[3],
                                entry.Size, jess.ForceAdjusted, hero.LogicEntity);
                    };
                    int steps = 0, firstPhysical = 0, geometric = 0, firstTrace = arc.Trace.Count;
                    string? boundary = null;
                    while (steps < neutralLimit && boundary is null)
                    {
                        steps++;
                        int beforeCount = arc.Trace.Count, previousAdjusted = jess.ForceAdjusted;
                        var before = Position(jess);
                        linkedRan = false;
                        breakPcs.Clear();
                        arc.OneFrame(0.02f);

                        bool exit = wait.Advance != 0;
                        var after = Position(jess);
                        var report = jessController.LastContact;
                        double move = after.Y - before.Y;
                        bool linkedContact = report.H2Curtailed && ReferenceEquals(report.H2Obstacle, born.OwnerEntity)
                            && ReferenceEquals(jess.XCollisionEntity, born);
                        bool badContact = report.H1Curtailed || report.SweepHit || report.WalkMeshObstacles.Count != 0
                            || IsBlocked(hero, controller) || IsBlocked(born, linkedController)
                            || (IsBlocked(jess, jessController) && (!linkedContact || move <= 0))
                            || (!exit && report.RequestedH2Amount > 0 && move <= 0);
                        bool unexpected = !jessController.IsGrounded || jess.IsOnGround != 1 || jess.FloorHeight != z * one
                            || after.Z != z || !controller.IsGrounded || hero.IsOnGround != 1 || born.IsOnGround != 0 || born.PosZ != 36 * one
                            || dialogue.IsOpen || serial + 1 != dialogue.OpenSerial || state.InteractLatchEntity is not null
                            || !actorSet.SequenceEqual(Actors()) || warp.HasPendingArrival || warp.IsTransitionInProgress
                            || warp.PendingWorldPathForTests is not null || state.IsWarpDisabled || state.PlayerControlFlags != locked;
                        boundary = exit ? "walk exit" : badContact ? "block or obstacle" : unexpected ? "interruption" : null;
                        if (firstPhysical == 0 && move > 0)
                            firstPhysical = arc.Frame;
                        if (geometric == 0 && after.Y >= origin.Y + distance)
                            geometric = arc.Frame;
                        if (steps <= 2 || arc.Frame == geometric || boundary is not null)
                        {
                            output.WriteLine($"Jess sample {arc.Frame}, {boundary ?? "progress"}: {before} -> {after}; "
                                + $"H1/H2 {Displacements(jessController)}, force {jess.ForceX}/{jess.ForceY}, final {jess.FinalForceX}/{jess.FinalForceY}, "
                                + $"ForceAdjusted {previousAdjusted}/{jess.ForceAdjusted}, owner {jess.XCollisionEntity?.EntityRefId}, "
                                + $"current/target animation {jess.CurrentAnimationId}/{jess.TargetAnimationId}, "
                                + $"C {linkedAtC} -> {Position(born)}, B {wait}.");
                        }
                        Assert.False(badContact);
                        Assert.False(unexpected);
                        Assert.Equal((0u, 0u, 0u), (state.TickPad.ButtonsHold, state.TickPad.ButtonsJustPressed, state.TickPad.ButtonsReleased));
                        AssertMapState(thresholdTaken: true);
                        Assert.Equal(stableOtherActors, Actors().Where(actor => actor != jess && actor != born).Select(ActorState));
                        Assert.Equal(Actors(), host.Collidables.Where(actor => actor != hero));
                        Assert.Equal((heroStart, 0, 0, 0, 0), (Position(hero), hero.ForceX, hero.ForceY, hero.FinalForceX, hero.FinalForceY));
                        Assert.Equal((0f, 0f, 0f, 0f), Displacements(controller));
                        Assert.Equal((jessFlags, stableLinkedState with { Volume = Bounds(born) }), ((jess.Status, jess.Flags), ActorState(born)));
                        Assert.Equal((255, 255, (int)(origin.X * one), (int)(origin.Y * one), exit ? 4 : 0, previousAdjusted, jess), wait);
                        Assert.Equal(exit, (int)(before.Y - origin.Y) >= distance);
                        Assert.Equal((origin.X, origin.Z), (after.X, after.Z));
                        float step = steps == 1 ? 0.5f : 1f;
                        int force = (int)(step * one);
                        Assert.Equal((origin.Y + steps - 0.5d, 0, force, 0, force),
                            (after.Y, jess.ForceX, jess.ForceY, jess.FinalForceX, jess.FinalForceY));
                        Assert.Equal((0f, 0f, step, step), Displacements(jessController));
                        Assert.Equal((0, 0), (previousAdjusted, jess.ForceAdjusted));
                        Assert.Null(jess.XCollisionEntity);
                        Assert.Null(report.H2Obstacle);
                        Assert.Equal((0u, 0u, exit ? 0u : 1u, exit ? 0u : 1u),
                            (jess.CurrentDirection, jess.TargetDirection, jess.CurrentAnimationId, jess.TargetAnimationId));
                        Assert.True(linkedRan);
                        Assert.Equal((before.X, before.Y + 16, before.Z + 20), linkedAtC);
                        Assert.Equal((Math.Truncate(linkedAtC.X), Math.Truncate(linkedAtC.Y), linkedAtC.Z), Position(born));
                        Assert.Equal((0f, 0f, 0f, 0f), Displacements(linkedController));
                        Assert.Equal((0, 0, 0, 0, z * one, false),
                            (born.ForceX, born.ForceY, born.FinalForceX, born.FinalForceY, born.FloorHeight, linkedController.IsGrounded));
                        Assert.Null(jess.PlatformEntity);
                        Assert.Null(born.PlatformEntity);
                        Assert.Empty(arc.SkippedOrExceeded);
                        int tick = arc.Frame - 1;
                        ArcInstruction[] expected =
                        [
                            new(tick, B, 140, 255, 0x0B, EventTraceKind.Implemented),
                            ..(exit ? new ArcInstruction[]
                            {
                                new(tick, B, 140, 259, 0x1A, EventTraceKind.Implemented),
                                new(tick, B, 140, 261, 0x00, EventTraceKind.Break),
                            } : []),
                            new(tick, B, 380, 387, 0xFF, EventTraceKind.End),
                            new(tick, B, 388, 427, 0xFF, EventTraceKind.End),
                            new(tick, B, 428, 451, 0xFF, EventTraceKind.End),
                            new(tick, C, 452, 462, 0x49, EventTraceKind.Implemented),
                            new(tick, C, 452, 452, 0x89, EventTraceKind.Implemented),
                            new(tick, C, 452, 461, 0x00, EventTraceKind.Break),
                        ];
                        Assert.Equal(expected, arc.Trace.Skip(beforeCount));
                        Assert.Equal(exit ? new[] { 262, 462 } : [462], breakPcs);
                    }
                    Assert.Equal("walk exit", boundary);
                    Assert.Equal((18, 1055, 1071, 1072, 128), (steps, firstPhysical, geometric, arc.Frame, arc.Trace.Count - firstTrace));
                    Assert.Equal(((337.125d, 186.5d, 16d), (337d, 201d, 36d)), (Position(jess), Position(born)));
                    Assert.Equal(((327.125d, 179.5d, 16d, 347.125d, 193.5d, 48d), (325d, 193d, 36d, 349d, 209d, 52d)),
                        (Bounds(jess), Bounds(born)));
                    output.WriteLine($"Jess last south: {steps} neutrals, first physical {firstPhysical}, geometric {geometric}, "
                        + $"read {arc.Frame}, added instructions {arc.Trace.Count - firstTrace}.");
                    if (stop is ArrivalStop.JessLinkedRemoval or ArrivalStop.JessGloveMessage or ArrivalStop.JessGloveReturn
                        or ArrivalStop.JessPostGloveDelay or ArrivalStop.JessPostGloveMessage or ArrivalStop.JessBlockBirth)
                        MeasureLinkedRemoval();
                }

                void MeasureLinkedRemoval()
                {
                    const int gloves = 0x3B;
                    const uint locked = GameState.PlayerControlBits.ControlLocked;
                    Assert.Equal(new[] { 0x2E, 5, 0x78, 0xA8, 0, 0x82, gloves, 0x37, 0x50, 0, 0x0D, 0x81, 1 },
                        document.Codes[262..275]);
                    Assert.Equal(new[] { 0xB9, 0x0B, 0x37, 0x1E, 0x5C, 0x81, 0x87, 1 }, document.Codes[432..440]);
                    Assert.Equal(new[] { 0x39, 0x7D, 0, 0xFF }, document.Codes[448..452]);
                    var exportedRecord = data.ObjectLayers.Single(layer => layer.Name == "Entities").Objects
                        .Single(entry => entry.CustomProperties["Index"] == "5");
                    Assert.Equal(("0", "129", "129", "0"),
                        (exportedRecord.CustomProperties["Contents"], exportedRecord.CustomProperties["EventCodesA_LoadIndex"],
                            exportedRecord.CustomProperties["EventCodesC_TickIndex"], exportedRecord.CustomProperties["EventCodesE_DeactivateIndex"]));
                    var beforeJess = Position(jess);
                    var beforeLinked = Position(born);
                    Assert.Equal((1072, (337.125d, 186.5d, 16d), (337d, 201d, 36d), EntityStatus.Normal, 5, 462),
                        (arc.Frame, beforeJess, beforeLinked, born.Status, born.EntityRefId, born.EventProgramState.CodeIndex));
                    Assert.Equal((0, one, 0, one, 0, 0u), (jess.ForceX, jess.ForceY, jess.FinalForceX, jess.FinalForceY,
                        jess.ForceAdjusted, jess.CurrentAnimationId));
                    Assert.Null(born.PlatformEntity);
                    Assert.Same(born, arc.EntityByRecord(5));
                    Assert.Equal(0, PlayerManager.GetNumberOfItem(state, gloves));
                    AssertMapState(thresholdTaken: true);

                    // Bound the old residual force even if Idle does not cancel it on this tick.
                    linkedGround.Clear();
                    ProbeActorBand(jess, (int)Math.Ceiling(beforeJess.X), onGround: true,
                        toY: (int)Math.Ceiling(beforeJess.Y + jess.FinalForceY / (double)one), movingPeer: born);
                    ProbeActorBand(born, (int)Math.Ceiling(beforeJess.X), onGround: false,
                        toY: (int)Math.Ceiling(beforeJess.Y) + 16, movingPeer: jess);
                    Assert.Equal(new[] { 16f }, linkedGround.Order());
                    Assert.Equal((1072, beforeJess, beforeLinked, heroStart), (arc.Frame, Position(jess), Position(born), Position(hero)));

                    var resumes = new List<(int Pc, int Advance, int Result, int ReturnPc, EntityStatus LinkedStatus, int LinkedRecord)>();
                    (int Pc, int Marker, int Counter, int Advance) suspension = default;
                    arc.Runner.TraceSink += entry =>
                    {
                        if (entry.ProgramSlot != B)
                            return;
                        if (entry.CodeIndex is 262 or 264 or 432 or 434)
                            resumes.Add((entry.State.CodeIndex, entry.Size, entry.State.Result, entry.State._34, born.Status, born.EntityRefId));
                        if (entry.CodeIndex == 434)
                            suspension = (entry.State.CodeIndex, entry.State.Parameters[1], entry.State.Parameters[2], entry.Size);
                    };
                    int traceStart = arc.Trace.Count;
                    var linkedEntity = Assert.IsType<CasaEngine.Framework.Scene.Entities.Entity>(born.OwnerEntity);
                    linkedRan = false;
                    breakPcs.Clear();
                    arc.OneFrame(0.02f);

                    output.WriteLine($"Removal sample {arc.Frame}: Jess {beforeJess} -> {Position(jess)}, "
                        + $"forces {jess.ForceX}/{jess.ForceY}, final {jess.FinalForceX}/{jess.FinalForceY}, adjusted {jess.ForceAdjusted}, "
                        + $"H1/H2 {Displacements(jessController)}, obstacle {jess.XCollisionEntity?.EntityRefId}; "
                        + $"linked {born.Status}/{born.EntityRefId}/{born.Slot} at {Position(born)}, C ran {linkedRan}, wait {suspension}.");
                    output.WriteLine(string.Join("; ", resumes));
                    foreach (var instruction in arc.Trace.Skip(traceStart))
                        output.WriteLine(instruction.ToString());
                    Assert.Equal((1073, 434, 434, 0, 0), (arc.Frame, suspension.Pc, suspension.Marker, suspension.Counter, suspension.Advance));
                    Assert.Equal(new[]
                    {
                        (262, 2, 1, 0, EntityStatus.FlagToDestroy, 5),
                        (264, 168, 1, 267, EntityStatus.FlagToDestroy, 5),
                        (432, 2, 1, 267, EntityStatus.FlagToDestroy, 5),
                        (434, 0, 1, 267, EntityStatus.FlagToDestroy, 5),
                    }, resumes);
                    ArcInstruction[] expected =
                    [
                        new(1072, B, 140, 262, 0x2E, EventTraceKind.Implemented),
                        new(1072, B, 140, 264, 0x78, EventTraceKind.Implemented),
                        new(1072, B, 140, 432, 0xB9, EventTraceKind.UnknownSkipped),
                        new(1072, B, 140, 434, 0x37, EventTraceKind.Implemented),
                        new(1072, B, 380, 387, 0xFF, EventTraceKind.End),
                        new(1072, B, 388, 427, 0xFF, EventTraceKind.End),
                        new(1072, B, 428, 451, 0xFF, EventTraceKind.End),
                    ];
                    Assert.Equal(expected, arc.Trace.Skip(traceStart));
                    Assert.Equal(expected[2], Assert.Single(arc.SkippedOrExceeded));
                    Assert.Empty(breakPcs);
                    Assert.Equal((EntityStatus.Destroyed, -1, -1), (born.Status, born.EntityRefId, born.Slot));
                    Assert.Equal((beforeLinked, 462), (Position(born), born.EventProgramState.CodeIndex));
                    Assert.False(linkedRan);
                    Assert.Null(arc.EntityByRecord(5));
                    Assert.DoesNotContain(born, host.Collidables);
                    Assert.Contains(linkedEntity, world.Entities);
                    Assert.True(linkedEntity.ToBeRemoved);
                    Assert.False(linkedEntity.IsEnabled);
                    Assert.Equal(actorSet.Where(actor => actor != born), Actors());
                    Assert.Equal(Actors(), host.Collidables.Where(actor => actor != hero));
                    Assert.Equal(stableOtherActors, Actors().Where(actor => actor != jess).Select(ActorState));
                    Assert.Equal((beforeJess, heroStart), (Position(jess), Position(hero)));
                    Assert.Equal((jessFlags, 0u, 0u, 0u, 0u),
                        ((jess.Status, jess.Flags), jess.CurrentDirection, jess.TargetDirection, jess.CurrentAnimationId, jess.TargetAnimationId));
                    Assert.Equal((0, 0, 0, 0, 0, 1, z * one), (jess.ForceX, jess.ForceY, jess.FinalForceX, jess.FinalForceY,
                        jess.ForceAdjusted, jess.IsOnGround, jess.FloorHeight));
                    Assert.Equal((0, 0, 0, 0, 0), (hero.ForceX, hero.ForceY, hero.FinalForceX, hero.FinalForceY, hero.ForceAdjusted));
                    Assert.Equal((0f, 0f, 0f, 0f), Displacements(jessController));
                    Assert.Equal((0f, 0f, 0f, 0f), Displacements(controller));
                    Assert.True(jessController.IsGrounded);
                    Assert.True(controller.IsGrounded);
                    Assert.False(IsBlocked(jess, jessController));
                    Assert.False(IsBlocked(hero, controller));
                    Assert.Null(jessController.LastContact.H2Obstacle);
                    Assert.Null(jess.PlatformEntity);
                    Assert.Equal((locked, false, false, serial + 1), (state.PlayerControlFlags, state.IsWarpDisabled, dialogue.IsOpen, dialogue.OpenSerial));
                    Assert.False(warp.HasPendingArrival);
                    Assert.False(warp.IsTransitionInProgress);
                    Assert.Null(warp.PendingWorldPathForTests);
                    Assert.Null(state.InteractLatchEntity);
                    Assert.Equal((0u, 0u, 0u), (state.TickPad.ButtonsHold, state.TickPad.ButtonsJustPressed, state.TickPad.ButtonsReleased));
                    AssertMapState(thresholdTaken: true);
                    Assert.Equal(0, PlayerManager.GetNumberOfItem(state, gloves));
                    if (stop is ArrivalStop.JessGloveMessage or ArrivalStop.JessGloveReturn
                        or ArrivalStop.JessPostGloveDelay or ArrivalStop.JessPostGloveMessage or ArrivalStop.JessBlockBirth)
                        MeasureGloveMessage(linkedEntity, gloves);
                }

                void MeasureGloveMessage(CasaEngine.Framework.Scene.Entities.Entity linkedEntity, int gloves)
                {
                    const int root = 140, waitPc = 434, duration = 30, budget = duration + 1;
                    const uint locked = GameState.PlayerControlBits.ControlLocked;
                    const uint message = locked | GameState.PlayerControlBits.MessageBox;
                    const string node = "M249_S007", lineId = "line:" + node + "_p0";

                    Assert.Equal(new[] { 0x37, duration, 0x5C, 0x81, 0x87, 1, 0x50, 4, 0 },
                        document.Codes[waitPc..443]);
                    Assert.Equal(new[] { 0xBA, 0x03, 0xFE, 0xFF, 0x51, 0x39, 0x7D, 0 },
                        document.Codes[443..451]);
                    Assert.Same(hero, Assert.Single(EntitySearchService.GetMatchingEntitiesBySearchType(hero.LogicEntity ?? hero,
                        0x81, arc.Entities, hero)));
                    Assert.True(dialogue.HasPresenter);
                    var asset = Assert.IsType<DialogueAsset>(arc.Runner.MapDialogueAsset);
                    var program = global::Yarn.Program.Parser.ParseFrom(asset.ProgramBytes);
                    Assert.True(program.Nodes.TryGetValue(node, out var compiledNode), $"Missing {node}.");
                    Assert.Empty(program.InitialValues);
                    Assert.Equal(new[]
                    {
                        global::Yarn.Instruction.InstructionTypeOneofCase.RunLine,
                        global::Yarn.Instruction.InstructionTypeOneofCase.Return,
                    }, compiledNode.Instructions.Select(instruction => instruction.InstructionTypeCase));
                    var compiledLine = compiledNode.Instructions[0].RunLine;
                    Assert.Equal((lineId, 0), (compiledLine.LineID, compiledLine.SubstitutionCount));
                    Assert.True(asset.TryGetLineText(lineId, out var rawPage), $"Missing {lineId}.");
                    Assert.False(asset.LineTexts.ContainsKey("line:" + node + "_p1"));
                    var page = YarnLineTextParser.Parse(rawPage);
                    Assert.Equal("voice", Assert.Single(page.Attributes).Name);
                    string expectedPage = DialogueCapturePresenter.ToFont3Text(page);

                    var preservedActors = Actors().Select(ActorState).ToArray();
                    var preservedHero = ActorState(hero);
                    var linkedPose = Position(born);
                    int openingSerial = dialogue.OpenSerial, firstTrace = arc.Trace.Count, firstPass = dialogue.PassCountForTests;
                    var observed = new List<(int Pc, int Next, int Marker, int Counter, int Size, int Result, int ReturnPc, int Opcode)>();
                    arc.Runner.TraceSink += entry =>
                    {
                        if (entry.ProgramSlot == B && entry.CodeIndex is >= waitPc and <= 442)
                            observed.Add((entry.CodeIndex, entry.State.CodeIndex, entry.State.Parameters[1], entry.State.Parameters[2],
                                entry.Size, entry.State.Result, entry.State._34, entry.State.Sp));
                    };
                    Assert.Equal((1073, (337.125d, 186.5d, 16d), heroStart), (arc.Frame, Position(jess), Position(hero)));
                    Assert.True(linkedEntity.ToBeRemoved);
                    Assert.Contains(linkedEntity, world.Entities);

                    int counterThirtyAt = 0;
                    for (int step = 1; step <= budget; step++)
                    {
                        int tick = arc.Frame, traceStart = arc.Trace.Count;
                        observed.Clear();
                        linkedRan = false;
                        breakPcs.Clear();
                        arc.OneFrame(0.02f);

                        bool exit = observed.Count > 0 && observed[0].Size != 0;
                        Assert.Equal(step == budget, exit);
                        var expected = new List<ArcInstruction>
                        {
                            new(tick, B, root, waitPc, 0x37, EventTraceKind.Implemented),
                        };
                        if (exit)
                        {
                            expected.Add(new(tick, B, root, 436, 0x5C, EventTraceKind.Implemented));
                            expected.Add(new(tick, B, root, 440, 0x50, EventTraceKind.Implemented));
                            expected.Add(new(tick, B, root, 442, 0x00, EventTraceKind.Break));
                        }
                        expected.Add(new(tick, B, 380, 387, 0xFF, EventTraceKind.End));
                        expected.Add(new(tick, B, 388, 427, 0xFF, EventTraceKind.End));
                        expected.Add(new(tick, B, 428, 451, 0xFF, EventTraceKind.End));
                        Assert.Equal(expected, arc.Trace.Skip(traceStart));
                        Assert.Equal((waitPc, waitPc, waitPc, step, exit ? 2 : 0, 1, 267, 0x37), observed[0]);
                        if (exit)
                        {
                            Assert.Equal(new[]
                            {
                                (436, 436, 0, budget, 4, 1, 267, 0x5C),
                                (440, 440, 0, budget, 2, 1, 267, 0x50),
                                (442, 443, 0, budget, 1, 1, 267, 0x00),
                            }, observed.Skip(1));
                            Assert.Equal(new[] { 443 }, breakPcs);
                        }
                        else
                        {
                            Assert.Single(observed);
                            Assert.Empty(breakPcs);
                            if (step == duration)
                                counterThirtyAt = arc.Frame;
                        }

                        Assert.Equal((1073 + step, firstPass + step), (arc.Frame, dialogue.PassCountForTests));
                        Assert.Equal((exit ? message : locked, exit, openingSerial + (exit ? 1 : 0), false),
                            (state.PlayerControlFlags, dialogue.IsOpen, dialogue.OpenSerial, dialogue.IsAwaitingChoice));
                        Assert.Equal(preservedActors, Actors().Select(ActorState));
                        Assert.Equal(preservedHero, ActorState(hero));
                        Assert.Equal(Actors(), host.Collidables.Where(actor => actor != hero));
                        Assert.Equal((EntityStatus.Destroyed, -1, -1, linkedPose, 462),
                            (born.Status, born.EntityRefId, born.Slot, Position(born), born.EventProgramState.CodeIndex));
                        Assert.DoesNotContain(linkedEntity, world.Entities);
                        Assert.Null(arc.EntityByRecord(5));
                        Assert.False(linkedRan);
                        Assert.Equal((0, 0, 0, 0), (jess.ForceX, jess.ForceY, jess.FinalForceX, jess.FinalForceY));
                        Assert.Equal((0, 0, 0, 0), (hero.ForceX, hero.ForceY, hero.FinalForceX, hero.FinalForceY));
                        Assert.Equal((0f, 0f, 0f, 0f), Displacements(jessController));
                        Assert.Equal((0f, 0f, 0f, 0f), Displacements(controller));
                        Assert.True(jessController.IsGrounded);
                        Assert.True(controller.IsGrounded);
                        Assert.False(IsBlocked(jess, jessController));
                        Assert.False(IsBlocked(hero, controller));
                        Assert.Null(jessController.LastContact.H2Obstacle);
                        Assert.False(state.IsWarpDisabled);
                        Assert.False(warp.HasPendingArrival);
                        Assert.False(warp.IsTransitionInProgress);
                        Assert.Null(warp.PendingWorldPathForTests);
                        Assert.Null(state.InteractLatchEntity);
                        Assert.Equal((0u, 0u, 0u), (state.TickPad.ButtonsHold, state.TickPad.ButtonsJustPressed, state.TickPad.ButtonsReleased));
                        AssertMapState(thresholdTaken: true);
                        Assert.Equal(0, PlayerManager.GetNumberOfItem(state, gloves));
                        if (exit)
                            break;
                    }

                    Assert.Equal((1103, 1104, 127), (counterThirtyAt, arc.Frame, arc.Trace.Count - firstTrace));
                    Assert.Equal((0, 1, "slide-in", 4),
                        (dialogue.PageIndexForTests, dialogue.PageCountForTests, dialogue.Box.Phase, dialogue.CloseMaskForTests));
                    Assert.True(expectedPage == dialogue.CurrentLineForTests?.Text, $"Unexpected page for {node}.");
                    Assert.Equal(432, Assert.Single(arc.SkippedOrExceeded).Pc);
                    output.WriteLine($"Wait: counter 30 at {counterThirtyAt}, exit/open at {arc.Frame}, {node} mode 1 mask 4, "
                        + $"return {observed[^1].ReturnPc}, PC {observed[^1].Next}, linked entity absent since 1074.");
                    if (stop is ArrivalStop.JessGloveReturn or ArrivalStop.JessPostGloveDelay or ArrivalStop.JessPostGloveMessage or ArrivalStop.JessBlockBirth)
                        MeasureGloveReturn(linkedEntity, gloves, DialogueDirector.Tokenize(page));
                }

                void MeasureGloveReturn(CasaEngine.Framework.Scene.Entities.Entity linkedEntity, int gloves,
                    IReadOnlyList<DialogueToken> tokens)
                {
                    const int root = 140, openedAt = 1104, returnPc = 267, firstWait = 269;
                    const int slideTicks = 18, stepTicks = 4, scrollWaitTicks = 10, scrollTicks = 8;
                    const uint locked = GameState.PlayerControlBits.ControlLocked, message = locked | GameState.PlayerControlBits.MessageBox;
                    Assert.Equal(new[] { 0xBA, 0x03, 0xFE, 0xFF, 0x51, 0x39, 0x7D, 0 }, document.Codes[443..451]);
                    Assert.Equal(new[] { 0x82, gloves, 0x37, 0x50, 0, 0x0D, 0x81, 1, 0x39 }, document.Codes[returnPc..276]);
                    int countSlot = gloves * 2 + 1;
                    int capacityIndex = gloves * ItemTables.ItemColumnCount + 3;
                    var tables = Assert.IsType<ItemTables>(host.ItemTables);
                    using var properties = JsonDocument.Parse(File.ReadAllText(Path.Combine(export, "Data", "items-properties.json")));
                    Assert.Equal(ItemTables.ItemRowCount, properties.RootElement.GetArrayLength());
                    Assert.Equal(ItemTables.ItemColumnCount, properties.RootElement[gloves].GetArrayLength());
                    Assert.Equal(1, properties.RootElement[gloves][3].GetInt32());
                    using var dropProperties = JsonDocument.Parse(File.ReadAllText(Path.Combine(export, "Data", "item-drop-properties.json")));
                    Assert.Equal(ItemTables.DropRecordCount, dropProperties.RootElement.GetArrayLength());
                    Assert.Equal(0, dropProperties.RootElement[gloves][2].GetInt32());
                    Assert.Equal((true, (int?)1, (int?)0, false, (short)0, (short)0),
                        (departure.NewGameInventoryInitialized, departure.GloveCapacity, departure.GloveDropField3, departure.LocalGate8065,
                            departure.Inventory[countSlot - 1], departure.Inventory[countSlot]));
                    Assert.Equal((false, 1, (short)0, (short)0, 0u),
                        (state.NewGameInventoryInitialized, (int)tables.ItemsProperties[capacityIndex],
                            inventory[countSlot - 1], inventory[countSlot], state.GetFlag(0x8065) & (1u << 5)));
                    AssertMapState(thresholdTaken: true);

                    var box = dialogue.Box;
                    Assert.Equal((openedAt, message, "slide-in", 3, 3, 4),
                        (arc.Frame, state.PlayerControlFlags, box.Phase, box.TextFlags, box.ScrollMode, box.CloseMode));
                    Assert.All(tokens, token => Assert.True(token.Kind is DialogueTokenKind.Character or DialogueTokenKind.MarkedGlyph
                        or DialogueTokenKind.NewLine or DialogueTokenKind.Voice));
                    int glyphs = tokens.Count(token => token.Kind is DialogueTokenKind.Character or DialogueTokenKind.MarkedGlyph);
                    int breaks = tokens.Count(token => token.Kind == DialogueTokenKind.NewLine);
                    int budget = 2 * slideTicks + (glyphs + breaks + 1) * stepTicks + (breaks + 1) * (scrollWaitTicks + scrollTicks) + 1;
                    Assert.Equal((18, 0, 131), (glyphs, breaks, budget));
                    output.WriteLine($"M249_S007: {glyphs} glyphs, {breaks} breaks, neutral bound {budget} at 50 Hz.");

                    var grantedInventory = inventory.ToArray();
                    grantedInventory[countSlot] = 1;
                    var preservedActors = Actors().Select(ActorState).ToArray();
                    var preservedHero = ActorState(hero);
                    var linkedPose = Position(born);
                    int openingSerial = dialogue.OpenSerial, firstPass = dialogue.PassCountForTests, firstTrace = arc.Trace.Count;
                    var bStates = new List<(int Pc, int Size, int Result, int Return, int Marker, int Counter, bool Open, int Count)>();
                    arc.Runner.TraceSink += entry =>
                    {
                        if (entry.ProgramSlot == B && entry.CodeIndex is 443 or 444 or 447 or 448 or 449 or returnPc or firstWait)
                            bStates.Add((entry.CodeIndex, entry.Size, entry.State.Result, entry.State._34, entry.State.Parameters[1],
                                entry.State.Parameters[2], dialogue.IsOpen, PlayerManager.GetNumberOfItem(state, gloves)));
                    };
                    int requested = 0, slide = 0, closed = 0, resumed = 0, typed = 0;
                    for (int step = 1; step <= budget; step++)
                    {
                        int tick = arc.Frame, traceStart = arc.Trace.Count;
                        bStates.Clear();
                        linkedRan = false;
                        breakPcs.Clear();
                        arc.OneFrame(0.02f);

                        bool returned = bStates.Any(entry => entry.Pc == 449);
                        Assert.Equal(step == 1 || returned ? 4 : 1, bStates.Count);
                        var expectedTrace = new List<ArcInstruction>();
                        if (step == 1)
                        {
                            expectedTrace.Add(new(tick, B, root, 443, 0xBA, EventTraceKind.Implemented));
                            expectedTrace.Add(new(tick, B, root, 444, 0x03, EventTraceKind.Implemented));
                            expectedTrace.Add(new(tick, B, root, 447, 0x51, EventTraceKind.Implemented));
                            Assert.Equal(new[]
                            {
                                (443, 1, 0, returnPc, 0, 31, true, 0),
                                (444, 3, 0, returnPc, 0, 31, true, 0),
                                (447, 1, 0, returnPc, 0, 31, true, 0),
                            }, bStates.Take(3));
                            Assert.False(box.IsClosing);
                            requested = arc.Frame;
                        }
                        expectedTrace.Add(new(tick, B, root, 448, 0x39, EventTraceKind.Implemented));
                        Assert.Equal((448, returned ? 1 : 0, 0, returnPc, 0, 31, !returned, 0), bStates[step == 1 ? 3 : 0]);
                        if (returned)
                        {
                            expectedTrace.Add(new(tick, B, root, 449, 0x7D, EventTraceKind.Implemented));
                            expectedTrace.Add(new(tick, B, root, returnPc, 0x82, EventTraceKind.Implemented));
                            expectedTrace.Add(new(tick, B, root, firstWait, 0x37, EventTraceKind.Implemented));
                            Assert.Equal(new[]
                            {
                                (449, returnPc - 449, 0, returnPc, 0, 31, false, 0),
                                (returnPc, 2, 1, returnPc, 0, 31, false, 1),
                                (firstWait, 0, 1, returnPc, firstWait, 0, false, 1),
                            }, bStates.Skip(1));
                            resumed = arc.Frame;
                        }
                        expectedTrace.Add(new(tick, B, 380, 387, 0xFF, EventTraceKind.End));
                        expectedTrace.Add(new(tick, B, 388, 427, 0xFF, EventTraceKind.End));
                        expectedTrace.Add(new(tick, B, 428, 451, 0xFF, EventTraceKind.End));
                        Assert.Equal(expectedTrace, arc.Trace.Skip(traceStart));
                        Assert.Empty(breakPcs);

                        if (typed == 0 && box.IsTypingDone)
                            typed = arc.Frame;
                        if (slide == 0 && box.IsClosing)
                        {
                            Assert.True(box.IsTypingDone);
                            slide = arc.Frame;
                        }
                        if (!dialogue.IsOpen)
                            closed = arc.Frame;
                        Assert.Equal(returned, closed != 0);
                        Assert.Equal((openedAt + step, firstPass + step, returned ? locked : message, openingSerial, !returned, false),
                            (arc.Frame, dialogue.PassCountForTests, state.PlayerControlFlags, dialogue.OpenSerial, dialogue.IsOpen, dialogue.IsAwaitingChoice));
                        if (!returned)
                            Assert.Equal(4, box.CloseMode);
                        Assert.Equal(preservedActors, Actors().Select(ActorState));
                        Assert.Equal(preservedHero, ActorState(hero));
                        Assert.Equal(Actors(), host.Collidables.Where(actor => actor != hero));
                        Assert.Equal((EntityStatus.Destroyed, -1, -1, linkedPose, 462),
                            (born.Status, born.EntityRefId, born.Slot, Position(born), born.EventProgramState.CodeIndex));
                        Assert.DoesNotContain(linkedEntity, world.Entities);
                        Assert.False(linkedRan);
                        Assert.Equal((0, 0, 0, 0), (jess.ForceX, jess.ForceY, jess.FinalForceX, jess.FinalForceY));
                        Assert.Equal((0, 0, 0, 0), (hero.ForceX, hero.ForceY, hero.FinalForceX, hero.FinalForceY));
                        Assert.Equal((0f, 0f, 0f, 0f), Displacements(jessController));
                        Assert.Equal((0f, 0f, 0f, 0f), Displacements(controller));
                        Assert.True(jessController.IsGrounded);
                        Assert.True(controller.IsGrounded);
                        Assert.False(IsBlocked(jess, jessController));
                        Assert.False(IsBlocked(hero, controller));
                        Assert.False(state.IsWarpDisabled);
                        Assert.False(warp.HasPendingArrival);
                        Assert.False(warp.IsTransitionInProgress);
                        Assert.Null(warp.PendingWorldPathForTests);
                        Assert.Null(state.InteractLatchEntity);
                        Assert.Equal((0u, 0u, 0u), (state.TickPad.ButtonsHold, state.TickPad.ButtonsJustPressed, state.TickPad.ButtonsReleased));
                        AssertMapState(thresholdTaken: true, expectedInventory: returned ? grantedInventory : inventory);
                        if (returned)
                            break;
                    }

                    output.WriteLine($"Glove: close request {requested}, typed {typed}, slide {slide}, closed {closed}, return {resumed}, "
                        + $"neutrals {arc.Frame - openedAt}, B instructions {arc.Trace.Count - firstTrace}.");
                    Assert.Equal((1105, 1195, 1196, 1214, 1214, 1214, 446),
                        (requested, typed, slide, closed, resumed, arc.Frame, arc.Trace.Count - firstTrace));
                    Assert.Equal(1, PlayerManager.GetNumberOfItem(state, gloves));
                    Assert.Equal(432, Assert.Single(arc.SkippedOrExceeded).Pc);
                    if (stop is ArrivalStop.JessPostGloveDelay or ArrivalStop.JessPostGloveMessage or ArrivalStop.JessBlockBirth)
                        MeasurePostGloveDelay(linkedEntity, grantedInventory);
                }

                void MeasurePostGloveDelay(CasaEngine.Framework.Scene.Entities.Entity linkedEntity, short[] grantedInventory)
                {
                    const int root = 140, start = 1214, waitPc = 269, duration = 80, budget = duration + 1;
                    const uint locked = GameState.PlayerControlBits.ControlLocked;
                    Assert.Equal(new[] { 0x37, duration, 0x00, 0x0D, 0x81, 1, 0x39, 0 }, document.Codes[waitPc..277]);
                    Assert.Equal((start, locked, false, (337.125d, 186.5d, 16d), heroStart),
                        (arc.Frame, state.PlayerControlFlags, dialogue.IsOpen, Position(jess), Position(hero)));
                    AssertMapState(thresholdTaken: true, expectedInventory: grantedInventory);

                    var preservedActors = Actors().Select(ActorState).ToArray();
                    var preservedHero = ActorState(hero);
                    var linkedPose = Position(born);
                    int openingSerial = dialogue.OpenSerial, firstPass = dialogue.PassCountForTests, firstTrace = arc.Trace.Count;
                    var reads = new List<(int Pc, int Next, int Marker, int Counter, int Size, int Result, int ReturnPc)>();
                    arc.Runner.TraceSink += entry =>
                    {
                        if (entry.ProgramSlot == B && entry.CodeIndex is waitPc or 271)
                            reads.Add((entry.CodeIndex, entry.State.CodeIndex, entry.State.Parameters[1], entry.State.Parameters[2],
                                entry.Size, entry.State.Result, entry.State._34));
                    };
                    int counterEightyAt = 0, exitedAt = 0;
                    for (int step = 1; step <= budget; step++)
                    {
                        int tick = arc.Frame, traceStart = arc.Trace.Count;
                        reads.Clear();
                        linkedRan = false;
                        breakPcs.Clear();
                        arc.OneFrame(0.02f);

                        bool exit = reads.Count > 0 && reads[0].Size != 0;
                        Assert.Equal(step == budget, exit);
                        var trace = new List<ArcInstruction>
                        {
                            new(tick, B, root, waitPc, 0x37, EventTraceKind.Implemented),
                        };
                        if (exit)
                            trace.Add(new(tick, B, root, 271, 0x00, EventTraceKind.Break));
                        trace.Add(new(tick, B, 380, 387, 0xFF, EventTraceKind.End));
                        trace.Add(new(tick, B, 388, 427, 0xFF, EventTraceKind.End));
                        trace.Add(new(tick, B, 428, 451, 0xFF, EventTraceKind.End));
                        Assert.Equal(trace, arc.Trace.Skip(traceStart));
                        Assert.Equal(exit ? 2 : 1, reads.Count);
                        Assert.Equal((waitPc, waitPc, waitPc, step, exit ? 2 : 0, 1, 267), reads[0]);
                        if (exit)
                        {
                            Assert.Equal((271, 272, 0, budget, 1, 1, 267), reads[1]);
                            Assert.Equal(272, Assert.Single(breakPcs));
                            exitedAt = arc.Frame;
                        }
                        else
                        {
                            Assert.Empty(breakPcs);
                            if (step == duration)
                                counterEightyAt = arc.Frame;
                        }

                        Assert.Equal((start + step, firstPass + step, locked, openingSerial, false, false),
                            (arc.Frame, dialogue.PassCountForTests, state.PlayerControlFlags, dialogue.OpenSerial, dialogue.IsOpen, dialogue.IsAwaitingChoice));
                        Assert.Equal(preservedActors, Actors().Select(ActorState));
                        Assert.Equal(preservedHero, ActorState(hero));
                        Assert.Equal(Actors(), host.Collidables.Where(actor => actor != hero));
                        Assert.Equal((EntityStatus.Destroyed, -1, -1, linkedPose, 462),
                            (born.Status, born.EntityRefId, born.Slot, Position(born), born.EventProgramState.CodeIndex));
                        Assert.DoesNotContain(linkedEntity, world.Entities);
                        Assert.False(linkedRan);
                        Assert.Equal((0, 0, 0, 0), (jess.ForceX, jess.ForceY, jess.FinalForceX, jess.FinalForceY));
                        Assert.Equal((0, 0, 0, 0), (hero.ForceX, hero.ForceY, hero.FinalForceX, hero.FinalForceY));
                        Assert.Equal((0f, 0f, 0f, 0f), Displacements(jessController));
                        Assert.Equal((0f, 0f, 0f, 0f), Displacements(controller));
                        Assert.True(jessController.IsGrounded);
                        Assert.True(controller.IsGrounded);
                        Assert.False(IsBlocked(jess, jessController));
                        Assert.False(IsBlocked(hero, controller));
                        Assert.False(state.IsWarpDisabled);
                        Assert.False(warp.HasPendingArrival);
                        Assert.False(warp.IsTransitionInProgress);
                        Assert.Null(warp.PendingWorldPathForTests);
                        Assert.Null(state.InteractLatchEntity);
                        Assert.Equal((0u, 0u, 0u), (state.TickPad.ButtonsHold, state.TickPad.ButtonsJustPressed, state.TickPad.ButtonsReleased));
                        AssertMapState(thresholdTaken: true, expectedInventory: grantedInventory);
                        if (exit)
                            break;
                    }

                    Assert.Equal((1294, 1295, 1295, 325), (counterEightyAt, exitedAt, arc.Frame, arc.Trace.Count - firstTrace));
                    Assert.Equal(432, Assert.Single(arc.SkippedOrExceeded).Pc);
                    output.WriteLine($"Delay @269: counter 80 at {counterEightyAt}, exit at {exitedAt}, "
                        + $"break to PC {reads[^1].Next}, return {reads[^1].ReturnPc}, no new dialogue.");
                    if (stop is ArrivalStop.JessPostGloveMessage or ArrivalStop.JessBlockBirth)
                        MeasurePostGloveMessage(linkedEntity, grantedInventory);
                }

                void MeasurePostGloveMessage(CasaEngine.Framework.Scene.Entities.Entity linkedEntity, short[] grantedInventory)
                {
                    const int root = 140, start = 1295, openPc = 272, waitPc = 275, breakPc = 276;
                    const int slideTicks = 18, stepTicks = 4, scrollWaitTicks = 10, scrollTicks = 8;
                    const uint locked = GameState.PlayerControlBits.ControlLocked, message = locked | GameState.PlayerControlBits.MessageBox;
                    const string node = "M249_S001";
                    Assert.Equal(new[] { 0x0D, 0x81, 1, 0x39, 0, 0x8B }, document.Codes[openPc..278]);
                    Assert.Equal((start, locked, false, (337.125d, 186.5d, 16d), heroStart),
                        (arc.Frame, state.PlayerControlFlags, dialogue.IsOpen, Position(jess), Position(hero)));
                    Assert.True(dialogue.HasPresenter);
                    var asset = Assert.IsType<DialogueAsset>(arc.Runner.MapDialogueAsset);
                    var program = global::Yarn.Program.Parser.ParseFrom(asset.ProgramBytes);
                    Assert.True(program.Nodes.TryGetValue(node, out var compiledNode), $"Missing {node}.");
                    Assert.Empty(program.InitialValues);
                    Assert.Equal(new[]
                    {
                        global::Yarn.Instruction.InstructionTypeOneofCase.RunLine,
                        global::Yarn.Instruction.InstructionTypeOneofCase.RunLine,
                        global::Yarn.Instruction.InstructionTypeOneofCase.Return,
                    }, compiledNode.Instructions.Select(instruction => instruction.InstructionTypeCase));
                    var pages = Enumerable.Range(0, 2).Select(index =>
                    {
                        string id = $"line:{node}_p{index}";
                        var line = compiledNode.Instructions[index].RunLine;
                        Assert.Equal((id, 0), (line.LineID, line.SubstitutionCount));
                        Assert.True(asset.TryGetLineText(id, out var rawPage), $"Missing {id}.");
                        var page = YarnLineTextParser.Parse(rawPage);
                        var tokens = DialogueDirector.Tokenize(page);
                        Assert.All(tokens, token => Assert.True(token.Kind is DialogueTokenKind.Character or DialogueTokenKind.MarkedGlyph
                            or DialogueTokenKind.NewLine or DialogueTokenKind.Voice));
                        int glyphs = tokens.Count(token => token.Kind is DialogueTokenKind.Character or DialogueTokenKind.MarkedGlyph);
                        int breaks = tokens.Count(token => token.Kind == DialogueTokenKind.NewLine);
                        int bound = (glyphs + breaks + 1) * stepTicks + (breaks + 1) * (scrollWaitTicks + scrollTicks);
                        return (Page: DialogueCapturePresenter.ToFont3Text(page), Glyphs: glyphs, Breaks: breaks, Bound: bound,
                            Voices: tokens.Count(token => token.Kind == DialogueTokenKind.Voice),
                            Marked: tokens.Count(token => token.Kind == DialogueTokenKind.MarkedGlyph));
                    }).ToArray();
                    Assert.False(asset.LineTexts.ContainsKey("line:" + node + "_p2"));
                    int budget = 1 + 2 * slideTicks + pages.Sum(page => page.Bound) + 4;
                    Assert.Equal(new[] { (67, 1, 1, 1, 312), (61, 2, 0, 1, 310) },
                        pages.Select(page => (page.Glyphs, page.Breaks, page.Voices, page.Marked, page.Bound)));
                    Assert.Equal(663, budget);
                    output.WriteLine($"M249_S001: bound {budget} at 50 Hz; glyphs/breaks/voices/marked/bound "
                        + string.Join("; ", pages.Select(page => (page.Glyphs, page.Breaks, page.Voices, page.Marked, page.Bound))));

                    var preservedActors = Actors().Select(ActorState).ToArray();
                    var preservedHero = ActorState(hero);
                    var linkedPose = Position(born);
                    int serialAfterOpen = dialogue.OpenSerial + 1, firstPass = dialogue.PassCountForTests, firstTrace = arc.Trace.Count;
                    var reads = new List<(int Pc, int Next, int Size, int Marker, int Counter, int Result, int ReturnPc, EntityScriptProxy? Logic)>();
                    arc.Runner.TraceSink += entry =>
                    {
                        if (entry.ProgramSlot == B && entry.CodeIndex is openPc or waitPc or breakPc)
                            reads.Add((entry.CodeIndex, entry.State.CodeIndex, entry.Size, entry.State.Parameters[1], entry.State.Parameters[2],
                                entry.State.Result, entry.State._34, hero.LogicEntity));
                    };
                    int edges = 0, closedAt = 0, resumedAt = 0;
                    var box = dialogue.Box;
                    Advance();
                    Assert.Equal((1296, "slide-in", 3, 3, 3, 2),
                        (arc.Frame, box.Phase, box.TextFlags, box.ScrollMode, box.CloseMode, dialogue.PageCountForTests));
                    int totalGlyphs = box.GlyphCount;
                    for (int index = 0; index < pages.Length; index++)
                    {
                        var page = pages[index];
                        Assert.Equal(index, dialogue.PageIndexForTests);
                        Assert.True(page.Page == dialogue.CurrentLineForTests?.Text, $"Unexpected page {index} of {node}.");
                        int firstGlyph = 0, lastGlyph = 0, scrollWait = 0, scroll = 0;
                        int pageLimit = arc.Frame + page.Bound + (index == 0 ? slideTicks : 0);
                        while (!box.IsWaitingForPress && arc.Frame < pageLimit)
                        {
                            int previousGlyphs = box.GlyphCount;
                            string phase = box.Phase;
                            Advance();
                            Assert.True(dialogue.IsOpen);
                            Assert.Equal(index, dialogue.PageIndexForTests);
                            Assert.InRange(box.GlyphCount - previousGlyphs, 0, 1);
                            if (phase == "scroll-wait" && box.ScrollPixels == 0)
                                scrollWait++;
                            if (box.ScrollPixels > 0)
                                scroll++;
                            if (box.GlyphCount > previousGlyphs)
                            {
                                if (firstGlyph == 0)
                                    firstGlyph = arc.Frame;
                                lastGlyph = arc.Frame;
                            }
                        }
                        totalGlyphs += page.Glyphs;
                        Assert.Equal(totalGlyphs, box.GlyphCount);
                        Assert.True(box.IsWaitingForPress);
                        Assert.Equal(index == 1, box.IsTypingDone);
                        Assert.Equal(index == 1 ? "typed" : "wait-A", box.Phase);
                        int ready = arc.Frame;
                        Advance(pressSquare: true);
                        Assert.Equal(index, dialogue.PageIndexForTests);
                        Assert.False(box.IsClosing);
                        Advance();
                        Assert.Equal(1, dialogue.PageIndexForTests);
                        Assert.Equal(index == 1, box.IsClosing);
                        Assert.Equal(totalGlyphs, box.GlyphCount);
                        Assert.Equal(index == 0 ? (1315, 1583, 0, 0, 1587, 1589) : (1593, 1854, 18, 16, 1879, 1881),
                            (firstGlyph, lastGlyph, scrollWait, scroll, ready, arc.Frame));
                        output.WriteLine($"Page {index}: first/last glyph {firstGlyph}/{lastGlyph}, scroll wait/move {scrollWait}/{scroll}, "
                            + $"ready/edge/accepted {ready}/{ready + 1}/{arc.Frame}.");
                    }
                    int closingStarted = arc.Frame;
                    while (resumedAt == 0 && arc.Frame < start + budget)
                        Advance();
                    Assert.Equal((2, 1899, 1899, 1899, 2418), (edges, closedAt, resumedAt, arc.Frame, arc.Trace.Count - firstTrace));
                    Assert.Equal(432, Assert.Single(arc.SkippedOrExceeded).Pc);
                    output.WriteLine($"M249_S001: closing {closingStarted}, closed {closedAt}, resumed {resumedAt} at PC {reads[^1].Next}; "
                        + $"{arc.Frame - start} ticks, {arc.Trace.Count - firstTrace} B instructions.");
                    if (stop == ArrivalStop.JessBlockBirth)
                        MeasureBlockBirth(grantedInventory);

                    void Advance(bool pressSquare = false)
                    {
                        Assert.True(arc.Frame < start + budget, "Dialogue exceeded the precomputed pad budget.");
                        Assert.Equal(0, resumedAt);
                        int tick = arc.Frame, traceStart = arc.Trace.Count;
                        uint held = state.TickPad.ButtonsHold;
                        bool opening = tick == start;
                        reads.Clear();
                        linkedRan = false;
                        breakPcs.Clear();
                        if (pressSquare)
                        {
                            Assert.True(box.IsWaitingForPress);
                            Assert.Equal(2, box.CloseMode & 2);
                            Assert.Equal(0u, held);
                            edges++;
                            arc.Press(PadState.Square, 0.02f);
                        }
                        else
                        {
                            arc.OneFrame(0.02f);
                        }

                        bool resumed = reads.Any(entry => entry.Pc == breakPc);
                        var expectedTrace = new List<ArcInstruction>();
                        if (opening)
                            expectedTrace.Add(new(tick, B, root, openPc, 0x0D, EventTraceKind.Implemented));
                        expectedTrace.Add(new(tick, B, root, waitPc, 0x39, EventTraceKind.Implemented));
                        if (resumed)
                            expectedTrace.Add(new(tick, B, root, breakPc, 0x00, EventTraceKind.Break));
                        expectedTrace.Add(new(tick, B, 380, 387, 0xFF, EventTraceKind.End));
                        expectedTrace.Add(new(tick, B, 388, 427, 0xFF, EventTraceKind.End));
                        expectedTrace.Add(new(tick, B, 428, 451, 0xFF, EventTraceKind.End));
                        Assert.Equal(expectedTrace, arc.Trace.Skip(traceStart));
                        Assert.Equal(opening || resumed ? 2 : 1, reads.Count);
                        if (opening)
                            Assert.Equal((openPc, openPc, 3, 0, 81, 1, 267, jess), reads[0]);
                        Assert.Equal((waitPc, waitPc, resumed ? 1 : 0, 0, 81, 1, 267, jess), reads[opening ? 1 : 0]);
                        if (resumed)
                        {
                            Assert.Equal((breakPc, 277, 1, 0, 81, 1, 267, jess), reads[1]);
                            Assert.Equal(277, Assert.Single(breakPcs));
                            resumedAt = arc.Frame;
                        }
                        else
                        {
                            Assert.Empty(breakPcs);
                        }
                        if (!dialogue.IsOpen)
                            closedAt = arc.Frame;
                        Assert.Equal((tick + 1, firstPass + tick + 1 - start, serialAfterOpen, !resumed, false, resumed ? locked : message),
                            (arc.Frame, dialogue.PassCountForTests, dialogue.OpenSerial, dialogue.IsOpen, dialogue.IsAwaitingChoice, state.PlayerControlFlags));
                        uint press = pressSquare ? PadState.Square : 0u;
                        Assert.Equal((press, press, pressSquare ? 0u : held), (state.TickPad.ButtonsHold, state.TickPad.ButtonsJustPressed,
                            state.TickPad.ButtonsReleased));
                        Assert.Equal(preservedActors, Actors().Select(ActorState));
                        Assert.Equal(preservedHero, ActorState(hero));
                        Assert.Equal(Actors(), host.Collidables.Where(actor => actor != hero));
                        Assert.Equal((EntityStatus.Destroyed, -1, -1, linkedPose, 462),
                            (born.Status, born.EntityRefId, born.Slot, Position(born), born.EventProgramState.CodeIndex));
                        Assert.DoesNotContain(linkedEntity, world.Entities);
                        Assert.False(linkedRan);
                        Assert.Equal((0, 0, 0, 0), (jess.ForceX, jess.ForceY, jess.FinalForceX, jess.FinalForceY));
                        Assert.Equal((0, 0, 0, 0), (hero.ForceX, hero.ForceY, hero.FinalForceX, hero.FinalForceY));
                        Assert.Equal((0f, 0f, 0f, 0f), Displacements(jessController));
                        Assert.Equal((0f, 0f, 0f, 0f), Displacements(controller));
                        Assert.True(jessController.IsGrounded);
                        Assert.True(controller.IsGrounded);
                        Assert.False(IsBlocked(jess, jessController));
                        Assert.False(IsBlocked(hero, controller));
                        Assert.Equal((false, false, false), (warp.HasPendingArrival, warp.IsTransitionInProgress, state.IsWarpDisabled));
                        Assert.Null(warp.PendingWorldPathForTests);
                        Assert.Null(state.InteractLatchEntity);
                        AssertMapState(thresholdTaken: true, expectedInventory: grantedInventory);
                    }
                }

                void MeasureBlockBirth(short[] grantedInventory)
                {
                    const int root = 140, tick = 1899, waitPc = 296;
                    const uint locked = GameState.PlayerControlBits.ControlLocked;
                    Assert.Equal(new[]
                    {
                        0x8B, 0x81, 2, 0, 0, 32, 0, 32, 0, 0x2D, 3, 0x67, 2, 0x43, 2, 0x09, 8, 0x1A, 3, 0x24,
                        0x1A, 0, 0xBD, 0x3D, 0, 0x37, 0x14, 0,
                    }, document.Codes[277..305]);
                    Assert.Equal((tick, locked, false, (337.125d, 186.5d, 16d), heroStart),
                        (arc.Frame, state.PlayerControlFlags, dialogue.IsOpen, Position(jess), Position(hero)));
                    Assert.Same(hero, Assert.Single(EntitySearchService.GetMatchingEntitiesBySearchType(jess, 0x81, arc.Entities, hero)));
                    AssertMapState(thresholdTaken: true, expectedInventory: grantedInventory);
                    var entries = data.ObjectLayers.Single(layer => layer.Name == "Entities").Objects;
                    var homes = new List<(double X, double Y, double Z)>();
                    foreach (int recordId in new[] { 2, 3 })
                    {
                        Assert.Null(arc.EntityByRecord(recordId));
                        var record = Assert.Single(entries, entry => entry.CustomProperties["Index"] == recordId.ToString(CultureInfo.InvariantCulture));
                        int Read(string key) => int.Parse(record.CustomProperties[key], CultureInfo.InvariantCulture);
                        Assert.Equal((1, 0, 25, 0, 0, 0),
                            (Read("IsEnabled"), Read("SpriteDirection"), Read("SpriteTableIndex"), Read("Contents"),
                                Read("EventCodesA_LoadIndex"), Read("EventCodesC_TickIndex")));
                        Assert.False(EntitySpawnFactory.ShouldSpawnRecord(record, out _));
                        Assert.True(EntitySpawnFactory.ShouldSpawnRecord(record, notCheckSpawnZone: true, out var reason), reason);
                        Assert.True(EntitySpawnFactory.TryGetPrefabAssetId(record, out var prefabId));
                        var manager = world.Game!.AssetContentManager;
                        var prefab = Assert.IsType<AssetInfo>(manager.RuntimeContext?.ResolveAssetInfo?.Invoke(prefabId));
                        Assert.True(File.Exists(manager.ResolveAssetFullPath(prefab.FileName)), $"Missing prefab for record {recordId}.");
                        Assert.True(arc.Proxy.SpriteRecordCatalog.TryGet(prefabId, out var header), $"Missing sprite header for record {recordId}.");
                        Assert.Equal((0, 0, 0, -12, -8, 0, 24, 16, 32),
                            ((int)header.ProgramLoad, (int)header.ProgramTick, (int)header.Contents, header.OffsetX, header.OffsetY, header.OffsetZ,
                                header.SizeX, header.SizeY, header.SizeZ));
                        Assert.NotNull(header.AnimSets);
                        Assert.Equal((0, 208), ((int)header.AnimSets[0].Speed, (int)header.AnimSets[3].Speed));
                        homes.Add((Read("XPos") * 12 + 12, Read("YPos") * 8 + 8, Read("Height") * 8));
                    }
                    Assert.Equal(new[] { (348d, 264d, 48d), (108d, 256d, 32d) }, homes);

                    var relativeBirth = (heroStart.X, Y: heroStart.Y + 32, Z: heroStart.Z + 32);
                    double firstWest = AnimationTables.OffsetXList[8] * 208 / (double)one;
                    Assert.Equal((-2.4375d, (short)0), (firstWest, AnimationTables.OffsetYList[8]));
                    var allExisting = arc.Entities.ToArray();
                    var preservedActors = allExisting.Select(ActorState).ToArray();
                    var floors2 = ProbeBlock(relativeBirth, firstWest);
                    var floors3 = ProbeBlock(homes[1], 0);
                    Assert.Equal(new[] { 16f }, floors2);
                    Assert.Equal(new[] { 16f }, floors3);

                    var reads = new List<(int Pc, int Size, int Result, int ReturnPc, int LogicRecord, int? Camera, int? Slot2, int? Slot3,
                        (double, double, double)? Pose2, (double, double, double)? Pose3, uint? Direction2, uint? Animation2, int? Adjusted2)>();
                    (int Pc, int Marker, int Counter) suspension = default;
                    arc.Runner.TraceSink += entry =>
                    {
                        if (entry.ProgramSlot != B || entry.CodeIndex is < 277 or > waitPc)
                            return;
                        var block2 = arc.EntityByRecord(2);
                        var block3 = arc.EntityByRecord(3);
                        reads.Add((entry.CodeIndex, entry.Size, entry.State.Result, entry.State._34, hero.LogicEntity?.EntityRefId ?? -1,
                            arc.Proxy.EntityFollowedByCamera?.EntityRefId, block2?.Slot, block3?.Slot,
                            block2 is null ? null : Position(block2), block3 is null ? null : Position(block3),
                            block2?.TargetDirection, block2?.TargetAnimationId, block2?.ForceAdjusted));
                        if (entry.CodeIndex == waitPc)
                            suspension = (entry.State.CodeIndex, entry.State.Parameters[1], entry.State.Parameters[2]);
                    };
                    int traceStart = arc.Trace.Count, openings = dialogue.OpenSerial, firstPass = dialogue.PassCountForTests;
                    linkedRan = false;
                    breakPcs.Clear();
                    arc.OneFrame(0.02f);

                    output.WriteLine($"Birth preflight terrain: 2 [{string.Join(", ", floors2)}], 3 [{string.Join(", ", floors3)}].");
                    output.WriteLine(string.Join("; ", reads));
                    foreach (var instruction in arc.Trace.Skip(traceStart))
                        output.WriteLine(instruction.ToString());
                    ArcInstruction[] expected =
                    [
                        new(tick, B, root, 277, 0x8B, EventTraceKind.Implemented),
                        new(tick, B, root, 286, 0x2D, EventTraceKind.Implemented),
                        new(tick, B, root, 288, 0x67, EventTraceKind.Implemented),
                        new(tick, B, root, 290, 0x43, EventTraceKind.Implemented),
                        new(tick, B, root, 292, 0x09, EventTraceKind.Implemented),
                        new(tick, B, root, 294, 0x1A, EventTraceKind.Implemented),
                        new(tick, B, root, waitPc, 0x24, EventTraceKind.Implemented),
                        new(tick, B, 380, 387, 0xFF, EventTraceKind.End),
                        new(tick, B, 388, 427, 0xFF, EventTraceKind.End),
                        new(tick, B, 428, 451, 0xFF, EventTraceKind.End),
                    ];
                    Assert.Equal(expected, arc.Trace.Skip(traceStart));
                    Assert.Equal(new (int, int, int, int?, uint?, uint?)[]
                    {
                        (277, 9, 0, -1, 0, 0), (286, 2, 0, -1, 0, 0), (288, 2, 0, 2, 0, 0),
                        (290, 2, 2, 2, 0, 0), (292, 2, 2, 2, 8, 0), (294, 2, 2, 2, 8, 3), (waitPc, 0, 2, 2, 8, 3),
                    }, reads.Select(read => (read.Pc, read.Size, read.LogicRecord, read.Camera, read.Direction2, read.Animation2)));
                    Assert.Equal((waitPc, 0, 81), suspension);
                    Assert.All(reads, read => Assert.Equal((1, 267, (int?)6, ((double, double, double)?)relativeBirth, (int?)0),
                        (read.Result, read.ReturnPc, read.Slot2, read.Pose2, read.Adjusted2)));
                    Assert.Null(reads[0].Slot3);
                    Assert.Null(reads[0].Pose3);
                    Assert.All(reads.Skip(1), read => Assert.Equal(((int?)7, ((double, double, double)?)homes[1]), (read.Slot3, read.Pose3)));

                    var two = Assert.IsType<EntityScriptProxy>(arc.EntityByRecord(2));
                    var three = Assert.IsType<EntityScriptProxy>(arc.EntityByRecord(3));
                    Assert.Equal((6, (336.5625d, 254d, 48d), (324.5625d, 246d, 48d, 348.5625d, 262d, 80d)),
                        (two.Slot, Position(two), Bounds(two)));
                    Assert.Equal((7, homes[1], (96d, 248d, 32d, 120d, 264d, 64d)), (three.Slot, Position(three), Bounds(three)));
                    foreach (var (block, forceX, direction, anim) in new[] { (two, -159744, 8u, 3u), (three, 0, 0u, 0u) })
                    {
                        var owner = Assert.IsType<CasaEngine.Framework.Scene.Entities.Entity>(block.OwnerEntity);
                        var body = Assert.IsType<CharacterControllerComponent>(block.Controller);
                        output.WriteLine($"Record {block.EntityRefId} slot {block.Slot} type {block.SpriteType}: {Position(block)}, bounds {Bounds(block)}, "
                            + $"{block.Status} flags 0x{block.Flags:X}, motion H1/H2 {Displacements(body)}, "
                            + $"force {block.ForceX}/{block.ForceY}/{block.ForceZ} final {block.FinalForceX}/{block.FinalForceY}, adjusted {block.ForceAdjusted}, "
                            + $"ground {block.IsOnGround}/{body.IsGrounded} Z {block.FloorHeight / (double)one}, collision {block.XCollisionEntity?.EntityRefId}, "
                            + $"anim {block.CurrentAnimationId}/{block.TargetAnimationId} dir {block.CurrentDirection}/{block.TargetDirection}, "
                            + $"queued {owner.World is null}, collidable {host.Collidables.Contains(block)}, root {owner.RootComponent?.LocalTransform.Position}.");
                        Assert.Same(jess.OwnerEntity, block.ParentEntity);
                        Assert.Same(owner, block.LogicContextEntity);
                        Assert.Null(owner.World);
                        Assert.DoesNotContain(owner, world.Entities);
                        Assert.Contains(block, host.Collidables);
                        var pose = Position(block);
                        Assert.Equal(new Vector3((float)pose.X, (float)pose.Y, (float)pose.Z), owner.RootComponent!.LocalTransform.Position);
                        Assert.Equal((25, 25u, 0, 0, 0, 0), (block.SpriteType, block.SpriteTableIndex, block.ProgramIndexes[A], block.ProgramIndexes[C],
                            block.SpriteProgramIndexes[A], block.SpriteProgramIndexes[C]));
                        Assert.Equal((EntityStatus.Normal, 0x6080u, direction, direction, ~0u, anim),
                            (block.Status, block.Flags, block.CurrentDirection, block.TargetDirection, block.CurrentAnimationId, block.TargetAnimationId));
                        Assert.Equal((forceX, 0, 0, forceX, 0, 0, 0, 0, z * one, false),
                            (block.ForceX, block.ForceY, block.ForceZ, block.FinalForceX, block.FinalForceY, block.ForceAdjusted,
                                block.CollidedWithEntityZ, block.IsOnGround, block.FloorHeight, body.IsGrounded));
                        Assert.Equal((0f, 0f, 0f, 0f), Displacements(body));
                        Assert.False(IsBlocked(block, body));
                        Assert.Null(block.PlatformEntity);
                    }
                    Assert.Equal((tick + 1, locked, false, openings, firstPass + 1),
                        (arc.Frame, state.PlayerControlFlags, dialogue.IsOpen, dialogue.OpenSerial, dialogue.PassCountForTests));
                    Assert.Equal(preservedActors, arc.Entities.Where(actor => actor != two && actor != three).Select(ActorState));
                    Assert.Equal(new[] { 2, 3 }, arc.Entities.Except(allExisting).Select(actor => actor.EntityRefId).Order());
                    Assert.Same(two, arc.Proxy.EntityFollowedByCamera);
                    Assert.Equal(432, Assert.Single(arc.SkippedOrExceeded).Pc);
                    Assert.Null(arc.EntityByRecord(5));
                    Assert.False(linkedRan);
                    Assert.Empty(breakPcs);
                    Assert.False(IsBlocked(jess, jessController));
                    Assert.False(IsBlocked(hero, controller));
                    Assert.True(jessController.IsGrounded);
                    Assert.True(controller.IsGrounded);
                    Assert.Equal((0f, 0f, 0f, 0f), Displacements(jessController));
                    Assert.Equal((0f, 0f, 0f, 0f), Displacements(controller));
                    Assert.Equal((false, false, false), (warp.HasPendingArrival, warp.IsTransitionInProgress, state.IsWarpDisabled));
                    Assert.Null(warp.PendingWorldPathForTests);
                    Assert.Null(state.InteractLatchEntity);
                    Assert.Equal((0u, 0u, 0u), (state.TickPad.ButtonsHold, state.TickPad.ButtonsJustPressed, state.TickPad.ButtonsReleased));
                    AssertMapState(thresholdTaken: true, expectedInventory: grantedInventory);
                    if (measureBlockForceWait)
                        MeasureBlockForceWait(two, three, grantedInventory);

                    float[] ProbeBlock((double X, double Y, double Z) pose, double dx)
                    {
                        double left = Math.Floor(pose.X) - 12 + Math.Min(dx, 0), right = pose.X + 12;
                        double top = Math.Floor(pose.Y) - 8, bottom = pose.Y + 8;
                        Assert.DoesNotContain(allExisting, actor =>
                        {
                            var bounds = Bounds(actor);
                            return bounds.X0 < right && bounds.X1 > left && bounds.Y0 < bottom && bounds.Y1 > top
                                && bounds.Z0 < pose.Z + 32 && bounds.Z1 > pose.Z;
                        });
                        var elevations = new HashSet<float>();
                        for (int x = (int)Math.Floor(left); x < right; x++)
                        for (int y = (int)Math.Floor(top); y < bottom; y++)
                        {
                            Assert.True(field.TrySampleGround(new Vector3(x, y, (float)pose.Z + 3f), float.MaxValue, mask, out var sample));
                            Assert.Equal(Vector3.UnitZ, sample.Normal);
                            Assert.Null(PortalScanner.FindPortalAtTile(host.Portals, x / 24, y / 16));
                            elevations.Add(sample.GroundHeight);
                        }
                        return elevations.Order().ToArray();
                    }
                }

                void MeasureBlockForceWait(EntityScriptProxy block, EntityScriptProxy peer, short[] grantedInventory)
                {
                    const int start = 1900, bound = 64, contactBound = 24, waitPc = 296;
                    const float step = 2.4375f;
                    Assert.Equal(start, arc.Frame);
                    Assert.Equal(new[] { 0x24, 0x1A, 0, 0xBD, 0x3D, 0, 0x37, 0x14 }, document.Codes[waitPc..304]);
                    Assert.NotNull(block.AnimSetsByAnim);
                    Assert.Equal((0, 208), ((int)block.AnimSetsByAnim[0].Speed, (int)block.AnimSetsByAnim[3].Speed));
                    Assert.Null(host.SoundPlayer);
                    var owner = Assert.IsType<CasaEngine.Framework.Scene.Entities.Entity>(block.OwnerEntity);
                    var body = Assert.IsType<CharacterControllerComponent>(block.Controller);
                    var collision = Assert.IsType<CollisionComponent>(owner.GetComponent<CollisionComponent>());
                    var fixture = Assert.Single(collision.Fixtures);
                    var box = Assert.IsType<Box>(fixture.Shape);
                    var root = owner.RootComponent!;
                    var offset = collision.Position - root.Position + fixture.LocalPosition;
                    var half = box.Size / 2f;
                    var extents = Bounds(block);
                    var initial = root.Position;
                    float endX = initial.X - bound * step, reach = initial.Z + offset.Z - half.Z + body.Settings.StepHeight;
                    var walkMask = body.Settings.WalkabilityMask;
                    Assert.Equal(0x40u, walkMask);
                    Assert.Equal(CellsCollisionField.WalkabilityMaskFor(block.Flags), walkMask);
                    Assert.Equal(Vector3.UnitZ, world.PhysicsWorld.SpacePolicy.Up);
                    Assert.Equal(0f, body.Settings.Gravity);
                    Assert.False(block.HasLogicalZ);
                    Assert.Equal((0, 0, 0), (block.ForceZ, block.IsOnGround, peer.IsOnGround));
                    Assert.Null(block.RidingEntity);
                    Assert.Null(peer.RidingEntity);
                    Assert.Equal((new Vector3(12, 8, 16), new Vector3(0, 0, 16)), (half, offset));
                    Assert.DoesNotContain(host.Collidables, actor =>
                    {
                        if (actor == block)
                            return false;
                        var other = Bounds(actor);
                        return other.X0 < extents.X1 && other.X1 > endX - half.X && other.Y0 < extents.Y1 && other.Y1 > extents.Y0
                            && other.Z0 < extents.Z1 && other.Z1 > extents.Z0;
                    });
                    var floors = new SortedSet<float>();
                    var blockers = new List<(int X, int Y, float Height, int Walkability, int GroundProperty)>();
                    for (int x = (int)MathF.Floor(initial.X + half.X); x >= 0; --x)
                    for (int y = (int)extents.Y0; y < extents.Y1; ++y)
                    {
                        var point = new Vector3(x, y, reach);
                        Assert.True(field.TrySampleGround(point, float.MaxValue, walkMask, out var sample));
                        if (x >= MathF.Floor(endX - half.X))
                        {
                            Assert.Equal(Vector3.UnitZ, sample.Normal);
                            Assert.True(sample.IsWalkable && sample.GroundHeight < initial.Z, $"Unexpected terrain at ({x}, {y}): {sample.GroundHeight}.");
                            Assert.Null(PortalScanner.FindPortalAtTile(host.Portals, x / 24, y / 16));
                            floors.Add(sample.GroundHeight);
                        }
                        if (!sample.IsWalkable || sample.GroundHeight > reach)
                            blockers.Add((x, y, sample.GroundHeight, field.SampleRawWalkability(point), field.SampleGroundProperty(point)));
                    }
                    Assert.Equal(new[] { 16f }, floors);
                    Assert.NotEmpty(blockers);
                    Assert.Equal((71, 246, 80f, 0x41, 0x10), blockers[0]);
                    for (int x = (int)MathF.Floor(initial.X); x >= 132; --x)
                        Assert.False(probe.TryFindObstacle(owner, new Vector3(x, initial.Y, initial.Z), out _), $"Actor obstacle at root X={x}.");
                    Assert.True(probe.TryFindObstacle(owner, new Vector3(MathF.BitDecrement(132f), initial.Y, initial.Z), out var beyond));
                    Assert.Same(peer.OwnerEntity, beyond);
                    int firstPeerStep = (int)MathF.Floor((initial.X - 132f) / step) + 1;
                    Assert.Equal(84, firstPeerStep);
                    Assert.True(firstPeerStep > bound);

                    var zones = data.ObjectLayers.Single(layer => layer.Name == "MapEvents").Objects;
                    for (int column = (int)(endX - half.X) / 24; column <= (int)extents.X1 / 24; column++)
                    for (int row = (int)extents.Y0 / 16; row <= (int)(extents.Y1 - 1) / 16; row++)
                        Assert.Equal(new[] { 1, 2, 3, 4 }, ZonesAt(column, row));
                    Assert.Equal(new[] { 1, 2, 3, 4 }, ZonesAt(hero.TileX, hero.TileY));

                    var physics = world.PhysicsWorld;
                    using var shape = physics.CreateQueryShape(new Box { Size = box.Size - new Vector3(2f * body.Settings.SkinWidth) }, Vector3.One);
                    var end = new Vector3(endX, initial.Y, initial.Z);
                    var channelMask = body.Settings.GetSweepChannelMask();
                    Assert.False(physics.ShapeSweep(shape, Matrix.CreateTranslation(initial), Matrix.CreateTranslation(end),
                        out _, channelMask, body.Settings.HitTriggers, collision));
                    output.WriteLine($"West preflight: box {box.Size}, offset {offset}, start {initial}, end X={endX}, "
                        + $"mask 0x{walkMask:X}/0x{channelMask:X}, Z reach={reach}, floors {string.Join(", ", floors)}, peer {Bounds(peer)}; "
                        + $"first cells beyond the tested band {string.Join("; ", blockers.Take(4))}.");

                    const int rootPc = 140;
                    var actors = arc.Entities.ToArray();
                    var fixedActors = actors.Where(actor => actor != block && actor != peer).Select(ActorState).ToArray();
                    var heroBefore = ActorState(hero);
                    var peerBefore = Position(peer);
                    var peerOwner = Assert.IsType<CasaEngine.Framework.Scene.Entities.Entity>(peer.OwnerEntity);
                    var peerBody = Assert.IsType<CharacterControllerComponent>(peer.Controller);
                    var readings = new List<(int Pc, int Size, int Flag, int Logic, int Opcode, int Result, int Return, int Marker, int Counter,
                        bool Integrated, uint TargetAnimation)>();
                    arc.Runner.TraceSink += entry =>
                    {
                        if (entry.ProgramSlot != B || entry.State.Parameters[0] != rootPc)
                            return;
                        readings.Add((entry.State.CodeIndex, entry.Size, block.ForceAdjusted, hero.LogicEntity?.EntityRefId ?? -1, entry.State.Sp,
                            entry.State.Result, entry.State._34, entry.State.Parameters[1], entry.State.Parameters[2], owner.World == world, block.TargetAnimationId));
                    };
                    int opening = dialogue.OpenSerial, pass = dialogue.PassCountForTests;
                    int firstClip = 0, firstZero = 0, firstFlag = 0;
                    for (int i = 1; i <= bound + (measureBlockContact ? contactBound : 0); ++i)
                    {
                        if (i == bound + 1)
                            ProbeContactBand();
                        int tick = arc.Frame, firstTrace = arc.Trace.Count;
                        int beforeFlag = block.ForceAdjusted, beforeBlocks = block.EntityBlockCount;
                        readings.Clear();
                        linkedRan = false;
                        breakPcs.Clear();
                        var before = Position(block);
                        arc.OneFrame(0.02f);

                        var moved = Position(block);
                        var contact = body.LastContact;
                        if (i == 1 || i == bound || i == bound + contactBound || IsBlocked(block, body) || readings.Count != 1)
                        {
                            output.WriteLine($"Sample {arc.Frame}: {before} -> {moved}, H1/H2 {Displacements(body)}, "
                                + $"flag {block.ForceAdjusted}, force {block.ForceX}/{block.FinalForceX}, floor {block.FloorHeight / (double)one}, "
                                + $"ground {block.IsOnGround}/{body.IsGrounded}, collision {block.XCollisionEntity?.EntityRefId}, "
                                + $"contact {contact.H1Curtailed}/{contact.H2Curtailed}/{contact.SweepHit}, B {string.Join("; ", readings)}, "
                                + $"trace {string.Join("; ", arc.Trace.Skip(firstTrace))}.");
                        }

                        Assert.Equal((start + i, 0x04u, false, opening, pass + i),
                            (arc.Frame, state.PlayerControlFlags, dialogue.IsOpen, dialogue.OpenSerial, dialogue.PassCountForTests));
                        Assert.Equal((0u, 0u, 0u), (state.TickPad.ButtonsHold, state.TickPad.ButtonsJustPressed, state.TickPad.ButtonsReleased));
                        Assert.Same(block, arc.Proxy.EntityFollowedByCamera);
                        Assert.Equal(actors, arc.Entities);
                        Assert.Equal(fixedActors, arc.Entities.Where(actor => actor != block && actor != peer).Select(ActorState));
                        Assert.Equal(heroBefore, ActorState(hero));
                        Assert.Equal(peerBefore, Position(peer));
                        Assert.Same(world, owner.World);
                        Assert.Same(world, peerOwner.World);
                        Assert.Contains(owner, world.Entities);
                        Assert.Contains(peerOwner, world.Entities);
                        Assert.Contains(block, host.Collidables);
                        Assert.Contains(peer, host.Collidables);
                        if (i == 1)
                            Assert.False(physics.ShapeSweep(shape, Matrix.CreateTranslation(root.Position), Matrix.CreateTranslation(end),
                                out _, channelMask, body.Settings.HitTriggers, collision));
                        Assert.Equal((EntityStatus.Normal, 0x6080u), (block.Status, block.Flags));
                        Assert.Equal((EntityStatus.Normal, 0x6080u, 0, false, z * one),
                            (peer.Status, peer.Flags, peer.IsOnGround, peerBody.IsGrounded, peer.FloorHeight));
                        Assert.False(IsBlocked(peer, peerBody));
                        Assert.False(IsBlocked(jess, jessController));
                        Assert.False(IsBlocked(hero, controller));
                        Assert.Equal((false, false, false), (warp.HasPendingArrival, warp.IsTransitionInProgress, state.IsWarpDisabled));
                        Assert.Null(warp.PendingWorldPathForTests);
                        Assert.Null(state.InteractLatchEntity);
                        Assert.False(linkedRan);
                        Assert.Empty(breakPcs);
                        AssertMapState(thresholdTaken: true, expectedInventory: grantedInventory);

                        // The airborne support pass calls Move(0) after XY and resets the controller report.
                        Assert.Equal((0f, 0f, 0f, 0f), Displacements(body));
                        Assert.Equal((0, z * one), (block.LastTickDeltaY, block.FloorHeight));
                        Assert.Equal(((double)initial.Y, (double)initial.Z), (moved.Y, moved.Z));
                        Assert.Equal(new Vector3((float)moved.X, (float)moved.Y, (float)moved.Z), root.Position);
                        Assert.Equal((-159744, 0, 0, -159744, 0, 0), (block.ForceX, block.ForceY, block.ForceZ,
                            block.FinalForceX, block.FinalForceY, block.CollidedWithEntityZ));
                        bool resumed = beforeFlag != 0;
                        uint anim = resumed ? 0u : 3u;
                        Assert.Equal((8u, 8u, anim, anim, 0, false), (block.CurrentDirection, block.TargetDirection, block.CurrentAnimationId,
                            block.TargetAnimationId, block.IsOnGround, body.IsGrounded));
                        Assert.Null(body.LastContact.GroundCollider);
                        Assert.Null(block.PlatformEntity);
                        Assert.Null(block.RidingEntity);
                        if (i < firstPeerStep)
                        {
                            Assert.False(IsBlocked(block, body), $"Unexpected contact before X132 at sample {arc.Frame}.");
                            Assert.Equal(-159744, block.LastTickDeltaX);
                            Assert.Equal(initial.X - i * step, moved.X);
                            Assert.Equal(beforeBlocks, block.EntityBlockCount);
                        }
                        else
                        {
                            Assert.Same(peer, block.XCollisionEntity);
                            Assert.Equal(beforeBlocks + 1, block.EntityBlockCount);
                            Assert.Equal((132d, 254d, 48d), moved);
                            Assert.Equal((120d, 246d, 48d, 144d, 262d, 80d), Bounds(block));
                            Assert.Equal(i == firstPeerStep ? -147456 : 0, block.LastTickDeltaX);
                            Assert.Equal(block.LastTickDeltaX / (double)one, moved.X - before.X);
                            if (firstClip == 0)
                                firstClip = arc.Frame;
                            if (block.LastTickDeltaX == 0 && firstZero == 0)
                                firstZero = arc.Frame;
                            if (block.ForceAdjusted != 0 && firstFlag == 0)
                                firstFlag = arc.Frame;
                        }

                        if (resumed)
                        {
                            Assert.Equal(new (int, int, int, int, int, int, int, int, int, bool, uint)[]
                            {
                                (waitPc, 1, 1, 2, 0x24, 1, 267, 0, 81, true, 3),
                                (297, 2, 1, 2, 0x1A, 1, 267, 0, 81, true, 0),
                                (299, 3, 1, 2, 0xBD, 1, 267, 0, 81, true, 0),
                                (302, 0, 1, 2, 0x37, 1, 267, 302, 0, true, 0),
                            }, readings);
                        }
                        else
                            Assert.Equal((waitPc, 0, 0, 2, 0x24, 1, 267, 0, 81, true, 3u), Assert.Single(readings));
                        ArcInstruction[] expected =
                        [
                            new(tick, B, rootPc, waitPc, 0x24, EventTraceKind.Implemented),
                            ..(resumed ? new ArcInstruction[]
                            {
                                new(tick, B, rootPc, 297, 0x1A, EventTraceKind.Implemented),
                                new(tick, B, rootPc, 299, 0xBD, EventTraceKind.Degraded),
                                new(tick, B, rootPc, 302, 0x37, EventTraceKind.Implemented),
                            } : []),
                            new(tick, B, 380, 387, 0xFF, EventTraceKind.End),
                            new(tick, B, 388, 427, 0xFF, EventTraceKind.End),
                            new(tick, B, 428, 451, 0xFF, EventTraceKind.End),
                        ];
                        Assert.Equal(expected, arc.Trace.Skip(firstTrace));
                        if (resumed)
                            break;
                    }

                    if (measureBlockContact)
                    {
                        output.WriteLine($"Contact milestones: first clip {firstClip}, exact zero {firstZero}, physical flag {firstFlag}; stopped {arc.Frame}.");
                        Assert.Equal((1984, 1985, 1985, 1986), (firstClip, firstZero, firstFlag, arc.Frame));
                    }
                    if (measureBlockDelay)
                        MeasureIdleDelay();
                    if (measureSeptimus)
                        MeasureSeptimusNorth();

                    void MeasureSeptimusNorth()
                    {
                        const int first = 2007, radius = 80, walkPc = 311, eastPc = 324, heroLocked = 4;
                        Assert.Equal(first, arc.Frame);
                        Assert.Equal((305, 1, 0, 2, 0x00, 1, 267, 0, 21, true, 0u), readings[^1]);
                        Assert.Equal(new[]
                        {
                            0x2D, 1, 0x43, 1, 0x09, 0x10, 0x0B, 9, radius, 0,
                            0x5A, 0x82, 8, 0x09, 0x18, 0x5B, 2, 3, 0x18, 0x0B, 9, 144, 0,
                        }, document.Codes[305..328]);
                        Assert.Null(arc.EntityByRecord(1));
                        Assert.Same(block, arc.Proxy.EntityFollowedByCamera);
                        var record = Assert.Single(data.ObjectLayers.Single(layer => layer.Name == "Entities").Objects,
                            entry => entry.CustomProperties["Index"] == "1");
                        int Read(string key) => int.Parse(record.CustomProperties[key], CultureInfo.InvariantCulture);
                        Assert.Equal((1, 131, 12, 0, 0, 130, 0), (Read("IsEnabled"), Read("SpriteDirection"),
                            Read("SpriteTableIndex"), Read("EventCodesA_LoadIndex"), Read("EventCodesC_TickIndex"),
                            Read("EventCodesF_InteractIndex"), Read("Contents")));
                        Assert.Equal((0, 0, 51, 59), (Read("XMin"), Read("YMin"), Read("XMax"), Read("YMax")));
                        Assert.False(EntitySpawnFactory.ShouldSpawnRecord(record, out _));
                        Assert.True(EntitySpawnFactory.ShouldSpawnRecord(record, notCheckSpawnZone: true, out var reason), reason);
                        Assert.Equal(472, document.EventCodesFTable[Read("EventCodesF_InteractIndex") & 0x7F]);
                        Assert.True(EntitySpawnFactory.TryGetPrefabAssetId(record, out var id));
                        var manager = world.Game!.AssetContentManager;
                        var asset = Assert.IsType<AssetInfo>(manager.RuntimeContext?.ResolveAssetInfo?.Invoke(id));
                        Assert.True(File.Exists(manager.ResolveAssetFullPath(asset.FileName)));
                        Assert.True(arc.Proxy.SpriteRecordCatalog.TryGet(id, out var header));
                        Assert.Equal((0, 0, 0, 0, 0), ((int)header.ProgramLoad, (int)header.ProgramTick, (int)header.ProgramTouch,
                            (int)header.ProgramInteract, (int)header.Contents));
                        Assert.Equal((-10, -6, 0, 20, 12, 32), (header.OffsetX, header.OffsetY, header.OffsetZ, header.SizeX, header.SizeY, header.SizeZ));
                        Assert.NotNull(header.AnimSets);
                        var walk = header.AnimSets[9];
                        Assert.Equal((208, 0, 0, 0), (walk.Speed, walk.Acceleration & 0xF, walk.IsZForceApplied, walk.Sfx));
                        var idle = header.AnimSets[0];
                        Assert.Equal((0, 0, 0, 0), (idle.Speed, idle.Acceleration & 0xF, idle.IsZForceApplied, idle.Sfx));
                        int birthX = Read("XPos") * 12 + 12, birthY = Read("YPos") * 8 + 8, birthZ = Read("Height") * 8;
                        Assert.Equal((132, 296, 16), (birthX, birthY, birthZ));
                        var flags = (uint)(header.MoreFlags | header.CanPickup << 8 | header.FlagsPortraitShadowType << 16);
                        Assert.Equal(0x83a180u, flags);
                        var npcMask = CellsCollisionField.WalkabilityMaskFor(flags);
                        var gravity = EntitySpawnFactory.ResolveMapGravitySettings(data);
                        Assert.Equal((0x40u, 128, 4096, 0), (npcMask, gravity.GravityRaw, gravity.ZViscosityRaw, EntitySpawnFactory.ResolveSlideEffectId(data)));
                        float northStep = -AnimationTables.OffsetYList[16] * walk.Speed / (float)one;
                        float eastStep = AnimationTables.OffsetXList[24] * walk.Speed / (float)one;
                        Assert.Equal((1.625f, 2.4375f), (northStep, eastStep));
                        int northTicks = (int)Math.Ceiling(radius / northStep);
                        int budget = northTicks + 1;
                        Assert.Equal((50, 51), (northTicks, budget));
                        Assert.InRange(budget, 1, 64);

                        var allBefore = arc.Entities.ToArray();
                        var statesBefore = allBefore.Select(ActorState).ToArray();
                        var posesBefore = allBefore.Select(Position).ToArray();
                        var turnTargets = EntitySearchService.GetMatchingEntitiesBySearchType(block, 0x82, allBefore, hero);
                        Assert.Contains(hero, turnTargets);
                        Assert.Contains(block, turnTargets);
                        Assert.Contains(peer, turnTargets);
                        if (measureChestLatchRelease)
                        {
                            Assert.Contains(bootChest, turnTargets);
                            Assert.Equal(0u, bootChest.TargetDirection);
                        }
                        foreach (var actor in turnTargets)
                        {
                            Assert.Equal((0, 0), (actor.ForceX, actor.ForceY));
                            if (actor.AnimSetsByAnim?.TryGetValue((int)actor.CurrentAnimationId, out var current) == true)
                                Assert.Equal(0, current.Speed);
                        }
                        Assert.Equal((0u, 0u, 0), (block.CurrentAnimationId, block.TargetAnimationId, block.AnimSetsByAnim[0].Speed));
                        double endNorth = birthY - northTicks * northStep;
                        var zones = data.ObjectLayers.Single(layer => layer.Name == "MapEvents").Objects;
                        Assert.Equal(new[] { 1, 2, 3, 4 }, ZonesAt(hero.TileX, hero.TileY));
                        Assert.Null(PortalScanner.FindPortalAtTile(host.Portals, hero.TileX, hero.TileY));
                        ProbeLane(birthX - 10, birthX + 10, endNorth - 6, birthY + 6);
                        ProbeLane(birthX - 10, birthX + 10 + eastStep, endNorth - 6, endNorth + 6);

                        var septimusReads = new List<(int Pc, int Size, int Logic, int Marker, int X, int Y, int Return, int Result,
                            (double, double, double)? Pose, uint? Direction, uint? Animation)>();
                        arc.Runner.TraceSink += entry =>
                        {
                            if (entry.ProgramSlot != B || entry.State.Parameters[0] != rootPc)
                                return;
                            var npc = arc.EntityByRecord(1);
                            septimusReads.Add((entry.CodeIndex, entry.Size, hero.LogicEntity?.EntityRefId ?? -1, entry.State.Parameters[1],
                                entry.State.Parameters[2], entry.State.Parameters[3], entry.State._34, entry.State.Result,
                                npc is null ? null : Position(npc), npc?.TargetDirection, npc?.TargetAnimationId));
                            if (entry.CodeIndex == 315)
                            {
                                Assert.NotNull(npc);
                                Assert.Equal(8u, npc.TargetDirection);
                                Assert.All(turnTargets, actor => Assert.Equal(8u, actor.TargetDirection));
                                if (measureChestLatchRelease)
                                    Assert.Equal((2057, 8u), (arc.Frame, bootChest.TargetDirection));
                            }
                        };
                        EntityScriptProxy? septimus = null;
                        int initialPass = dialogue.PassCountForTests, serial = dialogue.OpenSerial;
                        for (int i = 1; i <= budget; ++i)
                        {
                            int frame = arc.Frame, firstTrace = arc.Trace.Count;
                            septimusReads.Clear();
                            linkedRan = false;
                            breakPcs.Clear();
                            arc.OneFrame(0.02f);

                            septimus ??= Assert.IsType<EntityScriptProxy>(arc.EntityByRecord(1));
                            var npcBody = Assert.IsType<CharacterControllerComponent>(septimus.Controller);
                            var npcOwner = Assert.IsType<CasaEngine.Framework.Scene.Entities.Entity>(septimus.OwnerEntity);
                            bool last = i == budget;
                            if (i <= 2 || i >= northTicks - 1 || IsBlocked(septimus, npcBody))
                            {
                                output.WriteLine($"Septimus sample {arc.Frame}: slot {septimus.Slot}, pose {Position(septimus)}, flags {septimus.Flags:X}, "
                                    + $"force {septimus.ForceX}/{septimus.ForceY}/{septimus.ForceZ}, grounded {septimus.IsOnGround}/{npcBody.IsGrounded}, "
                                    + $"delta {septimus.LastTickDeltaX}/{septimus.LastTickDeltaY}, contact {septimus.XCollisionEntity?.EntityRefId}, "
                                    + $"H1/H2 {Displacements(npcBody)}, block 2 {block.CurrentAnimationId}/{block.TargetAnimationId}, "
                                    + $"block force {block.ForceX}/{block.ForceY}/{block.ForceZ}, "
                                    + $"reads {string.Join("; ", septimusReads)}, trace {string.Join("; ", arc.Trace.Skip(firstTrace))}.");
                            }
                            Assert.Equal((first + i, (uint)heroLocked, false, serial, initialPass + i),
                                (arc.Frame, state.PlayerControlFlags, dialogue.IsOpen, dialogue.OpenSerial, dialogue.PassCountForTests));
                            Assert.Equal((0u, 0u, 0u), (state.TickPad.ButtonsHold, state.TickPad.ButtonsJustPressed, state.TickPad.ButtonsReleased));
                            Assert.Same(block, arc.Proxy.EntityFollowedByCamera);
                            Assert.Equal(allBefore, arc.Entities.Where(actor => actor != septimus));
                            Assert.Contains(septimus, host.Collidables);
                            if (!last)
                                Assert.Equal(statesBefore, allBefore.Select(ActorState));
                            else
                            {
                                Assert.Equal(posesBefore, allBefore.Select(Position));
                                Assert.Equal((24u, 3u, 3u, 0, 0, 0), (block.TargetDirection, block.CurrentAnimationId,
                                    block.TargetAnimationId, block.ForceX, block.ForceY, block.LastTickDeltaX));
                                Assert.All(turnTargets.Where(actor => actor != block), actor => Assert.Equal(8u, actor.TargetDirection));
                            }
                            Assert.Same(septimus, arc.EntityByRecord(1));
                            Assert.Same(owner, septimus.ParentEntity);
                            Assert.Equal((EntityStatus.Normal, flags, 0x10c, 12u, 8), (septimus.Status, septimus.Flags,
                                septimus.SpriteType, septimus.SpriteTableIndex, septimus.Slot));
                            Assert.Equal(new[] { 0, 0, 0, 0, 0, 130 }, septimus.ProgramIndexes);
                            Assert.All(septimus.SpriteProgramIndexes, index => Assert.Equal(0, index));
                            Assert.Equal(npcMask, npcBody.Settings.WalkabilityMask);
                            Assert.Equal((i == 1 ? null : world), npcOwner.World);
                            Assert.Equal(i != 1, npcBody.IsGrounded);
                            Assert.False(IsBlocked(septimus, npcBody), $"Unexpected contact at sample {arc.Frame}.");
                            Assert.False(IsBlocked(block, body));
                            Assert.False(IsBlocked(peer, peerBody));
                            Assert.False(IsBlocked(hero, controller));
                            Assert.False(IsBlocked(jess, jessController));
                            Assert.Null(septimus.RidingEntity);
                            Assert.Null(septimus.PlatformEntity);
                            Assert.Equal(z * one, septimus.FloorHeight);
                            Assert.Equal(1, septimus.IsOnGround);
                            int dx = last ? (int)(eastStep * one) : 0, dy = last ? 0 : (int)(-northStep * one);
                            Assert.Equal((dx, dy, 0, dx, dy, last ? 24u : 16u, i == 1 ? ~0u : 9u, 9u),
                                (septimus.ForceX, septimus.ForceY, septimus.ForceZ, septimus.LastTickDeltaX, septimus.LastTickDeltaY,
                                    septimus.CurrentDirection, septimus.CurrentAnimationId, septimus.TargetAnimationId));
                            Assert.Equal(i == 1 ? (0f, 0f, 0f, 0f) : last ? (eastStep, eastStep, 0f, 0f) : (0f, 0f, -northStep, -northStep),
                                Displacements(npcBody));
                            Assert.Equal((birthX + (last ? (double)eastStep : 0d), birthY - Math.Min(i, northTicks) * (double)northStep, (double)birthZ),
                                Position(septimus));
                            if (i == 1)
                            {
                                var collision = Assert.IsType<CollisionComponent>(npcOwner.GetComponent<CollisionComponent>());
                                var fixture = Assert.Single(collision.Fixtures);
                                var box = Assert.IsType<Box>(fixture.Shape);
                                var root = npcOwner.RootComponent!;
                                var offset = collision.Position - root.Position + fixture.LocalPosition;
                                Assert.Equal((new Vector3(20, 12, 32), new Vector3(0, 0, 16)), (box.Size, offset));
                                var physics = world.PhysicsWorld;
                                using var shape = physics.CreateQueryShape(new Box { Size = box.Size - new Vector3(2f * npcBody.Settings.SkinWidth) }, Vector3.One);
                                var from = root.Position + offset;
                                var northEnd = new Vector3(birthX, (float)endNorth, birthZ) + offset;
                                Sweep(from, northEnd);
                                Sweep(northEnd, northEnd + Vector3.UnitX * eastStep);

                                void Sweep(Vector3 start, Vector3 end) =>
                                    Assert.False(physics.ShapeSweep(shape, Matrix.CreateTranslation(start), Matrix.CreateTranslation(end),
                                        out _, npcBody.Settings.GetSweepChannelMask(), npcBody.Settings.HitTriggers, collision));
                            }
                            Assert.Equal((z * one, true), (hero.FloorHeight, controller.IsGrounded));
                            Assert.True(jessController.IsGrounded);
                            Assert.Equal((false, false, false), (warp.HasPendingArrival, warp.IsTransitionInProgress, state.IsWarpDisabled));
                            Assert.Null(warp.PendingWorldPathForTests);
                            Assert.Null(state.InteractLatchEntity);
                            Assert.False(linkedRan);
                            Assert.Empty(breakPcs);
                            AssertMapState(thresholdTaken: true, expectedInventory: grantedInventory);

                            ArcInstruction[] expected =
                            [
                                ..(i == 1 ? new ArcInstruction[]
                                {
                                    new(frame, B, rootPc, 305, 0x2D, EventTraceKind.Implemented),
                                    new(frame, B, rootPc, 307, 0x43, EventTraceKind.Implemented),
                                    new(frame, B, rootPc, 309, 0x09, EventTraceKind.Implemented),
                                } : []),
                                new(frame, B, rootPc, walkPc, 0x0B, EventTraceKind.Implemented),
                                ..(last ? new ArcInstruction[]
                                {
                                    new(frame, B, rootPc, 315, 0x5A, EventTraceKind.Implemented),
                                    new(frame, B, rootPc, 318, 0x09, EventTraceKind.Implemented),
                                    new(frame, B, rootPc, 320, 0x5B, EventTraceKind.Implemented),
                                    new(frame, B, rootPc, eastPc, 0x0B, EventTraceKind.Implemented),
                                } : []),
                                new(frame, B, 380, 387, 0xFF, EventTraceKind.End),
                                new(frame, B, 388, 427, 0xFF, EventTraceKind.End),
                                new(frame, B, 428, 451, 0xFF, EventTraceKind.End),
                            ];
                            Assert.Equal(expected, arc.Trace.Skip(firstTrace));
                            var read = Assert.Single(septimusReads, entry => entry.Pc == walkPc);
                            Assert.Equal((last ? 4 : 0, 1, walkPc, birthX * one, birthY * one, 267, 1, (uint?)16, (uint?)9),
                                (read.Size, read.Logic, read.Marker, read.X, read.Y, read.Return, read.Result, read.Direction, read.Animation));
                            if (i == 1)
                            {
                                var born = Assert.Single(septimusReads, entry => entry.Pc == 305);
                                Assert.Equal((2, (birthX, birthY, birthZ), 24u, 0u), (born.Logic,
                                    ((int)born.Pose!.Value.Item1, (int)born.Pose.Value.Item2, (int)born.Pose.Value.Item3),
                                    born.Direction!.Value, born.Animation!.Value));
                                Assert.Equal(1, Assert.Single(septimusReads, entry => entry.Pc == 307).Logic);
                            }
                            if (last)
                            {
                                var east = Assert.Single(septimusReads, entry => entry.Pc == eastPc);
                                Assert.Equal((0, 1, eastPc, (int)(read.Pose!.Value.Item1 * one), (int)(read.Pose.Value.Item2 * one),
                                    267, 1, (uint?)24, (uint?)9),
                                    (east.Size, east.Logic, east.Marker, east.X, east.Y, east.Return, east.Result, east.Direction, east.Animation));
                            }
                        }
                        if (measureSeptimusEast)
                            MeasureSeptimusEast(Assert.IsType<EntityScriptProxy>(septimus));

                        void MeasureSeptimusEast(EntityScriptProxy npc)
                        {
                            const int start = 2058, reach = 144, blockWalkPc = 332, blockReach = 48;
                            Assert.Equal(new[] { 0x0B, 9, reach, 0, 0x1A, 0, 0x43, 2, 0x0B, 3, blockReach, 0 },
                                document.Codes[eastPc..336]);
                            var npcBody = Assert.IsType<CharacterControllerComponent>(npc.Controller);
                            var npcOwner = Assert.IsType<CasaEngine.Framework.Scene.Entities.Entity>(npc.OwnerEntity);
                            var npcStart = Position(npc);
                            var blockStart = Position(block);
                            Assert.Equal((start, (134.4375d, 214.75d, 16d), (132d, 254d, 48d), (108d, 256d, 32d)),
                                (arc.Frame, npcStart, blockStart, Position(peer)));
                            Assert.Equal((0, 1, eastPc, 132 * one, (int)(npcStart.Y * one), 267, 1),
                                (septimusReads[^1].Size, septimusReads[^1].Logic, septimusReads[^1].Marker, septimusReads[^1].X,
                                    septimusReads[^1].Y, septimusReads[^1].Return, septimusReads[^1].Result));
                            var mapEvents = MapEvents(arc);
                            var scene = Assert.Single(mapEvents, entry => document.EventCodesBTable[entry.OriginalProgramBMap & 0x7F] == rootPc);
                            Assert.Same(npc, scene.Entity);
                            Assert.Equal(eastPc, scene.EventData.CodeIndex);
                            Assert.Same(block, arc.Proxy.EntityFollowedByCamera);
                            Assert.True(npc.IsLoadedNormalOrDeactivated);
                            Assert.Same(block, Assert.Single(EntitySearchService.GetMatchingEntitiesBySearchType(npc, 2, arc.Entities, hero)));
                            Assert.Equal((24u, 24u, 9u, 9u, 3u, 3u, false, false, 0, 0, 0),
                                (npc.TargetDirection, block.TargetDirection, npc.CurrentAnimationId, npc.TargetAnimationId,
                                    block.CurrentAnimationId, block.TargetAnimationId, npc.HasLogicalZ, block.HasLogicalZ,
                                    block.ForceX, block.ForceZ, block.ForceAdjusted));
                            var blockWalk = block.AnimSetsByAnim[3];
                            Assert.Equal((208, 0, 0, 0), (blockWalk.Speed, blockWalk.Acceleration & 0xF, blockWalk.IsZForceApplied, blockWalk.Sfx));
                            Assert.Equal((0, 0), (npc.SlideEffectId, block.SlideEffectId));

                            int eastBudget = (int)Math.Ceiling(reach / eastStep);
                            Assert.Equal(60, eastBudget);
                            Assert.InRange(eastBudget, 1, 64);
                            Assert.True((eastBudget - 1) * eastStep < reach && eastBudget * eastStep >= reach);
                            // Septimus has already taken one step. The idle request still leaves one last step on anim 9.
                            Assert.True(Bounds(npc).Y1 < Bounds(block).Y0);
                            ProbeEastLane(npc, npcOwner, npcBody, eastBudget, grounded: true);
                            ProbeEastLane(block, owner, body, eastBudget, grounded: false);

                            var live = arc.Entities.ToArray();
                            var stationary = live.Where(actor => actor != npc && actor != block).Select(ActorState).ToArray();
                            var collidables = host.Collidables.ToArray();
                            int passBefore = dialogue.PassCountForTests, serialBefore = dialogue.OpenSerial;
                            int npcClock = npc.MotionTickCount, blockClock = block.MotionTickCount;
                            int blockContacts = block.EntityBlockCount, npcContacts = npc.EntityBlockCount;
                            for (int i = 1; i <= eastBudget; ++i)
                            {
                                int frame = arc.Frame, firstTrace = arc.Trace.Count;
                                var beforeNpc = Position(npc);
                                var beforeBlock = Position(block);
                                septimusReads.Clear();
                                linkedRan = false;
                                breakPcs.Clear();
                                arc.OneFrame(0.02f);

                                bool last = i == eastBudget;
                                if (i == 1 || i >= eastBudget - 2 || IsBlocked(npc, npcBody) || IsBlocked(block, body))
                                {
                                    output.WriteLine($"East sample {arc.Frame}: Septimus {Position(npc)}, block 2 {Position(block)}, "
                                        + $"H1/H2 {Displacements(npcBody)}/{Displacements(body)}, "
                                        + $"forces X {npc.ForceX}/{block.ForceX}, B {string.Join("; ", septimusReads)}.");
                                }
                                Assert.Equal((start + i, 4u, false, serialBefore, passBefore + i),
                                    (arc.Frame, state.PlayerControlFlags, dialogue.IsOpen, dialogue.OpenSerial, dialogue.PassCountForTests));
                                Assert.Equal((0u, 0u, 0u), (state.TickPad.ButtonsHold, state.TickPad.ButtonsJustPressed, state.TickPad.ButtonsReleased));
                                Assert.Same(block, arc.Proxy.EntityFollowedByCamera);
                                Assert.Same(last ? block : npc, scene.Entity);
                                Assert.Equal(last ? blockWalkPc : eastPc, scene.EventData.CodeIndex);
                                Assert.Equal(live, arc.Entities);
                                Assert.Equal(collidables, host.Collidables);
                                Assert.Equal(stationary, live.Where(actor => actor != npc && actor != block).Select(ActorState));
                                Assert.Equal((npcClock + i, blockClock + i), (npc.MotionTickCount, block.MotionTickCount));
                                Assert.Equal((blockContacts, npcContacts), (block.EntityBlockCount, npc.EntityBlockCount));
                                AssertMove(npc, npcBody, npcStart, i, 1, last ? 0u : 9u);
                                AssertMove(block, body, blockStart, i, 0, 3);
                                Assert.Equal((eastStep, eastStep, 0f, 0f), Displacements(npcBody));
                                Assert.False(IsBlocked(peer, peerBody));
                                Assert.False(IsBlocked(hero, controller));
                                Assert.False(IsBlocked(jess, jessController));
                                Assert.Equal((false, false, false), (warp.HasPendingArrival, warp.IsTransitionInProgress, state.IsWarpDisabled));
                                Assert.Null(warp.PendingWorldPathForTests);
                                Assert.Null(state.InteractLatchEntity);
                                Assert.False(linkedRan);
                                Assert.Empty(breakPcs);
                                AssertMapState(thresholdTaken: true, expectedInventory: grantedInventory);

                                ArcInstruction[] expected =
                                [
                                    new(frame, B, rootPc, eastPc, 0x0B, EventTraceKind.Implemented),
                                    ..(last ? new ArcInstruction[]
                                    {
                                        new(frame, B, rootPc, 328, 0x1A, EventTraceKind.Implemented),
                                        new(frame, B, rootPc, 330, 0x43, EventTraceKind.Implemented),
                                        new(frame, B, rootPc, blockWalkPc, 0x0B, EventTraceKind.Implemented),
                                    } : []),
                                    new(frame, B, 380, 387, 0xFF, EventTraceKind.End),
                                    new(frame, B, 388, 427, 0xFF, EventTraceKind.End),
                                    new(frame, B, 428, 451, 0xFF, EventTraceKind.End),
                                ];
                                Assert.Equal(expected, arc.Trace.Skip(firstTrace));
                                var read = septimusReads[0];
                                int distance = ((int)((beforeNpc.X - 132) * one)) >> 16;
                                Assert.Equal(last, distance >= reach);
                                Assert.Equal((eastPc, last ? 4 : 0, 1, eastPc, 132 * one, (int)(npcStart.Y * one), 267, 1,
                                    ((double, double, double)?)beforeNpc, (uint?)24, (uint?)9), read);
                                if (last)
                                {
                                    Assert.Equal((328, 2, 1, (uint?)0), (septimusReads[1].Pc, septimusReads[1].Size,
                                        septimusReads[1].Logic, septimusReads[1].Animation));
                                    Assert.Equal((330, 2, 2, 1), (septimusReads[2].Pc, septimusReads[2].Size,
                                        septimusReads[2].Logic, septimusReads[2].Result));
                                    var wait = septimusReads[3];
                                    Assert.Equal((blockWalkPc, 0, 2, blockWalkPc, (int)(beforeBlock.X * one), (int)(beforeBlock.Y * one), 267, 1),
                                        (wait.Pc, wait.Size, wait.Logic, wait.Marker, wait.X, wait.Y, wait.Return, wait.Result));
                                }
                            }
                            if (measureSeptimusBlockExit)
                                MeasureBlockExit();

                            void MeasureBlockExit()
                            {
                                const int begin = 2118, openPc = 346, waitPc = 349;
                                const uint locked = GameState.PlayerControlBits.ControlLocked, message = locked | GameState.PlayerControlBits.MessageBox;
                                const string node = "M249_S004";
                                Assert.Equal(new[]
                                {
                                    0x0B, 3, blockReach, 0, 0x1A, 0, 0x67, 0x81, 0x43, 1, 0x2E, 2, 0x2E, 3, 0x0D, 0x84, 1, 0x39,
                                }, document.Codes[blockWalkPc..(waitPc + 1)]);
                                var origin = Position(block);
                                var idlePose = Position(npc);
                                var peerPose = Position(peer);
                                var peerOwner = Assert.IsType<CasaEngine.Framework.Scene.Entities.Entity>(peer.OwnerEntity);
                                Assert.Equal((begin, (278.25d, 254d, 48d), (280.6875d, 214.75d, 16d), (108d, 256d, 32d)),
                                    (arc.Frame, origin, idlePose, peerPose));
                                Assert.Equal((blockWalkPc, blockWalkPc, 275.8125d, 254d, 267, 1),
                                    (scene.EventData.CodeIndex, scene.EventData.Parameters[1], scene.EventData.Parameters[2] / (double)one,
                                        scene.EventData.Parameters[3] / (double)one, scene.EventData._34, scene.EventData.Result));
                                Assert.Same(block, scene.Entity);
                                Assert.Same(block, arc.Proxy.EntityFollowedByCamera);
                                Assert.Equal((0u, 0u, 159744, 3u, 3u, 24u), (npc.CurrentAnimationId, npc.TargetAnimationId, npc.ForceX,
                                    block.CurrentAnimationId, block.TargetAnimationId, block.TargetDirection));
                                Assert.Equal((6, 7), (block.Slot, peer.Slot));
                                Assert.Same(hero, Assert.Single(EntitySearchService.GetMatchingEntitiesBySearchType(block, 0x81, arc.Entities, hero)));
                                Assert.Same(npc, Assert.Single(EntitySearchService.GetMatchingEntitiesBySearchType(block, 1, arc.Entities, hero)));
                                Assert.Same(block, Assert.Single(EntitySearchService.GetMatchingEntitiesBySearchType(npc, 2, arc.Entities, hero)));
                                Assert.Same(peer, Assert.Single(EntitySearchService.GetMatchingEntitiesBySearchType(npc, 3, arc.Entities, hero)));
                                Assert.Null(block.PlatformEntity);
                                Assert.Null(peer.PlatformEntity);
                                Assert.Null(npc.RidingEntity);
                                Assert.Null(PortalScanner.FindPortalAtTile(host.Portals, hero.TileX, hero.TileY));
                                Assert.Equal(new[] { 1, 2, 3, 4 }, ZonesAt(hero.TileX, hero.TileY));

                                Assert.True(dialogue.HasPresenter);
                                Assert.False(dialogue.IsOpen);
                                var asset = Assert.IsType<DialogueAsset>(arc.Runner.MapDialogueAsset);
                                var program = global::Yarn.Program.Parser.ParseFrom(asset.ProgramBytes);
                                Assert.True(program.Nodes.TryGetValue(node, out var compiled), $"Missing {node}.");
                                Assert.Empty(program.InitialValues);
                                Assert.Equal(new[]
                                {
                                    global::Yarn.Instruction.InstructionTypeOneofCase.RunLine,
                                    global::Yarn.Instruction.InstructionTypeOneofCase.Return,
                                }, compiled.Instructions.Select(instruction => instruction.InstructionTypeCase));
                                const string lineId = "line:" + node + "_p0";
                                Assert.Equal((lineId, 0), (compiled.Instructions[0].RunLine.LineID, compiled.Instructions[0].RunLine.SubstitutionCount));
                                Assert.True(asset.TryGetLineText(lineId, out var rawPage), $"Missing {lineId}.");
                                var page = YarnLineTextParser.Parse(rawPage);
                                string expectedPage = DialogueCapturePresenter.ToFont3Text(page);
                                Assert.False(asset.LineTexts.ContainsKey("line:" + node + "_p1"));

                                int exitBudget = (int)Math.Ceiling(blockReach / eastStep);
                                Assert.Equal(20, exitBudget);
                                Assert.InRange(exitBudget, 1, 24);
                                ProbeEastLane(block, owner, body, exitBudget - 1, grounded: false);
                                // Even the previous walking step would be clear; the now-current idle set requests zero.
                                ProbeEastLane(npc, npcOwner, npcBody, 1, grounded: true);

                                var survivors = arc.Entities.Where(actor => actor != block && actor != peer).Select(ActorState).ToArray();
                                var terminalReads = new List<(int Pc, int Size, EntityScriptProxy? Logic, EntityScriptProxy? Camera,
                                    uint Animation, EntityStatus Block, EntityStatus Peer, int Result, int Return)>();
                                arc.Runner.TraceSink += entry =>
                                {
                                    if (entry.ProgramSlot == B && entry.State.Parameters[0] == rootPc && entry.CodeIndex is >= blockWalkPc and <= waitPc)
                                        terminalReads.Add((entry.CodeIndex, entry.Size, hero.LogicEntity, arc.Proxy.EntityFollowedByCamera,
                                            block.TargetAnimationId, block.Status, peer.Status, entry.State.Result, entry.State._34));
                                };
                                int initialPass = dialogue.PassCountForTests, serial = dialogue.OpenSerial;
                                int move2 = block.MotionTickCount, move3 = peer.MotionTickCount, move1 = npc.MotionTickCount;
                                for (int i = 1; i <= exitBudget; ++i)
                                {
                                    int tick = arc.Frame, firstTrace = arc.Trace.Count;
                                    var before = Position(block);
                                    int testedWidth = Math.Abs(scene.EventData.Parameters[2] - block.PosX) >> 16;
                                    terminalReads.Clear();
                                    septimusReads.Clear();
                                    linkedRan = false;
                                    breakPcs.Clear();
                                    arc.OneFrame(0.02f);

                                    bool last = i == exitBudget;
                                    if (i == 1 || i >= exitBudget - 2 || IsBlocked(block, body))
                                    {
                                        output.WriteLine($"Block exit {arc.Frame}: prior {before}, distance {testedWidth}, "
                                            + $"after {Position(block)}, force {block.ForceX}/{block.FinalForceX}, delta {block.LastTickDeltaX}, "
                                            + $"motion {block.MotionTickCount - move2}/{peer.MotionTickCount - move3}, "
                                            + $"status {block.Status}/{peer.Status}, queued {owner.ToBeRemoved}/{peerOwner.ToBeRemoved}, "
                                            + $"camera {arc.Proxy.EntityFollowedByCamera?.EntityRefId}, "
                                            + $"Septimus {Position(npc)} force {npc.ForceX}, dialogue {dialogue.IsOpen}, "
                                            + $"name slot {dialogue.NameBox.NameId:X}/{dialogue.NameBox.IsSlotOpen}, portrait {dialogue.PortraitSpeaker?.EntityRefId}, "
                                            + $"PC {scene.EventData.CodeIndex}, reads {string.Join("; ", terminalReads.Select(read => (read.Pc, read.Size, read.Result)))}.");
                                    }
                                    Assert.Equal((begin + i, initialPass + i, serial + (last ? 1 : 0), last, false, last ? message : locked),
                                        (arc.Frame, dialogue.PassCountForTests, dialogue.OpenSerial, dialogue.IsOpen, dialogue.IsAwaitingChoice, state.PlayerControlFlags));
                                    Assert.Equal((0u, 0u, 0u), (state.TickPad.ButtonsHold, state.TickPad.ButtonsJustPressed, state.TickPad.ButtonsReleased));
                                    Assert.Equal(last, testedWidth >= blockReach);
                                    Assert.Same(last ? npc : block, scene.Entity);
                                    Assert.Same(last ? hero : block, arc.Proxy.EntityFollowedByCamera);
                                    Assert.Equal(last ? waitPc : blockWalkPc, scene.EventData.CodeIndex);
                                    Assert.Equal(survivors, arc.Entities.Where(actor => actor != block && actor != peer).Select(ActorState));
                                    Assert.Equal(last ? survivors.Length : survivors.Length + 2, arc.Entities.Count);
                                    Assert.Equal((idlePose, peerPose, move1 + i), (Position(npc), Position(peer), npc.MotionTickCount));
                                    Assert.Equal((0, 0, 0, 0, 0, 1, true, z * one), (npc.ForceX, npc.FinalForceX, npc.ForceZ,
                                        npc.LastTickDeltaX, npc.LastTickDeltaY, npc.IsOnGround, npcBody.IsGrounded, npc.FloorHeight));
                                    Assert.False(IsBlocked(npc, npcBody));
                                    Assert.False(IsBlocked(hero, controller));
                                    Assert.False(IsBlocked(jess, jessController));
                                    Assert.True(controller.IsGrounded);
                                    Assert.True(jessController.IsGrounded);
                                    Assert.Equal((false, false, false), (warp.HasPendingArrival, warp.IsTransitionInProgress, state.IsWarpDisabled));
                                    Assert.Null(warp.PendingWorldPathForTests);
                                    Assert.Null(state.InteractLatchEntity);
                                    Assert.False(linkedRan);
                                    Assert.Empty(breakPcs);
                                    AssertMapState(thresholdTaken: true, expectedInventory: grantedInventory);

                                    ArcInstruction[] expected =
                                    [
                                        new(tick, B, rootPc, blockWalkPc, 0x0B, EventTraceKind.Implemented),
                                        ..(last ? new ArcInstruction[]
                                        {
                                            new(tick, B, rootPc, 336, 0x1A, EventTraceKind.Implemented),
                                            new(tick, B, rootPc, 338, 0x67, EventTraceKind.Implemented),
                                            new(tick, B, rootPc, 340, 0x43, EventTraceKind.Implemented),
                                            new(tick, B, rootPc, 342, 0x2E, EventTraceKind.Implemented),
                                            new(tick, B, rootPc, 344, 0x2E, EventTraceKind.Implemented),
                                            new(tick, B, rootPc, openPc, 0x0D, EventTraceKind.Implemented),
                                            new(tick, B, rootPc, waitPc, 0x39, EventTraceKind.Implemented),
                                        } : []),
                                        new(tick, B, 380, 387, 0xFF, EventTraceKind.End),
                                        new(tick, B, 388, 427, 0xFF, EventTraceKind.End),
                                        new(tick, B, 428, 451, 0xFF, EventTraceKind.End),
                                    ];
                                    Assert.Equal(expected, arc.Trace.Skip(firstTrace));
                                    var read = terminalReads[0];
                                    Assert.Equal((blockWalkPc, last ? 4 : 0, block, block, 3u, EntityStatus.Normal, EntityStatus.Normal, 1, 267), read);
                                    if (!last)
                                    {
                                        Assert.Single(terminalReads);
                                        AssertMove(block, body, origin, i, 0, 3);
                                        Assert.False(IsBlocked(peer, peerBody));
                                        Assert.Equal((move2 + i, move3 + i), (block.MotionTickCount, peer.MotionTickCount));
                                        Assert.Same(block, arc.EntityByRecord(2));
                                        Assert.Same(peer, arc.EntityByRecord(3));
                                        Assert.Contains(block, host.Collidables);
                                        Assert.Contains(peer, host.Collidables);
                                        continue;
                                    }

                                    var normal = EntityStatus.Normal;
                                    var marked = EntityStatus.FlagToDestroy;
                                    Assert.Equal(new (int, int, EntityScriptProxy?, EntityScriptProxy?, uint, EntityStatus, EntityStatus, int, int)[]
                                    {
                                        (336, 2, block, block, 0u, normal, normal, 1, 267),
                                        (338, 2, block, hero, 0u, normal, normal, 1, 267),
                                        (340, 2, npc, hero, 0u, normal, normal, 1, 267),
                                        (342, 2, npc, hero, 0u, marked, normal, 1, 267),
                                        (344, 2, npc, hero, 0u, marked, marked, 1, 267),
                                        (openPc, 3, npc, hero, 0u, marked, marked, 1, 267),
                                        (waitPc, 0, npc, hero, 0u, marked, marked, 1, 267),
                                    }, terminalReads.Skip(1));
                                    Assert.Equal((before, move2 + i - 1, move3 + i - 1), (Position(block), block.MotionTickCount, peer.MotionTickCount));
                                    // The removed block still carries its last executed step's fields.
                                    Assert.Equal((159744, 159744, 159744), (block.ForceX, block.FinalForceX, block.LastTickDeltaX));
                                    foreach (var removed in new[] { block, peer })
                                    {
                                        Assert.Equal((EntityStatus.Destroyed, -1, -1), (removed.Status, removed.Slot, removed.EntityRefId));
                                        Assert.DoesNotContain(removed, host.Collidables);
                                    }
                                    Assert.Null(arc.EntityByRecord(2));
                                    Assert.Null(arc.EntityByRecord(3));
                                    Assert.True(owner.ToBeRemoved);
                                    Assert.True(peerOwner.ToBeRemoved);
                                    Assert.Contains(owner, world.Entities);
                                    Assert.Contains(peerOwner, world.Entities);
                                    Assert.Equal((0, 1, "slide-in", 3), (dialogue.PageIndexForTests, dialogue.PageCountForTests,
                                        dialogue.Box.Phase, dialogue.CloseMaskForTests));
                                    Assert.Equal((true, 0x10C), (dialogue.NameBox.IsSlotOpen, dialogue.NameBox.NameId));
                                    Assert.Same(npc, dialogue.PortraitSpeaker);
                                    Assert.NotNull(dialogue.PortraitSource);
                                    Assert.Equal(npc.DialoguePortrait, dialogue.PortraitSource);
                                    Assert.True(expectedPage == dialogue.CurrentLineForTests?.Text, $"Unexpected opening page for {node}.");
                                }

                                if (measureSeptimusMessageResume)
                                    MeasureMessageResume();
                                if (measureSeptimusJessMessage)
                                    MeasureJessMessage();

                                void MeasureJessMessage()
                                {
                                    const int start = 2489, retargetPc = 351, jessOpenPc = 353, jessWaitPc = 356;
                                    const string jessNode = "M249_S002", lineId = "line:" + jessNode + "_p0";
                                    Assert.Equal(new[] { 0x43, 0, 0x0D, 0x82, 1, 0x39 }, document.Codes[retargetPc..(jessWaitPc + 1)]);
                                    Assert.Equal((start, retargetPc, 0, 267, 1, locked, false),
                                        (arc.Frame, scene.EventData.CodeIndex, scene.EventData.Parameters[1], scene.EventData._34,
                                            scene.EventData.Result, state.PlayerControlFlags, dialogue.IsOpen));
                                    Assert.Same(npc, scene.Entity);
                                    Assert.Same(hero, arc.Proxy.EntityFollowedByCamera);
                                    Assert.True(npc.IsLoadedNormalOrDeactivated);
                                    Assert.Equal(EntityStatus.Normal, jess.Status);
                                    Assert.Contains(Assert.IsType<CasaEngine.Framework.Scene.Entities.Entity>(jess.OwnerEntity), world.Entities);
                                    Assert.Equal((0, -1, 0x104, (337.125d, 186.5d, 16d)),
                                        (jess.EntityRefId, hero.EntityRefId, jess.SpriteType, Position(jess)));
                                    Assert.Same(jess, Assert.Single(EntitySearchService.GetMatchingEntitiesBySearchType(npc, 0, arc.Entities, hero)));
                                    Assert.Equal(new[] { 1, 2, 3, 4 }, ZonesAt(hero.TileX, hero.TileY));
                                    Assert.Null(PortalScanner.FindPortalAtTile(host.Portals, hero.TileX, hero.TileY));

                                    Assert.True(dialogue.HasPresenter);
                                    Assert.False(dialogue.NameBox.IsSlotOpen);
                                    Assert.Equal(InventoryPortrait.StateIdle, dialogue.Portrait.State);
                                    Assert.NotNull(jess.DialoguePortrait);
                                    Assert.Same(asset, arc.Runner.MapDialogueAsset);
                                    Assert.True(program.Nodes.TryGetValue(jessNode, out var jessCompiled), $"Missing {jessNode}.");
                                    Assert.Equal(new[]
                                    {
                                        global::Yarn.Instruction.InstructionTypeOneofCase.RunLine,
                                        global::Yarn.Instruction.InstructionTypeOneofCase.Return,
                                    }, jessCompiled.Instructions.Select(instruction => instruction.InstructionTypeCase));
                                    Assert.Equal((lineId, 0), (jessCompiled.Instructions[0].RunLine.LineID, jessCompiled.Instructions[0].RunLine.SubstitutionCount));
                                    Assert.True(asset.TryGetLineText(lineId, out var jessRaw), $"Missing {lineId}.");
                                    Assert.False(asset.LineTexts.ContainsKey("line:" + jessNode + "_p1"));
                                    var jessPage = YarnLineTextParser.Parse(jessRaw);
                                    var jessTokens = DialogueDirector.Tokenize(jessPage);
                                    Assert.All(jessTokens, token => Assert.True(token.Kind is DialogueTokenKind.Character
                                        or DialogueTokenKind.MarkedGlyph or DialogueTokenKind.Voice or DialogueTokenKind.Slow));
                                    Assert.Equal(3, jessTokens.Count(token => token.Kind == DialogueTokenKind.Slow));

                                    var live = arc.Entities.ToArray();
                                    var preserved = live.Select(ActorState).ToArray();
                                    var collisions = host.Collidables.ToArray();
                                    int pass = dialogue.PassCountForTests, serial = dialogue.OpenSerial, firstTrace = arc.Trace.Count;
                                    int jessClock = jess.MotionTickCount, septimusClock = npc.MotionTickCount, glyphs = dialogue.Box.GlyphCount;
                                    var opening = new List<(int Pc, int Size, EntityScriptProxy? Logic, EntityScriptProxy? Camera,
                                        bool Open, int Result, int Return)>();
                                    arc.Runner.TraceSink += entry =>
                                    {
                                        if (entry.ProgramSlot == B && entry.State.Parameters[0] == rootPc && entry.CodeIndex is >= retargetPc and <= jessWaitPc)
                                            opening.Add((entry.CodeIndex, entry.Size, hero.LogicEntity, arc.Proxy.EntityFollowedByCamera,
                                                dialogue.IsOpen, entry.State.Result, entry.State._34));
                                    };
                                    linkedRan = false;
                                    breakPcs.Clear();
                                    arc.OneFrame(0.02f);

                                    Assert.Equal(new ArcInstruction[]
                                    {
                                        new(start, B, rootPc, retargetPc, 0x43, EventTraceKind.Implemented),
                                        new(start, B, rootPc, jessOpenPc, 0x0D, EventTraceKind.Implemented),
                                        new(start, B, rootPc, jessWaitPc, 0x39, EventTraceKind.Implemented),
                                        new(start, B, 380, 387, 0xFF, EventTraceKind.End),
                                        new(start, B, 388, 427, 0xFF, EventTraceKind.End),
                                        new(start, B, 428, 451, 0xFF, EventTraceKind.End),
                                    }, arc.Trace.Skip(firstTrace));
                                    Assert.Equal(new (int, int, EntityScriptProxy?, EntityScriptProxy?, bool, int, int)[]
                                    {
                                        (retargetPc, 2, jess, hero, false, 1, 267),
                                        (jessOpenPc, 3, jess, hero, true, 1, 267),
                                        (jessWaitPc, 0, jess, hero, true, 1, 267),
                                    }, opening);
                                    Assert.Equal((start + 1, jessWaitPc, 0, 267, 1, pass + 1, serial + 1, message, true, false), (arc.Frame,
                                        scene.EventData.CodeIndex, scene.EventData.Parameters[1], scene.EventData._34, scene.EventData.Result,
                                        dialogue.PassCountForTests, dialogue.OpenSerial, state.PlayerControlFlags, dialogue.IsOpen, dialogue.IsAwaitingChoice));
                                    Assert.Same(jess, scene.Entity);
                                    Assert.Same(hero, arc.Proxy.EntityFollowedByCamera);
                                    Assert.Equal((0, 1, "slide-in", 3, glyphs), (dialogue.PageIndexForTests, dialogue.PageCountForTests,
                                        dialogue.Box.Phase, dialogue.CloseMaskForTests, dialogue.Box.GlyphCount));
                                    Assert.True(DialogueCapturePresenter.ToFont3Text(jessPage) == dialogue.CurrentLineForTests?.Text,
                                        $"Unexpected opening page for {jessNode}.");
                                    Assert.Equal((true, 0x104), (dialogue.NameBox.IsSlotOpen, dialogue.NameBox.NameId));
                                    Assert.Same(jess, dialogue.PortraitSpeaker);
                                    Assert.Equal(jess.DialoguePortrait, dialogue.PortraitSource);
                                    Assert.Equal((jessClock + 1, septimusClock + 1), (jess.MotionTickCount, npc.MotionTickCount));
                                    Assert.Equal(preserved, arc.Entities.Select(ActorState));
                                    Assert.Equal(collisions, host.Collidables);
                                    Assert.DoesNotContain(owner, world.Entities);
                                    Assert.DoesNotContain(peerOwner, world.Entities);
                                    Assert.Null(arc.EntityByRecord(2));
                                    Assert.Null(arc.EntityByRecord(3));
                                    foreach (var (actor, mover) in new[] { (hero, controller), (jess, jessController), (npc, npcBody) })
                                    {
                                        Assert.Equal((0, 0, 0, 0, 0, 0, 0), (actor.ForceX, actor.ForceY, actor.ForceZ,
                                            actor.FinalForceX, actor.FinalForceY, actor.LastTickDeltaX, actor.LastTickDeltaY));
                                        Assert.True(mover.IsGrounded);
                                        Assert.False(IsBlocked(actor, mover));
                                    }
                                    Assert.Equal((0u, 0u, 0u), (state.TickPad.ButtonsHold, state.TickPad.ButtonsJustPressed, state.TickPad.ButtonsReleased));
                                    Assert.Equal((false, false, false), (warp.HasPendingArrival, warp.IsTransitionInProgress, state.IsWarpDisabled));
                                    Assert.Null(warp.PendingWorldPathForTests);
                                    Assert.Null(state.InteractLatchEntity);
                                    Assert.False(linkedRan);
                                    Assert.Empty(breakPcs);
                                    AssertMapState(thresholdTaken: true, expectedInventory: grantedInventory);
                                    output.WriteLine($"{jessNode}: sample {arc.Frame}, B targets record {scene.Entity?.EntityRefId}, "
                                        + $"camera remains on hero, PC {scene.EventData.CodeIndex}, serial {dialogue.OpenSerial}, mode 1 mask {dialogue.CloseMaskForTests}.");

                                    if (measureSeptimusSecondMessage)
                                        MeasureJessMessageResume();

                                    if (measureSeptimusSecondMessageResume)
                                        MeasureSecondSeptimusMessageResume();

                                    if (measureSeptimusSceneEnd)
                                        MeasureSceneEnd();

                                    if (measureChestApproach)
                                        MeasureChestApproach();

                                    if (measureChestLatchRelease)
                                        MeasureChestLatchRelease();

                                    void MeasureJessMessageResume()
                                    {
                                        const int openedAt = 2490, switchPc = 357, nextOpenPc = 359, nextWaitPc = 362;
                                        const int slidePasses = 18, stepDelay = 4;
                                        const string nextNode = "M249_S005", nextLine = "line:" + nextNode + "_p0";
                                        Assert.Equal(new[] { 0x39, 0x43, 1, 0x0D, 0x85, 1, 0x39 }, document.Codes[jessWaitPc..(nextWaitPc + 1)]);
                                        Assert.Equal((openedAt, jessWaitPc, 0, 267, 1, message, true, false), (arc.Frame, scene.EventData.CodeIndex,
                                            scene.EventData.Parameters[1], scene.EventData._34, scene.EventData.Result, state.PlayerControlFlags,
                                            dialogue.IsOpen, dialogue.IsAwaitingChoice));
                                        Assert.Same(jess, scene.Entity);
                                        Assert.Same(hero, arc.Proxy.EntityFollowedByCamera);
                                        Assert.Null(PortalScanner.FindPortalAtTile(host.Portals, hero.TileX, hero.TileY));
                                        Assert.True(jess.IsLoadedNormalOrDeactivated);
                                        Assert.Same(npc, Assert.Single(EntitySearchService.GetMatchingEntitiesBySearchType(jess, 1, arc.Entities, hero)));
                                        Assert.NotNull(npc.DialoguePortrait);
                                        Assert.True(program.Nodes.TryGetValue(nextNode, out var nextCompiled), $"Missing {nextNode}.");
                                        Assert.Equal(new[]
                                        {
                                            global::Yarn.Instruction.InstructionTypeOneofCase.RunLine,
                                            global::Yarn.Instruction.InstructionTypeOneofCase.Return,
                                        }, nextCompiled.Instructions.Select(instruction => instruction.InstructionTypeCase));
                                        Assert.Equal((nextLine, 0), (nextCompiled.Instructions[0].RunLine.LineID, nextCompiled.Instructions[0].RunLine.SubstitutionCount));
                                        Assert.True(asset.TryGetLineText(nextLine, out var nextRaw), $"Missing {nextLine}.");
                                        Assert.False(asset.LineTexts.ContainsKey("line:" + nextNode + "_p1"));
                                        var nextPage = YarnLineTextParser.Parse(nextRaw);
                                        Assert.All(DialogueDirector.Tokenize(nextPage), token => Assert.True(token.Kind is DialogueTokenKind.Character
                                            or DialogueTokenKind.MarkedGlyph or DialogueTokenKind.NewLine or DialogueTokenKind.Voice));

                                        int marks = jessTokens.Count(token => token.Kind == DialogueTokenKind.MarkedGlyph);
                                        int letters = jessTokens.Count(token => token.Kind == DialogueTokenKind.Character);
                                        int slows = jessTokens.Count(token => token.Kind == DialogueTokenKind.Slow);
                                        int voices = jessTokens.Count(token => token.Kind == DialogueTokenKind.Voice);
                                        int lineBreaks = jessTokens.Count(token => token.Kind == DialogueTokenKind.NewLine);
                                        Assert.Equal((25, 2, 3, 1, 0), (letters, marks, slows, voices, lineBreaks));
                                        int budget = 2 * slidePasses + 1 + (letters + marks + 2 * slows) * stepDelay + 2;
                                        Assert.Equal(171, budget);
                                        var expectedGlyphFrames = new List<int>();
                                        int nextStep = openedAt + slidePasses + 1;
                                        foreach (var token in jessTokens)
                                        {
                                            if (token.Kind == DialogueTokenKind.Voice)
                                                continue;
                                            if (token.Kind != DialogueTokenKind.Slow)
                                                expectedGlyphFrames.Add(nextStep);
                                            nextStep += token.Kind == DialogueTokenKind.Slow ? 2 * stepDelay : stepDelay;
                                        }
                                        int expectedReady = nextStep;
                                        Assert.Equal(openedAt + budget - slidePasses - 2, expectedReady);
                                        var box = dialogue.Box;
                                        Assert.Equal(("slide-in", 3, 3, 3), (box.Phase, box.TextFlags, box.ScrollMode, box.CloseMode));
                                        int oldSerial = dialogue.OpenSerial, oldPass = dialogue.PassCountForTests, routeStart = arc.Trace.Count;
                                        int glyphStart = box.GlyphCount;
                                        int readyAt = 0, edgeAt = 0, closingAt = 0, resumedAt = 0;
                                        var glyphFrames = new List<int>();
                                        var resume = new List<(int Pc, int Size, EntityScriptProxy? Logic, EntityScriptProxy? Camera, bool Open,
                                            uint Control, int Serial, int Marker, int Result, int Return)>();
                                        arc.Runner.TraceSink += entry =>
                                        {
                                            if (entry.ProgramSlot == B && entry.State.Parameters[0] == rootPc && entry.CodeIndex is >= jessWaitPc and <= nextWaitPc)
                                                resume.Add((entry.CodeIndex, entry.Size, hero.LogicEntity, arc.Proxy.EntityFollowedByCamera,
                                                    dialogue.IsOpen, state.PlayerControlFlags, dialogue.OpenSerial, entry.State.Parameters[1],
                                                    entry.State.Result, entry.State._34));
                                        };
                                        for (int i = 1; i <= budget; ++i)
                                        {
                                            int tick = arc.Frame, traceStart = arc.Trace.Count, previousGlyphs = box.GlyphCount;
                                            uint held = state.TickPad.ButtonsHold;
                                            resume.Clear();
                                            opening.Clear();
                                            septimusReads.Clear();
                                            linkedRan = false;
                                            breakPcs.Clear();
                                            bool press = readyAt != 0 && edgeAt == 0;
                                            if (press)
                                            {
                                                Assert.True(box.IsWaitingForPress && box.IsTypingDone && (box.CloseMode & 2) != 0);
                                                Assert.Equal(0u, held);
                                                arc.Press(PadState.Square, 0.02f);
                                                edgeAt = arc.Frame;
                                            }
                                            else
                                            {
                                                arc.OneFrame(0.02f);
                                            }

                                            Assert.NotEmpty(resume);
                                            bool advanced = resume[0].Size != 0;
                                            ArcInstruction[] expected =
                                            [
                                                new(tick, B, rootPc, jessWaitPc, 0x39, EventTraceKind.Implemented),
                                                ..(advanced ? new ArcInstruction[]
                                                {
                                                    new(tick, B, rootPc, switchPc, 0x43, EventTraceKind.Implemented),
                                                    new(tick, B, rootPc, nextOpenPc, 0x0D, EventTraceKind.Implemented),
                                                    new(tick, B, rootPc, nextWaitPc, 0x39, EventTraceKind.Implemented),
                                                } : []),
                                                new(tick, B, 380, 387, 0xFF, EventTraceKind.End),
                                                new(tick, B, 388, 427, 0xFF, EventTraceKind.End),
                                                new(tick, B, 428, 451, 0xFF, EventTraceKind.End),
                                            ];
                                            Assert.Equal(expected, arc.Trace.Skip(traceStart));
                                            Assert.Equal(advanced ? 4 : 1, resume.Count);
                                            Assert.Equal((jessWaitPc, advanced ? 1 : 0, jess, hero, !advanced, advanced ? locked : message,
                                                oldSerial, 0, 1, 267), resume[0]);
                                            Assert.Equal((openedAt + i, oldPass + i, oldSerial + (advanced ? 1 : 0), message, true, false),
                                                (arc.Frame, dialogue.PassCountForTests, dialogue.OpenSerial, state.PlayerControlFlags,
                                                    dialogue.IsOpen, dialogue.IsAwaitingChoice));
                                            Assert.Same(advanced ? npc : jess, scene.Entity);
                                            Assert.Same(hero, arc.Proxy.EntityFollowedByCamera);
                                            Assert.Equal(advanced ? nextWaitPc : jessWaitPc, scene.EventData.CodeIndex);
                                            uint pressed = press ? PadState.Square : 0u;
                                            Assert.Equal((pressed, pressed, press ? 0u : held), (state.TickPad.ButtonsHold,
                                                state.TickPad.ButtonsJustPressed, state.TickPad.ButtonsReleased));
                                            Assert.Equal(preserved, arc.Entities.Select(ActorState));
                                            Assert.Equal(collisions, host.Collidables);
                                            Assert.Equal((jessClock + 1 + i, septimusClock + 1 + i), (jess.MotionTickCount, npc.MotionTickCount));
                                            Assert.DoesNotContain(owner, world.Entities);
                                            Assert.DoesNotContain(peerOwner, world.Entities);
                                            foreach (var (actor, mover) in new[] { (hero, controller), (jess, jessController), (npc, npcBody) })
                                            {
                                                Assert.Equal((0, 0, 0, 0, 0, 0, 0), (actor.ForceX, actor.ForceY, actor.ForceZ,
                                                    actor.FinalForceX, actor.FinalForceY, actor.LastTickDeltaX, actor.LastTickDeltaY));
                                                Assert.True(mover.IsGrounded);
                                                Assert.False(IsBlocked(actor, mover));
                                            }
                                            Assert.Equal((false, false, false), (warp.HasPendingArrival, warp.IsTransitionInProgress, state.IsWarpDisabled));
                                            Assert.Null(warp.PendingWorldPathForTests);
                                            Assert.Null(state.InteractLatchEntity);
                                            Assert.False(linkedRan);
                                            Assert.Empty(breakPcs);
                                            AssertMapState(thresholdTaken: true, expectedInventory: grantedInventory);
                                            Assert.Equal(0, box.ScrollPixels);
                                            Assert.InRange(box.GlyphCount - previousGlyphs, 0, 1);
                                            if (box.GlyphCount != previousGlyphs)
                                                glyphFrames.Add(arc.Frame);
                                            if (readyAt == 0 && box.IsWaitingForPress)
                                            {
                                                Assert.True(box.IsTypingDone);
                                                Assert.Equal("typed", box.Phase);
                                                Assert.Equal(letters + marks, box.GlyphCount - glyphStart);
                                                readyAt = arc.Frame;
                                            }
                                            if (closingAt == 0 && box.IsClosing)
                                            {
                                                Assert.Equal(edgeAt + 1, arc.Frame);
                                                closingAt = arc.Frame;
                                            }
                                            if (!advanced)
                                                continue;

                                            Assert.Equal(new (int, int, EntityScriptProxy?, EntityScriptProxy?, bool, uint, int, int, int, int)[]
                                            {
                                                (switchPc, 2, npc, hero, false, locked, oldSerial, 0, 1, 267),
                                                (nextOpenPc, 3, npc, hero, true, message, oldSerial + 1, 0, 1, 267),
                                                (nextWaitPc, 0, npc, hero, true, message, oldSerial + 1, 0, 1, 267),
                                            }, resume.Skip(1));
                                            Assert.Equal((0, 1, "slide-in", 3), (dialogue.PageIndexForTests, dialogue.PageCountForTests, box.Phase, box.CloseMode));
                                            Assert.True(DialogueCapturePresenter.ToFont3Text(nextPage) == dialogue.CurrentLineForTests?.Text,
                                                $"Unexpected opening page for {nextNode}.");
                                            Assert.Equal((true, 0x10C), (dialogue.NameBox.IsSlotOpen, dialogue.NameBox.NameId));
                                            Assert.Same(npc, dialogue.PortraitSpeaker);
                                            Assert.Equal(npc.DialoguePortrait, dialogue.PortraitSource);
                                            resumedAt = arc.Frame;
                                            break;
                                        }
                                        Assert.Equal(expectedGlyphFrames, glyphFrames);
                                        Assert.Equal((expectedReady, expectedReady + 1, expectedReady + 2, openedAt + budget),
                                            (readyAt, edgeAt, closingAt, resumedAt));
                                        Assert.Equal(4 * budget + 3, arc.Trace.Count - routeStart);
                                        output.WriteLine($"{jessNode}: first/last glyph {glyphFrames[0]}/{glyphFrames[^1]}, "
                                            + $"ready/edge/closing/closed {readyAt}/{edgeAt}/{closingAt}/{resumedAt}, {budget} ticks at 50 Hz; "
                                            + $"{nextNode} open at PC {scene.EventData.CodeIndex}, serial {dialogue.OpenSerial}.");
                                    }
                                }

                                void MeasureSecondSeptimusMessageResume()
                                {
                                    const int openedAt = 2661, dialoguePc = 362, waitPc = 363, slidePasses = 18, stepDelay = 4;
                                    const string node = "M249_S005", lineId = "line:" + node + "_p0";
                                    Assert.Equal(new[] { 0x39, 0x37, 1, 0xA8 }, document.Codes[dialoguePc..(waitPc + 3)]);
                                    Assert.Equal((openedAt, dialoguePc, 0, 267, 1, message, true, false), (arc.Frame, scene.EventData.CodeIndex,
                                        scene.EventData.Parameters[1], scene.EventData._34, scene.EventData.Result, state.PlayerControlFlags,
                                        dialogue.IsOpen, dialogue.IsAwaitingChoice));
                                    Assert.Same(npc, scene.Entity);
                                    Assert.Same(hero, arc.Proxy.EntityFollowedByCamera);
                                    Assert.Same(npc, dialogue.PortraitSpeaker);
                                    var box = dialogue.Box;
                                    Assert.Equal((0, 1, "slide-in", 3, 3, 3), (dialogue.PageIndexForTests, dialogue.PageCountForTests,
                                        box.Phase, box.TextFlags, box.ScrollMode, box.CloseMode));
                                    Assert.True(asset.TryGetLineText(lineId, out var rawPage), $"Missing {lineId}.");
                                    var tokens = DialogueDirector.Tokenize(YarnLineTextParser.Parse(rawPage));
                                    Assert.All(tokens, token => Assert.True(token.Kind is DialogueTokenKind.Character
                                        or DialogueTokenKind.MarkedGlyph or DialogueTokenKind.NewLine or DialogueTokenKind.Voice));
                                    var steps = tokens.Where(token => token.Kind != DialogueTokenKind.Voice).ToArray();
                                    int lines = steps.Count(token => token.Kind == DialogueTokenKind.NewLine);
                                    Assert.Equal((91, 1, 2, 1), (steps.Count(token => token.Kind == DialogueTokenKind.Character),
                                        steps.Count(token => token.Kind == DialogueTokenKind.MarkedGlyph), lines, tokens.Count - steps.Length));
                                    int expectedReady = openedAt + slidePasses + 1 + steps.Length * stepDelay;
                                    int budget = expectedReady - openedAt + 2 + slidePasses;
                                    Assert.Equal(415, budget);
                                    var expectedGlyphFrames = steps.Select((token, index) => (token.Kind, Frame: openedAt + slidePasses + 1 + index * stepDelay))
                                        .Where(step => step.Kind != DialogueTokenKind.NewLine).Select(step => step.Frame).ToArray();

                                    var bodies = new[] { (hero, controller), (jess, jessController), (npc, npcBody) };
                                    var preserved = arc.Entities.Select(ActorState).ToArray();
                                    var collidables = host.Collidables.ToArray();
                                    foreach (var (actor, _) in bodies)
                                    {
                                        var position = Position(actor);
                                        Assert.False(probe.TryFindObstacle(Assert.IsType<CasaEngine.Framework.Scene.Entities.Entity>(actor.OwnerEntity),
                                            new Vector3((float)position.X, (float)position.Y, (float)position.Z), out _));
                                    }
                                    Assert.Equal(new[] { 1, 2, 3, 4 }, ZonesAt(hero.TileX, hero.TileY));
                                    Assert.Null(PortalScanner.FindPortalAtTile(host.Portals, hero.TileX, hero.TileY));
                                    int firstTrace = arc.Trace.Count, serial = dialogue.OpenSerial, pass = dialogue.PassCountForTests;
                                    int glyphStart = box.GlyphCount, inheritedCounter = scene.EventData.Parameters[2];
                                    Assert.Equal(275 * one + 13 * one / 16, inheritedCounter);
                                    var clocks = bodies.Select(body => body.Item1.MotionTickCount).ToArray();
                                    int readyAt = 0, edgeAt = 0, closingAt = 0, closedAt = 0;
                                    var glyphFrames = new List<int>();
                                    var reads = new List<(int Pc, int Size, int Marker, int Counter, int Result, int Return, bool Open, uint Control,
                                        EntityScriptProxy? Logic, EntityScriptProxy? Camera)>();
                                    arc.Runner.TraceSink += entry =>
                                    {
                                        if (entry.ProgramSlot == B && entry.State.Parameters[0] == rootPc)
                                            reads.Add((entry.CodeIndex, entry.Size, entry.State.Parameters[1], entry.State.Parameters[2],
                                                entry.State.Result, entry.State._34, dialogue.IsOpen, state.PlayerControlFlags, hero.LogicEntity,
                                                arc.Proxy.EntityFollowedByCamera));
                                    };
                                    for (int i = 1; i <= budget; ++i)
                                    {
                                        int tick = arc.Frame, traceStart = arc.Trace.Count, previousGlyphs = box.GlyphCount;
                                        uint held = state.TickPad.ButtonsHold;
                                        reads.Clear();
                                        linkedRan = false;
                                        breakPcs.Clear();
                                        bool press = readyAt != 0 && edgeAt == 0;
                                        if (press)
                                        {
                                            Assert.True(box.IsWaitingForPress && box.IsTypingDone && (box.CloseMode & 2) != 0);
                                            Assert.Equal(0u, held);
                                            arc.Press(PadState.Square, 0.02f);
                                            edgeAt = arc.Frame;
                                        }
                                        else
                                        {
                                            arc.OneFrame(0.02f);
                                        }

                                        bool closed = !dialogue.IsOpen;
                                        ArcInstruction[] expected =
                                        [
                                            new(tick, B, rootPc, dialoguePc, 0x39, EventTraceKind.Implemented),
                                            ..(closed ? new ArcInstruction[] { new(tick, B, rootPc, waitPc, 0x37, EventTraceKind.Implemented) } : []),
                                            new(tick, B, 380, 387, 0xFF, EventTraceKind.End),
                                            new(tick, B, 388, 427, 0xFF, EventTraceKind.End),
                                            new(tick, B, 428, 451, 0xFF, EventTraceKind.End),
                                        ];
                                        Assert.Equal(expected, arc.Trace.Skip(traceStart));
                                        Assert.Equal(closed ? 2 : 1, reads.Count);
                                        uint control = closed ? locked : message;
                                        Assert.Equal((dialoguePc, closed ? 1 : 0, 0, inheritedCounter, 1, 267, !closed, control, npc, hero), reads[0]);
                                        Assert.Equal((openedAt + i, pass + i, serial, control, false, closed ? waitPc : dialoguePc),
                                            (arc.Frame, dialogue.PassCountForTests, dialogue.OpenSerial, state.PlayerControlFlags,
                                                dialogue.IsAwaitingChoice, scene.EventData.CodeIndex));
                                        Assert.Same(npc, scene.Entity);
                                        Assert.Same(hero, arc.Proxy.EntityFollowedByCamera);
                                        uint square = press ? PadState.Square : 0u;
                                        Assert.Equal((square, square, press ? 0u : held), (state.TickPad.ButtonsHold,
                                            state.TickPad.ButtonsJustPressed, state.TickPad.ButtonsReleased));
                                        Assert.Equal(preserved, arc.Entities.Select(ActorState));
                                        Assert.Equal(collidables, host.Collidables);
                                        Assert.Equal(clocks.Select(clock => clock + i), bodies.Select(body => body.Item1.MotionTickCount));
                                        Assert.Null(arc.EntityByRecord(2));
                                        Assert.Null(arc.EntityByRecord(3));
                                        Assert.DoesNotContain(owner, world.Entities);
                                        Assert.DoesNotContain(peerOwner, world.Entities);
                                        foreach (var (actor, mover) in bodies)
                                        {
                                            Assert.Equal((0, 0, 0, 0, 0, 0, 0, 0), (actor.ForceX, actor.ForceY, actor.ForceZ,
                                                actor.FinalForceX, actor.FinalForceY, actor.FinalForceZ, actor.LastTickDeltaX, actor.LastTickDeltaY));
                                            Assert.Equal((1, z * one, true), (actor.IsOnGround, actor.FloorHeight, mover.IsGrounded));
                                            Assert.False(IsBlocked(actor, mover));
                                        }
                                        Assert.Equal((false, false, false), (warp.HasPendingArrival, warp.IsTransitionInProgress, state.IsWarpDisabled));
                                        Assert.Null(warp.PendingWorldPathForTests);
                                        Assert.Null(state.InteractLatchEntity);
                                        Assert.False(linkedRan);
                                        Assert.Empty(breakPcs);
                                        AssertMapState(thresholdTaken: true, expectedInventory: grantedInventory);
                                        Assert.Equal(0, box.ScrollPixels);
                                        Assert.False(box.Phase is "scroll-wait" or "scroll");
                                        Assert.InRange(box.GlyphCount - previousGlyphs, 0, 1);
                                        if (box.GlyphCount != previousGlyphs)
                                            glyphFrames.Add(arc.Frame);
                                        if (readyAt == 0 && box.IsWaitingForPress)
                                        {
                                            Assert.True(box.IsTypingDone);
                                            Assert.Equal(("typed", expectedGlyphFrames.Length), (box.Phase, box.GlyphCount - glyphStart));
                                            readyAt = arc.Frame;
                                        }
                                        if (closingAt == 0 && box.IsClosing)
                                        {
                                            Assert.Equal(edgeAt + 1, arc.Frame);
                                            closingAt = arc.Frame;
                                        }
                                        if (!closed)
                                            continue;

                                        Assert.Equal((waitPc, 0, waitPc, 0, 1, 267, false, locked, npc, hero), reads[1]);
                                        Assert.Equal((waitPc, 0), (scene.EventData.Parameters[1], scene.EventData.Parameters[2]));
                                        Assert.Equal("closed", box.Phase);
                                        Assert.False(dialogue.NameBox.IsSlotOpen);
                                        closedAt = arc.Frame;
                                        break;
                                    }
                                    Assert.Equal(expectedGlyphFrames, glyphFrames);
                                    Assert.Equal((expectedReady, expectedReady + 1, expectedReady + 2, openedAt + budget),
                                        (readyAt, edgeAt, closingAt, closedAt));
                                    Assert.Equal(4 * budget + 1, arc.Trace.Count - firstTrace);
                                    output.WriteLine($"{node}: glyphs {glyphFrames[0]}/{glyphFrames[^1]}, ready/edge/closing/closed "
                                        + $"{readyAt}/{edgeAt}/{closingAt}/{closedAt}, {budget} ticks at 50 Hz; "
                                        + $"B suspended at PC {scene.EventData.CodeIndex}, counter {inheritedCounter} -> {scene.EventData.Parameters[2]}.");
                                }

                                void MeasureSceneEnd()
                                {
                                    const int start = 3076, waitPc = 363, audioPc = 365, branchPc = 366, stopSoundPc = 369, breakPc = 370,
                                        e0Pc = 371, e1Pc = 374, heroPc = 377, unlockPc = 378, endPc = 379;
                                    Assert.Equal(new[] { 0x37, 1, 0xA8, 0x03, 0xFD, 0xFF, 0xA5, 0x00,
                                        0x05, 0xE0, 1, 0x05, 0xE1, 1, 0x42, 0x11, 0xFF }, document.Codes[waitPc..(endPc + 1)]);
                                    Assert.Equal((start, waitPc, waitPc, 0, 1, 267, locked),
                                        (arc.Frame, scene.EventData.CodeIndex, scene.EventData.Parameters[1], scene.EventData.Parameters[2],
                                            scene.EventData.Result, scene.EventData._34, state.PlayerControlFlags));
                                    Assert.NotNull(scene.EventData.Codes);
                                    Assert.Same(npc, scene.Entity);
                                    Assert.Same(hero, arc.Proxy.EntityFollowedByCamera);
                                    Assert.Null(host.SoundPlayer);
                                    Assert.Null(arc.Proxy.MusicPlayer);
                                    Assert.Null(world.Game?.AudioSystemComponent?.Service);
                                    Assert.Equal(audio, AudioState());
                                    Assert.Equal((0, false, false, false), audio);
                                    Assert.Null(PortalScanner.FindPortalAtTile(host.Portals, hero.TileX, hero.TileY));
                                    Assert.Equal(new[] { 1, 2, 3, 4 }, ZonesAt(hero.TileX, hero.TileY));
                                    AssertMapState(thresholdTaken: true, expectedInventory: grantedInventory);

                                    var bodies = new[] { (hero, controller), (jess, jessController), (npc, npcBody) };
                                    var preserved = arc.Entities.Select(ActorState).ToArray();
                                    var collidables = host.Collidables.ToArray();
                                    var clocks = bodies.Select(body => body.Item1.MotionTickCount).ToArray();
                                    var reads = new List<(int Pc, int Size, int Next, int Marker, int Counter, int Result,
                                        (bool, bool, bool) Flags, uint Control, EntityScriptProxy? Target)>();
                                    arc.Runner.TraceSink += entry =>
                                    {
                                        if (entry.ProgramSlot == B && entry.State.Parameters[0] == rootPc)
                                            reads.Add((entry.CodeIndex, entry.Size, entry.State.CodeIndex, entry.State.Parameters[1], entry.State.Parameters[2],
                                                entry.State.Result, ScenarioFlags(), state.PlayerControlFlags, hero.LogicEntity));
                                    };
                                    int pass = dialogue.PassCountForTests, serial = dialogue.OpenSerial, first = arc.Trace.Count;
                                    int budget = document.Codes[waitPc + 1] + 1 + 1;
                                    for (int step = 1; step <= budget; ++step)
                                    {
                                        int tick = arc.Frame, traceStart = arc.Trace.Count;
                                        reads.Clear();
                                        breakPcs.Clear();
                                        linkedRan = false;
                                        arc.OneFrame(0.02f);

                                        bool ended = step == budget;
                                        var unchangedFlags = (true, false, false);
                                        var finishedFlags = (true, true, false);
                                        var expectedReads = step switch
                                        {
                                            1 => new[] { (waitPc, 0, waitPc, waitPc, 1, 1, unchangedFlags, locked, npc) },
                                            2 => new[]
                                            {
                                                (waitPc, 2, waitPc, waitPc, 2, 1, unchangedFlags, locked, npc),
                                                (audioPc, 1, audioPc, 0, 2, 0, unchangedFlags, locked, npc),
                                                (branchPc, 3, branchPc, 0, 2, 0, unchangedFlags, locked, npc),
                                                (stopSoundPc, 1, stopSoundPc, 0, 2, 0, unchangedFlags, locked, npc),
                                                (breakPc, 1, e0Pc, 0, 2, 0, unchangedFlags, locked, npc),
                                            },
                                            _ => new[]
                                            {
                                                (e0Pc, 3, e0Pc, 0, 2, 0, unchangedFlags, locked, npc),
                                                (e1Pc, 3, e1Pc, 0, 2, 0, finishedFlags, locked, npc),
                                                (heroPc, 1, heroPc, 0, 2, 0, finishedFlags, locked, hero),
                                                (unlockPc, 1, unlockPc, 0, 2, 0, finishedFlags, 0u, hero),
                                                (endPc, 0, endPc, 0, 2, 0, finishedFlags, 0u, hero),
                                            },
                                        };
                                        Assert.Equal(expectedReads, reads);
                                        var expected = expectedReads.Select(read => new ArcInstruction(tick, B, rootPc, read.Item1, document.Codes[read.Item1],
                                            read.Item1 == breakPc ? EventTraceKind.Break : read.Item1 == endPc ? EventTraceKind.End : EventTraceKind.Implemented));
                                        Assert.Equal(expected.Concat(new ArcInstruction[]
                                        {
                                            new(tick, B, 380, 387, 0xFF, EventTraceKind.End),
                                            new(tick, B, 388, 427, 0xFF, EventTraceKind.End),
                                            new(tick, B, 428, 451, 0xFF, EventTraceKind.End),
                                        }), arc.Trace.Skip(traceStart));
                                        Assert.Equal((start + step, pass + step, ended ? endPc : step == 2 ? e0Pc : waitPc),
                                            (arc.Frame, dialogue.PassCountForTests, scene.EventData.CodeIndex));
                                        Assert.Same(ended ? hero : npc, scene.Entity);
                                        Assert.Same(hero, arc.Proxy.EntityFollowedByCamera);
                                        AssertNoTransitionOrDialogue(ended ? 0u : locked, expectedSerial: serial);
                                        Assert.Equal((0u, 0u, 0u), (state.TickPad.ButtonsHold, state.TickPad.ButtonsJustPressed, state.TickPad.ButtonsReleased));
                                        Assert.Equal(preserved, arc.Entities.Select(ActorState));
                                        Assert.Equal(collidables, host.Collidables);
                                        Assert.Equal(clocks.Select(clock => clock + step), bodies.Select(body => body.Item1.MotionTickCount));
                                        foreach (var (actor, mover) in bodies)
                                        {
                                            Assert.Equal((0, 0, 0, 0, 0, 0, 0, 0), (actor.ForceX, actor.ForceY, actor.ForceZ,
                                                actor.FinalForceX, actor.FinalForceY, actor.FinalForceZ, actor.LastTickDeltaX, actor.LastTickDeltaY));
                                            Assert.Equal((1, z * one, true), (actor.IsOnGround, actor.FloorHeight, mover.IsGrounded));
                                            Assert.False(IsBlocked(actor, mover));
                                        }
                                        Assert.DoesNotContain(owner, world.Entities);
                                        Assert.DoesNotContain(peerOwner, world.Entities);
                                        Assert.False(linkedRan);
                                        Assert.Equal(step == 2 ? new[] { e0Pc } : Array.Empty<int>(), breakPcs);
                                        AssertMapState(thresholdTaken: true, expectedInventory: grantedInventory, sceneComplete: ended);
                                    }
                                    Assert.Equal(20, arc.Trace.Count - first);
                                    ProbeChestApproach();
                                    Assert.Equal(start + budget, arc.Frame);
                                    output.WriteLine($"Scene end at {arc.Frame}: B wait 1/2, A8 writes 0, break to {e0Pc}, "
                                        + $"retargets hero and ends at {scene.EventData.CodeIndex}, BGM index {audio.Item1}, no sound player.");
                                }

                                void ProbeChestApproach()
                                {
                                    var chest = Assert.IsType<EntityScriptProxy>(arc.EntityByRecord(6));
                                    Assert.Equal((180d, 120d, 16d), Position(chest));
                                    Assert.Equal((168d, 113d, 16d, 191d, 128d, 31d), Bounds(chest));
                                    Assert.Contains(chest, host.Collidables);
                                    Assert.Equal(480, document.EventCodesFTable[chest.ProgramIndexes[ScriptHelper.ProgramFInteract] & 0x7F]);
                                    Assert.Equal(new[] { 0x0D, 9, 0, 0xFF }, document.Codes[480..484]);
                                    var (x, y, _) = Position(hero);
                                    Assert.Equal((339.1875d, 222.875d), (x, y));
                                    var path = new[] { (x, y), (x, 240d), (180d, 240d), (180d, 144d) };
                                    double length = 0;
                                    for (int i = 1; i < path.Length; ++i)
                                    {
                                        var (ax, ay) = path[i - 1];
                                        var (bx, by) = path[i];
                                        length += Math.Abs(bx - ax) + Math.Abs(by - ay);
                                        ProbeChestLeg(i, path[i - 1], path[i], (x, y));
                                    }
                                    double clearance = path[^1].Item2 + Bounds(hero).Y0 - y - Bounds(chest).Y1;
                                    Assert.Equal((272.3125d, 9d), (length, clearance));
                                    output.WriteLine($"Static chest approach {string.Join(" -> ", path)}, {length}px, "
                                        + $"masks 0x{controller.Settings.WalkabilityMask:X}/0x{controller.Settings.GetSweepChannelMask():X}, clearance {clearance}px.");
                                }

                                void ProbeChestLeg(int leg, (double X, double Y) start, (double X, double Y) end,
                                    (double X, double Y) origin, bool requirePlainGround = false, EntityScriptProxy? expectedObstacle = null)
                                {
                                    var bounds = Bounds(hero);
                                    uint walkMask = controller.Settings.WalkabilityMask;
                                    Assert.Equal(mask, walkMask);
                                    var collision = Assert.IsType<CollisionComponent>(arc.HeroEntity.GetComponent<CollisionComponent>());
                                    var fixture = Assert.Single(collision.Fixtures);
                                    var box = Assert.IsType<Box>(fixture.Shape);
                                    var offset = collision.Position - arc.HeroEntity.RootComponent!.Position + fixture.LocalPosition;
                                    var physics = world.PhysicsWorld;
                                    using var shape = physics.CreateQueryShape(new Box
                                    {
                                        Size = box.Size - new Vector3(2f * controller.Settings.SkinWidth),
                                    }, Vector3.One);
                                    var (ax, ay) = start;
                                    var (bx, by) = end;
                                    bool hitFixture = physics.ShapeSweep(shape, Matrix.CreateTranslation(new Vector3((float)ax, (float)ay, z) + offset),
                                        Matrix.CreateTranslation(new Vector3((float)bx, (float)by, z) + offset), out var hit,
                                        controller.Settings.GetSweepChannelMask(), controller.Settings.HitTriggers, collision);
                                    if (expectedObstacle is null)
                                        Assert.False(hitFixture, $"Static leg {leg} hits a fixture.");
                                    else if (hitFixture)
                                    {
                                        var obstacleOwner = Assert.IsType<CasaEngine.Framework.Scene.Entities.Entity>(expectedObstacle.OwnerEntity);
                                        Assert.Same(obstacleOwner.GetComponent<CollisionComponent>(), hit.Collider);
                                    }
                                    double left = Math.Min(ax, bx) + bounds.X0 - origin.X, right = Math.Max(ax, bx) + bounds.X1 - origin.X;
                                    double top = Math.Min(ay, by) + bounds.Y0 - origin.Y, bottom = Math.Max(ay, by) + bounds.Y1 - origin.Y;
                                    foreach (var actor in host.Collidables.Where(actor => actor != hero))
                                    {
                                        var other = Bounds(actor);
                                        bool overlaps = other.X0 < right && other.X1 > left && other.Y0 < bottom && other.Y1 > top
                                            && other.Z0 < bounds.Z1 && other.Z1 > bounds.Z0;
                                        Assert.True(overlaps == ReferenceEquals(expectedObstacle, actor), $"Unexpected overlap state in leg {leg} for record {actor.EntityRefId}.");
                                    }
                                    for (int px = (int)Math.Floor(left); px < right; ++px)
                                    for (int py = (int)Math.Floor(top); py < bottom; ++py)
                                    {
                                        var point = new Vector3(px, py, z + controller.Settings.StepHeight);
                                        Assert.True(field.TrySampleGround(point, float.MaxValue, walkMask, out var support));
                                        Assert.True(support.GroundHeight == z && support.Normal == Vector3.UnitZ && support.IsWalkable,
                                            $"Static leg {leg} ground at ({px},{py}): {support.GroundHeight}, {support.Normal}, mask 0x{walkMask:X}.");
                                        if (requirePlainGround)
                                            Assert.Equal((0, 0), (field.SampleRawWalkability(point), field.SampleGroundProperty(point)));
                                        Assert.Null(PortalScanner.FindPortalAtTile(host.Portals, px / 24, py / 16));
                                        Assert.Equal(new[] { 1, 2, 3, 4 }, ZonesAt(px / 24, py / 16));
                                    }
                                    if (requirePlainGround)
                                        output.WriteLine($"Live leg {leg}: swept bounds [{left},{right}) x [{top},{bottom}) at Z{z}, "
                                            + $"mask 0x{walkMask:X}, fixture hit {hitFixture}.");
                                }

                                void MeasureChestApproach()
                                {
                                    const int start = 3079, hardCap = 180, sceneEnd = 379, gloveItem = 0x3B;
                                    const uint south = 0, west = 8;
                                    const double targetY = 240, arrivalGap = 9;
                                    var (x, y, _) = Position(hero);
                                    var bounds = Bounds(hero);
                                    var chest = Assert.IsType<EntityScriptProxy>(arc.EntityByRecord(6));
                                    var chestBounds = Bounds(chest);
                                    var animations = Assert.IsAssignableFrom<IReadOnlyDictionary<int, AnimSetEntry>>(hero.AnimSetsByAnim);
                                    int walkShift = animations[1].Acceleration & 0xF, idleShift = animations[0].Acceleration & 0xF;
                                    int speedY = AnimationTables.OffsetYList[south] * animations[1].Speed;
                                    int speedX = -AnimationTables.OffsetXList[west] * animations[1].Speed;
                                    int brakeTicks = 1 << idleShift;
                                    Assert.Equal((1, 2, 0, 106496, 159744),
                                        (walkShift, brakeTicks, animations[0].Speed, speedY, speedX));
                                    Assert.Equal((-speedY, 0, 0, 0), (AnimationTables.OffsetYList[north] * animations[1].Speed,
                                        AnimationTables.OffsetXList[south], AnimationTables.OffsetYList[west], AnimationTables.OffsetXList[north]));
                                    int pressSouth = (int)Math.Ceiling((targetY - y) * one / speedY);
                                    double stoppedY = y + pressSouth * speedY / (double)one;
                                    double alignmentRight = chestBounds.X1 - (bounds.X1 - x);
                                    int pressWest = (int)Math.Ceiling((x - alignmentRight) * one / speedX);
                                    double stoppedX = x - pressWest * speedX / (double)one;
                                    Assert.InRange(stoppedX, chestBounds.X0 - (bounds.X0 - x), alignmentRight);
                                    double limitY = chestBounds.Y1 + arrivalGap - (bounds.Y0 - y);
                                    int pressNorth = (int)Math.Ceiling(((stoppedY - limitY) * one + (speedY >> walkShift)) / speedY);
                                    double finalY = stoppedY - (pressNorth * speedY - (speedY >> walkShift)) / (double)one;
                                    int budget = pressSouth + pressWest + pressNorth + 2 * brakeTicks;
                                    Assert.Equal((start, sceneEnd, 0, 2, 0, 267, 0u), (arc.Frame, scene.EventData.CodeIndex,
                                        scene.EventData.Parameters[1], scene.EventData.Parameters[2], scene.EventData.Result, scene.EventData._34, state.PlayerControlFlags));
                                    Assert.InRange(budget, 1, hardCap);
                                    var stable = Actors().Select(ActorState).ToArray();
                                    var collidables = host.Collidables.ToArray();
                                    var clocks = (hero.MotionTickCount, jess.MotionTickCount, npc.MotionTickCount);
                                    var heroState = (hero.Status, hero.Flags);
                                    var bystanders = new[] { (jess, jessController), (npc, npcBody) };
                                    int pass = dialogue.PassCountForTests, serial = dialogue.OpenSerial, first = arc.Trace.Count;
                                    double priorGap = 0;
                                    AssertEquipment();

                                    WalkLeg(1, PadState.Down, south, 0, speedY, pressSouth, (x, stoppedY), brake: true);
                                    WalkLeg(2, PadState.Left, west, -speedX, 0, pressWest, (stoppedX, stoppedY), brake: true);
                                    WalkLeg(3, PadState.Up, north, 0, -speedY, pressNorth, (stoppedX, finalY), brake: false);

                                    Assert.Equal((start + budget, first + 4 * budget), (arc.Frame, arc.Trace.Count));
                                    Assert.True(InChestBand());
                                    Assert.True(priorGap > arrivalGap);
                                    output.WriteLine($"Chest halt at {arc.Frame}, {budget}/{hardCap} ticks, pose {Position(hero)}, volume {Bounds(hero)}, "
                                        + $"clearance {priorGap} -> {Bounds(hero).Y0 - chestBounds.Y1}, forces {hero.FinalForceX}/{hero.FinalForceY}.");

                                    void WalkLeg(int leg, uint pad, uint direction, int fx, int fy, int heldTicks, (double X, double Y) end, bool brake)
                                    {
                                        Assert.Equal((0, 0, 0, 0, 0, 0, 0, 0, 0, 0), (hero.ForceX, hero.ForceY, hero.TargetForceX, hero.TargetForceY,
                                            hero.AdjustedForceX, hero.AdjustedForceY, hero.FinalForceX, hero.FinalForceY, hero.PreviousAdjustedForceX, hero.PreviousAdjustedForceY));
                                        var (ax, ay, _) = Position(hero);
                                        ProbeChestLeg(leg, (ax, ay), end, (ax, ay), requirePlainGround: true);
                                        arc.HoldDirections(pad);
                                        try
                                        {
                                            for (int i = 1; i <= heldTicks; ++i)
                                            {
                                                Step(pad, i == 1 ? pad : 0u, 0u, direction, fx, fy,
                                                    i == 1 ? fx / 2 : fx, i == 1 ? fy / 2 : fy);
                                                if (InChestBand())
                                                {
                                                    Assert.Equal((3, heldTicks), (leg, i));
                                                    break;
                                                }
                                                priorGap = Bounds(hero).Y0 - chestBounds.Y1;
                                            }
                                        }
                                        finally
                                        {
                                            arc.ReleaseDirections();
                                        }
                                        output.WriteLine($"Leg {leg}: {heldTicks} held, sample {arc.Frame}, pose {Position(hero)}, force {hero.FinalForceX}/{hero.FinalForceY}.");
                                        if (brake)
                                        {
                                            for (int i = 1; i <= brakeTicks; ++i)
                                            {
                                                Step(0, 0, i == 1 ? pad : 0u, direction, 0, 0, i == 1 ? fx / 2 : 0, i == 1 ? fy / 2 : 0);
                                                Assert.False(InChestBand());
                                                output.WriteLine($"Leg {leg} brake {i}: sample {arc.Frame}, pose {Position(hero)}, force {hero.FinalForceX}/{hero.FinalForceY}.");
                                            }
                                        }
                                        Assert.Equal((end.X, end.Y, (double)z), Position(hero));
                                    }

                                    void Step(uint held, uint pressed, uint released, uint direction, int targetX, int targetY, int dx, int dy)
                                    {
                                        int tick = arc.Frame, traceStart = arc.Trace.Count;
                                        Assert.InRange(tick - start, 0, budget - 1);
                                        int xBefore = hero.PosX, yBefore = hero.PosY;
                                        linkedRan = false;
                                        breakPcs.Clear();
                                        arc.OneFrame(0.02f);

                                        Assert.Equal(new ArcInstruction[]
                                        {
                                            new(tick, B, rootPc, sceneEnd, 0xFF, EventTraceKind.End),
                                            new(tick, B, 380, 387, 0xFF, EventTraceKind.End),
                                            new(tick, B, 388, 427, 0xFF, EventTraceKind.End),
                                            new(tick, B, 428, 451, 0xFF, EventTraceKind.End),
                                        }, arc.Trace.Skip(traceStart));
                                        Assert.Equal((sceneEnd, 0, 2, 0, 267), (scene.EventData.CodeIndex, scene.EventData.Parameters[1],
                                            scene.EventData.Parameters[2], scene.EventData.Result, scene.EventData._34));
                                        Assert.Same(hero, scene.Entity);
                                        Assert.Same(hero, arc.Proxy.EntityFollowedByCamera);
                                        Assert.Equal((tick + 1, pass + tick + 1 - start), (arc.Frame, dialogue.PassCountForTests));
                                        AssertNoTransitionOrDialogue(expectedSerial: serial);
                                        Assert.Equal((held, pressed, released), (state.TickPad.ButtonsHold, state.TickPad.ButtonsJustPressed, state.TickPad.ButtonsReleased));
                                        Assert.Equal((xBefore + dx, yBefore + dy, z * one), (hero.PosX, hero.PosY, hero.PosZ));
                                        var (hx, hy, _) = Position(hero);
                                        Assert.Equal((bounds.X0 + hx - x, bounds.Y0 + hy - y, bounds.Z0, bounds.X1 + hx - x,
                                            bounds.Y1 + hy - y, bounds.Z1), Bounds(hero));
                                        Assert.Equal(heroState, (hero.Status, hero.Flags));
                                        Assert.Equal((dx, dy, targetX, targetY, dx, dy, dx, dy, 0, 0, 0, 0, dx, dy, direction),
                                            (hero.ForceX, hero.ForceY, hero.TargetForceX, hero.TargetForceY, hero.AdjustedForceX, hero.AdjustedForceY,
                                                hero.FinalForceX, hero.FinalForceY, hero.PreviousAdjustedForceX, hero.PreviousAdjustedForceY, hero.ForceZ,
                                                hero.FinalForceZ, hero.LastTickDeltaX, hero.LastTickDeltaY, hero.TargetDirection));
                                        Assert.Equal((1, z * one, true, Vector3.UnitZ, 0u), (hero.IsOnGround, hero.FloorHeight, controller.IsGrounded,
                                            controller.GroundNormal, hero.CombinedVramFlagsOR));
                                        Assert.False(IsBlocked(hero, controller));
                                        Assert.Null(hero.PlatformEntity);
                                        Assert.Null(PortalScanner.FindPortalAtTile(host.Portals, hero.TileX, hero.TileY));
                                        Assert.Equal(stable, Actors().Select(ActorState));
                                        Assert.Equal(collidables, host.Collidables);
                                        foreach (var (actor, mover) in bystanders)
                                        {
                                            Assert.Equal((0, 0, 0, 0, 0, 0, 0, 0), (actor.ForceX, actor.ForceY, actor.ForceZ,
                                                actor.FinalForceX, actor.FinalForceY, actor.FinalForceZ, actor.LastTickDeltaX, actor.LastTickDeltaY));
                                            Assert.Equal((1, z * one, true), (actor.IsOnGround, actor.FloorHeight, mover.IsGrounded));
                                            Assert.False(IsBlocked(actor, mover));
                                        }
                                        int elapsed = arc.Frame - start;
                                        Assert.Equal((clocks.Item1 + elapsed, clocks.Item2 + elapsed, clocks.Item3 + elapsed),
                                            (hero.MotionTickCount, jess.MotionTickCount, npc.MotionTickCount));
                                        Assert.False(linkedRan);
                                        Assert.Empty(breakPcs);
                                        AssertMapState(thresholdTaken: true, expectedInventory: grantedInventory, sceneComplete: true);
                                        AssertEquipment();
                                    }

                                    void AssertEquipment() => Assert.Equal((1, 0, 0u, mask, 3f),
                                        (PlayerManager.GetNumberOfItem(state, gloveItem), PlayerManager.BootsLevelOf(state), hero.ItemInUse,
                                            controller.Settings.WalkabilityMask, controller.Settings.StepHeight));

                                    bool InChestBand()
                                    {
                                        var body = Bounds(hero);
                                        double gap = body.Y0 - chestBounds.Y1;
                                        return gap > 0 && gap <= arrivalGap && body.X0 >= chestBounds.X0 && body.X1 <= chestBounds.X1;
                                    }
                                }

                                void MeasureChestLatchRelease()
                                {
                                    const int start = 3221, upCap = 5, fRoot = ChestFRoot, F = ChestSlot;
                                    const int slideTicks = 18, stepTicks = 4;
                                    const uint menu = GameState.PlayerControlBits.MenuOpen, south = 0;
                                    const string node = "Shared_S009", lineId = "line:" + node + "_p0";
                                    var chest = Assert.IsType<EntityScriptProxy>(arc.EntityByRecord(6));
                                    Assert.Same(bootChest, chest);
                                    Assert.NotEqual(0u, chest.Flags & EntityFlags.InteractRequiresButton);
                                    var record = Assert.Single(data.ObjectLayers.Single(layer => layer.Name == "Entities").Objects,
                                        entry => entry.CustomProperties["Index"] == "6");
                                    Assert.Equal(("64", "227", "0", "0", "0", "131", "0"), (record.CustomProperties["SpriteDirection"],
                                        record.CustomProperties["SpriteTableIndex"], record.CustomProperties["EventCodesA_LoadIndex"],
                                        record.CustomProperties["EventCodesC_TickIndex"], record.CustomProperties["EventCodesD_TouchIndex"],
                                        record.CustomProperties["EventCodesF_InteractIndex"], record.CustomProperties["Contents"]));
                                    Assert.Equal(131, chest.ProgramIndexes[F]);
                                    Assert.Equal(fRoot, document.EventCodesFTable[chest.ProgramIndexes[F] & 0x7F]);
                                    Assert.Equal(new[] { 0x0D, 9, 0, 0xFF }, document.Codes[fRoot..(fRoot + 4)]);
                                    var shared = Assert.IsType<DialogueAsset>(arc.Runner.SharedDialogueAsset);
                                    var compiled = global::Yarn.Program.Parser.ParseFrom(shared.ProgramBytes);
                                    Assert.True(compiled.Nodes.TryGetValue(node, out var chestNode), $"Missing {node}.");
                                    Assert.Equal(new[] { global::Yarn.Instruction.InstructionTypeOneofCase.RunLine, global::Yarn.Instruction.InstructionTypeOneofCase.Return },
                                        chestNode.Instructions.Select(instruction => instruction.InstructionTypeCase));
                                    Assert.Equal((lineId, 0), (chestNode.Instructions[0].RunLine.LineID, chestNode.Instructions[0].RunLine.SubstitutionCount));
                                    Assert.Equal(lineId, Assert.Single(shared.LineTexts.Keys, key => key.StartsWith("line:" + node + "_p", StringComparison.Ordinal)));
                                    Assert.True(shared.TryGetLineText(lineId, out var rawPage), $"Missing {lineId}.");
                                    var page = YarnLineTextParser.Parse(rawPage);
                                    string expectedPage = DialogueCapturePresenter.ToFont3Text(page);
                                    var tokens = DialogueDirector.Tokenize(page);
                                    Assert.All(tokens, token => Assert.True(token.Kind is DialogueTokenKind.Character or DialogueTokenKind.MarkedGlyph
                                        or DialogueTokenKind.NewLine || token is { Kind: DialogueTokenKind.Voice, Value: -1 or 0 }));
                                    var typed = tokens.Where(token => token.Kind != DialogueTokenKind.Voice).ToArray();
                                    Assert.Equal((108, 107, 2), (tokens.Count, typed.Length, typed.Count(token => token.Kind == DialogueTokenKind.NewLine)));
                                    int typingBudget = slideTicks + 1 + typed.Length * stepTicks;
                                    int dialogueBudget = typingBudget + 2 + slideTicks;
                                    var animations = Assert.IsAssignableFrom<IReadOnlyDictionary<int, AnimSetEntry>>(hero.AnimSetsByAnim);
                                    int retreat = AnimationTables.OffsetYList[south] * animations[1].Speed >> (animations[1].Acceleration & 0xF);
                                    Assert.Equal((0, 53248), (AnimationTables.OffsetXList[south], retreat));

                                    var (x, y, _) = Position(hero);
                                    var chestBounds = Bounds(chest);
                                    double gap = Bounds(hero).Y0 - chestBounds.Y1;
                                    Assert.Equal((start, 178.3125d, 142.4375d, 7.4375d, 0, -106496, north),
                                        (arc.Frame, x, y, gap, hero.FinalForceX, hero.FinalForceY, hero.TargetDirection));
                                    int serial = dialogue.OpenSerial, first = arc.Trace.Count, pass = dialogue.PassCountForTests, blocks = hero.EntityBlockCount;
                                    double forward = hero.FinalForceY / (double)one, flush = y - gap;
                                    int contactBudget = (int)Math.Floor(gap / -forward) + 1;
                                    Assert.InRange(contactBudget, 1, upCap);
                                    int endBound = start + contactBudget + 1 + dialogueBudget + 1;
                                    AssertNoTransitionOrDialogue(expectedSerial: serial);
                                    Assert.Equal(new[] { new ArcInstruction(1072, B, rootPc, 432, 0xB9, EventTraceKind.UnknownSkipped) }, arc.SkippedOrExceeded);
                                    var actors = Actors().Select(ActorState).ToArray();
                                    var collidables = host.Collidables.ToArray();
                                    var clocks = (hero.MotionTickCount, jess.MotionTickCount, npc.MotionTickCount);
                                    ProbeChestLeg(4, (x, y), (x, y + contactBudget * forward), (x, y), requirePlainGround: true, expectedObstacle: chest);
                                    Assert.False(probe.TryFindObstacle(arc.HeroEntity, new Vector3((float)x, (float)flush, z), out _));
                                    Assert.True(probe.TryFindObstacle(arc.HeroEntity, new Vector3((float)x, (float)(y + contactBudget * forward), z), out var obstacle));
                                    Assert.Same(chest.OwnerEntity, obstacle);

                                    int played = 0;
                                    arc.HoldDirections(PadState.Up);
                                    try
                                    {
                                        for (int i = 1; i <= contactBudget; ++i)
                                        {
                                            int tick = arc.Frame, trace = arc.Trace.Count;
                                            Tick();
                                            played++;
                                            AssertPad(PadState.Up);
                                            AssertTrace(tick, trace, ran: true);
                                            AssertNoTransitionOrDialogue(expectedSerial: serial);
                                            bool contact = hero.XCollisionEntity != null;
                                            var motion = controller.LastContact;
                                            double expectedY = Math.Max(flush, y + i * forward);
                                            Assert.Equal((x, expectedY, (double)z), Position(hero));
                                            Assert.Equal((0, -106496, north), (hero.FinalForceX, hero.FinalForceY, hero.CurrentDirection));
                                            Assert.Equal((0f, 0f, (float)forward, (float)(expectedY - (y + (i - 1) * forward))),
                                                Displacements(controller));
                                            if (!contact)
                                            {
                                                Assert.Equal(blocks, hero.EntityBlockCount);
                                                Assert.False(IsBlocked(hero, controller));
                                                continue;
                                            }
                                            Assert.Same(chest, hero.XCollisionEntity);
                                            Assert.Same(chest.OwnerEntity, motion.H2Obstacle);
                                            Assert.Equal((false, true, 0, blocks + 1, flush), (motion.H1Curtailed,
                                                motion.H2Curtailed, hero.ForceAdjusted, hero.EntityBlockCount, expectedY));
                                            Assert.Null(motion.H1Obstacle);
                                            break;
                                        }
                                    }
                                    finally
                                    {
                                        arc.ReleaseDirections();
                                    }
                                    Assert.Equal(contactBudget, played);
                                    Assert.Same(chest, hero.XCollisionEntity);
                                    Assert.Null(state.InteractLatchEntity);
                                    var contactPose = Position(hero);
                                    var facing = (chest.CurrentDirection, chest.TargetDirection);
                                    uint towardHero = ScriptHelper.GetDirectionToTarget(hero.PosX - chest.PosX, hero.PosY - chest.PosY);
                                    Assert.Equal((8u, 8u, south), (facing.CurrentDirection, facing.TargetDirection, towardHero));
                                    int contactAt = arc.Frame, beforeTake = arc.Trace.Count;
                                    float contactDelta = controller.LastContact.ActualH2Amount;
                                    var box = dialogue.Box;
                                    int glyphStart = box.GlyphCount;
                                    var fReads = new List<(int Pc, int Size)>();
                                    arc.Runner.TraceSink += ObserveF;
                                    try
                                    {
                                        Tick(PadState.Square);
                                    }
                                    finally
                                    {
                                        arc.Runner.TraceSink -= ObserveF;
                                    }
                                    AssertPad(PadState.Square, PadState.Square, PadState.Up);
                                    if (native)
                                        Assert.Empty(arc.Trace.Where(step => step.Slot == F));
                                    else
                                        Assert.Equal(LegacyChestTake, arc.Trace.Where(step => step.Slot == F));
                                    AssertTrace(contactAt, beforeTake, ran: true, take: !native);
                                    Assert.Equal(native ? [] : new[] { (fRoot, 3), (fRoot + 3, 0) }, fReads);
                                    Assert.Equal(F, chest.MapEventProgramId);
                                    Assert.Equal(facing, (chest.CurrentDirection, chest.TargetDirection));
                                    Assert.Equal("slide-in", box.Phase);
                                    Assert.Equal((3, 3, 3), (box.TextFlags, box.ScrollMode, box.CloseMode));
                                    AssertHeldBox(open: true);
                                    int openedAt = arc.Frame, frozenTrace = arc.Trace.Count;
                                    var glyphFrames = new List<int>();
                                    while (!box.IsWaitingForPress && arc.Frame - openedAt < typingBudget)
                                    {
                                        int previous = box.GlyphCount;
                                        Tick();
                                        AssertPad(0, released: arc.Frame == openedAt + 1 ? PadState.Square : 0u);
                                        AssertHeldBox(open: true);
                                        Assert.Equal(frozenTrace, arc.Trace.Count);
                                        Assert.Equal(0, box.ScrollPixels);
                                        Assert.False(box.Phase is "scroll-wait" or "scroll");
                                        Assert.InRange(box.GlyphCount - previous, 0, 1);
                                        if (box.GlyphCount != previous)
                                            glyphFrames.Add(arc.Frame);
                                    }
                                    int readyAt = arc.Frame;
                                    Assert.True(box.IsWaitingForPress && box.IsTypingDone && (box.CloseMode & 2) != 0);
                                    Assert.Equal((openedAt + typingBudget, "typed", 105), (readyAt, box.Phase, box.GlyphCount - glyphStart));
                                    Assert.Equal(typed.Select((token, index) => (token.Kind, Frame: openedAt + slideTicks + 1 + index * stepTicks))
                                        .Where(step => step.Kind != DialogueTokenKind.NewLine).Select(step => step.Frame), glyphFrames);
                                    Tick(PadState.Square);
                                    AssertPad(PadState.Square, PadState.Square);
                                    AssertHeldBox(open: true);
                                    Assert.Equal(("typed", frozenTrace), (box.Phase, arc.Trace.Count));
                                    Tick();
                                    AssertPad(0, released: PadState.Square);
                                    AssertHeldBox(open: true);
                                    Assert.Equal(("slide-out", frozenTrace), (box.Phase, arc.Trace.Count));
                                    for (int i = 1; i <= slideTicks; ++i)
                                    {
                                        int tick = arc.Frame;
                                        Tick();
                                        AssertPad(0);
                                        bool closed = i == slideTicks;
                                        AssertHeldBox(open: !closed);
                                        Assert.Equal(closed ? "closed" : "slide-out", box.Phase);
                                        AssertTrace(tick, frozenTrace, ran: closed);
                                    }
                                    int closedAt = arc.Frame;
                                    Assert.Equal(openedAt + dialogueBudget, closedAt);
                                    Assert.Equal((0u, 0u, 0, 0, 0, 0), (hero.CurrentAnimationId, hero.TargetAnimationId,
                                        hero.ForceX, hero.ForceY, hero.FinalForceX, hero.FinalForceY));

                                    double backY = flush + retreat / (double)one;
                                    ProbeChestLeg(5, (x, flush), (x, backY), (x, flush), requirePlainGround: true);
                                    int beforeRetreat = arc.Trace.Count;
                                    Tick(PadState.Down);
                                    AssertPad(PadState.Down, PadState.Down);
                                    AssertTrace(closedAt, beforeRetreat, ran: true);
                                    AssertNoTransitionOrDialogue(expectedSerial: serial + 1);
                                    Assert.Equal((x, backY, (double)z), Position(hero));
                                    Assert.Equal((south, south, 1u, 0, retreat, 0, retreat), (hero.CurrentDirection, hero.TargetDirection,
                                        hero.CurrentAnimationId, hero.ForceX, hero.ForceY, hero.LastTickDeltaX, hero.LastTickDeltaY));
                                    Assert.Equal((0f, 0f, retreat / (float)one, retreat / (float)one), Displacements(controller));
                                    Assert.False(IsBlocked(hero, controller));
                                    Assert.Equal(blocks + 1, hero.EntityBlockCount);
                                    Assert.Equal((endBound, 4 * (played + 3) + (native ? 0 : 2)), (arc.Frame, arc.Trace.Count - first));
                                    Assert.Equal((clocks.Item1 + played + 3, clocks.Item2 + played + 3, clocks.Item3 + played + 3),
                                        (hero.MotionTickCount, jess.MotionTickCount, npc.MotionTickCount));
                                    output.WriteLine($"Chest contact {contactAt} at {contactPose}, H2 {forward}/{contactDelta}, "
                                        + $"chest direction at adoption {bootChestFacing}, after B @315 and at contact {facing}, toward hero {towardHero:X}; "
                                        + $"{(native ? "Native F" : $"F @{fRoot}/@{fRoot + 3}")} opens at {openedAt}, latch Index2 {chest.Index2}.");
                                    output.WriteLine($"Shared node: first/last glyph {glyphFrames[0]}/{glyphFrames[^1]}, ready {readyAt}, "
                                        + $"edge/closing/closed {readyAt + 1}/{readyAt + 2}/{closedAt}, budget {dialogueBudget} at 50 Hz. "
                                        + $"Latch released at {arc.Frame}, pose {Position(hero)}, H2 {retreat / (double)one}.");

                                    void ObserveF(EventTraceRecord record)
                                    {
                                        if (record.ProgramSlot != F)
                                            return;
                                        Assert.Equal(contactAt, arc.Frame);
                                        Assert.Equal(F, chest.MapEventProgramId);
                                        Assert.Equal(facing, (chest.CurrentDirection, chest.TargetDirection));
                                        AssertLatch();
                                        fReads.Add((record.CodeIndex, record.Size));
                                        if (record.CodeIndex == fRoot)
                                        {
                                            Assert.Equal(new byte[] { 9, 0 }, record.Parameters);
                                            Assert.Equal((true, menu, 0, 0), (dialogue.IsOpen, state.PlayerControlFlags, hero.ForceX, hero.ForceY));
                                        }
                                    }

                                    void Tick(uint pad = 0)
                                    {
                                        Assert.True(arc.Frame < endBound);
                                        int tick = arc.Frame;
                                        linkedRan = false;
                                        breakPcs.Clear();
                                        if (pad == 0)
                                            arc.OneFrame(0.02f);
                                        else
                                            arc.Press(pad, 0.02f);
                                        Assert.Equal((tick + 1, pass + tick + 1 - start), (arc.Frame, dialogue.PassCountForTests));
                                        Assert.Equal(actors, Actors().Select(ActorState));
                                        Assert.Equal(collidables, host.Collidables);
                                        Assert.Same(hero, scene.Entity);
                                        Assert.Same(hero, arc.Proxy.EntityFollowedByCamera);
                                        Assert.Equal((1, z * one, true, Vector3.UnitZ, mask, 3f),
                                            (hero.IsOnGround, hero.FloorHeight, controller.IsGrounded, controller.GroundNormal,
                                                controller.Settings.WalkabilityMask, controller.Settings.StepHeight));
                                        Assert.Null(hero.PlatformEntity);
                                        Assert.Null(PortalScanner.FindPortalAtTile(host.Portals, hero.TileX, hero.TileY));
                                        Assert.Equal((false, false, false), (warp.HasPendingArrival, warp.IsTransitionInProgress, state.IsWarpDisabled));
                                        Assert.Null(warp.PendingWorldPathForTests);
                                        Assert.False(linkedRan);
                                        Assert.Empty(breakPcs);
                                        AssertMapState(thresholdTaken: true, expectedInventory: grantedInventory, sceneComplete: true);
                                    }

                                    void AssertHeldBox(bool open)
                                    {
                                        Assert.Equal((open, serial + 1, open ? menu : 0u, false),
                                            (dialogue.IsOpen, dialogue.OpenSerial, state.PlayerControlFlags, dialogue.IsAwaitingChoice));
                                        if (open)
                                        {
                                            Assert.Equal((1, 0, 3), (dialogue.PageCountForTests, dialogue.PageIndexForTests, dialogue.CloseMaskForTests));
                                            Assert.True(expectedPage == dialogue.CurrentLineForTests?.Text,
                                                $"Unexpected page for {node}.");
                                            Assert.Empty(dialogue.ChoicesForTests);
                                        }
                                        AssertLatch();
                                        Assert.Equal(contactPose, Position(hero));
                                        Assert.Equal((north, north, blocks + 1), (hero.CurrentDirection, hero.TargetDirection, hero.EntityBlockCount));
                                        Assert.Null(hero.XCollisionEntity);
                                        Assert.Null(host.ActiveCollisionEntity);
                                        Assert.Null(controller.LastContact.H1Obstacle);
                                        Assert.Null(controller.LastContact.H2Obstacle);
                                    }

                                    void AssertLatch()
                                    {
                                        Assert.Same(chest, state.InteractLatchEntity);
                                        Assert.Equal((chest.PosX, chest.PosY, chest.PosZ, chest.Index2),
                                            (state.InteractLatchEntityX, state.InteractLatchEntityY, state.InteractLatchEntityZ, state.InteractLatchFacing));
                                        Assert.Equal((contactPose.X, contactPose.Y, contactPose.Z, north), (state.InteractLatchPlayerX / (double)one,
                                            state.InteractLatchPlayerY / (double)one, state.InteractLatchPlayerZ / (double)one, state.InteractLatchDirection));
                                    }

                                    void AssertPad(uint held, uint pressed = 0, uint released = 0) =>
                                        Assert.Equal((held, pressed, released), (state.TickPad.ButtonsHold, state.TickPad.ButtonsJustPressed, state.TickPad.ButtonsReleased));

                                    void AssertTrace(int tick, int trace, bool ran, bool take = false)
                                    {
                                        ArcInstruction[] expected =
                                        [
                                            ..(ran ? new ArcInstruction[]
                                            {
                                                new(tick, B, rootPc, 379, 0xFF, EventTraceKind.End),
                                                new(tick, B, 380, 387, 0xFF, EventTraceKind.End),
                                                new(tick, B, 388, 427, 0xFF, EventTraceKind.End),
                                                new(tick, B, 428, 451, 0xFF, EventTraceKind.End),
                                            } : []),
                                            ..(take ? LegacyChestTake : []),
                                        ];
                                        Assert.Equal(expected, arc.Trace.Skip(trace));
                                    }
                                }

                                void MeasureMessageResume()
                                {
                                    const int openedAt = 2138, breakPc = 350, nextPc = 351, slidePasses = 18, stepDelay = 4;
                                    Assert.Equal(new[] { 0x39, 0x00, 0x43, 0 }, document.Codes[waitPc..353]);
                                    Assert.Equal((openedAt, waitPc, 0, 267, 1, message, true, false), (arc.Frame, scene.EventData.CodeIndex,
                                        scene.EventData.Parameters[1], scene.EventData._34, scene.EventData.Result,
                                        state.PlayerControlFlags, dialogue.IsOpen, dialogue.IsAwaitingChoice));
                                    Assert.Same(npc, scene.Entity);
                                    Assert.Same(hero, arc.Proxy.EntityFollowedByCamera);
                                    Assert.Same(npc, dialogue.PortraitSpeaker);
                                    Assert.True(owner.ToBeRemoved);
                                    Assert.True(peerOwner.ToBeRemoved);
                                    Assert.Contains(owner, world.Entities);
                                    Assert.Contains(peerOwner, world.Entities);
                                    Assert.Null(PortalScanner.FindPortalAtTile(host.Portals, hero.TileX, hero.TileY));

                                    var box = dialogue.Box;
                                    Assert.Equal(("slide-in", 3, 3, 3, 0, 1), (box.Phase, box.TextFlags, box.ScrollMode, box.CloseMode,
                                        dialogue.PageIndexForTests, dialogue.PageCountForTests));
                                    var tokens = DialogueDirector.Tokenize(page);
                                    Assert.All(tokens, token => Assert.True(token.Kind is DialogueTokenKind.Character or DialogueTokenKind.MarkedGlyph
                                        or DialogueTokenKind.NewLine or DialogueTokenKind.Voice));
                                    int glyphs = tokens.Count(token => token.Kind is DialogueTokenKind.Character or DialogueTokenKind.MarkedGlyph);
                                    int marked = tokens.Count(token => token.Kind == DialogueTokenKind.MarkedGlyph);
                                    int breaks = tokens.Count(token => token.Kind == DialogueTokenKind.NewLine);
                                    int voices = tokens.Count(token => token.Kind == DialogueTokenKind.Voice);
                                    Assert.Equal((76, 4, 2, 1), (glyphs, marked, breaks, voices));
                                    // Two breaks fit the three rows. The first interpreter step takes one pass; an edge is read on the next pass.
                                    int budget = 2 * slidePasses + 1 + (glyphs + breaks) * stepDelay + 2;
                                    Assert.Equal(351, budget);
                                    output.WriteLine($"{node}: glyphs/marked/breaks/voices {glyphs}/{marked}/{breaks}/{voices}, {budget} ticks at 50 Hz.");

                                    var live = arc.Entities.ToArray();
                                    var preserved = live.Select(ActorState).ToArray();
                                    var collisions = host.Collidables.ToArray();
                                    int pass = dialogue.PassCountForTests, openSerial = dialogue.OpenSerial, firstTrace = arc.Trace.Count;
                                    int npcMotion = npc.MotionTickCount;
                                    var boxReads = new List<(int Pc, int Next, int Size, int Marker, int Return, int Result,
                                        EntityScriptProxy? Logic, bool Open, bool BlocksInEngine)>();
                                    arc.Runner.TraceSink += entry =>
                                    {
                                        if (entry.ProgramSlot == B && entry.State.Parameters[0] == rootPc && entry.CodeIndex is waitPc or breakPc)
                                            boxReads.Add((entry.CodeIndex, entry.State.CodeIndex, entry.Size, entry.State.Parameters[1],
                                                entry.State._34, entry.State.Result, hero.LogicEntity, dialogue.IsOpen,
                                                world.Entities.Contains(owner) || world.Entities.Contains(peerOwner)));
                                    };
                                    int glyphStart = box.GlyphCount, firstGlyph = 0, lastGlyph = 0, readyAt = 0, edgeAt = 0, closingAt = 0, resumedAt = 0;
                                    for (int i = 1; i <= budget; ++i)
                                    {
                                        int tick = arc.Frame, traceStart = arc.Trace.Count, previousGlyphs = box.GlyphCount;
                                        uint held = state.TickPad.ButtonsHold;
                                        boxReads.Clear();
                                        septimusReads.Clear();
                                        terminalReads.Clear();
                                        linkedRan = false;
                                        breakPcs.Clear();
                                        bool press = readyAt != 0 && edgeAt == 0;
                                        if (press)
                                        {
                                            Assert.True(box.IsWaitingForPress && box.IsTypingDone && (box.CloseMode & 2) != 0);
                                            Assert.Equal(0u, held);
                                            arc.Press(PadState.Square, 0.02f);
                                            edgeAt = arc.Frame;
                                        }
                                        else
                                        {
                                            arc.OneFrame(0.02f);
                                        }

                                        bool resumed = boxReads.Any(read => read.Pc == breakPc);
                                        ArcInstruction[] expected =
                                        [
                                            new(tick, B, rootPc, waitPc, 0x39, EventTraceKind.Implemented),
                                            ..(resumed ? new ArcInstruction[] { new(tick, B, rootPc, breakPc, 0x00, EventTraceKind.Break) } : []),
                                            new(tick, B, 380, 387, 0xFF, EventTraceKind.End),
                                            new(tick, B, 388, 427, 0xFF, EventTraceKind.End),
                                            new(tick, B, 428, 451, 0xFF, EventTraceKind.End),
                                        ];
                                        Assert.Equal(expected, arc.Trace.Skip(traceStart));
                                        Assert.Equal(resumed ? 2 : 1, boxReads.Count);
                                        Assert.Equal((waitPc, waitPc, resumed ? 1 : 0, 0, 267, 1, npc, !resumed, false), boxReads[0]);
                                        Assert.Equal(resumed ? nextPc : waitPc, scene.EventData.CodeIndex);
                                        Assert.Same(npc, scene.Entity);
                                        Assert.Same(hero, arc.Proxy.EntityFollowedByCamera);
                                        Assert.Equal((openedAt + i, pass + i, openSerial, !resumed, false, resumed ? locked : message),
                                            (arc.Frame, dialogue.PassCountForTests, dialogue.OpenSerial, dialogue.IsOpen,
                                                dialogue.IsAwaitingChoice, state.PlayerControlFlags));
                                        uint pressed = press ? PadState.Square : 0u;
                                        Assert.Equal((pressed, pressed, press ? 0u : held), (state.TickPad.ButtonsHold,
                                            state.TickPad.ButtonsJustPressed, state.TickPad.ButtonsReleased));
                                        Assert.Equal(preserved, arc.Entities.Select(ActorState));
                                        Assert.Equal(collisions, host.Collidables);
                                        Assert.Equal((idlePose, npcMotion + i), (Position(npc), npc.MotionTickCount));
                                        Assert.DoesNotContain(owner, world.Entities);
                                        Assert.DoesNotContain(peerOwner, world.Entities);
                                        Assert.Null(arc.EntityByRecord(2));
                                        Assert.Null(arc.EntityByRecord(3));
                                        foreach (var (actor, mover) in new[] { (hero, controller), (jess, jessController), (npc, npcBody) })
                                        {
                                            Assert.Equal((0, 0, 0, 0, 0, 0, 0), (actor.ForceX, actor.ForceY, actor.ForceZ,
                                                actor.FinalForceX, actor.FinalForceY, actor.LastTickDeltaX, actor.LastTickDeltaY));
                                            Assert.True(mover.IsGrounded);
                                            Assert.False(IsBlocked(actor, mover));
                                        }
                                        Assert.Equal((false, false, false), (warp.HasPendingArrival, warp.IsTransitionInProgress, state.IsWarpDisabled));
                                        Assert.Null(warp.PendingWorldPathForTests);
                                        Assert.Null(state.InteractLatchEntity);
                                        Assert.False(linkedRan);
                                        AssertMapState(thresholdTaken: true, expectedInventory: grantedInventory);
                                        Assert.Equal(0, box.ScrollPixels);
                                        Assert.InRange(box.GlyphCount - previousGlyphs, 0, 1);
                                        if (box.GlyphCount != previousGlyphs)
                                        {
                                            if (firstGlyph == 0)
                                                firstGlyph = arc.Frame;
                                            lastGlyph = arc.Frame;
                                        }
                                        if (readyAt == 0 && box.IsWaitingForPress)
                                        {
                                            Assert.True(box.IsTypingDone);
                                            Assert.Equal("typed", box.Phase);
                                            Assert.Equal(glyphs, box.GlyphCount - glyphStart);
                                            readyAt = arc.Frame;
                                        }
                                        if (closingAt == 0 && box.IsClosing)
                                        {
                                            Assert.Equal(edgeAt + 1, arc.Frame);
                                            closingAt = arc.Frame;
                                        }
                                        if (resumed)
                                        {
                                            Assert.Equal((breakPc, nextPc, 1, 0, 267, 1, npc, false, false), boxReads[1]);
                                            Assert.Equal(nextPc, Assert.Single(breakPcs));
                                            resumedAt = arc.Frame;
                                            break;
                                        }
                                        Assert.Empty(breakPcs);
                                    }

                                    output.WriteLine($"{node}: first/last glyph {firstGlyph}/{lastGlyph}, ready {readyAt}, "
                                        + $"edge {edgeAt}, closing {closingAt}, released/resumed {resumedAt}, PC {scene.EventData.CodeIndex}, "
                                        + $"name open {dialogue.NameBox.IsSlotOpen}, portrait state {dialogue.Portrait.State}, "
                                        + $"{arc.Trace.Count - firstTrace} B instructions.");
                                    Assert.Equal((2157, 2465, 2469, 2470, 2471, 2489),
                                        (firstGlyph, lastGlyph, readyAt, edgeAt, closingAt, resumedAt));
                                    Assert.Equal(4 * budget + 1, arc.Trace.Count - firstTrace);
                                    Assert.False(dialogue.NameBox.IsSlotOpen);
                                    Assert.Equal(InventoryPortrait.StateIdle, dialogue.Portrait.State);
                                }
                            }

                            void AssertMove(EntityScriptProxy actor, CharacterControllerComponent controller, (double X, double Y, double Z) initial,
                                int tick, int grounded, uint animation)
                            {
                                Assert.False(IsBlocked(actor, controller), $"Unexpected contact for record {actor.EntityRefId} at sample {arc.Frame}.");
                                Assert.Equal((initial.X + tick * (double)eastStep, initial.Y, initial.Z), Position(actor));
                                Assert.Equal((159744, 0, 0, 159744, 0, 24u, animation, animation),
                                    (actor.ForceX, actor.ForceY, actor.ForceZ, actor.LastTickDeltaX, actor.LastTickDeltaY,
                                        actor.CurrentDirection, actor.CurrentAnimationId, actor.TargetAnimationId));
                                Assert.Equal((z * one, grounded, grounded != 0), (actor.FloorHeight, actor.IsOnGround, controller.IsGrounded));
                                Assert.Null(actor.RidingEntity);
                                Assert.Null(actor.PlatformEntity);
                            }

                            void ProbeEastLane(EntityScriptProxy actor, CasaEngine.Framework.Scene.Entities.Entity actorOwner,
                                CharacterControllerComponent controller, int steps, bool grounded)
                            {
                                var position = Position(actor);
                                var bounds = Bounds(actor);
                                double right = bounds.X1 + steps * eastStep;
                                Assert.Same(world, actorOwner.World);
                                Assert.Equal(0x40u, controller.Settings.WalkabilityMask);
                                Assert.Equal(CellsCollisionField.WalkabilityMaskFor(actor.Flags), controller.Settings.WalkabilityMask);
                                var collision = Assert.IsType<CollisionComponent>(actorOwner.GetComponent<CollisionComponent>());
                                var fixture = Assert.Single(collision.Fixtures);
                                var box = Assert.IsType<Box>(fixture.Shape);
                                var root = actorOwner.RootComponent!;
                                var offset = collision.Position - root.Position + fixture.LocalPosition;
                                Assert.Equal((new Vector3((float)(bounds.X1 - bounds.X0), (float)(bounds.Y1 - bounds.Y0),
                                        (float)(bounds.Z1 - bounds.Z0)), new Vector3(0, 0, 16)),
                                    (box.Size, offset));
                                Assert.Equal(new Vector3((float)position.X, (float)position.Y, (float)position.Z), root.Position);
                                Assert.DoesNotContain(host.Collidables, other =>
                                {
                                    if (other == actor)
                                        return false;
                                    var obstacle = Bounds(other);
                                    return obstacle.X0 < right && obstacle.X1 > bounds.X0 && obstacle.Y0 < bounds.Y1
                                        && obstacle.Y1 > bounds.Y0 && obstacle.Z0 < bounds.Z1 && obstacle.Z1 > bounds.Z0;
                                });
                                for (int tick = 0; tick <= steps; ++tick)
                                    Assert.False(probe.TryFindObstacle(actorOwner, root.Position + Vector3.UnitX * (tick * eastStep), out _));
                                for (int x = (int)Math.Floor(bounds.X0); x < right; ++x)
                                for (int y = (int)Math.Floor(bounds.Y0); y < bounds.Y1; ++y)
                                {
                                    var point = new Vector3(x, y, (float)bounds.Z0 + controller.Settings.StepHeight);
                                    Assert.True(field.TrySampleGround(point, float.MaxValue, controller.Settings.WalkabilityMask, out var cell));
                                    Assert.True(cell.IsWalkable && cell.GroundHeight == z && cell.Normal == Vector3.UnitZ,
                                        $"Unexpected terrain for record {actor.EntityRefId} at ({x}, {y}): {cell.GroundHeight}, {cell.Normal}, {field.SampleRawWalkability(point):X}.");
                                    Assert.Equal(0, field.SampleGroundProperty(point) & 0xf);
                                    Assert.Null(PortalScanner.FindPortalAtTile(host.Portals, x / 24, y / 16));
                                    Assert.Equal(new[] { 1, 2, 3, 4 }, ZonesAt(x / 24, y / 16));
                                }
                                Assert.Equal(grounded, bounds.Z0 == z);
                                var physics = world.PhysicsWorld;
                                using var shape = physics.CreateQueryShape(new Box { Size = box.Size - new Vector3(2f * controller.Settings.SkinWidth) }, Vector3.One);
                                var from = root.Position + offset;
                                var mask = controller.Settings.GetSweepChannelMask();
                                Assert.False(physics.ShapeSweep(shape, Matrix.CreateTranslation(from), Matrix.CreateTranslation(from + Vector3.UnitX * (steps * eastStep)),
                                    out _, mask, controller.Settings.HitTriggers, collision));
                                output.WriteLine($"East probe {actor.EntityRefId}: {bounds} to right {right}, floor Z{z}, mask 0x40/0x{mask:X}.");
                            }
                        }

                        void ProbeLane(double left, double right, double top, double bottom)
                        {
                            Assert.DoesNotContain(host.Collidables, actor =>
                            {
                                var bounds = Bounds(actor);
                                return bounds.X0 < right && bounds.X1 > left && bounds.Y0 < bottom && bounds.Y1 > top
                                    && bounds.Z0 < birthZ + 32 && bounds.Z1 > birthZ;
                            });
                            for (int x = (int)Math.Floor(left); x < right; ++x)
                            for (int y = (int)Math.Floor(top); y < bottom; ++y)
                            {
                                var point = new Vector3(x, y, birthZ);
                                Assert.True(field.TrySampleGround(point, float.MaxValue, npcMask, out var cell));
                                Assert.Equal(((float)birthZ, Vector3.UnitZ, true), (cell.GroundHeight, cell.Normal, cell.IsWalkable));
                                Assert.Equal(0, field.SampleGroundProperty(point) & 0xf);
                                int tileX = x / 24, tileY = y / 16;
                                Assert.Equal(new[] { 1, 2, 3, 4 }, ZonesAt(tileX, tileY));
                                Assert.Equal(tileX == column && tileY == row ? portal : null, PortalScanner.FindPortalAtTile(host.Portals, tileX, tileY));
                            }
                        }

                        IEnumerable<int> ZonesAt(int x, int y) => zones.Where(zone =>
                            x >= int.Parse(zone.CustomProperties["X1"], CultureInfo.InvariantCulture)
                            && x <= int.Parse(zone.CustomProperties["X2"], CultureInfo.InvariantCulture)
                            && y >= int.Parse(zone.CustomProperties["Y1"], CultureInfo.InvariantCulture)
                            && y <= int.Parse(zone.CustomProperties["Y2"], CultureInfo.InvariantCulture))
                            .Select(zone => int.Parse(zone.CustomProperties["Index"], CultureInfo.InvariantCulture));
                    }

                    void MeasureIdleDelay()
                    {
                        const int delayStart = 1986, delayPc = 302, duration = 20, budget = duration + 1, breakPc = 304;
                        Assert.Equal(new[] { 0x37, duration, 0x00, 0x2D, 1 }, document.Codes[delayPc..307]);
                        Assert.Equal((delayPc, 0, 1, 2, 0x37, 1, 267, delayPc, 0, true, 0u), readings[^1]);
                        Assert.Equal((delayStart, (132d, 254d, 48d), (108d, 256d, 32d), 0u, 0u, -159744, 1),
                            (arc.Frame, Position(block), Position(peer), block.CurrentAnimationId, block.TargetAnimationId, block.ForceX, block.ForceAdjusted));
                        Assert.Same(peer, block.XCollisionEntity);
                        var idle = block.AnimSetsByAnim[0];
                        Assert.Equal((0, 0, 0), (idle.Speed, idle.Acceleration & 0xF, idle.IsZForceApplied));
                        Assert.Null(block.RidingEntity);
                        Assert.Null(block.PlatformEntity);
                        Assert.Null(host.SoundPlayer);

                        var stationary = actors.Select(ActorState).ToArray();
                        var collidables = host.Collidables.ToArray();
                        int passBefore = dialogue.PassCountForTests, serialBefore = dialogue.OpenSerial, contactCount = block.EntityBlockCount;
                        for (int i = 1; i <= budget; ++i)
                        {
                            int tick = arc.Frame, firstTrace = arc.Trace.Count;
                            readings.Clear();
                            breakPcs.Clear();
                            linkedRan = false;
                            arc.OneFrame(0.02f);

                            Assert.NotEmpty(readings);
                            bool advanced = readings[0].Size != 0;
                            Assert.Equal(i == budget, advanced);
                            Assert.Equal(advanced ? 2 : 1, readings.Count);
                            Assert.Equal((delayPc, advanced ? 2 : 0, i == 1 ? 1 : 0, 2, 0x37, 1, 267, delayPc, i, true, 0u), readings[0]);
                            ArcInstruction[] expected =
                            [
                                new(tick, B, rootPc, delayPc, 0x37, EventTraceKind.Implemented),
                                ..(advanced ? new ArcInstruction[] { new(tick, B, rootPc, breakPc, 0x00, EventTraceKind.Break) } : []),
                                new(tick, B, 380, 387, 0xFF, EventTraceKind.End),
                                new(tick, B, 388, 427, 0xFF, EventTraceKind.End),
                                new(tick, B, 428, 451, 0xFF, EventTraceKind.End),
                            ];
                            Assert.Equal(expected, arc.Trace.Skip(firstTrace));
                            if (advanced)
                            {
                                Assert.Equal((305, 1, 0, 2, 0x00, 1, 267, 0, budget, true, 0u), readings[1]);
                                Assert.Equal(305, Assert.Single(breakPcs));
                            }
                            else
                                Assert.Empty(breakPcs);

                            if (i is 1 or duration or budget)
                                output.WriteLine($"Block idle sample {arc.Frame}: B {string.Join("; ", readings)}, "
                                    + $"pose {Position(block)}, force {block.ForceX}/{block.FinalForceX}, owner {block.XCollisionEntity?.EntityRefId}, "
                                    + $"adjusted {block.ForceAdjusted}, contacts {block.EntityBlockCount}, H1/H2 {Displacements(body)}.");
                            Assert.Equal((delayStart + i, 0x04u, false, false, serialBefore, passBefore + i),
                                (arc.Frame, state.PlayerControlFlags, dialogue.IsOpen, dialogue.IsAwaitingChoice, dialogue.OpenSerial, dialogue.PassCountForTests));
                            Assert.Equal((0u, 0u, 0u), (state.TickPad.ButtonsHold, state.TickPad.ButtonsJustPressed, state.TickPad.ButtonsReleased));
                            Assert.Same(block, arc.Proxy.EntityFollowedByCamera);
                            Assert.Same(world, owner.World);
                            Assert.Same(world, peerOwner.World);
                            Assert.Equal(actors, arc.Entities);
                            Assert.Equal(stationary, arc.Entities.Select(ActorState));
                            Assert.Equal(collidables, host.Collidables);
                            Assert.Equal(heroBefore, ActorState(hero));
                            Assert.Equal((0, 0, 0, 0, 0, 0, 0, 0, 0, z * one, false),
                                (block.ForceX, block.ForceY, block.ForceZ, block.FinalForceX, block.FinalForceY, block.FinalForceZ,
                                    block.LastTickDeltaX, block.LastTickDeltaY, block.IsOnGround, block.FloorHeight, body.IsGrounded));
                            Assert.Equal((0, 0, contactCount), (block.Speed, block.TargetForceX, block.EntityBlockCount));
                            Assert.Null(block.XCollisionEntity);
                            Assert.False(IsBlocked(block, body));
                            Assert.False(IsBlocked(peer, peerBody));
                            Assert.False(IsBlocked(jess, jessController));
                            Assert.False(IsBlocked(hero, controller));
                            Assert.Equal((0f, 0f, 0f, 0f), Displacements(body));
                            Assert.Null(arc.EntityByRecord(1));
                            Assert.Null(arc.EntityByRecord(5));
                            Assert.False(linkedRan);
                            Assert.Equal((false, false, false), (warp.HasPendingArrival, warp.IsTransitionInProgress, state.IsWarpDisabled));
                            Assert.Null(warp.PendingWorldPathForTests);
                            Assert.Null(state.InteractLatchEntity);
                            Assert.Equal(432, Assert.Single(arc.SkippedOrExceeded).Pc);
                            AssertMapState(thresholdTaken: true, expectedInventory: grantedInventory);
                        }
                    }

                    void ProbeContactBand()
                    {
                        Assert.Equal((1964, (180.5625d, 254d, 48d), (108d, 256d, 32d), -159744, 0),
                            (arc.Frame, Position(block), Position(peer), block.ForceX, block.ForceAdjusted));
                        Assert.Same(world, owner.World);
                        Assert.Same(world, peerOwner.World);
                        Assert.Same(block, arc.Proxy.EntityFollowedByCamera);
                        Assert.Equal((0x40u, uint.MaxValue), (body.Settings.WalkabilityMask, channelMask));
                        Assert.Equal((0x40u, uint.MaxValue), (peerBody.Settings.WalkabilityMask, peerBody.Settings.GetSweepChannelMask()));
                        var peerCollision = Assert.IsType<CollisionComponent>(peerOwner.GetComponent<CollisionComponent>());
                        var peerFixture = Assert.Single(peerCollision.Fixtures);
                        Assert.Equal(box.Size, Assert.IsType<Box>(peerFixture.Shape).Size);
                        Assert.Equal(offset, peerCollision.Position - peerOwner.RootComponent!.Position + peerFixture.LocalPosition);
                        Assert.Equal((96d, 248d, 32d, 120d, 264d, 64d), Bounds(peer));

                        var from = root.Position;
                        var flush = new Vector3(132f, from.Y, from.Z);
                        Assert.False(probe.TryFindObstacle(owner, flush, out _));
                        Assert.True(probe.TryFindObstacle(owner, new Vector3(MathF.BitDecrement(flush.X), from.Y, from.Z), out var obstacle));
                        Assert.Same(peerOwner, obstacle);
                        Assert.False(physics.ShapeSweep(shape, Matrix.CreateTranslation(from), Matrix.CreateTranslation(flush),
                            out _, channelMask, body.Settings.HitTriggers, collision));
                        var fullEnd = from - Vector3.UnitX * (contactBound * step);
                        if (physics.ShapeSweep(shape, Matrix.CreateTranslation(flush), Matrix.CreateTranslation(fullEnd),
                            out var hit, channelMask, body.Settings.HitTriggers, collision))
                            Assert.Same(peerCollision, hit.Collider);
                        Assert.DoesNotContain(host.Collidables, actor =>
                        {
                            if (actor == block || actor == peer)
                                return false;
                            var other = Bounds(actor);
                            return other.X0 < from.X + half.X && other.X1 > fullEnd.X - half.X && other.Y0 < extents.Y1 && other.Y1 > extents.Y0
                                && other.Z0 < extents.Z1 && other.Z1 > extents.Z0;
                        });
                        for (int x = (int)MathF.Floor(from.X + half.X); x >= MathF.Floor(fullEnd.X - half.X); --x)
                        for (int y = (int)extents.Y0; y < extents.Y1; ++y)
                        {
                            var point = new Vector3(x, y, reach);
                            Assert.True(field.TrySampleGround(point, float.MaxValue, walkMask, out var sample));
                            Assert.Equal((16f, Vector3.UnitZ, true), (sample.GroundHeight, sample.Normal, sample.IsWalkable));
                            Assert.Null(PortalScanner.FindPortalAtTile(host.Portals, x / 24, y / 16));
                            Assert.Equal(new[] { 1, 2, 3, 4 }, ZonesAt(x / 24, y / 16));
                        }
                    }

                    IEnumerable<int> ZonesAt(int x, int y)
                    {
                        foreach (var zone in zones)
                        {
                            int Read(string key) => int.Parse(zone.CustomProperties[key], CultureInfo.InvariantCulture);
                            if (x >= Read("X1") && x <= Read("X2") && y >= Read("Y1") && y <= Read("Y2"))
                                yield return Read("Index");
                        }
                    }
                }

                string? Step()
                {
                    int traceStart = arc.Trace.Count, counter = nextWait.Counter;
                    var previousJess = Position(jess);
                    var previousHero = Position(hero);
                    linkedRan = false;
                    breakPcs.Clear();
                    arc.OneFrame(0.02f);
                    var trace = arc.Trace.Skip(traceStart).ToArray();
                    var currentJess = Position(jess);
                    var currentLinked = Position(born);
                    var currentHero = Position(hero);
                    var motion = controller.LastContact;
                    bool waitExit = trace.Any(step => step.ProgramStart == 388 && step.Pc == 422);
                    bool walkExit = trace.Any(step => step.ProgramStart == 140 && step.Pc == 243);
                    if (IsBlocked(hero, controller) || IsBlocked(jess, jessController) || IsBlocked(born, linkedController)
                        || (jess.EntityBlockCount, jess.SlideCount, born.EntityBlockCount, born.SlideCount) != motionCounts
                        || currentJess.X - previousJess.X != jess.FinalForceX / (double)one)
                        return "contact";
                    if (!controller.IsGrounded || hero.IsOnGround != 1 || hero.PosZ != z * one
                        || !jessController.IsGrounded || jess.IsOnGround != 1 || jess.PosZ != z * one
                        || born.IsOnGround != 0 || born.PosZ != 36 * one)
                        return "support";
                    if (dialogue.IsOpen || serial != dialogue.OpenSerial || state.InteractLatchEntity is not null)
                        return "dialogue";
                    if (!actorSet.SequenceEqual(Actors()))
                        return "actor set changed";
                    if (state.PlayerControlFlags != GameState.PlayerControlBits.ControlLocked || state.IsWarpDisabled)
                        return "control";
                    if (warp.HasPendingArrival || warp.IsTransitionInProgress)
                        return "warp";
                    if (walkExit)
                        return "walk exit";

                    Assert.Equal((0u, 0u, 0u), (state.TickPad.ButtonsHold, state.TickPad.ButtonsJustPressed, state.TickPad.ButtonsReleased));
                    AssertMapState(thresholdTaken: true);
                    AssertNoTransitionOrDialogue(GameState.PlayerControlBits.ControlLocked);
                    Assert.Equal(stableOtherActors, Actors().Where(actor => actor != jess && actor != born).Select(ActorState));
                    Assert.Equal(Actors(), host.Collidables.Where(actor => actor != hero));
                    Assert.Equal((previousHero.X, previousHero.Y, (double)z), currentHero);
                    Assert.Equal((0, 0, 0, 0, 0f, 0f), (hero.ForceX, hero.ForceY, hero.FinalForceX, hero.FinalForceY,
                        motion.ActualH1Amount, motion.ActualH2Amount));
                    Assert.Equal((north, north, 0u, 0u), (hero.CurrentDirection, hero.TargetDirection, hero.CurrentAnimationId, hero.TargetAnimationId));
                    Assert.Equal((jessFlags, stableLinkedState with { Volume = Bounds(born) }), ((jess.Status, jess.Flags), ActorState(born)));
                    int force = neutral == 1 ? 0 : speed;
                    float stepX = force / (float)one;
                    Assert.Equal((start.X + (neutral - 1) * speed / (double)one, start.Y, start.Z), currentJess);
                    Assert.Equal((east, 9u, force, 0, force, 0, z * one),
                        (jess.TargetDirection, jess.TargetAnimationId, jess.ForceX, jess.ForceY, jess.FinalForceX, jess.FinalForceY, jess.FloorHeight));
                    Assert.Equal((stepX, stepX, 0f, 0f), Displacements(jessController));
                    Assert.Equal((0f, 0f, 0f, 0f), Displacements(linkedController));
                    Assert.Equal((0, 0, 0, 0, 0), (born.ForceX, born.ForceY, born.FinalForceX, born.FinalForceY, born.IsOnGround));
                    Assert.Contains(born.FloorHeight, new[] { 16 * one, 32 * one });
                    Assert.Null(jess.PlatformEntity);
                    Assert.Null(born.PlatformEntity);
                    Assert.Equal((239, 239, 108 * one, 136 * one, 0, jess, previousJess.X, previousJess.Y), walkState);
                    Assert.True(linkedRan);
                    var exactLinked = (X: previousJess.X, Y: previousJess.Y + 16, Z: previousJess.Z + 20);
                    Assert.Equal(exactLinked, linkedAtC);
                    // The linked write precedes physics; the controller root drops the subpixel on pullback.
                    Assert.Equal((Math.Truncate(exactLinked.X), exactLinked.Y, exactLinked.Z), currentLinked);
                    Assert.Equal((420, 420, counter + 1, waitExit ? 2 : 0), nextWait);
                    Assert.Equal(waitExit ? new[] { (422, -25), (397, 30), (427, 0) } : [], returnTrace);
                    Assert.Equal(new[] { 462 }, breakPcs);

                    int tick = arc.Frame - 1;
                    ArcInstruction[] expected =
                    [
                        ..(neutral == 1 ? new ArcInstruction[]
                        {
                            new(tick, B, 140, 235, 0x43, EventTraceKind.Implemented),
                            new(tick, B, 140, 237, 0x09, EventTraceKind.Implemented),
                        } : []),
                        new(tick, B, 140, 239, 0x0B, EventTraceKind.Implemented),
                        new(tick, B, 380, 387, 0xFF, EventTraceKind.End),
                        new(tick, B, 388, 420, 0x37, EventTraceKind.Implemented),
                        ..(waitExit ? new ArcInstruction[]
                        {
                            new(tick, B, 388, 422, 0x02, EventTraceKind.Implemented),
                            new(tick, B, 388, 397, 0x30, EventTraceKind.Implemented),
                            new(tick, B, 388, 427, 0xFF, EventTraceKind.End),
                        } : []),
                        new(tick, B, 428, 451, 0xFF, EventTraceKind.End),
                        new(tick, C, 452, 462, 0x49, EventTraceKind.Implemented),
                        new(tick, C, 452, 452, 0x89, EventTraceKind.Implemented),
                        new(tick, C, 452, 461, 0x00, EventTraceKind.Break),
                    ];
                    Assert.Equal(expected, trace);
                    return waitExit ? "competing wait exit" : null;
                }

                static bool IsBlocked(EntityScriptProxy entity, CharacterControllerComponent body)
                {
                    var contact = body.LastContact;
                    return contact.RequestedH1Amount != contact.ActualH1Amount || contact.RequestedH2Amount != contact.ActualH2Amount
                        || contact.H1Curtailed || contact.H2Curtailed || contact.SweepHit || contact.WalkMeshObstacles.Count != 0
                        || entity.XCollisionEntity is not null || entity.ForceAdjusted != 0;
                }

                static (float, float, float, float) Displacements(CharacterControllerComponent body)
                {
                    var contact = body.LastContact;
                    return (contact.RequestedH1Amount, contact.ActualH1Amount, contact.RequestedH2Amount, contact.ActualH2Amount);
                }

                void ProbeActorBand(EntityScriptProxy actor, int toX, bool onGround, int? toY = null, int? fromX = null,
                    EntityScriptProxy? movingPeer = null)
                {
                    var pose = Position(actor);
                    var volume = Bounds(actor);
                    var actorEntity = Assert.IsType<CasaEngine.Framework.Scene.Entities.Entity>(actor.OwnerEntity);
                    var moverController = Assert.IsType<CharacterControllerComponent>(actor.Controller);
                    int firstX = fromX ?? (int)pose.X;
                    int lastY = toY ?? (int)pose.Y;
                    for (int x = firstX; x <= toX; x++)
                    for (int y = (int)pose.Y; y <= lastY; y++)
                    {
                        if (probe.TryFindObstacle(actorEntity, new Vector3(x, y, (float)pose.Z), out var obstacle))
                        {
                            Assert.NotNull(movingPeer);
                            Assert.Same(movingPeer.OwnerEntity, obstacle);
                        }
                        Assert.DoesNotContain(host.Collidables, other =>
                        {
                            if (other == actor || other == movingPeer)
                                return false;
                            var box = Bounds(other);
                            return box.X0 < x + volume.X1 - pose.X && box.X1 > x + volume.X0 - pose.X
                                && box.Y0 < y + volume.Y1 - pose.Y && box.Y1 > y + volume.Y0 - pose.Y
                                && box.Z0 < volume.Z1 && box.Z1 > volume.Z0;
                        });
                    }
                    for (int px = (int)(firstX + volume.X0 - pose.X); px < toX + volume.X1 - pose.X; px++)
                    for (int py = (int)volume.Y0; py < lastY + volume.Y1 - pose.Y; py++)
                    {
                        var point = new Vector3(px, py, (float)volume.Z0 + moverController.Settings.StepHeight);
                        Assert.True(field.TrySampleGround(point, float.MaxValue, moverController.Settings.WalkabilityMask, out var sample));
                        Assert.Equal(Vector3.UnitZ, sample.Normal);
                        Assert.Equal(0, field.SampleGroundProperty(point));
                        Assert.Null(PortalScanner.FindPortalAtTile(host.Portals, px / 24, py / 16));
                        if (onGround)
                        {
                            Assert.Equal(((float)z, true), (sample.GroundHeight, sample.IsWalkable));
                            Assert.Equal(0, field.SampleRawWalkability(point));
                        }
                        else
                        {
                            Assert.True(sample.GroundHeight < volume.Z0);
                            linkedGround.Add(sample.GroundHeight);
                        }
                    }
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
        static (EntityScriptProxy Actor, (double, double, double, double, double, double) Volume, EntityStatus Status,
            uint Flags, uint Direction, uint TargetDirection, uint Animation, uint TargetAnimation) ActorState(EntityScriptProxy actor) =>
            (actor, Bounds(actor), actor.Status, actor.Flags, actor.CurrentDirection, actor.TargetDirection, actor.CurrentAnimationId, actor.TargetAnimationId);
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

        void AssertMapState(bool thresholdTaken = false, short[]? expectedInventory = null, bool sceneComplete = false)
        {
            Assert.Equal((thresholdTaken, sceneComplete, false), ScenarioFlags());
            var expectedFlags = departure.GameFlags;
            if (thresholdTaken || sceneComplete)
            {
                expectedFlags = departure.GameFlags.ToArray();
                if (thresholdTaken)
                    expectedFlags[g01e0 >> 5] |= 1u << (int)(g01e0 & 31);
                if (sceneComplete)
                    expectedFlags[g01e1 >> 5] |= 1u << (int)(g01e1 & 31);
            }
            Assert.Equal(expectedFlags, state.GameFlags);
            Assert.Equal(expectedInventory ?? inventory, state.NumberOfItems);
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

        void AssertNoTransitionOrDialogue(uint control = 0, int? expectedSerial = null)
        {
            Assert.Equal(control, state.PlayerControlFlags);
            Assert.False(state.IsWarpDisabled);
            Assert.False(warp.HasPendingArrival);
            Assert.False(warp.IsTransitionInProgress);
            Assert.Null(warp.PendingWorldPathForTests);
            Assert.False(dialogue.IsOpen);
            Assert.Equal(expectedSerial ?? serial, dialogue.OpenSerial);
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
