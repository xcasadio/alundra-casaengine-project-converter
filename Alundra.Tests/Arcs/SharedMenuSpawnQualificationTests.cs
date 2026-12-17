using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Text.Json;
using Alundra.Dialogues;
using Alundra.Entities;
using Alundra.Events;
using Alundra.Hero;
using Alundra.Maps;
using Alundra.Session;
using Alundra.Tests.Audio;
using Alundra.Tests.Support;
using Alundra.Transitions;
using CasaEngine.Framework.Assets;
using CasaEngine.Framework.Assets.TileMap;
using CasaEngine.Framework.Scene.Entities.Components;
using Xunit;
using Xunit.Abstractions;
using Control = Alundra.Session.GameState.PlayerControlBits;

namespace Alundra.Tests.Arcs;

[Collection(MusicPlayerSingletonCollection.Name)]
public sealed class SharedMenuSpawnQualificationTests(ITestOutputHelper output)
{
    private const int B = ScriptHelper.ProgramBMap, F = ScriptHelper.ProgramFInteract;
    private const uint InoaGate = 0x0037, InoaContact = 0x8003, SeptimusDone = 0x0120, SeptimusCue = 0x83e8;
    private const int TriggerX = 864, TriggerY = 192, TriggerZ = 32;

    [Fact]
    public void Map220RequiresTheUpstreamFlagBeforeBirth()
    {
        var export = Load(220);
        using var arc = Enter(export, []);
        arc.PlaceHero(TriggerX, TriggerY, TriggerZ);
        for (int tick = 0; tick < 10; tick++)
        {
            arc.OneFrame();
        }

        Assert.False(HasFlag(InoaGate));
        Assert.Contains(arc.Trace, t => t.Slot == B && t.Pc == export.Producer + 1 && t.Opcode == 0x36);
        Assert.DoesNotContain(arc.Trace, t => t.Opcode == 0x2d);
        Assert.Null(arc.EntityByRecord(export.Newborn));

        arc.PlaceHero(918, 152, 32);
        arc.HoldDirections(PadState.Right);
        arc.RunUntil(() => Position(arc.Hero).X >= 960, "hero crosses the unoccupied birth location");
        arc.ReleaseDirections();
        arc.Press(PadState.Square);
        Assert.False(HasFlag(InoaContact));
        Assert.DoesNotContain(arc.Trace, t => t.Slot == F && t.ProgramStart == export.NewbornF);
    }

    [Fact]
    public void Map220NativeMenuMatchesLegacyAcrossBirthAndRevisit()
    {
        var export = Load(220);
        var legacy = RunMap220Visits(native: false);
        var native = RunMap220Visits(native: true);
        AssertSameVisit(legacy.First, native.First);
        AssertSameVisit(legacy.Revisit, native.Revisit);

        (Map220Visit First, Map220Visit Revisit) RunMap220Visits(bool native)
        {
            var first = RunMap220Visit(export, [(int)InoaGate], native);
            var revisit = RunMap220Visit(export, first.PersistentFlags, native);
            Assert.Equal(first.BeforeBirth.Page, revisit.BeforeBirth.Page);
            return (first, revisit);
        }
    }

