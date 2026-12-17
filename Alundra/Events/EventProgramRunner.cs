#nullable enable
using System;
using System.Collections.Generic;
using CasaEngine.Core.Logging;
using CasaEngine.Engine.Environment;
using CasaEngine.Framework.AI.Navigation;
using CasaEngine.Framework.Dialogue.Assets;
using CasaEngine.Framework.Dialogue.Presentation;
using CasaEngine.Framework.Dialogue.Runtime;
using CasaEngine.Framework.Dialogue.Yarn;
using Microsoft.Xna.Framework;
using Alundra.Maps;
using Alundra.Session;
using Alundra.Entities;
using Alundra.Ai;
using Alundra.Ai.Enemies;
using Alundra.Ai.Objects;
using Alundra.Ai.Projectiles;
using Alundra.Hero;
using Alundra.Combat;
using Alundra.Rng;
using Alundra.Physics;
using Alundra.Rendering.Effects;
using Alundra.Transitions;
using Alundra.Dialogues;
using Alundra.Dialogues.Yarn;

namespace Alundra.Events;

public sealed partial class EventProgramRunner : IEventProgramRunner
{
    public int ScriptRunCount { get; private set; }
    public int SpriteEventRunCount { get; private set; }

    /// <summary>E16.e L1: how many of the <see cref="SpriteEventRunCount"/> calls were dispatched to the save book
    /// (<see cref="SaveBook.TryMatch"/>); every other one stays a counted no-op.</summary>
    public int SaveBookEventRunCount { get; private set; }

    /// <summary>E14.a0 (D-E14-1): how many of the <see cref="SpriteEventRunCount"/> calls were dispatched to a native
    /// handler of <see cref="NativeSprites"/>.</summary>
    public int NativeHandlerRunCount { get; private set; }

    /// <summary>E14.a1c (journal of the native handlers): how many times each (slot, code) of the registry ran, all sprite types together; read by the arcs that count the calls of a handler directly (never inferred from the life points).</summary>
    internal IReadOnlyDictionary<(int Slot, int Code), int> NativeHandlerRunCounts => _nativeHandlerRunCounts;

    private readonly Dictionary<(int Slot, int Code), int> _nativeHandlerRunCounts = new();

    /// <summary>E14.a0 (D-E14-1): the registry of the native sprite handlers by (slot, code) and sprite type. In production it holds the
    /// Beannoid's A1, C1 and D1 for the type 335 (E14.a1b, <see cref="BeannoideAi"/>), the Muruta's A0, C10 and D9 for the type 347 (E14.a1c, <see cref="MurutaAi"/>), the C61 of the sword wave (E20.f3c, <see cref="WaveSwordAi"/>),
    /// the A255 and C255 of the pickup objects (E20.e0c, <see cref="PickupAi"/>) and the C94 of the charged arrow (E20.f4, <see cref="ChargedArrowAi"/>), the E17 of the normal arrows (E20.f5, <see cref="ArrowAi"/>), the C76 of the pushable pillar (E20.g5a, <see cref="PillarAi"/>) the C23 of the liftable objects (E20.g1a, <see cref="LiftableAi"/>) and the E2 of the breakable objects (E20.g2b, <see cref="LiftableAi.RegisterBreak"/>). Consulted after
    /// the save book and E0/E1, which stay outside it.</summary>
    internal NativeSpriteRegistry NativeSprites { get; } = NativeSpriteRegistry.CreateForProduction();

    /// <summary>E14.a0 (D-E14-5): true by default; false turns the registry off, so every native handler of it is a counted
    /// no-op again. Set by the arenas of the hit-pass oracles (E20.c1a, E20.c1b), whose runs expect the Beannoids to stay
    /// still as the oracle's stubs.</summary>
    internal bool NativeHandlersEnabled { get; set; } = true;

    /// <summary>
    /// E20.f4 (docs/plan-e20-heros.md section 1.20, D-F4-7), test seam, per thread, null in production: when non-null, a native handler runs for an entity whose <see cref="EntityScriptProxy.SpriteType"/> (the index, plus <c>0x100</c> for a page of the map) is in the set EVEN WHEN
    /// <see cref="NativeHandlersEnabled"/> is false, and not for the other types while it is false. An arena of the hit passes keeps the switch off, so that the Beannoids stay inert as the oracle's stubs, and names the types of the projectiles it wants to see run. With the switch on the set changes nothing.
    /// </summary>
    [ThreadStatic]
    internal static IReadOnlySet<int>? NativeSpriteTypeFilterForTests;

    private readonly HashSet<(int Slot, int Code)> _loggedNoOpKeys = new();

    /// <summary>
    /// Trace seam for the headless intro trace harness (Alundra.Tests/Arcs/HeadlessIntroSimulation.cs) - null
    /// by default (zero cost: a single null-check per dispatched opcode, no allocation) and never set by
    /// production code. When non-null, <see cref="RunOneScriptCall"/> reports every dispatched opcode
    /// (after <see cref="Dispatch"/>, so its <see cref="EventTraceKind"/> is known) plus the 0xFF/0x00
    /// program-boundary terminations, so a caller can reconstruct the exact linear "skip path" the
    /// interpreter took without re-implementing any dispatch logic of its own.
    /// </summary>
    internal Action<EventTraceRecord>? TraceSink { get; set; }

    /// <summary>Overrides <see cref="ProductionLoopBudget"/> for this runner when set (null by default: the
    /// production budget applies). <see cref="RunOneScriptCall"/> ends a script call after this many
    /// dispatched opcodes without reaching a natural end/suspend, reporting
    /// <see cref="EventTraceKind.LoopBudgetExceeded"/> through <see cref="TraceSink"/> instead of hanging
    /// forever - see that trace kind's own doc. Set explicitly by the intro trace harness (20000) and by
    /// tests that need a different budget.</summary>
    internal int? MaxIterationsPerCall { get; set; }

    /// <summary>
    /// The production loop guard (E19.a T4, D-E19-3, docs/plan-e19-opcodes.md): after this many dispatched opcodes
    /// in one script call, the program yields until the next frame with its position kept, as a Break would - a
    /// documented deviation from the original, which has no guard. 8.5 times the worst suspend-free timer loop
    /// measured on the corpus (120, map 440 @1257) and 19.7 times its longest finite suspend-free run (52, map
    /// 11 F[2] @408). Slots B and C resume at the same opcode next frame. A, D, E and F never resume (they run on a
    /// shared scratch state re-initialized at every <see cref="RunScript"/>): a cut program of those slots starts
    /// over from its first opcode the next time the slot runs it, as it does after any yield.
    /// </summary>
    internal const int ProductionLoopBudget = 1024;

    /// <summary>The (owner, slot, program index of that slot) triples whose loop guard already logged: the pc is
    /// not part of the key (a B or C loop resumes at a different pc every frame), and the program index
    /// separates the map events, which all have the hero as owner and slot B.</summary>
    private readonly HashSet<(EntityScriptProxy Owner, int Slot, int ProgramIndex)> _loggedLoopGuards = new();

    /// <summary>
    /// E15.c T5 (docs/plan-e15-yarn.md, contract item 1): this world's own <c>dialogue_{mapId}</c> Yarn
    /// asset (map table, text-id bit 0x80 set), held by <see cref="WorldProxy.InitializeWithWorld"/>
    /// through <c>AssetCatalog</c>/the game's asset manager and handed here as a plain settable property
    /// (same "17 existing call sites keep compiling" reasoning as the pre-E15.c <c>LocalDialogueStrings</c>
    /// this supersedes) - null means "this world's map has no dialogue asset", the same degraded fallback
    /// opcode 0x0D's own resolution already had for a missing local table.
    /// </summary>
    internal DialogueAsset? MapDialogueAsset { get; set; }

    /// <summary>
    /// E15.c T5: the shared <c>map_alundra</c> Yarn asset (<c>dialogue_shared</c>, text-id bit 0x80
    /// clear) - held once per project the same way. Null only when the export has none.
    /// </summary>
    internal DialogueAsset? SharedDialogueAsset { get; set; }

    private readonly EventProgramDocument? _document;
    private readonly byte[]? _codes;
    private readonly GameState _gameState;
    private readonly IEntityWorldContext _worldContext;

    private readonly HashSet<int> _loggedUnknownOpcodes = new();
    private readonly HashSet<int> _loggedDegradedOpcodes = new();
    private readonly HashSet<int> _loggedFailedActivations = new();
    private readonly HashSet<(int Opcode, int Record)> _loggedFailedSpawns = new();
    private bool _loggedNoDocument;
    private bool _loggedGlobalTableFallback;
    private bool _loggedSpriteEventOnce;

    /// <summary>
    /// Shared scratch <see cref="EventProgramState"/> for every NON-RESUMING slot - A (Load), D (Touch),
    /// E (Deactivate) and F (Interact) - the original never gives any of these their own per-entity state,
    /// they all run off the SAME <c>_gameEngine.StaticVariables.g_eventProgramState</c>
    /// (EntityEventHandlers.cs:234), one instance shared across every call to any of the four (only B/Map
    /// and C/Tick resume the entity's own persisted <see cref="EntityScriptProxy.EventProgramState"/>
    /// instead - see <see cref="RunScript"/>). Reused (not reconstructed) by every such call so that
    /// <see cref="EventProgramState.Result"/> - never cleared by <see cref="InitializeEventData"/> - carries
    /// across sequential calls exactly like the original: a Load program that starts with a conditional
    /// opcode reading a <c>Result</c> a previous, unrelated A/D/E/F call happened to leave behind sees that
    /// same stale value. A V1 deviation only in that this runtime has one runner (hence one shared state)
    /// per world rather than one process-wide global, which does not matter in practice since only one
    /// world is ever interpreting these programs at a time.
    /// </summary>
    private readonly EventProgramState _slotAScratchState = new();

    /// <summary>E20.c1b K4 test seam: the state shared by the programs A, D, E and F (the binary's <c>0x8013D9E8</c>, whose <see cref="EventProgramState.Result"/> is <c>0x8013DA14</c>).</summary>
    internal EventProgramState SharedProgramStateForTests => _slotAScratchState;

    public EventProgramRunner(EventProgramDocument? document, GameState gameState, IEntityWorldContext? worldContext = null)
    {
        _document = document;
        _codes = document?.CodesAsBytes();
        _gameState = gameState;
        _worldContext = worldContext ?? NoOpEntityWorldContext.Instance;
    }

    /// <summary>
    /// Full port of the slot resume/reset policy of <c>EntityEventHandlers.RunScript</c> @ 0x8004205c
    /// (EntityEventHandlers.cs:232-296) and its END_SCRIPT <c>g_clearProgramState</c> handling (:343-358,
    /// :382-391).
    ///
    /// <c>g_clearProgramState</c> (E19.d D6, D-E19-22): the original resets the flag at the start of every call and re-tests it
    /// after EVERY dispatched opcode (EntityEventHandlers.cs:300, :345-358, :382-391; binary <c>0x80042310</c>), with the
    /// logic entity read BEFORE the opcode: when that entity is the owner, the state that is running is cleared at the end of
    /// the call (on an End, a Break or a suspension alike); otherwise the logic entity's own <c>EventProgramState</c> is
    /// cleared at once. The flag is reset by the test in both cases (the decompilation resets it in the second one only).
    /// <see cref="RunOneScriptCall"/> does all of it, so a direct call with an explicit state behaves like this method.
    /// Only 0x40 raises the flag in this port (the <c>FunctionTypeC</c> handler that also does is native AI, E14).
    /// </summary>
    public void RunScript(EntityScriptProxy entity, int programSlot)
    {
        ScriptRunCount++;

        if (_document == null || _codes == null)
        {
            if (!_loggedNoDocument)
            {
                _loggedNoDocument = true;
                Logs.WriteWarning(
                    "EventProgramRunner: no event-code document loaded for this world; RunScript "
                    + "is a counted no-op (degraded mode).");
            }

            return;
        }

        var nativeSailor = Sailor12Enabled && _document.MapIndex == Sailor12Map
            && entity.EntityRefId == Sailor12Record
            && programSlot is ScriptHelper.ProgramCTick or ScriptHelper.ProgramFInteract
            && entity.ProgramIndexes[programSlot] == Sailor12LocalProgram;
        var nativeCabin = IsShipCabinArrival(entity, programSlot);
        var nativeCamera = IsShipCameraTravel(entity, programSlot);
        var shipBlocks = ShipBlocksEnabled && _document.MapIndex == ShipMap;
        var nativeBlockLoad = shipBlocks && IsShipBlockLoad(entity, programSlot);
        var nativeBlockZone = shipBlocks && IsShipBlockZone(entity, programSlot);
        var shipSailorRoutines = ShipSailorRoutinesEnabled && _document.MapIndex == ShipMap;
        var nativeSailorLoad = shipSailorRoutines && IsShipSailorLoad(entity, programSlot);
        var patrolDistance = shipSailorRoutines ? GetShipSailorPatrolDistance(entity, programSlot) : 0;
        var shipGull = FindShipGull(entity, programSlot);
        var shipCrewRelay = FindShipCrewRelay(entity, programSlot);
        var shipInteraction = FindShipSailorInteraction(entity, programSlot);
        var immediateLocalDialogue = FindImmediateLocalDialogue(entity, programSlot);
        var map168Interaction = IsMap168Interaction(entity, programSlot);
        var closeGatedDialogue = FindCloseGatedDialogue(entity, programSlot);
        var temporaryInteractionDialogue = FindTemporaryInteractionDialogue(entity, programSlot);
        EventProgramState state;
        var resumed = false;

        switch (programSlot)
        {
            case ScriptHelper.ProgramBMap:
                // EntityEventHandlers.cs:242-249.
                state = entity.EventProgramState;
                if (state.Codes != null)
                {
                    resumed = true;
                }

                break;

            case ScriptHelper.ProgramCTick:
                // EntityEventHandlers.cs:251-264.
                state = entity.EventProgramState;
                resumed = nativeSailor ? state.Sailor12.Stage != Sailor12Stage.Start
                    : nativeCabin ? state.ShipCabin.Phase != ShipCabinPhase.Start
                    : nativeCamera ? state.ShipCamera != ShipCameraStage.Start
                    : nativeBlockZone ? state.ShipBlockZone != ShipBlockZonePhase.Start
                    : patrolDistance > 0 ? state.ShipSailorPatrol.Started
                    : shipGull.HasValue ? state.ShipGull.Stage != ShipGullStage.Start
                    : shipCrewRelay.HasValue ? state.ShipCrew.Started
                    : map168Interaction ? state.Map168Interaction != Map168InteractionStage.Start
                    : closeGatedDialogue.HasValue ? state.CloseGatedDialogue != CloseGatedDialogueStage.Start
                    : temporaryInteractionDialogue.HasValue ? state.TemporaryInteractionDialogue != TemporaryInteractionDialogueStage.Start
                    : state.Codes != null;
                if (resumed && entity.MapEventProgramId != ScriptHelper.ProgramCTick)
                {
                    entity.TargetAnimationId = entity.LastTargetAnimationId;
                    entity.TargetDirection = entity.LastTargetDirection;
                }

                break;

            case ScriptHelper.ProgramFInteract:
                // EntityEventHandlers.cs:266-273 - always zeroes the PLAYER's own forces, regardless of
                // which entity is actually running this slot F program.
                if (_worldContext.PlayerEntity is { } player)
                {
                    player.ForceStepY = 0;
                    player.ForceStepX = 0;
                    player.ForceY = 0;
                    player.ForceX = 0;
                }

                goto default;

            default: // A (Load), D (Touch), E (Deactivate), and F falling through from above.
                // EntityEventHandlers.cs:275-279.
                if (entity.MapEventProgramId == ScriptHelper.ProgramCTick)
                {
                    entity.LastTargetAnimationId = entity.TargetAnimationId;
                    entity.LastTargetDirection = entity.TargetDirection;
                }

                state = _slotAScratchState; // shared scratch for A/D/E/F - see its own doc.
                break;
        }

        if (!nativeSailor && !nativeCabin && !nativeCamera && !nativeBlockLoad && !nativeBlockZone
            && !nativeSailorLoad && patrolDistance == 0 && shipGull == null && shipCrewRelay == null && shipInteraction == null
            && !immediateLocalDialogue.HasValue && !map168Interaction && !closeGatedDialogue.HasValue
            && !temporaryInteractionDialogue.HasValue && !resumed)
        {
            InitializeEventData(entity, programSlot, state);
        }

        // EntityEventHandlers.cs:297 (SET_LOGIC_MODE) - both the resumed and re-initialized paths reach
        // this same assignment next, in the original.
        entity.MapEventProgramId = programSlot;

        if (shipGull is { } gull)
        {
            ClearProgramStateRequested = false;
            var logic = entity.LogicEntity ?? entity;
            if (programSlot == ScriptHelper.ProgramALoad)
            {
                InitializeShipGull(entity.EntityRefId, logic, state);
            }
            else
            {
                RunShipGullFlight(logic, state, gull);
            }

            return;
        }

        if (nativeSailorLoad)
        {
            ClearProgramStateRequested = false;
            InitializeShipSailor(entity.EntityRefId, entity.LogicEntity ?? entity, state);
            return;
        }

        if (patrolDistance > 0)
        {
            ClearProgramStateRequested = false;
            RunShipSailorPatrol(entity.LogicEntity ?? entity, state, patrolDistance);
            return;
        }

        if (nativeBlockLoad)
        {
            ClearProgramStateRequested = false;
            SetScriptedGravity(entity.LogicEntity ?? entity, enabled: false);
            return;
        }

        if (nativeBlockZone)
        {
            ClearProgramStateRequested = false;
            RunShipBlockZone(state);
            return;
        }

        if (nativeCamera)
        {
            ClearProgramStateRequested = false;
            RunShipCameraTravel(entity.LogicEntity ?? entity, state);
            return;
        }

        if (shipCrewRelay is { } relay)
        {
            ClearProgramStateRequested = false;
            RunShipCrewRelay(entity.LogicEntity ?? entity, state, relay);
            return;
        }

        if (nativeCabin)
        {
            ClearProgramStateRequested = false;
            RunShipCabinArrival(entity.LogicEntity ?? entity, state);
            return;
        }

        if (nativeSailor)
        {
            ClearProgramStateRequested = false;
            if (programSlot == ScriptHelper.ProgramFInteract)
            {
                SetScenarioFlag(Sailor12InteractRequested, true);
                // F leaves the shared result intact but, like any completed instruction, consumes the wait marker.
                state.Parameters[1] = 0;
            }
            else
            {
                RunSailor12Tick(entity.LogicEntity ?? entity, ref state.Sailor12);
            }

            return;
        }

        if (shipInteraction is { } interaction)
        {
            ClearProgramStateRequested = false;
            RunShipSailorInteraction(entity.LogicEntity ?? entity, state, interaction);
            return;
        }

        if (immediateLocalDialogue is { } localDialogue)
        {
            RunImmediateLocalDialogue(entity.LogicEntity ?? entity, state, localDialogue.DialogueOperand, localDialogue.ControlMode, localDialogue.FaceHero);
            return;
        }

        if (map168Interaction)
        {
            if (programSlot == ScriptHelper.ProgramCTick)
            {
                RunMap168InteractionTick(entity.LogicEntity ?? entity, state);
            }
            else
            {
                RunTemporaryInteractionSignal(state, Map168InteractionRequested);
            }

            return;
        }

        if (closeGatedDialogue is { } dialogue)
        {
            if (programSlot == ScriptHelper.ProgramCTick)
            {
                RunCloseGatedDialogueTick(entity.LogicEntity ?? entity, state, dialogue);
            }
            else
            {
                RunCloseGatedDialogueTrigger(state, dialogue);
            }

            return;
        }

        if (temporaryInteractionDialogue is { } temporaryDialogue)
        {
            if (programSlot == ScriptHelper.ProgramCTick)
            {
                RunTemporaryInteractionDialogueTick(entity.LogicEntity ?? entity, state, temporaryDialogue);
            }
            else
            {
                RunTemporaryInteractionSignal(state, temporaryDialogue.RequestFlag);
            }

            return;
        }

        RunOneScriptCall(entity, state, programSlot);
    }

    /// <summary>
    /// Port of <c>StaticVariables.g_clearProgramState</c>, raised by 0x40 and consumed by <see cref="RunOneScriptCall"/> after
    /// the opcode that raised it - see <see cref="RunScript"/>'s own doc.
    /// </summary>
    internal bool ClearProgramStateRequested;

    /// <summary>
    /// Port of <c>GameEngine.RunSpriteEvent</c> (GameEngine.cs:2224-2228) and of its table lookup
    /// (<c>g_entityEventFunctionsByType</c>, 0x800C4F34, <c>SpriteEventHandlers.RunSpriteEvent</c>) restricted, by
    /// E16.e L1 (docs/plan-e16-etat-partie.md), to ONE entity: the save book (<see cref="SaveBook"/>),
    /// whose slot F code 1 (<c>Script_FInteract_FUN_8007fc64</c>) and slot C code 72
    /// (<c>AI_ProcessWarpTransitionState</c>, 0x8007B998) are dispatched to it, and only when
    /// <see cref="SaveBook.TryMatch"/> holds all together (type 237, a native slot, a book code). Every call
    /// is counted in <see cref="SpriteEventRunCount"/>; every other native handler (the ~120 of E14) stays a
    /// counted no-op, as before E16.e.
    /// </summary>
    public void RunSpriteEvent(EntityScriptProxy entity)
    {
        SpriteEventRunCount++;

        if (SaveBook.TryMatch(entity, out var bookSlot))
        {
            SaveBookEventRunCount++;
            if (bookSlot == ScriptHelper.ProgramFInteract)
            {
                SaveBook.Instance.RunInteract(entity, _worldContext, _gameState);
            }
            else
            {
                SaveBook.Instance.RunTick(entity, _worldContext, _gameState);
            }

            return;
        }

        // E19.d2b (D-E19-29, O-E19-4 in part): the native handler 0x8007ED10 of slot E, reached at each tick of the Deactivated state
        // while the scripted E program is empty, is DestroyEntity(e, -1) (0x8003A59C) for the indexes 0 and 1 (status 4, the letter -1 and, since E14.a1b, the break effect
        // of the sprite header; the loot stays the named stub of E20.e0, O-E19-23). Index 2 and the other slots stay counted no-ops.
        if (entity.EventTrigger == ScriptHelper.ProgramEDeactivate
            && (entity.ProgramIndexes[ScriptHelper.ProgramEDeactivate] & 0x7f) == 0
            && IsInlineDeactivateCode(entity.SpriteProgramIndexes[ScriptHelper.ProgramEDeactivate]))
        {
            entity.ScriptHost?.DestroyEntity(entity, -1);
            return;
        }

        // E14.a0 (D-E14-1, D-E14-5): the registry of the native handlers, by (slot, code) and sprite type; the book and E0/E1
        // above stay outside it. A native slot only (the test RunPickedEvent already made), the switch on.
        var nativeSlot = entity.EventTrigger;
        if (nativeSlot >= 0 && nativeSlot < entity.ProgramIndexes.Length && (entity.ProgramIndexes[nativeSlot] & 0x7f) == 0)
        {
            var nativeCode = entity.SpriteProgramIndexes[nativeSlot];
            if ((NativeHandlersEnabled || NativeSpriteTypeFilterForTests?.Contains(entity.SpriteType) == true)
                && NativeSprites.TryGet(nativeSlot, nativeCode, entity.SpriteType, out var nativeHandler))
            {
                NativeHandlerRunCount++;
                _nativeHandlerRunCounts[(nativeSlot, nativeCode)] = _nativeHandlerRunCounts.GetValueOrDefault((nativeSlot, nativeCode)) + 1;
                nativeHandler!(entity, _worldContext, _gameState);
                return;
            }

            if (_loggedNoOpKeys.Add((nativeSlot, nativeCode)))
            {
                Logs.WriteDebug(
                    $"EventProgramRunner: native sprite handler slot {nativeSlot} code {nativeCode} (sprite type {entity.SpriteType}) "
                    + "has no registered handler - counted no-op.");
            }
        }

        if (!_loggedSpriteEventOnce)
        {
            _loggedSpriteEventOnce = true;
            Logs.WriteDebug(
                "EventProgramRunner: RunSpriteEvent (native sprite AI, "
                + "g_entityEventFunctionsByType) not interpreted in V1 - counted no-op.");
        }
    }

