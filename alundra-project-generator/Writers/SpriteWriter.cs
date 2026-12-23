using System.Linq;
using System.Text.Json;
using AlundraCasaEngineProjectConverter.Readers;
using AlundraEngine.DatasBin;
using AlundraExtraction;
using AlundraPrefabInspector;
using CasaEngine.EditorServices;
using CasaEngine.Engine.Geometry;
using CasaEngine.Engine.Physics;
using CasaEngine.Framework.Assets;
using CasaEngine.Framework.Assets.Animations;
using CasaEngine.Framework.Assets.Sprites;
using CasaEngine.Framework.Scene.Entities;
using CasaEngine.Framework.Scene.Entities.Components;
using Microsoft.Xna.Framework;

namespace AlundraCasaEngineProjectConverter.Writers;

/// <summary>
/// Phase 3: converts Alundra sprite banks (deduplicated by Sector5Id) into CasaEngine .sprite and
/// .anim2d assets.
///
/// Mapping decisions (see docs/plan-conversion-agent-ia.md Phase 3 and the accompanying session
/// notes for the full reasoning):
///  - One folder per bank under Entities/, named after the entity the game itself names it (see
///    EntityNameCatalogReader): the map_alundra.json bank is Entities/Alundra. Banks the name table leaves
///    empty, and banks sharing a name, fall back to or keep their bank key. Both the .anim2d and
///    the .sprite assets of a bank live there; the spritesheet textures they all share stay under
///    Sprites/Textures since they belong to no single entity.
///  - One .anim2d per (bank, AnimSet index, direction). Its parts are numbered slots (part0..N-1)
///    sized to the animation's own max simultaneous quad count; a frame with fewer quads than
///    that hides the unused slots for that frame via the Visible track. This does not require
///    "part0 is always the head" style consistency: every part's Sprite/Position/Flip/DrawOrder
///    is keyframed per frame, so a slot showing different content between frames still renders
///    correctly.
///  - One .sprite per unique (source spritesheet, Signature). Signature already combines
///    Spritesheet+Palette+Sx+Sy+Swidth+Sheight, but is only unique WITHIN one map's exported
///    spritesheet PNG (AtlasX/AtlasY are computed per map by the extractor) - so dedup keys on
///    (spritesheet file, Signature), not Signature alone.
///  - SpriteData.Origin is the crop's own center (Width/2, Height/2); the quad's actual on-screen
///    placement (from its X1..Y4 destination corners) becomes the part's per-frame Position
///    instead, at the corners' geometric center. Center-based, not corner-based, so flipping
///    (which mirrors around Origin) doesn't shift the visible position.
///  - Per-frame quad corners (E19.g G2b-3, ADR-0069 of the engine): the PS1 draws every image as a free
///    four-vertex quad, so a part with at least one deformed image (anything but a rectangle of the
///    source size, mirrors included) gets a Corners track APPENDED after every existing track (no
///    existing track name moves). Its keys sit on the times of the part's Sprite keys, only where the
///    state changes (corners active or disabled; a plain image after a deformed one writes a disabled
///    key; hidden frames and the repeated last image of a Hold/Chain animation write none). An active
///    key holds the raw PS1 corners (y flipped) minus the image's Position, in the data order top-left,
///    top-right, bottom-left, bottom-right, and source_offset = (-mx, -my), mx = X1 > X2, my = Y1 > Y3
///    (a mirrored axis names its source window one texel early). Nothing else changes: the Sprite,
///    Position, Visible and flip tracks, the .sprite and .texture files stay as they were.
///  - Per-frame 3D collision (SiFrame.CollisionData) becomes Animation2dData.CollisionKeyframes,
///    one Box fixture per keyframe. Alundra stores the box's MIN CORNER plus its extents, the
///    engine poses a fixture by its CENTRE, hence the +Size/2 shift; sizes stay in pixels and the
///    box is never rotated (Alundra volumes are AABBs). Consecutive frames carrying the same volume
///    emit nothing, a frame that loses its volume emits an empty fixture set, and the trailing
///    terminator frame never emits (see ConvertCollisionKeyframes for the full rule). ProfileName
///    and Tag stay empty: CollisionData carries no attack/defence semantics - that lives in the
///    event bytecode, still out of scope - and an empty profile inherits Trigger in the engine.
///  - Every bank gets an Entities/{name}/{name}.entity prefab (E3.a, docs/plan-e3-collisions.md): a
///    root TransformComponent (inert, carries the entity's LOGICAL pose) with a RenderProjectionComponent
///    child (derives the render pose from the root every update under the world's TopDownElevation
///    policy), which itself carries the AnimatedSpriteComponent with every animation the bank
///    converted (in the same (AnimSet, direction) order they were written); a DepthSortable2DComponent
///    entity-level component; entity-level script_class_name = "Alundra.Entities.EntityScriptProxy"; and - only
///    when the bank's header (SpriteRecord.Header) declares a positive body volume - a
///    CollisionComponent child of the ROOT (sibling of the projection, not of the sprite) with a
///    single Box fixture, the entity's own body box, so its pose stays logical rather than following
///    the render projection. See WriteEntityPrefab for the Kinetic/Pawn decision on that fixture.
///    Banks with no body box (previously skipped) now get the same prefab minus the
///    CollisionComponent, so every SpriteTableIndex a map references resolves to a prefab (see
///    EntityPrefabLinkWriter, Phase 3.5).
///  - Hero SpriteEffectRecords (map_alundra.json) are preserved as a raw JSON companion, not
///    converted to sprites/animations in V1 (their Spritesheet indices exceed the normal 0-7
///    range, suggesting a different graphics source not covered by the atlas-packing fix).
///  - Data/sprite-records.json: one raw companion per emitted prefab, keyed by the prefab's own
///    asset id (the same Guid EntityPrefabLinkWriter, Phase 3.5, writes onto every tileMap record
///    that spawns it), carrying the SpriteRecord.Header fields this converter does not otherwise
///    interpret (see SpriteRecordHeader). The future gameplay DLL needs them to finish faithful
///    entity spawning the way EntityManager.InitializeEntity does - packing Entity.Flags, resolving
///    script program slots, sizing the body volume - so they travel as data rather than being
///    guessed at here. Like hero_effects.json and the per-map events companion, it is NOT
///    registered in the asset catalog: there is no engine type that could load it.
///  - Data/sprite-records.json also carries "IdsvAnimDirs": one entry per (AnimSet index, direction)
///    the bank actually converted, each holding the per-frame Images.DepthSortValue list (source:
///    SpriteFrame.Idsv, read by SpriteBankReader.ReadAnimation from each frame's
///    Images.DepthSortValue - the same SiImageSet.DepthSortValue byte
///    EntityManager.cs:338/1049 folds into sortValue = PosY + (ImageDepthSortValue &lt;&lt; 16) for
///    depth sorting, and which this converter never exported before). Measured across the full
///    corpus (395 unique banks, 9620 (anim,dir) pairs with at least one displayed frame): 2851 of
///    them (about 30%) have a non-constant IDSV between frames, so the full per-frame list is
///    emitted for completeness rather than collapsing to one value per (anim,dir) - see
///    Alundra.Cells.WallPlacementOverlay.ApplyEntitySortKey for the frame-0-only approximation the
///    DLL currently applies from this data, and its documented deviation. Each entry also carries
///    "End" ("Loop" | "Hold" | "Chain", from AnimationEndClassifier reading the animation's trailing
///    control frame - see EntityManager.cs:257-281) and, only when End is "Chain", "ChainTo" (the
///    target AnimSet index, an unmasked byte). This is the same classification that decides the
///    animation's own AnimationType below: Loop stays AnimationType.Loop, Hold/Chain become
///    AnimationType.Once with their terminal keyframe holding the last displayed frame's pose (see
///    ConvertAnimation's repeatLastFrame) - the DLL still needs End/ChainTo to bridge the engine's
///    Once-finished event back to the original's Hold/Chain semantics (docs/plan-conversion-totale.md).
///  - Data/sprite-records.json also carries "AnimSets": one entry per AnimSet index the record
///    declares (source: SpriteBankReader.ReadAnimSetHeader, from SpriteInfo.SpriteRecords[].AnimSets
///    - see AnimSetHeader), in index order, regardless of whether any direction of that index
///    converted frames. It exists so the future gameplay DLL can drive an entity's movement (walk
///    speed above all - docs/plan-conversion-totale.md E2 requires the hero's speed to come from the
///    original data, not be invented) from the same numbers the original engine used, instead of the
///    frame timing this converter already exports for rendering.
///  - Data/sprite-records.json also carries, only for the 25 banks whose header sets bit 0x80 of FlagsPortraitShadowType, a
///    "DialoguePortrait" {SpriteAssetId, Width, Height} (E19.f4a, parent ADR-0005 extended; docs/formats/sprite-records.md): the
///    .sprite of the speaker's dialogue portrait (UI/Portraits/, or the animation sprite already exported when the portrait cell is
///    also an animation quad: bank 15) and its true size. It is omitted when there is none, so the other 370 entries keep their bytes.
///  - Data/sprite-records.json also carries "BreakEffect" (E14.a1a, ADR-0061), between "SizeZ" and "Contents", in every entry and
///    0 included: the sprite header byte +0x1E that DestroyEntity 0x8003A59C reads when its caller passes fx == -1 (the effect id it
///    creates, 0 = none). The extraction already carries it as SpriteRecords[].Header.BreakEffect.
///  - Data/sprite-records.json starts every entry with "BankKey" (E20.e0x, ADR-0062): "alundra_N" (151 entries, the global table) or
///    "N" (244, a map's table), the key the prefab id was derived from. Data/map-sprite-indices.json (same ADR, D-E20-33) lists, per
///    native map (key = the number), the ascending sprite-table indices 0..255 whose record is not null; not catalogued either.
///  - D-N-6 (docs/plan-nettoyage-convertisseur.md): every asset and fixture shape this writer
///    constructs now gets a deterministic id via the engine's additive Guid constructors
///    (ObjectBase(Guid) and its per-type overrides) plus Ids.For(&lt;stable key&gt;) - prefab entity
///    keyed by bankKey/entityFolderName, its components keyed by bankKey + component role, fixture
///    Box shapes keyed by bankKey/animationName + role (and given a matching stable Name, killing
///    the "Object {guid}" leak fact 7 flagged), .anim2d keyed by its own animationName, .sprite
///    keyed by (spritesheet, quad signature) - so two runs on the same input produce byte-identical
///    prefab/anim2d/sprite files, nested shape ids included.
/// </summary>
public static class SpriteWriter
{
    private static readonly string[] DirectionNames = { "down", "up", "left", "right" };
    private const float PsxFrameSeconds = 1f / 50f; // source data is PAL (50 Hz)

