#nullable enable
using System;
using System.Collections.Generic;
using System.Linq;
using System.Security.Cryptography;
using System.Text.Json;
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
using CasaEngine.Engine.Geometry;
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
public sealed class Map8SignQualificationTests(ITestOutputHelper output)
{
    [Fact]
    public void Map8Sign20OffAxisSouthPadApproachMatchesLegacyThroughTheRetreat()
    {
        var native = ReplaySign20SouthApproach(native: true);
        var legacy = ReplaySign20SouthApproach(native: false);
        Assert.Equal(legacy.Trace, native.Trace);
        Assert.Equal(legacy.Frames.Count, native.Frames.Count);
        for (int sample = 0; sample < legacy.Frames.Count; sample++)
        {
            Assert.True(legacy.Frames[sample].AsSpan().SequenceEqual(native.Frames[sample]),
                $"Native and legacy state diverged at sample {sample}.");
        }
    }

    private Replay ReplaySign20SouthApproach(bool native)
    {
        const int signRecord = 20, signProgram = 129, signPc = 1428, one = 1 << 16;
        const int approachBudget = 7, dialogueBudget = 600;
        const int A = ScriptHelper.ProgramALoad, B = ScriptHelper.ProgramBMap, C = ScriptHelper.ProgramCTick,
            F = ScriptHelper.ProgramFInteract;
        const int x = 870, startY = 448, z = 96;
        var export = DialogueTestAssets.FindExportRoot();
        var (document, _) = DialogueTestAssets.LoadExportedMap(export, 8);
        Assert.Equal(signPc, document.EventCodesFTable[signProgram & 0x7f]);
        Assert.Equal(new[] { 0x0d, 0x1a, 0, 0xff }, document.Codes[signPc..(signPc + 4)]);

        using var arc = new ArcRun(new ArcSpec("Map8-SouthSign20", "Overworld", "Overworld 1,3-8", [],
            0, 0, 0, approachBudget + 1 + dialogueBudget + 2, RealController: true, Prefabs: true,
            Arrival: new ArcArrival(x * one, startY * one, z * one, GameState.ResetAnimationId, 0)),
            beforeInitialize: world =>
                world.Game!.AssetContentManager.RegisterAssetLoader(typeof(TileSetData), new AssetLoader<TileSetData>()),
            exportRoot: export);
        if (!native)
        {
            arc.ConfigureImmediateDialogueDispatch(native: false);
        }

        var hero = arc.Hero;
        var sign = Assert.IsType<EntityScriptProxy>(arc.EntityByRecord(signRecord));
        var controller = Assert.IsType<CharacterControllerComponent>(hero.Controller);
        var director = DialogueDirector.Instance;
        var state = ArcRun.State;
        var host = (IScriptHost)arc.Proxy;
        long serial = director.OpenSerial;
        Assert.Equal((x, startY, z), Position(hero));
        Assert.Equal((876d, 424d, 96d), Position(sign));
        Assert.Equal((signProgram, EntityStatus.Loaded, uint.MaxValue, 0u),
            (sign.ProgramIndexes[F], sign.Status, sign.CurrentDirection, sign.TargetDirection));
        Assert.Null(state.InteractLatchEntity);
        Assert.False(director.IsOpen);
        Assert.Equal(0u, state.PlayerControlFlags);
        Assert.Null(hero.PlatformEntity);
        Assert.Equal((0, 0, 0, 0, 0, (sbyte)0, 0u),
            (hero.ForceX, hero.ForceY, hero.PreviousAdjustedForceX, hero.PreviousAdjustedForceY,
                hero.TileAttributes & 0xf, hero.SlideEffectId, hero.TargetAnimationId));

        int north = (int)AnimationTables.DirectionByButtons[(int)(PadState.Up >> 12)];
        var walk = Assert.IsAssignableFrom<IReadOnlyDictionary<int, AnimSetEntry>>(hero.AnimSetsByAnim)[1];
        Assert.Equal(0, AnimationTables.OffsetXList[north]);
        Assert.Equal(1, walk.Acceleration & 0xf);
        float maxNorth = -AnimationTables.OffsetYList[north] * walk.Speed / (float)one;
        Assert.Equal(1.625f, maxNorth);
        float sweepEnd = startY - approachBudget * maxNorth;
        Assert.Equal(436.625f, sweepEnd);
        Assert.Equal((-10 * one, -7 * one, 0, 21 * one, 15 * one, 32 * one),
            (hero.ModX, hero.ModY, hero.ModZ, hero.Width + 1, hero.Height + 1, hero.Depth + 1));
        Assert.Equal((-10 * one, -6 * one, 0, 20 * one, 14 * one, 28 * one),
            (sign.ModX, sign.ModY, sign.ModZ, sign.Width + 1, sign.Height + 1, sign.Depth + 1));
        Assert.Contains(sign, host.Collidables);
        var collider = Assert.IsType<CollisionComponent>(arc.HeroEntity.GetComponent<CollisionComponent>());
        var fixture = Assert.Single(collider.Fixtures);
        var root = Assert.IsAssignableFrom<SceneComponent>(arc.HeroEntity.RootComponent);
        Assert.Equal(new Vector3(21, 15, 32), Assert.IsType<Box>(fixture.Shape).Size);
        Assert.Equal(new Vector3(0.5f, 0.5f, 16), collider.Position - root.Position + fixture.LocalPosition);
        float flushY = (sign.PosY + sign.ModY + sign.Height + 1 - hero.ModY) / (float)one;
        Assert.Equal(439f, flushY);
        Assert.InRange(flushY, sweepEnd, startY);
        var probe = Assert.IsType<MovementObstacleProbe>(arc.RealWorld?.MovementObstacleProbe);
        Assert.False(probe.TryFindObstacle(arc.HeroEntity, new Vector3(x, startY, z), out _));
        Assert.False(probe.TryFindObstacle(arc.HeroEntity, new Vector3(x, flushY, z), out _));
        Assert.True(probe.TryFindObstacle(arc.HeroEntity, new Vector3(x, MathF.BitDecrement(flushY), z), out var first));
        Assert.Same(sign.OwnerEntity, first);
        Assert.True(probe.TryFindObstacle(arc.HeroEntity, new Vector3(x, sweepEnd, z), out var last));
        Assert.Same(sign.OwnerEntity, last);
        foreach (var actor in host.Collidables.Where(actor => actor != hero && actor != sign))
        {
            Assert.False(Overlaps(actor.PosX + actor.ModX, actor.Width + 1, 860 * one, 881 * one)
                && Overlaps(actor.PosY + actor.ModY, actor.Height + 1, (int)((sweepEnd - 7) * one), 456 * one)
                && Overlaps(actor.PosZ + actor.ModZ, actor.Depth + 1, 96 * one, 128 * one));
        }

        // Verify even the part beyond the predicted stop, down to the full seventh step.
        var field = Assert.IsType<CellsCollisionField>(arc.RealWorld?.CollisionField);
        for (int px = 860; px <= 881; px++)
        for (int py = (int)(sweepEnd - 7); py <= 456; py++)
        {
            var point = new Vector3(px, py, z + controller.Settings.StepHeight);
            Assert.True(field.TrySampleGround(point, float.MaxValue, controller.Settings.WalkabilityMask, out var sample));
            Assert.True(sample.IsWalkable, $"terrain ({px}, {py}) is blocked");
            Assert.Equal(96f, sample.GroundHeight);
            Assert.Equal(0, field.SampleRawWalkability(point));
            Assert.Equal(0, field.SampleGroundProperty(point));
        }

        var known = arc.Entities.ToHashSet();
        var births = new List<(int Sample, int Record)>();
        var effects = Assert.IsType<EffectStage>(arc.Proxy.EffectStage).Reservoir;
        var knownEffects = effects.ActiveSlots.Select(slot => (slot.Index, slot.Generation)).ToHashSet();
        var newEffects = new List<(int Sample, int Record, int Id)>();
        var gameFlags = state.GameFlags.ToArray();
        var temporaryFlags = state.TemporaryFlags.ToArray();
        var portalFlags = host.Portals.Select(portal => portal.Flags).ToArray();
        int cellWrites = 0;
        Assert.IsType<CellStore>(arc.Proxy.CellMutator).CellsMutated += indices => cellWrites += indices.Count;
        Assert.All(new[] { 9, 19, 24 }, record => Assert.Null(arc.EntityByRecord(record)));
        var frames = new List<byte[]> { SampleFrame() };
        arc.OnFrame = () =>
        {
            Assert.False(WarpDirector.Instance.HasPendingArrival);
            Assert.False(WarpDirector.Instance.IsTransitionInProgress);
            foreach (var actor in arc.Entities)
            {
                if (known.Add(actor))
                {
                    births.Add((arc.Frame, actor.EntityRefId));
                }
            }

            foreach (var slot in effects.ActiveSlots)
            {
                if (knownEffects.Add((slot.Index, slot.Generation)))
                {
                    newEffects.Add((arc.Frame, slot.RecordIndex, slot.TargetEffect));
                }
            }

            frames.Add(SampleFrame());
        };

        var approach = new List<double>();
        arc.HoldDirections(PadState.Up);
        for (int tick = 0; tick < approachBudget && Position(hero).Y - maxNorth >= sweepEnd; tick++)
        {
            arc.OneFrame();
            var motion = controller.LastContact;
            output.WriteLine($"Sample {arc.Frame}: {Position(hero)}; contact {hero.XCollisionEntity?.EntityRefId}; "
                + $"H2 {motion.RequestedH2Amount} -> {motion.ActualH2Amount}; control {state.PlayerControlFlags:X}.");
            Assert.Equal((x, z), (Position(hero).X, Position(hero).Z));
            Assert.Equal(0f, motion.RequestedH1Amount);
            Assert.InRange(motion.RequestedH2Amount, -maxNorth, 0);
            Assert.InRange(Position(hero).Y, sweepEnd, startY);
            approach.Add(Position(hero).Y);
            if (hero.XCollisionEntity is not null || motion.H1Curtailed || motion.H2Curtailed
                || director.IsOpen || state.PlayerControlFlags != 0
                || WarpDirector.Instance.HasPendingArrival || WarpDirector.Instance.IsTransitionInProgress)
            {
                break;
            }
        }

        arc.ReleaseDirections();
        int contact = arc.Frame;
        var position = Position(hero);
        Assert.Equal(7, contact);
        Assert.Equal(new[] { 447.1875, 445.5625, 443.9375, 442.3125, 440.6875, 439.0625, 439 }, approach);
        Assert.Same(sign, hero.XCollisionEntity);
        Assert.Same(sign.OwnerEntity, controller.LastContact.H2Obstacle);
        Assert.Null(controller.LastContact.H1Obstacle);
        Assert.True(controller.LastContact.H2Curtailed);
        Assert.False(controller.LastContact.H1Curtailed);
        Assert.Equal((-1.625f, -0.0625f),
            (controller.LastContact.RequestedH2Amount, controller.LastContact.ActualH2Amount));
        Assert.Null(state.InteractLatchEntity);
        Assert.False(director.IsOpen);
        Assert.Equal(0u, state.PlayerControlFlags);
        Assert.DoesNotContain(arc.Trace, step => step.Slot == F);
        uint facingHero = ScriptHelper.GetDirectionToTarget(hero.PosX - sign.PosX, hero.PosY - sign.PosY);
        Assert.Equal((0u, 0u, 0x02u), (sign.CurrentDirection, sign.TargetDirection, facingHero));

        var shared = Assert.IsType<DialogueAsset>(arc.Runner.SharedDialogueAsset);
        Assert.True(shared.TryGetLineText("line:Shared_S026_p0", out var rawPage));
        var page = DialogueCapturePresenter.ToFont3Text(YarnLineTextParser.Parse(rawPage));
        Assert.False(string.IsNullOrEmpty(page));
        arc.Press(PadState.Square);
        Assert.Same(sign, state.InteractLatchEntity);
        Assert.Equal(F, sign.MapEventProgramId);
        Assert.True(director.IsOpen);
        Assert.Equal(serial + 1, director.OpenSerial);
        Assert.Equal(page, director.CurrentLineForTests?.Text);
        Assert.Equal(Control.MenuOpen, state.PlayerControlFlags);
        Assert.Equal(0u, state.PlayerControlFlags & Control.MessageBox);
        Assert.Equal((0u, 0u), (sign.CurrentDirection, sign.TargetDirection));

        int closeDeadline = arc.Frame + dialogueBudget;
        arc.RunUntilPressingTheButtonOnEveryDialogueFrame(
            () => !director.IsOpen || arc.Frame >= closeDeadline, "the sign 20 menu closes from the pad");
        Assert.False(director.IsOpen, arc.StuckMessage("the sign 20 menu closes within its page budget"));
        Assert.Equal(89, arc.Frame);
        Assert.Equal(0u, state.PlayerControlFlags);
        Assert.Same(sign, state.InteractLatchEntity);
        arc.OneFrame();
        Assert.Equal(position, Position(hero));
        Assert.Equal(0u, state.PlayerControlFlags);
        arc.Press(PadState.Down);
        Assert.Equal(91, arc.Frame);
        Assert.Equal((870d, 439.8125d, 96d), Position(hero));
        Assert.Null(hero.XCollisionEntity);
        Assert.Null(state.InteractLatchEntity);
        Assert.False(director.IsOpen);
        Assert.Equal(serial + 1, director.OpenSerial);
        Assert.Equal(0u, state.PlayerControlFlags);
        Assert.Equal((0u, 0u), (sign.CurrentDirection, sign.TargetDirection));
        ArcInstruction[] legacyTake =
        [
            new(contact, F, signPc, signPc, 0x0d, EventTraceKind.Implemented),
            new(contact, F, signPc, signPc + 3, 0xff, EventTraceKind.End)
        ];
        var executedF = arc.Trace.Where(step => step.Slot == F);
        if (native)
        {
            Assert.Empty(executedF);
        }
        else
        {
            Assert.Equal(legacyTake, executedF);
        }

        Assert.DoesNotContain(arc.Trace, step => step.Slot == A || step.Opcode is 0x2d or 0x53 or 0x8a or 0x8b);
        Assert.Equal(new[] { 84, 88, 228, 608, 700, 756, 880, 1004, 1096, 1280 }, Roots(B));
        AssertPath(B, 84, 84, 85);
        AssertPath(B, 88, 88, 91, 96, 99, 102, 105, 108, 111, 113, 120, 132, 139, 151, 158, 170, 177, 189, 211, 214,
            217, 220, 223, 226, 192, 195, 197, 204);
        AssertPath(B, 228, 228, 230, 235, 240, 245, 247);
        AssertPath(B, 608, 608, 698);
        AssertPath(B, 700, 700, 705, 710, 712, 752);
        AssertPath(B, 756, 756, 758, 765, 793, 800, 820, 827, 842, 849, 852, 855, 860, 861);
        AssertPath(B, 880, 880, 882, 889, 917, 924, 944, 951, 966, 973, 976, 979, 984, 985);
        AssertPath(B, 1004, 1004, 1007, 1012, 1015, 1018, 1021, 1023, 1030, 1042, 1049, 1061, 1083, 1086, 1089,
            1092, 1064, 1067, 1069, 1076);
        AssertPath(B, 1096, 1096, 1098, 1103, 1108, 1113, 1115);
        AssertPath(B, 1280, 1280, 1287);
        Assert.Equal(new[] { 1372 }, Roots(C));
        AssertPath(C, 1372, 1372, 1373, 1374, 1378, 1388);
        Assert.Empty(births);
        Assert.All(new[] { 9, 19, 24 }, record => Assert.Null(arc.EntityByRecord(record)));
        Assert.Contains(arc.Trace, step => step is { Frame: 0, Slot: B, Pc: 710, Opcode: 0x90 });
        Assert.Equal(new[] { (1, 0, 0) }, newEffects);
        Assert.Equal(0, cellWrites);
        foreach (int flag in new[] { 0x02bc, 0x0582 })
        {
            uint mask = 1u << (flag & 31);
            Assert.Equal(0u, gameFlags[flag >> 5] & mask);
            gameFlags[flag >> 5] |= mask;
        }

        Assert.Equal(gameFlags, state.GameFlags);
        Assert.Equal(temporaryFlags, state.TemporaryFlags);
        Assert.Equal(portalFlags, host.Portals.Select(portal => portal.Flags));
        var degraded = arc.Trace.Where(step => step.Kind == EventTraceKind.Degraded).ToArray();
        Assert.Equal(new[]
        {
            (0, 88), (0, 91), (0, 1004), (0, 1007), (2, 230), (2, 852), (2, 855), (2, 976), (2, 979), (2, 1098),
            (4, 230), (4, 1098), (6, 230), (6, 1098), (88, 230), (88, 1098), (90, 230), (90, 1098)
        }, degraded.Select(step => (step.Frame, step.Pc)));
        Assert.All(degraded, step =>
        {
            Assert.Equal(step.Pc is 88 or 852 or 976 or 1004 ? 0xbd : 0xbf, step.Opcode);
            int sound = step.Pc switch
            {
                88 or 91 or 230 => 0xd8,
                852 or 855 => 0x9a,
                976 or 979 => 0x9b,
                _ => 0xe9
            };
            Assert.Equal(new[] { sound, 0 }, document.Codes[(step.Pc + 1)..(step.Pc + 3)]);
        });
        Assert.Empty(arc.SkippedOrExceeded);
        Assert.Equal(92, frames.Count);
        return new Replay(arc.Trace.Where(step => !legacyTake.Contains(step)).ToArray(), frames);

        byte[] SampleFrame()
        {
            var motion = controller.LastContact;
            return JsonSerializer.SerializeToUtf8Bytes(new
            {
                arc.Frame,
                state.PlayerStats.Hp,
                Latch = state.InteractLatchEntity?.EntityRefId,
                state.PlayerControlFlags,
                director.IsOpen,
                Opens = director.OpenSerial - serial,
                Page = director.CurrentLineForTests?.Text,
                director.Box.IsWaitingForPress,
                director.Box.IsSliding,
                state.GameFlags,
                state.TemporaryFlags,
                PortalFlags = host.Portals.Select(portal => portal.Flags).ToArray(),
                CellWrites = cellWrites,
                WarpDirector.Instance.HasPendingArrival,
                WarpDirector.Instance.IsTransitionInProgress,
                Births = births.Select(birth => new { birth.Sample, birth.Record }).ToArray(),
                Actors = arc.Entities.Select(actor => new
                {
                    actor.EntityRefId, actor.Status, actor.PosX, actor.PosY, actor.PosZ, actor.FloorHeight,
                    actor.Flags, actor.TargetAnimationId, actor.CurrentDirection, actor.TargetDirection,
                    actor.MapEventProgramId, Contact = actor.XCollisionEntity?.EntityRefId, actor.EntityBlockCount
                }).ToArray(),
                EffectBirths = newEffects.Select(effect => new { effect.Sample, effect.Record, effect.Id }).ToArray(),
                Effects = effects.ActiveSlots.Select(slot => new
                {
                    slot.Index, slot.Generation, slot.RecordIndex, slot.Mode, slot.TargetMapTable,
                    slot.TargetEffect, slot.TargetAnimation, slot.CurrentAnimation, slot.CurrentImageSetIndex,
                    slot.X, slot.Y, slot.Z, slot.ForceX, slot.ForceY, slot.ForceZ, slot.Destroying
                }).ToArray(),
                motion.RequestedH1Amount,
                motion.RequestedH2Amount,
                motion.ActualH1Amount,
                motion.ActualH2Amount,
                motion.H1Curtailed,
                motion.H2Curtailed,
                H1Obstacle = (motion.H1Obstacle?.GameplayProxy as EntityScriptProxy)?.EntityRefId,
                H2Obstacle = (motion.H2Obstacle?.GameplayProxy as EntityScriptProxy)?.EntityRefId
            });
        }

        IEnumerable<int> Roots(int slot) => arc.Trace.Where(step => step.Slot == slot).Select(step => step.ProgramStart).Distinct();

        void AssertPath(int slot, int rootPc, params int[] pcs) =>
            Assert.Equal(pcs, arc.Trace.Where(step => step.Slot == slot && step.ProgramStart == rootPc)
                .Select(step => step.Pc).Distinct());
    }

