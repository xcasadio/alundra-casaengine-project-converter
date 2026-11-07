using System.Security.Cryptography;
using PsxDiscImage.Cue;
using PsxDiscImage.Images;
using PsxDiscImage.Iso9660;

namespace AlundraProjectGenerator;

/// <summary>The nine disc files the generator reads, one per role.</summary>
public enum DiscFileRole
{
    DatasBin,
    BalanceBin,
    SoundBin,
    EtcResR,
    AlunCdExe,
    ClosingExe,
    Font3Tim,
    WindCl,
    WindTx,
}

/// <summary>One expected disc file: its role, its ISO 9660 path and the SHA-1 of its user data (40 lowercase hex digits).</summary>
public sealed record DiscFileReference(DiscFileRole Role, string Path, string Sha1);

/// <summary>
/// What the French Alundra disc must look like: the BOOT value of SYSTEM.CNF and the nine input files, in the order
/// they are checked. Values measured on the local images (plan task T3.2, ai-agent/tasks/project-generator/t3.2-measure).
/// </summary>
public sealed class DiscReference
{
    public DiscReference(string boot, IReadOnlyList<DiscFileReference> files)
    {
        ArgumentNullException.ThrowIfNull(boot);
        ArgumentNullException.ThrowIfNull(files);
        foreach (DiscFileRole role in Enum.GetValues<DiscFileRole>())
        {
            if (files.Count(f => f.Role == role) != 1)
            {
                throw new ArgumentException($"The reference must hold exactly one file for the role {role}.", nameof(files));
            }
        }

        Boot = boot;
        Files = files;
    }

    /// <summary>The BOOT value of SYSTEM.CNF, compared exactly.</summary>
    public string Boot { get; }

    /// <summary>The expected files, in checking order.</summary>
    public IReadOnlyList<DiscFileReference> Files { get; }

    /// <summary>The French Alundra disc (SLES_011.98).</summary>
    public static DiscReference French { get; } = new(
        @"cdrom:\SLES_011.98;1",
        [
            new(DiscFileRole.DatasBin, "DATA/DATAS.BIN", "a42078fc4f65d377d838d3d75c57ff4eae521286"),
            new(DiscFileRole.BalanceBin, "DATA/BALANCE.BIN", "fa6c3d2a941f7d39b751328a2e61ad487906bca4"),
            new(DiscFileRole.SoundBin, "DATA/SOUND.BIN", "15e27949fb99c2032c5f807f54eaa0c30486d127"),
            new(DiscFileRole.EtcResR, "DATA/ETC_RES.R", "6bae0c09c4b47c97d7a7d2f7b6384e23e802ad13"),
            new(DiscFileRole.AlunCdExe, "ALUN_CD.EXE", "a705f8dab665645af5dfaf8fb348c7926b5caa58"),
            new(DiscFileRole.ClosingExe, "CLOSING.EXE", "e16eeecb41ed1a9b88535663246cbd0e2d487f69"),
            new(DiscFileRole.Font3Tim, "TAKI/SCREEN/FONT3.TIM", "36d5ad8d03459efbc62d39a87390a7b168f42c6b"),
            new(DiscFileRole.WindCl, "TAKI/SCREEN/WIND.CL", "bbe2baddbb98ddad4bbacdf2f01aa61f190b209f"),
            new(DiscFileRole.WindTx, "TAKI/SCREEN/WIND.TX", "03443b2ab5b7ffe9ca6ac35eb025725ba8d8619b"),
        ]);
}

/// <summary>The bytes of the nine input files of an accepted disc, so later steps never read the disc again.</summary>
public sealed class FrenchDiscFiles
{
    public FrenchDiscFiles(string boot, IReadOnlyDictionary<DiscFileRole, byte[]> files)
    {
        Boot = boot;
        DatasBin = files[DiscFileRole.DatasBin];
        BalanceBin = files[DiscFileRole.BalanceBin];
        SoundBin = files[DiscFileRole.SoundBin];
        EtcResR = files[DiscFileRole.EtcResR];
        AlunCdExe = files[DiscFileRole.AlunCdExe];
        ClosingExe = files[DiscFileRole.ClosingExe];
        Font3Tim = files[DiscFileRole.Font3Tim];
        WindCl = files[DiscFileRole.WindCl];
        WindTx = files[DiscFileRole.WindTx];
    }

    /// <summary>The BOOT value of SYSTEM.CNF.</summary>
    public string Boot { get; }

    public byte[] DatasBin { get; }
    public byte[] BalanceBin { get; }
    public byte[] SoundBin { get; }
    public byte[] EtcResR { get; }
    public byte[] AlunCdExe { get; }
    public byte[] ClosingExe { get; }
    public byte[] Font3Tim { get; }
    public byte[] WindCl { get; }
    public byte[] WindTx { get; }
}