    [Fact]
    public void Map358LegacyArrivalFrom220WaitsOnTheLocalGateBeforeTheNorthObstacle()
    {
        const int approachBudget = 14;
        const int localB = 52, globalB = 168;
        const uint localGate = 0x0038;
        var departure = RunMap220Visit(Load(220), [(int)InoaGate], native: false);
        var arrival = departure.Arrival;
        Assert.Equal((358u, 900 << 16, 168 << 16, 32 << 16, 0u, 0u, 0), arrival);
        Assert.Equal(106, departure.Frame);
        Assert.Contains(departure.RemainingTrace, step => step is { Frame: 105, Slot: B, Pc: 105, Opcode: 0x53 });
        Assert.Equal(new[] { 96, 99, 102 }, departure.RemainingTrace
            .Where(step => step is { Slot: B, Pc: 96 or 99 or 102, Opcode: 0x05 }).Select(step => step.Pc));
        output.WriteLine($"Departure at sample {departure.Frame}: map {arrival.MapIndex}, "
            + $"pose ({arrival.PosX / 65536d}, {arrival.PosY / 65536d}, {arrival.PosZ / 65536d}), "
            + $"animation 0x{arrival.AnimationId:X}, direction {arrival.DirectionId}, effect {arrival.EffectId}.");
        output.WriteLine($"Persistent flags: {string.Join(", ", departure.PersistentFlags.Select(flag => $"0x{flag:X4}"))}.");

        var export = DialogueTestAssets.FindExportRoot();
        var (document, _) = DialogueTestAssets.LoadExportedMap(export, 358);
        Assert.Equal(new[] { localB, globalB }, document.EventCodesBTable[1..3]);
        Assert.Equal(new[] { 0x11, 0x36, (int)localGate, 0 }, document.Codes[localB..(localB + 4)]);
        Assert.Equal(new[] { 0x3b, 39, 40, 8, 10, 0, 3 }, document.Codes[globalB..(globalB + 7)]);

        using var arc = new ArcRun(new ArcSpec("Inoa358-From220", "Inoa", "Inoa (night, inner, Kline Event)-358",
            departure.PersistentFlags, 0, 0, 0, approachBudget, RealController: true, Prefabs: true,
            Arrival: new ArcArrival(arrival.PosX, arrival.PosY, arrival.PosZ, arrival.AnimationId, arrival.DirectionId)),
            beforeInitialize: world =>
                world.Game!.AssetContentManager.RegisterAssetLoader(typeof(TileSetData), new AssetLoader<TileSetData>()),
            exportRoot: export);
        Assert.Equal((arrival.PosX, arrival.PosY, arrival.PosZ, arrival.AnimationId, arrival.DirectionId),
            (arc.Hero.PosX, arc.Hero.PosY, arc.Hero.PosZ, arc.Hero.TargetAnimationId, arc.Hero.TargetDirection));
        Assert.Equal((37, 10), arc.HeroTileAtLoad);
        Assert.Equal(2, arc.Hero.TileZ);
        Assert.False(WarpDirector.Instance.HasPendingArrival);
        Assert.All(departure.PersistentFlags, flag => Assert.True(HasFlag((uint)flag)));
        Assert.False(HasFlag(InoaContact));
        Assert.False(HasFlag(localGate));
        var field = arc.Proxy.CollisionField;
        Assert.NotNull(field);
        foreach (var (row, expectedHeight, expectedWalkability) in new[] { (10, 2, 0), (9, 2, 0), (8, 3, 1) })
        {
            Assert.True(field.TryReadBinaryCell(37, row, out int height, out int walkability));
            Assert.Equal((expectedHeight, expectedWalkability), (height, walkability));
        }

        var controller = Assert.IsType<CharacterControllerComponent>(arc.Hero.Controller);
        var director = DialogueDirector.Instance;
        long serial = director.OpenSerial;
        AssertUntriggered();
        arc.HoldDirections(PadState.Up);
        for (int tick = 0; tick < approachBudget; tick++)
        {
            arc.OneFrame();
            var motion = controller.LastContact;
            output.WriteLine($"Sample {arc.Frame}: ({arc.Hero.PosX / 65536d}, {arc.Hero.PosY / 65536d}, {arc.Hero.PosZ / 65536d}), "
                + $"tile ({arc.Hero.TileX},{arc.Hero.TileY},{arc.Hero.TileZ}), contact {arc.Hero.XCollisionEntity?.EntityRefId}, "
                + $"vertical step {motion.RequestedH2Amount} -> {motion.ActualH2Amount}, "
                + $"curtailed ({motion.H1Curtailed},{motion.H2Curtailed}), control 0x{ArcRun.State.PlayerControlFlags:X}.");
            AssertUntriggered();
            if (motion.H1Curtailed || motion.H2Curtailed)
            {
                break;
            }
        }

        arc.ReleaseDirections();
        Assert.Equal(11, arc.Frame);
        Assert.Equal((900 << 16, 151 << 16, 32 << 16), (arc.Hero.PosX, arc.Hero.PosY, arc.Hero.PosZ));
        Assert.Equal((37, 9, 2), (arc.Hero.TileX, arc.Hero.TileY, arc.Hero.TileZ));
        Assert.False(controller.LastContact.H1Curtailed);
        Assert.True(controller.LastContact.H2Curtailed);
        Assert.Null(controller.LastContact.H2Obstacle);
        Assert.Equal((-1.625f, -1.5625f), (controller.LastContact.RequestedH2Amount, controller.LastContact.ActualH2Amount));
        foreach (var root in arc.Trace.GroupBy(step => (step.Slot, step.ProgramStart)))
        {
            output.WriteLine($"Slot {root.Key.Slot} root @{root.Key.ProgramStart}: "
                + string.Join("; ", root.GroupBy(step => (step.Pc, step.Opcode, step.Kind))
                    .Select(g => $"{g.Key.Opcode:X2} @{g.Key.Pc} {g.Key.Kind} ({g.Count()} hit(s), ticks {g.First().Frame}..{g.Last().Frame})")));
        }

        Assert.Equal(new[] { (0, localB, 0x11) }.Concat(Enumerable.Range(0, 11).Select(tick => (tick, 53, 0x36))),
            arc.Trace.Where(step => step is { Slot: B, ProgramStart: localB })
                .Select(step => (step.Frame, step.Pc, (int)step.Opcode)));
        Assert.Equal(new[] { (0, globalB, 0x3b), (0, 175, 0x04) }.Concat(Enumerable.Range(0, 11).Select(tick => (tick, 306, 0xff))),
            arc.Trace.Where(step => step is { Slot: B, ProgramStart: globalB })
                .Select(step => (step.Frame, step.Pc, (int)step.Opcode)));
        Assert.Equal(new[] { (0, 36, 0x3b), (0, 43, 0x04), (0, 48, 0xff) },
            arc.Trace.Where(step => step.Slot == ScriptHelper.ProgramALoad)
                .Select(step => (step.Frame, step.Pc, (int)step.Opcode)));
        Assert.DoesNotContain(arc.Trace, step => step.Slot is F or ScriptHelper.ProgramCTick || step.Opcode == 0x2d);
        Assert.Empty(arc.SkippedOrExceeded);

        void AssertUntriggered()
        {
            Assert.Equal(0u, ArcRun.State.PlayerControlFlags);
            Assert.False(director.IsOpen);
            Assert.Equal(serial, director.OpenSerial);
            Assert.Null(ArcRun.State.InteractLatchEntity);
            Assert.Null(arc.Hero.XCollisionEntity);
            Assert.Null(arc.EntityByRecord(1));
            Assert.Null(arc.EntityByRecord(2));
            Assert.False(HasFlag(localGate));
        }
    }

