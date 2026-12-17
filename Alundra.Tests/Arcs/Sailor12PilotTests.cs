#nullable enable
using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using Alundra.Dialogues;
using Alundra.Dialogues.Yarn;
using Alundra.Entities;
using Alundra.Events;
using Alundra.Hero;
using Alundra.Maps;
using Alundra.SaveGames;
using Alundra.Session;
using Alundra.Tests.Support;
using CasaEngine.Engine.Environment;
using CasaEngine.Framework.AI.Navigation;
using CasaEngine.Framework.Dialogue.Assets;
using CasaEngine.Framework.Dialogue.Runtime;
using CasaEngine.Framework.Dialogue.Yarn;
using CasaEngine.Framework.SaveGames;
using CasaEngine.Framework.Scene.Entities;
using Xunit;

namespace Alundra.Tests.Arcs;

public sealed class Sailor12PilotTests : IDisposable
{
    private const int Map = 389;
    private const int SailorRecord = 12;
    private const int LocalProgram = 140;
    private const uint IntroComplete = 860;
    private const uint VisitGuard = 871;
    private const uint CabinAnswer = 863;
    private const uint Sailor11Release = 0x83E9;
    private const uint InteractArmed = 0x800C;
    private const uint QuestionDisplayed = 0x83E7;
    private const int InteractWait = 8;
    private const int ChoiceWait = 40;
    private const int WalkWait = 68;
    private const int InteractStart = 139;
    private const int OtherProgramStart = 143;
    private const int Pixel = 1 << 16;

    // Relocated control flow from docs/intro-programs-389.txt; not an exported event or dialogue asset.
    private static readonly int[] Codes =
    {
        /*   0 */ 0x30, 92, 3, InteractWait, 0, 0x02, WalkWait - 5, 0,
        /*   8 */ 0x36, 12, 128, 0x10, 0x59, 129, 0, 0x27, 0x31, 103, 3, 16, 0,
        /*  21 */ 0x0D, 0x89, 1, 0x39, 0x06, 12, 128, 0x11, 0x02, 0xEB, 0xFF,
        /*  32 */ 0x0D, 0x81, 1, 0x50, 4, 0x36, 231, 131, 0x44, 0x51, 0x03, 9, 0,
        /*  45 */ 0x0D, 0x83, 1, 0x02, 6, 0,
        /*  51 */ 0x0D, 0x82, 1,
        /*  54 */ 0x39, 0x06, 231, 131, 0x06, 12, 128, 0x05, 95, 3, 0x11, 0x02, 0xC7, 0xFF,
        /*  68 */ 0x36, 233, 131, 0x67, SailorRecord,
        /*  73 */ 0x5B, 128, 1, 64, 0x1F, 16, 0,
        /*  80 */ 0x5B, 128, 1, 66, 0x1F, 120, 0,
        /*  87 */ 0x5B, 128, 1, 64, 0x1F, 16, 0,
        /*  94 */ 0x5B, 128, 1, 66, 0x1F, 24, 0,
        /* 101 */ 0x5B, 128, 1, 64, 0x1F, 96, 0,
        /* 108 */ 0x5B, 128, 1, 67, 0x1E, 120, 0,
        /* 115 */ 0x5B, 128, 1, 64, 0x1F, 48, 0,
        /* 122 */ 0x5B, 128, 1, 66, 0x1F, 72, 0,
        /* 129 */ 0x5B, 128, 0, 64, 0x2D, 18, 0x02, 0x81, 0xFF, 0xFF,
        /* 139 */ 0x05, 12, 128, 0xFF,
        /* 143 */ 0x09, 15, 0xFF,
        /* 146 */ 0x40, 2, 140, 0xFF,
    };

    private readonly DialogueDirector _dialogue = DialogueDirector.Instance;

    public Sailor12PilotTests()
    {
        _dialogue.ResetForTests();
        EtcStringTable.ResetForTests();
    }

    public void Dispose()
    {
        _dialogue.ResetForTests();
        EtcStringTable.ResetForTests();
    }