    /// <summary>
    /// One (AnimSet index, direction) pair a bank actually converted, with the per-frame
    /// Images.DepthSortValue list of its displayed frames (terminator frames excluded, same as every
    /// other per-frame track this writer emits) - see the class doc's sprite-records.json bullet.
    /// </summary>
    private readonly record struct AnimDirIdsv(
        int Anim, int Direction, List<int> Frames, AnimationEndKind End, int? ChainTo);

    /// <summary>One part's active corner state (the four offsets from the part Position and the source window offset), compared to write keys only at changes.</summary>
    private readonly record struct CornerState(
        Vector2 TopLeft, Vector2 TopRight, Vector2 BottomLeft, Vector2 BottomRight, Point SourceOffset);

    /// <summary>
    /// True when the image is not a rectangle of the source size: a plain image and a mirrored one (corners swapped on an
    /// axis) keep the rectangle path, everything else (scaled, sheared, rotated, free) needs the Corners track.
    /// </summary>
    private static bool IsDeformedQuad(SpriteQuad quad)
    {
        var axisAligned = quad.X1 == quad.X3 && quad.X2 == quad.X4 && quad.Y1 == quad.Y2 && quad.Y3 == quad.Y4;
        return !(axisAligned
                 && Math.Abs(quad.X2 - quad.X1) == quad.Width
                 && Math.Abs(quad.Y3 - quad.Y1) == quad.Height);
    }

    /// <summary>
    /// Converts every sprite bank and returns the prefab asset id each one got, keyed by
    /// <see cref="SpriteBank.BankKey"/> - the same key <see cref="EntityPrefabLinkWriter"/> resolves
    /// a map's Entities records to, so it can link a tileMap record straight to its prefab without
    /// re-deriving anything this phase already knows.
    /// </summary>
    public static IReadOnlyDictionary<string, Guid> ConvertSprites(
        SpriteFamilyData data, string outputDirectory, ConversionReport report)
    {
        var validSpriteIndicesByMap = new SortedDictionary<int, IReadOnlyList<int>>();
        var banks = SpriteBankReader.ReadAllBanks(data, report, validSpriteIndicesByMap);
        var prefabAssetIdsByBankKey = new Dictionary<string, Guid>(StringComparer.Ordinal);

        var entityNamesPath = Path.Combine(AppContext.BaseDirectory, "EntityNames.csv");
        IReadOnlyDictionary<string, string> folderNamesByBankKey;
        if (File.Exists(entityNamesPath))
        {
            var catalog = EntityNameCatalogReader.Read(entityNamesPath, banks);
            folderNamesByBankKey = catalog.FolderNamesByBankKey;
            foreach (var warning in catalog.Warnings)
            {
                report.Warnings.Add(warning);
            }
        }
        else
        {
            report.Errors.Add(
                $"EntityNames.csv not found at '{entityNamesPath}'; entity folders would lose their names.");
            return prefabAssetIdsByBankKey;
        }

        var textureAssetIdsBySpritesheet = new Dictionary<string, Guid>(StringComparer.OrdinalIgnoreCase);
        var spriteAssetIdsByKey = new Dictionary<(string Spritesheet, long Signature), Guid>();
        var headerFieldsByPrefabId = new Dictionary<Guid, SpriteRecordHeader>();
        var dialoguePortraitsByPrefabId = new Dictionary<Guid, DialoguePortraitJson>();
        var idsvAnimDirsByPrefabId = new Dictionary<Guid, List<AnimDirIdsv>>();
        var animSetHeadersByPrefabId = new Dictionary<Guid, IReadOnlyList<AnimSetHeader>>();

        foreach (var bank in banks)
        {
            ConvertBank(
                bank, folderNamesByBankKey[bank.BankKey], data, outputDirectory,
                textureAssetIdsBySpritesheet, spriteAssetIdsByKey, prefabAssetIdsByBankKey,
                headerFieldsByPrefabId, idsvAnimDirsByPrefabId, animSetHeadersByPrefabId, report);
        }

        ConvertInventoryPortrait(data, outputDirectory, textureAssetIdsBySpritesheet, spriteAssetIdsByKey, report);

        ConvertDialoguePortraits(
            banks, data, outputDirectory, textureAssetIdsBySpritesheet, spriteAssetIdsByKey,
            prefabAssetIdsByBankKey, dialoguePortraitsByPrefabId, report);

        EditorAssetCatalogService.Save();

        report.Increment("Assets.Sprite", spriteAssetIdsByKey.Count);
        report.Increment("Sprites.Textures", textureAssetIdsBySpritesheet.Count);

        PreserveHeroEffects(data, outputDirectory, report);
        WriteSpriteRecords(
            outputDirectory, headerFieldsByPrefabId, idsvAnimDirsByPrefabId, animSetHeadersByPrefabId,
            dialoguePortraitsByPrefabId, prefabAssetIdsByBankKey, report);
        WriteMapSpriteIndices(outputDirectory, validSpriteIndicesByMap);

        return prefabAssetIdsByBankKey;
    }

    private static void ConvertBank(
        SpriteBank bank,
        string entityFolderName,
        SpriteFamilyData data,
        string outputDirectory,
        Dictionary<string, Guid> textureAssetIdsBySpritesheet,
        Dictionary<(string Spritesheet, long Signature), Guid> spriteAssetIdsByKey,
        Dictionary<string, Guid> prefabAssetIdsByBankKey,
        Dictionary<Guid, SpriteRecordHeader> headerFieldsByPrefabId,
        Dictionary<Guid, List<AnimDirIdsv>> idsvAnimDirsByPrefabId,
        Dictionary<Guid, IReadOnlyList<AnimSetHeader>> animSetHeadersByPrefabId,
        ConversionReport report)
    {
        Guid textureAssetId;
        try
        {
            textureAssetId = EnsureSpritesheetTexture(
                data, outputDirectory, bank.SourceSpritesheetFileName, textureAssetIdsBySpritesheet);
        }
        catch (Exception exception)
        {
            report.Errors.Add($"bank_{bank.BankKey}: failed to import spritesheet texture - {exception.Message}");
            return;
        }

        var bankRelativeDirectory = Path.Combine("Entities", entityFolderName);
        Directory.CreateDirectory(Path.Combine(outputDirectory, bankRelativeDirectory));
        var quadsRead = 0;
        var quadsConverted = 0;
        var animationAssetIds = new List<Guid>();
        var idsvAnimDirs = new List<AnimDirIdsv>();

        for (var animSetIndex = 0; animSetIndex < bank.AnimSets.Count; animSetIndex++)
        {
            var directions = bank.AnimSets[animSetIndex];
            for (var directionIndex = 0; directionIndex < directions.Length; directionIndex++)
            {
                var animation = directions[directionIndex];
                if (animation == null || animation.Frames.Count == 0)
                {
                    continue;
                }

                var frameIdsvList = new List<int>();
                foreach (var frame in animation.Frames)
                {
                    quadsRead += frame.Quads.Count;
                    if (!frame.IsTerminator)
                    {
                        frameIdsvList.Add(frame.Idsv);
                    }
                }

                var animationEnd = AnimationEndClassifier.Classify(animation, report);
                var chainTo = animationEnd.Kind == AnimationEndKind.Chain
                    ? animationEnd.ChainTargetAnimationId
                    : (int?)null;
                if (animationEnd.Kind == AnimationEndKind.Chain && animationEnd.ChainTargetAnimationId == animSetIndex)
                {
                    report.Increment("Sprites.AnimationsChainSelf");
                }

                report.Increment(animationEnd.Kind switch
                {
                    AnimationEndKind.Loop => "Sprites.AnimationsLoop",
                    AnimationEndKind.Hold => "Sprites.AnimationsHold",
                    AnimationEndKind.Chain => "Sprites.AnimationsChain",
                    _ => "Sprites.AnimationsLoop",
                });

                idsvAnimDirs.Add(new AnimDirIdsv(
                    animSetIndex, directionIndex, frameIdsvList, animationEnd.Kind, chainTo));

                var animationName = $"bank{bank.BankKey}_anim{animSetIndex}_{DirectionNames[directionIndex]}";
                quadsConverted += ConvertAnimation(
                    animation, animationName, bankRelativeDirectory, bank.SourceSpritesheetFileName,
                    textureAssetId, spriteAssetIdsByKey, outputDirectory, animationAssetIds,
                    animationEnd.Kind, report);
            }
        }

        WriteEntityPrefab(
            bank, entityFolderName, bankRelativeDirectory, animationAssetIds, prefabAssetIdsByBankKey,
            headerFieldsByPrefabId, idsvAnimDirs, idsvAnimDirsByPrefabId, animSetHeadersByPrefabId, report);

        report.Increment("Sprites.Banks");
        report.Increment("Sprites.QuadsRead", quadsRead);
        report.Increment("Sprites.QuadsConverted", quadsConverted);
    }

