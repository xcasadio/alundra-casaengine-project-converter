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
using Xunit;
using Xunit.Abstractions;
using Control = Alundra.Session.GameState.PlayerControlBits;

namespace Alundra.Tests.Arcs;

[Collection(MusicPlayerSingletonCollection.Name)]
public sealed class Overworld9SignQualificationTests(ITestOutputHelper output)
{
    private const int B = ScriptHelper.ProgramBMap, C = ScriptHelper.ProgramCTick, F = ScriptHelper.ProgramFInteract;
    private const int Rock = 22, Heart = 23, RockProgram = 150;
    private const int MapB = 64, RockC = 96, SetFlags = 98, Predicate = 102, Birth = 121, Impulse = 135, Land = 140, End = 148;
    private const int MapProgram = 129;
    private const int LaunchX = 794, LaunchY = 584, LaunchZ = 48;
    private const string Panel6DispatchExpectation = "ALUNDRA_MAP9_PANEL6_EXPECT_NATIVE";
    private static readonly SignSite Panel4 = new(4, 129, 152, 0x1d, (732, 472, 48), (724, 490, 48), NorthRetreatTicks: 28);
    private static readonly SignSite Panel5 = new(5, 130, 156, 0x1c, (300, 760, 48), (304, 778, 48), NorthRetreatTicks: 30);
    private static readonly SignSite Panel6 = new(6, 131, 160, 0x1e, (924, 232, 48), (924, 250, 48), NorthRetreatTicks: 30);

    [Fact]
    public void Map9NativeSignMatchesLegacyAroundTheHeartRelayAndOnRevisit() =>
        AssertDispatchMatchesLegacy(Panel4);

    [Fact]
    public void Map9NativePanel5MatchesLegacyAroundTheHeartRelayAndOnRevisit() =>
        AssertDispatchMatchesLegacy(Panel5);

    [Fact]
    public void Map9Panel6MatchesTheExpectedDispatchAroundTheHeartRelayAndOnRevisit()
    {
        bool expectNative = Environment.GetEnvironmentVariable(Panel6DispatchExpectation) switch
        {
            null or "0" => false,
            "1" => true,
            var value => throw new InvalidOperationException($"{Panel6DispatchExpectation} must be 0 or 1, not '{value}'."),
        };
        var export = DialogueTestAssets.FindExportRoot();
        var page = ReadSignPage(export, Panel6);
        var visits = RunVisits(export, Panel6, page, expectNative);
        Assert.Equal(new[] { ("detection", 318), ("birth", 343), ("landing", 371) }, visits.First.Relay
            .Where(step => step.Step is "detection" or "birth" or "landing")
            .Select(step => (step.Step, step.Frame)));
        Assert.Equal(371, visits.First.Trace.First(step => step is { Slot: C, ProgramStart: RockC, Pc: End, Opcode: 0xff }).Frame);
        output.WriteLine($"map9-panel6-first={VisitDigest(visits.First)}");
        output.WriteLine($"map9-panel6-revisit={VisitDigest(visits.Revisit)}");
    }

    private void AssertDispatchMatchesLegacy(SignSite site)
    {
        var export = DialogueTestAssets.FindExportRoot();
        var page = ReadSignPage(export, site);
        var legacy = RunVisits(export, site, page, expectNative: false, dispatchEnabled: false);
        var native = RunVisits(export, site, page, expectNative: true);
        AssertSameVisit(legacy.First, native.First);
        AssertSameVisit(legacy.Revisit, native.Revisit);
    }

