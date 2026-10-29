#nullable enable
using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Text.Json;
using Alundra.Tests.Support;

namespace Alundra.Tests.Hero;

/// <summary>
/// E20.h1 T1: the vectors of the five starts and of the six heals of <c>ALUN_CD.EXE</c> (France) (<c>docs/plan-e20-annexe/e20-h1/disc/oracle/vec/</c>: the real code replayed from an empty memory by the MIPS machine, identical on the reruns of T0), read by
/// ADDRESS (D-H1-7, the adapter of the annex README): <c>reads</c> (the first read of an address with its size), <c>writes</c> (the last value written), the answer of the stubs (<c>0x8003BDD8</c>, the creation of an effect: a pointer or 0; <c>0x800490FC</c>, the
/// sound) and the calls they saw. A vector is replayable by a member of the DLL unless it is "binary only": <see cref="TableSize"/> (the size of the inventory table <c>[0x8017638C]</c> varies, the DLL has the constant 99), <see cref="A0NotHero"/> (the body is
/// handed another entity than the hero) or <see cref="PoolNonPrefix"/> (the creation hook answers a creation after a refusal, which no reservoir does: the pool of the binary is scanned from its start and nothing is freed between two creations of a body; T0 section 4).
/// </summary>
internal static class InstantItemsVectors
{
    internal const long HeroBase = 0x80127D30;
    internal const long StatsBase = 0x801E1000;
    internal const long InventoryBase = 0x801E2000;
    internal const long GeneratorWord = 0x80098708;
    internal const long TableSizeWord = 0x8017638C;
    internal const string CreateHook = "0x8003bdd8";
    internal const string SoundHook = "0x800490fc";

    /// <summary>The binary-only classes (a vector carries the first that applies).</summary>
    internal const string TableSize = "table_size";

    internal const string A0NotHero = "a0_not_hero";

    internal const string PoolNonPrefix = "pool_nonprefix";

    internal const string Replayable = "replayable";

    internal sealed record Vector(int Id, string Function, long[] Args, IReadOnlyDictionary<(long Address, int Size), long> Reads, IReadOnlyDictionary<(long Address, int Size), long> Writes, long[] CreateStub, IReadOnlyList<(string Hook, long[] Args)> Calls, string Label)
    {
        internal long Read(long address, int size, long fallback = 0) => Reads.TryGetValue((address, size), out var v) ? v : fallback;

        internal long Written(long address, int size, long fallback) => Writes.TryGetValue((address, size), out var v) ? v : fallback;

        /// <summary>The creations the pool answered: true for an obtained one, in the order of the calls.</summary>
        internal IReadOnlyList<bool> Obtained => CreateStub.Select(p => p != 0).ToList();

        /// <summary>The effects created by the call, in order: the arguments of the calls the hook answered with a pointer.</summary>
        internal IReadOnlyList<long[]> ObtainedCalls => Calls.Where(c => c.Hook == CreateHook).Select(c => c.Args).Where((c, i) => CreateStub[i] != 0).ToList();

        /// <summary>The pointers handed out for the obtained creations, in order.</summary>
        internal IReadOnlyList<long> ObtainedPointers => CreateStub.Where(p => p != 0).ToList();

        /// <summary>The sounds asked, in order.</summary>
        internal IReadOnlyList<int> Sounds => Calls.Where(c => c.Hook == SoundHook).Select(c => unchecked((int)c.Args[0])).ToList();

        /// <summary>The class of the vector: the first binary-only class that applies, or <see cref="Replayable"/>. <paramref name="heal"/>: the vector of a heal body (its first argument is the entity), otherwise of a start (its first argument is the item).</summary>
        internal string ClassOf(bool heal)
        {
            if (!heal && Read(TableSizeWord, 4, 99) != 99)
            {
                return TableSize;
            }

            if (heal && Args[0] != HeroBase)
            {
                return A0NotHero;
            }

            var obtained = Obtained;
            for (var i = 1; i < obtained.Count; i++)
            {
                if (obtained[i] && !obtained[i - 1])
                {
                    return PoolNonPrefix;
                }
            }

            return Replayable;
        }
    }

    /// <summary>The vectors of the file <c>vec_*_{address}.json</c>, in the order of the file.</summary>
    internal static IReadOnlyList<Vector> Load(string tag)
    {
        var directory = Path.GetDirectoryName(AnnexFiles.InstantItemsAnnex("disc/oracle/vec/README.txt"))!;
        var file = Directory.GetFiles(directory, "vec_*_" + tag + ".json").Single();
        using var document = JsonDocument.Parse(File.ReadAllText(file));
        var vectors = new List<Vector>();
        foreach (var v in document.RootElement.GetProperty("vectors").EnumerateArray())
        {
            var stubs = v.GetProperty("stubs");
            vectors.Add(new Vector(
                v.GetProperty("id").GetInt32(),
                v.GetProperty("fn").GetString()!,
                v.GetProperty("args").EnumerateArray().Select(x => x.GetInt64()).ToArray(),
                Words(v.GetProperty("reads")),
                Words(v.GetProperty("writes")),
                stubs.TryGetProperty(CreateHook, out var s) ? s.EnumerateArray().Select(x => x.GetInt64()).ToArray() : Array.Empty<long>(),
                v.GetProperty("calls").EnumerateArray().Select(c => (c[0].GetString()!, c[1].EnumerateArray().Select(x => x.GetInt64()).ToArray())).ToList(),
                v.GetProperty("label").GetString()!));
        }

        return vectors;
    }

    private static Dictionary<(long, int), long> Words(JsonElement words)
    {
        var map = new Dictionary<(long, int), long>();
        foreach (var w in words.EnumerateArray())
        {
            map[(w[0].GetInt64(), (int)w[1].GetInt64())] = w[2].GetInt64();
        }

        return map;
    }
}