    /// <summary>
    /// Writes Entities/{name}/{name}.entity for every bank (E3.a restructuring,
    /// docs/plan-e3-collisions.md): root TransformComponent (logical pose, inert) -&gt;
    /// RenderProjectionComponent (derives the render pose from the root every update under the
    /// world's TopDownElevation policy) -&gt; AnimatedSpriteComponent carrying the bank's own animation
    /// asset ids (see <see cref="AnimatedSpriteComponent.AnimationAssetIds"/> - built in memory here
    /// rather than through Load, since there is no source document to load from); an entity-level
    /// DepthSortable2DComponent configured like
    /// CasaEngineMonogame/Projects/RPGDemo/Entities/character_link.entity (YSortedWorld render pass,
    /// top-down Y-up sort - the defaults both components already carry), and entity-level
    /// script_class_name = "Alundra.Entities.EntityScriptProxy" so a spawned instance gets the shared gameplay
    /// proxy. The prefab is never Initialize()'d in this process - AssetVerifier (Phase 8) only
    /// Load()s entities - so the proxy class not being loadable here (this converter has no reference
    /// to the Alundra gameplay DLL) never surfaces as a failure; ElementFactory.CreateScriptObject only runs from
    /// Entity.InitializePrivate, which Load never calls.
    ///
    /// When the bank's header also declares a positive body volume, a CollisionComponent child of the
    /// ROOT (sibling of the RenderProjectionComponent, not a descendant of it) carries a single Box
    /// fixture, which is Alundra's per-entity body box (SpriteRecord.Header Offset/Size), as opposed
    /// to the per-frame hitboxes that live on the animations - its effective pose is therefore the
    /// entity's logical pose, not its render pose (intended side effect, no runtime consumer yet). A
    /// record with any size at 0 declares no body and the prefab stays sprite-only (root + projection
    /// + sprite, no collision child).
    ///
    /// PhysicsType is Kinetic: an Alundra entity's body is moved by gameplay code, never by a
    /// simulation, and it must still report contacts - which is exactly the ghost object a kinetic
    /// component builds. With an empty ProfileName on both the definition and the fixture, the
    /// engine's PhysicsType rule resolves the profile to Pawn, the profile meant for such bodies.
    ///
    /// The document is produced by the engine's own entity serializer rather than hand-built, so
    /// the physics_definition node PhysicsBaseComponent.Load reads unconditionally is complete by
    /// construction. D-N-6: every object built here (entity, every component, the body fixture's
    /// Box) is constructed through the engine's additive Guid ctor with an Ids.For(bankKey + role)
    /// key, so this prefab's ids - nested shape ids included - are stable across runs.
    /// </summary>
    private static void WriteEntityPrefab(
        SpriteBank bank,
        string entityFolderName,
        string bankRelativeDirectory,
        List<Guid> animationAssetIds,
        Dictionary<string, Guid> prefabAssetIdsByBankKey,
        Dictionary<Guid, SpriteRecordHeader> headerFieldsByPrefabId,
        List<AnimDirIdsv> idsvAnimDirs,
        Dictionary<Guid, List<AnimDirIdsv>> idsvAnimDirsByPrefabId,
        Dictionary<Guid, IReadOnlyList<AnimSetHeader>> animSetHeadersByPrefabId,
        ConversionReport report)
    {
        var spriteComponent = new AnimatedSpriteComponent(Ids.For($"component:sprite:{bank.BankKey}"))
        {
            Name = nameof(AnimatedSpriteComponent),
        };
        spriteComponent.AnimationAssetIds.AddRange(animationAssetIds);

        // E3.a (docs/plan-e3-collisions.md): the root carries the LOGICAL pose (an inert
        // TransformComponent - CasaEngineMonogame E3.0), a RenderProjectionComponent child derives
        // the render pose from it every update (SimulationSpacePolicy.DeriveRenderPosition under the
        // world's TopDownElevation policy - CasaEngineMonogame/.../RenderProjectionComponent.cs), and
        // the AnimatedSpriteComponent lives under that projection so it renders at the projected
        // position while the collision body below stays in logical space.
        var projectionComponent = new RenderProjectionComponent(Ids.For($"component:projection:{bank.BankKey}"))
        {
            Name = nameof(RenderProjectionComponent),
        };
        projectionComponent.AddChildComponent(spriteComponent);

        var rootComponent = new TransformComponent(Ids.For($"component:transform:{bank.BankKey}"))
        {
            Name = nameof(TransformComponent),
        };
        rootComponent.AddChildComponent(projectionComponent);

        var bodyBox = bank.BodyBox;
        var hasBody = bodyBox != null && bodyBox.HasPositiveVolume;
        if (hasBody)
        {
            // Child of the ROOT, not of the projection: a CollisionComponent's fixtures must stay in
            // logical space, the same space the (still absent) runtime collision consumer will read
            // (docs/plan-e3-collisions.md E3.b/E3.c). Its effective pose is therefore the entity's
            // logical pose rather than its render pose - an intended side effect of this
            // restructuring, with no runtime consumer yet.
            var collisionComponent = new CollisionComponent(Ids.For($"component:collision:{bank.BankKey}"))
            {
                Name = nameof(CollisionComponent),
            };
            collisionComponent.PhysicsDefinition.PhysicsType = PhysicsType.Kinetic;
            collisionComponent.PhysicsDefinition.ProfileName = string.Empty;
            collisionComponent.Fixtures.Add(CreateBodyFixture(bodyBox!, bank.BankKey));
            rootComponent.AddChildComponent(collisionComponent);
        }

        var entity = new Entity(Ids.For($"entity:{bank.BankKey}/{entityFolderName}"))
        {
            Name = entityFolderName,
            RootComponent = rootComponent,
            GameplayProxyClassName = "Alundra.Entities.EntityScriptProxy",
        };
        entity.AddComponent(new DepthSortable2DComponent(Ids.For($"component:depthsort:{bank.BankKey}"))
        {
            Name = nameof(DepthSortable2DComponent),
        });

        // E3.d (docs/plan-e3-collisions.md "DLL - adoption"): the hero's own prefab - the
        // map_alundra.json bank keyed alundra_0 (Sector5Id 0, IsAlundraBank - SpriteBankReader.cs:187,
        // :211) - gets a CharacterControllerComponent with fixed, map-independent capsule values.
        // Radius/Height/SkinWidth/StepHeight/GroundSnapDistance are plausible values (Height/2*Radius
        // satisfies CharacterControllerSettings.Validate even though the mover itself sweeps the
        // sibling CollisionComponent's Box fixture above, not this capsule - docs/plan-e3-collisions.md
        // E3.c C3); Gravity/MaxFallSpeed/WalkabilityMask are exported as 0 and OVERWRITTEN at runtime
        // by WorldProxy.AdoptPlayerPawn, which alone knows this entity's map (Gravity/ZViscosity
        // custom properties) and its own header Flags (ClassA/ClassB). ControlMode is left at its
        // class default (Player) - not written explicitly.
        if (bank.IsAlundraBank && bank.Sector5Id == 0)
        {
            var controllerComponent = new CharacterControllerComponent(Ids.For($"component:charactercontroller:{bank.BankKey}"))
            {
                Name = nameof(CharacterControllerComponent),
            };
            var settings = controllerComponent.Settings;
            settings.Radius = 7.5f;
            settings.Height = 32f;
            settings.SkinWidth = 0.5f;
            settings.StepHeight = 3f;
            settings.GroundSnapDistance = 4f;
            settings.Gravity = 0f;
            settings.MaxFallSpeed = 0f;
            settings.WalkabilityMask = 0u;
            entity.AddComponent(controllerComponent);
            report.Increment("Entities.CharacterControllers");
        }
        // E4.a (docs/plan-e4-deplacement-scripte.md): every OTHER prefab with a positive body box (the
        // same condition CreateBodyFixture above already gates on) also gets a
        // CharacterControllerComponent, so the DLL's per-entity mover (E4.b) has a controller to drive
        // for every scripted NPC. Radius/Height come from THIS bank's own body box (the two horizontal
        // extents give the capsule radius, the vertical extent - or 2*Radius if that would violate
        // CharacterControllerSettings.Validate's Height >= 2*Radius - gives the height); the remaining
        // fields mirror the hero's fixed values (SkinWidth/StepHeight/GroundSnapDistance are plausible
        // constants, not derived from anything Alundra-specific) - Gravity/MaxFallSpeed/WalkabilityMask
        // stay 0, overwritten per-entity at spawn time the same way the hero's are (E4.b). ControlMode
        // is "Script": Move() is honored in every mode except Disabled, and no input ever targets an
        // NPC, so Script only marks intent, matching PlayerSetupWriter's convention of using the enum
        // to document who drives the component.
        else if (hasBody)
        {
            const float skinWidth = 0.5f;
            var radius = Math.Min(bodyBox!.SizeX, bodyBox.SizeY) / 2f;

            // One real bank (map_alundra.json Sector5Id 244) has a degenerate 1x1x1 pixel body box:
            // radius 0.5 exactly equals the fixed skin width above, which
            // CharacterControllerSettings.Validate rejects (skin width must be STRICTLY smaller than
            // the radius). Rather than shrink the shared skin width for every NPC to accommodate one
            // sub-pixel hitbox, this single bank is left without a controller (still gets its
            // CollisionComponent above) - documented deviation, not a silent drop.
            if (radius > skinWidth)
            {
                var height = Math.Max(bodyBox.SizeZ, 2f * radius);

                var controllerComponent = new CharacterControllerComponent(Ids.For($"component:charactercontroller:{bank.BankKey}"))
                {
                    Name = nameof(CharacterControllerComponent),
                };
                var settings = controllerComponent.Settings;
                settings.Radius = radius;
                settings.Height = height;
                settings.SkinWidth = skinWidth;
                settings.StepHeight = 3f;
                settings.GroundSnapDistance = 4f;
                settings.Gravity = 0f;
                settings.MaxFallSpeed = 0f;
                settings.WalkabilityMask = 0u;
                controllerComponent.SetControlMode(CharacterControlMode.Script);
                entity.AddComponent(controllerComponent);
                report.Increment("Entities.CharacterControllers");
            }
            else
            {
                report.Warnings.Add(
                    $"Sprites: bank '{bank.BankKey}' has a body box too small for a character controller " +
                    $"(radius {radius:0.###} <= skin width {skinWidth}); no CharacterControllerComponent was added.");
                report.Increment("Entities.CharacterControllersSkippedDegenerateBody");
            }
        }

        var relativePath = Path.Combine(bankRelativeDirectory, $"{entityFolderName}.entity");
        EditorAssetWriterService.SaveAsset(relativePath, entity);
        EditorAssetCatalogService.Add(new AssetInfo(entity.Id)
        {
            Name = entity.Name,
            FileName = relativePath,
        });

        prefabAssetIdsByBankKey[bank.BankKey] = entity.Id;
        headerFieldsByPrefabId[entity.Id] = bank.Header;
        idsvAnimDirsByPrefabId[entity.Id] = idsvAnimDirs;
        animSetHeadersByPrefabId[entity.Id] = bank.AnimSetHeaders;

        report.Increment("Entities.Prefabs");
        report.Increment(hasBody ? "Entities.BodyPrefabs" : "Entities.SpriteOnlyPrefabs");
    }

