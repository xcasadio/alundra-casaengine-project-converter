#nullable enable
using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using Alundra.Audio;
using Alundra.Cells;
using Alundra.Entities;
using Alundra.Events;
using Alundra.Maps;
using Alundra.Physics;
using Alundra.SaveGames;
using Alundra.Session;
using Alundra.Tests.Support;
using CasaEngine.Framework.AI.Navigation;
using CasaEngine.Framework.SaveGames;
using Xunit;

namespace Alundra.Tests.Arcs;

public sealed partial class ShipIntroTests
{
    private const int Map = 389;
    private const int A = ScriptHelper.ProgramALoad;
    private const int B = ScriptHelper.ProgramBMap;
    private const int C = ScriptHelper.ProgramCTick;
    private const int F = ScriptHelper.ProgramFInteract;
    private const uint OtherControl = GameState.PlayerControlBits.ForcedWeapon;
    private const uint Locked = OtherControl | GameState.PlayerControlBits.ControlLocked;

    [Fact]
    public void NewIntroMatchesLegacyOnEveryPass_AndCannotUnlockBeforeTheLastThreeBreaks()
    {
        var pair = new Comparison();
        foreach (var scene in pair.Scenes)
        {
            scene.Record.Entity = scene.AddEntity(99, 0);
        }

        for (var tick = 1; tick <= 927; tick++)
        {
            if (tick == 3)
            {
                pair.Native.SetFlag(860);
                pair.Legacy.SetFlag(860);
            }

            pair.Step();
            Assert.Equal(tick < 926 ? Locked : OtherControl, pair.Native.State.PlayerControlFlags);
            Assert.Equal(tick >= 554, pair.Native.HasFlag(0x83E8));
            Assert.Equal((17, 29, 41), Position(pair.Native.Player));
            Assert.Equal(tick == 1 ? (804, 872, 0) : (444, 920, 80), Position(pair.Native.Record.Entity!));
        }

        Assert.Equal((ushort)439, pair.Native.State.MapIdToInternalMapIndexTable[17]);
        Assert.Equal((ushort)443, pair.Native.State.MapIdToInternalMapIndexTable[55]);
        Assert.Equal(new[] { (1, 6, OtherControl, false), (554, 11, Locked, true) }, pair.Native.CameraChanges);
        Assert.Equal(new[] { (370, 10, 99), (555, 7, 99), (678, 8, 99), (801, 9, 99) }, pair.Native.Spawns);
        Assert.Equal((200, 364, 68), Position(pair.Native.Find(10)));
        Assert.All(new[] { 10, 7, 8, 9 }, id => Assert.True(pair.Native.Find(id).JoinsBirthTick));
        Assert.Equal(927, pair.Native.Runner.ScriptRunCount);
    }

