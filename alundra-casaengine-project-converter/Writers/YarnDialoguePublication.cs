using System.Globalization;
using System.Text;
using AlundraCasaEngineProjectConverter.Readers;
using AlundraCasaEngineProjectConverter.Text;
using CasaEngine.Compiler.Dialogue;
using CasaEngine.EditorServices;
using CasaEngine.Engine.Environment;
using CasaEngine.Framework.Assets;
using CasaEngine.Framework.Configuration;
using CasaEngine.Framework.Dialogue.Assets;
using CasaEngine.Framework.Dialogue.Serialization;
using Newtonsoft.Json.Linq;

namespace AlundraCasaEngineProjectConverter.Writers;

internal readonly record struct YarnDialogueTarget(string SourcePath, string CatalogName, string IdKey, string Label)
{
    public string OutputPath => Path.ChangeExtension(SourcePath, Constants.FileNameExtensions.Dialogue);

    public static YarnDialogueTarget ForMap(int index, MapLocation location) => new(
        Path.Combine(location.DialoguesDirectory, $"{location.FileBaseName}.yarn"),
        $"dialogue_{index}", $"dialogue:map:{index}", $"map_{index}");

    public static readonly YarnDialogueTarget Shared = new(
        Path.Combine("Dialogues", "Shared.yarn"), "dialogue_shared", "dialogue:shared", "shared table");

    public static readonly YarnDialogueTarget Etc = new(
        Path.Combine("Dialogues", "Etc.yarn"), "dialogue_etc", "dialogue:etc", "ETC table");
}

internal static class YarnDialoguePublication
{
    public static bool TryRun(string[] args, out int exitCode)
    {
        exitCode = 1;
        if (args.Length == 0 || args[0] != "--publish-dialogues")
        {
            return false;
        }

        if (args.Length != 3)
        {
            Console.Error.WriteLine("Usage: --publish-dialogues <yarnSourceDir> <outputDir>");
            return true;
        }

        var report = new ConversionReport();
        try
        {
            PublishTree(args[1], args[2], report);
        }
        catch (Exception exception) when (exception is IOException or UnauthorizedAccessException or System.Text.Json.JsonException)
        {
            report.Errors.Add($"Yarn publication: {exception.Message}");
        }

        foreach (var warning in report.Warnings)
        {
            Console.Error.WriteLine(warning);
        }

        foreach (var error in report.Errors)
        {
            Console.Error.WriteLine(error);
        }

        var written = report.Counters.GetValueOrDefault("Yarn.Files");
        if (report.Errors.Count == 0)
        {
            Console.WriteLine($"Yarn publication succeeded: {written} dialogue asset(s).");
            exitCode = 0;
        }
        else
        {
            Console.Error.WriteLine($"Yarn publication failed: {written} dialogue asset(s) written before or alongside errors.");
        }

        return true;
    }

    private static void PublishTree(string sourceRoot, string outputDirectory, ConversionReport report)
    {
        if (!Directory.Exists(sourceRoot))
        {
            report.Errors.Add($"Yarn source directory not found: '{sourceRoot}'.");
            return;
        }

        var targets = DiscoverTargets(sourceRoot).ToArray();
        if (targets.Length == 0)
        {
            report.Errors.Add($"No map, Shared, or Etc Yarn sources found under '{sourceRoot}'.");
            return;
        }

        var duplicateIds = targets.GroupBy(target => target.IdKey, StringComparer.Ordinal)
            .Where(group => group.Count() > 1);
        foreach (var group in duplicateIds)
        {
            report.Errors.Add($"Yarn: multiple sources for '{group.Key}': {string.Join(", ", group.Select(target => target.SourcePath))}.");
        }

        if (report.Errors.Count != 0)
        {
            return;
        }

        var catalogPath = Path.Combine(outputDirectory, "AssetInfos.json");
        if (!File.Exists(catalogPath))
        {
            report.Errors.Add($"Yarn: project catalog not found at '{catalogPath}'; use an initialized output project.");
            return;
        }

        var previousProjectPath = EngineEnvironment.ProjectPath;
        EngineEnvironment.ProjectPath = outputDirectory;
        try
        {
            AssetCatalog.Load(catalogPath);
            foreach (var target in targets)
            {
                PublishFile(sourceRoot, target, report);
            }

            if (report.Counters.GetValueOrDefault("Yarn.Files") != 0)
            {
                EditorAssetCatalogService.Save();
            }
        }
        finally
        {
            EngineEnvironment.ProjectPath = previousProjectPath;
        }
    }

