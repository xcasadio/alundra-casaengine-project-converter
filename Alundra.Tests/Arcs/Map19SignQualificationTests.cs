#nullable enable
using System;
using System.Collections.Generic;
using System.Linq;
using Alundra.Cells;
using Alundra.Dialogues;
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
using CasaEngine.Framework.Scene.Entities.Components;
using Microsoft.Xna.Framework;
using Xunit;

namespace Alundra.Tests.Arcs;

[Collection(MusicPlayerSingletonCollection.Name)]
public sealed class Map19SignQualificationTests
{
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

    private static (double X0, double Y0, double Z0, double X1, double Y1, double Z1) Bounds(EntityScriptProxy entity)
    {
        const double one = 65536d;
        int x = entity.PosX + entity.ModX, y = entity.PosY + entity.ModY, z = entity.PosZ + entity.ModZ;
        return (x / one, y / one, z / one, (x + entity.Width + 1) / one, (y + entity.Height + 1) / one, (z + entity.Depth + 1) / one);
    }

    private static (double X, double Y, double Z) Position(EntityScriptProxy entity) =>
        (entity.PosX / 65536d, entity.PosY / 65536d, entity.PosZ / 65536d);
}