    /// <summary>
    /// Same convention as <see cref="CreateColliderFixture"/>: Alundra gives the box's MIN CORNER
    /// plus its extents in pixels with the origin at the entity's feet, the engine poses a fixture
    /// by its CENTRE, hence the +Size/2 shift; the box is never rotated (Alundra volumes are AABBs)
    /// and no Y negation applies - fixtures live in LOGICAL space, not in the render space the
    /// animation parts use.
    ///
    /// ProfileName and Tag stay empty: an empty fixture profile inherits the component's, which the
    /// Kinetic PhysicsType resolves to Pawn.
    ///
    /// D-N-6: this Box's id and Name are deterministic (Ids.For("fixture-box:body:" + bankKey)) -
    /// its id is serialized (a stable Name alone would not survive the double-export oracle), and
    /// the stable Name also kills the "Object {guid}" leak fact 7 flagged for fixture shapes with no
    /// authored name.
    /// </summary>
    private static ColliderFixture CreateBodyFixture(SpriteBodyBox bodyBox, string bankKey)
    {
        return new ColliderFixture
        {
            Shape = new Box(Ids.For($"fixture-box:body:{bankKey}"))
            {
                Name = $"fixture-box:body:{bankKey}",
                Size = new Vector3(bodyBox.SizeX, bodyBox.SizeY, bodyBox.SizeZ),
            },
            LocalPosition = new Vector3(
                bodyBox.OffsetX + bodyBox.SizeX / 2f,
                bodyBox.OffsetY + bodyBox.SizeY / 2f,
                bodyBox.OffsetZ + bodyBox.SizeZ / 2f),
            LocalRotation = Quaternion.Identity,
            ProfileName = string.Empty,
            Tag = string.Empty,
        };
    }

