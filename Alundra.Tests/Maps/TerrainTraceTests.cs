using System.Globalization;
using Alundra.Entities;
using Alundra.Events;
using Alundra.Hero;
using Alundra.Maps;
using Alundra.Maps.Loop;
using Alundra.Physics;
using Alundra.Session;
using Alundra.Tests.Support;
using AlundraCasaEngineProjectConverter.Readers;
using CasaEngine.Framework.Assets.TileMap;
using Microsoft.Xna.Framework;
using Newtonsoft.Json;
using Newtonsoft.Json.Linq;
using Xunit;

namespace Alundra.Tests.Maps;

public sealed class TerrainTraceTests
{
    private const string InputVariable = "ALUNDRA_TERRAIN_TRACE_PROJECT";
    private const float Step = 1f / 50f;
    private const string Header = "tick|x|y|z|vx|vy|vz|ground|grounded|cellX|cellY|height|slope|surface|walkability|mask|walkable|requestedX|resolvedX|blocked";

    private sealed record Scenario(string Name, string Map, Vector3 Start, float Dx, uint Mask, int Ticks);

    private static readonly Scenario[] Scenarios =
    [
        new("5-cell-36-7", "5", new Vector3(35 * 24 + 12, 7 * 16 + 8, 32), 2, 0x40, 20),
        new("5-cliff", "5", new Vector3(27 * 24 + 12, 19 * 16 + 8, 64), 2, 0x40, 25),
        new("5-step-blocked", "5", new Vector3(28 * 24 + 12, 19 * 16 + 8, 32), -2, 0x40, 15),
        new("5-class-b", "5", new Vector3(23 * 24 + 12, 6 * 16 + 8, 32), 2, 0x41, 20),
        new("5-class-base", "5", new Vector3(23 * 24 + 12, 6 * 16 + 8, 32), 2, 0x40, 20),
        new("249-ramp-11-21", "249", new Vector3(11 * 24 + 12, 21 * 16 + 8, 48), 2, 0x40, 22),
        new("249-blocked", "249", new Vector3(25 * 24 + 12, 7 * 16 + 8, 96), 2, 0x40, 20),
    ];

    [TerrainFact]
    [Trait("Category", "TerrainTrace")]
    public void Real_map_traces_match_and_are_deterministic()
    {
        var results = new List<(Scenario Scenario, string[] Lines)>();
        foreach (var scenario in Scenarios)
        {
            var actual = Run(scenario);
            AssertEqual(scenario.Name, actual, Run(scenario));
            results.Add((scenario, actual));

        }

        AssertCoverage(results);
        foreach (var (scenario, actual) in results)
        {
            var expectedPath = Path.Combine(RepositoryRoot(), "Alundra.Tests", "Maps", "TerrainTraces", scenario.Name + ".txt");
            Assert.True(File.Exists(expectedPath), $"Missing trace: {expectedPath}");
            AssertEqual(scenario.Name, File.ReadAllLines(expectedPath), actual);
        }
    }

    [TerrainFact]
    [Trait("Category", "TerrainTrace")]
    public void Surface_height_edit_changes_trace_at_the_expected_tick()
    {
        var scenario = Scenarios[0];
        var original = Run(scenario);
        var changed = Run(scenario, edit: true);
        var firstDifference = Enumerable.Range(1, scenario.Ticks)
            .FirstOrDefault(i => original[i] != changed[i]);
        Assert.Equal(1, firstDifference);
        Assert.NotEqual(original[firstDifference].Split('|')[18], changed[firstDifference].Split('|')[18]);
    }

    private static string[] Run(Scenario scenario, bool edit = false)
    {
        var source = Environment.GetEnvironmentVariable(InputVariable);
        Assert.False(string.IsNullOrWhiteSpace(source), $"Set {InputVariable} to an exported alundra-project.");
        var mapPath = scenario.Map == "5"
            ? @"Maps\Overworld\Overworld 1,0-5\tilemap\Overworld 1,0-5.tileMap"
            : @"Maps\Inoa\Inoa (inner)-249\tilemap\Inoa (inner)-249.tileMap";
        var temp = Directory.CreateTempSubdirectory("terrain-trace-").FullName;
        try
        {
            var copyMap = Path.Combine(temp, mapPath);
            var heroPath = @"Entities\Alundra\Alundra.entity";
            foreach (var relative in new[] { mapPath, heroPath })
            {
                var destination = Path.Combine(temp, relative);
                Directory.CreateDirectory(Path.GetDirectoryName(destination)!);
                File.Copy(Path.Combine(source!, relative), destination);
            }

            var document = JObject.Parse(File.ReadAllText(copyMap));
            if (edit)
            {
                var cells = JObject.Parse((string)document["custom_properties"]!["AlundraCells"]!);
                var index = 7 * 52 + 36;
                var cell = new SurfaceCell((int)cells["height"]![index]!, (int)cells["slope"]![index]!,
                    (int)cells["ground_property"]![index]!, (int)cells["walkability"]![index]!);
                cells["height"]![index] = cell.WithHeight(cell.Height + 1).Height;
                document["custom_properties"]!["AlundraCells"] = cells.ToString(Formatting.None);
                File.WriteAllText(copyMap, document.ToString());
            }

            var map = new TileMapData();
            map.Load(JObject.Parse(File.ReadAllText(copyMap)));
            Assert.True(CellsCollisionField.TryCreate(map, scenario.Name, out var field, out var records));
            var settings = HeroWorldFixture.LoadHeroControllerSettings(temp);
            settings.Gravity = 1250f;
            settings.MaxFallSpeed = 800f;
            settings.WalkabilityMask = scenario.Mask;
            var world = HeroWorldFixture.BuildWorld(field!);
            world.RuntimeSystems.CharacterMotion.FixedTimeStep = Step;
            var (entity, proxy) = HeroWorldFixture.BuildHeroPawn(world, settings, scenario.Start, new TestHost());
            world.Update(Step);

            var lines = new List<string> { Header };
            for (var tick = 1; tick <= scenario.Ticks; tick++)
            {
                var resolved = proxy.Controller!.Move(new Vector3(scenario.Dx, 0, 0));
                world.Update(Step);
                var position = entity.RootComponent!.Position;
                var velocity = proxy.Controller.Velocity;
                Assert.True(field!.TrySampleGround(position, 0, scenario.Mask, out var sample));
                var x = Math.Clamp((int)MathF.Floor(position.X) / 24, 0, map.MapSize.Width - 1);
                var y = Math.Clamp((int)MathF.Floor(position.Y) / 16, 0, map.MapSize.Height - 1);
                var index = y * map.MapSize.Width + x;
                lines.Add(string.Join("|", tick, Bits(position.X), Bits(position.Y), Bits(position.Z),
                    Bits(velocity.X), Bits(velocity.Y), Bits(velocity.Z), Bits(sample.GroundHeight),
                    proxy.Controller.IsGrounded ? 1 : 0, x, y, records!.Height[index], records.Slope[index],
                    records.GroundProperty[index], records.Walkability[index], scenario.Mask,
                    sample.IsWalkable ? 1 : 0, Bits(scenario.Dx), Bits(resolved.X),
                    MathF.Abs(resolved.X - scenario.Dx) > 0.01f ? 1 : 0));
            }
            return lines.ToArray();
        }
        finally
        {
            Directory.Delete(temp, recursive: true);
        }
    }

