using System.Security.Cryptography;
using System.Text;
using System.Text.Json;
using PsxDiscImage.Images;
using PsxDiscImage.Iso9660;

// T3.2 measurement (scratch, not committed): what distinguishes the French disc among the 9 local images.
// usage: dotnet run -- <paths.json>
var paths = JsonSerializer.Deserialize<Dictionary<string, string>>(File.ReadAllText(args[0]))!;
string[] inputs =
[
    "SYSTEM.CNF", "DATA/DATAS.BIN", "DATA/BALANCE.BIN", "DATA/SOUND.BIN", "DATA/ETC_RES.R", "ALUN_CD.EXE", "CLOSING.EXE",
    "TAKI/SCREEN/FONT3.TIM", "TAKI/SCREEN/WIND.CL", "TAKI/SCREEN/WIND.TX",
];

foreach (var (id, path) in paths.OrderBy(p => p.Key, StringComparer.Ordinal))
{
    Console.WriteLine($"=== {id}: {path}");
    if (Directory.Exists(path))
    {
        Console.WriteLine("  (folder, not an image: skipped)");
        continue;
    }

    try
    {
        using DiscImage image = DiscImage.Open(path);
        Console.WriteLine($"  format {image.Format}, tracks {image.Tracks.Count}, sectors {image.TotalSectors}");
        Iso9660FileSystem fs = Iso9660FileSystem.Read(image);
        Console.WriteLine($"  PVD system '{fs.Volume.SystemIdentifier}' volume '{fs.Volume.VolumeIdentifier}' space {fs.Volume.VolumeSpaceSize} xa {fs.Volume.HasXaMarker}");
        var rootNames = fs.Entries.Where(e => !e.Path.TrimStart('/').Contains('/')).Select(e => e.Path.TrimStart('/') + (e.IsDirectory ? "/" : "")).OrderBy(n => n, StringComparer.Ordinal);
        Console.WriteLine($"  root: {string.Join(' ', rootNames)}");
        var rFiles = fs.Files.Where(e => e.Path.TrimStart('/').StartsWith("DATA/", StringComparison.OrdinalIgnoreCase) && e.Name.EndsWith(".R", StringComparison.OrdinalIgnoreCase)).Select(e => e.Path).ToList();
        Console.WriteLine($"  DATA/*.R: {string.Join(' ', rFiles)}");
        foreach (var name in inputs)
        {
            var entry = fs.Find(name);
            if (entry is null)
            {
                Console.WriteLine($"  {name}: ABSENT");
                continue;
            }

            using var stream = fs.OpenUserData(entry);
            var bytes = new byte[entry.Size];
            stream.ReadExactly(bytes);
            var sha1 = Convert.ToHexString(SHA1.HashData(bytes)).ToLowerInvariant();
            Console.WriteLine($"  {name}: size {entry.Size} sha1 {sha1}");
            if (name == "SYSTEM.CNF")
            {
                var text = Encoding.ASCII.GetString(bytes).Replace("\r", "\\r").Replace("\n", "\\n\n    ");
                Console.WriteLine($"    {text}");
            }
        }
    }
    catch (Exception exception)
    {
        Console.WriteLine($"  ERROR {exception.GetType().Name}: {exception.Message}");
    }
}
