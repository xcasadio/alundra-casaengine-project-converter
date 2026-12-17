#nullable enable
using System.IO;
using Alundra.Entities;
using Alundra.SaveGames;
using CasaEngine.Framework.SaveGames;
using Xunit;

namespace Alundra.Tests.Arcs;

public sealed partial class ShipIntroTests
{
    private const uint BlockZoneFlag = 0x8005;
    private static readonly (int X, int Y)[] BlockCells = [(17, 37), (18, 37), (17, 38), (18, 38), (19, 38)];

    [Theory]
    [InlineData(0, 132)]
    [InlineData(1, 132)]
    [InlineData(2, 132)]
    [InlineData(3, 132)]
    [InlineData(4, 132)]
    [InlineData(5, 132)]
    [InlineData(10, 228)]
    public void BlockLoadClearsOnlyGravityAndDoesNotRunC(int id, int pc)
    {
        var pair = new Comparison(useBlocks: true);
        foreach (var scene in pair.Scenes)
        {
            var block = id == 10 ? scene.SpawnEntityByRecordId(scene.Player, id) : scene.AddStaticBlock(id);
            block.ForceZ = 1234;
            block.TargetAnimationId = 9;
            block.EventProgramState.Result = 7;
            block.TickPrograms();

            Assert.Equal(EntityStatus.Normal, block.Status);
            Assert.Equal(A, block.MapEventProgramId);
            Assert.Equal(EntityFlags.Collidable, block.Flags);
            Assert.Equal(1234, block.ForceZ);
            Assert.Equal(9u, block.TargetAnimationId);
            Assert.Equal(7, block.EventProgramState.Result);
            Assert.Empty(scene.CameraChanges);
            Assert.Empty(scene.BlockCellChanges);
            Assert.Equal(1, scene.Runner.ScriptRunCount);
        }

        Assert.Empty(pair.Native.Trace);
        Assert.Equal(new[] { (A, pc), (A, pc + 1) }, pair.Legacy.Trace);
    }

    [Theory]
    [InlineData(15, 32, 25)]
    [InlineData(21, 40, 30)]
    public void BlockZoneMatchesLegacyThroughRefusalsAndReversals(int x, int y, int z)
    {
        var pair = NewBlockZone();
        var inside = (x, y, z);
        var outside = (18, 36, 24);
        var block = pair.Native.Find(5);
        foreach (var scene in pair.Scenes)
        {
            // Only the hero's tiles matter; give the program owner tiles inside the box.
            (scene.Find(5).TileX, scene.Find(5).TileY, scene.Find(5).TileZ) = inside;
            scene.Find(5).EventProgramState.Result = 7;
        }

        StepBlockZone(pair, inside, 772);
        Assert.Equal(7, block.EventProgramState.Result);
        Assert.Empty(pair.Native.BlockCellChanges);
        foreach (var denied in new[] { (14, 36, 27), (22, 36, 27), (18, 31, 27), (18, 41, 27), outside, (18, 36, 31) })
        {
            StepBlockZone(pair, denied, 773);
            Assert.Equal(0, block.EventProgramState.Result);
            Assert.Empty(pair.Native.BlockCellChanges);
        }

        StepBlockZone(pair, inside, 773);
        Assert.Equal(1, block.EventProgramState.Result);
        Assert.False(pair.Native.HasFlag(BlockZoneFlag));
        Assert.Equal(new[] { (17, 37, 4, false), (18, 37, 4, false) }, pair.Native.BlockCellChanges);

        StepBlockZone(pair, outside, 804); // Leaving during the Break does not cancel entry.
        Assert.Equal(1, block.EventProgramState.Result);
        Assert.True(pair.Native.HasFlag(BlockZoneFlag));
        Assert.Equal(new[] { (17, 38, 5, false), (18, 38, 5, false), (19, 38, 5, false) }, pair.Native.BlockCellChanges);

        StepBlockZone(pair, outside, 773);
        Assert.Equal(0, block.EventProgramState.Result);
        Assert.True(pair.Native.HasFlag(BlockZoneFlag));
        Assert.Equal(new[] { (17, 37, 5, true), (18, 37, 5, true) }, pair.Native.BlockCellChanges);

        StepBlockZone(pair, inside, 842); // Re-entry during the Break does not cancel exit.
        Assert.Equal(0, block.EventProgramState.Result);
        Assert.False(pair.Native.HasFlag(BlockZoneFlag));
        Assert.Equal(new[] { (17, 38, 4, true), (18, 38, 4, true), (19, 38, 4, true) }, pair.Native.BlockCellChanges);

        StepBlockZone(pair, inside, 773);
        StepBlockZone(pair, inside, 804);
        StepBlockZone(pair, inside, 773);
        Assert.True(pair.Native.HasFlag(BlockZoneFlag));
        Assert.Empty(pair.Native.BlockCellChanges);
        Assert.False(pair.Native.HasFlag(5)); // Same bit number in the persistent bank.
    }

