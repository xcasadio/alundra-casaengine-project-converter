#nullable enable
using System;
using System.Collections.Generic;
using System.IO;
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
public sealed class Inoa358ChestApproachTests(ITestOutputHelper output)
{
    private const int A = ScriptHelper.ProgramALoad, B = ScriptHelper.ProgramBMap, C = ScriptHelper.ProgramCTick;
    private const int F = ScriptHelper.ProgramFInteract;
    private const int Chest = 12, LocalB = 52, GlobalB = 168, ChestPc = 440, ApproachBudget = 18;

    [Fact]
    public void Map358SouthPadApproachOpensTheLegacyChestOutsideTheScene() => ReplaySouth(expectNative: false);

    [Fact]
    public void Map358SouthChest12DispatchCapture()
    {
        bool expectNative = Environment.GetEnvironmentVariable("ALUNDRA_MAP358_CHEST12_EXPECT_NATIVE") switch
        {
            null or "0" => false,
            "1" => true,
            var value => throw new InvalidOperationException($"Invalid ALUNDRA_MAP358_CHEST12_EXPECT_NATIVE: '{value}'")
        };
        var replay = ReplaySouth(expectNative);
        // ReplaySouth has checked the exact F pair or its absence before the mask.
        var trace = replay.Trace.Where(entry => entry.Step.Slot != F)
            .Select(entry => new { entry.Step, entry.Size }).ToArray();
        Assert.Equal(11, trace.Length);
        output.WriteLine($"{replay.Frames.Count} samples and {trace.Length} instructions after masking the proven pair.");
        if (Environment.GetEnvironmentVariable("ALUNDRA_MAP358_CHEST12_CAPTURE") is { } path)
        {
            File.WriteAllBytes(path, JsonSerializer.SerializeToUtf8Bytes(new { replay.Frames, Trace = trace }));
        }
    }
    private (List<byte[]> Frames, (ArcInstruction Step, int Size)[] Trace) ReplaySouth(bool expectNative)
    {
        var export = DialogueTestAssets.FindExportRoot();
        var (document, _) = DialogueTestAssets.LoadExportedMap(export, 358);
        Assert.Equal(new[] { 32, 36 }, document.EventCodesATable[1..3]);
        Assert.Equal(new[] { LocalB, GlobalB }, document.EventCodesBTable[1..3]);
        Assert.Equal(new[] { 308, 360 }, document.EventCodesCTable[1..3]);
        Assert.Equal(new[] { 424, 432, ChestPc }, document.EventCodesFTable[1..4]);
        Assert.Equal(new[] { 0x0d, 9, 0, 0xff }, document.Codes[ChestPc..(ChestPc + 4)]);
        Assert.Equal(new[] { 0x3b, 39, 40, 8, 10, 0, 3 }, document.Codes[GlobalB..(GlobalB + 7)]);
        Assert.Equal(new[] { 0x2d, 1 }, document.Codes[69..71]);
        Assert.Equal(new[] { 0x2d, 2 }, document.Codes[117..119]);
        Assert.Equal(new[] { 0x2d, 1 }, document.Codes[220..222]);
        Assert.Equal(new[] { 0x2d, 2 }, document.Codes[268..270]);

        using var arc = new ArcRun(new ArcSpec("Inoa358-Chest", "Inoa", "Inoa (night, inner, Kline Event)-358", [],
            0, 0, 0, 200, RealController: true, Prefabs: true,
            Arrival: new ArcArrival(180 << 16, 136 << 16, 16 << 16, GameState.ResetAnimationId, 0)),
            beforeInitialize: world =>
                world.Game!.AssetContentManager.RegisterAssetLoader(typeof(TileSetData), new AssetLoader<TileSetData>()),
            exportRoot: export);
        Assert.Equal((180d, 136d, 16d), Position(arc.Hero));
        var actor = Assert.IsType<EntityScriptProxy>(arc.EntityByRecord(0));
        Assert.Equal((130, 130), (actor.ProgramIndexes[A], actor.ProgramIndexes[F]));
        var chest = Assert.IsType<EntityScriptProxy>(arc.EntityByRecord(Chest));
        Assert.Equal(131, chest.ProgramIndexes[F]);
        Assert.Equal((180d, 120d, 16d), Position(chest));
        var hero = arc.Hero;
        var state = ArcRun.State;
        var host = (IScriptHost)arc.Proxy;
        var controller = Assert.IsType<CharacterControllerComponent>(hero.Controller);
        var field = Assert.IsType<CellsCollisionField>(arc.RealWorld?.CollisionField);
        var probe = Assert.IsType<MovementObstacleProbe>(arc.RealWorld?.MovementObstacleProbe);
        var effects = Assert.IsType<EffectStage>(arc.Proxy.EffectStage).Reservoir;
        var director = DialogueDirector.Instance;
        var box = director.Box;
        long serial = director.OpenSerial;
        int blocks = hero.EntityBlockCount;
        uint mask = controller.Settings.WalkabilityMask;
        Assert.Equal((0x10041u, 3f), (mask, controller.Settings.StepHeight));
        Assert.Equal(0u, state.PlayerControlFlags);
        Assert.False(director.IsOpen);
        Assert.Null(state.InteractLatchEntity);
        Assert.Null(hero.XCollisionEntity);
        Assert.Null(host.ActiveCollisionEntity);
        Assert.Null(host.SoundPlayer);
        AssertNoSceneBirthOrLock(arc);
        output.WriteLine($"Arrival: {Position(arc.Hero)}; {Actors(arc)}.");

        var heroBox = Bounds(hero);
        var chestBox = Bounds(chest);
        Assert.Equal((170d, 129d, 16d, 191d, 144d, 48d), heroBox);
        Assert.Equal((168d, 113d, 16d, 191d, 128d, 31d), chestBox);
        Assert.True((chest.Flags & EntityFlags.InteractRequiresButton) != 0);
        int north = (int)AnimationTables.DirectionByButtons[(int)(PadState.Up >> 12)];
        var walk = Assert.IsAssignableFrom<IReadOnlyDictionary<int, AnimSetEntry>>(hero.AnimSetsByAnim)[1];
        int force = -AnimationTables.OffsetYList[north] * walk.Speed;
        double step = force / 65536d, halfStep = (force >> (walk.Acceleration & 0xf)) / 65536d;
        double flushY = chestBox.Y1 - (heroBox.Y0 - Position(hero).Y);
        int qualifiedTicks = 1 + (int)Math.Ceiling((Position(hero).Y - halfStep - flushY) / step);
        double lastRequestY = Position(hero).Y - halfStep - (qualifiedTicks - 1) * step;
        Assert.Equal(((short)0, 1.625d, 0.8125d, 135d, 133.5625d), (AnimationTables.OffsetXList[north], step, halfStep, flushY, lastRequestY));
        Assert.Equal(2, qualifiedTicks);
        Assert.InRange(qualifiedTicks, 1, ApproachBudget);
        CheckSweep(heroBox, heroBox.Y0 + lastRequestY - Position(hero).Y, heroBox.Y1, chest);
        Assert.False(probe.TryFindObstacle(arc.HeroEntity, new Vector3(180, 136, 16), out _));
        Assert.False(probe.TryFindObstacle(arc.HeroEntity, new Vector3(180, (float)flushY, 16), out _));
        Assert.True(probe.TryFindObstacle(arc.HeroEntity, new Vector3(180, (float)lastRequestY, 16), out var obstacle));
        Assert.Same(chest.OwnerEntity, obstacle);

        var frames = new List<byte[]>();
        var sizes = new List<int>();
        var writes = new List<int[]>();
        Assert.IsType<CellStore>(arc.Proxy.CellMutator).CellsMutated += indices => writes.Add(indices.ToArray());
        arc.Runner.TraceSink += entry => sizes.Add(entry.Size);
        arc.OnFrame = Observe;
        Observe();

        arc.HoldDirections(PadState.Up);
        for (int tick = 0; tick < qualifiedTicks; tick++)
        {
            arc.OneFrame();
            var motion = controller.LastContact;
            output.WriteLine($"Sample {arc.Frame}: {Position(arc.Hero)}, tile ({arc.Hero.TileX},{arc.Hero.TileY},{arc.Hero.TileZ}), "
                + $"contact {arc.Hero.XCollisionEntity?.EntityRefId}, latch {ArcRun.State.InteractLatchEntity?.EntityRefId}, "
                + $"control 0x{ArcRun.State.PlayerControlFlags:X}, open={director.IsOpen}, "
                + $"requested ({motion.RequestedH1Amount},{motion.RequestedH2Amount}), actual ({motion.ActualH1Amount},{motion.ActualH2Amount}), "
                + $"curtailed ({motion.H1Curtailed},{motion.H2Curtailed}). {Actors(arc)}.");
            if (arc.Hero.XCollisionEntity is not null || ArcRun.State.PlayerControlFlags != 0 || director.IsOpen
                || motion.H1Curtailed || motion.H2Curtailed)
            {
                break;
            }

        }

        arc.ReleaseDirections();
        ReportTrace(arc);
        int take = arc.Frame;
        Assert.Equal(2, take);
        Assert.Equal((180d, 135d, 16d), Position(arc.Hero));
        Assert.Same(chest, arc.Hero.XCollisionEntity);
        Assert.Same(chest.OwnerEntity, controller.LastContact.H2Obstacle);
        Assert.Null(controller.LastContact.H1Obstacle);
        Assert.False(controller.LastContact.H1Curtailed);
        Assert.True(controller.LastContact.H2Curtailed);
        Assert.Equal((-1.625f, -0.1875f), (controller.LastContact.RequestedH2Amount, controller.LastContact.ActualH2Amount));
        Assert.Equal(blocks + 1, arc.Hero.EntityBlockCount);
        Assert.Equal(EntityStatus.Normal, chest.Status);
        Assert.Null(ArcRun.State.InteractLatchEntity);
        Assert.Equal(0u, ArcRun.State.PlayerControlFlags);
        Assert.False(director.IsOpen);
        Assert.Equal(serial, director.OpenSerial);
        Assert.DoesNotContain(arc.Trace, step => step.Slot == F);
        AssertNoSceneBirthOrLock(arc);
        Assert.Equal(new[] { (0, GlobalB, 0x3b), (0, 175, 0x04), (0, 306, 0xff), (1, 306, 0xff) },
            arc.Trace.Where(step => step.Slot == B).Select(step => (step.Frame, step.Pc, (int)step.Opcode)));

        uint direction = chest.TargetDirection;
        uint towardHero = ScriptHelper.GetDirectionToTarget(arc.Hero.PosX - chest.PosX, arc.Hero.PosY - chest.PosY);
        Assert.Equal((0u, 0u, 0u), (chest.CurrentDirection, direction, towardHero));
        output.WriteLine($"Contact at {take}: direction {direction}, toward hero {towardHero}.");
        var shared = Assert.IsType<DialogueAsset>(arc.Runner.SharedDialogueAsset);
        Assert.True(shared.TryGetLineText("line:Shared_S009_p0", out var rawPage));
        var page = DialogueCapturePresenter.ToFont3Text(YarnLineTextParser.Parse(rawPage));
        Assert.False(string.IsNullOrEmpty(page));
        arc.Press(PadState.Square);
        Assert.Equal(3, arc.Frame);
        Assert.Equal((PadState.Square, PadState.Square), (state.TickPad.ButtonsHold, state.TickPad.ButtonsJustPressed));
        ArcInstruction[] legacyTake =
        [
            new(take, F, ChestPc, ChestPc, 0x0d, EventTraceKind.Implemented),
            new(take, F, ChestPc, ChestPc + 3, 0xff, EventTraceKind.End)
        ];
        if (expectNative)
        {
            Assert.Empty(arc.Trace.Where(entry => entry.Slot == F).ToArray());
        }
        else
        {
            Assert.Equal(legacyTake, arc.Trace.Where(entry => entry.Slot == F));
            Assert.Equal(new[] { 3, 0 }, arc.Trace.Zip(sizes).Where(entry => entry.First.Slot == F).Select(entry => entry.Second));
        }
        Assert.Same(chest, ArcRun.State.InteractLatchEntity);
        Assert.Equal(F, chest.MapEventProgramId);
        Assert.True(director.IsOpen);
        Assert.Equal(serial + 1, director.OpenSerial);
        Assert.Equal(page, director.CurrentLineForTests?.Text);
        Assert.Equal(Control.MenuOpen, ArcRun.State.PlayerControlFlags);
        Assert.Equal(0u, ArcRun.State.PlayerControlFlags & Control.MessageBox);
        Assert.Equal((1, 0, 3), (director.PageCountForTests, director.PageIndexForTests, director.CloseMaskForTests));
        Assert.Equal(direction, chest.TargetDirection);

        arc.RunUntilPressingTheButtonOnEveryDialogueFrame(() => !director.IsOpen, "the map 358 chest menu closes from the pad");
        int closed = arc.Frame;
        Assert.Equal(150, closed);
        arc.OneFrame();
        Assert.Equal(151, arc.Frame);
        Assert.Equal(0u, ArcRun.State.PlayerControlFlags);
        Assert.Same(chest, state.InteractLatchEntity);
        Assert.Equal((180d, flushY, 16d), Position(hero));
        var retreatBox = Bounds(hero);
        CheckSweep(retreatBox, retreatBox.Y0, retreatBox.Y1 + halfStep);
        Assert.False(probe.TryFindObstacle(arc.HeroEntity, new Vector3(180, (float)(flushY + halfStep), 16), out _));
        arc.Press(PadState.Down);
        Assert.Equal(152, arc.Frame);
        Assert.Equal((180d, 135.8125d, 16d), Position(arc.Hero));
        Assert.Null(ArcRun.State.InteractLatchEntity);
        Assert.False(director.IsOpen);
        Assert.Equal(0u, ArcRun.State.PlayerControlFlags);
        Assert.Equal(serial + 1, director.OpenSerial);
        Assert.Equal(direction, chest.TargetDirection);
        Assert.Same(actor, arc.EntityByRecord(0));
        Assert.Same(chest, arc.EntityByRecord(Chest));
        Assert.Null(hero.XCollisionEntity);
        Assert.Equal((0d, 0d, halfStep, halfStep, false, false),
            (controller.LastContact.RequestedH1Amount, controller.LastContact.ActualH1Amount, controller.LastContact.RequestedH2Amount,
                controller.LastContact.ActualH2Amount, controller.LastContact.H1Curtailed, controller.LastContact.H2Curtailed));
        Assert.Equal(0u, hero.CurrentDirection);
        output.WriteLine($"Closed at {closed}; Down at {arc.Frame}: {Position(arc.Hero)}. {Actors(arc)}.");
        ReportTrace(arc);

        Assert.Equal(expectNative ? [] : legacyTake, arc.Trace.Where(entry => entry.Slot == F));
        Assert.Equal(new[] { (0, 36, 0x3b), (0, 43, 0x04), (0, 48, 0xff) },
            arc.Trace.Where(step => step.Slot == A).Select(step => (step.Frame, step.Pc, (int)step.Opcode)));
        Assert.DoesNotContain(arc.Trace, step => step.Slot == C || step is { Slot: B, ProgramStart: LocalB });
        var laterB = arc.Trace.Where(step => step.Slot == B && step.Frame >= take).ToArray();
        Assert.NotEmpty(laterB);
        Assert.All(laterB, step => Assert.Equal((GlobalB, 306, 0xff, EventTraceKind.End),
            (step.ProgramStart, step.Pc, (int)step.Opcode, step.Kind)));
        Assert.Empty(arc.SkippedOrExceeded);
        Assert.Equal(153, frames.Count);
        Assert.Equal(arc.Trace.Count, sizes.Count);
        return (frames, arc.Trace.Zip(sizes).ToArray());

        void CheckSweep((double X0, double Y0, double Z0, double X1, double Y1, double Z1) bounds,
            double y0, double y1, EntityScriptProxy? expectedContact = null)
        {
            for (int px = (int)bounds.X0; px < bounds.X1; px++)
            for (int py = (int)y0; py < y1; py++)
            {
                var point = new Vector3(px, (float)Math.Max(py, y0), 16 + controller.Settings.StepHeight);
                Assert.True(field.TrySampleGround(point, float.MaxValue, mask, out var sample) && sample.IsWalkable);
                Assert.Equal((16f, Vector3.UnitZ, 1, 0, 0),
                    (sample.GroundHeight, sample.Normal, field.SampleRawCellHeight(point),
                        field.SampleRawWalkability(point), field.SampleGroundProperty(point)));
            }
            Assert.Equal(expectedContact is null ? [] : [expectedContact],
                host.Collidables.Where(other => other != hero).Where(other =>
                {
                    var volume = Bounds(other);
                    return volume.X0 < bounds.X1 && volume.X1 > bounds.X0 && volume.Y0 < y1 && volume.Y1 > y0
                        && volume.Z0 < bounds.Z1 && volume.Z1 > bounds.Z0;
                }));
        }

        void Observe()
        {
            Assert.Equal(frames.Count, arc.Frame);
            AssertNoSceneBirthOrLock(arc);
            Assert.Equal(0u, state.GetFlag(0x0038) & (1u << (0x0038 & 31)));
            Assert.False(WarpDirector.Instance.HasPendingArrival);
            Assert.False(WarpDirector.Instance.IsTransitionInProgress);
            Assert.DoesNotContain(arc.Entities, entity => entity.MapEventProgramId == F &&
                (entity != chest || arc.Frame < 3));
            bool latched = arc.Frame is >= 3 and <= 151;
            Assert.Same(latched ? chest : null, state.InteractLatchEntity);
            if (latched)
            {
                Assert.Equal((chest.Index2, chest.PosX, chest.PosY, chest.PosZ),
                    (state.InteractLatchFacing, state.InteractLatchEntityX, state.InteractLatchEntityY, state.InteractLatchEntityZ));
                Assert.Equal((0x10u, hero.PosX, hero.PosY, hero.PosZ),
                    (state.InteractLatchDirection, state.InteractLatchPlayerX, state.InteractLatchPlayerY, state.InteractLatchPlayerZ));
            }
            Assert.Null(host.ActiveCollisionEntity);
            Assert.Equal((arc.Frame == 0 ? uint.MaxValue : 0u, 0u), (chest.CurrentDirection, chest.TargetDirection));
            var motion = controller.LastContact;
            frames.Add(JsonSerializer.SerializeToUtf8Bytes(new
            {
                arc.Frame, state.TickPad.ButtonsHold, state.TickPad.ButtonsJustPressed, state.PlayerControlFlags, state.PlayerStats.Hp,
                state.GameFlags, state.TemporaryFlags, state.NumberOfItems,
                Latch = state.InteractLatchEntity?.Slot,
                state.InteractLatchFacing, state.InteractLatchDirection,
                state.InteractLatchEntityX, state.InteractLatchEntityY, state.InteractLatchEntityZ,
                state.InteractLatchPlayerX, state.InteractLatchPlayerY, state.InteractLatchPlayerZ,
                ActiveCollision = host.ActiveCollisionEntity?.Slot,
                director.IsOpen, Opens = director.OpenSerial - serial, director.PageCountForTests, director.PageIndexForTests,
                Page = director.CurrentLineForTests is { } line ? TextHash(line.Text) : null,
                Choices = director.ChoicesForTests.Select(TextHash).ToArray(),
                box.Phase, box.Y, box.CloseMode, box.IsWaitingForPress, box.IsTypingDone, box.CursorImage, box.GlyphCount,
                TextProgress = box.IsActive ? new { box.ScrollPixels, box.LineIndex } : null,
                Draw = box.Drawn ? new { box.ClipTop, box.ClipHeight, box.RowOffset, Rows = box.Lines.Select(TextHash).ToArray() } : null,
                Hero = Actor(hero),
                Actors = arc.Entities.Select(Actor).ToArray(),
                Collidables = host.Collidables.Select(entity => entity.Slot).ToArray(),
                controller.Settings.WalkabilityMask, controller.Settings.StepHeight, controller.IsGrounded,
                motion.RequestedUpAmount, motion.ActualUpAmount, motion.RequestedH1Amount, motion.ActualH1Amount,
                motion.RequestedH2Amount, motion.ActualH2Amount, motion.H1Curtailed, motion.H2Curtailed,
                H1Obstacle = (motion.H1Obstacle?.GameplayProxy as EntityScriptProxy)?.Slot,
                H2Obstacle = (motion.H2Obstacle?.GameplayProxy as EntityScriptProxy)?.Slot,
                CellWrites = writes,
                PortalFlags = host.Portals.Select(portal => portal.Flags).ToArray(),
                WarpDirector.Instance.HasPendingArrival, WarpDirector.Instance.IsTransitionInProgress,
                Effects = effects.ActiveSlots.Select(slot => new
                {
                    slot.Index, slot.Generation, slot.RecordIndex, slot.Mode, slot.TargetEffect, slot.TargetAnimation,
                    slot.CurrentAnimation, slot.CurrentImageSetIndex, slot.X, slot.Y, slot.Z, slot.ForceX, slot.ForceY, slot.ForceZ, slot.Destroying
                }).ToArray(),
                BgmPlayer.Instance.CurrentMapSoundIndex, BgmPlayer.Instance.IsCurrentVoiceAlive,
                BgmPlayer.Instance.ResetSoundFlag, arc.Proxy.BgmFadeDirector.IsArmed
            }));
            writes.Clear();
        }
    }