    private static string ReadSignPage(string export, SignSite site)
    {
        var (document, _) = DialogueTestAssets.LoadExportedMap(export, 9);
        Assert.Equal(MapB, document.EventCodesBTable[MapProgram & 0x7f]);
        Assert.Equal(RockC, document.EventCodesCTable[RockProgram & 0x7f]);
        Assert.Equal(new[] { 0x62, 0x80, 0, 1 }, document.Codes[SetFlags..Predicate]);
        Assert.Equal(new[] { 0x95, 34, 36, 3, 3, 3, 2, 8, 8, 3 }, document.Codes[Predicate..(Predicate + 10)]);
        Assert.Equal(new[] { 0x8b, 0x80, Heart, 0, 0, 0, 0, 0, 0 }, document.Codes[Birth..(Birth + 9)]);
        Assert.Equal(site.Pc, document.EventCodesFTable[site.Program & 0x7f]);
        Assert.Equal(new[] { 0x0d, site.Operand, 0, 0xff }, document.Codes[site.Pc..(site.Pc + 4)]);
        var shared = Path.Combine(export, "Dialogues", "Shared");
        var node = $"Shared_S{site.Operand:000}";
        Assert.Contains($"title: {node}", File.ReadLines(shared + ".yarn"));
        var asset = DialogueTestAssets.LoadFromDisk(shared + ".dialogue");
        Assert.Contains(node, global::Yarn.Program.Parser.ParseFrom(asset.ProgramBytes).Nodes.Keys);
        Assert.True(asset.TryGetLineText($"line:{node}_p0", out var rawPage));
        return DialogueCapturePresenter.ToFont3Text(YarnLineTextParser.Parse(rawPage));
    }

    private (Visit First, Visit Revisit) RunVisits(string export, SignSite site, string page, bool expectNative, bool dispatchEnabled = true)
    {
        Visit first;
        using (var arc = Enter(export, site, dispatchEnabled, out var frames))
        {
            var sign = FindSign(arc, site);
            var before = OpenSign(arc, sign, site, page, expectNative);
            AssertWaiting(arc);
            var relay = new List<RelayObservation>();
            var child = ReplayBomb(arc, site.NorthRetreatTicks, relay);
            Assert.Same(sign, FindSign(arc, site));
            var after = OpenSign(arc, sign, site, page, expectNative);
            Assert.Same(child, arc.EntityByRecord(Heart));
            Assert.Equal(EntityStatus.Normal, child.Status);
            first = CaptureVisit(arc, site, [before, after], frames, relay, falseChecks: 0, expectNative);
        }

        using var revisit = Enter(export, site, dispatchEnabled, out var revisitFrames);
        var reopened = OpenSign(revisit, FindSign(revisit, site), site, page, expectNative);
        var direction = first.Takes[0].DirectionAtContact;
        Assert.All(first.Takes.Append(reopened), take => Assert.Equal(direction, take.DirectionAtContact));
        AssertWaiting(revisit);
        var rock = Assert.IsType<EntityScriptProxy>(revisit.EntityByRecord(Rock));
        int checks = 0;
        revisit.OnInstruction = t =>
        {
            if (t is { Slot: C, ProgramStart: RockC, Pc: Predicate })
            {
                checks++;
                Assert.Equal(0, rock.EventProgramState.Result);
            }
        };
        BombRelayPad.FaceEast(revisit, LaunchX, LaunchY, LaunchZ);
        for (int tick = 0; tick < 400; tick++)
        {
            revisit.OneFrame();
        }

        Assert.True(checks > 0);
        AssertWaiting(revisit);
        Assert.DoesNotContain(revisit.Entities, e => e.SpriteType == 2);
        output.WriteLine($"Negative visit: {checks} false checks and no birth.");
        return (first, CaptureVisit(revisit, site, [reopened], revisitFrames, [], checks, expectNative));
    }

