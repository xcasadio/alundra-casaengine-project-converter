using AlundraEngine.DatasBin;

namespace AlundraCasaEngineProjectConverter.Readers;

public sealed class SpriteQuad
{
    public int Spritesheet;
    public int Palette;
    public int AtlasX;
    public int AtlasY;
    public int Width;
    public int Height;
    public int X1, Y1, X2, Y2, X3, Y3, X4, Y4;
    public long Signature;
}

/// <summary>
/// One frame's 3D collision volume (SiFrame.CollisionData), exactly as the extractor exports it.
/// Offset is the box's MIN CORNER, in pixels, relative to the entity's feet; Width/Depth/Height are
/// its extents along X (east), Y (ground depth) and Z (elevation). Most frames carry none.
/// </summary>
public sealed class SpriteFrameCollision
{
    public int OffsetX;
    public int OffsetY;
    public int OffsetZ;
    public int Width;
    public int Depth;
    public int Height;

    public bool HasSameVolumeAs(SpriteFrameCollision other)
    {
        return OffsetX == other.OffsetX
               && OffsetY == other.OffsetY
               && OffsetZ == other.OffsetZ
               && Width == other.Width
               && Depth == other.Depth
               && Height == other.Height;
    }
}

public sealed class SpriteFrame
{
    /// <summary>
    /// How long this frame is held, in game frames (the source is PAL, so 50 Hz).
    ///
    /// Only the low 7 bits of SiFrame.Delay carry the duration - bit 7 marks a frame that plays
    /// for that long and then advances, and EntityManager.UpdateAnimation reads it as
    /// <c>Delay &amp; 0x7f</c> everywhere. Every one of the 376441 displayable frames in the game
    /// sets that bit, so taking the byte at face value stretched every animation by a factor of
    /// 17 to 129 (a 0x88 walk frame is 8 game frames, not 136).
    /// </summary>
    public int DelayFrames;

    /// <summary>
    /// Raw SiFrame.Delay of the animation's trailing frame, which carries no images and no
    /// duration: it is a control code. 1 loops back to frame 0; anything else (always 0 in the
    /// shipped data) chains to the animation named by the frame's TransformIndexLow. All 92452
    /// animations end with exactly one such frame.
    /// </summary>
    public int TerminatorCode;

    /// <summary>
    /// Raw SiFrame.TransformIndexLow (an unmasked byte, see SiFrame.cs). Only meaningful on the
    /// trailing terminator frame: EntityManager.UpdateAnimation reads its bit 7 to choose Hold vs
    /// Chain, and on Chain assigns the whole byte to TargetAnimationId with no mask
    /// (EntityManager.cs:267-279) - see AnimationEndClassifier.
    /// </summary>
    public int TransformIndexLow;

    public IReadOnlyList<SpriteQuad> Quads = Array.Empty<SpriteQuad>();

    /// <summary>
    /// The frame's 3D collision volume, or null when the frame declares none (the common case).
    /// </summary>
    public SpriteFrameCollision? Collision;

    /// <summary>
    /// Alundra's per-frame image-depth-sort bias (SiImageSet.DepthSortValue, exported as
    /// Images.DepthSortValue), 0 on a terminator frame (it carries no Images). The original folds
    /// this into <c>EntityManager.SortEntities</c>'s <c>sortValue = PosY + (ImageDepthSortValue &lt;&lt; 16)</c>
    /// (EntityManager.cs:1049) - a per-frame pixel bias on top of the entity's own logical PosY - see
    /// SpriteWriter's class doc for how this converter exports it.
    /// </summary>
    public int Idsv;

    public bool IsTerminator => Quads.Count == 0;
}

public sealed class SpriteAnimation
{
    public IReadOnlyList<SpriteFrame> Frames = Array.Empty<SpriteFrame>();
}

