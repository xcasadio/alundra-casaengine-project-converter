using System.Text;
using Alundra.Events;
using static System.FormattableString;

namespace AlundraEventTranslator;

internal sealed class TranslationException(string message) : Exception(message);

internal static class EventTranslator
{
    // The runtime guard counts every instruction, including Break and End, before dispatch.
    private const int LegacyTickBudget = 1024;

    private enum Operation
    {
        NextTick,
        Jump,
        SetFlag,
        ClearFlag,
        LockControl,
        UnlockControl,
        IfFlagSet,
        IfFlagClear,
        WaitUntilFlagClear,
        WaitUntilFlagSet,
        End,
    }

    private readonly record struct Instruction(int Offset, int Size, Operation Kind, int Flag, long? Target)
    {
        public int Next => Offset + Size;
    }

    internal static string Translate(EventProgramDocument document, char slot, byte program)
    {
        var (context, start, end, body) = Analyze(document, slot, program);
        return Emit(context, document.MapIndex, slot, program, start, end, body);
    }

    internal static void Validate(EventProgramDocument document, char slot, byte program) =>
        Analyze(document, slot, program);

    private static (string Context, int Start, int End, Instruction[] Body) Analyze(
        EventProgramDocument document, char slot, byte program)
    {
        var context = Invariant($"map {document.MapIndex}, slot {slot}, program {program} (0x{program:X2})");
        TranslationException Refuse(string message) => new($"{context}: {message}");
        TranslationException At(int offset, string message) => Refuse(Invariant($"offset {offset} (0x{offset:X}): {message}"));

        var slotIndex = slot switch
        {
            'C' => ScriptHelper.ProgramCTick,
            'F' => ScriptHelper.ProgramFInteract,
            _ => throw Refuse("Only slots C and F are supported."),
        };

        var index = program & 0x7F;
        if (document.MapIndex < 0 || (program & 0x80) == 0 || index == 0)
        {
            throw Refuse("Expected a non-negative map ID and a nonzero local program (byte 129-255).");
        }

        var table = document.TableFor(slotIndex);
        var codes = document.Codes;
        if (table == null || codes == null || index >= table.Length)
        {
            throw Refuse("The local program entry or code blob is missing.");
        }

        var start = table[index];
        if ((uint)start >= codes.Length)
        {
            throw At(start, "The local entry is outside the code blob.");
        }

        var limit = codes.Length;
        for (var other = ScriptHelper.ProgramALoad; other <= ScriptHelper.ProgramFInteract; other++)
        {
            var entries = document.TableFor(other)
                ?? throw Refuse(Invariant($"Slot {(char)('A' + other)} has a null table; the program boundary cannot be established."));
            foreach (var entry in entries)
            {
                if (entry > start && entry < limit)
                {
                    limit = entry;
                }
            }
        }

        var instructions = new SortedDictionary<int, Instruction>();
        for (var offset = start; offset < limit;)
        {
            var raw = codes[offset];
            if ((uint)raw > byte.MaxValue || !EventOpcodeSizeTable.Entries.TryGetValue((byte)raw, out var layout))
            {
                throw At(offset, Invariant($"Unknown opcode (value {raw}, hex 0x{raw:X2})."));
            }

            var opcode = (byte)raw;
            if (layout.Size > limit - offset)
            {
                throw At(offset, Invariant($"Truncated 0x{opcode:X2} ({layout.Name}) at program boundary 0x{limit:X}."));
            }

            var operation = opcode switch
            {
                0x00 => Operation.NextTick,
                0x02 => Operation.Jump,
                0x05 => Operation.SetFlag,
                0x06 => Operation.ClearFlag,
                0x10 => Operation.LockControl,
                0x11 => Operation.UnlockControl,
                0x30 => Operation.IfFlagSet,
                0x31 => Operation.IfFlagClear,
                0x35 => Operation.WaitUntilFlagClear,
                0x36 => Operation.WaitUntilFlagSet,
                0xFF => Operation.End,
                _ => throw At(offset, Invariant($"Unsupported 0x{opcode:X2} ({layout.Name}): no verified translation or dependency binding.")),
            };

            if (slot == 'F' && operation is Operation.NextTick or Operation.WaitUntilFlagClear or Operation.WaitUntilFlagSet)
            {
                throw At(offset, Invariant($"0x{opcode:X2} can suspend; slot F restarts on every call."));
            }

            for (var position = offset + 1; position < offset + layout.Size; position++)
            {
                if ((uint)codes[position] > byte.MaxValue)
                {
                    throw At(position, Invariant($"Operand {codes[position]} of 0x{opcode:X2} at 0x{offset:X} is not a byte."));
                }
            }

            int ReadWord(int operand) => codes[offset + operand] | (codes[offset + operand + 1] << 8);

            var flag = operation is Operation.SetFlag or Operation.ClearFlag or Operation.IfFlagSet or Operation.IfFlagClear
                or Operation.WaitUntilFlagClear or Operation.WaitUntilFlagSet ? ReadWord(1) : 0;
            long? target = operation switch
            {
                Operation.Jump => (long)offset + (short)ReadWord(1),
                Operation.IfFlagSet or Operation.IfFlagClear => (long)offset + (short)ReadWord(3),
                _ => null,
            };
            instructions.Add(offset, new Instruction(offset, layout.Size, operation, flag, target));
            offset += layout.Size;
            if (operation == Operation.End)
            {
                break;
            }
        }

        var last = instructions.Values.Last();
        if (last.Kind != Operation.End)
        {
            throw At(last.Next, "Missing explicit End (0xFF) before the next program or end of the blob.");
        }

        foreach (var instruction in instructions.Values)
        {
            if (instruction.Target is not { } target)
            {
                continue;
            }

            if (target < start || target >= last.Next)
            {
                throw At(instruction.Offset, Invariant($"Target {target} is outside this program; cross-program jumps/calls are unresolved."));
            }

            if (!instructions.ContainsKey((int)target))
            {
                throw At(instruction.Offset, Invariant($"Target 0x{target:X} is not an instruction boundary."));
            }
        }

        var reachable = new HashSet<int>();
        var pending = new Stack<int>();
        pending.Push(start);
        while (pending.TryPop(out var site))
        {
            if (reachable.Add(site))
            {
                foreach (var successor in Successors(instructions[site]))
                {
                    pending.Push(successor);
                }
            }
        }

        var body = instructions.Values.Where(i => reachable.Contains(i.Offset)).ToArray();
        if (body.Length > LegacyTickBudget)
        {
            throw At(start, Invariant($"Cannot guarantee equivalence with the legacy tick budget of {LegacyTickBudget} instructions."));
        }

        // A flag wait can pass immediately. Only Break cuts an edge for the same-tick cycle check.
        var incoming = body.ToDictionary(i => i.Offset, _ => 0);
        foreach (var instruction in body.Where(i => i.Kind != Operation.NextTick))
        {
            foreach (var successor in Successors(instruction))
            {
                incoming[successor]++;
            }
        }

        var ready = new Queue<int>(body.Where(i => incoming[i.Offset] == 0).Select(i => i.Offset));
        while (ready.TryDequeue(out var site))
        {
            if (instructions[site].Kind == Operation.NextTick)
            {
                continue;
            }

            foreach (var successor in Successors(instructions[site]))
            {
                if (--incoming[successor] == 0)
                {
                    ready.Enqueue(successor);
                }
            }
        }

        foreach (var instruction in body)
        {
            if (incoming[instruction.Offset] != 0)
            {
                throw At(instruction.Offset, "A cycle can reach this instruction without an unconditional tick break.");
            }
        }

        return (context, start, last.Next, body);
    }

