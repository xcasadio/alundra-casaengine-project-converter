using System.Diagnostics;
using System.Security.Cryptography;
using System.Text;
using System.Text.Json;
using Xunit;

namespace AlundraProjectGenerator.Tests;

/// <summary>
/// Opt-in end-to-end test of plan task T3.3 (P8): the built generator executable runs on the French disc image, in a new temp
/// folder, and the SHA-1 manifest of the generated project must equal the reference manifest (project A, made by the old
/// chain) except for report.json and the added Tiled tileset companions. It fails,
/// never skips, when a variable or file is missing.
/// </summary>
[Trait("Category", "Generator")]
public class GeneratorEndToEndTests
{
    public const string ImageVariable = "ALUNDRA_GENERATOR_IMAGE";
    public const string ReferenceManifestVariable = "ALUNDRA_GENERATOR_REFERENCE_MANIFEST";

    // The manifest perimeter of ai-agent/tasks/project-generator/tools/manifest.py.
    private static readonly string[] ExcludedRootFiles = ["Alundra.dll", "Alundra.pdb"];
    private const string ExcludedRootDirectory = ".casaeditor";
    private const string IgnoredPath = "report.json";

    [Fact]
    public void Generated_project_equals_the_reference_manifest_outside_report_json()
    {
        var imagePath = RequireFile(ImageVariable, "the French disc image (.cue)");
        var referencePath = RequireFile(ReferenceManifestVariable, "the reference manifest (manifest.py format)");
        var executable = Path.Combine(AppContext.BaseDirectory, "alundra-project-generator.exe");
        Assert.True(File.Exists(executable), $"The generator executable was not found at \"{executable}\"; build the generator first.");

        var reference = ReadManifest(referencePath);
        var outputDirectory = Path.Combine(Path.GetTempPath(), "alundra-generator-e2e-" + Guid.NewGuid().ToString("N"));
        try
        {
            var stopwatch = Stopwatch.StartNew();
            var (exitCode, output) = Run(executable, imagePath, outputDirectory);
            stopwatch.Stop();
            Assert.True(exitCode == 0, $"The generator exited with code {exitCode} after {stopwatch.Elapsed.TotalSeconds:F1} s.{Environment.NewLine}{Tail(output)}");
            Assert.True(Directory.Exists(outputDirectory), $"The generator did not create \"{outputDirectory}\".");

            var generated = BuildManifest(outputDirectory);
            CheckAndExcludeAddedTilesetCompanions(outputDirectory, reference, generated);
            var differences = Compare(reference, generated);
            Assert.True(
                differences.Count == 0,
                $"{differences.Count} path(s) differ from the reference manifest (report.json and added tileset companions excluded):{Environment.NewLine}" +
                string.Join(Environment.NewLine, differences));
            Assert.True(generated.ContainsKey(IgnoredPath), "The generated project has no report.json.");
        }
        finally
        {
            if (Directory.Exists(outputDirectory))
            {
                Directory.Delete(outputDirectory, recursive: true);
            }
        }
    }

    private static void CheckAndExcludeAddedTilesetCompanions(
        string root, Dictionary<string, string> reference, Dictionary<string, string> generated)
    {
        foreach (var mapPath in generated.Keys.Where(path => path.EndsWith(".tmj", StringComparison.OrdinalIgnoreCase)).ToArray())
        {
            var mapFile = Path.Combine(root, mapPath.Replace('/', Path.DirectorySeparatorChar));
            using var map = JsonDocument.Parse(File.ReadAllText(mapFile));
            foreach (var tileset in map.RootElement.GetProperty("tilesets").EnumerateArray())
            {
                var source = tileset.GetProperty("source").GetString();
                Assert.False(string.IsNullOrWhiteSpace(source));
                var tilesetFile = Path.GetFullPath(Path.Combine(Path.GetDirectoryName(mapFile)!, source!));
                Assert.True(File.Exists(tilesetFile), $"Missing tileset: {tilesetFile}");
                using var tilesetDocument = JsonDocument.Parse(File.ReadAllText(tilesetFile));
                var image = tilesetDocument.RootElement.GetProperty("image").GetString();
                Assert.False(string.IsNullOrWhiteSpace(image));
                Assert.True(File.Exists(Path.Combine(Path.GetDirectoryName(tilesetFile)!, image!)));
                var relative = Path.GetRelativePath(root, tilesetFile).Replace('\\', '/');
                if (!reference.ContainsKey(relative))
                    Assert.True(generated.Remove(relative), $"Tileset is outside the generated manifest: {relative}");
            }
        }
    }

