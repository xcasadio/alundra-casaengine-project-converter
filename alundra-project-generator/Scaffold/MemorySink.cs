using System.Text.RegularExpressions;
using AlundraExtraction;

namespace AlundraProjectGenerator;

/// <summary>
/// Transitional in-memory store (plan decision P7, removed by task T8.1): every file the analyser's default extraction writes,
/// as bytes, keyed by its "/"-separated relative path (the same names the extractor's data-extracted folder has). Keys are
/// case-insensitive, like the Windows folder this store replaces. Nothing is ever written to disk.
///
/// A family converted to a direct read of the analyser objects leaves the store (plan tasks T4.1 to T7.1; since T7.1b the store is empty): its paths are listed
/// in a <see cref="DroppedPaths"/> given to the constructor, and a write to one of them is skipped (counted in
/// <see cref="DroppedCount"/>) instead of stored. <see cref="MemoryInputStore"/> refuses any read of such a path.
/// </summary>
public sealed class MemorySink : IExtractionSink
{
    /// <summary>The slice name used in the message of a refused read.</summary>
    public const string TextAndUiSlice = "T4.1 text and interface";

    /// <summary>
    /// T4.1b, the paths of the text and interface family, which no longer travel through the store (the 23 files of the French
    /// disc: ui/font3.{json,png}, ui/wind.{json,png}, memorycard/ (3 PNG), closing/ (13 PNG), data/loading_screen.png,
    /// data/BALANCE.BIN.json, data/ETC_RES.R.json). The folders ui/, memorycard/ and closing/ hold nothing else.
    /// </summary>
    public static readonly DroppedPaths TextAndUiFamily = new(
        TextAndUiSlice,
        ["data/loading_screen.png", "data/BALANCE.BIN.json", "data/ETC_RES.R.json"],
        ["ui", "memorycard", "closing"]);

    /// <summary>The slice name of the audio family, used in the message of a refused read.</summary>
    public const string AudioSlice = "T5.1 audio";

    /// <summary>
    /// T5.1b, the paths of the audio family, which no longer travel through the store (sound/bgm.json, sound/bgm/*.wav,
    /// sound/sfx.json, sound/sfx/*.wav): the folder sound/ holds nothing else.
    /// </summary>
    public static readonly DroppedPaths AudioFamily = new(AudioSlice, [], ["sound"]);

    /// <summary>The slice name of the sprites, effects and portraits family, used in the message of a refused read.</summary>
    public const string SpritesAndEffectsSlice = "T6.1 sprites and effects";

    /// <summary>
    /// T6.1b, the paths of the sprites, effects and portraits family, which no longer travel through the store: the shared
    /// data/map_alundra.json and its two sheets, and the sprite sheet and effect sheet of each map (data/map_{id}_spritesheet.png,
    /// data/map_{id}_effectsheet.png). data/map_{id}.json and the tile sheets left in T7.1b (NativeMapsFamily).
    /// </summary>
    public static readonly DroppedPaths SpritesAndEffectsFamily = new(
        SpritesAndEffectsSlice,
        ["data/map_alundra.json", "data/map_alundra_spritesheet.png", "data/map_alundra_effectsheet.png"],
        [],
        [new Regex(@"^data/map_[0-9]+_(spritesheet|effectsheet)\.png$", RegexOptions.IgnoreCase | RegexOptions.CultureInvariant)]);

    /// <summary>The slice name of the Tiled family, used in the message of a refused read.</summary>
    public const string TiledSlice = "T7.1 Tiled";

    /// <summary>
    /// T7.1a, the paths of the Tiled family, which no longer travel through the store (data/tiled/map_{id}.tmj, _tileset.tsj,
    /// _tileset.png, .alundra.json): the folder data/tiled/ holds nothing else.
    /// </summary>
    public static readonly DroppedPaths TiledFamily = new(TiledSlice, [], ["data/tiled"]);

    /// <summary>The slice name of the native maps family, used in the message of a refused read.</summary>
    public const string NativeMapsSlice = "T7.1 native maps";

