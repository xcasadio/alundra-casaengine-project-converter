using AlundraDataExtractor;
using AlundraEngine;
using AlundraEngine.DatasBin;
using AlundraEngine.Etc;
using AlundraExtraction;

namespace AlundraCasaEngineProjectConverter.Readers;

/// <summary>One map of the sprite and effect family: its game map (AtlasX/AtlasY stamped) and its two sheet PNGs.</summary>
/// <param name="Id">The map number, 0 to 482.</param>
/// <param name="Map">The analyser's game map, as handed to the consumer (the state data/map_{id}.json was serialized from).</param>
/// <param name="SpriteSheetPng">The sprite sheet PNG, as the extractor encoded it (data/map_{id}_spritesheet.png).</param>
/// <param name="EffectSheetPng">The effect sheet PNG, or null when the map has no effect quad (data/map_{id}_effectsheet.png).</param>
public sealed record MapSpriteData(int Id, GameMap Map, byte[] SpriteSheetPng, byte[]? EffectSheetPng);

/// <summary>
/// Plan task T6.1b (D1): the sprites, effects and portraits family held as the analyser objects, with no intermediate file. It
/// replaces data/map_alundra.json, data/map_alundra_spritesheet.png, data/map_alundra_effectsheet.png and, for each of the
/// 483 maps, data/map_{id}_spritesheet.png and data/map_{id}_effectsheet.png (mapping.md, sections 2.1 and 3):
///  - <see cref="AlundraMap"/> is the shared Alundra game map: SpriteInfo.SpriteRecords (the hero table and the global bank),
///    SpriteInfo.SpriteEffectRecords (hero_effects.json and the global effect table), InventoryPortrait, Strings (the shared
///    dialogue table);
///  - <see cref="Maps"/> holds, per map, the game map (SpriteInfo.SpriteRecords, SpriteTable, MapEffectRecords,
///    SpriteEffectRecords, DialoguePortrait of each record) and the sheet PNGs, as bytes written to the project unchanged.
///
/// It is filled by <see cref="Create"/> through <see cref="SpriteFamilyConsumer"/>, during the one run of
/// <see cref="MapExtraction.ProcessAllMaps"/>: the rest of the maps family (tile sheets, data/map_{id}.json, Tiled files) is
/// written into the transitional store exactly as the extractor wrote it, until T7.1 converts it too.
/// </summary>
public sealed class SpriteFamilyData
{
    private readonly Dictionary<string, byte[]> _spriteSheetsByFileName;

    public SpriteFamilyData(
        GameMap alundraMap, byte[] alundraSpriteSheetPng, byte[]? alundraEffectSheetPng,
        IReadOnlyDictionary<int, MapSpriteData> maps)
    {
        AlundraMap = alundraMap;
        AlundraSpriteSheetPng = alundraSpriteSheetPng;
        AlundraEffectSheetPng = alundraEffectSheetPng;
        Maps = maps;
        _spriteSheetsByFileName = new Dictionary<string, byte[]>(StringComparer.OrdinalIgnoreCase)
        {
            [SpriteBankReader.AlundraSpritesheetFileName] = alundraSpriteSheetPng,
        };
        foreach (var (id, map) in maps)
        {
            _spriteSheetsByFileName[SpriteSheetFileName(id)] = map.SpriteSheetPng;
        }
    }

    /// <summary>The shared Alundra game map.</summary>
    public GameMap AlundraMap { get; }

    public byte[] AlundraSpriteSheetPng { get; }

    /// <summary>The shared effect sheet PNG, or null when it has no effect quad.</summary>
    public byte[]? AlundraEffectSheetPng { get; }

    /// <summary>The maps by number, in ascending order.</summary>
    public IReadOnlyDictionary<int, MapSpriteData> Maps { get; }

    /// <summary>The file name the extractor gave the sprite sheet of a map; also the identity the project's texture asset is named after.</summary>
    public static string SpriteSheetFileName(int mapId) => $"map_{mapId}_spritesheet.png";

    /// <summary>The file name the extractor gave the effect sheet of a map.</summary>
    public static string EffectSheetFileName(int mapId) => $"map_{mapId}_effectsheet.png";

    /// <summary>The sprite sheet PNG named <paramref name="fileName"/> (<see cref="SpriteBankReader.AlundraSpritesheetFileName"/> or <see cref="SpriteSheetFileName"/>).</summary>
    public byte[] GetSpriteSheet(string fileName) =>
        _spriteSheetsByFileName.TryGetValue(fileName, out var png)
            ? png
            : throw new FileNotFoundException($"No sprite sheet was extracted under the name '{fileName}'.");