    [Fact]
    public void BlockZoneResumesPendingRowsAfterAnotherSlot()
    {
        var pair = NewBlockZone();
        StepBlockZone(pair, (18, 36, 27), 772);
        StepBlockZone(pair, (18, 36, 27), 773);
        foreach (var scene in pair.Scenes)
        {
            var block = scene.Find(5);
            block.TargetAnimationId = 9;
            block.TargetDirection = 24;
            block.ProgramIndexes[F] = 133;
            scene.Trace.Clear();
            scene.Runner.RunScript(block, F);
            Assert.Equal((F, 400), Assert.Single(scene.Trace));
            block.TargetAnimationId = 2;
            block.TargetDirection = 0;
        }

        StepBlockZone(pair, (18, 36, 24), 804);
        Assert.Equal(9u, pair.Native.Find(5).TargetAnimationId);
        Assert.Equal(24u, pair.Native.Find(5).TargetDirection);
        Assert.True(pair.Native.HasFlag(BlockZoneFlag));
    }

    [Fact]
    public void BlockZoneReloadStartsWithMapCellsAndNoPendingTransition()
    {
        var beforeSave = NewBlockZone();
        StepBlockZone(beforeSave, (18, 36, 27), 772);
        StepBlockZone(beforeSave, (18, 36, 27), 773);
        StepBlockZone(beforeSave, (18, 36, 27), 804);
        StepBlockZone(beforeSave, (18, 36, 24), 773);
        Assert.True(beforeSave.Native.HasFlag(BlockZoneFlag)); // Exit suspended between its rows.
        beforeSave.Native.SetFlag(863);

        var directory = Directory.CreateTempSubdirectory("ship-block-save-");
        try
        {
            var saves = new SaveGameService(directory.FullName);
            var result = saves.Save("blocks", SaveGame.Capture(beforeSave.Native.State, Map, 18, 36, 24), SaveGameFormat.Json);
            Assert.True(result.Status == SaveGameSaveStatus.Saved, result.Message);
            var load = saves.TryLoad<SaveGame>("blocks", out var restored);
            Assert.True(load.IsLoaded, load.Message);
            Assert.NotNull(restored);
            Assert.Equal(1, restored.LoadedDataVersion);
            var pair = NewBlockZone();
            foreach (var scene in pair.Scenes)
            {
                scene.State.InstallForMapEntry();
                scene.State.ResetSessionForLoad();
                restored.ApplyTo(scene.State);
                Assert.True(scene.HasFlag(863));
                Assert.False(scene.HasFlag(BlockZoneFlag));
                Assert.Equal((5, 0xA4, 42), scene.ReadBlockCell(17, 37));
                Assert.Equal((4, 0xA4, 42), scene.ReadBlockCell(17, 38));
            }

            StepBlockZone(pair, (18, 36, 24), 772);
            StepBlockZone(pair, (18, 36, 24), 773);
            Assert.Empty(pair.Native.BlockCellChanges);
            StepBlockZone(pair, (18, 36, 27), 773);
            StepBlockZone(pair, (18, 36, 27), 804);
            Assert.True(pair.Native.HasFlag(BlockZoneFlag));
        }
        finally
        {
            directory.Delete(recursive: true);
        }
    }

    [Theory]
    [InlineData(390, 5, A, 133, 132)]
    [InlineData(390, 10, A, 138, 228)]
    [InlineData(390, 5, C, 133, 772)]
    [InlineData(Map, 6, A, 133, 132)]
    [InlineData(Map, 9, A, 138, 228)]
    [InlineData(Map, 4, C, 133, 772)]
    [InlineData(Map, 5, A, 5, 132)]
    [InlineData(Map, 5, C, 5, 772)]
    [InlineData(Map, 10, A, 10, 228)]
    [InlineData(Map, 5, A, 138, 228)]
    [InlineData(Map, 5, C, 138, 1124)]
    [InlineData(Map, 5, F, 133, 400)]
    public void BlockDispatchLeavesOtherMapsRecordsSlotsAndBytesInterpreted(int map, int id, int slot, int program, int pc)
    {
        var scene = new Fixture(true, map, useBlocks: true);
        var block = scene.AddEntity(id, 0);
        block.ProgramIndexes[slot] = program;
        scene.Runner.RunScript(block, slot);

        Assert.Equal((slot, pc), scene.Trace[0]);
        Assert.Equal(1, scene.Runner.ScriptRunCount);
    }

    private static Comparison NewBlockZone()
    {
        var pair = new Comparison(useBlocks: true);
        foreach (var scene in pair.Scenes)
        {
            scene.SeedBlockCells();
            scene.AddStaticBlock(5).TickPrograms();
        }

        return pair;
    }

    private static void StepBlockZone(Comparison pair, (int X, int Y, int Z) tile, int firstLegacyPc)
    {
        foreach (var scene in pair.Scenes)
        {
            (scene.Player.TileX, scene.Player.TileY, scene.Player.TileZ) = tile;
            scene.BlockCellChanges.Clear();
        }

        pair.StepCrew(5);
        Assert.Equal((C, firstLegacyPc), pair.Legacy.Trace[0]);
        Assert.Equal(pair.Legacy.BlockCellChanges, pair.Native.BlockCellChanges);
        Assert.Equal(pair.Legacy.HasFlag(BlockZoneFlag), pair.Native.HasFlag(BlockZoneFlag));
        Assert.Equal(pair.Legacy.Runner.ScriptRunCount, pair.Native.Runner.ScriptRunCount);
        foreach (var (x, y) in BlockCells)
        {
            var cell = pair.Native.ReadBlockCell(x, y);
            Assert.Equal(pair.Legacy.ReadBlockCell(x, y), cell);
            Assert.Equal(0xA4, cell.Ground);
            Assert.Equal(42, cell.Tile);
        }
    }
}
