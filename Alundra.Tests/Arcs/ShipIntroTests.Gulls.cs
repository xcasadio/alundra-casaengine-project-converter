#nullable enable
using System;
using System.Collections.Generic;
using System.Linq;
using Alundra.Audio;
using Alundra.Entities;
using Xunit;

namespace Alundra.Tests.Arcs;

public sealed partial class ShipIntroTests
{
    [Theory]
    [InlineData(6, 136)]
    [InlineData(7, 176)]
    [InlineData(8, 212)]
    [InlineData(9, 220)]
    public void GullLoadMatchesOnNewGameAndRevisit(int id, int pc)
    {
        foreach (var revisit in new[] { false, true })
        {
            var pair = new Comparison(useGulls: true);
            var legacy = Prepare(pair.Legacy);
            var native = Prepare(pair.Native);
            var legacySpawns = ObserveSpawn(pair.Legacy);
            var nativeSpawns = ObserveSpawn(pair.Native);
            pair.StepCrew(id);

            var gull = pair.Native.Find(id);
            Assert.Equal((A, pc), pair.Legacy.Trace[0]);
            Assert.Equal(A, gull.MapEventProgramId);
            Assert.Equal(EntityStatus.Normal, gull.Status);
            Assert.Equal(1, pair.Native.Runner.ScriptRunCount);
            Assert.Equal(0, pair.Native.Runner.SharedProgramStateForTests.Parameters[1]);
            Assert.Equal(31u, gull.TargetDirection);
            Assert.Equal(123, gull.ForceZ);
            var settles = revisit && id is 6 or 7;
            Assert.Equal(settles ? 12u : 10u, gull.TargetAnimationId);
            Assert.Equal(EntityFlags.Collidable | (settles ? EntityFlags.NoRiders : EntityFlags.Gravity), gull.Flags);
            Assert.Equal((revisit, id) switch
            {
                (true, 6) => (591, 584, 502),
                (true, 7) => (344, 584, 358),
                _ => (200, 300, 20),
            }, Position(gull));
            Assert.Equal(Position(pair.Legacy.Find(id)), Position(gull));
            Assert.Equal(id == 6 && !revisit, pair.Native.HasFlag(200));
            Assert.Equal(pair.Legacy.HasFlag(200), pair.Native.HasFlag(200));
            Assert.Equal(legacy, native);
            if (id == 6)
            {
                Assert.Equal(new GullSound(302, 91, 31, 123, EntityFlags.Collidable | EntityFlags.Gravity, false), Assert.Single(native));
            }
            else
            {
                Assert.Empty(native);
            }

            Assert.Equal(pair.Legacy.Spawns, pair.Native.Spawns);
            Assert.Equal(legacySpawns, nativeSpawns);
            if (revisit && id == 6)
            {
                Assert.Equal((7, (591, 584, 502), 12u, EntityFlags.Collidable | EntityFlags.NoRiders), Assert.Single(nativeSpawns));
                Assert.Equal((0, 7, 6), Assert.Single(pair.Native.Spawns));
                Assert.Equal(EntityStatus.Loaded, pair.Native.Find(7).Status);
                Assert.True(pair.Native.Find(7).JoinsBirthTick);
                pair.StepCrew(7);
                Assert.Equal((A, 176), pair.Legacy.Trace[0]);
                Assert.Equal((344, 584, 358), Position(pair.Native.Find(7)));
                Assert.Equal(12u, pair.Native.Find(7).TargetAnimationId);
                pair.StepCrew(6);
                pair.StepCrew(7);
                Assert.Equal(12u, gull.TargetAnimationId);
                Assert.Equal(12u, pair.Native.Find(7).TargetAnimationId);
                Assert.False(pair.Native.HasFlag(200)); // A never resumes after its Break.
                Assert.Single(native); // No flight sound for either revisiting gull.
            }
            else
            {
                Assert.Empty(nativeSpawns);
            }

            List<GullSound> Prepare(Fixture scene)
            {
                scene.PrepareGullLoad(id);
                scene.Runner.SharedProgramStateForTests.Parameters[1] = 77;
                if (revisit)
                {
                    scene.SetFlag(860);
                }

                return ObserveGullSound(scene, id);
            }
        }

        static List<(int Record, (int X, int Y, int Z) ParentPosition, uint Animation, uint Flags)> ObserveSpawn(Fixture scene)
        {
            var effects = new List<(int, (int, int, int), uint, uint)>();
            scene.BeforeSpawn = (parent, record) => effects.Add((record, Position(parent), parent.TargetAnimationId, parent.Flags));
            return effects;
        }
    }

