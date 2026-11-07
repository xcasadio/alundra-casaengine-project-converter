using System.Globalization;
using AlundraDataExtractor;
using AlundraEngine.DatasBin;

namespace AlundraCasaEngineProjectConverter.Readers;

/// <summary>
/// Per-cell gameplay metadata for one map, in CellOrder (index = y * width + x), plus sparse wall
/// tile stacks. Columnar (one array per field) rather than one object per cell, to keep the
/// serialized size down once this is embedded as a single TileMapData custom property.
/// </summary>
public sealed class CellMetadataDocument
{
    public int MapIndex { get; set; }
    public int CellCount { get; set; }
    public int[] Walkability { get; set; } = Array.Empty<int>();
    public int[] GroundProperty { get; set; } = Array.Empty<int>();
    public int[] Slope { get; set; } = Array.Empty<int>();
    public int[] Height { get; set; } = Array.Empty<int>();
    public int[] TileId { get; set; } = Array.Empty<int>();
    public int[] Palette { get; set; } = Array.Empty<int>();
    public int[] Tile { get; set; } = Array.Empty<int>();
    public int[] Flags { get; set; } = Array.Empty<int>();
    public int[] WallTilesOffset { get; set; } = Array.Empty<int>();

    // Sparse: only cells with an actual wall tile stack, keyed by cell index (as a string, since
    // JSON object keys must be strings).
    public Dictionary<string, WallTileStack> WallTiles { get; set; } = new();
}

public sealed class WallTileStack
{
    public int Offset { get; set; }
    public int[] Tiles { get; set; } = Array.Empty<int>();
}

/// <summary>
/// Reads Alundra's per-cell gameplay data: Walkability/GroundProperty/Slope/Height/Flags/TileId/
/// Palette/Tile come from the Tiled companion model (AlundraTiledCompanionJson, T7.1a; map_N.alundra.json); the actual wall
/// tile stack contents (only their offset pointer is in the companion) come from the native map
/// game map (T7.1b: GameMap.Map.MapTiles[i].WallTiles, read from the analyser object; it used to be data/map_N.json). Cell order is index-aligned between the two
/// files (verified against real extracted data before writing this).
/// </summary>
public static class CellMetadataReader
{
    public static CellMetadataDocument Read(AlundraTiledCompanionJson companion, GameMap gameMap, int mapIndex)
    {
        ArgumentNullException.ThrowIfNull(gameMap);
        var document = ReadCompanion(companion, mapIndex);
        MergeWallTiles(document, gameMap);
        return document;
    }

    /// <summary>
    /// The map's grid size (in cells), read from the companion's own "Width"/"Height" root
    /// properties - the same dimensions <see cref="Read"/>'s per-cell arrays are laid out against
    /// (index = y * width + x). Used by the wall placement replay, which needs to iterate the grid
    /// the same way the exporter did.
    /// </summary>
    public static (int Width, int Height) ReadMapSize(AlundraTiledCompanionJson companion)
    {
        ArgumentNullException.ThrowIfNull(companion);
        return (companion.Width, companion.Height);
    }

    private static CellMetadataDocument ReadCompanion(AlundraTiledCompanionJson companion, int mapIndex)
    {
        ArgumentNullException.ThrowIfNull(companion);
        var cells = companion.Cells;
        var cellCount = cells.Count;

        var document = new CellMetadataDocument
        {
            MapIndex = mapIndex,
            CellCount = cellCount,
            Walkability = new int[cellCount],
            GroundProperty = new int[cellCount],
            Slope = new int[cellCount],
            Height = new int[cellCount],
            TileId = new int[cellCount],
            Palette = new int[cellCount],
            Tile = new int[cellCount],
            Flags = new int[cellCount],
            WallTilesOffset = new int[cellCount],
        };

        var index = 0;
        foreach (var cell in cells)
        {
            document.Walkability[index] = cell.Walkability;
            document.GroundProperty[index] = cell.GroundProperty;
            document.Slope[index] = cell.Slope;
            document.Height[index] = cell.Height;
            document.TileId[index] = cell.TileId;
            document.Palette[index] = cell.Palette;
            document.Tile[index] = cell.Tile;
            document.Flags[index] = checked((int)cell.Flags); // the JSON reader's GetInt32 threw above int.MaxValue
            document.WallTilesOffset[index] = cell.WallTilesOffset;
            index++;
        }

        return document;
    }

    private static void MergeWallTiles(CellMetadataDocument document, GameMap gameMap)
    {
        // The JSON reader's GetProperty("Map").GetProperty("MapTiles") threw on a missing or null member; so does this.
        var mapTiles = (gameMap.Map ?? throw new InvalidOperationException("The game map has no Map."))
            .MapTiles ?? throw new InvalidOperationException("The game map's Map has no MapTiles.");

        var index = 0;
        foreach (var tile in mapTiles)
        {
            if (index >= document.CellCount)
            {
                break;
            }

            var wallTiles = tile.WallTiles;
            if (wallTiles is not null)
            {
                var source = wallTiles.Tiles ?? throw new InvalidOperationException($"Cell {index}: the wall tile stack has no Tiles.");
                var tiles = new int[source.Length];
                for (var tileIndex = 0; tileIndex < source.Length; tileIndex++)
                {
                    tiles[tileIndex] = source[tileIndex];
                }

                document.WallTiles[index.ToString(CultureInfo.InvariantCulture)] = new WallTileStack
                {
                    Offset = wallTiles.Offset,
                    Tiles = tiles,
                };
            }

            index++;
        }
    }
}