    /// <summary>
    /// T7.1b, the paths of the native maps family, which no longer travel through the store: data/map_{id}.json of the 483 maps
    /// (the readers read the GameMap objects) and the tile sheets data/map_{id}_tilesheet.png (no converter code read them).
    /// The store then holds nothing at all.
    /// </summary>
    public static readonly DroppedPaths NativeMapsFamily = new(
        NativeMapsSlice,
        [],
        [],
        [
            new Regex(@"^data/map_[0-9]+\.json$", RegexOptions.IgnoreCase | RegexOptions.CultureInvariant),
            new Regex(@"^data/map_[0-9]+_tilesheet\.png$", RegexOptions.IgnoreCase | RegexOptions.CultureInvariant),
        ]);

    /// <summary>The families that have left the store: text and interface (T4.1), audio (T5.1), sprites and effects (T6.1), Tiled (T7.1a), native maps (T7.1b), as one guard.</summary>
    public static readonly DroppedPaths ConvertedFamilies =
        TextAndUiFamily.Plus(AudioFamily).Plus(SpritesAndEffectsFamily).Plus(TiledFamily).Plus(NativeMapsFamily);

    private readonly object _lock = new();
    private readonly Dictionary<string, byte[]> _files = new(StringComparer.OrdinalIgnoreCase);
    private readonly HashSet<string> _directories = new(StringComparer.OrdinalIgnoreCase) { string.Empty };
    private int _droppedCount;

    public MemorySink()
        : this(null)
    {
    }

    public MemorySink(DroppedPaths? dropped)
    {
        Dropped = dropped;
    }

    /// <summary>The paths that are not stored, or null when everything is.</summary>
    public DroppedPaths? Dropped { get; }

    /// <summary>The number of writes skipped because their path is in <see cref="Dropped"/>.</summary>
    public int DroppedCount
    {
        get
        {
            lock (_lock)
            {
                return _droppedCount;
            }
        }
    }

    public int Count
    {
        get
        {
            lock (_lock)
            {
                return _files.Count;
            }
        }
    }

    public long TotalBytes
    {
        get
        {
            lock (_lock)
            {
                return _files.Values.Sum(bytes => (long)bytes.Length);
            }
        }
    }

    public void WriteBytes(string relativePath, byte[] bytes)
    {
        ArgumentException.ThrowIfNullOrEmpty(relativePath);
        ArgumentNullException.ThrowIfNull(bytes);

        var key = relativePath.Replace('\\', '/').Trim('/');
        lock (_lock)
        {
            if (Dropped is not null && Dropped.Covers(key))
            {
                _droppedCount++;
                return;
            }

            _files[key] = bytes;
            var separator = key.LastIndexOf('/');
            while (separator > 0)
            {
                key = key[..separator];
                if (!_directories.Add(key))
                {
                    break;
                }

                separator = key.LastIndexOf('/');
            }
        }
    }

    public bool ContainsFile(string key)
    {
        lock (_lock)
        {
            return _files.ContainsKey(key);
        }
    }

    public bool ContainsDirectory(string key)
    {
        lock (_lock)
        {
            return _directories.Contains(key);
        }
    }

    public byte[]? TryGet(string key)
    {
        lock (_lock)
        {
            return _files.GetValueOrDefault(key);
        }
    }

    /// <summary>The keys of the files directly inside <paramref name="directoryKey"/> ("" is the root), as stored.</summary>
    public IReadOnlyList<string> ListFiles(string directoryKey)
    {
        var prefix = directoryKey.Length == 0 ? string.Empty : directoryKey + "/";
        lock (_lock)
        {
            return _files.Keys
                .Where(key => key.StartsWith(prefix, StringComparison.OrdinalIgnoreCase)
                              && key.IndexOf('/', prefix.Length) < 0)
                .ToList();
        }
    }

    /// <summary>Every key, sorted by <see cref="StringComparer.Ordinal"/> (for diagnostics and the scratch comparison).</summary>
    public IReadOnlyList<string> Keys()
    {
        lock (_lock)
        {
            return _files.Keys.OrderBy(key => key, StringComparer.Ordinal).ToList();
        }
    }
}
