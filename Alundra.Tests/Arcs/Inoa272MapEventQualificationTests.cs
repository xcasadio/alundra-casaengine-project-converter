#nullable enable
using System;
using System.Collections.Generic;
using System.Linq;
using Alundra.Dialogues;
using Alundra.Dialogues.Yarn;
using Alundra.Entities;
using Alundra.Events;
using Alundra.Hero;
using Alundra.Session;
using Alundra.Tests.Audio;
using Alundra.Tests.Support;
using Alundra.Transitions;
using CasaEngine.Framework.Assets;
using CasaEngine.Framework.Assets.TileMap;
using CasaEngine.Framework.Dialogue.Assets;
using CasaEngine.Framework.Dialogue.Yarn;
using CasaEngine.Framework.Scene.Entities.Components;
using Xunit;
using Xunit.Abstractions;
using Control = Alundra.Session.GameState.PlayerControlBits;

namespace Alundra.Tests.Arcs;

[Collection(MusicPlayerSingletonCollection.Name)]
public sealed class Inoa272MapEventQualificationTests(ITestOutputHelper output)
{
    private const int A = ScriptHelper.ProgramALoad, B = ScriptHelper.ProgramBMap;
    private const int C = ScriptHelper.ProgramCTick, F = ScriptHelper.ProgramFInteract;
    private const int ProducerPc = 28, Child0Pc = 136, Child1Pc = 188, Chest = 11;
    private const int EntryBudget = 12, SceneBudget = 2400;
    private const int RampBudget = 32, AisleBudget = 140, TraverseBudget = 80, ChestApproachBudget = 48;
    private const uint Complete = 75, StartChild0 = 0x8000, StartChild1 = 0x8002;

    [Fact]
    public void Map272FirstVisitEntersTheLegacyMapEventFromTheWestPadRoute() =>
        ReplayMapEvent(DialogueTestAssets.FindExportRoot());

    [Fact]
    public void Map272ReconstructedPortalArrivalStopsAtTheFirstWestWingObstacle()
    {
        var (reconstructed, arrival, _) = ReconstructPortalArrival("Inoa272-PortalChest", RampBudget + AisleBudget + TraverseBudget);
        using var arc = reconstructed;
        ObserveReconstructedArrival(arc, arrival);
        var controller = Assert.IsType<CharacterControllerComponent>(arc.Hero.Controller);
        var chest = Assert.IsType<EntityScriptProxy>(arc.EntityByRecord(Chest));
        var director = DialogueDirector.Instance;
        var serial = director.OpenSerial;

        WalkToWestWingRow(arc, controller, 168);
        Assert.Equal((130, 13, 10), (arc.Frame, arc.Hero.TileX, arc.Hero.TileY));
        Assert.False(Walk(arc, controller, PadState.Left, TraverseBudget, () => arc.Hero.PosX <= 171 << 16));

        Assert.Equal(173, arc.Frame);
        Assert.Equal((226, 166.875, 16), Position(arc.Hero));
        Assert.Equal((9, 10), (arc.Hero.TileX, arc.Hero.TileY));
        Assert.Equal(-2.4375f, controller.LastContact.RequestedH1Amount);
        Assert.Equal(-0.03125f, controller.LastContact.ActualH1Amount);
        Assert.True(controller.LastContact.H1Curtailed);
        Assert.False(controller.LastContact.H2Curtailed);
        Assert.Null(controller.LastContact.H1Obstacle);
        Assert.Null(arc.Hero.XCollisionEntity);
        Assert.Null(ArcRun.State.InteractLatchEntity);
        Assert.Equal(0u, ArcRun.State.PlayerControlFlags);
        Assert.False(director.IsOpen);
        Assert.Equal(serial, director.OpenSerial);
        Assert.False(WarpDirector.Instance.HasPendingArrival);
        Assert.Equal(EntityStatus.Normal, chest.Status);
        Assert.Equal((180, 120, 16), Position(chest));
        Assert.Equal(2u, chest.TargetAnimationId);
        Assert.Equal(new[] { (0, 24), (0, 26) }, Visits(arc, A, 24, [24, 26]));
        Assert.DoesNotContain(arc.Trace, t => t.Slot is B or C or F);
        Assert.Empty(arc.SkippedOrExceeded);
    }

