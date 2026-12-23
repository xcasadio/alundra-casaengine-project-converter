using System.Runtime.CompilerServices;
using AlundraCasaEngineProjectConverter.Readers;
using AlundraCasaEngineProjectConverter.Text;
using CasaEngine.EditorServices;

// Test-only seam: YarnDialogueWriterTests exercises the compile/catalog half of the pipeline
// (CompileWriteAndCatalog) with a hand-written Yarn source to prove the "compile error -> no
// .dialogue, no catalog entry" path, since YarnTextEmitter's own escaping (T3) makes it impossible to
// reach a real compiler diagnostic through emitted text alone.
[assembly: InternalsVisibleTo("alundra-casaengine-project-converter.Tests")]

namespace AlundraCasaEngineProjectConverter.Writers;

/// <summary>
/// Phase 5: initializes missing map, shared and ETC Yarn sources from the extraction and publishes
/// them. Existing author files always take precedence. The obsolete raw text exports are removed,
/// and the encoding check applies to the extraction data actually used for initialization.
/// </summary>
public static class YarnDialogueWriter
{
    public static void ConvertDialogues(
        string inputDirectory,
        string outputDirectory,
        IReadOnlyList<int>? mapFilter,
        IReadOnlyDictionary<int, MapLocation> mapLocations,
        ConversionReport report)
        => ConvertDialogues(inputDirectory, outputDirectory, mapFilter, mapLocations, report, outputDirectory);

    internal static void ConvertDialogues(
        string inputDirectory, string outputDirectory, IReadOnlyList<int>? mapFilter,
        IReadOnlyDictionary<int, MapLocation> mapLocations, ConversionReport report, string sourceDirectory)
    {
        RawTextCleanup.RemoveDialoguesFolderFiles(outputDirectory, report);

        var encodingCheck = new SourceEncodingCheck();
        ConvertMapTables(inputDirectory, outputDirectory, sourceDirectory, mapFilter, mapLocations, encodingCheck, report);
        ConvertSharedTable(inputDirectory, sourceDirectory, report);
        ConvertEtcTable(inputDirectory, sourceDirectory, encodingCheck, report);
        encodingCheck.Report(report);

        // One save for the whole phase: every table above may have added a catalog entry, and the
        // catalog is only meant to be flushed once all of them are known (E15.b task T4).
        EditorAssetCatalogService.Save();

        report.Messages.Add(
            $"Yarn: {report.Counters.GetValueOrDefault("Yarn.Files")} dialogue asset(s), "
            + $"{report.Counters.GetValueOrDefault("Yarn.Nodes")} node(s), "
            + $"{report.Counters.GetValueOrDefault("Yarn.Lines")} line(s), "
            + $"{report.Counters.GetValueOrDefault("Yarn.EmptySlots")} empty slot(s) with no node.");
    }

    // ---- Map tables -----------------------------------------------------------------------------

    private static void ConvertMapTables(
        string inputDirectory,
        string outputDirectory,
        string sourceDirectory,
        IReadOnlyList<int>? mapFilter,
        IReadOnlyDictionary<int, MapLocation> mapLocations,
        SourceEncodingCheck encodingCheck,
        ConversionReport report)
    {
        var mapIndices = mapFilter is { Count: > 0 } ? mapFilter : MapDiscovery.DiscoverMapIndices(inputDirectory);

        foreach (var mapIndex in mapIndices.OrderBy(index => index))
        {
            ConvertMapTable(inputDirectory, outputDirectory, sourceDirectory, mapIndex, mapLocations, encodingCheck, report);
        }
    }