    private static Map220Visit RunMap220Visit(Export export, int[] flags, bool native)
    {
        using var arc = Enter(export, flags);
        arc.ConfigureImmediateDialogueDispatch(native);
        Assert.False(HasFlag(InoaContact));
        Assert.Null(arc.EntityByRecord(export.Newborn));
        var candidate = Find(arc, export.Candidate);
        var before = OpenCandidate(arc, export, candidate, native);
        Assert.DoesNotContain(arc.Trace, t => t.Opcode == 0x2d);
        var newcomer = TriggerBirth(arc, export);
        Assert.True(HasFlag(InoaGate));
        Assert.Equal(0u, ArcRun.State.PlayerControlFlags);
        var after = OpenCandidate(arc, export, candidate, native);
        Assert.Equal(before.Page, after.Page);
        Assert.Same(newcomer, arc.EntityByRecord(export.Newborn));

        TouchMap220Newborn(arc, export, newcomer);
        int resumeFrame = arc.Frame;
        arc.RunUntil(() => WarpDirector.Instance.HasPendingArrival, "birth relay requests departure");
        Assert.Contains(arc.Trace, t => t.Frame == resumeFrame && t.Slot == B && t.Pc == export.Producer + 9 && t.Opcode == 0x1a);
        Assert.Contains(arc.Trace, t => t.Slot == B && t.Pc == export.Producer + 33 && t.Opcode == 0x53);
        var arrival = WarpDirector.Instance.ArrivalRecordForTests;
        Assert.Equal(358u, arrival.MapIndex);
        Assert.True(HasFlag(InoaContact));
        int[] persistentFlags = ArcRun.State.GameFlags
            .SelectMany((word, index) => Enumerable.Range(0, 32)
                .Where(bit => (word & (1u << bit)) != 0).Select(bit => index * 32 + bit))
            .ToArray();
        Assert.Equal(new[] { (int)InoaGate, 0x0039, 0x003a, 0x003b }, persistentFlags);
        Assert.Empty(arc.SkippedOrExceeded);

        bool IsCandidateF(ArcInstruction t) => t.Slot == F && t.ProgramStart == export.CandidateF;
        bool IsOpeningFrame(ArcInstruction t) => t.Frame == before.Frame || t.Frame == after.Frame;
        Assert.DoesNotContain(arc.Trace, t => IsCandidateF(t) && !IsOpeningFrame(t));
        return new Map220Visit(before, after, arc.Frame, arc.Runner.ScriptRunCount, arrival, persistentFlags,
            arc.Trace.Where(t => !(IsCandidateF(t) && IsOpeningFrame(t))).ToArray());
    }

