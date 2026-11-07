using System.Globalization;
using AlundraDataExtractor;
using CasaEngine.EditorServices.Tiled;

namespace AlundraCasaEngineProjectConverter.Readers;

/// <summary>
/// Plan task T7.1a (D1): builds the engine's <see cref="TiledTilesetReference"/> directly from the analyser's
/// <see cref="TiledTilesetJson"/> model, without serializing it to .tsj text and parsing it back. It reproduces what
/// <c>TiledMapImporter.ReadTilesetJson</c> (CasaEngine.EditorServices/Tiled/TiledMapImporter.cs, ReadTilesetJsonObject) gives for
/// <c>TiledMapExporter.Serialize(tileset)</c>:
///  - tile size must equal the map's (NotSupportedException, same message);
///  - "image" must not be blank (InvalidDataException); the image path is resolved against the tileset's logical path like the
///    engine's ResolvePath (separators, then Path.GetFullPath of directory + image);
///  - columns falls back to imagewidth / tilewidth, tilecount to (imagewidth / tilewidth) * (imageheight / tileheight), when not
///    positive and the image size is known; still not positive: InvalidDataException;
///  - the name is the model's, or the image file name without extension when blank;
///  - the model has no object group on tiles, so the serialized tileset never carries a collision shape: the collision map is empty;
///  - custom properties: per tile, in order, a blank name is skipped, a later duplicate name overwrites, the value is the string
///    itself, "" for null, the invariant text of an IFormattable (numbers), else ToString(); a tile without property gets no entry;
///  - animations: a tile whose Animation is not null; a frame with a duration not positive adds the warning
///    "Tile {id} has an animation frame with invalid duration; the frame was ignored." and is skipped; a tile with no frame left
///    gets no entry (a null Animation is not serialized by the exporter, so the engine skips that tile too);
///  - FirstGid is the one asked.
/// The engine's reader is the oracle of the tests (they serialize the model to call it); the generator never calls it.
/// </summary>
public static class TiledTilesetReferenceBuilder
{
    public static TiledTilesetReference Build(
        TiledTilesetJson tileset, string tilesetFilePath, int firstGid, int mapTileWidth, int mapTileHeight)
    {
        ArgumentNullException.ThrowIfNull(tileset);
        ArgumentException.ThrowIfNullOrWhiteSpace(tilesetFilePath);

        var tileWidth = tileset.TileWidth;
        var tileHeight = tileset.TileHeight;
        if (tileWidth != mapTileWidth || tileHeight != mapTileHeight)
        {
            throw new NotSupportedException($"Tileset tile size {tileWidth}x{tileHeight} does not match map tile size {mapTileWidth}x{mapTileHeight}.");
        }

        if (string.IsNullOrWhiteSpace(tileset.Image))
        {
            throw new InvalidDataException("Tiled tileset requires property 'image'.");
        }

        var imageFilePath = ResolvePath(tilesetFilePath, tileset.Image);
        var imageWidth = tileset.ImageWidth;
        var imageHeight = tileset.ImageHeight;
        var columns = tileset.Columns;
        var tileCount = tileset.TileCount;

        if (columns <= 0 && imageWidth > 0)
        {
            columns = imageWidth / tileWidth;
        }

        if (tileCount <= 0 && imageWidth > 0 && imageHeight > 0)
        {
            tileCount = (imageWidth / tileWidth) * (imageHeight / tileHeight);
        }

        if (columns <= 0 || tileCount <= 0)
        {
            throw new InvalidDataException("Tiled tileset must define columns/tilecount or image width/height.");
        }

        var warnings = new List<string>();
        var collisionShapes = new Dictionary<int, TiledTileCollision>();
        var customPropertiesByTileId = ReadTileCustomProperties(tileset);
        var animationsByTileId = ReadTileAnimations(tileset, warnings);

        return new TiledTilesetReference(
            firstGid,
            string.IsNullOrWhiteSpace(tileset.Name) ? Path.GetFileNameWithoutExtension(imageFilePath) : tileset.Name,
            imageFilePath,
            tileWidth,
            tileHeight,
            columns,
            tileCount,
            imageWidth,
            imageHeight,
            collisionShapes,
            customPropertiesByTileId,
            animationsByTileId,
            warnings);
    }

    /// <summary>The full path of the image of <paramref name="tileset"/> resolved against <paramref name="tilesetFilePath"/>.</summary>
    public static string ResolveImagePath(TiledTilesetJson tileset, string tilesetFilePath) =>
        ResolvePath(tilesetFilePath, tileset.Image);

    // Same as the engine's TiledMapImporter.ResolvePath.
    private static string ResolvePath(string ownerFilePath, string source)
    {
        var normalizedSource = source.Replace('/', Path.DirectorySeparatorChar);
        var ownerDirectory = Path.GetDirectoryName(ownerFilePath) ?? string.Empty;
        return Path.GetFullPath(Path.Combine(ownerDirectory, normalizedSource));
    }

    private static Dictionary<int, Dictionary<string, string>> ReadTileCustomProperties(TiledTilesetJson tileset)
    {
        var customPropertiesByTileId = new Dictionary<int, Dictionary<string, string>>();
        foreach (var tile in tileset.Tiles)
        {
            var customProperties = new Dictionary<string, string>(StringComparer.Ordinal);
            foreach (var property in tile.Properties)
            {
                if (string.IsNullOrWhiteSpace(property.Name))
                {
                    continue;
                }

                customProperties[property.Name] = PropertyValueText(property.Value);
            }

            if (customProperties.Count > 0)
            {
                customPropertiesByTileId[tile.Id] = customProperties;
            }
        }

        return customPropertiesByTileId;
    }

    // The engine's ReadPropertyValue on the token the serializer wrote: string as is, null as "", numbers in invariant text.
    private static string PropertyValueText(object? value) =>
        value switch
        {
            null => string.Empty,
            string text => text,
            IFormattable formattable => formattable.ToString(null, CultureInfo.InvariantCulture),
            _ => value.ToString() ?? string.Empty,
        };

    private static Dictionary<int, List<TiledTileAnimationFrame>> ReadTileAnimations(TiledTilesetJson tileset, List<string> warnings)
    {
        var animationsByTileId = new Dictionary<int, List<TiledTileAnimationFrame>>();
        foreach (var tile in tileset.Tiles)
        {
            if (tile.Animation is null)
            {
                continue;
            }

            var frames = new List<TiledTileAnimationFrame>();
            foreach (var frame in tile.Animation)
            {
                if (frame.Duration <= 0)
                {
                    warnings.Add($"Tile {tile.Id} has an animation frame with invalid duration; the frame was ignored.");
                    continue;
                }

                frames.Add(new TiledTileAnimationFrame(frame.TileId, frame.Duration));
            }

            if (frames.Count > 0)
            {
                animationsByTileId[tile.Id] = frames;
            }
        }

        return animationsByTileId;
    }
}