    private static object Actor(EntityScriptProxy entity) => new
    {
        entity.Slot, entity.EntityRefId, entity.Index2, entity.Status, entity.Flags,
        entity.PosX, entity.PosY, entity.PosZ, entity.TileX, entity.TileY, entity.TileZ, entity.FloorHeight, entity.IsOnGround,
        entity.ModX, entity.ModY, entity.ModZ, entity.Width, entity.Height, entity.Depth,
        entity.CurrentDirection, entity.TargetDirection, entity.CurrentAnimationId, entity.TargetAnimationId,
        entity.ForceX, entity.ForceY, entity.ForceZ, entity.ForceStepX, entity.ForceStepY, entity.ForceAdjusted,
        entity.PreviousAdjustedForceX, entity.PreviousAdjustedForceY, entity.EntityBlockCount, entity.SlideCount,
        Contact = entity.XCollisionEntity?.Slot,
        entity.MapEventProgramId,
        Script = new { entity.EventProgramState.CodeIndex, entity.EventProgramState.Sp, entity.EventProgramState.Result, entity.EventProgramState.Parameters }
    };

    private static string TextHash(string text) => Convert.ToHexString(SHA256.HashData(Encoding.UTF8.GetBytes(text)));

    private static (double X0, double Y0, double Z0, double X1, double Y1, double Z1) Bounds(EntityScriptProxy entity) =>
        ((entity.PosX + entity.ModX) / 65536d, (entity.PosY + entity.ModY) / 65536d, (entity.PosZ + entity.ModZ) / 65536d,
            (entity.PosX + entity.ModX + entity.Width + 1) / 65536d, (entity.PosY + entity.ModY + entity.Height + 1) / 65536d,
            (entity.PosZ + entity.ModZ + entity.Depth + 1) / 65536d);

