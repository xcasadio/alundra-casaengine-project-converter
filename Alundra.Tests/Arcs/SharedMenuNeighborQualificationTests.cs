using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Reflection;
using System.Text.Json;
using Alundra.Dialogues;
using Alundra.Entities;
using Alundra.Entities.Spawning;
using Alundra.Events;
using Alundra.Hero;
using Alundra.Items;
using Alundra.Maps;
using Alundra.Session;
using Alundra.Tests.Audio;
using Alundra.Tests.Support;
using CasaEngine.Framework.AI.Navigation;
using CasaEngine.Framework.Assets.TileMap;
using CasaEngine.Framework.Dialogue.Assets;
using CasaEngine.Framework.Dialogue.Runtime;
using Newtonsoft.Json.Linq;
using Xunit;
using Control = Alundra.Session.GameState.PlayerControlBits;

namespace Alundra.Tests.Arcs;

[Collection(MusicPlayerSingletonCollection.Name)]
public sealed class SharedMenuNeighborQualificationTests
{
    private const int A = ScriptHelper.ProgramALoad, B = ScriptHelper.ProgramBMap;
    private const int C = ScriptHelper.ProgramCTick, F = ScriptHelper.ProgramFInteract;
    private const uint RetainedControl = Control.ForcedWeapon;
    private const uint MoveIn = 0x83e9, HoldPosition = 0x83ea, MoveOut = 0x83eb;

    [Theory]
    [InlineData(199)]
    [InlineData(231)]
    public void ExportedMovementProducersRunInWorldCadence(int map)
    {
        var export = Load(map);
        var (nativeFirst, nativeRevisit) = ExerciseVisits(export, native: true);
        var (legacyFirst, legacyRevisit) = ExerciseVisits(export, native: false);
        AssertSameVisit(legacyFirst, nativeFirst);
        AssertSameVisit(legacyRevisit, nativeRevisit);
    }

    private static (Visit First, Visit Revisit) ExerciseVisits(Export export, bool native)
    {
        var (firstVisit, earned, signal) = ExerciseProductionPasses(export, native);
        bool first = export.Document.MapIndex == 199;
        using var revisit = EnterWorld(export, [(int)export.LoadFlag], first ? 13 : 14, first ? 19 : 18, () =>
        {
            // ArcRun resets its session; transport only the outcome of the first visit to the real map-entry reset.
            ArcRun.State.NumberOfItems[export.Item * 2 + 1] = earned;
            ArcRun.State.AddFlag(export.Signal, signal);
        });
        ConfigureFamily(revisit.Runner, native);
        Assert.False(HasFlag(ArcRun.State, export.Signal));
        AssertMovementGatesClear();
        Assert.Equal(1, PlayerManager.GetNumberOfItem(ArcRun.State, export.Item));
        Assert.True(HasFlag(ArcRun.State, export.LoadFlag));
        var neighbor = Assert.IsType<EntityScriptProxy>(revisit.EntityByRecord(first ? 2 : 3));
        var candidate = Assert.IsType<EntityScriptProxy>(revisit.EntityByRecord(4));
        revisit.OneFrame();
        Assert.Equal(EntityStatus.FlagToDestroy, neighbor.Status);
        revisit.OneFrame();
        Assert.Null(revisit.EntityByRecord(first ? 2 : 3));
        int candidateF = export.Document.EventCodesFTable[export.CandidateProgram & 127];
        var reopened = OpenCandidate(revisit, candidate, candidateF, native);
        Assert.Equal(firstVisit.Page, reopened.Page);
        int producer = export.Document.EventCodesBTable[first ? 2 : 3];
        int anchorC = export.Document.EventCodesCTable[1];
        Assert.Contains(revisit.Trace, t => t.Slot == B && t.Pc == producer + (first ? 0 : 1)
            && t.Opcode == (first ? 0x30 : 0x35));
        Assert.Contains(revisit.Trace, t => t.Slot == C && t.Pc == anchorC && t.Opcode == 0x30);
        Assert.DoesNotContain(revisit.Trace, t => (t.Slot == B || t.Slot == C) && t.Opcode is 0x05 or 0x06 or 0x5c or 0x82);
        AssertMovementGatesClear();
        return (firstVisit, CaptureVisit(revisit, reopened.Page, reopened.Frame));
    }