    /// <summary>E19.d2b / E20.f3a (D-F3-4): the codes of the program E (deactivation) that <see cref="RunSpriteEvent"/> treats in line, outside the registry of the native handlers: 0 and 1 (<c>0x8007ED10</c>, <c>DestroyEntity(e, -1)</c>) and, since E20.f3c (D-F3-5), 10 (<c>0x8007F23C</c>, the same body, found only on the sprites 27 to 29 of the sword wave: one branch for two addresses). The one
    /// definition shared by the runner and by the checker of the wired weapon types (<see cref="PlayerManager.UnhandledWeaponSpriteCodes"/>).</summary>
    internal static bool IsInlineDeactivateCode(int code) => (uint)code <= 1u || code == WaveSwordAi.DeactivateCode;

    /// <summary>Port of EntityEventHandlers.InitializeEventData @ 0x80041ee4 for slot A - see class doc
    /// on the 0x80 bit fallback. Internal for direct unit testing of the A-table &amp; 0x7f resolution.
    /// E19.m9 (O-E19-34): the binary writes only the program's start (+0, <c>Parameters[0]</c>) and the pc (+4,
    /// <c>CodeIndex</c>/<c>Sp</c>/<c>Codes</c>) - 0x80041F5C/0x80041F60; <c>Parameters[1..9]</c> (+8 to +0x28, the marker and the data
    /// of a pending wait) keep their values, so a program re-initialized while its first instruction waits goes on counting.</summary>
    internal void InitializeEventData(EntityScriptProxy entity, int programSlot, EventProgramState state)
    {
        var programIndex = entity.ProgramIndexes[programSlot];

        if ((programIndex & 0x80) == 0 && !_loggedGlobalTableFallback)
        {
            _loggedGlobalTableFallback = true;
            Logs.WriteDebug(
                $"EventProgramRunner: program index {programIndex} has bit 0x80 clear (original "
                + "would read the global AlundraMap/map_alundra table, not ported); falling back to the "
                + "current map's table.");
        }

        var table = _document!.TableFor(programSlot);
        var maskedIndex = programIndex & 0x7f;

        if (programIndex >= 0 && maskedIndex < table.Length)
        {
            state.CodeIndex = table[maskedIndex];
        }

        // E19.m9: no clear of Parameters[1..9] - the binary keeps them (see this method's own doc).
        state.Codes = _codes;

        if (_codes == null || _codes.Length == 0 || state.CodeIndex >= _codes.Length)
        {
            state.Sp = 0xFF;
        }
        else
        {
            state.Sp = _codes[state.CodeIndex];
        }

        state.Parameters[0] = state.CodeIndex;
    }

    /// <summary>Core fetch/dispatch/advance loop, port of the inner while loop of
    /// EntityEventHandlers.RunScript @ 0x8004205c (EntityEventHandlers.cs:304-377) - the command==0xFF
    /// and command==0x00 special cases, then <c>CodeIndex += result</c> for everything else, with 0
    /// meaning "suspend/end this call". Internal so synthetic interpreter tests can drive an explicit,
    /// reused <see cref="EventProgramState"/> across multiple calls (e.g. to exercise 0x37 Wait's
    /// multi-frame suspend/resume) independently of slot A's own always-fresh-state policy in
    /// <see cref="RunScript"/> above.</summary>
    internal void RunOneScriptCall(EntityScriptProxy entity, EventProgramState state, int programSlot = -1)
    {
        var iterations = 0;
        var clearRunningState = false; // g_clearProgramState raised by the owner's own logic: the state that runs is cleared at the end of the call.
        ClearProgramStateRequested = false;

        while (true)
        {
            if (++iterations > (MaxIterationsPerCall ?? ProductionLoopBudget))
            {
                // Cut BEFORE the opcode is read, touching neither CodeIndex nor Parameters: B and C resume
                // here next frame. The record carries the opcode about to be read (state.Sp is the one read
                // just before).
                var pending = state.Codes != null && state.CodeIndex < state.Codes.Length ? state.Codes[state.CodeIndex] : 0xFF;
                LogLoopGuardOnce(entity, programSlot, state.CodeIndex, pending);
                TraceSink?.Invoke(new EventTraceRecord(programSlot, state.CodeIndex, pending, EventTraceKind.LoopBudgetExceeded, 0, null, state));
                EndCall(state, clearRunningState);
                return;
            }

            var codeIndexAtFetch = state.CodeIndex;
            var variables = FillDataFromCommand(state);
            var command = variables[0];

            if (command == 0xFF)
            {
                TraceSink?.Invoke(new EventTraceRecord(programSlot, codeIndexAtFetch, command, EventTraceKind.End, 0, null, state));
                EndCall(state, clearRunningState);
                return;
            }

            if (command == 0x00)
            {
                state.Parameters[1] = 0;
                state.CodeIndex++;
                TraceSink?.Invoke(new EventTraceRecord(programSlot, codeIndexAtFetch, command, EventTraceKind.Break, 1, null, state));
                EndCall(state, clearRunningState);
                return;
            }

            _lastDispatchKind = EventTraceKind.Implemented;

            // E19.a T1 (D-E19-2, docs/plan-e19-opcodes.md §0.2.3): the handler's a0 is the LOGIC entity, read from
            // the owner's own word before EVERY instruction (0x80042284) - the owner itself until 0x42/0x43 retarget
            // it. Only 0x42 and 0x43 write the owner's word; the program state stays the owner's.
            var logic = entity.LogicEntity ?? entity;
            var result = Dispatch(command, logic, entity, variables, state);

            if (TraceSink != null)
            {
                EventOpcodeSizeTable.Entries.TryGetValue((byte)command, out var entry);
                var instructionSize = entry?.Size ?? 0;
                byte[]? parameters = null;
                if (instructionSize > 1)
                {
                    var count = Math.Max(0, Math.Min(instructionSize - 1, variables.Length - 1));
                    parameters = new byte[count];
                    for (var i = 0; i < count; i++)
                    {
                        parameters[i] = (byte)variables[i + 1];
                    }
                }

                TraceSink.Invoke(new EventTraceRecord(programSlot, codeIndexAtFetch, command, _lastDispatchKind, result, parameters, state));
            }

            // RunScript's test after every opcode (EntityEventHandlers.cs:345-358): the logic entity is the one read BEFORE the opcode.
            if (ClearProgramStateRequested)
            {
                ClearProgramStateRequested = false;
                if (ReferenceEquals(logic, entity))
                {
                    clearRunningState = true;
                }
                else
                {
                    ClearProgramState(logic.EventProgramState);
                }
            }

            if (result == 0)
            {
                EndCall(state, clearRunningState);
                return;
            }

            state.Parameters[1] = 0;
            state.CodeIndex += result;
        }
    }

    /// <summary>END_SCRIPT of <c>RunScript</c> (EntityEventHandlers.cs:382-391): the state that ran is cleared when its owner's own logic raised
    /// <c>g_clearProgramState</c> (<c>wasEntityCleared</c>), so the next call of a B or C program starts over from its first opcode.</summary>
    private static void EndCall(EventProgramState state, bool clearRunningState)
    {
        if (clearRunningState)
        {
            ClearProgramState(state);
        }
    }

    private static void ClearProgramState(EventProgramState state)
    {
        state.Sp = 0;
        state.Codes = null;
        state.Sailor12 = default;
        state.ShipCabin = default;
        state.ShipCamera = default;
        state.ShipBlockZone = default;
        state.ShipSailorPatrol = default;
        state.ShipGull = default;
        state.ShipCrew = default;
        state.Map168Interaction = default;
        state.CloseGatedDialogue = default;
        state.TemporaryInteractionDialogue = default;
    }

    private void SetPlayerControlLocked(bool locked)
    {
        if (locked)
        {
            _gameState.PlayerControlFlags |= GameState.PlayerControlBits.ControlLocked;
        }
        else
        {
            _gameState.PlayerControlFlags &= ~GameState.PlayerControlBits.ControlLocked;
        }
    }

    private static void SetScriptedGravity(EntityScriptProxy entity, bool enabled)
    {
        entity.Flags = enabled ? entity.Flags | EntityFlags.Gravity : entity.Flags & ~EntityFlags.Gravity;
        entity.ResyncControllerFromFlags();
    }

    private static void ReverseScriptDirection(EntityScriptProxy entity) =>
        entity.TargetDirection = (entity.TargetDirection + 0x10) & 0x1f;

    private static void SetScriptedVerticalSpeed(EntityScriptProxy entity, int speed8_8)
    {
        entity.ForceZ = speed8_8 << 8;
        if (entity.IsPlayer)
        {
            entity.HeroFlyMarked = true;
        }
    }

    private bool IsPlayerInArea(int minX, int maxX, int minY, int maxY, int minZ, int maxZ)
    {
        if (_worldContext.PlayerEntity is not { } player)
        {
            LogDegradedNoPlayerOpcodeOnce(0x3B, "CheckPlayerInArea");
            return false;
        }

        return player.TileX >= minX && player.TileX <= maxX
            && player.TileY >= minY && player.TileY <= maxY
            && player.TileZ >= minZ && player.TileZ <= maxZ;
    }

    private void PlayScriptSound2(int soundId)
    {
        if (_worldContext.SoundPlayer is { } soundPlayer)
        {
            soundPlayer.PlaySfx(soundId);
        }
        else
        {
            LogDegradedOpcodeOnce(0xBD, "PlaySound2", "sound system");
        }
    }

    private void SetScriptCellBits(int x, int y, int walkabilityMask, int groundPropertyMask, bool set)
    {
        if (_worldContext.CellMutator is not { } mutator)
        {
            LogDegradedCellOpcodeOnce(set ? 0x54 : 0x55, set ? "SetWalkable" : "SetUnwalkable");
            return;
        }

        if (set)
        {
            mutator.SetCellBits(x, y, walkabilityMask, groundPropertyMask);
        }
        else
        {
            mutator.ClearCellBits(x, y, walkabilityMask, groundPropertyMask);
        }
    }

    private void CopyScriptTiles(int srcX, int srcY, int width, int height, int dstX, int dstY)
    {
        if (_worldContext.CellMutator is { } mutator)
        {
            mutator.CopyCellRectangle(srcX, srcY, width, height, dstX, dstY);
        }
        else
        {
            LogDegradedCellOpcodeOnce(0x85, "ChangeAreaTileProperties");
        }
    }

    private bool IsScenarioFlagSet(uint flag) => (_gameState.GetFlag(flag) & ScenarioFlagMask(flag)) != 0;

    private void SetScenarioFlag(uint flag, bool set)
    {
        if (set)
        {
            _gameState.AddFlag(flag, ScenarioFlagMask(flag));
        }
        else
        {
            _gameState.SetFlag(flag, ~ScenarioFlagMask(flag));
        }
    }

    private static uint ScenarioFlagMask(uint flag) => 1u << (int)(flag & 31);

    private EventTraceKind _lastDispatchKind = EventTraceKind.Implemented;

    /// <summary>One warning per (owner, slot, program index) when the loop guard cuts a call - the channel of
    /// <see cref="UnknownOpcode"/> (<see cref="Logs.WriteWarning"/>), one set beside
    /// <see cref="_loggedUnknownOpcodes"/>.</summary>
    private void LogLoopGuardOnce(EntityScriptProxy owner, int programSlot, int codeIndex, int opcode)
    {
        var programIndex = programSlot >= 0 && programSlot < owner.ProgramIndexes.Length ? owner.ProgramIndexes[programSlot] : -1;
        if (!_loggedLoopGuards.Add((owner, programSlot, programIndex)))
        {
            return;
        }

        Logs.WriteWarning(
            $"EventProgramRunner: loop guard - entity[{owner.EntityRefId}] slot {programSlot} program {programIndex} "
            + $"dispatched more than {MaxIterationsPerCall ?? ProductionLoopBudget} opcodes in one call without suspending "
            + $"(next opcode 0x{opcode:x2} @{codeIndex}); yielding until the next frame (D-E19-3 deviation, logged once per program).");
    }

    /// <summary>
    /// Scratch buffer for <see cref="FillDataFromCommand"/> - deviation from the original AND from this
    /// port's own prior V1 shape: the decompiled <c>FillDataFromCommand</c> (EntityEventHandlers.cs:400-417)
    /// itself allocates its own local array every call too (the PSX C compiler just stack-allocates it, no
    /// GC pressure there), but the repo's own no-per-frame-allocation rule applies here regardless, since
    /// every Tick now calls this at least once per dispatched opcode (see <see cref="EntityScriptProxy.Update"/>).
    /// One instance per runner (not per <see cref="EventProgramState"/>): <see cref="RunOneScriptCall"/>
    /// always runs a single state to completion synchronously before this runner is free to fetch for any
    /// other state, so there is never more than one in-flight fetch to share a buffer across.
    /// </summary>
    private readonly int[] _fetchScratch = new int[10];

    /// <summary>Port of EntityEventHandlers.FillDataFromCommand (EntityEventHandlers.cs:400-417) - see
    /// <see cref="_fetchScratch"/>'s own doc for the one allocation deviation from the original.</summary>
    internal int[] FillDataFromCommand(EventProgramState state)
    {
        if (state.Codes == null || state.CodeIndex >= state.Codes.Length)
        {
            _fetchScratch[0] = 0xFF;
            return _fetchScratch;
        }

        state.Sp = state.Codes[state.CodeIndex];
        var length = Math.Min(10, state.Codes.Length - state.CodeIndex);
        for (var i = 0; i < length; i++)
        {
            _fetchScratch[i] = state.Codes[state.CodeIndex + i];
        }

        // Zero the tail past what was actually read this fetch - a shared, reused buffer must not leak a
        // PREVIOUS fetch's trailing bytes when this one has fewer than 10 remaining (matching the
        // zero-initialized "new int[10]" semantics the old per-call allocation gave for free).
        for (var i = length; i < _fetchScratch.Length; i++)
        {
            _fetchScratch[i] = 0;
        }

        return _fetchScratch;
    }

    /// <summary>
    /// The opcode switch, called as the original calls every handler (<c>h(logic, owner, &amp;pc, state)</c>,
    /// <c>RunScript</c> @ 0x8004205C): <paramref name="entity"/> is the LOGIC entity, the one every opcode acts on
    /// or takes as the reference of its searches (E19.a T1), and <paramref name="owner"/> the entity whose program
    /// runs - the one <c>0x42</c>/<c>0x43</c> retarget (<see cref="EntityScriptProxy.LogicEntity"/>).
    /// <paramref name="state"/> is the running program's state, on the owner.
    /// </summary>
    private bool _loggedProgramIndexOutOfRange40;
    private bool _loggedProgramIndexOutOfRange41;

    private static void LogProgramIndexOutOfRangeOnce(int opcode, int slot, ref bool logged)
    {
        if (logged)
        {
            return;
        }

        logged = true;
        Logs.WriteWarning(
            $"EventProgramRunner: opcode 0x{opcode:x2} with a program slot {slot} out of range (0..5); ignored - the original would write past its "
            + "array (E19.d D6, D-E19-22 correction; no such site in the corpus). Logged once per opcode.");
    }