    [Theory]
    [InlineData(1703, false)]
    [InlineData(1749, true)]
    public void IntroRelaysMatchLegacy_FromCameraTravelToCabinAndControlReturn(int landingTick, bool interruptWalksWithCollision)
    {
        var pair = new Comparison(useBlocks: true, useSailorRoutines: true);
        foreach (var scene in pair.Scenes)
        {
            for (var id = 0; id <= 5; id++)
            {
                scene.AddStaticBlock(id);
            }

            for (var id = 11; id <= 17; id++)
            {
                scene.PrepareSailorLoad(id);
            }

            scene.CabinLandingTick = landingTick;
            scene.InterruptWalksWithCollision = interruptWalksWithCollision;
            (scene.CameraTravelLimitTick, scene.CameraLowerDeckTick) =
                interruptWalksWithCollision ? (553, 1023) : (390, 450);
        }

        for (var tick = 1; tick <= landingTick + 2; tick++)
        {
            pair.Step(runEntities: true);
            Assert.Equal(tick <= landingTick ? Locked : OtherControl, pair.Native.State.PlayerControlFlags);
            Assert.Equal(tick >= landingTick, pair.Native.HasFlag(860));
            var sailor = pair.Native.Find(11);
            switch (tick)
            {
                case 1:
                    Assert.Equal(6, pair.Legacy.Trace.Count(step => step == (A, 132)));
                    Assert.All(pair.Native.SpawnedEntities.Skip(1).Where(block => block.EntityRefId is >= 0 and <= 5),
                        block => Assert.Equal(EntityFlags.Collidable, block.Flags));
                    Assert.Equal(new uint[] { 0, 0, 1, 1, 5, 9, 9 },
                        Enumerable.Range(11, 7).Select(id => pair.Native.Find(id).TargetAnimationId));
                    break;
                case 2:
                    Assert.Contains((C, 1504), pair.Legacy.Trace);
                    Assert.Contains((C, 1512), pair.Legacy.Trace);
                    break;
                case 370:
                    Assert.Equal((370, 10, 0), Assert.Single(pair.Native.Spawns));
                    Assert.Equal(6, pair.Native.CameraChanges[^1].Target);
                    Assert.Contains((A, 228), pair.Legacy.Trace);
                    Assert.Equal(EntityFlags.Collidable, pair.Native.Find(10).Flags);
                    break;
                case 371:
                    Assert.Equal(10, pair.Native.CameraChanges[^1].Target);
                    Assert.Contains((C, 1124), pair.Legacy.Trace);
                    break;
                case 553: Assert.Equal(0u, sailor.TargetDirection); break;
                case 554:
                    Assert.Equal(8u, sailor.TargetDirection); // C:139 sees B's signal in the same tick.
                    Assert.Equal(11, pair.Native.CameraChanges[^1].Target);
                    Assert.Equal(interruptWalksWithCollision ? EntityStatus.Normal : EntityStatus.FlagToDestroy, pair.Native.Find(10).Status);
                    Assert.Equal(interruptWalksWithCollision ? -49152 : 0, pair.Native.Find(10).ForceZ);
                    break;
                case 570: Assert.Equal(24u, sailor.TargetDirection); break;
                case 586: Assert.Equal(0u, sailor.TargetDirection); break;
                case 602: Assert.Equal(16u, sailor.TargetDirection); break;
                case 630:
                case 655:
                    Assert.Equal(0, sailor.EventProgramState.Result); // Still waiting for its landing tile.
                    Assert.Equal(2u, sailor.TargetAnimationId);
                    break;
                case 640:
                case 670:
                    Assert.Equal(1, sailor.EventProgramState.Result);
                    Assert.Equal(0u, sailor.TargetAnimationId);
                    break;
                case 744:
                    Assert.True(pair.Native.HasFlag(0x83EA));
                    Assert.Equal(interruptWalksWithCollision ? 5u : 6u, pair.Native.Find(15).TargetAnimationId);
                    break;
                case 822: Assert.False(pair.Native.HasFlag(0x83E9)); break;
                case 823:
                    Assert.True(pair.Native.HasFlag(0x83E9));
                    Assert.Equal(12, pair.Native.CameraChanges[^1].Target);
                    break;
            }

            if (tick == pair.Native.CameraLowerDeckTick)
            {
                Assert.Equal(EntityStatus.Deactivated, pair.Native.Find(10).Status);
                Assert.Equal(0, pair.Native.Find(10).ForceZ);
                Assert.Equal(interruptWalksWithCollision ? 18 : 10, pair.Native.CameraChanges[^1].Target);
            }
        }

        Assert.Equal(new[] { 0x83E8u, 0x83EAu, 0x83E9u, 860u }, pair.Native.FlagOrder);
        Assert.Equal(new[] { 6, 10, 11, 12, 18, 0 }, pair.Native.CameraChanges.Select(change => change.Target));
        Assert.Equal(371, pair.Native.CameraChanges[1].Tick); // A:138 owns the birth tick; C:138 starts next.
        Assert.Equal(554, pair.Native.CameraChanges[2].Tick);
        Assert.Equal(1, pair.Native.CameraBlockRemovals);
        Assert.Equal(landingTick, pair.Native.CameraChanges[^1].Tick);
        var birth = Assert.Single(pair.Native.Spawns, spawn => spawn.Record == 18);
        Assert.Equal(12, birth.Parent);
        Assert.True(pair.Native.Find(18).JoinsBirthTick);
        Assert.Equal(birth.Tick + 2, Assert.Single(pair.Native.CameraChanges, change => change.Target == 18).Tick);
        Assert.Equal((true, EntityStatus.Normal, true, 0), Assert.Single(pair.Native.CabinExit));
        Assert.Equal(new[] { 61 }, pair.Native.Sound.Requests);
        Assert.Empty(pair.Native.BlockCellChanges); // The fixture hero stays outside the C:133 volume.
        Assert.Equal(new[] { 23, 26, 26, 23, 20 }, pair.Native.TileCopies);
        Assert.Equal(new[] { 15, 18 }, pair.Native.Destroyed);
        var hatchOpening = interruptWalksWithCollision ? 744 : 747;
        Assert.Equal(new[] { hatchOpening, hatchOpening + 9, hatchOpening + 26, hatchOpening + 31, hatchOpening + 36 },
            pair.Native.HatchTimeline.Select(effect => effect.Tick));
        Assert.All(pair.Native.HatchTimeline, effect => Assert.Equal(1, effect.SoundCount));
        Assert.Equal((12, 312, 0), pair.Native.HatchTimeline[2].Position);
        Assert.Equal(hatchOpening + 36, pair.Native.HatchDestroyedAt);
        Assert.Equal((20, 21, 40, 42), pair.Native.HatchTimeline[^1].Cells);
    }

    [Theory]
    [InlineData(0, 20, 15, 32)]
    [InlineData(59, 60, 21, 41)]
    public void CameraTravelMatchesBothInclusiveBoxes_PauseAndDeactivation(int y, int z, int lowerX, int lowerY)
    {
        var pair = new Comparison();
        foreach (var scene in pair.Scenes)
        {
            var block = scene.SpawnEntityByRecordId(scene.Player, 10);
            block.Flags = EntityFlags.Gravity | EntityFlags.Collidable;
            block.TargetAnimationId = 9;
            block.TargetDirection = 24;
            block.EventProgramState.Result = 7;
            block.EventProgramState.Parameters[1] = 1;
            block.ForceZ = 123;
            (block.TileX, block.TileY, block.TileZ) = (18, y, z);
            block.TickPrograms();
            Assert.Equal(new[] { (A, 228), (A, 229) }, scene.Trace);
            Assert.Empty(scene.CameraChanges);
            Assert.Equal(EntityFlags.Collidable, block.Flags);
        }

        var native = pair.Native.Find(10);
        pair.StepCrew(10);
        Assert.Equal(10, Assert.Single(pair.Native.CameraChanges).Target);
        Assert.Equal((9u, 24u), pair.Native.CameraPoseOnTakeover);
        Assert.Equal(8u, native.TargetDirection);
        Assert.Equal(1u, native.TargetAnimationId);
        Assert.Equal(7, native.EventProgramState.Result);
        Assert.Equal(0, native.EventProgramState.Parameters[1]);

        foreach (var tile in new[] { (17, 30, 40), (18, -1, 40), (18, 60, 40), (18, 30, 19), (18, 30, 61) })
        {
            StepAt(tile);
            Assert.Equal(0, native.EventProgramState.Result);
            Assert.Equal(1u, native.TargetAnimationId);
            Assert.Equal(123, native.ForceZ);
        }

        StepAt((18, y, z));
        Assert.Equal(1, native.EventProgramState.Result);
        Assert.Equal(0u, native.TargetAnimationId);
        Assert.Equal(123, native.ForceZ);
        StepAt((lowerX, lowerY, 11));
        Assert.Equal(-49152, native.ForceZ);
        Assert.Equal(EntityStatus.Normal, native.Status);

        foreach (var tile in new[] { (14, 36, 11), (22, 36, 11), (18, 31, 11), (18, 42, 11), (18, 36, 10), (18, 36, 12) })
        {
            StepAt(tile);
            Assert.Equal(0, native.EventProgramState.Result);
            Assert.Equal(-49152, native.ForceZ);
            Assert.Equal(EntityStatus.Normal, native.Status);
        }

        StepAt((lowerX, lowerY, 11));
        Assert.Equal(1, native.EventProgramState.Result);
        Assert.Equal(0, native.ForceZ);
        Assert.Equal(EntityStatus.Deactivated, native.Status);
        Assert.Equal(0, pair.Native.CameraBlockRemovals);
        Assert.Same(native, pair.Native.EntityFollowedByCamera); // C:138 does not retarget on completion.
        pair.StepCrew(10);
        Assert.Equal(EntityStatus.FlagToDestroy, native.Status); // Existing native E, not C:138.
        Assert.Equal(1, pair.Native.CameraBlockRemovals);
        Assert.Single(pair.Native.CameraChanges);

        void StepAt((int X, int Y, int Z) tile)
        {
            foreach (var scene in pair.Scenes)
            {
                var block = scene.Find(10);
                (block.TileX, block.TileY, block.TileZ) = tile;
            }

            pair.StepCrew(10);
        }
    }

