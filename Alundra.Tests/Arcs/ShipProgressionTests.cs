using Alundra.Entities;
using Alundra.Events;
using Alundra.Maps;
using Alundra.SaveGames;
using Alundra.Session;
using CasaEngine.Framework.SaveGames;
using Xunit;

namespace Alundra.Tests.Arcs;

public sealed class ShipProgressionTests
{
    private const int Map = 389;
    private const int GateRecord = 5;
    private const int GateProgram = 134;
    private const uint CabinAnswer = 863;
    private const uint ProgressionComplete = 870;
    private const uint LaterEventObservedProgress = 900;
    private const int EarlierEventStart = 680;
    private const int GateStart = 688;
    private const int LaterEventStart = 724;
    private const int EntityEventStart = 744;

    [Theory]
    [InlineData(861)]
    [InlineData(862)]
    [InlineData(863)]
    [InlineData(864)]
    [InlineData(865)]
    [InlineData(866)]
    [InlineData(867)]
    [InlineData(868)]
    [InlineData(869)]
    public void ProgressionNeedsEveryFlag_AndRevisitsRearmTheInitialDelay(uint missing)
    {
        var legacy = new Scenario(native: false);
        var native = new Scenario(native: true);
        AssertSameWorld(legacy, native, complete: false, result: 0);
        SeedSailorFlags(legacy.State, missing);
        SeedSailorFlags(native.State, missing);

        void Tick(bool complete, int result, int x = 10, uint control = 0, params int[] legacyOffsets)
        {
            legacy.Step(x, control);
            native.Step(x, control);
            AssertSameWorld(legacy, native, complete, result);
            Assert.Equal(legacyOffsets, legacy.Trace.Select(entry => entry.Pc));
            Assert.Empty(native.Trace);
            Assert.Null(native.Gate.EventData.Codes);
        }

        Tick(false, 0, legacyOffsets: [688]);
        var failedChecks = missing <= 864 ? new[] { 689, 698, 688 }
            : missing <= 868 ? new[] { 689, 698, 699, 708, 688 }
            : new[] { 689, 698, 699, 708, 709, 718, 688 };
        Tick(false, 0, legacyOffsets: failedChecks);
        Set(legacy.State, missing);
        Set(native.State, missing);
        Tick(true, 1, legacyOffsets: [689, 698, 699, 708, 709, 718, 719, 722]);

        // Leaving the completed record armed must not write 870 a second time.
        Clear(legacy.State, ProgressionComplete);
        Clear(native.State, ProgressionComplete);
        Tick(false, 1, legacyOffsets: [722]);
        Tick(false, 0, x: 11);
        Tick(false, 0, control: GameState.PlayerControlBits.MenuOpen);
        Tick(false, 0, legacyOffsets: [688]);
        Tick(true, 1, legacyOffsets: [689, 698, 699, 708, 709, 718, 719, 722]);

        Clear(legacy.State, missing);
        Clear(native.State, missing);
        Tick(true, 0, x: 11);
        Tick(true, 0, legacyOffsets: [688]);
        Tick(true, 0, legacyOffsets: failedChecks);
        Assert.Equal(8, native.Runner.ScriptRunCount);
    }

    [Fact]
    public void ProgressionKeepsItsPlaceBetweenTheOtherMapEvents()
    {
        var legacy = new Scenario(native: false);
        var native = new Scenario(native: true);
        SeedSailorFlags(legacy.State, missing: CabinAnswer);
        SeedSailorFlags(native.State, missing: CabinAnswer);

        void StepWithNeighbours(Scenario run)
        {
            var earlier = run.NewMapEvent(4, 133);
            var later = run.NewMapEvent(6, 135);
            MapEvent[] ordered = [earlier, run.Gate, later];
            run.Step(events: ordered);
            Assert.False(Has(run.State, CabinAnswer));
            Assert.False(Has(run.State, ProgressionComplete));
            run.Step(events: ordered);
            Assert.True(Has(run.State, CabinAnswer));
            Assert.True(Has(run.State, ProgressionComplete));
            Assert.True(Has(run.State, LaterEventObservedProgress));
            Assert.Equal(6, run.Runner.ScriptRunCount);
        }

        StepWithNeighbours(legacy);
        StepWithNeighbours(native);
        AssertSameWorld(legacy, native, complete: true, result: 1);
        Assert.Contains(legacy.Trace, step => step is { Record: GateRecord, Pc: 719 });
        Assert.Equal(legacy.Trace.Where(step => step.Record != GateRecord), native.Trace);
        Assert.Equal(new[] { 4, 6 }, native.Trace.Select(step => step.Record).Distinct());
    }

