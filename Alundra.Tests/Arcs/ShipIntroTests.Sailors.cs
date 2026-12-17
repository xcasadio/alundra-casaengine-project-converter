#nullable enable
using System.IO;
using Alundra.Entities;
using Alundra.SaveGames;
using CasaEngine.Framework.AI.Navigation;
using CasaEngine.Framework.SaveGames;
using Xunit;

namespace Alundra.Tests.Arcs;

public sealed partial class ShipIntroTests
{
    [Theory]
    [InlineData(11, 232, 0u)]
    [InlineData(12, 252, 0u)]
    [InlineData(13, 272, 1u)]
    [InlineData(14, 276, 1u)]
    [InlineData(15, 280, 5u)]
    [InlineData(16, 292, 9u)]
    [InlineData(17, 296, 9u)]
    public void SailorLoadMatchesLegacyInNewGameAndRevisit(int id, int pc, uint initialAnimation)
    {
        foreach (var revisit in new[] { false, true })
        {
            var pair = new Comparison(useSailorRoutines: true);
            foreach (var scene in pair.Scenes)
            {
                var sailor = scene.PrepareSailorLoad(id);
                sailor.TargetAnimationId = 87;
                sailor.TargetDirection = 31;
                sailor.PosX = 17 << 16;
                sailor.PosY = 19 << 16;
                sailor.PosZ = 41 << 16;
                sailor.EventProgramState.Result = 7;
                scene.Runner.SharedProgramStateForTests.Result = 3;
                scene.Runner.SharedProgramStateForTests.Parameters[1] = 42;
                if (revisit)
                {
                    scene.SetFlag(860);
                }
            }

            pair.StepCrew(id);
            var native = pair.Native.Find(id);
            Assert.Equal((A, pc), pair.Legacy.Trace[0]);
            Assert.Equal(A, native.MapEventProgramId);
            Assert.Equal(1, pair.Native.Runner.ScriptRunCount);
            Assert.Equal(revisit && id == 11 ? 1u : initialAnimation, native.TargetAnimationId);
            Assert.Equal(revisit && id == 12 ? 0u : 31u, native.TargetDirection);
            var expectedPosition = (revisit, id) switch
            {
                (true, 11) => (564, 376, 160),
                (true, 12) => (468, 832, 128),
                _ => (17, 19, 41),
            };
            Assert.Equal(expectedPosition, Position(native));
            Assert.Equal(Position(pair.Legacy.Find(id)), Position(native));
            Assert.Equal(7, native.EventProgramState.Result);
            Assert.Equal(revisit && id == 15 ? 1 : 3, pair.Native.Runner.SharedProgramStateForTests.Result);
            Assert.Equal(pair.Legacy.Runner.SharedProgramStateForTests.Result, pair.Native.Runner.SharedProgramStateForTests.Result);
            Assert.Equal(0, pair.Native.Runner.SharedProgramStateForTests.Parameters[1]);
            if (revisit && id == 15)
            {
                Assert.Equal(EntityStatus.FlagToDestroy, native.Status);
                Assert.Equal(15, Assert.Single(pair.Native.Destroyed));
                Assert.Equal(5u, pair.Native.HatchAnimationAtDestroy);
                Assert.Equal(pair.Legacy.HatchAnimationAtDestroy, pair.Native.HatchAnimationAtDestroy);
                pair.StepCrew(id);
                Assert.Equal(15, Assert.Single(pair.Native.Destroyed));
                Assert.Equal(1, pair.Native.Runner.ScriptRunCount);
            }
            else
            {
                Assert.Equal(EntityStatus.Normal, native.Status);
                Assert.Empty(pair.Native.Destroyed);
            }
        }
    }

