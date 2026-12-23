using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Text.Json;
using Alundra.Events;
using AlundraEventTranslator;
using Xunit;

namespace Alundra.Tests.Events;

public sealed class EventEntryCensusTests
{
    [Fact]
    public void SyntheticMap389MatchesEveryOwnerAndByteInTheDispatchMatrix()
    {
        using var project = new Export();
        (int Load, int Tick, int Interact)[] entities =
        [
            (133, 0, 0), (133, 0, 0), (133, 0, 0), (133, 0, 0), (133, 0, 0), (133, 133, 0),
            (134, 134, 0), (135, 135, 0), (136, 136, 0), (137, 137, 0), (138, 138, 0),
            (139, 139, 139), (140, 140, 140), (141, 141, 141), (142, 142, 142), (143, 143, 143),
            (144, 0, 144), (145, 0, 145), (0, 146, 0),
        ];
        var matrix = entities.SelectMany((row, record) => new[]
            {
                (Slot: 'A', Record: record, Byte: (byte)row.Load),
                (Slot: 'C', Record: record, Byte: (byte)row.Tick),
                (Slot: 'F', Record: record, Byte: (byte)row.Interact),
            }).Where(row => row.Byte != 0)
            .Concat(Enumerable.Range(0, 7).Select(record => (Slot: 'B', Record: record, Byte: (byte)(129 + record))))
            .ToArray();
        var slotProperties = new Dictionary<char, string>
        {
            ['A'] = "EventCodesA_LoadIndex", ['B'] = "EventCodesBIndex", ['C'] = "EventCodesC_TickIndex",
            ['D'] = "EventCodesD_TouchIndex", ['E'] = "EventCodesE_DeactivateIndex", ['F'] = "EventCodesF_InteractIndex",
        };
        var layers = matrix.GroupBy(row => row.Slot == 'B' ? "MapEvents" : "Entities")
            .Select(layer => new
            {
                name = layer.Key,
                objects = layer.GroupBy(row => row.Record).OrderByDescending(record => record.Key).Select(record =>
                {
                    var obj = record.ToDictionary(row => slotProperties[row.Slot], row => (object)row.Byte);
                    obj["Index"] = record.Key.ToString();
                    return new { custom_properties = obj };
                }),
            });
        var table = new int[19];
        var doc = new EventProgramDocument
        {
            MapIndex = 389,
            EventCodesATable = table, EventCodesBTable = table, EventCodesCTable = table, EventCodesFTable = table,
            Codes = [0xFF],
        };
        project.AddMap(389, JsonSerializer.Serialize(new { object_layers = layers }), doc);
        project.AddMap(4, "{}"); // The exporter omits the layer array if there are no object layers.
        project.WriteIndex();

        var run = project.Run("389");
        Assert.Equal(0, run.Exit);
        Assert.Empty(run.Error);
        Assert.Equal(run, project.Run("389"));
        using var json = JsonDocument.Parse(run.Output);
        var map = Assert.Single(json.RootElement.GetProperty("Maps").EnumerateArray());
        Assert.Equal(389, map.GetProperty("Map").GetInt32());
        var refs = map.GetProperty("References").EnumerateArray().ToArray();
        Assert.Equal(44, refs.Length);
        Assert.Equal(matrix.OrderBy(row => row.Slot == 'B' ? 0 : 1).ThenBy(row => row.Record).ThenBy(row => row.Slot),
            refs.Select(row =>
            {
                var entry = row.GetProperty("Entry");
                var slot = entry.GetProperty("Slot").GetString()![0];
                Assert.Equal(slot == 'B' ? "MapEvents" : "Entities", row.GetProperty("Layer").GetString());
                Assert.Equal("Local", entry.GetProperty("Table").GetString());
                return (slot, row.GetProperty("Record").GetInt32(), entry.GetProperty("Byte").GetByte());
            }));
        var whole = EventEntryCensus.Read(project.Root, null).Maps;
        Assert.Equal(new[] { 4, 389 }, whole.Select(m => m.Map));
        Assert.Empty(whole[0].References);
    }