    [Theory]
    [InlineData(390, 10, C, 138, 1124)]
    [InlineData(Map, 17, C, 138, 1124)]
    [InlineData(Map, 10, A, 138, 228)]
    [InlineData(Map, 10, F, 138, 400)]
    [InlineData(Map, 10, C, 10, 1124)]
    [InlineData(Map, 10, C, 139, 1168)]
    public void CameraDispatchDoesNotCaptureOtherMapsRecordsSlotsOrBytes(int map, int id, int slot, int program, int pc)
    {
        var scene = new Fixture(true, map);
        var entity = scene.AddEntity(id, 0);
        entity.ProgramIndexes[slot] = program;
        scene.Runner.RunScript(entity, slot);

        Assert.Equal((slot, pc), scene.Trace[0]);
        Assert.Equal(1, scene.Runner.ScriptRunCount);
    }

    [Fact]
    public void SailorAlreadyWaitingForBDoesNotTakeTheRevisitBranch_AndKeepsItsLookTimerAcrossF()
    {
        var pair = new Comparison();
        pair.StepCrew(11);
        foreach (var scene in pair.Scenes)
        {
            scene.SetFlag(860);
        }

        pair.StepCrew(11);
        Assert.Equal(0u, pair.Native.Find(11).TargetDirection);
        foreach (var scene in pair.Scenes)
        {
            scene.SetFlag(0x83E8);
        }

        pair.StepCrew(11);
        Assert.Equal(8u, pair.Native.Find(11).TargetDirection);
        foreach (var scene in pair.Scenes)
        {
            var sailor = scene.Find(11);
            sailor.ProgramIndexes[F] = 139;
            scene.Runner.RunScript(sailor, F);
            Assert.Contains((F, 400), scene.Trace);
            sailor.TargetDirection = 31;
        }

        for (var i = 0; i < 15; i++)
        {
            pair.StepCrew(11);
            Assert.Equal(8u, pair.Native.Find(11).TargetDirection);
        }

        pair.StepCrew(11);
        Assert.Equal(24u, pair.Native.Find(11).TargetDirection);
    }

    [Fact]
    public void RevisitingSailorPatrolsWithoutSignalling_EvenWhenTheIntroSignalIsAlreadyOn()
    {
        var pair = new Comparison();
        foreach (var scene in pair.Scenes)
        {
            scene.SetFlag(860);
            scene.SetFlag(0x83E8);
            var sailor = scene.Find(11);
            sailor.TargetDirection = 8;
            sailor.ForceAdjusted = 1;
        }

        var native = pair.Native.Find(11);
        pair.StepCrew(11);
        pair.StepCrew(11);
        foreach (var scene in pair.Scenes)
        {
            scene.Find(11).PosX = (256 << 16) - 1;
        }

        pair.StepCrew(11);
        Assert.Equal(8u, native.TargetDirection);
        foreach (var scene in pair.Scenes)
        {
            scene.Find(11).PosX = 256 << 16;
        }

        pair.StepCrew(11);
        pair.StepCrew(11);
        Assert.Equal(24u, native.TargetDirection);
        Assert.False(pair.Native.HasFlag(0x83EA));
        Assert.False(pair.Native.HasFlag(0x83E9));
        Assert.Empty(pair.Native.TileCopies);
        Assert.Empty(pair.Native.Sound.Requests);
    }

    [Fact]
    public void HatchWaitsForItsOwnFlag_AndResumesItsTimedCopyAfterAnInteraction()
    {
        var pair = new Comparison();
        foreach (var scene in pair.Scenes)
        {
            scene.SetFlag(860);
            scene.SetFlag(0x83E8);
            scene.Find(15).ForceAdjusted = 1;
        }

        pair.StepCrew(15);
        Assert.Empty(pair.Native.Sound.Requests);
        Assert.Empty(pair.Native.TileCopies);
        foreach (var scene in pair.Scenes)
        {
            scene.SetFlag(0x83EA);
        }

        pair.StepCrew(15);
        Assert.Equal(23, Assert.Single(pair.Native.TileCopies));
        foreach (var scene in pair.Scenes)
        {
            var sailor = scene.Find(15);
            sailor.ProgramIndexes[F] = 143;
            scene.Runner.RunScript(sailor, F);
            Assert.Contains((F, 400), scene.Trace);
            sailor.TargetAnimationId = 99;
            sailor.TargetDirection = 31;
        }

        for (var i = 0; i < 8; i++)
        {
            pair.StepCrew(15);
            Assert.Single(pair.Native.TileCopies);
        }

        Assert.Equal(5u, pair.Native.Find(15).TargetAnimationId);
        Assert.Equal(16u, pair.Native.Find(15).TargetDirection);
        pair.StepCrew(15);
        Assert.Equal(new[] { 23, 26 }, pair.Native.TileCopies);
        Assert.Equal(61, Assert.Single(pair.Native.Sound.Requests));
    }

