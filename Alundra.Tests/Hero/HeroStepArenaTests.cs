#nullable enable
using System;
using System.Collections.Generic;
using System.Linq;
using System.Reflection;
using Xunit;
using Alundra.Hero;
using Alundra.Maps;
using Alundra.Rendering.Effects;
using Alundra.Session;
using Alundra.Tests.Audio;
using Alundra.Tests.Support;
using Alundra.Transitions;

namespace Alundra.Tests.Hero;

/// <summary>
/// E20.e2 T1 (docs/plan-e20-heros.md section 1.27c, (w1) and (w2)): the steps and the dust on the REAL world (<see cref="HitArena"/>: map 14 <c>Overworld 3,1-14</c>, the flat free cells of the oracle, the world's own <c>Update</c>, its counters pass, its effect stage, its
/// reading of <c>DustEffectId</c>), through the production path, where <see cref="HeroStepEffectsTests"/> uses the montage. The world has no sound player without a <c>Game</c>: a recorder is installed on the proxy (its setter is private, a test reaches it by reflection).
/// The generator advances at every tick in the world (E20.e0b1), so the forces of the clouds are not compared here (the creators have them, <c>StepDustEffectTests</c>): the identifiers, the ticks, the positions, the Z and the sounds are.
/// Against the T1 skeleton (the bodies are stubs) both tests are red.
/// </summary>
[Collection(MusicPlayerSingletonCollection.Name)]
public sealed class HeroStepArenaTests : IDisposable
{
    private readonly string _previousProjectPath = CasaEngine.Engine.Environment.EngineEnvironment.ProjectPath;

    private const int HeroPixelX = 100;
    private const int HeroPixelY = 96;

    public HeroStepArenaTests()
    {
        GameState.Instance.ResetForTests();
        WarpDirector.Instance.ResetForTests();
    }

    public void Dispose()
    {
        NativeEffects.StepDustCreatedForTests = null;
        CasaEngine.Engine.Environment.EngineEnvironment.ProjectPath = _previousProjectPath;
        GameState.Instance.ResetForTests();
        WarpDirector.Instance.ResetForTests();
    }

    /// <summary>The ticks of a played pad: for each tick, the sounds asked and the dust created (identifier, X and Y relative to the start, Z).</summary>
    private sealed record Played(List<List<int>> Sounds, List<List<(int Id, int X, int Y, int Z)>> Dust);

    private static Played Play(HitArena arena, Func<int, uint> hold, int ticks)
    {
        var recorder = new RecordingSoundPlayer();
        typeof(WorldProxy).GetProperty(nameof(WorldProxy.SoundPlayer))!.SetValue(arena.Arc.Proxy, recorder);
        var current = new List<(int Id, int X, int Y, int Z)>();
        NativeEffects.StepDustCreatedForTests = slot => current.Add((slot.TargetEffect, slot.X - arena.HeroStartX, slot.Y - arena.HeroStartY, slot.Z));
        var played = new Played(new List<List<int>> { new() }, new List<List<(int Id, int X, int Y, int Z)>> { new() });

        arena.Hero.FrameCounter = 0; // the oracle starts with +0x1C at 0 (the settling frames of the arena have counted up): the cadences of the sounds and of the dust are phases of this counter.
        arena.Begin();
        for (var tick = 1; tick <= ticks; tick++)
        {
            recorder.Requests.Clear();
            current.Clear();
            arena.Frame(hold(tick), 1);
            played.Sounds.Add(recorder.Requests.ToList());
            played.Dust.Add(current.ToList());
        }

        return played;
    }

    private static List<(int Id, int X, int Y, int Z)> OracleDust(RunOracleTrace trace, int tick)
        => trace.Journal(tick).Where(j => j.Kind == "effect" && j.Id is 6 or 7)
            .Select(j => (j.Id, (int)((long)Math.Round(j.X * 65536.0) - trace.Col("pos_x", 0)), (int)((long)Math.Round(j.Y * 65536.0) - trace.Col("pos_y", 0)), (int)Math.Round(j.Z * 65536.0))).ToList();

    [Fact]
    public void W1_TheRunOnTheRealWorld_LeavesACloudEveryFourTicks_BehindTheHero_AndSoundsTwelveEveryEightTicks()
    {
        // g7/R7-run-into-beannoid from (100, 96), no target: the preparation to the tick 25, the run from the tick 26, the first cloud at the tick 29, then every 4 ticks, the sound 12 every 8 from the tick 9. The oracle's journal gives the ticks and the positions.
        var trace = RunOracleTrace.Load("g7/R7-run-into-beannoid");
        using var arena = new HitArena("e2-w1", HeroPixelX, HeroPixelY, new List<int[]>());
        Assert.Equal(7, ((IScriptHost)arena.Arc.Proxy).DustEffectIndex); // the property of the map 14, read by the world.

        var played = Play(arena, tick => (uint)trace.Hold[tick], 58);

        var expectedTicks = Enumerable.Range(1, 58).Where(t => OracleDust(trace, t).Count > 0).ToList();
        Assert.Equal(new[] { 29, 33, 37, 41, 45, 49, 53, 57 }, expectedTicks); // the oracle itself.
        for (var tick = 1; tick <= 58; tick++)
        {
            Assert.True(OracleDust(trace, tick).SequenceEqual(played.Dust[tick]), $"tick {tick}: dust dll [{string.Join(";", played.Dust[tick])}], oracle [{string.Join(";", OracleDust(trace, tick))}]");
            var oracleStep = trace.Journal(tick).Any(j => j.Kind == "sound" && j.Id == 12);
            Assert.True(oracleStep == played.Sounds[tick].Contains(12), $"tick {tick}: the sound 12 asked {played.Sounds[tick].Contains(12)}, the oracle {oracleStep}");
        }

        Assert.Equal(new[] { 9, 17, 25, 33, 41, 49, 57 }, Enumerable.Range(1, 58).Where(t => played.Sounds[t].Contains(12)).ToArray());
    }

    [Fact]
    public void W2_TheLandingAfterAJump_OnTheRealWorld_AsksTheSoundEleven_AndMakesThreeCloudsUnderTheHero()
    {
        // P-jump of the oracle (docs/plan-e20-annexe/e20-e2/t0/replay/run1/outx/p/P-jump.dust.txt): Cross pressed at the tick 1, nothing else, 40 ticks: the landing at the tick 22, the sound 11 and three effects 7 at the hero, Z = 1; the hero does not move.
        using var arena = new HitArena("e2-w2", HeroPixelX, HeroPixelY, new List<int[]>());

        var played = Play(arena, tick => tick == 1 ? PadState.Cross : 0u, 30);

        Assert.Equal(new[] { 22 }, Enumerable.Range(1, 30).Where(t => played.Sounds[t].Contains(11)).ToArray());
        Assert.Equal(new[] { 22 }, Enumerable.Range(1, 30).Where(t => played.Dust[t].Count > 0).ToArray());
        Assert.Equal(new[] { (7, 0, 0, 1), (7, 0, 0, 1), (7, 0, 0, 1) }, played.Dust[22]);
    }
}
