#nullable enable
using System;
using System.Collections.Generic;
using System.Globalization;
using System.IO;
using System.Linq;
using Xunit;
using Alundra.Entities;
using Alundra.Hero;
using Alundra.Physics;
using Alundra.Session;
using Alundra.Transitions;
using Alundra.Tests.Audio;
using Alundra.Tests.Hero;
using Alundra.Tests.Support;

namespace Alundra.Tests.Physics;

/// <summary>
/// E20.i2b T1 (docs/plan-e20-heros.md section 1.14.3, D-I2B-3 to D-I2B-5): the function of the forces in the world. (w1a) the real export of the map 159, loaded without a tick, gives the hero (the adoption) and the entities (the birth)
/// the three words of the header; (w1b) the ticks on <see cref="CarryRig"/> and the synthetic field of the key of T0 (c) (<c>docs/plan-e20-annexe/e20-i2b/t0/oracle/out/</c>: the real code of the binary on the same flat field, the header
/// of the map 159 or the reference words), with the three words copied from the proxies of (w1a), compared EXACTLY at every tick; (w2) a push of 131 072 moves the hero by 2 pixels at its tick, then nothing; (w3) a passenger follows the adjusted
/// force of a pushed carrier; (w2b) an entity in the hands of another keeps its push; (w4) the reference words give <c>adj = F</c> all the way.
/// </summary>
[Collection(MusicPlayerSingletonCollection.Name)]
public sealed class SlideForceWorldTests : IDisposable
{
    private const string KeyFolder = "e20-i2b/t0/oracle/out/";
    private const uint Right = PadState.Right;
    private const uint Square = PadState.Square;
    private const int Px = CarryRig.Px;

    private readonly string _previousProjectPath = CasaEngine.Engine.Environment.EngineEnvironment.ProjectPath;

    public SlideForceWorldTests()
    {
        GameState.Instance.ResetForTests();
        WarpDirector.Instance.ResetForTests();
    }

    public void Dispose()
    {
        CasaEngine.Engine.Environment.EngineEnvironment.ProjectPath = _previousProjectPath;
        GameState.Instance.ResetForTests();
        WarpDirector.Instance.ResetForTests();
    }

    public static TheoryData<int> TicksPerFrame => new() { 1, 2, 3 };

    /// <summary>The three words of the header of a map, as the proxies of an entity hold them.</summary>
    private readonly record struct MapWords(sbyte Slide, int Gravity, int Viscosity);

    /// <summary>The words of the reference runs of the key (<c>slide_effect_id</c> 0, the gravity 128, the viscosity 4096: the words <see cref="JumpHeroRig"/> and the montage of the throw give).</summary>
    private static readonly MapWords ReferenceWords = new(0, 128, 4096);

    // -----------------------------------------------------------------------------------------
    // (w1a) the two sites of the map words, fed by the real export of the map 159 (no tick).
    // -----------------------------------------------------------------------------------------

    private static ArcRun LoadTheMap159()
        => new(new ArcSpec("i2b-m159", "Fairy cave", "Fairy cave (underwater)-159", Array.Empty<int>(), 8, 6, 0, 20000, RealController: true, Prefabs: true));

    private static MapWords WordsOf(EntityScriptProxy proxy) => new(proxy.SlideEffectId, proxy.MapGravityRaw, proxy.MapZViscosityRaw);

    [Fact]
    public void W1a_TheHeroAdoptedOnTheRealMap159_HoldsTheSlideEffectId1()
    {
        using var arc = LoadTheMap159();

        Assert.Equal(0, arc.Frame);
        Assert.Equal((sbyte)1, arc.Hero.SlideEffectId);
    }

    [Fact]
    public void W1a_TheEntitiesBornOnTheRealMap159_HoldTheSlideEffectId1_TheCrateOfTheRecord3Included()
    {
        using var arc = LoadTheMap159();

        Assert.Equal(0, arc.Frame);
        var born = arc.Entities.Where(entity => !ReferenceEquals(entity, arc.Hero)).ToList();
        Assert.Equal(10, born.Count);
        var named = born.Single(entity => entity.EntityRefId == 3);
        Assert.Equal(35u, named.SpriteTableIndex);
        Assert.Equal((sbyte)1, named.SlideEffectId);
        Assert.All(born, entity => Assert.Equal((sbyte)1, entity.SlideEffectId));
    }