    [Theory]
    [InlineData(390, 11, C, 139, 1168)]
    [InlineData(Map, 17, C, 139, 1168)]
    [InlineData(Map, 15, C, 139, 1168)]
    [InlineData(Map, 11, A, 139, 232)]
    [InlineData(Map, 11, F, 139, 400)]
    [InlineData(Map, 11, C, 11, 1168)]
    [InlineData(390, 15, C, 143, 1520)]
    [InlineData(Map, 11, C, 143, 1520)]
    [InlineData(Map, 15, A, 143, 280)]
    [InlineData(Map, 15, F, 143, 400)]
    [InlineData(Map, 15, C, 15, 1520)]
    public void CrewDispatchDoesNotCaptureOtherMapsRecordsSlotsOrBytes(int map, int id, int slot, int program, int pc)
    {
        var scene = new Fixture(true, map);
        var entity = id is 11 or 15 ? scene.Find(id) : scene.AddEntity(id, 0);
        entity.ProgramIndexes[slot] = program;
        scene.Runner.RunScript(entity, slot);

        Assert.Equal((slot, pc), scene.Trace[0]);
        Assert.Equal(1, scene.Runner.ScriptRunCount);
    }

    [Fact]
    public void CabinWalkRequires48WholePixels_AndLaunchBreakPrecedesGroundCheck()
    {
        var pair = new Comparison();
        foreach (var scene in pair.Scenes)
        {
            var cabin = scene.AddEntity(18, 146);
            cabin.Status = EntityStatus.Loaded;
            cabin.Flags = EntityFlags.Gravity | EntityFlags.Collidable;
            cabin.IsOnGround = 1;
            cabin.ForceZ = 123;
            cabin.EventProgramState.Result = 7;
        }

        pair.StepCabin();
        var native = pair.Native.Find(18);
        Assert.Equal(EntityStatus.Normal, native.Status);
        Assert.Equal(1, pair.Native.Runner.SpriteEventRunCount);
        Assert.Empty(pair.Native.CameraChanges);

        pair.StepCabin();
        Assert.Equal(18, Assert.Single(pair.Native.CameraChanges).Target);
        Assert.Equal(EntityFlags.Collidable, native.Flags);
        Assert.Equal(1u, native.TargetAnimationId);
        Assert.Equal(0u, native.TargetDirection);
        Assert.Equal(7, native.EventProgramState.Result);

        foreach (var scene in pair.Scenes)
        {
            scene.Find(18).PosY = -((48 << 16) - 1);
        }

        pair.StepCabin();
        Assert.Equal(1u, native.TargetAnimationId);
        Assert.Equal(123, native.ForceZ);
        foreach (var scene in pair.Scenes)
        {
            scene.Find(18).PosY = -(48 << 16);
        }

        pair.StepCabin();
        Assert.Equal(0u, native.TargetAnimationId);
        Assert.Equal(-65536, native.ForceZ);
        Assert.False(pair.Native.HasFlag(860));
        Assert.Equal(7, native.EventProgramState.Result);
        foreach (var scene in pair.Scenes)
        {
            var cabin = scene.Find(18);
            cabin.IsOnGround = 0;
            cabin.CollidedWithEntityZ = 1; // Only IsOnGround is tested by 0x70.
        }

        pair.StepCabin();
        Assert.Equal(0, native.EventProgramState.Result);
        Assert.False(pair.Native.HasFlag(860));
        foreach (var scene in pair.Scenes)
        {
            scene.Find(18).IsOnGround = -1;
        }

        pair.StepCabin();
        Assert.Equal(EntityStatus.FlagToDestroy, native.Status);
        Assert.Equal(1, native.EventProgramState.Result);
        Assert.Equal((true, EntityStatus.Normal, true, 0), Assert.Single(pair.Native.CabinExit));

        foreach (var scene in pair.Scenes)
        {
            scene.State.SetFlag(860, ~(1u << (860 & 31)));
            scene.Find(18).TickPrograms(); // A destroyed entity selects no slot.
            scene.Runner.RunScript(scene.Find(18), C); // Even a forced call after End is inert.
            Assert.False(scene.HasFlag(860));
            Assert.Equal(18, Assert.Single(scene.Destroyed));
            Assert.Equal(2, scene.CameraChanges.Count);
        }

        Assert.Empty(pair.Native.Trace);
        Assert.Equal((C, 1635), pair.Legacy.Trace[^1]);
    }

    [Theory]
    [InlineData(390, 18, C, 146, 1608)]
    [InlineData(Map, 17, C, 146, 1608)]
    [InlineData(Map, 18, F, 146, 400)]
    [InlineData(Map, 18, C, 18, 1608)]
    [InlineData(Map, 18, C, 145, 400)]
    public void CabinDispatchDoesNotCaptureOtherMapsRecordsSlotsOrBytes(int map, int id, int slot, int program, int pc)
    {
        var scene = new Fixture(true, map);
        var entity = scene.AddEntity(id, 0);
        entity.ProgramIndexes[slot] = program;
        scene.Runner.RunScript(entity, slot);

        Assert.Equal((slot, pc), scene.Trace[0]);
        Assert.Equal(1, scene.Runner.ScriptRunCount);
    }

    [Fact]
    public void BlockedPassPausesWait_EligibleExitRearmsWithoutUndoingSideEffects()
    {
        var pair = new Comparison();
        pair.Step();
        pair.Step();
        for (var i = 0; i < 12; i++)
        {
            pair.Step(freeze: GameState.PlayerControlBits.MenuOpen, x: 52);
        }

        for (var i = 0; i < 367; i++)
        {
            pair.Step();
        }

        Assert.Empty(pair.Native.Spawns);
        pair.Step();
        Assert.Equal((382, 10, 0), Assert.Single(pair.Native.Spawns));

        pair.Step(x: 52);
        Assert.Equal(Locked, pair.Native.State.PlayerControlFlags);
        Assert.Equal((444, 920, 80), Position(pair.Native.Player));
        pair.Step(x: 51, y: 59); // Inclusive edge; runs the entry again.
        Assert.Equal((804, 872, 0), Position(pair.Native.Player));
        for (var i = 0; i < 368; i++)
        {
            pair.Step();
        }

        Assert.Single(pair.Native.Spawns);
        pair.Step();
        Assert.Equal((753, 10, 0), pair.Native.Spawns[1]);
    }

