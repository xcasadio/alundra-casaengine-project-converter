#nullable enable
using System;
using Alundra.Entities;

namespace Alundra.Events;

public sealed partial class EventProgramRunner
{
    private const int Sailor12Map = 389;
    private const int Sailor12Record = 12;
    private const int Sailor12LocalProgram = 140;
    private const uint Sailor12IntroComplete = 860;
    private const uint Sailor12CabinAnswer = 863;
    private const uint Sailor12VisitGuard = 871;
    private const uint Sailor12InteractRequested = 0x800C;
    private const uint Sailor12QuestionDisplayed = 0x83E7;
    private const uint Sailor11ReleasedWalk = 0x83E9;
    private const int CabinDoorRecord = 18;
    private const int SearchSelf = 0x80;
    private const int SearchPlayer = 0x81;
    private const uint South = 0;
    private const uint West = 8;
    private const uint East = 24;

    // Installed by WorldProxy. Standalone interpreter callers remain usable as the legacy oracle.
    internal bool Sailor12Enabled { get; init; }

    private static readonly (uint Direction, int Distance, bool AllowsDetour)[] Sailor12Walk =
    {
        (South, 16, false), (West, 120, false), (South, 16, false), (West, 24, false),
        (South, 96, false), (East, 120, true), (South, 48, false), (West, 72, false),
    };

    internal enum Sailor12Stage
    {
        Start,
        AwaitWalkRelease,
        WalkToCabin,
        AwaitInteraction,
        OpenQuestion,
        AwaitQuestionMarker,
        AwaitChoice,
        OpenReply,
        AwaitReplyClose,
        OpenGuardGreeting,
        AwaitGuardGreetingClose,
    }

    internal struct Sailor12Progress
    {
        internal Sailor12Stage Stage;
        internal int Leg;
        internal bool LegStarted;
        internal (int X, int Y) LegStart;
        internal int ReplySlot;
    }

    private void RunSailor12Tick(EntityScriptProxy sailor, ref Sailor12Progress progress)
    {
        while (true)
        {
            switch (progress.Stage)
            {
                case Sailor12Stage.Start:
                    progress.Stage = IsScenarioFlagSet(Sailor12IntroComplete)
                        ? Sailor12Stage.AwaitInteraction
                        : Sailor12Stage.AwaitWalkRelease;
                    break;

                case Sailor12Stage.AwaitWalkRelease:
                    if (!IsScenarioFlagSet(Sailor11ReleasedWalk))
                    {
                        return;
                    }

                    CameraFollowEntity(sailor, Sailor12Record);
                    progress.Stage = Sailor12Stage.WalkToCabin;
                    break;

                case Sailor12Stage.WalkToCabin:
                    if (!WalkSailor12ToCabin(sailor, ref progress))
                    {
                        return;
                    }

                    TurnMatchingEntities(sailor, SearchSelf, South, animationId: 0);
                    ActivateEntity(sailor, CabinDoorRecord);
                    progress.Stage = Sailor12Stage.AwaitInteraction;
                    break;

                case Sailor12Stage.AwaitInteraction:
                    if (!IsScenarioFlagSet(Sailor12InteractRequested))
                    {
                        return;
                    }

                    SetPlayerControlLocked(true);
                    AnimateMatchingEntities(sailor, SearchPlayer, 0);
                    FacePlayer(sailor);
                    progress.Stage = IsScenarioFlagSet(Sailor12VisitGuard)
                        ? Sailor12Stage.OpenGuardGreeting
                        : Sailor12Stage.OpenQuestion;
                    break;

                case Sailor12Stage.OpenQuestion:
                    if (!TryOpenSailor12Dialogue(sailor, slot: 1))
                    {
                        return;
                    }

                    _worldContext.DialogueDirector?.SetCloseMask(4);
                    progress.Stage = Sailor12Stage.AwaitQuestionMarker;
                    break;

                case Sailor12Stage.AwaitQuestionMarker:
                    if (!IsScenarioFlagSet(Sailor12QuestionDisplayed))
                    {
                        return;
                    }

                    progress.Stage = Sailor12Stage.AwaitChoice;
                    break;

                case Sailor12Stage.AwaitChoice:
                    if (PollDialogueChoice() is not { } answer)
                    {
                        return;
                    }

                    _worldContext.DialogueDirector?.RequestScriptClose();
                    progress.ReplySlot = answer != 0 ? 2 : 3;
                    progress.Stage = Sailor12Stage.OpenReply;
                    break;

                case Sailor12Stage.OpenReply:
                    // TryOpenDialog retries until the original box has closed.
                    if (!TryOpenSailor12Dialogue(sailor, progress.ReplySlot))
                    {
                        return;
                    }

                    progress.Stage = Sailor12Stage.AwaitReplyClose;
                    break;

                case Sailor12Stage.AwaitReplyClose:
                    if (!IsDialogueClosed())
                    {
                        return;
                    }

                    SetScenarioFlag(Sailor12QuestionDisplayed, false);
                    SetScenarioFlag(Sailor12InteractRequested, false);
                    SetScenarioFlag(Sailor12CabinAnswer, true);
                    SetPlayerControlLocked(false);
                    progress.Stage = Sailor12Stage.AwaitInteraction;
                    break;

                case Sailor12Stage.OpenGuardGreeting:
                    if (!TryOpenSailor12Dialogue(sailor, slot: 9))
                    {
                        return;
                    }

                    progress.Stage = Sailor12Stage.AwaitGuardGreetingClose;
                    break;

                case Sailor12Stage.AwaitGuardGreetingClose:
                    if (!IsDialogueClosed())
                    {
                        return;
                    }

                    SetScenarioFlag(Sailor12InteractRequested, false);
                    SetPlayerControlLocked(false);
                    progress.Stage = Sailor12Stage.AwaitInteraction;
                    break;

                default:
                    throw new InvalidOperationException($"Unexpected sailor 12 stage: {progress.Stage}.");
            }
        }
    }

    private bool WalkSailor12ToCabin(EntityScriptProxy sailor, ref Sailor12Progress progress)
    {
        while (progress.Leg < Sailor12Walk.Length)
        {
            var (direction, distance, allowsDetour) = Sailor12Walk[progress.Leg];
            if (!progress.LegStarted)
            {
                TurnMatchingEntities(sailor, SearchSelf, direction, animationId: 1);
                progress.LegStart = BeginWalk(sailor);
                progress.LegStarted = true;
            }
            else if (ReachedWalkDistance(sailor, progress.LegStart, distance, allowsDetour))
            {
                progress.Leg++;
                progress.LegStarted = false;
                continue;
            }

            // Collision-sensitive legs can finish even on entry, and the next leg starts this tick.
            if (allowsDetour || sailor.ForceAdjusted == 0)
            {
                return false;
            }

            progress.Leg++;
            progress.LegStarted = false;
        }

        return true;
    }

    private bool TryOpenSailor12Dialogue(EntityScriptProxy sailor, int slot)
        => TryOpenDialog(0x80 | slot, controlMode: 1, opcode: 0x0D, opcodeName: "Dialog", sailor);
}
