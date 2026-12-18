#nullable enable
using System;
using System.Collections.Generic;
using System.Linq;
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
using Alundra.Session;
using Alundra.Tests.Audio;
using Alundra.Tests.Support;
using Alundra.Transitions;
using CasaEngine.Framework.Assets;
using CasaEngine.Framework.Assets.TileMap;
using CasaEngine.Framework.Dialogue.Assets;
using CasaEngine.Framework.Dialogue.Runtime;
using CasaEngine.Framework.Dialogue.Yarn;
using CasaEngine.Framework.Scene.Entities.Components;
using Microsoft.Xna.Framework;
using Xunit;
using Xunit.Abstractions;

namespace Alundra.Tests.Arcs;

[Collection(MusicPlayerSingletonCollection.Name)]
public sealed partial class Inoa253NorthArrivalQualificationTests(ITestOutputHelper output)
{
    private enum ArrivalStop
    {
        Lock, FirstMessage, SecondMessage, C0Wait, BSecondFlag, ThirdMessage, C0SecondRelay, ControlReturned, ChestApproach, ChestLatchReleased,
    }

    [Fact]
    public void Map253ReconstructedNorthArrivalStopsAtTheFirstLoadScriptLock() => RunNorthArrival(ArrivalStop.Lock);

    [Fact]
    public void Map253ReconstructedNorthArrivalStopsAtTheFirstScriptedMessage() => RunNorthArrival(ArrivalStop.FirstMessage);

    [Fact]
    public void Map253ReconstructedNorthArrivalClosesTheFirstMessageAndStopsAtTheSecond() => RunNorthArrival(ArrivalStop.SecondMessage);

    [Fact]
    public void Map253ReconstructedNorthArrivalClosesTheSecondMessageAndStopsAtC0Wait() => RunNorthArrival(ArrivalStop.C0Wait);

    [Fact]
    public void Map253ReconstructedNorthArrivalReleasesBAtT8003AndStopsAtT8002() => RunNorthArrival(ArrivalStop.BSecondFlag);

    [Fact]
    public void Map253ReconstructedNorthArrivalReleasesC0OnTerrainAndStopsAtTheThirdMessage() => RunNorthArrival(ArrivalStop.ThirdMessage);

    [Fact]
    public void Map253ReconstructedNorthArrivalClosesTheThirdMessageAndStopsAtC0SecondRelay() => RunNorthArrival(ArrivalStop.C0SecondRelay);

    [Fact]
    public void Map253ReconstructedNorthArrivalReturnsControlOnTheFirstTickAfterT8002() => RunNorthArrival(ArrivalStop.ControlReturned);

    [Fact]
    public void Map253ReconstructedNorthArrivalStopsAtTheChest7ApproachWithoutInteracting() => RunNorthArrival(ArrivalStop.ChestApproach);

    [Fact]
    public void Map253ReconstructedNorthArrivalTakesChest7OnceAndStopsAtLatchRelease() =>
        RunNorthArrival(ArrivalStop.ChestLatchReleased, native: false);