    private EntityScriptProxy ReplayBomb(ArcRun arc, int northRetreatTicks, List<RelayObservation> observations)
    {
        var rock = Assert.IsType<EntityScriptProxy>(arc.EntityByRecord(Rock));
        Assert.Equal(25, rock.SpriteType);
        Assert.Equal(RockProgram, rock.ProgramIndexes[C]);
        var health = ArcRun.State.PlayerStats.Hp;
        EntityScriptProxy? bomb = null;
        EntityScriptProxy? child = null;
        int detected = -1;
        int landed = -1;
        void Observe(string step, int frame) =>
            observations.Add(new RelayObservation(step, frame, Pose(arc.Hero)!, Pose(bomb), Pose(child),
                rock.EventProgramState.Result, CameraSway.Instance.Flag, ArcRun.State.PlayerStats.Hp));

        arc.OnInstruction = t =>
        {
            if (t is not { Slot: C, ProgramStart: RockC })
            {
                return;
            }

            if (t is { Pc: Predicate, Opcode: 0x95 } && rock.EventProgramState.Result != 0)
            {
                Assert.Equal(-1, detected);
                detected = t.Frame;
                Assert.NotNull(bomb);
                Assert.Equal(EntityStatus.Deactivated, bomb.Status);
                Assert.Equal(new[] { 0x62, 0x95 }, arc.Trace
                    .Where(step => step.Frame == t.Frame && step.Slot == C && step.ProgramStart == RockC && step.Pc is SetFlags or Predicate)
                    .Select(step => step.Opcode));
                Assert.True(HitOpcodes.AnyAttackerInRectangle([bomb], null, 0x808, 3,
                    816 << 16, 576 << 16, 48 << 16, 72 << 16, 48 << 16));
                Observe("detection", t.Frame);
                output.WriteLine($"Detection at frame {detected}: bomb {Position(bomb)}, hit box {HitBox(bomb)}.");
            }
            else if (t is { Pc: Birth, Opcode: 0x8b })
            {
                Assert.True(detected >= 0 && t.Frame > detected);
                Assert.Null(child);
                child = Assert.IsType<EntityScriptProxy>(arc.EntityByRecord(Heart));
                Assert.Equal(115, child.SpriteType);
                Assert.Same(rock.LogicContextEntity, child.ParentEntity);
                Assert.True(child.JoinsBirthTick);
                Assert.NotNull(child.RenderProjection);
                Assert.Equal(Position(rock), Position(child));
                Assert.Equal(0, child.ProgramIndexes[F]);
                Observe("birth", t.Frame);
                output.WriteLine($"Birth at frame {t.Frame}: record {Heart} at {Position(child)}.");
            }
            else if (t is { Pc: Land, Opcode: 0x8d } && rock.EventProgramState.Result != 0)
            {
                Assert.NotNull(child);
                Assert.True(child.PosZ <= child.TerrainHeight + 1);
                landed = t.Frame;
                Observe("landing", t.Frame);
                output.WriteLine($"Ground check succeeds at frame {landed}: record {Heart} at {Position(child)}.");
            }
            else if (t.Opcode is 0x8e or 0x8f or 0x5b or 0x5e or 0x59 or 0xff)
            {
                Observe($"C@{t.Pc}", t.Frame);
            }
        };

        var launched = BombRelayPad.ThrowEast(arc, LaunchX, LaunchY, LaunchZ, held =>
        {
            bomb = held;
            Assert.Equal(LaunchZ, Position(arc.Hero).Z);
            Observe("held", arc.Frame);
        });
        bomb = launched.Bomb;
        Observe("release", arc.Frame);
        var release = Position(bomb);
        var startRetreat = Position(arc.Hero);
        var flags = arc.Trace.First(t => t is { Slot: C, ProgramStart: RockC, Pc: SetFlags, Opcode: 0x62 });
        var firstCheck = arc.Trace.First(t => t is { Slot: C, ProgramStart: RockC, Pc: Predicate, Opcode: 0x95 });
        Assert.True(flags.Frame <= firstCheck.Frame);
        output.WriteLine($"C:150 flags at frame {flags.Frame}; first predicate at {firstCheck.Frame}; released at {release}.");
        BombRelayPad.Walk(arc, PadState.Left, 60);
        var west = Position(arc.Hero);
        Assert.True(west.X < startRetreat.X, $"The west retreat was blocked from {startRetreat} to {west}.");
        Assert.Equal((LaunchY, LaunchZ), (west.Y, west.Z));
        Observe("west retreat", arc.Frame);
        BombRelayPad.Walk(arc, PadState.Up, northRetreatTicks);
        var retreated = Position(arc.Hero);
        Assert.True(retreated.Y < west.Y, $"The north retreat was blocked from {west} to {retreated}.");
        Assert.Equal(LaunchZ, retreated.Z);
        Observe("north retreat", arc.Frame);
        output.WriteLine($"Hero retreats from {startRetreat} through {west} to {retreated} before the explosion.");
        arc.RunUntil(() => bomb.Status != EntityStatus.Normal, "the natural fuse expires");
        Assert.Equal(EntityStatus.Deactivated, bomb.Status);
        Assert.Equal(-1, BombAi.Fuse(bomb));
        var explosion = Position(bomb);
        Assert.True(explosion.X > release.X);
        Observe("fuse", arc.Frame);
        output.WriteLine($"Bomb fuse expired at {explosion}, frame {arc.Frame}.");
        arc.RunUntil(() => child != null || !arc.Entities.Contains(bomb), "birth or end of the explosion");
        Assert.True(detected >= 0, $"C:150 did not detect the bomb released at {release} and exploded at {explosion}.");
        Assert.NotNull(child);
        arc.RunUntil(() => arc.Has(C, Impulse, 0x5e), "the newborn receives its upward impulse");
        Assert.Equal(1u, child.TargetAnimationId);
        Assert.True(child.ForceZ > 0);
        arc.RunUntil(() => arc.Has(C, End, 0xff), "the heart lands and the rock program ends");
        arc.OnInstruction = null;
        Assert.True(landed > detected);
        Assert.Equal(new[] { 0x8e, 0x8f, 0x8b, 0x5b, 0x5e, 0x59, 0xff }, arc.Trace
            .Where(t => t.Slot == C && t.ProgramStart == RockC && t.Opcode is 0x8e or 0x8f or 0x8b or 0x5b or 0x5e or 0x59 or 0xff)
            .Select(t => t.Opcode));
        output.WriteLine($"C:150 ends at frame {arc.Trace.Last(t => t is { Slot: C, ProgramStart: RockC, Pc: End }).Frame}; "
            + $"hero {Position(arc.Hero)}, HP {health} -> {ArcRun.State.PlayerStats.Hp}, heart status {child.Status}.");
        Assert.Same(child, Assert.Single(arc.Entities, e => e.EntityRefId == Heart));
        Assert.Equal(EntityStatus.Normal, child.Status);
        Assert.Equal(0u, child.TargetAnimationId);
        Assert.Equal(health - 1, ArcRun.State.PlayerStats.Hp);
        Assert.DoesNotContain(arc.Trace, t => t.Slot == F && t.Frame >= launched.ThrowFrame);
        return child;
    }

