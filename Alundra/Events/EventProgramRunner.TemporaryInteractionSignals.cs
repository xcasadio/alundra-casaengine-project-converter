using Alundra.Entities;

namespace Alundra.Events;

public sealed partial class EventProgramRunner
{
    internal bool TemporaryInteractionSignalsEnabled { get; init; }

    private uint? FindTemporaryInteractionSignal(EntityScriptProxy owner, int slot)
    {
        if (!TemporaryInteractionSignalsEnabled || slot != ScriptHelper.ProgramFInteract)
        {
            return null;
        }

        return (_document?.MapIndex, owner.EntityRefId, owner.ProgramIndexes[slot]) switch
        {
            (373, 0, 129) => 0x8000u,
            (373, 1, 130) => 0x8001u,
            (373, 2, 131) => 0x8002u,
            (374, 0, 129) => 0x8000u,
            (374, 1, 130) => 0x8001u,
            (374, 2, 131) => 0x8002u,
            (374, 3, 132) => 0x8003u,
            (374, 4, 133) => 0x8004u,
            (376, 0, 129) => 0x8000u,
            (376, 1, 130) => 0x8001u,
            (376, 2, 131) => 0x8002u,
            (376, 3, 132) => 0x8003u,
            _ => null,
        };
    }

    private void RunTemporaryInteractionSignal(EventProgramState scratch, uint requestedFlag)
    {
        ClearProgramStateRequested = false;
        SetScenarioFlag(requestedFlag, true);
        scratch.Parameters[1] = 0;
    }
}
