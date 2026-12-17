#nullable enable
using System.Collections.Generic;
using System.IO;
using System.Linq;
using Alundra.Cameras;
using Alundra.Combat;
using Alundra.Dialogues;
using Alundra.Dialogues.Yarn;
using Alundra.Entities;
using Alundra.Events;
using Alundra.Hero;
using Alundra.Items;
using Alundra.Maps;
using Alundra.Session;
using Alundra.Tests.Audio;
using Alundra.Tests.Support;
using CasaEngine.Framework.Assets;
using CasaEngine.Framework.Assets.TileMap;
using CasaEngine.Framework.Dialogue.Yarn;
using Xunit;
using Xunit.Abstractions;
using Control = Alundra.Session.GameState.PlayerControlBits;

namespace Alundra.Tests.Arcs;

[Collection(MusicPlayerSingletonCollection.Name)]
public sealed class Overworld13SignQualificationTests(ITestOutputHelper output)
{
    private const int B = ScriptHelper.ProgramBMap, C = ScriptHelper.ProgramCTick, F = ScriptHelper.ProgramFInteract;
    private const int Sign = 21, SignPc = 720, Rock = 19, RockPc = 664, PredicatePc = 670;
    private const int RockChild = 20, MapChild = 27;
    private const uint MapFlag = 0x06b2, AreaFlag = 0x8000;
    private const int X = 828, Y = 808, Z = 32;
    private const int FireRod = 16, Fireball = 11;
    private const int ShotX = 192, ShotY = 768, ShotZ = 32, ShotBudget = 60;

    [Fact]
    public void Map13FireRodSetsTheMapFlagAndThePanelStillOpensOnThisVisitAndRevisit()
    {
        var export = DialogueTestAssets.FindExportRoot();
        var (document, _) = DialogueTestAssets.LoadExportedMap(export, 13);
        Assert.Equal(124, document.EventCodesBTable[2]);
        Assert.Equal(new[] { 0x30, 0xb2, 0x06, 0x11, 0, 0x2d, MapChild, 0, 0x87, MapChild, 6, 0x04, 0xfc, 0xff, 0x05, 0xb2, 0x06, 0xff },
            document.Codes[124..142]);
        var page = ReadPanel(export, document);
        int[] observedFlags;
        using (var arc = Enter(export, (ShotX, ShotY, ShotZ), []))
        {
            var target = FireAtRecord27(arc);
            var changes = new List<(int Sample, bool Present, EntityStatus Status, uint Animation)>();
            arc.OnFrame = () =>
            {
                var state = (Present: ReferenceEquals(target, arc.EntityByRecord(MapChild)), target.Status, Animation: target.TargetAnimationId);
                if (changes.Count == 0 || state != (changes[^1].Present, changes[^1].Status, changes[^1].Animation))
                {
                    changes.Add((arc.Frame, state.Present, state.Status, state.Animation));
                    output.WriteLine($"Record {MapChild} at sample {arc.Frame}: {state}.");
                }
            };
            arc.RunUntil(() => arc.Hero.TargetAnimationId == 0 && !arc.Entities.Any(e => e.SpriteType == Fireball),
                "the fireball is gone and the hero can return to the panel");
            output.WriteLine($"At sample {arc.Frame}, the shot has settled; {Dependencies(arc)}.");
            Assert.Same(target, arc.EntityByRecord(MapChild));
            Assert.Equal((EntityStatus.Normal, (192d, 720d, 32d)), (target.Status, Position(target)));
            arc.PlaceHero(X, Y, Z);
            Assert.Equal((67, 182, 183), TakePanel(arc, page));
            Assert.Null(arc.EntityByRecord(MapChild));
            Assert.Equal(new[]
            {
                (23, true, EntityStatus.Normal, 1u),
                (68, true, EntityStatus.FlagToDestroy, 1u),
                (182, false, EntityStatus.Destroyed, 1u),
            }, changes);
            AssertRockBirthNotSeen(arc);
            Assert.Empty(arc.SkippedOrExceeded);
            observedFlags = new[] { MapFlag }.Where(IsFlagSet).Select(id => (int)id).ToArray();
            Assert.Single(observedFlags);
        }

        using var revisit = Enter(export, (X, Y, Z), observedFlags);
        Assert.True(IsFlagSet(MapFlag));
        Assert.Null(revisit.EntityByRecord(MapChild));
        Assert.Equal((2, 117, 118), TakePanel(revisit, page));
        var branch = revisit.Trace.Where(step => step.Slot == B && step.ProgramStart == 124).ToArray();
        output.WriteLine("Revisit B:130: " + string.Join(", ", branch.Select(s => $"{s.Opcode:X2} @{s.Pc} tick {s.Frame}")));
        Assert.Equal(new[] { (124, 0x30), (141, 0xff) }, branch.Select(step => (step.Pc, step.Opcode)).Distinct());
        Assert.Null(revisit.EntityByRecord(MapChild));
        Assert.True(IsFlagSet(MapFlag));
        AssertRockBirthNotSeen(revisit);
        Assert.Empty(revisit.SkippedOrExceeded);
        output.WriteLine($"Reconstructed revisit with G1714 carried from the first visit: {Dependencies(revisit)}.");
    }

