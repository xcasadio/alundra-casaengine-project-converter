using AlundraDataExtractor;
using AlundraEngine;
using AlundraEngine.DatasBin;
using AlundraEngine.Etc;
using AlundraExtraction;

namespace AlundraCasaEngineProjectConverter.Readers;

/// <summary>
/// A sprite sheet PNG that is encoded only when a writer asks for it (T8.1 recovery: the extractor packs every map's sheet, which
/// stamps AtlasX/AtlasY, but only the sheets a bank is first seen on become project files, so the others are never drawn nor encoded).
/// <see cref="Encode"/> gives the bytes the extractor's own encoder gives; <see cref="EncodeCount"/> counts the calls.
/// </summary>
public sealed class SpriteSheetSource
{
    private readonly Func<byte[]> _encode;
    private int _encodeCount;

    private SpriteSheetSource(Func<byte[]> encode) => _encode = encode;

    /// <summary>A sheet already encoded (tests, and the eager callbacks of the analyser).</summary>
    public static SpriteSheetSource FromBytes(byte[] png) => new(() => png);

    /// <summary>A packed sheet, drawn and encoded by <see cref="Encode"/>.</summary>
    public static SpriteSheetSource FromDeferred(DeferredSpriteSheet sheet) => new(sheet.EncodePng);

    /// <summary>How many times <see cref="Encode"/> has been called.</summary>
    public int EncodeCount => _encodeCount;

    /// <summary>The PNG bytes (drawn and encoded again at each call for a deferred sheet).</summary>
    public byte[] Encode()
    {
        _encodeCount++;
        return _encode();
    }
}

/// <summary>One map of the sprite and effect family: its game map (AtlasX/AtlasY stamped) and its two sheet PNGs.</summary>
/// <param name="Id">The map number, 0 to 482.</param>
/// <param name="Map">The analyser's game map, as handed to the consumer in the Map callback (the state data/map_{id}.json used to be serialized from; the T7.1b readers read its members directly).</param>
/// <param name="SpriteSheet">The sprite sheet PNG source, encoded on demand with the extractor's encoder (data/map_{id}_spritesheet.png).</param>
/// <param name="EffectSheetPng">The effect sheet PNG, or null when the map has no effect quad (data/map_{id}_effectsheet.png).</param>
public sealed record MapSpriteData(int Id, GameMap Map, SpriteSheetSource SpriteSheet, byte[]? EffectSheetPng);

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
    private readonly Dictionary<string, SpriteSheetSource> _spriteSheetsByFileName;

    public SpriteFamilyData(
        GameMap alundraMap, SpriteSheetSource alundraSpriteSheet, byte[]? alundraEffectSheetPng,
        IReadOnlyDictionary<int, MapSpriteData> maps, TiledFamilyData? tiled = null)
    {
        Tiled = tiled ?? new TiledFamilyData([]);
        AlundraMap = alundraMap;
        AlundraSpriteSheet = alundraSpriteSheet;
        AlundraEffectSheetPng = alundraEffectSheetPng;
        Maps = maps;
        _spriteSheetsByFileName = new Dictionary<string, SpriteSheetSource>(StringComparer.OrdinalIgnoreCase)
        {
            [SpriteBankReader.AlundraSpritesheetFileName] = alundraSpriteSheet,
        };
        foreach (var (id, map) in maps)
        {
            _spriteSheetsByFileName[SpriteSheetFileName(id)] = map.SpriteSheet;
        }
    }

    /// <summary>The Tiled family (T7.1a): the models and the tileset PNG of each map.</summary>
    public TiledFamilyData Tiled { get; }

    /// <summary>The shared Alundra game map.</summary>
    public GameMap AlundraMap { get; }

    /// <summary>The shared sprite sheet PNG source.</summary>
    public SpriteSheetSource AlundraSpriteSheet { get; }

    /// <summary>The shared effect sheet PNG, or null when it has no effect quad.</summary>
    public byte[]? AlundraEffectSheetPng { get; }

    /// <summary>The maps by number, in ascending order.</summary>
    public IReadOnlyDictionary<int, MapSpriteData> Maps { get; }

    /// <summary>The file name the extractor gave the sprite sheet of a map; also the identity the project's texture asset is named after.</summary>
    public static string SpriteSheetFileName(int mapId) => $"map_{mapId}_spritesheet.png";

    /// <summary>The file name the extractor gave the effect sheet of a map.</summary>
    public static string EffectSheetFileName(int mapId) => $"map_{mapId}_effectsheet.png";

    /// <summary>
    /// The sprite sheet PNG named <paramref name="fileName"/> (<see cref="SpriteBankReader.AlundraSpritesheetFileName"/> or
    /// <see cref="SpriteSheetFileName"/>), drawn and encoded by this call for a deferred sheet: call it only for a sheet that is written.
    /// </summary>
    public byte[] GetSpriteSheet(string fileName) =>
        _spriteSheetsByFileName.TryGetValue(fileName, out var sheet)
            ? sheet.Encode()
            : throw new FileNotFoundException($"No sprite sheet was extracted under the name '{fileName}'.");

    /// <summary>How many sprite sheets have been encoded so far (map_alundra and the maps), counting each call.</summary>
    public int SpriteSheetsEncoded => _spriteSheetsByFileName.Values.Sum(sheet => sheet.EncodeCount);

    /// <summary>
    /// Runs the maps family of the default extraction (EntityNames in French, the tile animation descriptors, the frame rate of the
    /// disc's ETC file, map_alundra, then the 483 maps) and returns the sprite and effect objects. <paramref name="decorate"/>
    /// is a test seam: it wraps the consumer the extraction calls (the real-disc test uses it to snapshot each game map at the
    /// moment it is handed over).
    /// </summary>
    public static SpriteFamilyData Create(
        DefaultExtractionContext context,
        TiledTilesetLayoutMode tiledTilesetLayoutMode,
        SpriteSheetLayoutMode spriteSheetLayoutMode,
        Action<string> log,
        Func<IMapFamilyConsumer, IMapFamilyConsumer>? decorate = null)
    {
        ArgumentNullException.ThrowIfNull(context);
        ArgumentNullException.ThrowIfNull(log);

        var psxFramesPerSecond = context.EtcRes is EtcResUsa ? 60 : 50;
        var tileAnimDescriptors = GameInitializer.CreateTileAnimDescriptors(0);
        EntityNames.Load(EntityNames.Language.French);

        var consumer = new SpriteFamilyConsumer();
        MapExtraction.ProcessAllMaps(
            context.GameEngine.DatasBin, tileAnimDescriptors, psxFramesPerSecond, tiledTilesetLayoutMode, spriteSheetLayoutMode,
            decorate is null ? consumer : decorate(consumer), log);
        return consumer.ToSpriteData();
    }
}

