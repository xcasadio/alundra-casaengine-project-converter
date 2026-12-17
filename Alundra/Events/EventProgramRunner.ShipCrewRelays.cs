using System;
using Alundra.Entities;

namespace Alundra.Events;

public sealed partial class EventProgramRunner
{
    private const int DeckSailorRecord = 11;
    private const int HatchSailorRecord = 15;
    private const uint ReleaseHatchSailor = 0x83EA;
    private const uint North = 16;
    private const uint CardinalNorth = 0x41;
    private const uint CardinalWest = 0x42;
    private const uint CardinalEast = 0x43;
    private const int HatchClosedRow = 20;
    private const int HatchAjarRow = 23;
    private const int HatchOpenRow = 26;

    private static readonly uint[] DeckLookDirections = [West, East, South, North];
    private static readonly (uint Direction, int Distance)[] CrossMiddleDeck = [(CardinalEast, 24), (CardinalSouth, 32)];
    private static readonly (uint Direction, int Distance)[] CrossLowerDeck = [(CardinalWest, 24), (CardinalSouth, 16), (CardinalWest, 48)];
    private static readonly (uint Direction, int Distance)[] ReachHatchSailor = [(CardinalSouth, 16)];
    private static readonly (uint Direction, int Distance)[] ReachSailor12 = [(CardinalEast, 168)];
    private static readonly (uint Direction, int Distance)[] WalkToHatch = [(CardinalSouth, 16), (CardinalEast, 48), (CardinalNorth, 16)];

    internal bool ShipCrewRelaysEnabled { get; init; }

    private enum ShipCrewRelay { DeckSailor, HatchSailor }

    internal enum DeckSailorStage
    {
        Start,
        AwaitIntro,
        LookAround,
        WalkFromLookout,
        DropToMiddleDeck,
        AwaitMiddleDeck,
        CrossMiddleDeck,
        AwaitLowerDeck,
        CrossLowerDeck,
        ApproachHatchSailor,
        ApproachSailor12,
        SignalSailor12,
        ReleaseSailor12,
        Patrol,
    }

    internal enum HatchSailorStage
    {
        AwaitSignal,
        ApproachHatch,
        OpenHatch,
        Hide,
        HoldOpen,
        CloseHatch,
        Leave,
        Complete,
    }

    internal struct ShipCrewProgress
    {
        internal bool Started;
        internal DeckSailorStage DeckStage;
        internal HatchSailorStage HatchStage;
        internal int Delay;
        internal int Look;
        internal int Leg;
        internal bool Walking;
        internal (int X, int Y) WalkStart;
    }

    private ShipCrewRelay? FindShipCrewRelay(EntityScriptProxy entity, int slot)
    {
        if (!ShipCrewRelaysEnabled || _document?.MapIndex != ShipMap || slot != ScriptHelper.ProgramCTick)
        {
            return null;
        }

        return (entity.EntityRefId, entity.ProgramIndexes[slot]) switch
        {
            (DeckSailorRecord, 139) => ShipCrewRelay.DeckSailor,
            (HatchSailorRecord, 143) => ShipCrewRelay.HatchSailor,
            _ => null,
        };
    }

    private void RunShipCrewRelay(EntityScriptProxy logic, EventProgramState state, ShipCrewRelay relay)
    {
        ref var progress = ref state.ShipCrew;
        progress.Started = true;
        if (progress.Delay > 0 && --progress.Delay > 0)
        {
            return;
        }

        if (relay == ShipCrewRelay.DeckSailor)
        {
            RunDeckSailor(logic, state, ref progress);
        }
        else
        {
            RunHatchSailor(logic, state, ref progress);
        }
    }