    private static string RequireFile(string variable, string what)
    {
        var value = Environment.GetEnvironmentVariable(variable);
        if (string.IsNullOrWhiteSpace(value))
        {
            Assert.Fail($"The environment variable {variable} is not set; set it to {what}.");
        }

        if (!File.Exists(value))
        {
            Assert.Fail($"{variable} names \"{value}\", which does not exist ({what}).");
        }

        return value;
    }

    private static (int ExitCode, string Output) Run(string executable, string imagePath, string outputDirectory)
    {
        var startInfo = new ProcessStartInfo(executable)
        {
            WorkingDirectory = Path.GetDirectoryName(executable)!,
            RedirectStandardOutput = true,
            RedirectStandardError = true,
            UseShellExecute = false,
        };
        startInfo.ArgumentList.Add(imagePath);
        startInfo.ArgumentList.Add(outputDirectory);

        using var process = new Process { StartInfo = startInfo };
        var log = new StringBuilder();
        var sync = new object();
        DataReceivedEventHandler append = (_, e) =>
        {
            if (e.Data is not null)
            {
                lock (sync)
                {
                    log.AppendLine(e.Data);
                }
            }
        };
        process.OutputDataReceived += append;
        process.ErrorDataReceived += append;
        process.Start();
        process.BeginOutputReadLine();
        process.BeginErrorReadLine();
        process.WaitForExit();
        process.WaitForExit(); // flushes the asynchronous readers
        lock (sync)
        {
            return (process.ExitCode, log.ToString());
        }
    }

    private static string Tail(string output)
    {
        var lines = output.Split('\n');
        return string.Join('\n', lines.Skip(Math.Max(0, lines.Length - 30)));
    }

    /// <summary>The lines '&lt;sha1&gt;  &lt;relative/path&gt;' of a manifest.py file, as path to digest.</summary>
    private static Dictionary<string, string> ReadManifest(string path)
    {
        var result = new Dictionary<string, string>(StringComparer.Ordinal);
        foreach (var line in File.ReadLines(path, Encoding.UTF8))
        {
            if (line.Length == 0)
            {
                continue;
            }

            var separator = line.IndexOf("  ", StringComparison.Ordinal);
            Assert.True(separator > 0, $"Malformed manifest line in \"{path}\": \"{line}\".");
            result[line[(separator + 2)..]] = line[..separator];
        }

        return result;
    }

    /// <summary>The manifest of a project folder, with the rules of manifest.py (root Alundra.dll/.pdb and .casaeditor/ excluded).</summary>
    private static Dictionary<string, string> BuildManifest(string root)
    {
        var result = new Dictionary<string, string>(StringComparer.Ordinal);
        var rootPrefixLength = Path.GetFullPath(root).TrimEnd('\\', '/').Length + 1;
        foreach (var file in Directory.EnumerateFiles(root, "*", SearchOption.AllDirectories))
        {
            var relative = Path.GetFullPath(file)[rootPrefixLength..].Replace('\\', '/');
            if (relative.StartsWith(ExcludedRootDirectory + "/", StringComparison.Ordinal)
                || (!relative.Contains('/') && ExcludedRootFiles.Contains(relative)))
            {
                continue;
            }

            using var stream = File.OpenRead(file);
            result[relative] = Convert.ToHexString(SHA1.HashData(stream)).ToLowerInvariant();
        }

        return result;
    }

    private static List<string> Compare(Dictionary<string, string> reference, Dictionary<string, string> generated)
    {
        var differences = new List<string>();
        foreach (var path in reference.Keys.Union(generated.Keys).Where(p => p != IgnoredPath).Order(StringComparer.Ordinal))
        {
            var inReference = reference.TryGetValue(path, out var expected);
            var inGenerated = generated.TryGetValue(path, out var actual);
            if (!inGenerated)
            {
                differences.Add("REMOVED " + path);
            }
            else if (!inReference)
            {
                differences.Add("ADDED " + path);
            }
            else if (expected != actual)
            {
                differences.Add("CHANGED " + path);
            }
        }

        return differences;
    }
}