    private static void AssertSameVisit(Map220Visit legacy, Map220Visit native)
    {
        Assert.Equal(legacy.BeforeBirth, native.BeforeBirth);
        Assert.Equal(legacy.AfterBirth, native.AfterBirth);
        Assert.Equal((legacy.Frame, legacy.ScriptRuns, legacy.Arrival), (native.Frame, native.ScriptRuns, native.Arrival));
        Assert.Equal(legacy.PersistentFlags, native.PersistentFlags);
        Assert.Equal(legacy.RemainingTrace, native.RemainingTrace);
    }

    private sealed record Map220Visit(MenuTake BeforeBirth, MenuTake AfterBirth, int Frame, int ScriptRuns,
        (uint MapIndex, int PosX, int PosY, int PosZ, uint AnimationId, uint DirectionId, int EffectId) Arrival,
        int[] PersistentFlags, ArcInstruction[] RemainingTrace);

    [Fact]
    public void Map242BirthAndScriptedMessageOccurUnderLockAndRepeatWithoutCompletion()
    {
        var export = Load(242);
        string page;
        using (var arc = Enter(export, []))
        {
            Assert.NotNull(arc.Proxy.NavigationGrid);
            Assert.Null(arc.EntityByRecord(export.Newborn));
            var candidate = Find(arc, export.Candidate);
            page = OpenCandidate(arc, export, candidate).Page;
            ReachMap242DepartureWalk(arc, export, TriggerBirth(arc, export));
        }

        using var revisit = Enter(export, []);
        Assert.False(HasFlag(SeptimusCue));
        Assert.Null(revisit.EntityByRecord(export.Newborn));
        Assert.Equal(page, OpenCandidate(revisit, export, Find(revisit, export.Candidate)).Page);
        ReachMap242DepartureWalk(revisit, export, TriggerBirth(revisit, export));
    }

    [Fact]
    public void Map242SeededCompletedFlagPreventsBirth()
    {
        var export = Load(242);
        using var revisit = Enter(export, [(int)SeptimusDone]);
        revisit.PlaceHero(TriggerX, TriggerY, TriggerZ);
        for (int tick = 0; tick < 10; tick++)
        {
            revisit.OneFrame();
        }

        Assert.Contains(revisit.Trace, t => t.Slot == B && t.Pc == export.Producer && t.Opcode == 0x35);
        Assert.Null(revisit.EntityByRecord(export.Newborn));
        Assert.False(HasFlag(SeptimusCue));
        Assert.Equal((ushort)162, ArcRun.State.MapIdToInternalMapIndexTable[162]);
        OpenCandidate(revisit, export, Find(revisit, export.Candidate));
        Assert.DoesNotContain(revisit.Trace, t => t.Opcode == 0x2d);
    }

