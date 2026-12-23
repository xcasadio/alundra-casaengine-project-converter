using System.Collections;
using System.Reflection;
using System.Runtime.Loader;
using System.Text.Json;
using Alundra.Entities;
using Alundra.Events;
using Alundra.Session;
using AlundraEventTranslator;
using Microsoft.CodeAnalysis;
using Microsoft.CodeAnalysis.CSharp;
using Xunit;

namespace Alundra.Tests.Events;

public sealed class EventTranslatorTests
{
    private const byte PilotProgram = 140;
    private const uint Interaction = 0x800C;
    private const uint Marker = 0x83E7;
    private const uint OtherAnswer = 862;
    private const uint Answer = 863;
    private const uint Guard = 871;
    private const uint OtherControlBit = 0x80000000u;

    [Fact]
    public void TranslatedTick_MatchesLegacyBranchesLoopsAndWaits()
    {
        const int start = 16;
        var document = Fixture([.. Enumerable.Repeat(0xFF, start),
            /*  0 */ 0x30, 0x67, 3, 31, 0, // Finish if 871 is set.
            /*  5 */ 0x10,
            /*  6 */ 0x36, 0xE7, 0x83,
            /*  9 */ 0x31, 0x5E, 3, 8, 0, // Skip this answer if 862 was set by another event.
            /* 14 */ 0x02, 6, 0,
            /* 17 */ 0x05, 0x5F, 3,
            /* 20 */ 0x11,
            /* 21 */ 0x00,
            /* 22 */ 0x35, 0xE7, 0x83,
            /* 25 */ 0x06, 0x5F, 3,
            /* 28 */ 0x02, 0xE4, 0xFF,
            /* 31 */ 0xFF]);
        document.EventCodesCTable[12] = start;
        var source = EventTranslator.Translate(document, 'C', PilotProgram);
        Assert.Equal(source, EventTranslator.Translate(document, 'C', PilotProgram));
        Assert.Contains("while ((gameState.GetFlag(", source);
        Assert.Contains("Next logic tick", source);
        Assert.DoesNotContain("switch", source);

        var legacy = new GameState { PlayerControlFlags = OtherControlBit };
        var compiled = new GameState { PlayerControlFlags = OtherControlBit };
        var runner = new EventProgramRunner(document, legacy);
        var entity = new EntityScriptProxy();
        entity.ProgramIndexes[ScriptHelper.ProgramCTick] = PilotProgram;
        var run = Compile<Func<GameState, IEnumerator>>(source, 'C');
        var coroutine = run(compiled);
        var steps = new List<EventTraceRecord>();
        runner.TraceSink = steps.Add;

        void Tick(int expectedPc, bool expectedYield, bool expectedLock, bool expectedAnswer)
        {
            runner.RunScript(entity, ScriptHelper.ProgramCTick);
            Assert.Equal(expectedYield, coroutine.MoveNext());
            Assert.Equal(start + expectedPc, entity.EventProgramState.CodeIndex);
            Assert.Equal(legacy.GameFlags, compiled.GameFlags);
            Assert.Equal(legacy.TemporaryFlags, compiled.TemporaryFlags);
            Assert.Equal(legacy.PlayerControlFlags, compiled.PlayerControlFlags);
            var locked = GameState.PlayerControlBits.ControlLocked;
            Assert.Equal(OtherControlBit | (expectedLock ? locked : 0), compiled.PlayerControlFlags);
            Assert.Equal(expectedAnswer, HasFlag(compiled, Answer));
        }

        Tick(6, expectedYield: true, expectedLock: true, expectedAnswer: false);
        Tick(6, expectedYield: true, expectedLock: true, expectedAnswer: false);
        Stimulus(legacy, compiled, Marker, true);
        Tick(22, expectedYield: true, expectedLock: false, expectedAnswer: true);
        Assert.Contains(steps, entry => entry.CodeIndex == start + 17);
        Tick(22, expectedYield: true, expectedLock: false, expectedAnswer: true);

        Stimulus(legacy, compiled, Marker, false);
        Tick(6, expectedYield: true, expectedLock: true, expectedAnswer: false);
        Stimulus(legacy, compiled, Marker, true);
        Stimulus(legacy, compiled, OtherAnswer, true);
        steps.Clear();
        Tick(22, expectedYield: true, expectedLock: false, expectedAnswer: false);
        Assert.Contains(steps, entry => entry.CodeIndex == start + 14);
        Assert.DoesNotContain(steps, entry => entry.CodeIndex == start + 17);

        Stimulus(legacy, compiled, Marker, false);
        Stimulus(legacy, compiled, Guard, true);
        Tick(31, expectedYield: false, expectedLock: false, expectedAnswer: false);
        Stimulus(legacy, compiled, Guard, false);
        Tick(31, expectedYield: false, expectedLock: false, expectedAnswer: false);
    }