    [Fact]
    public void Walk_WaitsForSailor11_ThenWalksEightLegsAndActivatesRecord18()
    {
        var legacy = RunWalk(native: false);
        var native = RunWalk(native: true);
        Assert.Equal<Observation>(legacy.Observations, native.Observations);
        Assert.DoesNotContain(native.Trace, entry => entry.Slot == ScriptHelper.ProgramCTick);
        Assert.Contains(native.Trace, entry => entry.Slot == ScriptHelper.ProgramDTouch);
        Assert.Null(native.Sailor.EventProgramState.Codes);
    }

    private static Pilot RunWalk(bool native)
    {
        var pilot = new Pilot(native);
        pilot.Step();
        pilot.Step();
        AssertLegacyPc(pilot, WalkWait);
        Assert.Null(pilot.EntityFollowedByCamera);
        Assert.Empty(pilot.Activations);

        SetFlag(pilot.GameState, Sailor11Release);
        pilot.Step();
        Assert.Same(pilot.Sailor, pilot.EntityFollowedByCamera);

        // Set positions as the existing opcode tests do, to pin the script thresholds independently of ship geometry.
        (int Pc, uint Direction, int Dx, int Dy)[] legs =
        {
            (77, 0, 0, 16), (84, 8, -120, 0), (91, 0, 0, 16), (98, 8, -24, 0),
            (105, 0, 0, 96), (112, 24, 120, 0), (119, 0, 0, 48), (126, 8, -72, 0),
        };
        foreach (var (pc, direction, dx, dy) in legs)
        {
            AssertLegacyPc(pilot, pc);
            Assert.Equal(direction, pilot.Sailor.TargetDirection);
            Assert.Equal(1u, pilot.Sailor.TargetAnimationId);

            if (pc == 77)
            {
                pilot.Sailor.TouchingEntity = new Entity();
                pilot.Step();
                Assert.Equal(15u, pilot.Sailor.TargetDirection);
                pilot.Sailor.TouchingEntity = null;
            }

            var stepX = Math.Sign(dx);
            var stepY = Math.Sign(dy);
            pilot.Sailor.PosX += dx * Pixel - stepX;
            pilot.Sailor.PosY += dy * Pixel - stepY;
            pilot.Step();
            AssertLegacyPc(pilot, pc);
            Assert.Equal(direction, pilot.Sailor.TargetDirection);
            Assert.Empty(pilot.Activations);

            pilot.Sailor.PosX += stepX;
            pilot.Sailor.PosY += stepY;
            pilot.Step();
        }

        AssertLegacyPc(pilot, InteractWait);
        Assert.Equal(0u, pilot.Sailor.TargetAnimationId);
        Assert.Equal(0u, pilot.Sailor.TargetDirection);
        Assert.Equal((160 * Pixel, 432 * Pixel), (pilot.Sailor.PosX, pilot.Sailor.PosY));
        Assert.Equal((pilot.Sailor, 18), Assert.Single(pilot.Activations));
        Assert.True(pilot.LastSpawn?.JoinsBirthTick);
        Assert.False(HasFlag(pilot.GameState, IntroComplete));
        Assert.False(HasFlag(pilot.GameState, CabinAnswer));
        return pilot;
    }

    [Fact]
    public void Walk_ConsumesCollisionLegsInOneTick_ButOnlyDetoursOnCellContact()
    {
        var legacy = RunCollisionWalk(native: false);
        var native = RunCollisionWalk(native: true);
        Assert.Equal<Observation>(legacy.Observations, native.Observations);
        Assert.Empty(native.Trace);
    }

    private static Pilot RunCollisionWalk(bool native)
    {
        var pilot = new Pilot(native) { NavigationGrid = new NavigationGrid2D(32, 32, 1f) };
        for (var y = 0; y < pilot.NavigationGrid.Height; y++)
        {
            for (var x = 0; x < pilot.NavigationGrid.Width; x++)
            {
                pilot.NavigationGrid.SetCell(x, y, (x, y) == (11, 16)
                    ? NavigationGridCell.Blocked
                    : new NavigationGridCell(true, 1f, NavigationLayerMask.All));
            }
        }

        SetFlag(pilot.GameState, Sailor11Release);
        pilot.Sailor.ForceAdjusted = 1;
        pilot.Step();
        AssertLegacyPc(pilot, 112);
        Assert.Equal(24u, pilot.Sailor.TargetDirection);
        Assert.False(pilot.Sailor.WalkDetourAttempted);

        pilot.Sailor.XCollisionEntity = pilot.PlayerEntity;
        pilot.Step();
        AssertLegacyPc(pilot, 112);
        Assert.False(pilot.Sailor.WalkDetourAttempted);
        Assert.Empty(pilot.Activations);

        pilot.Sailor.XCollisionEntity = null;
        pilot.Step();
        AssertLegacyPc(pilot, 112);
        Assert.True(pilot.Sailor.WalkDetourAttempted);
        Assert.NotNull(pilot.Sailor.WalkDetourPath);

        pilot.Sailor.PosX += 120 * Pixel;
        pilot.Step();
        AssertLegacyPc(pilot, InteractWait);
        Assert.False(pilot.Sailor.WalkDetourAttempted);
        Assert.Null(pilot.Sailor.WalkDetourPath);
        Assert.Equal((pilot.Sailor, 18), Assert.Single(pilot.Activations));
        return pilot;
    }

