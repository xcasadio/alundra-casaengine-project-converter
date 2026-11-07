using AlundraCasaEngineProjectConverter.Readers;

namespace AlundraCasaEngineProjectConverter.Writers;

/// <summary>
/// Finds which Alundra map ids exist, from the Tiled family the extraction held (T7.1a: the maps that have a
/// map_N.tmj, as the store enumeration of data/tiled/map_*.tmj used to give them). Shared by every phase's writer so
/// "which maps exist" has one definition.
/// </summary>
internal static class MapDiscovery
{
    /// <summary>The map numbers in the order of the file names map_N.tmj (case-insensitive ordinal), as the store listed them.</summary>
    public static IReadOnlyList<int> DiscoverMapIndices(string inputDirectory)
    {
        return TiledFamily.Current.MapIndices;
    }
}
