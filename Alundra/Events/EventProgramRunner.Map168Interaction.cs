using Alundra.Entities;

namespace Alundra.Events;

public sealed partial class EventProgramRunner
{
    private const int Map168InteractionRecord = 2;
    private const int Map168InteractionProgram = 131;
    private const int Map168InteractionDialogue = 2;
    private const uint Map168InteractionRequested = 0x8002;

    internal bool Map168InteractionEnabled { get; init; }

    internal enum Map168InteractionStage { Start, AwaitRequest, OpenDialogue }

    private bool IsMap168Interaction(EntityScriptProxy entity, int slot) =>
        Map168InteractionEnabled && _document?.MapIndex == 168
        && entity.EntityRefId == Map168InteractionRecord && slot is ScriptHelper.ProgramCTick or ScriptHelper.ProgramFInteract
        && entity.ProgramIndexes[slot] == Map168InteractionProgram;

    private void RunMap168InteractionTick(EntityScriptProxy logic, EventProgramState state)
    {
        ClearProgramStateRequested = false;
        if (state.Map168Interaction != Map168InteractionStage.OpenDialogue)
        {
            state.Map168Interaction = Map168InteractionStage.AwaitRequest;
            if (!IsScenarioFlagSet(Map168InteractionRequested))
            {
                return;
            }

            state.Parameters[1] = 0;
            SetPlayerControlLocked(true);
            AnimateMatchingEntities(logic, SearchPlayer, 0);
            FacePlayer(logic);
            state.Map168Interaction = Map168InteractionStage.OpenDialogue;
        }

        if (!TryOpenDialog(0x80 | Map168InteractionDialogue, controlMode: 1, opcode: 0x0D, opcodeName: "Dialog", logic))
        {
            return;
        }

        SetScenarioFlag(Map168InteractionRequested, false);
        SetPlayerControlLocked(false);
        state.Parameters[1] = 0;
        // The loop reaches the flag wait again in this tick, now with the flag clear.
        state.Map168Interaction = Map168InteractionStage.AwaitRequest;
    }

    private void RunMap168Interaction(EventProgramState scratch)
    {
        ClearProgramStateRequested = false;
        SetScenarioFlag(Map168InteractionRequested, true);
        scratch.Parameters[1] = 0;
    }
}
