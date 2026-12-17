using System;
using Alundra.Entities;

namespace Alundra.Events;

public sealed partial class EventProgramRunner
{
    private const int ShipCameraRecord = 10;
    private const int ShipCameraLocalProgram = 138;
    private const int CameraDescentSpeed8_8 = -192;

    internal bool ShipCameraEnabled { get; init; }

    internal enum ShipCameraStage
    {
        Start,
        AwaitTravelLimit,
        BeginDescent,
        AwaitLowerDeck,
        Complete,
    }

    private bool IsShipCameraTravel(EntityScriptProxy entity, int slot) =>
        ShipCameraEnabled && _document?.MapIndex == ShipMap && slot == ScriptHelper.ProgramCTick
        && entity.EntityRefId == ShipCameraRecord && entity.ProgramIndexes[slot] == ShipCameraLocalProgram;

    private void RunShipCameraTravel(EntityScriptProxy block, EventProgramState state)
    {
        switch (state.ShipCamera)
        {
            case ShipCameraStage.Start:
                CameraFollowEntity(block, SearchSelf);
                TurnMatchingEntities(block, SearchSelf, CardinalWest, animationId: 1);
                state.ShipCamera = ShipCameraStage.AwaitTravelLimit;
                break;

            case ShipCameraStage.AwaitTravelLimit:
                state.Result = IsInTileBox(block, 18, 18, 0, 59, 20, 60) ? 1 : 0;
                if (state.Result != 0)
                {
                    block.TargetAnimationId = 0;
                    state.ShipCamera = ShipCameraStage.BeginDescent;
                }

                break;

            case ShipCameraStage.BeginDescent:
                SetScriptedVerticalSpeed(block, CameraDescentSpeed8_8);
                state.ShipCamera = ShipCameraStage.AwaitLowerDeck;
                break;

            case ShipCameraStage.AwaitLowerDeck:
                state.Result = IsInTileBox(block, 15, 21, 32, 41, 11, 11) ? 1 : 0;
                if (state.Result != 0)
                {
                    SetScriptedVerticalSpeed(block, 0);
                    block.Status = EntityStatus.Deactivated;
                    state.ShipCamera = ShipCameraStage.Complete;
                    return;
                }

                break;

            case ShipCameraStage.Complete:
                return;

            default:
                throw new InvalidOperationException($"Unexpected ship camera stage: {state.ShipCamera}.");
        }

        state.Parameters[1] = 0; // Break consumes the wait marker.
    }
}
