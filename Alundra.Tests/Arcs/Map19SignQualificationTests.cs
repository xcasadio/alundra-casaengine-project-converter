#nullable enable
using System;
using System.Collections.Generic;
using System.Linq;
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
using Control = Alundra.Session.GameState.PlayerControlBits;

namespace Alundra.Tests.Arcs;

[Collection(MusicPlayerSingletonCollection.Name)]
public sealed class Map19SignQualificationTests
{
    private const int SignPc = 1308;
    private const int Sign20Pc = 1312;
    private const int Sign20ContactSample = 7;

    [Fact]
    public void Map19Sign19BoundedSouthApproachStopsShortWithoutBoots()
    {
        const int A = ScriptHelper.ProgramALoad, B = ScriptHelper.ProgramBMap, C = ScriptHelper.ProgramCTick,
            F = ScriptHelper.ProgramFInteract;
        const int record = 19, program = 129, pc = 1308, one = 1 << 16;
        const int x = 70, startY = 320, z = 64, budget = 7;
        var export = DialogueTestAssets.FindExportRoot();
        var (document, _) = DialogueTestAssets.LoadExportedMap(export, 19);
        Assert.Equal(pc, document.EventCodesFTable[program & 0x7f]);
        Assert.Equal(new[] { 0x0d, 0x2b, 0, 0xff }, document.Codes[pc..(pc + 4)]);

        using var arc = new ArcRun(new ArcSpec("Map19-SouthSign19", "Overworld", "Overworld 4,2-19", [],
            0, 0, 0, budget, RealController: true, Prefabs: true,
            Arrival: new ArcArrival(x * one, startY * one, z * one, GameState.ResetAnimationId, 0)),
            beforeInitialize: world =>
                world.Game!.AssetContentManager.RegisterAssetLoader(typeof(TileSetData), new AssetLoader<TileSetData>()),
            exportRoot: export);
        var hero = arc.Hero;
        var sign = Assert.IsType<EntityScriptProxy>(arc.EntityByRecord(record));
        var block = Assert.IsType<EntityScriptProxy>(arc.EntityByRecord(21));
        var host = (IScriptHost)arc.Proxy;
        var controller = Assert.IsType<CharacterControllerComponent>(hero.Controller);
        var director = DialogueDirector.Instance;
        var state = ArcRun.State;
        long serial = director.OpenSerial;
        Assert.Equal((x, startY, z), Position(hero));
        Assert.Equal((72d, 296d, 64d), Position(sign));
        Assert.Equal((program, EntityStatus.Loaded), (sign.ProgramIndexes[F], sign.Status));
        Assert.Contains(sign, host.Collidables);
        Assert.False(IsLocked());
        Assert.Null(state.InteractLatchEntity);
        Assert.Null(hero.XCollisionEntity);
        Assert.Equal(0, PlayerManager.BootsLevelOf(state));
        Assert.Equal((0, 0), (hero.ForceX, hero.ForceY));
        Assert.Equal(EntityStatus.Loaded, block.Status);
        AssertBlock();

        var heroBox = Bounds(hero);
        Assert.Equal((60d, 313d, 64d, 81d, 328d, 96d), heroBox);
        Assert.Equal((62d, 290d, 64d, 82d, 304d, 92d), Bounds(sign));
        var collider = Assert.IsType<CollisionComponent>(arc.HeroEntity.GetComponent<CollisionComponent>());
        var fixture = Assert.Single(collider.Fixtures);
        var root = Assert.IsAssignableFrom<SceneComponent>(arc.HeroEntity.RootComponent);
        Assert.Equal(new Vector3(21, 15, 32), Assert.IsType<Box>(fixture.Shape).Size);
        Assert.Equal(new Vector3(0.5f, 0.5f, 16), collider.Position - root.Position + fixture.LocalPosition);

        var field = Assert.IsType<CellsCollisionField>(arc.RealWorld?.CollisionField);
        uint mask = controller.Settings.WalkabilityMask;
        Assert.Equal(0x10041u, mask);
        Assert.Equal(3f, controller.Settings.StepHeight);
        Assert.Equal((0, 0u), (hero.Slope_18c, hero.CombinedVramFlagsOR));
        uint surfaceFlags = 0;
        uint slope = 0xe00;
        foreach (int cornerX in new[] { (int)heroBox.X0, (int)heroBox.X1 - 1 })
        foreach (int cornerY in new[] { (int)heroBox.Y0, (int)heroBox.Y1 - 1 })
        {
            TerrainProbe.ProbeVramFlagsCorner(field, cornerX, cornerY, hero.PosZ + hero.ModZ, out uint flags);
            TerrainProbe.ProbeSlopeCorner(field, cornerX, cornerY, hero.PosZ + hero.ModZ, ref slope);
            surfaceFlags |= flags;
        }
        Assert.Equal((0x0618u, 3u), (surfaceFlags, slope >> 9));

        int north = (int)AnimationTables.DirectionByButtons[(int)(PadState.Up >> 12)];
        var walk = Assert.IsAssignableFrom<IReadOnlyDictionary<int, AnimSetEntry>>(hero.AnimSetsByAnim)[1];
        Assert.Equal(0, AnimationTables.OffsetXList[north]);
        Assert.Equal(1, walk.Acceleration & 0xf);
        int fullForce = AnimationTables.OffsetYList[north] * walk.Speed;
        // The sampled 0x08 bit halves the target force without boots, not the acceleration step.
        int slowedForce = fullForce >> 1;
        float speed = -slowedForce / (float)one;
        float flushY = (float)(Bounds(sign).Y1 - (heroBox.Y0 - startY));
        float sweepEnd = startY - budget * speed;
        double northEdge = heroBox.Y0 - (startY - sweepEnd);
        Assert.Equal((1.625f, 0.8125f, 311f, 314.3125f, 307.3125d),
            (-fullForce / (float)one, speed, flushY, sweepEnd, northEdge));
        Assert.Equal(12, (int)MathF.Ceiling((startY - flushY) / speed));
        AssertSweepClear(heroBox.Y0 - (startY - flushY), heroBox.Y1);

        var probe = Assert.IsType<MovementObstacleProbe>(arc.RealWorld?.MovementObstacleProbe);
        Assert.False(probe.TryFindObstacle(arc.HeroEntity, new Vector3(x, startY, z), out _));
        Assert.False(probe.TryFindObstacle(arc.HeroEntity, new Vector3(x, sweepEnd, z), out _));
        Assert.False(probe.TryFindObstacle(arc.HeroEntity, new Vector3(x, flushY, z), out _));
        Assert.True(probe.TryFindObstacle(arc.HeroEntity, new Vector3(x, MathF.BitDecrement(flushY), z), out var first));
        Assert.Same(sign.OwnerEntity, first);

        var known = arc.Entities.ToHashSet();
        var effects = Assert.IsType<EffectStage>(arc.Proxy.EffectStage).Reservoir;
        Assert.Empty(effects.ActiveSlots);
        var cells = Assert.IsType<CellStore>(arc.Proxy.CellMutator);
        var cellWrites = new List<int>();
        cells.CellsMutated += cellWrites.AddRange;
        var gameFlags = state.GameFlags.ToArray();
        var temporaryFlags = state.TemporaryFlags.ToArray();
        var portalFlags = host.Portals.Select(portal => portal.Flags).ToArray();
        var approach = new List<double>();

        arc.HoldDirections(PadState.Up);
        while (arc.Frame < budget)
        {
            Assert.Equal(mask, controller.Settings.WalkabilityMask);
            Assert.Null(hero.RidingEntity);
            Assert.Null(hero.PlatformEntity);
            Assert.Equal((0, 0), (hero.PreviousAdjustedForceX, hero.PreviousAdjustedForceY));
            if (arc.Frame > 0)
            {
                AssertSweepClear(northEdge, Bounds(hero).Y1);
            }

            arc.OneFrame();
            var motion = controller.LastContact;
            approach.Add(Position(hero).Y);
            Assert.Equal((x, z), (Position(hero).X, Position(hero).Z));
            Assert.Equal((0f, 0f, -speed, -speed),
                (motion.RequestedH1Amount, motion.ActualH1Amount, motion.RequestedH2Amount, motion.ActualH2Amount));
            Assert.Equal((3, 0x0618u), (hero.Slope_18c, hero.CombinedVramFlagsOR));
            Assert.Equal(0, PlayerManager.BootsLevelOf(state));
            Assert.DoesNotContain(arc.Entities, actor => !known.Contains(actor));
            Assert.Empty(effects.ActiveSlots);
            Assert.Null(state.InteractLatchEntity);
            Assert.Equal(serial, director.OpenSerial);
            Assert.Equal(EntityStatus.Normal, block.Status);
            AssertBlock();
            if (IsLocked() || hero.XCollisionEntity is not null || host.ActiveCollisionEntity is not null
                || motion.H1Obstacle is not null || motion.H2Obstacle is not null || motion.H1Curtailed || motion.H2Curtailed)
            {
                break;
            }
        }
        arc.ReleaseDirections();

        Assert.Equal(budget, arc.Frame);
        Assert.Equal(new[] { 319.1875, 318.375, 317.5625, 316.75, 315.9375, 315.125, 314.3125 }, approach);
        Assert.Equal(3.3125d, Position(hero).Y - flushY);
        Assert.False(IsLocked());
        Assert.Null(hero.XCollisionEntity);
        Assert.Null(host.ActiveCollisionEntity);
        var finalMotion = controller.LastContact;
        Assert.Null(finalMotion.H1Obstacle);
        Assert.Null(finalMotion.H2Obstacle);
        Assert.False(finalMotion.H1Curtailed);
        Assert.False(finalMotion.H2Curtailed);

        Assert.Equal(236, arc.Trace.Count);
        Assert.Empty(Roots(A));
        Assert.Equal(new[] { 128, 152, 176, 252, 256, 276, 300, 324, 368, 452, 468, 608, 988, 1044 }, Roots(B));
        Assert.Equal(new[] { 1188, 1220, 1252 }, Roots(C));
        Assert.DoesNotContain(arc.Trace, step => step.Slot == F || step.Opcode is 0x2d or 0x8a or 0x8b or 0x90 or 0xa2 or 0xa3);
        Assert.Empty(cellWrites);
        const int flag = 0x02bc;
        uint bit = 1u << (flag & 31);
        Assert.Equal(0u, gameFlags[flag >> 5] & bit);
        gameFlags[flag >> 5] |= bit;
        Assert.Equal(gameFlags, state.GameFlags);
        Assert.Equal(temporaryFlags, state.TemporaryFlags);
        Assert.Equal(portalFlags, host.Portals.Select(portal => portal.Flags));
        Assert.Equal(new[] { (0, 476, 0x05), (2, 591, 0x06), (2, 572, 0x05) },
            arc.Trace.Where(step => step.Slot == B && (step.Opcode is 0x05 or 0x06) && ReadWord(step.Pc + 1) == flag)
                .Select(step => (step.Frame, step.Pc, step.Opcode)));

        var audio = arc.Trace.Where(step => step.Opcode is 0x12 or 0x75 or 0xa5 or 0xa6 or 0xa7
            or 0xab or 0xbd or 0xbe or 0xbf).ToArray();
        Assert.Equal(new[] { (0, 252, 0xbd, 0x39, -1), (0, 468, 0xbd, 0xd8, -1), (0, 471, 0xbf, 0xd8, 0),
            (2, 610, 0xbf, 0xd8, 0), (4, 610, 0xbf, 0xd8, 0), (6, 610, 0xbf, 0xd8, 0) },
            audio.Select(step => (step.Frame, step.Pc, step.Opcode, ReadWord(step.Pc + 1),
                step.Opcode == 0xbf ? ReadWord(step.Pc + 3) : -1)));
        Assert.Equal(audio, arc.Trace.Where(step => step.Kind == EventTraceKind.Degraded));
        Assert.Empty(arc.SkippedOrExceeded);

        int ReadWord(int index) => document.Codes[index] | (document.Codes[index + 1] << 8);

        IEnumerable<int> Roots(int slot) => arc.Trace.Where(step => step.Slot == slot).Select(step => step.ProgramStart).Distinct();

        bool IsLocked() => director.IsOpen || state.PlayerControlFlags != 0
            || WarpDirector.Instance.HasPendingArrival || WarpDirector.Instance.IsTransitionInProgress;

        void AssertBlock()
        {
            Assert.Equal((108d, 280d, 80d), Position(block));
            Assert.Equal((96d, 272d, 80d, 120d, 288d, 96d), Bounds(block));
            Assert.Contains(block, host.Collidables);
        }

        void AssertSweepClear(double north, double south)
        {
            for (int px = (int)heroBox.X0; px < heroBox.X1; px++)
            for (int py = (int)north; py <= south; py++)
            {
                var point = new Vector3(px, py, z + controller.Settings.StepHeight);
                Assert.True(field.TrySampleGround(point, float.MaxValue, mask, out var sample));
                Assert.True(sample.IsWalkable, $"terrain ({px}, {py}) is blocked");
                Assert.Equal((64f, Vector3.UnitZ, 4, 0x18, 0x06), (sample.GroundHeight, sample.Normal,
                    field.SampleRawCellHeight(point), field.SampleRawWalkability(point), field.SampleGroundProperty(point)));
            }
            foreach (var actor in host.Collidables.Where(actor => actor != hero && actor != sign))
            {
                var other = Bounds(actor);
                Assert.False(other.X0 < heroBox.X1 && other.X1 > heroBox.X0
                    && other.Y0 < south && other.Y1 > north && other.Z0 < heroBox.Z1 && other.Z1 > heroBox.Z0,
                    $"record {actor.EntityRefId} overlaps the swept footprint");
            }
        }
    }