    private static IEnumerable<YarnDialogueTarget> DiscoverTargets(string sourceRoot)
    {
        var mapsRoot = Path.Combine(sourceRoot, MapLocation.MapsRootFolder);
        if (Directory.Exists(mapsRoot))
        {
            foreach (var zone in Directory.EnumerateDirectories(mapsRoot).Order(StringComparer.Ordinal))
            foreach (var map in Directory.EnumerateDirectories(zone).Order(StringComparer.Ordinal))
            {
                var baseName = Path.GetFileName(map);
                var separator = baseName.LastIndexOf('-');
                if (separator >= 0 && int.TryParse(baseName.AsSpan(separator + 1), NumberStyles.None,
                        CultureInfo.InvariantCulture, out var index))
                {
                    var target = YarnDialogueTarget.ForMap(index, new MapLocation(Path.GetFileName(zone), baseName));
                    if (File.Exists(Path.Combine(sourceRoot, target.SourcePath)))
                    {
                        yield return target;
                    }
                }
            }
        }

        foreach (var target in new[] { YarnDialogueTarget.Shared, YarnDialogueTarget.Etc })
        {
            if (File.Exists(Path.Combine(sourceRoot, target.SourcePath)))
            {
                yield return target;
            }
        }
    }

    // True means the source took precedence over extraction, even if its compilation failed.
    public static bool PublishIfSourceExists(string sourceRoot, YarnDialogueTarget target, ConversionReport report)
    {
        if (!File.Exists(Path.Combine(sourceRoot, target.SourcePath)))
        {
            return false;
        }

        PublishFile(sourceRoot, target, report);
        return true;
    }

    public static void InitializeAndPublish(
        string sourceRoot, YarnDialogueTarget target, IReadOnlyList<YarnTextEntry> entries, ConversionReport report)
    {
        if (entries.Count == 0)
        {
            report.Warnings.Add($"Yarn: {target.Label} has no non-empty string; no file written.");
            return;
        }

        var emission = YarnTextEmitter.Emit(entries);
        var sourcePath = target.SourcePath.Replace('\\', '/');
        foreach (var error in emission.Errors)
        {
            report.Errors.Add(
                $"Yarn: {target.Label} ({sourcePath}) node '{error.Title}' page {error.PageIndex}: {error.Message}");
        }

        foreach (var (code, count) in emission.Statistics.CodeCounts)
        {
            report.Increment($"Yarn.Code.{code}", count);
        }

        var fullSourcePath = Path.Combine(sourceRoot, target.SourcePath);
        Directory.CreateDirectory(Path.GetDirectoryName(fullSourcePath)!);
        using (var writer = new StreamWriter(File.Open(fullSourcePath, FileMode.CreateNew, FileAccess.Write),
                   new UTF8Encoding(encoderShouldEmitUTF8Identifier: false)))
        {
            writer.Write(emission.Source);
        }

        var failedTitles = new HashSet<string>(emission.Errors.Select(error => error.Title), StringComparer.Ordinal);
        var startNode = entries.Select(entry => entry.Title).FirstOrDefault(title => !failedTitles.Contains(title));
        if (startNode is null)
        {
            report.Warnings.Add($"Yarn: {target.Label} has no node left after emission errors; no .dialogue written.");
            return;
        }

        if (PublishFile(sourceRoot, target, report, startNode))
        {
            report.Increment("Yarn.EmptyPages", emission.Statistics.EmptyPages);
            report.Increment("Yarn.GlyphMarkers", emission.Statistics.GlyphMarkers);
            report.Increment("Yarn.FlagMarkers", emission.Statistics.FlagMarkers);
            report.Increment("Yarn.YieldMarkers", emission.Statistics.YieldMarkers);
            report.Increment("Yarn.FalconUpdateCommands", emission.Statistics.FalconUpdateCommands);
            report.Increment("Yarn.FunctionCalls", emission.Statistics.FunctionCalls);
        }
    }