    private int Dispatch(int command, EntityScriptProxy entity, EntityScriptProxy owner, int[] v, EventProgramState state)
    {
        switch (command)
        {
            case 0x01: // Do nothing (debug command) - Script_DoNothing
                return 1;

            case 0x02: // Goto - Script_2_002
                return SignExtend16((v[2] << 8) | v[1]);

            case 0x03: // If true goto - Script_3_003
                return state.Result != 0 ? SignExtend16((v[2] << 8) | v[1]) : 3;

            case 0x04: // If false goto - Script_4_004
                return state.Result == 0 ? SignExtend16((v[2] << 8) | v[1]) : 3;

            case 0x05: // Flag on - Script_5_005
            {
                var flag = (uint)((v[2] << 8) | v[1]);
                SetScenarioFlag(flag, true);
                return 3;
            }

            case 0x06: // Flag off - Script_6_006
            {
                var flag = (uint)((v[2] << 8) | v[1]);
                SetScenarioFlag(flag, false);
                return 3;
            }

            case 0x07: // Check entity in area - Script_7_007 (EntityEventHandlers.cs:539-582): Result = 1
                       // if ANY entity matched by v1's search type has TileX/TileY/TileZ inside the
                       // inclusive box v2..v7, else 0. The original iterates the match buffer BACKWARD
                       // (last match down to the first) - immaterial here since only "any match" is
                       // observed, not which one; ported forward over EntitySearchService's own order.
                state.Result = EntityInArea(entity, v) ? 1 : 0;
                return 8;

            case 0x08: // Turn by an amount - Script_8_008 @ 0x8003D404 (E19.c1 T3, docs/plan-e19-opcodes.md §1.2e):
                       // TargetDirection = (TargetDirection + v1) & 0x1F. Size 2.
                entity.TargetDirection = (entity.TargetDirection + (uint)v[1]) & 0x1f;
                return 2;

            case 0x09: // Set direction - Script_9_009
                entity.TargetDirection = (uint)(v[1] & 0x1f);
                return 2;

            case 0x0A: // Reverse direction - Script_10_00A
                ReverseScriptDirection(entity);
                return 1;

            case 0x0B: // Wait until the entity moved beyond a radius - Script_11_00B @ 0x8003D468 (E19.c1 T3): see
                       // WalkUntilBeyondRadius below.
                return WalkUntilBeyondRadius(entity, v, state);

            case 0x0C: // Random cardinal direction - Script_12_00C (E19.c1 T3): one draw of the shared generator
                       // (GameRandom, the original's seed 0x80098708 and constants), then TargetDirection =
                       // cardinal table[seed >> 30]. Size 1.
                entity.TargetDirection = AnimationTables.CardinalDirectionTable[(int)((uint)GameRandom.Next() >> 30)];
                return 1;

            case 0x10: // Player lose control - Script_16_010 (EntityEventHandlers.cs:680-684). The flag
                       // store IS the whole port: PlayerManager.MovePlayer's own InputBlockedMask
                       // gate reads it, at the same site the original tests it (PlayerManager.cs:38).
                       // E6 decision E6-1 deliberately declines an engine-level input cut - see
                       // GameState.PlayerControlFlags' own doc.
                SetPlayerControlLocked(true);
                return 1;

            case 0x11: // Player gain control - Script_17_011 (EntityEventHandlers.cs:686-690).
                SetPlayerControlLocked(false);
                return 1;

            case 0xC0: // Set equipped weapon - Script_192_0C0 @ 0x80041CDC (E20.f0 T1), PER THE BINARY: SetPlayerWeaponId(v1 + 1) (0x8004E484, the operand is a byte so
                       // the slot is 1..256 and only 1..6 is accepted), then PlayerControlFlags |= 0x80 (ForcedWeapon). Size 2, Result untouched. The bit stops the
                       // inventory (0x8002BB68), the warp gate (0x8002F1C4) and TryUseItem (0x8002ED80), which test the whole value; it stops neither
                       // PlayerTryAttack nor MovePlayer's 0x34 branch. Without item tables the weapon cannot be resolved (the setter's discarded lookup needs them):
                       // degraded, the bit is still posed.
                if (_worldContext.ItemTables is { } weaponTables)
                {
                    PlayerManager.SetPlayerWeaponId(_gameState, weaponTables, v[1] + 1);
                }
                else
                {
                    LogDegradedOpcodeOnce(0xC0, "SetEquippedWeapon", "item tables");
                }

                _gameState.PlayerControlFlags |= GameState.PlayerControlBits.ForcedWeapon;
                return 2;

            case 0xBC: // Increase player HpMax - Script_188_0BC @ 0x80041C00 (E20.c2a T3), PER THE BINARY: the hero entity's HpMax (+0x18) += the operand byte v1, capped at 0x32; the life is not touched.
                       // Written on the entity (the stats follow at the end of the next MovePlayer); the stats take it directly only without a hero that carries its life. Size 2, Result untouched.
                PlayerManager.IncreaseHpMax(_gameState, _worldContext.PlayerEntity, v[1]);
                return 2;

            case 0xC3: // Restore and init HP and MP - Script_195_0C3 @ 0x80041D6C (E20.c2a T3), PER THE BINARY: hero Hp (+0x14) = HpMax (+0x18); SetPlayerMp(GetPlayerMpMax()); then InitializeHpAndMp
                       // (0x8004B730), which snaps the four displayed counters of the HUD to the stats' maxima. Size 1, Result untouched.
                PlayerManager.RestoreLifeAndMagic(_gameState, _worldContext.PlayerEntity);
                return 1;

            case 0xC1: // Clear the scripted weapon lock - Script_193_0C1 @ 0x80041D18 (E20.f0 T1): PlayerControlFlags &= ~0x80. Size 1.
                _gameState.PlayerControlFlags &= ~GameState.PlayerControlBits.ForcedWeapon;
                return 1;

            case 0xC2: // Check the death-retry counter - Script_194_0C2 @ 0x80041D34 (E20.b2 T2, docs/plan-e20-heros.md section 1.4.1, D-B2-2), PER THE BINARY: Result = (byte [0x801EBA3E] >= the operand byte v1) ? 1 : 0, the two
                       // bytes loaded with lbu (unsigned), written whatever the previous Result. The byte is g_saveData + 0x756, the count of resumptions after a death (GameState.DeathRetryCount; nothing
                       // increments it before E18). The only user is the Snow King's scene (map 7, B[10] @1508, 0xC2 [20] then 0x03). Size 2.
                state.Result = _gameState.DeathRetryCount >= v[1] ? 1 : 0;
                return 2;

            case 0x16: // High gravity - Script_22_016
                SetScriptedGravity(entity, enabled: true);
                return 1;

            case 0x17: // Low gravity - Script_23_017
                SetScriptedGravity(entity, enabled: false);
                return 1;

            case 0x28: // Set class B - Script_40_028 @ 0x8003DC24 (E19.l1, docs/plan-e19-opcodes.md section 1.2m): ClassB
                       // (bit 3) of the logic entity's flags, nothing else. Size 1. The controller's walkability mask
                       // follows (ResyncControllerFromFlags, like 0x16/0x17 and 0x62/0x63).
                entity.Flags |= EntityFlags.ClassB;
                entity.ResyncControllerFromFlags();
                return 1;

            case 0x29: // Clear class B - Script_41_029 @ 0x8003DC40.
                entity.Flags &= ~EntityFlags.ClassB;
                entity.ResyncControllerFromFlags();
                return 1;

            case 0x2A: // Set class A - Script_42_02A @ 0x8003DC54: ClassA (bit 0).
                entity.Flags |= EntityFlags.ClassA;
                entity.ResyncControllerFromFlags();
                return 1;

            case 0x2B: // Clear class A - Script_43_02B @ 0x8003DC6C.
                entity.Flags &= ~EntityFlags.ClassA;
                entity.ResyncControllerFromFlags();
                return 1;

            case 0x45: // Clear NoObstacleSlide - Script_69_045 @ 0x8003E954 (E19.h4 H4-R1, docs/plan-e19-opcodes.md §1.2n.4): bit 0x2000 of the logic
                       // entity's flags, nothing else (no Result, no resync of the controller: the bit is read by the kinematic tick only). Size 1.
                entity.Flags &= ~EntityFlags.NoObstacleSlide;
                return 1;

            case 0x46: // Set NoObstacleSlide - Script_70_046 @ 0x8003E96C (E19.h4 H4-R1): the slide along walls is forbidden for the entity.
                entity.Flags |= EntityFlags.NoObstacleSlide;
                return 1;

            case 0x19: // Deactivate entity - Script_25_019 (EntityEventHandlers.cs:729-733).
                entity.Status = EntityStatus.Deactivated;
                return 1;

            case 0x1A: // Set anim - Script_26_01A
                entity.TargetAnimationId = (uint)v[1];
                return 2;

            case 0x1C: // Repeat anim - Script_28_01C @ 0x8003D7FC (E19.c1 T4): see RepeatAnimation below. Size 2.
                return RepeatAnimation(entity, v, state);

            case 0x1D: // Repeat anim with collision - Script_29_01D @ 0x8003D890 (E19.c1 T4): 0x1C, which ALSO ends
                       // (returns 2) as soon as ForceAdjusted is nonzero - from its very first call. Size 2.
            {
                var repeated = RepeatAnimation(entity, v, state);
                return repeated == 0 && entity.ForceAdjusted != 0 ? 2 : repeated;
            }

            case 0x1E: // Walk - Script_30_01E (EntityEventHandlers.cs:793-829): see this case's own doc
                       // on Walk below for the full port + E4.d navigation-detour extension (D5). Sets
                       // NEITHER anim NOR direction by itself (0x5A/0x5B do - free walk comes from the
                       // permanent physics tick, ScriptedMotion).
                return Walk(entity, v, state, allowDetour: true);

            case 0x1F: // Walk with collision - Script_31_01F (EntityEventHandlers.cs:832-841): delegates
                       // to the SAME 0x1E core (Walk below, allowDetour: false - D5: no navigation
                       // detour for 0x1F, the original itself just ends on a curtailed movement), but ALSO
                       // ends once ForceAdjusted becomes nonzero this frame - faithful (the original tests
                       // the frame's own ForceAdjusted; this port tests the last completed sub-step's own
                       // curtailment instead, see EntityScriptProxy.ForceAdjusted's own doc -
                       // documented deviation, plan §3 E4.d).
                return Walk(entity, v, state, allowDetour: false) == 0 && entity.ForceAdjusted == 0 ? 0 : 3;

            case 0x24: // Wait force adjusted - Script_36_024 @ 0x8003DB70 (E19.d D4, D-E19-21, docs/plan-e19-opcodes.md §1.2g), PER THE BINARY:
                       // returns 1 when the LOGIC entity's ForceAdjusted (+0x13C) is nonzero, else 0 (the script waits and re-tests at the next tick).
                       // No operand, no memory of its own, no other output: no detour and no timer (D-E19-6), a wait that stays stuck is fixed at
                       // its root, in the collisions or the engine. ForceAdjusted follows the binary since E19.a3 (it is raised at the tick of a
                       // blocked step and cleared at the next one). Size 1.
                return entity.ForceAdjusted != 0 ? 1 : 0;

            case 0x25: // Wait entity collision z or on ground - Script_37_025 @ 0x8003DB7C (E19.d2c1 R4, docs/plan-e19-opcodes.md §1.2h.3.1), PER THE BINARY:
                       // returns 1 when the LOGIC entity's CollidedWithEntityZ (+0x140) or IsOnGround (+0x144) is nonzero, else 0 (the script waits and
                       // re-tests at the next tick). No operand, no side effect, no timer: same shape as 0x24. Size 1. Before E19.d2c1 the opcode was
                       // skipped, so every jump or fall script ran on without waiting for the landing.
                return entity.CollidedWithEntityZ != 0 || entity.IsOnGround != 0 ? 1 : 0;

            case 0x20: // Wait Z distance - Script_32_020 @ 0x8003D9BC (E19.h1b2 H1B2-R1, docs/plan-e19-opcodes.md §1.2n.1c), PER THE BINARY: a pure wait on the
                       // PosZ of the LOGIC entity (WaitZDistance: the first call at a pc memorises the pc and PosZ and returns 0, even with a limit of 0;
                       // then 3 once |memo - PosZ| >> 16 reaches v1 | v2 << 8 pixels). It does not read the contact. Size 3.
                return WaitZDistance(entity, v, state);

            case 0x21: // Wait Z distance or Z contact - Script_33_021 @ 0x8003DA28 (E19.h1 H1-1, docs/plan-e19-opcodes.md §1.2n.1), PER THE BINARY:
                       // calls the 0x20 handler (WaitZDistance, same operands) and returns 3 when it ends, else 3 when the LOGIC entity's
                       // CollidedWithEntityZ (+0x140) is nonzero - from its very first call too - else 0. The 0x20 memo is written in every case.
                       // No other effect. Size 3.
                return WaitZDistance(entity, v, state) != 0 || entity.CollidedWithEntityZ != 0 ? 3 : 0;

            case 0x22: // Wait height target - Script_34_022 @ 0x8003DA70 (E19.h1b2 H1B2-R1, docs/plan-e19-opcodes.md §1.2n.1c), PER THE BINARY: see WaitHeightTarget. Size 1.
                return WaitHeightTarget(entity, state);

            case 0x23: // Wait height target or Z contact - Script_35_023 @ 0x8003DB28 (E19.h1b2 H1B2-R1), PER THE BINARY: the 0x22 handler first (its memo and its
                       // clamp always run, from the first call), then 1 when the LOGIC entity's CollidedWithEntityZ (+0x140) is nonzero. Size 1.
                return WaitHeightTarget(entity, state) != 0 || entity.CollidedWithEntityZ != 0 ? 1 : 0;

            case 0x26: // Wait force adjusted or Z contact - Script_38_026 @ 0x8003DBA8 (E19.h1 H1-1), PER THE BINARY: returns 1 when the LOGIC
                       // entity's ForceAdjusted (+0x13C) or CollidedWithEntityZ (+0x140) is nonzero, else 0. Same shape as 0x24/0x25. Size 1.
                return entity.ForceAdjusted != 0 || entity.CollidedWithEntityZ != 0 ? 1 : 0;

            case 0x47: // Wait hit or force adjusted - Script_71_047 @ 0x8003E984 (E19.h1 H1-1), PER THE BINARY: returns 1 when the LOGIC entity's
                       // HitCounter (+0x220) or ForceAdjusted (+0x13C) is nonzero, else 0; Result untouched. HitCounter is written by the hit pass (E20.c1a: the attacker's
                       // counter grows with each hit it lands) and cleared by the counters pass of the next tick. Size 1.
                return entity.HitCounter != 0 || entity.ForceAdjusted != 0 ? 1 : 0;

            case 0x71: // Get hit counter - Script_113_071 @ 0x8003FA10 (E20.c1b K4), PER THE BINARY: Result = the LOGIC entity's HitCounter (+0x220). Size 1.
                state.Result = entity.HitCounter;
                return 1;

            case 0x72: // Set last target animation and direction - Script_114_072 @ 0x8003FA24 (E20.g5b), PER THE BINARY: on the LOGIC entity, LastTargetAnimationId (+0x26C) =
                       // TargetAnimationId (+0x88) and LastTargetDirection (+0x270) = TargetDirection (+0x8C); Result untouched. Size 1.
                entity.LastTargetAnimationId = entity.TargetAnimationId;
                entity.LastTargetDirection = entity.TargetDirection;
                return 1;

            case 0x86: // Set DamagedTickCounter - Script_134_086 @ 0x8003FFD4 (E20.c1b K4), PER THE BINARY: +0x1CC = v2 | v3 << 8 on every entity the search v1 finds. A SET, not
                       // an add (the size table used to say "Add"); Result untouched. The counters pass decrements it, the hit pass skips a target whose counter is not 0. Size 4.
            {
                var counter = v[2] | (v[3] << 8);
                foreach (var match in EntitySearchService.GetMatchingEntitiesBySearchType(entity, v[1], _worldContext.SpawnedEntities, _worldContext.PlayerEntity))
                {
                    match.DamagedTickCounter = counter;
                }

                return 4;
            }

            case 0x87: // Check touched by attack type - Script_135_087 @ 0x80040048 (E20.c1b K4), PER THE BINARY: Result = 1 when some entity the search v1 finds is touched (+0x224) by an
                       // entity with a frame box and an attack of a non-zero attribute whose nibble is byte[0x80098FA4 + v2] (HitOpcodes.TypeNibbles: sword 0, hammer 1, arrow 2,
                       // bomb 3, ...), else 0. 181 of its 182 sites are in programs D, which share one state with A, E and F (the binary's 0x8013D9E8): skipping it left a stale Result. Size 3.
            {
                var touched = false;
                foreach (var match in EntitySearchService.GetMatchingEntitiesBySearchType(entity, v[1], _worldContext.SpawnedEntities, _worldContext.PlayerEntity))
                {
                    if (HitOpcodes.IsTouchedByAttackType(match, v[2]))
                    {
                        touched = true;
                        break;
                    }
                }

                state.Result = touched ? 1 : 0;
                return 3;
            }

            case 0x95: // Check entities attacking a box - Script_149_095 @ 0x800407C0 (E20.c1b K4), PER THE BINARY: [x, y, z, wx, hy, unused, maskLo, maskHi, typeIdx]; the rectangle is
                       // (24 x, 16 y, 16 z) px with the sizes (24 wx, 16 hy, 24 wx) px (the Z size is the X size); Result = 1 when an attacker (hero first) whose Flags have a bit of
                       // the mask, with a frame box and an attack of the type typeIdx, has its STORED HitBox (EntityScriptProxy.StoreHitBox) in it; a zero mask answers 0. Size 10.
            {
                state.Result = HitOpcodes.AnyAttackerInRectangle(
                    _worldContext.SpawnedEntities, _worldContext.PlayerEntity, v[7] | (v[8] << 8), v[9],
                    (v[1] * 24) << 16, (v[2] * 16) << 16, (v[3] * 16) << 16, (v[4] * 24) << 16, (v[5] * 16) << 16) ? 1 : 0;
                return 10;
            }

            case 0x48: // Wait hit or Z contact - Script_72_048 @ 0x8003E9B0 (E19.h1 H1-1), PER THE BINARY: returns 1 when the LOGIC entity's
                       // HitCounter (+0x220) or CollidedWithEntityZ (+0x140) is nonzero, else 0. Size 1.
                return entity.HitCounter != 0 || entity.CollidedWithEntityZ != 0 ? 1 : 0;

            case 0x6F: // Is collided with entity Z - Script_111_06F @ 0x8003F9E8 (E19.h1 H1-1): Result = the LOGIC entity's CollidedWithEntityZ
                       // (+0x140), copied as is like 0x6E does ForceAdjusted. Size 1.
                state.Result = entity.CollidedWithEntityZ;
                return 1;

            case 0x40: // Set program index - Script_64_040 @ 0x8003E7B8 (E19.d D6, D-E19-22), PER THE BINARY: raises g_clearProgramState,
                       // then ProgramIndexes[v1] = v2 of the LOGIC entity; size 3. The original bounds nothing: v1 >= 6 would write
                       // past the array (no site in the corpus, 426 sites all with v1 from 2 to 5). Documented correction of that defect:
                       // v1 >= 6 does nothing at all (nothing written, no state cleared), warned once, size 3. The flag is consumed by
                       // RunOneScriptCall (the owner's own state at the end of the call, any other entity's state at once).
                if ((uint)v[1] >= (uint)entity.ProgramIndexes.Length)
                {
                    LogProgramIndexOutOfRangeOnce(0x40, v[1], ref _loggedProgramIndexOutOfRange40);
                    return 3;
                }

                ClearProgramStateRequested = true;
                entity.ProgramIndexes[v[1]] = v[2];
                return 3;

            case 0x41: // Set sprite program index - Script_65_041 @ 0x8003E7E4 (E19.d D6, D-E19-22), PER THE BINARY: SpriteProgramIndexes[v1] = v2
                       // of the LOGIC entity, no clearing, size 3. Same out-of-range correction as 0x40.
                if ((uint)v[1] >= (uint)entity.SpriteProgramIndexes.Length)
                {
                    LogProgramIndexOutOfRangeOnce(0x41, v[1], ref _loggedProgramIndexOutOfRange41);
                    return 3;
                }

                entity.SpriteProgramIndexes[v[1]] = v[2];
                return 3;

            case 0x1B: // Fly - Script_27_01B (EntityEventHandlers.cs:743-747): ForceZ = (((v2<<8)|v1) *
                       // 0x10000) >> 8, a signed 16.16 vertical impulse. Only the DLL-side struct field is
                       // set here now (root-cause vertical-fidelity fix, gull entity 6 map 389 - see
                       // EntityScriptProxy.EvaluateEntitySupport's own doc for the full
                       // investigation): a controller-driven NPC's vertical is driven ENTIRELY by that
                       // method's own per-tick decay + Controller.Move() displacement, read from ForceZ at
                       // the head of the very next EvaluateEntitySupport call this same tick (RunPickedEvent
                       // runs before ScriptedMotion.TickScriptedNpc/EvaluateEntitySupport in the
                       // same per-tick loop - see EntityScriptProxy.Update's own doc). This opcode
                       // used to ALSO push the raw (pre-decay) impulse straight onto
                       // CharacterControllerComponent.SetVerticalVelocity, letting CharacterMotionSystem's
                       // own per-RENDER-FRAME integrator move the entity a SECOND, independent time this
                       // same tick before EvaluateEntitySupport's own Move() ran - real-time-integrated,
                       // exactly the render-rate-dependent bug this fix removes (and, once
                       // EvaluateEntitySupport also stopped consuming that pre-set velocity for real motion,
                       // simply a redundant write immediately about to be zeroed the same frame). Without a
                       // controller (bare-fallback spawn, or the intro trace harness - E4.e still owns that
                       // simulated kinematics), ForceZ alone is what ever mattered anyway.
                // E19.d2c1 R6: on the hero (the logic entity) the written force is the entry of the air state its logic tick holds, decaying from that tick.
                SetScriptedVerticalSpeed(entity, SignExtend16((v[2] << 8) | v[1]));
                return 3;

            case 0x27: // Face player - Script_39_027 (EntityEventHandlers.cs:973-978): TargetDirection =
                       // GetDirectionToTarget(player.Pos - entity.Pos). No player spawned this session
                       // (degraded mode) -> TargetDirection left unchanged, same "nothing to search"
                       // shape every other player-dependent path in this runner already falls back to.
                FacePlayer(entity);
                return 1;

            case 0x30: // If flag on - Script_48_030
                return FlagBranch(v, wantSet: true);

            case 0x31: // If flag off - Script_49_031
                return FlagBranch(v, wantSet: false);

            case 0x32: // Toggle flag - Script_50_032 @ 0x8003DEFC (EntityEventHandlers.cs:1102-1109):
                       // XorFlag(flag, 1 << (v1 & 0x1f)) - the FIRST caller of
                       // GameState.XorFlag (bank chosen by bit 0x8000 of the flag id, as its own
                       // BankFor already does). Always returns 3 (instruction size).
            {
                var flag = (uint)((v[2] << 8) | v[1]);
                var mask = (uint)(1 << (v[1] & 0x1f));
                _gameState.XorFlag(flag, mask);
                return 3;
            }

            case 0x37: // Wait - Script_55_037
                return Wait(v, state);

            case 0x36: // Wait until flag on - Script_54_036 @ 0x8003E35C (EntityEventHandlers.cs:1166-1176);
                       // EventCodeDebugger names this "Wait flag off", which is misleading (EventOpcodeSizeTable
                       // swaps it back since E19.m8 M-02) - it returns 3 (advance) when the flag bit IS SET, and
                       // 0 (suspend) when it is clear.
                return WaitUntilFlagOn(v);

            case 0x35: // Wait until flag off - Script_53_035 @ 0x8003E2DC (EntityEventHandlers.cs:1152-1163): the
                       // mirror image of 0x36 above, and EventCodeDebugger's name for THIS one ("Wait flag on")
                       // reads backwards for exactly the same reason - it returns 3 (advance) once the flag bit
                       // IS CLEAR, and 0 (suspend, re-tested next call) while it is SET.
                return WaitUntilFlagOff(v);

            case 0x2D: // Activate entity - Script_45_02D
                ActivateEntity(entity, v[1]);
                return 2;

            case 0x2E: // Destroy entity - Script_46_02E
                DestroyMatchingEntities(entity, v, state);
                return 2;

            case 0x33: // Check flags on - Script_51_033
                return CheckFlagsOn(v, state);

            case 0x34: // Check flags off - Script_52_034 @ 0x8003E128 (EntityEventHandlers.cs:1132-1149):
                       // tests the SAME four (flag,bit) pairs from v[1..8] as CheckFlagsOn (0x33), but
                       // the OPPOSITE polarity: Result=0 as soon as ANY tested bit is SET (short-circuit,
                       // in order), Result=1 only if every bit is clear. Always returns 9 regardless of
                       // Result.
                return CheckFlagsOff(v, state);

            case 0x78: // Store choice param and jump - Script_120_078 @ 0x8003FB10 (D-E16-21, E16.a T4):
                       // ALWAYS jumps. Per the binary, reads only v[1]/v[2] and writes
                       // state._34 = CodeIndex + 3 (its OWN size, 3 bytes - NOT the 4 the decompilation's
                       // own dead v[3] read would suggest, see EventOpcodeSizeTable's own note) before
                       // returning the signed 16-bit jump delta.
                state._34 = state.CodeIndex + 3;
                return SignExtend16((v[2] << 8) | v[1]);

            case 0x79: // Store choice param and jump if true - Script_121_079 @ 0x8003FB44
                       // (EntityEventHandlers.cs:2242-2256, agrees with the binary): only jumps (and
                       // remembers the return point, _34 = CodeIndex + 3) when Result != 0; otherwise
                       // just advances by its own size (3).
                if (state.Result != 0)
                {
                    state._34 = state.CodeIndex + 3;
                    return SignExtend16((v[2] << 8) | v[1]);
                }

                return 3;

            case 0x7B: // Jump if flag set, store param - Script_123_07B @ 0x8003FBD4
                       // (EntityEventHandlers.cs:2286-... , agrees with the binary): flag id/bit from
                       // v[1]/v[2] (same (word&lt;&lt;5)+bit/bank-by-0x8000 shape as 0x05/0x30/etc.); when
                       // the bit is SET, remembers the return point (_34 = CodeIndex + 5, its own size)
                       // and jumps by the signed 16-bit delta in v[3]/v[4]; otherwise just advances (5).
                return FlagBranchAndRemember(v, state, wantSet: true);

            case 0x7C: // Jump if flag clear, store param - Script_124_07C @ 0x8003FC74
                       // (EntityEventHandlers.cs:2316-...): mirror of 0x7B above - jumps (and remembers
                       // _34 = CodeIndex + 5) when the bit is CLEAR, else advances (5).
                return FlagBranchAndRemember(v, state, wantSet: false);

            case 0x7D: // Jump relative from stored param - Script_125_07D @ 0x8003FD14
                       // (EntityEventHandlers.cs:2326): ALWAYS returns to the point 0x78/0x79/0x7B/0x7C
                       // last remembered (state._34 - CodeIndex). Per the binary this reads NO operand -
                       // the decompilation's own v[0]/v[1]-derived local here is dead code (never used),
                       // so it is not ported.
                return state._34 - state.CodeIndex;

            case 0x7E: // Conditional jump if true - Script_126_07E @ 0x8003FD24: returns to the
                       // remembered point (state._34 - CodeIndex) when Result != 0, else just advances
                       // (1, its own size).
                return state.Result != 0 ? state._34 - state.CodeIndex : 1;

            case 0x7F: // Conditional jump if false - Script_127_07F @ 0x8003FD4C: mirror of 0x7E above -
                       // returns to the remembered point when Result == 0, else advances (1).
                return state.Result == 0 ? state._34 - state.CodeIndex : 1;

            case 0x80: // Jump from param if flag set - Script_128_080 @ 0x8003FD74: flag id/bit from
                       // v[1]/v[2], same shape as 0x7B/0x7C. Returns to the remembered point
                       // (state._34 - CodeIndex) when the bit is SET, else advances (3, its own size).
                return FlagReturnToMark(v, state, wantSet: true);

            case 0x81: // Jump from param if flag clear - Script_129_081 @ 0x8003FDF8: mirror of 0x80
                       // above - returns to the remembered point when the bit is CLEAR, else advances (3).
                return FlagReturnToMark(v, state, wantSet: false);

            case 0x38: // Set save map-id -> internal map index - Script_SetSaveMapIdToInternalMapIndex_038
                       // (EntityEventHandlers.cs:1202-1207): MapIdToInternalMapIndexTable[v2<<8|v1] =
                       // v4<<8|v3. Real map-389 operand (docs/intro-programs-389.txt offset 305):
                       // params=[17,0,183,1] -> table[17] = 439.
                SetSaveMapIdToInternalMapIndex((v[2] << 8) | v[1], (v[4] << 8) | v[3]);
                return 5;

            case 0x0D: // Dialog - Script_OpenDialog_13_00D (E12.a, docs/plan-e12-dialogues.md): opens a
                       // dialogue box. v[1]=textId (bit 0x80 -> LOCAL Strings[textId&0x7F], clear -> the
                       // SHARED dialogue_shared Yarn asset, E15.c T5 - degrades, once warned, when it is
                       // not loaded); v[2]=controlMode (1 -> MessageBox, 0 -> MenuOpen, see
                       // DialogueDirector.Open's own doc). Dispatch itself owns the reentrancy
                       // guard (T2): a dialogue already open makes this retry (return 0) rather than
                       // stomping a second one open.
                       // E19.f4b: the speaker (name box and portrait) is the LOGIC entity of the program, the one this handler receives.
                return OpenDialog(v[1], v[2], instructionSize: 3, opcode: 0x0D, opcodeName: "Dialog", entity);

            case 0x39: // Wait for dialog - Script_59_039 (E12.a): blocking gate, NOT a predicate - writes
                       // no Result either way. Returns 0 while a dialogue is open, advances (1) once
                       // CLOSED.
                return IsDialogueClosed() ? 1 : 0;

            case 0x44: // Wait dialog choice - Script_WaitDialogChoice_44 (E12.a): the CHOICE, WITH STATE.
                       // First entry (not yet awaiting a choice) opens OUI/NON (labels = GLOBAL strings
                       // via the ETC index table, D-E12-6 - never local/map strings) and blocks; once the
                       // player selects, Result = 1 iff the FIRST option, else 0, and this instruction
                       // finally advances (1). Degraded (no presenter, or no dialogue_etc data): Result
                       // = 1 unconditionally and advances immediately - the old
                       // optimistic-forcing behaviour the harness used to apply by hand (§1.6/item ⑦),
                       // now a real, documented degraded mode so this predicate can never deadlock a
                       // script with no dialogue system installed.
            {
                if (PollDialogueChoice() is not { } choiceResult)
                {
                    return 0;
                }

                state.Result = choiceResult;
                return 1;
            }

            case 0x4C: // Set text flags - Script @ 0x800450B0 (E19.f2a F2-R4, docs/plan-e19-opcodes.md section 1.2j.3): textFlags = v1 (1 the held
                       // button gates a step, 2 the delay does, 4 a 0x4D does, 8 waits for the cursor's press) and a 0x4D in waiting is
                       // cleared (D-E19-62). Size 2, never gives the hand back.
                _worldContext.DialogueDirector?.SetTextFlags(v[1]);
                return 2;

            case 0x4D: // Try to activate textAutoAdvanceFlag - @ 0x80045088 (F2-R4): latches one step of the typing when textFlags & 4. Size 1.
                _worldContext.DialogueDirector?.LatchTextStep();
                return 1;

            case 0x4E: // Set scroll mode - @ 0x800450E4 (F2-R4): scrollMode = v1 (1 waits ten passes, 2 a press, 4 a 0x4F, 8 starts at once). Size 2.
                _worldContext.DialogueDirector?.SetScrollMode(v[1]);
                return 2;

            case 0x4F: // Activate scroll auto advance - @ 0x800450BC (F2-R4): latches the start of a scroll when scrollMode & 4. Size 1.
                _worldContext.DialogueDirector?.LatchScrollStart();
                return 1;

            case 0x50: // Set dialog choice (misnomer, §1.3 - really sets the CLOSE-MODE mask) -
                       // Script_SetDialogChoice_50 (E12.a): bit0 auto-timer (360 ticks), bit1 button,
                       // bit2 script (0x51). No presenter needed to just remember the mask value.
                _worldContext.DialogueDirector?.SetCloseMask(v[1]);
                return 2;

            case 0x51: // Get dialog choice (misnomer, §1.3 - really a script-close LATCH) -
                       // Script_GetDialogChoice_51 (E12.a, E19.f2a F2-R4): latched only while the mask's bit2 is set
                       // (DialogueDirector.RequestScriptClose's own doc); the box takes the latch once its typing is done.
                       // No Result either way.
                _worldContext.DialogueDirector?.RequestScriptClose();
                return 1;

            case 0x5C: // Dialog with entity - Script_DialogWithEntity_5C (E12.a): same open semantics as
                       // 0x0D (textId is v[2] here, ctrl is v[3]); v[1] is the search of the SPEAKER (E19.f4b, @0x8003F01C): the
                       // first entity found takes the portrait (if it has the flag) and the name (its sprite type); nobody found
                       // opens the box with neither.
                return OpenDialog(v[2], v[3], instructionSize: 4, opcode: 0x5C, opcodeName: "DialogWithEntity", entity, speakerSearch: v[1]);

            case 0xC4: // Dialog with speaker search - Script_196_0C4 @ 0x80041DA8 (E19.b, docs/plan-e19-opcodes.md
                       // §1.2d, D-E19-5): v1 = speaker search, v2 | v3 << 8 = name index, v4 = textId, v5 =
                       // controlMode. Same open semantics as 0x0D/0x5C (retry, return 0, while a box is open;
                       // otherwise opens and returns the size 6 at the same tick; never waits for the close,
                       // never writes Result). E19.f4b: v1 searches the speaker (the first entity found takes the portrait, if it
                       // has the flag); the name is v2 | v3 << 8, only when an entity is found.
                return OpenDialog(
                    v[4], v[5], instructionSize: 6, opcode: 0xC4, opcodeName: "DialogWithSpeaker", entity, speakerSearch: v[1], nameOperand: v[2] | (v[3] << 8));

            case 0x49: // Restart - Script_73_049 (EntityEventHandlers.cs:1454-1459): unconditional jump
                       // back to Parameters[0] (this program's own start CodeIndex, set once by
                       // InitializeEventData - see that method's own doc). Same
                       // "target - CodeIndexAtFetch" shape as the 0x02/0x03/0x04 Goto family above;
                       // state.CodeIndex still equals codeIndexAtFetch here (Dispatch runs before
                       // RunOneScriptCall applies the returned delta).
                return state.Parameters[0] - state.CodeIndex;

            case 0x4B: // If false restart - Script_75_04B (EntityEventHandlers.cs:1476-1487): same jump
                       // as 0x49, but only when Result == 0; otherwise just advances past the 1-byte
                       // instruction (size 1, see EventOpcodeSizeTable).
                return state.Result == 0 ? state.Parameters[0] - state.CodeIndex : 1;

            case 0x4A: // If true restart - Script_74_04A @ 0x8003E9EC (E19.l1): the same jump as 0x49, but only when
                       // Result != 0; otherwise advances past the 1-byte instruction.
                return state.Result != 0 ? state.Parameters[0] - state.CodeIndex : 1;

            case 0x57: // Goto by hero animation direction - Script_87_057 @ 0x8003EE28 (E19.l1): relative signed jump read at
                       // v[1 + 2d], d = the HERO's AnimationDirection; never falls through to pc + 9. No hero spawned:
                       // degraded, d = 0 (the hero's resting direction), same once-logged warning as 0x3E.
                if (_worldContext.PlayerEntity is { } branchHero)
                {
                    return DirectionalJump(v, branchHero.AnimationDirection);
                }

                LogDegradedNoPlayerOpcodeOnce(0x57, "GotoByHeroAnimationDirection");
                return DirectionalJump(v, 0);

            case 0x58: // Goto by animation direction - Script_88_058 @ 0x8003EE5C (E19.l1): the same jump, d = the LOGIC
                       // entity's AnimationDirection (164 C[4]/C[5] @110: Beaumont and Thyea appear facing down, d = 0,
                       // and the binary takes @124 - the old skip fell through to @119 and turned them left).
                return DirectionalJump(v, entity.AnimationDirection);

            case 0x5D: // Deactivate matching entities - Script_93_05D @ 0x8003F144 (E19.l1): every match of v1's search goes
                       // to state 3 (Deactivated). Size 2. No Result.
            {
                var deactivated = EntitySearchService.GetMatchingEntitiesBySearchType(entity, v[1], _worldContext.SpawnedEntities, _worldContext.PlayerEntity);
                foreach (var match in deactivated)
                {
                    match.Status = EntityStatus.Deactivated;
                }

                return 2;
            }

            case 0x59: // Set entity anim - Script_89_059 @ 0x8003EE8C (E19.a T3, docs/plan-e19-opcodes.md):
                       // for every entity matched by v1's search type (reference: the logic entity),
                       // TargetAnimationId = v2. Size 3. Covers the 669 "hero at rest" sites [0x81, 0]
                       // (390 @515, 389 @1369, ...).
                AnimateMatchingEntities(entity, v[1], (uint)v[2]);
                return 3;

            case 0x3A: // Set cardinal direction - Script_58_03A (E19.c1 T3): TargetDirection = cardinal table[v1 & 3]
                       // ({0, 0x10, 8, 0x18}). Size 2.
                entity.TargetDirection = AnimationTables.CardinalDirectionTable[v[1] & 3];
                return 2;

            case 0x5E: // Set forceZ for entities - Script_94_05E @ 0x8003F1A0 (E19.c1 T3): for every entity matched
                       // by v1's search, ForceZ = int16(v2 | v3 << 8) << 8. Size 4.
                SetEntitiesForceZ(entity, v);
                return 4;

            case 0x73: // Initialize timer _30 - Script_115_073 @ 0x8003FA3C (E19.c1 T3): the program state's own
                       // counter (state + 0x30) = v1. Size 2.
                state._30 = v[1];
                return 2;

            case 0x74: // Update timer _30 - Script_116_074 @ 0x8003FA58 (E19.c1 T3): decrements the counter; at 0 or
                       // below the instruction ends (size 3), else it jumps by int16(v1 | v2 << 8). The counter is
                       // never reset by the interpreter: only a following 0x73 sets it.
                state._30--;
                return state._30 <= 0 ? 3 : SignExtend16((v[2] << 8) | v[1]);

            case 0x89: // Set entities position relative to a reference - Script_137_089 @ 0x80040194 (E19.c1 T3):
                       // see SetEntitiesPositionFromReference. Size 9, also when nothing is found.
                SetEntitiesPositionFromReference(entity, v);
                return 9;

            case 0x5A: // Turn entity - Script_90_05A (EntityEventHandlers.cs:1694-1710): for every entity
                       // matched by v1's search type, TargetDirection = ResolveDirectionFromParam(v2).
                TurnMatchingEntities(entity, v[1], (uint)v[2], animationId: null);
                return 3;

            case 0x5B: // Turn entity with anim - Script_91_05B (EntityEventHandlers.cs:1713-1733): same
                       // as 0x5A, plus TargetAnimationId = v2 (v3 is the direction param here). Real
                       // map-389 operands (docs/intro-programs-389.txt, e.g. offset 1126): every
                       // occurrence's direction byte decodes to mode 2 (cardinal) - see pre-read census
                       // on ResolveDirectionFromParam's own doc.
                TurnMatchingEntities(entity, v[1], (uint)v[3], animationId: (uint)v[2]);
                return 4;

            case 0x8A: // Spawn entity at a position - Script_138_08A @ 0x80040284 (E19.b, docs/plan-e19-opcodes.md
                       // §1.2d): spawns record v1 with the logic entity as parent, then writes X = v2|v3<<8,
                       // Y = v4|v5<<8 and Z = v6|v7<<8 (absolute 16-bit values, shifted by 16) and +1 on Z.
                       // No Result. Size 8.
                SpawnEntityAtPosition(entity, v);
                return 8;

            case 0x8B: // Spawn entity next to entity - Script_139_08B @ 0x8004033C
                SpawnEntityNextToEntity(entity, v[1], v[2],
                    (v[4] << 8) | v[3], (v[6] << 8) | v[5], (v[8] << 8) | v[7]);
                return 9;

            case 0x62: // Set entities flags (low 16 bits) - Script_98_062
                SetEntitiesFlagsLow16(entity, v);
                return 4;

            case 0x63: // Clear entities flags (low 16 bits) - Script_99_063
                ClearEntitiesFlagsLow16(entity, v);
                return 4;

            case 0x64: // Set entities position - Script_100_064
                SetEntitiesPosition(entity, v[1],
                    (v[3] << 8) | v[2], (v[5] << 8) | v[4], (v[7] << 8) | v[6]);
                return 8;

            case 0x65: // Add entities position offset - Script_101_065
                AddEntitiesPositionOffset(entity, v);
                return 8;

            case 0xAC: // Set entity shadow size - Script_172_0AC
                SetEntityShadowSize(entity, v[1], (uint)v[2]);
                return 4;

            case 0x67: // Camera follow entity - Script_103_067 (E5.a, EntityEventHandlers.cs:2068-2074)
                CameraFollowEntity(entity, v[1]);
                return 2;

            case 0x68: // Camera stop follow entity - Script_104_068 (E5.a, EntityEventHandlers.cs:2077-2081)
                _worldContext.EntityFollowedByCamera = null;
                return 1;

            case 0x69: // Camera look at (forced) - Script_105_069 (E5.a, EntityEventHandlers.cs:2084-2091)
                CameraForceLookAt(v);
                return 7;

            case 0xBD: // Play sound 2 - Script_189_0BD (EntityEventHandlers.cs:3597-3610, E11.a,
                       // docs/plan-e11-audio.md): sfxId = (v[2] << 8) | v[1] - see SoundPlayer's
                       // own doc for the resolution/playback mechanics. SoundPlayer null (no
                       // AudioSystemComponent for this world, or the intro trace harness's own
                       // neutralization twin) -> degraded no-op, same shape as 0x54 below.
                PlayScriptSound2((v[2] << 8) | v[1]);
                return 3;

            case 0xBE: // Stop sound 2 - Script_190_0BE (E20.g5c, D-G5C-1): the handler 0x80041C6C calls StopSoundEffect (0x80049634) with the same two-byte id as 0xBD's
                       // (v[2] << 8) | v[1]; the decompilation renders it as a second PlaySoundEffect, an error not ported (the label of the size table stays, D-G5C-7).
                if (_worldContext.SoundPlayer is { } playSound2BisPlayer)
                {
                    playSound2BisPlayer.StopSfx((v[2] << 8) | v[1]);
                }
                else
                {
                    LogDegradedOpcodeOnce(0xBE, "PlaySound2Bis", "sound system");
                }

                return 3;

            case 0x12: // Play sound 1 - Script_18_012 (EntityEventHandlers.cs:694-698, E11.a,
                       // docs/plan-e11-audio.md): sfxId = v[1] ALONE - a single-byte operand on a 2-byte
                       // instruction, NOT 0xBD's two-byte (v[2] << 8) | v[1] derivation (copying that
                       // would read one byte past this instruction, see T6's own doc).
                if (_worldContext.SoundPlayer is { } playSound1Player)
                {
                    playSound1Player.PlaySfx(v[1]);
                }
                else
                {
                    LogDegradedOpcodeOnce(0x12, "PlaySound1", "sound system");
                }

                return 2;

            case 0x75: // Stop sound effect - Script_117_075 (E20.g5c, D-G5C-3): the handler 0x8003FA9C calls StopSoundEffect (0x80049634) with the same single-byte v[1] id as 0x12 above,
                       // on its own 2-byte instruction; the decompilation renders it as a play, an error not ported.
                if (_worldContext.SoundPlayer is { } playSoundEffectPlayer)
                {
                    playSoundEffectPlayer.StopSfx(v[1]);
                }
                else
                {
                    LogDegradedOpcodeOnce(0x75, "PlaySoundEffect", "sound system");
                }

                return 2;

            case 0xAB: // Play sound effect with tone/volume mix - Script_171_0AB
                       // (EntityEventHandlers.cs:3201-3205, B1, docs/plan-e11b-opcodes-audio.md, fact 4):
                       // sfxId=v[1], mix left=v[2], mix right=v[3]. The original NEVER starts new
                       // playback here - it only remixes (recomputed stereo volume, applied to)
                       // tone-voices ALREADY playing for this id; a non-audible/silent id is a total
                       // no-op (see SoundPlayer.RemixVoice's own doc).
                if (_worldContext.SoundPlayer is { } remixVoicePlayer)
                {
                    remixVoicePlayer.RemixVoice(v[1], v[2], v[3]);
                }
                else
                {
                    LogDegradedOpcodeOnce(0xAB, "RemixVoice", "sound system");
                }

                return 4;

            case 0xA5: // Stop all sound - Script_165_0A5 (EntityEventHandlers.cs:3127-3131, B2,
                       // docs/plan-bgm-demarrage-binaire.md, D8): does nothing at all on a negative
                       // CurrentMapSoundIndex (B2's own immediate-return guard); otherwise conditionally
                       // stops every live SFX voice and disarms the master fade machine, unconditionally
                       // restores the master volume, then plays the loaded sequence - but ONLY IF it was
                       // silent (B4's own "a live voice is left alone") - see
                       // BgmFadeDirector.StopAllSound's own doc for the exact ordering.
                if (_worldContext.BgmFadeDirector is { } stopAllSoundDirector)
                {
                    stopAllSoundDirector.StopAllSound();
                }
                else
                {
                    LogDegradedOpcodeOnce(0xA5, "StopAllSound", "bgm fade director");
                }

                return 1;

            case 0xA6: // Load bgm - Script_166_0A6 (EntityEventHandlers.cs:3134-3138, B14,
                       // docs/plan-bgm-demarrage-binaire.md, D8): v[1] == 0 STOPS the current BGM outright
                       // (InitializeBgm, B14/B5 - not a restart); any non-zero value arms the 120-tick
                       // master fade machine instead (the operand's value beyond zero/non-zero is unused,
                       // per the original). Either branch clears the pending reset flag (B14).
                if (_worldContext.BgmFadeDirector is { } loadBgmDirector)
                {
                    loadBgmDirector.LoadBgm(v[1]);
                }
                else
                {
                    LogDegradedOpcodeOnce(0xA6, "LoadBgm", "bgm fade director");
                }

                return 2;

            case 0xA7: // Play music - Script_167_0A7 (EntityEventHandlers.cs:3141-3145, B12/B13, D8):
                       // v[1] = raw music index, unsigned byte (B12: the "< 0 ignored" branch of B13 is
                       // unreachable from this opcode) - 0 stops and closes, loads and closes otherwise
                       // (BgmPlayer.PlayFromRawIndex's own doc; deliberately NOT PlayMapMusic's
                       // per-map guard/remap; NEVER starts a voice either way, B13's own "chargée sans
                       // être jouée"). v[2] = the streaming path's own g_forceStopAllSound (B13's active,
                       // > 0 branch): StopAllSound only runs when v[1] > 0 AND v[2] != 0 - B13's zero
                       // branch (FUN_8004b114 with index 0) never reads it at all
                       // (0x8004b130-0x8004b168), so a zero index leaves any pending BGM alone regardless
                       // of v[2] - orchestrated here, at the dispatch site, not inside either seam (D-B-5's
                       // own remarks).
                if (_worldContext.MusicPlayer is { } playMusicPlayer)
                {
                    playMusicPlayer.PlayFromRawIndex(v[1]);

                    if (v[1] > 0 && v[2] != 0 && _worldContext.BgmFadeDirector is { } stopAllAfterLoadDirector)
                    {
                        stopAllAfterLoadDirector.StopAllSound();
                    }
                }
                else
                {
                    LogDegradedOpcodeOnce(0xA7, "PlayMusic", "music player");
                }

                return 3;

            case 0xBF: // Play sound effect with tone/volume mix (bis) - EntityEventHandlers.cs:3613-3617
                       // (B1, docs/plan-e11b-opcodes-audio.md, D-B-8; T4.3, docs/plan-audio-mix-exact-muet.md):
                       // SAME handler as 0xAB above, but on its own 5-byte instruction whose opcode 0xBF
                       // reads its operands as (v1, v2, v3, v4) - the binary check of 2026-09-25
                       // (0x80041CA0) confirmed v[2] is the id's own high byte, NOT ignored: sfxId =
                       // v[1] | (v[2] << 8), mix left=v[3], mix right=v[4].
                if (_worldContext.SoundPlayer is { } remixVoiceBisPlayer)
                {
                    remixVoiceBisPlayer.RemixVoice(v[1] | (v[2] << 8), v[3], v[4]);
                }
                else
                {
                    LogDegradedOpcodeOnce(0xBF, "RemixVoiceBis", "sound system");
                }

                return 5;

            case 0xA8: // Is sound loading - Script_168_0A8 (D-E11-5, docs/plan-e11-audio.md): this DLL
                       // never streams sound effects from a CD, so this predicate is always false. Writes
                       // Result explicitly (unlike the old UnknownOpcode fallback, which does NOT clear
                       // Result - the script would otherwise branch on whatever the PREVIOUS predicate
                       // left there).
                state.Result = 0;
                return 1;

            case 0xBA: // Check if loading from CD - Script_186_0BA (D-E11-5, docs/plan-e11-audio.md):
                       // same rationale as 0xA8 above - never streaming from a CD, always false.
                state.Result = 0;
                return 1;

            case 0x54: // Set walkable - Script_84_054 (EntityEventHandlers.cs:1589-1620): OR's
                       // v[3]/v[4] into (Walkability, GroundProperty) of the tile at (v[1],v[2]), clamped
                       // to the original's own hardcoded [0,0x33]x[0,0x3b] - see
                       // CellStore.SetCellBits's own doc for the exact clamp/index derivation.
                       // CellMutator null (no CellStore installed for this world) -> degraded
                       // no-op, same shape as 0xBD above.
                SetScriptCellBits(v[1], v[2], v[3], v[4], set: true);
                return 5;

            case 0x55: // Set unwalkable - Script_85_055 (EntityEventHandlers.cs:1623-1654): same clamp as
                       // 0x54 above, AND's the COMPLEMENT of v[3]/v[4] into (Walkability, GroundProperty)
                       // instead (bit clear).
                SetScriptCellBits(v[1], v[2], v[3], v[4], set: false);
                return 5;

            case 0x85: // Set map tiles - Script_133_085 (EntityEventHandlers.cs:2440-2444): port of
                       // GameEngine.ChangeAreaTileProperties(srcX, srcY, width, height, dstX, dstY) - see
                       // CellStore.CopyCellRectangle's own doc for the exact field list and the
                       // documented no-clamp deviation (the original's own bounds check is a debug-only
                       // trap, not a guard).
                CopyScriptTiles(v[1], v[2], v[3], v[4], v[5], v[6]);
                return 7;

            case 0xAF: // Begin fade transition with color - Script_175_0AF (E10.b, docs/plan-e10-fondu.md):
                       // machine B (the drawn fade rectangle). v[1]/v[2]/v[3] are (R,G,B) already in
                       // DISPLAY order (§1.2 - see ScreenFadeDirector's own class doc on the
                       // channel swap, which this port never re-applies). v[4] = tpage (blend selector),
                       // v[5] = duration (ticks), v[6] = persist (the persistence latch, §1.1 - never
                       // decremented anywhere in this DLL). ScreenFadeDirector null (no world context
                       // wired to exercise this opcode, e.g. most synthetic interpreter tests) ->
                       // degraded no-op, same shape as 0xBD/0x54 above.
                if (_worldContext.ScreenFadeDirector is { } beginFadeDirector)
                {
                    beginFadeDirector.BeginFadeEffect(v[1], v[2], v[3], v[4], v[5], v[6]);
                }
                else
                {
                    LogDegradedOpcodeOnce(0xAF, "BeginFadeTransition", "screen fade director");
                }

                return 7;

            case 0x8C: // If random >= value - Script_140_08C @ 0x80040438 (E19.l1): one draw of the shared generator
                       // (GameRandom, the same constants and initial seed as the binary's 0x80098708);
                       // Result = 1 when (seed >> 24) >= v1, else 0 (the old label said "<", inverted). Size 2.
                state.Result = (uint)GameRandom.Next() >> 24 >= (uint)v[1] ? 1 : 0;
                return 2;

            case 0x82: // Give item or pickup by id - Script_130_082 @ 0x8003FE7C (E19.l2, docs/plan-e19-opcodes.md section 1.2m.2):
                       // Result = HandleMapTriggerCommand(v1) != 0 (0x80034108). Size 2.
                state.Result = HandleMapTriggerCommand(v[1]) ? 1 : 0;
                return 2;

            case 0x83: // If number of item >= value - Script_131_083 @ 0x8003FEC8 (E19.l2): Result = GetNumberOfItem(v1) >= v2.
                       // Size 3.
                state.Result = PlayerManager.GetNumberOfItem(_gameState, v[1]) >= v[2] ? 1 : 0;
                return 3;

            case 0x84: // Use item - Script_132_084 @ 0x8003FF34 (E19.l2): UseItem(v1); Result = 0 when the count was already 0
                       // (-1), else 1 - an invalid id answers 1 too, as the binary does. Size 2.
                state.Result = PlayerManager.UseItem(_gameState, v[1]) == -1 ? 0 : 1;
                return 2;

            case 0x98: // Add money - Script_152_098 @ 0x80040A58 (E19.l2): AddMoney(v1 | v2 << 8), Result untouched. Size 3.
                PlayerManager.AddMoney(_gameState, v[1] | v[2] << 8);
                return 3;

            case 0x99: // Try spend money - Script_153_099 @ 0x80040A8C (E19.l2): price = v1 | v2 << 8 (unsigned 16 bits);
                       // money < price -> Result 0; else money - price and Result 1. Size 3.
            {
                var price = v[1] | v[2] << 8;
                if (_gameState.PlayerStats.Money < price)
                {
                    state.Result = 0;
                }
                else
                {
                    PlayerManager.AddMoney(_gameState, -price);
                    state.Result = 1;
                }

                return 3;
            }

            case 0x9A: // Enough money - Script_154_09A @ 0x80040B00 (E19.l2): Result = money >= (v1 | v2 << 8), nothing written.
                       // Size 3.
                state.Result = _gameState.PlayerStats.Money >= (v[1] | v[2] << 8) ? 1 : 0;
                return 3;

            case 0x9F: // If chest opened - Script_159_09F @ 0x80040C80 (E19.l2): Result = 1 when the FIRST match of v1's search has
                       // a non-zero ContentsGameFlag and that flag is set (banks G and T), else 0. It returns its size (2) in
                       // every case and never suspends: the wait is the script's own shape (00; 9F; 04).
            {
                var chests = EntitySearchService.GetMatchingEntitiesBySearchType(entity, v[1], _worldContext.SpawnedEntities, _worldContext.PlayerEntity);
                var chestFlag = chests.Count != 0 ? (uint)chests[0].ContentsGameFlag & 0xFFFF : 0u;
                state.Result = chestFlag != 0 && (_gameState.GetFlag(chestFlag) & (1u << (int)(chestFlag & 31))) != 0 ? 1 : 0;
                return 2;
            }

            case 0xA4: // Background layer mask - Script_164_0A4 (E19.k2, docs/plan-e19-opcodes.md section 1.2k.2):
                       // calls 0x8005D668(v1, v2): the mode of the backgrounds = v1 (only bits 0 and 1 are read by the
                       // drawing routine, one per layer identifier), the palette bank = v2, and when v2 > 0 a palette
                       // cycle program starts (NOT ported, O-E19-43: traced Degraded, logged once). Size 3.
                if (!_worldContext.SetBackgroundLayerMask(v[1] & 3))
                {
                    LogDegradedOpcodeOnce(0xA4, "BackgroundLayerMask", "background layers");
                }
                else if (v[2] > 0)
                {
                    LogDegradedPaletteCycleOnce();
                }

                return 3;

            case 0x8E: // Camera sway start - Script_142_08E @ 0x80040534 (E19.k1, docs/plan-e19-opcodes.md
                       // section 1.2k): Flag = 1, SpeedX = v[1], SpeedY = v[2], LimitX = v[3], LimitY = v[4]
                       // (unsigned bytes); offsets and reach flags untouched. No sway state wired -> degraded
                       // skip by size, same shape as 0xAF below.
                if (_worldContext.CameraSway is { } swayStart)
                {
                    swayStart.Start(v[1], v[2], v[3], v[4]);
                }
                else
                {
                    LogDegradedOpcodeOnce(0x8E, "CameraSwayStart", "camera sway");
                }

                return 5;

            case 0x8F: // Camera sway stop - Script_143_08F @ 0x80040598: Flag = 0, nothing else.
                if (_worldContext.CameraSway is { } swayStop)
                {
                    swayStop.Stop();
                }
                else
                {
                    LogDegradedOpcodeOnce(0x8F, "CameraSwayStop", "camera sway");
                }

                return 1;

            case 0x90: // Spawn map effect - Script_144_090 (E19.g G3b, docs/plan-e19-opcodes.md section 1.2o.6, ADR-0046): SpawnMapEffect(v1, force = 1),
                       // no zone test and no 0x40 test; a record outside the table creates nothing. Queued on the effect stage (the reservoir is applied at the tick
                       // that emitted the operation, G3B-R3); no stage -> degraded skip by size. Size 2.
                if (_worldContext.EffectStage is { } spawnStage)
                {
                    var spawnRecord = v[1];
                    spawnStage.Emit(reservoir => reservoir.Spawn(spawnRecord));
                }
                else
                {
                    LogDegradedOpcodeOnce(0x90, "EffectSpawn", "effects");
                }

                return 2;

            case 0x91: // Free effect - Script_145_091: every slot of the record is freed at once (not drawn), the one in its destruction tick too. Size 2.
                if (_worldContext.EffectStage is { } freeStage)
                {
                    var freeRecord = v[1];
                    freeStage.Emit(reservoir => reservoir.FreeRecord(freeRecord));
                }
                else
                {
                    LogDegradedOpcodeOnce(0x91, "EffectFree", "effects");
                }

                return 2;

            case 0x92: // Set effect animation - Script_146_092: the target animation v2 of every slot of the record v1; the switch happens at the next update. Size 3.
                if (_worldContext.EffectStage is { } animationStage)
                {
                    var animationRecord = v[1];
                    var animation = v[2];
                    animationStage.Emit(reservoir => reservoir.SetAnimation(animationRecord, animation));
                }
                else
                {
                    LogDegradedOpcodeOnce(0x92, "EffectAnimation", "effects");
                }

                return 3;

            case 0x93: // Set effect position - Script_147_093: x = u16 << 16, y = u16 << 16, z = (u16 << 16) + 1 on every slot of the record. Size 8.
                if (_worldContext.EffectStage is { } placeStage)
                {
                    var placeRecord = v[1];
                    var placeX = v[2] | v[3] << 8;
                    var placeY = v[4] | v[5] << 8;
                    var placeZ = v[6] | v[7] << 8;
                    placeStage.Emit(reservoir => reservoir.PlaceRecord(placeRecord, placeX, placeY, placeZ));
                }
                else
                {
                    LogDegradedOpcodeOnce(0x93, "EffectPosition", "effects");
                }

                return 8;

            case 0x94: // Set effect forces - Script_148_094: the forces of every slot of the record are the signed 16-bit operands shifted left by 8. Size 8.
                if (_worldContext.EffectStage is { } forceStage)
                {
                    var forceRecord = v[1];
                    var forceX = v[2] | v[3] << 8;
                    var forceY = v[4] | v[5] << 8;
                    var forceZ = v[6] | v[7] << 8;
                    forceStage.Emit(reservoir => reservoir.SetForces(forceRecord, forceX, forceY, forceZ));
                }
                else
                {
                    LogDegradedOpcodeOnce(0x94, "EffectForces", "effects");
                }

                return 8;

            case 0xA0: // Add to effect position - Script_160_0A0: x, y, z += u16 << 16 (two's complement, no + 1) on every slot of the record. Size 8.
                if (_worldContext.EffectStage is { } addStage)
                {
                    var addRecord = v[1];
                    var addX = v[2] | v[3] << 8;
                    var addY = v[4] | v[5] << 8;
                    var addZ = v[6] | v[7] << 8;
                    addStage.Emit(reservoir => reservoir.AddPosition(addRecord, addX, addY, addZ));
                }
                else
                {
                    LogDegradedOpcodeOnce(0xA0, "EffectAddPosition", "effects");
                }

                return 8;

            case 0xA1: // Move effect to entity - Script_161_0A1: the first entity of the search v2 (none: nothing happens), then every slot of the record v1 goes to its
                       // position plus (u16 << 16) on each axis, no + 1. The position is read now (the binary reads it at once); the move is queued. Size 9.
                if (_worldContext.EffectStage is { } moveStage)
                {
                    var moveRecord = v[1];
                    var moveMatches = EntitySearchService.GetMatchingEntitiesBySearchType(entity, v[2], _worldContext.SpawnedEntities, _worldContext.PlayerEntity);
                    if (moveMatches.Count != 0)
                    {
                        var moveTarget = moveMatches[0];
                        var (moveTargetX, moveTargetY, moveTargetZ) = (moveTarget.PosX, moveTarget.PosY, moveTarget.PosZ);
                        var moveX = v[3] | v[4] << 8;
                        var moveY = v[5] | v[6] << 8;
                        var moveZ = v[7] | v[8] << 8;
                        moveStage.Emit(reservoir => reservoir.MoveRecordToEntity(moveRecord, moveTargetX, moveTargetY, moveTargetZ, moveX, moveY, moveZ));
                    }
                }
                else
                {
                    LogDegradedOpcodeOnce(0xA1, "EffectMoveToEntity", "effects");
                }

                return 9;

            case 0xA2: // Create effect with position - Script_162_0A2: SpawnMapEffect(v1, force = 1), then, if a slot was created, the position of 0x93 (z + 1) - on that slot
                       // only; the animation stays the record's. Size 8.
                if (_worldContext.EffectStage is { } createStage)
                {
                    var createRecord = v[1];
                    var createX = v[2] | v[3] << 8;
                    var createY = v[4] | v[5] << 8;
                    var createZ = v[6] | v[7] << 8;
                    createStage.Emit(reservoir => reservoir.SpawnPlaced(createRecord, createX, createY, createZ));
                }
                else
                {
                    LogDegradedOpcodeOnce(0xA2, "EffectCreateAt", "effects");
                }

                return 8;

            case 0xA3: // Create effect at entity - Script_163_0A3: the first entity of the search v2 first (none: NOTHING is created), then SpawnMapEffect(v1, force = 1) and, if a slot
                       // was created, its position is the entity's plus (u16 << 16) on each axis, no + 1. Size 9.
                if (_worldContext.EffectStage is { } createAtStage)
                {
                    var createAtRecord = v[1];
                    var createAtMatches = EntitySearchService.GetMatchingEntitiesBySearchType(entity, v[2], _worldContext.SpawnedEntities, _worldContext.PlayerEntity);
                    if (createAtMatches.Count != 0)
                    {
                        var createAtTarget = createAtMatches[0];
                        var (createAtTargetX, createAtTargetY, createAtTargetZ) = (createAtTarget.PosX, createAtTarget.PosY, createAtTarget.PosZ);
                        var createAtX = v[3] | v[4] << 8;
                        var createAtY = v[5] | v[6] << 8;
                        var createAtZ = v[7] | v[8] << 8;
                        createAtStage.Emit(reservoir => reservoir.SpawnAtEntity(createAtRecord, createAtTargetX, createAtTargetY, createAtTargetZ, createAtX, createAtY, createAtZ));
                    }
                }
                else
                {
                    LogDegradedOpcodeOnce(0xA3, "EffectCreateAtEntity", "effects");
                }

                return 9;

            case 0xB0: // Set warp fade color and duration - Script_176_0B0 (E10.b): machine A, the "warp"
                       // timer - its colours are DEAD in this port (§1.1: their only output has zero
                       // readers in the decompilation) - only its flag/duration matter, consumed by
                       // 0xB1 below.
                if (_worldContext.ScreenFadeDirector is { } warpFadeDirector)
                {
                    warpFadeDirector.SetWarpFadeDuration(v[1], v[2], v[3], v[4]);
                }
                else
                {
                    LogDegradedOpcodeOnce(0xB0, "SetWarpFadeDuration", "screen fade director");
                }

                return 5;

            case 0xB1: // Check fade and warp flags - Script_177_0B1 (E10.b): predicate, Result =
                       // (fadeFlags == 0 && warpFlags == 0) ? 1 : 0. Writes Result in BOTH cases -
                       // unlike UnknownOpcode's own no-touch fallback, which would leave a stale Result
                       // from whatever the PREVIOUS predicate wrote (§1.7) - so a null ScreenFadeDirector
                       // still writes Result = 0 explicitly rather than skipping the write.
                state.Result = _worldContext.ScreenFadeDirector is { } fadeCheckDirector && fadeCheckDirector.IsSettled
                    ? 1
                    : 0;

                return 1;

            case 0x70: // Is above ground - Script_112_070 (EntityEventHandlers.cs:2161-2165): Result =
                       // logicEntity.IsOnGround, pulled from the controller every frame by
                       // EntityScriptProxy.Update's own root pull (E3.d) - 0 (falls) for an entity
                       // with no controller yet, same default the field already carries.
                state.Result = entity.IsOnGround;
                return 1;

            case 0x3B: // Check player in area - Script_59_03B (EntityEventHandlers.cs:1223-1240): tests
                       // the PLAYER entity's own TileX/TileY/TileZ - NOT the logic entity this handler
                       // receives (the entity the program currently runs on, E19.a), unlike
                       // 0x07's EntityInArea (see that method's own doc) - against the inclusive box
                       // v[1]..v[6] (xmin,xmax,ymin,ymax,zmin,zmax), no clamp, same as the original.
                       // Writes Result only, advances by its own size (7) either way (docs/plan-e7-
                       // mutation-tuiles.md, slice E7.c, D-E7-6). D-E7-10: no PlayerEntity spawned for
                       // this world -> Result = 0, degraded no-op (once-logged warning) - the same
                       // "nothing to search" shape every other player-dependent path in this runner
                       // already falls back to (see case 0x27 above).
                state.Result = IsPlayerInArea(v[1], v[2], v[3], v[4], v[5], v[6]) ? 1 : 0;
                return 7;

            case 0x2F: // Check pad buttons - Script_47_02F (EntityEventHandlers.cs:1047-1069): NOT a
                       // direction test, despite the size table's old "Check moving in dir" label
                       // (D-E7-7 corrects it - see fact 1, docs/plan-e7-mutation-tuiles.md) - a raw pad-
                       // button test. Result = 1 iff (snapshot & ((v[2] << 8) | v[1])) != 0. v[3] selects
                       // the snapshot: 0 ButtonsHold, 1 ButtonsJustPressed - both read off
                       // GameState.LastPadState (D-E7-8's own seam, published by
                       // EntityScriptProxy.Update's player branch just before MovePlayer); 2
                       // (ButtonsReleased) and every other value (the original's own default arm,
                       // ButtonsJustPressedByInterval) have no field behind them on PadState
                       // (D-E7-9) - degraded no-op (Result = 0, once-logged warning), never an exception,
                       // since this runs on the production dispatch path.
            {
                // E20.a A1 (D-E20-2): modes 0 and 1 read the pad of the TICK (GameState.TickPad, advanced at the head of each logic tick), the binary's g_padState1 -
                // not the snapshot of the rendered frame, whose edge a two-tick frame would read twice and a tickless frame never.
                var padFlag = (uint)((v[2] << 8) | v[1]);
                var padState = _gameState.TickPad;

                if (v[3] == 0)
                {
                    state.Result = (padState.ButtonsHold & padFlag) != 0 ? 1 : 0;
                }
                else if (v[3] == 1)
                {
                    state.Result = (padState.ButtonsJustPressed & padFlag) != 0 ? 1 : 0;
                }
                else
                {
                    state.Result = 0;
                    LogDegradedPadSnapshotOnce(v[3]);
                }

                return 4;
            }

            case 0x52: // Use portal under hero - Script_82_052 @ 0x8003EB20 (E19.l1, docs/plan-e19-opcodes.md section 1.2m):
                       // the portal under the hero (GetActivatedPortal, first match, same scanner as the walk onto a
                       // portal) -> HandleWarpTransition with the hero's CURRENT TargetAnimationId and TargetDirection
                       // (the walk onto a portal gives 0x36 and the portal's own arrival direction), Result = 1 - even
                       // when the warp is disabled, where the departure simply does not start (BeginDeparture's own
                       // [R8] test); no portal -> Result = 0. Size 1. No hero or no host (no portal list): degraded,
                       // Result = 0.
                if (_worldContext.PlayerEntity is not { } portalHero)
                {
                    state.Result = 0;
                    LogDegradedNoPlayerOpcodeOnce(0x52, "UsePortalUnderHero");
                }
                else if (portalHero.ScriptHost is not { } portalHost)
                {
                    state.Result = 0;
                    LogDegradedOpcodeOnce(0x52, "UsePortalUnderHero", "script host");
                }
                else if (PortalScanner.FindPortalAtTile(portalHost.Portals, portalHero.TileX, portalHero.TileY) is { } portalUnderHero)
                {
                    WarpDirector.Instance.BeginDeparture(
                        portalUnderHero, portalHero.TargetDirection, portalHero, _gameState, arrivalAnimationId: portalHero.TargetAnimationId);
                    state.Result = 1;
                }
                else
                {
                    state.Result = 0;
                }

                return 1;

            case 0x53: // Change map - Script_ChangeMap_053 (EntityEventHandlers.cs:1554-1585, T7,
                       // docs/plan-transitions-carte.md, section "T7 - Opcodes 0x53, 0x9B, 0x9C"):
                       // v[1]/v[2] = desired map INDEX (v[2]<<8|v[1] - already the internal index, no
                       // MapIdToInternalMapIndexTable lookup, unlike the portal path's own DestMapId), v3/
                       // v4/v5 = destination tile x/y/z, v6 = transition effect id, v7 = warp sound effect
                       // id. Reuses WarpDirector (T4) through its additive
                       // BeginDepartureFromChangeMapOpcode overload, which converges on the SAME core as
                       // the portal path - see that method's own doc. [R8]: IsWarpDisabled is tested
                       // inside that overload too - 0x53 never goes through PortalTrigger's
                       // predicate. FROZEN (documented, corpus-proven unreachable - T7's own measurement):
                       // the original's own "effect == 3 AND same map" same-map teleport branch - ZERO of
                       // the 329 measured 0x53 occurrences in the corpus use effect 3, so it is not
                       // implemented, only logged if a program ever carries it.
                if (_worldContext.PlayerEntity is { } changeMapPlayer)
                {
                    if (v[6] == 3)
                    {
                        Logs.WriteWarning(
                            "EventProgramRunner: opcode 0x53 (ChangeMap) carries transition effect "
                            + "3 - frozen (T7, zero occurrences in the corpus), NOT the original's own "
                            + "same-map teleport branch - treated as a plain skip, not a warp.");
                    }
                    else
                    {
                        var desiredMapIndex = (uint)((v[2] << 8) | v[1]);
                        var posX = (v[3] * TileWidthPx + TileWidthPx / 2) << 16;
                        var posY = (v[4] * TileHeightPx + TileHeightPx / 2) << 16;
                        var posZ = v[5] << 20;
                        WarpDirector.Instance.BeginDepartureFromChangeMapOpcode(
                            desiredMapIndex, posX, posY, posZ, v[6], v[7], changeMapPlayer, _gameState);
                    }
                }
                else
                {
                    LogDegradedNoPlayerOpcodeOnce(0x53, "ChangeMap");
                }

                return 8;

            case 0x9B: // Set warp disabled = 1 - Script_155_09B (EntityEventHandlers.cs:2924-2929, T7):
                       // posts GameState.IsWarpDisabled, already read by PortalTrigger's
                       // predicate (T3) and by WarpDirector.BeginDeparture/
                       // BeginDepartureFromChangeMapOpcode (T4/T7) - this opcode only gives it its writer.
                _gameState.IsWarpDisabled = true;
                return 1;

            case 0x9C: // Set warp disabled = 0 - Script_156_09C (EntityEventHandlers.cs:2931-2936, T7):
                       // the complementary writer to 0x9B above.
                _gameState.IsWarpDisabled = false;
                return 1;

            case 0x2C: // Check no entity by function id - Script_44_02C @ 0x8003DC84
                       // (EntityEventHandlers.cs:1008-1014): Result = 1 if v[1]'s search type matches NO
                       // entity, 0 otherwise (the OPPOSITE polarity of 0x2E DestroyMatchingEntities' own
                       // Result above - "no match" is the true case here). Same search call as every other
                       // matched-entity opcode (EntitySearchService.GetMatchingEntitiesBySearchType).
            {
                var noEntityMatches = EntitySearchService.GetMatchingEntitiesBySearchType(entity, v[1], _worldContext.SpawnedEntities, _worldContext.PlayerEntity);
                state.Result = noEntityMatches.Count == 0 ? 1 : 0;
                return 2;
            }

            case 0x3E: // Is player riding entity - Script_62_03E @ 0x8003E708
                       // (EntityEventHandlers.cs:1298-1310): Result = 1 iff the player's own RidingEntity
                       // points back at the LOGIC entity this handler receives (not a searched match) - same
                       // ReferenceEquals(player.RidingEntity, candidate.LogicContextEntity) idiom
                       // EntitySearchService's own function ids 5/6 already use (EntitySearchService.cs:
                       // 174/186), here compared directly against the executing entity's own
                       // LogicContextEntity (the logic entity's, here) instead of a searched candidate's. No PlayerEntity spawned this
                       // session -> Result = 0, degraded no-op (once-logged warning), same "nothing to
                       // search" shape as 0x3B/0x27 above.
                if (_worldContext.PlayerEntity is { } ridingCheckPlayer)
                {
                    state.Result = ReferenceEquals(ridingCheckPlayer.RidingEntity, entity.LogicContextEntity) ? 1 : 0;
                }
                else
                {
                    state.Result = 0;
                    LogDegradedNoPlayerOpcodeOnce(0x3E, "IsPlayerRidingEntity");
                }

                return 1;

            case 0x3F: // Is any entity riding me - Script_63_03F @ 0x8003E734 (E19.l1), PER THE BINARY: Result = 1 when one of
                       // the slots 0 to N INCLUSIVE (the hero included) is Normal or Deactivated (not Loaded: the
                       // decompilation accepts it and stops before N), has no BlockedByEntity, and rides the logic
                       // entity (same comparison as 0x3E); otherwise 0. Size 1.
            {
                var carried = 0;
                if (IsRidingTheLogicEntity(_worldContext.PlayerEntity, entity))
                {
                    carried = 1;
                }
                else
                {
                    foreach (var rider in _worldContext.SpawnedEntities)
                    {
                        if (IsRidingTheLogicEntity(rider, entity))
                        {
                            carried = 1;
                            break;
                        }
                    }
                }

                state.Result = carried;
                return 1;
            }

            case 0x42: // Set logic entity to the player - Script_66_042 @ 0x8003E808 (E19.a T2, D-E19-2,
                       // docs/plan-e19-opcodes.md §0.2.3), PER THE BINARY: writes the OWNER's word (+0x230) -
                       // the one every later instruction reads its logic entity from - with the HERO
                       // (0x80127D30), never with the owner itself, and returns its own size (1). No PlayerEntity
                       // spawned for this world: the word is left as it is, degraded no-op (once-logged warning),
                       // the same shape as 0x3B/0x3E/0x53.
                if (_worldContext.PlayerEntity is { } logicPlayer)
                {
                    owner.LogicEntity = logicPlayer;
                }
                else
                {
                    LogDegradedNoPlayerOpcodeOnce(0x42, "SetLogicEntityToPlayer");
                }

                return 1;

            case 0x43: // Set logic entity by search - Script_67_043 @ 0x8003E81C (E19.a T2), PER THE BINARY:
                       // searches by v1 with the current LOGIC entity as the reference. With at least one match
                       // the owner's word takes the LAST one found and Result = 1; with none, Result = 0 and the
                       // word is left as it is - a decompilation that only writes Result on one path is wrong
                       // here. Returns 2 (its own size) on both paths. `0x43 [0x80]` searches "get owner", which
                       // returns the reference itself: the context does not change, Result = 1 (2 sites, map
                       // 476 B5 @90 and @107).
            {
                var logicMatches = EntitySearchService.GetMatchingEntitiesBySearchType(entity, v[1], _worldContext.SpawnedEntities, _worldContext.PlayerEntity);
                if (logicMatches.Count > 0)
                {
                    owner.LogicEntity = logicMatches[^1];
                    state.Result = 1;
                }
                else
                {
                    state.Result = 0;
                }

                return 2;
            }

            case 0x6E: // Is force adjusted - Script_110_06E @ 0x8003F9D4 (EntityEventHandlers.cs:2146-2151):
                       // Result = entity.ForceAdjusted, copied as is like the binary does
                       // (`lw $v0,0x13c($a0)` / `sw $v0,0x2c($a3)`) - see ForceAdjusted's own doc (E4.d)
                       // for how/when it is set (this port only ever writes 0 or 1).
                state.Result = entity.ForceAdjusted;
                return 1;

            case 0xAD: // Check entity in AABB - Script_173_0AD @ 0x80041344 (EntityEventHandlers.cs:
                       // 3221-3278), PER THE BINARY (D-E16-27 - the decompilation disagrees on three
                       // points, all corrected here):
                       // 1) its `while (i > 0)` loop over the candidate buffer never tests index 0 - the
                       //    binary tests every candidate, index 0 included (ported below as a plain
                       //    forward foreach, no skip);
                       // 2) it never writes Result = 0 when the second search is empty, nor when the loop
                       //    exhausts with no candidate inside the box - both paths leave a stale Result;
                       //    the binary writes 0 on both. Ported here as one single "default to 0, only ever
                       //    raised to 1" flow;
                       // 3) offsets v[3]/v[4]/v[5] are read as SIGNED bytes by the binary, even though
                       //    FillDataFromCommand (see its own doc above) zero-extends every operand byte -
                       //    ported with an explicit (sbyte) cast; v[6]/v[7]/v[8] stay unsigned.
                       // Box construction (32-bit int arithmetic, matching the original): the FIRST search
                       // (v[1]) yields the base entity (no match -> Result = 0, return 9, second search
                       // never runs); minX/Y/Z = base position + signed-offset*scale, maxX/Y/Z = min +
                       // unsigned-offset*scale (X uses a *3 factor the original itself applies, unlike
                       // Y/Z). The SECOND search (v[2]) yields the candidates tested against that box
                       // (inclusive bounds).
                return CheckEntityInAabb(entity, v, state);

            case 0xB8: // Check CurrentAnimationId - Script_184_0B8 @ 0x80041988 (EntityEventHandlers.cs:
                       // 3471-3494), PER THE BINARY (D-E16-27): compares each v[1]-matched entity's
                       // CurrentAnimationId (+0x90, EntityScriptProxy.cs:87) against v[2]. The
                       // decompilation instead reads TargetAnimationId (+0x88) and both size tables name
                       // this opcode "Check TargetDirection" - both wrong, corrected here and in
                       // EventOpcodeSizeTable (contract 2). Result = 1 if ANY match's CurrentAnimationId
                       // equals v[2], else 0.
            {
                var animCheckMatches = EntitySearchService.GetMatchingEntitiesBySearchType(entity, v[1], _worldContext.SpawnedEntities, _worldContext.PlayerEntity);
                var wantedAnimationId = (uint)v[2];
                state.Result = 0;

                foreach (var animCheckMatch in animCheckMatches)
                {
                    if (animCheckMatch.CurrentAnimationId == wantedAnimationId)
                    {
                        state.Result = 1;
                        break;
                    }
                }

                return 3;
            }

            case 0x8D: // Check any match on/under terrain - Script_141_08D @ 0x800404A8
                       // (EntityEventHandlers.cs:2597-2615): Result = 1 if ANY v[1]-matched entity has
                       // PosZ <= (that MATCH's OWN) TerrainHeight + 1, else 0 - the same per-entity
                       // TerrainHeight E16.a now maintains for every entity (D-E16-29/D-E16-30). The
                       // binary's own loop walks its matching-entity buffer BACKWARD; the decompilation
                       // above walks it forward - no observable difference (a plain OR across matches,
                       // never order-dependent), so ported here as a forward foreach like every other
                       // matched-entity opcode in this file.
            {
                var groundCheckMatches = EntitySearchService.GetMatchingEntitiesBySearchType(entity, v[1], _worldContext.SpawnedEntities, _worldContext.PlayerEntity);
                state.Result = 0;

                foreach (var groundCheckMatch in groundCheckMatches)
                {
                    if (groundCheckMatch.PosZ <= groundCheckMatch.TerrainHeight + 1)
                    {
                        state.Result = 1;
                        break;
                    }
                }

                return 2;
            }

            case 0xA9: // Is blocked by a group - Script_169_0A9 @ 0x80041174 (E20.g5b), PER THE BINARY: Result = 1 when the LOGIC entity's XCollisionEntity (+0x130) is one of the
                       // entities the search v[1] finds, else 0 (Result is written on every path). Size 2.
            {
                state.Result = 0;
                foreach (var found in EntitySearchService.GetMatchingEntitiesBySearchType(entity, v[1], _worldContext.SpawnedEntities, _worldContext.PlayerEntity))
                {
                    if (entity.XCollisionEntity != null && ReferenceEquals(entity.XCollisionEntity, found))
                    {
                        state.Result = 1;
                        break;
                    }
                }

                return 2;
            }

            case 0xAA: // Is pushed by a group - Script_170_0AA @ 0x80041200 (E20.g5b), PER THE BINARY: Result = 1 when one of the entities the search v[1] finds has its
                       // XCollisionEntity (+0x130) equal to the LOGIC entity, else 0. With v[1] = 129 (the player) it reads "the hero is blocked in X by me". Size 2.
            {
                state.Result = 0;
                foreach (var found in EntitySearchService.GetMatchingEntitiesBySearchType(entity, v[1], _worldContext.SpawnedEntities, _worldContext.PlayerEntity))
                {
                    if (ReferenceEquals(found.XCollisionEntity, entity))
                    {
                        state.Result = 1;
                        break;
                    }
                }

                return 2;
            }

            default:
                return UnknownOpcode(command, state);
        }
    }