    [Fact]
    public void W1a_TheGravity3AndTheViscosity256_AreStoredAtTheTwoSites_AsTheyAlwaysWere()
    {
        using var arc = LoadTheMap159();

        var born = arc.Entities.Where(entity => !ReferenceEquals(entity, arc.Hero)).ToList();
        Assert.Equal(10, born.Count);
        Assert.Equal((3, 256), (arc.Hero.MapGravityRaw, arc.Hero.MapZViscosityRaw));
        Assert.All(born, entity => Assert.Equal((3, 256), (entity.MapGravityRaw, entity.MapZViscosityRaw)));
    }

    /// <summary>The words the production sites store for the hero and for the crate of the record 3 of the real map 159 (what (w1b) copies onto its own proxies).</summary>
    private static (MapWords Hero, MapWords Crate) WordsOfTheMap159()
    {
        using var arc = LoadTheMap159();
        var crate = arc.Entities.Single(entity => !ReferenceEquals(entity, arc.Hero) && entity.EntityRefId == 3);
        return (WordsOf(arc.Hero), WordsOf(crate));
    }

    // -----------------------------------------------------------------------------------------
    // The key of T0 (c) and its field.
    // -----------------------------------------------------------------------------------------

    private readonly record struct KeyRow(int AdjustedX, int AdjustedY, int DeltaX, int DeltaY);

    private static Dictionary<int, KeyRow> ReadKey(string file)
    {
        var rows = new Dictionary<int, KeyRow>();
        foreach (var line in File.ReadAllLines(AnnexFiles.WaterDropAnnex(KeyFolder + file)))
        {
            if (line.Length == 0 || line[0] == '#')
            {
                continue;
            }

            var part = line.Split(' ', StringSplitOptions.RemoveEmptyEntries).Select(text => int.Parse(text, CultureInfo.InvariantCulture)).ToArray();
            rows[part[0]] = new KeyRow(part[1], part[2], part[3], part[4]);
        }

        return rows;
    }

    /// <summary>The synthetic field of the key (52 x 60 cells read back from the RAM of the machine of the oracle, <c>field_key.txt</c>), case by case.</summary>
    private static CellsCollisionField FieldOfTheKey()
    {
        var walkability = new int[52, 60];
        var ground = new int[52, 60];
        var slope = new int[52, 60];
        var height = new int[52, 60];
        var rows = 0;
        foreach (var line in File.ReadAllLines(AnnexFiles.WaterDropAnnex(KeyFolder + "field_key.txt")))
        {
            if (!line.StartsWith("row ", StringComparison.Ordinal))
            {
                continue;
            }

            var parts = line.Split(' ', StringSplitOptions.RemoveEmptyEntries);
            var row = int.Parse(parts[1], CultureInfo.InvariantCulture);
            for (var column = 0; column < 52; column++)
            {
                var cell = Convert.ToUInt32(parts[2 + column], 16);
                walkability[column, row] = (int)(cell >> 24) & 0xFF;
                ground[column, row] = (int)(cell >> 16) & 0xFF;
                slope[column, row] = (int)(cell >> 8) & 0xFF;
                height[column, row] = (int)cell & 0xFF;
            }

            rows++;
        }

        Assert.Equal(60, rows);
        return FlatCells.Create(52, 60, (x, y) => (walkability[x, y], height[x, y]), (x, y) => ground[x, y], (x, y) => slope[x, y]);
    }

    private static void Give(EntityScriptProxy proxy, MapWords words)
    {
        proxy.SlideEffectId = words.Slide;
        proxy.MapGravityRaw = words.Gravity;
        proxy.MapZViscosityRaw = words.Viscosity;
    }

    /// <summary>(c1): the hero at (100, 100) walks east, Right held ticks 1 to 30 then released, 40 ticks; the adjusted force and the displacement since the start at every tick against the key, exactly.</summary>
    private static void CheckTheWalk(int ticksPerFrame, MapWords words, string keyFile, bool expectHalved)
    {
        var key = ReadKey(keyFile);
        var rig = CarryRig.Build(ticksPerFrame, tick => tick <= 30 ? Right : 0u, field: FieldOfTheKey(), heroX: 100f, heroY: 100f);
        var hero = rig.Hero;
        Give(hero, words);
        var startX = hero.PosX;
        var startY = hero.PosY;
        var failures = new List<string>();
        var checkedTicks = 0;

        rig.Run(40, tick =>
        {
            checkedTicks++;
            var expected = key[tick];
            var got = new KeyRow(hero.AdjustedForceX, hero.AdjustedForceY, hero.PosX - startX, hero.PosY - startY);
            if (got != expected)
            {
                failures.Add($"tick {tick}: got {got}, key {expected}");
            }
        });

        Assert.Equal(40, checkedTicks);
        Assert.True(failures.Count == 0, string.Join("\n", failures.Take(6)));
        Assert.Equal(expectHalved ? 79872 : 159744, key[3].AdjustedX); // the key itself: the steady walk is 159 744 raw, halved on the map 159.
    }

