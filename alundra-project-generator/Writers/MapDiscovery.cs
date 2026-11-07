using AlundraCasaEngineProjectConverter.Readers;

namespace AlundraCasaEngineProjectConverter.Writers;

/// <summary>
/// Finds which Alundra map ids exist, from the Tiled family the extraction held (the maps that have a Tiled map).
/// Shared by every phase's writer so "which maps exist" has one definition.
/// </summary>
internal static class MapDiscovery
{
    /// <summary>The map numbers in the order of the Tiled map file names (case-insensitive ordinal).</summary>
    public static IReadOnlyList<int> DiscoverMapIndices(TiledFamilyData tiled)
    {
        return tiled.MapIndices;
    }
}