    private static void ConvertMapTable(
        string inputDirectory,
        string outputDirectory,
        string sourceDirectory,
        int mapIndex,
        IReadOnlyDictionary<int, MapLocation> mapLocations,
        SourceEncodingCheck encodingCheck,
        ConversionReport report)
    {
        // Resolved, and its previous export's raw table cleaned up, before the existence check below:
        // a map this run processes may have lost its map_N.json since the last export, but its stale
        // {FileBaseName}.strings.json (E15.d, D-E15-4) still needs to go.
        var location = TileMapWriter.ResolveLocation(mapIndex, mapLocations, report);
        RawTextCleanup.RemoveMapStringsFile(outputDirectory, location, report);
        var target = YarnDialogueTarget.ForMap(mapIndex, location);
        if (YarnDialoguePublication.PublishIfSourceExists(sourceDirectory, target, report))
        {
            return;
        }

        var mapJsonPath = Path.Combine(inputDirectory, "data", $"map_{mapIndex}.json");
        if (!File.Exists(mapJsonPath))
        {
            report.Warnings.Add($"Yarn: map_{mapIndex}: native map file not found at '{mapJsonPath}'.");
            return;
        }

        IReadOnlyList<string?> strings;
        try
        {
            strings = StringTableReader.ReadMapStrings(mapJsonPath);
        }
        catch (Exception exception)
        {
            report.Errors.Add($"Yarn: map_{mapIndex}: failed to read strings - {exception.Message}");
            return;
        }

        if (strings.Count == 0)
        {
            report.Warnings.Add($"Yarn: map_{mapIndex}: no 'Strings' array in '{mapJsonPath}'.");
            return;
        }

        foreach (var value in strings)
        {
            if (!string.IsNullOrEmpty(value))
            {
                encodingCheck.ScanForMangledText(value);
            }
        }

        var entries = BuildEntries(strings, index => $"M{mapIndex}_S{index:000}");
        report.Increment("Yarn.EmptySlots", strings.Count - entries.Count);

        YarnDialoguePublication.InitializeAndPublish(sourceDirectory, target, entries, report);
    }

    // ---- Shared table (map_alundra.json) ---------------------------------------------------------

    private static void ConvertSharedTable(string inputDirectory, string sourceDirectory, ConversionReport report)
    {
        var target = YarnDialogueTarget.Shared;
        if (YarnDialoguePublication.PublishIfSourceExists(sourceDirectory, target, report))
        {
            return;
        }

        var mapAlundraPath = Path.Combine(inputDirectory, "data", "map_alundra.json");
        if (!File.Exists(mapAlundraPath))
        {
            report.Errors.Add($"Yarn: shared table not found at '{mapAlundraPath}'; Dialogues/Shared not written.");
            return;
        }

        IReadOnlyList<string?> strings;
        try
        {
            strings = StringTableReader.ReadMapStrings(mapAlundraPath);
        }
        catch (Exception exception)
        {
            report.Errors.Add($"Yarn: shared table: failed to read strings - {exception.Message}");
            return;
        }

        var entries = BuildEntries(strings, index => $"Shared_S{index:000}");
        report.Increment("Yarn.EmptySlots", strings.Count - entries.Count);

        YarnDialoguePublication.InitializeAndPublish(sourceDirectory, target, entries, report);
    }

    // ---- ETC table (EtcIndexTable.csv -> data/ETC_RES.R.json) --------------------------------------

    private static void ConvertEtcTable(
        string inputDirectory, string sourceDirectory, SourceEncodingCheck encodingCheck, ConversionReport report)
    {
        var target = YarnDialogueTarget.Etc;
        if (YarnDialoguePublication.PublishIfSourceExists(sourceDirectory, target, report))
        {
            return;
        }

        var csvPath = Path.Combine(AppContext.BaseDirectory, "EtcIndexTable.csv");
        if (!File.Exists(csvPath))
        {
            report.Errors.Add($"Yarn: EtcIndexTable.csv not found at '{csvPath}'; Dialogues/Etc not written.");
            return;
        }

        var indexResult = EtcIndexCatalogReader.Read(csvPath);
        foreach (var warning in indexResult.Warnings)
        {
            report.Warnings.Add(warning);
        }

        if (indexResult.ValueByIndex.Count != 1024)
        {
            report.Errors.Add(
                $"Yarn: EtcIndexTable.csv has {indexResult.ValueByIndex.Count} entries, expected 1024; "
                + "Dialogues/Etc not written.");
            return;
        }

        var etcJsonPath = Path.Combine(inputDirectory, "data", "ETC_RES.R.json");
        if (!File.Exists(etcJsonPath))
        {
            report.Errors.Add($"Yarn: '{etcJsonPath}' not found; Dialogues/Etc not written.");
            return;
        }

        IReadOnlyList<GlobalStringEntry> globalEntries;
        try
        {
            globalEntries = StringTableReader.ReadGlobalTable(etcJsonPath);
        }
        catch (Exception exception)
        {
            report.Errors.Add($"Yarn: failed to read '{etcJsonPath}' - {exception.Message}");
            return;
        }

        encodingCheck.MarkEtcTableRead();

        var valueByOffset = new Dictionary<int, string?>();
        foreach (var entry in globalEntries)
        {
            if (entry.Offset is int offset)
            {
                valueByOffset[offset] = entry.Value;
            }

            // The source-encoding check (docs/plan-e15-yarn.md, E15.d contract item 1): a table with
            // no accented character at all, or one carrying U+FFFD, means an encoding was lost
            // somewhere. This used to be TextWriter's only job; it moved here because this is now the
            // only reader of ETC_RES.R.json.
            if (!string.IsNullOrWhiteSpace(entry.Value))
            {
                encodingCheck.ScanEtcValue(entry.Value);
            }
        }

        var entries = new List<YarnTextEntry>();
        for (var index = 0; index < indexResult.ValueByIndex.Count; index++)
        {
            var offset = indexResult.ValueByIndex[index];
            if (valueByOffset.TryGetValue(offset, out var value) && !string.IsNullOrEmpty(value))
            {
                entries.Add(new YarnTextEntry($"Etc_{index:0000}", value));
            }
        }

        report.Increment("Yarn.EmptySlots", indexResult.ValueByIndex.Count - entries.Count);

        YarnDialoguePublication.InitializeAndPublish(sourceDirectory, target, entries, report);
    }