    [Fact]
    public void Map272ChestNativeMatchesLegacyViaRow11AfterTheMapEvent()
    {
        var legacy = ReplayRow11(native: false);
        var native = ReplayRow11(native: true);
        legacy.BeforePortal.AssertMatches(native.BeforePortal);
        legacy.Chest.AssertMatches(native.Chest);
    }

    private (Inoa272DispatchComparison.Visit BeforePortal, Inoa272DispatchComparison.Visit Chest) ReplayRow11(bool native)
    {
        var (reconstructed, arrival, beforePortal) = ReconstructPortalArrival("Inoa272-PortalChest-Row11", 600, native, compareB: true);
        using var arc = reconstructed;
        arc.ConfigureImmediateDialogueDispatch(native);
        ObserveReconstructedArrival(arc, arrival);
        var controller = Assert.IsType<CharacterControllerComponent>(arc.Hero.Controller);
        var chest = Assert.IsType<EntityScriptProxy>(arc.EntityByRecord(Chest));
        var director = DialogueDirector.Instance;
        long serial = director.OpenSerial;
        var comparison = new Inoa272DispatchComparison(arc);

        WalkToWestWingRow(arc, controller, 184);
        Assert.Equal((120, 13, 11), (arc.Frame, arc.Hero.TileX, arc.Hero.TileY));
        Assert.True(Walk(arc, controller, PadState.Left, TraverseBudget, () => arc.Hero.PosX <= 171 << 16));
        Assert.Equal((185, 7, 11), (arc.Frame, arc.Hero.TileX, arc.Hero.TileY));
        int blocksBefore = arc.Hero.EntityBlockCount;
        Assert.True(Walk(arc, controller, PadState.Up, ChestApproachBudget, () => ReferenceEquals(chest, arc.Hero.XCollisionEntity)));

        Assert.Equal(216, arc.Frame);
        Assert.Equal((168.75, 135, 16), Position(arc.Hero));
        Assert.Equal((180, 120, 16), Position(chest));
        Assert.Same(chest, arc.Hero.XCollisionEntity);
        Assert.Same(chest.OwnerEntity, controller.LastContact.H2Obstacle);
        Assert.Equal(blocksBefore + 1, arc.Hero.EntityBlockCount);
        Assert.True(controller.LastContact.H2Curtailed);
        Assert.Null(controller.LastContact.H1Obstacle);
        Assert.Equal(EntityStatus.Normal, chest.Status);
        Assert.Equal(2u, chest.TargetAnimationId);
        Assert.Null(ArcRun.State.InteractLatchEntity);
        Assert.Equal(0u, ArcRun.State.PlayerControlFlags);
        Assert.False(director.IsOpen);
        Assert.Equal(serial, director.OpenSerial);
        Assert.DoesNotContain(arc.Trace, t => t.Slot == F);
        uint direction = chest.TargetDirection;
        uint towardHero = ScriptHelper.GetDirectionToTarget(arc.Hero.PosX - chest.PosX, arc.Hero.PosY - chest.PosY);
        int take = arc.Frame;
        output.WriteLine($"Contact at {take}: hero {Position(arc.Hero)}, chest {Position(chest)}, direction {direction}, toward hero {towardHero}.");
        Assert.Equal((0u, 3u), (direction, towardHero));

        var shared = Assert.IsType<DialogueAsset>(arc.Runner.SharedDialogueAsset);
        Assert.True(shared.TryGetLineText("line:Shared_S009_p0", out var rawPage));
        var page = DialogueCapturePresenter.ToFont3Text(YarnLineTextParser.Parse(rawPage));
        Assert.False(string.IsNullOrEmpty(page));
        arc.Press(PadState.Square);
        Assert.Same(chest, ArcRun.State.InteractLatchEntity);
        Assert.Equal(F, chest.MapEventProgramId);
        Assert.True(director.IsOpen);
        Assert.Equal(serial + 1, director.OpenSerial);
        Assert.Equal(page, director.CurrentLineForTests?.Text);
        Assert.Equal(Control.MenuOpen, ArcRun.State.PlayerControlFlags);
        Assert.Equal(0u, ArcRun.State.PlayerControlFlags & Control.MessageBox);
        Assert.Equal(direction, chest.TargetDirection);

        arc.RunUntilPressingTheButtonOnEveryDialogueFrame(() => !director.IsOpen, "the chest menu closes from the pad");
        int closed = arc.Frame;
        Assert.Equal(364, closed);
        arc.OneFrame();
        Assert.Equal(0u, ArcRun.State.PlayerControlFlags);
        int yBeforeRetreat = arc.Hero.PosY;
        arc.Press(PadState.Down);
        Assert.True(arc.Hero.PosY > yBeforeRetreat, "Down must move the hero after the menu closes.");
        Assert.Equal(366, arc.Frame);
        Assert.Equal(0u, ArcRun.State.PlayerControlFlags);
        Assert.Equal(direction, chest.TargetDirection);
        Assert.Equal(serial + 1, director.OpenSerial);
        Assert.False(director.IsOpen);
        Assert.False(WarpDirector.Instance.HasPendingArrival);
        Assert.Equal(new[] { (0, 24), (0, 26) }, Visits(arc, A, 24, [24, 26]));
        Assert.DoesNotContain(arc.Trace, t => t.Slot is B or C);
        Assert.Empty(arc.SkippedOrExceeded);
        output.WriteLine($"Opened at tick {take}, closed at sample {closed}, moved Down at sample {arc.Frame}.");
        return (Assert.IsType<Inoa272DispatchComparison.Visit>(beforePortal), comparison.CaptureTake(take, native));
    }

