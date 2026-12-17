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
using Alundra.Items;
using Alundra.Maps;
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
public sealed class Overworld13SignQualificationTests(ITestOutputHelper output)
{
    private const int B = ScriptHelper.ProgramBMap, C = ScriptHelper.ProgramCTick, F = ScriptHelper.ProgramFInteract;
    private const int Sign = 21, SignPc = 720, Rock = 19, RockPc = 664, PredicatePc = 670;
    private const int RockChild = 20, MapChild = 27;
    private const uint MapFlag = 0x06b2, AreaFlag = 0x8000;
    private const int X = 828, Y = 808, Z = 32;
    private const int FireRod = 16, Fireball = 11;
    private const int ShotX = 192, ShotY = 768, ShotZ = 32, ShotBudget = 60;
    private const int BombItem = 0x23, BombSprite = 2, BombX = 84, BombY = 584, BombZ = 96;
    private const int BombBudget = 380, RockBirthPc = 689, RockEndPc = 716;

    private sealed record BombCycle(int Circle, int Throw, int Release, int Explosion, int Hit, int Birth, int Apex,
        int Landed, int End, int VolumeChecks, int GroundChecks);
    private sealed record EntitySample((double X, double Y, double Z) Position, EntityStatus Status, uint Animation, int Ground);
    private sealed record FrameSample(int Frame, (double X, double Y, double Z) Hero, uint HeroDirection, int Hp,
        int? Contact, int? Latch, uint Control, bool DialogueOpen, bool T0, bool G1714, EntitySample? Bramble, EntitySample? Heart);
    private sealed record PanelTake((int Opened, int Closed, int ControlReturned) Timing, (double X, double Y, double Z) Contact,
        int? ContactRecord, int? LatchedRecord, uint Direction, uint Control, string? Page);
    private sealed record Visit(ArcInstruction[] Trace, FrameSample[] Frames, PanelTake Take, (int Tick, int Result)[] Checks);

    [Fact]
    public void Map13BombSpawnsTheRockChildAndThePanelStillOpens()
    {
        var export = DialogueTestAssets.FindExportRoot();
        var (document, _) = DialogueTestAssets.LoadExportedMap(export, 13);
        Assert.Equal(RockPc, document.EventCodesCTable[147 & 0x7f]);
        Assert.Equal(new[] { 0x95, 4, 36, 6, 3, 3, 2, 8, 8, 3 }, document.Codes[PredicatePc..(PredicatePc + 10)]);
        Assert.Equal(new[] { 0x8b, 0x80, RockChild, 0, 0, 0, 0, 0, 0 }, document.Codes[RockBirthPc..(RockBirthPc + 9)]);
        var page = ReadPanel(export, document);
        using var arc = Enter(export, (BombX, BombY, BombZ), []);
        Assert.False(IsFlagSet(AreaFlag));
        Assert.False(IsFlagSet(MapFlag));
        Assert.Equal(10, ArcRun.State.PlayerStats.Hp);
        var (child, cycle) = ReplayBomb(arc);
        Assert.Equal(new BombCycle(6, 43, 44, 248, 265, 290, 299, 318, 318, 264, 27), cycle);
        Assert.Equal(319, arc.Frame);
        Assert.Equal((163d, 550d, 96d), Position(child));
        Assert.Equal(9, ArcRun.State.PlayerStats.Hp);
        Assert.False(IsFlagSet(MapFlag));
        Assert.Contains(arc.Trace, step => step is { Frame: 0, Slot: B, ProgramStart: 124, Pc: 129, Opcode: 0x2d });
        var bramble = Assert.IsType<EntityScriptProxy>(arc.EntityByRecord(MapChild));
        Assert.Equal((EntityStatus.Normal, (192d, 720d, 32d)), (bramble.Status, Position(bramble)));
        Assert.True(IsFlagSet(AreaFlag));
        var areaWrite = Assert.Single(arc.Trace, step => step is { Slot: B, ProgramStart: 80, Pc: 92, Opcode: 0x05 });
        Assert.Equal(2, areaWrite.Frame);
        output.WriteLine($"B:129 @92 sets T0 at tick {areaWrite.Frame}; G1714 remains clear.");
        SettleForPanel(arc);
        arc.PlaceHero(X, Y, Z);
        Assert.Equal((323, 438, 439), TakePanel(arc, page).Timing);
        Assert.Same(child, arc.EntityByRecord(RockChild));
        Assert.Equal((EntityStatus.Normal, (163d, 550d, 96d), 1), (child.Status, Position(child), child.IsOnGround));
        Assert.Same(bramble, arc.EntityByRecord(MapChild));
        Assert.False(IsFlagSet(MapFlag));
        Assert.DoesNotContain(arc.Trace, step => step is { Slot: B, ProgramStart: 124, Pc: 138, Opcode: 0x05 });
        Assert.Empty(arc.SkippedOrExceeded);
    }

