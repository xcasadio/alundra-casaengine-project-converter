using AlundraExtraction;

namespace AlundraProjectGenerator.Tests;

/// <summary>
/// Test helper: keeps the bytes an extraction writer hands to an <see cref="IExtractionSink"/>, so a test can compare them with
/// the bytes the generator encodes itself. It is not part of the generator.
/// </summary>
internal sealed class CapturingSink : IExtractionSink
{
    private readonly Dictionary<string, byte[]> _files = new(StringComparer.OrdinalIgnoreCase);

    public void WriteBytes(string relativePath, byte[] bytes) => _files[relativePath] = bytes;

    public byte[]? TryGet(string relativePath) => _files.GetValueOrDefault(relativePath);
}