    private (ArcRun Run, ArcArrival Arrival, Inoa272DispatchComparison.Visit? BeforePortal) ReconstructPortalArrival(
        string name, int frameLimit, bool native = true, bool compareB = false)
    {
        var export = DialogueTestAssets.FindExportRoot();
        var (arrival, observedComplete, beforePortal) = ReplayMapEvent(export, native, compareB);
        var arc = new ArcRun(new ArcSpec(name, "Inoa", "Inoa (inner)-272", observedComplete ? [(int)Complete] : [],
            0, 0, 0, frameLimit, RealController: true, Prefabs: true, Arrival: arrival),
            beforeInitialize: world =>
                world.Game!.AssetContentManager.RegisterAssetLoader(typeof(TileSetData), new AssetLoader<TileSetData>()),
            exportRoot: export);
        return (arc, arrival, beforePortal);
    }

    private void ObserveReconstructedArrival(ArcRun arc, ArcArrival arrival)
    {
        Assert.Equal((arrival.PosX, arrival.PosY), (arc.Hero.PosX, arc.Hero.PosY));
        Assert.Equal((11, 21), arc.HeroTileAtLoad);
        Assert.Equal((276, 344, 47), Position(arc.Hero));
        Assert.False(WarpDirector.Instance.HasPendingArrival);
        AssertReconstructedState(arc);
        arc.OnFrame = () => AssertReconstructedState(arc);
        output.WriteLine($"Reconstructed arrival: {State(arc)}.");
    }

    private void WalkToWestWingRow(ArcRun arc, CharacterControllerComponent controller, int targetY)
    {
        Assert.True(Walk(arc, controller, PadState.Right, RampBudget, () => arc.Hero.PosX >= 324 << 16));
        Assert.Equal((21, 13, 21), (arc.Frame, arc.Hero.TileX, arc.Hero.TileY));
        Assert.True(Walk(arc, controller, PadState.Up, AisleBudget, () => arc.Hero.PosY <= targetY << 16));
    }

