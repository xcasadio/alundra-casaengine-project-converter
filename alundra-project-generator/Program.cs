using AlundraCasaEngineProjectConverter;

// T3.1 scaffold (docs: ai-agent/tasks/project-generator-tasks.md). The copied readers and writers (and
// their phase code, formerly in this file) are untouched but not called yet: T3.2 adds the France
// check, T3.3 wires the generation from the disc image.
var options = CliOptions.Parse(args);
if (options is null)
{
    return 1;
}

if (!File.Exists(options.ImagePath))
{
    Console.Error.WriteLine($"Image file not found: {options.ImagePath}");
    return 1;
}

Console.WriteLine("The generation is not wired yet (plan task T3.3).");
return 2;