    [Fact]
    public void CompletedIntroStaysInertEvenWhenFlagIsCleared_UntilRearmed()
    {
        var pair = new Comparison();
        foreach (var scene in pair.Scenes)
        {
            scene.SetFlag(860);
            scene.State.PlayerControlFlags = Locked;
        }

        pair.Step();
        Assert.Equal(Locked, pair.Native.State.PlayerControlFlags); // Visiting must not even unlock.
        Assert.Empty(pair.Native.CameraChanges);
        Assert.Equal((ushort)17, pair.Native.State.MapIdToInternalMapIndexTable[17]);
        foreach (var scene in pair.Scenes)
        {
            scene.State.SetFlag(860, ~(1u << (860 & 31)));
        }

        pair.Step();
        Assert.Empty(pair.Native.CameraChanges);
        pair.Step(x: -1);
        pair.Step();
        Assert.Equal(6, Assert.Single(pair.Native.CameraChanges).Target);
    }

    [Theory]
    [InlineData(false)]
    [InlineData(true)]
    public void ReloadedV1SaveKeepsRemapsAndPersistentFlag_ButNotTemporaryFlagOrMapProgress(bool finished)
    {
        var beforeSave = new Fixture(true);
        for (var i = 0; i < (finished ? 925 : 554); i++)
        {
            beforeSave.Step();
        }

        if (finished)
        {
            beforeSave.SetFlag(860);
            beforeSave.Step();
        }

        Assert.True(beforeSave.HasFlag(0x83E8));
        Assert.Equal(finished ? OtherControl : Locked, beforeSave.State.PlayerControlFlags);

        var directory = Directory.CreateTempSubdirectory("ship-intro-save-");
        try
        {
            var saves = new SaveGameService(directory.FullName);
            var result = saves.Save("intro", SaveGame.Capture(beforeSave.State, Map, 18, 57, 5), SaveGameFormat.Json);
            Assert.True(result.Status == SaveGameSaveStatus.Saved, result.Message);
            var load = saves.TryLoad<SaveGame>("intro", out var restored);
            Assert.True(load.IsLoaded, load.Message);
            Assert.NotNull(restored);
            Assert.Equal(1, restored.LoadedDataVersion);
            var pair = new Comparison();
            foreach (var scene in pair.Scenes)
            {
                scene.State.InstallForMapEntry();
                scene.State.ResetSessionForLoad();
                restored.ApplyTo(scene.State);
                Assert.Equal(finished, scene.HasFlag(860));
                Assert.False(scene.HasFlag(0x83E8));
                Assert.Equal((ushort)439, scene.State.MapIdToInternalMapIndexTable[17]);
                Assert.Equal((ushort)443, scene.State.MapIdToInternalMapIndexTable[55]);
            }

            pair.Step();
            pair.Step();
            Assert.Empty(pair.Native.Spawns);
            if (finished)
            {
                Assert.Empty(pair.Native.CameraChanges);
                Assert.Equal((17, 29, 41), Position(pair.Native.Player));
                Assert.Equal(0u, pair.Native.State.PlayerControlFlags & GameState.PlayerControlBits.ControlLocked);
            }
            else
            {
                Assert.Equal(6, Assert.Single(pair.Native.CameraChanges).Target);
                Assert.Equal((444, 920, 80), Position(pair.Native.Player));
                Assert.Equal(GameState.PlayerControlBits.ControlLocked,
                    pair.Native.State.PlayerControlFlags & GameState.PlayerControlBits.ControlLocked);
            }
        }
        finally
        {
            directory.Delete(recursive: true);
        }
    }

    [Theory]
    [InlineData(390, 0, 129, 129, 300)]
    [InlineData(Map, 1, 129, 129, 300)]
    [InlineData(Map, 0, 130, 129, 300)]
    [InlineData(Map, 0, 129, 130, 400)]
    [InlineData(Map, 0, 1, 1, 300)]
    public void OnlyExactMapRecordAndBothLocalBytesOwnTheIntro(int map, int record, int original, int current, int pc)
    {
        var scene = new Fixture(true, map);
        var wrong = scene.NewRecord(record, original);
        wrong.ProgramBMap = current;
        scene.Step(events: [wrong]);

        Assert.Equal((B, pc), scene.Trace[0]);
        Assert.Equal(1, scene.Runner.ScriptRunCount);
    }

    [Fact]
    public void OtherSlotsRemainLegacyAndExistingBHandlersStillOwnTheirRecords()
    {
        var scene = new Fixture(true);
        for (uint flag = 861; flag <= 869; flag++)
        {
            scene.SetFlag(flag);
        }

        var other = scene.NewRecord(6, 135);
        var gate = scene.NewRecord(5, 134);
        MapEvent[] events = [other, scene.Record, gate]; // Record 0 need not be first in the compact list.
        scene.Step(events: events);
        Assert.Equal((B, 401), Assert.Single(scene.Trace));
        Assert.False(scene.HasFlag(870));
        scene.Step(events: events);
        Assert.Equal((B, 402), Assert.Single(scene.Trace));
        Assert.True(scene.HasFlag(870));
        Assert.Equal(6, scene.Runner.ScriptRunCount);

        scene.Trace.Clear();
        foreach (var slot in new[] { C, F })
        {
            var entity = scene.AddEntity(19, 0);
            entity.ProgramIndexes[slot] = 129;
            scene.Runner.RunScript(entity, slot);
        }

        Assert.Equal(new[] { (C, 400), (F, 400) }, scene.Trace);
    }

    private static (int X, int Y, int Z) Position(EntityScriptProxy entity) =>
        (entity.PosX >> 16, entity.PosY >> 16, entity.PosZ >> 16);

    private sealed class Comparison(bool useBlocks = false, bool useSailorRoutines = false, bool useGulls = false)
    {
        public Fixture Legacy { get; } = new(false, useBlocks: useBlocks, useSailorRoutines: useSailorRoutines, useGulls: useGulls);
        public Fixture Native { get; } = new(true, useBlocks: useBlocks, useSailorRoutines: useSailorRoutines, useGulls: useGulls);
        public Fixture[] Scenes => [Legacy, Native];