    private static void AssertWaiting(ArcRun arc)
    {
        var rock = Assert.IsType<EntityScriptProxy>(arc.EntityByRecord(Rock));
        Assert.True(arc.Has(C, Predicate, 0x95));
        Assert.Equal(0, rock.EventProgramState.Result);
        Assert.False(arc.Has(C, Birth, 0x8b));
        Assert.Null(arc.EntityByRecord(Heart));
    }

    private SignTake OpenSign(ArcRun arc, EntityScriptProxy sign, SignSite site, string page, bool expectNative)
    {
        Assert.Equal(0u, ArcRun.State.PlayerControlFlags);
        arc.PlaceHero(site.Approach.X, site.Approach.Y, site.Approach.Z);
        int blocks = arc.Hero.EntityBlockCount;
        int start = arc.Frame;
        Assert.NotSame(sign, arc.Hero.XCollisionEntity);
        arc.HoldDirections(PadState.Up);
        for (int tick = 0; tick < 30 && !ReferenceEquals(arc.Hero.XCollisionEntity, sign); tick++)
        {
            arc.OneFrame();
        }

        arc.ReleaseDirections();
        var contact = Position(arc.Hero);
        Assert.True(ReferenceEquals(sign, arc.Hero.XCollisionEntity),
            $"Expected contact with record {site.Record} at {Position(sign)} from {site.Approach}; "
            + $"hero {contact}, contact {arc.Hero.XCollisionEntity?.EntityRefId}, blocked ticks {arc.Hero.EntityBlockCount - blocks}.");
        Assert.True(contact.Y < site.Approach.Y);
        Assert.True(arc.Hero.EntityBlockCount > blocks);
        var director = DialogueDirector.Instance;
        long serial = director.OpenSerial;
        uint direction = sign.TargetDirection;
        int frame = arc.Frame;
        var contactPose = Pose(arc.Hero)!;
        arc.Press(PadState.Square);
        Assert.Same(sign, ArcRun.State.InteractLatchEntity);
        Assert.Equal(F, sign.MapEventProgramId);
        Assert.Null(sign.LogicEntity);
        Assert.Equal(expectNative ? [] : [(site.Pc, site.Pc, 0x0d), (site.Pc, site.Pc + 3, 0xff)],
            arc.Trace.Where(t => t.Frame == frame && t.Slot == F).Select(t => (t.ProgramStart, t.Pc, t.Opcode)));
        Assert.Equal(direction, sign.TargetDirection);
        Assert.Equal(serial + 1, director.OpenSerial);
        uint menuControl = ArcRun.State.PlayerControlFlags;
        Assert.Equal(Control.MenuOpen, menuControl);
        var openedPage = director.CurrentLineForTests?.Text;
        Assert.NotNull(openedPage);
        Assert.Equal(page, openedPage);
        arc.RunUntilPressingTheButtonOnEveryDialogueFrame(() => !director.IsOpen, "the sign closes from the pad");
        int closed = arc.Frame;
        arc.OneFrame();
        Assert.False(director.IsOpen);
        Assert.Equal(serial + 1, director.OpenSerial);
        Assert.Equal(direction, sign.TargetDirection);
        Assert.Equal(0u, ArcRun.State.PlayerControlFlags);
        output.WriteLine($"Sign {site.Record}: contact {contact}, selected at frame {frame} after {frame - start} north ticks, "
            + $"closed by {closed}, control checked at {arc.Frame}, direction {direction}.");
        return new SignTake(frame, closed, frame - start, sign.EntityRefId, contactPose, Pose(sign)!, direction, menuControl, openedPage);
    }

