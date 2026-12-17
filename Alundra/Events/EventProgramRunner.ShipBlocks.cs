using System;
using Alundra.Entities;

namespace Alundra.Events;

public sealed partial class EventProgramRunner
{
    private const int ShipZoneBlockRecord = 5;
    private const int ShipZoneBlockLocalProgram = 133;
    private const uint ShipBlockZoneFlag = 0x8005;

    internal bool ShipBlocksEnabled { get; init; }

    internal enum ShipBlockZonePhase
    {
        Start,
        WatchPlayer,
        FinishEntry,
        FinishExit,
    }

    private static bool IsShipBlockLoad(EntityScriptProxy entity, int slot) =>
        slot == ScriptHelper.ProgramALoad
        && (entity.EntityRefId, entity.ProgramIndexes[slot]) is
            (>= 0 and <= ShipZoneBlockRecord, ShipZoneBlockLocalProgram) or (ShipCameraRecord, ShipCameraLocalProgram);

    private static bool IsShipBlockZone(EntityScriptProxy entity, int slot) =>
        slot == ScriptHelper.ProgramCTick
        && entity.EntityRefId == ShipZoneBlockRecord && entity.ProgramIndexes[slot] == ShipZoneBlockLocalProgram;

    private void RunShipBlockZone(EventProgramState state)
    {
        switch (state.ShipBlockZone)
        {
            case ShipBlockZonePhase.Start:
                state.ShipBlockZone = ShipBlockZonePhase.WatchPlayer;
                break;

            case ShipBlockZonePhase.WatchPlayer:
                var inside = IsPlayerInArea(15, 21, 32, 40, 25, 30);
                state.Result = inside ? 1 : 0;
                if (inside != IsScenarioFlagSet(ShipBlockZoneFlag))
                {
                    SetShipBlockRow(37, lastX: 18, walkable: !inside);
                    state.ShipBlockZone = inside ? ShipBlockZonePhase.FinishEntry : ShipBlockZonePhase.FinishExit;
                }

                break;

            case ShipBlockZonePhase.FinishEntry:
            case ShipBlockZonePhase.FinishExit:
                var entered = state.ShipBlockZone == ShipBlockZonePhase.FinishEntry;
                SetShipBlockRow(38, lastX: 19, walkable: entered);
                SetScenarioFlag(ShipBlockZoneFlag, entered);
                state.ShipBlockZone = ShipBlockZonePhase.WatchPlayer;
                break;

            default:
                throw new InvalidOperationException($"Unexpected ship block zone phase: {state.ShipBlockZone}.");
        }

        state.Parameters[1] = 0; // Every path yields at a Break, including Restart to the first instruction.
    }

    private void SetShipBlockRow(int y, int lastX, bool walkable)
    {
        for (var x = 17; x <= lastX; x++)
        {
            SetScriptCellBits(x, y, walkabilityMask: 1, groundPropertyMask: 0, set: walkable);
        }
    }
}
