using Alundra.Entities;

namespace Alundra.Events;

public sealed partial class EventProgramRunner
{
    private const int ImmediateMenuMode = 0;
    private const int ImmediateMessageMode = 1;
    private const int MapDialogueOperandBit = 0x80;
    private const int SharedMenuOperand = 9;

    internal bool ImmediateLocalDialoguesEnabled { get; init; }

    private (int DialogueOperand, int ControlMode, bool FaceHero)? FindImmediateLocalDialogue(EntityScriptProxy entity, int slot)
    {
        if (!ImmediateLocalDialoguesEnabled || slot != ScriptHelper.ProgramFInteract)
        {
            return null;
        }

        var entry = (_document?.MapIndex, entity.EntityRefId, entity.ProgramIndexes[slot]);
        int? messageNode = entry switch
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
            (200, 3, 132) => 4,
            (200, 4, 133) => 5,
            (201, 0, 129) => 0,
            (201, 1, 130) => 1,
            (207, 2, 131) => 2,
            (207, 3, 132) => 3,
            (210, 0, 129) => 2,
            (210, 2, 131) => 3,
            (211, 2, 131) => 2,
            (215, 4, 133) => 4,
            (219, 0, 129) => 0,
            (219, 1, 130) => 1,
            (219, 2, 131) => 2,
            (219, 3, 132) => 3,
            (224, 0, 129) => 2,
            (224, 2, 131) => 3,
            (224, 3, 132) => 5,
            (225, 0, 129) => 0,
            (232, 2, 131) => 2,
            (232, 3, 132) => 3,
            (233, 0, 129) => 0,
            (233, 1, 130) => 1,
            (235, 0, 129) => 2,
            (235, 2, 131) => 3,
            (235, 3, 132) => 5,
            (236, 0, 129) => 0,
            (245, 2, 131) => 2,
            (245, 3, 132) => 3,
            (246, 2, 131) => 3,
            (262, 0, 129) => 0,
            (262, 1, 130) => 1,
            (263, 2, 131) => 5,
            (263, 3, 132) => 4,
            (273, 0, 129) => 0,
            _ => null,
        };

        if (messageNode is { } node)
        {
            return (MapDialogueOperandBit | node, ImmediateMessageMode, FaceHero: true);
        }

