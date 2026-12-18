#nullable enable
using System;
using System.Collections.Generic;
using System.Linq;
using System.Security.Cryptography;
using System.Text;
using System.Text.Json;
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
using CasaEngine.Framework.Dialogue.Yarn;
using CasaEngine.Framework.Scene.Entities.Components;
using Microsoft.Xna.Framework;
using Xunit;
using Xunit.Abstractions;
using Control = Alundra.Session.GameState.PlayerControlBits;

namespace Alundra.Tests.Arcs;

[Collection(MusicPlayerSingletonCollection.Name)]
public sealed class Inoa302NorthArrivalQualificationTests(ITestOutputHelper output)
{
    private const int F = ScriptHelper.ProgramFInteract, ChestProgram = 136, ChestPc = 688;

    [Fact]
    public void Map302ReconstructedNorthArrivalWalksOnlyColumn5ToTheTurnBand() =>
        RunReconstructedArrival(continueToContact: false);

    [Fact]
    public void Map302ReconstructedNorthArrivalStopsAtFirstContactWithChest9() =>
        RunReconstructedArrival(continueToContact: true);

    [Fact]
    public void Map302ReconstructedNorthArrivalUsesChest9OnceAndReleasesLatchOnRetreat() =>
        RunReconstructedArrival(continueToContact: true, openChest: true, expectNative: false);

    [Fact]
    public void Map302NorthChest9NativeMatchesLegacyThroughTheRetreat()
    {
        var native = RunReconstructedArrival(continueToContact: true, openChest: true, collect: true);
        var legacy = RunReconstructedArrival(continueToContact: true, openChest: true, expectNative: false, collect: true);

        // The replay checks every F instruction before the only legacy pair is masked.
        Assert.Equal(2022, native.Trace.Length);
        Assert.Equal(legacy.Trace.Where(entry => entry.Step.Slot != F), native.Trace);
        Assert.Equal(312, native.Frames.Count);
        Assert.Equal(native.Frames.Count, legacy.Frames.Count);
        for (int sample = 0; sample < native.Frames.Count; sample++)
        {
            var actual = native.Frames[sample];
            var expected = legacy.Frames[sample];
            if (actual.GetRawText() != expected.GetRawText())
            {
                var fields = expected.EnumerateObject()
                    .Where(field => field.Value.GetRawText() != actual.GetProperty(field.Name).GetRawText())
                    .Select(field => field.Name);
                Assert.Fail($"Native and legacy state diverged at sample {sample}: {string.Join(", ", fields)}.");
            }
        }
    }

    private sealed record DispatchReplay(List<JsonElement> Frames, CapturedInstruction[] Trace);
    private readonly record struct CapturedInstruction(ArcInstruction Step, int Size, string? Operands);