    private static int ConvertAnimation(
        SpriteAnimation animation,
        string animationName,
        string bankRelativeDirectory,
        string spritesheetFileName,
        Guid textureAssetId,
        Dictionary<(string Spritesheet, long Signature), Guid> spriteAssetIdsByKey,
        string outputDirectory,
        List<Guid> animationAssetIds,
        AnimationEndKind endKind,
        ConversionReport report)
    {
        // Frame start times. The trailing terminator frame carries a control code rather than a
        // duration (SpriteFrame.TerminatorCode), so it contributes nothing to the timeline - it
        // just lands on the end of the last displayed frame, where its all-parts-hidden keyframe
        // gives Animation2dData the animation's real duration.
        var frameTimes = new float[animation.Frames.Count];
        var cumulativeSeconds = 0f;
        for (var frameIndex = 0; frameIndex < animation.Frames.Count; frameIndex++)
        {
            var frame = animation.Frames[frameIndex];
            frameTimes[frameIndex] = cumulativeSeconds;
            if (!frame.IsTerminator)
            {
                cumulativeSeconds += frame.DelayFrames * PsxFrameSeconds;
            }
        }

        var maxQuadCount = 0;
        foreach (var frame in animation.Frames)
        {
            maxQuadCount = Math.Max(maxQuadCount, frame.Quads.Count);
        }

        if (maxQuadCount == 0)
        {
            return 0;
        }

        var animationAsset = new Animation2dData(Ids.For($"anim2d:{animationName}"))
        {
            Name = animationName,
            AnimationType = endKind == AnimationEndKind.Loop ? AnimationType.Loop : AnimationType.Once,
        };

        // Hold/Chain animations play Once: Animation2dCompositionSampler clamps CurrentTime at
        // DurationSeconds (the last displayed frame's end) and keeps sampling the tracks there, so
        // whatever pose the terminal keyframe holds is what stays on screen forever after. The
        // reader's terminator frame carries no quads, so without this the sampler would hide every
        // part at t_end instead of holding the last displayed frame - see the class doc's
        // AnimationEndKind bullet. Loop animations are unaffected (repeatLastFrame stays false),
        // keeping their output byte-identical to before this change.
        var repeatLastFrame = endKind != AnimationEndKind.Loop
            && animation.Frames.Count >= 2
            && animation.Frames[^1].IsTerminator;
        var lastDisplayedFrameIndex = animation.Frames.Count - 2;

        var convertedQuadCount = 0;
        var deformedQuadCount = 0;
        var cornerKeyframeCount = 0;
        var cornersTracks = new List<Animation2dTrackData>();

        for (var partIndex = 0; partIndex < maxQuadCount; partIndex++)
        {
            var partId = $"part{partIndex}";

            // Depth order. Alundra draws a frame's images in reverse array order at a single shared
            // entity depth (GraphicManager.RenderEntities: for idex = NumberOfImages-1 downto 0),
            // so image[0] is painted last and ends up frontmost, image[N-1] backmost. CasaEngine
            // draws higher DrawOrder in front (SpriteRendererComponent sorts higher z to the back;
            // zOrder = Z - DrawOrder*k, and the depth-sortable path adds DrawOrder to
            // LocalSortOffset the same way). So part[0] (=image[0]) must get the highest DrawOrder.
            // This ordering is purely index-based and identical for every frame, so it lives on the
            // part default rather than a per-frame track.
            animationAsset.Parts.Add(new Animation2dPartData
            {
                Id = partId,
                Name = partId,
                DefaultVisible = false,
                DefaultDrawOrder = maxQuadCount - 1 - partIndex,
            });

            var spriteTrack = NewTrack(partId, Animation2dTrackProperty.Sprite);
            var positionTrack = NewTrack(partId, Animation2dTrackProperty.Position);
            var visibleTrack = NewTrack(partId, Animation2dTrackProperty.Visible);
            var flipXTrack = NewTrack(partId, Animation2dTrackProperty.FlipX);
            var flipYTrack = NewTrack(partId, Animation2dTrackProperty.FlipY);
            var usesFlipX = false;
            var usesFlipY = false;
            var cornersTrack = NewTrack(partId, Animation2dTrackProperty.Corners);
            CornerState? activeCorners = null;
            var partHasDeformedQuad = false;

            for (var frameIndex = 0; frameIndex < animation.Frames.Count; frameIndex++)
            {
                var time = frameTimes[frameIndex];

                // On the terminal keyframe of a Hold/Chain animation, repeat the last displayed
                // frame's values instead of the terminator's own (empty) quads - see repeatLastFrame
                // above.
                var isTerminalRepeatFrame = repeatLastFrame && frameIndex == animation.Frames.Count - 1;
                var frame = isTerminalRepeatFrame
                    ? animation.Frames[lastDisplayedFrameIndex]
                    : animation.Frames[frameIndex];

                if (partIndex >= frame.Quads.Count)
                {
                    // Zero-duration Loop (E19.m7, O-E19-9): the only displayed frame lasts 0 ticks (Delay 0x80),
                    // and the binary holds it (UpdateAnimation decrements its countdown before testing it, so
                    // the frame stays up for 2^32 - 1 ticks and the loop counter stays 0). The terminator would
                    // put a hide key at the same instant 0 as the frame's show key and win, so it emits nothing
                    // and every part keeps [true@0], duration 0. A Loop with a non-zero duration is unchanged.
                    if (endKind == AnimationEndKind.Loop && frame.IsTerminator && cumulativeSeconds == 0f)
                    {
                        continue;
                    }

                    visibleTrack.VisibleKeyframes.Add(new Animation2dBoolKeyframeData(time, false));
                    continue;
                }

                var quad = frame.Quads[partIndex];
                if (!isTerminalRepeatFrame)
                {
                    // The synthetic terminal repeat re-emits an already-counted quad: counting it
                    // again would break the Sprites.QuadsRead == Sprites.QuadsConverted invariant
                    // (docs/demarrage-nouvelle-partie.md, "0 quad perdu").
                    convertedQuadCount++;
                }

                var spriteId = EnsureSpriteData(
                    quad, spritesheetFileName, textureAssetId, bankRelativeDirectory,
                    spriteAssetIdsByKey, outputDirectory);

                var minX = Math.Min(Math.Min(quad.X1, quad.X2), Math.Min(quad.X3, quad.X4));
                var maxX = Math.Max(Math.Max(quad.X1, quad.X2), Math.Max(quad.X3, quad.X4));
                var minY = Math.Min(Math.Min(quad.Y1, quad.Y2), Math.Min(quad.Y3, quad.Y4));
                var maxY = Math.Max(Math.Max(quad.Y1, quad.Y2), Math.Max(quad.Y3, quad.Y4));

                // Alundra's destination corners are screen-space Y-down (Y1 negative = above the
                // entity anchor). CasaEngine composes parts in a Y-up local space: the engine
                // renderer and Animation2dBoundsCalculator both place a part's sprite so that its
                // Origin lands at part.Position with the sprite extending up by Origin.Y, and a
                // part sitting above the anchor needs a positive Position.Y. So X carries over
                // directly but Y must be negated. Missing this negation mirrors every part
                // vertically across the anchor: harmless-looking on single-part animations (the
                // editor preview recenters on the bounds, absorbing the global offset) but visibly
                // wrong on multi-part ones, where it flips the parts' arrangement relative to each
                // other.
                //
                // Half-pixel compensation. SpriteData.Origin is a Point, so a crop with an odd
                // width or height cannot store its true centre (a 23x31 crop centres on 11.5/15.5
                // but Origin holds 11/15). Both the renderer and Animation2dBoundsCalculator draw
                // the sprite centred on Position + (Width/2f - Origin.X, Origin.Y - Height/2f), so
                // that lost half pixel shifts the part unless Position absorbs it. The shift is
                // per-part - it only happens on odd dimensions - so parts of the same frame slide
                // relative to each other: bank0_anim1_down pairs a 23x31 body with a 15x24 legs
                // crop, dropping the body half a pixel onto the legs and eating their top row.
                var originOffset = new Vector2(
                    quad.Width / 2f - quad.Width / 2,
                    quad.Height / 2f - quad.Height / 2);
                var center = new Vector2(
                    (minX + maxX) / 2f - originOffset.X,
                    -(minY + maxY) / 2f + originOffset.Y);
                var flipX = quad.X1 > quad.X2;
                var flipY = quad.Y1 > quad.Y3;

                spriteTrack.SpriteKeyframes.Add(new Animation2dGuidKeyframeData(time, spriteId));
                positionTrack.PositionKeyframes.Add(new Animation2dVector2KeyframeData(time, center));
                visibleTrack.VisibleKeyframes.Add(new Animation2dBoolKeyframeData(time, true));
                flipXTrack.FlipKeyframes.Add(new Animation2dBoolKeyframeData(time, flipX));
                flipYTrack.FlipKeyframes.Add(new Animation2dBoolKeyframeData(time, flipY));
                usesFlipX |= flipX;
                usesFlipY |= flipY;

                // Free quad corners: raw PS1 corners (y flipped) relative to this image's Position, written only when the
                // state (active corners or the rectangle) changes. The initial state is the rectangle.
                var deformed = IsDeformedQuad(quad);
                if (deformed && !isTerminalRepeatFrame)
                {
                    deformedQuadCount++;
                }

                CornerState? cornerState = deformed
                    ? new CornerState(
                        new Vector2(quad.X1 - center.X, -quad.Y1 - center.Y),
                        new Vector2(quad.X2 - center.X, -quad.Y2 - center.Y),
                        new Vector2(quad.X3 - center.X, -quad.Y3 - center.Y),
                        new Vector2(quad.X4 - center.X, -quad.Y4 - center.Y),
                        new Point(quad.X1 > quad.X2 ? -1 : 0, quad.Y1 > quad.Y3 ? -1 : 0))
                    : null;
                if (cornerState != activeCorners)
                {
                    cornersTrack.CornerKeyframes.Add(cornerState is { } state
                        ? new Animation2dCornersKeyframeData(
                            time, true, state.TopLeft, state.TopRight, state.BottomLeft, state.BottomRight, state.SourceOffset)
                        : new Animation2dCornersKeyframeData(
                            time, false, Vector2.Zero, Vector2.Zero, Vector2.Zero, Vector2.Zero, Point.Zero));
                    activeCorners = cornerState;
                }

                partHasDeformedQuad |= deformed;
            }

            animationAsset.Tracks.Add(spriteTrack);
            animationAsset.Tracks.Add(positionTrack);
            animationAsset.Tracks.Add(visibleTrack);
            if (usesFlipX)
            {
                animationAsset.Tracks.Add(flipXTrack);
            }

            if (usesFlipY)
            {
                animationAsset.Tracks.Add(flipYTrack);
            }

            if (partHasDeformedQuad)
            {
                cornersTracks.Add(cornersTrack);
            }
        }

        // The Corners tracks come after every existing track, so no existing track name moves.
        foreach (var cornersTrack in cornersTracks)
        {
            animationAsset.Tracks.Add(cornersTrack);
            cornerKeyframeCount += cornersTrack.CornerKeyframes.Count;
        }

        if (deformedQuadCount > 0)
        {
            report.Increment("Sprites.QuadsDeformed", deformedQuadCount);
            report.Increment("Sprites.CornerTracks", cornersTracks.Count);
            report.Increment("Sprites.CornerKeyframes", cornerKeyframeCount);
        }

        var collisionKeyframeCount = ConvertCollisionKeyframes(animation, frameTimes, cumulativeSeconds, animationAsset, animationName);
        if (collisionKeyframeCount > 0)
        {
            report.Increment("Sprites.CollisionKeyframes", collisionKeyframeCount);
            report.Increment("Sprites.AnimationsWithCollision");
        }

        var relativePath = Path.Combine(bankRelativeDirectory, $"{animationName}.anim2d");
        EditorAssetWriterService.SaveAsset(relativePath, animationAsset);
        EditorAssetCatalogService.Add(new AssetInfo(animationAsset.Id)
        {
            Name = animationAsset.Name,
            FileName = relativePath,
        });
        animationAssetIds.Add(animationAsset.Id);
        report.Increment("Assets.Animation2d");

        return convertedQuadCount;
    }