    private EntityScriptProxy FireAtRecord27(ArcRun arc)
    {
        Assert.False(IsFlagSet(MapFlag));
        Assert.Null(arc.EntityByRecord(MapChild));
        Assert.Equal((ShotX, ShotY, ShotZ), Position(arc.Hero));
        arc.OneFrame();
        Assert.Contains(arc.Trace, step => step is { Frame: 0, Slot: B, ProgramStart: 124, Pc: 129, Opcode: 0x2d });
        var target = Assert.IsType<EntityScriptProxy>(arc.EntityByRecord(MapChild));
        Assert.Equal((238, EntityStatus.Normal, (192d, 720d, 32d)), (target.SpriteType, target.Status, Position(target)));

        var tables = Assert.IsType<ItemTables>(((IScriptHost)arc.Proxy).ItemTables);
        arc.Give(FireRod);
        int slot = Enumerable.Range(1, 6).Single(s => PlayerManager.GetWeaponIdBySlotId(ArcRun.State, tables, s - 1) == FireRod);
        arc.Equip(slot);
        BombRelayPad.Walk(arc, PadState.Up, 3);
        Assert.Equal(16u, arc.Hero.TargetDirection);
        Assert.Equal(0u, ArcRun.State.PlayerControlFlags);
        Assert.False(IsFlagSet(MapFlag));
        var samples = new List<(int Tick, int Result, EntityScriptProxy? Attacker, bool Matches)>();
        arc.OnInstruction = step =>
        {
            if (step is { Slot: B, ProgramStart: 124, Pc: 132, Opcode: 0x87 })
            {
                samples.Add((step.Frame, arc.Hero.EventProgramState.Result, target.TouchingEntity?.GameplayProxy as EntityScriptProxy,
                    HitOpcodes.IsTouchedByAttackType(target, 6)));
            }
        };
        int attack = arc.Frame;
        output.WriteLine($"Fire rod in slot {slot}, one shot at tick {attack} from {Position(arc.Hero)}, target {Position(target)}, "
            + $"target flags 0x{target.Flags:X}, box {Box(target)}.");
        arc.Press(PadState.Square);
        EntityScriptProxy? ball = null;
        int birthSample = -1;
        for (int tick = 0; tick < ShotBudget && !IsFlagSet(MapFlag); tick++)
        {
            arc.OneFrame();
            if (ball is null && arc.Entities.SingleOrDefault(e => e.SpriteType == Fireball) is { } projectile)
            {
                ball = projectile;
                birthSample = arc.Frame;
                output.WriteLine($"Fireball born at sample {arc.Frame}: {Position(ball)}, box {Box(ball)}, direction {ball.TargetDirection}.");
            }
        }

        var contacts = samples.Where(sample => sample.Attacker is not null).ToArray();
        output.WriteLine($"Frame {arc.Frame}: {Dependencies(arc)}; fireball "
            + $"{(ball is null ? "not born" : $"{ball.Status} at {Position(ball)}, box {Box(ball)}, hits {ball.HitCounter}")}; "
            + $"0x87 results [{string.Join(", ", samples.GroupBy(sample => sample.Result).Select(group => $"{group.Key}: {group.Count()}"))}], "
            + $"contact [{string.Join(", ", contacts.Select(s => $"{s.Tick}/{s.Attacker?.SpriteType}/{s.Matches}"))}].");
        Assert.NotNull(ball);
        Assert.Same(arc.HeroEntity, ball.ParentEntity);
        var hit = Assert.Single(samples.Where(sample => sample.Result != 0));
        Assert.Equal((4, 16, 21, 1), (attack, birthSample, hit.Tick, hit.Result));
        Assert.Same(ball, hit.Attacker);
        Assert.True(hit.Matches);
        Assert.Contains(arc.Trace, step => step is { Slot: B, ProgramStart: 124, Pc: 138, Opcode: 0x05 } && step.Frame == hit.Tick);
        Assert.True(IsFlagSet(MapFlag));
        Assert.DoesNotContain(arc.Trace, step => step.Slot == F);
        arc.OnInstruction = null;
        return target;
    }

