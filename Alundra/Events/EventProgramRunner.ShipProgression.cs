#nullable enable
using System;
using Alundra.Entities;
using Alundra.Maps;

namespace Alundra.Events;

public sealed partial class EventProgramRunner
{
    private const int ShipMap = 389;
    private const int ShipProgressionRecord = 5;
    private const int ShipProgressionLocalProgram = 134;
    private const uint FirstSailorProgressFlag = 861;
    private const uint LastSailorProgressFlag = 869;
    private const uint SailorProgressComplete = 870;

    internal bool ShipProgressionEnabled { get; init; }

    internal enum ShipProgressionPhase
    {
        InitialDelay,
        AwaitingSailorFlags,
        Complete,
    }

    internal bool TryRunNativeMapEvent(EntityScriptProxy player, MapEvent mapEvent)
    {
        if (!ShipProgressionEnabled || _document?.MapIndex != ShipMap
            || mapEvent.Id != ShipProgressionRecord
            || mapEvent.OriginalProgramBMap != ShipProgressionLocalProgram
            || mapEvent.ProgramBMap != ShipProgressionLocalProgram)
        {
            return false;
        }

        ScriptRunCount++;
        ClearProgramStateRequested = false;
        player.MapEventProgramId = ScriptHelper.ProgramBMap;
        RunShipProgression(player.EventProgramState, mapEvent);
        return true;
    }

    private void RunShipProgression(EventProgramState state, MapEvent mapEvent)
    {
        switch (mapEvent.ShipProgression)
        {
            case ShipProgressionPhase.InitialDelay:
                // The leading Break also runs on the first eligible pass after re-entry.
                mapEvent.ShipProgression = ShipProgressionPhase.AwaitingSailorFlags;
                return;

            case ShipProgressionPhase.AwaitingSailorFlags:
                if (!AllSailorProgressFlagsSet())
                {
                    state.Result = 0;
                    return;
                }

                state.Result = 1;
                SetScenarioFlag(SailorProgressComplete, true);
                mapEvent.ShipProgression = ShipProgressionPhase.Complete;
                return;

            case ShipProgressionPhase.Complete:
                return;

            default:
                throw new InvalidOperationException($"Unexpected ship progression phase: {mapEvent.ShipProgression}.");
        }
    }

    private bool AllSailorProgressFlagsSet()
    {
        for (var flag = FirstSailorProgressFlag; flag <= LastSailorProgressFlag; flag++)
        {
            if (!IsScenarioFlagSet(flag))
            {
                return false;
            }
        }

        return true;
    }
}