/// <summary>
/// One AnimSet entry's header fields (AnimationSet, exported alongside PreloadedAnims), exactly as
/// the extractor exports them - everything the original reads to drive movement for that anim set,
/// on top of the frame data already covered by <see cref="SpriteAnimation"/>. Speed and Acceleration
/// are the values EntityManager/PlayerManager scale an entity's velocity by (ushort/byte in the
/// source, widened here); Flags and Unknown are SiAnimationSet's two control bytes and
/// IsZForceApplied is their (Flags &lt;&lt; 8) | Unknown combination - PlayerManager tests it as a
/// signed 16-bit value, hence the short cast when it must be computed rather than read from the JSON.
/// Sfx is the sound-effect index the animation set triggers, if any.
/// </summary>
public sealed class AnimSetHeader
{
    public int Speed;
    public int Acceleration;
    public int Flags;
    public int Unknown;
    public int Sfx;
    public int IsZForceApplied;
}

/// <summary>
/// The body volume declared by a sprite record's header (SpriteRecord.Header), exactly as the
/// extractor exports it. Unlike <see cref="SpriteFrameCollision"/>, which changes frame by frame,
/// this one belongs to the entity as a whole: Offset is the box's MIN CORNER, in pixels, relative
/// to the entity's feet, and SizeX/SizeY/SizeZ are its extents along X (east), Y (ground depth) and
/// Z (elevation). A record may declare a degenerate box (any size 0), which means "no body".
/// </summary>
public sealed class SpriteBodyBox
{
    public int OffsetX;
    public int OffsetY;
    public int OffsetZ;
    public int SizeX;
    public int SizeY;
    public int SizeZ;

    public bool HasPositiveVolume => SizeX > 0 && SizeY > 0 && SizeZ > 0;

    public bool HasSameVolumeAs(SpriteBodyBox other)
    {
        return OffsetX == other.OffsetX
               && OffsetY == other.OffsetY
               && OffsetZ == other.OffsetZ
               && SizeX == other.SizeX
               && SizeY == other.SizeY
               && SizeZ == other.SizeZ;
    }
}

/// <summary>
/// SpriteRecord.Header's remaining fields, exactly as the extractor exports them - the ones
/// EntityManager.InitializeEntity (alundra-datas-analyser AlundraTools/AlundraEngine/Gameplay/
/// EntityManager.cs:90-115) reads to finish spawning an entity, on top of the body volume already
/// covered by <see cref="SpriteBodyBox"/> (OffsetX/Y/Z, SizeX/Y/Z duplicated here so the whole
/// header travels as one object). MoreFlags/CanPickup/FlagsPortraitShadowType are the three bytes
/// EntityManager packs into Entity.Flags (bits 0-7/8-15/16-23); ProgramLoad/Tick/Touch/Deactivate/
/// Interact are script slot indices; Contents is read by GameEngine.InitializeContents; BreakEffect
/// (header +0x1E, the extractor's Ubuff[14]) is read by DestroyEntity 0x8003A59C: the effect id it
/// creates when the caller passes fx == -1, 0 = no effect. Every field
/// defaults to 0 when the source record omits it (only synthetic test fixtures do).
/// </summary>
public sealed class SpriteRecordHeader
{
    public int MoreFlags;
    public int CanPickup;
    public int FlagsPortraitShadowType;
    public int ProgramLoad;
    public int ProgramTick;
    public int ProgramTouch;
    public int ProgramDeactivate;
    public int ProgramInteract;
    public int OffsetX;
    public int OffsetY;
    public int OffsetZ;
    public int SizeX;
    public int SizeY;
    public int SizeZ;
    public int BreakEffect;
    public int Contents;
}

/// <summary>
/// One deduplicated Alundra sprite bank (Header.Sector5Id). AnimSets[j] holds up to 4 directions
/// (index 0=Down, 1=Up, 2=Left, 3=Right, matching SiAnimDir/AnimationSet.PreloadedAnims in the
/// extractor) - an entry is null if that direction has no frames.
/// </summary>
public sealed class SpriteBank
{
    public int Sector5Id;
    // Sector5Id is only unique within its own source: map_alundra.json's SpriteRecords - the game's
    // own naming calls this the "hero" table, though the vast majority of its entries are ordinary
    // map entities, not the hero himself - and every regular map's SpriteRecords are separate id
    // spaces that happen to reuse the same small integers (verified against real data: id 82 in
    // map_alundra.json is an unrelated 2-frame bank, not the map_4/map_5 NPC bank also numbered 82).
    // BankKey keeps them from colliding.
    public bool IsAlundraBank;
    public int SourceMapIndex; // -1 for the map_alundra.json bank
    public string SourceSpritesheetFileName = string.Empty;
    public IReadOnlyList<SpriteAnimation?[]> AnimSets = Array.Empty<SpriteAnimation?[]>();