    [Fact]
    public void Map19Sign19BoundedTwelveStepApproach()
    {
        var native = ReplaySign19();
        var legacy = ReplaySign19(native: false);

        const int F = ScriptHelper.ProgramFInteract;
        ArcInstruction[] legacyTake =
        [
            new(12, F, SignPc, SignPc, 0x0d, EventTraceKind.Implemented),
            new(12, F, SignPc, SignPc + 3, 0xff, EventTraceKind.End)
        ];
        Assert.Equal(legacyTake, legacy.Trace.Where(step => step.Slot == F));
        Assert.DoesNotContain(native.Trace, step => step.Slot == F);

        Assert.Equal(523, native.Trace.Length);
        Assert.Equal(legacy.Trace.Where(step => !legacyTake.Contains(step)), native.Trace);
        Assert.Equal(114, native.Frames.Count);
        Assert.Equal(native.Frames.Count, legacy.Frames.Count);
        for (int sample = 0; sample < native.Frames.Count; sample++)
        {
            Assert.True(legacy.Frames[sample].AsSpan().SequenceEqual(native.Frames[sample]),
                $"Native and legacy state diverged at sample {sample}.");
        }
    }

    private static Replay ReplaySign19(bool native = true)
    {
        const int A = ScriptHelper.ProgramALoad, B = ScriptHelper.ProgramBMap, C = ScriptHelper.ProgramCTick,
            F = ScriptHelper.ProgramFInteract;
        const int record = 19, program = 129;
        const int one = 1 << 16, x = 70, startY = 320, z = 64;
        const int shortBudget = 7, extraBudget = 5, approachBudget = shortBudget + extraBudget, dialogueBudget = 600;
        var frames = new List<byte[]>();
        var export = DialogueTestAssets.FindExportRoot();
        var (document, _) = DialogueTestAssets.LoadExportedMap(export, 19);
        Assert.Equal(SignPc, document.EventCodesFTable[program & 0x7f]);
        Assert.Equal(new[] { 0x0d, 0x2b, 0, 0xff }, document.Codes[SignPc..(SignPc + 4)]);

        using var arc = new ArcRun(new ArcSpec("Map19-SouthSign19Extended", "Overworld", "Overworld 4,2-19", [],
            0, 0, 0, approachBudget + dialogueBudget + 3, RealController: true, Prefabs: true,
            Arrival: new ArcArrival(x * one, startY * one, z * one, GameState.ResetAnimationId, 0)),
            beforeInitialize: world =>
                world.Game!.AssetContentManager.RegisterAssetLoader(typeof(TileSetData), new AssetLoader<TileSetData>()),
            exportRoot: export);
        if (!native)
        {
            arc.ConfigureImmediateDialogueDispatch(native: false);
        }

        var hero = arc.Hero;
        var sign = Assert.IsType<EntityScriptProxy>(arc.EntityByRecord(record));
        var block = Assert.IsType<EntityScriptProxy>(arc.EntityByRecord(21));
        var host = (IScriptHost)arc.Proxy;
        var controller = Assert.IsType<CharacterControllerComponent>(hero.Controller);
        var director = DialogueDirector.Instance;
        var state = ArcRun.State;
        long serial = director.OpenSerial;
        Assert.Equal((x, startY, z), Position(hero));
        var heroBox = Bounds(hero);
        Assert.Equal((60d, 313d, 64d, 81d, 328d, 96d), heroBox);
        Assert.Equal((62d, 290d, 64d, 82d, 304d, 92d), Bounds(sign));
        Assert.Equal((program, EntityStatus.Loaded, uint.MaxValue, 0u),
            (sign.ProgramIndexes[F], sign.Status, sign.CurrentDirection, sign.TargetDirection));
        Assert.Contains(sign, host.Collidables);
        Assert.Equal((96d, 272d, 80d, 120d, 288d, 96d), Bounds(block));
        Assert.Contains(block, host.Collidables);
        Assert.False(IsLocked());
        Assert.Null(state.InteractLatchEntity);
        Assert.Null(hero.XCollisionEntity);
        Assert.Equal(0, PlayerManager.BootsLevelOf(state));
        Assert.Equal((0, 0), (hero.ForceX, hero.ForceY));
        uint mask = controller.Settings.WalkabilityMask;
        var field = Assert.IsType<CellsCollisionField>(arc.RealWorld?.CollisionField);
        Assert.Equal(0x10041u, mask);
        Assert.Equal(3f, controller.Settings.StepHeight);

        int north = (int)AnimationTables.DirectionByButtons[(int)(PadState.Up >> 12)];
        var walk = Assert.IsAssignableFrom<IReadOnlyDictionary<int, AnimSetEntry>>(hero.AnimSetsByAnim)[1];
        Assert.Equal(1, walk.Acceleration & 0xf);
        var speed = -((AnimationTables.OffsetYList[north] * walk.Speed) >> 1) / (float)one;
        float flushY = (float)(Bounds(sign).Y1 - (heroBox.Y0 - startY));
        float sweepEnd = startY - approachBudget * speed;
        double northEdge = heroBox.Y0 - (startY - sweepEnd);
        Assert.Equal((0.8125f, 311f, 310.25f, 303.25d), (speed, flushY, sweepEnd, northEdge));
        AssertSweepClear(heroBox.Y1);
        var probe = Assert.IsType<MovementObstacleProbe>(arc.RealWorld?.MovementObstacleProbe);
        Assert.False(probe.TryFindObstacle(arc.HeroEntity, new Vector3(x, startY, z), out _));
        Assert.False(probe.TryFindObstacle(arc.HeroEntity, new Vector3(x, flushY, z), out _));
        Assert.True(probe.TryFindObstacle(arc.HeroEntity, new Vector3(x, sweepEnd, z), out var obstacleAtEnd));
        Assert.Same(sign.OwnerEntity, obstacleAtEnd);

        var known = arc.Entities.ToHashSet();
        var effects = Assert.IsType<EffectStage>(arc.Proxy.EffectStage).Reservoir;
        var cells = Assert.IsType<CellStore>(arc.Proxy.CellMutator);
        var cellWrites = new List<int>();
        cells.CellsMutated += cellWrites.AddRange;
        var gameFlags = state.GameFlags.ToArray();
        var temporaryFlags = state.TemporaryFlags.ToArray();
        var portalFlags = host.Portals.Select(portal => portal.Flags).ToArray();
        Observe();
        arc.OnFrame = Observe;

        var approach = new List<double>();
        arc.HoldDirections(PadState.Up);
        while (arc.Frame < approachBudget)
        {
            Assert.Equal(mask, controller.Settings.WalkabilityMask);
            Assert.Equal(0, PlayerManager.BootsLevelOf(state));
            Assert.Null(hero.RidingEntity);
            Assert.Null(hero.PlatformEntity);
            if (arc.Frame == shortBudget)
            {
                Assert.Equal(3.3125d, Position(hero).Y - flushY);
                AssertSweepClear(Bounds(hero).Y1);
            }

            arc.OneFrame();
            var motion = controller.LastContact;
            approach.Add(Position(hero).Y);
            Assert.Equal((x, z), (Position(hero).X, Position(hero).Z));
            Assert.Equal((0f, 0f, -speed), (motion.RequestedH1Amount, motion.ActualH1Amount, motion.RequestedH2Amount));
            Assert.Equal((3, 0x0618u), (hero.Slope_18c, hero.CombinedVramFlagsOR));
            Assert.Null(state.InteractLatchEntity);
            Assert.Equal(serial, director.OpenSerial);
            if (IsLocked() || hero.XCollisionEntity is not null || host.ActiveCollisionEntity is not null
                || motion.H1Obstacle is not null || motion.H2Obstacle is not null || motion.H1Curtailed || motion.H2Curtailed)
            {
                break;
            }
            Assert.Equal(-speed, motion.ActualH2Amount);
        }
        arc.ReleaseDirections();

        Assert.Equal(approachBudget, arc.Frame);
        Assert.Equal(new[] { 319.1875, 318.375, 317.5625, 316.75, 315.9375, 315.125, 314.3125,
            313.5, 312.6875, 311.875, 311.0625, 311 }, approach);
        Assert.False(IsLocked());
        Assert.True(host.ActiveCollisionEntity is null || host.ActiveCollisionEntity == sign);
        Assert.Same(sign, hero.XCollisionEntity);
        var contact = controller.LastContact;
        Assert.Same(sign.OwnerEntity, contact.H2Obstacle);
        Assert.Null(contact.H1Obstacle);
        Assert.False(contact.H1Curtailed);
        Assert.True(contact.H2Curtailed);
        Assert.Equal(-0.0625f, contact.ActualH2Amount);
        Assert.DoesNotContain(arc.Trace, step => step.Slot == F);
        uint facingHero = ScriptHelper.GetDirectionToTarget(hero.PosX - sign.PosX, hero.PosY - sign.PosY);
        Assert.Equal((0u, 0u, 1u), (sign.CurrentDirection, sign.TargetDirection, facingHero));

        var shared = Assert.IsType<DialogueAsset>(arc.Runner.SharedDialogueAsset);
        Assert.True(shared.TryGetLineText("line:Shared_S043_p0", out var rawPage));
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
        Assert.Equal((0u, 0u), (sign.CurrentDirection, sign.TargetDirection));

        int closeDeadline = arc.Frame + dialogueBudget;
        arc.RunUntilPressingTheButtonOnEveryDialogueFrame(
            () => !director.IsOpen || arc.Frame >= closeDeadline, "the map 19 sign menu closes from the pad");
        Assert.False(IsLocked(), arc.StuckMessage("the map 19 sign menu closes and releases control"));
        Assert.Equal(111, arc.Frame);
        Assert.Same(sign, state.InteractLatchEntity);
        Assert.Equal((x, flushY, z), Position(hero));
        arc.OneFrame();
        Assert.Equal((x, flushY, z), Position(hero));
        Assert.Same(sign, state.InteractLatchEntity);
        Assert.False(IsLocked());
        arc.Press(PadState.Down);
        Assert.Equal(113, arc.Frame);
        Assert.Equal((70d, 311.8125d, 64d), Position(hero));
        Assert.Null(hero.XCollisionEntity);
        Assert.Null(state.InteractLatchEntity);
        Assert.False(IsLocked());
        Assert.Equal((0u, 0u), (sign.CurrentDirection, sign.TargetDirection));
        Assert.Equal(serial + 1, director.OpenSerial);

        Assert.Empty(Roots(A));
        Assert.Equal(new[] { 128, 152, 176, 252, 256, 276, 300, 324, 368, 452, 468, 608, 988, 1044 }, Roots(B));
        Assert.Equal(new[] { 1188, 1220, 1252 }, Roots(C));
        Assert.DoesNotContain(arc.Trace, step => step.Opcode is 0x2d or 0x8a or 0x8b or 0x90 or 0xa2 or 0xa3 or 0x53 or 0xaf);
        Assert.Empty(cellWrites);
        const int flag = 0x02bc;
        uint bit = 1u << (flag & 31);
        Assert.Equal(0u, gameFlags[flag >> 5] & bit);
        gameFlags[flag >> 5] |= bit;
        Assert.Equal(gameFlags, state.GameFlags);
        Assert.Equal(temporaryFlags, state.TemporaryFlags);
        Assert.Equal(portalFlags, host.Portals.Select(portal => portal.Flags));
        Assert.Equal(new[] { (0, 476, 0x05, flag), (0, 479, 0x06, 0x02bd), (0, 482, 0x06, 0x02be),
            (0, 485, 0x06, 0x02bf), (0, 488, 0x06, 0x02c0), (2, 591, 0x06, flag),
            (2, 594, 0x06, 0x02bd), (2, 597, 0x06, 0x02be), (2, 600, 0x06, 0x02bf),
            (2, 603, 0x06, 0x02c0), (2, 572, 0x05, flag) },
            arc.Trace.Where(step => step.Opcode is 0x05 or 0x06)
                .Select(step => (step.Frame, step.Pc, step.Opcode, ReadWord(step.Pc + 1))));

        var audio = arc.Trace.Where(step => step.Opcode is 0x12 or 0x75 or 0xa5 or 0xa6 or 0xa7
            or 0xab or 0xbd or 0xbe or 0xbf).ToArray();
        Assert.Equal(new[] { (0, 252, 0xbd, 0x39, -1), (0, 468, 0xbd, 0xd8, -1), (0, 471, 0xbf, 0xd8, 0),
            (2, 610, 0xbf, 0xd8, 0), (4, 610, 0xbf, 0xd8, 0), (6, 610, 0xbf, 0xd8, 0),
            (8, 610, 0xbf, 0xd8, 0), (10, 610, 0xbf, 0xd8, 0), (12, 610, 0xbf, 0xd8, 0),
            (111, 610, 0xbf, 0xd8, 0) },
            audio.Select(step => (step.Frame, step.Pc, step.Opcode, ReadWord(step.Pc + 1),
                step.Opcode == 0xbf ? ReadWord(step.Pc + 3) : -1)));
        Assert.Equal(audio, arc.Trace.Where(step => step.Kind == EventTraceKind.Degraded));
        Assert.Empty(arc.SkippedOrExceeded);
        return new Replay(arc.Trace.ToArray(), frames);

        int ReadWord(int index) => document.Codes[index] | (document.Codes[index + 1] << 8);

        IEnumerable<int> Roots(int slot) => arc.Trace.Where(step => step.Slot == slot).Select(step => step.ProgramStart).Distinct();

        bool IsLocked() => director.IsOpen || state.PlayerControlFlags != 0
            || WarpDirector.Instance.HasPendingArrival || WarpDirector.Instance.IsTransitionInProgress;

        void Observe()
        {
            Assert.DoesNotContain(arc.Entities, actor => !known.Contains(actor));
            Assert.Empty(effects.ActiveSlots);
            Assert.False(WarpDirector.Instance.HasPendingArrival);
            Assert.False(WarpDirector.Instance.IsTransitionInProgress);
            Assert.Equal((96d, 272d, 80d, 120d, 288d, 96d), Bounds(block));
            Assert.Contains(block, host.Collidables);
            Assert.True(hero.XCollisionEntity is null || hero.XCollisionEntity == sign);
            Assert.True(state.InteractLatchEntity is null || state.InteractLatchEntity == sign);
            Assert.True(host.ActiveCollisionEntity is null || host.ActiveCollisionEntity == sign);
            Assert.DoesNotContain(arc.Entities, actor => actor != sign && actor.MapEventProgramId == F);
            Assert.Equal(serial + (arc.Frame > approachBudget ? 1 : 0), director.OpenSerial);
            Assert.Equal(arc.Frame > approachBudget && arc.Frame < 111 ? Control.MenuOpen : 0, state.PlayerControlFlags);
            frames.Add(JsonSerializer.SerializeToUtf8Bytes(SampleSignFrame(arc, serial, cellWrites, z, [18, 19, 20], [2, 3])));
        }

        void AssertSweepClear(double south)
        {
            for (int px = (int)heroBox.X0; px < heroBox.X1; px++)
            for (int py = (int)northEdge; py < south; py++)
            {
                var point = new Vector3(px, (float)Math.Max(northEdge, py), z + controller.Settings.StepHeight);
                bool dry = px < 72 && point.Y < 304;
                Assert.True(field.TrySampleGround(point, float.MaxValue, mask, out var sample));
                Assert.True(sample.IsWalkable, $"terrain ({px}, {py}) is blocked");
                Assert.Equal((64f, Vector3.UnitZ, 4, dry ? 0 : 0x18, dry ? 0 : 0x06),
                    (sample.GroundHeight, sample.Normal, field.SampleRawCellHeight(point),
                        field.SampleRawWalkability(point), field.SampleGroundProperty(point)));
            }
            foreach (var actor in host.Collidables.Where(actor => actor != hero && actor != sign))
            {
                var other = Bounds(actor);
                Assert.False(other.X0 < heroBox.X1 && other.X1 > heroBox.X0
                    && other.Y0 < south && other.Y1 > northEdge && other.Z0 < heroBox.Z1 && other.Z1 > heroBox.Z0,
                    $"record {actor.EntityRefId} overlaps the swept footprint");
            }
        }
    }

