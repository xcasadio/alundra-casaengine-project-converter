#nullable enable
using System;
using System.Linq;
using Alundra.Dialogues;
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
public sealed class Inoa301PortalQualificationTests(ITestOutputHelper output)
{
    [Fact]
    public void Map301NorthPortalRequestsMap302FromTheExportedCenter()
    {
        const int one = 1 << 16, x = 732, y = 424, z = 160, upBudget = 8;
        const uint portalFloor = 0x8000;
        using var arc = new ArcRun(new ArcSpec("Inoa301-NorthPortal", "Inoa", "Inoa (destroyed)-301", [],
            30, 26, 10, upBudget + 1, RealController: true, Prefabs: true),
            beforeInitialize: world =>
                world.Game!.AssetContentManager.RegisterAssetLoader(typeof(TileSetData), new AssetLoader<TileSetData>()),
            exportRoot: DialogueTestAssets.FindExportRoot());
        var host = (IScriptHost)arc.Proxy;
        var hero = arc.Hero;
        var state = ArcRun.State;
        var warp = WarpDirector.Instance;
        var field = Assert.IsType<CellsCollisionField>(arc.RealWorld?.CollisionField);
        var controller = Assert.IsType<CharacterControllerComponent>(hero.Controller);
        var probe = Assert.IsType<MovementObstacleProbe>(arc.RealWorld?.MovementObstacleProbe);
        var effects = Assert.IsType<EffectStage>(arc.Proxy.EffectStage).Reservoir;

        var portal = Assert.Single(host.Portals.Where(p => p.X1 <= 30 && p.X2 >= 30 && p.Y1 <= 26 && p.Y2 >= 26));
        Assert.Equal((0, 30, 26, 30, 26), (portal.Index, portal.X1, portal.Y1, portal.X2, portal.Y2));
        Assert.Equal((302, 5, 18, 0, 0x5001), (portal.DestMapId, portal.DestTileX, portal.DestTileY, portal.ZLevel, portal.Flags));
        Assert.Equal((1u, 1), (portal.RequiredFacingDirection, portal.ArrivalDirectionIndex));
        Assert.True(warp.IsGameManagerAttached);
        Assert.False(warp.HasPendingArrival);
        Assert.False(warp.IsTransitionInProgress);
        Assert.Equal(0, PlayerManager.BootsLevelOf(state));
        Assert.Equal((302, 0x10041u, 3f),
            ((int)state.MapIdToInternalMapIndexTable[portal.DestMapId], controller.Settings.WalkabilityMask, controller.Settings.StepHeight));
        var gameFlags = state.GameFlags.ToArray();
        var localFlags = state.TemporaryFlags.ToArray();
        var mapTable = state.MapIdToInternalMapIndexTable.ToArray();
        Assert.All(gameFlags, flag => Assert.Equal(0u, flag));
        Assert.All(localFlags, flag => Assert.Equal(0u, flag));
        Assert.Equal((x * one, y * one, z * one), (hero.PosX, hero.PosY, hero.PosZ));
        Assert.Empty(effects.ActiveSlots);
        AssertSourceClear();

        // The first neutral frame runs the load-zone B scripts and refreshes the hero's terrain bits.
        arc.OneFrame();
        Assert.Equal((x * one, y * one, z * one), (hero.PosX, hero.PosY, hero.PosZ));
        Assert.Equal(1, hero.IsOnGround);
        Assert.False(warp.HasPendingArrival);
        AssertSourceClear();
        Assert.Equal((portalFloor, portalFloor), (hero.CombinedVramFlagsAND, hero.CombinedVramFlagsOR));

        var (feetX, feetY, feetZ) = (hero.PosX + hero.ModX, hero.PosY + hero.ModY, hero.PosZ + hero.ModZ);
        var box = (X0: feetX / one, Y0: feetY / one, Z0: feetZ / one,
            X1: (feetX + hero.Width + 1) / one, Y1: (feetY + hero.Height + 1) / one, Z1: (feetZ + hero.Depth + 1) / one);
        Assert.Equal((722, 417, 160, 743, 432, 192), box);
        Assert.True(field.TryReadBinaryCell(30, 26, out int height, out int walkability));
        Assert.Equal((10, 0), (height, walkability));
        for (int px = box.X0; px < box.X1; px++)
        for (int py = box.Y0; py < box.Y1; py++)
        {
            var point = new Vector3(px, py, z + controller.Settings.StepHeight);
            Assert.True(field.TrySampleGround(point, float.MaxValue, controller.Settings.WalkabilityMask, out var sample));
            Assert.True(sample.IsWalkable);
            Assert.Equal((160f, Vector3.UnitZ, 0, 0x80),
                (sample.GroundHeight, sample.Normal, field.SampleRawWalkability(point), field.SampleGroundProperty(point)));
        }

        Assert.Equal(new[] { (0, 732 * one, 424 * one, 160 * one + 1), (0, 756 * one, 552 * one, 128 * one + 1) },
            effects.ActiveSlots.Select(effect => (effect.RecordIndex, effect.X, effect.Y, effect.Z)));
        int up = 0;
        arc.HoldDirections(PadState.Up);
        while (up < upBudget && !warp.HasPendingArrival)
        {
            arc.OneFrame();
            up++;
            output.WriteLine($"Up {up}: hero=({hero.PosX / (double)one},{hero.PosY / (double)one},{hero.PosZ / (double)one}); "
                + $"facing={hero.AnimationDirection}; AND=0x{hero.CombinedVramFlagsAND:X}; "
                + $"H2={controller.LastContact.ActualH2Amount}/{controller.LastContact.RequestedH2Amount}; pending={warp.HasPendingArrival}");
            AssertSourceClear();
            Assert.Equal((portalFloor, portalFloor), (hero.CombinedVramFlagsAND, hero.CombinedVramFlagsOR));
            if (up == 1)
                Assert.Equal((y - 0.8125) * one, hero.PosY);
        }
        arc.ReleaseDirections();

        Assert.True(warp.HasPendingArrival, $"No pending arrival after {up} ticks Up.");
        Assert.Equal(2, up);
        Assert.Equal((x * one, 423 * one, z * one), (hero.PosX, hero.PosY, hero.PosZ));
        Assert.True(controller.LastContact.H2Curtailed);
        Assert.Equal((-1.625f, -0.1875f), (controller.LastContact.RequestedH2Amount, controller.LastContact.ActualH2Amount));
        Assert.True(warp.IsTransitionInProgress);
        Assert.False(ScreenFadeDirector.Instance.IsSettled);
        Assert.Equal((302u, 132 * one, 296 * one, 0, 0x36u, 0x10u, 0), warp.ArrivalRecordForTests);
        Assert.Equal(@"Maps\Inoa\Inoa (inner, destroyed)-302\Inoa (inner, destroyed)-302.world", warp.PendingWorldPathForTests);
        Assert.Single(arc.Log!.Infos, line => line.StartsWith("WarpDirector: departure through portal 0 to map 302,", StringComparison.Ordinal));
        Assert.Equal(1, hero.AnimationDirection);
        Assert.Equal(gameFlags, state.GameFlags.ToArray());
        Assert.Equal(localFlags, state.TemporaryFlags.ToArray());
        Assert.Equal(mapTable, state.MapIdToInternalMapIndexTable.ToArray());
        Assert.Empty(arc.SkippedOrExceeded);
        Assert.All(arc.Trace, step => Assert.Equal(ScriptHelper.ProgramBMap, step.Slot));
        Assert.Equal(new[] { 24, 28, 32, 36, 56 }, arc.Trace.Select(step => step.ProgramStart).Distinct().Order());
        Assert.Equal(new[] { (0, 36, EventTraceKind.Implemented), (0, 44, EventTraceKind.Implemented) },
            arc.Trace.Where(step => step.Opcode == 0xA2).Select(step => (step.Frame, step.Pc, step.Kind)));
        Assert.DoesNotContain(arc.Trace, step => step.Opcode is 0x0D or 0x10 or 0x2D or 0x38 or 0x52 or 0x53 or 0x9B or 0x9C);
        foreach (var root in arc.Trace.GroupBy(step => step.ProgramStart))
            output.WriteLine($"B @{root.Key}: {string.Join("; ", root.Select(step => $"{step.Opcode:X2}@{step.Pc}:{step.Kind}").Distinct())}");

        void AssertSourceClear()
        {
            Assert.True(arc.Frame <= upBudget + 1);
            Assert.Equal((30, 26, 10), (hero.TileX, hero.TileY, hero.TileZ));
            Assert.Equal(0u, state.PlayerControlFlags);
            Assert.False(state.IsWarpDisabled);
            Assert.False(DialogueDirector.Instance.IsOpen);
            Assert.Null(state.InteractLatchEntity);
            Assert.Null(hero.XCollisionEntity);
            Assert.Empty(arc.Entities.Where(entity => !entity.IsPlayer));
            Assert.False(probe.TryFindObstacle(arc.HeroEntity,
                new Vector3(hero.PosX / (float)one, hero.PosY / (float)one, hero.PosZ / (float)one), out _));
            Assert.Null(controller.LastContact.H1Obstacle);
            Assert.Null(controller.LastContact.H2Obstacle);
            Assert.False(controller.LastContact.H1Curtailed);
            // The north rim clips the same frame that arms the request. Never step beyond it.
            if (!warp.HasPendingArrival)
                Assert.False(controller.LastContact.H2Curtailed);
        }
    }
}