    private void RunDeckSailor(EntityScriptProxy sailor, EventProgramState state, ref ShipCrewProgress progress)
    {
        while (true)
        {
            switch (progress.DeckStage)
            {
                case DeckSailorStage.Start:
                    if (IsScenarioFlagSet(ShipIntroComplete))
                    {
                        progress.DeckStage = DeckSailorStage.Patrol;
                        return;
                    }

                    progress.DeckStage = DeckSailorStage.AwaitIntro;
                    break;

                case DeckSailorStage.AwaitIntro:
                    if (!IsScenarioFlagSet(ReleaseSailor11))
                    {
                        return;
                    }

                    progress.DeckStage = DeckSailorStage.LookAround;
                    break;

                case DeckSailorStage.LookAround:
                    if (progress.Look == DeckLookDirections.Length)
                    {
                        progress.DeckStage = DeckSailorStage.WalkFromLookout;
                        return; // Break after the last look.
                    }

                    sailor.TargetDirection = DeckLookDirections[progress.Look++];
                    progress.Delay = PassesAfterWait(15);
                    return;

                case DeckSailorStage.WalkFromLookout:
                    if (!progress.Walking)
                    {
                        SetScriptedGravity(sailor, enabled: false);
                        sailor.TargetDirection = West;
                        sailor.TargetAnimationId = 1;
                    }

                    if (!AdvanceShipWalk(sailor, ref progress, 24, stopOnCollision: true))
                    {
                        return;
                    }

                    TurnMatchingEntities(sailor, SearchSelf, CardinalNorth, animationId: 0);
                    progress.DeckStage = DeckSailorStage.DropToMiddleDeck;
                    progress.Delay = 4; // Four consecutive Breaks, including this pass.
                    return;

                case DeckSailorStage.DropToMiddleDeck:
                    StartDeckDrop(sailor);
                    progress.DeckStage = DeckSailorStage.AwaitMiddleDeck;
                    return;

                case DeckSailorStage.AwaitMiddleDeck:
                    if (!LandDeckSailor(sailor, state, 18, 36, 12))
                    {
                        return;
                    }

                    progress.DeckStage = DeckSailorStage.CrossMiddleDeck;
                    progress.Delay = PassesAfterWait(8);
                    return;

                case DeckSailorStage.CrossMiddleDeck:
                    if (!progress.Walking && progress.Leg == 0)
                    {
                        SetScriptedGravity(sailor, enabled: false);
                    }

                    if (!AdvanceShipRoute(sailor, ref progress, CrossMiddleDeck, animation: 1))
                    {
                        return;
                    }

                    StartDeckDrop(sailor);
                    progress.DeckStage = DeckSailorStage.AwaitLowerDeck;
                    return;

                case DeckSailorStage.AwaitLowerDeck:
                    if (!LandDeckSailor(sailor, state, 19, 38, 9))
                    {
                        return;
                    }

                    progress.DeckStage = DeckSailorStage.CrossLowerDeck;
                    progress.Delay = PassesAfterWait(8);
                    return;

                case DeckSailorStage.CrossLowerDeck:
                    if (!AdvanceShipRoute(sailor, ref progress, CrossLowerDeck, animation: 1))
                    {
                        return;
                    }

                    TurnMatchingEntities(sailor, SearchSelf, CardinalNorth, animationId: 0);
                    TurnMatchingEntities(sailor, HatchSailorRecord, CardinalSouth, animationId: null);
                    progress.DeckStage = DeckSailorStage.ApproachHatchSailor;
                    progress.Delay = PassesAfterWait(60);
                    return;

                case DeckSailorStage.ApproachHatchSailor:
                    if (!AdvanceShipRoute(sailor, ref progress, ReachHatchSailor, animation: 1))
                    {
                        return;
                    }

                    SetScenarioFlag(ReleaseHatchSailor, true);
                    progress.DeckStage = DeckSailorStage.ApproachSailor12;
                    break;

                case DeckSailorStage.ApproachSailor12:
                    if (!AdvanceShipRoute(sailor, ref progress, ReachSailor12, animation: 1))
                    {
                        return;
                    }

                    sailor.TargetAnimationId = 0;
                    progress.DeckStage = DeckSailorStage.SignalSailor12;
                    progress.Delay = PassesAfterWait(15);
                    return;

                case DeckSailorStage.SignalSailor12:
                    TurnMatchingEntities(sailor, SearchSelf, CardinalSouth, animationId: 0);
                    TurnMatchingEntities(sailor, Sailor12Record, CardinalNorth, animationId: 0);
                    progress.DeckStage = DeckSailorStage.ReleaseSailor12;
                    progress.Delay = PassesAfterWait(60) + 1; // Wait, then Break.
                    return;

                case DeckSailorStage.ReleaseSailor12:
                    TurnMatchingEntities(sailor, SearchSelf, CardinalNorth, animationId: 1);
                    SetScenarioFlag(Sailor11ReleasedWalk, true);
                    progress.DeckStage = DeckSailorStage.Patrol;
                    return;

                case DeckSailorStage.Patrol:
                    if (AdvanceShipWalk(sailor, ref progress, 256, stopOnCollision: false))
                    {
                        ReverseScriptDirection(sailor); // Loops through the Break before arming the next walk.
                    }

                    return;

                default:
                    throw new InvalidOperationException($"Unexpected deck sailor stage: {progress.DeckStage}.");
            }
        }
    }

