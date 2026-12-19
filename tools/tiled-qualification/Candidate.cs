global using System;
global using System.Collections.Generic;
global using System.IO;
global using System.Linq;
global using System.Net.Http;
global using System.Threading;
global using System.Threading.Tasks;
using AlundraCasaEngineProjectConverter.Readers;
using Newtonsoft.Json;

namespace AlundraCasaEngineProjectConverter.Writers;

public static partial class TiledAuthoring
{
    public static int Main(string[] args)
    {
        try
        {
            if (args.Length != 3 || !int.TryParse(args[1], out var id) ||
                args[0] is not ("--prepare-tiled" or "--reimport-tiled"))
                throw new InvalidDataException("Expected an operation, map ID and scratch project.");
            string project = Path.GetFullPath(args[2]);
            if (!File.Exists(Path.Combine(project, ".qualification-copy")))
                throw new InvalidDataException("Candidate operations require a harness-created project copy.");
            var locations = MapCatalogReader.Read(Path.Combine(AppContext.BaseDirectory, "maps.json")).Locations;
            if (!locations.TryGetValue(id, out var location))
                throw new InvalidDataException($"Map {id} is absent from maps.json.");
            if (args[0] == "--prepare-tiled")
                PrepareCore(project, id, location);
            else
                ReimportCore(project, id, location);
            return 0;
        }
        catch (Exception error) when (IsAuthoringError(error))
        {
            Console.Error.WriteLine(error.Message);
            return 1;
        }
    }
}