    private static (Visit First, short Earned, uint Signal) ExerciseProductionPasses(Export export, bool native)
    {
        int map = export.Document.MapIndex;
        bool first = map == 199;
        using var arc = EnterWorld(export, [], first ? 13 : 14, first ? 19 : 18);
        ConfigureFamily(arc.Runner, native);
        var anchor = Assert.IsType<EntityScriptProxy>(arc.EntityByRecord(0));
        var neighbor = Assert.IsType<EntityScriptProxy>(arc.EntityByRecord(first ? 2 : 3));
        var candidate = Assert.IsType<EntityScriptProxy>(arc.EntityByRecord(4));
        int producer = export.Document.EventCodesBTable[first ? 2 : 3];
        int relay = export.Document.EventCodesBTable[export.CandidateProgram & 127];
        int anchorC = export.Document.EventCodesCTable[1];
        int neighborC = export.Document.EventCodesCTable[export.NeighborProgram & 127];
        int neighborF = export.Document.EventCodesFTable[export.NeighborProgram & 127];
        int candidateF = export.Document.EventCodesFTable[export.CandidateProgram & 127];
        var writes = new List<GateWrite>();
        var placements = new List<(int Frame, int Pc, (int X, int Y, int Z) Position)>();
        arc.OnInstruction = t =>
        {
            if (t.Slot is B or C && t.Opcode is 0x05 or 0x06)
            {
                var codes = export.Document.Codes;
                uint flag = (uint)(codes[t.Pc + 1] | (codes[t.Pc + 2] << 8));
                if (flag is >= 0x83e8 and <= MoveOut || flag == export.LoadFlag)
                {
                    writes.Add(new GateWrite(t.Frame, t.Slot, t.Pc, flag, t.Opcode == 0x05));
                    Assert.Equal(t.Opcode == 0x05, HasFlag(ArcRun.State, flag));
                }
            }

            if (t.Slot == C && t.ProgramStart == neighborC && t.Opcode == 0x89)
            {
                placements.Add((t.Frame, t.Pc, Position(neighbor)));
            }
        };
        var director = DialogueDirector.Instance;
        var savedAdvance = director.AdvanceProviderForTests;
        director.AdvanceProviderForTests = _ => 6;
        try
        {
            arc.OneFrame(); // B has not yet started testing the entry area. Let A place the actors.
            var candidateOrigin = Position(candidate);
            var neighborOrigin = Position(neighbor);
            var anchorOrigin = Position(anchor);
            var beforePickup = OpenCandidate(arc, candidate, candidateF, native);
            Assert.False(HasFlag(ArcRun.State, export.LoadFlag));
            AssertMovementGatesClear();
            Assert.Empty(writes);
            Assert.Empty(placements);
            Assert.True(arc.Has(C, neighborC + (first ? 4 : 0), 0x36));
            arc.PlaceHero((first ? 13 : 14) * 24 + 12, (first ? 19 : 18) * 16 + 8, 16);
            arc.RunUntil(() => arc.Has(B, producer + (first ? 17 : 13), 0x5b), "producer lock");
            Assert.True((ArcRun.State.PlayerControlFlags & Control.ControlLocked) != 0);
            arc.PlaceHero((first ? 8 : 10) * 24 + 12, (first ? 10 : 12) * 16 + 8, 16);
            arc.RunUntil(() => arc.Has(B, producer + (first ? 47 : 43), 0x0b), "producer walk");
            while (!HasFlag(ArcRun.State, export.LoadFlag) && arc.Frame < arc.Spec.FrameLimit)
            {
                arc.OneFrameWithTheDialogueButton();
            }

            Assert.True(HasFlag(ArcRun.State, export.LoadFlag),
                arc.StuckMessage($"persistent completion, hero {Position(arc.Hero)}, anchor {Position(anchor)}"));
            arc.RunUntil(() => arc.Has(C, neighborC + (first ? 223 : 107), 0xff), "neighbor settles");
            arc.RunUntil(() => ArcRun.State.PlayerControlFlags == 0, "producer releases the hero");
            arc.LetGoOfTheDialogueButton();
            arc.OneFrame();
            AssertMovementGatesClear();
            Assert.Equal(0u, ArcRun.State.PlayerControlFlags);
            Assert.Equal(candidateOrigin, Position(candidate));
            Assert.NotEqual(anchorOrigin, Position(anchor));
            Assert.Equal(
                first
                    ? [(B, producer + 55, HoldPosition, true),
                       (C, anchorC + 48, MoveOut, true), (C, anchorC + 66, MoveOut, false),
                       (C, anchorC + 79, HoldPosition, false), (C, anchorC + 82, export.LoadFlag, true)]
                    : [(B, producer + 59, 0x83e8u, true), (C, anchorC + 44, 0x83e8u, false),
                       (B, producer + 68, MoveIn, true), (C, neighborC + 36, MoveIn, false),
                       (B, producer + 77, HoldPosition, true), (C, anchorC + 64, HoldPosition, false),
                       (B, producer + 86, MoveOut, true), (C, neighborC + 100, MoveOut, false),
                       (B, producer + 100, export.LoadFlag, true)],
                writes.Select(t => (t.Slot, t.Pc, t.Flag, t.Set)));
            Assert.NotEmpty(placements);
            var firstPlacement = placements[0];
            var movementStart = Assert.Single(writes, t => t.Set && t.Flag == (first ? MoveOut : MoveIn));
            Assert.Equal(movementStart.Frame, firstPlacement.Frame);
            Assert.Equal(neighborC + (first ? 7 : 3), firstPlacement.Pc);
            Assert.True(arc.FirstIndexOf(movementStart.Slot, movementStart.Pc, 0x05)
                < arc.FirstIndexOf(C, firstPlacement.Pc, 0x89));
            Assert.NotEqual(neighborOrigin, firstPlacement.Position);
            Assert.Contains(placements, p => p.Pc == neighborC + (first ? 209 : 91)
                && p.Position != firstPlacement.Position);
            var endOfMovementWrites = writes.Count;
            Assert.False(HasFlag(ArcRun.State, export.Signal));
            Assert.Equal(0, PlayerManager.GetNumberOfItem(ArcRun.State, export.Item));

            ReachFromSouth(arc, neighbor);
            int pickup = arc.Frame;
            arc.Press(PadState.Square);
            Assert.Equal(new[] { 0x05, 0x10, 0x59, 0x2e, 0xff },
                arc.Trace.Where(t => t.Frame == pickup && t.ProgramStart == neighborF && t.Slot == F).Select(t => t.Opcode));
            Assert.Contains(arc.Trace, t => t.Frame == pickup && t.Slot == B && t.Pc == relay && t.Opcode == 0x36);
            Assert.DoesNotContain(arc.Trace, t => t.Frame == pickup && t.ProgramStart == relay && t.Opcode == 0x5c);
            Assert.True(HasFlag(ArcRun.State, export.Signal));
            Assert.Equal(Control.ControlLocked, ArcRun.State.PlayerControlFlags);
            Assert.Equal(EntityStatus.FlagToDestroy, neighbor.Status);
            Assert.Same(candidate, arc.EntityByRecord(4));

            int selectionAttempts = arc.Trace.Count(t => t.Slot == F);
            long pickupSerial = director.OpenSerial;
            // A native attempt can refuse without a bytecode trace; RunScript still sets this field.
            candidate.MapEventProgramId = ScriptHelper.ProgramUnknown;
            // Both the pickup lock and its mode-1 box must reject a new Square press.
            PlaceSouthOf(arc, candidate);
            arc.Press(PadState.Up | PadState.Square);
            Assert.Equal(ScriptHelper.ProgramUnknown, candidate.MapEventProgramId);
            Assert.Equal(selectionAttempts, arc.Trace.Count(t => t.Slot == F));
            arc.RunUntil(() => director.IsOpen, "pickup relay box");
            Assert.Equal(pickupSerial + 1, director.OpenSerial);
            Assert.Equal(first ? 32 : 1, arc.Frame - 1 - pickup);
            Assert.Contains(arc.Trace, t => t.Frame == arc.Frame - 1 && t.Slot == B
                && t.ProgramStart == relay && t.Opcode == 0x5c);
            Assert.Equal(Control.ControlLocked | Control.MessageBox, ArcRun.State.PlayerControlFlags);
            Assert.Null(arc.EntityByRecord(first ? 2 : 3));
            int blockedSteps = arc.Hero.EntityBlockCount;
            var lockedOrigin = Position(arc.Hero);
            arc.HoldDirections(PadState.Up);
            for (int tick = 0; tick < 12; tick++)
            {
                arc.OneFrame();
            }

            arc.ReleaseDirections();
            arc.Press(PadState.Up | PadState.Square);
            Assert.Equal((lockedOrigin.X, lockedOrigin.Y), (arc.Hero.PosX, arc.Hero.PosY));
            Assert.Equal(blockedSteps, arc.Hero.EntityBlockCount);
            Assert.Equal(ScriptHelper.ProgramUnknown, candidate.MapEventProgramId);
            Assert.Equal(selectionAttempts, arc.Trace.Count(t => t.Slot == F));
            long serial = director.OpenSerial;
            while (ArcRun.State.PlayerControlFlags != 0 && arc.Frame < arc.Spec.FrameLimit)
            {
                arc.OneFrameWithTheDialogueButton();
            }

            Assert.Equal(0u, ArcRun.State.PlayerControlFlags);
            Assert.False(director.IsOpen);
            Assert.Equal(serial, director.OpenSerial);
            Assert.Equal(ScriptHelper.ProgramUnknown, candidate.MapEventProgramId);
            Assert.Equal(selectionAttempts, arc.Trace.Count(t => t.Slot == F));
            Assert.Equal(new[] { 0x51, 0x82, 0x11 }, arc.Trace
                .Where(t => t.Frame > pickup && t.Slot == B && t.ProgramStart == relay && t.Opcode is 0x51 or 0x82 or 0x11)
                .Select(t => t.Opcode));
            Assert.Equal(1, PlayerManager.GetNumberOfItem(ArcRun.State, export.Item));
            AssertMovementGatesClear();
            Assert.True(HasFlag(ArcRun.State, export.Signal));
            Assert.Equal(candidateOrigin, Position(candidate));
            arc.LetGoOfTheDialogueButton();
            arc.OneFrame();
            var afterPickup = OpenCandidate(arc, candidate, candidateF, native);
            Assert.Equal(beforePickup.Page, afterPickup.Page);
            Assert.Equal(endOfMovementWrites, writes.Count);
            var visit = CaptureVisit(arc, beforePickup.Page, beforePickup.Frame, afterPickup.Frame);
            return (visit, ArcRun.State.NumberOfItems[export.Item * 2 + 1], ArcRun.State.GetFlag(export.Signal) & Mask(export.Signal));
        }
        finally
        {
            director.AdvanceProviderForTests = savedAdvance;
        }
    }

