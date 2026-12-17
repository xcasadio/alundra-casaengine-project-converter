#nullable enable
using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Security.Cryptography;
using System.Text.Json;
using Alundra.Ai.Items;
using Alundra.Cameras;
using Alundra.Combat;
using Alundra.Dialogues;
using Alundra.Dialogues.Yarn;
using Alundra.Entities;
using Alundra.Events;
using Alundra.Hero;
using Alundra.Session;
using Alundra.Tests.Audio;
using Alundra.Tests.Support;
using CasaEngine.Framework.Assets;
using CasaEngine.Framework.Assets.TileMap;
using CasaEngine.Framework.Dialogue.Yarn;
using Microsoft.Xna.Framework;
using Xunit;
using Xunit.Abstractions;
using Control = Alundra.Session.GameState.PlayerControlBits;

namespace Alundra.Tests.Arcs;

[Collection(MusicPlayerSingletonCollection.Name)]
public sealed class Overworld20BombProbeTests(ITestOutputHelper output)
{
    private const int X = 1080, Y = 680, Z = 256, BirthLimit = 400, Limit = 1800;
    private const int C = ScriptHelper.ProgramCTick, Rock = 1, Grass = 2, RockProgram = 129;
    private const int RockPc = 608, FlagsPc = 610, PredicatePc = 614, BirthPc = 633;
    private const int ImpulsePc = 647, LandPc = 652, RestPc = 657, EndPc = 660;
    private const int BombItem = 0x23, GrassItem = 0x24;
    private const int F = ScriptHelper.ProgramFInteract;
    private const int B = ScriptHelper.ProgramBMap, MapProgram = 129, MapPc = 28;
    private const string Panel7DispatchExpectation = "ALUNDRA_MAP20_PANEL7_EXPECT_NATIVE";
    private static readonly PanelSite Panel5 = new(5, 129, 664, 0x2d, (636, 856, 32), (636, 878, 32), (636, 871, 32));
    private static readonly PanelSite Panel6 = new(6, 130, 668, 0x2e, (1068, 792, 32), (1068, 814, 32), (1068, 807, 32));
    private static readonly PanelSite Panel7 = new(7, 131, 672, 0x2f, (564, 552, 400), (588, 552, 400), (584, 552, 400), PadState.Left);

    [Fact]
    public void OneEastwardPadThrowCollectsMap20sGrassBeforeTheGroundCheckSucceeds() =>
        ProbeGrass(retreatNorth: false);

    [Fact]
    public void OneNorthwardPadRetreatAfterReleaseLetsMap20sGrassLandAndFinishTheRelay() =>
        ProbeGrass(retreatNorth: true);

    [Fact]
    public void Map20NativeRecord5MatchesLegacyAroundTheNorthRetreatRelayAndOnRevisit() =>
        AssertPanelMatchesLegacy(Panel5);

    [Fact]
    public void Map20NativeRecord6MatchesLegacyAroundTheNorthRetreatRelayAndOnRevisit() =>
        AssertPanelMatchesLegacy(Panel6);

    [Fact]
    public void Map20Record7MatchesExpectedDispatchAroundTheNorthRetreatRelayAndOnRevisit()
    {
        bool expectNative = Environment.GetEnvironmentVariable(Panel7DispatchExpectation) switch
        {
            null or "0" => false,
            "1" => true,
            var value => throw new InvalidOperationException($"{Panel7DispatchExpectation} must be 0 or 1, not '{value}'."),
        };
        var export = DialogueTestAssets.FindExportRoot();
        var (document, page) = ReadPanel(export, Panel7);
        var (first, revisit) = RunPanelVisits(export, document, page, Panel7, expectNative, useDefaultDispatch: true);
        WritePanel7Digest("first", first);
        WritePanel7Digest("revisit", revisit);
    }

    private void WritePanel7Digest(string name, Visit visit)
    {
        var roots = visit.Trace.Where(step => step.Slot is B or C).Select(step => (step.Slot, step.ProgramStart)).Distinct().ToArray();
        Assert.Equal(new[] { (B, MapPc), (B, 168), (B, 548), (B, 576), (C, RockPc) }, roots);
        output.WriteLine($"Map 20 panel 7 {name}, traced (slot, root): {string.Join(", ", roots)}.");
        var digest = Convert.ToHexString(SHA256.HashData(JsonSerializer.SerializeToUtf8Bytes(visit,
            new JsonSerializerOptions { IncludeFields = true })));
        output.WriteLine($"map20-panel7-{name}={digest}");
    }

    private void AssertPanelMatchesLegacy(PanelSite site)
    {
        var export = DialogueTestAssets.FindExportRoot();
        var (document, page) = ReadPanel(export, site);
        var legacy = RunPanelVisits(export, document, page, site, expectNative: false);
        var native = RunPanelVisits(export, document, page, site, expectNative: true);
        AssertSameVisit(legacy.First, native.First);
        AssertSameVisit(legacy.Revisit, native.Revisit);
    }

