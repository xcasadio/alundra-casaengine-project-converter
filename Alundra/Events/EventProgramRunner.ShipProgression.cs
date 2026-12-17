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
        if (_document?.MapIndex != ShipMap)
        {
            return false;
        }

        if (ShipIntroEnabled && mapEvent.Id == ShipIntroRecord
            && mapEvent.OriginalProgramBMap == ShipIntroLocalProgram
            && mapEvent.ProgramBMap == ShipIntroLocalProgram)
        {
            BeginNativeMapEvent(player);
            RunShipIntro(player.LogicEntity ?? player, ref mapEvent.ShipIntro);
            return true;
        }

        if (FindShipDoor(mapEvent) is { } door)
        {
            BeginNativeMapEvent(player);
            RunShipDoor(player, door, ref mapEvent.ShipDoor);
            return true;
        }

        if (ShipProgressionEnabled && mapEvent.Id == ShipProgressionRecord
            && mapEvent.OriginalProgramBMap == ShipProgressionLocalProgram
            && mapEvent.ProgramBMap == ShipProgressionLocalProgram)
        {
            BeginNativeMapEvent(player);
            RunShipProgression(player.EventProgramState, mapEvent);
            return true;
        }

        if (ShipAmbienceEnabled && mapEvent.Id == ShipAmbienceRecord
            && mapEvent.OriginalProgramBMap == ShipAmbienceLocalProgram
            && mapEvent.ProgramBMap == ShipAmbienceLocalProgram)
        {
            BeginNativeMapEvent(player);
            RunShipAmbience(ref mapEvent.ShipAmbience);
            return true;
        }

        return false;
    }

    private void BeginNativeMapEvent(EntityScriptProxy player)
    {
        ScriptRunCount++;
        ClearProgramStateRequested = false;
        player.MapEventProgramId = ScriptHelper.ProgramBMap;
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