    private static EntityScriptProxy FindSign(ArcRun arc, SignSite site)
    {
        var sign = Assert.IsType<EntityScriptProxy>(arc.EntityByRecord(site.Record));
        Assert.Equal(254, sign.SpriteType);
        Assert.Equal(site.Program, sign.ProgramIndexes[F]);
        Assert.Equal(site.Position, Position(sign));
        Assert.NotNull(sign.RenderProjection);
        return sign;
    }

    private static Visit CaptureVisit(ArcRun arc, SignSite site, SignTake[] takes, List<FrameState> frames, List<RelayObservation> relay,
        int falseChecks, bool expectNative)
    {
        Assert.Empty(arc.SkippedOrExceeded);
        Assert.Contains(arc.Trace, t => t is { Slot: B, ProgramStart: MapB, Pc: MapB, Opcode: 0x55 });
        Assert.Equal(expectNative ? 0 : 2 * takes.Length, arc.Trace.Count(t => t.Slot == F));
        bool IsSignTake(ArcInstruction t) => t.Slot == F && t.ProgramStart == site.Pc && takes.Any(take => take.Frame == t.Frame);
        return new Visit(arc.Trace.Where(t => !IsSignTake(t)).ToArray(), takes, frames.ToArray(), relay.ToArray(), falseChecks);
    }