    [Fact]
    public void TranslatedInteraction_UsesTheSameTemporaryFlagAsTheDocumentedF140()
    {
        // Synthetic blob: only the documented F:140 body at its original offset.
        const int start = 1656;
        var document = Fixture([.. Enumerable.Repeat(0xFF, start), 0x05, 0x0C, 0x80, 0xFF]);
        document.EventCodesFTable[12] = start;
        var source = EventTranslator.Translate(document, 'F', PilotProgram);
        Assert.Contains("source byte range [0x678, 0x67C)", source);
        var run = Compile<Action<GameState>>(source, 'F');
        var legacy = new GameState();
        var compiled = new GameState();
        var runner = new EventProgramRunner(document, legacy);
        var entity = new EntityScriptProxy();
        entity.ProgramIndexes[ScriptHelper.ProgramFInteract] = PilotProgram;
        Stimulus(legacy, compiled, 0x800D, true);
        for (var i = 0; i < 2; i++)
        {
            Stimulus(legacy, compiled, Interaction, false);
            runner.RunScript(entity, ScriptHelper.ProgramFInteract);
            run(compiled);
            Assert.True(HasFlag(compiled, Interaction));
            Assert.Equal(legacy.TemporaryFlags, compiled.TemporaryFlags);
            Assert.Equal(legacy.GameFlags, compiled.GameFlags);
        }
    }

    public static TheoryData<int[], string> Refusals => new()
    {
        { new[] { 0xFE, 0xFF }, "Unknown opcode" },
        { new[] { 0x30, 0x67, 3 }, "Truncated 0x30" },
        { new[] { 0x05, 256, 3, 0xFF }, "is not a byte" },
        { new[] { 0x02, 1, 0, 0xFF }, "not an instruction boundary" },
        { new[] { 0x02, 0xFF, 0xFF, 0xFF }, "cross-program jumps/calls are unresolved" },
        { new[] { 0x02, 4, 0, 0xFF, 0x05, 12, 128, 0xFF }, "outside this program" },
        { new[] { 0x02, 4, 0, 0xFE, 0xFF }, "Unknown opcode" },
        { new[] { 0x0D, 0x81, 1, 0xFF }, "no verified translation or dependency binding" },
        { new[] { 0x05, 12, 128 }, "Missing explicit End" },
        { new[] { 0x36, 12, 128, 0x02, 0xFD, 0xFF, 0xFF }, "without an unconditional tick break" },
        { new[] { 0x00, 0x02, 0, 0, 0xFF }, "without an unconditional tick break" },
    };

    [Theory]
    [MemberData(nameof(Refusals))]
    public void RefusalReportsContextAndNeverCreatesSource(int[] codes, string reason)
    {
        var directory = Directory.CreateTempSubdirectory("alundra-translation-");
        try
        {
            var (input, output) = Paths(directory, Fixture(codes));
            using var error = new StringWriter();
            Assert.Equal(1, Program.Run([input, "C", "140", output], TextWriter.Null, error));
            Assert.Contains(input, error.ToString());
            Assert.Contains("map 389, slot C, program 140 (0x8C): offset", error.ToString());
            Assert.Contains(reason, error.ToString());
            Assert.Equal(input, Assert.Single(Directory.EnumerateFiles(directory.FullName)));
        }
        finally
        {
            directory.Delete(recursive: true);
        }
    }

    [Fact]
    public void AnotherSlotsEntryIsABoundaryNotACallTarget()
    {
        var document = Fixture(0x02, 4, 0, 0xFF, 0x05, 0x0C, 0x80, 0xFF);
        document.EventCodesFTable[12] = 4;
        var failure = Assert.Throws<TranslationException>(() => EventTranslator.Translate(document, 'C', PilotProgram));
        Assert.Contains("Target 4 is outside this program", failure.Message);

        document.EventCodesFTable[12] = 2;
        failure = Assert.Throws<TranslationException>(() => EventTranslator.Translate(document, 'C', PilotProgram));
        Assert.Contains("Truncated 0x02", failure.Message);
    }

    [Theory]
    [InlineData(12)]
    [InlineData(128)]
    public void DoesNotFallBackToTheLocalTableForNonScriptOrGlobalIds(byte program)
    {
        var failure = Assert.Throws<TranslationException>(() => EventTranslator.Translate(Fixture(0xFF), 'C', program));
        Assert.Contains("nonzero local program", failure.Message);
    }

