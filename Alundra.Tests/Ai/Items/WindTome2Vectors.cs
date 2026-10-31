#nullable enable
using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Text.Json;
using Alundra.Tests.Support;

namespace Alundra.Tests.Ai.Items;

/// <summary>
/// E20.h4e2 T1: the vectors of the oracle of the wind tome 2 (the real code of <c>ALUN_CD.EXE</c> in the MIPS machine, replayed by T0 from copies, the three MD5 identical on two runs): the 500 of the cancellation <c>0x80034EC4</c> and the 3 440 of C65 <c>0x8007AF20</c>
/// (<c>e20-h4e2/disc/vec_final1/</c>; the 2 000 of the pilot are the phase A2's). Read by address: <c>reads</c> (the first read of an address, with its size) and <c>writes</c> (the last value written), as the vectors of the other h4 bricks. The table of the slots is the one of
/// <see cref="FireTome1Vectors"/> (base <c>0x80127D30</c>, stride <c>0x294</c>).
/// </summary>
internal static class WindTome2Vectors
{
    /// <summary>The words of the effect the stub of the creation answers (<c>0x801E8000</c> + <c>0x54/0x58/0x5C</c>): the forces of the LAST effect created, the only one the "last value written" keeps.</summary>
    internal const long EffectForceX = 0x801E8054;

    internal const long EffectForceY = 0x801E8058;
    internal const long EffectForceZ = 0x801E805C;

    /// <summary>The two tables of the executable C65 reads (256 s16 each): the sine and the cosine.</summary>
    internal const long SineTable = 0x800204F0;

    internal const long CosineTable = 0x800206F0;

    internal sealed record Vector(int Id, string? Kind, bool NoAttack, long Argument, IReadOnlyDictionary<long, (int Size, long Value)> Reads, IReadOnlyDictionary<long, (int Size, long Value)> Writes,
        IReadOnlyList<(string Name, IReadOnlyList<long> Arguments)> Journal, IReadOnlyList<long> StubEffectReturns)
    {
        internal bool Read(long address) => Reads.ContainsKey(address);

        internal long ReadWord(long address, long fallback = 0) => Reads.TryGetValue(address, out var read) ? read.Value : fallback;

        internal int ReadInt(long address, int fallback = 0) => unchecked((int)(uint)ReadWord(address, (uint)fallback));

        internal bool Wrote(long address) => Writes.ContainsKey(address);

        internal long WroteWord(long address) => Writes[address].Value;

        internal int WroteInt(long address) => unchecked((int)(uint)Writes[address].Value);
    }

    /// <summary>The 500 vectors of the cancellation (277 without an effect created, 223 with).</summary>
    internal static IReadOnlyList<Vector> Cancel() => Load("disc/vec_final1/vec_cancel_wind2_80034EC4.json");

    /// <summary>The 3 440 vectors of C65 (the edges of the window, one candidate per direction, the tiny differences, 2 500 random worlds of which 108 without an attack).</summary>
    internal static IReadOnlyList<Vector> Tornado() => Load("disc/vec_final1/vec_c65_8007AF20.json");

    private static IReadOnlyList<Vector> Load(string relative)
    {
        using var document = JsonDocument.Parse(File.ReadAllText(AnnexFiles.WindTome2Annex(relative)));
        return document.RootElement.GetProperty("vectors").EnumerateArray().Select(v => new Vector(
            v.GetProperty("id").GetInt32(),
            v.TryGetProperty("kind", out var kind) ? kind.GetString() : null,
            v.TryGetProperty("noattack", out var noattack) && noattack.ValueKind == JsonValueKind.True,
            v.GetProperty("args").GetArrayLength() > 0 ? v.GetProperty("args")[0].GetInt64() : 0,
            ByAddress(v.GetProperty("reads")),
            ByAddress(v.GetProperty("writes")),
            v.TryGetProperty("journal", out var journal)
                ? journal.EnumerateArray().Select(j => (j[1].GetString()!, (IReadOnlyList<long>)j[2].EnumerateArray().Select(a => a.GetInt64()).ToList())).ToList()
                : new List<(string, IReadOnlyList<long>)>(),
            v.TryGetProperty("stub_effect_ret", out var stub) ? stub.EnumerateArray().Select(a => a.GetInt64()).ToList() : new List<long>())).ToList();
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
