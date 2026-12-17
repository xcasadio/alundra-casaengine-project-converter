using Alundra.Entities;

namespace Alundra.Events;

public sealed partial class EventProgramRunner
{
    internal bool ImmediateLocalDialoguesEnabled { get; init; }

    private int? FindImmediateLocalDialogue(EntityScriptProxy entity, int slot)
    {
        if (!ImmediateLocalDialoguesEnabled || slot != ScriptHelper.ProgramFInteract)
        {
            return null;
        }

        return (_document?.MapIndex, entity.EntityRefId, entity.ProgramIndexes[slot]) switch
        {
            (198, 0, 129) => 0,
            (198, 1, 130) => 1,
            (198, 2, 131) => 2,
            (198, 3, 132) => 3,
            (198, 4, 133) => 4,
            (198, 5, 134) => 5,
            (205, 0, 129) => 5,
            (205, 1, 130) => 0,
            (205, 2, 131) => 1,
            (205, 3, 132) => 2,
            (205, 4, 133) => 3,
            (205, 5, 134) => 4,
            (205, 6, 135) => 6,
            (203, 0, 129) => 2,
            (204, 0, 129) => 0,
            (204, 1, 130) => 1,
            (208, 0, 129) => 0,
            (208, 1, 130) => 1,
            (208, 2, 131) => 2,
            (209, 0, 129) => 0,
            (209, 1, 130) => 2,
            (209, 2, 131) => 1,
            (216, 0, 129) => 0,
            (216, 1, 130) => 2,
            (216, 2, 131) => 3,
            (218, 0, 129) => 0,
            (218, 1, 130) => 1,
            (222, 0, 129) => 0,
            (222, 1, 130) => 1,
            (222, 2, 131) => 2,
            (222, 3, 132) => 3,
            (223, 0, 129) => 0,
            (223, 1, 130) => 1,
            (223, 2, 131) => 3,
            (223, 3, 132) => 2,
            (244, 0, 129) => 0,
            (244, 1, 130) => 1,
            (244, 2, 131) => 2,
            (250, 0, 129) => 0,
            (264, 0, 129) => 2,
            (264, 1, 130) => 4,
            (264, 2, 131) => 3,
            (268, 0, 129) => 0,
            _ => null,
        };
    }

    private void RunImmediateLocalDialogue(EntityScriptProxy logic, EventProgramState scratch, int node)
    {
        ClearProgramStateRequested = false;
        FacePlayer(logic);
        scratch.Parameters[1] = 0;
        TryOpenDialog(0x80 | node, controlMode: 1, opcode: 0x0D, opcodeName: "Dialog", logic);
    }
}