    private sealed record GateWrite(int Frame, int Slot, int Pc, uint Flag, bool Set);

    private static ArcRun EnterWorld(Export export, int[] flags, int x, int y, Action? beforeEntry = null) =>
        new(new ArcSpec($"Producers-{export.Document.MapIndex}", export.Zone, export.WorldName, flags,
            0, 0, 0, 1800, RealController: true, Prefabs: true,
            Arrival: new ArcArrival((x * 24 + 12) << 16, (y * 16 + 8) << 16, 1 << 20, GameState.ResetAnimationId, 0)),
            beforeInitialize: _ => beforeEntry?.Invoke(), exportRoot: export.Root);

    private static void ConfigureFamily(EventProgramRunner runner, bool native)
    {
        Assert.True(runner.ImmediateLocalDialoguesEnabled);
        if (native)
        {
            return;
        }

        // WorldProxy constructs its own runner. Set its existing init-only switch before the first tick.
        var family = typeof(EventProgramRunner).GetProperty(nameof(EventProgramRunner.ImmediateLocalDialoguesEnabled),
            BindingFlags.Instance | BindingFlags.NonPublic)
            ?? throw new InvalidOperationException("The legacy comparison requires the existing family switch.");
        family.SetValue(runner, false);
    }

    private static void PlaceSouthOf(ArcRun arc, EntityScriptProxy actor) =>
        arc.PlaceHero(actor.PosX >> 16, (actor.PosY >> 16) + 30, actor.PosZ >> 16);

