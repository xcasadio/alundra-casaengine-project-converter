#nullable enable
using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Text.Json;
using Alundra.Tests.Support;

namespace Alundra.Tests.Ai.Items;

/// <summary>
/// E20.h4f1 T1: the vectors of the oracle of the water tome 1 (the real code of <c>ALUN_CD.EXE</c> in the MIPS machine, replayed by T0 and T0r from copies, identical on two runs): the 500 of the cancellation <c>0x80034C54</c>, the 504 of the heal <c>0x80032F84</c> and the 4 050 of C75 <c>0x8007BD8C</c>
/// (<c>e20-h4f1/disc/vec/</c>; the 4 120 of the pilot are the phase A2's, the 504 of the full heal <c>0x80033274</c> are h4f2's). Read by address: <c>reads</c> (the first read of an address, with its size) and <c>writes</c> (the last value written), as the vectors of the other h4 bricks. The table of the slots is the one of
/// <see cref="FireTome1Vectors"/> (base <c>0x80127D30</c>, stride <c>0x294</c>). The vectors flagged <c>binary_only</c> (a non-zero <c>+0x1B8</c> or <c>+0x28</c> of a destroyed entity, a heal whose first argument is not the hero, the C75 paths the DLL has no member for) are skipped by their flag.
/// </summary>
internal static class WaterTome1Vectors
{
    /// <summary>The words the stub of the creation answers (<c>0x801E8000</c> + <c>0x54/0x58/0x5C</c>): the forces of the LAST effect created, the only one the "last value written" keeps.</summary>
    internal const long EffectForceX = 0x801E8054;

    internal const long EffectForceY = 0x801E8058;
    internal const long EffectForceZ = 0x801E805C;

    /// <summary>The halfword of the pad (<c>0x80126F28</c>): the Circle is the bit <c>0x20</c>, read as a halfword.</summary>
    internal const long PadWord = 0x80126F28;

    /// <summary>A vector: the first read and the last write of each address, the journal of the stubs and, for the heal, the mask of the creations the stub answered (<c>effect_mask</c>, the bit i for the i-th creation tried; null: all).</summary>
    internal sealed record Vector(int Id, string? Kind, bool BinaryOnly, bool A0IsHero, long? EffectMask, long Argument, IReadOnlyDictionary<long, (int Size, long Value)> Reads, IReadOnlyDictionary<long, (int Size, long Value)> Writes,
        IReadOnlyList<(string Name, IReadOnlyList<long> Arguments)> Journal, int Return = 0, IReadOnlyDictionary<int, long>? SpawnReturns = null)
    {
        internal bool Read(long address) => Reads.ContainsKey(address);

        internal long ReadWord(long address, long fallback = 0) => Reads.TryGetValue(address, out var read) ? read.Value : fallback;

        internal int ReadInt(long address, int fallback = 0) => unchecked((int)(uint)ReadWord(address, (uint)fallback));

        internal bool Wrote(long address) => Writes.ContainsKey(address);

        internal long WroteWord(long address) => Writes[address].Value;

        internal int WroteInt(long address) => unchecked((int)(uint)Writes[address].Value);
    }

    /// <summary>The 500 vectors of the cancellation (338 comparable).</summary>
    internal static IReadOnlyList<Vector> Cancel() => Load("disc/vec/vec_cancel_water_80034C54.json");

    /// <summary>The 504 vectors of the heal of the water tome 1 (336 not flagged: 168 with a mask a real reservoir reproduces).</summary>
    internal static IReadOnlyList<Vector> Heal() => Load("disc/vec/vec_heal_water_80032F84.json");

    /// <summary>The 4 050 vectors of C75 (the orbit, the release, the flight and the 50 of the release by range).</summary>
    internal static IReadOnlyList<Vector> Orb() => Load("disc/vec/vec_c75_8007BD8C.json");

    /// <summary>
    /// E20.h4f1 T1 bis: the 4 120 vectors of the pilot <c>0x80035790</c> (the argument is the item, 45 or 46; 2 452 of the item <c>0x2D</c>, h4f1's, 1 668 of <c>0x2E</c>, h4f2's): the answer <c>ret</c>, the pointer the stub of the birth answered by type (<c>stub_spawn_ret</c>), the guard, the general cancellation, the cancellation of the water, the heal <c>0x80032F84</c> and
    /// <c>DestroyEntityNoFx</c> being the real code, the birth, the creation of an effect (with its <c>effect_mask</c>) and the sound journalling stubs.
    /// </summary>
    internal static IReadOnlyList<Vector> Driver() => Load("disc/vec/vec_water1_driver_80035790.json");