    [Theory]
    [InlineData(0, "First answer", 51)]
    [InlineData(1, "Second answer", 45)]
    public void Interact_BothChoicesRestoreControlAndPersistFlag863(int choice, string answer, int answerPc)
    {
        var legacy = RunInteraction(native: false, choice, answer, answerPc);
        var native = RunInteraction(native: true, choice, answer, answerPc);
        Assert.Equal<Observation>(legacy.Observations, native.Observations);
        Assert.Empty(native.Trace);
        Assert.Null(native.Sailor.EventProgramState.Codes);
    }

    internal void CompareExportedChoiceWithLegacy(string root, int choice, string replyNode, int replyOffset)
    {
        var previousProjectPath = EngineEnvironment.ProjectPath;
        EngineEnvironment.ProjectPath = root;
        try
        {
            var legacy = Run(native: false);
            var native = Run(native: true);
            Assert.Equal(legacy.Observations.Count, native.Observations.Count);
            for (var i = 0; i < legacy.Observations.Count; i++)
            {
                Assert.True(legacy.Observations[i] == native.Observations[i],
                    $"Native and legacy dialogue observations differ at logic step {i + 1}.");
            }
            Assert.Empty(native.Trace);
            Assert.Null(native.Sailor.EventProgramState.Codes);
        }
        finally
        {
            EngineEnvironment.ProjectPath = previousProjectPath;
        }

        Pilot Run(bool native)
        {
            var (document, asset) = DialogueTestAssets.LoadExportedMap(root, Map);
            var etc = DialogueTestAssets.LoadFromDisk(Path.Combine(root, "Dialogues", "Etc.dialogue"));
            var pilot = PrepareInteraction(native, document: document, mapAsset: asset, etcAsset: etc);
            var before = _dialogue.OpenSerial;
            int cStart = document.EventCodesCTable[LocalProgram & 0x7f], fStart = document.EventCodesFTable[LocalProgram & 0x7f];

            pilot.Step();
            AssertLegacyPc(pilot, cStart + 9);
            Assert.False(_dialogue.IsOpen);
            pilot.RequestInteraction();
            Assert.False(_dialogue.IsOpen);
            Assert.True(HasFlag(pilot.GameState, InteractArmed));
            pilot.Step();
            Assert.Equal(before + 1, _dialogue.OpenSerial);
            AssertFirstPage("M389_S001");
            Assert.Equal(4, _dialogue.CloseMaskForTests);
            AssertLegacyPc(pilot, cStart + 39);

            var tick = DialogueTick(pilot);
            AdvanceUntil(() => _dialogue.IsAwaitingChoice, tick, limit: 400);
            AssertLegacyPc(pilot, cStart + 42);
            Assert.True(HasFlag(pilot.GameState, QuestionDisplayed));
            Assert.Equal(new[] { "OUI", "NON" }, _dialogue.ChoicesForTests);
            pilot.RequestInteraction();
            tick();
            AssertLegacyPc(pilot, cStart + 42);
            Assert.Equal(before + 1, _dialogue.OpenSerial);
            Assert.True(_dialogue.SelectChoiceForTests(choice));

            AdvanceUntil(() => _dialogue.OpenSerial == before + 2, tick, limit: 400);
            AssertFirstPage(replyNode);
            AssertLegacyPc(pilot, cStart + 61);
            Assert.True(HasFlag(pilot.GameState, InteractArmed));
            Assert.False(HasFlag(pilot.GameState, CabinAnswer));
            Assert.NotEqual(0u, pilot.GameState.PlayerControlFlags & GameState.PlayerControlBits.ControlLocked);
            AdvanceUntil(() => HasFlag(pilot.GameState, CabinAnswer), tick, limit: 400);
            AssertLegacyPc(pilot, cStart + 9);
            Assert.False(_dialogue.IsOpen);
            Assert.False(HasFlag(pilot.GameState, QuestionDisplayed));
            Assert.False(HasFlag(pilot.GameState, InteractArmed));
            Assert.False(HasFlag(pilot.GameState, VisitGuard));
            Assert.Equal(0u, pilot.GameState.PlayerControlFlags);
            if (!native)
            {
                const int C = ScriptHelper.ProgramCTick, F = ScriptHelper.ProgramFInteract;
                var checkpoints = new[] { (C, cStart + 9), (F, fStart), (C, cStart + 34), (C, cStart + 42),
                    (C, cStart + 43), (C, cStart + replyOffset), (C, cStart + 61), (C, cStart + 68), (C, cStart + 71) };
                Assert.Equal(checkpoints, pilot.Trace.Where(checkpoints.Contains).Distinct());
            }

            return pilot;

            void AssertFirstPage(string node)
            {
                Assert.True(asset.TryGetLineText($"line:{node}_p0", out var raw), $"Missing first page of {node}.");
                var expected = DialogueCapturePresenter.ToFont3Text(YarnLineTextParser.Parse(raw));
                Assert.NotEmpty(expected);
                Assert.True(expected == _dialogue.CurrentLineForTests?.Text, $"Did not present the first page of {node}.");
            }
        }
    }