    [Fact]
    public void Map19Sign20BoundedSouthApproach()
    {
        var native = ReplaySign20();
        var legacy = ReplaySign20(native: false);

        const int F = ScriptHelper.ProgramFInteract;
        ArcInstruction[] legacyTake =
        [
            new(Sign20ContactSample, F, Sign20Pc, Sign20Pc, 0x0d, EventTraceKind.Implemented),
            new(Sign20ContactSample, F, Sign20Pc, Sign20Pc + 3, 0xff, EventTraceKind.End)
        ];
        Assert.Equal(legacyTake, legacy.Trace.Where(step => step.Slot == F));
        Assert.DoesNotContain(native.Trace, step => step.Slot == F);

        Assert.Equal(413, native.Trace.Length);
        Assert.Equal(legacy.Trace.Where(step => !legacyTake.Contains(step)), native.Trace);
        Assert.Equal(127, native.Frames.Count);
        Assert.Equal(native.Frames.Count, legacy.Frames.Count);
        for (int sample = 0; sample < native.Frames.Count; sample++)
        {
            Assert.True(legacy.Frames[sample].AsSpan().SequenceEqual(native.Frames[sample]),
                $"Native and legacy state diverged at sample {sample}.");
        }
    }

    private static Replay ReplaySign20(bool native = true)
    {
        const int A = ScriptHelper.ProgramALoad, B = ScriptHelper.ProgramBMap, C = ScriptHelper.ProgramCTick,
            F = ScriptHelper.ProgramFInteract;
        const int record = 20, program = 130;
        const int one = 1 << 16, x = 178, startY = 752, z = 32, approachBudget = 12, dialogueBudget = 600;
        const int closeSample = 124, retreatSample = 126;
        var frames = new List<byte[]>();
        var export = DialogueTestAssets.FindExportRoot();
        var (document, _) = DialogueTestAssets.LoadExportedMap(export, 19);
        Assert.Equal(Sign20Pc, document.EventCodesFTable[program & 0x7f]);
        Assert.Equal(new[] { 0x0d, 0x2c, 0, 0xff }, document.Codes[Sign20Pc..(Sign20Pc + 4)]);

        using var arc = new ArcRun(new ArcSpec("Map19-SouthSign20", "Overworld", "Overworld 4,2-19", [],
            0, 0, 0, approachBudget + dialogueBudget + 3, RealController: true, Prefabs: true,
            Arrival: new ArcArrival(x * one, startY * one, z * one, GameState.ResetAnimationId, 0)),
            beforeInitialize: world =>
                world.Game!.AssetContentManager.RegisterAssetLoader(typeof(TileSetData), new AssetLoader<TileSetData>()),
            exportRoot: export);
        if (!native)
        {
            arc.ConfigureImmediateDialogueDispatch(native: false);
        }

        var hero = arc.Hero;
        var sign = Assert.IsType<EntityScriptProxy>(arc.EntityByRecord(record));
        var block = Assert.IsType<EntityScriptProxy>(arc.EntityByRecord(26));
        var host = (IScriptHost)arc.Proxy;
        var controller = Assert.IsType<CharacterControllerComponent>(hero.Controller);
        var field = Assert.IsType<CellsCollisionField>(arc.RealWorld?.CollisionField);
        var director = DialogueDirector.Instance;
        var state = ArcRun.State;
        long serial = director.OpenSerial;
        uint mask = controller.Settings.WalkabilityMask;
        Assert.Equal((x, startY, z), Position(hero));
        Assert.Equal((program, EntityStatus.Loaded, uint.MaxValue, 0u),
            (sign.ProgramIndexes[F], sign.Status, sign.CurrentDirection, sign.TargetDirection));
        Assert.Contains(sign, host.Collidables);
        Assert.Equal((154, EntityStatus.Loaded), (block.ProgramIndexes[C], block.Status));
        Assert.Contains(block, host.Collidables);
        Assert.Null(arc.EntityByRecord(27));
        Assert.False(IsLocked());
        Assert.Null(state.InteractLatchEntity);
        Assert.Null(hero.XCollisionEntity);
        Assert.Equal(0, PlayerManager.BootsLevelOf(state));
        Assert.Equal((0, 0), (hero.ForceX, hero.ForceY));
        Assert.Equal(0x10041u, mask);
        Assert.Equal(3f, controller.Settings.StepHeight);

        var heroBox = Bounds(hero);
        Assert.Equal((168d, 745d, 32d, 189d, 760d, 64d), heroBox);
        Assert.Equal((170d, 722d, 32d, 190d, 736d, 60d), Bounds(sign));
        Assert.Equal((216d, 752d, 160d, 240d, 768d, 192d), Bounds(block));
        uint slope = 0xe00, flags = 0;
        foreach (int px in new[] { (int)heroBox.X0, (int)heroBox.X1 - 1 })
        foreach (int py in new[] { (int)heroBox.Y0, (int)heroBox.Y1 - 1 })
        {
            TerrainProbe.ProbeSlopeCorner(field, px, py, hero.PosZ + hero.ModZ, ref slope);
            TerrainProbe.ProbeVramFlagsCorner(field, px, py, hero.PosZ + hero.ModZ, out uint cornerFlags);
            flags |= cornerFlags;
        }
        Assert.Equal((0u, 0x1000u), (slope >> 9, flags));
        Assert.Equal((0, 0u), (hero.Slope_18c, hero.CombinedVramFlagsOR));

        int north = (int)AnimationTables.DirectionByButtons[(int)(PadState.Up >> 12)];
        var walk = Assert.IsAssignableFrom<IReadOnlyDictionary<int, AnimSetEntry>>(hero.AnimSetsByAnim)[1];
        Assert.Equal(0, AnimationTables.OffsetXList[north]);
        int force = -AnimationTables.OffsetYList[north] * walk.Speed;
        float speed = force / (float)one;
        float initialStep = (force >> (walk.Acceleration & 0xf)) / (float)one;
        float flushY = (float)(Bounds(sign).Y1 - (heroBox.Y0 - startY));
        float sweepEnd = startY - approachBudget * speed;
        double northEdge = heroBox.Y0 - (startY - sweepEnd);
        Assert.Equal((0.8125f, 1.625f, 743f, 732.5f, 725.5d), (initialStep, speed, flushY, sweepEnd, northEdge));
        for (int px = (int)heroBox.X0; px < heroBox.X1; px++)
        for (int py = (int)northEdge; py < heroBox.Y1; py++)
        {
            var point = new Vector3(px, (float)Math.Max(northEdge, py), z + controller.Settings.StepHeight);
            Assert.True(field.TrySampleGround(point, float.MaxValue, mask, out var sample));
            Assert.True(sample.IsWalkable, $"terrain ({px}, {point.Y}) is blocked");
            Assert.Equal((32f, Vector3.UnitZ, 2, 0, point.Y < 752 ? 0x10 : 0),
                (sample.GroundHeight, sample.Normal, field.SampleRawCellHeight(point),
                    field.SampleRawWalkability(point), field.SampleGroundProperty(point)));
        }
        var probe = Assert.IsType<MovementObstacleProbe>(arc.RealWorld?.MovementObstacleProbe);
        Assert.False(probe.TryFindObstacle(arc.HeroEntity, new Vector3(x, startY, z), out _));
        Assert.False(probe.TryFindObstacle(arc.HeroEntity, new Vector3(x, flushY, z), out _));
        Assert.True(probe.TryFindObstacle(arc.HeroEntity, new Vector3(x, MathF.BitDecrement(flushY), z), out var first));
        Assert.Same(sign.OwnerEntity, first);

        var known = arc.Entities.ToHashSet();
        var effects = Assert.IsType<EffectStage>(arc.Proxy.EffectStage).Reservoir;
        var cellWrites = new List<int>();
        Assert.IsType<CellStore>(arc.Proxy.CellMutator).CellsMutated += cellWrites.AddRange;
        var gameFlags = state.GameFlags.ToArray();
        var temporaryFlags = state.TemporaryFlags.ToArray();
        var portalFlags = host.Portals.Select(portal => portal.Flags).ToArray();
        Observe();
        arc.OnFrame = Observe;

        var approach = new List<double>();
        arc.HoldDirections(PadState.Up);
        while (arc.Frame < approachBudget)
        {
            Assert.Equal(mask, controller.Settings.WalkabilityMask);
            Assert.Equal(0, PlayerManager.BootsLevelOf(state));
            Assert.Null(hero.RidingEntity);
            Assert.Null(hero.PlatformEntity);
            arc.OneFrame();
            var motion = controller.LastContact;
            approach.Add(Position(hero).Y);
            Assert.Equal((x, z), (Position(hero).X, Position(hero).Z));
            Assert.Equal((0, 0x1000u), (hero.Slope_18c, hero.CombinedVramFlagsOR));
            Assert.Null(state.InteractLatchEntity);
            Assert.Equal(serial, director.OpenSerial);
            float requested = arc.Frame == 1 ? -initialStep : -speed;
            Assert.Equal((0f, 0f, requested), (motion.RequestedH1Amount, motion.ActualH1Amount, motion.RequestedH2Amount));
            if (IsLocked() || hero.XCollisionEntity is not null || host.ActiveCollisionEntity is not null
                || motion.H1Obstacle is not null || motion.H2Obstacle is not null || motion.H1Curtailed || motion.H2Curtailed)
            {
                break;
            }
            Assert.Equal(requested, motion.ActualH2Amount);
        }
        arc.ReleaseDirections();

        Assert.Equal(Sign20ContactSample, arc.Frame);
        Assert.Equal(new[] { 751.1875, 749.5625, 747.9375, 746.3125, 744.6875, 743.0625, 743 }, approach);
        Assert.False(IsLocked());
        Assert.Same(sign, hero.XCollisionEntity);
        Assert.True(host.ActiveCollisionEntity is null || host.ActiveCollisionEntity == sign);
        var contact = controller.LastContact;
        Assert.Same(sign.OwnerEntity, contact.H2Obstacle);
        Assert.Null(contact.H1Obstacle);
        Assert.False(contact.H1Curtailed);
        Assert.True(contact.H2Curtailed);
        Assert.Equal(-0.0625f, contact.ActualH2Amount);
        Assert.Equal((216d, 752d, 152.5d, 240d, 768d, 184.5d), Bounds(block));
        Assert.DoesNotContain(arc.Trace, step => step.Slot == F);
        uint facingHero = ScriptHelper.GetDirectionToTarget(hero.PosX - sign.PosX, hero.PosY - sign.PosY);
        Assert.Equal((0u, 0u, 1u), (sign.CurrentDirection, sign.TargetDirection, facingHero));

        var shared = Assert.IsType<DialogueAsset>(arc.Runner.SharedDialogueAsset);
        Assert.True(shared.TryGetLineText("line:Shared_S044_p0", out var rawPage));
        var page = DialogueCapturePresenter.ToFont3Text(YarnLineTextParser.Parse(rawPage));
        Assert.False(string.IsNullOrEmpty(page));
        arc.Press(PadState.Square);
        Assert.Equal(Sign20ContactSample + 1, arc.Frame);
        Assert.Same(sign, state.InteractLatchEntity);
        Assert.Equal(F, sign.MapEventProgramId);
        Assert.True(director.IsOpen);
        Assert.Equal(serial + 1, director.OpenSerial);
        Assert.Equal(page, director.CurrentLineForTests?.Text);
        Assert.Equal(Control.MenuOpen, state.PlayerControlFlags);
        Assert.Equal((0u, 0u), (sign.CurrentDirection, sign.TargetDirection));

        int closeDeadline = arc.Frame + dialogueBudget;
        arc.RunUntilPressingTheButtonOnEveryDialogueFrame(
            () => !director.IsOpen || arc.Frame >= closeDeadline, "the map 19 sign 20 menu closes from the pad");
        Assert.False(IsLocked(), arc.StuckMessage("the map 19 sign 20 menu closes and releases control"));
        Assert.Equal(closeSample, arc.Frame);
        Assert.Equal((x, flushY, z), Position(hero));
        Assert.Same(sign, state.InteractLatchEntity);
        arc.OneFrame();
        Assert.Equal((x, flushY, z), Position(hero));
        Assert.Same(sign, state.InteractLatchEntity);
        Assert.False(IsLocked());
        arc.Press(PadState.Down);
        Assert.Equal(retreatSample, arc.Frame);
        Assert.Equal((178d, 743.8125d, 32d), Position(hero));
        Assert.Equal((216d, 752d, 141d, 240d, 768d, 173d), Bounds(block));
        Assert.Null(state.InteractLatchEntity);
        Assert.Null(hero.XCollisionEntity);
        Assert.False(IsLocked());
        Assert.Equal((0u, 0u), (sign.CurrentDirection, sign.TargetDirection));
        Assert.Equal(serial + 1, director.OpenSerial);

        Assert.Empty(Roots(A));
        Assert.Equal(new[] { 128, 152, 176, 252, 256, 276, 300, 324, 368, 452, 468, 608, 988, 1044 }, Roots(B));
        Assert.Equal(new[] { 1188, 1220, 1252 }, Roots(C));
        Assert.Equal(new[] { 1252, 1253, 1254, 1258, 1268 }, arc.Trace
            .Where(step => step.Slot == C && step.ProgramStart == 1252).Select(step => step.Pc).Distinct());
        Assert.DoesNotContain(arc.Trace, step => step.Opcode is 0x2d or 0x8a or 0x8b or 0x90 or 0xa2 or 0xa3 or 0x53 or 0xaf);
        Assert.Empty(cellWrites);
        const int initialFlag = 0x02bc, netFlag = 0x02bd;
        uint bit = 1u << (netFlag & 31);
        Assert.Equal(0u, gameFlags[netFlag >> 5] & bit);
        gameFlags[netFlag >> 5] |= bit;
        Assert.Equal(gameFlags, state.GameFlags);
        Assert.Equal(temporaryFlags, state.TemporaryFlags);
        Assert.Equal(portalFlags, host.Portals.Select(portal => portal.Flags));
        Assert.Equal(new[] { (0, 476), (2, 591), (4, 591), (6, 591), (123, 591), (125, 591) }, FlagWrites(initialFlag));
        Assert.Equal(new[] { (0, 479), (2, 594), (2, 563), (4, 594), (4, 563), (6, 594), (6, 563),
            (123, 594), (123, 563), (125, 594), (125, 563) }, FlagWrites(netFlag));

        var audio = arc.Trace.Where(step => step.Opcode is 0x12 or 0x75 or 0xa5 or 0xa6 or 0xa7
            or 0xab or 0xbd or 0xbe or 0xbf).ToArray();
        Assert.Equal(new[] { (0, 252, 0xbd, 0x39, -1), (0, 468, 0xbd, 0xd8, -1), (0, 471, 0xbf, 0xd8, 0),
            (2, 610, 0xbf, 0xd8, 0), (2, 630, 0xbf, 0xd8, 0x0202), (5, 637, 0xbf, 0xd8, 0x0404),
            (123, 644, 0xbf, 0xd8, 0x0606) },
            audio.Select(step => (step.Frame, step.Pc, step.Opcode, ReadWord(step.Pc + 1),
                step.Opcode == 0xbf ? ReadWord(step.Pc + 3) : -1)));
        Assert.Equal(audio, arc.Trace.Where(step => step.Kind == EventTraceKind.Degraded));
        Assert.Empty(arc.SkippedOrExceeded);
        return new Replay(arc.Trace.ToArray(), frames);

        int ReadWord(int index) => document.Codes[index] | (document.Codes[index + 1] << 8);

        IEnumerable<int> Roots(int slot) => arc.Trace.Where(step => step.Slot == slot).Select(step => step.ProgramStart).Distinct();

        IEnumerable<(int Tick, int Pc)> FlagWrites(int flag) => arc.Trace
            .Where(step => step.Slot == B && (step.Opcode is 0x05 or 0x06) && ReadWord(step.Pc + 1) == flag)
            .Select(step => (step.Frame, step.Pc));

        bool IsLocked() => director.IsOpen || state.PlayerControlFlags != 0
            || WarpDirector.Instance.HasPendingArrival || WarpDirector.Instance.IsTransitionInProgress;

        void Observe()
        {
            Assert.DoesNotContain(arc.Entities, actor => !known.Contains(actor));
            Assert.Empty(effects.ActiveSlots);
            Assert.False(WarpDirector.Instance.HasPendingArrival);
            Assert.False(WarpDirector.Instance.IsTransitionInProgress);
            Assert.True(hero.XCollisionEntity is null || hero.XCollisionEntity == sign);
            Assert.True(state.InteractLatchEntity is null || state.InteractLatchEntity == sign);
            Assert.True(host.ActiveCollisionEntity is null || host.ActiveCollisionEntity == sign);
            Assert.DoesNotContain(arc.Entities, actor => actor != sign && actor.MapEventProgramId == F);
            Assert.Equal(serial + (arc.Frame > Sign20ContactSample ? 1 : 0), director.OpenSerial);
            Assert.Equal(arc.Frame > Sign20ContactSample && arc.Frame < closeSample ? Control.MenuOpen : 0, state.PlayerControlFlags);
            var liveBlock = Bounds(block);
            Assert.Equal((216d, 752d, 240d, 768d, 32d),
                (liveBlock.X0, liveBlock.Y0, liveBlock.X1, liveBlock.Y1, liveBlock.Z1 - liveBlock.Z0));
            Assert.Contains(block, host.Collidables);
            foreach (var actor in host.Collidables.Where(actor => actor != hero && actor != sign))
            {
                var other = Bounds(actor);
                Assert.False(other.X0 < heroBox.X1 && other.X1 > heroBox.X0
                    && other.Y0 < heroBox.Y1 && other.Y1 > northEdge && other.Z0 < heroBox.Z1 && other.Z1 > heroBox.Z0,
                    $"record {actor.EntityRefId} overlaps the swept footprint");
            }
            frames.Add(JsonSerializer.SerializeToUtf8Bytes(SampleSignFrame(arc, serial, cellWrites, z, [45, 46, 47], [7])));
        }
    }

