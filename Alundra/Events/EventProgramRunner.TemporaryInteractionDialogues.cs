using System;
using Alundra.Entities;

namespace Alundra.Events;

public sealed partial class EventProgramRunner
{
    internal bool TemporaryInteractionDialoguesEnabled { get; init; }

    internal enum TemporaryInteractionDialogueStage { Start, AwaitRequest, ConsumeRequest, OpenDialogue, AwaitClose, PollDelay, PollRequest }

    private readonly record struct TemporaryInteractionDialogue(uint RequestFlag, int LocalNode, bool TimedPolling = false);

    private TemporaryInteractionDialogue? FindTemporaryInteractionDialogue(EntityScriptProxy owner, int slot)
    {
        const int Tick = ScriptHelper.ProgramCTick, Interact = ScriptHelper.ProgramFInteract;
        if (!TemporaryInteractionDialoguesEnabled || slot is not (Tick or Interact))
        {
            return null;
        }

        return (_document?.MapIndex, owner.EntityRefId, slot, owner.ProgramIndexes[slot]) switch
        {
            (135, 28, Tick, 139) or (135, 28, Interact, 135) => new(0x8003, 127),
            (162, 4, Tick, 131) or (162, 4, Interact, 130) => new(0x8003, 2),
            (162, 13, Tick, 135) or (162, 13, Interact, 134) => new(0x800D, 7),
            (169, 0, Tick, 131) or (169, 0, Interact, 129) => new(0x8000, 4),
            (170, 3, Tick, 131) or (170, 3, Interact, 132) => new(0x8000, 0),
            (175, 1, Tick, 131) or (175, 1, Interact, 130) => new(0x8001, 2),
            (176, 13, Tick, 131) or (176, 13, Interact, 133) => new(0x800D, 10),
            (183, 3, Tick, 135) or (183, 3, Interact, 132) => new(0x8008, 0),
            (183, 13, Tick or Interact, 136) => new(0x800D, 7),
            (187, 0, Tick or Interact, 129) => new(0x8000, 0, TimedPolling: true),
            (188, 1, Tick or Interact, 130) => new(0x8001, 3, TimedPolling: true),
            (188, 2, Tick, 132) or (188, 2, Interact, 131) => new(0x8003, 5, TimedPolling: true),
            (188, 3, Tick, 131) or (188, 3, Interact, 132) => new(0x8002, 7, TimedPolling: true),
            (194, 0, Tick or Interact, 129) => new(0x8000, 0),
            (194, 2, Tick or Interact, 131) => new(0x8002, 1),
            (195, 0, Tick or Interact, 129) => new(0x8000, 0),
            (195, 1, Tick or Interact, 130) => new(0x8001, 1),
            (195, 2, Tick or Interact, 131) => new(0x8002, 2),
            (364, 0, Tick, 129) or (364, 0, Interact, 130) => new(0x8000, 0),
            (373, 0, Tick or Interact, 129) => new(0x8000, 0),
            (373, 1, Tick or Interact, 130) => new(0x8001, 1),
            (373, 2, Tick or Interact, 131) => new(0x8002, 2),
            (374, 0, Tick or Interact, 129) => new(0x8000, 0),
            (374, 1, Tick or Interact, 130) => new(0x8001, 1),
            (374, 2, Tick or Interact, 131) => new(0x8002, 3),
            (374, 3, Tick or Interact, 132) => new(0x8003, 4),
            (374, 4, Tick or Interact, 133) => new(0x8004, 2),
            (375, 0, Tick or Interact, 129) => new(0x8000, 0),
            (375, 2, Tick or Interact, 131) => new(0x8002, 2),
            (375, 3, Tick or Interact, 132) => new(0x8003, 3),
            (376, 0, Tick or Interact, 129) => new(0x8000, 0),
            (376, 1, Tick or Interact, 130) => new(0x8001, 1),
            (376, 2, Tick or Interact, 131) => new(0x8002, 2),
            (376, 3, Tick or Interact, 132) => new(0x8003, 3),
            (377, 0, Tick or Interact, 129) => new(0x8000, 0),
            (377, 1, Tick or Interact, 131) => new(0x8002, 2),
            (377, 2, Tick or Interact, 130) => new(0x8001, 1),
            _ => null,
        };
    }

    private void RunTemporaryInteractionDialogueTick(EntityScriptProxy logic, EventProgramState state, TemporaryInteractionDialogue dialogue)
    {
        ClearProgramStateRequested = false;
        while (true)
        {
            switch (state.TemporaryInteractionDialogue)
            {
                case TemporaryInteractionDialogueStage.Start:
                    if (dialogue.TimedPolling)
                    {
                        // Wait(1) suspends when armed and again at counter zero.
                        state.TemporaryInteractionDialogue = TemporaryInteractionDialogueStage.PollDelay;
                        return;
                    }

                    state.TemporaryInteractionDialogue = TemporaryInteractionDialogueStage.AwaitRequest;
                    goto case TemporaryInteractionDialogueStage.AwaitRequest;

                case TemporaryInteractionDialogueStage.PollDelay:
                    state.TemporaryInteractionDialogue = TemporaryInteractionDialogueStage.PollRequest;
                    return;

                case TemporaryInteractionDialogueStage.PollRequest:
                    if (!IsScenarioFlagSet(dialogue.RequestFlag))
                    {
                        state.TemporaryInteractionDialogue = TemporaryInteractionDialogueStage.PollDelay;
                        return;
                    }

                    goto case TemporaryInteractionDialogueStage.ConsumeRequest;

                case TemporaryInteractionDialogueStage.AwaitRequest:
                    if (!IsScenarioFlagSet(dialogue.RequestFlag))
                    {
                        return;
                    }

                    state.Parameters[1] = 0;
                    state.TemporaryInteractionDialogue = TemporaryInteractionDialogueStage.ConsumeRequest;
                    return;

                case TemporaryInteractionDialogueStage.ConsumeRequest:
                    SetScenarioFlag(dialogue.RequestFlag, false);
                    SetPlayerControlLocked(true);
                    FacePlayer(logic);
                    AnimateMatchingEntities(logic, SearchPlayer, 0);
                    state.Parameters[1] = 0;
                    state.TemporaryInteractionDialogue = TemporaryInteractionDialogueStage.OpenDialogue;
                    break;

                case TemporaryInteractionDialogueStage.OpenDialogue:
                    if (!TryOpenDialog(0x80 | dialogue.LocalNode, controlMode: 1, opcode: 0x0D, opcodeName: "Dialog", logic))
                    {
                        return;
                    }

                    state.Parameters[1] = 0;
                    state.TemporaryInteractionDialogue = TemporaryInteractionDialogueStage.AwaitClose;
                    break;

                case TemporaryInteractionDialogueStage.AwaitClose:
                    if (!IsDialogueClosed())
                    {
                        return;
                    }

                    SetPlayerControlLocked(false);
                    state.Parameters[1] = 0;
                    goto case TemporaryInteractionDialogueStage.Start;

                default:
                    throw new InvalidOperationException($"Invalid temporary interaction dialogue stage: {state.TemporaryInteractionDialogue}.");
            }
        }
    }

    private void RunTemporaryInteractionSignal(EventProgramState scratch, uint requestedFlag)
    {
        ClearProgramStateRequested = false;
        SetScenarioFlag(requestedFlag, true);
        scratch.Parameters[1] = 0;
    }
}
