using System.Drawing;

namespace AlundraProjectGenerator;

/// <summary>
/// Transitional interface (plan decision P7, removed by task T8.1) through which the copied converter code reads the files of
/// its input folder. The input folder is virtual: its root is the disc image path, and every path under it names a file of the
/// in-memory store. A path outside the root throws <see cref="InvalidOperationException"/>, except in <see cref="IsUnderRoot"/>.
/// </summary>
public interface IInputStore
{
    /// <summary>True when <paramref name="path"/> is the root or lies under it.</summary>
    bool IsUnderRoot(string path);

    bool FileExists(string path);

    bool DirectoryExists(string path);

    /// <summary>
    /// Files directly inside <paramref name="directory"/> whose name matches <paramref name="searchPattern"/> ('*' and '?'),
    /// as <c>Path.Combine(directory, name)</c>, in file-name order (case-insensitive ordinal, the order NTFS enumerates).
    /// </summary>
    IReadOnlyList<string> EnumerateFiles(string directory, string searchPattern);

    /// <summary>A read-only seekable stream over the bytes of the file.</summary>
    Stream OpenRead(string path);

    /// <summary>The text of the file, decoded like <see cref="File.ReadAllText(string)"/> (UTF-8 unless a byte order mark says otherwise).</summary>
    string ReadAllText(string path);

    /// <summary>The bytes of the file (the stored array itself: the caller must not modify it).</summary>
    byte[] ReadAllBytes(string path);

    /// <summary>The bytes of the file, or null when it does not exist.</summary>
    byte[]? TryReadAllBytes(string path);

    /// <summary>Writes the bytes of the file to <paramref name="destinationPath"/> on disk, replacing a file there.</summary>
    void CopyToFile(string path, string destinationPath);

    /// <summary>Decodes the image like <c>new Bitmap(path)</c>; the caller disposes the bitmap.</summary>
    Bitmap OpenBitmap(string path);
}