    // ---- Shared per-asset pipeline ----------------------------------------------------------------

    private static List<YarnTextEntry> BuildEntries(IReadOnlyList<string?> strings, Func<int, string> titleForIndex)
    {
        var entries = new List<YarnTextEntry>();
        for (var index = 0; index < strings.Count; index++)
        {
            var value = strings[index];
            if (!string.IsNullOrEmpty(value))
            {
                entries.Add(new YarnTextEntry(titleForIndex(index), value));
            }
        }

        return entries;
    }

    internal static bool CompileWriteAndCatalog(
        string yarnSource,
        string relativeYarnPath,
        string relativeDialoguePath,
        string startNodeTitle,
        string catalogName,
        string idsKey,
        string contextLabel,
        ConversionReport report)
        => YarnDialoguePublication.CompileWriteAndCatalog(yarnSource, relativeYarnPath, relativeDialoguePath,
            startNodeTitle, catalogName, idsKey, contextLabel, report);

    /// <summary>
    /// Source-encoding check (docs/plan-e15-yarn.md, E15.d contract item 1): asserts by warning that
    /// the accented French survived the extraction and this converter's own reading as real Unicode.
    /// This used to be the only job <c>TextWriter</c> did beyond copying text; it moves here because
    /// this is now the sole reader of the ETC table (<c>data/ETC_RES.R.json</c>) and the per-map
    /// tables (<c>data/map_N.json</c>).
    ///
    /// The accented-character check runs against the ETC table only: it is large enough (916 rows)
    /// for "not a single accented character" to be meaningful, whereas a small map table may
    /// legitimately have none. The U+FFFD (replacement character) check runs against both the ETC
    /// table and every map table, since a mangled encoding can hit either source.
    /// </summary>
    private sealed class SourceEncodingCheck
    {
        private bool _etcTableRead;
        private string? _accentedSample;
        private int _mangledCount;

        /// <summary>The ETC table was read: only then can "no accented character" mean a lost
        /// encoding. When it was not (a missing CSV or source file), that failure is already an error
        /// and no encoding verdict is given.</summary>
        public void MarkEtcTableRead() => _etcTableRead = true;

        public void ScanEtcValue(string value)
        {
            if (StringTableReader.ContainsReplacementCharacter(value))
            {
                _mangledCount++;
            }
            else if (_accentedSample is null && StringTableReader.ContainsNonAscii(value))
            {
                _accentedSample = value;
            }
        }

        public void ScanForMangledText(string value)
        {
            if (StringTableReader.ContainsReplacementCharacter(value))
            {
                _mangledCount++;
            }
        }

        public void Report(ConversionReport report)
        {
            // Assert-by-warning that the accented French survived as UTF-8 end to end: the source is
            // known to contain rows such as "Un Nouveau Départ", so a table with no non-ASCII
            // character at all means an encoding was lost somewhere.
            if (!_etcTableRead)
            {
                // Nothing to judge: the ETC table was never read, and why is already an error.
            }
            else if (_accentedSample is null)
            {
                report.Warnings.Add(
                    "Text: no accented character found in the global string table; the source contains "
                    + "rows such as \"Un Nouveau Départ\", so the text was probably read with the wrong encoding.");
            }
            else
            {
                report.Messages.Add(
                    $"Text: accented French read as UTF-8, e.g. \"{StringTableReader.Excerpt(_accentedSample)}\".");
            }

            if (_mangledCount > 0)
            {
                report.Warnings.Add(
                    $"Text: {_mangledCount} string(s) contain U+FFFD (replacement character); "
                    + "their original characters were already lost upstream.");
            }
        }
    }
}