    private Pilot RunInteraction(bool native, int choice, string answer, int answerPc)
    {
        var pilot = PrepareInteraction(native);
        pilot.Step();
        AssertLegacyPc(pilot, InteractWait);
        Assert.False(_dialogue.IsOpen);

        pilot.RequestInteraction();
        Assert.Null(pilot.ActiveCollisionEntity);
        Assert.True(HasFlag(pilot.GameState, InteractArmed));
        Assert.False(_dialogue.IsOpen);
        pilot.Step();
        Assert.True(_dialogue.IsOpen);
        AssertLegacyPc(pilot, 37);
        Assert.False(HasFlag(pilot.GameState, QuestionDisplayed));
        Assert.Equal(4, _dialogue.CloseMaskForTests);
        Assert.NotEqual(0u, pilot.GameState.PlayerControlFlags & GameState.PlayerControlBits.ControlLocked);

        var tick = DialogueTick(pilot);
        AdvanceUntil(() => _dialogue.IsAwaitingChoice, tick);
        Assert.True(HasFlag(pilot.GameState, QuestionDisplayed));
        AssertLegacyPc(pilot, ChoiceWait);
        Assert.Equal(new[] { "Yes", "No" }, _dialogue.ChoicesForTests);
        pilot.RequestInteraction();
        tick();
        AssertLegacyPc(pilot, ChoiceWait);
        Assert.False(HasFlag(pilot.GameState, CabinAnswer));
        Assert.True(_dialogue.SelectChoiceForTests(choice));

        AdvanceUntil(() => _dialogue.CurrentLineForTests?.Text == answer, tick);
        AssertLegacyPc(pilot, 54);
        Assert.False(HasFlag(pilot.GameState, CabinAnswer));
        Assert.NotEqual(0u, pilot.GameState.PlayerControlFlags & GameState.PlayerControlBits.ControlLocked);
        AdvanceUntil(() => HasFlag(pilot.GameState, CabinAnswer), tick);
        AssertLegacyPc(pilot, InteractWait);

        if (!native)
        {
            var tickSlot = ScriptHelper.ProgramCTick;
            Assert.Equal(
                new[] { (tickSlot, InteractWait), (ScriptHelper.ProgramFInteract, InteractStart),
                    (tickSlot, 32), (tickSlot, 35), (tickSlot, 37), (tickSlot, ChoiceWait),
                    (tickSlot, 41), (tickSlot, answerPc), (tickSlot, 54), (tickSlot, 55),
                    (tickSlot, 58), (tickSlot, 61), (tickSlot, 64) },
                pilot.Trace.Where(entry => entry.Pc is InteractWait or InteractStart or 32 or 35 or 37
                    or ChoiceWait or 41 or 45 or 51 or 54 or 55 or 58 or 61 or 64).Distinct());
        }

        Assert.False(_dialogue.IsOpen);
        Assert.Equal(0u, pilot.GameState.PlayerControlFlags);
        Assert.False(HasFlag(pilot.GameState, InteractArmed));
        Assert.False(HasFlag(pilot.GameState, QuestionDisplayed));
        Assert.True(HasFlag(pilot.GameState, CabinAnswer));
        Assert.False(HasFlag(pilot.GameState, VisitGuard));
        AssertSavePersistsAnswer(pilot);

        // Having saved 863 does not select the alternate greeting; only 871 does.
        pilot.RequestInteraction();
        pilot.Step();
        AssertLegacyPc(pilot, 37);
        Assert.True(_dialogue.IsOpen);
        Assert.Equal(4, _dialogue.CloseMaskForTests);
        return pilot;
    }