    private static void AssertNoSceneBirthOrLock(ArcRun arc)
    {
        Assert.Null(arc.EntityByRecord(1));
        Assert.Null(arc.EntityByRecord(2));
        Assert.Equal(0u, ArcRun.State.PlayerControlFlags & Control.ControlLocked);
    }

    private void ReportTrace(ArcRun arc)
    {
        foreach (var root in arc.Trace.GroupBy(step => (step.Slot, step.ProgramStart)))
        {
            output.WriteLine($"Slot {root.Key.Slot} root @{root.Key.ProgramStart}: "
                + string.Join("; ", root.GroupBy(step => (step.Pc, step.Opcode, step.Kind))
                    .Select(g => $"{g.Key.Opcode:X2} @{g.Key.Pc} {g.Key.Kind} ({g.Count()} hit(s), ticks {g.First().Frame}..{g.Last().Frame})")));
        }
    }

    private static string Actors(ArcRun arc) =>
        string.Join("; ", new[] { 0, 1, 2, Chest }.Select(record =>
            $"record {record}: {(arc.EntityByRecord(record) is { } entity
                ? $"{Position(entity)} {entity.Status}/type {entity.SpriteType}, animation {entity.TargetAnimationId}, direction {entity.TargetDirection}"
                : "absent")}"));

    private static (double X, double Y, double Z) Position(EntityScriptProxy entity) =>
        (entity.PosX / 65536d, entity.PosY / 65536d, entity.PosZ / 65536d);
}