    /// <summary>
    /// E20.h4f1 T1 bis: the cells the oracle poked for each vector of the pilot, <c>[slot, status, type, +0x290]</c> for the slots 1 to the count plus two (<c>t1bis/driver_cells.json</c>, from the dump of the instrumented copy of <c>vec_water1.py</c>, <c>t0/instrument_vec.py</c>, which makes the same five files; <c>t1bis/make_cells.py</c> cross-checks it against the 14 783 words the vectors read).
    /// The vectors list only the words the code READ: the sweep of the phase 2 does not read the status, so the status is known only here.
    /// </summary>
    internal static IReadOnlyDictionary<int, int[][]> DriverCells()
    {
        using var document = JsonDocument.Parse(File.ReadAllText(AnnexFiles.WaterTome1Annex("t1bis/driver_cells.json")));
        return document.RootElement.EnumerateObject().ToDictionary(p => int.Parse(p.Name, System.Globalization.CultureInfo.InvariantCulture), p => p.Value.EnumerateArray().Select(c => c.EnumerateArray().Select(x => x.GetInt32()).ToArray()).ToArray());
    }

    /// <summary>E20.h4f2 T1: the 8 603 vectors of the pilot for the argument <c>0x2E</c> (<c>e20-h4f2/disc/vec/vec_water2_driver_80035790.json</c>), the same format.</summary>
    internal static IReadOnlyList<Vector> Water2Driver() => LoadPath(AnnexFiles.WaterTome2Annex("disc/vec/vec_water2_driver_80035790.json"));

    /// <summary>E20.h4f2 T1: the 700 vectors of the cancellation <c>0x80034C54</c> replayed by T0 of h4f2.</summary>
    internal static IReadOnlyList<Vector> Water2Cancel() => LoadPath(AnnexFiles.WaterTome2Annex("disc/vec/vec_water2_cancel_80034C54.json"));

    /// <summary>E20.h4f2 T1: the 1 785 vectors of the full heal <c>0x80033274</c> (1 190 not flagged <c>binary_only</c>, 910 of them with a mask a real reservoir reproduces).</summary>
    internal static IReadOnlyList<Vector> HealFull() => LoadPath(AnnexFiles.WaterTome2Annex("disc/vec/vec_water2_heal_full_80033274.json"));

    /// <summary>
    /// E20.h4f2 T1: the cells of the 8 603 vectors of the water-2 pilot, <c>[slot, status, type, +0x290]</c> for the slots 1 to the count plus two (<c>t1/driver_cells.json</c> by <c>t1/make_cells.py</c>: the status is the vector's own <c>slot_status</c>, the type and the duration the words the vector read, 0 for a word the code never read).
    /// The vectors of the argument <c>0x2E</c> of the file of h4f1 take <see cref="DriverCells"/>.
    /// </summary>
    internal static IReadOnlyDictionary<int, int[][]> Water2DriverCells()
    {
        using var document = JsonDocument.Parse(File.ReadAllText(AnnexFiles.WaterTome2Annex("t1/driver_cells.json")));
        return document.RootElement.EnumerateObject().ToDictionary(p => int.Parse(p.Name, System.Globalization.CultureInfo.InvariantCulture), p => p.Value.EnumerateArray().Select(c => c.EnumerateArray().Select(x => x.GetInt32()).ToArray()).ToArray());
    }

    private static IReadOnlyList<Vector> Load(string relative) => LoadPath(AnnexFiles.WaterTome1Annex(relative));

    private static IReadOnlyList<Vector> LoadPath(string path)
    {
        using var document = JsonDocument.Parse(File.ReadAllText(path));
        return document.RootElement.GetProperty("vectors").EnumerateArray().Select(v => new Vector(
            v.GetProperty("id").GetInt32(),
            v.TryGetProperty("kind", out var kind) ? kind.GetString() : null,
            v.GetProperty("binary_only").GetBoolean(),
            v.TryGetProperty("a0_is_hero", out var hero) && hero.GetBoolean(),
            v.TryGetProperty("effect_mask", out var mask) && mask.ValueKind == JsonValueKind.Number ? mask.GetInt64() : null,
            v.GetProperty("args").GetArrayLength() > 0 ? v.GetProperty("args")[0].GetInt64() : 0,
            ByAddress(v.GetProperty("reads")),
            ByAddress(v.GetProperty("writes")),
            v.TryGetProperty("journal", out var journal)
                ? journal.EnumerateArray().Select(j => (j[1].GetString()!, (IReadOnlyList<long>)(j[2].ValueKind == JsonValueKind.Array ? j[2].EnumerateArray().Select(a => a.GetInt64()).ToList() : new List<long> { j[2].GetInt64() }))).ToList()
                : new List<(string, IReadOnlyList<long>)>(),
            v.TryGetProperty("ret", out var ret) && ret.ValueKind == JsonValueKind.Number ? unchecked((int)ret.GetInt64()) : 0,
            v.TryGetProperty("stub_spawn_ret", out var spawned) && spawned.ValueKind == JsonValueKind.Object ? spawned.EnumerateObject().ToDictionary(p => int.Parse(p.Name, System.Globalization.CultureInfo.InvariantCulture), p => p.Value.GetInt64()) : null)).ToList();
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