    private static void TouchMap220Newborn(ArcRun arc, Export export, EntityScriptProxy newcomer)
    {
        var director = DialogueDirector.Instance;
        long serial = director.OpenSerial;
        Assert.False(HasFlag(InoaContact));
        Reach(arc, newcomer, dx: -42, dy: 0, PadState.Right);
        Assert.False(HasFlag(InoaContact));
        int frame = arc.Frame;
        var heroAtContact = Position(arc.Hero);
        (int X, int Y, int Z)? placed = null;
        arc.OnInstruction = t =>
        {
            if (t.Frame == frame && t.Slot == F && t.Opcode == 0x64)
            {
                Assert.Equal(F, newcomer.EventTrigger);
                placed = Position(newcomer);
                Assert.Equal(heroAtContact, Position(arc.Hero));
            }
        };
        arc.OneFrame();
        arc.OnInstruction = null;
        Assert.Null(ArcRun.State.InteractLatchEntity);
        Assert.Equal(new[]
        {
            (B, export.Producer + 6, 0x36), (F, export.NewbornF, 0x64),
            (F, export.NewbornF + 8, 0x10), (F, export.NewbornF + 9, 0x05), (F, export.NewbornF + 12, 0xff),
        }, arc.Trace.Where(t => t.Frame == frame && (t.Slot == B && t.ProgramStart == export.Producer || t.Slot == F))
            .Select(t => (t.Slot, t.Pc, t.Opcode)));
        Assert.Equal((960, 192, 32), placed);
        Assert.True(HasFlag(InoaContact));
        Assert.Equal(Control.ControlLocked, ArcRun.State.PlayerControlFlags);
        Assert.Equal(serial, director.OpenSerial);
    }

    private static void ReachMap242DepartureWalk(ArcRun arc, Export export, EntityScriptProxy newcomer)
    {
        Assert.True(HasFlag(SeptimusCue));
        Assert.Equal((ushort)241, ArcRun.State.MapIdToInternalMapIndexTable[162]);
        Assert.Equal((912, 152, 32), Position(arc.Hero));
        Assert.Equal(Control.ControlLocked, ArcRun.State.PlayerControlFlags);
        var director = DialogueDirector.Instance;
        long serial = director.OpenSerial;
        int frame = arc.Frame;
        var latch = ArcRun.State.InteractLatchEntity;
        var active = arc.Proxy.ActiveCollisionEntity;
        arc.HoldDirections(PadState.Down);
        arc.Press(PadState.Square);
        Assert.Same(latch, ArcRun.State.InteractLatchEntity);
        Assert.Same(active, arc.Proxy.ActiveCollisionEntity);
        Assert.Equal(serial, director.OpenSerial);
        arc.RunUntil(() => director.IsOpen, "B opens the scripted message under lock");
        arc.ReleaseDirections();
        Assert.Equal((912, 152, 32), Position(arc.Hero));
        Assert.Equal(serial + 1, director.OpenSerial);
        Assert.False(HasFlag(SeptimusCue));
        Assert.Contains(arc.Trace, t => t.Slot == B && t.Pc == export.Producer + 74 && t.Opcode == 0x0d);
        Assert.Equal(Control.ControlLocked | Control.MessageBox, ArcRun.State.PlayerControlFlags);
        Assert.NotEqual((864, 392, 32), Position(newcomer));
        director.NotifyPresenterClosed();
        arc.RunUntil(() => arc.Trace.Any(t => t.Slot == B && t.Pc == export.Producer + 86), "B starts the 48-pixel departure walk");
        Assert.Same(newcomer, arc.EntityByRecord(export.Newborn));
        Assert.Equal(Control.ControlLocked, ArcRun.State.PlayerControlFlags);
        Assert.False(HasFlag(SeptimusDone));
        Assert.False(HasFlag(0x0121));
        arc.Press(PadState.Square);
        Assert.DoesNotContain(arc.Trace, t => t.Frame >= frame && t.Slot == F);
        Assert.Empty(arc.SkippedOrExceeded);
    }

