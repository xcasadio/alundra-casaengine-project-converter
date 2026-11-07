using AlundraDataExtractor;

namespace AlundraCasaEngineProjectConverter.Readers;

/// <summary>
/// One map of the Tiled family: the three models of its Tiled export, the file names the extractor gave them, and the tileset PNG
/// as the extractor encoded it (data/tiled/map_{id}_tileset.png).
/// </summary>
/// <param name="Id">The map number, 0 to 482.</param>
/// <param name="TilesetImageFileName">map_{id}_tileset.png.</param>
/// <param name="TilesetFileName">map_{id}_tileset.tsj: the "source" of the map's only tileset entry; no such file exists any more.</param>
/// <param name="CompanionFileName">map_{id}.alundra.json.</param>
/// <param name="MapFileName">map_{id}.tmj.</param>
/// <param name="Tileset">The tileset model (data/tiled/map_{id}_tileset.tsj was serialized from it).</param>
/// <param name="Companion">The companion model (data/tiled/map_{id}.alundra.json was serialized from it).</param>
/// <param name="Map">The map model; its serialization is the project's .tmj.</param>
/// <param name="TilesetPng">The tileset PNG, encoded in the callback because the result's bitmap is disposed after it.</param>
public sealed record TiledMapData(
    int Id,
    string TilesetImageFileName,
    string TilesetFileName,
    string CompanionFileName,
    string MapFileName,
    TiledTilesetJson Tileset,
    AlundraTiledCompanionJson Companion,
    TiledMapJson Map,
    byte[] TilesetPng);

/// <summary>
/// Plan task T7.1a (D1): the Tiled family (data/tiled/map_{id}.tmj, _tileset.tsj, _tileset.png, .alundra.json) held as the analyser
/// models, with no intermediate file. It is filled by <see cref="SpriteFamilyConsumer"/> during the one run of the maps family.
/// </summary>
public sealed class TiledFamilyData
{
    private readonly SortedDictionary<int, TiledMapData> _maps;
    private readonly IReadOnlyList<int> _indicesInFileNameOrder;

    public TiledFamilyData(IEnumerable<TiledMapData> maps)
    {
        ArgumentNullException.ThrowIfNull(maps);
        _maps = new SortedDictionary<int, TiledMapData>();
        foreach (var map in maps)
        {
            _maps[map.Id] = map;
        }

        // The store listed the map_*.tmj names in case-insensitive ordinal order of the file name ("map_1.tmj" before "map_10.tmj").
        _indicesInFileNameOrder = _maps.Values
            .OrderBy(map => map.MapFileName, StringComparer.OrdinalIgnoreCase)
            .Select(map => map.Id)
            .ToList();
    }

    public int Count => _maps.Count;

    /// <summary>The map numbers in the order the store enumeration of map_*.tmj gave them.</summary>
    public IReadOnlyList<int> MapIndices => _indicesInFileNameOrder;

    public bool Contains(int mapId) => _maps.ContainsKey(mapId);

    public bool TryGet(int mapId, out TiledMapData data)
    {
        if (_maps.TryGetValue(mapId, out var found))
        {
            data = found;
            return true;
        }

        data = null!;
        return false;
    }
}

/// <summary>
/// Transitional ambient holder of the <see cref="TiledFamilyData"/> (like <see cref="AlundraProjectGenerator.InputFiles"/>, removed by
/// task T8.1): the copied converter code asks it where it used to read data/tiled/ from the input folder. Program sets it once.
/// </summary>
public static class TiledFamily
{
    private static TiledFamilyData? _current;

    public static TiledFamilyData Current
    {
        get => _current ?? throw new InvalidOperationException("The Tiled family is not set.");
        set => _current = value;
    }
}
