using System;
using Alundra.Entities;

namespace Alundra.Events;

public sealed partial class EventProgramRunner
{
    internal bool TemporaryInteractionDialoguesEnabled { get; init; }

    internal enum TemporaryInteractionDialogueStage { Start, AwaitRequest, ConsumeRequest, OpenDialogue, AwaitClose }

    private readonly record struct TemporaryInteractionDialogue(uint RequestFlag, int LocalNode);

    private TemporaryInteractionDialogue? FindTemporaryInteractionDialogue(EntityScriptProxy owner, int slot)
    {
        if (!TemporaryInteractionDialoguesEnabled || slot is not (ScriptHelper.ProgramCTick or ScriptHelper.ProgramFInteract))
        {
            return null;
        }

        return (_document?.MapIndex, owner.EntityRefId, owner.ProgramIndexes[slot]) switch
        {
            (373, 0, 129) => new(0x8000, 0),
            (373, 1, 130) => new(0x8001, 1),
            (373, 2, 131) => new(0x8002, 2),
            (374, 0, 129) => new(0x8000, 0),
            (374, 1, 130) => new(0x8001, 1),
            (374, 2, 131) => new(0x8002, 3),
            (374, 3, 132) => new(0x8003, 4),
            (374, 4, 133) => new(0x8004, 2),
            (376, 0, 129) => new(0x8000, 0),
            (376, 1, 130) => new(0x8001, 1),
            (376, 2, 131) => new(0x8002, 2),
            (376, 3, 132) => new(0x8003, 3),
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
                    state.TemporaryInteractionDialogue = TemporaryInteractionDialogueStage.AwaitRequest;
                    goto case TemporaryInteractionDialogueStage.AwaitRequest;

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
                    state.TemporaryInteractionDialogue = TemporaryInteractionDialogueStage.AwaitRequest;
                    break;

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
