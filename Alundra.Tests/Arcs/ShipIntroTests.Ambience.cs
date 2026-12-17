#nullable enable
using System.IO;
using System.Linq;
using Alundra.Maps;
using Alundra.SaveGames;
using Alundra.Session;
using Alundra.Tests.Support;
using CasaEngine.Framework.SaveGames;
using Xunit;

namespace Alundra.Tests.Arcs;

public sealed partial class ShipIntroTests
{
    [Theory]
    [InlineData(false)]
    [InlineData(true)]
    public void AmbientSoundMatchesThreeLegacyLoopsRegardlessOfIntroFlag(bool revisiting)
    {
        var pair = new AmbientComparison();
        foreach (var scene in new[] { pair.Legacy, pair.Native })
        {
            scene.State.PlayerControlFlags = Locked;
            if (revisiting)
            {
                scene.SetFlag(860);
            }
        }

        int[] firstCycle = [1, 123, 135, 377, 499, 621, 673];
        var expected = Enumerable.Range(0, 3).SelectMany(cycle => firstCycle.Select(pass => pass + cycle * 794)).Append(2383);
        var actual = Enumerable.Range(1, 2383).Where(_ => pair.Step()).ToArray();

        Assert.Equal(expected, actual);
        Assert.All(pair.Native.Sound.Requests, sound => Assert.Equal(300, sound));
        Assert.Equal(2383, pair.Native.Runner.ScriptRunCount);
        Assert.Equal(Locked, pair.Native.State.PlayerControlFlags);
        Assert.Equal(revisiting, pair.Native.HasFlag(860));
    }

    [Fact]
    public void AmbientPauseOutsideZoneDoesNotRearmUntilAnEligibleExit()
    {
        var pair = new AmbientComparison();
        Assert.True(pair.Step(x: 0, y: 0));
        for (var i = 0; i < 90; i++)
        {
            Assert.False(pair.Step());
        }

        for (var i = 0; i < 130; i++)
        {
            Assert.False(pair.Step(freeze: GameState.PlayerControlBits.MenuOpen, x: -1));
        }

        Assert.Equal(91, pair.Native.Runner.ScriptRunCount);
        for (var i = 0; i < 31; i++)
        {
            Assert.False(pair.Step());
        }

        Assert.True(pair.Step(x: 51, y: 59)); // Pass 123, excluding the pause.
        Assert.False(pair.Step(x: 52));
        Assert.Equal(123, pair.Native.Runner.ScriptRunCount);
        Assert.True(pair.Step()); // A real exit reset the record-local sequence.
        for (var i = 0; i < 121; i++)
        {
            Assert.False(pair.Step());
        }

        Assert.True(pair.Step()); // The restarted wait was 120, not the second wait of 10.
    }

    [Fact]
    public void AmbientCueRunsAfterTheProgressionRecordInTheSamePass()
    {
        foreach (var native in new[] { false, true })
        {
            var scene = new Fixture(native, useAmbience: true);
            var pass = 1;
            var cue = new PassStampedSoundPlayer(() => pass, () => scene.HasFlag(870) ? 1 : 0);
            scene.SoundPlayer = cue;
            MapEvent[] events = [scene.NewRecord(5, 134), scene.NewRecord(6, 135)];
            for (; pass <= 123; pass++)
            {
                if (pass == 123)
                {
                    for (uint flag = 861; flag <= 869; flag++)
                    {
                        scene.SetFlag(flag);
                    }
                }

                scene.Step(events: events);
                if (native)
                {
                    Assert.Empty(scene.Trace);
                }
            }

            Assert.Equal(new[] { (1, 300, 0), (123, 300, 1) }, cue.Played);
            Assert.Equal(246, scene.Runner.ScriptRunCount);
        }
    }

