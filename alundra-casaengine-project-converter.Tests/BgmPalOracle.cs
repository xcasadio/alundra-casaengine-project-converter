using System.Globalization;
using System.Text.Json;

namespace AlundraCasaEngineProjectConverter.Tests;

/// <summary>
/// The music expected on the PAL tick of the binary (docs/plan-bgm-tick-pal.md, D1 to D6, T0.2 and T2.2): rate 50 in
/// the tempo and one sequencer tick per PAL VBlank, 49.761 Hz. Tick n covers the output samples
/// [start(n), start(n + 1)), start(n) = floor(n * 44100 / 49.761). The tables below are the predicted oracle
/// docs/plan-bgm-tick-pal-annexe/oracle-pal.tsv, written before the re-extraction and copied by
/// docs/plan-bgm-tick-pal-annexe/t2.2/gen_test_tables.py. What cannot be predicted (the SHA-256 of each file and of
/// bgm.json, and the Frames of the one-shot tracks, which hold their release tail: plan P9) is read from
/// docs/plan-bgm-tick-pal-annexe/oracle_sha256_pal.tsv, captured after the re-extraction (T3.1).
/// </summary>
internal static class BgmPalOracle
{
    public const double TickRate = 49.761;

    // The cadence a bgm.json without TickRate counts in: 60 Hz, 735 samples per tick (the desktop60 profile).
    private const int DesktopSamplesPerTick = 735;

    // (SoundIndex, LoopStartFrame = J1, Frames = J2, LoopStartSample = start(J1)) of the 38 looping tracks.
    public static readonly (int SoundIndex, int LoopStartFrame, int Frames, int LoopStartSample)[] LoopingTracks =
    {
        (1, 6606, 12620, 5854476), (2, 3327, 6558, 2948507), (3, 1928, 3842, 1708663),
        (4, 4895, 9765, 4338126), (5, 6672, 13314, 5912967), (6, 4771, 9512, 4228232),
        (7, 8873, 17677, 7863573), (8, 4393, 8763, 3893235), (9, 5319, 10609, 4713890),
        (10, 4962, 9872, 4397504), (11, 4535, 8901, 4019081), (12, 2878, 5652, 2550587),
        (13, 5474, 10843, 4851257), (14, 12124, 22672, 10744727), (15, 6350, 12627, 5627599),
        (16, 6830, 13291, 6052993), (17, 6644, 13234, 5888153), (18, 4264, 8499, 3778911),
        (19, 3193, 6300, 2829752), (20, 4437, 8835, 3932230), (21, 5629, 11228, 4988623),
        (22, 5870, 11711, 5202206), (23, 6170, 12303, 5468077), (24, 3828, 7157, 3392512),
        (25, 6055, 10978, 5366160), (27, 6053, 11699, 5364387), (28, 4892, 9661, 4335467),
        (29, 4423, 8760, 3919822), (30, 8540, 16677, 7568457), (31, 5012, 9655, 4441815),
        (32, 5186, 10231, 4596020), (33, 4904, 9766, 4346102), (34, 3106, 6121, 2752649),
        (35, 11402, 17047, 10104865), (39, 1890, 3751, 1674986), (41, 2448, 4867, 2169506),
        (45, 317, 600, 280936), (46, 317, 600, 280936),
    };

    // (SoundIndex, MinFrames = end tick + 1) of the 7 written tracks without a loop: Frames is at least the end of the
    // track; the release tail after it is captured, not predicted.
    public static readonly (int SoundIndex, int MinFrames)[] OneShotTracks =
    {
        (26, 925), (36, 415), (37, 503), (38, 350),
        (40, 449), (42, 554), (43, 675),
    };

    // (SoundIndex, FirstNoteTick, FirstNoteSample = start(FirstNoteTick)) of tracks 1 to 43: the tick at which the
    // sequence driver plays its first note (a note-on with a non-zero velocity) at rate 50.
    public static readonly (int SoundIndex, int FirstNoteTick, int FirstNoteSample)[] FirstNotes =
    {
        (1, 28, 24814), (2, 47, 41653), (3, 15, 13293), (4, 25, 22155),
        (5, 30, 26587), (6, 30, 26587), (7, 23, 20383), (8, 25, 22155),
        (9, 30, 26587), (10, 29, 25700), (11, 44, 38994), (12, 53, 46970),
        (13, 53, 46970), (14, 36, 31904), (15, 29, 25700), (16, 26, 23042),
        (17, 35, 31018), (18, 30, 26587), (19, 17, 15066), (20, 26, 23042),
        (21, 30, 26587), (22, 30, 26587), (23, 37, 32790), (24, 27, 23928),
        (25, 29, 25700), (26, 32, 28359), (27, 29, 25700), (28, 29, 25700),
        (29, 28, 24814), (30, 29, 25700), (31, 29, 25700), (32, 70, 62036),
        (33, 27, 23928), (34, 29, 25700), (35, 29, 25700), (36, 22, 19497),
        (37, 15, 13293), (38, 17, 15066), (39, 30, 26587), (40, 14, 12407),
        (41, 30, 26587), (42, 26, 23042), (43, 37, 32790),
    };

    /// <summary>
    /// start(n) on the grid of a bgm.json entry: floor(n * 44100 / TickRate), computed in decimal so the floor is
    /// exact; an entry without TickRate is on the 60 Hz grid, 735 n.
    /// </summary>
    public static long StartSample(long tick, double? tickRate)
        => tickRate is null ? tick * DesktopSamplesPerTick : (long)decimal.Floor(tick * 44100m / (decimal)tickRate.Value);

    public static double? ReadTickRate(JsonElement entry)
        => entry.TryGetProperty("TickRate", out var value) && value.ValueKind == JsonValueKind.Number ? value.GetDouble() : null;

    /// <summary>The rows of oracle_sha256_pal.tsv (SoundIndex, File, Frames, SHA256), or null before T3.1 wrote it.</summary>
    public static List<Dictionary<string, string>>? ReadCapture()
    {
        var path = FindUpwards(Path.Combine("docs", "plan-bgm-tick-pal-annexe", "oracle_sha256_pal.tsv"));
        if (path is null)
        {
            return null;
        }

        var lines = File.ReadAllLines(path).Where(line => line.Length > 0).ToList();
        var header = lines[0].Split('\t');
        return lines.Skip(1)
            .Select(line =>
            {
                var cells = line.Split('\t');
                return header.Select((name, i) => (name, value: i < cells.Length ? cells[i] : string.Empty))
                    .ToDictionary(pair => pair.name, pair => pair.value);
            })
            .ToList();
    }

    /// <summary>The capture row of a track (by SoundIndex) or of bgm.json (SoundIndex empty, File "bgm.json").</summary>
    public static Dictionary<string, string> CaptureRow(List<Dictionary<string, string>> capture, int? soundIndex)
        => soundIndex is null
            ? capture.Single(row => row["File"] == "bgm.json")
            : capture.Single(row => row["SoundIndex"] == soundIndex.Value.ToString(CultureInfo.InvariantCulture));

    private static string? FindUpwards(string relativePath)
    {
        var directory = new DirectoryInfo(AppContext.BaseDirectory);
        while (directory is not null)
        {
            var candidate = Path.Combine(directory.FullName, relativePath);
            if (File.Exists(candidate))
            {
                return candidate;
            }

            directory = directory.Parent;
        }

        return null;
    }
}