    [Theory]
    [InlineData(false)]
    [InlineData(true)]
    public void VersionOneSavesRestoreFlagsButNotTheMapEventPhase(bool completedBeforeSave)
    {
        var source = new Scenario(native: false);
        SeedSailorFlags(source.State, missing: completedBeforeSave ? 0u : 869u);
        Set(source.State, 0x800C);
        source.Step();
        source.Step();
        Assert.Equal(completedBeforeSave, Has(source.State, ProgressionComplete));

        using var directory = new TemporarySaveDirectory();
        var saves = new SaveGameService(directory.Path);
        var save = saves.Save("ship", SaveGame.Capture(source.State, Map, 10, 10, 0), SaveGameFormat.Json);
        Assert.True(save.Status == SaveGameSaveStatus.Saved, save.Message);
        var load = saves.TryLoad<SaveGame>("ship", out var restored);
        Assert.True(load.IsLoaded, load.Message);
        Assert.NotNull(restored);
        Assert.Equal(1, restored.LoadedDataVersion);
        var legacy = new Scenario(native: false);
        var native = new Scenario(native: true);

        foreach (var run in new[] { legacy, native })
        {
            run.State.InstallForMapEntry();
            restored.ApplyTo(run.State);
            Assert.True(Has(run.State, CabinAnswer));
            Assert.Equal(completedBeforeSave, Has(run.State, ProgressionComplete));
            Assert.False(Has(run.State, 0x800C));
            run.Step();
        }

        AssertSameWorld(legacy, native, completedBeforeSave, result: 0);
        Assert.Equal(688, Assert.Single(legacy.Trace).Pc);
        if (!completedBeforeSave)
        {
            Set(legacy.State, 869);
            Set(native.State, 869);
        }

        legacy.Step();
        native.Step();
        AssertSameWorld(legacy, native, complete: true, result: 1);
        Assert.Empty(native.Trace);
    }

    [Theory]
    [InlineData(390, GateRecord, GateProgram, GateProgram, GateStart)]
    [InlineData(Map, 4, GateProgram, GateProgram, GateStart)]
    [InlineData(Map, GateRecord, 6, 6, GateStart)]
    [InlineData(Map, GateRecord, 133, GateProgram, GateStart)]
    [InlineData(Map, GateRecord, GateProgram, 133, EarlierEventStart)]
    public void SameProgramOrRecordOutsideTheExactMapEntrypointStaysLegacy(
        int map, int record, int original, int current, int expectedOffset)
    {
        var run = new Scenario(native: true, map);
        var mapEvent = run.NewMapEvent(record, original);
        mapEvent.ProgramBMap = current;
        run.Step(events: [mapEvent]);

        var instruction = Assert.Single(run.Trace);
        Assert.Equal((record, ScriptHelper.ProgramBMap, expectedOffset), (instruction.Record, instruction.Slot, instruction.Pc));
        Assert.NotNull(mapEvent.EventData.Codes);
        Assert.False(Has(run.State, ProgressionComplete));
    }

    [Fact]
    public void EntitySlotAndDirectSlotBCallCannotClaimTheMapEventOwner()
    {
        var run = new Scenario(native: true);
        var otherEntity = new EntityScriptProxy { EntityRefId = 6, EventTrigger = ScriptHelper.ProgramCTick };
        otherEntity.ProgramIndexes[ScriptHelper.ProgramCTick] = GateProgram;
        otherEntity.RunPickedEvent(run.Runner);
        Assert.Contains(run.Trace, step => step is { Slot: ScriptHelper.ProgramCTick, Pc: EntityEventStart });

        run.Trace.Clear();
        run.Hero.EventTrigger = GateRecord;
        run.Hero.ProgramIndexes[ScriptHelper.ProgramBMap] = GateProgram;
        run.Runner.RunScript(run.Hero, ScriptHelper.ProgramBMap);
        Assert.Equal(GateStart, Assert.Single(run.Trace).Pc);
        Assert.Equal(2, run.Runner.ScriptRunCount);
    }