    private DispatchReplay RunReconstructedArrival(bool continueToContact, bool openChest = false, bool expectNative = true,
        bool collect = false)
    {
        const int one = 1 << 16, x = 132, startY = 296, z = 16, minY = 201, maxY = 206, budget = 60;
        const int movementLimit = 240, menuLimit = 600, retreatLimit = 8;
        const int A = ScriptHelper.ProgramALoad, B = ScriptHelper.ProgramBMap, C = ScriptHelper.ProgramCTick;
        const uint north = 0x10, mask = 0x10041, portalFloor = 0x8000;
        var arrival = new ArcArrival(x * one, startY * one, 0, 0x36, north);
        var export = DialogueTestAssets.FindExportRoot();
        if (openChest)
        {
            var (document, _) = DialogueTestAssets.LoadExportedMap(export, 302);
            Assert.Equal(ChestPc, document.EventCodesFTable[ChestProgram & 0x7f]);
            Assert.Equal(new[] { 0x0d, 0x02, 0x00, 0xff }, document.Codes[ChestPc..(ChestPc + 4)]);
        }
        using var arc = new ArcRun(new ArcSpec("Inoa302-NorthColumn", "Inoa", "Inoa (inner, destroyed)-302", [],
            0, 0, 0, (continueToContact ? movementLimit : budget) + 2 + (openChest ? menuLimit + retreatLimit : 0),
            RealController: true, Prefabs: true, Arrival: arrival),
            beforeInitialize: world =>
                world.Game!.AssetContentManager.RegisterAssetLoader(typeof(TileSetData), new AssetLoader<TileSetData>()),
            exportRoot: export);
        if (!expectNative)
        {
            arc.ConfigureImmediateDialogueDispatch(native: false);
        }
        var hero = arc.Hero;
        var host = (IScriptHost)arc.Proxy;
        var state = ArcRun.State;
        var warp = WarpDirector.Instance;
        var dialogue = DialogueDirector.Instance;
        int opens = dialogue.OpenSerial;
        var audioAtAdoption = AudioState();
        var field = Assert.IsType<CellsCollisionField>(arc.RealWorld?.CollisionField);
        var controller = Assert.IsType<CharacterControllerComponent>(hero.Controller);
        var probe = Assert.IsType<MovementObstacleProbe>(arc.RealWorld?.MovementObstacleProbe);
        var effects = Assert.IsType<EffectStage>(arc.Proxy.EffectStage).Reservoir;
        var cells = Assert.IsType<CellStore>(arc.Proxy.CellMutator);
        var cellWrites = new List<int>();
        cells.CellsMutated += cellWrites.AddRange;
        var persistent = state.GameFlags.ToArray();
        var temporary = state.TemporaryFlags.ToArray();
        var inventory = state.NumberOfItems.ToArray();
        var table = state.MapIdToInternalMapIndexTable.ToArray();
        Assert.All(persistent, flag => Assert.Equal(0u, flag));
        Assert.All(temporary, flag => Assert.Equal(0u, flag));
        Assert.Equal(302, (int)table[302]);
        Assert.Equal(0, PlayerManager.BootsLevelOf(state));
        Assert.False(state.NewGameInventoryInitialized);
        Assert.Equal((5, 18), arc.HeroTileAtLoad);
        Assert.Equal((x, startY, z), Position(hero));
        Assert.Equal((north, ~north, 0u, ~0x36u),
            (hero.TargetDirection, hero.CurrentDirection, hero.TargetAnimationId, hero.CurrentAnimationId));
        var chest = Assert.IsType<EntityScriptProxy>(arc.EntityByRecord(9));
        Assert.Equal((133, ChestProgram), (chest.ProgramIndexes[A], chest.ProgramIndexes[F]));
        var returnPortal = Assert.Single(host.Portals, portal => portal.X1 <= 5 && portal.X2 >= 5
            && portal.Y1 <= 18 && portal.Y2 >= 18);
        Assert.Equal((0, 301, 0u), (returnPortal.Index, returnPortal.DestMapId, returnPortal.RequiredFacingDirection));
        var portals = host.Portals.Select(portal => portal.Flags).ToArray();
        var traceDetails = new List<(int Size, string? Operands)>();
        var frames = new List<JsonElement>();
        if (collect)
        {
            arc.Runner.TraceSink += step => traceDetails.Add((step.Size,
                step.Parameters is { } bytes ? Convert.ToHexString(bytes) : null));
            arc.OnFrame = CaptureFrame;
            CaptureFrame();
        }
        var bootRecords = Records();
        output.WriteLine($"At adoption: records [{string.Join(", ", bootRecords)}]");
        Assert.Equal(new[] { 0, 1, 2, 7, 9 }, bootRecords);
        AssertRules();

        for (int neutral = 0; neutral < 2; neutral++)
        {
            arc.OneFrame();
            output.WriteLine($"Neutral {arc.Frame}: {Position(hero)}; records [{string.Join(", ", Records())}]; "
                + $"ground {hero.IsOnGround}/{controller.IsGrounded}; animation {hero.CurrentAnimationId}/{hero.TargetAnimationId}; "
                + $"AND/OR 0x{hero.CombinedVramFlagsAND:X}/0x{hero.CombinedVramFlagsOR:X}");
            AssertRules();
            AssertSupport(5);
            Assert.Equal((x, startY, z), Position(hero));
            Assert.Equal((north, north, 0u, 0u, portalFloor, portalFloor),
                (hero.TargetDirection, hero.CurrentDirection, hero.TargetAnimationId, hero.CurrentAnimationId,
                    hero.CombinedVramFlagsAND, hero.CombinedVramFlagsOR));
            Assert.Equal(1, hero.AnimationDirection);
        }
        Assert.Equal(Enumerable.Range(0, 10), Records());
        var chestLoad = Assert.Single(arc.Trace, step => step.Slot == A && step.Pc == 116 && step.Opcode == 0x1A);
        Assert.Equal(0, chestLoad.Frame);
        Assert.Equal((2u, 2u), (chest.TargetAnimationId, chest.CurrentAnimationId));
        Assert.Equal(new[] { (0, 125), (0, 133), (0, 141), (0, 161), (0, 201) },
            arc.Trace.Where(step => step.Slot == B && step.Opcode == 0x2D).Select(step => (step.Frame, step.Pc)));
        Assert.Empty(arc.SkippedOrExceeded);
        Assert.DoesNotContain(arc.Trace, step => step.Slot == ScriptHelper.ProgramFInteract
            || step.Opcode is 0x0D or 0x10 or 0x38 or 0x52 or 0x53 or 0x54 or 0x55 or 0x85 or 0xA2);
        foreach (var group in arc.Trace.GroupBy(step => (step.Slot, step.ProgramStart)))
            output.WriteLine($"{group.Key}: {string.Join("; ", group.Select(step => $"{step.Opcode:X2}@{step.Pc}:{step.Kind}").Distinct())}");

        var box = Bounds(hero);
        Assert.Equal((122d, 289d, 16d, 143d, 304d, 48d), box);
        var sweep = box with { Y0 = box.Y0 - (startY - minY) };
        for (int px = (int)sweep.X0; px < sweep.X1; px++)
            for (int py = (int)sweep.Y0; py < sweep.Y1; py++)
            {
                var point = new Vector3(px, py, z + controller.Settings.StepHeight);
                Assert.True(field.TrySampleGround(point, float.MaxValue, mask, out var sample) && sample.IsWalkable,
                    $"Unwalkable sweep at ({px},{py}).");
                Assert.Equal((16f, Vector3.UnitZ, 1, 0, py >= 288 ? 0x80 : 0),
                    (sample.GroundHeight, sample.Normal, field.SampleRawCellHeight(point),
                        field.SampleRawWalkability(point), field.SampleGroundProperty(point)));
            }
        Assert.Equal(0, hero.Slope_18c);
        AssertSweepClear();
        var actors = arc.Entities.Where(actor => !actor.IsPlayer).ToDictionary(actor => actor, ActorState);
        var collidables = host.Collidables.Where(actor => actor != hero).ToHashSet();
        foreach (var actor in actors.Keys.OrderBy(actor => actor.EntityRefId))
            output.WriteLine($"Actor {actor.EntityRefId}: {actor.Status}, bounds {Bounds(actor)}, collidable={collidables.Contains(actor)}");

        var walk = Assert.IsAssignableFrom<IReadOnlyDictionary<int, AnimSetEntry>>(hero.AnimSetsByAnim)[1];
        uint padDirection = AnimationTables.DirectionByButtons[(int)(PadState.Up >> 12)];
        Assert.Equal(north, padDirection);
        Assert.Equal(0, AnimationTables.OffsetXList[(int)north]);
        int force = -AnimationTables.OffsetYList[(int)north] * walk.Speed;
        double initial = (force >> (walk.Acceleration & 0xF)) / (double)one, speed = force / (double)one;
        Assert.Equal((0.8125, 1.625), (initial, speed));
        Assert.Equal((0, 0), (hero.ForceX, hero.ForceY));

        (int Slot, int Root, int Pc, int Opcode)[] walkTick =
        [
            (B, 120, 127, 0xFF), (B, 128, 135, 0xFF), (B, 136, 143, 0xFF), (B, 144, 145, 0xFF),
            (B, 148, 149, 0xFF), (B, 152, 153, 0xFF), (B, 156, 163, 0xFF),
            (B, 164, 165, 0x3B), (B, 164, 172, 0x04), (B, 164, 164, 0x00), (B, 196, 203, 0xFF),
            (C, 524, 528, 0x36), (C, 436, 440, 0x36), (C, 560, 564, 0x36), (C, 472, 476, 0x36), (C, 596, 600, 0x36),
        ];
        int ticks = 0;
        arc.HoldDirections(PadState.Up);
        while (ticks < budget && hero.PosY > maxY * one)
        {
            var before = Position(hero);
            double step = ticks == 0 ? initial : speed;
            Assert.True(before.Y - step >= minY);
            int traceStart = arc.Trace.Count;
            arc.OneFrame();
            ticks++;
            AssertRules();
            AssertSupport(5);
            Assert.Equal((x, before.Y - step, z), Position(hero));
            Assert.Equal((PadState.Up, ticks == 1 ? PadState.Up : 0u), (state.TickPad.ButtonsHold, state.TickPad.ButtonsJustPressed));
            Assert.Equal((north, north, 1u, 1u), (hero.CurrentDirection, hero.TargetDirection, hero.CurrentAnimationId, hero.TargetAnimationId));
            Assert.Equal((ticks == 1 ? portalFloor : 0u, ticks < 11 ? portalFloor : 0u),
                (hero.CombinedVramFlagsAND, hero.CombinedVramFlagsOR));
            Assert.Equal((0f, 0f, -step, -step),
                (controller.LastContact.RequestedH1Amount, controller.LastContact.ActualH1Amount,
                    controller.LastContact.RequestedH2Amount, controller.LastContact.ActualH2Amount));
            Assert.Equal(0, hero.ForceAdjusted);
            AssertActorsAndTrace(traceStart);
        }
        arc.ReleaseDirections();
        output.WriteLine($"Up {ticks}: {Position(hero)}; AND/OR 0x{hero.CombinedVramFlagsAND:X}/0x{hero.CombinedVramFlagsOR:X}");
        Assert.Equal((56, 205.8125), (ticks, Position(hero).Y));
        Assert.InRange(hero.PosY, minY * one, maxY * one);
        Assert.Empty(arc.SkippedOrExceeded);

        if (continueToContact)
            ContinueToChest();

        if (collect)
        {
            Assert.Equal(arc.Trace.Count, traceDetails.Count);
        }
        return new DispatchReplay(frames, arc.Trace.Zip(traceDetails,
            (step, details) => new CapturedInstruction(step, details.Size, details.Operands)).ToArray());

        int[] Records() => arc.Entities.Where(actor => !actor.IsPlayer).Select(actor => actor.EntityRefId).Order().ToArray();

        void AssertSupport(int tileX)
        {
            Assert.Equal((tileX, 1, z * one, 0), (hero.TileX, hero.IsOnGround, hero.FloorHeight, hero.Slope_18c));
            Assert.True(controller.IsGrounded);
            Assert.Null(hero.PlatformEntity);
            Assert.Null(controller.GroundCollider);
            Assert.Equal(Vector3.UnitZ, controller.GroundNormal);
        }

        void AssertRules(bool chestContact = false)
        {
            Assert.Equal(0u, state.PlayerControlFlags);
            Assert.False(dialogue.IsOpen);
            Assert.Equal(opens, dialogue.OpenSerial);
            Assert.Null(state.InteractLatchEntity);
            Assert.Same(chestContact ? chest : null, hero.XCollisionEntity);
            Assert.False(controller.LastContact.H1Curtailed);
            Assert.Equal(chestContact, controller.LastContact.H2Curtailed);
            Assert.Null(controller.LastContact.H1Obstacle);
            Assert.Same(chestContact ? chest.OwnerEntity : null, controller.LastContact.H2Obstacle);
            Assert.False(probe.TryFindObstacle(arc.HeroEntity,
                new Vector3(hero.PosX / (float)one, hero.PosY / (float)one, hero.PosZ / (float)one), out _));
            AssertWorldState();
        }

        void AssertWorldState()
        {
            Assert.False(state.IsWarpDisabled);
            Assert.False(warp.HasPendingArrival);
            Assert.False(warp.IsTransitionInProgress);
            Assert.Null(host.ActiveCollisionEntity);
            Assert.Equal((mask, 3f), (controller.Settings.WalkabilityMask, controller.Settings.StepHeight));
            Assert.Empty(cellWrites);
            Assert.Empty(effects.ActiveSlots);
            Assert.Equal(persistent, state.GameFlags);
            Assert.Equal(temporary, state.TemporaryFlags);
            Assert.Equal(inventory, state.NumberOfItems);
            Assert.Equal(table, state.MapIdToInternalMapIndexTable);
            Assert.Equal(portals, host.Portals.Select(portal => portal.Flags));
            if (openChest)
            {
                Assert.Null(host.SoundPlayer);
                Assert.Equal(audioAtAdoption, AudioState());
                Assert.DoesNotContain(arc.Entities, actor => actor.MapEventProgramId == F &&
                    (actor != chest || arc.Frame < 123));
            }
        }

        void AssertActorsAndTrace(int traceStart)
        {
            AssertActors();
            Assert.Equal(walkTick, arc.Trace.Skip(traceStart).Select(record => (record.Slot, record.ProgramStart, record.Pc, record.Opcode)));
        }

        void AssertActors()
        {
            Assert.Equal(actors.Count, arc.Entities.Count(actor => !actor.IsPlayer));
            Assert.All(arc.Entities.Where(actor => !actor.IsPlayer), actor =>
            {
                Assert.True(actors.TryGetValue(actor, out var beforeState), $"New actor {actor.EntityRefId} at sample {arc.Frame}.");
                Assert.Equal(beforeState, ActorState(actor));
            });
            Assert.True(collidables.SetEquals(host.Collidables.Where(actor => actor != hero)));
            Assert.Empty(arc.SkippedOrExceeded);
        }

        (int, bool, bool, bool) AudioState() =>
            (BgmPlayer.Instance.CurrentMapSoundIndex, BgmPlayer.Instance.IsCurrentVoiceAlive,
                BgmPlayer.Instance.ResetSoundFlag, arc.Proxy.BgmFadeDirector.IsArmed);

        void CaptureFrame()
        {
            Assert.Equal(arc.Frame, frames.Count);
            var motion = controller.LastContact;
            var box = dialogue.Box;
            frames.Add(JsonSerializer.SerializeToElement(new
            {
                arc.Frame, state.TickPad.ButtonsHold, state.TickPad.ButtonsJustPressed, state.PlayerControlFlags,
                state.PlayerStats.Hp, state.GameFlags, state.TemporaryFlags, state.NumberOfItems, state.MapIdToInternalMapIndexTable,
                Latch = state.InteractLatchEntity?.Slot,
                state.InteractLatchFacing, state.InteractLatchDirection,
                state.InteractLatchEntityX, state.InteractLatchEntityY, state.InteractLatchEntityZ,
                state.InteractLatchPlayerX, state.InteractLatchPlayerY, state.InteractLatchPlayerZ,
                ActiveCollision = host.ActiveCollisionEntity?.Slot,
                dialogue.IsOpen, Opens = dialogue.OpenSerial - opens, dialogue.PageCountForTests, dialogue.PageIndexForTests,
                Page = dialogue.CurrentLineForTests is { } line ? TextHash(line.Text) : null,
                Choices = dialogue.ChoicesForTests.Select(TextHash).ToArray(),
                box.Phase, box.Y, box.CloseMode, box.IsWaitingForPress, box.IsTypingDone, box.CursorImage, box.GlyphCount,
                TextProgress = box.IsActive ? new { box.ScrollPixels, box.LineIndex } : null,
                Draw = box.Drawn ? new { box.ClipTop, box.ClipHeight, box.RowOffset, Rows = box.Lines.Select(TextHash).ToArray() } : null,
                Hero = CaptureActor(hero),
                Actors = arc.Entities.Select(CaptureActor).ToArray(),
                Collidables = host.Collidables.Select(actor => actor.Slot).ToArray(),
                controller.Settings.WalkabilityMask, controller.Settings.StepHeight, controller.IsGrounded,
                Normal = new { controller.GroundNormal.X, controller.GroundNormal.Y, controller.GroundNormal.Z },
                motion.RequestedUpAmount, motion.ActualUpAmount, motion.RequestedH1Amount, motion.ActualH1Amount,
                motion.RequestedH2Amount, motion.ActualH2Amount, motion.H1Curtailed, motion.H2Curtailed,
                H1Obstacle = (motion.H1Obstacle?.GameplayProxy as EntityScriptProxy)?.Slot,
                H2Obstacle = (motion.H2Obstacle?.GameplayProxy as EntityScriptProxy)?.Slot,
                CellWrites = cellWrites,
                Portals = host.Portals.Select(portal => portal.Flags).ToArray(),
                state.IsWarpDisabled, warp.HasPendingArrival, warp.IsTransitionInProgress, warp.PendingArrivalEffectId,
                FadeSettled = ScreenFadeDirector.Instance.IsSettled,
                Effects = effects.ActiveSlots.Select(slot => new
                {
                    slot.Index, slot.Generation, slot.RecordIndex, slot.Mode, slot.TargetEffect, slot.TargetAnimation,
                    slot.CurrentAnimation, slot.CurrentImageSetIndex, slot.X, slot.Y, slot.Z, slot.ForceX, slot.ForceY, slot.ForceZ, slot.Destroying
                }).ToArray(),
                BgmPlayer.Instance.CurrentMapSoundIndex, BgmPlayer.Instance.IsCurrentVoiceAlive,
                BgmPlayer.Instance.ResetSoundFlag, arc.Proxy.BgmFadeDirector.IsArmed, HasSoundPlayer = host.SoundPlayer is not null
            }));
        }

        void AssertSweepClear()
        {
            foreach (var actor in host.Collidables.Where(actor => actor != hero))
            {
                var other = Bounds(actor);
                Assert.False(other.X0 < sweep.X1 && other.X1 > sweep.X0 && other.Y0 < sweep.Y1 && other.Y1 > sweep.Y0
                    && other.Z0 < sweep.Z1 && other.Z1 > sweep.Z0, $"Actor {actor.EntityRefId} intersects the north sweep.");
            }
        }

        void ContinueToChest()
        {
            const double turnMinX = 178, turnMaxX = 181, stopY = 130;
            var origin = Position(hero);
            var footprint = Bounds(hero);
            var chestBox = Bounds(chest);
            Assert.Equal((58, (132d, 205.8125, 16d)), (arc.Frame, origin));
            Assert.Equal((122d, 198.8125, 16d, 143d, 213.8125, 48d), footprint);
            Assert.Equal((168d, 113d, 16d, 191d, 128d, 31d), chestBox);
            Assert.Contains(chest, collidables);
            Assert.True((chest.Flags & EntityFlags.InteractRequiresButton) != 0);
            AssertRules();
            AssertSupport(5);

            uint east = AnimationTables.DirectionByButtons[(int)(PadState.Right >> 12)];
            int acceleration = walk.Acceleration & 0xF;
            int eastForce = AnimationTables.OffsetXList[east] * walk.Speed;
            double eastSpeed = eastForce / (double)one, eastInitial = (eastForce >> acceleration) / (double)one;
            double carryY = speed - initial, carryX = eastSpeed - eastInitial;
            Assert.Equal((0x18u, 1, (short)0, 2.4375, 1.21875),
                (east, acceleration, AnimationTables.OffsetYList[east], eastSpeed, eastInitial));
            Assert.Equal((0, -force), (hero.ForceX, hero.ForceY));

            int eastTicks = 1 + (int)Math.Ceiling((turnMinX - origin.X - eastInitial) / eastSpeed);
            double turnX = origin.X + eastInitial + (eastTicks - 1) * eastSpeed;
            double turnY = origin.Y - carryY;
            Assert.True(turnX >= turnMinX && turnX < turnMaxX);
            Assert.Equal((20, 179.53125, 205d), (eastTicks, turnX, turnY));
            Assert.True(ticks + eastTicks <= movementLimit);
            CheckSweep("east", footprint.X0, footprint.Y0 - carryY, footprint.X1 + turnX - origin.X, footprint.Y1);

            int blocks = hero.EntityBlockCount;
            arc.HoldDirections(PadState.Right);
            for (int tick = 1; tick <= eastTicks; tick++)
                Step(PadState.Right, east, tick == 1, tick == 1 ? eastInitial : eastSpeed, tick == 1 ? -carryY : 0);

            Assert.Equal((turnX, turnY, origin.Z), Position(hero));
            AssertRules();
            AssertSupport(7);
            Assert.Equal((eastForce, 0), (hero.ForceX, hero.ForceY));
            var corner = Bounds(hero);
            double laneX = turnX + carryX;
            double flushY = chestBox.Y1 - (corner.Y0 - turnY);
            int northTicks = 2 + (int)Math.Floor((turnY - initial - flushY) / speed);
            double requestY = turnY - initial - (northTicks - 1) * speed;
            Assert.Equal((180.75, 135d, 44, 134.3125), (laneX, flushY, northTicks, requestY));
            Assert.True(laneX >= turnMinX && laneX < turnMaxX);
            Assert.True(requestY >= stopY && ticks + eastTicks + northTicks <= movementLimit);
            CheckSweep("turn H1", corner.X0, corner.Y0, corner.X1 + carryX, corner.Y1);
            CheckSweep("north to flush", corner.X0 + carryX, chestBox.Y1, corner.X1 + carryX, corner.Y1);
            CheckSweep("last north request", corner.X0 + carryX, chestBox.Y1 + requestY - flushY,
                corner.X1 + carryX, chestBox.Y1, chest);
            Assert.False(probe.TryFindObstacle(arc.HeroEntity, new Vector3((float)laneX, (float)flushY, z), out _));
            Assert.True(probe.TryFindObstacle(arc.HeroEntity, new Vector3((float)laneX, (float)requestY, z), out var obstacle));
            Assert.Same(chest.OwnerEntity, obstacle);

            arc.HoldDirections(PadState.Up);
            for (int tick = 1; tick <= northTicks; tick++)
                Step(PadState.Up, north, tick == 1, tick == 1 ? carryX : 0, tick == 1 ? -initial : -speed,
                    contactY: tick == northTicks ? flushY : null);
            arc.ReleaseDirections();
            Assert.Equal((122, (laneX, flushY, origin.Z)), (arc.Frame, Position(hero)));
            Assert.Equal(blocks + 1, hero.EntityBlockCount);
            if (openChest)
                OpenAndCloseChest();

            void Step(uint pad, uint direction, bool first, double dx, double dy, double? contactY = null)
            {
                var before = Position(hero);
                int traceStart = arc.Trace.Count;
                arc.OneFrame();
                var motion = controller.LastContact;
                output.WriteLine($"Sample {arc.Frame}: {Position(hero)}; request ({motion.RequestedH1Amount}, {motion.RequestedH2Amount}); "
                    + $"actual ({motion.ActualH1Amount}, {motion.ActualH2Amount}); contact {hero.XCollisionEntity?.EntityRefId}; "
                    + $"latch {state.InteractLatchEntity?.EntityRefId}; flags {hero.CombinedVramFlagsOR:X}/{hero.CombinedVramFlagsAND:X}");
                AssertRules(contactY.HasValue);
                double actualY = contactY - before.Y ?? dy;
                Assert.Equal((dx, dx, dy, actualY),
                    (motion.RequestedH1Amount, motion.ActualH1Amount, motion.RequestedH2Amount, motion.ActualH2Amount));
                var now = Position(hero);
                Assert.Equal((before.X + dx, before.Y + actualY, origin.Z), now);
                Assert.Equal((now.X - 10, now.Y - 7, now.Z, now.X + 11, now.Y + 8, now.Z + 32), Bounds(hero));
                AssertSupport((int)((before.X + dx) / 24));
                Assert.Equal((pad, first ? pad : 0u), (state.TickPad.ButtonsHold, state.TickPad.ButtonsJustPressed));
                Assert.Equal((direction, direction, 1u, 1u, 0u, 0u, 0),
                    (hero.CurrentDirection, hero.TargetDirection, hero.CurrentAnimationId, hero.TargetAnimationId,
                        hero.CombinedVramFlagsAND, hero.CombinedVramFlagsOR, hero.ForceAdjusted));
                Assert.Equal(blocks + (contactY.HasValue ? 1 : 0), hero.EntityBlockCount);
                AssertActorsAndTrace(traceStart);
            }

            void CheckSweep(string segment, double left, double top, double right, double bottom, EntityScriptProxy? expected = null)
            {
                for (int px = (int)left; px < right; px++)
                    for (int py = (int)top; py < bottom; py++)
                    {
                        var point = new Vector3((float)Math.Max(px, left), (float)Math.Max(py, top), z + controller.Settings.StepHeight);
                        Assert.True(field.TrySampleGround(point, float.MaxValue, mask, out var sample) && sample.IsWalkable
                            && (sample.GroundHeight, sample.Normal, field.SampleRawCellHeight(point), field.SampleRawWalkability(point),
                                field.SampleGroundProperty(point)) == (16f, Vector3.UnitZ, 1, 0, 0),
                            $"{segment}: unqualified terrain at ({point.X}, {point.Y}), sample {arc.Frame}.");
                    }
                var hits = host.Collidables.Where(actor => actor != hero).Where(actor =>
                {
                    var b = Bounds(actor);
                    return b.X0 < right && b.X1 > left && b.Y0 < bottom && b.Y1 > top
                        && b.Z0 < footprint.Z1 && b.Z1 > footprint.Z0;
                }).ToArray();
                Assert.True(expected is null ? hits.Length == 0 : hits.Length == 1 && hits[0] == expected,
                    $"{segment}: unqualified volumes [{string.Join(", ", hits.Select(actor => actor.EntityRefId))}], sample {arc.Frame}.");
            }

            void OpenAndCloseChest()
            {
                const int slideTicks = 18, scrollTicks = 18, neutralStepTicks = 4;
                var contact = Position(hero);
                var asset = Assert.IsType<DialogueAsset>(arc.Runner.SharedDialogueAsset);
                Assert.True(asset.TryGetLineText("line:Shared_S002_p0", out var rawPage));
                var page = YarnLineTextParser.Parse(rawPage);
                string text = DialogueCapturePresenter.ToFont3Text(page);
                var tokens = DialogueDirector.Tokenize(page).ToArray();
                Assert.True(tokens.All(token => token.Kind is DialogueTokenKind.Character or DialogueTokenKind.MarkedGlyph
                    or DialogueTokenKind.NewLine || token is { Kind: DialogueTokenKind.Voice, Value: -1 }),
                    "Unqualified wait, effect or voice in Shared_S002.");
                int glyphs = tokens.Count(token => token.Kind is DialogueTokenKind.Character or DialogueTokenKind.MarkedGlyph);
                int lines = tokens.Count(token => token.Kind == DialogueTokenKind.NewLine);
                Assert.Equal((38, 37, 0), (tokens.Length, glyphs, lines));
                int typingBudget = slideTicks + (tokens.Length + 1) * neutralStepTicks + (lines + 1) * scrollTicks;
                Assert.True(glyphs > 0 && 1 + typingBudget + slideTicks + 2 <= menuLimit);
                var screen = ScreenFadeDirector.Instance;
                Assert.True(screen.IsSettled);
                Assert.Equal((0, false, false, false), AudioState());
                Assert.Equal((180d, 120d, 16d), Position(chest));
                uint towardHero = ScriptHelper.GetDirectionToTarget(hero.PosX - chest.PosX, hero.PosY - chest.PosY);
                Assert.Equal((0u, 0u, 0u), (chest.CurrentDirection, chest.TargetDirection, towardHero));
                Assert.Equal((north, north, 1u), (hero.CurrentDirection, hero.TargetDirection, hero.CurrentAnimationId));
                AssertRules(chestContact: true);

                var box = dialogue.Box;
                int glyphBaseline = box.GlyphCount;
                int take = arc.Frame;
                int beforeTake = arc.Trace.Count;
                ArcInstruction[] expectedF =
                [
                    new(take, F, ChestPc, ChestPc, 0x0d, EventTraceKind.Implemented),
                    new(take, F, ChestPc, ChestPc + 3, 0xff, EventTraceKind.End),
                ];
                var taken = new List<EventTraceRecord>();
                arc.Runner.TraceSink += RecordTake;
                arc.Press(PadState.Square);
                arc.Runner.TraceSink -= RecordTake;
                AssertPad(PadState.Square);
                Assert.Equal(expectNative ? [] : expectedF, arc.Trace.Where(record => record.Slot == F));
                if (expectNative)
                {
                    Assert.Empty(taken);
                    Assert.Equal(walkTick, TraceAfter(beforeTake));
                }
                else
                {
                    Assert.Equal([.. walkTick.Where(step => step.Slot == B), (F, ChestPc, ChestPc, 0x0d),
                        (F, ChestPc, ChestPc + 3, 0xff), .. walkTick.Where(step => step.Slot == C)], TraceAfter(beforeTake));
                    Assert.Equal(new[] { 3, 0 }, taken.Select(record => record.Size));
                    Assert.Equal(new byte[] { 0x02, 0x00 }, taken[0].Parameters);
                }
                Assert.Equal(F, chest.MapEventProgramId);
                Assert.Equal("slide-in", box.Phase);
                int frozenAt = arc.Trace.Count;
                Observe(open: true, latched: true, north, contact);

                int firstGlyph = 0;
                string phase = box.Phase;
                for (int tick = 0; tick < typingBudget && !box.IsTypingDone; tick++)
                {
                    int previousGlyphs = box.GlyphCount;
                    arc.OneFrame();
                    AssertPad(0);
                    Observe(open: true, latched: true, north, contact);
                    Assert.Equal(frozenAt, arc.Trace.Count);
                    Assert.Contains(box.Phase, new[] { "slide-in", "typing", "scroll-wait", "scroll", "typed" });
                    Assert.Equal(box.IsTypingDone, box.IsWaitingForPress);
                    Assert.InRange(box.GlyphCount - previousGlyphs, 0, 1);
                    if (firstGlyph == 0 && box.GlyphCount > glyphBaseline)
                        firstGlyph = arc.Frame;
                    if (box.Phase != phase)
                    {
                        output.WriteLine($"Sample {arc.Frame}: {phase} -> {box.Phase}; glyphs {box.GlyphCount - glyphBaseline}.");
                        phase = box.Phase;
                    }
                }
                Assert.True(box.IsTypingDone && box.IsWaitingForPress,
                    $"Page not ready after {typingBudget} ticks ({box.GlyphCount - glyphBaseline}/{glyphs} glyphs).");
                int typed = arc.Frame;
                Assert.Equal(glyphs, box.GlyphCount - glyphBaseline);
                arc.Press(PadState.Square);
                AssertPad(PadState.Square);
                Observe(open: true, latched: true, north, contact);
                Assert.Equal("typed", box.Phase);
                Assert.Equal(frozenAt, arc.Trace.Count);
                int closeEdge = arc.Frame;
                arc.OneFrame();
                AssertPad(0);
                Observe(open: true, latched: true, north, contact);
                Assert.Equal("slide-out", box.Phase);
                Assert.Equal(frozenAt, arc.Trace.Count);
                int closeStart = arc.Frame;
                for (int slide = 1; slide <= slideTicks; slide++)
                {
                    arc.OneFrame();
                    AssertPad(0);
                    bool stillOpen = slide < slideTicks;
                    Observe(stillOpen, latched: true, north, contact);
                    Assert.Equal(stillOpen ? "slide-out" : "closed", box.Phase);
                    Assert.Equal(stillOpen ? [] : walkTick, TraceAfter(frozenAt));
                }
                int closed = arc.Frame;
                Assert.Equal((142, 290, 291, 292, 310), (firstGlyph, typed, closeEdge, closeStart, closed));
                Assert.Equal((0u, 0, 0), (hero.CurrentAnimationId, hero.ForceX, hero.ForceY));

                uint south = AnimationTables.DirectionByButtons[(int)(PadState.Down >> 12)];
                double retreat = ((walk.Speed * AnimationTables.OffsetYList[south]) >> acceleration) / (double)one;
                Assert.Equal((0u, (short)0, 0.8125), (south, AnimationTables.OffsetXList[south], retreat));
                var b = Bounds(hero);
                Assert.Equal(chestBox.Y1, b.Y0);
                CheckSweep("retreat", b.X0, b.Y0, b.X1, b.Y1 + retreat);
                var destination = (contact.X, Y: contact.Y + retreat, contact.Z);
                Assert.False(probe.TryFindObstacle(arc.HeroEntity, new Vector3((float)destination.X, (float)destination.Y, z), out _));
                int beforeBack = arc.Trace.Count;
                arc.Press(PadState.Down);
                AssertPad(PadState.Down);
                Observe(open: false, latched: false, south, destination);
                var motion = controller.LastContact;
                Assert.Equal((0d, 0d, retreat, retreat, false, false),
                    (motion.RequestedH1Amount, motion.ActualH1Amount, motion.RequestedH2Amount, motion.ActualH2Amount,
                        motion.H1Curtailed, motion.H2Curtailed));
                Assert.Equal(1u, hero.CurrentAnimationId);
                Assert.Equal((311, (180.75, 135.8125, 16d)), (arc.Frame, Position(hero)));
                Assert.Equal(walkTick, TraceAfter(beforeBack));
                Assert.Equal(expectNative ? [] : expectedF, arc.Trace.Where(record => record.Slot == F));
                var totals = arc.Trace.GroupBy(record => record.Slot).OrderBy(group => group.Key)
                    .Select(group => (group.Key, group.Count())).ToArray();
                Assert.Equal(expectNative ? [(A, 14), (B, 1383), (C, 625)] : [(A, 14), (B, 1383), (C, 625), (F, 2)], totals);
                output.WriteLine($"Take {take + 1}, first glyph {firstGlyph}, typed {typed}, edge {closeEdge}, closing {closeStart}, "
                    + $"closed {closed}, latch released {arc.Frame} at {destination}; tokens {tokens.Length}, glyphs {glyphs}, newlines {lines}.");
                output.WriteLine($"Trace counts (slot, count): {string.Join(", ", totals)}.");

                void RecordTake(EventTraceRecord record)
                {
                    if (record.ProgramSlot != F)
                        return;
                    Assert.Equal(take, arc.Frame);
                    Assert.Same(chest, state.InteractLatchEntity);
                    Assert.Equal(F, chest.MapEventProgramId);
                    taken.Add(record);
                }

                void Observe(bool open, bool latched, uint direction, (double X, double Y, double Z) point)
                {
                    Assert.Equal(open ? Control.MenuOpen : 0u, state.PlayerControlFlags);
                    Assert.Equal(0u, state.PlayerControlFlags & Control.MessageBox);
                    Assert.Equal(open, dialogue.IsOpen);
                    Assert.Equal(opens + 1, dialogue.OpenSerial);
                    if (open)
                    {
                        Assert.Equal((1, 0, 3), (dialogue.PageCountForTests, dialogue.PageIndexForTests, dialogue.CloseMaskForTests));
                        Assert.True(text == dialogue.CurrentLineForTests?.Text, "Unexpected page for Shared_S002.");
                        Assert.Empty(dialogue.ChoicesForTests);
                    }
                    Assert.Equal(point, Position(hero));
                    Assert.Equal((direction, direction, 0u, 0u),
                        (hero.CurrentDirection, hero.TargetDirection, hero.CombinedVramFlagsAND, hero.CombinedVramFlagsOR));
                    Assert.Same(latched ? chest : null, state.InteractLatchEntity);
                    if (latched)
                    {
                        Assert.Equal((chest.PosX, chest.PosY, chest.PosZ, chest.Index2),
                            (state.InteractLatchEntityX, state.InteractLatchEntityY, state.InteractLatchEntityZ, state.InteractLatchFacing));
                        Assert.Equal((contact.X, contact.Y, contact.Z, north),
                            (state.InteractLatchPlayerX / (double)one, state.InteractLatchPlayerY / (double)one,
                                state.InteractLatchPlayerZ / (double)one, state.InteractLatchDirection));
                    }
                    Assert.Null(hero.XCollisionEntity);
                    Assert.Null(controller.LastContact.H1Obstacle);
                    Assert.Null(controller.LastContact.H2Obstacle);
                    Assert.Equal(blocks + 1, hero.EntityBlockCount);
                    Assert.True(screen.IsSettled);
                    AssertSupport(7);
                    AssertWorldState();
                    AssertActors();
                }
            }
        }

        (int Slot, int Root, int Pc, int Opcode)[] TraceAfter(int offset) =>
            arc.Trace.Skip(offset).Select(record => (record.Slot, record.ProgramStart, record.Pc, (int)record.Opcode)).ToArray();

        void AssertPad(uint bits) =>
            Assert.Equal((bits, bits), (state.TickPad.ButtonsHold, state.TickPad.ButtonsJustPressed));
    }

