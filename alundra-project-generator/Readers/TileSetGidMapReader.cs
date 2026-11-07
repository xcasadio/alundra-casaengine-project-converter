using AlundraDataExtractor;

namespace AlundraCasaEngineProjectConverter.Readers;

/// <summary>
/// Builds the raw PSX tile id -&gt; Tiled gid mapping the analyser's TiledMapExporter baked into a
/// map's exported tileset, by reading it back from the tileset model it actually produced rather than
/// re-deriving it. TiledMapExporter.CreateTilesetJson (analyser sources,
/// AlundraTools/AlundraDataExtractor/TiledMapExporter.cs:119-166) writes each local tile's original
/// raw id as a "TileId" custom property (int) on that tile, and every tileset entry's gid is always
/// its local id + firstgid (TiledTilesetLayoutEntry construction, TiledMapExporter.cs:1004,1038:
/// `index + 1` / `localTileId + 1`, with firstgid itself fixed at 1 - TiledMapExporter.cs:258).
/// Reading these back is layout-mode-agnostic (works for both "original" and "compact"
/// TilesetLayoutMode) and avoids re-implementing gid assignment, which also depends on synthetic
/// animation-frame tile ids that never appear as raw MapTiles ids and are irrelevant to placement
/// replay.
/// T7.1a: reads the <see cref="TiledTilesetJson"/> and <see cref="TiledMapJson"/> models (members of the JSON properties
/// "tiles", "id", "properties", "name", "value", "tilesets", "firstgid"), not a .tsj and a .tmj file.
/// </summary>
public static class TileSetGidMapReader
{
    public static (IReadOnlyDictionary<int, int> GidByRawTileId, int FirstGid) Read(TiledTilesetJson tileset, TiledMapJson map)
    {
        ArgumentNullException.ThrowIfNull(tileset);
        ArgumentNullException.ThrowIfNull(map);

        var firstGid = ReadFirstGid(map);
        var gidByRawTileId = new Dictionary<int, int>();

        foreach (var tile in tileset.Tiles)
        {
            foreach (var property in tile.Properties)
            {
                if (property.Name != "TileId")
                {
                    continue;
                }

                var rawTileId = property.Value is int value
                    ? value
                    : throw new InvalidDataException($"The TileId property of tile {tile.Id} is not an integer.");
                gidByRawTileId[rawTileId] = firstGid + tile.Id;
                break;
            }
        }

        return (gidByRawTileId, firstGid);
    }

    private static int ReadFirstGid(TiledMapJson map)
    {
        foreach (var tileset in map.Tilesets)
        {
            return tileset.FirstGid;
        }

        return 1;
    }
}