    private static (EventProgramDocument Document, string Page) ReadPanel(string export, PanelSite site)
    {
        var (document, _) = DialogueTestAssets.LoadExportedMap(export, 20);
        Assert.Equal(MapPc, document.EventCodesBTable[MapProgram & 0x7f]);
        Assert.Equal(site.Pc, document.EventCodesFTable[site.Program & 0x7f]);
        Assert.Equal(new[] { 0x0d, site.Operand, 0, 0xff }, document.Codes[site.Pc..(site.Pc + 4)]);
        string node = $"Shared_S{site.Operand:000}";
        var shared = Path.Combine(export, "Dialogues", "Shared");
        Assert.Contains($"title: {node}", File.ReadLines(shared + ".yarn"));
        var asset = DialogueTestAssets.LoadFromDisk(shared + ".dialogue");
        Assert.Contains(node, global::Yarn.Program.Parser.ParseFrom(asset.ProgramBytes).Nodes.Keys);
        Assert.True(asset.TryGetLineText($"line:{node}_p0", out var rawPage));
        return (document, DialogueCapturePresenter.ToFont3Text(YarnLineTextParser.Parse(rawPage)));
    }

    private (Visit First, Visit Revisit) RunPanelVisits(string export, EventProgramDocument document, string page,
        PanelSite site, bool expectNative, bool useDefaultDispatch = false)
    {
        output.WriteLine($"Map 20 panel {site.Record}: {(expectNative ? "native" : "legacy")} dispatch.");
        bool? dispatchOverride = useDefaultDispatch ? null : expectNative;
        var (x, y, z) = site.Approach;
        var (firstTake, relayTiming, secondTake, revisitChecks) = site.Record switch
        {
            5 => ((5, 112, 113), new RelayTiming(157, 361, 378, 403, 113, 266, 421), (426, 533, 534), 406),
            6 => ((5, 136, 137), new RelayTiming(181, 385, 402, 427, 137, 266, 445), (450, 581, 582), 406),
            7 => ((3, 72, 73), new RelayTiming(117, 321, 338, 363, 73, 266, 381), (384, 453, 454), 404),
            _ => throw new ArgumentOutOfRangeException(nameof(site)),
        };
        Visit first;
        using (var arc = Enter(export, x, y, z, dispatchOverride))
        {
            var frames = CaptureFrames(arc, site);
            var before = OpenPanel(arc, page, site, expectNative);
            Assert.Equal(firstTake, before.Timing);
            Assert.False(arc.Has(C, BirthPc, 0x8b));
            Assert.Null(arc.EntityByRecord(Grass));

            arc.PlaceHero(X, Y, Z);
            Assert.Equal(relayTiming, ReplayGrass(arc, document, retreatNorth: true));
            var grass = Assert.IsType<EntityScriptProxy>(arc.EntityByRecord(Grass));
            Assert.Equal(0, PlayerManager.GetNumberOfItem(ArcRun.State, GrassItem));

            arc.PlaceHero(x, y, z);
            var after = OpenPanel(arc, page, site, expectNative);
            Assert.Equal(secondTake, after.Timing);
            Assert.Same(grass, arc.EntityByRecord(Grass));
            Assert.Equal(EntityStatus.Normal, grass.Status);
            Assert.Equal(1, grass.IsOnGround);
            Assert.Equal(0, PlayerManager.GetNumberOfItem(ArcRun.State, GrassItem));
            first = CaptureVisit(arc, frames, [before, after], falseChecks: 0, site, expectNative);
        }

        using var revisit = Enter(export, x, y, z, dispatchOverride);
        var revisitFrames = CaptureFrames(revisit, site);
        var rock = Assert.IsType<EntityScriptProxy>(revisit.EntityByRecord(Rock));
        int falseChecks = 0;
        revisit.OnInstruction = step =>
        {
            if (step is { Slot: C, ProgramStart: RockPc, Pc: PredicatePc, Opcode: 0x95 })
            {
                Assert.Equal(0, rock.EventProgramState.Result);
                falseChecks++;
            }
        };
        var reopened = OpenPanel(revisit, page, site, expectNative);
        Assert.Equal(firstTake, reopened.Timing);
        for (int tick = 0; tick < BirthLimit; tick++)
        {
            revisit.OneFrame();
        }

        output.WriteLine($"Revisit without a bomb: {falseChecks} false checks through frame {revisit.Frame}.");
        Assert.Equal(revisitChecks, falseChecks);
        Assert.Null(revisit.EntityByRecord(Grass));
        Assert.False(revisit.Has(C, BirthPc, 0x8b));
        Assert.False(revisit.Has(C, EndPc, 0xff));
        Assert.DoesNotContain(revisit.Entities, e => e.SpriteType == 2);
        return (first, CaptureVisit(revisit, revisitFrames, [reopened], falseChecks, site, expectNative));
    }