    private static object CaptureActor(EntityScriptProxy entity) => new
    {
        entity.Slot, entity.EntityRefId, entity.Index2, entity.Status, entity.Flags, entity.ProgramIndexes,
        entity.PosX, entity.PosY, entity.PosZ, entity.TileX, entity.TileY, entity.TileZ, entity.FloorHeight, entity.IsOnGround,
        entity.ModX, entity.ModY, entity.ModZ, entity.Width, entity.Height, entity.Depth, entity.Slope_18c,
        entity.CurrentDirection, entity.TargetDirection, entity.CurrentAnimationId, entity.TargetAnimationId, entity.AnimationDirection,
        entity.ForceX, entity.ForceY, entity.ForceZ, entity.TargetForceX, entity.TargetForceY,
        entity.ForceStepX, entity.ForceStepY, entity.ForceAdjusted, entity.FinalForceX, entity.FinalForceY,
        entity.PreviousAdjustedForceX, entity.PreviousAdjustedForceY, entity.EntityBlockCount, entity.SlideCount,
        entity.CombinedVramFlagsAND, entity.CombinedVramFlagsOR,
        Contact = entity.XCollisionEntity?.Slot,
        Platform = (entity.PlatformEntity?.GameplayProxy as EntityScriptProxy)?.Slot,
        entity.MapEventProgramId,
        Script = new { entity.EventProgramState.CodeIndex, entity.EventProgramState.Sp, entity.EventProgramState.Result, entity.EventProgramState.Parameters }
    };

    private static string TextHash(string text) => Convert.ToHexString(SHA256.HashData(Encoding.UTF8.GetBytes(text)));

    private static (double X, double Y, double Z) Position(EntityScriptProxy entity) =>
        (entity.PosX / 65536d, entity.PosY / 65536d, entity.PosZ / 65536d);

    private static (EntityStatus, (double, double, double, double, double, double), uint, uint, uint, uint, uint)
        ActorState(EntityScriptProxy actor) =>
        (actor.Status, Bounds(actor), actor.Flags, actor.TargetAnimationId, actor.CurrentAnimationId, actor.TargetDirection, actor.CurrentDirection);

    private static (double X0, double Y0, double Z0, double X1, double Y1, double Z1) Bounds(EntityScriptProxy entity)
    {
        const double one = 65536d;
        int x = entity.PosX + entity.ModX, y = entity.PosY + entity.ModY, z = entity.PosZ + entity.ModZ;
        return (x / one, y / one, z / one, (x + entity.Width + 1) / one, (y + entity.Height + 1) / one, (z + entity.Depth + 1) / one);
    }
}