    private (EntityScriptProxy Child, BombCycle Cycle) ReplayBomb(ArcRun arc)
    {
        int start = arc.Frame, deadline = start + BombBudget;
        Assert.Null(arc.EntityByRecord(RockChild));
        var rock = Assert.IsType<EntityScriptProxy>(arc.EntityByRecord(Rock));
        Assert.Equal(147, rock.ProgramIndexes[C]);
        var field = arc.Proxy.CollisionField;
        Assert.NotNull(field);
        foreach (var (column, row) in new[] { (3, 34), (3, 35), (3, 36), (4, 36), (5, 36) })
        {
            var center = new Vector3(column * 24 + 12, row * 16 + 8, BombZ);
            Assert.True(field.TryReadBinaryCell(column, row, out int height, out int walkability));
            Assert.Equal((BombZ / 16, 0), (height, walkability));
            Assert.True(field.TrySampleGround(center, 0, out var surface) && surface.IsWalkable && surface.GroundHeight == BombZ);
        }

        var checks = new List<(int Tick, int Result)>();
        var landChecks = new List<(int Tick, int Result, int Matches, double Height, double Terrain)>();
        EntityScriptProxy? bomb = null, child = null;
        int? sidestep = null;
        arc.OnInstruction = step =>
        {
            if (step is { Slot: C, ProgramStart: RockPc, Pc: PredicatePc, Opcode: 0x95 })
            {
                checks.Add((step.Frame, rock.EventProgramState.Result));
                if (rock.EventProgramState.Result != 0)
                {
                    var attacker = Assert.Single(arc.Entities, e => e.SpriteType == BombSprite);
                    Assert.Same(bomb, attacker);
                    output.WriteLine($"C:147 @670 true at {step.Frame}: bomb {Position(attacker)}, box {Box(attacker)}, "
                        + $"{attacker.Status}, fuse {BombAi.Fuse(attacker)}.");
                    Assert.Equal(EntityStatus.Deactivated, attacker.Status);
                    Assert.Equal(-1, BombAi.Fuse(attacker));
                    Assert.Equal((125.34375, 584d, 96d), Position(attacker));
                    Assert.True(HitOpcodes.AnyAttackerInRectangle([attacker], null, 0x808, 3,
                        96 << 16, 576 << 16, 96 << 16, 72 << 16, 48 << 16));
                }
            }
            else if (step is { Slot: C, ProgramStart: RockPc, Pc: RockBirthPc, Opcode: 0x8b })
            {
                Assert.Null(child);
                child = Assert.IsType<EntityScriptProxy>(arc.EntityByRecord(RockChild));
                output.WriteLine($"C:147 @689 at {step.Frame}: record {RockChild}, type {child.SpriteType}, "
                    + $"{child.Status} at {Position(child)}, parent is rock: {ReferenceEquals(child.ParentEntity, rock.LogicContextEntity)}.");
                Assert.Equal(EntityStatus.Loaded, child.Status);
                Assert.Same(rock.LogicContextEntity, child.ParentEntity);
            }
            else if (step is { Slot: C, ProgramStart: RockPc, Pc: 703, Opcode: 0x5e })
            {
                sidestep = step.Frame + 1;
            }
            else if (child is not null && step is { Slot: C, ProgramStart: RockPc, Pc: 708, Opcode: 0x8d })
            {
                int matches = EntitySearchService.GetMatchingEntitiesBySearchType(rock, 0x89, arc.Entities).Count;
                landChecks.Add((step.Frame, rock.EventProgramState.Result, matches, Position(child).Z, Pixels(child.TerrainHeight)));
            }
        };
        for (int tick = 0; tick < 3; tick++)
        {
            arc.OneFrame();
            Assert.True(Position(arc.Hero) == (BombX, BombY, BombZ)
                && arc.Hero.IsOnGround == 1 && arc.Hero.TerrainHeight == BombZ << 16,
                $"Sample {arc.Frame}: hero {Position(arc.Hero)}, terrain {Pixels(arc.Hero.TerrainHeight)}, ground {arc.Hero.IsOnGround}.");
        }

        arc.Give(BombItem);
        arc.SetItem(BombItem);
        BombRelayPad.Walk(arc, PadState.Right, 3);
        Assert.Equal(24u, arc.Hero.TargetDirection);
        int circle = arc.Frame;
        output.WriteLine($"Circle at {arc.Frame}: hero {Position(arc.Hero)}, floor {Pixels(arc.Hero.FloorHeight)}.");
        arc.Press(PadState.Circle);
        bomb = Assert.Single(arc.Entities, e => e.SpriteType == BombSprite);
        Assert.Same(bomb, arc.Hero.CarriedEntity?.GameplayProxy);
        arc.RunUntil(() => arc.Hero.TargetAnimationId == 12 || arc.Frame >= start + 100, "hero is ready to throw the bomb");
        Assert.Equal(12u, arc.Hero.TargetAnimationId);
        int launch = arc.Frame;
        output.WriteLine($"Square + Right at {arc.Frame}: hero {Position(arc.Hero)}.");
        arc.HoldDirections(PadState.Right);
        arc.Press(PadState.Square);
        arc.ReleaseDirections();
        arc.RunUntil(() => arc.Hero.CarriedEntity == null || arc.Frame >= start + 100, "pad releases the bomb");
        Assert.Null(arc.Hero.CarriedEntity);
        Assert.Same(arc.Hero, bomb.ThrownBy);
        int release = arc.Frame;
        Assert.Equal((91.59375, 584d, 132d), Position(bomb));
        output.WriteLine($"Released at {arc.Frame}: bomb {Position(bomb)}.");
        BombRelayPad.Walk(arc, PadState.Up, 48);
        output.WriteLine($"North retreat at {arc.Frame}: hero {Position(arc.Hero)}.");
        BombRelayPad.Walk(arc, PadState.Right, 55);
        output.WriteLine($"East retreat at {arc.Frame}: hero {Position(arc.Hero)}.");

        int explosion = -1;
        var flight = new List<(int Sample, double Z, int Ground)>();
        while (arc.Frame < deadline && !arc.Has(C, RockEndPc, 0xff))
        {
            // The heart is aimed at the hero before the first Left tick.
            if (arc.Frame == sidestep)
            {
                arc.HoldDirections(PadState.Left);
            }
            else if (arc.Frame == sidestep + 30)
            {
                arc.ReleaseDirections();
            }

            arc.OneFrame();
            if (explosion < 0 && bomb.Status == EntityStatus.Deactivated && BombAi.Fuse(bomb) == -1)
            {
                explosion = arc.Frame;
                output.WriteLine($"Explosion at sample {explosion}: bomb {Position(bomb)}, box {Box(bomb)}.");
            }

            if (child is not null && ReferenceEquals(child, arc.EntityByRecord(RockChild)))
            {
                flight.Add((arc.Frame, Position(child).Z, child.IsOnGround));
            }
        }
        arc.ReleaseDirections();

        output.WriteLine($"At {arc.Frame}: hero {Position(arc.Hero)}, bomb {bomb.Status} at {Position(bomb)}, box {Box(bomb)}, "
            + $"fuse {BombAi.Fuse(bomb)}; {checks.Count} C:147 checks, {checks.Count(c => c.Result == 1)} true; {Dependencies(arc)}.");
        var relay = arc.Trace.Where(t => t is { Slot: C, ProgramStart: RockPc, Pc: >= RockBirthPc }).ToArray();
        output.WriteLine("C:147 relay: " + string.Join("; ", relay.GroupBy(s => (s.Pc, s.Opcode))
            .Select(g => $"{g.Key.Opcode:X2} @{g.Key.Pc}: {g.Count()} hit(s), ticks {g.First().Frame}..{g.Last().Frame}")));
        output.WriteLine($"C:147 @708: first {landChecks.FirstOrDefault()}, last {landChecks.LastOrDefault()}; "
            + $"dialogue {DialogueDirector.Instance.IsOpen}, control {ArcRun.State.PlayerControlFlags}, HP {ArcRun.State.PlayerStats.Hp}.");
        var positive = Assert.Single(checks, check => check.Result != 0);
        Assert.Equal(1, positive.Result);
        Assert.NotNull(child);
        Assert.NotEmpty(flight);
        var apex = flight.MaxBy(sample => sample.Z);
        output.WriteLine($"Child samples: first {flight[0]}, apex {apex}, last {flight[^1]}.");
        var birth = Assert.Single(relay, step => step.Pc == RockBirthPc);
        var end = Assert.Single(relay, step => step.Pc == RockEndPc);
        Assert.True(release < explosion && explosion < positive.Tick && positive.Tick < birth.Frame && birth.Frame < end.Frame);
        Assert.Equal(new[] { (birth.Frame, 0x8b), (birth.Frame + 1, 0x5b), (birth.Frame + 1, 0x5e), (end.Frame, 0x59), (end.Frame, 0xff) },
            relay.Where(t => t.Pc is RockBirthPc or 699 or 703 or 713 or RockEndPc).Select(t => (t.Frame, t.Opcode)));
        Assert.Equal((end.Frame, 1, 1, 96d, 96d), Assert.Single(landChecks, check => check.Result != 0));
        Assert.Same(child, arc.EntityByRecord(RockChild));
        Assert.Equal(115, child.SpriteType);
        Assert.Equal((178d, 0), (apex.Z, apex.Ground));
        int landed = flight.First(sample => sample.Ground == 1).Sample;
        Assert.Equal((end.Frame + 1, 96d, 1), flight[^1]);
        Assert.False(DialogueDirector.Instance.IsOpen);
        Assert.DoesNotContain(arc.Trace, step => step.Slot == F);
        arc.OnInstruction = null;
        return (child, new BombCycle(circle, launch, release, explosion, positive.Tick, birth.Frame, apex.Sample,
            landed, end.Frame, checks.Count, landChecks.Count));
    }