    /// <summary>
    /// Runs the maps family of the default extraction (EntityNames in French, the tile animation descriptors, the frame rate of the
    /// disc's ETC file, map_alundra, then the 483 maps) and returns the sprite and effect objects. Everything else of the family goes
    /// to <paramref name="sink"/> as the extractor wrote it. <paramref name="decorate"/> is a test seam: it wraps the consumer the
    /// extraction calls (the real-disc test uses it to snapshot each game map at the moment its JSON is serialized).
    /// </summary>
    public static SpriteFamilyData Create(
        DefaultExtractionContext context,
        TiledTilesetLayoutMode tiledTilesetLayoutMode,
        SpriteSheetLayoutMode spriteSheetLayoutMode,
        IExtractionSink sink,
        Action<string> log,
        Func<IMapFamilyConsumer, IMapFamilyConsumer>? decorate = null)
    {
        ArgumentNullException.ThrowIfNull(context);
        ArgumentNullException.ThrowIfNull(sink);
        ArgumentNullException.ThrowIfNull(log);

        var psxFramesPerSecond = context.EtcRes is EtcResUsa ? 60 : 50;
        var tileAnimDescriptors = GameInitializer.CreateTileAnimDescriptors(0);
        EntityNames.Load(EntityNames.Language.French);

        var consumer = new SpriteFamilyConsumer(sink);
        MapExtraction.ProcessAllMaps(
            context.GameEngine.DatasBin, tileAnimDescriptors, psxFramesPerSecond, tiledTilesetLayoutMode, spriteSheetLayoutMode,
            decorate is null ? consumer : decorate(consumer), log);
        return consumer.ToSpriteData();
    }
}

/// <summary>
/// The consumer of <see cref="MapExtraction.ProcessAllMaps"/> for the generator: it keeps the sprite and effect objects of
/// <see cref="SpriteFamilyData"/> and gives the rest of the family to the sink through <see cref="SinkMapFamilyConsumer"/> (tile sheet,
/// data/map_{id}.json serialized in the callback, Tiled files), in the order and with the bytes the extractor wrote.
/// </summary>
public sealed class SpriteFamilyConsumer : IMapFamilyConsumer
{
    private readonly SinkMapFamilyConsumer _sinkWriter;
    private readonly Dictionary<int, byte[]> _spriteSheets = new();
    private readonly Dictionary<int, byte[]?> _effectSheets = new();
    private readonly SortedDictionary<int, GameMap> _maps = new();
    private byte[]? _alundraSpriteSheet;
    private byte[]? _alundraEffectSheet;
    private bool _alundraEffectSheetReceived;
    private GameMap? _alundraMap;

    public SpriteFamilyConsumer(IExtractionSink sink)
    {
        ArgumentNullException.ThrowIfNull(sink);
        _sinkWriter = new SinkMapFamilyConsumer(sink);
    }

    public void AlundraMapSpriteSheet(byte[] png) => _alundraSpriteSheet = png;

    public void AlundraMapEffectSheet(byte[]? png)
    {
        _alundraEffectSheet = png;
        _alundraEffectSheetReceived = true;
    }

    public void AlundraMap(GameMap gameMap) => _alundraMap = gameMap;

    public void MapTileSheet(int id, byte[] png) => _sinkWriter.MapTileSheet(id, png);

    public void MapSpriteSheet(int id, byte[] png) => _spriteSheets[id] = png;

    public void MapEffectSheet(int id, byte[]? png) => _effectSheets[id] = png;

    /// <summary>data/map_{id}.json stays in the store (T7.1): it is serialized here, in the callback, like the extractor did.</summary>
    public void Map(int id, GameMap gameMap)
    {
        _maps[id] = gameMap;
        _sinkWriter.Map(id, gameMap);
    }

    public void TiledMap(int id, GameMap gameMap, TiledMapResult tiled) => _sinkWriter.TiledMap(id, gameMap, tiled);

    /// <summary>The collected objects; throws when the run did not deliver the items every map must have.</summary>
    public SpriteFamilyData ToSpriteData()
    {
        if (_alundraMap is null || _alundraSpriteSheet is null || !_alundraEffectSheetReceived)
        {
            throw new InvalidOperationException("The extraction did not deliver the map_alundra game map and its sheets.");
        }

        var maps = new SortedDictionary<int, MapSpriteData>();
        foreach (var (id, map) in _maps)
        {
            if (!_spriteSheets.TryGetValue(id, out var spriteSheet) || !_effectSheets.TryGetValue(id, out var effectSheet))
            {
                throw new InvalidOperationException($"The extraction did not deliver the sheets of map {id}.");
            }

            maps[id] = new MapSpriteData(id, map, spriteSheet, effectSheet);
        }

        return new SpriteFamilyData(_alundraMap, _alundraSpriteSheet, _alundraEffectSheet, maps);
    }
}