    private (ArcArrival Arrival, bool HasG75, Inoa272DispatchComparison.Visit? BeforePortal) ReplayMapEvent(
        string export, bool native = true, bool compare = false)
    {
        var (document, _) = DialogueTestAssets.LoadExportedMap(export, 272);
        Assert.Equal(ProducerPc, document.EventCodesBTable[1]);
        Assert.Equal(new[] { 0x30, 75, 0, 104, 0 }, document.Codes[28..33]);
        Assert.Equal(0xff, document.Codes[ProducerPc + 104]);
        using var arc = new ArcRun(new ArcSpec("Inoa272-B", "Inoa", "Inoa (inner)-272", [],
            0, 0, 0, SceneBudget + EntryBudget + 250, RealController: true, Prefabs: true,
            Arrival: new ArcArrival(588 << 16, 248 << 16, 96 << 16, GameState.ResetAnimationId, 0)),
            beforeInitialize: world =>
                world.Game!.AssetContentManager.RegisterAssetLoader(typeof(TileSetData), new AssetLoader<TileSetData>()),
            exportRoot: export);
        arc.ConfigureImmediateDialogueDispatch(native);
        Assert.Equal((588, 248, 96), Position(arc.Hero));
        Assert.Equal((24, 15), (arc.Hero.TileX, arc.Hero.TileY));
        Assert.False(HasFlag(Complete));
        Assert.Equal(0u, Relays());
        Assert.Null(arc.EntityByRecord(0));
        Assert.Null(arc.EntityByRecord(1));
        var controller = Assert.IsType<CharacterControllerComponent>(arc.Hero.Controller);
        var chest = Assert.IsType<EntityScriptProxy>(arc.EntityByRecord(Chest));
        var director = DialogueDirector.Instance;
        var serial = director.OpenSerial;
        var dialogues = new List<(int Sample, uint Control)>();
        var writes = new List<(int Tick, int Pc, bool G75, uint Relays)>();
        var children = new EntityScriptProxy?[2];
        var gone = new int?[2];
        arc.OnFrame = () =>
        {
            for (int record = 0; record < children.Length; record++)
            {
                if (children[record] is not null && arc.EntityByRecord(record) is null)
                {
                    gone[record] ??= arc.Frame;
                }
            }
        };
        arc.OnInstruction = t =>
        {
            if (t.Opcode == 0x05 && (t is { Slot: B, ProgramStart: ProducerPc }
                or { Slot: C, ProgramStart: Child0Pc or Child1Pc }))
            {
                writes.Add((t.Frame, t.Pc, HasFlag(Complete), Relays()));
            }

            switch (t)
            {
                case { Slot: B, ProgramStart: ProducerPc, Pc: ProducerPc, Opcode: 0x30 }:
                    Assert.Equal((601.40625, 248, 96), Position(arc.Hero));
                    Assert.False(HasFlag(Complete));
                    break;
                case { Slot: B, ProgramStart: ProducerPc, Pc: 94, Opcode: 0x1a }:
                    Assert.NotNull(children[0]);
                    Assert.Same(children[0], arc.Hero.XCollisionEntity);
                    Assert.Equal(1, arc.Hero.ForceAdjusted);
                    break;
                case { Slot: B, ProgramStart: ProducerPc, Pc: 71 or 83, Opcode: 0x2d }:
                    int born = t.Pc == 71 ? 0 : 1;
                    Assert.Null(children[born]);
                    var child = Assert.Single(arc.Entities, e => e.EntityRefId == born);
                    children[born] = child;
                    Assert.Equal(born == 0 ? 275 : 268, child.SpriteType);
                    Assert.Equal(born == 0 ? (900, 296, 32) : (924, 296, 32), Position(child));
                    Assert.Equal(EntityStatus.Loaded, child.Status);
                    Assert.False(HasFlag(born == 0 ? StartChild0 : StartChild1));
                    break;
                case { Slot: C, Pc: 139 or 191, Opcode: 0x1a }:
                    int started = t.Pc == 139 ? 0 : 1;
                    var active = Assert.IsType<EntityScriptProxy>(arc.EntityByRecord(started));
                    Assert.Same(children[started], active);
                    Assert.Equal(EntityStatus.Normal, active.Status);
                    Assert.True(HasFlag(started == 0 ? StartChild0 : StartChild1));
                    break;
                case { Slot: C, Pc: 184 or 218, Opcode: 0x2e }:
                    int retired = t.Pc == 184 ? 0 : 1;
                    var ending = Assert.IsType<EntityScriptProxy>(arc.EntityByRecord(retired));
                    Assert.Same(children[retired], ending);
                    Assert.Equal(EntityStatus.FlagToDestroy, ending.Status);
                    break;
            }
        };
        var comparison = compare ? new Inoa272DispatchComparison(arc) : null;
        try
        {
            arc.HoldDirections(PadState.Right);
            for (int tick = 0; tick < EntryBudget; tick++)
            {
                arc.OneFrame();
                var motion = controller.LastContact;
                output.WriteLine($"Entry sample {arc.Frame}: {State(arc)}, "
                    + $"motion curtailed ({motion.H1Curtailed}, {motion.H2Curtailed}).");
                if (arc.Has(B, ProducerPc, 0x30) || arc.Hero.XCollisionEntity is not null
                    || motion.H1Curtailed || motion.H2Curtailed)
                {
                    break;
                }
            }

            arc.ReleaseDirections();
            Assert.True(arc.Has(B, ProducerPc, 0x30), "Right must enter the map event without a forced pose.");
            Assert.Equal(7, arc.Frame);
            Assert.Equal((960, 152, 32), Position(arc.Hero));
            Assert.Equal(Control.ControlLocked, ArcRun.State.PlayerControlFlags);
            for (int tick = 0; tick < SceneBudget && !arc.Has(B, 132, 0xff); tick++)
            {
                arc.OneFrameWithTheDialogueButton();
                if (serial != director.OpenSerial)
                {
                    Assert.Equal(serial + 1, director.OpenSerial);
                    serial = director.OpenSerial;
                    dialogues.Add((arc.Frame, ArcRun.State.PlayerControlFlags));
                }
            }

            arc.LetGoOfTheDialogueButton();
            Assert.True(arc.Has(B, 132, 0xff), "The scene must finish before testing the corridor.");
            Assert.Equal(2286, arc.Frame);
            Assert.Equal((922.4375, 152, 32), Position(arc.Hero));
            Assert.Equal(0u, ArcRun.State.PlayerControlFlags);
            Assert.False(director.IsOpen);
            Assert.Equal(new[] { (587, Control.ControlLocked | Control.MessageBox), (1143, Control.ControlLocked | Control.MessageBox) }, dialogues);
            Assert.Equal(new[] { (431, 74, false, 1u), (934, 168, false, 3u), (1058, 86, false, 7u),
                    (1140, 195, false, 15u), (1917, 105, false, 31u), (2001, 215, false, 95u),
                    (2009, 181, false, 127u), (2285, 123, true, 127u) },
                writes);
            Assert.Equal(new[] { (6, 28), (6, 33), (6, 41), (430, 71), (1057, 83), (1075, 94), (2285, 123), (2285, 131), (2285, 132) },
                Visits(arc, B, ProducerPc, [28, 33, 41, 71, 83, 94, 123, 131, 132]));
            Assert.Equal(new[] { (431, 136), (431, 139), (586, 163), (934, 168), (2009, 184), (2009, 186) },
                Visits(arc, C, Child0Pc, [136, 139, 163, 168, 184, 186, 187]));
            Assert.Equal(new[] { (1058, 188), (1058, 191), (1140, 195), (1142, 202), (2001, 218), (2001, 220) },
                Visits(arc, C, Child1Pc, [188, 191, 195, 202, 218, 220]));
            Assert.Equal(new int?[] { 2011, 2003 }, gone);
            output.WriteLine($"Children absent from samples {gone[0]} and {gone[1]}.");

            var arrival = ReachWestWingDeparture(arc, controller);
            bool observedComplete = HasFlag(Complete);
            Assert.True(observedComplete);
            Assert.Equal(0x7fu, Relays());
            Assert.Null(arc.EntityByRecord(0));
            Assert.Null(arc.EntityByRecord(1));
            Assert.Same(chest, arc.EntityByRecord(Chest));
            Assert.Equal((180, 120, 16), Position(chest));
            Assert.Equal((2u, 0u, 129), (chest.TargetAnimationId, chest.TargetDirection, chest.ProgramIndexes[F]));
            Assert.Equal(new[] { (0, 24), (0, 26) }, Visits(arc, A, 24, [24, 26]));
            Assert.DoesNotContain(arc.Trace, t => t.Slot == F);
            Assert.Null(ArcRun.State.InteractLatchEntity);
            Assert.Equal(serial, director.OpenSerial);
            Assert.False(director.IsOpen);
            Assert.Empty(arc.SkippedOrExceeded);
            return (arrival, observedComplete, comparison?.Capture());
        }
        finally
        {
            output.WriteLine($"Stopped at sample {arc.Frame}: {State(arc)}.");
            foreach (var root in arc.Trace.GroupBy(step => (step.Slot, step.ProgramStart)))
            {
                output.WriteLine($"Slot {root.Key.Slot} root @{root.Key.ProgramStart}: "
                    + string.Join("; ", root.GroupBy(step => (step.Pc, step.Opcode, step.Kind))
                        .Select(g => $"{g.Key.Opcode:X2} @{g.Key.Pc} {g.Key.Kind} ({g.Count()} hit(s), ticks {g.First().Frame}..{g.Last().Frame})")));
            }
        }
    }