    private static IEnumerable<int> Successors(Instruction instruction)
    {
        if (instruction.Target is { } target)
        {
            yield return (int)target;
        }

        if (instruction.Kind is not (Operation.Jump or Operation.End))
        {
            yield return instruction.Next;
        }
    }

    private static string Emit(string context, int map, char slot, byte program, int start, int end, Instruction[] body)
    {
        var source = new StringBuilder();
        void Line(string text = "") => source.Append(text).Append('\n');
        void Statement(string text) => Line("        " + text);

        var targets = body.Where(i => i.Target.HasValue).Select(i => (int)i.Target.GetValueOrDefault()).ToHashSet();
        var labels = body.Where(i => targets.Contains(i.Offset))
            .Select((i, index) => (i.Offset, Name: Invariant($"{i.Kind}_{index + 1}")))
            .ToDictionary(label => label.Offset, label => label.Name);

        Line(Invariant($"// Migration draft: {context}, source byte range [0x{start:X}, 0x{end:X})."));
        Line("// Review before integrating; slot scheduling belongs to the caller.");
        if (slot == 'C')
        {
            Line("using System.Collections;");
        }

        Line("using Alundra.Session;");
        Line();
        Line("namespace Alundra.MigrationDrafts;");
        Line();
        Line(Invariant($"internal static class Map{map}_{slot}{program}"));
        Line("{");
        Line(slot == 'C' ? "    internal static IEnumerator Run(GameState gameState)" : "    internal static void Run(GameState gameState)");
        Line("    {");
        foreach (var instruction in body)
        {
            if (labels.TryGetValue(instruction.Offset, out var label))
            {
                Line(Invariant($"    {label}: // Source offset 0x{instruction.Offset:X}"));
            }

            var flag = Invariant($"0x{instruction.Flag:X4}u");
            var mask = Invariant($"0x{(1u << (instruction.Flag & 31)):X8}u");
            var flagValue = $"(gameState.GetFlag({flag}) & {mask})";
            string GoTo() => $"goto {labels[(int)(instruction.Target ?? throw new InvalidOperationException("Missing validated target."))]};";

            switch (instruction.Kind)
            {
                case Operation.NextTick:
                    Statement("yield return null; // Next logic tick.");
                    break;
                case Operation.Jump:
                    Statement(GoTo());
                    break;
                case Operation.SetFlag:
                    Statement($"gameState.AddFlag({flag}, {mask});");
                    break;
                case Operation.ClearFlag:
                    Statement($"gameState.SetFlag({flag}, ~{mask});");
                    break;
                case Operation.LockControl:
                    Statement("gameState.PlayerControlFlags |= GameState.PlayerControlBits.ControlLocked;");
                    break;
                case Operation.UnlockControl:
                    Statement("gameState.PlayerControlFlags &= ~GameState.PlayerControlBits.ControlLocked;");
                    break;
                case Operation.IfFlagSet:
                case Operation.IfFlagClear:
                    Statement($"if ({flagValue} {(instruction.Kind == Operation.IfFlagSet ? "!=" : "==")} 0)");
                    Statement("{");
                    Statement("    " + GoTo());
                    Statement("}");
                    Line();
                    break;
                case Operation.WaitUntilFlagClear:
                case Operation.WaitUntilFlagSet:
                    Statement($"while ({flagValue} {(instruction.Kind == Operation.WaitUntilFlagSet ? "==" : "!=")} 0)");
                    Statement("{");
                    Statement("    yield return null;");
                    Statement("}");
                    Line();
                    break;
                case Operation.End:
                    Statement(slot == 'C' ? "yield break;" : "return;");
                    break;
            }
        }

        Line("    }");
        Line("}");
        return source.ToString();
    }
}