    [Fact]
    public void Interact_VisitGuardOpensGreetingAndDoesNotWrite863()
    {
        var legacy = RunGuardedInteraction(native: false);
        var native = RunGuardedInteraction(native: true);
        Assert.Equal<Observation>(legacy.Observations, native.Observations);
        Assert.Empty(native.Trace);
    }

    private Pilot RunGuardedInteraction(bool native)
    {
        var pilot = PrepareInteraction(native);
        SetFlag(pilot.GameState, VisitGuard);
        SetFlag(pilot.GameState, QuestionDisplayed);
        pilot.RequestInteraction();
        pilot.Step();
        var tick = DialogueTick(pilot);
        AdvanceUntil(() => _dialogue.CurrentLineForTests?.Text == "Alternate greeting", tick);
        AssertLegacyPc(pilot, 24);
        Assert.NotEqual(0u, pilot.GameState.PlayerControlFlags & GameState.PlayerControlBits.ControlLocked);
        AdvanceUntil(() => !HasFlag(pilot.GameState, InteractArmed), tick);
        AssertLegacyPc(pilot, InteractWait);
        Assert.False(_dialogue.IsAwaitingChoice);
        Assert.False(HasFlag(pilot.GameState, CabinAnswer));
        Assert.True(HasFlag(pilot.GameState, QuestionDisplayed));
        Assert.True(HasFlag(pilot.GameState, VisitGuard));
        Assert.Equal(0u, pilot.GameState.PlayerControlFlags);
        return pilot;
    }

    [Theory]
    [InlineData(false)]
    [InlineData(true)]
    public void Interact_UsesLegacyFirstAnswerFallbackWithoutPresenterOrChoiceLabels(bool withPresenter)
    {
        var legacy = RunDegradedInteraction(native: false, withPresenter);
        var native = RunDegradedInteraction(native: true, withPresenter);
        Assert.Equal<Observation>(legacy.Observations, native.Observations);
        Assert.Empty(native.Trace);
    }

    private Pilot RunDegradedInteraction(bool native, bool withPresenter)
    {
        var pilot = PrepareInteraction(native, withPresenter, withChoiceLabels: false);
        pilot.RequestInteraction();
        pilot.Step();
        if (withPresenter)
        {
            var tick = DialogueTick(pilot);
            AdvanceUntil(() => _dialogue.CurrentLineForTests?.Text == "First answer", tick);
            Assert.False(_dialogue.IsAwaitingChoice);
            AdvanceUntil(() => HasFlag(pilot.GameState, CabinAnswer), tick);
        }

        AssertLegacyPc(pilot, InteractWait);
        Assert.True(HasFlag(pilot.GameState, CabinAnswer));
        Assert.False(HasFlag(pilot.GameState, QuestionDisplayed));
        Assert.False(HasFlag(pilot.GameState, InteractArmed));
        Assert.Equal(0u, pilot.GameState.PlayerControlFlags);
        return pilot;
    }