    private void RunNorthArrival(ArrivalStop stop, bool native = true, DispatchCapture? capture = null)
    {
        const int one = 1 << 16, x = 132, y = 296, z = 16;
        const int A = ScriptHelper.ProgramALoad, B = ScriptHelper.ProgramBMap, C = ScriptHelper.ProgramCTick;
        const uint arrivalAnimation = 0x36, north = 0x10, mask = 0x10041, portalFloor = 0x8000;
        var export = DialogueTestAssets.FindExportRoot();
        var (document, _) = DialogueTestAssets.LoadExportedMap(export, 253);
        Assert.Equal(28, document.EventCodesBTable[129 & 0x7F]);
        Assert.Equal(new[]
        {
            0x30, 0x47, 0, 0x39, 0, 0x10, 0x2D, 2, 0x2D, 3, 0x2D, 4, 0x2D, 5,
            0x09, 0x18, 0x1A, 0, 0, 0x1A, 1, 0x37, 10,
        }, document.Codes[28..51]);

        var arrival = new ArcArrival(x * one, y * one, 0, arrivalAnimation, north);
        int frameLimit = stop switch
        {
            ArrivalStop.Lock => 1,
            ArrivalStop.FirstMessage => 138,
            ArrivalStop.SecondMessage => 282,
            ArrivalStop.C0Wait => 690,
            ArrivalStop.BSecondFlag => 796,
            ArrivalStop.ThirdMessage => 1115,
            ArrivalStop.ChestApproach => 2572,
            ArrivalStop.ChestLatchReleased => 3082,
            _ => 2540,
        };
        using var arc = new ArcRun(new ArcSpec("Inoa253-NorthLock", "Inoa", "Inoa (inner)-253", [],
            0, 0, 0, frameLimit, RealController: true, Prefabs: true, Arrival: arrival),
            beforeInitialize: world =>
                world.Game!.AssetContentManager.RegisterAssetLoader(typeof(TileSetData), new AssetLoader<TileSetData>()),
            exportRoot: export);
        if (!native)
            arc.ConfigureImmediateDialogueDispatch(native: false);
        capture?.Attach(arc);
        if (stop == ArrivalStop.ChestLatchReleased)
        {
            arc.OnFrame += () => Assert.All(arc.Entities.Where(actor => actor.MapEventProgramId == ScriptHelper.ProgramFInteract),
                actor =>
                {
                    Assert.True(arc.Frame >= 2571, $"Unexpected interaction at sample {arc.Frame}.");
                    Assert.Same(arc.EntityByRecord(7), actor);
                });
        }
        var state = ArcRun.State;
        var hero = arc.Hero;
        var host = (IScriptHost)arc.Proxy;
        var warp = WarpDirector.Instance;
        var dialogue = DialogueDirector.Instance;
        int opens = dialogue.OpenSerial;
        var controller = Assert.IsType<CharacterControllerComponent>(hero.Controller);
        var field = Assert.IsType<CellsCollisionField>(arc.RealWorld?.CollisionField);
        var probe = Assert.IsType<MovementObstacleProbe>(arc.RealWorld?.MovementObstacleProbe);
        var effects = Assert.IsType<EffectStage>(arc.Proxy.EffectStage).Reservoir;
        var cells = Assert.IsType<CellStore>(arc.Proxy.CellMutator);
        int cellWrites = 0;
        cells.CellsMutated += indices => cellWrites += indices.Count();
        var gameFlags = state.GameFlags.ToArray();
        var localFlags = state.TemporaryFlags.ToArray();
        var inventory = state.NumberOfItems.ToArray();
        var table = state.MapIdToInternalMapIndexTable.ToArray();
        var portals = host.Portals.Select(portal => portal.Flags).ToArray();
        var audio = AudioState();
        var returnPortal = Assert.Single(host.Portals, p => p.X1 <= 5 && p.X2 >= 5 && p.Y1 <= 18 && p.Y2 >= 18);
        Assert.Equal((0, 252, 0u), (returnPortal.Index, returnPortal.DestMapId, returnPortal.RequiredFacingDirection));
        Assert.Equal((0, 252, 253, mask, 3f),
            (PlayerManager.BootsLevelOf(state), (int)table[252], (int)table[253],
                controller.Settings.WalkabilityMask, controller.Settings.StepHeight));
        Assert.All(gameFlags, flag => Assert.Equal(0u, flag));
        Assert.All(localFlags, flag => Assert.Equal(0u, flag));
        Assert.Equal((5, 18), arc.HeroTileAtLoad);
        Assert.Equal((0u, ~arrivalAnimation, north, ~north),
            (hero.TargetAnimationId, hero.CurrentAnimationId, hero.TargetDirection, hero.CurrentDirection));
        Assert.False(controller.IsGrounded);
        Assert.Empty(arc.Trace);
        Assert.Empty(effects.ActiveSlots);
        Assert.Equal(0u, state.PlayerControlFlags);
        AssertNoTransitionOrDialogue();
        Assert.Equal((122d, 289d, 16d, 143d, 304d, 48d), Bounds(hero));
        AssertSupport();
        int[] bootRecords = [0, 1, 6, 7, 8, 9];
        int[] sceneRecords = [2, 3, 4, 5];
        Assert.Equal(bootRecords, LiveActors().Select(actor => actor.EntityRefId));
        Assert.All(LiveActors(), actor => Assert.Equal(EntityStatus.Loaded, actor.Status));
        var bootVolumes = LiveActors().Select(Bounds).ToArray();
        Observe("At adoption");

        // The clear flag falls through to the lock in the first map-event pass; no second neutral frame is justified.
        Assert.Equal(0u, state.GetFlag(0x47));
        arc.OnInstruction = step =>
        {
            if (step is { Slot: B, ProgramStart: 28 })
            {
                if (step.Pc == 33)
                {
                    Assert.Equal(GameState.PlayerControlBits.ControlLocked, state.PlayerControlFlags);
                    Assert.Equal(bootRecords, LiveActors().Select(actor => actor.EntityRefId));
                }
                if (step.Kind == EventTraceKind.Break)
                {
                    Assert.Equal(bootRecords.Concat(sceneRecords), LiveActors().Select(actor => actor.EntityRefId));
                    Assert.All(LiveActors(), actor => Assert.Equal(EntityStatus.Loaded, actor.Status));
                    Assert.Equal(0, arc.Runner.SpriteEventRunCount);
                }
            }
        };
        arc.OneFrame();
        Observe("First neutral frame");
        foreach (var step in arc.Trace)
            output.WriteLine($"Trace {step.Frame}/{step.Slot}:{step.ProgramStart} {step.Opcode:X2}@{step.Pc}:{step.Kind}");
        Assert.Equal(1, arc.Frame);
        (int Pc, int Opcode)[] expectedB =
        [
            (28, 0x30), (33, 0x10), (34, 0x2D), (36, 0x2D), (38, 0x2D), (40, 0x2D),
            (42, 0x09), (44, 0x1A), (46, 0x00),
        ];
        Assert.Equal(expectedB.Select(step => new ArcInstruction(0, B, 28, step.Pc, step.Opcode,
            step.Pc == 46 ? EventTraceKind.Break : EventTraceKind.Implemented)), arc.Trace);
        Assert.Equal(47, hero.EventProgramState.CodeIndex);
        Assert.Equal(GameState.PlayerControlBits.ControlLocked, state.PlayerControlFlags);
        Assert.Equal((0u, 0u), (state.TickPad.ButtonsHold, state.TickPad.ButtonsJustPressed));
        Assert.Equal((0x18u, 0x18u, 3, 0u, 0u), (hero.CurrentDirection, hero.TargetDirection, hero.AnimationDirection,
            hero.CurrentAnimationId, hero.TargetAnimationId));
        Assert.Equal((portalFloor, portalFloor), (hero.CombinedVramFlagsAND, hero.CombinedVramFlagsOR));
        AssertSupport();
        Assert.Equal((1, z * one), (hero.IsOnGround, hero.FloorHeight));
        Assert.True(controller.IsGrounded);
        Assert.Equal(Vector3.UnitZ, controller.GroundNormal);
        Assert.Null(controller.GroundCollider);
        Assert.False(controller.LastContact.H1Curtailed);
        Assert.False(controller.LastContact.H2Curtailed);
        Assert.Equal(bootRecords.Concat(sceneRecords), LiveActors().Select(actor => actor.EntityRefId));
        Assert.Equal(bootVolumes, LiveActors().Take(bootRecords.Length).Select(Bounds));
        Assert.Equal(LiveActors(), host.Collidables.Where(actor => actor != hero));
        Assert.All(LiveActors(), actor =>
        {
            Assert.Equal(EntityStatus.Normal, actor.Status);
            Assert.Equal(0, actor.ProgramIndexes[A]);
        });
        Assert.Equal(new[] { (0, 129), (1, 130), (2, 131) }, LiveActors().Where(actor => actor.ProgramIndexes[C] != 0)
            .Select(actor => (actor.EntityRefId, actor.ProgramIndexes[C])));
        Assert.Equal(254, Assert.IsType<EntityScriptProxy>(arc.EntityByRecord(6)).SpriteProgramIndexes[A]);
        Assert.Equal((10, 0), (arc.Runner.SpriteEventRunCount, arc.Runner.SaveBookEventRunCount));
        Assert.Equal(gameFlags, state.GameFlags);
        Assert.Equal(localFlags, state.TemporaryFlags);
        Assert.Equal(inventory, state.NumberOfItems);
        Assert.Equal(table, state.MapIdToInternalMapIndexTable);
        Assert.Equal(portals, host.Portals.Select(portal => portal.Flags));
        Assert.Equal(0, cellWrites);
        Assert.Equal(audio, AudioState());
        Assert.Null(host.SoundPlayer);
        Assert.Empty(effects.ActiveSlots);
        AssertNoTransitionOrDialogue();
        Assert.Empty(arc.SkippedOrExceeded);

        if (stop != ArrivalStop.Lock)
            ContinueToFirstMessage(arc, document);
        if (stop is not (ArrivalStop.Lock or ArrivalStop.FirstMessage))
        {
            var secondPage = CloseFirstMessageAndStopAtSecond(arc, document);
            if (stop != ArrivalStop.SecondMessage)
                CloseSecondMessageAndStopAtC0Wait(arc, document, secondPage);
            if (stop >= ArrivalStop.BSecondFlag)
                ContinueC0WalkAndStopAtBSecondFlag(arc, document);
            if (stop >= ArrivalStop.ThirdMessage)
                ContinueC0SouthToThirdMessage(arc, document);
            if (stop >= ArrivalStop.C0SecondRelay)
                CloseThirdMessageAndStopAtC0SecondRelay(arc, document);
            if (stop >= ArrivalStop.ControlReturned)
                ConfirmControlReturnedAndReadChestCorridor(arc, document);
            if (stop >= ArrivalStop.ChestApproach)
                WalkChestCorridorToFirstApproach(arc);
            if (stop == ArrivalStop.ChestLatchReleased)
                TakeChest7AndStopAtLatchRelease(arc, document, expectNative: native);
        }

        void AssertSupport()
        {
            Assert.Equal((x * one, y * one, z * one, 5, 18, 1),
                (hero.PosX, hero.PosY, hero.PosZ, hero.TileX, hero.TileY, hero.TileZ));
            var box = Bounds(hero);
            for (int px = (int)box.X0; px < box.X1; px++)
                for (int py = (int)box.Y0; py < box.Y1; py++)
                {
                    var point = new Vector3(px, py, z + controller.Settings.StepHeight);
                    Assert.True(field.TrySampleGround(point, float.MaxValue, mask, out var sample) && sample.IsWalkable);
                    Assert.Equal(((float)z, Vector3.UnitZ, 1, 0, 0x80),
                        (sample.GroundHeight, sample.Normal, field.SampleRawCellHeight(point),
                            field.SampleRawWalkability(point), field.SampleGroundProperty(point)));
                }
            Assert.All(host.Collidables.Where(actor => actor != hero), actor =>
            {
                var other = Bounds(actor);
                Assert.False(other.X0 < box.X1 && other.X1 > box.X0 && other.Y0 < box.Y1 && other.Y1 > box.Y0
                    && other.Z0 < box.Z1 && other.Z1 > box.Z0, $"Actor {actor.EntityRefId} intersects the arrival footprint.");
            });
            Assert.False(probe.TryFindObstacle(arc.HeroEntity, new Vector3(x, y, z), out _));
            Assert.Null(hero.XCollisionEntity);
            Assert.Null(hero.PlatformEntity);
        }

        void AssertNoTransitionOrDialogue()
        {
            Assert.False(warp.HasPendingArrival);
            Assert.False(warp.IsTransitionInProgress);
            Assert.False(state.IsWarpDisabled);
            Assert.Null(warp.PendingWorldPathForTests);
            Assert.False(ScreenFadeDirector.Instance.IsSettled);
            Assert.False(dialogue.IsOpen);
            Assert.Equal(opens, dialogue.OpenSerial);
            Assert.Null(state.InteractLatchEntity);
        }

        (int, bool, bool, bool) AudioState() =>
            (BgmPlayer.Instance.CurrentMapSoundIndex, BgmPlayer.Instance.IsCurrentVoiceAlive,
                BgmPlayer.Instance.ResetSoundFlag, arc.Proxy.BgmFadeDirector.IsArmed);

        IEnumerable<EntityScriptProxy> LiveActors() => arc.Entities.Where(actor => !actor.IsPlayer);

        void Observe(string sample)
        {
            output.WriteLine($"{sample} {arc.Frame}: direction {hero.CurrentDirection:X}/{hero.TargetDirection:X}/{hero.AnimationDirection}; "
                + $"animation {hero.CurrentAnimationId:X}/{hero.TargetAnimationId:X}; control {state.PlayerControlFlags:X}; "
                + $"floor {hero.IsOnGround}/{controller.IsGrounded}/{hero.FloorHeight / (double)one}, fade settled {ScreenFadeDirector.Instance.IsSettled}; "
                + $"B PC {hero.EventProgramState.CodeIndex}; audio {AudioState()}, sound host={host.SoundPlayer != null}; "
                + $"sprite calls {arc.Runner.SpriteEventRunCount}, save book calls {arc.Runner.SaveBookEventRunCount}.");
            foreach (var actor in LiveActors())
                output.WriteLine($"Actor {actor.EntityRefId}: {actor.Status}, box {Bounds(actor)}, collidable={host.Collidables.Contains(actor)}, "
                    + $"programs {string.Join(",", actor.ProgramIndexes)}/{string.Join(",", actor.SpriteProgramIndexes)}.");
            foreach (var effect in effects.ActiveSlots)
                output.WriteLine($"Effect {effect.RecordIndex}#{effect.Generation} at ({effect.X / (double)one},{effect.Y / (double)one},"
                    + $"{effect.Z / (double)one}), animation {effect.CurrentAnimation}.");
        }
    }