    private static void ReachFromSouth(ArcRun arc, EntityScriptProxy actor)
    {
        PlaceSouthOf(arc, actor);
        int blockedSteps = arc.Hero.EntityBlockCount;
        arc.HoldDirections(PadState.Up);
        for (int tick = 0; tick < 30 && !ReferenceEquals(arc.Hero.XCollisionEntity, actor); tick++)
        {
            arc.OneFrame();
        }

        arc.ReleaseDirections();
        Assert.True(ReferenceEquals(arc.Hero.XCollisionEntity, actor),
            $"Expected physical contact with record {actor.EntityRefId} at {Position(actor)}; hero {Position(arc.Hero)}, contact {arc.Hero.XCollisionEntity?.EntityRefId}.");
        Assert.True(arc.Hero.EntityBlockCount > blockedSteps);
    }

    private static (string Page, int Frame) OpenCandidate(ArcRun arc, EntityScriptProxy actor, int program, bool native)
    {
        ReachFromSouth(arc, actor);
        var director = DialogueDirector.Instance;
        long serial = director.OpenSerial;
        const uint direction = 13;
        actor.TargetDirection = direction;
        actor.MapEventProgramId = ScriptHelper.ProgramUnknown;
        arc.Runner.SharedProgramStateForTests.Parameters[1] = 71;
        int frame = arc.Frame;
        arc.Press(PadState.Square);
        Assert.Same(actor, ArcRun.State.InteractLatchEntity);
        Assert.Null(actor.LogicEntity); // No redirection: the dialogue uses the picked owner.
        Assert.Equal(F, actor.MapEventProgramId);
        Assert.Null(((IScriptHost)arc.Proxy).ActiveCollisionEntity);
        Assert.Equal(native ? [] : new[] { (program, 0x0d), (program + 3, 0xff) },
            arc.Trace.Where(t => t.Frame == frame && t.Slot == F).Select(t => (t.Pc, t.Opcode)));
        Assert.Equal(0, arc.Runner.SharedProgramStateForTests.Parameters[1]);
        Assert.Equal(serial + 1, director.OpenSerial);
        Assert.Equal(Control.MenuOpen, ArcRun.State.PlayerControlFlags);
        Assert.Equal(direction, actor.TargetDirection);
        string? text = director.CurrentLineForTests?.Text;
        Assert.False(string.IsNullOrEmpty(text));
        director.NotifyPresenterClosed();
        arc.OneFrame();
        Assert.Equal(0u, ArcRun.State.PlayerControlFlags);
        Assert.Equal(serial + 1, director.OpenSerial);
        return (text!, frame);
    }

    private sealed record Visit(string Page, int Frame, int ScriptRuns, int[] CandidateFrames, ArcInstruction[] RemainingTrace);

    private static Visit CaptureVisit(ArcRun arc, string page, params int[] candidateFrames) =>
        new(page, arc.Frame, arc.Runner.ScriptRunCount, candidateFrames,
            arc.Trace.Where(t => !(t.Slot == F && candidateFrames.Contains(t.Frame))).ToArray());

    private static void AssertSameVisit(Visit legacy, Visit native)
    {
        Assert.Equal((legacy.Page, legacy.Frame, legacy.ScriptRuns), (native.Page, native.Frame, native.ScriptRuns));
        Assert.Equal(legacy.CandidateFrames, native.CandidateFrames);
        Assert.Equal(legacy.RemainingTrace, native.RemainingTrace);
    }

    private static void AssertMovementGatesClear()
    {
        foreach (var flag in new[] { 0x83e8u, MoveIn, HoldPosition, MoveOut })
        {
            Assert.False(HasFlag(ArcRun.State, flag), $"Movement flag 0x{flag:X4} is still set.");
        }
    }

    private static bool HasFlag(GameState state, uint flag) => (state.GetFlag(flag) & Mask(flag)) != 0;

