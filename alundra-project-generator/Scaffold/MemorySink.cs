using AlundraExtraction;

namespace AlundraProjectGenerator;

/// <summary>
/// Transitional in-memory store (plan decision P7, removed by task T8.1): every file the analyser's default extraction writes,
/// as bytes, keyed by its "/"-separated relative path (the same names the extractor's data-extracted folder has). Keys are
/// case-insensitive, like the Windows folder this store replaces. Nothing is ever written to disk.
/// </summary>
public sealed class MemorySink : IExtractionSink
{
    private readonly object _lock = new();
    private readonly Dictionary<string, byte[]> _files = new(StringComparer.OrdinalIgnoreCase);
    private readonly HashSet<string> _directories = new(StringComparer.OrdinalIgnoreCase) { string.Empty };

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