    private void RunHatchSailor(EntityScriptProxy sailor, EventProgramState state, ref ShipCrewProgress progress)
    {
        if (progress.HatchStage == HatchSailorStage.AwaitSignal)
        {
            if (!IsScenarioFlagSet(ReleaseHatchSailor))
            {
                return;
            }

            progress.HatchStage = HatchSailorStage.ApproachHatch;
        }

        switch (progress.HatchStage)
        {
            case HatchSailorStage.ApproachHatch:
                if (!AdvanceShipRoute(sailor, ref progress, WalkToHatch, animation: 6))
                {
                    return;
                }

                TurnMatchingEntities(sailor, SearchSelf, CardinalNorth, animationId: 5);
                PlayScriptSound2(HatchSound);
                CopyCrewHatch(HatchAjarRow);
                progress.HatchStage = HatchSailorStage.OpenHatch;
                progress.Delay = PassesAfterWait(8);
                break;

            case HatchSailorStage.OpenHatch:
                CopyCrewHatch(HatchOpenRow);
                progress.HatchStage = HatchSailorStage.Hide;
                progress.Delay = PassesAfterWait(15);
                break;

            case HatchSailorStage.Hide:
                SetEntitiesPosition(sailor, SearchSelf, 12, 312, 0);
                progress.HatchStage = HatchSailorStage.HoldOpen;
                break;

            case HatchSailorStage.HoldOpen:
                CopyCrewHatch(HatchOpenRow);
                progress.HatchStage = HatchSailorStage.CloseHatch;
                progress.Delay = PassesAfterWait(4);
                break;

            case HatchSailorStage.CloseHatch:
                CopyCrewHatch(HatchAjarRow);
                progress.HatchStage = HatchSailorStage.Leave;
                progress.Delay = PassesAfterWait(4);
                break;

            case HatchSailorStage.Leave:
                CopyCrewHatch(HatchClosedRow);
                state.Result = 1;
                progress.HatchStage = HatchSailorStage.Complete;
                _worldContext.DestroyEntity(sailor);
                break;

            case HatchSailorStage.Complete:
                break;

            default:
                throw new InvalidOperationException($"Unexpected hatch sailor stage: {progress.HatchStage}.");
        }
    }

    private static int PassesAfterWait(int ticks) => ticks + 1;

    private static void StartDeckDrop(EntityScriptProxy sailor)
    {
        sailor.TargetAnimationId = 2;
        SetScriptedVerticalSpeed(sailor, CabinFallSpeed8_8);
    }

    private bool LandDeckSailor(EntityScriptProxy sailor, EventProgramState state, int x, int y, int z)
    {
        state.Result = (sailor.TileX, sailor.TileY, sailor.TileZ) == (x, y, z) ? 1 : 0;
        if (state.Result == 0)
        {
            return false;
        }

        SetScriptedGravity(sailor, enabled: true);
        TurnMatchingEntities(sailor, SearchSelf, CardinalSouth, animationId: 0);
        return true;
    }

    private void CopyCrewHatch(int row) => CopyScriptTiles(0, row, 1, 2, 18, 37);

    private bool AdvanceShipRoute(EntityScriptProxy sailor, ref ShipCrewProgress progress,
        (uint Direction, int Distance)[] route, uint animation)
    {
        while (progress.Leg < route.Length)
        {
            var leg = route[progress.Leg];
            if (!progress.Walking)
            {
                TurnMatchingEntities(sailor, SearchSelf, leg.Direction, animation);
            }

            if (!AdvanceShipWalk(sailor, ref progress, leg.Distance, stopOnCollision: true))
            {
                return false;
            }

            progress.Leg++;
        }

        progress.Leg = 0;
        return true;
    }

    private bool AdvanceShipWalk(EntityScriptProxy sailor, ref ShipCrewProgress progress, int distance, bool stopOnCollision)
    {
        if (!progress.Walking)
        {
            progress.WalkStart = BeginWalk(sailor);
            progress.Walking = true;
        }
        else if (ReachedWalkDistance(sailor, progress.WalkStart, distance, allowDetour: !stopOnCollision))
        {
            progress.Walking = false;
            return true;
        }

        // A collision can complete 0x1F even on its arming pass.
        if (stopOnCollision && sailor.ForceAdjusted != 0)
        {
            progress.Walking = false;
            return true;
        }

        return false;
    }
}