    [Theory]
    [InlineData(199, false, false, false, false)]
    [InlineData(199, false, true, false, false)]
    [InlineData(199, true, false, true, false)]
    [InlineData(199, true, true, true, true)]
    [InlineData(231, false, false, false, false)]
    [InlineData(231, false, true, false, true)]
    [InlineData(231, true, false, true, false)]
    [InlineData(231, true, true, false, true)]
    public void ExportedLoadSelectsTheExpectedPositionAndLifetime(int map, bool flag, bool ownsItem, bool moves, bool destroys)
    {
        var export = Load(map);
        var state = new GameState();
        if (flag)
        {
            SetFlag(state, export.LoadFlag);
        }

        if (ownsItem)
        {
            state.NumberOfItems[export.Item * 2 + 1] = 1;
        }

        var director = DialogueDirector.Instance;
        director.ResetForTests();
        try
        {
            var scene = new Scene(export, state, director);
            var origin = Position(scene.Neighbor);
            var candidatePosition = Position(scene.Candidate);
            scene.Tick();

            var trace = scene.Trace.Where(t => t.Slot == A).ToArray();
            Assert.NotEmpty(trace);
            Assert.Equal(map == 231 && destroys ? 0x00 : 0xff, trace[^1].Opcode);
            Assert.Equal(moves, trace.Any(t => t.Opcode == 0x64));
            Assert.Equal(moves, origin != Position(scene.Neighbor));
            Assert.Equal(destroys, trace.Any(t => t.Opcode == 0x2e));
            Assert.Equal(destroys ? EntityStatus.FlagToDestroy : EntityStatus.Normal, scene.Neighbor.Status);
            Assert.Equal(destroys ? new[] { scene.Neighbor } : [], scene.Destructions);
            Assert.Equal(candidatePosition, Position(scene.Candidate));
            Assert.False(scene.Flag(export.Signal));
            Assert.DoesNotContain(scene.Trace, t => t.Slot == F);
            Assert.Equal(0, scene.Runner.NativeHandlerRunCount);
        }
        finally
        {
            director.ResetForTests();
        }
    }

    [Theory]
    [InlineData(199)]
    [InlineData(231)]
    public void ExportedMovementPickupRelayAndRevisitDoNotCaptureTheCandidate(int map)
    {
        var export = Load(map);
        Assert.Equal(ExerciseIsolatedPasses(export, native: false), ExerciseIsolatedPasses(export, native: true));
    }

    private static (string Page, uint Direction, uint Control) ExerciseIsolatedPasses(Export export, bool native)
    {
        int map = export.Document.MapIndex;
        var state = new GameState { PlayerControlFlags = RetainedControl };
        SetFlag(state, export.LoadFlag);
        var director = DialogueDirector.Instance;
        director.ResetForTests();
        var savedAdvance = director.AdvanceProviderForTests;
        director.AdvanceProviderForTests = _ => 6;
        try
        {
            var scene = new Scene(export, state, director, native);
            scene.Tick();
            scene.Tick();
            Assert.Equal(new[] { B, C }, scene.StepsThisTick.Select(t => t.Slot).Distinct());
            Assert.Equal(0, scene.StepsThisTick.Single(t => t.Opcode == 0x36 && t.Slot == C).Size);
            Assert.Equal(EntityStatus.Normal, scene.Neighbor.Status);
            var before = ExerciseCandidate(scene);

            ExerciseMovement(scene);
            int relayPc = scene.Relay.EventData.CodeIndex;
            Assert.Equal(scene.RelayStart, relayPc);
            Assert.False(scene.Flag(export.Signal));
            Assert.Empty(scene.Destructions);

            scene.Player.TargetAnimationId = 42;
            scene.Tick(scene.Neighbor);
            int fTick = scene.Clock;
            Assert.Equal((B, 0x36, 0), (scene.StepsThisTick[0].Slot, scene.StepsThisTick[0].Opcode, scene.StepsThisTick[0].Size));
            Assert.Equal(new[] { 0x05, 0x10, 0x59, 0x2e, 0xff },
                scene.StepsThisTick.Where(t => t.Slot == F).Select(t => t.Opcode));
            Assert.Equal(relayPc, scene.Relay.EventData.CodeIndex);
            Assert.True(scene.Flag(export.Signal));
            Assert.Equal(0u, state.GetFlag(export.Signal & 0x7fff) & Mask(export.Signal));
            Assert.Equal(RetainedControl | Control.ControlLocked, state.PlayerControlFlags);
            Assert.Equal(0u, scene.Player.TargetAnimationId);
            Assert.Same(scene.Neighbor, Assert.Single(scene.Destructions));
            Assert.Equal(EntityStatus.FlagToDestroy, scene.Neighbor.Status);
            Assert.Equal(EntityStatus.Normal, scene.Candidate.Status);
            Assert.False(director.IsOpen);

            long serial = director.OpenSerial;
            scene.Until(() => director.IsOpen);
            Assert.Equal(map == 199 ? 32 : 1, scene.Clock - fTick);
            Assert.DoesNotContain(scene.Neighbor, scene.SpawnedEntities);
            Assert.Contains(scene.StepsThisTick, t => t.Slot == B && t.Opcode == 0x5c && t.Size == 4);
            Assert.Equal(4, director.CloseMaskForTests);
            Assert.Equal(RetainedControl | Control.ControlLocked | Control.MessageBox, state.PlayerControlFlags);
            Assert.Equal(serial + 1, director.OpenSerial);
            AssertRefusal(scene);
            scene.Until(() => state.PlayerControlFlags == RetainedControl);
            Assert.False(director.IsOpen);
            var relay = scene.Trace.Where(t => t.Slot == B && t.Tick > fTick).ToArray();
            var scriptClose = Assert.Single(relay, t => t.Opcode == 0x51);
            var grant = Assert.Single(relay, t => t.Opcode == 0x82);
            var unlock = Assert.Single(relay, t => t.Opcode == 0x11);
            Assert.True(Array.IndexOf(relay, scriptClose) < Array.IndexOf(relay, grant));
            Assert.True(Array.IndexOf(relay, grant) < Array.IndexOf(relay, unlock));
            Assert.Equal(1, PlayerManager.GetNumberOfItem(state, export.Item));

            for (int tick = 0; tick < 5; tick++)
            {
                scene.Tick();
            }

            Assert.Equal(serial + 1, director.OpenSerial);
            Assert.Single(scene.Destructions);
            Assert.True(before == ExerciseCandidate(scene), "The shared menu changed after the pickup relay.");
            Assert.True(scene.Flag(export.Signal));

            var revisit = new Scene(export, state, director, native);
            Assert.False(revisit.Flag(export.Signal));
            Assert.True(revisit.Flag(export.LoadFlag));
            Assert.Equal(1, PlayerManager.GetNumberOfItem(state, export.Item));
            revisit.Tick();
            Assert.Same(revisit.Neighbor, Assert.Single(revisit.Destructions));
            Assert.Equal(EntityStatus.FlagToDestroy, revisit.Neighbor.Status);
            Assert.True(before == ExerciseCandidate(revisit), "The shared menu changed on map reentry.");
            Assert.DoesNotContain(revisit.Trace, t => t.Slot == B && t.Opcode is 0x5c or 0x82 or 0x11);
            Assert.Equal(RetainedControl, state.PlayerControlFlags);
            Assert.Equal(0, scene.Runner.NativeHandlerRunCount + revisit.Runner.NativeHandlerRunCount);
            return before;
        }
        finally
        {
            director.ResetForTests();
            director.AdvanceProviderForTests = savedAdvance;
        }
    }