/// <summary>
/// The consumer of <see cref="MapExtraction.ProcessAllMaps"/> for the generator: it keeps the sprite and effect objects of
/// <see cref="SpriteFamilyData"/>, the game maps and the Tiled models (T7.1a); it declines the tile sheets (never computed) and
/// takes the sprite sheets packed but not encoded (<see cref="WantsSpriteSheetPngs"/>), so only the written ones are drawn and encoded.
/// </summary>
public sealed class SpriteFamilyConsumer : IMapFamilyConsumer
{
    private readonly Dictionary<int, SpriteSheetSource> _spriteSheets = new();
    private readonly Dictionary<int, byte[]?> _effectSheets = new();
    private readonly SortedDictionary<int, GameMap> _maps = new();
    private readonly List<TiledMapData> _tiledMaps = new();
    private SpriteSheetSource? _alundraSpriteSheet;
    private byte[]? _alundraEffectSheet;
    private bool _alundraEffectSheetReceived;
    private GameMap? _alundraMap;

    /// <summary>The generator takes the sprite sheets packed and not encoded.</summary>
    public bool WantsSpriteSheetPngs => false;

    public void AlundraMapSpriteSheet(byte[] png) => _alundraSpriteSheet = SpriteSheetSource.FromBytes(png);

    public void AlundraMapSpriteSheetDeferred(DeferredSpriteSheet sheet) => _alundraSpriteSheet = SpriteSheetSource.FromDeferred(sheet);

    public void AlundraMapEffectSheet(byte[]? png)
    {
        _alundraEffectSheet = png;
        _alundraEffectSheetReceived = true;
    }

    public void AlundraMap(GameMap gameMap) => _alundraMap = gameMap;

    /// <summary>The generator writes no tile sheet: the analyser is told not to compute them.</summary>
    public bool WantsTileSheets => false;

    public void MapSpriteSheet(int id, byte[] png) => _spriteSheets[id] = SpriteSheetSource.FromBytes(png);

    public void MapSpriteSheetDeferred(int id, DeferredSpriteSheet sheet) => _spriteSheets[id] = SpriteSheetSource.FromDeferred(sheet);

    public void MapEffectSheet(int id, byte[]? png) => _effectSheets[id] = png;

    /// <summary>The game map is kept as an object (the readers read it directly).</summary>
    public void Map(int id, GameMap gameMap) => _maps[id] = gameMap;

    /// <summary>
    /// The three models and the file names are kept; the tileset PNG is encoded here, with the extractor's encoder, because the
    /// result's bitmap is disposed when this returns.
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
