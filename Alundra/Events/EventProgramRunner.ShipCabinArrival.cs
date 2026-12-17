using System;
using Alundra.Entities;

namespace Alundra.Events;

public sealed partial class EventProgramRunner
{
    private const int ShipCabinLocalProgram = 146;
    private const uint CardinalSouth = 0x40;
    private const int CabinWalkPixels = 48;
    private const int CabinFallSpeed8_8 = -(1 << 8);

    internal bool ShipCabinArrivalEnabled { get; init; }

    internal enum ShipCabinPhase
    {
        Start,
        WalkToLedge,
        FallToCabin,
        Complete,
    }

    internal struct ShipCabinProgress
    {
        internal ShipCabinPhase Phase;
        internal (int X, int Y) WalkStart;
    }

    private bool IsShipCabinArrival(EntityScriptProxy entity, int slot) =>
        ShipCabinArrivalEnabled && _document?.MapIndex == ShipMap && slot == ScriptHelper.ProgramCTick
        && entity.EntityRefId == CabinDoorRecord && entity.ProgramIndexes[slot] == ShipCabinLocalProgram;

    private void RunShipCabinArrival(EntityScriptProxy logic, EventProgramState state)
    {
        ref var cabin = ref state.ShipCabin;
        switch (cabin.Phase)
        {
            case ShipCabinPhase.Start:
                CameraFollowEntity(logic, SearchSelf);
                SetScriptedGravity(logic, enabled: false);
                TurnMatchingEntities(logic, SearchSelf, CardinalSouth, animationId: 1);
                cabin.WalkStart = BeginWalk(logic);
                cabin.Phase = ShipCabinPhase.WalkToLedge;
                break;

            case ShipCabinPhase.WalkToLedge:
                if (ReachedWalkDistance(logic, cabin.WalkStart, CabinWalkPixels, allowDetour: true))
                {
                    logic.TargetAnimationId = 0;
                    SetScriptedVerticalSpeed(logic, CabinFallSpeed8_8);
                    // The Break before the ground check yields even if the block is still grounded.
                    cabin.Phase = ShipCabinPhase.FallToCabin;
                }

                break;

            case ShipCabinPhase.FallToCabin:
                state.Result = logic.IsOnGround;
                if (state.Result != 0)
                {
                    SetScenarioFlag(ShipIntroComplete, true);
                    CameraFollowEntity(logic, SearchPlayer);
                    state.Result = 1; // Destroy self always finds one match.
                    cabin.Phase = ShipCabinPhase.Complete;
                    _worldContext.DestroyEntity(logic);
                }

                break;

            case ShipCabinPhase.Complete:
                break;

            default:
                throw new InvalidOperationException($"Unexpected ship cabin phase: {cabin.Phase}.");
        }
    }
}