    [Fact]
    public void Map13Record21OpensFromTheWestWithTheRealPad()
    {
        var export = DialogueTestAssets.FindExportRoot();
        var (document, _) = DialogueTestAssets.LoadExportedMap(export, 13);
        var page = ReadPanel(export, document);
        using var arc = Enter(export, (X, Y, Z), []);
        var checks = new List<(int Tick, int Result)>();
        EntityScriptProxy? summoned = null;
        arc.OnInstruction = step =>
        {
            if (step is { Slot: B, ProgramStart: 124, Pc: 129, Opcode: 0x2d })
            {
                summoned = arc.EntityByRecord(MapChild);
            }
            else if (step is { Slot: C, ProgramStart: RockPc, Pc: PredicatePc, Opcode: 0x95 }
                && arc.EntityByRecord(Rock) is { } rock)
            {
                checks.Add((step.Frame, rock.EventProgramState.Result));
            }
        };
        output.WriteLine($"Arrival: {Dependencies(arc)}.");

        try
        {
            Assert.Null(arc.EntityByRecord(MapChild));
            Assert.Null(arc.EntityByRecord(RockChild));
            Assert.False(IsFlagSet(AreaFlag));
            Assert.Equal((2, 117, 118), TakePanel(arc, page));
            Assert.NotNull(summoned);
            Assert.Equal((238, EntityStatus.Normal, (192d, 720d, 32d)),
                (summoned.SpriteType, summoned.Status, Position(summoned)));
            Assert.Contains(arc.Trace, t => t is { Frame: 0, Slot: B, ProgramStart: 124, Pc: 129, Opcode: 0x2d });
            Assert.Contains(arc.Trace, t => t is { Slot: B, ProgramStart: 124, Pc: 132, Opcode: 0x87 });
            Assert.Same(summoned, arc.EntityByRecord(MapChild));
            Assert.False(IsFlagSet(MapFlag));
            Assert.True(IsFlagSet(AreaFlag));
            Assert.NotEmpty(checks);
            Assert.All(checks, check => Assert.Equal(0, check.Result));
            AssertRockBirthNotSeen(arc);
            Assert.Empty(arc.SkippedOrExceeded);
        }
        finally
        {
            output.WriteLine($"Frame {arc.Frame}: {Dependencies(arc)}; HP {ArcRun.State.PlayerStats.Hp}.");
            foreach (var group in arc.Trace.GroupBy(t => (t.Slot, t.ProgramStart)))
            {
                var hits = group.GroupBy(t => (t.Pc, t.Opcode, t.Kind))
                    .Select(g => $"{g.Key.Opcode:X2} @{g.Key.Pc} {g.Key.Kind}: {g.Count()} hit(s), {g.First().Frame}..{g.Last().Frame}");
                output.WriteLine($"Slot {group.Key.Slot} root @{group.Key.ProgramStart}: {string.Join("; ", hits)}.");
            }
            foreach (var group in checks.GroupBy(check => check.Result))
            {
                output.WriteLine($"C:147 @670 result {group.Key}: {group.Count()} hit(s), {group.First().Tick}..{group.Last().Tick}.");
            }
        }
    }

