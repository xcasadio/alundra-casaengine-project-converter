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
public sealed class CoastSignQualificationTests(ITestOutputHelper output)
{
    private const int B = ScriptHelper.ProgramBMap, C = ScriptHelper.ProgramCTick, F = ScriptHelper.ProgramFInteract;
    private const int Rock = 8, Gildas = 9, RockProgram = 136, MapProgram = 129;
    private const int MapB = 36, RockC = 160, Predicate = 162, Birth = 181, Impulse = 195, Land = 200, End = 208;
    private const int LaunchX = 390, LaunchY = 520, LaunchZ = 96;
    private static readonly SignSite West = new(0, 129, 212, 34, -11, 30, Native: true);
    private static readonly SignSite East = new(1, 130, 216, 19, 4, 18, Native: false);

    [Fact]
    public void Map407NativeWestSignMatchesLegacyAroundTheBombRelayAndOnRevisit()
    {
        var export = DialogueTestAssets.FindExportRoot();
        var page = ReadSignPage(export, West);

        var legacy = RunVisits(export, West, page, dispatchEnabled: false);
        var native = RunVisits(export, West, page, dispatchEnabled: true);
        AssertSameVisit(legacy.First, native.First);
        AssertSameVisit(legacy.Revisit, native.Revisit);
    }

    [Fact]
    public void Map407EastSignMatchesTheExpectedDispatchAroundTheBombRelayAndOnRevisit()
    {
        bool expectNative = Environment.GetEnvironmentVariable("ALUNDRA_MAP407_EAST_EXPECT_NATIVE") switch
        {
            null or "0" => false,
            "1" => true,
            var value => throw new InvalidOperationException($"ALUNDRA_MAP407_EAST_EXPECT_NATIVE must be 0 or 1, not '{value}'."),
        };
        var export = DialogueTestAssets.FindExportRoot();
        var page = ReadSignPage(export, East);
        var visits = RunVisits(export, East with { Native = expectNative }, page, dispatchEnabled: true);
        var direction = visits.First.Takes[0].DirectionAtContact;
        Assert.All(visits.First.Takes.Concat(visits.Revisit.Takes), take => Assert.Equal(direction, take.DirectionAtContact));
        output.WriteLine($"map407-east-first={VisitDigest(visits.First)}");
        output.WriteLine($"map407-east-revisit={VisitDigest(visits.Revisit)}");
    }

    private static string ReadSignPage(string export, SignSite site)
    {
        var (document, _) = DialogueTestAssets.LoadExportedMap(export, 407);
        Assert.Equal(MapB, document.EventCodesBTable[MapProgram & 0x7f]);
        Assert.Equal(RockC, document.EventCodesCTable[RockProgram & 0x7f]);
        Assert.Equal(site.Pc, document.EventCodesFTable[site.Program & 0x7f]);
        Assert.Equal(new[] { 0x95, 18, 32, 6, 5, 3, 2, 8, 8, 3 }, document.Codes[Predicate..(Predicate + 10)]);
        Assert.Equal(new[] { 0x8b, 0x80, Gildas, 0, 0, 0, 0, 0, 0 }, document.Codes[Birth..(Birth + 9)]);
        Assert.Equal(new[] { 0x0d, site.Operand, 0, 0xff }, document.Codes[site.Pc..(site.Pc + 4)]);
        var shared = Path.Combine(export, "Dialogues", "Shared");
        var node = $"Shared_S{site.Operand:000}";
        Assert.Contains($"title: {node}", File.ReadLines(shared + ".yarn"));
        var asset = DialogueTestAssets.LoadFromDisk(shared + ".dialogue");
        Assert.Contains(node, global::Yarn.Program.Parser.ParseFrom(asset.ProgramBytes).Nodes.Keys);
        Assert.True(asset.TryGetLineText($"line:{node}_p0", out var rawPage));
        return DialogueCapturePresenter.ToFont3Text(YarnLineTextParser.Parse(rawPage));
    }