    private int OpenDialog(
        int textIdParam, int controlMode, int instructionSize, int opcode, string opcodeName, EntityScriptProxy logicEntity, int? speakerSearch = null, int? nameOperand = null)
        => TryOpenDialog(textIdParam, controlMode, opcode, opcodeName, logicEntity, speakerSearch, nameOperand) ? instructionSize : 0;

    /// <summary>
    /// Shared "open" half of opcodes 0x0D, 0x5C and 0xC4 (E12.a, docs/plan-e12-dialogues.md; E15.c
    /// docs/plan-e15-yarn.md contract items 1/2/8; 0xC4 since E19.b): resolves <paramref name="textIdParam"/> to a Yarn
    /// asset/node (see <see cref="ResolveDialogNode"/>), then either opens the real dialogue through
    /// <see cref="DialogueDirector"/> (Dispatch's own reentrancy guard - T2 - already ran BEFORE
    /// this is called, via <see cref="IDialogueDirector.IsOpen"/>) or degrades: item 8 plays the
    /// resolved node HEADLESS to its end on a runner carrying the same commands/functions, so every
    /// page's flag (and falcon_update) still runs in page order (D-E12-4's own P0 correction - "le mode
    /// dégradé pose AUSSI les drapeaux numériques", or a later <c>0x36</c> waiting on one of them would
    /// suspend forever).
    /// </summary>
    private bool TryOpenDialog(
        int textIdParam, int controlMode, int opcode, string opcodeName, EntityScriptProxy logicEntity, int? speakerSearch = null, int? nameOperand = null)
    {
        var (asset, node) = ResolveDialogNode(textIdParam);
        var director = _worldContext.DialogueDirector;

        if (director == null || !director.HasPresenter)
        {
            if (asset != null && node != null)
            {
                PlayNodeHeadlessToEnd(asset, node);
            }

            LogDegradedOpcodeOnce(opcode, opcodeName, "dialogue presenter");
            return true;
        }

        // E19.f4b (F4B-R1): the binary opens the portrait and the name at EVERY attempt, before TryOpenDialog's own "already open" test (@0x8003D578, 0x8003F01C, 0x80041DA8).
        // 0x0D takes the logic entity; 0x5C and 0xC4 take the first entity their search finds (none: neither name nor portrait, the box opens all the same).
        if (speakerSearch is null)
        {
            director.OpenSpeaker(logicEntity);
        }
        else
        {
            var found = EntitySearchService.GetMatchingEntitiesBySearchType(logicEntity, speakerSearch.Value, _worldContext.SpawnedEntities, _worldContext.PlayerEntity);
            director.OpenSpeaker(found.Count > 0 ? found[0] : null, found.Count > 0 ? nameOperand : null);
        }

        if (director.IsOpen)
        {
            return false; // T2: a dialogue is already open - retry rather than opening a second one.
        }

        director.Open(asset, node, controlMode);
        return true;
    }