    [Theory]
    [InlineData(390, SailorRecord, ScriptHelper.ProgramCTick, 140, 0)]
    [InlineData(390, SailorRecord, ScriptHelper.ProgramFInteract, 140, InteractStart)]
    [InlineData(Map, 11, ScriptHelper.ProgramCTick, 140, 0)]
    [InlineData(Map, 11, ScriptHelper.ProgramFInteract, 140, InteractStart)]
    [InlineData(Map, SailorRecord, ScriptHelper.ProgramCTick, 12, 0)]
    [InlineData(Map, SailorRecord, ScriptHelper.ProgramFInteract, 12, InteractStart)]
    [InlineData(Map, SailorRecord, ScriptHelper.ProgramCTick, 141, OtherProgramStart)]
    [InlineData(Map, SailorRecord, ScriptHelper.ProgramFInteract, 141, OtherProgramStart)]
    [InlineData(Map, SailorRecord, ScriptHelper.ProgramALoad, 140, OtherProgramStart)]
    [InlineData(Map, SailorRecord, ScriptHelper.ProgramBMap, 140, OtherProgramStart)]
    [InlineData(Map, SailorRecord, ScriptHelper.ProgramDTouch, 140, OtherProgramStart)]
    [InlineData(Map, SailorRecord, ScriptHelper.ProgramEDeactivate, 140, OtherProgramStart)]
    public void OtherEntrypointsKeepTheirLegacyOwner(int map, int record, int slot, int program, int expectedPc)
    {
        var pilot = new Pilot(native: true, map, record);
        pilot.Sailor.ProgramIndexes[slot] = program;
        switch (slot)
        {
            case ScriptHelper.ProgramALoad:
                pilot.Sailor.Status = EntityStatus.Loaded;
                break;
            case ScriptHelper.ProgramDTouch:
                pilot.Sailor.TouchingEntity = new Entity();
                pilot.ActiveCollisionEntity = pilot.Sailor;
                break;
            case ScriptHelper.ProgramEDeactivate:
                pilot.Sailor.Status = EntityStatus.Deactivated;
                pilot.ActiveCollisionEntity = pilot.Sailor;
                break;
        }

        if (slot == ScriptHelper.ProgramBMap)
        {
            pilot.Runner.RunScript(pilot.Sailor, slot);
        }
        else if (slot == ScriptHelper.ProgramFInteract)
        {
            pilot.RequestInteraction();
        }
        else
        {
            pilot.Step();
        }

        Assert.NotEmpty(pilot.Trace);
        Assert.All(pilot.Trace, entry => Assert.Equal(slot, entry.Slot));
        Assert.Equal(expectedPc, pilot.Trace[0].Pc);
        if (expectedPc == OtherProgramStart)
        {
            Assert.Equal(15u, pilot.Sailor.TargetDirection);
        }

        if (slot is ScriptHelper.ProgramDTouch or ScriptHelper.ProgramEDeactivate)
        {
            Assert.Same(pilot.Sailor, pilot.ActiveCollisionEntity);
            Assert.False(HasFlag(pilot.GameState, InteractArmed));
        }
    }

    [Theory]
    [InlineData(false)]
    [InlineData(true)]
    public void Walk_LegacyProgramResetAlsoRestartsThePilot(bool native)
    {
        var pilot = new Pilot(native);
        pilot.Step();
        AssertLegacyPc(pilot, WalkWait);

        // A legacy slot on another owner can clear the sailor's C state through its logic entity.
        pilot.PlayerEntity.LogicEntity = pilot.Sailor;
        pilot.PlayerEntity.ProgramIndexes[ScriptHelper.ProgramDTouch] = 141;
        pilot.Runner.RunScript(pilot.PlayerEntity, ScriptHelper.ProgramDTouch);
        SetFlag(pilot.GameState, IntroComplete);
        SetFlag(pilot.GameState, Sailor11Release);
        pilot.Step();
        AssertLegacyPc(pilot, InteractWait);
        Assert.Null(pilot.EntityFollowedByCamera);
    }