    [Fact]
    public void AmbientReloadWithIntroFlagRestartsTheLoop()
    {
        var before = new AmbientComparison();
        before.Native.SetFlag(860);
        before.Legacy.SetFlag(860);
        for (var i = 0; i < 123; i++)
        {
            before.Step();
        }

        Assert.Equal(new[] { 300, 300 }, before.Native.Sound.Requests);
        var directory = Directory.CreateTempSubdirectory("ship-ambience-save-");
        try
        {
            var saves = new SaveGameService(directory.FullName);
            var result = saves.Save("ambience", SaveGame.Capture(before.Native.State, Map, 18, 57, 5), SaveGameFormat.Json);
            Assert.True(result.Status == SaveGameSaveStatus.Saved, result.Message);
            var load = saves.TryLoad<SaveGame>("ambience", out var restored);
            Assert.True(load.IsLoaded, load.Message);
            Assert.NotNull(restored);
            Assert.Equal(1, restored.LoadedDataVersion);
            var after = new AmbientComparison();
            foreach (var scene in new[] { after.Legacy, after.Native })
            {
                scene.State.InstallForMapEntry();
                scene.State.ResetSessionForLoad();
                restored.ApplyTo(scene.State);
                Assert.True(scene.HasFlag(860));
            }

            Assert.Equal(new[] { 1, 123, 135 }, Enumerable.Range(1, 135).Where(_ => after.Step()));
        }
        finally
        {
            directory.Delete(recursive: true);
        }
    }

    [Theory]
    [InlineData(390, 6, 135, 135, 724)]
    [InlineData(Map, 5, 135, 135, 724)]
    [InlineData(Map, 7, 135, 135, 724)]
    [InlineData(Map, 6, 134, 135, 724)]
    [InlineData(Map, 6, 135, 130, 400)]
    [InlineData(Map, 6, 135, 7, 724)]
    public void AmbientDispatchDoesNotCaptureOtherMapsRecordsOrBytes(int map, int record, int original, int current, int pc)
    {
        var scene = new Fixture(true, map, useAmbience: true);
        var ambient = scene.NewRecord(record, original);
        ambient.ProgramBMap = current;
        scene.Step(events: [ambient]);
        Assert.Equal((B, pc), scene.Trace[0]);
        Assert.Equal(1, scene.Runner.ScriptRunCount);
    }

    [Fact]
    public void AmbientLocalByteDoesNotCaptureEntitySlotsAOrC()
    {
        var scene = new Fixture(true, useGulls: true, useAmbience: true);
        var gull = scene.PrepareGullLoad(7);
        gull.TickPrograms();
        Assert.Equal(A, gull.MapEventProgramId);
        Assert.Equal(10u, gull.TargetAnimationId);
        Assert.Empty(scene.Sound.Requests);
        gull.TickPrograms();
        Assert.Equal(C, gull.MapEventProgramId);
        Assert.Equal(24u, gull.TargetDirection);
        Assert.Equal(301, Assert.Single(scene.Sound.Requests));
        Assert.Empty(scene.Trace);
    }

    [Fact]
    public void AmbientLocalByteWithoutAMapEventOwnerStaysLegacy()
    {
        var scene = new Fixture(true, useAmbience: true);
        scene.Player.EventTrigger = 6;
        scene.Player.ProgramIndexes[B] = 135;
        scene.Runner.RunScript(scene.Player, B);
        Assert.Equal((B, 724), scene.Trace[0]);
        Assert.Equal(300, Assert.Single(scene.Sound.Requests));
    }

    private sealed class AmbientComparison
    {
        public Fixture Legacy { get; } = new(false, useAmbience: true);
        public Fixture Native { get; } = new(true, useAmbience: true);
        private MapEvent[]? _legacyRecords;
        private MapEvent[]? _nativeRecords;

        public bool Step(uint freeze = 0, int x = 18, int y = 57)
        {
            _legacyRecords ??= [Legacy.NewRecord(6, 135)];
            _nativeRecords ??= [Native.NewRecord(6, 135)];
            var before = Native.Sound.Requests.Count;
            Legacy.Step(freeze: freeze, x: x, y: y, events: _legacyRecords);
            Native.Step(freeze: freeze, x: x, y: y, events: _nativeRecords);
            Assert.Equal(Legacy.Sound.Requests, Native.Sound.Requests);
            Assert.Equal(Legacy.Runner.ScriptRunCount, Native.Runner.ScriptRunCount);
            Assert.Equal(Legacy.State.PlayerControlFlags, Native.State.PlayerControlFlags);
            Assert.Equal(Legacy.State.GameFlags, Native.State.GameFlags);
            Assert.Equal(Legacy.State.TemporaryFlags, Native.State.TemporaryFlags);
            Assert.Equal(_legacyRecords[0].EventData.Result, _nativeRecords[0].EventData.Result);
            Assert.Empty(Native.Trace);
            return Native.Sound.Requests.Count != before;
        }
    }
}