    // The world ticks the dialogue; these waits only poll it.
    private bool IsDialogueClosed()
    {
        var director = _worldContext.DialogueDirector;
        if (director == null || !director.HasPresenter)
        {
            LogDegradedOpcodeOnce(0x39, "WaitForDialog", "dialogue presenter");
            return true;
        }

        return !director.IsOpen;
    }

    private int? PollDialogueChoice()
    {
        var director = _worldContext.DialogueDirector;
        if (director == null || !director.HasPresenter)
        {
            LogDegradedOpcodeOnce(0x44, "WaitDialogChoice", "dialogue presenter");
            return 1;
        }

        if (director.IsAwaitingChoice)
        {
            return director.TakeChoiceResult();
        }

        if (!EtcStringTable.TryResolveYesNo(EngineEnvironment.ProjectPath, out var yesLabel, out var noLabel))
        {
            LogDegradedOpcodeOnce(0x44, "WaitDialogChoice", "dialogue_etc data");
            return 1;
        }

        director.OpenChoice(new[] { yesLabel, noLabel });
        return null;
    }

    /// <summary>
    /// Resolves opcode 0x0D/0x5C's own textId operand to a Yarn asset/node (docs/plan-e15-yarn.md,
    /// contract item 1): bit 0x80 set -&gt; <see cref="MapDialogueAsset"/>'s node
    /// <c>M{mapId}_S{textId &amp; 0x7F:000}</c> (null when this world has no map dialogue asset, or this
    /// runner's own document never resolved a map id); bit clear -&gt; <see cref="SharedDialogueAsset"/>'s
    /// node <c>Shared_S{textId:000}</c> (null only when the export has no shared asset). A resolved
    /// (asset, node) pair may still name a node the asset does not have (an empty original slot,
    /// D-E15-10) - <see cref="DialogueDirector.Open"/> and <see cref="PlayNodeHeadlessToEnd"/> both
    /// degrade to nothing/an empty box for that case, exactly like a null asset here.
    /// </summary>
    private (DialogueAsset? Asset, string? Node) ResolveDialogNode(int textIdParam)
    {
        if ((textIdParam & 0x80) != 0)
        {
            var mapAsset = MapDialogueAsset;
            var mapId = _document?.MapIndex;
            if (mapAsset == null || mapId == null)
            {
                return (null, null);
            }

            return (mapAsset, $"M{mapId.Value}_S{textIdParam & 0x7f:000}");
        }

        var sharedAsset = SharedDialogueAsset;
        return sharedAsset == null ? (null, null) : (sharedAsset, $"Shared_S{textIdParam:000}");
    }