    /// <summary>
    /// Turns the frames' SiFrame.CollisionData into Animation2dData.CollisionKeyframes, collapsing
    /// consecutive frames that repeat the same volume - the large majority of animations carry one
    /// constant hitbox and end up with a single keyframe at t=0.
    ///
    /// The trailing terminator frame never emits: it carries a control code rather than a duration
    /// and sits exactly on the animation's end, where the loop-wrapping sampler can never reach it.
    /// A volume active on the last displayed frame therefore stays active until the wrap, and the
    /// keyframe at t=0 (or its absence) decides what the next cycle starts with.
    /// </summary>
    private static int ConvertCollisionKeyframes(
        SpriteAnimation animation, float[] frameTimes, float durationSeconds, Animation2dData animationAsset,
        string animationName)
    {
        SpriteFrameCollision? activeCollision = null;
        var emittedCount = 0;

        for (var frameIndex = 0; frameIndex < animation.Frames.Count; frameIndex++)
        {
            var frame = animation.Frames[frameIndex];
            if (frame.IsTerminator)
            {
                continue;
            }

            var time = frameTimes[frameIndex];

            // A keyframe landing on the duration is unreachable (the sampler wraps CurrentTime at
            // the duration), which only happens on a zero-length trailing frame. Skip it rather
            // than write a set no sample can ever select.
            if (durationSeconds > 0f && time >= durationSeconds)
            {
                continue;
            }

            var collision = frame.Collision;

            if (collision == null)
            {
                if (activeCollision == null)
                {
                    continue;
                }

                // Deactivation: an empty fixture set clears the volumes of the previous frames.
                animationAsset.CollisionKeyframes.Add(new Animation2dCollisionKeyframeData { TimeSeconds = time });
                activeCollision = null;
                emittedCount++;
                continue;
            }

            if (activeCollision != null && collision.HasSameVolumeAs(activeCollision))
            {
                continue;
            }

            var keyframe = new Animation2dCollisionKeyframeData { TimeSeconds = time };
            keyframe.Fixtures.Add(CreateColliderFixture(collision, animationName, emittedCount));
            animationAsset.CollisionKeyframes.Add(keyframe);
            activeCollision = collision;
            emittedCount++;
        }

        return emittedCount;
    }

    /// <summary>
    /// Alundra gives the box's MIN CORNER (Offset) plus its extents (Width along X/east, Depth
    /// along Y/ground depth, Height along Z/elevation) in pixels, with the origin at the entity's
    /// feet; the engine poses a fixture by the box's CENTRE, hence the +Size/2 shift. Sizes stay
    /// unscaled: the whole conversion works in Alundra pixels.
    ///
    /// No Y negation here, unlike the parts' Position above. These fixtures live in LOGICAL space -
    /// AnimatedSpriteComponent poses the timeline bodies from the entity root's logical transform,
    /// never from the space it renders in - whereas the parts live in RENDER space and keep the
    /// historical Y negation. The two spaces coexist inside one asset by design; it only reads as
    /// an inconsistency.
    ///
    /// ProfileName and Tag stay empty on purpose: CollisionData carries no attack/defence
    /// semantics (that lives in the event bytecode, out of scope for this converter), so inventing
    /// an AttackVolume/DamageableVolume profile would be fiction. An empty profile makes the engine
    /// fall back to Trigger.
    ///
    /// D-N-6: this Box's id and Name are deterministic
    /// (Ids.For("fixture-box:collision:" + animationName + ":" + keyframeIndex), keyframeIndex being
    /// this animation's own emitted-keyframe ordinal - stable across runs since it only depends on
    /// the deterministic frame data) - its id is serialized, so a stable Name alone would not
    /// survive the double-export oracle.
    /// </summary>
    private static ColliderFixture CreateColliderFixture(SpriteFrameCollision collision, string animationName, int keyframeIndex)
    {
        var fixtureKey = $"fixture-box:collision:{animationName}:{keyframeIndex}";
        return new ColliderFixture
        {
            Shape = new Box(Ids.For(fixtureKey))
            {
                Name = fixtureKey,
                Size = new Vector3(collision.Width, collision.Depth, collision.Height),
            },
            LocalPosition = new Vector3(
                collision.OffsetX + collision.Width / 2f,
                collision.OffsetY + collision.Depth / 2f,
                collision.OffsetZ + collision.Height / 2f),
            LocalRotation = Quaternion.Identity,
            ProfileName = string.Empty,
            Tag = string.Empty,
        };
    }

    private static Animation2dTrackData NewTrack(string partId, Animation2dTrackProperty property)
    {
        return new Animation2dTrackData
        {
            TargetPartId = partId,
            Property = property,
            Interpolation = Animation2dInterpolationMode.Step,
        };
    }

    /// <summary>
    /// The deterministic id of the <c>.sprite</c> a given quad produces (D-N-6). The key is the pair
    /// the deduplication itself uses: a <c>Signature</c> is only unique within one exported
    /// spritesheet, so the sheet has to be part of it.
    ///
    /// It lives here, rather than inline, because a second consumer resolves an already emitted
    /// sprite from nothing but a signature: <see cref="ItemsWriter"/> maps each item to its portrait
    /// without any image being added to the atlas (docs/plan-e13c-icones-hud.md, slice S2).
    /// </summary>
    public static Guid SpriteAssetId(string spritesheetFileName, long signature)
    {
        return Ids.For($"sprite:{spritesheetFileName}:{signature}");
    }

    /// <summary>The folder of the inventory portrait's <c>.sprite</c>: a UI image, owned by no entity bank.</summary>
    public static readonly string InventoryPortraitRelativeDirectory = Path.Combine("UI", "Portraits");

    /// <summary>The file the gameplay DLL reads the inventory portrait's sprite asset id from.</summary>
    public static readonly string InventoryPortraitIndexRelativePath = Path.Combine("Data", "inventory-portrait.json");

    /// <summary>
    /// The inventory's opening portrait is sprite record 0's portrait image, which no animation uses,
    /// so no bank emits it: the extractor exports it as <c>map_alundra.json</c>'s
    /// <see cref="SpriteBankReader.InventoryPortraitPropertyName"/>. This emits its <c>.sprite</c> through
    /// the same path, name and deterministic id as every quad (<see cref="EnsureSpriteData"/>,
    /// <see cref="SpriteAssetId"/>) and writes <see cref="InventoryPortraitIndexRelativePath"/>, the one
    /// id the gameplay DLL reads (docs/plan-portrait-inventaire.md, P2). A missing field is a warning,
    /// not an error: the inventory then opens without its portrait.
    /// </summary>
    private static void ConvertInventoryPortrait(
        SpriteFamilyData data,
        string outputDirectory,
        Dictionary<string, Guid> textureAssetIdsBySpritesheet,
        Dictionary<(string Spritesheet, long Signature), Guid> spriteAssetIdsByKey,
        ConversionReport report)
    {
        var portrait = SpriteBankReader.ReadInventoryPortrait(data.AlundraMap);
        if (portrait == null)
        {
            report.Warnings.Add(
                $"The Alundra map carries no {SpriteBankReader.InventoryPortraitPropertyName}: "
                + $"{InventoryPortraitIndexRelativePath} is not written and the inventory opens without its portrait.");
            return;
        }

        Guid textureAssetId;
        try
        {
            textureAssetId = EnsureSpritesheetTexture(
                data, outputDirectory, SpriteBankReader.AlundraSpritesheetFileName, textureAssetIdsBySpritesheet);
        }
        catch (Exception exception)
        {
            report.Errors.Add($"inventory portrait: failed to import spritesheet texture - {exception.Message}");
            return;
        }

        Directory.CreateDirectory(Path.Combine(outputDirectory, InventoryPortraitRelativeDirectory));
        var spriteAssetId = EnsureSpriteData(
            portrait, SpriteBankReader.AlundraSpritesheetFileName, textureAssetId, InventoryPortraitRelativeDirectory,
            spriteAssetIdsByKey, outputDirectory);

        var indexPath = Path.Combine(outputDirectory, InventoryPortraitIndexRelativePath);
        Directory.CreateDirectory(Path.GetDirectoryName(indexPath)!);
        using (var stream = File.Create(indexPath))
        using (var writer = new Utf8JsonWriter(stream, new JsonWriterOptions { Indented = true }))
        {
            writer.WriteStartObject();
            writer.WriteString("SpriteAssetId", spriteAssetId.ToString());
            writer.WriteEndObject();
        }

        report.Increment("Sprites.InventoryPortrait");
    }