    private void SettleForPanel(ArcRun arc)
    {
        int deadline = arc.Frame + 60;
        arc.RunUntil(() => HeroIsIdle(arc) || arc.Frame >= deadline, "hero is idle before the supplied panel approach");
        Assert.True(HeroIsIdle(arc));
        output.WriteLine($"Supplied panel pose after the hero settles at sample {arc.Frame}.");
    }

    [Fact]
    public void Map13NativePanelMatchesLegacyAfterFireThenBombAndOnRevisit()
    {
        var export = DialogueTestAssets.FindExportRoot();
        var (document, _) = DialogueTestAssets.LoadExportedMap(export, 13);
        Assert.Equal(80, document.EventCodesBTable[129 & 0x7f]);
        var page = ReadPanel(export, document);
        var (legacyFirst, legacyRevisit) = RunCombinedVisits(export, page, expectNative: false);
        var (nativeFirst, nativeRevisit) = RunCombinedVisits(export, page, expectNative: true);
        AssertSameVisit(legacyFirst, nativeFirst);
        AssertSameVisit(legacyRevisit, nativeRevisit);
    }

    private (Visit First, Visit Revisit) RunCombinedVisits(string export, string page, bool expectNative)
    {
        output.WriteLine($"Map 13 record {Sign}: {(expectNative ? "native" : "legacy")} dispatch.");
        Visit first;
        int[] observedFlags;
        using (var arc = Enter(export, (ShotX, ShotY, ShotZ), [], expectNative))
        {
            var frames = CaptureFrames(arc);
            Assert.False(IsFlagSet(AreaFlag));
            Assert.Null(arc.EntityByRecord(RockChild));
            var bramble = FireAtRecord27(arc);
            var states = WatchBramble(arc, bramble);
            arc.RunUntil(() => HeroIsIdle(arc) && !arc.Entities.Any(e => e.SpriteType == Fireball),
                "the fireball is gone and the hero can move to the supplied bomb pose");
            AssertRockBirthNotSeen(arc);
            Assert.Same(bramble, arc.EntityByRecord(MapChild));
            output.WriteLine($"After the shot at {arc.Frame}, before providing the bomb pose: {Dependencies(arc)}.");

            arc.PlaceHero(BombX, BombY, BombZ);
            var (heart, cycle) = ReplayBomb(arc);
            output.WriteLine($"Combined bomb: {cycle}. Bramble {bramble.Status}; {Dependencies(arc)}.");
            Assert.Equal(new BombCycle(71, 108, 109, 313, 330, 355, 364, 383, 383, 266, 27), cycle);
            Assert.Equal(new[]
            {
                (23, true, EntityStatus.Normal, 1u),
                (68, true, EntityStatus.FlagToDestroy, 1u),
                (69, false, EntityStatus.Destroyed, 1u),
            }, states);
            Assert.Null(arc.EntityByRecord(MapChild));
            Assert.Equal(EntityStatus.Destroyed, bramble.Status);
            Assert.True(IsFlagSet(MapFlag));
            Assert.True(IsFlagSet(AreaFlag));

            SettleForPanel(arc);
            arc.PlaceHero(X, Y, Z);
            var take = TakePanel(arc, page, expectNative);
            Assert.Equal((388, 503, 504), take.Timing);
            Assert.Same(heart, arc.EntityByRecord(RockChild));
            Assert.Equal((EntityStatus.Normal, (163d, 550d, 96d), 1), (heart.Status, Position(heart), heart.IsOnGround));
            Assert.Null(arc.EntityByRecord(MapChild));
            Assert.True(IsFlagSet(AreaFlag));
            var areaWrite = Assert.Single(arc.Trace, step => step is { Slot: B, ProgramStart: 80, Pc: 92 or 107 });
            Assert.Equal((2, 92, 0x05), (areaWrite.Frame, areaWrite.Pc, areaWrite.Opcode));
            output.WriteLine($"B:129 @92 sets T0 at tick {areaWrite.Frame}.");
            Assert.Empty(arc.SkippedOrExceeded);
            observedFlags = new[] { MapFlag }.Where(IsFlagSet).Select(id => (int)id).ToArray();
            Assert.Single(observedFlags);
            Assert.Equal(10, frames[0].Hp);
            Assert.Equal(9, frames[^1].Hp);
            Assert.DoesNotContain(frames, sample => sample.Frame <= take.Timing.Opened && sample.DialogueOpen);
            Assert.All(frames.Where(sample => sample.Frame > cycle.Birth),
                sample => Assert.NotNull(sample.Heart));
            first = CaptureVisit(arc, frames, take, []);
        }

        using var revisit = Enter(export, (X, Y, Z), observedFlags, expectNative);
        var revisitFrames = CaptureFrames(revisit);
        Assert.False(IsFlagSet(AreaFlag));
        Assert.Null(revisit.EntityByRecord(RockChild));
        var rock = Assert.IsType<EntityScriptProxy>(revisit.EntityByRecord(Rock));
        var checks = new List<(int Tick, int Result)>();
        revisit.OnInstruction = step =>
        {
            if (step is { Slot: C, ProgramStart: RockPc, Pc: PredicatePc, Opcode: 0x95 })
            {
                checks.Add((step.Frame, rock.EventProgramState.Result));
            }
        };
        var reopened = AssertRevisitWithMapFlag(revisit, page, expectNative);
        Assert.Contains(revisit.Trace, step => step is { Frame: 2, Slot: B, ProgramStart: 80, Pc: 92, Opcode: 0x05 });
        Assert.Equal(3, checks.Count);
        Assert.All(checks, check => Assert.Equal(0, check.Result));
        Assert.All(revisitFrames, sample => Assert.True(sample is { Bramble: null, Heart: null, G1714: true, Hp: 10 }));
        output.WriteLine($"Combined revisit: {checks.Count} C:147 checks, all false; {Dependencies(revisit)}.");
        return (first, CaptureVisit(revisit, revisitFrames, reopened, checks));
    }