    [Fact]
    public void Map8Sign21SouthPadApproachStopsAtTheSandBudget() =>
        ReplaySign21SouthApproach(continueToSign: false);

    [Fact]
    public void Map8Sign21SouthPadApproachReachesAndReadsTheSign()
    {
        const string expectation = "ALUNDRA_MAP8_SIGN21_EXPECT_NATIVE";
        bool expectNative = Environment.GetEnvironmentVariable(expectation) switch
        {
            null or "0" => false,
            "1" => true,
            _ => throw new InvalidOperationException($"{expectation} must be 0 (legacy) or 1 (native).")
        };
        ReplaySign21SouthApproach(continueToSign: true, expectNative: expectNative);
    }

    private void ReplaySign21SouthApproach(bool continueToSign, bool expectNative = false)
    {
        const int signRecord = 21, signPc = 1432, one = 1 << 16;
        const int prefixBudget = 7, extraBudget = 5, dialogueBudget = 600;
        const int x = 1014, startY = 704, z = 16;
        const int A = ScriptHelper.ProgramALoad, B = ScriptHelper.ProgramBMap, C = ScriptHelper.ProgramCTick,
            F = ScriptHelper.ProgramFInteract;
        const int contactTick = prefixBudget + extraBudget;
        int approachBudget = continueToSign ? contactTick : prefixBudget;
        var export = DialogueTestAssets.FindExportRoot();
        var (document, _) = DialogueTestAssets.LoadExportedMap(export, 8);
        Assert.Equal(signPc, document.EventCodesFTable[130 & 0x7f]);
        Assert.Equal(new[] { 0x0d, 0x1b, 0, 0xff }, document.Codes[signPc..(signPc + 4)]);

        using var arc = new ArcRun(new ArcSpec("Map8-SouthSign21", "Overworld", "Overworld 1,3-8", [],
            0, 0, 0, continueToSign ? approachBudget + 1 + dialogueBudget + 2 : approachBudget,
            RealController: true, Prefabs: true,
            Arrival: new ArcArrival(x * one, startY * one, z * one, GameState.ResetAnimationId, 0)),
            beforeInitialize: world =>
                world.Game!.AssetContentManager.RegisterAssetLoader(typeof(TileSetData), new AssetLoader<TileSetData>()),
            exportRoot: export);
        var hero = arc.Hero;
        var sign = Assert.IsType<EntityScriptProxy>(arc.EntityByRecord(signRecord));
        var controller = Assert.IsType<CharacterControllerComponent>(hero.Controller);
        var director = DialogueDirector.Instance;
        var state = ArcRun.State;
        var host = (IScriptHost)arc.Proxy;
        long serial = director.OpenSerial;
        Assert.Equal((x, startY, z), Position(hero));
        Assert.Equal((1020d, 680d, 16d), Position(sign));
        Assert.Equal((130, EntityStatus.Loaded, uint.MaxValue, 0u),
            (sign.ProgramIndexes[F], sign.Status, sign.CurrentDirection, sign.TargetDirection));
        Assert.Null(state.InteractLatchEntity);
        Assert.False(director.IsOpen);
        Assert.Equal(0u, state.PlayerControlFlags);
        Assert.Null(hero.PlatformEntity);
        Assert.Null(hero.RidingEntity);
        Assert.Equal(0, PlayerManager.BootsLevelOf(state));
        Assert.Equal((0, 0, 0, 0, 0, (sbyte)0, 0u),
            (hero.ForceX, hero.ForceY, hero.PreviousAdjustedForceX, hero.PreviousAdjustedForceY,
                hero.TileAttributes & 0xf, hero.SlideEffectId, hero.TargetAnimationId));

        int north = (int)AnimationTables.DirectionByButtons[(int)(PadState.Up >> 12)];
        var walk = Assert.IsAssignableFrom<IReadOnlyDictionary<int, AnimSetEntry>>(hero.AnimSetsByAnim)[1];
        Assert.Equal(0, AnimationTables.OffsetXList[north]);
        Assert.Equal(1, walk.Acceleration & 0xf);
        float dryMax = -AnimationTables.OffsetYList[north] * walk.Speed / (float)one;
        Assert.Equal(1.625f, dryMax);
        // The first step from rest is capped by acceleration; the live terrain's 0x08 bit then halves the target without boots.
        float maxNorth = dryMax / 2;
        float sweepEnd = startY - approachBudget * maxNorth;
        Assert.Equal(continueToSign ? 694.25f : 698.3125f, sweepEnd);
        Assert.Equal((-10 * one, -7 * one, 0, 21 * one, 15 * one, 32 * one),
            (hero.ModX, hero.ModY, hero.ModZ, hero.Width + 1, hero.Height + 1, hero.Depth + 1));
        Assert.Equal((-10 * one, -6 * one, 0, 20 * one, 14 * one, 28 * one),
            (sign.ModX, sign.ModY, sign.ModZ, sign.Width + 1, sign.Height + 1, sign.Depth + 1));
        Assert.Contains(sign, host.Collidables);
        var collider = Assert.IsType<CollisionComponent>(arc.HeroEntity.GetComponent<CollisionComponent>());
        var fixture = Assert.Single(collider.Fixtures);
        var root = Assert.IsAssignableFrom<SceneComponent>(arc.HeroEntity.RootComponent);
        Assert.Equal(new Vector3(21, 15, 32), Assert.IsType<Box>(fixture.Shape).Size);
        Assert.Equal(new Vector3(0.5f, 0.5f, 16), collider.Position - root.Position + fixture.LocalPosition);
        const float flushY = 695f;
        var probe = Assert.IsType<MovementObstacleProbe>(arc.RealWorld?.MovementObstacleProbe);
        var field = Assert.IsType<CellsCollisionField>(arc.RealWorld?.CollisionField);
        uint mask = controller.Settings.WalkabilityMask;
        Assert.Equal(0x10041u, mask);
        Assert.Equal(0u, hero.CombinedVramFlagsOR);
        AssertSweep(startY);

        var known = arc.Entities.ToHashSet();
        var births = new List<(int Sample, int Record)>();
        var effects = Assert.IsType<EffectStage>(arc.Proxy.EffectStage).Reservoir;
        var knownEffects = effects.ActiveSlots.Select(slot => (slot.Index, slot.Generation)).ToHashSet();
        var newEffects = new List<(int Sample, int Record, int Id)>();
        var gameFlags = state.GameFlags.ToArray();
        var temporaryFlags = state.TemporaryFlags.ToArray();
        var portalFlags = host.Portals.Select(portal => portal.Flags).ToArray();
        int cellWrites = 0;
        Assert.IsType<CellStore>(arc.Proxy.CellMutator).CellsMutated += indices => cellWrites += indices.Count;
        Assert.All(new[] { 9, 19, 24 }, record => Assert.Null(arc.EntityByRecord(record)));
        List<byte[]>? frames = continueToSign ? [SampleFrame()] : null;
        arc.OnFrame = () =>
        {
            Assert.False(WarpDirector.Instance.HasPendingArrival);
            Assert.False(WarpDirector.Instance.IsTransitionInProgress);
            foreach (var actor in arc.Entities)
            {
                if (known.Add(actor))
                {
                    births.Add((arc.Frame, actor.EntityRefId));
                }
            }

            foreach (var slot in effects.ActiveSlots)
            {
                if (knownEffects.Add((slot.Index, slot.Generation)))
                {
                    newEffects.Add((arc.Frame, slot.RecordIndex, slot.TargetEffect));
                }
            }

            if (frames is not null)
            {
                Assert.True(hero.XCollisionEntity is null || hero.XCollisionEntity == sign);
                Assert.True(state.InteractLatchEntity is null || state.InteractLatchEntity == sign);
                Assert.True(host.ActiveCollisionEntity is null || host.ActiveCollisionEntity == sign);
                Assert.DoesNotContain(arc.Entities, actor => actor != sign && actor.MapEventProgramId == F);
                Assert.Equal(serial + (arc.Frame > contactTick ? 1 : 0), director.OpenSerial);
                frames.Add(SampleFrame());
            }
        };

        var approach = new List<double>();
        arc.HoldDirections(PadState.Up);
        WalkUntilStop(prefixBudget);
        Assert.Equal(prefixBudget, arc.Frame);
        Assert.Equal(new[] { 703.1875, 702.375, 701.5625, 700.75, 699.9375, 699.125, 698.3125 }, approach);
        Assert.Equal(0x08u, hero.CombinedVramFlagsOR & 0x08);
        Assert.Null(hero.XCollisionEntity);
        Assert.Null(controller.LastContact.H1Obstacle);
        Assert.Null(controller.LastContact.H2Obstacle);
        Assert.False(controller.LastContact.H1Curtailed);
        Assert.False(controller.LastContact.H2Curtailed);
        Assert.Null(state.InteractLatchEntity);
        Assert.False(director.IsOpen);
        Assert.Equal(serial, director.OpenSerial);
        Assert.Equal(0u, state.PlayerControlFlags);
        Assert.Equal((0u, 0u, 0x02u), (sign.CurrentDirection, sign.TargetDirection,
            ScriptHelper.GetDirectionToTarget(hero.PosX - sign.PosX, hero.PosY - sign.PosY)));
        Assert.DoesNotContain(arc.Trace, step => step.Slot == F);
        if (continueToSign)
        {
            double prefixY = Position(hero).Y;
            Assert.Equal(695.0625, prefixY - (extraBudget - 1) * maxNorth);
            Assert.Equal(sweepEnd, prefixY - extraBudget * maxNorth);
            AssertSweep((float)prefixY);
            WalkUntilStop(extraBudget);
            arc.ReleaseDirections();
            int contact = arc.Frame;
            Assert.Equal(approachBudget, contact);
            Assert.Equal(new[] { 697.5, 696.6875, 695.875, 695.0625, 695 }, approach.Skip(prefixBudget));
            Assert.Same(sign, hero.XCollisionEntity);
            Assert.Same(sign.OwnerEntity, controller.LastContact.H2Obstacle);
            Assert.Null(controller.LastContact.H1Obstacle);
            Assert.True(controller.LastContact.H2Curtailed);
            Assert.False(controller.LastContact.H1Curtailed);
            Assert.Equal((-maxNorth, -0.0625f),
                (controller.LastContact.RequestedH2Amount, controller.LastContact.ActualH2Amount));
            Assert.Null(state.InteractLatchEntity);
            Assert.False(director.IsOpen);
            Assert.Equal(0u, state.PlayerControlFlags);
            Assert.Equal((0u, 0u, 0x02u), (sign.CurrentDirection, sign.TargetDirection,
                ScriptHelper.GetDirectionToTarget(hero.PosX - sign.PosX, hero.PosY - sign.PosY)));
            Assert.DoesNotContain(arc.Trace, step => step.Slot == F);

            var shared = Assert.IsType<DialogueAsset>(arc.Runner.SharedDialogueAsset);
            Assert.True(shared.TryGetLineText("line:Shared_S027_p0", out var rawPage));
            var page = DialogueCapturePresenter.ToFont3Text(YarnLineTextParser.Parse(rawPage));
            Assert.False(string.IsNullOrEmpty(page));
            arc.Press(PadState.Square);
            Assert.Equal(13, arc.Frame);
            Assert.Same(sign, state.InteractLatchEntity);
            Assert.Equal(F, sign.MapEventProgramId);
            Assert.True(director.IsOpen);
            Assert.Equal(serial + 1, director.OpenSerial);
            Assert.Equal(page, director.CurrentLineForTests?.Text);
            Assert.Equal(Control.MenuOpen, state.PlayerControlFlags);
            Assert.Equal(0u, state.PlayerControlFlags & Control.MessageBox);
            Assert.Equal((0u, 0u), (sign.CurrentDirection, sign.TargetDirection));

            int closeDeadline = arc.Frame + dialogueBudget;
            arc.RunUntilPressingTheButtonOnEveryDialogueFrame(
                () => !director.IsOpen || arc.Frame >= closeDeadline, "the sign 21 menu closes from the pad");
            Assert.False(director.IsOpen, arc.StuckMessage("the sign 21 menu closes within its page budget"));
            Assert.Equal(112, arc.Frame);
            Assert.Equal((x, flushY, z), Position(hero));
            Assert.Equal(0u, state.PlayerControlFlags);
            Assert.Same(sign, state.InteractLatchEntity);
            arc.OneFrame();
            Assert.Equal((x, flushY, z), Position(hero));
            Assert.Equal(0u, state.PlayerControlFlags);
            arc.Press(PadState.Down);
            Assert.Equal(114, arc.Frame);
            Assert.Equal((1014d, 695.8125d, 16d), Position(hero));
            Assert.Null(hero.XCollisionEntity);
            Assert.Null(state.InteractLatchEntity);
            Assert.False(director.IsOpen);
            Assert.Equal(serial + 1, director.OpenSerial);
            Assert.Equal(0u, state.PlayerControlFlags);
            Assert.Equal((0u, 0u), (sign.CurrentDirection, sign.TargetDirection));
        }
        else
        {
            arc.ReleaseDirections();
        }

        Assert.DoesNotContain(arc.Trace, step => step.Slot == A);
        Assert.Equal(new[] { 84, 88, 228, 608, 700, 756, 880, 1004, 1096, 1280 }, Roots(B));
        AssertPath(B, 84, 84, 85);
        AssertPath(B, 88, 88, 91, 96, 99, 102, 105, 108, 111, 113, 120, 132, 139, 151, 158, 170, 177, 189, 211, 214,
            217, 220, 223, 226, 192, 195, 197, 204);
        AssertPath(B, 228, 228, 230, 235, 240, 245, 247);
        AssertPath(B, 608, 608, 698);
        AssertPath(B, 700, 700, 705, 710, 712, 752);
        AssertPath(B, 756, 756, 758, 765, 793, 800, 803, 806, 808, 784, 789, 861);
        AssertPath(B, 880, 880, 882, 889, 917, 924, 927, 930, 932, 935, 940, 985);
        AssertPath(B, 1004, 1004, 1007, 1012, 1015, 1018, 1021, 1023, 1030, 1042, 1049, 1061, 1083, 1086, 1089,
            1092, 1064, 1067, 1069, 1076);
        AssertPath(B, 1096, 1096, 1098, 1103, 1108, 1113, 1115);
        AssertPath(B, 1280, 1280, 1287);
        Assert.Equal(new[] { 1372 }, Roots(C));
        AssertPath(C, 1372, 1372, 1373, 1374, 1378, 1388);
        Assert.Empty(births);
        Assert.All(new[] { 9, 19, 24 }, record => Assert.Null(arc.EntityByRecord(record)));
        Assert.Contains(arc.Trace, step => step is { Frame: 0, Slot: B, Pc: 710, Opcode: 0x90 });
        Assert.Equal(new[] { (1, 0, 0) }, newEffects);
        Assert.Equal(0, cellWrites);
        foreach (int flag in new[] { 0x02bc, 0x0582 })
        {
            uint bit = 1u << (flag & 31);
            Assert.Equal(0u, gameFlags[flag >> 5] & bit);
            gameFlags[flag >> 5] |= bit;
        }

        Assert.Equal(gameFlags, state.GameFlags);
        Assert.Equal(temporaryFlags, state.TemporaryFlags);
        Assert.Equal(portalFlags, host.Portals.Select(portal => portal.Flags));
        IEnumerable<(int Frame, int Pc, int Opcode, int Sound)> expectedAudio =
        [
            (0, 88, 0xbd, 0xd8), (0, 91, 0xbf, 0xd8), (0, 1004, 0xbd, 0xe9), (0, 1007, 0xbf, 0xe9),
            (2, 230, 0xbf, 0xd8), (2, 803, 0xbd, 0x9a), (2, 784, 0xbf, 0x9a), (2, 927, 0xbd, 0x9b),
            (2, 935, 0xbf, 0x9b), (2, 1098, 0xbf, 0xe9), (4, 230, 0xbf, 0xd8), (4, 1098, 0xbf, 0xe9),
            (6, 230, 0xbf, 0xd8), (6, 1098, 0xbf, 0xe9)
        ];
        if (continueToSign)
        {
            expectedAudio = expectedAudio.Concat(
            [
                (8, 230, 0xbf, 0xd8), (8, 1098, 0xbf, 0xe9), (10, 230, 0xbf, 0xd8), (10, 1098, 0xbf, 0xe9),
                (12, 230, 0xbf, 0xd8), (12, 1098, 0xbf, 0xe9), (112, 230, 0xbf, 0xd8), (112, 1098, 0xbf, 0xe9)
            ]);
        }

        Assert.Equal(expectedAudio, arc.Trace.Where(step => step.Kind == EventTraceKind.Degraded).Select(step =>
            (step.Frame, step.Pc, (int)step.Opcode, document.Codes[step.Pc + 1] | (document.Codes[step.Pc + 2] << 8))));
        Assert.Empty(arc.SkippedOrExceeded);

        if (frames is not null)
        {
            ArcInstruction[] legacyTake =
            [
                new(contactTick, F, signPc, signPc, 0x0d, EventTraceKind.Implemented),
                new(contactTick, F, signPc, signPc + 3, 0xff, EventTraceKind.End)
            ];
            var executedF = arc.Trace.Where(step => step.Slot == F);
            if (expectNative)
            {
                Assert.Empty(executedF);
            }
            else
            {
                Assert.Equal(legacyTake, executedF);
            }

            Assert.Equal(115, frames.Count);
            var normalizedTrace = arc.Trace.Where(step => !legacyTake.Contains(step)).ToArray();
            output.WriteLine($"Compared {frames.Count} samples and {normalizedTrace.Length} ordered instructions.");
            output.WriteLine($"map8-sign21-frames={Digest(frames)}");
            output.WriteLine($"map8-sign21-trace={Digest(normalizedTrace)}");
        }

        byte[] SampleFrame()
        {
            var motion = controller.LastContact;
            return JsonSerializer.SerializeToUtf8Bytes(new
            {
                arc.Frame,
                state.PlayerStats.Hp,
                Latch = state.InteractLatchEntity?.EntityRefId,
                LatchTarget = new { state.InteractLatchEntityX, state.InteractLatchEntityY, state.InteractLatchEntityZ },
                LatchPlayer = new { state.InteractLatchPlayerX, state.InteractLatchPlayerY, state.InteractLatchPlayerZ },
                state.InteractLatchFacing,
                state.InteractLatchDirection,
                ActiveCollision = host.ActiveCollisionEntity?.EntityRefId,
                state.PlayerControlFlags,
                director.IsOpen,
                Opens = director.OpenSerial - serial,
                Page = director.CurrentLineForTests?.Text,
                director.Box.IsWaitingForPress,
                director.Box.IsSliding,
                state.GameFlags,
                state.TemporaryFlags,
                PortalFlags = host.Portals.Select(portal => portal.Flags).ToArray(),
                CellWrites = cellWrites,
                WarpDirector.Instance.HasPendingArrival,
                WarpDirector.Instance.IsTransitionInProgress,
                Births = births.Select(birth => new { birth.Sample, birth.Record }).ToArray(),
                Actors = arc.Entities.Select(actor => new
                {
                    actor.EntityRefId, actor.Status, actor.PosX, actor.PosY, actor.PosZ, actor.FloorHeight,
                    actor.Flags, actor.TargetAnimationId, actor.CurrentDirection, actor.TargetDirection,
                    actor.MapEventProgramId, Contact = actor.XCollisionEntity?.EntityRefId, actor.EntityBlockCount
                }).ToArray(),
                hero.CombinedVramFlagsOR,
                hero.ForceX,
                hero.ForceY,
                controller.Settings.WalkabilityMask,
                EffectBirths = newEffects.Select(effect => new { effect.Sample, effect.Record, effect.Id }).ToArray(),
                Effects = effects.ActiveSlots.Select(slot => new
                {
                    slot.Index, slot.Generation, slot.RecordIndex, slot.Mode, slot.TargetMapTable,
                    slot.TargetEffect, slot.TargetAnimation, slot.CurrentAnimation, slot.CurrentImageSetIndex,
                    slot.X, slot.Y, slot.Z, slot.ForceX, slot.ForceY, slot.ForceZ, slot.Destroying
                }).ToArray(),
                motion.RequestedH1Amount,
                motion.RequestedH2Amount,
                motion.ActualH1Amount,
                motion.ActualH2Amount,
                motion.H1Curtailed,
                motion.H2Curtailed,
                H1Obstacle = (motion.H1Obstacle?.GameplayProxy as EntityScriptProxy)?.EntityRefId,
                H2Obstacle = (motion.H2Obstacle?.GameplayProxy as EntityScriptProxy)?.EntityRefId
            });
        }

        void AssertSweep(float fromY)
        {
            Assert.Equal((1020d, 680d, 16d), Position(sign));
            Assert.Contains(sign, host.Collidables);
            Assert.Equal(flushY, (sign.PosY + sign.ModY + sign.Height + 1 - hero.ModY) / (float)one);
            Assert.Equal(mask, controller.Settings.WalkabilityMask);
            Assert.False(probe.TryFindObstacle(arc.HeroEntity, new Vector3(x, fromY, z), out _));
            Assert.False(probe.TryFindObstacle(arc.HeroEntity, new Vector3(x, flushY, z), out _));
            Assert.True(probe.TryFindObstacle(arc.HeroEntity, new Vector3(x, MathF.BitDecrement(flushY), z), out var first));
            Assert.Same(sign.OwnerEntity, first);
            if (continueToSign)
            {
                Assert.True(probe.TryFindObstacle(arc.HeroEntity, new Vector3(x, sweepEnd, z), out var last));
                Assert.Same(sign.OwnerEntity, last);
            }
            else
            {
                Assert.False(probe.TryFindObstacle(arc.HeroEntity, new Vector3(x, sweepEnd, z), out _));
            }

            foreach (var actor in host.Collidables.Where(actor => actor != hero && (!continueToSign || actor != sign)))
            {
                Assert.False(Overlaps(actor.PosX + actor.ModX, actor.Width + 1, 1004 * one, 1025 * one)
                    && Overlaps(actor.PosY + actor.ModY, actor.Height + 1, (int)((sweepEnd - 7) * one), (int)((fromY + 8) * one))
                    && Overlaps(actor.PosZ + actor.ModZ, actor.Depth + 1, 16 * one, 48 * one));
            }

            for (int px = 1004; px <= 1025; px++)
            for (int py = (int)(sweepEnd - 7); py <= (int)(fromY + 8); py++)
            {
                var point = new Vector3(px, py, z + controller.Settings.StepHeight);
                Assert.True(field.TrySampleGround(point, float.MaxValue, mask, out var sample));
                Assert.True(sample.IsWalkable, $"terrain ({px}, {py}) is blocked");
                Assert.Equal(16f, sample.GroundHeight);
                Assert.Equal(0x18, field.SampleRawWalkability(point));
                Assert.Equal(0x06, field.SampleGroundProperty(point));
            }
        }

        void WalkUntilStop(int ticks)
        {
            for (int tick = 0; tick < ticks && Position(hero).Y - maxNorth >= sweepEnd; tick++)
            {
                if (arc.Frame != 0)
                {
                    Assert.Equal(0x08u, hero.CombinedVramFlagsOR & 0x08);
                }

                Assert.Equal(mask, controller.Settings.WalkabilityMask);
                Assert.Equal(0, PlayerManager.BootsLevelOf(state));
                Assert.Null(hero.RidingEntity);
                Assert.Null(hero.PlatformEntity);
                Assert.Equal((0, 0, 0), (hero.PreviousAdjustedForceX, hero.PreviousAdjustedForceY, hero.TileAttributes & 0xf));
                arc.OneFrame();
                var motion = controller.LastContact;
                Assert.Equal((x, z), (Position(hero).X, Position(hero).Z));
                Assert.Equal(0f, motion.RequestedH1Amount);
                Assert.InRange(motion.RequestedH2Amount, -maxNorth, 0f);
                Assert.InRange(Position(hero).Y, sweepEnd, startY);
                approach.Add(Position(hero).Y);
                Assert.Null(state.InteractLatchEntity);
                if (hero.XCollisionEntity is not null || motion.H1Curtailed || motion.H2Curtailed
                    || director.IsOpen || state.PlayerControlFlags != 0)
                {
                    break;
                }

                Assert.Equal((-maxNorth, -maxNorth), (motion.RequestedH2Amount, motion.ActualH2Amount));
            }
        }

        IEnumerable<int> Roots(int slot) => arc.Trace.Where(step => step.Slot == slot).Select(step => step.ProgramStart).Distinct();

        void AssertPath(int slot, int rootPc, params int[] pcs) =>
            Assert.Equal(pcs, arc.Trace.Where(step => step.Slot == slot && step.ProgramStart == rootPc)
                .Select(step => step.Pc).Distinct());
    }

    private sealed record Replay(ArcInstruction[] Trace, IReadOnlyList<byte[]> Frames);

    private static string Digest<T>(T value) =>
        Convert.ToHexString(SHA256.HashData(JsonSerializer.SerializeToUtf8Bytes(value)));

    private static bool Overlaps(int min, int size, int sweepMin, int sweepMax) =>
        min < sweepMax && min + size > sweepMin;

    private static (double X, double Y, double Z) Position(EntityScriptProxy entity) =>
        (entity.PosX / 65536d, entity.PosY / 65536d, entity.PosZ / 65536d);
}