    private (Visit First, Visit Revisit) RunVisits(string export, SignSite site, string page, bool dispatchEnabled)
    {
        bool expectNative = dispatchEnabled && site.Native;
        Visit first;
        using (var arc = Enter(export, dispatchEnabled, out var frames))
        {
            var sign = FindSign(arc, site);
            var before = OpenSign(arc, sign, site, expectNative);
            Assert.Equal(page, before.Page);
            AssertWaiting(arc);
            var relay = new List<RelayObservation>();
            var child = ReplayBomb(arc, relay);
            Assert.Same(sign, FindSign(arc, site));
            var after = OpenSign(arc, sign, site, expectNative);
            Assert.Equal(page, after.Page);
            Assert.Same(child, arc.EntityByRecord(Gildas));
            first = CaptureVisit(arc, site, [before, after], frames, relay, falseChecks: 0);
        }

        using var revisit = Enter(export, dispatchEnabled, out var revisitFrames);
        var reopened = OpenSign(revisit, FindSign(revisit, site), site, expectNative);
        Assert.Equal(page, reopened.Page);
        AssertWaiting(revisit);
        var waitingRock = Assert.IsType<EntityScriptProxy>(revisit.EntityByRecord(Rock));
        int checks = 0;
        revisit.OnInstruction = t =>
        {
            if (t is { Slot: C, ProgramStart: RockC, Pc: Predicate })
            {
                checks++;
                Assert.Equal(0, waitingRock.EventProgramState.Result);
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
        return (first, CaptureVisit(revisit, site, [reopened], revisitFrames, [], checks));
    }

    private EntityScriptProxy ReplayBomb(ArcRun arc, List<RelayObservation> observations)
    {
        var rock = Assert.IsType<EntityScriptProxy>(arc.EntityByRecord(Rock));
        int money = ArcRun.State.PlayerStats.Money;
        EntityScriptProxy? child = null;
        EntityScriptProxy? bomb = null;
        int detected = -1;
        int landed = -1;
        void Observe(string step, int frame) =>
            observations.Add(new RelayObservation(step, frame, Pose(arc.Hero)!, Pose(bomb), Pose(child),
                rock.EventProgramState.Result, CameraSway.Instance.Flag, ArcRun.State.PlayerStats.Money, ArcRun.State.PlayerControlFlags));

        arc.OnInstruction = t =>
        {
            if (t is not { Slot: C, ProgramStart: RockC })
            {
                return;
            }

            if (t.Pc == Predicate && rock.EventProgramState.Result != 0)
            {
                Assert.Equal(-1, detected);
                detected = t.Frame;
                Assert.NotNull(bomb);
                Assert.Equal(EntityStatus.Deactivated, bomb.Status);
                Assert.True(HitOpcodes.AnyAttackerInRectangle([bomb], null, 0x808, 3,
                    432 << 16, 512 << 16, 96 << 16, 120 << 16, 48 << 16));
                Observe("detection", t.Frame);
                output.WriteLine($"Detection at frame {detected}: bomb {Position(bomb)}, hit box "
                    + $"({bomb.HitBoxX >> 16}, {bomb.HitBoxY >> 16}, {bomb.HitBoxZ >> 16}).");
            }
            else if (t is { Pc: Birth, Opcode: 0x8b })
            {
                Assert.True(detected >= 0);
                Assert.Equal(detected + 25, t.Frame);
                Assert.Null(child);
                child = Assert.IsType<EntityScriptProxy>(arc.EntityByRecord(Gildas));
                Assert.Equal(100, child.SpriteType);
                Assert.Same(rock.LogicContextEntity, child.ParentEntity);
                Assert.True(child.JoinsBirthTick);
                Assert.NotNull(child.RenderProjection);
                Assert.Equal(Position(rock), Position(child));
                Assert.Equal(0, child.ProgramIndexes[F]);
                Observe("birth", t.Frame);
                output.WriteLine($"Birth at frame {t.Frame}: record {Gildas} at {Position(child)}.");
            }
            else if (t is { Pc: Land, Opcode: 0x8d } && rock.EventProgramState.Result != 0)
            {
                Assert.Equal(-1, landed);
                landed = t.Frame;
                Assert.NotNull(child);
                Assert.True(child.PosZ <= child.TerrainHeight + 1);
                Observe("landing", t.Frame);
                output.WriteLine($"Ground check succeeds at frame {landed}: record {Gildas} at {Position(child)}.");
            }
            else if (t.Opcode is 0x8e or 0x8f or 0x5b or 0x5e or 0x59 or 0xff)
            {
                Observe($"C@{t.Pc}", t.Frame);
            }
        };

        var launched = BombRelayPad.ThrowEast(arc, LaunchX, LaunchY, LaunchZ, held =>
        {
            bomb = held;
            Observe("held", arc.Frame);
        });
        bomb = launched.Bomb;
        Observe("released", arc.Frame);
        var release = Position(bomb);
        int throwerX = arc.Hero.PosX;
        BombRelayPad.Walk(arc, PadState.Left, 60);
        Assert.True(arc.Hero.PosX < throwerX);
        Observe("retreat", arc.Frame);
        output.WriteLine($"Hero retreats to {Position(arc.Hero)} before the explosion.");
        arc.RunUntil(() => bomb.Status != EntityStatus.Normal, "the natural fuse expires");
        var explosion = Position(bomb);
        Assert.Equal(EntityStatus.Deactivated, bomb.Status);
        Assert.Equal(-1, BombAi.Fuse(bomb));
        Assert.True(explosion.X > release.X);
        Observe("fuse", arc.Frame);
        output.WriteLine($"Bomb released at {release}, exploded at {explosion}.");

        arc.RunUntil(() => child != null || !arc.Entities.Contains(bomb), "birth or end of the explosion");
        Assert.True(detected >= 0, $"C:136 did not detect the bomb released at {release} and exploded at {explosion}.");
        arc.RunUntil(() => child != null, "C:136 creates record 9");
        arc.RunUntil(() => arc.Has(C, Impulse, 0x5e), "the newborn receives its upward impulse");
        Assert.Equal(1u, child!.TargetAnimationId);
        arc.RunUntil(() => arc.Has(C, End, 0xff), "the newborn lands and the rock program ends");
        arc.OnInstruction = null;

        Assert.True(landed > detected);
        Assert.Equal(new[] { 0x8e, 0x8f, 0x8b, 0x5b, 0x5e, 0x59, 0xff },
            arc.Trace.Where(t => t is { Slot: C, ProgramStart: RockC }
                && t.Opcode is 0x8e or 0x8f or 0x8b or 0x5b or 0x5e or 0x59 or 0xff).Select(t => t.Opcode));
        Assert.Same(child, Assert.Single(arc.Entities, e => e.EntityRefId == Gildas));
        Assert.Equal(EntityStatus.Normal, child.Status);
        Assert.Equal(0u, child.TargetAnimationId);
        Assert.Equal(money, ArcRun.State.PlayerStats.Money);
        Assert.DoesNotContain(arc.Trace, t => t.Slot == F && t.Frame >= launched.ThrowFrame);
        return child;
    }

    private static void AssertWaiting(ArcRun arc)
    {
        var rock = Assert.IsType<EntityScriptProxy>(arc.EntityByRecord(Rock));
        Assert.Equal(25, rock.SpriteType);
        Assert.Equal(RockProgram, rock.ProgramIndexes[C]);
        Assert.True(arc.Has(C, Predicate, 0x95));
        Assert.Equal(0, rock.EventProgramState.Result);
        Assert.False(arc.Has(C, Birth, 0x8b));
        Assert.Null(arc.EntityByRecord(Gildas));
    }

    private SignTake OpenSign(ArcRun arc, EntityScriptProxy sign, SignSite site, bool expectNative)
    {
        Assert.Equal(0u, ArcRun.State.PlayerControlFlags);
        var (x, y, z) = Position(sign);
        var start = (X: x + site.ApproachX, Y: y + site.ApproachY, Z: z);
        arc.PlaceHero(start.X, start.Y, start.Z);
        int blockedSteps = arc.Hero.EntityBlockCount;
        int startFrame = arc.Frame;
        Assert.NotSame(sign, arc.Hero.XCollisionEntity);
        arc.HoldDirections(PadState.Up);
        for (int tick = 0; tick < 30 && !ReferenceEquals(arc.Hero.XCollisionEntity, sign); tick++)
        {
            arc.OneFrame();
        }

        arc.ReleaseDirections();
        Assert.True(ReferenceEquals(sign, arc.Hero.XCollisionEntity),
            $"Expected contact with sign {site.Record} at {Position(sign)} from {start}; hero {Position(arc.Hero)}, contact {arc.Hero.XCollisionEntity?.EntityRefId}.");
        Assert.True(arc.Hero.EntityBlockCount > blockedSteps);
        var director = DialogueDirector.Instance;
        long serial = director.OpenSerial;
        uint direction = sign.TargetDirection;
        int frame = arc.Frame;
        var contactPosition = Position(arc.Hero);
        Assert.True(contactPosition.Y < start.Y);
        var contact = Pose(arc.Hero)!;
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
        var page = director.CurrentLineForTests?.Text;
        Assert.False(string.IsNullOrEmpty(page));
        arc.RunUntilPressingTheButtonOnEveryDialogueFrame(() => !director.IsOpen, $"sign {site.Record} closes from the pad");
        int closed = arc.Frame;
        arc.OneFrame();
        Assert.False(director.IsOpen);
        Assert.Equal(direction, sign.TargetDirection);
        Assert.Equal(serial + 1, director.OpenSerial);
        Assert.Equal(0u, ArcRun.State.PlayerControlFlags);
        output.WriteLine($"Sign {site.Record} at {Position(sign)}: contact {contactPosition} from {start}, "
            + $"selected at frame {frame} after {frame - startFrame} north ticks, closed by frame {closed}, "
            + $"control checked at {arc.Frame}, direction {direction}.");
        return new SignTake(frame, closed, frame - startFrame, sign.EntityRefId, contact, Pose(sign)!, direction, menuControl, page);
    }

    private static Visit CaptureVisit(ArcRun arc, SignSite site, SignTake[] takes, List<FrameState> frames,
        List<RelayObservation> relay, int falseChecks)
    {
        Assert.Empty(arc.SkippedOrExceeded);
        Assert.Contains(arc.Trace, t => t is { Slot: B, ProgramStart: MapB, Pc: MapB, Opcode: 0x37 });
        bool IsSignF(ArcInstruction t) => t.Slot == F && t.ProgramStart == site.Pc;
        bool IsTakeFrame(ArcInstruction t) => takes.Any(take => take.Frame == t.Frame);
        Assert.DoesNotContain(arc.Trace, t => IsSignF(t) && !IsTakeFrame(t));
        return new Visit(arc.Trace.Where(t => !(IsSignF(t) && IsTakeFrame(t))).ToArray(),
            takes, frames.ToArray(), relay.ToArray(), falseChecks);
    }

    private static string VisitDigest(Visit visit)
    {
        var bytes = JsonSerializer.SerializeToUtf8Bytes(visit, new JsonSerializerOptions { IncludeFields = true });
        return Convert.ToHexString(SHA256.HashData(bytes));
    }

    private static void AssertSameVisit(Visit legacy, Visit native)
    {
        Assert.Equal(legacy.Trace, native.Trace);
        Assert.Equal(legacy.Takes, native.Takes);
        Assert.Equal(legacy.Frames, native.Frames);
        Assert.Equal(legacy.Relay, native.Relay);
        Assert.Equal(legacy.FalseChecks, native.FalseChecks);
    }

    private sealed record SignSite(int Record, int Program, int Pc, int Operand, int ApproachX, int ApproachY, bool Native);
    private sealed record Visit(ArcInstruction[] Trace, SignTake[] Takes, FrameState[] Frames, RelayObservation[] Relay, int FalseChecks);
    private sealed record SignTake(int Frame, int Closed, int ApproachTicks, int Owner, ActorPose Contact, ActorPose Sign,
        uint DirectionAtContact, uint MenuControl, string Page);
    private sealed record FrameState(int Frame, uint Control, bool DialogueOpen);
    private sealed record RelayObservation(string Step, int Frame, ActorPose Hero, ActorPose? Bomb, ActorPose? Child,
        int Result, int Sway, int Money, uint Control);
    private sealed record ActorPose(int X, int Y, int Z, uint Direction, uint Animation, EntityStatus Status,
        uint Flags, int ForceZ, int Terrain, (int X, int Y, int Z) HitBox);

    private static ActorPose? Pose(EntityScriptProxy? actor) => actor == null ? null : new ActorPose(
        actor.PosX, actor.PosY, actor.PosZ, actor.TargetDirection, actor.TargetAnimationId, actor.Status,
        actor.Flags, actor.ForceZ, actor.TerrainHeight, (actor.HitBoxX, actor.HitBoxY, actor.HitBoxZ));

    private static EntityScriptProxy FindSign(ArcRun arc, SignSite site)
    {
        var sign = Assert.IsType<EntityScriptProxy>(arc.EntityByRecord(site.Record));
        Assert.Equal(254, sign.SpriteType);
        Assert.Equal(site.Program, sign.ProgramIndexes[F]);
        Assert.NotNull(sign.RenderProjection);
        if (site == East)
        {
            Assert.Equal((924, 552, 96), Position(sign));
        }

        return sign;
    }

    private static (int X, int Y, int Z) Position(EntityScriptProxy entity) =>
        (entity.PosX >> 16, entity.PosY >> 16, entity.PosZ >> 16);

    private static ArcRun Enter(string export, bool dispatchEnabled, out List<FrameState> frames)
    {
        CameraSway.Instance.ResetForTests();
        var arc = new ArcRun(new ArcSpec("Coast407-Sign", "Coast", "Coast-407", [],
            0, 0, 0, 1800, RealController: true, Prefabs: true,
            Arrival: new ArcArrival(156 << 16, 380 << 16, 96 << 16, GameState.ResetAnimationId, 0)),
            beforeInitialize: world =>
                world.Game!.AssetContentManager.RegisterAssetLoader(typeof(TileSetData), new AssetLoader<TileSetData>()),
            exportRoot: export);
        arc.ConfigureImmediateDialogueDispatch(dispatchEnabled);
        var captured = new List<FrameState>();
        arc.OnFrame = () => captured.Add(new FrameState(arc.Frame, ArcRun.State.PlayerControlFlags, DialogueDirector.Instance.IsOpen));
        frames = captured;
        return arc;
    }
}