    private static void AssertSameWorld(Scenario legacy, Scenario native, bool complete, int result)
    {
        Assert.Equal(legacy.State.GameFlags, native.State.GameFlags);
        Assert.Equal(legacy.State.TemporaryFlags, native.State.TemporaryFlags);
        Assert.Equal(legacy.State.PlayerControlFlags, native.State.PlayerControlFlags);
        Assert.Equal(legacy.Runner.ScriptRunCount, native.Runner.ScriptRunCount);
        Assert.Equal(legacy.Hero.EventTrigger, native.Hero.EventTrigger);
        Assert.Equal(legacy.Hero.MapEventProgramId, native.Hero.MapEventProgramId);
        Assert.Equal(legacy.Gate.ProgramBMap, native.Gate.ProgramBMap);
        Assert.Equal(result, legacy.Gate.EventData.Result);
        Assert.Equal(result, native.Gate.EventData.Result);
        Assert.Equal(complete, Has(native.State, ProgressionComplete));
    }

    private static void SeedSailorFlags(GameState state, uint missing)
    {
        for (uint flag = 861; flag <= 869; flag++)
        {
            if (flag != missing)
            {
                Set(state, flag);
            }
        }
    }

    private static uint Mask(uint flag) => 1u << (int)(flag & 31);
    private static bool Has(GameState state, uint flag) => (state.GetFlag(flag) & Mask(flag)) != 0;
    private static void Set(GameState state, uint flag) => state.AddFlag(flag, Mask(flag));
    private static void Clear(GameState state, uint flag) => state.SetFlag(flag, ~Mask(flag));

    private sealed class Scenario
    {
        public Scenario(bool native, int map = Map)
        {
            var codes = Enumerable.Repeat(0xFF, EntityEventStart + 1).ToArray();
            int[] earlier = [0x00, 0x05, 95, 3, 0xFF];
            // Only the gate reproduces documented bytes; the neighbours expose scheduler order.
            int[] gate =
            [
                0x00,
                0x33, 93, 3, 94, 3, 95, 3, 96, 3, 0x4B,
                0x33, 97, 3, 98, 3, 99, 3, 100, 3, 0x4B,
                0x33, 101, 3, 101, 3, 101, 3, 101, 3, 0x4B,
                0x05, 102, 3, 0xFF,
            ];
            int[] later = [0x00, 0x30, 102, 3, 8, 0, 0x02, 0xFA, 0xFF, 0x05, 132, 3, 0xFF];
            earlier.CopyTo(codes, EarlierEventStart);
            gate.CopyTo(codes, GateStart);
            later.CopyTo(codes, LaterEventStart);

            var document = new EventProgramDocument
            {
                MapIndex = map,
                EventCodesBTable = [0, 0, 0, 0, 0, EarlierEventStart, GateStart, LaterEventStart],
                EventCodesCTable = [0, 0, 0, 0, 0, 0, EntityEventStart],
                Codes = codes,
            };
            Runner = new EventProgramRunner(document, State)
            {
                ShipProgressionEnabled = native,
                ShipSailorsEnabled = native,
            };
            Runner.TraceSink = step => Trace.Add((Hero.EventTrigger, step.ProgramSlot, step.CodeIndex));
            Gate = NewMapEvent(GateRecord, GateProgram);
        }

        public GameState State { get; } = new();
        public EntityScriptProxy Hero { get; } = new() { IsPlayer = true, TileY = 10 };
        public MapEvent Gate { get; }
        public EventProgramRunner Runner { get; }
        public List<(int Record, int Slot, int Pc)> Trace { get; } = new();

        public MapEvent NewMapEvent(int id, int program) =>
            new() { Id = id, ProgramBMap = program, OriginalProgramBMap = program, X2 = 10, Y2 = 10, Entity = Hero };

        public void Step(int x = 10, uint control = 0, IReadOnlyList<MapEvent>? events = null)
        {
            Trace.Clear();
            Hero.TileX = x;
            WorldProxy.RunMapEventsPass(Hero, events ?? [Gate], Runner, control);
        }
    }

    private sealed class TemporarySaveDirectory : IDisposable
    {
        private readonly DirectoryInfo _directory = Directory.CreateTempSubdirectory("ship-progression-");
        public string Path => _directory.FullName;
        public void Dispose() => _directory.Delete(recursive: true);
    }
}
