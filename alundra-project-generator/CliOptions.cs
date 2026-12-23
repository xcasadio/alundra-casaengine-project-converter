using AlundraCasaEngineProjectConverter.Writers;

namespace AlundraCasaEngineProjectConverter;

public sealed class CliOptions
{
    /// <summary>The last phase Program.cs runs (Phase9.Backdrops, Phase9.Effects) - see D-N-3.</summary>
    private const int LastPhase = 9;

    private static readonly string[] ImageExtensions = [".cue", ".bin", ".iso"];

    /// <summary>The disc image: a .cue sheet, or a .bin or .iso file.</summary>
    public required string ImagePath { get; init; }
    public required string OutputDirectory { get; init; }
    internal string? YarnSourceDirectory { get; init; }
    public int Phase { get; init; }
    public IReadOnlyList<int>? MapFilter { get; init; }
    public int? TiledAuthoringMap { get; init; }

    /// <summary>
    /// A run is "full" when it neither filters maps nor caps out before the last phase - i.e. Phase 0
    /// reconstructs the whole catalog (fact 3) and every phase that can populate it actually ran for
    /// every map. AssetVerifier only escalates its coverage checks to errors on a full run (D-N-3):
    /// any --maps filter or low --phase ceiling leaves, by construction, loadable files Phase 0 never
    /// catalogued for maps/phases this run skipped.
    /// </summary>
    public bool IsFullRun => (MapFilter is null || MapFilter.Count == 0) && Phase >= LastPhase;

    /// <summary>
    /// Whether the run ends by loading every generated asset back through its engine class. On by
    /// default: it is the safety net that catches assets which would otherwise only fail in the
    /// editor. --no-verify turns it off for fast iteration.
    /// </summary>
    public bool Verify { get; init; } = true;

    public static CliOptions? Parse(string[] args)
    {
        var positional = new List<string>();
        var phase = int.MaxValue;
        var verify = true;
        List<int>? mapFilter = null;
        int? tiledAuthoringMap = null;
        string? yarnSourceDirectory = null;

        for (var i = 0; i < args.Length; i++)
        {
            switch (args[i])
            {
                case "--phase":
                    if (i + 1 >= args.Length || !int.TryParse(args[++i], out phase))
                    {
                        Console.Error.WriteLine("--phase requires an integer value.");
                        return null;
                    }
                    break;

                case "--maps":
                    if (i + 1 >= args.Length)
                    {
                        Console.Error.WriteLine("--maps requires a comma-separated list of map indices.");
                        return null;
                    }
                    mapFilter = new List<int>();
                    foreach (var token in args[++i]
                                 .Split(',', StringSplitOptions.RemoveEmptyEntries | StringSplitOptions.TrimEntries))
                    {
                        // Same courtesy --phase already extends: a typo gets a message, not a stack trace.
                        if (!int.TryParse(token, out var mapIndex))
                        {
                            Console.Error.WriteLine($"--maps expects integer map indices; '{token}' is not one.");
                            return null;
                        }

                        mapFilter.Add(mapIndex);
                    }

                    break;

                case "--no-verify":
                    verify = false;
                    break;

                case "--tiled-authoring":
                    if (tiledAuthoringMap != null || i + 1 >= args.Length ||
                        !int.TryParse(args[++i], out var authoringMap) || !TiledAuthoring.IsQualifiedMap(authoringMap))
                    {
                        Console.Error.WriteLine($"--tiled-authoring requires one qualified map index ({TiledAuthoring.QualifiedMapList}).");
                        return null;
                    }
                    tiledAuthoringMap = authoringMap;
                    break;

                case "--yarn-source":
                    if (i + 1 >= args.Length || string.IsNullOrWhiteSpace(args[i + 1])
                        || args[i + 1].StartsWith("--", StringComparison.Ordinal))
                    {
                        Console.Error.WriteLine("--yarn-source requires a directory.");
                        return null;
                    }

                    yarnSourceDirectory = args[++i];
                    break;

                default:
                    positional.Add(args[i]);
                    break;
            }
        }

        if (positional.Count < 2)
        {
            Console.Error.WriteLine(
                "Usage: alundra-project-generator <image .cue/.bin/.iso> <outputDir> [--phase N] [--maps 0,4,10] [--no-verify] [--tiled-authoring <mapId>] [--yarn-source <dir>]");
            Console.Error.WriteLine("   or: alundra-project-generator --publish-dialogues <yarnSourceDir> <outputDir>");
            return null;
        }

        var extension = Path.GetExtension(positional[0]);
        if (!ImageExtensions.Contains(extension, StringComparer.OrdinalIgnoreCase))
        {
            Console.Error.WriteLine(
                $"The image must be a .cue, .bin or .iso file; '{positional[0]}' is not one.");
            return null;
        }

        if (tiledAuthoringMap is int selectedMap)
        {
            if (phase < 3)
            {
                Console.Error.WriteLine("--tiled-authoring requires phase 3 or later to publish terrain, navigation and prefab links.");
                return null;
            }
            if (mapFilter is { Count: > 0 } && !mapFilter.Contains(selectedMap))
            {
                Console.Error.WriteLine($"--tiled-authoring map {selectedMap} must be included in --maps.");
                return null;
            }
        }

        return new CliOptions
        {
            ImagePath = positional[0],
            OutputDirectory = positional[1],
            YarnSourceDirectory = yarnSourceDirectory,
            Phase = phase,
            MapFilter = mapFilter,
            TiledAuthoringMap = tiledAuthoringMap,
            Verify = verify,
        };
    }
}