    private static void AssertSameVisit(Visit legacy, Visit native)
    {
        Assert.Equal(legacy.Trace, native.Trace);
        Assert.Equal(legacy.Takes, native.Takes);
        Assert.Equal(legacy.Frames, native.Frames);
        Assert.Equal(legacy.Relay, native.Relay);
        Assert.Equal(legacy.FalseChecks, native.FalseChecks);
    }

    private static string VisitDigest(Visit visit) =>
        Convert.ToHexString(SHA256.HashData(JsonSerializer.SerializeToUtf8Bytes(visit, new JsonSerializerOptions { IncludeFields = true })));

    private sealed record SignSite(int Record, int Program, int Pc, int Operand, (int X, int Y, int Z) Position,
        (int X, int Y, int Z) Approach, int NorthRetreatTicks);
    private sealed record Visit(ArcInstruction[] Trace, SignTake[] Takes, FrameState[] Frames, RelayObservation[] Relay, int FalseChecks);
    private sealed record SignTake(int Frame, int Closed, int ApproachTicks, int Owner, ActorPose Contact, ActorPose Sign,
        uint DirectionAtContact, uint MenuControl, string Page);
    private sealed record FrameState(int Frame, uint Control, bool DialogueOpen, int Health);
    private sealed record RelayObservation(string Step, int Frame, ActorPose Hero, ActorPose? Bomb, ActorPose? Heart,
        int Result, int Sway, int Health);
    private sealed record ActorPose(int X, int Y, int Z, uint Direction, uint Animation, EntityStatus Status,
        uint Flags, int ForceZ, int Terrain, (int X, int Y, int Z) HitBox);

    private static ActorPose? Pose(EntityScriptProxy? actor) => actor == null ? null : new ActorPose(
        actor.PosX, actor.PosY, actor.PosZ, actor.TargetDirection, actor.TargetAnimationId, actor.Status,
        actor.Flags, actor.ForceZ, actor.TerrainHeight, (actor.HitBoxX, actor.HitBoxY, actor.HitBoxZ));

    private static (int X, int Y, int Z) Position(EntityScriptProxy entity) =>
        (entity.PosX >> 16, entity.PosY >> 16, entity.PosZ >> 16);

    private static (int X, int Y, int Z) HitBox(EntityScriptProxy entity) =>
        (entity.HitBoxX >> 16, entity.HitBoxY >> 16, entity.HitBoxZ >> 16);

    private static ArcRun Enter(string export, SignSite site, bool native, out List<FrameState> frames)
    {
        CameraSway.Instance.ResetForTests();
        var arc = new ArcRun(new ArcSpec("Overworld9-Sign", "Overworld", "Overworld 2,0-9", [],
            0, 0, 0, 1800, RealController: true, Prefabs: true,
            Arrival: new ArcArrival(LaunchX << 16, LaunchY << 16, LaunchZ << 16, GameState.ResetAnimationId, 0)),
            beforeInitialize: world =>
                world.Game!.AssetContentManager.RegisterAssetLoader(typeof(TileSetData), new AssetLoader<TileSetData>()),
            exportRoot: export);
        arc.ConfigureImmediateDialogueDispatch(native);
        var panel4 = site == Panel5 ? FindSign(arc, Panel4) : null;
        var captured = new List<FrameState>();
        arc.OnFrame = () =>
        {
            if (panel4 is not null)
            {
                Assert.NotSame(panel4, arc.Hero.XCollisionEntity);
                Assert.NotSame(panel4, ArcRun.State.InteractLatchEntity);
            }

            captured.Add(new FrameState(arc.Frame, ArcRun.State.PlayerControlFlags,
                DialogueDirector.Instance.IsOpen, ArcRun.State.PlayerStats.Hp));
        };
        frames = captured;
        return arc;
    }
}
