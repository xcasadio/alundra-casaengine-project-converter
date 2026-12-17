#nullable enable
using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using Alundra.Dialogues;
using Alundra.Entities;
using Alundra.Events;
using Alundra.Hero;
using Alundra.Maps;
using Alundra.SaveGames;
using Alundra.Session;
using Alundra.Tests.Support;
using CasaEngine.Framework.AI.Navigation;
using CasaEngine.Framework.Dialogue.Runtime;
using CasaEngine.Framework.SaveGames;
using Xunit;

namespace Alundra.Tests.Arcs;

public sealed class Sailor12PilotTests : IDisposable
{
    private const int Map = 389;
    private const int SailorRecord = 12;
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
        var pilot = new Pilot();
        pilot.Step();
        pilot.Step();
        Assert.Equal(WalkWait, pilot.Sailor.EventProgramState.CodeIndex);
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
            Assert.Equal(pc, pilot.Sailor.EventProgramState.CodeIndex);
            Assert.Equal(direction, pilot.Sailor.TargetDirection);
            Assert.Equal(1u, pilot.Sailor.TargetAnimationId);

            var stepX = Math.Sign(dx) * Pixel;
            var stepY = Math.Sign(dy) * Pixel;
            pilot.Sailor.PosX += dx * Pixel - stepX;
            pilot.Sailor.PosY += dy * Pixel - stepY;
            pilot.Step();
            Assert.Equal(pc, pilot.Sailor.EventProgramState.CodeIndex);
            Assert.Empty(pilot.Activations);