    [Theory]
    [InlineData(13, 1504, 180, false, 862u)]
    [InlineData(14, 1512, 192, true, 864u)]
    public void SailorPatrolResumesAfterFAndReversesAtItsExactThreshold(int id, int pc, int distance, bool useY, uint spokeFlag)
    {
        var pair = new Comparison(useSailorRoutines: true);
        foreach (var scene in pair.Scenes)
        {
            scene.PrepareSailorLoad(id).TargetDirection = 31;
        }

        var native = pair.Native.Find(id);
        pair.StepCrew(id); // A initializes only.
        Assert.Equal(1u, native.TargetAnimationId);
        PatrolPass(pc); // C's opening Break.
        const int origin = 16 << 16;
        SetAxis(origin);
        PatrolPass(pc + 1); // Arm at the new position, not at the Break.
        SetAxis(origin - (distance << 16) + 1);
        PatrolPass(pc + 1);
        Assert.Equal(31u, native.TargetDirection);

        foreach (var scene in pair.Scenes)
        {
            var sailor = scene.Find(id);
            sailor.ProgramIndexes[F] = 128 + id;
            scene.Trace.Clear();
            scene.Runner.RunScript(sailor, F);
            Assert.True(scene.HasFlag(spokeFlag));
            Assert.Equal(F, sailor.MapEventProgramId);
            Assert.NotEqual(31u, sailor.TargetDirection);
            sailor.TargetAnimationId = 8; // Animation chosen while C is interrupted.
            sailor.ForceAdjusted = 1;
        }

        Assert.Empty(pair.Native.Trace);
        Assert.Equal((F, id == 13 ? 1660 : 1668), pair.Legacy.Trace[0]);
        PatrolPass(pc + 1);
        Assert.Equal(1u, native.TargetAnimationId);
        Assert.Equal(31u, native.TargetDirection); // One raw unit short, even with a collision stimulus.
        SetAxis(origin - (distance << 16));
        PatrolPass(pc + 1);
        Assert.Equal(15u, native.TargetDirection);
        Assert.Contains((C, pc), pair.Legacy.Trace); // Restart consumed its Break in the reversal pass.

        SetAxis(-50 << 16);
        PatrolPass(pc + 1); // New walk immediately arms, with a fresh origin.
        Assert.Equal(15u, native.TargetDirection);
        SetAxis((distance - 50) << 16);
        PatrolPass(pc + 1);
        Assert.Equal(31u, native.TargetDirection);

        void PatrolPass(int firstPc)
        {
            pair.StepCrew(id);
            Assert.Equal((C, firstPc), pair.Legacy.Trace[0]);
            Assert.Equal(C, native.MapEventProgramId);
            Assert.Equal(pair.Legacy.Runner.ScriptRunCount, pair.Native.Runner.ScriptRunCount);
        }

        void SetAxis(int value)
        {
            foreach (var scene in pair.Scenes)
            {
                var sailor = scene.Find(id);
                if (useY)
                {
                    sailor.PosY = value;
                }
                else
                {
                    sailor.PosX = value;
                }
            }
        }
    }

    [Fact]
    public void SailorPatrolKeepsTheExistingNavigationDetourUntilItFinishes()
    {
        var pair = new Comparison(useSailorRoutines: true);
        foreach (var scene in pair.Scenes)
        {
            var grid = new NavigationGrid2D(20, 10, 1f);
            for (var y = 0; y < 10; y++)
            {
                for (var x = 0; x < 20; x++)
                {
                    grid.SetCell(x, y, (x, y) == (5, 5) ? NavigationGridCell.Blocked
                        : new NavigationGridCell(true, 1f, NavigationLayerMask.All));
                }
            }

            scene.NavigationGrid = grid;
            var sailor = scene.PrepareSailorLoad(13);
            sailor.PosX = 108 << 16;
            sailor.PosY = 88 << 16;
            sailor.TargetDirection = 24;
        }

        pair.StepCrew(13); // A.
        pair.StepCrew(13); // C Break.
        pair.StepCrew(13); // Arm.
        foreach (var scene in pair.Scenes)
        {
            scene.Find(13).ForceAdjusted = 1;
        }

        pair.StepCrew(13);
        var detour = pair.Native.Find(13).WalkDetourPath;
        Assert.NotNull(detour);
        Assert.Equal(pair.Legacy.Find(13).WalkDetourPath!.Points, detour.Points);
        Assert.True(detour.Points.Count > 2);
        pair.StepCrew(13);
        Assert.Same(detour, pair.Native.Find(13).WalkDetourPath);
        foreach (var scene in pair.Scenes)
        {
            scene.Find(13).PosX += 180 << 16;
        }

        pair.StepCrew(13);
        Assert.Null(pair.Native.Find(13).WalkDetourPath);
        Assert.False(pair.Native.Find(13).WalkDetourAttempted);
    }