    [Theory]
    [InlineData(6, 868, 32, 30, 8u)]
    [InlineData(7, 936, 23, 21, 24u)]
    [InlineData(8, 1004, 64, 62, 8u)]
    [InlineData(9, 1064, 64, 62, 24u)]
    public void GullFlightMatchesEveryPassIncludingRevisitAndExactWait(int id, int pc, int apex, int landing, uint heading)
    {
        foreach (var revisit in new[] { false, true })
        {
            var pair = new Comparison(useGulls: true);
            foreach (var scene in pair.Scenes)
            {
                scene.PrepareGullLoad(id);
                if (revisit)
                {
                    scene.SetFlag(860);
                }
            }

            pair.StepCrew(id);
            var expected = ObserveGullSound(pair.Legacy, id);
            var observed = ObserveGullSound(pair.Native, id);
            var gull = pair.Native.Find(id);
            Inject((0, 0, apex));
            FlightPass(pc);

            if (revisit && id <= 7)
            {
                Assert.Equal(31u, gull.TargetDirection);
                Assert.Equal(123, gull.ForceZ);
                Assert.Equal(12u, gull.TargetAnimationId);
                foreach (var scene in pair.Scenes)
                {
                    scene.State.SetFlag(860, ~(1u << (860 & 31)));
                }

                FlightPass(pc + 67);
                Assert.Empty(observed); // Changing 860 after End does not re-enter the flight.
                continue;
            }

            Assert.Equal(new GullSound(301, 10, heading, 123, EntityFlags.Collidable | EntityFlags.Gravity, id == 6),
                Assert.Single(observed));
            Assert.Equal(123, gull.ForceZ); // First Break precedes the force and tile test.
            var climb = pc + (id <= 7 ? 11 : 6);
            foreach (var tile in new[] { (-1, 59, apex), (52, 59, apex), (51, -1, apex), (51, 60, apex), (51, 59, apex - 1), (0, 0, apex + 1) })
            {
                Inject(tile, force: 1);
                FlightPass(climb);
                Assert.Equal(229376, gull.ForceZ);
                Assert.Equal(0, gull.EventProgramState.Result);
                Assert.Equal(10u, gull.TargetAnimationId);
            }

            Inject((51, 59, apex));
            FlightPass(climb);
            Assert.Equal(1, gull.EventProgramState.Result);
            Assert.Equal(10u, gull.TargetAnimationId);
            Inject((52, 60, apex + 1));
            FlightPass(climb + 15);
            Assert.Equal(11u, gull.TargetAnimationId);
            Assert.Equal(EntityFlags.Collidable | EntityFlags.NoRiders, gull.Flags);
            Assert.Equal(0, gull.ForceZ);

            for (var i = 1; i <= 63; i++)
            {
                Inject((0, 0, landing));
                FlightPass(i <= 62 ? climb + 29 : climb + 32);
                Assert.Equal(0, gull.ForceZ);
                Assert.Equal(11u, gull.TargetAnimationId);
                Assert.Single(observed);
            }

            Inject((52, 0, landing));
            FlightPass(climb + 33);
            Assert.Equal(-33024, gull.ForceZ);
            Assert.Equal(0, gull.EventProgramState.Result);
            Inject((0, 0, landing - 1), force: 1);
            FlightPass(climb + 33);
            Assert.Equal(-33024, gull.ForceZ);
            Assert.Equal(0, gull.EventProgramState.Result);
            Inject((0, 0, landing), force: 1);
            FlightPass(climb + 33);
            Assert.Equal(1, gull.EventProgramState.Result);
            Assert.Equal(-33024, gull.ForceZ);
            Assert.Equal(11u, gull.TargetAnimationId);
            Inject((-1, -1, landing + 1));
            FlightPass(climb + 48);
            Assert.Equal(12u, gull.TargetAnimationId);
            Assert.Equal(0, gull.ForceZ);
            Assert.Equal(id <= 7 ? 2 : 1, observed.Count);
            if (id <= 7)
            {
                Assert.Equal(new GullSound(301, 11, heading, 0, EntityFlags.Collidable | EntityFlags.NoRiders, id == 6), observed[1]);
            }

            Inject((0, 0, apex), force: 17);
            FlightPass(climb + (id <= 7 ? 56 : 53));
            Assert.Equal(17, gull.ForceZ);
            Assert.Equal(12u, gull.TargetAnimationId);

            void Inject((int X, int Y, int Z) tile, int? force = null)
            {
                foreach (var scene in pair.Scenes)
                {
                    var bird = scene.Find(id);
                    (bird.TileX, bird.TileY, bird.TileZ) = tile;
                    if (force.HasValue)
                    {
                        bird.ForceZ = force.Value;
                    }
                }
            }

            void FlightPass(int legacyPc)
            {
                pair.StepCrew(id);
                Assert.Equal(C, gull.MapEventProgramId);
                Assert.Equal((C, legacyPc), pair.Legacy.Trace[0]);
                Assert.Equal(expected, observed);
                Assert.Equal(Position(pair.Legacy.Find(id)), Position(gull));
                Assert.Equal(pair.Legacy.Runner.ScriptRunCount, pair.Native.Runner.ScriptRunCount);
            }
        }
    }

