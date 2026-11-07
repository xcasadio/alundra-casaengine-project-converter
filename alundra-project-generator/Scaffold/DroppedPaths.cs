using System.Text.RegularExpressions;

namespace AlundraProjectGenerator;

/// <summary>
/// Transitional (plan decision P7, removed by task T8.1): the store paths of one family that was converted to a direct read of
/// the analyser objects and so left the <see cref="MemorySink"/>. <see cref="Files"/> are exact keys, <see cref="Directories"/>
/// are folders whose whole content (and the folder itself) is dropped, <see cref="Patterns"/> are expressions a whole key is
/// matched against (T6.1b: the per-map sheets). Keys use "/" and are compared without regard to case.
/// </summary>
/// <param name="Slice">The plan slice that dropped them, named in the message of a refused read.</param>
public sealed record DroppedPaths(
    string Slice, IReadOnlyList<string> Files, IReadOnlyList<string> Directories, IReadOnlyList<Regex>? Patterns = null)
{
    /// <summary>The families of both drop lists together; the slice names are joined, in the order given.</summary>
    public DroppedPaths Plus(DroppedPaths other)
    {
        ArgumentNullException.ThrowIfNull(other);
        return new DroppedPaths(
            Slice + ", " + other.Slice, [.. Files, .. other.Files], [.. Directories, .. other.Directories],
            [.. Patterns ?? [], .. other.Patterns ?? []]);
    }

    /// <summary>True when <paramref name="key"/> is a dropped file, a dropped folder, or lies under one.</summary>
    public bool Covers(string key)
    {
        foreach (var file in Files)
        {
            if (string.Equals(file, key, StringComparison.OrdinalIgnoreCase))
            {
                return true;
            }
        }

        foreach (var pattern in Patterns ?? [])
        {
            if (pattern.IsMatch(key))
            {
                return true;
            }
        }

        foreach (var directory in Directories)
        {
            if (string.Equals(directory, key, StringComparison.OrdinalIgnoreCase)
                || (key.Length > directory.Length
                    && key.StartsWith(directory, StringComparison.OrdinalIgnoreCase)
                    && key[directory.Length] == '/'))
            {
                return true;
            }
        }

        return false;
    }
}
