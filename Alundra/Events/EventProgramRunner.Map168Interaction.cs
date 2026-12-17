using Alundra.Entities;

namespace Alundra.Events;

public sealed partial class EventProgramRunner
{
    private const int Map168InteractionRecord = 2;
    private const int Map168InteractionProgram = 131;
    private const uint Map168InteractionRequested = 0x8002;

    internal bool Map168InteractionEnabled { get; init; }

    private bool IsMap168Interaction(EntityScriptProxy entity, int slot) =>
        Map168InteractionEnabled && _document?.MapIndex == 168
        && entity.EntityRefId == Map168InteractionRecord && slot == ScriptHelper.ProgramFInteract
        && entity.ProgramIndexes[slot] == Map168InteractionProgram;

    private void RunMap168Interaction(EventProgramState scratch)
    {
        ClearProgramStateRequested = false;
        SetScenarioFlag(Map168InteractionRequested, true);
        scratch.Parameters[1] = 0;
    }
}