    /// <summary>
    /// AnimSets[j]'s own header fields (see <see cref="AnimSetHeader"/>), same indexing as
    /// <see cref="AnimSets"/> - one entry per AnimSet index the record declares, independent of
    /// whether any direction actually converted frames.
    /// </summary>
    public IReadOnlyList<AnimSetHeader> AnimSetHeaders = Array.Empty<AnimSetHeader>();

    /// <summary>
    /// The header's body volume, or null when the record declares none. Read from the first record
    /// this bank was found in, like every other field of the bank.
    /// </summary>
    public SpriteBodyBox? BodyBox;

    /// <summary>
    /// The rest of the header's runtime fields (see <see cref="SpriteRecordHeader"/>), read from the
    /// same record <see cref="BodyBox"/> came from.
    /// </summary>
    public SpriteRecordHeader Header = new();

    /// <summary>
    /// The dialogue portrait of the bank's canonical record (E19.f4a), a quad of the bank's own spritesheet, or null when the
    /// record has none (the header's FlagsPortraitShadowType bit 0x80 is clear on 370 of the 395 banks).
    /// </summary>
    public SpriteQuad? DialoguePortrait;

    public string BankKey => IsAlundraBank ? $"alundra_{Sector5Id}" : $"{Sector5Id}";
}

/// <summary>
/// Reads every unique sprite bank from the analyser's game maps (plan task T6.1b: the members read are the ones the old code read
/// from the JSON properties of the same name, mapping.md section 2.1). The same Sector5Id bank is duplicated
/// verbatim in every regular map that uses it (verified against real data before relying on it),
/// so the first map a bank is found in becomes its canonical source for both animation data and
/// the spritesheet texture it references. The bank(s) from the shared Alundra map are read separately
/// since they are not part of the same id space (see SpriteBank.BankKey).
/// </summary>
public static class SpriteBankReader
{
    /// <summary>
    /// The spritesheet every bank read out of the shared Alundra map shares. It is half of the key
    /// a sprite asset id is built from (<see cref="Writers.SpriteWriter.SpriteAssetId"/>), so a
    /// consumer that only knows a signature from the hero table can still name the exact asset.
    /// </summary>
    public const string AlundraSpritesheetFileName = "map_alundra_spritesheet.png";

    /// <summary>
    /// The member of the shared Alundra map that carries the inventory's opening portrait,
    /// sprite record 0's portrait image (<c>GameMap.InventoryPortrait</c>). No
    /// animation uses that image, so no bank's quads reach it (docs/plan-portrait-inventaire.md, P2).
    /// </summary>
    public const string InventoryPortraitPropertyName = "InventoryPortrait";

    /// <summary>
    /// The member of a sprite record that carries its dialogue portrait (E19.f4a): a quad of the map's own spritesheet, present
    /// exactly where the header's <c>FlagsPortraitShadowType</c> has <see cref="DialoguePortraitFlag"/> set (25 banks).
    /// </summary>
    public const string DialoguePortraitPropertyName = "DialoguePortrait";

    /// <summary>The bit of <c>FlagsPortraitShadowType</c> (header byte packed into entity flags bits 16-23, 0x800000) that says the entity has a dialogue portrait.</summary>
    public const int DialoguePortraitFlag = 0x80;

    /// <summary>
    /// Reads the shared Alundra map's <see cref="InventoryPortraitPropertyName"/> as a quad of the
    /// <see cref="AlundraSpritesheetFileName"/> atlas, or null when the map carries none.
    /// </summary>
    public static SpriteQuad? ReadInventoryPortrait(GameMap alundraMap)
    {
        ArgumentNullException.ThrowIfNull(alundraMap);
        return alundraMap.InventoryPortrait is { } portrait ? ReadQuad(portrait) : null;
    }