    private Pilot PrepareInteraction(bool native, bool withPresenter = true, bool withChoiceLabels = true,
        EventProgramDocument? document = null, DialogueAsset? mapAsset = null, DialogueAsset? etcAsset = null)
    {
        _dialogue.ResetForTests();
        EtcStringTable.ResetForTests();
        var pilot = new Pilot(native, document: document);
        SetFlag(pilot.GameState, IntroComplete);
        pilot.PlayerEntity.TargetAnimationId = 9;
        if (withPresenter)
        {
            _dialogue.AttachToWorld(new DialogueService(), pilot.GameState);
            _dialogue.InstallForMapEntry();
            pilot.DialogueDirector = _dialogue;
        }

        if (withChoiceLabels)
        {
            EtcStringTable.SetEtcDialogueAssetForTests(etcAsset ?? DialogueTestAssets.BuildEtc((0x43, "Yes"), (0x44, "No")));
        }

        pilot.Runner.MapDialogueAsset = mapAsset ?? DialogueTestAssets.BuildMultiNode("Sailor12Pilot",
            ("M389_S001", new[] { "Question[flag id=999/]" }),
            ("M389_S002", new[] { "First answer" }),
            ("M389_S003", new[] { "Second answer" }),
            ("M389_S009", new[] { "Alternate greeting" }));

        return pilot;
    }

    private Action DialogueTick(Pilot pilot)
    {
        var button = new DialogueHarnessButton();
        return () =>
        {
            _dialogue.Tick();
            pilot.Step();
            pilot.GameState.LastPadState = new PadState { ButtonsHold = button.HoldForThisFrame(_dialogue) };
        };
    }

    private static void AssertSavePersistsAnswer(Pilot pilot)
    {
        SetFlag(pilot.GameState, Sailor11Release);
        var directory = Directory.CreateTempSubdirectory("sailor12-pilot-");
        try
        {
            var save = SaveGame.Capture(pilot.GameState, Map, 10, 10, 0);
            var result = new SaveGameService(directory.FullName).Save("pilot", save, SaveGameFormat.Json);
            Assert.True(result.Status == SaveGameSaveStatus.Saved, result.Message);
            var load = new SaveGameService(directory.FullName).TryLoad<SaveGame>("pilot", out var loaded);
            Assert.True(load.IsLoaded, load.Message);
            Assert.NotNull(loaded);
            var restored = new GameState();
            restored.InstallForMapEntry();
            loaded.ApplyTo(restored);
            Assert.True(HasFlag(restored, CabinAnswer));
            Assert.True(HasFlag(restored, IntroComplete));
            Assert.False(HasFlag(restored, VisitGuard));
            Assert.All(restored.TemporaryFlags, word => Assert.Equal(0u, word));
        }
        finally
        {
            directory.Delete(recursive: true);
        }
    }

    private static bool HasFlag(GameState state, uint flag) => (state.GetFlag(flag) & (1u << (int)(flag & 31))) != 0;

    private static void SetFlag(GameState state, uint flag) => state.AddFlag(flag, 1u << (int)(flag & 31));

    private static void AssertLegacyPc(Pilot pilot, int pc)
    {
        if (!pilot.Runner.Sailor12Enabled)
        {
            Assert.Equal(pc, pilot.Sailor.EventProgramState.CodeIndex);
        }
    }

    private static void AdvanceUntil(Func<bool> reached, Action tick, int limit = 180)
    {
        for (var i = 0; i < limit && !reached(); i++)
        {
            tick();
        }

        Assert.True(reached(), $"The dialogue did not reach the expected state within {limit} logic ticks.");
    }

    private sealed class Pilot : IScriptHost, IEntityWorldContext
    {
        public Pilot(bool native, int map = Map, int record = SailorRecord, EventProgramDocument? document = null)
        {
            static int[] Table(int pilotPc, int otherPc = OtherProgramStart)
            {
                var table = new int[SailorRecord + 2];
                table[SailorRecord] = pilotPc;
                table[SailorRecord + 1] = otherPc;
                return table;
            }

            document ??= new EventProgramDocument
            {
                MapIndex = map,
                EventCodesATable = Table(OtherProgramStart),
                EventCodesBTable = Table(OtherProgramStart),
                EventCodesCTable = Table(0),
                EventCodesDTable = Table(OtherProgramStart, OtherProgramStart + 3),
                EventCodesETable = Table(OtherProgramStart),
                EventCodesFTable = Table(InteractStart),
                Codes = Codes,
            };
            Runner = new EventProgramRunner(document, GameState, this) { Sailor12Enabled = native };
            Runner.TraceSink = entry => Trace.Add((entry.ProgramSlot, entry.CodeIndex));
            Sailor = new EntityScriptProxy
            {
                ScriptHost = this,
                EntityRefId = record,
                Status = EntityStatus.Normal,
                PosX = 256 * Pixel,
                PosY = 256 * Pixel,
            };
            Array.Fill(Sailor.ProgramIndexes, LocalProgram);
            SpawnedEntities = new[] { Sailor };
        }