        public void Step(bool runEntities = false, uint freeze = 0, int x = 18, int y = 57)
        {
            Legacy.Step(runEntities, freeze, x, y);
            Native.Step(runEntities, freeze, x, y);
            Assert.Equal(Legacy.State.PlayerControlFlags, Native.State.PlayerControlFlags);
            Assert.Equal(Legacy.State.MapIdToInternalMapIndexTable, Native.State.MapIdToInternalMapIndexTable);
            Assert.Equal(Position(Legacy.Record.Entity!), Position(Native.Record.Entity!));
            Assert.Equal(Legacy.Record.EventData.Result, Native.Record.EventData.Result);
            Assert.Equal(Legacy.Record.ProgramBMap, Native.Record.ProgramBMap);
            Assert.Equal(Legacy.CameraChanges, Native.CameraChanges);
            Assert.Equal(Legacy.Spawns, Native.Spawns);
            Assert.Equal(Legacy.FlagOrder, Native.FlagOrder);
            Assert.Equal(Legacy.TileCopies, Native.TileCopies);
            Assert.Equal(Legacy.Destroyed, Native.Destroyed);
            Assert.Equal(Legacy.Sound.Requests, Native.Sound.Requests);
            Assert.Equal(Legacy.SpawnedEntities.Select(Snapshot), Native.SpawnedEntities.Select(Snapshot));
            Assert.Equal(Legacy.CabinExit, Native.CabinExit);
            Assert.Equal(Legacy.HatchTimeline, Native.HatchTimeline);
            Assert.Equal(Legacy.HatchDestroyedAt, Native.HatchDestroyedAt);
            Assert.DoesNotContain(Native.Trace, step => step.Slot == B);
            Assert.DoesNotContain(Native.Trace, IsCabin);
            Assert.DoesNotContain(Native.Trace, step => step.Slot == C && step.Pc is >= 1356 and <= 1503);
            Assert.DoesNotContain(Native.Trace, step => step.Slot == C && step.Pc is (>= 1168 and <= 1353) or (>= 1520 and <= 1605));
            Assert.DoesNotContain(Native.Trace, step => step.Slot == C && step.Pc is >= 1124 and <= 1164);
            Assert.Equal(Legacy.Trace.Where(step => step.Slot == A
                    && (!useBlocks || step.Pc is not (132 or 133 or 228 or 229))
                    && (!useSailorRoutines || step.Pc is not (>= 232 and <= 298))),
                Native.Trace.Where(step => step.Slot == A));
            if (useSailorRoutines)
            {
                Assert.DoesNotContain(Native.Trace, step => step.Slot == C && step.Pc is >= 1504 and <= 1518);
            }
            if (useBlocks)
            {
                Assert.DoesNotContain(Native.Trace, step => step.Slot == C && step.Pc is >= 772 and <= 865);
                Assert.Equal(Legacy.BlockCellChanges, Native.BlockCellChanges);
                Assert.Equal(Legacy.HasFlag(BlockZoneFlag), Native.HasFlag(BlockZoneFlag));
            }
            Assert.Equal(Legacy.Runner.ScriptRunCount, Native.Runner.ScriptRunCount);
            Assert.Equal(Legacy.CameraBlockRemovals, Native.CameraBlockRemovals);
            Assert.Equal(Legacy.CameraPoseOnTakeover, Native.CameraPoseOnTakeover);
        }

        public void StepCrew(int id)
        {
            foreach (var scene in Scenes)
            {
                scene.Trace.Clear();
                scene.Find(id).TickPrograms();
            }

            Assert.Empty(Native.Trace);
            Assert.Equal(CrewSnapshot(Legacy.Find(id)), CrewSnapshot(Native.Find(id)));
            Assert.Equal(Legacy.CameraChanges, Native.CameraChanges);
            Assert.Equal(Legacy.HasFlag(860), Native.HasFlag(860));
            Assert.Equal(Legacy.HasFlag(0x83EA), Native.HasFlag(0x83EA));
            Assert.Equal(Legacy.HasFlag(0x83E9), Native.HasFlag(0x83E9));
            Assert.Equal(Legacy.TileCopies, Native.TileCopies);
            Assert.Equal(Legacy.Sound.Requests, Native.Sound.Requests);
            Assert.Equal(Legacy.Destroyed, Native.Destroyed);
        }

        public void StepCabin() => StepCrew(18);

        private static bool IsCabin((int Slot, int Pc) step) =>
            step.Slot == C && step.Pc is >= 1608 and <= 1635;

        private static (EntityStatus Status, uint Flags, uint Animation, uint Direction, int ForceZ, int Result) CrewSnapshot(EntityScriptProxy entity) =>
            (entity.Status, entity.Flags, entity.TargetAnimationId, entity.TargetDirection, entity.ForceZ, entity.EventProgramState.Result);

        private static ((int Id, int X, int Y, int Z, bool JoinsBirthTick) Position,
            (EntityStatus Status, uint Flags, uint Animation, uint Direction, int ForceZ, int Result) Script)
            Snapshot(EntityScriptProxy entity) =>
            ((entity.EntityRefId, entity.PosX, entity.PosY, entity.PosZ, entity.JoinsBirthTick), CrewSnapshot(entity));
    }

    private sealed class Fixture : IEntityWorldContext
    {
        private readonly ContactHost _host;
        private readonly bool _useGulls;
        private readonly List<EntityScriptProxy> _entities = new();
        private readonly CellsRecords _cells = new()
        {
            Walkability = new int[52 * 60], GroundProperty = new int[52 * 60],
            Slope = new int[52 * 60], Height = new int[52 * 60],
            TileId = new int[52 * 60], WallTilesOffset = Enumerable.Repeat(-1, 52 * 60).ToArray(),
        };
        private EntityScriptProxy? _camera;
        private (bool Flag, EntityStatus Status) _cabinCameraReturn;
        private int _tick;

