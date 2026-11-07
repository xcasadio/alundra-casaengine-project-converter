using AlundraDataExtractor;
using AlundraEngine;
using AlundraEngine.DatasBin;
using AlundraEngine.Etc;
using AlundraExtraction;

namespace AlundraCasaEngineProjectConverter.Readers;

/// <summary>One map of the sprite and effect family: its game map (AtlasX/AtlasY stamped) and its two sheet PNGs.</summary>
/// <param name="Id">The map number, 0 to 482.</param>
/// <param name="Map">The analyser's game map, as handed to the consumer in the Map callback (the state data/map_{id}.json used to be serialized from; the T7.1b readers read its members directly).</param>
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
/// <see cref="MapExtraction.ProcessAllMaps"/>: the Tiled files are held as <see cref="Tiled"/> (T7.1a) and the native maps are the
/// <see cref="MapSpriteData.Map"/> objects (T7.1b: data/map_{id}.json and the tile sheets data/map_{id}_tilesheet.png no longer exist,
/// nothing of the maps family goes to the transitional store any more; no converter code read the tile sheets).
/// </summary>
public sealed class SpriteFamilyData
{
    private readonly Dictionary<string, byte[]> _spriteSheetsByFileName;

    public SpriteFamilyData(
        GameMap alundraMap, byte[] alundraSpriteSheetPng, byte[]? alundraEffectSheetPng,
        IReadOnlyDictionary<int, MapSpriteData> maps, TiledFamilyData? tiled = null)
    {
        Tiled = tiled ?? new TiledFamilyData([]);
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

    /// <summary>The Tiled family (T7.1a): the models and the tileset PNG of each map.</summary>
    public TiledFamilyData Tiled { get; }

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
    /// disc's ETC file, map_alundra, then the 483 maps) and returns the sprite and effect objects. Nothing is written to
    /// <paramref name="sink"/> any more (T7.1b; the parameter stays until T8.1 removes the store). <paramref name="decorate"/> is a test seam: it wraps the consumer the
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
/// <see cref="SpriteFamilyData"/>, the game maps and the Tiled models (T7.1a) and gives
/// nothing to the sink any more (T7.1b: the native maps are kept as objects, the tile sheets are dropped).
/// </summary>
public sealed class SpriteFamilyConsumer : IMapFamilyConsumer
{
    private readonly Dictionary<int, byte[]> _spriteSheets = new();
    private readonly Dictionary<int, byte[]?> _effectSheets = new();
    private readonly SortedDictionary<int, GameMap> _maps = new();
    private readonly List<TiledMapData> _tiledMaps = new();
    private byte[]? _alundraSpriteSheet;
    private byte[]? _alundraEffectSheet;
    private bool _alundraEffectSheetReceived;
    private GameMap? _alundraMap;

    public SpriteFamilyConsumer(IExtractionSink sink)
    {
        ArgumentNullException.ThrowIfNull(sink); // kept until T8.1 removes the store: nothing is written to it
    }

    public void AlundraMapSpriteSheet(byte[] png) => _alundraSpriteSheet = png;

    public void AlundraMapEffectSheet(byte[]? png)
    {
        _alundraEffectSheet = png;
        _alundraEffectSheetReceived = true;
    }

    public void AlundraMap(GameMap gameMap) => _alundraMap = gameMap;

    /// <summary>T7.1b: data/map_{id}_tilesheet.png is dropped (no converter code read it).</summary>
    public void MapTileSheet(int id, byte[] png)
    {
    }

    public void MapSpriteSheet(int id, byte[] png) => _spriteSheets[id] = png;

    public void MapEffectSheet(int id, byte[]? png) => _effectSheets[id] = png;

    /// <summary>T7.1b: the game map is kept; data/map_{id}.json is no longer serialized (the readers read the object).</summary>
    public void Map(int id, GameMap gameMap) => _maps[id] = gameMap;

    /// <summary>
    /// The three models and the file names are kept; the tileset PNG is encoded here, with the extractor's encoder, because the
    /// result's bitmap is disposed when this returns. Nothing goes to the sink (data/tiled/ left the store, T7.1a).
    /// </summary>
    public void TiledMap(int id, GameMap gameMap, TiledMapResult tiled)
    {
        _tiledMaps.Add(new TiledMapData(
            id, tiled.TilesetImageFileName, tiled.TilesetFileName, tiled.CompanionFileName, tiled.MapFileName,
            tiled.Tileset, tiled.Companion, tiled.Map, ExtractionImages.EncodePng(tiled.TilesetImage)));
    }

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

        return new SpriteFamilyData(_alundraMap, _alundraSpriteSheet, _alundraEffectSheet, maps, new TiledFamilyData(_tiledMaps));
    }
}