    private static List<FrameSample> CaptureFrames(ArcRun arc)
    {
        var frames = new List<FrameSample>();
        void Capture() => frames.Add(new FrameSample(arc.Frame, Position(arc.Hero), arc.Hero.TargetDirection,
            ArcRun.State.PlayerStats.Hp, arc.Hero.XCollisionEntity?.EntityRefId, ArcRun.State.InteractLatchEntity?.EntityRefId,
            ArcRun.State.PlayerControlFlags, DialogueDirector.Instance.IsOpen, IsFlagSet(AreaFlag), IsFlagSet(MapFlag),
            Sample(MapChild), Sample(RockChild)));
        EntitySample? Sample(int record) => arc.EntityByRecord(record) is { } entity
            ? new EntitySample(Position(entity), entity.Status, entity.TargetAnimationId, entity.IsOnGround) : null;
        Capture();
        arc.OnFrame += Capture;
        return frames;
    }

    private static Visit CaptureVisit(ArcRun arc, List<FrameSample> frames, PanelTake take, List<(int Tick, int Result)> checks)
    {
        var trace = arc.Trace.Where(step => !(step is { Slot: F, ProgramStart: SignPc }
            && step.Frame == take.Timing.Opened
            && ((step.Pc, step.Opcode) == (SignPc, 0x0d) || (step.Pc, step.Opcode) == (SignPc + 3, 0xff)))).ToArray();
        Assert.Equal(new[] { (B, 80), (B, 124), (C, 144), (C, 352), (C, RockPc), (C, 252), (C, 452), (C, 552) },
            trace.Where(step => step.Slot is B or C).Select(step => (step.Slot, step.ProgramStart)).Distinct());
        return new Visit(trace, frames.ToArray(), take, checks.ToArray());
    }