        return entry switch
        {
            (171, 0, 129) => (MapDialogueOperandBit | 1, ImmediateMenuMode, FaceHero: true),
            (171, 1, 130) => (MapDialogueOperandBit | 2, ImmediateMenuMode, FaceHero: true),
            (173, 0, 129) => (MapDialogueOperandBit | 1, ImmediateMenuMode, FaceHero: true),
            (173, 1, 130) => (MapDialogueOperandBit | 2, ImmediateMenuMode, FaceHero: true),
            (173, 2, 131) => (MapDialogueOperandBit | 3, ImmediateMenuMode, FaceHero: true),
            (174, 0, 129) => (MapDialogueOperandBit | 1, ImmediateMenuMode, FaceHero: true),
            (175, 0, 129) => (MapDialogueOperandBit | 1, ImmediateMenuMode, FaceHero: true),
            (228, 1, 130) => (MapDialogueOperandBit | 2, ImmediateMenuMode, FaceHero: true),
            (239, 0, 129) => (MapDialogueOperandBit, ImmediateMenuMode, FaceHero: true),
            (243, 2, 131) => (MapDialogueOperandBit | 2, ImmediateMenuMode, FaceHero: true),

            (202, 2, 131) => (MapDialogueOperandBit | 4, ImmediateMessageMode, FaceHero: false),
            (202, 4, 131) => (MapDialogueOperandBit | 4, ImmediateMessageMode, FaceHero: false),
            (225, 1, 130) => (MapDialogueOperandBit | 1, ImmediateMessageMode, FaceHero: false),
            (262, 2, 131) => (MapDialogueOperandBit | 2, ImmediateMessageMode, FaceHero: false),
            (210, 1, 130) or (224, 1, 130) or (235, 1, 130) or (246, 1, 130)
                => (MapDialogueOperandBit | 4, ImmediateMessageMode, FaceHero: false),

            (163, 9, 135) or (170, 0, 133) or (177, 2, 130) or (184, 2, 130) or (187, 3, 131)
                or (194, 4, 132) or (199, 4, 131) or (206, 3, 131) or (213, 3, 131)
                or (220, 5, 133) or (227, 3, 131) or (231, 4, 132) or (238, 3, 131)
                => (SharedMenuOperand, ImmediateMenuMode, FaceHero: false),
            (267, 2, 130) or (276, 3, 131) or (283, 2, 130) or (290, 3, 132) or (294, 1, 130)
                => (2, ImmediateMenuMode, FaceHero: false),
            (2, 29, 130) => (0x16, ImmediateMenuMode, FaceHero: false),
            (4, 19, 129) => (0x47, ImmediateMenuMode, FaceHero: false),
            (6, 34, 133) => (0x15, ImmediateMenuMode, FaceHero: false),
            (6, 35, 134) => (0x14, ImmediateMenuMode, FaceHero: false),
            (7, 7, 132) => (0x17, ImmediateMenuMode, FaceHero: false),
            (7, 8, 133) => (0x18, ImmediateMenuMode, FaceHero: false),
            (8, 20, 129) => (0x1a, ImmediateMenuMode, FaceHero: false),
            (8, 21, 130) => (0x1b, ImmediateMenuMode, FaceHero: false),
            (9, 4, 129) => (0x1d, ImmediateMenuMode, FaceHero: false),
            (9, 5, 130) => (0x1c, ImmediateMenuMode, FaceHero: false),
            (9, 6, 131) => (0x1e, ImmediateMenuMode, FaceHero: false),
            (10, 99, 141) => (0x1f, ImmediateMenuMode, FaceHero: false),
            (12, 1, 129) => (0x22, ImmediateMenuMode, FaceHero: false),
            (12, 2, 130) => (0x23, ImmediateMenuMode, FaceHero: false),
            (13, 21, 129) => (0x24, ImmediateMenuMode, FaceHero: false),
            (15, 3, 132) => (0x26, ImmediateMenuMode, FaceHero: false),
            (16, 3, 130) => (0x28, ImmediateMenuMode, FaceHero: false),
            (16, 4, 131) => (0x29, ImmediateMenuMode, FaceHero: false),
            (16, 5, 132) => (0x2a, ImmediateMenuMode, FaceHero: false),
            (19, 19, 129) => (0x2b, ImmediateMenuMode, FaceHero: false),
            (19, 20, 130) => (0x2c, ImmediateMenuMode, FaceHero: false),
            (249, 6, 131) => (0x09, ImmediateMenuMode, FaceHero: false),
            (253, 7, 131) => (0x09, ImmediateMenuMode, FaceHero: false),
            (272, 11, 129) => (0x09, ImmediateMenuMode, FaceHero: false),
            (298, 9, 136) => (0x02, ImmediateMenuMode, FaceHero: false),
            (302, 9, 136) => (0x02, ImmediateMenuMode, FaceHero: false),
            (365, 6, 130) => (0x09, ImmediateMenuMode, FaceHero: false),
            (372, 8, 133) => (0x09, ImmediateMenuMode, FaceHero: false),
            (20, 5, 129) => (0x2d, ImmediateMenuMode, FaceHero: false),
            (20, 6, 130) => (0x2e, ImmediateMenuMode, FaceHero: false),
            (20, 7, 131) => (0x2f, ImmediateMenuMode, FaceHero: false),
            (331, 99, 141) => (0x1f, ImmediateMenuMode, FaceHero: false),
            (407, 0, 129) => (0x22, ImmediateMenuMode, FaceHero: false),
            (407, 1, 130) => (0x13, ImmediateMenuMode, FaceHero: false),
            _ => null,
        };
    }

    private void RunImmediateLocalDialogue(EntityScriptProxy logic, EventProgramState scratch, int dialogueOperand, int controlMode, bool faceHero)
    {
        ClearProgramStateRequested = false;
        if (faceHero)
        {
            FacePlayer(logic);
            scratch.Parameters[1] = 0;
        }

        if (TryOpenDialog(dialogueOperand, controlMode, opcode: 0x0D, opcodeName: "Dialog", logic))
        {
            // A refused open does not advance, so only a completed instruction consumes the marker.
            scratch.Parameters[1] = 0;
        }
    }
}