    /// <summary>
    /// E15.c T5 (docs/plan-e15-yarn.md, contract item 8): plays <paramref name="node"/> of
    /// <paramref name="asset"/> to its end on a throwaway <see cref="YarnDialogueRunner"/> built on a
    /// no-op presenter, with the same commands/functions the real dialogue director registers
    /// (<see cref="YarnBindings"/>) - so every page's <c>flag</c> (and <c>falcon_update</c>) still
    /// runs, in page order, exactly as a box shown then immediately closed would. A no-op when
    /// <paramref name="node"/> does not exist on <paramref name="asset"/> (an empty original slot,
    /// D-E15-10).
    /// </summary>
    private void PlayNodeHeadlessToEnd(DialogueAsset asset, string node)
    {
        var runner = new YarnDialogueRunner(new NullDialoguePresenter(_gameState));
        new YarnBindings(_gameState).Register(runner);

        if (!runner.Start(asset, node))
        {
            return;
        }

        while (runner.IsRunning)
        {
            runner.Continue();
        }
    }

    /// <summary>Throwaway <see cref="IDialoguePresenter"/> for <see cref="PlayNodeHeadlessToEnd"/>: shows
    /// nothing, closes nothing, never throws - the degraded path only cares about the commands/functions
    /// a Yarn dialogue runs while it plays, and the flags its lines carry (E19.f0, D-E19-48: the
    /// <c>flag</c> markers of each line are set at its display), never what it would have displayed.</summary>
    private sealed class NullDialoguePresenter : IDialoguePresenter
    {
        private readonly GameState _gameState;

        public NullDialoguePresenter(GameState gameState) => _gameState = gameState;

        public DialogueRuntimeState State => DialogueRuntimeState.Closed;
        public DialogueLine CurrentLine => DialogueLine.Empty;
        public bool IsOpen => false;
        public IReadOnlyList<string> Choices { get; } = Array.Empty<string>();
        public bool HasChoices => false;

        public event EventHandler<DialoguePresentationChangedEventArgs>? PresentationChanged { add { } remove { } }
        public event EventHandler<DialogueChoiceSelectedEventArgs>? ChoiceSelected { add { } remove { } }

        public bool ShowLine(DialogueLine line)
        {
            YarnBindings.ApplyFlagMarkers(_gameState, line);
            return true;
        }

        public bool ShowChoices(IReadOnlyList<string> labels) => true;
        public bool SelectChoice(int index) => false;
        public bool Close() => true;
    }

    /// <summary>Shared shape of Script_48_030 (If flag on) / Script_49_031 (If flag off).</summary>
    private int FlagBranch(int[] v, bool wantSet)
    {
        var flag = (uint)(v[1] + v[2] * 0x100);
        return IsScenarioFlagSet(flag) == wantSet ? SignExtend16((v[4] << 8) | v[3]) : 5;
    }

    /// <summary>Shared shape of Script_123_07B (0x7B, "jump if flag set") / Script_124_07C (0x7C, "jump
    /// if flag clear") - same flag test as <see cref="FlagBranch"/>, but the goto is stored/returned via
    /// <see cref="EventProgramState._34"/> (own size, 5) rather than taken directly, so a later
    /// 0x7D/0x7E/0x7F/0x80/0x81 can return to right after this instruction (E16.a T4, D-E16-21).</summary>
    private int FlagBranchAndRemember(int[] v, EventProgramState state, bool wantSet)
    {
        var flag = (uint)((v[2] << 8) | v[1]);
        var mask = 1 << (v[1] & 0x1f);
        var isSet = (_gameState.GetFlag(flag) & mask) != 0;

        if (isSet == wantSet)
        {
            state._34 = state.CodeIndex + 5;
            return SignExtend16((v[4] << 8) | v[3]);
        }

        return 5;
    }

    /// <summary>Shared shape of Script_128_080 (0x80, "jump from param if flag set") / Script_129_081
    /// (0x81, "jump from param if flag clear") - same flag test as <see cref="FlagBranch"/>/
    /// <see cref="FlagBranchAndRemember"/>, but the jump itself is always back to the point a previous
    /// 0x78/0x79/0x7B/0x7C remembered (<c>state._34 - state.CodeIndex</c>), never an operand-encoded
    /// delta (E16.a T4, D-E16-21).</summary>
    private int FlagReturnToMark(int[] v, EventProgramState state, bool wantSet)
    {
        var flag = (uint)((v[2] << 8) | v[1]);
        var mask = 1 << (v[1] & 0x1f);
        var isSet = (_gameState.GetFlag(flag) & mask) != 0;
        return isSet == wantSet ? state._34 - state.CodeIndex : 3;
    }

    /// <summary>Script_54_036 (0x36) - a pure-flag suspend/advance test, same shape as
    /// <see cref="FlagBranch"/> but WITHOUT a goto (it is only ever used as a suspend gate, not a
    /// branch): returns 3 (advance past the instruction) once the flag bit is SET, 0 (suspend, retry
    /// next frame) while it is clear. EventCodeDebugger calls this "Wait flag off", which is backwards
    /// (the size table swaps it back since E19.m8 M-02) - see the case 0x36 comment on <see cref="Dispatch"/>.</summary>
    private int WaitUntilFlagOn(int[] v)
    {
        var flag = (uint)((v[2] << 8) | v[1]);
        return IsScenarioFlagSet(flag) ? 3 : 0;
    }

    /// <summary>Script_53_035 (0x35) - mirror image of <see cref="WaitUntilFlagOn"/> (0x36): returns 3
    /// (advance) once the flag bit is CLEAR, 0 (suspend, retry next frame) while it is SET. See case
    /// 0x35's own comment on <see cref="Dispatch"/> for EventCodeDebugger's backwards name (the size table swaps it back since
    /// E19.m8 M-02).</summary>
    private int WaitUntilFlagOff(int[] v)
    {
        var flag = (uint)((v[2] << 8) | v[1]);
        var mask = 1u << (v[1] & 0x1f);
        return (_gameState.GetFlag(flag) & mask) != 0 ? 0 : 3;
    }

    /// <summary>Script_51_033 (0x33 CheckFlagsOn) - tests FOUR (flag,bit) pairs from v[1..8]:
    /// Result=1 only if ALL FOUR bits are set, Result=0 (short-circuit on the first clear pair)
    /// otherwise. Always returns 9 (instruction size) regardless of Result - unlike FlagBranch,
    /// this opcode never branches itself; a following conditional-goto (0x03/0x04) reads Result.
    /// </summary>
    private int CheckFlagsOn(int[] v, EventProgramState state)
    {
        for (var i = 0; i < 4; i++)
        {
            var flag = (uint)(v[i * 2 + 1] + (v[i * 2 + 2] << 8));
            var mask = 1u << (int)(flag & 0x1f);

            if ((_gameState.GetFlag(flag) & mask) == 0)
            {
                state.Result = 0;
                return 9;
            }
        }

        state.Result = 1;
        return 9;
    }

    /// <summary>Script_52_034 (0x34 CheckFlagsOff) - tests the SAME four (flag,bit) pairs from v[1..8]
    /// as <see cref="CheckFlagsOn"/> (0x33), but the OPPOSITE polarity: Result=0 as soon as ANY tested
    /// bit is SET (short-circuit on the first set pair), Result=1 only if every bit is clear. Always
    /// returns 9 (instruction size) regardless of Result.</summary>
    private int CheckFlagsOff(int[] v, EventProgramState state)
    {
        for (var i = 0; i < 4; i++)
        {
            var flag = (uint)(v[i * 2 + 1] + (v[i * 2 + 2] << 8));
            var mask = 1u << (int)(flag & 0x1f);

            if ((_gameState.GetFlag(flag) & mask) != 0)
            {
                state.Result = 0;
                return 9;
            }
        }

        state.Result = 1;
        return 9;
    }

    /// <summary>
    /// Script_45_02D (0x2D ActivateEntity) - dynamic spawn by entity-record id, always with
    /// <c>notCheckSpawnZone = 1</c> (the original hardcodes that argument). Delegates to
    /// <see cref="IEntityWorldContext.SpawnEntityByRecordId"/>; the original breakpoints (debug-only
    /// trap) when the spawn fails, this V1 port just logs once per failing record id instead.
    /// </summary>
    private void ActivateEntity(EntityScriptProxy entity, int recordId)
    {
        var spawned = _worldContext.SpawnEntityByRecordId(entity, recordId);

        if (spawned == null && _loggedFailedActivations.Add(recordId))
        {
            Logs.WriteDebug(
                $"EventProgramRunner: opcode 0x2D ActivateEntity({recordId}) - spawn failed (record "
                + "disabled/missing, or the spawn path threw) - the original breakpoints here instead.");
        }

        if (spawned != null)
        {
            JoinTheBirthTick(spawned);
        }
    }

    /// <summary>
    /// E20.e0a4 phase B (docs/plan-e20-heros.md section 1.16.4, D-E0A4-2, D-E0A4-3, ADR-0074): the three opcodes that make an entity from a record (<c>0x2D</c>, <c>0x8A</c>, <c>0x8B</c>) pose
    /// <see cref="EntityScriptProxy.JoinsBirthTick"/> as the LAST write of the apparition, after the position they write and its push to the root: the binary (<c>0x8003A1B8</c>) gives the newborn the tick that sees it
    /// born (the tick of the map events that made it, or the next one of the programs of another entity), and writes no floor under the position of <c>0x8A</c>/<c>0x8B</c> (ADR-0026); posed earlier, the marker would
    /// make the push of the opcode raise the written position to the ground by the field of the host. No signature changes: <c>SpawnEntityByRecordId</c> itself never poses it (the map load and the callers that are not
    /// opcodes keep the exact behaviour they had).
    /// </summary>
    private static void JoinTheBirthTick(EntityScriptProxy spawned) => spawned.JoinsBirthTick = true;

    /// <summary>Script_138_08A (0x8A SpawnEntityAtPosition, <c>0x80040284</c>) - the same spawn as 0x2D (record v[1],
    /// <c>notCheckSpawnZone = 1</c>, the logic entity as parent), then the new entity is put at an ABSOLUTE position:
    /// <c>PosX = (v2 | v3 &lt;&lt; 8) &lt;&lt; 16</c>, <c>PosY = (v4 | v5 &lt;&lt; 8) &lt;&lt; 16</c> and
    /// <c>PosZ = (v6 | v7 &lt;&lt; 8) &lt;&lt; 16</c> (the binary adds 1 on Z only; the DLL's convention is binary - 1, E19.h1b1, D-E19-59). A failed spawn is
    /// fatal in the original; the port logs a warning once per (opcode, record) and writes nothing, like 0x2D and 0x8B
    /// do for their own failure.</summary>
    private void SpawnEntityAtPosition(EntityScriptProxy entity, int[] v)
    {
        var spawned = _worldContext.SpawnEntityByRecordId(entity, v[1]);

        if (spawned == null)
        {
            if (_loggedFailedSpawns.Add((0x8A, v[1])))
            {
                Logs.WriteWarning(
                    $"EventProgramRunner: opcode 0x8A SpawnEntityAtPosition({v[1]}) - spawn failed "
                    + "(record disabled/missing, or the spawn path threw) - the original stops here, the port goes on.");
            }

            return;
        }

        spawned.PosX = (v[2] + v[3] * 0x100) << 16;
        spawned.PosY = (v[4] + v[5] * 0x100) << 16;
        spawned.PosZ = (v[6] + v[7] * 0x100) << 16;
        spawned.PushLogicalPositionToRoot();
        JoinTheBirthTick(spawned); // E20.e0a4 phase B: last write, after the push (see JoinTheBirthTick).
    }

    /// <summary>Script_139_08B (0x8B SpawnEntityNextToEntity) - dynamic spawn by entity-record
    /// id, same notCheckSpawnZone=1 spawn path as 0x2D ActivateEntity, then positions the
    /// NEW entity relative to the first entity matched by the search type: pixel offsets
    /// are shifted to 16.16 and added to that match's PosX/PosY/PosZ. The original (EntityEventHandlers.cs:2557-2575)
    /// dereferences the spawned entity unconditionally even when SpawnEntity returned null (a
    /// latent null-pointer bug it never hits in practice on real data) - this port null-checks
    /// instead and simply skips the position write when the spawn failed, logging once like 0x2D
    /// own ActivateEntity above (shares the same failed-activation log set).</summary>
    private void SpawnEntityNextToEntity(EntityScriptProxy entity, int searchType, int recordId, int dx, int dy, int dz)
    {
        var spawned = _worldContext.SpawnEntityByRecordId(entity, recordId);

        if (spawned == null && _loggedFailedActivations.Add(recordId))
        {
            Logs.WriteDebug(
                $"EventProgramRunner: opcode 0x8B SpawnEntityNextToEntity({recordId}) - spawn "
                + "failed (record disabled/missing, or the spawn path threw) - the original "
                + "breakpoints here instead.");
        }

        var matches = EntitySearchService.GetMatchingEntitiesBySearchType(entity, searchType, _worldContext.SpawnedEntities, _worldContext.PlayerEntity);

        if (spawned != null && matches.Count != 0)
        {
            spawned.PosX = matches[0].PosX + (dx << 16);
            spawned.PosY = matches[0].PosY + (dy << 16);
            spawned.PosZ = matches[0].PosZ + (dz << 16);
            // E3.d: grep-routed Pos* write site (docs/plan-e3-collisions.md "DLL - propriete de la
            // racine par frame" item 4) - routes the new position to the root of a spawned prefab that
            // carries a controller (the camera block of map 476, E19.b); a no-op for a bare entity. Kept
            // for parity with every other scripted Pos* write site.
            spawned.PushLogicalPositionToRoot();
        }

        if (spawned != null)
        {
            JoinTheBirthTick(spawned); // E20.e0a4 phase B: last write, after the push when a target was found and after the search when none was (see JoinTheBirthTick).
        }
    }

    /// <summary>Script_46_02E (0x2E DestroyEntity) - destroys every entity matched by
    /// <c>variables[1]</c>'s search type, and sets <see cref="EventProgramState.Result"/> to 1 if at
    /// least one entity matched (0 otherwise) - read by a following conditional-goto opcode.</summary>
    private void DestroyMatchingEntities(EntityScriptProxy entity, int[] v, EventProgramState state)
    {
        var matches = EntitySearchService.GetMatchingEntitiesBySearchType(entity, v[1], _worldContext.SpawnedEntities, _worldContext.PlayerEntity);
        state.Result = matches.Count > 0 ? 1 : 0;

        foreach (var match in matches)
        {
            _worldContext.DestroyEntity(match);
        }
    }

    /// <summary>Script_98_062 (0x62) - ORs the low-16-bit flag word <c>(v[3]&lt;&lt;8|v[2])</c> into every
    /// matched entity's <see cref="EntityScriptProxy.Flags"/>. Bug fix (user-reported runtime timing
    /// bug, gull entity 6): the original has no such bridge (physics reads <c>Flags</c> directly every
    /// tick, PhysicsEngine.cs:1460) - this engine's own controller caches Gravity/WalkabilityMask from
    /// Flags in its own Settings, so every match with a controller must be resynced here too (see
    /// <see cref="EntityScriptProxy.ResyncControllerFromFlags"/>'s own doc), same as
    /// <see cref="ClearEntitiesFlagsLow16"/> below and the 0x16/0x17 opcode handlers.</summary>
    private void SetEntitiesFlagsLow16(EntityScriptProxy entity, int[] v)
    {
        var flag = (uint)((v[3] << 8) | v[2]);
        var matches = EntitySearchService.GetMatchingEntitiesBySearchType(entity, v[1], _worldContext.SpawnedEntities, _worldContext.PlayerEntity);

        foreach (var match in matches)
        {
            match.Flags |= flag;
            match.ResyncControllerFromFlags();
        }
    }

    /// <summary>Script_99_063 (0x63) - clears the low-16-bit flag word <c>(v[3]&lt;&lt;8|v[2])</c> out of
    /// every matched entity's <see cref="EntityScriptProxy.Flags"/> (bits 16-31 always survive). Bug
    /// fix (user-reported runtime timing bug): same controller resync requirement as
    /// <see cref="SetEntitiesFlagsLow16"/> above - see that method's own doc and
    /// <see cref="EntityScriptProxy.ResyncControllerFromFlags"/>'s own doc. This is the exact site
    /// the gull-6 bug traced to: Tick program 134's own 0x63 [128,0,1] (clear mask (1&lt;&lt;8)|0 = 0x100 =
    /// <see cref="EntityFlags.Gravity"/>) at its climb apex used to clear the Flags bit without ever telling
    /// the controller, so <c>Settings.Gravity</c> stayed at its spawn-time value and kept pulling the gull
    /// down through its own scripted hover.</summary>
    private void ClearEntitiesFlagsLow16(EntityScriptProxy entity, int[] v)
    {
        var matches = EntitySearchService.GetMatchingEntitiesBySearchType(entity, v[1], _worldContext.SpawnedEntities, _worldContext.PlayerEntity);
        var clearMask = (uint)((v[3] << 8) | v[2]);
        var andMask = 0xFFFF0000u | (~clearMask & 0xFFFFu);

        foreach (var match in matches)
        {
            match.Flags &= andMask;
            match.ResyncControllerFromFlags();
        }
    }

    /// <summary>Script_100_064 (0x64) - sets PosX/PosY/PosZ of every matched entity from pixel positions
    /// converted to 16.16 fixed-point (PosZ does not get the original's own <c>+1</c> bias: the DLL's convention is binary - 1, E19.h1b1, D-E19-59). Transform
    /// re-derivation onto the CasaEngine world position happens later, once per frame, in
    /// <see cref="WorldProxy"/>'s own per-frame pass - this handler only ever touches the logical
    /// fields, exactly like the original; E3.d's <see cref="EntityScriptProxy.PushLogicalPositionToRoot"/>
    /// (docs/plan-e3-collisions.md "DLL - propriete de la racine par frame" item 4) pushes it onto the
    /// root immediately instead, but only for a controller-driven entity - a no-op for every other
    /// match, keeping this handler's own behaviour exactly as before E3.d for them.</summary>
    private void SetEntitiesPosition(EntityScriptProxy entity, int searchType, int x, int y, int z)
    {
        var matches = EntitySearchService.GetMatchingEntitiesBySearchType(entity, searchType, _worldContext.SpawnedEntities, _worldContext.PlayerEntity);
        var position = (X: x << 16, Y: y << 16, Z: z << 16);

        foreach (var match in matches)
        {
            (match.PosX, match.PosY, match.PosZ) = position;
            match.PushLogicalPositionToRoot();
        }
    }

    /// <summary>Script_94_05E (0x5E) - <c>ForceZ</c> of every entity matched by v1's search = int16(v2 | v3 &lt;&lt; 8)
    /// &lt;&lt; 8 (so 0x0060 is 0.375 px per tick upward). Nothing matched, nothing written.</summary>
    private void SetEntitiesForceZ(EntityScriptProxy entity, int[] v)
    {
        var forceZ = ((short)(v[2] | (v[3] << 8))) << 8;
        foreach (var match in EntitySearchService.GetMatchingEntitiesBySearchType(entity, v[1], _worldContext.SpawnedEntities, _worldContext.PlayerEntity))
        {
            match.ForceZ = forceZ;
        }
    }