    private static string Bits(float value) => BitConverter.SingleToInt32Bits(value).ToString("X8", CultureInfo.InvariantCulture);

    private static void AssertCoverage(List<(Scenario Scenario, string[] Lines)> results)
    {
        string[][] Rows(string name) => results.Single(result => result.Scenario.Name == name).Lines
            .Skip(1).Select(line => line.Split('|')).ToArray();
        Assert.Contains(Rows("5-cell-36-7"), row => row[9] == "36" && row[10] == "7" && row[12] == "68");
        Assert.Contains(Rows("5-cliff"), row => row[8] == "0");
        Assert.Contains(Rows("5-step-blocked"), row => row[19] == "1");
        var ramp = Rows("249-ramp-11-21");
        Assert.Contains(ramp, row => row[9] == "11" && row[10] == "21" && row[12] == "6");
        Assert.Contains(ramp, row => row[9] == "12" && row[10] == "21" && row[12] == "6");
        Assert.True(ramp.Select(row => row[7]).Distinct().Count() > 1, "Ramp must change sampled ground height.");
        Assert.Contains(Rows("249-blocked"), row => row[19] == "1");
        Assert.Contains(Rows("5-class-b"), row => row[19] == "1");
        Assert.Contains(Rows("5-class-base"), row => row[9] == "24" && row[14] == "1" && row[16] == "1");
    }

    private static void AssertEqual(string name, string[] expected, string[] actual)
    {
        for (var i = 0; i < Math.Min(expected.Length, actual.Length); i++)
            Assert.True(expected[i] == actual[i], $"{name}: first divergence at {(i == 0 ? "header" : $"tick {i}")}\nexpected: {expected[i]}\nactual:   {actual[i]}");
        Assert.True(expected.Length == actual.Length,
            $"{name}: first divergence at tick {Math.Min(expected.Length, actual.Length)} (expected {expected.Length - 1} ticks, got {actual.Length - 1})");
    }

    private static string RepositoryRoot()
    {
        var directory = new DirectoryInfo(AppContext.BaseDirectory);
        while (directory != null && !File.Exists(Path.Combine(directory.FullName, "Alundra.Tests", "Alundra.Tests.csproj")))
            directory = directory.Parent;
        return directory?.FullName ?? throw new InvalidOperationException("Cannot locate repository root.");
    }

    private sealed class TerrainFactAttribute : FactAttribute
    {
        public TerrainFactAttribute()
        {
            if (string.IsNullOrWhiteSpace(Environment.GetEnvironmentVariable(InputVariable)))
                Skip = $"Opt-in: set {InputVariable} to an exported project.";
        }
    }

    private sealed class TestHost : IScriptHost
    {
        public IEventProgramRunner Runner { get; } = new NoOpRunner();
        public EntityScriptProxy? ActiveCollisionEntity { get; set; }
        public GameState GameState { get; } = new();
        public HeroController? PlayerController => null;
        public IReadOnlyList<EntityScriptProxy> Collidables => Array.Empty<EntityScriptProxy>();
        private readonly LogicClock _clock = new();
        public void DestroyEntity(EntityScriptProxy entity, int effectId) { }
        public int LogicTicksThisFrame(float elapsedTime)
        {
            var ticks = _clock.TicksThisFrame(elapsedTime);
            _clock.CloseFrame();
            return ticks;
        }
    }

    private sealed class NoOpRunner : IEventProgramRunner
    {
        public void RunScript(EntityScriptProxy entity, int programSlot) { }
        public void RunSpriteEvent(EntityScriptProxy entity) { }
    }
}