    private static ArcRun Enter(string export, int x, int y, int z, bool? dispatchOverride = null)
    {
        CameraSway.Instance.ResetForTests();
        var arc = new ArcRun(new ArcSpec("Overworld20-BombProbe", "Overworld", "Overworld 4,3-20", [],
            0, 0, 0, Limit, RealController: true, Prefabs: true,
            Arrival: new ArcArrival(x << 16, y << 16, z << 16, GameState.ResetAnimationId, 0)),
            beforeInitialize: world =>
                world.Game!.AssetContentManager.RegisterAssetLoader(typeof(TileSetData), new AssetLoader<TileSetData>()),
            exportRoot: export);
        if (dispatchOverride is bool native)
        {
            arc.ConfigureImmediateDialogueDispatch(native);
        }

        return arc;
    }

    private PanelTake OpenPanel(ArcRun arc, string page, PanelSite site, bool native)
    {
        var sign = Assert.IsType<EntityScriptProxy>(arc.EntityByRecord(site.Record));
        Assert.Equal(254, sign.SpriteType);
        Assert.Equal(site.Position, Position(sign));
        Assert.Equal(site.Program, sign.ProgramIndexes[F]);
        Assert.NotNull(sign.RenderProjection);
        Assert.Equal(site.Approach, Position(arc.Hero));
        Assert.Equal(0u, ArcRun.State.PlayerControlFlags);
        int start = arc.Frame;
        int blocks = arc.Hero.EntityBlockCount;
        Assert.Null(arc.Hero.XCollisionEntity);
        arc.HoldDirections(site.ApproachDirection);
        for (int tick = 0; tick < 30 && arc.Hero.XCollisionEntity is null; tick++)
        {
            arc.OneFrame();
        }

        arc.ReleaseDirections();
        var contact = Position(arc.Hero);
        Assert.True(ReferenceEquals(sign, arc.Hero.XCollisionEntity),
            $"Record {site.Record} at {Position(sign)} not contacted from {site.Approach}: "
            + $"frame {arc.Frame}, hero {contact}, contact {arc.Hero.XCollisionEntity?.EntityRefId}, "
            + $"terrain {Pixels(arc.Hero.TerrainHeight)}, floor {Pixels(arc.Hero.FloorHeight)}, "
            + $"blocked ticks {arc.Hero.EntityBlockCount - blocks}.");
        Assert.Equal(site.Contact, contact);
        Assert.True(arc.Hero.EntityBlockCount > blocks);
        var director = DialogueDirector.Instance;
        Assert.False(director.IsOpen);
        long serial = director.OpenSerial;
        uint direction = sign.TargetDirection;
        Assert.Equal(0u, direction);
        int opened = arc.Frame;
        output.WriteLine($"Record {site.Record} contacted at {contact}, frame {opened}, "
            + $"facing {arc.Hero.TargetDirection}, {arc.Hero.EntityBlockCount - blocks} blocked ticks.");
        arc.Press(PadState.Square);
        Assert.Same(sign, ArcRun.State.InteractLatchEntity);
        Assert.Equal(F, sign.MapEventProgramId);
        Assert.Null(sign.LogicEntity);
        var trace = arc.Trace.Where(t => t.Frame == opened && t.Slot == F).Select(t => (t.ProgramStart, t.Pc, t.Opcode)).ToArray();
        Assert.Equal(native ? [] : [(site.Pc, site.Pc, 0x0d), (site.Pc, site.Pc + 3, 0xff)], trace);
        Assert.Equal(direction, sign.TargetDirection);
        Assert.Equal(serial + 1, director.OpenSerial);
        uint menuControl = ArcRun.State.PlayerControlFlags;
        Assert.Equal(Control.MenuOpen, menuControl);
        Assert.Equal(0u, menuControl & Control.MessageBox);
        var openedPage = director.CurrentLineForTests?.Text;
        Assert.Equal(page, openedPage);
        arc.RunUntilPressingTheButtonOnEveryDialogueFrame(() => !director.IsOpen, "the map 20 panel closes from the pad");
        int closed = arc.Frame;
        arc.OneFrame();
        Assert.False(director.IsOpen);
        Assert.Equal(serial + 1, director.OpenSerial);
        Assert.Equal(direction, sign.TargetDirection);
        Assert.Equal(0u, ArcRun.State.PlayerControlFlags);
        output.WriteLine($"Record {site.Record}: contact {contact}, selected at frame {opened} after {opened - start} approach ticks, "
            + $"closed at {closed}, control checked at {arc.Frame}, direction {direction}; "
            + $"F trace [{string.Join(", ", trace.Select(t => $"{t.Opcode:X2} @{t.Pc}"))}].");
        Assert.Equal(site == Panel7 ? 3 : 5, opened - start);
        return new PanelTake((opened, closed, arc.Frame), contact, Position(sign), direction, menuControl, openedPage);
    }