    private void ContinueToFirstMessage(ArcRun arc, EventProgramDocument document)
    {
        const int one = 1 << 16, B = ScriptHelper.ProgramBMap, C = ScriptHelper.ProgramCTick;
        const int east = 0x18, north = 0x10, xWall = 144, yWall = 192, z = 16;
        const uint mask = 0x10041, locked = GameState.PlayerControlBits.ControlLocked;
        Assert.Equal(new[]
        {
            0x1A, 1, 0x37, 10, 0x24, 0x09, north, 0x37, 10, 0x24, 0x2E, 3, 0x2E, 4, 0x2E, 5,
            0x09, 8, 0x1A, 0, 0x37, 60, 0x05, 0, 0x80, 0x36, 3, 0x80,
        }, document.Codes[47..75]);
        Assert.Equal(new[] { 0x31, 0x47, 0, 22, 0 }, document.Codes[172..177]);
        Assert.Equal(new[] { 0x36, 1, 0x80 }, document.Codes[194..197]);
        Assert.Equal(new[] { 0x36, 0x0B, 0x80 }, document.Codes[248..251]);
        Assert.Equal(new[] { 0x36, 0, 0x80, 0, 0x09, east, 0x0D, 0x80, 1, 0x39 }, document.Codes[264..274]);

        var state = ArcRun.State;
        var hero = arc.Hero;
        var dialogue = DialogueDirector.Instance;
        int opens = dialogue.OpenSerial;
        var host = (IScriptHost)arc.Proxy;
        var field = Assert.IsType<CellsCollisionField>(arc.RealWorld?.CollisionField);
        var controller = Assert.IsType<CharacterControllerComponent>(hero.Controller);
        var effects = Assert.IsType<EffectStage>(arc.Proxy.EffectStage).Reservoir;
        var cells = Assert.IsType<CellStore>(arc.Proxy.CellMutator);
        int cellWrites = 0;
        cells.CellsMutated += indices => cellWrites += indices.Count();
        var audio = AudioState();
        var gameFlags = state.GameFlags.ToArray();
        var inventory = state.NumberOfItems.ToArray();
        var table = state.MapIdToInternalMapIndexTable.ToArray();
        var portals = host.Portals.Select(portal => portal.Flags).ToArray();
        var actors = arc.Entities.Where(actor => !actor.IsPlayer).ToDictionary(actor => actor.EntityRefId, Bounds);
        Assert.Equal(10, actors.Count);
        var walk = Assert.IsAssignableFrom<IReadOnlyDictionary<int, AnimSetEntry>>(hero.AnimSetsByAnim)[1];
        Assert.Equal((0, 0), (AnimationTables.OffsetYList[east], AnimationTables.OffsetXList[north]));
        var eastSpeed = AnimationTables.OffsetXList[east] * walk.Speed / (double)one;
        var northSpeed = -AnimationTables.OffsetYList[north] * walk.Speed / (double)one;
        var acceleration = walk.Acceleration & 0xF;
        Assert.Equal((2.4375, 1.625, 1), (eastSpeed, northSpeed, acceleration));

        var start = Bounds(hero);
        double stopX = hero.PosX / (double)one + xWall - start.X1;
        double stopY = hero.PosY / (double)one + yWall - start.Y0;
        Assert.Equal((133d, 199d), (stopX, stopY));
        AssertSweep(start with { X1 = xWall });
        AssertRim(xWall, (int)start.Y0);
        AssertRim(xWall, (int)start.Y1 - 1);
        bool northChecked = false;
        var forceReads = new List<(int Sample, int Pc, int ForceAdjusted)>();
        var eastPins = new List<int>();
        var northPins = new List<int>();
        int? fadeSettledAt = null;
        bool signalSent = false;
        int[] beforeRetirement = [0, 1, 6, 7, 8, 9, 2, 3, 4, 5];
        int[] afterRetirement = [0, 1, 6, 7, 8, 9, 2];
        var continuationTraceStart = arc.Trace.Count;
        arc.OnInstruction = step =>
        {
            if (step.Slot != B)
                return;
            if (step.Pc is 51 or 56)
                forceReads.Add((arc.Frame + 1, step.Pc, hero.ForceAdjusted));
            if (step.Pc == 52)
                Assert.True(northChecked, "The north sweep must be checked before B turns.");
            if (step.Pc == 69)
                signalSent = true;
        };

        int eastBudget = Math.Max(document.Codes[50] + 2, (int)Math.Ceiling((stopX - hero.PosX / (double)one) / (eastSpeed / 2)) + 3);
        int end = arc.Frame + eastBudget;
        while (arc.Frame < end && hero.EventProgramState.CodeIndex != 54)
        {
            if (!northChecked && hero.PosX == stopX * one)
            {
                var atEastRim = Bounds(hero);
                AssertSweep(atEastRim with { Y0 = yWall });
                AssertRim((int)atEastRim.X0, yWall - 1);
                AssertRim((int)atEastRim.X1 - 1, yWall - 1);
                northChecked = true;
            }
            Advance();
            Assert.False(dialogue.IsOpen);
            Assert.InRange(hero.PosX / (double)one, 132d, stopX);
            Assert.InRange(hero.PosY / (double)one, 296d - northSpeed, 296d);
        }
        Assert.Equal((13, 54), (arc.Frame, hero.EventProgramState.CodeIndex));
        Assert.Equal(Enumerable.Range(3, 11), eastPins);
        Assert.Equal((13, 51, 1), Assert.Single(forceReads));

        int northBudget = (int)Math.Ceiling((296d - stopY) / northSpeed) + 3;
        end = arc.Frame + northBudget;
        while (arc.Frame < end && hero.EventProgramState.CodeIndex != 67)
        {
            Advance();
            Assert.False(dialogue.IsOpen);
            Assert.Equal(stopX * one, hero.PosX);
            Assert.InRange(hero.PosY / (double)one, stopY, 296d);
        }
        Assert.Equal((75, 67), (arc.Frame, hero.EventProgramState.CodeIndex));
        Assert.Equal(new[] { 74, 75 }, northPins);
        Assert.Equal(Enumerable.Range(24, 51).Select(sample => (sample, 56, 0)).Append((75, 56, 1)),
            forceReads.Skip(1));
        Assert.Equal(stopY * one, hero.PosY);

        // At the second rim B has asked for Idle. Its timed wait can only release C2, not advance the other C actors.
        Assert.Equal((0u, 0u), (hero.CurrentAnimationId, hero.TargetAnimationId));
        AssertSweep(Bounds(hero));
        int signalBudget = document.Codes[68] + 1;
        end = arc.Frame + signalBudget;
        while (arc.Frame < end && hero.EventProgramState.CodeIndex != 72)
        {
            Advance();
            Assert.False(dialogue.IsOpen);
            Assert.Equal((stopX * one, stopY * one), ((double)hero.PosX, hero.PosY));
        }
        Assert.Equal((136, 72), (arc.Frame, hero.EventProgramState.CodeIndex));
        Assert.Equal(1u, state.GetFlag(0x8000));
        Assert.Equal(new[] { (B, 67), (B, 69), (B, 72), (C, 194), (C, 248), (C, 264), (C, 267) },
            arc.Trace.Where(step => step.Frame == 135).Select(step => (step.Slot, step.Pc)));
        Assert.Single(arc.Trace, step => step is { Frame: 135, Slot: C, ProgramStart: 264, Pc: 267, Kind: EventTraceKind.Break });

        // C2 yielded at @267 on the signal tick. Its next call turns and opens the first message.
        Advance();
        Assert.Equal(137, arc.Frame);
        Assert.True(dialogue.IsOpen);
        Assert.Equal(opens + 1, dialogue.OpenSerial);
        Assert.Equal(locked | GameState.PlayerControlBits.MessageBox, state.PlayerControlFlags);
        Assert.Equal((uint)east, Assert.IsType<EntityScriptProxy>(arc.EntityByRecord(2)).TargetDirection);
        Assert.Equal(72, hero.EventProgramState.CodeIndex);
        Assert.Equal((stopX * one, stopY * one), ((double)hero.PosX, hero.PosY));
        Assert.Equal(new[] { (B, 72), (C, 194), (C, 248), (C, 268), (C, 270), (C, 273) },
            arc.Trace.Where(step => step.Frame == 136).Select(step => (step.Slot, step.Pc)));
        Assert.Single(arc.Trace, step => step is
        {
            Slot: C, ProgramStart: 264, Pc: 270, Opcode: 0x0D,
            Kind: EventTraceKind.Implemented
        });
        Assert.All(arc.Trace.Skip(continuationTraceStart), step => Assert.True(step switch
        {
            { Slot: B, ProgramStart: 28, Pc: >= 47 and <= 72 } => true,
            { Slot: C, ProgramStart: 172, Pc: 172 or 194 } => true,
            { Slot: C, ProgramStart: 248, Pc: 248 } => true,
            { Slot: C, ProgramStart: 264, Pc: 264 or 267 or 268 or 270 or 273 } => true,
            _ => false,
        }, $"Unexpected instruction {step}."));
        Assert.Empty(arc.SkippedOrExceeded);
        Assert.Equal(0, cellWrites);
        Assert.Equal(16, fadeSettledAt);
        output.WriteLine($"Fade settled at sample {fadeSettledAt}; signal at 136 and message at {arc.Frame}.");

        (int, bool, bool, bool) AudioState() =>
            (BgmPlayer.Instance.CurrentMapSoundIndex, BgmPlayer.Instance.IsCurrentVoiceAlive,
                BgmPlayer.Instance.ResetSoundFlag, arc.Proxy.BgmFadeDirector.IsArmed);

        void Advance()
        {
            Assert.False(dialogue.IsOpen);
            Assert.True(arc.Frame < arc.Spec.FrameLimit);
            var before = Bounds(hero);
            var traceStart = arc.Trace.Count;
            arc.OneFrame();
            var motion = controller.LastContact;
            if (ScreenFadeDirector.Instance.IsSettled)
                fadeSettledAt ??= arc.Frame;
            else
                Assert.Null(fadeSettledAt);
            Assert.Equal((0u, 0u), (state.TickPad.ButtonsHold, state.TickPad.ButtonsJustPressed));
            Assert.Equal((mask, 3f, z * one, 1), (controller.Settings.WalkabilityMask, controller.Settings.StepHeight, hero.FloorHeight, hero.IsOnGround));
            Assert.True(controller.IsGrounded);
            Assert.Equal(Vector3.UnitZ, controller.GroundNormal);
            Assert.Equal(z * one, hero.PosZ);
            Assert.Null(hero.PlatformEntity);
            Assert.Null(hero.XCollisionEntity);
            Assert.Null(motion.H1Obstacle);
            Assert.Null(motion.H2Obstacle);
            if (motion.H1Curtailed)
                Assert.Equal(stopX * one, hero.PosX);
            if (motion.H2Curtailed)
                Assert.Equal(stopY * one, hero.PosY);
            if (hero.ForceAdjusted != 0)
            {
                if (motion is { H1Curtailed: true, ActualH1Amount: 0 })
                    eastPins.Add(arc.Frame);
                else if (motion is { H2Curtailed: true, ActualH2Amount: 0 })
                    northPins.Add(arc.Frame);
                else
                    Assert.Fail($"Unexpected ForceAdjusted at sample {arc.Frame}: {motion}.");
            }
            if (arc.Frame == 2)
                Assert.Equal((1.21875f, 1f, 0), (motion.RequestedH1Amount, motion.ActualH1Amount, hero.ForceAdjusted));
            if (arc.Frame == 73)
                Assert.Equal((-1.625f, -0.3125f, 0), (motion.RequestedH2Amount, motion.ActualH2Amount, hero.ForceAdjusted));
            Assert.Equal(gameFlags, state.GameFlags);
            Assert.Equal(signalSent ? 1u : 0u, state.TemporaryFlags[0]);
            Assert.All(state.TemporaryFlags.Skip(1), word => Assert.Equal(0u, word));
            Assert.Equal(inventory, state.NumberOfItems);
            Assert.Equal(table, state.MapIdToInternalMapIndexTable);
            Assert.Equal(portals, host.Portals.Select(portal => portal.Flags));
            Assert.Null(state.InteractLatchEntity);
            Assert.False(WarpDirector.Instance.HasPendingArrival);
            Assert.False(WarpDirector.Instance.IsTransitionInProgress);
            Assert.Null(WarpDirector.Instance.PendingWorldPathForTests);
            Assert.False(state.IsWarpDisabled);
            Assert.Empty(effects.ActiveSlots);
            Assert.Equal(audio, AudioState());
            var after = Bounds(hero);
            var live = arc.Entities.Where(actor => !actor.IsPlayer).ToArray();
            Assert.Equal(hero.EventProgramState.CodeIndex >= 67 ? afterRetirement : beforeRetirement, live.Select(actor => actor.EntityRefId));
            foreach (var actor in live)
                Assert.Equal(actors[actor.EntityRefId], Bounds(actor));
            if (arc.Frame is 2 or 3 or 13 or 14 or 24 or >= 73 and <= 76 or 136 or 137)
            {
                output.WriteLine($"{arc.Frame}: ({hero.PosX / (double)one},{hero.PosY / (double)one},{after.Z0}), "
                    + $"H1 {motion.RequestedH1Amount}/{motion.ActualH1Amount}, H2 {motion.RequestedH2Amount}/{motion.ActualH2Amount}, "
                    + $"force {hero.ForceAdjusted}, direction {hero.CurrentDirection:X}/{hero.TargetDirection:X}, "
                    + $"animation {hero.CurrentAnimationId}/{hero.TargetAnimationId}, control {state.PlayerControlFlags:X}, B PC {hero.EventProgramState.CodeIndex}; "
                    + string.Join(" ", arc.Trace.Skip(traceStart).Select(step => $"{step.Slot}:{step.Opcode:X2}@{step.Pc}")));
            }
            if (!dialogue.IsOpen)
                Assert.Equal(locked, state.PlayerControlFlags);
            Assert.True(after.X0 >= before.X0 && after.Y0 <= before.Y0, $"Unexpected slide at sample {arc.Frame}.");
        }

        void AssertSweep((double X0, double Y0, double Z0, double X1, double Y1, double Z1) sweep)
        {
            for (int px = (int)sweep.X0; px < sweep.X1; px++)
                for (int py = (int)sweep.Y0; py < sweep.Y1; py++)
                {
                    var point = new Vector3(px, py, z + controller.Settings.StepHeight);
                    Assert.True(field.TrySampleGround(point, float.MaxValue, mask, out var sample) && sample.IsWalkable,
                        $"Unexpected wall in the sweep at ({px},{py}).");
                    Assert.Equal(((float)z, Vector3.UnitZ), (sample.GroundHeight, sample.Normal));
                }
            foreach (var actor in host.Collidables.Where(actor => actor != hero))
            {
                var box = Bounds(actor);
                Assert.False(box.X0 < sweep.X1 && box.X1 > sweep.X0 && box.Y0 < sweep.Y1 && box.Y1 > sweep.Y0
                    && box.Z0 < sweep.Z1 && box.Z1 > sweep.Z0, $"Actor {actor.EntityRefId} intersects the scripted sweep.");
            }
        }

        void AssertRim(int x, int y)
        {
            var point = new Vector3(x, y, z + controller.Settings.StepHeight);
            Assert.True(field.TrySampleGround(point, float.MaxValue, mask, out var sample));
            Assert.True(!sample.IsWalkable || sample.GroundHeight > point.Z, $"No expected obstacle at ({x},{y}).");
        }
    }

