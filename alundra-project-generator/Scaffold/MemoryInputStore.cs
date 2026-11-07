using System.Drawing;
using System.Runtime.CompilerServices;
using System.Text;
using System.Text.RegularExpressions;

namespace AlundraProjectGenerator;

/// <summary>
/// The <see cref="IInputStore"/> over a <see cref="MemorySink"/>. A virtual path is mapped to a store key by
/// <c>Path.GetFullPath</c>, then made relative to the (also full) root, with "/" separators.
/// </summary>
public sealed class MemoryInputStore : IInputStore
{
    // GDI+ reads the stream lazily for the whole life of the Bitmap: tie each stream's lifetime to its bitmap.
    private static readonly ConditionalWeakTable<Bitmap, Stream> BitmapStreams = new();

    private readonly MemorySink _sink;
    private readonly string _root;

    public MemoryInputStore(MemorySink sink, string root)
    {
        ArgumentNullException.ThrowIfNull(sink);
        ArgumentException.ThrowIfNullOrWhiteSpace(root);
        _sink = sink;
        _root = TrimSeparators(Path.GetFullPath(root));
    }

    public bool IsUnderRoot(string path) => TryGetKey(path, out _);

    public bool FileExists(string path) => _sink.ContainsFile(GetKey(path));

    public bool DirectoryExists(string path) => _sink.ContainsDirectory(GetKey(path));

    public IReadOnlyList<string> EnumerateFiles(string directory, string searchPattern)
    {
        var directoryKey = GetKey(directory);
        if (!_sink.ContainsDirectory(directoryKey))
        {
            throw new DirectoryNotFoundException($"Could not find a part of the path '{directory}'.");
        }

        var pattern = new Regex(
            "^" + Regex.Escape(searchPattern).Replace("\\*", ".*").Replace("\\?", ".") + "$",
            RegexOptions.IgnoreCase | RegexOptions.CultureInvariant);
        return _sink.ListFiles(directoryKey)
            .Select(key => key[(key.LastIndexOf('/') + 1)..])
            .Where(name => pattern.IsMatch(name))
            .OrderBy(name => name, StringComparer.OrdinalIgnoreCase)
            .Select(name => Path.Combine(directory, name))
            .ToList();
    }

    public Stream OpenRead(string path) => new MemoryStream(ReadAllBytes(path), writable: false);

    public string ReadAllText(string path)
    {
        using var reader = new StreamReader(OpenRead(path), Encoding.UTF8, detectEncodingFromByteOrderMarks: true);
        return reader.ReadToEnd();
    }

    public byte[] ReadAllBytes(string path) =>
        _sink.TryGet(GetKey(path)) ?? throw new FileNotFoundException("Could not find file.", path);

    public byte[]? TryReadAllBytes(string path) => _sink.TryGet(GetKey(path));

    public void CopyToFile(string path, string destinationPath) =>
        File.WriteAllBytes(destinationPath, ReadAllBytes(path));

    public Bitmap OpenBitmap(string path)
    {
        var stream = OpenRead(path);
        var bitmap = new Bitmap(stream);
        BitmapStreams.Add(bitmap, stream);
        return bitmap;
    }

    private string GetKey(string path) =>
        TryGetKey(path, out var key)
            ? key
            : throw new InvalidOperationException($"The path '{path}' is outside the input root '{_root}'.");

    private bool TryGetKey(string path, out string key)
    {
        key = string.Empty;
        var full = TrimSeparators(Path.GetFullPath(path));
        if (string.Equals(full, _root, StringComparison.OrdinalIgnoreCase))
        {
            return true;
        }

        if (full.Length > _root.Length + 1
            && full.StartsWith(_root, StringComparison.OrdinalIgnoreCase)
            && full[_root.Length] == Path.DirectorySeparatorChar)
        {
            key = full[(_root.Length + 1)..].Replace('\\', '/');
            return true;
        }

        return false;
    }

    private static string TrimSeparators(string path) =>
        path.Length > 3 ? path.TrimEnd('\\', '/') : path;
}