    /// <summary>
    /// The dialogue portraits (E19.f4a, docs/plan-e19-opcodes.md, parent ADR-0005 extended): each bank whose canonical record
    /// carries a <see cref="SpriteBank.DialoguePortrait"/> gets its portrait emitted as a <c>.sprite</c> under
    /// <see cref="InventoryPortraitRelativeDirectory"/> (the same folder as the inventory portrait: a UI image, owned by no entity
    /// bank), through the same name and deterministic id as every quad (<see cref="EnsureSpriteData"/>), and the link
    /// {id, true size} is recorded for the speaker's prefab in Data/sprite-records.json. It runs after every bank, so a portrait cell
    /// that is also a quad of an animation (bank 15, Bonaire) resolves to the sprite already exported in its entity folder: no
    /// second file, and the folder is only created when there is a portrait to write. A bank whose prefab was not emitted is skipped
    /// (its texture failed: an error is already reported).
    /// </summary>
    private static void ConvertDialoguePortraits(
        IReadOnlyList<SpriteBank> banks,
        SpriteFamilyData data,
        string outputDirectory,
        Dictionary<string, Guid> textureAssetIdsBySpritesheet,
        Dictionary<(string Spritesheet, long Signature), Guid> spriteAssetIdsByKey,
        Dictionary<string, Guid> prefabAssetIdsByBankKey,
        Dictionary<Guid, DialoguePortraitJson> dialoguePortraitsByPrefabId,
        ConversionReport report)
    {
        foreach (var bank in banks)
        {
            var portrait = bank.DialoguePortrait;
            if (portrait == null || !prefabAssetIdsByBankKey.TryGetValue(bank.BankKey, out var prefabAssetId))
            {
                continue;
            }

            Guid spriteAssetId;
            if (spriteAssetIdsByKey.TryGetValue((bank.SourceSpritesheetFileName, portrait.Signature), out var existingId))
            {
                spriteAssetId = existingId;
            }
            else
            {
                var textureAssetId = EnsureSpritesheetTexture(
                    data, outputDirectory, bank.SourceSpritesheetFileName, textureAssetIdsBySpritesheet);
                Directory.CreateDirectory(Path.Combine(outputDirectory, InventoryPortraitRelativeDirectory));
                spriteAssetId = EnsureSpriteData(
                    portrait, bank.SourceSpritesheetFileName, textureAssetId, InventoryPortraitRelativeDirectory,
                    spriteAssetIdsByKey, outputDirectory);
            }

            dialoguePortraitsByPrefabId[prefabAssetId] = new DialoguePortraitJson
            {
                SpriteAssetId = spriteAssetId.ToString(),
                Width = portrait.Width,
                Height = portrait.Height,
            };
            report.Increment("Sprites.DialoguePortrait");
        }
    }

    /// <summary>
    /// The PSX semi-transparency mode of a quad (E19.g G2a, ADR-0033, D-E19-52). The primitive of the original binary reads it
    /// on the first byte of the image record, which is <see cref="SpriteQuad.Spritesheet"/>: bit 3 enables the semi-transparency
    /// and bits 4-5 are the ABR, the blend rate (0 average, 1 additive, 2 subtractive, 3 quarter); bits 6-7 are never read.
    /// It is read on that field and never on <see cref="SpriteQuad.Signature"/>, whose low byte equals it on every real quad
    /// but not on the synthetic quads of the tests, so a fixture with an arbitrary signature must stay without a mode.
    /// </summary>
    private static SpritePsxSemiTransparency ReadPsxSemiTransparency(SpriteQuad quad)
    {
        if ((quad.Spritesheet & 0x08) == 0)
        {
            return SpritePsxSemiTransparency.None;
        }

        return ((quad.Spritesheet >> 4) & 3) switch
        {
            0 => SpritePsxSemiTransparency.Mode0,
            1 => SpritePsxSemiTransparency.Mode1,
            2 => SpritePsxSemiTransparency.Mode2,
            _ => SpritePsxSemiTransparency.Mode3,
        };
    }

    private static Guid EnsureSpriteData(
        SpriteQuad quad,
        string spritesheetFileName,
        Guid textureAssetId,
        string bankRelativeDirectory,
        Dictionary<(string Spritesheet, long Signature), Guid> spriteAssetIdsByKey,
        string outputDirectory)
    {
        var key = (spritesheetFileName, quad.Signature);
        if (spriteAssetIdsByKey.TryGetValue(key, out var existingId))
        {
            return existingId;
        }

        var spriteData = new SpriteData(SpriteAssetId(spritesheetFileName, quad.Signature))
        {
            SpriteSheetAssetId = textureAssetId,
            PositionInTexture = new Rectangle(quad.AtlasX, quad.AtlasY, quad.Width, quad.Height),
            Origin = new Point(quad.Width / 2, quad.Height / 2),
            Name = $"sprite_{quad.Signature}",
            PsxSemiTransparency = ReadPsxSemiTransparency(quad),
        };
        spriteData.FileName = Path.Combine(bankRelativeDirectory, $"{spriteData.Name}.sprite");

        EditorAssetWriterService.SaveAsset(spriteData.FileName, spriteData);
        EditorAssetCatalogService.Add(new AssetInfo(spriteData.Id)
        {
            Name = spriteData.Name,
            FileName = spriteData.FileName,
        });

        spriteAssetIdsByKey[key] = spriteData.Id;
        return spriteData.Id;
    }

    // Spritesheets stay under Sprites/Textures because they belong to no single entity: several
    // banks share one map spritesheet. The actual copy/catalog work is TextureAssetWriter's, which
    // Phase 7 reuses for the UI textures.
    private static Guid EnsureSpritesheetTexture(
        SpriteFamilyData data, string outputDirectory, string spritesheetFileName,
        Dictionary<string, Guid> textureAssetIdsBySpritesheet)
    {
        // T6.1b: the PNG bytes the extractor encodes, written to the project as they are (the sheet's file name is its cache key).
        // T8.1 recovery: the sheet is drawn and encoded only on a cache miss, i.e. only for a sheet that becomes a project file.
        return TextureAssetWriter.EnsureTexture(
            spritesheetFileName, spritesheetFileName, () => data.GetSpriteSheet(spritesheetFileName),
            Path.Combine("Sprites", "Textures"), outputDirectory, textureAssetIdsBySpritesheet);
    }

    private static void PreserveHeroEffects(SpriteFamilyData data, string outputDirectory, ConversionReport report)
    {
        var records = data.AlundraMap.SpriteInfo?.SpriteEffectRecords;
        if (records is null)
        {
            report.Warnings.Add("Hero SpriteEffectRecords not found in the Alundra map.");
            return;
        }

        var heroDirectory = Path.Combine(outputDirectory, "Sprites", "hero");
        Directory.CreateDirectory(heroDirectory);
        File.WriteAllText(Path.Combine(heroDirectory, "hero_effects.json"), SerializeHeroEffects(records));

        report.Increment("Sprites.HeroEffectsPreserved", records.Length);
    }

    /// <summary>
    /// T6.1b, the text of <c>Sprites/hero/hero_effects.json</c>: the raw text of the <c>SpriteInfo.SpriteEffectRecords</c> array of
    /// <c>map_alundra.json</c>, which the old chain copied out of that file. The records are serialized with the extractor's options
    /// (<see cref="ExtractionJson.Options"/>: indented, fields included, byte arrays as numbers), and every line after the first gets
    /// the indentation the array had inside the file (two levels: root object, SpriteInfo, array), as mapping.md section 3 measured.
    /// The line ends are the serializer's (CR LF on Windows, as the file the old chain copied from). T8.1 exception: this is the
    /// direct serialization of an analyser object into the final form of a project file, not an intermediate.
    /// </summary>
    public static string SerializeHeroEffects(AlundraEngine.DatasBin.SpriteEffectRecord[] records)
    {
        var json = JsonSerializer.Serialize(records, ExtractionJson.Options);
        return json.Replace("\n", "\n    ", StringComparison.Ordinal);
    }

    // No naming policy: the field names and order match the DLL-side data contract exactly.
    private static readonly JsonSerializerOptions SpriteRecordsSerializerOptions = new()
    {
        WriteIndented = true,
    };