    private (int Opened, int Closed, int ControlReturned) TakePanel(ArcRun arc, string page)
    {
        var sign = Assert.IsType<EntityScriptProxy>(arc.EntityByRecord(Sign));
        Assert.Equal(254, sign.SpriteType);
        Assert.Equal((852d, 808d, 32d), Position(sign));
        Assert.Equal(129, sign.ProgramIndexes[F]);
        Assert.NotNull(sign.RenderProjection);
        Assert.Equal((X, Y, Z), Position(arc.Hero));
        Assert.Equal(0u, ArcRun.State.PlayerControlFlags);
        Assert.Null(arc.Hero.XCollisionEntity);
        int blocks = arc.Hero.EntityBlockCount;
        BombRelayPad.Walk(arc, PadState.Right, 2);

        var contact = Position(arc.Hero);
        Assert.True(ReferenceEquals(sign, arc.Hero.XCollisionEntity),
            $"Frame {arc.Frame}: record {Sign} at {Position(sign)}, hero at {contact}, contact "
            + $"{arc.Hero.XCollisionEntity?.EntityRefId}, latch {ArcRun.State.InteractLatchEntity?.EntityRefId}, "
            + $"terrain {Pixels(arc.Hero.TerrainHeight)}, floor {Pixels(arc.Hero.FloorHeight)}, "
            + $"direction {arc.Hero.TargetDirection}, control 0x{ArcRun.State.PlayerControlFlags:X}, "
            + $"blocked ticks {arc.Hero.EntityBlockCount - blocks}.");
        Assert.True(arc.Hero.EntityBlockCount > blocks);
        Assert.Equal((831d, 808d, 32d), contact);
        var director = DialogueDirector.Instance;
        Assert.False(director.IsOpen);
        Assert.Null(ArcRun.State.InteractLatchEntity);
        Assert.Equal(0u, ArcRun.State.PlayerControlFlags);
        long serial = director.OpenSerial;
        uint direction = sign.TargetDirection;
        Assert.Equal(0u, direction);
        int opened = arc.Frame;
        output.WriteLine($"Frame {opened}: contact with record {Sign} at {contact}, hero direction {arc.Hero.TargetDirection}, "
            + $"panel direction {direction}, {arc.Hero.EntityBlockCount - blocks} blocked tick(s); {Dependencies(arc)}.");

        arc.Press(PadState.Square);
        Assert.Same(sign, ArcRun.State.InteractLatchEntity);
        Assert.Equal(F, sign.MapEventProgramId);
        Assert.Equal(serial + 1, director.OpenSerial);
        Assert.Equal(page, director.CurrentLineForTests?.Text);
        Assert.Equal(Control.MenuOpen, ArcRun.State.PlayerControlFlags);
        Assert.Equal(0u, ArcRun.State.PlayerControlFlags & Control.MessageBox);
        Assert.Equal(direction, sign.TargetDirection);
        Assert.True(IsFlagSet(AreaFlag));

        arc.RunUntilPressingTheButtonOnEveryDialogueFrame(() => !director.IsOpen, "the map 13 panel closes from the pad");
        int closed = arc.Frame;
        arc.OneFrame();
        Assert.False(director.IsOpen);
        Assert.Equal(serial + 1, director.OpenSerial);
        Assert.Equal(direction, sign.TargetDirection);
        Assert.Equal(0u, ArcRun.State.PlayerControlFlags);
        Assert.Equal(new[] { (opened, SignPc, SignPc, 0x0d), (opened, SignPc, SignPc + 3, 0xff) },
            arc.Trace.Where(t => t.Slot == F).Select(t => (t.Frame, t.ProgramStart, t.Pc, t.Opcode)));
        output.WriteLine($"Panel opened at {opened}, closed at {closed}, control checked at {arc.Frame}.");
        return (opened, closed, arc.Frame);
    }