    private static void ExerciseMovement(Scene scene)
    {
        var candidate = Position(scene.Candidate);
        var neighbor = Position(scene.Neighbor);
        var anchor = Position(scene.Anchor);
        int cStart = scene.Neighbor.EventProgramState.CodeIndex;
        // The other map events and record 0 supply these gates in play; this harness controls their timing.
        if (scene.Map == 231)
        {
            SetFlag(scene.State, MoveIn);
            scene.Until(() => !scene.Flag(MoveIn), maxTicks: 150);
            scene.Until(() => scene.Neighbor.EventProgramState.CodeIndex == cStart + 41);
            SetFlag(scene.State, HoldPosition);
            int pulses = scene.Trace.Count(t => t.Slot == C && t.Opcode == 0x30);
            scene.Until(() => scene.Trace.Count(t => t.Slot == C && t.Opcode == 0x30) >= pulses + 2);
            scene.State.SetFlag(HoldPosition, ~Mask(HoldPosition));
            scene.Until(() => scene.Neighbor.EventProgramState.CodeIndex == cStart + 61);
        }

        SetFlag(scene.State, MoveOut);
        scene.Until(() => scene.StepsThisTick.Any(t => t.Slot == C && t.Opcode == 0x89));
        Assert.NotEqual(neighbor, Position(scene.Neighbor));
        Assert.Contains(scene.Trace, t => t.Slot == C && t.Opcode == 0x37 && t.Size == 0);
        scene.Until(() => scene.StepsThisTick.Any(t => t.Slot == C && t.Opcode == 0x30)
            || !scene.Flag(MoveOut), maxTicks: 150);
        if (scene.Map == 199)
        {
            scene.State.SetFlag(MoveOut, ~Mask(MoveOut));
        }

        scene.Until(() => scene.StepsThisTick.Any(t => t.Slot == C && t.Opcode == 0xff), maxTicks: 150);
        Assert.False(scene.Flag(MoveOut));
        Assert.Equal(anchor, Position(scene.Anchor));
        Assert.Equal(candidate, Position(scene.Candidate));
        Assert.Equal(EntityStatus.Normal, scene.Neighbor.Status);
    }

    private static (string Page, uint Direction, uint Control) ExerciseCandidate(Scene scene)
    {
        Assert.False(scene.Director.IsOpen);
        scene.Director.OpenComposed("Busy test box", controlMode: 1);
        long serial = scene.Director.OpenSerial;
        uint direction = scene.Candidate.TargetDirection;
        AssertRefusal(scene);
        scene.Director.NotifyPresenterClosed();
        scene.Tick();
        Assert.DoesNotContain(scene.StepsThisTick, t => t.Slot == F);
        Assert.False(scene.Director.IsOpen);

        scene.Tick(scene.Candidate);
        Assert.Equal(scene.Runner.ImmediateLocalDialoguesEnabled ? [] : new[] { (scene.CandidateStart, 0x0d, 3), (scene.CandidateStart + 3, 0xff, 0) },
            scene.StepsThisTick.Where(t => t.Slot == F).Select(t => (t.Pc, t.Opcode, t.Size)));
        Assert.Equal(0, scene.Runner.SharedProgramStateForTests.Parameters[1]);
        Assert.Equal(serial + 1, scene.Director.OpenSerial);
        Assert.Equal(direction, scene.Candidate.TargetDirection);
        Assert.Equal(RetainedControl | Control.MenuOpen, scene.State.PlayerControlFlags);
        string? text = scene.Director.CurrentLineForTests?.Text;
        Assert.False(string.IsNullOrEmpty(text));
        var accepted = (text!, direction, scene.State.PlayerControlFlags);
        scene.Tick();
        Assert.Empty(scene.StepsThisTick);
        scene.Director.NotifyPresenterClosed();
        scene.Tick();
        Assert.Equal(RetainedControl, scene.State.PlayerControlFlags);
        Assert.DoesNotContain(scene.StepsThisTick, t => t.Slot == F);
        Assert.Equal(serial + 1, scene.Director.OpenSerial);
        return accepted;
    }