    private DialogueLine CloseFirstMessageAndStopAtSecond(ArcRun arc, EventProgramDocument document)
    {
        const int one = 1 << 16, B = ScriptHelper.ProgramBMap, C = ScriptHelper.ProgramCTick;
        const int slideTicks = 18, neutralStepTicks = 4;
        const float tick50Hz = 0.02f;
        const uint locked = GameState.PlayerControlBits.ControlLocked, message = locked | GameState.PlayerControlBits.MessageBox;
        Assert.Equal(new[] { 0x39, 0x37, 30, 0x09, 0x10, 0x0D, 0x81, 1, 0x39 }, document.Codes[273..282]);
        var dialogue = DialogueDirector.Instance;
        var box = dialogue.Box;
        var asset = Assert.IsType<DialogueAsset>(arc.Runner.MapDialogueAsset);
        var firstPage = ReadSinglePage("M253_S000");
        var secondPage = ReadSinglePage("M253_S001");
        var tokens = DialogueDirector.Tokenize(firstPage);
        int glyphs = tokens.Count(token => token.Kind == DialogueTokenKind.Character);
        Assert.Equal((18, 17), (tokens.Count, glyphs));
        Assert.Single(tokens, token => token.Kind == DialogueTokenKind.Voice);
        Assert.All(tokens, token => Assert.True(token is { Kind: DialogueTokenKind.Character } or { Kind: DialogueTokenKind.Voice, Value: 0 }));
        int typingBudget = slideTicks + (tokens.Count + 1) * neutralStepTicks;
        int nextWaitBudget = document.Codes[275] + 1;
        Assert.True(arc.Frame + typingBudget + 2 + slideTicks + nextWaitBudget <= arc.Spec.FrameLimit);
        Assert.Equal(137, arc.Frame);
        AssertPage(firstPage, "slide-in");
        Assert.Equal((3, 3), (box.TextFlags, box.CloseMode));

        var state = ArcRun.State;
        var hero = arc.Hero;
        var host = (IScriptHost)arc.Proxy;
        var controller = Assert.IsType<CharacterControllerComponent>(hero.Controller);
        var field = Assert.IsType<CellsCollisionField>(arc.RealWorld?.CollisionField);
        var effects = Assert.IsType<EffectStage>(arc.Proxy.EffectStage).Reservoir;
        var cells = Assert.IsType<CellStore>(arc.Proxy.CellMutator);
        int cellWrites = 0;
        cells.CellsMutated += indices => cellWrites += indices.Count();
        int openSerial = dialogue.OpenSerial, baselineGlyphs = box.GlyphCount;
        var globals = state.GameFlags.ToArray();
        var locals = state.TemporaryFlags.ToArray();
        var inventory = state.NumberOfItems.ToArray();
        var table = state.MapIdToInternalMapIndexTable.ToArray();
        var portals = host.Portals.Select(portal => portal.Flags).ToArray();
        var audio = AudioState();
        var bodies = host.Collidables.Where(actor => actor != hero).ToDictionary(actor => actor.EntityRefId, Bounds);
        var footprint = Bounds(hero);
        Assert.Equal((123d, 192d, 16d, 144d, 207d, 48d), footprint);
        for (int x = (int)footprint.X0; x < footprint.X1; x++)
            for (int y = (int)footprint.Y0; y < footprint.Y1; y++)
            {
                var point = new Vector3(x, y, 16f + controller.Settings.StepHeight);
                Assert.True(field.TrySampleGround(point, float.MaxValue, controller.Settings.WalkabilityMask, out var sample) && sample.IsWalkable);
                Assert.Equal((16f, Vector3.UnitZ), (sample.GroundHeight, sample.Normal));
            }

        int firstGlyph = 0;
        int end = arc.Frame + typingBudget;
        while (arc.Frame < end && !box.IsTypingDone)
        {
            int previous = box.GlyphCount;
            Advance(message, 273);
            Assert.True(dialogue.IsOpen);
            Assert.Equal(openSerial, dialogue.OpenSerial);
            Assert.Equal(0, dialogue.PageIndexForTests);
            Assert.InRange(box.GlyphCount - previous, 0, 1);
            if (box.GlyphCount > previous)
            {
                if (firstGlyph == 0)
                    firstGlyph = arc.Frame;
                Assert.Equal(firstGlyph + (box.GlyphCount - baselineGlyphs - 1) * neutralStepTicks, arc.Frame);
            }
        }
        Assert.True(box.IsTypingDone && box.IsWaitingForPress, $"First page still typing at sample {arc.Frame}.");
        Assert.Equal(glyphs, box.GlyphCount - baselineGlyphs);
        int typed = arc.Frame;

        Advance(message, 273, press: PadState.Square);
        Assert.Equal("typed", box.Phase);
        int edge = arc.Frame;
        Advance(message, 273, release: PadState.Square);
        Assert.Equal("slide-out", box.Phase);
        int slide = arc.Frame;
        for (int step = 1; step <= slideTicks; step++)
        {
            bool closingNow = step == slideTicks;
            if (closingNow)
                Advance(locked, 273, extraC2Pc: [274]);
            else
                Advance(message, 273);
            Assert.Equal(closingNow ? "closed" : "slide-out", box.Phase);
            Assert.Equal(openSerial, dialogue.OpenSerial);
        }
        int closed = arc.Frame;
        Assert.False(dialogue.IsOpen);
        Assert.Equal((0, 0), (hero.ForceX, hero.ForceY));

        // C2 is yielding at @274; after 30 neutral ticks its turn and next open are in the same pass.
        for (int step = 1; step < nextWaitBudget; step++)
        {
            Advance(locked, 274);
            Assert.False(dialogue.IsOpen);
            Assert.Equal(openSerial, dialogue.OpenSerial);
        }
        Advance(message, 274, extraC2Pc: [276, 278, 281]);
        Assert.Equal(openSerial + 1, dialogue.OpenSerial);
        AssertPage(secondPage, "slide-in");
        Assert.Equal(glyphs, box.GlyphCount - baselineGlyphs);
        var speaker = Assert.IsType<EntityScriptProxy>(arc.EntityByRecord(2));
        Assert.Equal((0x10u, 0x10u, 0u, 0u), (speaker.CurrentDirection, speaker.TargetDirection, speaker.CurrentAnimationId, speaker.TargetAnimationId));
        Assert.Equal((156, 224, 225, 226, 244, 275), (firstGlyph, typed, edge, slide, closed, arc.Frame));
        Assert.Equal(new[]
        {
            new ArcInstruction(136, C, 264, 270, 0x0D, EventTraceKind.Implemented),
            new ArcInstruction(274, C, 264, 278, 0x0D, EventTraceKind.Implemented),
        }, arc.Trace.Where(step => step.Opcode == 0x0D));
        Assert.Empty(arc.SkippedOrExceeded);
        output.WriteLine($"First glyph {firstGlyph}; typed {typed}; Square {edge}; slide-out {slide}; close and C2 resume {closed}; second open {arc.Frame}.");
        return secondPage;

        DialogueLine ReadSinglePage(string node)
        {
            var lineId = $"line:{node}_p0";
            Assert.Equal(lineId, Assert.Single(asset.LineTexts.Keys, key => key.StartsWith($"line:{node}_p", StringComparison.Ordinal)));
            Assert.True(asset.TryGetLineText(lineId, out var rawPage));
            return YarnLineTextParser.Parse(rawPage);
        }

        void AssertPage(DialogueLine page, string phase)
        {
            Assert.True(dialogue.IsOpen);
            Assert.Equal((1, 0, phase), (dialogue.PageCountForTests, dialogue.PageIndexForTests, box.Phase));
            Assert.Equal(DialogueCapturePresenter.ToFont3Text(page), dialogue.CurrentLineForTests?.Text);
            Assert.Empty(dialogue.ChoicesForTests);
        }

        (int, bool, bool, bool) AudioState() =>
            (BgmPlayer.Instance.CurrentMapSoundIndex, BgmPlayer.Instance.IsCurrentVoiceAlive,
                BgmPlayer.Instance.ResetSoundFlag, arc.Proxy.BgmFadeDirector.IsArmed);

        void Advance(uint control, int c2Pc, uint press = 0, uint release = 0, int[]? extraC2Pc = null)
        {
            Assert.True(arc.Frame < arc.Spec.FrameLimit);
            int pass = dialogue.PassCountForTests, traceStart = arc.Trace.Count;
            if (press == 0)
                arc.OneFrame(tick50Hz);
            else
                arc.Press(press, tick50Hz);
            Assert.Equal(pass + 1, dialogue.PassCountForTests);
            Assert.Equal((press, press, release), (state.TickPad.ButtonsHold, state.TickPad.ButtonsJustPressed, state.TickPad.ButtonsReleased));
            Assert.Equal(control, state.PlayerControlFlags);
            Assert.Null(state.InteractLatchEntity);
            Assert.Equal((133 * one, 199 * one, 16 * one, 8u, 8u, 0u, 0u, 0, 0),
                (hero.PosX, hero.PosY, hero.PosZ, hero.CurrentDirection, hero.TargetDirection,
                    hero.CurrentAnimationId, hero.TargetAnimationId, hero.ForceX, hero.ForceY));
            Assert.Equal((0x10041u, 16 * one, 1), (controller.Settings.WalkabilityMask, hero.FloorHeight, hero.IsOnGround));
            Assert.True(controller.IsGrounded);
            Assert.Equal(Vector3.UnitZ, controller.GroundNormal);
            Assert.Null(hero.XCollisionEntity);
            Assert.Null(hero.PlatformEntity);
            Assert.False(controller.LastContact.H1Curtailed);
            Assert.False(controller.LastContact.H2Curtailed);
            Assert.Equal((0f, 0f), (controller.LastContact.RequestedH1Amount, controller.LastContact.RequestedH2Amount));
            Assert.Equal(bodies.Keys, arc.Entities.Where(actor => !actor.IsPlayer).Select(actor => actor.EntityRefId));
            Assert.Equal(bodies.Keys, host.Collidables.Where(actor => actor != hero).Select(actor => actor.EntityRefId));
            foreach (var actor in host.Collidables.Where(actor => actor != hero))
                Assert.Equal(bodies[actor.EntityRefId], Bounds(actor));
            Assert.Equal(globals, state.GameFlags);
            Assert.Equal(locals, state.TemporaryFlags);
            Assert.Equal(inventory, state.NumberOfItems);
            Assert.Equal(table, state.MapIdToInternalMapIndexTable);
            Assert.Equal(portals, host.Portals.Select(portal => portal.Flags));
            Assert.Equal(0, cellWrites);
            Assert.Empty(effects.ActiveSlots);
            Assert.Equal(audio, AudioState());
            Assert.False(state.IsWarpDisabled);
            Assert.False(WarpDirector.Instance.HasPendingArrival);
            Assert.False(WarpDirector.Instance.IsTransitionInProgress);
            Assert.Null(WarpDirector.Instance.PendingWorldPathForTests);
            Assert.True(ScreenFadeDirector.Instance.IsSettled);
            Assert.Equal(72, hero.EventProgramState.CodeIndex);
            var expected = new[] { (B, 28, 72), (C, 172, 194), (C, 248, 248), (C, 264, c2Pc) }
                .Concat((extraC2Pc ?? []).Select(pc => (C, 264, pc)));
            Assert.Equal(expected, arc.Trace.Skip(traceStart).Select(step => (step.Slot, step.ProgramStart, step.Pc)));
        }
    }

    private static (double X0, double Y0, double Z0, double X1, double Y1, double Z1) Bounds(EntityScriptProxy entity)
    {
        const double one = 65536d;
        int x = entity.PosX + entity.ModX, y = entity.PosY + entity.ModY, z = entity.PosZ + entity.ModZ;
        return (x / one, y / one, z / one, (x + entity.Width + 1) / one, (y + entity.Height + 1) / one, (z + entity.Depth + 1) / one);
    }
}
