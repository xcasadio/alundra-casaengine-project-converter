using Alundra.Entities;

namespace Alundra.Events;

public sealed partial class EventProgramRunner
{
    internal bool ShipSailorsEnabled { get; init; }

    private readonly record struct ShipSailorInteraction(
        int DialogueSlot, uint? SpokeFlag = null, bool FacesPlayer = false, int? CompletedDialogueSlot = null);

    private ShipSailorInteraction? FindShipSailorInteraction(EntityScriptProxy entity, int programSlot)
    {
        if (!ShipSailorsEnabled || _document?.MapIndex != ShipMap || programSlot != ScriptHelper.ProgramFInteract)
        {
            return null;
        }

        return (entity.EntityRefId, entity.ProgramIndexes[programSlot]) switch
        {
            (11, 139) => new(4, 861, FacesPlayer: true, CompletedDialogueSlot: 10),
            (13, 141) => new(5, 862, FacesPlayer: true),
            (14, 142) => new(27, 864, FacesPlayer: true),
            (15, 143) => new(0, FacesPlayer: true),
            (16, 144) => new(6, 867),
            (17, 145) => new(7, 868, CompletedDialogueSlot: 11),
            _ => null,
        };
    }

    private void RunShipSailorInteraction(EntityScriptProxy sailor, EventProgramState scratch, ShipSailorInteraction interaction)
    {
        if (interaction.FacesPlayer)
        {
            FacePlayer(sailor);
            scratch.Parameters[1] = 0;
        }

        var dialogueSlot = interaction.DialogueSlot;
        var spokeFlag = interaction.SpokeFlag;
        if (interaction.CompletedDialogueSlot is { } completedSlot)
        {
            if (IsScenarioFlagSet(SailorProgressComplete))
            {
                dialogueSlot = completedSlot;
                spokeFlag = null;
            }

            scratch.Parameters[1] = 0;
        }

        if (!TryOpenDialog(0x80 | dialogueSlot, controlMode: 0, opcode: 0x0D, opcodeName: "Dialog", sailor))
        {
            // F never resumes. A busy box leaves the marker alone if opening was the first action.
            return;
        }

        scratch.Parameters[1] = 0;
        if (spokeFlag is { } flag)
        {
            SetScenarioFlag(flag, true);
        }
    }
}