    private static EntityScriptProxy TriggerBirth(ArcRun arc, Export export)
    {
        int birthPc = export.Producer + export.BirthOffset;
        EntityScriptProxy? newborn = null;
        arc.OnInstruction = t =>
        {
            if (t.Slot == B && t.Pc == birthPc && t.Opcode == 0x2d)
            {
                Assert.Null(newborn);
                newborn = Find(arc, export.Newborn);
                Assert.True(newborn.JoinsBirthTick);
                Assert.Equal(arc.Frame, t.Frame);
                bool first = export.Map == 220;
                Assert.Equal(first ? (960, 152, 32) : (864, 392, 32), Position(newborn));
                Assert.Equal(first ? 25 : 0x10c, newborn.SpriteType);
                Assert.Equal(first ? (24, 16, 32) : (20, 12, 32),
                    ((newborn.Width + 1) >> 16, (newborn.Height + 1) >> 16, (newborn.Depth + 1) >> 16));
                Assert.NotEqual(0u, newborn.Flags & EntityFlags.Collidable);
                Assert.Equal(!first, (newborn.Flags & EntityFlags.InteractRequiresButton) != 0);
                Assert.All(newborn.SpriteProgramIndexes, slot => Assert.Equal(0, slot));
                for (int slot = 0; slot < newborn.ProgramIndexes.Length; slot++)
                {
                    Assert.Equal(first && slot == F ? 132 : 0, newborn.ProgramIndexes[slot]);
                }
            }
        };
        arc.PlaceHero(TriggerX, TriggerY, TriggerZ);
        arc.RunUntil(() => newborn is not null, "authored birth");
        arc.OnInstruction = null;
        Assert.NotNull(newborn);
        Assert.Single(arc.Entities, e => e.EntityRefId == export.Newborn);
        Assert.Same(newborn, arc.EntityByRecord(export.Newborn));
        Assert.Contains(newborn, ((IScriptHost)arc.Proxy).Collidables);
        return newborn;
    }

    private static MenuTake OpenCandidate(ArcRun arc, Export export, EntityScriptProxy candidate, bool expectNative = false)
    {
        Assert.Equal(export.Map == 220 ? 133 : 131, candidate.ProgramIndexes[F]);
        if (export.Map == 220)
        {
            Reach(arc, candidate, dx: -11, dy: 30, PadState.Up);
            Assert.NotEqual(candidate.TargetDirection,
                ScriptHelper.GetDirectionToTarget(arc.Hero.PosX - candidate.PosX, arc.Hero.PosY - candidate.PosY));
        }
        else
        {
            Reach(arc, candidate, dx: 0, dy: 30, PadState.Up);
        }

        var director = DialogueDirector.Instance;
        long serial = director.OpenSerial;
        uint direction = candidate.TargetDirection;
        int frame = arc.Frame;
        var contact = Position(arc.Hero);
        arc.Press(PadState.Square);
        Assert.Same(candidate, ArcRun.State.InteractLatchEntity);
        Assert.Equal(F, candidate.MapEventProgramId);
        Assert.Null(candidate.LogicEntity);
        Assert.Equal(expectNative ? [] : [(export.CandidateF, export.CandidateF, 0x0d), (export.CandidateF, export.CandidateF + 3, 0xff)],
            arc.Trace.Where(t => t.Frame == frame && t.Slot == F).Select(t => (t.ProgramStart, t.Pc, t.Opcode)));
        Assert.Equal(direction, candidate.TargetDirection);
        Assert.Equal(serial + 1, director.OpenSerial);
        Assert.Equal(Control.MenuOpen, ArcRun.State.PlayerControlFlags);
        string? text = director.CurrentLineForTests?.Text;
        Assert.False(string.IsNullOrEmpty(text));
        director.NotifyPresenterClosed();
        arc.OneFrame();
        Assert.False(director.IsOpen);
        Assert.Equal(0u, ArcRun.State.PlayerControlFlags);
        return new MenuTake(frame, arc.Frame, candidate.EntityRefId, contact, Position(candidate), direction, text!);
    }

