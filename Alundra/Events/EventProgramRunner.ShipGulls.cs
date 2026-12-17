using System;
using Alundra.Entities;

namespace Alundra.Events;

public sealed partial class EventProgramRunner
{
    private const int FirstShipGullRecord = 6;
    private const int SecondShipGullRecord = 7;
    private const int GullLoadSound = 302;
    private const int GullFlightSound = 301;
    private const int GullClimbSpeed8_8 = 0x0380;
    private const int GullDescentSpeed8_8 = -129;
    private const uint GullLoadedFlag = 200;

    internal bool ShipGullsEnabled { get; init; }

    private readonly record struct ShipGull(
        uint Heading, int Apex, int Landing, bool SkipFlightOnRevisit = false, bool PlayLandingSound = false);

    internal enum ShipGullStage
    {
        Start,
        Climb,
        SettleAtApex,
        HoldAtApex,
        Descend,
        Land,
        Complete,
    }

    internal struct ShipGullProgress
    {
        internal ShipGullStage Stage;
        internal int PassesUntilDescent;
    }

    private ShipGull? FindShipGull(EntityScriptProxy entity, int slot)
    {
        if (!ShipGullsEnabled || _document?.MapIndex != ShipMap
            || slot is not (ScriptHelper.ProgramALoad or ScriptHelper.ProgramCTick))
        {
            return null;
        }

        return (entity.EntityRefId, entity.ProgramIndexes[slot]) switch
        {
            (FirstShipGullRecord, 134) => new(West, 32, 30, SkipFlightOnRevisit: true, PlayLandingSound: true),
            (SecondShipGullRecord, 135) => new(East, 23, 21, SkipFlightOnRevisit: true, PlayLandingSound: true),
            (8, 136) => new(West, 64, 62),
            (9, 137) => new(East, 64, 62),
            _ => null,
        };
    }

    private void InitializeShipGull(int record, EntityScriptProxy gull, EventProgramState state)
    {
        SetEntityShadowSize(gull, SearchSelf, size: 0);
        state.Parameters[1] = 0;

        var firstGull = record == FirstShipGullRecord;
        if (firstGull)
        {
            PlayScriptSound2(GullLoadSound);
        }

        if (record is FirstShipGullRecord or SecondShipGullRecord && IsScenarioFlagSet(ShipIntroComplete))
        {
            if (firstGull)
            {
                SetEntitiesPosition(gull, SearchSelf, 591, 584, 502);
            }
            else
            {
                SetEntitiesPosition(gull, SearchSelf, 344, 584, 358);
            }

            SetGullHoverFlags(gull);
            gull.TargetAnimationId = 12;
            if (firstGull)
            {
                ActivateEntity(gull, SecondShipGullRecord);
            }

            return; // Load dispatch stops at the first Break; the runtime does not resume slot A.
        }

        if (firstGull)
        {
            SetScenarioFlag(GullLoadedFlag, true);
        }

        gull.TargetAnimationId = 10;
    }

    private void RunShipGullFlight(EntityScriptProxy gull, EventProgramState state, ShipGull flight)
    {
        ref var progress = ref state.ShipGull;
        switch (progress.Stage)
        {
            case ShipGullStage.Start:
                state.Parameters[1] = 0;
                if (flight.SkipFlightOnRevisit && IsScenarioFlagSet(ShipIntroComplete))
                {
                    progress.Stage = ShipGullStage.Complete;
                    return;
                }

                gull.TargetDirection = flight.Heading;
                PlayScriptSound2(GullFlightSound);
                progress.Stage = ShipGullStage.Climb;
                return;

            case ShipGullStage.Climb:
                if (AdvanceGullToHeight(gull, state, GullClimbSpeed8_8, flight.Apex))
                {
                    progress.Stage = ShipGullStage.SettleAtApex;
                }

                return;

            case ShipGullStage.SettleAtApex:
                gull.TargetAnimationId = 11;
                SetGullHoverFlags(gull);
                SetScriptedVerticalSpeed(gull, 0);
                // Arm Wait(60) next pass, then finish on a Break and yield once more before descending.
                progress.PassesUntilDescent = 1 + PassesAfterWait(60) + 2;
                progress.Stage = ShipGullStage.HoldAtApex;
                return;

            case ShipGullStage.HoldAtApex:
                if (--progress.PassesUntilDescent > 0)
                {
                    return;
                }

                progress.Stage = ShipGullStage.Descend;
                goto case ShipGullStage.Descend;

            case ShipGullStage.Descend:
                if (AdvanceGullToHeight(gull, state, GullDescentSpeed8_8, flight.Landing))
                {
                    progress.Stage = ShipGullStage.Land;
                }

                return;

            case ShipGullStage.Land:
                SetScriptedVerticalSpeed(gull, 0);
                if (flight.PlayLandingSound)
                {
                    PlayScriptSound2(GullFlightSound);
                }

                gull.TargetAnimationId = 12;
                progress.Stage = ShipGullStage.Complete;
                return;

            case ShipGullStage.Complete:
                return;

            default:
                throw new InvalidOperationException($"Unexpected ship gull stage: {progress.Stage}.");
        }
    }

    private static bool AdvanceGullToHeight(EntityScriptProxy gull, EventProgramState state, int speed8_8, int height)
    {
        SetScriptedVerticalSpeed(gull, speed8_8);
        state.Result = IsInTileBox(gull, 0, 51, 0, 59, height, height) ? 1 : 0;
        return state.Result != 0;
    }

    private static void SetGullHoverFlags(EntityScriptProxy gull)
    {
        gull.Flags |= EntityFlags.NoRiders;
        gull.ResyncControllerFromFlags();
        SetScriptedGravity(gull, enabled: false);
    }
}