    [Fact]
    public void ReloadedIntroFlagSelectsSailorRevisitWithoutRestoringPatrolProgress()
    {
        var before = new Comparison(useSailorRoutines: true);
        foreach (var scene in before.Scenes)
        {
            scene.PrepareSailorLoad(13);
            scene.SetFlag(860);
        }

        before.StepCrew(13);
        before.StepCrew(13);
        before.StepCrew(13); // Save with a patrol armed at X=0.
        var directory = Directory.CreateTempSubdirectory("ship-sailor-load-");
        try
        {
            var saves = new SaveGameService(directory.FullName);
            var result = saves.Save("sailors", SaveGame.Capture(before.Native.State, Map, 18, 57, 5), SaveGameFormat.Json);
            Assert.True(result.Status == SaveGameSaveStatus.Saved, result.Message);
            var load = saves.TryLoad<SaveGame>("sailors", out var restored);
            Assert.True(load.IsLoaded, load.Message);
            Assert.NotNull(restored);
            Assert.Equal(1, restored.LoadedDataVersion);
            var pair = new Comparison(useSailorRoutines: true);
            foreach (var scene in pair.Scenes)
            {
                scene.State.InstallForMapEntry();
                scene.State.ResetSessionForLoad();
                restored.ApplyTo(scene.State);
                Assert.True(scene.HasFlag(860));
                scene.PrepareSailorLoad(11);
                scene.PrepareSailorLoad(12);
                scene.PrepareSailorLoad(13).PosX = 220 << 16;
                scene.PrepareSailorLoad(15);
            }

            foreach (var id in new[] { 11, 12, 13, 15 })
            {
                pair.StepCrew(id);
            }

            Assert.Equal((564, 376, 160), Position(pair.Native.Find(11)));
            Assert.Equal((468, 832, 128), Position(pair.Native.Find(12)));
            Assert.Equal(15, Assert.Single(pair.Native.Destroyed));
            pair.StepCrew(13);
            Assert.Equal((C, 1504), Assert.Single(pair.Legacy.Trace));
            pair.StepCrew(13);
            Assert.Equal((C, 1505), Assert.Single(pair.Legacy.Trace));
            pair.StepCrew(13);
            Assert.Equal(0u, pair.Native.Find(13).TargetDirection); // X=220 is the new origin.
        }
        finally
        {
            directory.Delete(recursive: true);
        }
    }

    [Theory]
    [InlineData(390, 11, A, 139, 232)]
    [InlineData(390, 13, C, 141, 1504)]
    [InlineData(Map, 10, A, 139, 232)]
    [InlineData(Map, 18, A, 145, 296)]
    [InlineData(Map, 13, A, 142, 276)]
    [InlineData(Map, 13, A, 13, 272)]
    [InlineData(Map, 11, C, 141, 1504)]
    [InlineData(Map, 14, C, 141, 1504)]
    [InlineData(Map, 14, C, 14, 1512)]
    [InlineData(Map, 13, F, 142, 1668)]
    public void SailorRoutineSelectionLeavesOtherMapsOwnersSlotsAndBytesInterpreted(int map, int id, int slot, int program, int pc)
    {
        var scene = new Fixture(true, map, useSailorRoutines: true);
        var sailor = id == 11 ? scene.Find(11) : scene.AddEntity(id, 0);
        sailor.ProgramIndexes[slot] = program;
        scene.Runner.RunScript(sailor, slot);

        Assert.Equal((slot, pc), scene.Trace[0]);
        Assert.Equal(1, scene.Runner.ScriptRunCount);
    }
}