    /// <summary>
    /// Script_137_089 (0x89, E19.c1 T3): the reference is the FIRST entity found by v1's search, its position read BEFORE
    /// the second search (v2); every entity found by v2 gets the reference's position plus int16(v3 | v4 &lt;&lt; 8),
    /// int16(v5 | v6 &lt;&lt; 8) and int16(v7 | v8 &lt;&lt; 8) pixels on X, Y and Z, with no <c>+1</c> on Z (unlike 0x64). With no
    /// reference nothing moves. The write goes through the path of 0x64/0x65 (<c>PushLogicalPositionToRoot</c>, so
    /// <c>ClampToGround</c> then <c>Teleport</c>), which the original does not have: the E3.d deviation already taken for
    /// those two. Each search allocates a list, like the probes of 0x07; an allocation-free search is E19.m.
    /// </summary>
    private void SetEntitiesPositionFromReference(EntityScriptProxy entity, int[] v)
    {
        var references = EntitySearchService.GetMatchingEntitiesBySearchType(entity, v[1], _worldContext.SpawnedEntities, _worldContext.PlayerEntity);
        if (references.Count == 0)
        {
            return;
        }

        var reference = references[0];
        var x = reference.PosX + (((short)(v[3] | (v[4] << 8))) << 16);
        var y = reference.PosY + (((short)(v[5] | (v[6] << 8))) << 16);
        var z = reference.PosZ + (((short)(v[7] | (v[8] << 8))) << 16);

        foreach (var target in EntitySearchService.GetMatchingEntitiesBySearchType(entity, v[2], _worldContext.SpawnedEntities, _worldContext.PlayerEntity))
        {
            target.PosX = x;
            target.PosY = y;
            target.PosZ = z;
            target.PushLogicalPositionToRoot();
        }
    }

    /// <summary>Script_101_065 (0x65) - adds a raw 16.16 fixed-point offset to PosX/PosY/PosZ of every
    /// matched entity (note the original's little-endian byte order here is the mirror image of 0x64's -
    /// <c>v[2]|(v[3]&lt;&lt;8)</c> vs 0x64's <c>(v[3]&lt;&lt;8)|v[2]</c>, same value either way but ported
    /// verbatim for fidelity). Same E3.d root-push as 0x64 above - see that handler's own doc.</summary>
    private void AddEntitiesPositionOffset(EntityScriptProxy entity, int[] v)
    {
        var x = (v[2] | (v[3] << 8)) << 16;
        var y = (v[4] | (v[5] << 8)) << 16;
        var z = (v[6] | (v[7] << 8)) << 16;

        var matches = EntitySearchService.GetMatchingEntitiesBySearchType(entity, v[1], _worldContext.SpawnedEntities, _worldContext.PlayerEntity);

        foreach (var match in matches)
        {
            match.PosX += x;
            match.PosY += y;
            match.PosZ += z;
            match.PushLogicalPositionToRoot();
        }
    }

    /// <summary>Script_172_0AC (0xAC) - rewrites the shadow-size bits of the FIRST matched entity's
    /// <see cref="EntityScriptProxy.Flags"/> only (the original reads
    /// <c>g_matchingEntitiesBuffer[0]</c> unconditionally when <c>count != 0</c>, every other match is
    /// ignored). Actual shadow drawing stays unported (no shadow renderer yet) - this only reproduces the
    /// flag write, which is all following searches/reads of the shadow-size bits can observe.</summary>
    private void SetEntityShadowSize(EntityScriptProxy entity, int searchType, uint size)
    {
        var matches = EntitySearchService.GetMatchingEntitiesBySearchType(entity, searchType, _worldContext.SpawnedEntities, _worldContext.PlayerEntity);

        if (matches.Count != 0)
        {
            matches[0].Flags = EntityFlags.WithShadowSize(matches[0].Flags, size);
        }
    }

    /// <summary>Script_103_067 (0x67, E5.a) - retargets <see cref="IEntityWorldContext.EntityFollowedByCamera"/>
    /// to the FIRST entity matched by <c>v[1]</c>'s search type, or <c>null</c> when nothing matched
    /// (faithful - the original reads <c>g_matchingEntitiesBuffer[0]</c> unconditionally, which is
    /// <c>null</c>/unset on an empty search; no fallback to the player or to the previous target).</summary>
    private void CameraFollowEntity(EntityScriptProxy entity, int searchType)
    {
        var matches = EntitySearchService.GetMatchingEntitiesBySearchType(entity, searchType, _worldContext.SpawnedEntities, _worldContext.PlayerEntity);
        _worldContext.EntityFollowedByCamera = matches.Count != 0 ? matches[0] : null;
    }

    /// <summary>Script_105_069 (0x69, E5.a) - nulls <see cref="IEntityWorldContext.EntityFollowedByCamera"/>
    /// and imposes the camera's look-at position directly from <c>v[1..6]</c>, each axis packed as
    /// low+high bytes (<c>v[2n-1] | (v[2n] &lt;&lt; 8)</c>) exactly like <c>g_cameraLookAtX/Y/Z</c>'s own
    /// plain-pixel-int units (no fixed-point shift - see <see cref="IEntityWorldContext.SetForcedCameraLookAt"/>'s
    /// own doc).</summary>
    private void CameraForceLookAt(int[] v)
    {
        var x = v[1] | (v[2] << 8);
        var y = v[3] | (v[4] << 8);
        var z = v[5] | (v[6] << 8);
        _worldContext.SetForcedCameraLookAt(x, y, z);
    }

    /// <summary>0x57/0x58 (E19.l1): the relative signed jump the binary reads at <c>v[1 + 2d]</c> (low then high byte),
    /// <c>d</c> being an <see cref="EntityScriptProxy.AnimationDirection"/> (0 to 3). The delta is taken from the
    /// instruction's own start and there is never a fall-through to <c>pc + 9</c>. The <c>&amp; 3</c> is this port's bounds
    /// guard, absent from the binary; with <c>d</c> always 0 to 3 it never changes the result (E19.m8 M-26).</summary>
    private static int DirectionalJump(int[] v, int direction)
    {
        var index = 1 + 2 * (direction & 3);
        return (short)(v[index] | (v[index + 1] << 8));
    }

    /// <summary>0x3F (E19.l1): whether <paramref name="candidate"/> is Normal or Deactivated, not blocked, and rides
    /// <paramref name="logicEntity"/> (the comparison 0x3E makes for the hero).</summary>
    private static bool IsRidingTheLogicEntity(EntityScriptProxy? candidate, EntityScriptProxy logicEntity)
        => candidate != null
           && candidate.Status.IsActive()
           && candidate.BlockedByEntity == null
           && ReferenceEquals(candidate.RidingEntity, logicEntity.LogicContextEntity);

    /// <summary>Script_55_037 (0x37 Wait) - suspends (returns 0) until <c>v[1]</c> frames have elapsed
    /// since this same instruction was first reached, tracked in Parameters[1]/[2] the same way the
    /// original keys re-entrancy off CodeIndex.</summary>
    private static int Wait(int[] v, EventProgramState state)
    {
        if (state.Parameters[1] != state.CodeIndex)
        {
            state.Parameters[1] = state.CodeIndex;
            state.Parameters[2] = 0;
            return 0;
        }

        var counter = state.Parameters[2];
        state.Parameters[2] = counter + 1;

        return counter >= v[1] ? 2 : 0;
    }

    // Tile size the whole walk/detour port converts px<->grid-cell with (StaticVariables.MapTileWidth/
    // Height - same constants CellsCollisionField/ScriptedMotion already duplicate for the
    // same reason, see either class' own doc).
    private const int TileWidthPx = 24;
    private const int TileHeightPx = 16;

    /// <summary>Margin (E4.d decision D5) added past the original's own distance threshold when the
    /// navigation detour projects its destination cell - one full tile, so the projected point clears
    /// the CURRENT cell in either axis rather than landing right on its own boundary (which could
    /// resolve, after px-&gt;cell clamping, back to the very cell the entity is already standing in).
    /// <see cref="TileWidthPx"/> (the larger of the two tile axes) is used uniformly for both X and Y -
    /// the original's own threshold test itself is a single scalar applied identically to both axes
    /// (Script_30_01E's <c>threshold &lt;= dx || threshold &lt;= dy</c>), so the margin follows the same
    /// shape.</summary>
    private const int WalkDetourMarginPx = TileWidthPx;

    /// <summary>Arrival radius (E4.d decision D5) the navigation detour advances
    /// <see cref="NavigationPath.CurrentPointIndex"/> at - half the SHORTER tile axis, so a waypoint
    /// counts as "reached" well before the entity could overshoot past its own cell into the next
    /// one.</summary>
    private const float WalkDetourArrivalRadiusPx = TileHeightPx / 2f;

    /// <summary>Reused across every detour this runner engages (never per-tick - see
    /// <see cref="TryEngageDetour"/>'s own call site) - default query (no diagonal-corner-cutting,
    /// <see cref="NavigationLayerMask.All"/>): E4.a's own navigation layer only encodes universal walls
    /// (M = 0x40, no per-entity class/layer split - see that tranche's own "Réalisé" note), so no
    /// per-entity query customization is needed here.</summary>
    private readonly NavigationQuery _walkDetourQuery = new();

    /// <summary>
    /// Shared core of Script_30_01E (0x1E "Walk") and Script_31_01F (0x1F "Walk with collision") -
    /// EntityEventHandlers.cs:793-829, port kept bit-for-bit: packs a re-entry <paramref name="v"/>-based
    /// signature into <c>state.Parameters[1]</c>, memorizes the walk's own start position into
    /// <c>Parameters[2..3]</c> on the FIRST call for this signature (suspending, return 0), then on every
    /// later call compares the CURRENT position against that memorized start: <c>threshold &lt;= |ΔX|&gt;&gt;16
    /// || threshold &lt;= |ΔY|&gt;&gt;16</c> (both an inclusive test AND a truncating, not rounding, pixel
    /// shift - ported exactly) ends the walk (return 3), otherwise it keeps suspending (return 0).
    /// <paramref name="allowDetour"/> (true for 0x1E, false for 0x1F - D5) additionally drives
    /// <see cref="UpdateWalkDetour"/> while still suspended - see that method's own doc for the E4.d
    /// navigation extension. <see cref="EntityScriptProxy.WalkDetourPath"/>/
    /// <see cref="EntityScriptProxy.WalkDetourAttempted"/> are reset on every fresh occurrence
    /// (signature change) AND on completion, so a LATER 0x1E/0x1F on the same entity always starts clean.
    /// </summary>
    private int Walk(EntityScriptProxy entity, int[] v, EventProgramState state, bool allowDetour)
    {
        var signature = (v[2] << 16) | (v[1] << 8) | v[0];

        if (state.Parameters[1] != signature)
        {
            state.Parameters[1] = signature;
            (state.Parameters[2], state.Parameters[3]) = BeginWalk(entity);
            return 0;
        }

        var threshold = (v[2] << 8) | v[1];
        return ReachedWalkDistance(entity, (state.Parameters[2], state.Parameters[3]), threshold, allowDetour) ? 3 : 0;
    }

    private static (int X, int Y) BeginWalk(EntityScriptProxy entity)
    {
        var start = (entity.PosX, entity.PosY);
        ResetWalkDetour(entity);
        return start;
    }

    private static void ResetWalkDetour(EntityScriptProxy entity)
    {
        entity.WalkDetourPath = null;
        entity.WalkDetourAttempted = false;
    }

    private bool ReachedWalkDistance(EntityScriptProxy entity, (int X, int Y) start, int threshold, bool allowDetour)
    {
        var dx = start.X - entity.PosX;
        var dy = start.Y - entity.PosY;

        if (dx < 0)
        {
            dx = -dx;
        }

        if (dy < 0)
        {
            dy = -dy;
        }

        dx >>= 16;
        dy >>= 16;

        if (threshold <= dx || threshold <= dy)
        {
            ResetWalkDetour(entity);
            return true;
        }

        if (allowDetour)
        {
            UpdateWalkDetour(entity, start, threshold);
        }

        return false;
    }

    /// <summary>
    /// The Z wait of <c>0x20</c> (<c>0x8003D9BC</c>, E19.h1 H1-1; dispatched by 0x20 itself since E19.h1b2 and shared with 0x21): the first
    /// call at a pc (the key is <c>CodeIndex</c>, in <c>Parameters[1]</c>) memorises the pc and the entity's PosZ
    /// (<c>Parameters[2]</c>) and returns 0. Later calls return 3 once <c>|PosZ - memo| &gt;&gt; 16</c> reaches
    /// <c>v1 | v2 &lt;&lt; 8</c>, else 0. A difference, so no PosZ convention is involved. Reads nothing else.
    /// </summary>
    private static int WaitZDistance(EntityScriptProxy entity, int[] v, EventProgramState state)
    {
        if (state.Parameters[1] != state.CodeIndex)
        {
            state.Parameters[1] = state.CodeIndex;
            state.Parameters[2] = entity.PosZ;
            return 0;
        }

        var distance = state.Parameters[2] - entity.PosZ;
        if (distance < 0)
        {
            distance = -distance;
        }

        return (distance >> 16) >= ((v[1] & 0xFF) | ((v[2] & 0xFF) << 8)) ? 3 : 0;
    }

    /// <summary>
    /// The height wait of <c>0x22</c> (<c>0x8003DA70</c>, E19.h1b2 H1B2-R1; <c>0x23</c> calls it first), PER THE BINARY. The first call at a pc (the key is
    /// <c>CodeIndex</c>, in <c>Parameters[1]</c>) memorises the target (<c>Parameters[2]</c>) and returns 0 without testing anything. The binary's target is the
    /// record's <c>Height</c> byte shifted left by 19, compared with a <c>PosZ</c> that carries a +1 on every position (rest, spawn, landing: <c>T + 1</c>);
    /// in the DLL's frame (ADR-0026, <c>PosZ_dll = PosZ_b - 1</c>) the same comparison is with <c>(Height &lt;&lt; 19) - 1</c> (E19.h1b3, D-E19-94, D-E19-98,
    /// ADR-0041 of the parent). The one exception is an entity with a controller whose shifted target is 2^24 or more: the controller's root is a float32 in
    /// pixels, which holds no odd value from 256 px, so the shifted target would be unreachable (the ball would rise for ever) and the literal one is kept
    /// (the call count of the binary is the same there, the ascent being aligned). Later calls return 1 when <c>PosZ</c> equals the target exactly, else bring
    /// <c>ForceZ</c> back to the gap only when it overshoots in the direction of the gap (it never creates or reverses a force: an entity at rest or moving away
    /// waits for ever, as in the binary) and return 0. An entity with no record (the hero, a bare proxy of a test; no site in the corpus, the binary
    /// prints an error and reads a null record) logs one warning and ends the wait at once.
    /// </summary>
    private int WaitHeightTarget(EntityScriptProxy entity, EventProgramState state)
    {
        if (state.Parameters[1] != state.CodeIndex)
        {
            if (entity.RecordHeight is not { } height)
            {
                if (!_loggedRecordlessHeightWait)
                {
                    _loggedRecordlessHeightWait = true;
                    Logs.WriteWarning("EventProgramRunner: Opcode 0x22 without an entity record: the wait ends.");
                }

                return 1;
            }

            state.Parameters[1] = state.CodeIndex;
            var literalTarget = height << 19;
            var memo = literalTarget - 1;
            if (entity.Controller != null && memo >= 1 << 24)
            {
                memo = literalTarget;
            }

            state.Parameters[2] = memo;
            return 0;
        }

        var target = state.Parameters[2];
        if (entity.PosZ == target)
        {
            return 1;
        }

        var gap = target - entity.PosZ;
        if (gap > 0)
        {
            if (gap < entity.ForceZ)
            {
                entity.ForceZ = gap;
            }
        }
        else if (entity.ForceZ < gap)
        {
            entity.ForceZ = gap;
        }

        return 0;
    }

    private bool _loggedRecordlessHeightWait;

    /// <summary>
    /// Script_28_01C (0x1C, E19.c1 T4), exactly as <c>0x8003D7FC</c>: waits until the entity's animation ended v1 times. The
    /// first call at a pc (the key is <c>CodeIndex</c>, in <c>Parameters[1]</c>) memorises the pc, zeroes the count
    /// (<c>Parameters[2]</c>) and <see cref="EntityScriptProxy.AnimCompleteCounter"/>, and suspends; it does NOT clear the
    /// Hold flag. Later calls count one end per call: when the Hold flag
    /// (<see cref="EntityScriptProxy.ForceResetAnimationFlag"/>) is set, <c>CurrentAnimationId</c> becomes
    /// <c>~TargetAnimationId</c> (the next sync restarts the animation, and clears the flag) and the count goes up by one;
    /// otherwise, when the counter is nonzero, the count goes up by one. In both cases the counter is zeroed (a counter of 3
    /// counts once, not three times). The call ends (size 2) once count &gt;= v1, so v1 = 0 ends on the second call. The
    /// handler never clears the Hold flag itself. E19.c2 adds a guard that changes nothing at 0 or 1 logic tick per frame: the
    /// Hold flag is invisible while a switch tick is reserved (<see cref="EntityScriptProxy.AnimationSwitchTicksReserved"/>)
    /// or while a Hold end already counted waits for its switch (<see cref="EntityScriptProxy.HoldCountedAwaitingSwitch"/>,
    /// set here, cleared by the switch), so a catch-up frame never counts one end twice.
    /// </summary>
    private static int RepeatAnimation(EntityScriptProxy entity, int[] v, EventProgramState state)
    {
        if (state.Parameters[1] != state.CodeIndex)
        {
            state.Parameters[1] = state.CodeIndex;
            state.Parameters[2] = 0;
            entity.AnimCompleteCounter = 0;
            return 0;
        }

        // E19.c2 guard (docs/plan-e19-opcodes.md §1.2f), a no-op at 0 or 1 tick per frame: under catch-up several calls of this
        // handler can run before the sync of the frame switches the animation, while in the binary every tick has its own
        // UpdateAnimation. The Hold flag is therefore invisible while a tick of switch is reserved and not yet performed (the
        // binary's UpdateAnimation of that tick has already switched and cleared the flag), and while a Hold end this handler
        // already counted waits for the switch it asked for (it would be counted once per call).
        var holdVisible = entity.ForceResetAnimationFlag != 0
            && entity.AnimationSwitchTicksReserved == 0
            && !entity.HoldCountedAwaitingSwitch;

        if (holdVisible)
        {
            entity.CurrentAnimationId = ~entity.TargetAnimationId;
            entity.SpawnAnimationActive = false; // E19.d2c1 R2: a relaunch is an ordinary switch, never excluded.
            entity.HoldCountedAwaitingSwitch = true;
            state.Parameters[2]++;
            entity.AnimCompleteCounter = 0;
        }
        else if (entity.AnimCompleteCounter != 0)
        {
            state.Parameters[2]++;
            entity.AnimCompleteCounter = 0;
        }

        return state.Parameters[2] >= v[1] ? 2 : 0;
    }

    /// <summary>
    /// Script_11_00B (0x0B, E19.c1 T3), the sibling of <see cref="Walk"/> that leaves 0x1E/0x1F untouched. It acts on the
    /// logic entity and writes <c>TargetAnimationId</c> = v1 on EVERY call, before anything else (the binary does, so a
    /// Target reset between two calls comes back). The first call at a pc (the key is <c>CodeIndex</c>, in
    /// <c>Parameters[1]</c>) memorises PosX/PosY and suspends; later calls end (size 4) as soon as the entity moved r pixels
    /// along X or Y, r = v2 | v3 &lt;&lt; 8 (an inclusive test on the truncated pixel distance, as in <see cref="Walk"/>),
    /// else suspend. It never writes the direction, never reads <c>ForceAdjusted</c> and has no exit on a blocked walk: a
    /// block that never ends is fixed at the root (D-E19-6). The navigation detour of 0x1E (E4.d) is reused as is.
    /// </summary>
    private int WalkUntilBeyondRadius(EntityScriptProxy entity, int[] v, EventProgramState state)
    {
        entity.TargetAnimationId = (uint)v[1];

        if (state.Parameters[1] != state.CodeIndex)
        {
            state.Parameters[1] = state.CodeIndex;
            state.Parameters[2] = entity.PosX;
            state.Parameters[3] = entity.PosY;
            entity.WalkDetourPath = null;
            entity.WalkDetourAttempted = false;
            return 0;
        }

        var dx = Math.Abs(state.Parameters[2] - entity.PosX) >> 16;
        var dy = Math.Abs(state.Parameters[3] - entity.PosY) >> 16;
        var radius = (v[3] << 8) | v[2];

        if (radius <= dx || radius <= dy)
        {
            entity.WalkDetourPath = null;
            entity.WalkDetourAttempted = false;
            return 4;
        }

        UpdateWalkDetour(entity, (state.Parameters[2], state.Parameters[3]), radius);
        return 0;
    }

    /// <summary>
    /// E4.d navigation detour (decision D5, docs/plan-e4-deplacement-scripte.md): default is to do
    /// NOTHING (free walk continues, identical to the original) - only engages when this frame's
    /// <see cref="EntityScriptProxy.ForceAdjusted"/> is nonzero (the last completed sub-step's own
    /// movement was curtailed - see that field's own doc) AND a navigation grid is available
    /// (<see cref="IEntityWorldContext.NavigationGrid"/>, null in degraded mode - see
    /// <see cref="TryEngageDetour"/>'s own doc for what happens when <c>TryFindPath</c> itself fails).
    /// Once a detour path exists and has not finished, <see cref="AdvanceDetourWaypoint"/> re-derives
    /// <see cref="EntityScriptProxy.TargetDirection"/> toward the CURRENT waypoint every tick, so
    /// the entity visibly walks around the obstacle instead of pushing into it - the 0x1E/0x1F walk
    /// itself still only ends via <see cref="Walk"/>'s own ORIGINAL distance test (this method never
    /// returns a "completed" signal of its own). Once <c>WalkDetourPath.IsFinished</c>,
    /// <see cref="TargetDirection"/> is simply left at its last derived value (documented écart, D5) -
    /// nothing here re-engages a SECOND detour for the same occurrence (see
    /// <see cref="EntityScriptProxy.WalkDetourAttempted"/>'s own doc on why one attempt per
    /// occurrence is deliberate, not merely an optimization).
    /// </summary>
    private void UpdateWalkDetour(EntityScriptProxy entity, (int X, int Y) startPosition, int thresholdPx)
    {
        var grid = _worldContext.NavigationGrid;

        // E19.d2b B4 (D-E19-30, D-E19-35): the detour is for a contact of the cells (D-E19-6). A walk that an ENTITY blocks (the controller names it in
        // XCollisionEntity) waits, as the original: 0x0B (0x8003D468) and 0x1E (0x8003D8D8) never read ForceAdjusted, and no detour is attempted or latched.
        if (entity.WalkDetourPath == null && !entity.WalkDetourAttempted && grid != null && entity.ForceAdjusted != 0
            && entity.XCollisionEntity == null)
        {
            TryEngageDetour(entity, startPosition, grid, thresholdPx);
        }

        if (entity.WalkDetourPath != null && !entity.WalkDetourPath.IsFinished)
        {
            AdvanceDetourWaypoint(entity);
        }
    }

    /// <summary>
    /// One-shot detour engagement (see <see cref="EntityScriptProxy.WalkDetourAttempted"/>'s own
    /// doc on why this never runs twice for the same 0x1E occurrence): destination = the walk's own
    /// MEMORIZED start position (NOT the entity's current position) offset
    /// by <c>(sign(OffsetXList[TargetDirection]), sign(OffsetYList[TargetDirection])) *
    /// (thresholdPx + WalkDetourMarginPx)</c> - i.e. projected past where the ORIGINAL walk was always
    /// heading anyway, exactly <see cref="WalkDetourMarginPx"/> beyond the distance that would have ended
    /// it cleanly. Both the entity's current position and that destination are converted px-&gt;cell the
    /// same clamped way <see cref="CellsCollisionField"/> does (24x16, clamped to the grid bounds -
    /// see that class' own doc), then <c>NavigationGrid2D.TryFindPath</c> runs ONCE, from cell-center to
    /// cell-center. On failure (no path exists, e.g. a fully enclosed wall) <see cref="EntityScriptProxy.WalkDetourPath"/>
    /// stays null - D5's own "no detour (keep pushing, original behavior)" - and
    /// <see cref="EntityScriptProxy.WalkDetourAttempted"/> still latches true, so this occurrence
    /// never retries (matching "keep pushing" for its own remaining duration, not just this one tick).
    /// </summary>
    private void TryEngageDetour(EntityScriptProxy entity, (int X, int Y) startPosition, NavigationGrid2D grid, int thresholdPx)
    {
        entity.WalkDetourAttempted = true;

        var dirIndex = (int)entity.TargetDirection;
        var offsetX = dirIndex >= 0 && dirIndex < AnimationTables.OffsetXList.Length ? AnimationTables.OffsetXList[dirIndex] : (short)0;
        var offsetY = dirIndex >= 0 && dirIndex < AnimationTables.OffsetYList.Length ? AnimationTables.OffsetYList[dirIndex] : (short)0;
        var signX = Math.Sign((int)offsetX);
        var signY = Math.Sign((int)offsetY);

        var reachPx = thresholdPx + WalkDetourMarginPx;
        var destPxX = (startPosition.X >> 16) + signX * reachPx;
        var destPxY = (startPosition.Y >> 16) + signY * reachPx;

        var (startCellX, startCellY) = ToCell(grid, entity.PosX >> 16, entity.PosY >> 16);
        var (destCellX, destCellY) = ToCell(grid, destPxX, destPxY);

        var start = grid.GetWorldPosition(startCellX, startCellY);
        var goal = grid.GetWorldPosition(destCellX, destCellY);

        if (grid.TryFindPath(start, goal, _walkDetourQuery, out var path))
        {
            entity.WalkDetourPath = path;
        }
    }