    /// <summary>(c2): the crate of the oracle of g in the hands of the hero at (109, 100), thrown by the Square at the tick T without a direction; from T (the oracle tick 61) to the last tick of the key, the adjusted force and the displacement since the origin.</summary>
    private static void CheckTheThrow(int ticksPerFrame, MapWords crateWords, MapWords heroWords, string keyFile)
    {
        var key = ReadKey(keyFile);
        var field = FieldOfTheKey();
        var throwAt = int.MaxValue;
        var rig = CarryRig.Build(ticksPerFrame, tick => tick >= throwAt ? Square : 0u, field: field, kineticHero: true);
        var crate = rig.AddCrate(109, 100, 32, sizeX: 21, sizeY: 15, sizeZ: 16, offsetX: -10, offsetY: -7, prefabBody: true);
        Give(crate, crateWords);
        Give(rig.Hero, heroWords);
        crate.AnimSetsByAnim = new Dictionary<int, AnimSetEntry>
        {
            [0] = new AnimSetEntry { Anim = 0, Speed = 0 },
            [1] = new AnimSetEntry { Anim = 1, Speed = 256, IsZForceApplied = 1024 },
            [3] = new AnimSetEntry { Anim = 3, Speed = 128, IsZForceApplied = 1024 },
            [4] = new AnimSetEntry { Anim = 4, Speed = 384, IsZForceApplied = 1024 },
        };
        CarryScenes.StandWithTheObject(rig);
        rig.RunLiftableProgram = true;
        throwAt = rig.Tick + 2;

        rig.Run(1); // the last tick in the hands: the origin of the displacement (the oracle tick 60).
        Assert.Equal((109 * Px, 100 * Px), (crate.PosX, crate.PosY));
        var originX = crate.PosX;
        var originY = crate.PosY;
        var last = key.Keys.Max();
        var failures = new List<string>();
        var checkedTicks = 0;

        rig.Run(last - 60, tick =>
        {
            var oracleTick = 61 + (tick - throwAt);
            checkedTicks++;
            var expected = key[oracleTick];
            var got = new KeyRow(crate.AdjustedForceX, crate.AdjustedForceY, crate.PosX - originX, crate.PosY - originY);
            if (got != expected)
            {
                failures.Add($"oracle tick {oracleTick}: got {got}, key {expected}");
            }
        });

        Assert.Equal(last - 60, checkedTicks);
        Assert.True(failures.Count == 0, string.Join("\n", failures.Take(6)));
    }

    // -----------------------------------------------------------------------------------------
    // (w1b) the ticks with the three words stored by (w1a): the key of the map 159, exactly.
    // -----------------------------------------------------------------------------------------

    [Theory]
    [MemberData(nameof(TicksPerFrame))]
    public void W1b_TheHeroWalkingEastOnTheMap159Words_HasHalfTheAdjustedForceAndHalfTheDriftOfTheKey(int ticksPerFrame)
    {
        var (hero, _) = WordsOfTheMap159();

        CheckTheWalk(ticksPerFrame, hero, "key_c1_159.txt", expectHalved: true);
    }

    [Theory]
    [MemberData(nameof(TicksPerFrame))]
    public void W1b_TheCrateThrownOnTheMap159Words_FliesAtHalfThePaceOfTheKeyForSixtyFourTicks(int ticksPerFrame)
    {
        var (hero, crate) = WordsOfTheMap159();

        CheckTheThrow(ticksPerFrame, crate, hero, "key_c2_159.txt");
    }

    // -----------------------------------------------------------------------------------------
    // (w4) the reference words: adj = F, the chain unchanged (green before and after).
    // -----------------------------------------------------------------------------------------

    [Theory]
    [MemberData(nameof(TicksPerFrame))]
    public void W4_WithTheReferenceWords_TheHeroWalks_AtTheAdjustedForceEqualToTheForce_AsTheKeyOfTheReference(int ticksPerFrame)
    {
        CheckTheWalk(ticksPerFrame, ReferenceWords, "key_c1_ref.txt", expectHalved: false);
    }

