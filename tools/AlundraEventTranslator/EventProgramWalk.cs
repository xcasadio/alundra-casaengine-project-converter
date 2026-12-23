using Alundra.Events;

namespace AlundraEventTranslator;

// Shared control-flow approximation from StoryChainOpcodeAudit. Both conditional outcomes are visited.
internal static class EventProgramWalk
{
    internal static Dictionary<int, int> Walk(EventProgramDocument document, int entry, HashSet<(char, int)>? extraRoots = null)
    {
        var codes = document.Codes;
        var count = codes.Length;
        var seen = new Dictionary<int, int>();
        var marks = new HashSet<int>();
        var returnUsers = new HashSet<int>();
        var work = new Stack<int>();
        work.Push(entry);
        int Byte(int index) => index >= 0 && index < count ? codes[index] : 0;
        int S16(int lo, int hi) => (short)(Byte(lo) | (Byte(hi) << 8));

        while (true)
        {
            while (work.Count > 0)
            {
                var pc = work.Pop();
                while (pc >= 0 && pc < count && !seen.ContainsKey(pc))
                {
                    var op = codes[pc];
                    seen[pc] = op;
                    if (!EventOpcodeSizeTable.Entries.TryGetValue((byte)op, out var entryInfo)
                        || entryInfo.Size == 0 || entryInfo.Size > count - pc || op == 0xFF)
                    {
                        break;
                    }

                    var size = entryInfo.Size;
                    var jumped = false;
                    var stop = false;
                    switch (op)
                    {
                        case 0x02:
                            pc += S16(pc + 1, pc + 2);
                            jumped = true;
                            break;
                        case 0x03:
                        case 0x04:
                            work.Push(pc + S16(pc + 1, pc + 2));
                            break;
                        case 0x30:
                        case 0x31:
                            work.Push(pc + S16(pc + 3, pc + 4));
                            break;
                        case 0x74:
                            work.Push(pc + S16(pc + 1, pc + 2));
                            break;
                        case 0x57:
                        case 0x58:
                            for (var direction = 0; direction < 4; direction++)
                            {
                                work.Push(pc + S16(pc + 1 + 2 * direction, pc + 2 + 2 * direction));
                            }

                            stop = true;
                            break;
                        case 0x78:
                            marks.Add(pc + 3);
                            pc += S16(pc + 1, pc + 2);
                            jumped = true;
                            break;
                        case 0x79:
                            marks.Add(pc + 3);
                            work.Push(pc + S16(pc + 1, pc + 2));
                            break;
                        case 0x7B:
                        case 0x7C:
                            marks.Add(pc + 5);
                            work.Push(pc + S16(pc + 3, pc + 4));
                            break;
                        case 0x7D:
                            returnUsers.Add(pc);
                            stop = true;
                            break;
                        case 0x7E:
                        case 0x7F:
                        case 0x80:
                        case 0x81:
                            returnUsers.Add(pc);
                            break;
                        case 0x49:
                            pc = entry;
                            jumped = true;
                            break;
                        case 0x4B:
                            work.Push(entry);
                            break;
                        case 0x40:
                            if (Byte(pc + 1) is >= 2 and <= 5)
                            {
                                extraRoots?.Add(((char)('A' + Byte(pc + 1)), Byte(pc + 2) & 0x7F));
                            }

                            break;
                    }

                    if (stop)
                    {
                        break;
                    }

                    if (!jumped)
                    {
                        pc += size;
                    }
                }
            }

            if (returnUsers.Count > 0)
            {
                var fresh = marks.Where(mark => !seen.ContainsKey(mark)).ToList();
                if (fresh.Count > 0)
                {
                    foreach (var mark in fresh)
                    {
                        work.Push(mark);
                    }

                    continue;
                }
            }

            break;
        }

        return seen;
    }
}