        public Fixture(bool native, int map = Map, bool useBlocks = false, bool useSailorRoutines = false,
            bool useGulls = false, bool useAmbience = false)
        {
            _useGulls = useGulls;
            SoundPlayer = Sound;
            Runner = new EventProgramRunner(ShipIntroPrograms.Create(map, includeAmbientBody: useGulls || useAmbience), State, this)
            {
                ShipIntroEnabled = native,
                ShipAmbienceEnabled = native && useAmbience,
                ShipCabinArrivalEnabled = native,
                ShipCameraEnabled = native,
                ShipBlocksEnabled = native && useBlocks,
                ShipSailorRoutinesEnabled = native && useSailorRoutines,
                ShipSailorsEnabled = native && useSailorRoutines,
                ShipGullsEnabled = native && useGulls,
                ShipCrewRelaysEnabled = native,
                ShipProgressionEnabled = native,
                Sailor12Enabled = native,
            };
            Runner.TraceSink = step => Trace.Add((step.ProgramSlot, step.CodeIndex));
            _host = new ContactHost(Runner);
            Player = AddEntity(0, 0, 17, 29, 41);
            Player.IsPlayer = true;
            AddEntity(6, 0, 200, 300, 20);
            AddEntity(11, 139);
            AddEntity(12, 140);
            AddEntity(15, 143);
            Record = NewRecord(0, 129);

            foreach (var row in new[] { 20, 23, 26 })
            {
                _cells.TileId[row * 52] = row;
                _cells.TileId[(row + 1) * 52] = row + 1;
                _cells.GroundProperty[row * 52] = 2 * row;
                _cells.GroundProperty[(row + 1) * 52] = 2 * (row + 1);
            }

            Assert.True(CellStore.TryCreate(_cells, 52, 60, "ship intro fixture", out var cells));
            CellMutator = cells!;
            cells!.CellsMutated += affected =>
            {
                if (affected.Count == 1)
                {
                    var index = affected[0];
                    BlockCellChanges.Add((index % 52, index / 52, _cells.Walkability[index], HasFlag(BlockZoneFlag)));
                    return;
                }

                const int top = 37 * 52 + 18;
                const int bottom = top + 52;
                Assert.Equal(new[] { top, bottom }, affected);
                TileCopies.Add(_cells.TileId[top]);
                HatchTimeline.Add((_tick, Sound.Requests.Count, Position(Find(15)),
                    (_cells.TileId[top], _cells.TileId[bottom], _cells.GroundProperty[top], _cells.GroundProperty[bottom])));
            };
        }

        public GameState State { get; } = new() { PlayerControlFlags = OtherControl };
        public EntityScriptProxy Player { get; }
        public EntityScriptProxy PlayerEntity => Player;
        public IReadOnlyList<EntityScriptProxy> SpawnedEntities => _entities;
        public ICellMutator CellMutator { get; }
        public RecordingSoundPlayer Sound { get; } = new();
        public ISoundPlayer SoundPlayer { get; set; }
        public NavigationGrid2D? NavigationGrid { get; set; }
        public MapEvent Record { get; }
        public EventProgramRunner Runner { get; }
        public List<(int Slot, int Pc)> Trace { get; } = new();
        public List<(int Tick, int Target, uint Control, bool Released)> CameraChanges { get; } = new();
        public List<(int Tick, int Record, int Parent)> Spawns { get; } = new();
        public List<int> TileCopies { get; } = new();
        public List<(int X, int Y, int Walkability, bool ZoneFlag)> BlockCellChanges { get; } = new();
        public List<int> Destroyed { get; } = new();
        public List<uint> FlagOrder { get; } = new();
        public List<(bool FlagAtCamera, EntityStatus StatusAtCamera, bool FlagAtDestroy, int CameraAtDestroy)> CabinExit { get; } = new();
        public List<(int Tick, int SoundCount, (int X, int Y, int Z) Position, (int, int, int, int) Cells)> HatchTimeline { get; } = new();
        public int HatchDestroyedAt { get; private set; }
        public uint HatchAnimationAtDestroy { get; private set; }
        public int CabinLandingTick { get; set; } = 1703;
        public int CameraTravelLimitTick { get; set; } = 553;
        public int CameraLowerDeckTick { get; set; } = 1023;
        public int CameraBlockRemovals => _host.Destroyed.Count(entry => entry.Entity.EntityRefId == 10);
        public (uint Animation, uint Direction) CameraPoseOnTakeover { get; private set; }
        public bool InterruptWalksWithCollision { get; set; }
        public Action<EntityScriptProxy, int>? BeforeSpawn { get; set; }

        public EntityScriptProxy? EntityFollowedByCamera
        {
            get => _camera;
            set
            {
                _camera = value;
                CameraChanges.Add((_tick, value?.EntityRefId ?? -1, State.PlayerControlFlags, HasFlag(0x83E8)));
                if (value?.EntityRefId == 10)
                {
                    CameraPoseOnTakeover = (value.TargetAnimationId, value.TargetDirection);
                }

                if (value == Player && _entities.LastOrDefault(entity => entity.EntityRefId == 18) is { } cabin)
                {
                    _cabinCameraReturn = (HasFlag(860), cabin.Status);
                }
            }
        }

        public bool HasFlag(uint id) => (State.GetFlag(id) & (1u << (int)(id & 31))) != 0;
        public void SetFlag(uint id) => State.AddFlag(id, 1u << (int)(id & 31));
        public EntityScriptProxy Find(int id) => _entities.Single(entity => entity.EntityRefId == id);

        public MapEvent NewRecord(int record, int program) =>
            new() { Id = record, ProgramBMap = program, OriginalProgramBMap = program, X2 = 51, Y2 = 59, Entity = Player };

        public EntityScriptProxy AddEntity(int id, int program, int x = 0, int y = 0, int z = 0)
        {
            var entity = new EntityScriptProxy
            {
                EntityRefId = id, Status = EntityStatus.Normal, EventTrigger = ScriptHelper.ProgramUnknown,
                PosX = x << 16, PosY = y << 16, PosZ = z << 16,
                ScriptHost = _host,
            };
            entity.ProgramIndexes[C] = program;
            _entities.Add(entity);
            return entity;
        }