    private static List<FrameState> CaptureFrames(ArcRun arc, PanelSite site)
    {
        var rock = Assert.IsType<EntityScriptProxy>(arc.EntityByRecord(Rock));
        var frames = new List<FrameState>();
        arc.OnFrame = () =>
        {
            var contact = arc.Hero.XCollisionEntity?.EntityRefId;
            var latch = ArcRun.State.InteractLatchEntity?.EntityRefId;
            bool IsOtherPanel(int? record) => record is 5 or 6 or 7 && record != site.Record;
            Assert.False(IsOtherPanel(contact) || IsOtherPanel(latch), $"Another panel was contacted or latched at frame {arc.Frame}.");
            var grass = arc.EntityByRecord(Grass);
            var bomb = arc.Entities.SingleOrDefault(e => e.SpriteType == 2);
            frames.Add(new FrameState(arc.Frame, ArcRun.State.PlayerControlFlags, DialogueDirector.Instance.IsOpen,
                ArcRun.State.PlayerStats.Hp, PlayerManager.GetNumberOfItem(ArcRun.State, GrassItem),
                Position(arc.Hero), arc.Hero.TargetDirection, contact, latch,
                rock.EventProgramState.Result, bomb is null ? null : new BombState(Position(bomb), bomb.Status, BombAi.Fuse(bomb),
                    (bomb.HitBoxX, bomb.HitBoxY, bomb.HitBoxZ), (bomb.CollisionWidth, bomb.CollisionDepth, bomb.CollisionHeight)),
                grass is null ? null : ReadGrass(arc, rock, grass)));
        };
        return frames;
    }

    private static Visit CaptureVisit(ArcRun arc, List<FrameState> frames, PanelTake[] takes, int falseChecks, PanelSite site, bool native)
    {
        Assert.Empty(arc.SkippedOrExceeded);
        Assert.Contains(arc.Trace, t => t is { Slot: B, ProgramStart: MapPc, Pc: MapPc, Opcode: 0xbd });
        Assert.Contains(arc.Trace, t => t is { Slot: C, ProgramStart: RockPc, Pc: PredicatePc, Opcode: 0x95 });
        if (site == Panel6)
        {
            Assert.Equal(new[] { (B, MapPc), (B, 168), (B, 548), (B, 576), (C, RockPc) },
                arc.Trace.Where(t => t.Slot is B or C).Select(t => (t.Slot, t.ProgramStart)).Distinct());
        }

        Assert.All(frames, frame => Assert.Equal((10, 0), (frame.Health, frame.Herbs)));
        Assert.Equal(native ? 0 : 2 * takes.Length, arc.Trace.Count(t => t.Slot == F));
        bool IsPanelTake(ArcInstruction t) => t.Slot == F && t.ProgramStart == site.Pc
            && ((t.Pc, t.Opcode) == (site.Pc, 0x0d) || (t.Pc, t.Opcode) == (site.Pc + 3, 0xff))
            && takes.Any(take => take.Timing.Opened == t.Frame);
        return new Visit(arc.Trace.Where(t => !IsPanelTake(t)).ToArray(), frames.ToArray(), takes, falseChecks);
    }

    private static void AssertSameVisit(Visit legacy, Visit native)
    {
        Assert.Equal(legacy.Trace, native.Trace);
        Assert.Equal(legacy.Frames, native.Frames);
        Assert.Equal(legacy.Takes, native.Takes);
        Assert.Equal(legacy.FalseChecks, native.FalseChecks);
    }

    private void ProbeGrass(bool retreatNorth)
    {
        var export = DialogueTestAssets.FindExportRoot();
        var (document, _) = DialogueTestAssets.LoadExportedMap(export, 20);
        using var arc = Enter(export, X, Y, Z);
        Assert.Equal(new RelayTiming(44, 248, 265, 290, 2, 264, retreatNorth ? 308 : 754),
            ReplayGrass(arc, document, retreatNorth));
    }