    private static string ReadPanel(string export, EventProgramDocument document)
    {
        Assert.Equal(SignPc, document.EventCodesFTable[1]);
        Assert.Equal(new[] { 0x0d, 0x24, 0, 0xff }, document.Codes[SignPc..(SignPc + 4)]);
        var shared = Path.Combine(export, "Dialogues", "Shared");
        Assert.Contains("title: Shared_S036", File.ReadLines(shared + ".yarn"));
        var asset = DialogueTestAssets.LoadFromDisk(shared + ".dialogue");
        Assert.Contains("Shared_S036", global::Yarn.Program.Parser.ParseFrom(asset.ProgramBytes).Nodes.Keys);
        Assert.True(asset.TryGetLineText("line:Shared_S036_p0", out var rawPage));
        return DialogueCapturePresenter.ToFont3Text(YarnLineTextParser.Parse(rawPage));
    }

    private static void AssertRockBirthNotSeen(ArcRun arc)
    {
        Assert.DoesNotContain(arc.Trace, t => t is { Slot: C, ProgramStart: RockPc, Pc: 689, Opcode: 0x8b });
        Assert.Null(arc.EntityByRecord(RockChild));
    }

    private static string Dependencies(ArcRun arc) =>
        $"G1714={IsFlagSet(MapFlag)}, T0={IsFlagSet(AreaFlag)}, record {MapChild}: {Describe(arc, MapChild)}, "
        + $"rock {Rock}: {Describe(arc, Rock)}, record {RockChild}: {Describe(arc, RockChild)}";

    private static bool IsFlagSet(uint id) => (ArcRun.State.GetFlag(id) & (1u << (int)(id & 31))) != 0;

    private static string Describe(ArcRun arc, int record) =>
        arc.EntityByRecord(record) is { } entity ? $"{entity.Status} at {Position(entity)}" : "absent";

    private static double Pixels(int fixedPoint) => fixedPoint / 65536d;

    private static (double X, double Y, double Z) Position(EntityScriptProxy entity) =>
        (Pixels(entity.PosX), Pixels(entity.PosY), Pixels(entity.PosZ));

    private static (double X, double Y, double Z, double Width, double Depth, double Height) Box(EntityScriptProxy entity) =>
        (Pixels(entity.HitBoxX), Pixels(entity.HitBoxY), Pixels(entity.HitBoxZ),
            Pixels(entity.CollisionWidth), Pixels(entity.CollisionDepth), Pixels(entity.CollisionHeight));

    private static ArcRun Enter(string export, (int X, int Y, int Z) pose, int[] flags)
    {
        CameraSway.Instance.ResetForTests();
        return new ArcRun(new ArcSpec("Overworld13-Sign", "Overworld", "Overworld 3,0-13", flags,
            0, 0, 0, 600, RealController: true, Prefabs: true,
            Arrival: new ArcArrival(pose.X << 16, pose.Y << 16, pose.Z << 16, GameState.ResetAnimationId, 0)),
            beforeInitialize: world =>
                world.Game!.AssetContentManager.RegisterAssetLoader(typeof(TileSetData), new AssetLoader<TileSetData>()),
            exportRoot: export);
    }
}
