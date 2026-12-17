using Alundra.Tests.Arcs;
using Alundra.Tests.Support;
using Xunit;

namespace Alundra.Tests.Dialogues;

public sealed class DialogueExportDifferentialTests
{
    [Theory]
    [InlineData(0, "M389_S002", 54)]
    [InlineData(1, "M389_S003", 47)]
    public void SailorTwelveChoicesMatchLegacyWithoutInterpretingNativeSlots(int choice, string replyNode, int replyOffset)
    {
        using var pilot = new Sailor12PilotTests();
        pilot.CompareExportedChoiceWithLegacy(DialogueTestAssets.FindExportRoot(), choice, replyNode, replyOffset);
    }

    [Fact]
    public void Map168DialogueMatchesLegacyThroughContentionAndReopen() =>
        Map168InteractionTests.CompareExportedDialogueWithLegacy(DialogueTestAssets.FindExportRoot());
}