    public static bool PublishFile(
        string sourceRoot, YarnDialogueTarget target, ConversionReport report, string? startNode = null)
    {
        var fullSourcePath = Path.Combine(sourceRoot, target.SourcePath);
        string source;
        try
        {
            source = File.ReadAllText(fullSourcePath);
        }
        catch (Exception exception) when (exception is IOException or UnauthorizedAccessException)
        {
            report.Errors.Add($"Yarn: could not read '{fullSourcePath}': {exception.Message}; output not updated.");
            return false;
        }

        return CompileWriteAndCatalog(source, target.SourcePath, target.OutputPath, startNode,
            target.CatalogName, target.IdKey, target.Label, report);
    }

    internal static bool CompileWriteAndCatalog(
        string source, string sourcePath, string outputPath, string? startNode, string catalogName,
        string idKey, string label, ConversionReport report)
    {
        var result = new YarnDialogueCompiler().CompileString(
            source, sourcePath.Replace('\\', '/'), AlundraYarnFunctions.CreateDeclarations());
        foreach (var diagnostic in result.Diagnostics)
        {
            var message = $"Yarn: {label} ({diagnostic.FileName}:{diagnostic.Line}) {diagnostic.Code}: {diagnostic.Message}";
            var isError = string.Equals(diagnostic.Severity, "Error", StringComparison.OrdinalIgnoreCase);
            (isError ? report.Errors : report.Warnings).Add(message);
        }

        if (result.ContainsErrors)
        {
            report.Errors.Add($"Yarn: {label} failed to compile; '{outputPath}' and its catalog entry were not updated.");
            return false;
        }

        var nodes = global::Yarn.Program.Parser.ParseFrom(result.ProgramBytes).Nodes;
        startNode ??= nodes.Keys.FirstOrDefault();
        if (startNode is null || !nodes.ContainsKey(startNode))
        {
            report.Errors.Add($"Yarn: '{sourcePath}' has no start node; '{outputPath}' was not updated.");
            return false;
        }

        var assetId = Ids.For(idKey);
        var existing = AssetCatalog.Get(assetId);
        var existingByName = AssetCatalog.Get(catalogName);
        if ((existingByName is not null && existingByName.Id != assetId)
            || (existing is not null && (existing.Name != catalogName
                || !string.Equals(existing.FileName.Replace('\\', '/'), outputPath.Replace('\\', '/'),
                    StringComparison.OrdinalIgnoreCase))))
        {
            report.Errors.Add($"Yarn: catalog conflict for '{catalogName}' at '{outputPath}'; output not updated.");
            return false;
        }

        var asset = DialogueAsset.FromCompiledProgram(catalogName, startNode, result.ProgramBytes, result.LineTexts);
        var document = new JObject();
        DialogueAssetJsonSerializer.Save(asset, document);
        document["id"] = assetId.ToString();

        Directory.CreateDirectory(Path.GetDirectoryName(Path.Combine(EngineEnvironment.ProjectPath, outputPath))!);
        EditorAssetWriterService.SaveDocument(outputPath, document);
        if (existing is null)
        {
            EditorAssetCatalogService.Add(new AssetInfo(assetId) { Name = catalogName, FileName = outputPath });
        }

        report.Increment("Yarn.Files");
        report.Increment("Yarn.Nodes", nodes.Count);
        report.Increment("Yarn.Lines", result.LineTexts.Count);
        return true;
    }
}
