using System;
using Alundra.Entities;

namespace Alundra.Events;

public sealed partial class EventProgramRunner
{
    private const int ShipIntroRecord = 0;
    private const int ShipIntroLocalProgram = 129;
    private const uint ShipIntroComplete = 860;
    private const uint ReleaseSailor11 = 0x83E8;
    private const int IntroWait60 = 61; // Success is 61 passes after the arm pass; consecutive waits share that pass.

    internal bool ShipIntroEnabled { get; init; }

    internal enum ShipIntroPhase
    {
        Arrival,
        MoveBelowDeck,
        SpawnCameraBlock,
        ReleaseSailor,
        LaunchFirstGull,
        LaunchSecondGull,
        LaunchThirdGull,
        AwaitCabinArrival,
        Complete,
    }

    internal struct ShipIntroProgress
    {
        internal ShipIntroPhase Phase;
        internal int PassesUntilNextPhase;

        internal void Schedule(ShipIntroPhase next, int afterPasses)
        {
            Phase = next;
            PassesUntilNextPhase = afterPasses;
        }
    }

    private void RunShipIntro(EntityScriptProxy logic, ref ShipIntroProgress intro)
    {
        if (intro.PassesUntilNextPhase > 0 && --intro.PassesUntilNextPhase > 0)
        {
            return;
        }

        switch (intro.Phase)
        {
            case ShipIntroPhase.Arrival:
                if (IsScenarioFlagSet(ShipIntroComplete))
                {
                    intro.Phase = ShipIntroPhase.Complete;
                    return;
                }

                SetSaveMapIdToInternalMapIndex(17, 439);
                SetSaveMapIdToInternalMapIndex(55, 443);
                CameraFollowEntity(logic, searchType: 6);
                SetPlayerControlLocked(true);
                SetEntitiesPosition(logic, SearchSelf, 804, 872, 0);
                intro.Phase = ShipIntroPhase.MoveBelowDeck;
                break;

            case ShipIntroPhase.MoveBelowDeck:
                SetEntitiesPosition(logic, SearchSelf, 444, 920, 80);
                intro.Schedule(ShipIntroPhase.SpawnCameraBlock, 6 * IntroWait60 + 2);
                break;

            case ShipIntroPhase.SpawnCameraBlock:
                SpawnEntityNextToEntity(logic, searchType: 6, recordId: ShipCameraRecord, dx: 0, dy: 64, dz: 48);
                intro.Schedule(ShipIntroPhase.ReleaseSailor, 3 * IntroWait60 + 1);
                break;

            case ShipIntroPhase.ReleaseSailor:
                SetScenarioFlag(ReleaseSailor11, true);
                CameraFollowEntity(logic, searchType: 11);
                intro.Phase = ShipIntroPhase.LaunchFirstGull;
                break;

            case ShipIntroPhase.LaunchFirstGull:
                ActivateEntity(logic, recordId: 7);
                intro.Schedule(ShipIntroPhase.LaunchSecondGull, 2 * IntroWait60 + 1);
                break;

            case ShipIntroPhase.LaunchSecondGull:
                ActivateEntity(logic, recordId: 8);
                intro.Schedule(ShipIntroPhase.LaunchThirdGull, 2 * IntroWait60 + 1);
                break;

            case ShipIntroPhase.LaunchThirdGull:
                ActivateEntity(logic, recordId: 9);
                intro.Schedule(ShipIntroPhase.AwaitCabinArrival, 2 * IntroWait60 + 3);
                break;

            case ShipIntroPhase.AwaitCabinArrival:
                if (IsScenarioFlagSet(ShipIntroComplete))
                {
                    SetPlayerControlLocked(false);
                    intro.Phase = ShipIntroPhase.Complete;
                }

                break;

            case ShipIntroPhase.Complete:
                break;

            default:
                throw new InvalidOperationException($"Unexpected ship intro phase: {intro.Phase}.");
        }
    }
}
