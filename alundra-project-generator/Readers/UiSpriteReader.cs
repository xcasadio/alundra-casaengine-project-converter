using AlundraDataExtractor;

namespace AlundraCasaEngineProjectConverter.Readers;

/// <summary>
/// One entry of ui/wind.json: a rectangle inside the 256x256 ui/wind.png window/HUD sheet, plus
/// the CLUT the game used to draw it. Field names are the extractor's (U0/V0 are the PSX texture
/// page coordinates of the crop's top-left corner).
///
/// Index is not in the source file - it is the entry's position in the array. It is kept because
/// several entries describe the exact same rectangle with the same palette (the game addresses
/// these crops by index, not by geometry), so the index is the only stable identity an entry has.
/// </summary>
public sealed class UiSpriteEntry
{
    public int Index { get; set; }
    public int U0 { get; set; }
    public int V0 { get; set; }
    public int Width { get; set; }
    public int Height { get; set; }
    public int PaletteIndex { get; set; }
}

/// <summary>
/// Reads the UI sprite rectangle table: the wind tiles of the analyser (TextAndUiExtraction.ComputeWind, the objects
/// ui/wind.json was serialized from; T4.1b). Order is the tile order, which is the index the game uses, so it is preserved
/// as-is rather than sorted.
/// </summary>
public static class UiSpriteReader
{
    public static List<UiSpriteEntry> Read(IReadOnlyList<SpriteSheetTile> tiles)
    {
        var entries = new List<UiSpriteEntry>(tiles.Count);
        for (var index = 0; index < tiles.Count; index++)
        {
            var tile = tiles[index];
            entries.Add(new UiSpriteEntry
            {
                Index = index,
                U0 = tile.U0,
                V0 = tile.V0,
                Width = tile.Width,
                Height = tile.Height,
                PaletteIndex = tile.PaletteIndex,
            });
        }

        return entries;
    }
}