    private ArcArrival ReachWestWingDeparture(ArcRun arc, CharacterControllerComponent controller)
    {
        Assert.True(Walk(arc, controller, PadState.Down, 90, () => arc.Hero.PosY >= 280 << 16));
        Assert.True(Walk(arc, controller, PadState.Left, 24, () => arc.Hero.PosX <= 875 << 16));
        Assert.True(Walk(arc, controller, PadState.Down, 55, () => arc.Hero.PosY >= 360 << 16));
        Assert.True(Walk(arc, controller, PadState.Right, 38, () => (arc.Hero.CombinedVramFlagsAND & 4) != 0));
        Assert.Equal(2467, arc.Frame);
        Assert.Equal((949, 361.625, 0), Position(arc.Hero));
        Assert.Equal((39, 22), (arc.Hero.TileX, arc.Hero.TileY));
        Assert.Equal(0x8004u, arc.Hero.CombinedVramFlagsAND);
        Assert.Equal(3, arc.Hero.AnimationDirection);
        Assert.True(controller.LastContact.H1Curtailed);
        Assert.Null(controller.LastContact.H1Obstacle);

        var warp = WarpDirector.Instance;
        Assert.False(warp.HasPendingArrival);
        arc.HoldDirections(PadState.Right);
        arc.OneFrame();
        arc.ReleaseDirections();
        var arrival = (272u, 276 << 16, 344 << 16, 0, 54u, 24u, 0);
        Assert.True(warp.IsTransitionInProgress);
        Assert.True(warp.HasPendingArrival);
        Assert.Equal(arrival, warp.ArrivalRecordForTests);
        Assert.EndsWith("Inoa (inner)-272.world", warp.PendingWorldPathForTests);

        // ArcRun advances the world and proxy, but not the engine's world-load loop.
        for (int tick = 0; tick < 32; tick++)
        {
            arc.OneFrame();
        }

        Assert.Null(warp.PendingWorldPathForTests);
        Assert.True(warp.IsTransitionInProgress);
        Assert.True(warp.HasPendingArrival);
        var observed = warp.ArrivalRecordForTests;
        Assert.Equal(arrival, observed);
        Assert.Equal((949, 361.625, 0), Position(arc.Hero));
        output.WriteLine($"Portal departure armed at sample 2468; the arrival is still pending at sample {arc.Frame}.");
        return new ArcArrival(observed.PosX, observed.PosY, observed.PosZ, observed.AnimationId, observed.DirectionId);
    }