    private static void AssertRefusal(Scene scene)
    {
        long serial = scene.Director.OpenSerial;
        uint control = scene.State.PlayerControlFlags;
        uint direction = scene.Candidate.TargetDirection;
        scene.Candidate.MapEventProgramId = ScriptHelper.ProgramUnknown;
        scene.Runner.SharedProgramStateForTests.Parameters[1] = 71;
        scene.Tick(scene.Candidate);
        Assert.Equal(F, scene.Candidate.MapEventProgramId);
        Assert.Equal(scene.Runner.ImmediateLocalDialoguesEnabled ? [] : new[] { (scene.CandidateStart, 0x0d, 0) },
            scene.StepsThisTick.Where(t => t.Slot == F).Select(t => (t.Pc, t.Opcode, t.Size)));
        Assert.Equal(71, scene.Runner.SharedProgramStateForTests.Parameters[1]);
        Assert.Equal(serial, scene.Director.OpenSerial);
        Assert.Equal(control, scene.State.PlayerControlFlags);
        Assert.Equal(direction, scene.Candidate.TargetDirection);
    }

    private static (int X, int Y, int Z) Position(EntityScriptProxy entity) => (entity.PosX, entity.PosY, entity.PosZ);
    private static uint Mask(uint flag) => 1u << (int)(flag & 31);
    private static void SetFlag(GameState state, uint flag) => state.AddFlag(flag, Mask(flag));

    private static Export Load(int map)
    {
        var root = DialogueTestAssets.FindExportRoot();
        var (document, asset) = DialogueTestAssets.LoadExportedMap(root, map);
        var index = JsonSerializer.Deserialize<Dictionary<int, string>>(
            File.ReadAllText(Path.Combine(root, "Maps", "world-index.json")));
        Assert.NotNull(index);
        var world = Path.Combine(root, index[map]);
        var tileMap = new TileMapData();
        tileMap.Load(JObject.Parse(File.ReadAllText(Path.Combine(
            Path.GetDirectoryName(world)!, "tilemap", Path.GetFileNameWithoutExtension(world) + ".tileMap"))));
        var entities = tileMap.ObjectLayers.Single(l => l.Name == "Entities").Objects;
        var mapEvents = tileMap.ObjectLayers.Single(l => l.Name == "MapEvents").Objects;
        bool first = map == 199;
        int id = first ? 2 : 3;
        var anchor = Assert.Single(entities, r => r.CustomProperties["Index"] == "0");
        var neighbor = Assert.Single(entities, r => r.CustomProperties["Index"] == id.ToString());
        var candidate = Assert.Single(entities, r => r.CustomProperties["Index"] == "4");
        var relay = Assert.Single(mapEvents, r => r.CustomProperties["Index"] == id.ToString());
        int nProgram = first ? 230 : 131;
        int program = first ? 131 : 132;
        var start = document.EventCodesFTable[program & 127];
        Assert.Equal(new[] { 0x0d, 9, 0, 0xff }, document.Codes[start..(start + 4)]);
        var shared = DialogueTestAssets.LoadFromDisk(Path.Combine(root, "Dialogues", "Shared.dialogue"));
        Assert.True(global::Yarn.Program.Parser.ParseFrom(shared.ProgramBytes).Nodes.ContainsKey("Shared_S009"));
        Assert.True(shared.TryGetLineText("line:Shared_S009_p0", out _));
        return new Export(root, Directory.GetParent(Path.GetDirectoryName(world)!)!.Name, Path.GetFileNameWithoutExtension(world),
            document, asset, shared, new ItemTables(root), anchor, neighbor, candidate, relay,
            nProgram, program, first ? 0x0021u : 0x0102u, first ? 0x8066u : 0x8003u, first ? 9 : 5);
    }

    private sealed record Export(string Root, string Zone, string WorldName,
        EventProgramDocument Document, DialogueAsset LocalAsset, DialogueAsset SharedAsset, ItemTables ItemTables,
        TileMapObjectData Anchor, TileMapObjectData Neighbor, TileMapObjectData Candidate, TileMapObjectData Relay,
        int NeighborProgram, int CandidateProgram, uint LoadFlag, uint Signal, int Item);

    private sealed record Step(int Tick, int Slot, int Pc, int Opcode, int Size);

    private sealed class Scene : IScriptHost, IEntityWorldContext
    {
        private readonly WorldProxy _destruction = new();
        private readonly List<EntityScriptProxy> _spawned;