    [Theory]
    [InlineData(390, 6, A, 134, 136)]
    [InlineData(390, 7, C, 135, 936)]
    [InlineData(Map, 5, A, 134, 136)]
    [InlineData(Map, 10, C, 136, 1004)]
    [InlineData(Map, 7, A, 134, 136)]
    [InlineData(Map, 8, C, 137, 1064)]
    [InlineData(Map, 8, A, 8, 212)]
    [InlineData(Map, 9, C, 9, 1064)]
    [InlineData(Map, 8, F, 136, 400)]
    public void GullDispatchLeavesOtherMapsOwnersSlotsAndBytesInterpreted(int map, int id, int slot, int program, int pc)
    {
        var scene = new Fixture(true, map, useGulls: true);
        var gull = id == 6 ? scene.Find(6) : scene.AddEntity(id, 0);
        gull.ProgramIndexes[slot] = program;
        scene.Runner.RunScript(gull, slot);

        Assert.Equal((slot, pc), scene.Trace[0]);
        Assert.Equal(1, scene.Runner.ScriptRunCount);
    }

    [Fact]
    public void AmbientB135StillRunsItsLegacyWaitAndSoundWithGullsEnabled()
    {
        var pair = new Comparison(useGulls: true);
        var records = pair.Scenes.Select(scene => scene.NewRecord(6, 135)).ToArray();
        for (var tick = 1; tick <= 123; tick++)
        {
            pair.Legacy.Step(events: [records[0]]);
            pair.Native.Step(events: [records[1]]);
            Assert.Equal(pair.Legacy.Trace, pair.Native.Trace);
            Assert.All(pair.Native.Trace, step => Assert.Equal(B, step.Slot));
            Assert.Equal(pair.Legacy.Sound.Requests, pair.Native.Sound.Requests);
            Assert.Equal(tick < 123 ? 1 : 2, pair.Native.Sound.Requests.Count);
        }

        Assert.Equal(new[] { 300, 300 }, pair.Native.Sound.Requests);
        Assert.Equal((B, 730), pair.Native.Trace[0]);
        Assert.Equal(123, pair.Native.Runner.ScriptRunCount);
    }

    private static List<GullSound> ObserveGullSound(Fixture scene, int id)
    {
        var sounds = new List<GullSound>();
        scene.SoundPlayer = new GullSoundPlayer(sound =>
        {
            var gull = scene.Find(id);
            sounds.Add(new(sound, gull.TargetAnimationId, gull.TargetDirection, gull.ForceZ, gull.Flags, scene.HasFlag(200)));
        });
        return sounds;
    }

    private readonly record struct GullSound(int Id, uint Animation, uint Direction, int ForceZ, uint Flags, bool LoadFlag);

    private sealed class GullSoundPlayer(Action<int> observe) : ISoundPlayer
    {
        public void PlaySfx(int sfxId) => observe(sfxId);
        public void RemixVoice(int sfxId, int left, int right) { }
        public void FlushFrameSounds() { }
        public void StopAllSfx() { }
    }
}