    /// <summary>px-&gt;cell conversion (E4.d decision E4-2), same clamped shape
    /// <see cref="CellsCollisionField"/>'s own ground sampling uses (that class' own doc,
    /// "cell = (x / 24, y / 16), clamped to [0, width-1] x [0, height-1]").</summary>
    private static (int X, int Y) ToCell(NavigationGrid2D grid, int px, int py)
        => (Math.Clamp(px / TileWidthPx, 0, grid.Width - 1), Math.Clamp(py / TileHeightPx, 0, grid.Height - 1));

    /// <summary>
    /// Re-derives <see cref="EntityScriptProxy.TargetDirection"/> toward the CURRENT waypoint of an
    /// active detour (E4.d decision D5) every tick this is called, via the SAME
    /// <see cref="ScriptHelper.GetDirectionToTarget"/> 0x27 already uses (raw 16.16 deltas). The waypoint
    /// (a <see cref="NavigationGrid2D"/> "grid world" point, cell size 1 - <c>X = cellX + 0.5</c>,
    /// <c>Z = cellY + 0.5</c>, Y-logical mapped onto grid Z per E4-2) converts back to its own cell-center
    /// pixel position (<c>cx*24+12</c>, <c>cy*16+8</c>) before the delta is taken. Advances
    /// <see cref="NavigationPath.CurrentPointIndex"/> once the entity is within
    /// <see cref="WalkDetourArrivalRadiusPx"/> of the current waypoint; if that advance finishes the path,
    /// this leaves <see cref="EntityScriptProxy.TargetDirection"/> at whatever it last resolved to
    /// (documented écart, D5) rather than re-deriving toward a waypoint that no longer exists.
    /// </summary>
    private static void AdvanceDetourWaypoint(EntityScriptProxy entity)
    {
        var path = entity.WalkDetourPath!;
        var waypoint = path.Points[path.CurrentPointIndex];
        var waypointPxX = (int)MathF.Floor(waypoint.X) * TileWidthPx + TileWidthPx / 2;
        var waypointPxY = (int)MathF.Floor(waypoint.Z) * TileHeightPx + TileHeightPx / 2;

        var dx = (waypointPxX << 16) - entity.PosX;
        var dy = (waypointPxY << 16) - entity.PosY;

        var deltaXPx = dx / 65536f;
        var deltaYPx = dy / 65536f;

        if (deltaXPx * deltaXPx + deltaYPx * deltaYPx <= WalkDetourArrivalRadiusPx * WalkDetourArrivalRadiusPx)
        {
            path.CurrentPointIndex++;

            if (path.IsFinished)
            {
                return;
            }

            waypoint = path.Points[path.CurrentPointIndex];
            waypointPxX = (int)MathF.Floor(waypoint.X) * TileWidthPx + TileWidthPx / 2;
            waypointPxY = (int)MathF.Floor(waypoint.Z) * TileHeightPx + TileHeightPx / 2;
            dx = (waypointPxX << 16) - entity.PosX;
            dy = (waypointPxY << 16) - entity.PosY;
        }

        entity.TargetDirection = ScriptHelper.GetDirectionToTarget(dx, dy);
    }

    private static int SignExtend16(int value) => (short)value;

    /// <summary>
    /// Unknown/unimplemented-opcode policy (V1 deviation from the original, which has a real handler
    /// for every byte 0x00-0xC4 plus 0xFF): advance by the ported size table
    /// (<see cref="EventOpcodeSizeTable.Entries"/>) with one log per opcode value. An opcode with no
    /// known size (or a listed size &lt;= 0 - see that table's own doc on its debug/not-implemented
    /// entries) cannot be safely skipped, so it terminates this script call instead (treated as 0xFF).
    /// </summary>
    private int UnknownOpcode(int command, EventProgramState state)
    {
        if (!EventOpcodeSizeTable.Entries.TryGetValue((byte)command, out var entry) || entry.Size <= 0)
        {
            _lastDispatchKind = EventTraceKind.UnknownNoSizeTerminated;

            if (_loggedUnknownOpcodes.Add(command))
            {
                Logs.WriteWarning(
                    $"EventProgramRunner: opcode 0x{command:x2} has no known size; terminating "
                    + "this script call (V1 deviation).");
            }

            return 0;
        }

        _lastDispatchKind = EventTraceKind.UnknownSkipped;

        if (_loggedUnknownOpcodes.Add(command))
        {
            Logs.WriteWarning(
                $"EventProgramRunner: opcode 0x{command:x2} ('{entry.Name}') not implemented; "
                + $"skipping by its known size ({entry.Size}) (V1 deviation).");
        }

        return entry.Size;
    }

    /// <summary>
    /// HandleMapTriggerCommand (0x80034108) behind opcode 0x82. Id 0 gives nothing; 0x45-0x48 add 1, 5, 10 and 30 gold; 0x4F raises
    /// FalconTemp by one up to 50 and sets G1450; 0x53 is the life vessel (<see cref="UseLifeVessel"/>, E19.g G3d); 0x50 is the magic seed
    /// (<see cref="Alundra.Items.ItemEffects.MagicSeed"/>, E20.e0d: the one body of its three entries); the other
    /// 0x51, 0x52 and 0x54-0x56 are the hero's magic and life functions (degraded: answers "given", writes nothing - O-E19-39); every other id
    /// gives one item unless the maximum is reached, the answer being
    /// <c>count before &lt; AddOneItemIfUnlocked(id)</c>. Without item tables that last branch is degraded (answers 0).
    /// </summary>
    private bool HandleMapTriggerCommand(int id)
    {
        switch (id)
        {
            case 0:
                return false;

            case 0x45:
            case 0x46:
            case 0x47:
            case 0x48:
                PlayerManager.AddMoney(_gameState, id switch { 0x45 => 1, 0x46 => 5, 0x47 => 10, _ => 30 });
                return true;

            case 0x4F:
            {
                var stats = _gameState.PlayerStats;
                stats.FalconTemp = (short)Math.Min(stats.FalconTemp + 1, 50);
                _gameState.AddFlag(1450, 1u << (1450 & 31));
                return true;
            }

            case 0x53:
                UseLifeVessel();
                return true;

            case 0x50:
                Alundra.Items.ItemEffects.MagicSeed(_worldContext, _gameState, _worldContext.PlayerEntity);
                return true;

            case >= 0x51 and <= 0x56:
                LogDegradedOpcodeOnce(0x82, "HandleMapTriggerCommand", "hero life, magic and effects");
                return true;
        }

        if (_worldContext.ItemTables is not { } tables)
        {
            LogDegradedOpcodeOnce(0x82, "HandleMapTriggerCommand", "item tables");
            return false;
        }

        var before = PlayerManager.GetNumberOfItem(_gameState, id);
        return before < PlayerManager.AddOneItemIfUnlocked(_gameState, tables, id);
    }

    /// <summary>
    /// The life vessel, sub-case 0x53 of opcode 0x82 (<c>IncreaseHpMaxAndCreateEffect 0x800333AC</c>, E19.g G3d, parent ADR-0048), in the binary's order: the life, the sound at once, then the
    /// effects. The life is the hero's stats raised through their setters (maximum + 1, capped at 50, then the life filled to the raised value). The effects are queued on the effect stage with the
    /// hero position read now; without a stage or without a hero they are skipped (the life and the sound are still done), degraded with a key of its own (0x182, apart from 0x82's).
    /// </summary>
    private void UseLifeVessel()
    {
        PlayerManager.IncreaseHpMaxAndFill(_gameState, _worldContext.PlayerEntity);
        _worldContext.SoundPlayer?.PlaySfx(NativeEffects.LifeVesselSfx);

        if (_worldContext.EffectStage is { } stage && _worldContext.PlayerEntity is { } hero)
        {
            var (heroX, heroY, heroZ) = (hero.PosX, hero.PosY, hero.PosZ);
            stage.Emit(reservoir => NativeEffects.CreateLifeVesselEffects(reservoir, heroX, heroY, heroZ));
            return;
        }

        _lastDispatchKind = EventTraceKind.Degraded;

        // 0x182 = 0x82 with a high marker bit: a key of its own in the once-per-opcode set, apart from the degradations of the other 0x82 sub-cases.
        if (_loggedDegradedOpcodes.Add(0x182))
        {
            Logs.WriteDebug(
                "EventProgramRunner: opcode 0x82 sub-case 0x53 (life vessel) has no effect stage or no hero "
                + "- life and sound done, effects skipped.");
        }
    }

    /// <summary>Opcode 0xA4 with a palette bank above 0 (O-E19-43): the mask is applied, the palette cycle is not.</summary>
    private void LogDegradedPaletteCycleOnce()
    {
        _lastDispatchKind = EventTraceKind.Degraded;

        // 0x1A4 = 0xA4 with a high marker bit: a key of its own in the once-per-opcode set, apart from the
        // "no backdrops" degradation of the same opcode.
        if (_loggedDegradedOpcodes.Add(0x1A4))
        {
            Logs.WriteDebug(
                "EventProgramRunner: opcode 0xa4 (BackgroundLayerMask) palette bank above 0 "
                + "(palette cycle not ported, O-E19-43) - mask applied, cycle skipped.");
        }
    }

    private void LogDegradedOpcodeOnce(int opcode, string name, string missingSystem)
    {
        _lastDispatchKind = EventTraceKind.Degraded;

        if (_loggedDegradedOpcodes.Add(opcode))
        {
            Logs.WriteDebug(
                $"EventProgramRunner: opcode 0x{opcode:x2} ({name}) not implemented "
                + $"({missingSystem} not ported yet) - degraded no-op, advancing by its size.");
        }
    }

    /// <summary>
    /// Degraded fallback for the three cell-mutation opcodes (0x54/0x55/0x85, E7.a,
    /// docs/plan-e7-mutation-tuiles.md) when this world's <see cref="IEntityWorldContext.CellMutator"/> is
    /// null - same shape as <see cref="LogDegradedOpcodeOnce"/> (once per opcode value, trace kind
    /// <see cref="EventTraceKind.Degraded"/>, caller still advances by the instruction's own size), but a
    /// dedicated WARNING (not <see cref="Logs.WriteDebug"/>) since a missing cell store is a world-setup
    /// gap, not an unported subsystem like 0xBD's sound system.
    /// </summary>
    private void LogDegradedCellOpcodeOnce(int opcode, string name)
    {
        _lastDispatchKind = EventTraceKind.Degraded;

        if (_loggedDegradedOpcodes.Add(opcode))
        {
            Logs.WriteWarning(
                $"EventProgramRunner: opcode 0x{opcode:x2} ({name}) has no CellMutator installed "
                + "for this world - degraded no-op, advancing by its size.");
        }
    }

    /// <summary>
    /// Degraded fallback for opcode 0x3B (Check player in area, D-E7-10, docs/plan-e7-mutation-tuiles.md,
    /// slice E7.c) when this world spawned no <see cref="IEntityWorldContext.PlayerEntity"/> - same
    /// "nothing to search" shape every other player-dependent path in this runner already falls back to
    /// (e.g. case 0x27's FacePlayer), but reported as <see cref="EventTraceKind.Degraded"/> with a
    /// dedicated WARNING (not <see cref="Logs.WriteDebug"/>), same convention as
    /// <see cref="LogDegradedCellOpcodeOnce"/>: a world with no player is a setup gap, not an unported
    /// subsystem.
    /// </summary>
    private void LogDegradedNoPlayerOpcodeOnce(int opcode, string name)
    {
        _lastDispatchKind = EventTraceKind.Degraded;

        if (_loggedDegradedOpcodes.Add(opcode))
        {
            Logs.WriteWarning(
                $"EventProgramRunner: opcode 0x{opcode:x2} ({name}) has no PlayerEntity spawned "
                + "for this world - degraded no-op (what it writes, if anything, is in its own case), advancing by its size.");
        }
    }

    /// <summary>
    /// Degraded fallback for opcode 0x2F's two unported pad snapshots (D-E7-9, docs/plan-e7-mutation-
    /// tuiles.md, slice E7.c): mode 2 (ButtonsReleased) and every other value (the original's own default
    /// arm, ButtonsJustPressedByInterval) have no field behind them on <see cref="PadState"/> -
    /// this degrades (Result = 0, once-logged warning) rather than throwing, since this runs on the
    /// production dispatch path and every real map-389 0x2F site is mode 0 (unreached in practice).
    /// </summary>
    private void LogDegradedPadSnapshotOnce(int mode)
    {
        _lastDispatchKind = EventTraceKind.Degraded;

        if (_loggedDegradedOpcodes.Add(0x2F))
        {
            Logs.WriteWarning(
                $"EventProgramRunner: opcode 0x2F (CheckPadButtons) snapshot mode {mode} "
                + "(ButtonsReleased/ButtonsJustPressedByInterval) is not backed by PadState - "
                + "degraded no-op (Result = 0).");
        }
    }

    /// <summary>Script_7_007 (0x07 CheckEntityInArea) - true if AT LEAST ONE entity matched by
    /// <c>v[1]</c>'s search type has <see cref="EntityScriptProxy.TileX"/>/
    /// <see cref="EntityScriptProxy.TileY"/>/<see cref="EntityScriptProxy.TileZ"/> inside
    /// the inclusive box <c>v[2]..v[7]</c> (xmin,xmax,ymin,ymax,zmin,zmax). See the 0x07 case's own doc
    /// on <see cref="Dispatch"/> for the one order-of-iteration deviation from the original.</summary>
    private bool EntityInArea(EntityScriptProxy entity, int[] v)
    {
        var xmin = v[2];
        var xmax = v[3];
        var ymin = v[4];
        var ymax = v[5];
        var zmin = v[6];
        var zmax = v[7];

        var matches = EntitySearchService.GetMatchingEntitiesBySearchType(entity, v[1], _worldContext.SpawnedEntities, _worldContext.PlayerEntity);

        foreach (var match in matches)
        {
            if (IsInTileBox(match, xmin, xmax, ymin, ymax, zmin, zmax))
            {
                return true;
            }
        }

        return false;
    }

    private static bool IsInTileBox(EntityScriptProxy entity, int xmin, int xmax, int ymin, int ymax, int zmin, int zmax) =>
        entity.TileX >= xmin && entity.TileX <= xmax
        && entity.TileY >= ymin && entity.TileY <= ymax
        && entity.TileZ >= zmin && entity.TileZ <= zmax;

    /// <summary>Script_173_0AD (0xAD CheckEntityInAabb) - see the 0xAD case's own doc on
    /// <see cref="Dispatch"/> for the three binary-vs-decompilation disagreements this corrects
    /// (D-E16-27). Both searches use raw fixed-point <see cref="EntityScriptProxy.PosX"/>/PosY/PosZ
    /// (NOT the tile-quantized TileX/TileY/TileZ 0x07/0x3B use), matching the original's own field
    /// reads (EntityScriptProxy.cs:134-136).</summary>
    private int CheckEntityInAabb(EntityScriptProxy entity, int[] v, EventProgramState state)
    {
        state.Result = 0;

        var baseMatches = EntitySearchService.GetMatchingEntitiesBySearchType(entity, v[1], _worldContext.SpawnedEntities, _worldContext.PlayerEntity);
        if (baseMatches.Count == 0)
        {
            return 9;
        }

        var baseX = baseMatches[0].PosX;
        var baseY = baseMatches[0].PosY;
        var baseZ = baseMatches[0].PosZ;

        // v[3]/v[4]/v[5] are SIGNED bytes in the binary; FillDataFromCommand zero-extends every operand,
        // so the signedness must be recovered explicitly here (unlike v[6]/v[7]/v[8], which stay unsigned).
        var dx0 = (sbyte)v[3];
        var dy0 = (sbyte)v[4];
        var dz0 = (sbyte)v[5];
        var dx1 = v[6];
        var dy1 = v[7];
        var dz1 = v[8];

        var minX = baseX + ((dx0 * 3) << 19);
        var minY = baseY + (dy0 << 20);
        var minZ = baseZ + (dz0 << 20);
        var maxX = minX + ((dx1 * 3) << 19);
        var maxY = minY + (dy1 << 20);
        var maxZ = minZ + (dz1 << 20);

        var candidates = EntitySearchService.GetMatchingEntitiesBySearchType(entity, v[2], _worldContext.SpawnedEntities, _worldContext.PlayerEntity);
        if (candidates.Count == 0)
        {
            return 9;
        }

        foreach (var candidate in candidates)
        {
            if (candidate.PosX >= minX && candidate.PosX <= maxX
                && candidate.PosY >= minY && candidate.PosY <= maxY
                && candidate.PosZ >= minZ && candidate.PosZ <= maxZ)
            {
                state.Result = 1;
                break;
            }
        }

        return 9;
    }

    private readonly HashSet<int> _loggedOutOfRangeMapIndexes = new();

    /// <summary>Script_SetSaveMapIdToInternalMapIndex_038 (0x38) - see the 0x38 case's own doc on
    /// <see cref="Dispatch"/>. <see cref="GameState.MapIdToInternalMapIndexTable"/> is sized 500
    /// (the original's own <c>ushort[500]</c>, SaveData.cs:18) but the packed index <c>v2&lt;&lt;8|v1</c>
    /// spans a full byte pair (0..65535) - out of range on real map-389 data (indices observed stay under
    /// 60), guarded here (logged once per offending index) rather than trusting every possible operand
    /// byte pair the way the original's raw array write implicitly would.</summary>
    private void SetSaveMapIdToInternalMapIndex(int index, int map)
    {
        var table = _gameState.MapIdToInternalMapIndexTable;

        if (index < 0 || index >= table.Length)
        {
            if (_loggedOutOfRangeMapIndexes.Add(index))
            {
                Logs.WriteWarning(
                    $"EventProgramRunner: opcode 0x38 SetSaveMapIdToInternalMapIndex({index}) - "
                    + $"index out of range (table size {table.Length}); write skipped (V1 deviation).");
            }

            return;
        }

        table[index] = (ushort)map;
    }

    /// <summary>Shared shape of Script_90_05A (Turn entity) / Script_91_05B (Turn entity with anim) - for
    /// every entity matched by <paramref name="searchType"/>, resolves and writes
    /// <see cref="EntityScriptProxy.TargetDirection"/> via <see cref="ResolveDirectionFromParam"/>,
    /// and, when <paramref name="animationId"/> is non-null (0x5B only), also writes
    /// <see cref="EntityScriptProxy.TargetAnimationId"/> first (matching the original's own
    /// assignment order, EntityEventHandlers.cs:1726-1729 - the anim id itself never influences direction
    /// resolution, so the order has no observable effect, but is kept faithful anyway). The entities found
    /// are walked from the LAST to the FIRST, like the binary (E19.m1, M-47): <c>0x8003EEF4</c> (0x5A) and
    /// <c>0x8003EF80</c> (0x5B) read the search buffer <c>0x8013D8D8</c> from index n-1 down to 0, which
    /// decides which entity takes which draw in modes 4 and 5 and, in mode 6, that the hero (found first)
    /// is processed last.</summary>
    private void TurnMatchingEntities(EntityScriptProxy entity, int searchType, uint directionParam, uint? animationId)
    {
        var matches = EntitySearchService.GetMatchingEntitiesBySearchType(entity, searchType, _worldContext.SpawnedEntities, _worldContext.PlayerEntity);

        for (var i = matches.Count - 1; i >= 0; i--)
        {
            var match = matches[i];

            if (animationId.HasValue)
            {
                match.TargetAnimationId = animationId.Value;
            }

            match.TargetDirection = ResolveDirectionFromParam(match, directionParam);
        }
    }

    private void AnimateMatchingEntities(EntityScriptProxy entity, int searchType, uint animationId)
    {
        var matches = EntitySearchService.GetMatchingEntitiesBySearchType(entity, searchType, _worldContext.SpawnedEntities, _worldContext.PlayerEntity);
        foreach (var match in matches)
        {
            match.TargetAnimationId = animationId;
        }
    }

    private void FacePlayer(EntityScriptProxy entity)
    {
        if (_worldContext.PlayerEntity is { } player)
        {
            entity.TargetDirection = ScriptHelper.GetDirectionToTarget(player.PosX - entity.PosX, player.PosY - entity.PosY);
        }
    }

    /// <summary>
    /// Full port of <c>GameEngine.ResolveDirectionFromParam</c> (GameEngine.cs:2325-2382, address
    /// 0x8003cfc8) - the 3 high bits of <paramref name="encodedDir"/> select one of 8 modes, the low 5
    /// bits (<c>result</c>) feed most of them. Modes 4 and 5 draw once from the shared generator
    /// (<see cref="GameRandom"/>, the binary's inlined LCG on the state word at 0x80098708) and ignore
    /// <c>result</c> (E19.m0, docs/plan-e19-opcodes.md 1.2s.1): mode 4 (0x8003D060) returns
    /// <c>CardinalDirectionTable[new &gt;&gt; 30]</c> (table at 0x80023644, the same one as mode 2), mode 5
    /// (0x8003D0BC) returns <c>new &gt;&gt; 27</c> (0..31); both store the new seed (0x8003D08C, 0x8003D0E8)
    /// and are reached through the jump table at 0x80023C60 from 0x8003CFC8.
    /// </summary>
    internal uint ResolveDirectionFromParam(EntityScriptProxy entity, uint encodedDir)
    {
        var result = encodedDir & 0x1f;

        switch (encodedDir >> 5)
        {
            case 0: // Direct: the low 5 bits are the direction verbatim.
                return result;

            case 1: // Relative to the entity's own current TargetDirection.
                return (entity.TargetDirection + result) & 0x1f;

            case 2: // Cardinal, via g_cardinalDirectionTable (AnimationTables.CardinalDirectionTable).
                return AnimationTables.CardinalDirectionTable[encodedDir & 3];

            case 3: // Toward the player, plus a signed offset (the FULL encodedDir byte, not just result).
            {
                var toPlayer = _worldContext.PlayerEntity is { } player3
                    ? ScriptHelper.GetDirectionToTarget(player3.PosX - entity.PosX, player3.PosY - entity.PosY)
                    : 0u;
                return (toPlayer + encodedDir) & 0x1f;
            }

            case 4: // Random cardinal: one draw, table[new >> 30] (0x8003D060).
                return AnimationTables.CardinalDirectionTable[(uint)GameRandom.Next() >> 30];

            case 5: // Random direction (0..31): one draw, new >> 27, no mask (0x8003D0BC).
                return (uint)GameRandom.Next() >> 27;

            case 6: // The PLAYER's current TargetDirection, plus result (not toward-target, unlike mode 3).
            {
                var playerDirection = _worldContext.PlayerEntity?.TargetDirection ?? 0u;
                return (playerDirection + result) & 0x1f;
            }

            case 7: // Warp-departure facing - see GetWarpFacingDirection's own doc.
            {
                var facingDirection = GetWarpFacingDirection(entity);
                return facingDirection == -1 ? result : (uint)((facingDirection + result) & 0x1f);
            }

            default: // Unreachable: encodedDir is always a byte (0..255), so encodedDir >> 5 is 0..7.
                return 0;
        }
    }

    /// <summary>Port of <c>GameEngine.GetWarpFacingDirection</c> (GameEngine.cs:2385-2415, address
    /// 0x8003cf20) - only ever non-trivial for the entity <c>g_activeCollisionEntity</c> currently points
    /// at (the warp trigger an entity just walked into), a piece of state E7's own warp system has not
    /// ported yet. With no concept of "the active collision entity" in this runtime, the original's own
    /// <c>g_activeCollisionEntity != entity</c> guard is always true here, so this always returns -1 -
    /// documented accepted deviation (mode 7 falls back to <c>ResolveDirectionFromParam</c>'s own "no
    /// facing direction" branch, exactly like the original does for every entity that ISN'T mid-warp).
    /// </summary>
    private static int GetWarpFacingDirection(EntityScriptProxy entity) => -1;
}