    private static void AssertSameVisit(Visit legacy, Visit native)
    {
        Assert.Equal(legacy.Trace, native.Trace);
        Assert.Equal(legacy.Frames, native.Frames);
        Assert.Equal(legacy.Take, native.Take);
        Assert.Equal(legacy.Checks, native.Checks);
    }

    private static bool HeroIsIdle(ArcRun arc) =>
        arc.Hero.TargetAnimationId == 0 && arc.Hero.FinalForceX == 0 && arc.Hero.FinalForceY == 0;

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
            var changes = WatchBramble(arc, target);
            arc.RunUntil(() => arc.Hero.TargetAnimationId == 0 && !arc.Entities.Any(e => e.SpriteType == Fireball),
                "the fireball is gone and the hero can return to the panel");
            output.WriteLine($"At sample {arc.Frame}, the shot has settled; {Dependencies(arc)}.");
            Assert.Same(target, arc.EntityByRecord(MapChild));
            Assert.Equal((EntityStatus.Normal, (192d, 720d, 32d)), (target.Status, Position(target)));
            arc.PlaceHero(X, Y, Z);
            Assert.Equal((67, 182, 183), TakePanel(arc, page).Timing);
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
        AssertRevisitWithMapFlag(revisit, page);
    }

    private List<(int Sample, bool Present, EntityStatus Status, uint Animation)> WatchBramble(ArcRun arc, EntityScriptProxy target)
    {
        var changes = new List<(int Sample, bool Present, EntityStatus Status, uint Animation)>();
        arc.OnFrame += () =>
        {
            var state = (Present: ReferenceEquals(target, arc.EntityByRecord(MapChild)), target.Status, Animation: target.TargetAnimationId);
            if (changes.Count == 0 || state != (changes[^1].Present, changes[^1].Status, changes[^1].Animation))
            {
                changes.Add((arc.Frame, state.Present, state.Status, state.Animation));
                output.WriteLine($"Record {MapChild} at sample {arc.Frame}: {state}.");
            }
        };
        return changes;
    }

    private PanelTake AssertRevisitWithMapFlag(ArcRun revisit, string page, bool expectNative = true)
    {
        Assert.True(IsFlagSet(MapFlag));
        Assert.Null(revisit.EntityByRecord(MapChild));
        var take = TakePanel(revisit, page, expectNative);
        Assert.Equal((2, 117, 118), take.Timing);
        var branch = revisit.Trace.Where(step => step.Slot == B && step.ProgramStart == 124).ToArray();
        output.WriteLine("Revisit B:130: " + string.Join(", ", branch.Select(s => $"{s.Opcode:X2} @{s.Pc} tick {s.Frame}")));
        Assert.Equal(new[] { (124, 0x30), (141, 0xff) }, branch.Where(step => step.Frame == 0).Select(step => (step.Pc, step.Opcode)));
        Assert.Equal(new[] { (124, 0x30), (141, 0xff) }, branch.Select(step => (step.Pc, step.Opcode)).Distinct());
        Assert.Null(revisit.EntityByRecord(MapChild));
        Assert.True(IsFlagSet(MapFlag));
        AssertRockBirthNotSeen(revisit);
        Assert.Empty(revisit.SkippedOrExceeded);
        output.WriteLine($"Reconstructed revisit with G1714 carried from the first visit: {Dependencies(revisit)}.");
        return take;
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
        var hit = Assert.Single(samples, sample => sample.Result != 0);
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
            Assert.Equal((2, 117, 118), TakePanel(arc, page).Timing);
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

    private PanelTake TakePanel(ArcRun arc, string page, bool expectNative = true)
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
        int? contactRecord = arc.Hero.XCollisionEntity?.EntityRefId;
        output.WriteLine($"Frame {opened}: contact with record {Sign} at {contact}, hero direction {arc.Hero.TargetDirection}, "
            + $"panel direction {direction}, {arc.Hero.EntityBlockCount - blocks} blocked tick(s); {Dependencies(arc)}.");

        arc.Press(PadState.Square);
        Assert.Same(sign, ArcRun.State.InteractLatchEntity);
        Assert.Equal(F, sign.MapEventProgramId);
        Assert.Equal(serial + 1, director.OpenSerial);
        int? latchedRecord = ArcRun.State.InteractLatchEntity?.EntityRefId;
        string? openedPage = director.CurrentLineForTests?.Text;
        uint menuControl = ArcRun.State.PlayerControlFlags;
        Assert.Equal(page, openedPage);
        Assert.Equal(Control.MenuOpen, menuControl);
        Assert.Equal(0u, menuControl & Control.MessageBox);
        Assert.Equal(direction, sign.TargetDirection);
        Assert.True(IsFlagSet(AreaFlag));

        arc.RunUntilPressingTheButtonOnEveryDialogueFrame(() => !director.IsOpen, "the map 13 panel closes from the pad");
        int closed = arc.Frame;
        arc.OneFrame();
        Assert.False(director.IsOpen);
        Assert.Equal(serial + 1, director.OpenSerial);
        Assert.Equal(direction, sign.TargetDirection);
        Assert.Equal(0u, ArcRun.State.PlayerControlFlags);
        var trace = arc.Trace.Where(t => t.Slot == F).Select(t => (t.Frame, t.ProgramStart, t.Pc, t.Opcode)).ToArray();
        output.WriteLine($"Panel opened at {opened}, closed at {closed}, control checked at {arc.Frame}; "
            + $"F trace [{string.Join(", ", trace.Select(t => $"{t.Opcode:X2} @{t.Pc} tick {t.Frame}"))}].");
        Assert.Equal(expectNative ? [] : [(opened, SignPc, SignPc, 0x0d), (opened, SignPc, SignPc + 3, 0xff)], trace);
        return new PanelTake((opened, closed, arc.Frame), contact, contactRecord, latchedRecord, direction, menuControl, openedPage);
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

    private static ArcRun Enter(string export, (int X, int Y, int Z) pose, int[] flags, bool expectNative = true)
    {
        CameraSway.Instance.ResetForTests();
        var arc = new ArcRun(new ArcSpec("Overworld13-Sign", "Overworld", "Overworld 3,0-13", flags,
            0, 0, 0, 600, RealController: true, Prefabs: true,
            Arrival: new ArcArrival(pose.X << 16, pose.Y << 16, pose.Z << 16, GameState.ResetAnimationId, 0)),
            beforeInitialize: world =>
                world.Game!.AssetContentManager.RegisterAssetLoader(typeof(TileSetData), new AssetLoader<TileSetData>()),
            exportRoot: export);
        if (!expectNative)
        {
            arc.ConfigureImmediateDialogueDispatch(native: false);
        }

        return arc;
    }
}
