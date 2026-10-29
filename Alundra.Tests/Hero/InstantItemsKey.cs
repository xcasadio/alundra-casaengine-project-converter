#nullable enable
using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Text.Json;
using Alundra.Tests.Support;

namespace Alundra.Tests.Hero;

/// <summary>
/// E20.h1 T1: a world key of the five instant items, the rows of the real code of <c>ALUN_CD.EXE</c> in the MIPS machine on the bench of the rule R-EL-4 with the slot index written and the generator stepped once after each frame (the files
/// <c>key_*_pf.json</c>): the 30 keys of the discovery (<c>docs/plan-e20-annexe/e20-h1/disc/oracle/keys/</c>) and the six keys added by T0 (b) (<c>t0/keys/</c>). A row is the state at the END of a tick: the life of the entity and of the stats, the
/// magic, the count of the item, the three words of the item in use, the generator at the head of the tick (<c>rng0</c>), after its draws (<c>rng1</c>) and after the frame-end step (<c>rng2</c>), the sounds in the order of the code, and the effects
/// created in the tick (only the ones the pool obtained): animation, creation position and forces.
/// </summary>
internal sealed class InstantItemsKey
{
    /// <summary>The 30 keys of the discovery, in alphabetical order.</summary>
    internal static readonly string[] DiscoveryNames =
    {
        "cureale_hp10_mp1", "cureale_hp10_mp4_refused", "cureale_hp3_mp1", "cureale_hp3_mp4", "cureale_pool_5_free", "elixir_hp3_mp4_refused", "elixir_mp0of4", "elixir_mp1of3", "elixir_mp1of4", "elixir_mp4of4_refused",
        "herb_circle_held_30", "herb_hp10of10_refused", "herb_hp3of10", "herb_hp3of24", "herb_hp3of25_odd", "herb_hp3of40", "herb_hp8of10_cap", "herb_last_one_then_none", "herb_pool_full", "lpotion_hp10of10_refused",
        "lpotion_hp1of24", "lpotion_hp3of10", "lpotion_pool_3_free", "spotion_hp10of10_refused", "spotion_hp3of10", "spotion_hp3of25_odd", "spotion_hp3of30", "spotion_pool_2_free", "spotion_pool_full", "spotion_two_uses",
    };

    /// <summary>The six keys added by T0 (b).</summary>
    internal static readonly string[] AddedNames = { "herb_two_uses", "spotion_hp3of19", "herb_walk_east", "herb_jump", "herb_deepwater_rest", "herb_deepwater_swim" };

    /// <summary>The keys the plan names as refusals (T1): the life or the magic is at the maximum.</summary>
    internal static readonly string[] RefusalNames =
    {
        "herb_hp10of10_refused", "lpotion_hp10of10_refused", "spotion_hp10of10_refused", "elixir_mp4of4_refused", "elixir_hp3_mp4_refused", "cureale_hp10_mp4_refused",
    };

    /// <summary>One effect the pool obtained: the animation, the position the binary left at its creation (<c>+0x3C/40/44</c>, the Z in the binary's frame) and the forces (<c>+0x54/58/5C</c>).</summary>
    internal sealed record Effect(int Animation, int X, int Y, int Z, int ForceX, int ForceY, int ForceZ)
    {
        /// <summary>The fields after ONE update of the reservoir (the position moves by the forces; the forces stay): what a game frame leaves, since it applies the queue and updates the reservoir in the same frame (P2 of T0).</summary>
        internal Effect AfterOneUpdate() => this with { X = unchecked(X + ForceX), Y = unchecked(Y + ForceY), Z = unchecked(Z + ForceZ) };
    }

    internal sealed record Row(int Tick, int HeroHp, int HeroHpMax, int StatsHp, int StatsHpMax, int Mp, int MpMax, int Count, int InUse, int Phase, int Counter, uint Rng0, uint Rng1, uint Rng2, int Draws, IReadOnlyList<int> Sounds, IReadOnlyList<Effect> Effects);

    private InstantItemsKey(string name, int item, int hp, int hpMax, int mp, int mpMax, int count, int ticks, IReadOnlyCollection<int> presses, int? freeSlots, IReadOnlyDictionary<int, (int Hp, int Mp)> relower, uint seed, IReadOnlyList<Row> rows)
    {
        Name = name;
        Item = item;
        Hp = hp;
        HpMax = hpMax;
        Mp = mp;
        MpMax = mpMax;
        Count = count;
        Ticks = ticks;
        Presses = presses;
        FreeSlots = freeSlots;
        Relower = relower;
        Seed = seed;
        Rows = rows;
    }

    internal string Name { get; }