    private bool Walk(ArcRun arc, CharacterControllerComponent controller, uint direction, int budget, Func<bool> reached)
    {
        arc.HoldDirections(direction);
        for (int i = 0; i < budget; i++)
        {
            arc.OneFrame();
            var motion = controller.LastContact;
            if (reached() || arc.Hero.XCollisionEntity is not null || motion.H1Curtailed || motion.H2Curtailed)
            {
                break;
            }
        }

        arc.ReleaseDirections();
        var last = controller.LastContact;
        output.WriteLine($"Corridor 0x{direction:X} ends at {arc.Frame}: {State(arc)}, "
            + $"requested ({last.RequestedH1Amount}, {last.RequestedH2Amount}), actual ({last.ActualH1Amount}, {last.ActualH2Amount}), "
            + $"curtailed ({last.H1Curtailed}, {last.H2Curtailed}), "
            + $"ground OR 0x{arc.Hero.CombinedVramFlagsOR:X}/AND 0x{arc.Hero.CombinedVramFlagsAND:X}, "
            + $"animation direction {arc.Hero.AnimationDirection}, warp disabled={ArcRun.State.IsWarpDisabled}.");
        return reached();
    }

    private static (double X, double Y, double Z) Position(EntityScriptProxy entity) =>
        (entity.PosX / 65536d, entity.PosY / 65536d, entity.PosZ / 65536d);

