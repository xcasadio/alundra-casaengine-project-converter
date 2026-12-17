#nullable enable
using System.Collections.Generic;
using System.IO;
using System.Linq;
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
public sealed class Overworld4SignQualificationTests(ITestOutputHelper output)
{
    private const int B = ScriptHelper.ProgramBMap, C = ScriptHelper.ProgramCTick, F = ScriptHelper.ProgramFInteract;
    private const int Producer = 17, Newborn = 18, Sign = 19, SignProgram = 129, SignF = 1284;
    private const int MapB = 64, RockC = 1232, Predicate = 1234, Birth = 1253;
    private const int BombItem = 0x23;

    [Fact]
    public void Map4NativeSignMatchesLegacyAroundTheBombRelayAndOnRevisit()
    {
        var export = DialogueTestAssets.FindExportRoot();
        var (document, _) = DialogueTestAssets.LoadExportedMap(export, 4);
        Assert.Equal(MapB, document.EventCodesBTable[SignProgram & 0x7f]);
        Assert.Equal(RockC, document.EventCodesCTable[145 & 0x7f]);
        Assert.Equal(SignF, document.EventCodesFTable[SignProgram & 0x7f]);
        Assert.Equal(new[] { 0x95, 30, 23, 5, 3, 3, 2, 8, 8, 3 }, document.Codes[Predicate..(Predicate + 10)]);
        Assert.Equal(new[] { 0x8b, 0x80, Newborn, 0, 0, 0, 0, 0, 0 }, document.Codes[Birth..(Birth + 9)]);
        Assert.Equal(new[] { 0x0d, 0x47, 0, 0xff }, document.Codes[SignF..(SignF + 4)]);
        var shared = Path.Combine(export, "Dialogues", "Shared");
        Assert.Contains("title: Shared_S071", File.ReadLines(shared + ".yarn"));
        var asset = DialogueTestAssets.LoadFromDisk(shared + ".dialogue");
        Assert.Contains("Shared_S071", global::Yarn.Program.Parser.ParseFrom(asset.ProgramBytes).Nodes.Keys);
        Assert.True(asset.TryGetLineText("line:Shared_S071_p0", out var rawPage));
        var exportedPage = DialogueCapturePresenter.ToFont3Text(YarnLineTextParser.Parse(rawPage));

        var legacy = RunVisits(export, exportedPage, native: false);
        var native = RunVisits(export, exportedPage, native: true);
        AssertSameVisit(legacy.First, native.First);
        AssertSameVisit(legacy.Revisit, native.Revisit);
    }

    private (Visit First, Visit Revisit) RunVisits(string export, string exportedPage, bool native)
    {
        Visit first;
        using (var arc = Enter(export, native, out var frames))
        {
            var sign = FindSign(arc);
            var before = OpenSign(arc, sign, native);
            Assert.Equal(exportedPage, before.Page);
            AssertWaiting(arc);
            var relay = new List<RelayObservation>();
            var child = ReplayBomb(arc, relay);
            Assert.Same(sign, FindSign(arc));
            var after = OpenSign(arc, sign, native);
            Assert.Equal(exportedPage, after.Page);
            Assert.Same(child, arc.EntityByRecord(Newborn));
            first = CaptureVisit(arc, [before, after], frames, relay);
        }

        using var revisit = Enter(export, native, out var revisitFrames);
        var reopened = OpenSign(revisit, FindSign(revisit), native);
        Assert.Equal(exportedPage, reopened.Page);
        AssertWaiting(revisit);
        var waitingRock = revisit.EntityByRecord(Producer)!;
        int checks = 0;
        revisit.OnInstruction = t =>
        {
            if (t is { Slot: C, ProgramStart: RockC, Pc: Predicate })
            {
                checks++;
                Assert.Equal(0, waitingRock.EventProgramState.Result);
            }
        };
        FaceLaunchDirection(revisit);
        for (int tick = 0; tick < 400; tick++)
        {
            revisit.OneFrame();
        }

        Assert.True(checks > 0);
        AssertWaiting(revisit);
        Assert.DoesNotContain(revisit.Entities, e => e.SpriteType == 2);
        return (first, CaptureVisit(revisit, [reopened], revisitFrames, []));
    }

