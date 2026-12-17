using System;
using Alundra.Entities;

namespace Alundra.Events;

public sealed partial class EventProgramRunner
{
    internal bool CloseGatedDialoguesEnabled { get; init; }

    internal enum CloseGatedDialogueStage { Start, AwaitRequest, OpenDialogue, AwaitClose }

    private readonly record struct CloseGatedDialogue(uint RequestFlag, int LocalNode, bool YieldBeforeOpening = false);

    private CloseGatedDialogue? FindCloseGatedDialogue(EntityScriptProxy entity, int slot)
    {
        if (!CloseGatedDialoguesEnabled || slot is not (ScriptHelper.ProgramCTick or ScriptHelper.ProgramFInteract))
        {
            return null;
        }

        return (_document?.MapIndex, entity.EntityRefId, entity.ProgramIndexes[slot]) switch
        {
            (252, 1, 130) => new(0x8001, 1),
            (252, 2, 131) => new(0x8002, 2),
            (252, 3, 132) => new(0x8003, 3),
            (252, 4, 133) => new(0x8004, 4),
            (252, 5, 134) => new(0x8005, 5),
            (254, 0, 129) => new(0x8000, 0),
            (254, 1, 130) => new(0x8001, 1),
            (254, 2, 131) => new(0x8002, 2),
            (254, 3, 132) => new(0x8003, 3),
            (255, 0, 129) => new(0x8000, 0),
            (255, 1, 130) => new(0x8001, 1),
            (256, 3, 132) => new(0x8003, 3),
            (257, 0, 129) => new(0x8000, 2),
            (297, 0, 129) => new(0x8000, 0),
            (297, 1, 130) => new(0x8001, 1),
            (299, 0, 129) => new(0x8000, 0),
            (299, 1, 130) => new(0x8001, 1),
            (299, 2, 131) => new(0x8002, 2),
            (299, 3, 132) => new(0x8003, 3, YieldBeforeOpening: true),
            (299, 4, 133) => new(0x8004, 4),
            (299, 5, 134) => new(0x8005, 5, YieldBeforeOpening: true),
            (299, 6, 135) => new(0x8006, 6),
            _ => null,
        };
    }

    private void RunCloseGatedDialogueTick(EntityScriptProxy logic, EventProgramState state, CloseGatedDialogue dialogue)
    {
        ClearProgramStateRequested = false;
        while (true)
        {
            switch (state.CloseGatedDialogue)
            {
                case CloseGatedDialogueStage.Start:
                    state.CloseGatedDialogue = CloseGatedDialogueStage.AwaitRequest;
                    goto case CloseGatedDialogueStage.AwaitRequest;

                case CloseGatedDialogueStage.AwaitRequest:
                    if (!IsScenarioFlagSet(dialogue.RequestFlag))
                    {
                        return;
                    }

                    SetScenarioFlag(dialogue.RequestFlag, false);
                    if (!dialogue.YieldBeforeOpening)
                    {
                        FacePlayer(logic);
                    }

                    state.Parameters[1] = 0;
                    state.CloseGatedDialogue = CloseGatedDialogueStage.OpenDialogue;
                    if (dialogue.YieldBeforeOpening)
                    {
                        return;
                    }

                    break;

                case CloseGatedDialogueStage.OpenDialogue:
                    if (!TryOpenDialog(0x80 | dialogue.LocalNode, controlMode: 1, opcode: 0x0D, opcodeName: "Dialog", logic))
                    {
                        return;
                    }

                    state.Parameters[1] = 0;
                    state.CloseGatedDialogue = CloseGatedDialogueStage.AwaitClose;
                    break;

                case CloseGatedDialogueStage.AwaitClose:
                    if (!IsDialogueClosed())
                    {
                        return;
                    }

                    SetPlayerControlLocked(false);
                    state.Parameters[1] = 0;
                    state.CloseGatedDialogue = CloseGatedDialogueStage.AwaitRequest;
                    break;

                default:
                    throw new InvalidOperationException($"Invalid close-gated dialogue stage: {state.CloseGatedDialogue}.");
            }
        }
    }

    private void RunCloseGatedDialogueTrigger(EventProgramState scratch, CloseGatedDialogue dialogue)
    {
        ClearProgramStateRequested = false;
        SetPlayerControlLocked(true);
        SetScenarioFlag(dialogue.RequestFlag, true);
        scratch.Parameters[1] = 0;
    }
}