    private static object SampleSignFrame(ArcRun arc, long serial, IReadOnlyList<int> cellWrites, int z,
        IReadOnlyList<int> rows, IReadOnlyList<int> columns)
    {
        var hero = arc.Hero;
        var host = (IScriptHost)arc.Proxy;
        var state = ArcRun.State;
        var director = DialogueDirector.Instance;
        var controller = Assert.IsType<CharacterControllerComponent>(hero.Controller);
        var field = Assert.IsType<CellsCollisionField>(arc.RealWorld?.CollisionField);
        var motion = controller.LastContact;
        uint walkabilityMask = controller.Settings.WalkabilityMask;
        return new
        {
            arc.Frame,
            state.PlayerStats.Hp,
            Latch = state.InteractLatchEntity?.EntityRefId,
            state.InteractLatchEntityX, state.InteractLatchEntityY, state.InteractLatchEntityZ,
            state.InteractLatchPlayerX, state.InteractLatchPlayerY, state.InteractLatchPlayerZ,
            state.InteractLatchFacing,
            state.InteractLatchDirection,
            ActiveCollision = host.ActiveCollisionEntity?.EntityRefId,
            state.PlayerControlFlags,
            director.IsOpen,
            Opens = director.OpenSerial - serial,
            Page = director.CurrentLineForTests?.Text,
            PageIndex = director.PageIndexForTests,
            director.Box.IsWaitingForPress,
            director.Box.IsSliding,
            state.GameFlags,
            state.TemporaryFlags,
            PortalFlags = host.Portals.Select(portal => portal.Flags).ToArray(),
            CellWrites = cellWrites,
            SweptCells = from row in rows
                         from column in columns
                         let point = new Vector3(column * 24, row * 16, z + controller.Settings.StepHeight)
                         let sampled = field.TrySampleGround(point, float.MaxValue, walkabilityMask, out var ground)
                             ? ground : throw new InvalidOperationException($"Missing ground at ({column}, {row}).")
                         select new
                         {
                             column, row, sampled.IsWalkable, sampled.GroundHeight,
                             Normal = new { sampled.Normal.X, sampled.Normal.Y, sampled.Normal.Z },
                             RawHeight = field.SampleRawCellHeight(point),
                             Walkability = field.SampleRawWalkability(point),
                             GroundProperty = field.SampleGroundProperty(point)
                         },
            WarpDirector.Instance.HasPendingArrival,
            WarpDirector.Instance.IsTransitionInProgress,
            Actors = arc.Entities.Select(actor => new
            {
                actor.Slot, actor.EntityRefId, actor.Status, actor.PosX, actor.PosY, actor.PosZ, actor.FloorHeight,
                actor.ModX, actor.ModY, actor.ModZ, actor.Width, actor.Height, actor.Depth,
                actor.Flags, actor.TargetAnimationId, actor.CurrentDirection, actor.TargetDirection,
                actor.MapEventProgramId, Contact = actor.XCollisionEntity?.EntityRefId, actor.EntityBlockCount
            }).ToArray(),
            Collidables = host.Collidables.Select(actor => actor.Slot).ToArray(),
            Boots = PlayerManager.BootsLevelOf(state),
            hero.CombinedVramFlagsOR,
            hero.Slope_18c,
            hero.ForceX,
            hero.ForceY,
            hero.PreviousAdjustedForceX,
            hero.PreviousAdjustedForceY,
            Riding = (hero.RidingEntity?.GameplayProxy as EntityScriptProxy)?.EntityRefId,
            Platform = (hero.PlatformEntity?.GameplayProxy as EntityScriptProxy)?.EntityRefId,
            WalkabilityMask = walkabilityMask,
            controller.Settings.StepHeight,
            motion.RequestedUpAmount,
            motion.RequestedH1Amount,
            motion.RequestedH2Amount,
            motion.ActualUpAmount,
            motion.ActualH1Amount,
            motion.ActualH2Amount,
            motion.H1Curtailed,
            motion.H2Curtailed,
            H1Obstacle = (motion.H1Obstacle?.GameplayProxy as EntityScriptProxy)?.EntityRefId,
            H2Obstacle = (motion.H2Obstacle?.GameplayProxy as EntityScriptProxy)?.EntityRefId
        };
    }

    private sealed record Replay(ArcInstruction[] Trace, IReadOnlyList<byte[]> Frames);

    private static (double X0, double Y0, double Z0, double X1, double Y1, double Z1) Bounds(EntityScriptProxy entity)
    {
        const double one = 65536d;
        int x = entity.PosX + entity.ModX, y = entity.PosY + entity.ModY, z = entity.PosZ + entity.ModZ;
        return (x / one, y / one, z / one, (x + entity.Width + 1) / one, (y + entity.Height + 1) / one, (z + entity.Depth + 1) / one);
    }

    private static (double X, double Y, double Z) Position(EntityScriptProxy entity) =>
        (entity.PosX / 65536d, entity.PosY / 65536d, entity.PosZ / 65536d);
}