    [Fact]
    public void CensusSeparatesRawOwnerReferencesFromUnprovenAssignmentsAndBirths()
    {
        using var project = new Export();
        project.AddMap(7, """
            {"object_layers":[
              {"name":"MapEvents","objects":[{"custom_properties":{"Index":"17","EventCodesBIndex":129}}]},
              {"name":"Entities","objects":[
                {"custom_properties":{"Index":12,"IsEnabled":1,"SpriteDirection":128,
                  "EventCodesA_LoadIndex":1,"EventCodesB_MapIndex":128,"EventCodesC_TickIndex":129,
                  "EventCodesD_TouchIndex":133,"EventCodesE_DeactivateIndex":129,"EventCodesF_InteractIndex":129}},
                {"custom_properties":{"Index":13,"SpriteDirection":"64","EventCodesF_InteractIndex":"129"}}
              ]}
            ]}
            """, new EventProgramDocument
        {
            MapIndex = 7,
            EventCodesATable = [0, 0], EventCodesBTable = [0, 0], EventCodesCTable = [0, 32, 36],
            EventCodesETable = [0, 100], EventCodesFTable = [0, 39],
            Codes =
            [
                0x40, 2, 130, 0x40, 2, 2, 0x40, 3, 128, 0x40, 7, 129,
                0x2D, 12, 0x8A, 99, 0, 0, 0, 0, 0, 0, 0x8B, 128, 13, 0, 0, 0, 0, 0, 0, 0xFF,
                0x05, 1, 0, 0xFF,
                0x2D, 13, 0xFF,
                0x40,
            ],
        });
        project.WriteIndex();
        var result = Assert.Single(EventEntryCensus.Read(project.Root, 7).Maps);
        var owner = result.References.Where(r => r is { Layer: "Entities", Record: 12 }).ToDictionary(r => r.Entry.Slot);
        Assert.All(owner.Values, r => Assert.Equal("PossibleDynamicRecord", r.Origin));
        Assert.Equal(("Global", "GlobalNotResolved"), (owner['A'].Entry.Table, owner['A'].Entry.Body));
        Assert.Null(owner['A'].Entry.Offset); // A:1 is not resolved via the present local A[1].
        Assert.Equal(("Local", "NoBytecode"), (owner['B'].Entry.Table, owner['B'].Entry.Body));
        Assert.Equal("Candidate", owner['C'].Entry.Translation);
        Assert.Equal("EntryMissing", owner['D'].Entry.Body);
        Assert.Equal("OffsetOutsideBlob", owner['E'].Entry.Body);
        Assert.Equal("Rejected", owner['F'].Entry.Translation);
        Assert.Contains("Truncated", owner['F'].Entry.Diagnostic);
        Assert.Equal("LoadFlagSet", Assert.Single(result.References.Where(r => r is { Layer: "Entities", Record: 13 })).Origin);

        var reassignments = result.UnprovenSites.Where(s => s.Kind == "ProgramReassignment").ToArray();
        Assert.Equal(new[] { 0, 3, 6, 9 }, reassignments.Select(s => s.Pc));
        Assert.Equal(('C', (byte)130, "Rejected"),
            (reassignments[0].Target!.Slot, reassignments[0].Target!.Byte, reassignments[0].Target!.Translation));
        Assert.Equal("GlobalNotResolved", reassignments[1].Target!.Body);
        Assert.Equal("NoBytecode", reassignments[2].Target!.Body);
        Assert.Null(reassignments[3].Target);
        Assert.Contains("Invalid target slot", reassignments[3].Diagnostic);
        Assert.DoesNotContain(result.References, r => r.Entry is { Slot: 'C', Byte: 130 });
        Assert.Equal(new[] { 12, 99, 13, 13 }, result.UnprovenSites.Where(s => s.Kind == "DynamicSpawn").Select(s => s.Record!.Value));
        Assert.Contains(result.UnprovenSites, s => s is { Record: 99, Diagnostic: "Entity record is absent from this export." });
        Assert.Contains(result.UnprovenSites, s => s is { SourceSlot: 'C', SourceByte: 130, Record: 13 });
        Assert.Equal(39, Assert.Single(result.ScanIssues).Pc);
    }

    [Fact]
    public void MissingCompanionKeepsTheDeclaredReferenceAndItsDiagnostic()
    {
        using var project = new Export();
        project.AddMap(7, """{"object_layers":[{"name":"MapEvents","objects":[{"custom_properties":{"Index":1,"EventCodesBIndex":129}}]}]}""");
        project.WriteIndex();

        var report = Assert.Single(EventEntryCensus.Read(project.Root, 7).Maps);
        Assert.Contains("Missing event companion", report.CompanionDiagnostic);
        Assert.Equal("CompanionMissing", Assert.Single(report.References).Entry.Body);
        Assert.Empty(report.UnprovenSites);
    }