    /// <summary>The item (36 the herb, 37 the large potion, 38 the extract, 39 the brew, 41 the small potion).</summary>
    internal int Item { get; }

    internal int Hp { get; }

    /// <summary>The maximum life the key lowers the entity to (10 when the key gives none: the bench's own).</summary>
    internal int HpMax { get; }

    internal int Mp { get; }

    internal int MpMax { get; }

    /// <summary>The number of times the item is given (the giver caps it at the item's maximum).</summary>
    internal int Count { get; }

    internal int Ticks { get; }

    /// <summary>The ticks at which the Circle is pressed (the pad of the keys that do not move or jump).</summary>
    internal IReadOnlyCollection<int> Presses { get; }

    /// <summary>The creations the pool obtains in the whole run (null: every one).</summary>
    internal int? FreeSlots { get; }

    /// <summary>The ticks at which the life and the magic are lowered again (at the head of the tick).</summary>
    internal IReadOnlyDictionary<int, (int Hp, int Mp)> Relower { get; }

    internal uint Seed { get; }

    /// <summary>The rows, tick 1 first.</summary>
    internal IReadOnlyList<Row> Rows { get; }

    internal Row At(int tick) => Rows[tick - 1];

    /// <summary>The key <paramref name="name"/> (without <c>key_</c> and <c>_pf.json</c>).</summary>
    internal static InstantItemsKey Load(string name)
    {
        var folder = AddedNames.Contains(name) ? "t0/keys/" : "disc/oracle/keys/";
        using var document = JsonDocument.Parse(File.ReadAllText(AnnexFiles.InstantItemsAnnex(folder + "key_" + name + "_pf.json")));
        var root = document.RootElement;
        var a = root.GetProperty("args");
        var relower = new Dictionary<int, (int, int)>();
        if (a.GetProperty("relower").ValueKind == JsonValueKind.Object)
        {
            foreach (var p in a.GetProperty("relower").EnumerateObject())
            {
                var v = p.Value.EnumerateArray().Select(x => x.GetInt32()).ToArray();
                relower[int.Parse(p.Name, System.Globalization.CultureInfo.InvariantCulture)] = (v[0], v[1]);
            }
        }

        var rows = new List<Row>();
        foreach (var row in root.GetProperty("rows").EnumerateArray())
        {
            var sounds = new List<int>();
            foreach (var e in row.GetProperty("events").EnumerateArray())
            {
                if (e[0].GetString() == "sound" && e[1].GetInt32() != 0)
                {
                    sounds.Add(e[1].GetInt32()); // the sound 0 is "no sound": the world's player ignores it, so the runs never list it
                }
            }

            var effects = new List<Effect>();
            foreach (var e in row.GetProperty("effects").EnumerateArray())
            {
                if (e.GetProperty("obtained").GetBoolean())
                {
                    effects.Add(new Effect(I(e.GetProperty("args")[2]), I(e.GetProperty("x3c")), I(e.GetProperty("y40")), I(e.GetProperty("z44")), I(e.GetProperty("fx54")), I(e.GetProperty("fy58")), I(e.GetProperty("fz5c"))));
                }
            }

            rows.Add(new Row(row.GetProperty("t").GetInt32(), I(row.GetProperty("hero_hp")), I(row.GetProperty("hero_hpmax")), I(row.GetProperty("stats_hp")), I(row.GetProperty("stats_hpmax")), I(row.GetProperty("stats_mp")), I(row.GetProperty("stats_mpmax")),
                I(row.GetProperty("count")), I(row.GetProperty("in_use")), I(row.GetProperty("phase")), I(row.GetProperty("counter")), U(row.GetProperty("rng0")), U(row.GetProperty("rng1")), U(row.GetProperty("rng2")), row.GetProperty("draws").GetInt32(), sounds, effects));
        }

        return new InstantItemsKey(
            name,
            root.GetProperty("item").GetInt32(),
            a.GetProperty("hp").GetInt32(),
            a.GetProperty("hpmax").ValueKind == JsonValueKind.Null ? 10 : a.GetProperty("hpmax").GetInt32(),
            a.GetProperty("mp").GetInt32(),
            a.GetProperty("mpmax").GetInt32(),
            a.GetProperty("count").GetInt32(),
            a.GetProperty("ticks").GetInt32(),
            a.GetProperty("presses").EnumerateArray().Select(x => x.GetInt32()).ToHashSet(),
            a.GetProperty("free_slots").ValueKind == JsonValueKind.Null ? null : a.GetProperty("free_slots").GetInt32(),
            relower,
            U(a.GetProperty("seed")),
            rows);
    }

    private static int I(JsonElement element) => unchecked((int)element.GetInt64());

    private static uint U(JsonElement element) => unchecked((uint)element.GetInt64());
}
