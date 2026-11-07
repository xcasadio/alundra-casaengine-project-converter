using System.Drawing;

namespace AlundraProjectGenerator;

/// <summary>
/// Transitional ambient holder of the <see cref="IInputStore"/> (plan decision P7, removed by task T8.1): the copied converter
/// code calls these methods where it used to call File/Directory on its input folder. Program sets <see cref="Store"/> once.
/// </summary>
public static class InputFiles
{
    private static IInputStore? _store;

    public static IInputStore Store
    {
        get => _store ?? throw new InvalidOperationException("The input store is not set.");
        set => _store = value;
    }

    public static bool IsUnderRoot(string path) => Store.IsUnderRoot(path);

    public static bool Exists(string path) => Store.FileExists(path);

    public static bool DirectoryExists(string path) => Store.DirectoryExists(path);

    public static IReadOnlyList<string> EnumerateFiles(string directory, string searchPattern) =>
        Store.EnumerateFiles(directory, searchPattern);

    public static Stream OpenRead(string path) => Store.OpenRead(path);

    public static string ReadAllText(string path) => Store.ReadAllText(path);

    public static byte[]? TryReadAllBytes(string path) => Store.TryReadAllBytes(path);

    public static void CopyToFile(string path, string destinationPath) => Store.CopyToFile(path, destinationPath);

    public static Bitmap OpenBitmap(string path) => Store.OpenBitmap(path);
}