    private static bool HasFlag(uint id) => (ArcRun.State.GetFlag(id) & (1u << (int)(id & 31))) != 0;

    private static uint Relays() => ArcRun.State.GetFlag(StartChild0) & 0x7f;

    private static void AssertReconstructedState(ArcRun arc)
    {
        Assert.True(HasFlag(Complete));
        Assert.Equal(0u, Relays());
        Assert.Null(arc.EntityByRecord(0));
        Assert.Null(arc.EntityByRecord(1));
    }

    private static IEnumerable<(int Tick, int Pc)> Visits(ArcRun arc, int slot, int root, int[] sites) =>
        arc.Trace.Where(t => t.Slot == slot && t.ProgramStart == root && sites.Contains(t.Pc)).Select(t => (t.Frame, t.Pc));

    private static string State(ArcRun arc) =>
        $"hero {Position(arc.Hero)} tile ({arc.Hero.TileX}, {arc.Hero.TileY}) forceAdjusted={arc.Hero.ForceAdjusted}, "
        + $"contact={arc.Hero.XCollisionEntity?.EntityRefId}, latch={ArcRun.State.InteractLatchEntity?.EntityRefId}, "
        + $"control=0x{ArcRun.State.PlayerControlFlags:X}, G75={HasFlag(Complete)}, "
        + $"T0..6={Relays():X2}, record 0 {Describe(arc, 0)}, record 1 {Describe(arc, 1)}";

    private static string Describe(ArcRun arc, int record) =>
        arc.EntityByRecord(record) is { } entity
            ? $"{entity.Status}/type {entity.SpriteType} at {Position(entity)} (forceAdjusted={entity.ForceAdjusted}, animation={entity.TargetAnimationId})"
            : "absent";
}