    [Fact]
    public void DoesNotTreatInteractionAsAResumableTick()
    {
        var failure = Assert.Throws<TranslationException>(() => EventTranslator.Translate(Fixture(0x00, 0xFF), 'F', PilotProgram));
        Assert.Contains("slot F restarts on every call", failure.Message);
    }

    [Fact]
    public void RefusesProgramsThatCouldExceedTheLegacyTickBudget()
    {
        var size = EventProgramRunner.ProductionLoopBudget;
        var fits = Fixture([.. Enumerable.Repeat(0x10, size - 1), 0xFF]);
        Assert.Contains("yield break", EventTranslator.Translate(fits, 'C', PilotProgram));
        var exceeds = Fixture([.. Enumerable.Repeat(0x10, size), 0xFF]);
        Assert.Contains("legacy tick budget", Assert.Throws<TranslationException>(() => EventTranslator.Translate(exceeds, 'C', PilotProgram)).Message);
    }

    [Fact]
    public void CommandPublishesDeterministicallyAndNeverReplacesAnExistingSource()
    {
        var directory = Directory.CreateTempSubdirectory("alundra-translation-");
        try
        {
            var (input, output) = Paths(directory, Fixture(0x05, 0x0C, 0x80, 0xFF));
            var secondOutput = Path.Combine(directory.FullName, "second.cs");
            using var error = new StringWriter();
            Assert.Equal(0, Program.Run([input, "F", "140", output], TextWriter.Null, error));
            Assert.Equal(0, Program.Run([input, "F", "140", secondOutput], TextWriter.Null, error));
            Assert.Equal(File.ReadAllBytes(output), File.ReadAllBytes(secondOutput));

            const string maintained = "// reviewed and edited by hand";
            File.WriteAllText(output, maintained);
            Assert.Equal(1, Program.Run([input, "F", "140", output], TextWriter.Null, error));
            Assert.Contains(output, error.ToString());
            Assert.Equal(maintained, File.ReadAllText(output));
            Assert.Equal(3, Directory.EnumerateFiles(directory.FullName).Count());
        }
        finally
        {
            directory.Delete(recursive: true);
        }
    }

    private static EventProgramDocument Fixture(params int[] codes) => new()
    {
        MapIndex = 389,
        EventCodesCTable = new int[13],
        EventCodesFTable = new int[13],
        Codes = codes,
    };

    private static (string Input, string Output) Paths(DirectoryInfo directory, EventProgramDocument document)
    {
        var input = Path.Combine(directory.FullName, "synthetic.events.json");
        File.WriteAllText(input, JsonSerializer.Serialize(document));
        return (input, Path.Combine(directory.FullName, "translated.cs"));
    }

    private static T Compile<T>(string source, char slot) where T : Delegate
    {
        var platformAssemblies = AppContext.GetData("TRUSTED_PLATFORM_ASSEMBLIES") as string
            ?? throw new InvalidOperationException("The test host did not supply platform assembly references.");
        var references = platformAssemblies.Split(Path.PathSeparator).Append(typeof(GameState).Assembly.Location)
            .Distinct().Select(path => MetadataReference.CreateFromFile(path));
        var compilation = CSharpCompilation.Create($"MigrationDraft{slot}",
            [CSharpSyntaxTree.ParseText(source)], references,
            new CSharpCompilationOptions(OutputKind.DynamicallyLinkedLibrary,
                generalDiagnosticOption: ReportDiagnostic.Error));
        using var image = new MemoryStream();
        var result = compilation.Emit(image);
        Assert.True(result.Success, string.Join(Environment.NewLine, result.Diagnostics));
        image.Position = 0;
        var assembly = AssemblyLoadContext.Default.LoadFromStream(image);
        var type = assembly.GetType($"Alundra.MigrationDrafts.Map389_{slot}140", throwOnError: true)!;
        var method = type.GetMethod("Run", BindingFlags.NonPublic | BindingFlags.Static)!;
        return method.CreateDelegate<T>();
    }

    private static bool HasFlag(GameState state, uint flag) => (state.GetFlag(flag) & (1u << (int)(flag & 31))) != 0;

    private static void Stimulus(GameState legacy, GameState compiled, uint flag, bool set)
    {
        var mask = 1u << (int)(flag & 31);
        foreach (var state in new[] { legacy, compiled })
        {
            if (set)
            {
                state.AddFlag(flag, mask);
            }
            else
            {
                state.SetFlag(flag, ~mask);
            }
        }
    }
}