    [Theory]
    [MemberData(nameof(TicksPerFrame))]
    public void W4_WithTheReferenceWords_TheCrateFliesAtTheForceOfItsAnimation_AsTheKeyOfTheReference(int ticksPerFrame)
    {
        CheckTheThrow(ticksPerFrame, ReferenceWords, ReferenceWords, "key_c2_ref.txt");
    }

    // -----------------------------------------------------------------------------------------
    // (w2) the push: 131 072 moves the hero by 2 pixels at its tick, then nothing.
    // -----------------------------------------------------------------------------------------

    [Fact]
    public void W2_APushOf131072_MovesTheHeroBy2PixelsAtTheTick_ThenNothingAtTheNext()
    {
        var rig = JumpHeroRig.Build(x: 100f, y: 100f, freePad: true);
        var hero = rig.Hero;
        for (var settle = 0; settle < 4; settle++)
        {
            rig.Step();
        }

        var before = (hero.PosX, hero.PosY);
        hero.PreviousAdjustedForceX = 131072;
        hero.PreviousAdjustedForceY = 65536;
        rig.Step();

        Assert.Equal((before.PosX + 131072, before.PosY + 65536), (hero.PosX, hero.PosY));
        Assert.Equal((131072, 65536), (hero.AdjustedForceX, hero.AdjustedForceY));
        Assert.Equal((0, 0), (hero.PreviousAdjustedForceX, hero.PreviousAdjustedForceY));

        var after = (hero.PosX, hero.PosY);
        rig.Step();

        Assert.Equal(after, (hero.PosX, hero.PosY));
        Assert.Equal((0, 0), (hero.AdjustedForceX, hero.AdjustedForceY));
    }

    // -----------------------------------------------------------------------------------------
    // (w3) a passenger follows the adjusted force of a pushed carrier.
    // -----------------------------------------------------------------------------------------

    [Fact]
    public void W3_ThePassengerOfAPushedCarrier_FollowsItsAdjustedForce_AndTheCarrierConsumesThePush()
    {
        // The montage of UH-14: the hero (first of the physics list, so it passes BEFORE its carrier and reads the force the carrier is going to have: the branch of PeekAdjustedForce that calculates) rests on a platform.
        var rig = JumpHeroRig.Build(x: 156.25f, freePad: true);
        var platform = ContactWorld.AddEntity(rig.World, rig.Host, "Platform", 100, 92, 0, 44, 0, 0, 24, 16, 16);
        platform.LogicContextEntity = platform.OwnerEntity!;
        var hero = rig.Hero;
        hero.PosZ = 1048576;
        hero.PushLogicalPositionToRoot();
        for (var settle = 0; settle < 4; settle++)
        {
            rig.Step();
        }

        Assert.Same(platform.LogicContextEntity, hero.RidingEntity);
        var heroBefore = hero.PosX;
        var platformBefore = platform.PosX;

        platform.PreviousAdjustedForceX = 131072;
        rig.Step();

        Assert.Equal(platformBefore + 131072, platform.PosX);
        Assert.Equal(131072, platform.AdjustedForceX);
        Assert.Equal(0, platform.PreviousAdjustedForceX);
        Assert.Equal(heroBefore + 131072, hero.PosX);
        Assert.Same(platform.LogicContextEntity, hero.RidingEntity);

        rig.Step();

        Assert.Equal(platformBefore + 131072, platform.PosX);
        Assert.Equal(heroBefore + 131072, hero.PosX);
    }

    // -----------------------------------------------------------------------------------------
    // (w2b) an entity in the hands of another keeps its push (green before and after).
    // -----------------------------------------------------------------------------------------

    [Theory]
    [MemberData(nameof(TicksPerFrame))]
    public void W2b_AnEntityInTheHandsOfTheHero_FollowsHim_AndKeepsItsPush(int ticksPerFrame)
    {
        var rig = CarryScenes.Carrying(ticksPerFrame, _ => 0u);
        CarryScenes.StandWithTheObject(rig);
        var crate = rig.Crate!;
        Assert.NotNull(crate.PlatformEntity);

        crate.PreviousAdjustedForceX = 131072;
        crate.PreviousAdjustedForceY = 65536;
        rig.Run(3);

        Assert.Equal((131072, 65536), (crate.PreviousAdjustedForceX, crate.PreviousAdjustedForceY));
        Assert.Equal((0, 0, 32), CarryScenes.Offset(rig.Hero, crate));
    }
}