    /// <summary>
    /// Reads every bank. When <paramref name="validSpriteIndicesByMap"/> is given, it also receives, for every map
    /// (key = the map number), the ascending indices 0..255 of that map's <c>SpriteInfo.SpriteRecords</c> whose record is not null:
    /// the sprite-table indices a map can spawn (E20.e0x, D-E20-33). It is a side output; the bank deduplication is unchanged.
    /// </summary>
    public static IReadOnlyList<SpriteBank> ReadAllBanks(
        SpriteFamilyData data, ConversionReport report,
        IDictionary<int, IReadOnlyList<int>>? validSpriteIndicesByMap = null)
    {
        ArgumentNullException.ThrowIfNull(data);
        var banksByKey = new Dictionary<string, SpriteBank>();

        ReadMapSpriteRecords(
            data.AlundraMap, mapIndex: -1, AlundraSpritesheetFileName, isAlundraBank: true, banksByKey, report, validIndices: null);

        foreach (var (mapIndex, mapData) in data.Maps)
        {
            var validIndices = validSpriteIndicesByMap == null ? null : new List<int>();
            ReadMapSpriteRecords(
                mapData.Map, mapIndex, SpriteFamilyData.SpriteSheetFileName(mapIndex), isAlundraBank: false, banksByKey, report, validIndices);
            if (validSpriteIndicesByMap != null)
            {
                validSpriteIndicesByMap[mapIndex] = validIndices!;
            }
        }

        return banksByKey.Values.OrderBy(bank => bank.IsAlundraBank).ThenBy(bank => bank.Sector5Id).ToList();
    }

    private static void ReadMapSpriteRecords(
        GameMap map, int mapIndex, string spritesheetFileName, bool isAlundraBank,
        Dictionary<string, SpriteBank> banksByKey,
        ConversionReport report,
        List<int>? validIndices)
    {
        // A map without SpriteInfo (the old code threw on the JSON null) has no record: no such map exists on the French disc.
        var spriteInfo = map.SpriteInfo;
        var records = spriteInfo?.SpriteRecords;
        if (validIndices != null)
        {
            CollectValidSpriteIndices(spriteInfo, records, mapIndex, validIndices, report);
        }

        if (records == null)
        {
            return;
        }

        foreach (var record in records)
        {
            if (record == null)
            {
                continue;
            }

            var headerElement = record.Header;
            var sector5Id = headerElement.Sector5Id;
            var bankKey = isAlundraBank ? $"alundra_{sector5Id}" : $"{sector5Id}";
            if (banksByKey.TryGetValue(bankKey, out var existingBank))
            {
                // Same content across maps (verified); first occurrence is canonical. The body box
                // is checked rather than assumed: a later map disagreeing about it is ignored, but
                // counted, so the assumption stays measurable instead of silent.
                var duplicateBodyBox = ReadBodyBox(headerElement);
                if (!SameBodyBox(existingBank.BodyBox, duplicateBodyBox))
                {
                    report.Increment("Sprites.BodyBoxConflicts");
                }

                continue;
            }

            if (record.AnimSets == null)
            {
                continue;
            }

            var animSets = new List<SpriteAnimation?[]>();
            var animSetHeaders = new List<AnimSetHeader>();
            foreach (var animSetElement in record.AnimSets)
            {
                animSets.Add(ReadAnimSet(animSetElement));
                animSetHeaders.Add(ReadAnimSetHeader(animSetElement));
            }

            var bodyBox = ReadBodyBox(headerElement);
            var header = ReadHeader(headerElement, bodyBox);
            var dialoguePortrait = record.DialoguePortrait is { } portrait ? ReadQuad(portrait) : null;
            if (dialoguePortrait == null && (header.FlagsPortraitShadowType & DialoguePortraitFlag) != 0)
            {
                report.Warnings.Add(
                    $"bank_{bankKey}: the header sets the dialogue-portrait flag (FlagsPortraitShadowType bit 0x{DialoguePortraitFlag:X2}) "
                    + $"but the record carries no {DialoguePortraitPropertyName}: its speakers open without a portrait.");
            }

            banksByKey[bankKey] = new SpriteBank
            {
                Sector5Id = sector5Id,
                IsAlundraBank = isAlundraBank,
                SourceMapIndex = mapIndex,
                SourceSpritesheetFileName = spritesheetFileName,
                AnimSets = animSets,
                AnimSetHeaders = animSetHeaders,
                BodyBox = bodyBox,
                Header = header,
                DialoguePortrait = dialoguePortrait,
            };
        }
    }