        public Scene(Export export, GameState state, DialogueDirector director, bool native = true)
        {
            Map = export.Document.MapIndex;
            State = state;
            State.InstallForMapEntry();
            Director = director;
            director.AttachToWorld(new DialogueService(), state);
            director.InstallForMapEntry();
            ItemTables = export.ItemTables;
            Runner = new EventProgramRunner(export.Document, state, this)
            {
                ImmediateLocalDialoguesEnabled = native,
                MapDialogueAsset = export.LocalAsset,
                SharedDialogueAsset = export.SharedAsset,
                TraceSink = t => Trace.Add(new Step(Clock, t.ProgramSlot, t.CodeIndex, t.Opcode, t.Size)),
            };
            Neighbor = Spawn(export.Neighbor);
            Candidate = Spawn(export.Candidate);
            Anchor = Spawn(export.Anchor);
            Assert.Equal(new[] { export.NeighborProgram, 0, export.NeighborProgram, 0, 0, export.NeighborProgram }, Neighbor.ProgramIndexes);
            Assert.Equal(new[] { 0, 0, 0, 0, 0, export.CandidateProgram }, Candidate.ProgramIndexes);
            Candidate.TargetDirection = 13;
            _spawned = [Player, Anchor, Neighbor, Candidate];
            int Field(string key) => int.Parse(export.Relay.CustomProperties[key]);
            int program = Field("EventCodesBIndex");
            Assert.Equal(export.CandidateProgram, program);
            Relay = new MapEvent
            {
                Id = Field("Index"), Entity = Player, X1 = Field("X1"), Y1 = Field("Y1"),
                X2 = Field("X2"), Y2 = Field("Y2"), ProgramBMap = program, OriginalProgramBMap = program,
            };
            Assert.Equal(Neighbor.EntityRefId, Relay.Id);
            RelayStart = export.Document.EventCodesBTable[program & 127];
            CandidateStart = export.Document.EventCodesFTable[export.CandidateProgram & 127];
            Player.TileX = Relay.X1;
            Player.TileY = Relay.Y1;
        }

        public int Map { get; }
        public int Clock { get; private set; }
        public GameState State { get; }
        GameState IScriptHost.GameState => State;
        public ItemTables ItemTables { get; }
        public DialogueDirector Director { get; }
        IDialogueDirector IEntityWorldContext.DialogueDirector => Director;
        public EventProgramRunner Runner { get; }
        IEventProgramRunner IScriptHost.Runner => Runner;
        public EntityScriptProxy Player { get; } = new() { IsPlayer = true, EntityRefId = -1, Status = EntityStatus.Normal };
        public EntityScriptProxy PlayerEntity => Player;
        public EntityScriptProxy Neighbor { get; }
        public EntityScriptProxy Candidate { get; }
        public EntityScriptProxy Anchor { get; }
        public MapEvent Relay { get; }
        public int RelayStart { get; }
        public int CandidateStart { get; }
        public IReadOnlyList<EntityScriptProxy> SpawnedEntities => _spawned;
        public List<EntityScriptProxy> Destructions { get; } = [];
        public List<Step> Trace { get; } = [];
        public Step[] StepsThisTick => Trace.Where(t => t.Tick == Clock).ToArray();
        public EntityScriptProxy? ActiveCollisionEntity { get; set; }
        public EntityScriptProxy? EntityFollowedByCamera { get; set; }
        public HeroController? PlayerController => null;
        public NavigationGrid2D? NavigationGrid => null;
        public IReadOnlyList<EntityScriptProxy> Collidables => [];
        public bool Flag(uint flag) => (State.GetFlag(flag) & Mask(flag)) != 0;

        public void Tick(EntityScriptProxy? interaction = null)
        {
            Clock++;
            Director.Pass(squareHeld: false, squarePressed: false);
            WorldProxy.RunMapEventsPass(Player, [Relay], Runner, State.PlayerControlFlags);
            if ((State.PlayerControlFlags & Control.GameplayBlockedMask) == 0)
            {
                _spawned.RemoveAll(e => e.Status == EntityStatus.FlagToDestroy);
                ActiveCollisionEntity = interaction;
                if (_spawned.Contains(Neighbor))
                {
                    Neighbor.TickPrograms();
                }

                Candidate.TickPrograms();
                Assert.Null(ActiveCollisionEntity);
            }
        }

        public void Until(Func<bool> done, int maxTicks = 600)
        {
            for (int tick = 0; tick < maxTicks && !done(); tick++)
            {
                Tick();
            }

            Assert.True(done(), $"Map {Map} did not reach the expected state by tick {Clock} (relay +{Relay.EventData.CodeIndex - RelayStart}).");
        }

        private EntityScriptProxy Spawn(TileMapObjectData record)
        {
            var entity = new EntityScriptProxy { ScriptHost = this };
            EntitySpawnFactory.ApplyRecord(record, entity);
            return entity;
        }

        public void DestroyEntity(EntityScriptProxy entity)
        {
            Assert.Same(Neighbor, entity);
            Destructions.Add(entity);
            _destruction.DestroyEntity(entity);
        }

        public int LogicTicksThisFrame(float elapsedTime) => 1;
        public EntityScriptProxy? SpawnEntityByRecordId(EntityScriptProxy entity, int record) => throw new NotSupportedException();
        public void SetForcedCameraLookAt(int x, int y, int z) => throw new NotSupportedException();
        public void DestroyEntity(EntityScriptProxy entity, int effectId) => throw new NotSupportedException();
    }
}