        public EntityScriptProxy Sailor { get; }
        public EventProgramRunner Runner { get; }
        IEventProgramRunner IScriptHost.Runner => Runner;
        public GameState GameState { get; } = new();
        public EntityScriptProxy? ActiveCollisionEntity { get; set; }
        public EntityScriptProxy? EntityFollowedByCamera { get; set; }
        public EntityScriptProxy PlayerEntity { get; } = new() { PosX = 280 * Pixel, PosY = 256 * Pixel, IsPlayer = true };
        public IDialogueDirector? DialogueDirector { get; set; }
        public NavigationGrid2D? NavigationGrid { get; init; }
        public HeroController? PlayerController => null;
        public IReadOnlyList<EntityScriptProxy> SpawnedEntities { get; }
        public IReadOnlyList<EntityScriptProxy> Collidables => Array.Empty<EntityScriptProxy>();
        public List<(EntityScriptProxy Owner, int RecordId)> Activations { get; } = new();
        public EntityScriptProxy? LastSpawn { get; private set; }
        public List<(int Slot, int Pc)> Trace { get; } = new();
        public List<Observation> Observations { get; } = new();

        public void RequestInteraction()
        {
            PlayerEntity.ForceStepY = 1;
            PlayerEntity.ForceStepX = 2;
            PlayerEntity.ForceY = 3;
            PlayerEntity.ForceX = 4;
            ActiveCollisionEntity = Sailor;
            Step();
            Assert.Equal((0, 0, 0, 0), (PlayerEntity.ForceStepY, PlayerEntity.ForceStepX, PlayerEntity.ForceY, PlayerEntity.ForceX));
        }

        public void Step()
        {
            Sailor.PickEventTrigger();
            Sailor.RunPickedEvent(Runner);
            var dialogue = DialogueDirector as DialogueDirector;
            Observations.Add(new Observation(
                Sailor.MapEventProgramId, (Sailor.PosX, Sailor.PosY), (Sailor.TargetAnimationId, Sailor.TargetDirection),
                (Sailor.LastTargetAnimationId, Sailor.LastTargetDirection), PlayerEntity.TargetAnimationId,
                EntityFollowedByCamera?.EntityRefId, Sailor.WalkDetourAttempted, Sailor.WalkDetourPath?.CurrentPointIndex,
                Activations.Count, LastSpawn?.JoinsBirthTick ?? false, ActiveCollisionEntity?.EntityRefId,
                GameState.PlayerControlFlags, HasFlag(GameState, IntroComplete), HasFlag(GameState, CabinAnswer),
                HasFlag(GameState, VisitGuard), HasFlag(GameState, InteractArmed), HasFlag(GameState, QuestionDisplayed),
                dialogue?.IsOpen ?? false, dialogue?.CloseMaskForTests, dialogue?.IsAwaitingChoice ?? false,
                dialogue?.CurrentLineForTests?.Text));
        }

        public EntityScriptProxy SpawnEntityByRecordId(EntityScriptProxy logicEntity, int entityRecordId)
        {
            Activations.Add((logicEntity, entityRecordId));
            return LastSpawn = new EntityScriptProxy();
        }

        public void SetForcedCameraLookAt(int x, int y, int z) => throw new NotSupportedException();
        public int LogicTicksThisFrame(float elapsedTime) => 1;
        public void DestroyEntity(EntityScriptProxy entity) => throw new NotSupportedException();
        public void DestroyEntity(EntityScriptProxy entity, int effectId) => throw new NotSupportedException();
    }

    private sealed record Observation(
        int Slot, (int X, int Y) Position, (uint Animation, uint Direction) Target,
        (uint Animation, uint Direction) SavedTarget, uint PlayerAnimation, int? CameraTarget,
        bool DetourAttempted, int? DetourWaypoint, int ActivationCount, bool JoinsBirthTick, int? ActiveCollision,
        uint ControlFlags, bool IntroComplete, bool CabinAnswer, bool VisitGuard, bool InteractionArmed,
        bool QuestionDisplayed, bool DialogueOpen, int? CloseMask, bool AwaitingChoice, string? DialogueLine);
}
