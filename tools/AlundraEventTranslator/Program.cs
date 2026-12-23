using System.Globalization;
using System.Text.Json;
using Alundra.Events;

namespace AlundraEventTranslator;

internal static class Program
{
    private const string Usage = "Usage: AlundraEventTranslator <map.events.json> <C|F> <local program byte in decimal> <new output.cs>";
    private const string CensusUsage = "Usage: AlundraEventTranslator --census <export-project-root> [map ID]";

    private static int Main(string[] args) => Run(args, Console.Out, Console.Error);

    internal static int Run(string[] args, TextWriter output, TextWriter error)
    {
        if (args is ["--help"])
        {
            output.WriteLine(Usage);
            output.WriteLine(CensusUsage);
            return 0;
        }

        if (args.FirstOrDefault() == "--census")
        {
            return RunCensus(args, output, error);
        }

        if (args.Length != 4
            || args[1] is not ("C" or "F")
            || !byte.TryParse(args[2], NumberStyles.None, CultureInfo.InvariantCulture, out var program)
            || !string.Equals(Path.GetExtension(args[3]), ".cs", StringComparison.OrdinalIgnoreCase))
        {
            error.WriteLine(Usage);
            return 2;
        }

        var (source, slot, destination) = (args[0], args[1][0], args[3]);
        try
        {
            using var stream = File.OpenRead(source);
            using var json = JsonDocument.Parse(stream);
            var root = json.RootElement;
            if (root.ValueKind != JsonValueKind.Object || !root.TryGetProperty(nameof(EventProgramDocument.MapIndex), out _))
            {
                throw new JsonException("Expected an event document with MapIndex.");
            }

            var document = root.Deserialize<EventProgramDocument>() ?? throw new JsonException("Expected an event document.");
            var code = EventTranslator.Translate(document, slot, program);
            PublishNewFile(destination, code);
        }
        catch (Exception ex) when (ex is TranslationException or JsonException or IOException or UnauthorizedAccessException or ArgumentException or NotSupportedException)
        {
            error.WriteLine($"{source} ({slot}:{program}) -> {destination}: {ex.Message}");
            return 1;
        }

        output.WriteLine($"Created {destination}");
        return 0;
    }

    private static int RunCensus(string[] args, TextWriter output, TextWriter error)
    {
        int? selectedMap = null;
        if (args.Length == 3 && EventEntryCensus.TryNumber(args[2], out var map) && map >= 0)
        {
            selectedMap = map;
        }
        else if (args.Length != 2)
        {
            error.WriteLine(CensusUsage);
            return 2;
        }

        try
        {
            var result = EventEntryCensus.Read(args[1], selectedMap);
            output.WriteLine(JsonSerializer.Serialize(result, new JsonSerializerOptions { WriteIndented = true }));
            return 0;
        }
        catch (Exception ex) when (ex is InvalidDataException or IOException or UnauthorizedAccessException or ArgumentException or NotSupportedException)
        {
            error.WriteLine($"{args[1]}: {ex.Message}");
            return 1;
        }
    }

    private static void PublishNewFile(string destination, string code)
    {
        var path = Path.GetFullPath(destination);
        var temporary = Path.Combine(Path.GetDirectoryName(path)!, Path.GetRandomFileName());
        var ownsTemporary = false;
        try
        {
            using (var stream = File.Open(temporary, FileMode.CreateNew, FileAccess.Write, FileShare.None))
            {
                ownsTemporary = true;
                using var writer = new StreamWriter(stream);
                writer.Write(code);
            }

            File.Move(temporary, path, overwrite: false);
            ownsTemporary = false;
        }
        finally
        {
            if (ownsTemporary)
            {
                File.Delete(temporary);
            }
        }
    }
}