    /// <summary>
    /// The highest sprite-table index (the table has 257 entries; the game looks 0..255 up, the last entry is never an index).
    /// </summary>
    private const int MaxSpriteTableIndex = 255;

    /// <summary>
    /// Fills <paramref name="validIndices"/> with the indices 0..255 of <paramref name="records"/> (null when the map has no
    /// SpriteRecords) whose record is not null. The sprite table says the same thing (an entry other than -1
    /// is a record): when the map has a <c>SpriteTable</c> and it disagrees, that is a hard error of the report, not a silent choice.
    /// </summary>
    private static void CollectValidSpriteIndices(
        SpriteInfo? spriteInfo, SpriteRecord?[]? records, int mapIndex, List<int> validIndices, ConversionReport report)
    {
        if (records != null)
        {
            var index = 0;
            foreach (var record in records)
            {
                if (index > MaxSpriteTableIndex)
                {
                    break;
                }

                if (record != null)
                {
                    validIndices.Add(index);
                }

                index++;
            }
        }

        if (spriteInfo?.SpriteTable is not { } table)
        {
            return;
        }

        var tableIndices = new List<int>();
        var tableIndex = 0;
        foreach (var entry in table)
        {
            if (tableIndex > MaxSpriteTableIndex)
            {
                break;
            }

            if (entry != -1)
            {
                tableIndices.Add(tableIndex);
            }

            tableIndex++;
        }

        if (!tableIndices.SequenceEqual(validIndices))
        {
            report.Errors.Add(
                $"map_{mapIndex}: the non-null SpriteRecords indices [{string.Join(",", validIndices)}] differ from the "
                + $"SpriteTable entries other than -1 [{string.Join(",", tableIndices)}]; map-sprite-indices.json cannot be written.");
        }
    }

    /// <summary>
    /// Reads SpriteRecord.Header's body volume. The six fields always exist, so the bank always gets a body box
    /// (a degenerate one, any size 0, means "no body").
    /// </summary>
    private static SpriteBodyBox? ReadBodyBox(SpriteTableHeader headerElement)
    {
        return new SpriteBodyBox
        {
            OffsetX = headerElement.OffsetX,
            OffsetY = headerElement.OffsetY,
            OffsetZ = headerElement.OffsetZ,
            SizeX = headerElement.SizeX,
            SizeY = headerElement.SizeY,
            SizeZ = headerElement.SizeZ,
        };
    }

    /// <summary>
    /// Reads the rest of SpriteRecord.Header (see <see cref="SpriteRecordHeader"/>), reusing the
    /// body box already read for OffsetX/Y/Z and SizeX/Y/Z.
    /// </summary>
    private static SpriteRecordHeader ReadHeader(SpriteTableHeader headerElement, SpriteBodyBox? bodyBox)
    {
        return new SpriteRecordHeader
        {
            MoreFlags = headerElement.MoreFlags,
            CanPickup = headerElement.CanPickup,
            FlagsPortraitShadowType = headerElement.FlagsPortraitShadowType,
            ProgramLoad = headerElement.ProgramLoad,
            ProgramTick = headerElement.ProgramTick,
            ProgramTouch = headerElement.ProgramTouch,
            ProgramDeactivate = headerElement.ProgramDeactivate,
            ProgramInteract = headerElement.ProgramInteract,
            OffsetX = bodyBox?.OffsetX ?? 0,
            OffsetY = bodyBox?.OffsetY ?? 0,
            OffsetZ = bodyBox?.OffsetZ ?? 0,
            SizeX = bodyBox?.SizeX ?? 0,
            SizeY = bodyBox?.SizeY ?? 0,
            SizeZ = bodyBox?.SizeZ ?? 0,
            BreakEffect = headerElement.BreakEffect,
            Contents = headerElement.Contents,
        };
    }