    [Fact]
    public void StaticWalkReportsBothConditionalPathsWithoutReadingOperandsAsOpcodes()
    {
        using var project = new Export();
        project.AddMap(7, """{"object_layers":[{"name":"MapEvents","objects":[{"custom_properties":{"Index":1,"EventCodesBIndex":129}}]}]}""",
            new EventProgramDocument
            {
                MapIndex = 7,
                EventCodesBTable = [0, 0],
                Codes = [0x30, 0x2D, 123, 8, 0, 0x2D, 12, 0xFF, 0x2D, 13, 0xFF],
            });
        project.WriteIndex();

        var report = Assert.Single(EventEntryCensus.Read(project.Root, 7).Maps);
        Assert.Equal(new[] { (5, (int?)12), (8, (int?)13) }, report.UnprovenSites.Select(s => (s.Pc, s.Record)));
        Assert.Empty(report.ScanIssues);
    }

    [Fact]
    public void TruncatedBranchDoesNotInventReachableSites()
    {
        using var project = new Export();
        project.AddMap(7, """{"object_layers":[{"name":"MapEvents","objects":[{"custom_properties":{"Index":1,"EventCodesBIndex":129}}]}]}""",
            new EventProgramDocument
            {
                MapIndex = 7,
                EventCodesBTable = [0, 3],
                Codes = [0x2D, 12, 0xFF, 0x02, 0xFD],
            });
        project.WriteIndex();

        var report = Assert.Single(EventEntryCensus.Read(project.Root, 7).Maps);
        Assert.Empty(report.UnprovenSites);
        Assert.Equal(3, Assert.Single(report.ScanIssues).Pc);
    }

    [Theory]
    [InlineData("256", "slot B: EventCodesBIndex=256 is not a byte")]
    [InlineData("\"garbage\"", "record 2: EventCodesBIndex must be an integer")]
    public void InvalidRecordBytesFailWithOwnerContextAndNoReport(string value, string diagnostic)
    {
        using var project = new Export();
        project.AddMap(7, """{"object_layers":[{"name":"MapEvents","objects":[{"custom_properties":{"Index":2,"EventCodesBIndex":VALUE}}]}]}"""
            .Replace("VALUE", value, StringComparison.Ordinal));
        project.WriteIndex();

        var run = project.Run("7");
        Assert.Equal(1, run.Exit);
        Assert.Empty(run.Output);
        Assert.Contains("map 7, MapEvents, record 2", run.Error);
        Assert.Contains(diagnostic, run.Error);
    }

    [Fact]
    public void IncorrectCompanionMapAndUnknownMapFailWithFileContext()
    {
        using var project = new Export();
        project.AddMap(7, """{"object_layers":[]}""", new EventProgramDocument { MapIndex = 8 });
        project.WriteIndex();

        var wrongDocument = project.Run("7");
        Assert.Equal(1, wrongDocument.Exit);
        Assert.Empty(wrongDocument.Output);
        Assert.Contains(".events.json: MapIndex must match world-index map 7", wrongDocument.Error);
        var unknown = project.Run("42");
        Assert.Equal(1, unknown.Exit);
        Assert.Contains("world-index.json: map 42 is not indexed", unknown.Error);
        Assert.Equal(2, project.Run("-1").Exit);
    }

    private sealed class Export : IDisposable
    {
        private readonly DirectoryInfo _temp = Directory.CreateTempSubdirectory("event-census-");
        private readonly Dictionary<int, string> _index = new();

        public string Root => _temp.FullName;

        public void WriteIndex() => File.WriteAllText(Path.Combine(Root, "Maps", "world-index.json"), JsonSerializer.Serialize(_index));

        public void AddMap(int map, string tileMap, EventProgramDocument? companion = null)
        {
            var stem = $"Synthetic Map-{map}";
            var folder = Path.Combine(Root, "Maps", "Zone", stem);
            _index.Add(map, $"Maps\\Zone\\{stem}\\{stem}.world");
            Directory.CreateDirectory(Path.Combine(folder, "tilemap"));
            File.WriteAllText(Path.Combine(folder, "tilemap", $"{stem}.tileMap"), tileMap);
            if (companion != null)
            {
                Directory.CreateDirectory(Path.Combine(folder, "events"));
                File.WriteAllText(Path.Combine(folder, "events", $"{stem}.events.json"), JsonSerializer.Serialize(companion));
            }
        }

        public (int Exit, string Output, string Error) Run(string map)
        {
            using var output = new StringWriter();
            using var error = new StringWriter();
            var exit = Program.Run(["--census", Root, map], output, error);
            return (exit, output.ToString(), error.ToString());
        }

        public void Dispose() => _temp.Delete(recursive: true);
    }
}
