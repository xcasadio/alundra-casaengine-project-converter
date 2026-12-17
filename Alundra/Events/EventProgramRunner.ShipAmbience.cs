namespace Alundra.Events;

public sealed partial class EventProgramRunner
{
    private const int ShipAmbienceRecord = 6;
    private const int ShipAmbienceLocalProgram = 135;
    private const int ShipAmbienceSound = 300;
    private static readonly int[] ShipAmbienceWaits = [120, 10, 240, 120, 120, 50, 120];

    internal bool ShipAmbienceEnabled { get; init; }

    internal struct ShipAmbienceProgress
    {
        internal int NextCue;
        internal int PassesUntilCue;
    }

    private void RunShipAmbience(ref ShipAmbienceProgress progress)
    {
        if (progress.PassesUntilCue > 0 && --progress.PassesUntilCue > 0)
        {
            return;
        }

        PlayScriptSound2(ShipAmbienceSound);
        progress.PassesUntilCue = PassesAfterWait(ShipAmbienceWaits[progress.NextCue]) + 1; // Wait, then Break.
        progress.NextCue = (progress.NextCue + 1) % ShipAmbienceWaits.Length;
    }
}