        public EntityScriptProxy AddStaticBlock(int id)
        {
            var block = AddEntity(id, id == 5 ? 133 : 0);
            block.Status = EntityStatus.Loaded;
            block.ProgramIndexes[A] = 133;
            block.Flags = EntityFlags.Gravity | EntityFlags.Collidable;
            return block;
        }

        public EntityScriptProxy PrepareSailorLoad(int id)
        {
            var sailor = id is 11 or 12 or 15 ? Find(id) : AddEntity(id, id is 13 or 14 ? 128 + id : 0);
            sailor.ProgramIndexes[A] = 128 + id;
            sailor.Status = EntityStatus.Loaded;
            return sailor;
        }

        public EntityScriptProxy PrepareGullLoad(int id)
        {
            var gull = id == 6 ? Find(id) : AddEntity(id, 0, 200, 300, 20);
            gull.Status = EntityStatus.Loaded;
            gull.ProgramIndexes[A] = gull.ProgramIndexes[C] = 128 + id;
            gull.Flags = EntityFlags.WithShadowSize(EntityFlags.Gravity | EntityFlags.Collidable, 3);
            gull.TargetAnimationId = 91;
            gull.TargetDirection = 31;
            gull.ForceZ = 123;
            return gull;
        }

        public void SeedBlockCells()
        {
            foreach (var (x, y) in BlockCells)
            {
                var index = y * 52 + x;
                _cells.Walkability[index] = y == 37 ? 5 : 4;
                _cells.GroundProperty[index] = 0xA4;
                _cells.TileId[index] = 42;
            }
        }

        public (int Walkability, int Ground, int Tile) ReadBlockCell(int x, int y)
        {
            var index = y * 52 + x;
            return (_cells.Walkability[index], _cells.GroundProperty[index], _cells.TileId[index]);
        }

        public EntityScriptProxy SpawnEntityByRecordId(EntityScriptProxy logicEntity, int entityRecordId)
        {
            BeforeSpawn?.Invoke(logicEntity, entityRecordId);
            Spawns.Add((_tick, entityRecordId, logicEntity.EntityRefId));
            if (_useGulls && entityRecordId is >= 7 and <= 9)
            {
                return PrepareGullLoad(entityRecordId);
            }

            var spawned = AddEntity(entityRecordId, entityRecordId is 10 or 18 ? 128 + entityRecordId : 0);
            if (entityRecordId is 10 or 18)
            {
                spawned.Status = EntityStatus.Loaded;
            }

            if (entityRecordId == 10)
            {
                spawned.ProgramIndexes[A] = 138;
                spawned.Flags = EntityFlags.Gravity | EntityFlags.Collidable;
            }

            return spawned;
        }

        public void DestroyEntity(EntityScriptProxy entity)
        {
            if (entity.EntityRefId == 18)
            {
                CabinExit.Add((_cabinCameraReturn.Flag, _cabinCameraReturn.Status, HasFlag(860), _camera?.EntityRefId ?? -1));
            }
            else if (entity.EntityRefId == 15)
            {
                HatchDestroyedAt = _tick;
                HatchAnimationAtDestroy = entity.TargetAnimationId;
            }

            Destroyed.Add(entity.EntityRefId);
            entity.Status = EntityStatus.FlagToDestroy;
        }

        public void SetForcedCameraLookAt(int x, int y, int z) => throw new NotSupportedException();

        public void Step(bool runEntities = false, uint freeze = 0, int x = 18, int y = 57, MapEvent[]? events = null)
        {
            _tick++;
            Trace.Clear();
            Player.TileX = x;
            Player.TileY = y;
            State.PlayerControlFlags = (State.PlayerControlFlags & ~GameState.PlayerControlBits.GameplayBlockedMask) | freeze;
            WorldProxy.RunMapEventsPass(Player, events ?? [Record], Runner, State.PlayerControlFlags);
            ObserveFlags();
            if (!runEntities)
            {
                return;
            }

            // Births from B are already in the block; births during C enter the next block.
            var count = _entities.Count;
            for (var i = 1; i < count; i++)
            {
                var entity = _entities[i];
                if ((entity.ProgramIndexes[C] == 0 && entity.Status != EntityStatus.Loaded)
                    || (entity.Status is not (EntityStatus.Loaded or EntityStatus.Normal)
                        && !(entity.EntityRefId == 10 && entity.Status == EntityStatus.Deactivated)))
                {
                    continue;
                }

                // Synthetic physics: supply walk displacement, area arrivals and a controlled landing tick.
                if (entity.EntityRefId is 11 or 12 or 18 || (entity.EntityRefId == 15 && Sound.Requests.Count == 0))
                {
                    entity.PosX += 256 << 16;
                }

                if (entity.EntityRefId is 13 or 14 && entity.Status == EntityStatus.Normal)
                {
                    entity.PosX += 1 << 16;
                }

                if (entity.EntityRefId == 11)
                {
                    (entity.TileX, entity.TileY, entity.TileZ) = _tick switch
                    {
                        < 640 => (18, 36, 11),
                        640 => (18, 36, 12),
                        < 670 => (20, 38, 9),
                        _ => (19, 38, 9),
                    };
                }

                entity.ForceAdjusted = InterruptWalksWithCollision
                    && ((entity.EntityRefId == 11 && _tick == 619) || (entity.EntityRefId == 15 && _tick == 744)) ? 1 : 0;

                if (entity.EntityRefId == 10)
                {
                    (entity.TileX, entity.TileY, entity.TileZ) = _tick switch
                    {
                        var tick when tick < CameraTravelLimitTick => (19, 36, 20),
                        var tick when tick == CameraTravelLimitTick => (18, 36, 20),
                        var tick when tick < CameraLowerDeckTick => (18, 36, 12),
                        _ => (18, 36, 11),
                    };
                }

                entity.IsOnGround = _tick >= CabinLandingTick ? 1 : 0;
                entity.TickPrograms();
                ObserveFlags();
            }
        }

        private void ObserveFlags()
        {
            foreach (var flag in new[] { 0x83E8u, 0x83EAu, 0x83E9u, 860u })
            {
                if (HasFlag(flag) && !FlagOrder.Contains(flag))
                {
                    FlagOrder.Add(flag);
                }
            }
        }
    }
}