/// <summary>Accepted (Files set) or refused (Message set, one line, English).</summary>
public sealed class DiscIdentification
{
    private DiscIdentification(FrenchDiscFiles? files, string? message)
    {
        Files = files;
        Message = message;
    }

    public FrenchDiscFiles? Files { get; }

    public string? Message { get; }

    public bool IsAccepted => Files is not null;

    public static DiscIdentification Accept(FrenchDiscFiles files) => new(files, null);

    public static DiscIdentification Refuse(string message) => new(null, message);
}

/// <summary>Decides whether a disc is the French Alundra disc, and reads its input files (plan decision D3).</summary>
public static class FrenchDisc
{
    public const string SystemCnfPath = "SYSTEM.CNF";

    /// <summary>Opens the image and identifies it against <see cref="DiscReference.French"/>; never throws for a bad image.</summary>
    public static DiscIdentification Read(string imagePath) => Read(imagePath, DiscReference.French);

    public static DiscIdentification Read(string imagePath, DiscReference reference)
    {
        try
        {
            using DiscImage image = DiscImage.Open(imagePath);
            Iso9660FileSystem fileSystem = Iso9660FileSystem.Read(image);
            return Identify(path => ReadFile(fileSystem, path), reference);
        }
        catch (Exception e) when (e is DiscImageFormatException or Iso9660Exception or CueParseException
                                      or DiscLayoutException or IOException)
        {
            return DiscIdentification.Refuse($"Cannot read the disc image: {e.Message}");
        }
    }

    /// <summary>
    /// Checks SYSTEM.CNF then the nine files, in the order of the reference. <paramref name="readFile"/> returns the user
    /// data of a disc file, or null when the file is not on the disc.
    /// </summary>
    public static DiscIdentification Identify(Func<string, byte[]?> readFile, DiscReference reference)
    {
        ArgumentNullException.ThrowIfNull(readFile);
        ArgumentNullException.ThrowIfNull(reference);

        byte[]? cnf = readFile(SystemCnfPath);
        if (cnf is null)
        {
            return DiscIdentification.Refuse(
                $"{SystemCnfPath} not found: this is not a PlayStation game disc with a {SystemCnfPath}; " +
                $"only the French Alundra disc (BOOT {reference.Boot}) is supported.");
        }

        string? boot = ParseBoot(cnf);
        if (boot is null)
        {
            return DiscIdentification.Refuse(
                $"{SystemCnfPath} has no BOOT line; only the French Alundra disc (BOOT {reference.Boot}) is supported.");
        }

        if (!string.Equals(boot, reference.Boot, StringComparison.Ordinal))
        {
            return DiscIdentification.Refuse(
                $"Unsupported disc: BOOT is '{boot}' but '{reference.Boot}' is expected; only the French Alundra disc is supported.");
        }

        Dictionary<DiscFileRole, byte[]> files = new();
        foreach (DiscFileReference expected in reference.Files)
        {
            byte[]? data = readFile(expected.Path);
            if (data is null)
            {
                return DiscIdentification.Refuse($"Required file '{expected.Path}' is not on the disc.");
            }

            string found = Convert.ToHexString(SHA1.HashData(data)).ToLowerInvariant();
            if (!string.Equals(found, expected.Sha1, StringComparison.Ordinal))
            {
                return DiscIdentification.Refuse(
                    $"File '{expected.Path}' is not the French original: SHA-1 is {found} but {expected.Sha1} is expected.");
            }

            files[expected.Role] = data;
        }

        return DiscIdentification.Accept(new FrenchDiscFiles(boot, files));
    }

    /// <summary>
    /// The value of the first BOOT line of a SYSTEM.CNF: lines are KEY = VALUE (key case-insensitive, spaces around '='
    /// optional, CRLF or LF); null when there is no such line.
    /// </summary>
    public static string? ParseBoot(byte[] systemCnf)
    {
        string text = System.Text.Encoding.ASCII.GetString(systemCnf);
        foreach (string line in text.Split('\n'))
        {
            int equals = line.IndexOf('=');
            if (equals < 0)
            {
                continue;
            }

            if (string.Equals(line[..equals].Trim(), "BOOT", StringComparison.OrdinalIgnoreCase))
            {
                return line[(equals + 1)..].Trim();
            }
        }

        return null;
    }

    private static byte[]? ReadFile(Iso9660FileSystem fileSystem, string path)
    {
        IsoEntry? entry = fileSystem.Find(path);
        if (entry is null || entry.IsDirectory)
        {
            return null;
        }

        using Stream stream = fileSystem.OpenUserData(entry);
        byte[] data = new byte[entry.Size];
        stream.ReadExactly(data);
        return data;
    }
}