    private static bool SameBodyBox(SpriteBodyBox? left, SpriteBodyBox? right)
    {
        if (left == null || right == null)
        {
            return left == null && right == null;
        }

        return left.HasSameVolumeAs(right);
    }

    /// <summary>
    /// Reads one AnimSet entry's header fields (see <see cref="AnimSetHeader"/>). IsZForceApplied is the analyser's computed
    /// member, (short)((Flags &lt;&lt; 8) | Unknown), the one the JSON carried; PlayerManager tests it as a signed 16-bit value.
    /// </summary>
    private static AnimSetHeader ReadAnimSetHeader(AnimationSet? animSetElement)
    {
        if (animSetElement == null)
        {
            return new AnimSetHeader();
        }

        return new AnimSetHeader
        {
            Speed = animSetElement.Speed,
            Acceleration = animSetElement.Acceleration,
            Flags = animSetElement.Flags,
            Unknown = animSetElement.Unknown,
            Sfx = animSetElement.Sfx,
            IsZForceApplied = animSetElement.IsZForceApplied,
        };
    }

    private static SpriteAnimation?[] ReadAnimSet(AnimationSet? animSetElement)
    {
        var directions = new SpriteAnimation?[4];

        if (animSetElement?.PreloadedAnims is not { } preloadedAnims)
        {
            return directions;
        }

        var directionIndex = 0;
        foreach (var animElement in preloadedAnims)
        {
            if (directionIndex >= directions.Length)
            {
                break;
            }

            directions[directionIndex] = ReadAnimation(animElement);
            directionIndex++;
        }

        return directions;
    }

    private static SpriteAnimation? ReadAnimation(SiAnimation? animElement)
    {
        if (animElement?.Frames is not { } framesElement)
        {
            return null;
        }

        var frames = new List<SpriteFrame>();
        foreach (var frameElement in framesElement)
        {
            if (frameElement == null)
            {
                continue;
            }

            var rawDelay = (int)frameElement.Delay;
            var transformIndexLow = (int)frameElement.TransformIndexLow;
            var quads = new List<SpriteQuad>();
            var idsv = 0;

            if (frameElement.Images is { } imagesElement)
            {
                idsv = imagesElement.DepthSortValue;

                if (imagesElement.Images is { } quadsElement)
                {
                    foreach (var quadElement in quadsElement)
                    {
                        quads.Add(ReadQuad(quadElement));
                    }
                }
            }

            frames.Add(new SpriteFrame
            {
                DelayFrames = rawDelay & 0x7f,
                TerminatorCode = rawDelay,
                TransformIndexLow = transformIndexLow,
                Quads = quads,
                Collision = ReadCollision(frameElement),
                Idsv = idsv,
            });
        }

        return frames.Count == 0 ? null : new SpriteAnimation { Frames = frames };
    }

    private static SpriteFrameCollision? ReadCollision(SiFrame frameElement)
    {
        if (frameElement.CollisionData is not { } collisionElement)
        {
            return null; // null on most frames
        }

        return new SpriteFrameCollision
        {
            OffsetX = collisionElement.OffsetX,
            OffsetY = collisionElement.OffsetY,
            OffsetZ = collisionElement.OffsetZ,
            Width = collisionElement.Width,
            Depth = collisionElement.Depth,
            Height = collisionElement.Height,
        };
    }

    private static SpriteQuad ReadQuad(SiImage quadElement)
    {
        return new SpriteQuad
        {
            Spritesheet = quadElement.Spritesheet,
            Palette = quadElement.Palette,
            AtlasX = quadElement.AtlasX,
            AtlasY = quadElement.AtlasY,
            Width = quadElement.Swidth,
            Height = quadElement.Sheight,
            X1 = quadElement.X1,
            Y1 = quadElement.Y1,
            X2 = quadElement.X2,
            Y2 = quadElement.Y2,
            X3 = quadElement.X3,
            Y3 = quadElement.Y3,
            X4 = quadElement.X4,
            Y4 = quadElement.Y4,
            Signature = quadElement.Signature,
        };
    }
}