    private sealed record MenuTake(int Frame, int ClosedFrame, int Speaker, (int X, int Y, int Z) Contact,
        (int X, int Y, int Z) SpeakerPosition, uint Direction, string Page);

    private static void Reach(ArcRun arc, EntityScriptProxy actor, int dx, int dy, uint pad)
    {
        var (x, y, z) = Position(actor);
        arc.PlaceHero(x + dx, y + dy, z);
        int blockedSteps = arc.Hero.EntityBlockCount;
        arc.HoldDirections(pad);
        for (int tick = 0; tick < 30 && !ReferenceEquals(arc.Hero.XCollisionEntity, actor); tick++)
        {
            arc.OneFrame();
        }

        arc.ReleaseDirections();
        Assert.True(ReferenceEquals(arc.Hero.XCollisionEntity, actor),
            $"Expected contact with record {actor.EntityRefId} at {Position(actor)}; hero {Position(arc.Hero)}, contact {arc.Hero.XCollisionEntity?.EntityRefId}.");
        Assert.True(arc.Hero.EntityBlockCount > blockedSteps);
    }

    private static EntityScriptProxy Find(ArcRun arc, int id) => Assert.IsType<EntityScriptProxy>(arc.EntityByRecord(id));

    private static (int X, int Y, int Z) Position(EntityScriptProxy actor) => (actor.PosX >> 16, actor.PosY >> 16, actor.PosZ >> 16);

    private static bool HasFlag(uint flag) => (ArcRun.State.GetFlag(flag) & (1u << (int)(flag & 31))) != 0;

    private static ArcRun Enter(Export export, int[] flags) =>
        new(new ArcSpec($"NeighborBirth-{export.Map}", export.Zone, export.WorldName, flags,
            0, 0, 0, 1800, RealController: true, Prefabs: true,
            Arrival: new ArcArrival(180 << 16, 150 << 16, 16 << 16, GameState.ResetAnimationId, 0)),
            beforeInitialize: world =>
                world.Game!.AssetContentManager.RegisterAssetLoader(typeof(TileSetData), new AssetLoader<TileSetData>()),
            exportRoot: export.Root);

    private static Export Load(int map)
    {
        var root = DialogueTestAssets.FindExportRoot();
        var (document, _) = DialogueTestAssets.LoadExportedMap(root, map);
        var index = JsonSerializer.Deserialize<Dictionary<int, string>>(
            File.ReadAllText(Path.Combine(root, "Maps", "world-index.json")))!;
        var world = Path.Combine(root, index[map]);
        bool first = map == 220;
        int producer = document.EventCodesBTable[first ? 2 : 1];
        int birth = first ? 4 : 38;
        int newborn = first ? 3 : 2;
        Assert.Equal(new[] { 0x2d, newborn }, document.Codes[(producer + birth)..(producer + birth + 2)]);
        int candidateF = document.EventCodesFTable[first ? 5 : 3];
        int newbornF = first ? document.EventCodesFTable[4] : 0;
        Assert.Equal(new[] { 0x0d, 9, 0, 0xff }, document.Codes[candidateF..(candidateF + 4)]);
        return new Export(map, root, Directory.GetParent(Path.GetDirectoryName(world)!)!.Name,
            Path.GetFileNameWithoutExtension(world), producer, birth, newborn, first ? 5 : 4, candidateF, newbornF);
    }

    private sealed record Export(int Map, string Root, string Zone, string WorldName,
        int Producer, int BirthOffset, int Newborn, int Candidate, int CandidateF, int NewbornF);
}
