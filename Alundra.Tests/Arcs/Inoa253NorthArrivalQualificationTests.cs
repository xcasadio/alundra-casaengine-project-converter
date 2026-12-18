#nullable enable
using System;
using System.Collections.Generic;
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
using Alundra.Session;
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
public sealed class Inoa253NorthArrivalQualificationTests(ITestOutputHelper output)
{
    [Fact]
    public void Map253ReconstructedNorthArrivalStopsAtTheFirstLoadScriptLock()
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
        using var arc = new ArcRun(new ArcSpec("Inoa253-NorthLock", "Inoa", "Inoa (inner)-253", [],
            0, 0, 0, 1, RealController: true, Prefabs: true, Arrival: arrival),
            beforeInitialize: world =>
                world.Game!.AssetContentManager.RegisterAssetLoader(typeof(TileSetData), new AssetLoader<TileSetData>()),
            exportRoot: export);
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

    private static (double X0, double Y0, double Z0, double X1, double Y1, double Z1) Bounds(EntityScriptProxy entity)
    {
        const double one = 65536d;
        int x = entity.PosX + entity.ModX, y = entity.PosY + entity.ModY, z = entity.PosZ + entity.ModZ;
        return (x / one, y / one, z / one, (x + entity.Width + 1) / one, (y + entity.Height + 1) / one, (z + entity.Depth + 1) / one);
    }
}
