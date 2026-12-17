#nullable enable
using System.Collections.Generic;
using System.Linq;
using Alundra.Ai.Items;
using Alundra.Cameras;
using Alundra.Combat;
using Alundra.Entities;
using Alundra.Events;
using Alundra.Hero;
using Alundra.Session;
using Alundra.Tests.Audio;
using Alundra.Tests.Support;
using CasaEngine.Framework.Assets;
using CasaEngine.Framework.Assets.TileMap;
using Xunit;
using Xunit.Abstractions;

namespace Alundra.Tests.Arcs;

[Collection(MusicPlayerSingletonCollection.Name)]
public sealed class Overworld20BombProbeTests(ITestOutputHelper output)
{
    private const int X = 1080, Y = 680, Z = 256, Limit = 400;
    private const int C = ScriptHelper.ProgramCTick, Rock = 1, Grass = 2, RockProgram = 129;
    private const int RockPc = 608, FlagsPc = 610, PredicatePc = 614, BirthPc = 633;
    private const int BombItem = 0x23;

    [Fact]
    public void OneEastwardPadThrowProbesMap20sBombPredicate()
    {
        var export = DialogueTestAssets.FindExportRoot();
        var (document, _) = DialogueTestAssets.LoadExportedMap(export, 20);
        Assert.Equal(RockPc, document.EventCodesCTable[RockProgram & 0x7f]);
        Assert.Equal(new[] { 0x62, 0x80, 0, 1 }, document.Codes[FlagsPc..PredicatePc]);
        Assert.Equal(new[] { 0x95, 46, 42, 13, 3, 3, 2, 8, 8, 3 }, document.Codes[PredicatePc..(PredicatePc + 10)]);
        Assert.Equal(new[] { 0x8b, 0x80, Grass }, document.Codes[BirthPc..(BirthPc + 3)]);

        CameraSway.Instance.ResetForTests();
        using var arc = new ArcRun(new ArcSpec("Overworld20-BombProbe", "Overworld", "Overworld 4,3-20", [],
            0, 0, 0, Limit, RealController: true, Prefabs: true,
            Arrival: new ArcArrival(X << 16, Y << 16, Z << 16, GameState.ResetAnimationId, 0)),
            beforeInitialize: world =>
                world.Game!.AssetContentManager.RegisterAssetLoader(typeof(TileSetData), new AssetLoader<TileSetData>()),
            exportRoot: export);
        var rock = Assert.IsType<EntityScriptProxy>(arc.EntityByRecord(Rock));
        Assert.Equal(RockProgram, rock.ProgramIndexes[C]);
        Assert.Null(arc.EntityByRecord(Grass));
        var checks = new List<(int Frame, int Result)>();
        EntityScriptProxy? grass = null;
        int birthFrame = -1;
        arc.OnInstruction = step =>
        {
            if (step is { Slot: C, ProgramStart: RockPc, Pc: PredicatePc, Opcode: 0x95 })
            {
                var result = rock.EventProgramState.Result;
                checks.Add((step.Frame, result));
                if (result != 0)
                {
                    var attacker = Assert.Single(arc.Entities, e => e.SpriteType == 2);
                    Assert.Equal(EntityStatus.Deactivated, attacker.Status);
                    Assert.Equal(-1, BombAi.Fuse(attacker));
                    Assert.True(HitOpcodes.AnyAttackerInRectangle([attacker], null, 0x808, 3,
                        1104 << 16, 672 << 16, 208 << 16, 72 << 16, 48 << 16));
                    output.WriteLine($"Detection at frame {step.Frame}: bomb {Position(attacker)}, {Box(attacker)}.");
                }
            }
            else if (step is { Slot: C, ProgramStart: RockPc, Pc: BirthPc, Opcode: 0x8b })
            {
                birthFrame = step.Frame;
                grass = Assert.IsType<EntityScriptProxy>(arc.EntityByRecord(Grass));
                output.WriteLine($"Birth at frame {birthFrame}: record {Grass}, sprite {grass.SpriteType}, {Position(grass)}, "
                    + $"status {grass.Status}, parent is rock: {ReferenceEquals(grass.ParentEntity, rock.LogicContextEntity)}.");
            }
        };

        var hero = arc.Hero;
        for (int tick = 0; tick < 3; tick++)
        {
            arc.OneFrame();
            Assert.True(Position(hero) == (X, Y, Z) && hero.IsOnGround == 1 && hero.TerrainHeight == Z << 16,
                $"Pose at frame {arc.Frame}: hero {Position(hero)}, terrain {Pixels(hero.TerrainHeight)}, ground {hero.IsOnGround}.");
        }

        output.WriteLine($"Pose held for {arc.Frame} neutral ticks: {Position(hero)}, ground {hero.IsOnGround}.");
        arc.Give(BombItem);
        arc.SetItem(BombItem);
        BombRelayPad.Walk(arc, PadState.Right, 3);
        output.WriteLine($"After Right: frame {arc.Frame}, hero {Position(hero)}, direction {hero.TargetDirection}, control {ArcRun.State.PlayerControlFlags}.");
        Assert.True(hero.PosX > X << 16);
        Assert.Equal(24u, hero.TargetDirection);
        arc.Press(PadState.Circle);
        var bomb = Assert.Single(arc.Entities, e => e.SpriteType == 2);
        Assert.Same(bomb, hero.CarriedEntity?.GameplayProxy);
        arc.RunUntil(() => hero.TargetAnimationId == 12, "the hero readies the only bomb");
        Assert.True(arc.Frame < Limit, arc.StuckMessage("Square fits inside the probe"));
        arc.HoldDirections(PadState.Right);
        arc.Press(PadState.Square);
        arc.ReleaseDirections();
        arc.RunUntil(() => hero.CarriedEntity == null, "the pad releases the only bomb");
        Assert.Same(hero, bomb.ThrownBy);
        var release = Position(bomb);
        output.WriteLine($"Released at frame {arc.Frame}: bomb {release}, hero {Position(hero)}.");
        Assert.Equal(44, arc.Frame);

        int explosionFrame = -1;
        while (arc.Frame < Limit && birthFrame < 0)
        {
            arc.OneFrame();
            if (explosionFrame < 0 && bomb.Status == EntityStatus.Deactivated && BombAi.Fuse(bomb) == -1)
            {
                explosionFrame = arc.Frame;
                Assert.True(bomb.PosX > hero.PosX);
                output.WriteLine($"Fuse expired at frame {explosionFrame}: bomb {Position(bomb)}, {Box(bomb)}.");
            }
        }

        Assert.NotEmpty(checks);
        var trueChecks = checks.Where(check => check.Result != 0).ToArray();
        output.WriteLine($"C:129: first predicate at frame {checks[0].Frame}, "
            + $"{checks.Count} evaluations, true frames [{string.Join(", ", trueChecks)}]; stopped at {arc.Frame}.");
        Assert.Equal(2, checks[0].Frame);
        Assert.Equal(new[] { 0x62, 0x95 }, arc.Trace
            .Where(step => step.Frame == checks[0].Frame && step.Slot == C && step.ProgramStart == RockPc && step.Pc is FlagsPc or PredicatePc)
            .Select(step => step.Opcode));
        Assert.Equal(248, explosionFrame);
        Assert.Equal(new[] { (265, 1) }, trueChecks);
        Assert.Equal(290, birthFrame);
        Assert.NotNull(grass);
        Assert.Equal(66, grass.SpriteType);
        Assert.Same(rock.LogicContextEntity, grass.ParentEntity);
        Assert.Same(grass, arc.EntityByRecord(Grass));
        Assert.DoesNotContain(arc.Trace, t => t.Slot == ScriptHelper.ProgramFInteract);
    }

    private static double Pixels(int fixedPoint) => fixedPoint / 65536d;

    private static string Box(EntityScriptProxy entity) =>
        $"box ({Pixels(entity.HitBoxX)}, {Pixels(entity.HitBoxY)}, {Pixels(entity.HitBoxZ)}) "
        + $"size ({Pixels(entity.CollisionWidth)}, {Pixels(entity.CollisionDepth)}, {Pixels(entity.CollisionHeight)})";

    private static (double X, double Y, double Z) Position(EntityScriptProxy entity) =>
        (Pixels(entity.PosX), Pixels(entity.PosY), Pixels(entity.PosZ));
}