            pilot.Sailor.PosX += stepX;
            pilot.Sailor.PosY += stepY;
            pilot.Step();
        }

        Assert.Equal(InteractWait, pilot.Sailor.EventProgramState.CodeIndex);
        Assert.Equal(0u, pilot.Sailor.TargetAnimationId);
        Assert.Equal(0u, pilot.Sailor.TargetDirection);
        Assert.Equal((160 * Pixel, 432 * Pixel), (pilot.Sailor.PosX, pilot.Sailor.PosY));
        Assert.Equal((pilot.Sailor, 18), Assert.Single(pilot.Activations));
        Assert.False(HasFlag(pilot.GameState, IntroComplete));
        Assert.False(HasFlag(pilot.GameState, CabinAnswer));
    }

    [Theory]
    [InlineData(0, "First answer", 51)]
    [InlineData(1, "Second answer", 45)]
    public void Interact_BothChoicesRestoreControlAndPersistFlag863(int choice, string answer, int answerPc)
    {
        var pilot = new Pilot();
        SetFlag(pilot.GameState, IntroComplete);
        _dialogue.AttachToWorld(new DialogueService(), pilot.GameState);
        _dialogue.InstallForMapEntry();
        EtcStringTable.SetEtcDialogueAssetForTests(DialogueTestAssets.BuildEtc((0x43, "Yes"), (0x44, "No")));
        pilot.DialogueDirector = _dialogue;
        pilot.Runner.MapDialogueAsset = DialogueTestAssets.BuildMultiNode("Sailor12Pilot",
            ("M389_S001", new[] { "Question[flag id=999/]" }),
            ("M389_S002", new[] { "First answer" }),
            ("M389_S003", new[] { "Second answer" }),
            ("M389_S009", new[] { "Alternate greeting" }));

        var trace = new List<(int Slot, int Pc)>();
        pilot.Runner.TraceSink = record => trace.Add((record.ProgramSlot, record.CodeIndex));
        pilot.Step();
        Assert.Equal(InteractWait, pilot.Sailor.EventProgramState.CodeIndex);
        Assert.False(_dialogue.IsOpen);

        pilot.ActiveCollisionEntity = pilot.Sailor;
        pilot.Step();
        Assert.Null(pilot.ActiveCollisionEntity);
        Assert.True(HasFlag(pilot.GameState, InteractArmed));
        Assert.False(_dialogue.IsOpen);
        pilot.Step();
        Assert.True(_dialogue.IsOpen);
        Assert.Equal(37, pilot.Sailor.EventProgramState.CodeIndex);
        Assert.False(HasFlag(pilot.GameState, QuestionDisplayed));
        Assert.Equal(4, _dialogue.CloseMaskForTests);
        Assert.NotEqual(0u, pilot.GameState.PlayerControlFlags & GameState.PlayerControlBits.ControlLocked);

        var button = new DialogueHarnessButton();
        void Tick()
        {
            _dialogue.Tick();
            pilot.Step();
            pilot.GameState.LastPadState = new PadState { ButtonsHold = button.HoldForThisFrame(_dialogue) };
        }

        AdvanceUntil(() => _dialogue.IsAwaitingChoice, Tick);
        Assert.True(HasFlag(pilot.GameState, QuestionDisplayed));
        Assert.Equal(ChoiceWait, pilot.Sailor.EventProgramState.CodeIndex);
        Assert.Equal(new[] { "Yes", "No" }, _dialogue.ChoicesForTests);
        Tick();
        Assert.Equal(ChoiceWait, pilot.Sailor.EventProgramState.CodeIndex);
        Assert.False(HasFlag(pilot.GameState, CabinAnswer));
        Assert.True(_dialogue.SelectChoiceForTests(choice));

        AdvanceUntil(() => _dialogue.CurrentLineForTests?.Text == answer, Tick);
        Assert.Equal(54, pilot.Sailor.EventProgramState.CodeIndex);
        Assert.False(HasFlag(pilot.GameState, CabinAnswer));
        Assert.NotEqual(0u, pilot.GameState.PlayerControlFlags & GameState.PlayerControlBits.ControlLocked);
        AdvanceUntil(() => pilot.Sailor.EventProgramState.CodeIndex == InteractWait, Tick);

        var tickSlot = ScriptHelper.ProgramCTick;
        Assert.Equal(
            new[] { (tickSlot, InteractWait), (ScriptHelper.ProgramFInteract, InteractStart),
                (tickSlot, 32), (tickSlot, 35), (tickSlot, 37), (tickSlot, ChoiceWait),
                (tickSlot, 41), (tickSlot, answerPc), (tickSlot, 54), (tickSlot, 55),
                (tickSlot, 58), (tickSlot, 61), (tickSlot, 64) },
            trace.Where(entry => entry.Pc is InteractWait or InteractStart or 32 or 35 or 37
                or ChoiceWait or 41 or 45 or 51 or 54 or 55 or 58 or 61 or 64).Distinct());
        Assert.False(_dialogue.IsOpen);
        Assert.Equal(0u, pilot.GameState.PlayerControlFlags);
        Assert.False(HasFlag(pilot.GameState, InteractArmed));
        Assert.False(HasFlag(pilot.GameState, QuestionDisplayed));
        Assert.True(HasFlag(pilot.GameState, CabinAnswer));
        Assert.False(HasFlag(pilot.GameState, VisitGuard));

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

    private static void AdvanceUntil(Func<bool> reached, Action tick)
    {
        for (var i = 0; i < 180 && !reached(); i++)
        {
            tick();
        }

        Assert.True(reached(), "The dialogue did not reach the expected state within 180 logic ticks.");
    }

    private sealed class Pilot : IScriptHost, IEntityWorldContext
    {
        public Pilot()
        {
            var document = new EventProgramDocument
            {
                MapIndex = Map,
                EventCodesCTable = new int[SailorRecord + 1],
                EventCodesFTable = new int[SailorRecord + 1],
                Codes = Codes,
            };
            document.EventCodesFTable[SailorRecord] = InteractStart;
            Runner = new EventProgramRunner(document, GameState, this);
            Sailor = new EntityScriptProxy
            {
                ScriptHost = this,
                EntityRefId = SailorRecord,
                Status = EntityStatus.Normal,
                PosX = 256 * Pixel,
                PosY = 256 * Pixel,
            };
            Sailor.ProgramIndexes[ScriptHelper.ProgramCTick] = 140;
            Sailor.ProgramIndexes[ScriptHelper.ProgramFInteract] = 140;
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
        public NavigationGrid2D? NavigationGrid => null;
        public HeroController? PlayerController => null;
        public IReadOnlyList<EntityScriptProxy> SpawnedEntities { get; }
        public IReadOnlyList<EntityScriptProxy> Collidables => Array.Empty<EntityScriptProxy>();
        public List<(EntityScriptProxy Owner, int RecordId)> Activations { get; } = new();

        public void Step()
        {
            Sailor.PickEventTrigger();
            Sailor.RunPickedEvent(Runner);
        }

        public EntityScriptProxy SpawnEntityByRecordId(EntityScriptProxy logicEntity, int entityRecordId)
        {
            Activations.Add((logicEntity, entityRecordId));
            return new EntityScriptProxy();
        }

        public void SetForcedCameraLookAt(int x, int y, int z) => throw new NotSupportedException();
        public int LogicTicksThisFrame(float elapsedTime) => 1;
        public void DestroyEntity(EntityScriptProxy entity) => throw new NotSupportedException();
        public void DestroyEntity(EntityScriptProxy entity, int effectId) => throw new NotSupportedException();
    }
}