    /// <summary>
    /// Writes Data/sprite-records.json (see the class summary): one entry per prefab this run
    /// emitted, keyed by the prefab's own asset id. SpriteRecords.Exported must equal
    /// Entities.Prefabs - every prefab has a header, even the sprite-only ones - so a mismatch
    /// would mean a bank's prefab id never made it into <paramref name="headerFieldsByPrefabId"/>.
    /// </summary>
    private static void WriteSpriteRecords(
        string outputDirectory,
        Dictionary<Guid, SpriteRecordHeader> headerFieldsByPrefabId,
        Dictionary<Guid, List<AnimDirIdsv>> idsvAnimDirsByPrefabId,
        Dictionary<Guid, IReadOnlyList<AnimSetHeader>> animSetHeadersByPrefabId,
        Dictionary<Guid, DialoguePortraitJson> dialoguePortraitsByPrefabId,
        IReadOnlyDictionary<string, Guid> prefabAssetIdsByBankKey,
        ConversionReport report)
    {
        var bankKeysByPrefabId = prefabAssetIdsByBankKey.ToDictionary(pair => pair.Value, pair => pair.Key);
        var recordsByPrefabId = new Dictionary<string, SpriteRecordJson>(StringComparer.Ordinal);
        var idsvAnimDirCount = 0;
        var animSetCount = 0;
        foreach (var (prefabAssetId, header) in headerFieldsByPrefabId)
        {
            var idsvAnimDirs = idsvAnimDirsByPrefabId.GetValueOrDefault(prefabAssetId, new List<AnimDirIdsv>());
            idsvAnimDirCount += idsvAnimDirs.Count;

            var animSetHeaders = animSetHeadersByPrefabId.GetValueOrDefault(
                prefabAssetId, Array.Empty<AnimSetHeader>());
            animSetCount += animSetHeaders.Count;

            recordsByPrefabId[prefabAssetId.ToString()] = new SpriteRecordJson
            {
                BankKey = ResolveBankKey(prefabAssetId, bankKeysByPrefabId, report),
                MoreFlags = header.MoreFlags,
                CanPickup = header.CanPickup,
                FlagsPortraitShadowType = header.FlagsPortraitShadowType,
                ProgramLoad = header.ProgramLoad,
                ProgramTick = header.ProgramTick,
                ProgramTouch = header.ProgramTouch,
                ProgramDeactivate = header.ProgramDeactivate,
                ProgramInteract = header.ProgramInteract,
                OffsetX = header.OffsetX,
                OffsetY = header.OffsetY,
                OffsetZ = header.OffsetZ,
                SizeX = header.SizeX,
                SizeY = header.SizeY,
                SizeZ = header.SizeZ,
                BreakEffect = header.BreakEffect,
                Contents = header.Contents,
                IdsvAnimDirs = idsvAnimDirs
                    .Select(entry => new AnimDirIdsvJson
                    {
                        Anim = entry.Anim,
                        Direction = entry.Direction,
                        Frames = entry.Frames,
                        End = entry.End.ToString(),
                        ChainTo = entry.ChainTo,
                    })
                    .ToList(),
                AnimSets = animSetHeaders
                    .Select((animSetHeader, animSetIndex) => new AnimSetJson
                    {
                        Anim = animSetIndex,
                        Speed = animSetHeader.Speed,
                        Acceleration = animSetHeader.Acceleration,
                        IsZForceApplied = animSetHeader.IsZForceApplied,
                        Sfx = animSetHeader.Sfx,
                        Flags = animSetHeader.Flags,
                        Unknown = animSetHeader.Unknown,
                    })
                    .ToList(),
                DialoguePortrait = dialoguePortraitsByPrefabId.GetValueOrDefault(prefabAssetId),
            };
        }

        var dataDirectory = Path.Combine(outputDirectory, "Data");
        Directory.CreateDirectory(dataDirectory);
        PrefabOverrides.WriteGenerated(
            outputDirectory,
            Path.Combine(dataDirectory, "sprite-records.json"),
            JsonSerializer.Serialize(recordsByPrefabId, SpriteRecordsSerializerOptions));

        report.Increment("SpriteRecords.Exported", recordsByPrefabId.Count);
        report.Increment("SpriteRecords.IdsvAnimDirs", idsvAnimDirCount);
        report.Increment("SpriteRecords.AnimSetsExported", animSetCount);
        CheckSpriteRecordsInvariant(report);
    }

    /// <summary>
    /// The <see cref="SpriteBank.BankKey"/> of a prefab, or a hard error of the report (and an empty key) when the prefab has none:
    /// an entry without its key would leave the DLL unable to tell which sprite table it comes from (E20.e0x, ADR-0062).
    /// </summary>
    internal static string ResolveBankKey(
        Guid prefabAssetId, IReadOnlyDictionary<Guid, string> bankKeysByPrefabId, ConversionReport report)
    {
        if (bankKeysByPrefabId.TryGetValue(prefabAssetId, out var bankKey))
        {
            return bankKey;
        }

        report.Errors.Add($"SpriteRecords: prefab {prefabAssetId} has no BankKey; its Data/sprite-records.json entry cannot be keyed.");
        return string.Empty;
    }

    /// <summary>
    /// Writes Data/map-sprite-indices.json (E20.e0x, ADR-0062, D-E20-33): one key per native map (the number alone, as a string, in
    /// numeric order), whose value is the ascending list of sprite-table indices (0..255) the map's SpriteRecords fill. Plain
    /// <see cref="JsonSerializer"/> text with <see cref="SpriteRecordsSerializerOptions"/>, like sprite-records.json; not catalogued.
    /// </summary>
    internal static void WriteMapSpriteIndices(
        string outputDirectory, IReadOnlyDictionary<int, IReadOnlyList<int>> validSpriteIndicesByMap)
    {
        var indicesByMapKey = new Dictionary<string, IReadOnlyList<int>>(StringComparer.Ordinal);
        foreach (var mapIndex in validSpriteIndicesByMap.Keys.OrderBy(index => index))
        {
            indicesByMapKey[mapIndex.ToString(System.Globalization.CultureInfo.InvariantCulture)] =
                validSpriteIndicesByMap[mapIndex].OrderBy(index => index).ToList();
        }

        var dataDirectory = Path.Combine(outputDirectory, "Data");
        Directory.CreateDirectory(dataDirectory);
        File.WriteAllText(
            Path.Combine(dataDirectory, "map-sprite-indices.json"),
            JsonSerializer.Serialize(indicesByMapKey, SpriteRecordsSerializerOptions));
    }

    private static void CheckSpriteRecordsInvariant(ConversionReport report)
    {
        var exported = report.Counters.GetValueOrDefault("SpriteRecords.Exported");
        var prefabs = report.Counters.GetValueOrDefault("Entities.Prefabs");
        if (exported != prefabs)
        {
            report.Errors.Add(
                $"SpriteRecords: invariant 'SpriteRecords.Exported' is {exported}, expected {prefabs} "
                + "(Entities.Prefabs).");
        }
    }

    /// <summary>
    /// The JSON shape for one Data/sprite-records.json entry - field names and order match the
    /// DLL-side data contract exactly (see the class summary).
    /// </summary>
    private sealed class SpriteRecordJson
    {
        /// <summary>
        /// The sprite table this prefab comes from (E20.e0x, ADR-0062), always written, FIRST: "alundra_N" for the global table,
        /// "N" for a map's - exactly <see cref="SpriteBank.BankKey"/>.
        /// </summary>
        public string BankKey { get; set; } = string.Empty;

        public int MoreFlags { get; set; }
        public int CanPickup { get; set; }
        public int FlagsPortraitShadowType { get; set; }
        public int ProgramLoad { get; set; }
        public int ProgramTick { get; set; }
        public int ProgramTouch { get; set; }
        public int ProgramDeactivate { get; set; }
        public int ProgramInteract { get; set; }
        public int OffsetX { get; set; }
        public int OffsetY { get; set; }
        public int OffsetZ { get; set; }
        public int SizeX { get; set; }
        public int SizeY { get; set; }
        public int SizeZ { get; set; }
        public int BreakEffect { get; set; }
        public int Contents { get; set; }
        public List<AnimDirIdsvJson> IdsvAnimDirs { get; set; } = new();
        public List<AnimSetJson> AnimSets { get; set; } = new();

        /// <summary>
        /// The speaker's dialogue portrait (E19.f4a): omitted when null, so the 370 entries of the banks without one keep
        /// the bytes they always had.
        /// </summary>
        [System.Text.Json.Serialization.JsonIgnore(
            Condition = System.Text.Json.Serialization.JsonIgnoreCondition.WhenWritingNull)]
        public DialoguePortraitJson? DialoguePortrait { get; set; }
    }

    /// <summary>The JSON shape of "DialoguePortrait": the .sprite asset and its true size (48 x 56, or 48 x 72), mirrored by the DLL's DialoguePortraitRef.</summary>
    private sealed class DialoguePortraitJson
    {
        public string SpriteAssetId { get; set; } = string.Empty;
        public int Width { get; set; }
        public int Height { get; set; }
    }

    /// <summary>
    /// The JSON shape for one entry of "IdsvAnimDirs" (see the class summary's sprite-records.json
    /// bullet) - field names/order match the DLL-side data contract exactly, same as
    /// <see cref="SpriteRecordJson"/>.
    /// </summary>
    private sealed class AnimDirIdsvJson
    {
        public int Anim { get; set; }
        public int Direction { get; set; }
        public List<int> Frames { get; set; } = new();

        /// <summary>
        /// "Loop" | "Hold" | "Chain" - see AnimationEndClassifier and the class doc's End/ChainTo
        /// bullet.
        /// </summary>
        public string End { get; set; } = nameof(AnimationEndKind.Loop);

        /// <summary>
        /// Present only when End is "Chain": the target AnimSet index (SiFrame.TransformIndexLow,
        /// an unmasked byte - see AnimationEndClassifier).
        /// </summary>
        [System.Text.Json.Serialization.JsonIgnore(
            Condition = System.Text.Json.Serialization.JsonIgnoreCondition.WhenWritingNull)]
        public int? ChainTo { get; set; }
    }

    /// <summary>
    /// The JSON shape for one entry of "AnimSets" (see <see cref="AnimSetHeader"/> and the
    /// SpriteBankReader class doc) - one per AnimSet index the record declares, in index order.
    /// Speed is what the gameplay DLL needs to derive the hero's walk speed from the original data
    /// rather than inventing one (docs/plan-conversion-totale.md E2).
    /// </summary>
    private sealed class AnimSetJson
    {
        public int Anim { get; set; }
        public int Speed { get; set; }
        public int Acceleration { get; set; }
        public int IsZForceApplied { get; set; }
        public int Sfx { get; set; }
        public int Flags { get; set; }
        public int Unknown { get; set; }
    }
}