    private EntityScriptProxy ReplayBomb(ArcRun arc, List<RelayObservation> observations)
    {
        var rock = Assert.IsType<EntityScriptProxy>(arc.EntityByRecord(Producer));
        int money = ArcRun.State.PlayerStats.Money;
        EntityScriptProxy? child = null;
        EntityScriptProxy? bomb = null;
        int detection = -1;
        int landing = -1;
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
                Assert.Equal(-1, detection);
                detection = t.Frame;
                Assert.NotNull(bomb);
                Assert.Equal(EntityStatus.Deactivated, bomb.Status);
                Assert.True(HitOpcodes.AnyAttackerInRectangle([bomb], null, 0x808, 3,
                    720 << 16, 368 << 16, 80 << 16, 72 << 16, 48 << 16));
                Observe("detection", t.Frame);
                output.WriteLine($"Detection at frame {detection}: bomb {Position(bomb)}, hit box "
                    + $"({bomb.HitBoxX >> 16}, {bomb.HitBoxY >> 16}, {bomb.HitBoxZ >> 16}), flags {bomb.Flags:X}.");
            }
            else if (t is { Pc: Birth, Opcode: 0x8b })
            {
                Assert.True(detection >= 0);
                Assert.Equal(detection + 25, t.Frame);
                Assert.Null(child);
                child = Assert.IsType<EntityScriptProxy>(arc.EntityByRecord(Newborn));
                Assert.Equal(101, child.SpriteType);
                Assert.True(child.JoinsBirthTick);
                Assert.Same(rock.LogicContextEntity, child.ParentEntity);
                Assert.NotNull(child.RenderProjection);
                Assert.Equal(Position(rock), Position(child));
                Assert.Equal(0, child.ProgramIndexes[F]);
                Observe("birth", t.Frame);
                output.WriteLine($"Birth at frame {t.Frame}: record {Newborn} at {Position(child)}.");
            }
            else if (t is { Pc: 1272, Opcode: 0x8d } && rock.EventProgramState.Result == 1)
            {
                Assert.Equal(-1, landing);
                Assert.NotNull(child);
                Assert.True(child.PosZ <= child.TerrainHeight + 1);
                landing = t.Frame;
                Observe("landing", t.Frame);
                output.WriteLine($"Ground check succeeds at frame {landing}: record {Newborn} at {Position(child)}.");
            }
            else if (t.Pc is 1245 or 1252 or 1263 or 1267 or 1277 or 1280)
            {
                Observe($"C@{t.Pc}", t.Frame);
            }
        };

        arc.Give(BombItem);
        arc.SetItem(BombItem);
        FaceLaunchDirection(arc);
        arc.Press(PadState.Circle);
        bomb = Assert.Single(arc.Entities, e => e.SpriteType == 2);
        Assert.Same(bomb, arc.Hero.CarriedEntity?.GameplayProxy);
        Observe("held", arc.Frame);
        arc.RunUntil(() => arc.Hero.TargetAnimationId == 12, "hero is ready to throw the bomb");
        int throwFrame = arc.Frame;
        arc.HoldDirections(PadState.Right);
        arc.Press(PadState.Square);
        arc.ReleaseDirections();
        arc.RunUntil(() => arc.Hero.CarriedEntity == null, "pad releases the bomb");
        Assert.Same(arc.Hero, bomb.ThrownBy);
        Observe("released", arc.Frame);
        var release = Position(bomb);
        int throwerX = arc.Hero.PosX;
        arc.HoldDirections(PadState.Left);
        for (int tick = 0; tick < 60; tick++)
        {
            arc.OneFrame();
        }

        arc.ReleaseDirections();
        Assert.True(arc.Hero.PosX < throwerX);
        Observe("retreat", arc.Frame);
        output.WriteLine($"Hero retreats to {Position(arc.Hero)} before the explosion.");
        arc.RunUntil(() => bomb.Status != EntityStatus.Normal, "the natural fuse expires");
        Assert.Equal(EntityStatus.Deactivated, bomb.Status);
        Assert.Equal(-1, BombAi.Fuse(bomb));
        Observe("fuse", arc.Frame);
        var explosion = Position(bomb);
        Assert.True(explosion.X > release.X);
        output.WriteLine($"Bomb released at {release}, exploded at {explosion}.");
        arc.RunUntil(() => child != null || !arc.Entities.Contains(bomb), "birth or end of the explosion");
        Assert.True(detection >= 0,
            $"The real throw was released at {release} and exploded at {explosion}, but C:145 did not detect it.");
        arc.RunUntil(() => child != null, "C:145 creates record 18");
        arc.RunUntil(() => arc.Has(C, 1267, 0x5e), "the newborn receives its upward impulse");
        Assert.Equal(1u, child!.TargetAnimationId);
        arc.RunUntil(() => arc.Has(C, 1280, 0xff), "the newborn lands and the rock program ends");
        arc.OnInstruction = null;
        Assert.True(landing > detection);
        Assert.True(arc.Has(C, 1277, 0x59));
        Assert.Same(child, Assert.Single(arc.Entities, e => e.EntityRefId == Newborn));
        Assert.Equal(EntityStatus.Normal, child.Status);
        Assert.Equal(0u, child.TargetAnimationId);
        Assert.Equal(money, ArcRun.State.PlayerStats.Money);
        Assert.Equal(new[] { 0x8e, 0x8f, 0x8b, 0x5b, 0x5e, 0x59, 0xff },
            arc.Trace.Where(t => t is { Slot: C, ProgramStart: RockC }
                && t.Opcode is 0x8e or 0x8f or 0x8b or 0x5b or 0x5e or 0x59 or 0xff).Select(t => t.Opcode));
        Assert.DoesNotContain(arc.Trace, t => t.Slot == F && t.Frame >= throwFrame);
        return child;
    }

    private static void FaceLaunchDirection(ArcRun arc)
    {
        arc.PlaceHero(660, 376, 80);
        arc.HoldDirections(PadState.Right);
        for (int tick = 0; tick < 3; tick++)
        {
            arc.OneFrame();
        }

        arc.ReleaseDirections();
    }

    private static void AssertWaiting(ArcRun arc)
    {
        var rock = Assert.IsType<EntityScriptProxy>(arc.EntityByRecord(Producer));
        Assert.Equal(145, rock.ProgramIndexes[C]);
        Assert.True(arc.Has(C, Predicate, 0x95));
        Assert.Equal(0, rock.EventProgramState.Result);
        Assert.DoesNotContain(arc.Trace, t => t.Slot == C && t.Pc == Birth && t.Opcode == 0x8b);
        Assert.Null(arc.EntityByRecord(Newborn));
    }

    private SignTake OpenSign(ArcRun arc, EntityScriptProxy sign, bool native)
    {
        Assert.Equal(0u, ArcRun.State.PlayerControlFlags);
        var (x, y, z) = Position(sign);
        arc.PlaceHero(x - 11, y + 30, z);
        int blockedSteps = arc.Hero.EntityBlockCount;
        arc.HoldDirections(PadState.Up);
        for (int tick = 0; tick < 30 && !ReferenceEquals(arc.Hero.XCollisionEntity, sign); tick++)
        {
            arc.OneFrame();
        }

        arc.ReleaseDirections();
        Assert.True(ReferenceEquals(sign, arc.Hero.XCollisionEntity),
            $"Expected contact with sign at {Position(sign)}; hero {Position(arc.Hero)}, contact {arc.Hero.XCollisionEntity?.EntityRefId}.");
        Assert.True(arc.Hero.EntityBlockCount > blockedSteps);
        var director = DialogueDirector.Instance;
        long serial = director.OpenSerial;
        uint direction = sign.TargetDirection;
        int frame = arc.Frame;
        var contact = Pose(arc.Hero)!;
        arc.Press(PadState.Square);
        Assert.Same(sign, ArcRun.State.InteractLatchEntity);
        Assert.Equal(F, sign.MapEventProgramId);
        Assert.Null(sign.LogicEntity);
        Assert.Equal(native ? [] : [(SignF, SignF, 0x0d), (SignF, SignF + 3, 0xff)],
            arc.Trace.Where(t => t.Frame == frame && t.Slot == F).Select(t => (t.ProgramStart, t.Pc, t.Opcode)));
        Assert.Equal(direction, sign.TargetDirection);
        Assert.Equal(serial + 1, director.OpenSerial);
        uint menuControl = ArcRun.State.PlayerControlFlags;
        Assert.Equal(Control.MenuOpen, menuControl);
        var page = director.CurrentLineForTests?.Text;
        Assert.False(string.IsNullOrEmpty(page));
        arc.RunUntilPressingTheButtonOnEveryDialogueFrame(() => !director.IsOpen, "the sign menu closes from the pad");
        int closed = arc.Frame;
        arc.OneFrame();
        Assert.False(director.IsOpen);
        Assert.Equal(serial + 1, director.OpenSerial);
        Assert.Equal(0u, ArcRun.State.PlayerControlFlags);
        output.WriteLine($"Sign at {Position(sign)}: contact and pad selection at frame {frame}, closed by frame {arc.Frame}, direction {direction}.");
        return new SignTake(frame, closed, sign.EntityRefId, contact, Pose(sign)!, direction, menuControl, page);
    }

    private static Visit CaptureVisit(ArcRun arc, SignTake[] takes, List<FrameState> frames, List<RelayObservation> relay)
    {
        Assert.Empty(arc.SkippedOrExceeded);
        Assert.Contains(arc.Trace, t => t is { Slot: B, ProgramStart: MapB, Pc: MapB });
        bool IsSignF(ArcInstruction t) => t is { Slot: F, ProgramStart: SignF };
        bool IsTakeFrame(ArcInstruction t) => takes.Any(take => take.Frame == t.Frame);
        Assert.DoesNotContain(arc.Trace, t => IsSignF(t) && !IsTakeFrame(t));
        return new Visit(arc.Trace.Where(t => !(IsSignF(t) && IsTakeFrame(t))).ToArray(),
            takes, frames.ToArray(), relay.ToArray());
    }

    private static void AssertSameVisit(Visit legacy, Visit native)
    {
        Assert.Equal(legacy.Trace, native.Trace);
        Assert.Equal(legacy.Takes, native.Takes);
        Assert.Equal(legacy.Frames, native.Frames);
        Assert.Equal(legacy.Relay, native.Relay);
    }

    private sealed record Visit(ArcInstruction[] Trace, SignTake[] Takes, FrameState[] Frames, RelayObservation[] Relay);
    private sealed record SignTake(int Frame, int Closed, int Owner, ActorPose Contact, ActorPose Sign,
        uint DirectionAtContact, uint MenuControl, string Page);
    private sealed record FrameState(int Frame, uint Control, bool DialogueOpen);
    private sealed record RelayObservation(string Step, int Frame, ActorPose Hero, ActorPose? Bomb, ActorPose? Child,
        int Result, int Sway, int Money, uint Control);
    private sealed record ActorPose(int X, int Y, int Z, uint Direction, uint Animation, EntityStatus Status,
        uint Flags, int ForceZ, int Terrain, (int X, int Y, int Z) HitBox);

    private static ActorPose? Pose(EntityScriptProxy? actor) => actor == null ? null : new ActorPose(
        actor.PosX, actor.PosY, actor.PosZ, actor.TargetDirection, actor.TargetAnimationId, actor.Status,
        actor.Flags, actor.ForceZ, actor.TerrainHeight, (actor.HitBoxX, actor.HitBoxY, actor.HitBoxZ));

    private static EntityScriptProxy FindSign(ArcRun arc)
    {
        var sign = Assert.IsType<EntityScriptProxy>(arc.EntityByRecord(Sign));
        Assert.Equal(254, sign.SpriteType);
        Assert.Equal(SignProgram, sign.ProgramIndexes[F]);
        Assert.NotNull(sign.RenderProjection);
        return sign;
    }

    private static (int X, int Y, int Z) Position(EntityScriptProxy entity) =>
        (entity.PosX >> 16, entity.PosY >> 16, entity.PosZ >> 16);

    private static ArcRun Enter(string export, bool native, out List<FrameState> frames)
    {
        CameraSway.Instance.ResetForTests();
        var arc = new ArcRun(new ArcSpec("Overworld4-Sign", "Overworld", "Overworld 0,3-4", [],
            0, 0, 0, 1800, RealController: true, Prefabs: true,
            Arrival: new ArcArrival(204 << 16, 104 << 16, 0, GameState.ResetAnimationId, 0)),
            beforeInitialize: world =>
                world.Game!.AssetContentManager.RegisterAssetLoader(typeof(TileSetData), new AssetLoader<TileSetData>()),
            exportRoot: export);
        arc.ConfigureImmediateDialogueDispatch(native);
        var captured = new List<FrameState>();
        arc.OnFrame = () => captured.Add(new FrameState(arc.Frame, ArcRun.State.PlayerControlFlags, DialogueDirector.Instance.IsOpen));
        frames = captured;
        return arc;
    }
}