    private RelayTiming ReplayGrass(ArcRun arc, EventProgramDocument document, bool retreatNorth)
    {
        Assert.Equal(RockPc, document.EventCodesCTable[RockProgram & 0x7f]);
        Assert.Equal(new[] { 0x62, 0x80, 0, 1 }, document.Codes[FlagsPc..PredicatePc]);
        Assert.Equal(new[] { 0x95, 46, 42, 13, 3, 3, 2, 8, 8, 3 }, document.Codes[PredicatePc..(PredicatePc + 10)]);
        Assert.Equal(new[] { 0x8b, 0x80, Grass }, document.Codes[BirthPc..(BirthPc + 3)]);
        Assert.Equal(new[] { 0x5e, 0x89, 0, 0x20, 0, 0x8d, 0x89 }, document.Codes[ImpulsePc..(LandPc + 2)]);
        Assert.Equal(new[] { 0x59, 0x89, 0, 0xff }, document.Codes[RestPc..(EndPc + 1)]);

        int start = arc.Frame;
        int traceStart = arc.Trace.Count;
        int birthDeadline = start + BirthLimit;
        var rock = Assert.IsType<EntityScriptProxy>(arc.EntityByRecord(Rock));
        Assert.Equal(RockProgram, rock.ProgramIndexes[C]);
        Assert.Null(arc.EntityByRecord(Grass));
        var checks = new List<(int Frame, int Result)>();
        var relay = new List<(ArcInstruction Instruction, int Result, GrassState Grass, int? Matches)>();
        EntityScriptProxy? bomb = null;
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
                    Assert.Same(bomb, attacker);
                    Assert.Equal(EntityStatus.Deactivated, attacker.Status);
                    Assert.Equal(-1, BombAi.Fuse(attacker));
                    Assert.True(HitOpcodes.AnyAttackerInRectangle([attacker], null, 0x808, 3,
                        1104 << 16, 672 << 16, 208 << 16, 72 << 16, 48 << 16));
                    Assert.Equal((1121.34375, 680d, 256d), Position(attacker));
                    Assert.Equal((1113.34375, 676d, 256d), (Pixels(attacker.HitBoxX), Pixels(attacker.HitBoxY), Pixels(attacker.HitBoxZ)));
                    Assert.Equal(((16 << 16) - 1, (8 << 16) - 1, (11 << 16) - 1),
                        (attacker.CollisionWidth, attacker.CollisionDepth, attacker.CollisionHeight));
                    output.WriteLine($"Detection at frame {step.Frame}: bomb {Position(attacker)}, {Box(attacker)}.");
                }
            }
            else if (step is { Slot: C, ProgramStart: RockPc, Pc: BirthPc, Opcode: 0x8b })
            {
                birthFrame = step.Frame;
                grass = Assert.IsType<EntityScriptProxy>(arc.EntityByRecord(Grass));
                Assert.Equal(EntityStatus.Loaded, grass.Status);
                Assert.Equal((1140d, 696d, 272d), Position(grass));
                output.WriteLine($"Birth at frame {birthFrame}: record {Grass}, sprite {grass.SpriteType}, {Position(grass)}, "
                    + $"status {grass.Status}, parent is rock: {ReferenceEquals(grass.ParentEntity, rock.LogicContextEntity)}.");
            }

            if (grass is not null && step is { Slot: C, ProgramStart: RockPc, Pc: >= BirthPc })
            {
                int? matches = step.Pc == LandPc
                    ? EntitySearchService.GetMatchingEntitiesBySearchType(rock, 0x89, arc.Entities).Count
                    : null;
                relay.Add((step, rock.EventProgramState.Result, ReadGrass(arc, rock, grass), matches));
            }
        };

        var hero = arc.Hero;
        for (int tick = 0; tick < 3; tick++)
        {
            arc.OneFrame();
            Assert.True(Position(hero) == (X, Y, Z) && hero.IsOnGround == 1 && hero.TerrainHeight == Z << 16,
                $"Pose at frame {arc.Frame}: hero {Position(hero)}, terrain {Pixels(hero.TerrainHeight)}, ground {hero.IsOnGround}.");
        }

        output.WriteLine($"Pose held for {arc.Frame - start} neutral ticks: {Position(hero)}, ground {hero.IsOnGround}.");
        arc.Give(BombItem);
        arc.SetItem(BombItem);
        BombRelayPad.Walk(arc, PadState.Right, 3);
        output.WriteLine($"After Right: frame {arc.Frame}, hero {Position(hero)}, direction {hero.TargetDirection}, control {ArcRun.State.PlayerControlFlags}.");
        Assert.Equal((1086.09375, 680d, 256d), Position(hero));
        Assert.Equal(24u, hero.TargetDirection);
        arc.Press(PadState.Circle);
        bomb = Assert.Single(arc.Entities, e => e.SpriteType == 2);
        Assert.Same(bomb, hero.CarriedEntity?.GameplayProxy);
        arc.RunUntil(() => hero.TargetAnimationId == 12 || arc.Frame >= birthDeadline, "the hero readies the only bomb");
        Assert.True(arc.Frame < birthDeadline, "The hero did not ready the bomb within the birth probe.");
        arc.HoldDirections(PadState.Right);
        arc.Press(PadState.Square);
        arc.ReleaseDirections();
        arc.RunUntil(() => hero.CarriedEntity == null || arc.Frame >= birthDeadline, "the pad releases the only bomb");
        Assert.Null(hero.CarriedEntity);
        Assert.Same(hero, bomb.ThrownBy);
        var release = Position(bomb);
        output.WriteLine($"Released at frame {arc.Frame}: bomb {release}, hero {Position(hero)}.");
        int releaseFrame = arc.Frame;
        Assert.Equal((1087.59375, 680d, 292d), release);
        if (retreatNorth)
        {
            RetreatNorth(arc);
        }

        int explosionFrame = -1;
        while (arc.Frame < birthDeadline && birthFrame < 0)
        {
            arc.OneFrame();
            Assert.DoesNotContain(arc.Entities, e => e.SpriteType == 2 && !ReferenceEquals(e, bomb));
            if (explosionFrame < 0 && bomb.Status == EntityStatus.Deactivated && BombAi.Fuse(bomb) == -1)
            {
                explosionFrame = arc.Frame;
                Assert.Equal((1121.34375, 680d, 256d), Position(bomb));
                output.WriteLine($"Fuse expired at frame {explosionFrame}: bomb {Position(bomb)}, {Box(bomb)}.");
            }
        }

        Assert.NotEmpty(checks);
        var trueChecks = checks.Where(check => check.Result != 0).ToArray();
        output.WriteLine($"C:129: first predicate in relay window at frame {checks[0].Frame}, "
            + $"{checks.Count} evaluations, true frames [{string.Join(", ", trueChecks)}]; birth reached at {arc.Frame}.");
        var firstCheck = Assert.Single(arc.Trace.Where(t => t is
            { Frame: 2, Slot: C, ProgramStart: RockPc, Pc: PredicatePc, Opcode: 0x95 }));
        Assert.Equal(new[] { 0x62, 0x95 }, arc.Trace
            .Where(step => step.Frame == firstCheck.Frame && step.Slot == C && step.ProgramStart == RockPc && step.Pc is FlagsPc or PredicatePc)
            .Select(step => step.Opcode));
        var hit = Assert.Single(trueChecks);
        Assert.Equal(1, hit.Result);
        Assert.True(releaseFrame < explosionFrame && explosionFrame < hit.Frame && hit.Frame < birthFrame);
        Assert.NotNull(grass);
        Assert.Equal(66, grass.SpriteType);
        Assert.Same(rock.LogicContextEntity, grass.ParentEntity);
        Assert.Same(grass, arc.EntityByRecord(Grass));

        var samples = new List<GrassState> { ReadGrass(arc, rock, grass) };
        while (arc.Frame < Limit && samples[^1] is { Present: true, ParentIsRock: true }
            && !arc.Has(C, EndPc, 0xff) && (!retreatNorth || !samples[^1].PickupOverlap))
        {
            arc.OneFrame();
            Assert.DoesNotContain(arc.Entities, e => e.SpriteType == 2 && !ReferenceEquals(e, bomb));
            samples.Add(ReadGrass(arc, rock, grass));
        }

        foreach (var group in relay.GroupBy(step => (step.Instruction.Pc, step.Instruction.Opcode)))
        {
            var first = group.First();
            var last = group.Last();
            output.WriteLine($"C:129 {first.Instruction.Opcode:X2} @{first.Instruction.Pc}: "
                + $"{group.Count()} hit(s), frame/result {first.Instruction.Frame}/{first.Result} -> {last.Instruction.Frame}/{last.Result}.");
        }

        output.WriteLine($"Record 2 after birth: {samples[0]}.");
        output.WriteLine($"Record 2 apex: {samples.MaxBy(sample => sample.Position.Z)}.");
        arc.OnInstruction = null;
        var groundChecks = relay.Where(step => step.Matches.HasValue).ToArray();
        Assert.Equal(birthFrame + 1, Assert.Single(relay, step => step.Instruction.Pc == ImpulsePc).Instruction.Frame);
        Assert.DoesNotContain(arc.Trace.Skip(traceStart), t => t.Slot == F);
        var timing = new RelayTiming(releaseFrame, explosionFrame, hit.Frame, birthFrame, checks[0].Frame, checks.Count, arc.Frame);
        if (retreatNorth)
        {
            output.WriteLine($"Hero after retreat: {Position(hero)}; smallest pickup Y gap: {samples.Min(sample => sample.PickupYGap)} px.");
            output.WriteLine($"Record 2 last sample: {samples[^1]}.");
            Assert.Equal((1086.09375, 662.125, 256d), Position(hero));
            Assert.All(samples, sample => Assert.True(sample is
                { Present: true, ParentIsRock: true, PickupYGap: > 0, PickupOverlap: false, HeroContact: false,
                    Health: 10, Herbs: 0, DialogueOpen: false }, $"North retreat no longer keeps the relay clear: {sample}."));

            var landed = Assert.Single(samples, sample => sample.OnGround == 1);
            Assert.Equal((EntityStatus.Normal, (1100.0625, 678.25, 272d)), (landed.Status, landed.Position));
            Assert.Equal((272d, 272d, 0d), (landed.Terrain, landed.Floor, landed.Velocity.Z));
            Assert.Equal(16, groundChecks.Length);
            Assert.All(groundChecks[..^1], step => Assert.Equal(0, step.Result));
            var groundCheck = groundChecks[^1];
            Assert.Equal((landed.Frame - 1, 1, 1), (groundCheck.Instruction.Frame, groundCheck.Result, groundCheck.Matches));
            Assert.Equal(new[] { 0x8d, 0x04, 0x59, 0xff },
                relay.Where(step => step.Instruction.Frame == groundCheck.Instruction.Frame).Select(step => step.Instruction.Opcode));
            Assert.Equal((EndPc, EventTraceKind.End, 1), (relay[^1].Instruction.Pc, relay[^1].Instruction.Kind, relay[^1].Result));
            Assert.Equal(arc.Frame, landed.Frame);
            return timing;
        }

        int collection = samples.FindIndex(sample => sample.Herbs > samples[0].Herbs);
        Assert.True(collection > 0, "The airborne herb did not enter the inventory.");
        var beforeCollection = samples[collection - 1];
        var collected = samples[collection];
        output.WriteLine($"Before collection: {beforeCollection}.");
        output.WriteLine($"Collection: {collected}.");
        output.WriteLine($"Record 2 last sample: {samples[^1]}.");
        output.WriteLine($"Collision or carry logged: {samples.Any(sample => sample.HeroContact)}; "
            + $"PV range: {samples.Min(sample => sample.Health)} to {samples.Max(sample => sample.Health)}; "
            + $"herb count range: {samples.Min(sample => sample.Herbs)} to {samples.Max(sample => sample.Herbs)}.");

        Assert.Equal(14, groundChecks.Length);
        output.WriteLine($"Last ground check at frame {groundChecks[^1].Instruction.Frame}: "
            + $"{groundChecks[^1].Matches} matching children, {groundChecks[^1].Grass}.");
        Assert.All(groundChecks, step => Assert.Equal(0, step.Result));
        Assert.Contains(groundChecks, step => step.Matches == 1 && step.Grass.Present && step.Grass.Position.Z > step.Grass.Terrain);
        Assert.Equal((753, 0), (groundChecks[^1].Instruction.Frame, groundChecks[^1].Matches));
        Assert.Equal(groundChecks.Select(step => step.Instruction.Frame),
            relay.Where(step => step.Instruction is { Pc: 654, Opcode: 0x04 }).Select(step => step.Instruction.Frame));
        Assert.Equal((753, 651, 0, 0), (relay[^1].Instruction.Frame, relay[^1].Instruction.Pc, relay[^1].Instruction.Opcode, relay[^1].Result));
        Assert.DoesNotContain(relay, step => step.Instruction.Pc is RestPc or EndPc);

        Assert.Equal((0, 1), (beforeCollection.Herbs, collected.Herbs));
        Assert.True(beforeCollection.PickupOverlap);
        Assert.Equal(304, collected.Frame);
        Assert.True(collected.DialogueOpen);
        Assert.Equal(0, collected.OnGround);
        Assert.True(collected.Position.Z > collected.Terrain && collected.Position.Z > collected.Floor && collected.Velocity.Z < 0);
        Assert.All(samples, sample => Assert.Equal(10, sample.Health));
        Assert.DoesNotContain(samples, sample => sample.HeroContact || sample.OnGround != 0 || !sample.ParentIsRock);
        Assert.Equal(754, arc.Frame);
        Assert.Equal(EntityStatus.Destroyed, samples[^1].Status);
        Assert.False(samples[^1].DialogueOpen);
        Assert.Null(arc.EntityByRecord(Grass));
        Assert.Empty(EntitySearchService.GetMatchingEntitiesBySearchType(rock, 0x89, arc.Entities));
        return timing;
    }

    private void RetreatNorth(ArcRun arc)
    {
        var field = arc.Proxy.CollisionField;
        Assert.NotNull(field);
        foreach (int row in new[] { 41, 42 })
        {
            foreach (int column in new[] { 44, 45 })
            {
                var center = new Vector3(column * 24 + 12, row * 16 + 8, Z);
                Assert.True(field.TryReadBinaryCell(column, row, out int height, out int walkability));
                Assert.Equal((Z / 16, 0, 0), (height, walkability, field.SampleGroundProperty(center)));
                Assert.True(field.TrySampleGround(center, 0, out var sample) && sample.IsWalkable && sample.GroundHeight == Z);
            }
        }

        var hero = arc.Hero;
        var start = Position(hero);
        arc.HoldDirections(PadState.Up);
        for (int tick = 0; tick < 30; tick++)
        {
            arc.OneFrame();
            Assert.True(hero.IsOnGround == 1 && hero.TerrainHeight == Z << 16 && hero.PosZ == Z << 16,
                $"North retreat left the flat strip at frame {arc.Frame}: hero {Position(hero)}, terrain {Pixels(hero.TerrainHeight)}.");
        }

        arc.ReleaseDirections();
        output.WriteLine($"North retreat at frame {arc.Frame}: hero {start} -> {Position(hero)}, cell ({hero.PosX / (24 << 16)}, {hero.PosY / (16 << 16)}).");
        Assert.Equal((1086.09375, 662.9375, 256d), Position(hero));
    }

    private sealed record PanelSite(int Record, int Program, int Pc, int Operand,
        (int X, int Y, int Z) Position, (int X, int Y, int Z) Approach, (int X, int Y, int Z) Contact,
        uint ApproachDirection = PadState.Up);
    private sealed record RelayTiming(int Release, int Explosion, int Detection, int Birth, int FirstCheck, int Checks, int Stop);
    private sealed record Visit(ArcInstruction[] Trace, FrameState[] Frames, PanelTake[] Takes, int FalseChecks);
    private sealed record PanelTake((int Opened, int Closed, int ControlReturned) Timing,
        (double X, double Y, double Z) Contact, (double X, double Y, double Z) PanelPosition, uint Direction, uint MenuControl, string? Page);
    private sealed record FrameState(int Frame, uint Control, bool DialogueOpen, int Health, int Herbs,
        (double X, double Y, double Z) Hero, uint HeroDirection, int? Contact, int? Latch, int RockResult, BombState? Bomb, GrassState? Grass);
    private sealed record BombState((double X, double Y, double Z) Position, EntityStatus Status, int Fuse,
        (int X, int Y, int Z) HitBox, (int Width, int Depth, int Height) HitBoxSize);

    private sealed record GrassState(int Frame, EntityStatus Status, bool Present, bool ParentIsRock,
        (double X, double Y, double Z) Position, (double X, double Y, double Z) Velocity, double VerticalForce,
        double Terrain, double Floor, double CollisionHeight, int OnGround, bool HeroContact, bool PickupOverlap, double PickupYGap,
        bool DialogueOpen, int Health, int Herbs);

    private static GrassState ReadGrass(ArcRun arc, EntityScriptProxy rock, EntityScriptProxy grass) =>
        new(arc.Frame, grass.Status, ReferenceEquals(grass, arc.EntityByRecord(Grass)), ReferenceEquals(grass.ParentEntity, rock.LogicContextEntity),
            Position(grass), (Pixels(grass.FinalForceX), Pixels(grass.FinalForceY), Pixels(grass.FinalForceZ)), Pixels(grass.ForceZ),
            Pixels(grass.TerrainHeight), Pixels(grass.FloorHeight), Pixels(grass.CollisionHeight), grass.IsOnGround,
            ReferenceEquals(arc.Hero.XCollisionEntity, grass) || ReferenceEquals(grass.XCollisionEntity, arc.Hero)
            || ReferenceEquals(arc.Hero.TouchingEntity, grass.LogicContextEntity) || ReferenceEquals(grass.TouchingEntity, arc.HeroEntity)
            || ReferenceEquals(arc.Hero.CarriedEntity, grass.LogicContextEntity),
            HitPass.AxisOverlaps(grass.ModdedPosX, grass.Width, arc.Hero.ModdedPosX, arc.Hero.Width)
            && HitPass.AxisOverlaps(grass.ModdedPosY, grass.Height, arc.Hero.ModdedPosY, arc.Hero.Height)
            && HitPass.AxisOverlaps(grass.ModdedPosZ, grass.Depth, arc.Hero.ModdedPosZ, arc.Hero.Depth),
            Pixels(Math.Max(grass.ModdedPosY - (arc.Hero.ModdedPosY + arc.Hero.Height),
                arc.Hero.ModdedPosY - (grass.ModdedPosY + grass.Height))),
            DialogueDirector.Instance.IsOpen, ArcRun.State.PlayerStats.Hp, PlayerManager.GetNumberOfItem(ArcRun.State, GrassItem));

    private static double Pixels(int fixedPoint) => fixedPoint / 65536d;

    private static string Box(EntityScriptProxy entity) =>
        $"box ({Pixels(entity.HitBoxX)}, {Pixels(entity.HitBoxY)}, {Pixels(entity.HitBoxZ)}) "
        + $"size ({Pixels(entity.CollisionWidth)}, {Pixels(entity.CollisionDepth)}, {Pixels(entity.CollisionHeight)})";

    private static (double X, double Y, double Z) Position(EntityScriptProxy entity) =>
        (Pixels(entity.PosX), Pixels(entity.PosY), Pixels(entity.PosZ));
}
