using Alundra.Entities;

namespace Alundra.Events;

public sealed partial class EventProgramRunner
{
    private const int ShortPatrolRecord = 13;
    private const int LongPatrolRecord = 14;
    private const int LastShipSailorRecord = 17;
    private const int LocalShipSailorProgramOffset = 128;

    internal bool ShipSailorRoutinesEnabled { get; init; }

    internal struct ShipSailorPatrolProgress
    {
        internal bool Started;
        internal (int X, int Y)? WalkStart;
    }

    private static bool IsShipSailorLoad(EntityScriptProxy entity, int slot) =>
        slot == ScriptHelper.ProgramALoad
        && entity.EntityRefId is >= DeckSailorRecord and <= LastShipSailorRecord
        && entity.ProgramIndexes[slot] == LocalShipSailorProgramOffset + entity.EntityRefId;

    private static int GetShipSailorPatrolDistance(EntityScriptProxy entity, int slot) =>
        slot != ScriptHelper.ProgramCTick ? 0 : (entity.EntityRefId, entity.ProgramIndexes[slot]) switch
        {
            (ShortPatrolRecord, 141) => 180,
            (LongPatrolRecord, 142) => 192,
            _ => 0,
        };

    private void InitializeShipSailor(int record, EntityScriptProxy sailor, EventProgramState state)
    {
        sailor.TargetAnimationId = record switch
        {
            DeckSailorRecord or Sailor12Record => 0,
            ShortPatrolRecord or LongPatrolRecord => 1,
            HatchSailorRecord => 5,
            _ => 9,
        };
        state.Parameters[1] = 0;

        if (!IsScenarioFlagSet(ShipIntroComplete))
        {
            return;
        }

        switch (record)
        {
            case DeckSailorRecord:
                SetEntitiesPosition(sailor, SearchSelf, 564, 376, 160);
                sailor.TargetAnimationId = 1;
                break;

            case Sailor12Record:
                SetEntitiesPosition(sailor, SearchSelf, 468, 832, 128);
                sailor.TargetDirection = South;
                break;

            case HatchSailorRecord:
                state.Result = 1; // A writes the shared A/D/E/F result, not the owner's C result.
                _worldContext.DestroyEntity(sailor);
                break;
        }
    }

    private void RunShipSailorPatrol(EntityScriptProxy sailor, EventProgramState state, int distance)
    {
        ref var progress = ref state.ShipSailorPatrol;
        if (!progress.Started)
        {
            progress.Started = true;
            state.Parameters[1] = 0;
            return;
        }

        if (progress.WalkStart is not { } origin)
        {
            progress.WalkStart = BeginWalk(sailor);
            return;
        }

        if (ReachedWalkDistance(sailor, origin, distance, allowDetour: true))
        {
            ReverseScriptDirection(sailor);
            progress.WalkStart = null;
            state.Parameters[1] = 0; // Restart reaches the opening Break in this pass.
        }
    }
}
