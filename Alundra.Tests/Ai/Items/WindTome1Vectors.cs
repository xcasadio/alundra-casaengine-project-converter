#nullable enable
using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Text.Json;
using Alundra.Tests.Support;

namespace Alundra.Tests.Ai.Items;

/// <summary>
/// E20.h4e1 T1: the 800 vectors of the oracle of the pilot <c>0x80035EB0</c> of the wind tome 1 (the real code of <c>ALUN_CD.EXE</c> in the MIPS machine, the query <c>0x8003AF70</c>, its sort <c>0x8003AE04</c>, the guard <c>0x800351B8</c> and the cancel dispatcher <c>0x800350C0</c> being the real code;
/// replayed by T0 from copies, identical on two runs: <c>e20-h4e1/disc/vec/</c>). Read by address, as the vectors of the other h4 bricks: <c>reads</c> (the first read of an address, with its size) and <c>writes</c> (the last value written). The stub of the birth <c>0x80039F58</c> answers
/// <c>stub_spawn_ret</c> (a pointer into the table, 0 for a refusal) and journals its arguments in <c>spawn_calls</c>; the destruction <c>0x8003A774</c> journals its argument in <c>destroy_calls</c>.
/// </summary>
internal static class WindTome1Vectors
{
    internal const long EntityBase = 0x80127D30;
    internal const long EntityStride = 0x294;
    internal const long CountWord = 0x80134360;
    internal const long GeneratorWord = 0x80098708;

    // The words of the pilot: the item in use, its phase and counter, the last target (a pointer).
    internal const long Phase = 0x80127160;
    internal const long Counter = 0x8012715C;
    internal const long ItemInUse = 0x80127164;
    internal const long LastTarget = 0x8012712C;

    /// <summary>The table <c>0x800235E0</c> read by the code: nine <c>u16</c>.</summary>
    internal const long TableBase = 0x800235E0;

    /// <summary>The address of the word <paramref name="offset"/> of the slot <paramref name="slot"/> of the table of entities.</summary>
    internal static long Word(int slot, int offset) => EntityBase + EntityStride * slot + offset;

    /// <summary>The slot an address of the table belongs to (a pointer: 0 is no pointer, slot 0).</summary>
    internal static int SlotOf(long address) => address == 0 ? 0 : (int)((address - EntityBase) / EntityStride);

    /// <summary>True when the address is a word of an entity of the table (64 slots).</summary>
    internal static bool IsEntityWord(long address) => address >= EntityBase && address < EntityBase + 64 * EntityStride;

    /// <summary>One vector: the words the code read and wrote, the birth the stub answered, the births asked (<c>SpawnWarpEntity(caller, page, type, x, y, z, direction)</c>) and the destructions asked.</summary>
    internal sealed record Vector(int Id, int Return, IReadOnlyDictionary<long, (int Size, long Value)> Reads, IReadOnlyDictionary<long, (int Size, long Value)> Writes, long SpawnReturn, IReadOnlyList<IReadOnlyList<long>> SpawnCalls, IReadOnlyList<long> DestroyCalls)
    {
        internal bool Read(long address) => Reads.ContainsKey(address);

        internal long ReadWord(long address, long fallback = 0) => Reads.TryGetValue(address, out var read) ? read.Value : fallback;

        internal int ReadInt(long address, int fallback = 0) => unchecked((int)(uint)ReadWord(address, (uint)fallback));

        internal bool Wrote(long address) => Writes.ContainsKey(address);

        internal long WroteWord(long address) => Writes[address].Value;

        internal int WroteInt(long address) => unchecked((int)(uint)Writes[address].Value);
    }

    /// <summary>The 800 vectors of the pilot (seed 20261018).</summary>
    internal static IReadOnlyList<Vector> Driver()
    {
        using var document = JsonDocument.Parse(File.ReadAllText(AnnexFiles.WindTome1Annex("disc/vec/vec_wind1_80035EB0.json")));
        return document.RootElement.GetProperty("vectors").EnumerateArray().Select(v => new Vector(
            v.GetProperty("id").GetInt32(),
            unchecked((int)v.GetProperty("ret").GetInt64()),
            ByAddress(v.GetProperty("reads")),
            ByAddress(v.GetProperty("writes")),
            v.GetProperty("stub_spawn_ret").GetInt64(),
            v.GetProperty("spawn_calls").EnumerateArray().Select(c => (IReadOnlyList<long>)c.EnumerateArray().Select(a => a.GetInt64()).ToList()).ToList(),
            v.GetProperty("destroy_calls").EnumerateArray().Select(a => a.GetInt64()).ToList())).ToList();
    }

    private static Dictionary<long, (int Size, long Value)> ByAddress(JsonElement words)
    {
        var map = new Dictionary<long, (int, long)>();
        foreach (var word in words.EnumerateArray())
        {
            map[word[0].GetInt64()] = (word[1].GetInt32(), word[2].GetInt64());
        }

        return map;
    }
}
