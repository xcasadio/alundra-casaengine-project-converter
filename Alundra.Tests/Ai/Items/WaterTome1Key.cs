#nullable enable
using System;
using System.Collections.Generic;
using System.Globalization;
using System.IO;
using System.Linq;
using System.Text.Json;
using System.Text.RegularExpressions;
using Alundra.Tests.Support;

namespace Alundra.Tests.Ai.Items;

/// <summary>
/// E20.h4f1 T1 bis: a world key of the water tome 1, the rows of the real code of <c>ALUN_CD.EXE</c> in the MIPS machine with the slot index words written and the generator stepped after each frame (R-EL-1, R-EL-2): the 50 keys of the discovery (<c>docs/plan-e20-annexe/e20-h4f1/disc/keys/</c>, replayed twice by T0 and T0r).
/// A row is the state at the END of a tick: the hero (animations, place, forces, life), the item in use (phase, counter, heal counter, magic), the generator at the head of the tick (<c>rng0</c>), before its frame-end step (<c>rng1</c>) and after it (<c>rng2</c>), the draws of the tick, the entities by case (the orbs of the sprite 19, with their twenty-odd columns, and the blocks of the sprite 25),
/// the events (effects created, effects attached, sounds) and the blocks hit. The words the plan never compares (<c>id</c> but for the relation "same entity", <c>count</c> but at P17, <c>hp</c> of the blocks, <c>resolved</c>) are read only for that. <c>b278_slot</c> (the word <c>+0x278</c> read as a pointer into the table of entities) is null on the 27 338 orb rows of the 50 keys: the word is not a column of the keys.
/// </summary>
internal sealed class WaterTome1Key
{
    private WaterTome1Key(string name, Meta meta, IReadOnlyList<Row> rows)
    {
        Name = name;
        Info = meta;
        Rows = rows;
    }

    internal string Name { get; }

    /// <summary>The scenario the key was made from (the keys' own <c>meta</c>).</summary>
    internal Meta Info { get; }

    /// <summary>The rows, tick 1 first.</summary>
    internal IReadOnlyList<Row> Rows { get; }

    internal Row At(int tick) => Rows[tick - 1];

    internal int LastTick => Rows.Count;

    internal sealed record Meta(int Ticks, uint Seed, int? Hurt, int HeroX, int HeroY, int Hp, int HpMax, string Cells, IReadOnlyList<(int X, int Y)> Targets, IReadOnlyDictionary<int, int[]> Remove, int Mp = 4);

    internal sealed record KeyHero(uint AnimT, uint AnimC, int X, int Y, int Z, int Fx, int Fy, int Hp);

    internal sealed record KeyItem(int Counter, int Heal, int InUse, int Mp, int Phase);

    /// <summary>One entity of a row. The blocks (type 25) hold only the status, the type, the place, the two counters and the touch (the other fields are zeros, <c>Full</c> false).</summary>
    internal sealed record KeyEntity(int Slot, int Id, int Type, int Status, uint Flags, int X, int Y, int Z, int Fx, int Fy, int Fz, uint AnimT, uint AnimC, uint DirT, uint DirC, int Row, int AnimEnd, int B274, int B27C, int W280, int W284, int W288, int W28C, int W290, int Cc, int D0, int Dc, int E0,
        int Adjusted, int Ground, int Slope, int C1cc, int C1d0, int C20, int? Touch, int AtkAttr, int AtkPow, IReadOnlyList<int>? Hb)
    {
        internal bool Full => Type == WaterTome1Run.Orb;
    }

    internal sealed record Row(int Tick, KeyHero Hero, KeyItem Item, int Count, uint Rng0, uint Rng1, uint Rng2, int Draws, IReadOnlyDictionary<int, KeyEntity> Ents, IReadOnlyList<string> Events, IReadOnlyList<int> Hits);

    /// <summary>The key <paramref name="name"/> (<c>cast</c>, <c>wall_col5</c>, <c>hurt62</c>, <c>cast_seedB</c>, ...: without the <c>water1_</c> prefix and the <c>_pf</c> suffix).</summary>
    internal static WaterTome1Key Load(string name)
    {
        var file = name == "cast_seedB" ? "water1_cast_pf_seedB.json" : "water1_" + name + "_pf.json";
        return Parse(name, AnnexFiles.WaterTome1Annex("disc/keys/" + file));
    }

    /// <summary>
    /// E20.h4f2 T1: the key <paramref name="name"/> of the water tome 2 (the item <c>0x2E</c>): the 85 keys of the discovery (<c>disc/keys/water2_&lt;name&gt;_pf.json</c>) and the 12 of the critic (<c>crit2_&lt;name&gt;</c>, <c>critic/xA/crit2_&lt;name&gt;_pf.json</c>), the same rows as the keys of the water tome 1 plus the magic of the scenario (<c>meta.mp</c>).
    /// </summary>
    internal static WaterTome1Key LoadWater2(string name)
        => Parse(name, name.StartsWith("crit2_", StringComparison.Ordinal) ? AnnexFiles.WaterTome2Annex("critic/xA/" + name + "_pf.json") : AnnexFiles.WaterTome2Annex("disc/keys/water2_" + name + "_pf.json"));

    private static WaterTome1Key Parse(string name, string path)
    {
        using var document = JsonDocument.Parse(File.ReadAllText(path));
        var root = document.RootElement;
        var rows = new List<Row>();
        foreach (var row in root.GetProperty("rows").EnumerateArray())
        {
            var hero = row.GetProperty("hero");
            var item = row.GetProperty("item");
            rows.Add(new Row(
                row.GetProperty("t").GetInt32(),
                new KeyHero(U(hero.GetProperty("anim_t")), U(hero.GetProperty("anim_c")), I(hero.GetProperty("x")), I(hero.GetProperty("y")), I(hero.GetProperty("z")), I(hero.GetProperty("fx")), I(hero.GetProperty("fy")), I(hero.GetProperty("hp"))),
                new KeyItem(I(item.GetProperty("counter")), I(item.GetProperty("heal")), I(item.GetProperty("inuse")), I(item.GetProperty("mp")), I(item.GetProperty("phase"))),
                row.GetProperty("count").GetInt32(),
                U(row.GetProperty("rng0")),
                U(row.GetProperty("rng1")),
                U(row.GetProperty("rng2")),
                row.GetProperty("draws").GetInt32(),
                row.GetProperty("ents").EnumerateObject().ToDictionary(p => int.Parse(p.Name, CultureInfo.InvariantCulture), p => Entity(int.Parse(p.Name, CultureInfo.InvariantCulture), p.Value)),
                row.GetProperty("events").EnumerateArray().Select(e => e.GetString()!).ToList(),
                row.GetProperty("hits").EnumerateArray().Select(h => h.GetInt32()).ToList()));
        }

        return new WaterTome1Key(name, ReadMeta(root.GetProperty("meta")), rows);
    }

    private static Meta ReadMeta(JsonElement meta)
    {
        var targets = meta.GetProperty("targets").EnumerateArray().Select(t => (t[0].GetInt32(), t[1].GetInt32())).ToList();
        var remove = new Dictionary<int, int[]>();
        foreach (var p in meta.GetProperty("remove").EnumerateObject())
        {
            remove[int.Parse(p.Name, CultureInfo.InvariantCulture)] = p.Value.EnumerateArray().Select(v => v.GetInt32()).ToArray();
        }

        var hero = meta.GetProperty("hero");
        var hp = meta.GetProperty("herohp");
        return new Meta(meta.GetProperty("ticks").GetInt32(), U(meta.GetProperty("seed")), meta.GetProperty("hurt").ValueKind == JsonValueKind.Number ? meta.GetProperty("hurt").GetInt32() : null, hero[0].GetInt32(), hero[1].GetInt32(), hp[0].GetInt32(), hp[1].GetInt32(),
            meta.GetProperty("cells").GetString()!, targets, remove, meta.TryGetProperty("mp", out var mp) && mp.ValueKind == JsonValueKind.Number ? mp.GetInt32() : 4);
    }

    private static KeyEntity Entity(int slot, JsonElement e)
    {
        int Opt(string field) => e.TryGetProperty(field, out var v) && v.ValueKind == JsonValueKind.Number ? I(v) : 0;
        uint OptU(string field) => e.TryGetProperty(field, out var v) && v.ValueKind == JsonValueKind.Number ? U(v) : 0;
        return new KeyEntity(slot, I(e.GetProperty("id")), I(e.GetProperty("type")), I(e.GetProperty("status")), OptU("flags"), I(e.GetProperty("x")), I(e.GetProperty("y")), I(e.GetProperty("z")), Opt("fx"), Opt("fy"), Opt("fz"), OptU("anim_t"), OptU("anim_c"), OptU("dir_t"), OptU("dir_c"), Opt("row"), Opt("animend"),
            Opt("b274"), Opt("b27c"), Opt("w280"), Opt("w284"), Opt("w288"), Opt("w28c"), Opt("w290"), Opt("cc"), Opt("d0"), Opt("dc"), Opt("e0"), Opt("adj13c"), Opt("ground"), Opt("slope"), I(e.GetProperty("c1cc")), I(e.GetProperty("c1d0")), Opt("c20"),
            e.TryGetProperty("touch", out var touch) && touch.ValueKind == JsonValueKind.Number ? I(touch) : null, Opt("atk_attr"), Opt("atk_pow"), e.TryGetProperty("hb", out var hb) ? hb.EnumerateArray().Select(I).ToList() : null);
    }

    private static int I(JsonElement element) => unchecked((int)element.GetInt64());

    private static uint U(JsonElement element) => unchecked((uint)element.GetInt64());

    private static readonly Regex Attach = new(@"^attach\(id=(\d+),a2=\d+,a3=0x[0-9a-f]+,a4=\d+\)$", RegexOptions.Compiled);
    private static readonly Regex Fx = new(@"^fx\(id=(\d+),a2=(-?\d+),x=(-?\d+),y=(-?\d+),z=(-?\d+)\)$", RegexOptions.Compiled);

    /// <summary>
    /// The events of a row in the normal form the DLL's run writes too: <c>fx(effect,animation,x,y,z)</c> (an effect created at a raw place: 9, 14, 26), <c>attach(effect)</c> (an effect attached to an entity, 5 and 8: only the number is read) and <c>snd(n)</c> (a sound; the silent sound 0 is left out).
    /// An event of another family is returned as it is (the comparison then fails on it).
    /// </summary>
    internal static List<string> NormalEvents(Row row)
    {
        var events = new List<string>();
        foreach (var e in row.Events)
        {
            var attach = Attach.Match(e);
            if (attach.Success)
            {
                events.Add($"attach({attach.Groups[1].Value})");
                continue;
            }

            var fx = Fx.Match(e);
            if (fx.Success)
            {
                events.Add($"fx({fx.Groups[1].Value},{fx.Groups[2].Value},{fx.Groups[3].Value},{fx.Groups[4].Value},{fx.Groups[5].Value})");
                continue;
            }

            if (e == "snd(0)")
            {
                continue;
            }

            events.Add(e);
        }

        events.Sort(StringComparer.Ordinal);
        return events;
    }

    /// <summary>
    /// <c>tc</c> of R-EL-9: the first line where, in the key, an orb that was at the status 2 at the line before realises another step than (<c>dc</c>, <c>e0</c>) (<c>+0xDC/+0xE0</c>) of that line; null when none does.
    /// </summary>
    internal int? ContactTick()
    {
        int? first = null;
        for (var tick = 2; tick <= LastTick; tick++)
        {
            foreach (var (slot, e) in At(tick).Ents)
            {
                if (e.Type != WaterTome1Run.Orb || !At(tick - 1).Ents.TryGetValue(slot, out var before) || before.Type != WaterTome1Run.Orb || before.Status != 2)
                {
                    continue;
                }

                if ((e.X - before.X, e.Y - before.Y) != (e.Dc, e.E0))
                {
                    first = first is null ? tick : Math.Min(first.Value, tick);
                }
            }
        }

        return first;
    }

    // ------------------------------------------------------------------------------------------------------------------------------------------------------------------------
    // The five keys of the critic (docs/plan-e20-annexe/e20-h4f1/critic/): the same bench, a smaller set of columns each (critic/check.md section 5).
    // ------------------------------------------------------------------------------------------------------------------------------------------------------------------------

    /// <summary>A line of a key of the critic: the orbs by case as the arrays of the file (<c>[status, +0x290, x, y, z]</c> for the edge and lock keys, with the Z only for <c>lock</c>; <c>[status, z, fz, +0x290]</c> for <c>jump</c>), the item and the hero's Z and animation where the key has them (<c>HasEvents</c>: the keys of the locks list the creations of the effects, the others do not).</summary>
    internal sealed record CriticRow(int Tick, int? InUse, int? Phase, int? Draws, int? Count, int? HeroZ, uint? HeroAnim, bool HasEvents, IReadOnlyList<string> Events, IReadOnlyDictionary<int, int[]> Orbs);

    /// <summary>A key of the critic by the file under <c>critic/</c> (<c>ckeys/edge_w40.json</c>, <c>clock/lock200.json</c>, <c>clock/lockfull100.json</c>, <c>cjump/jump200.json</c>).</summary>
    internal static IReadOnlyList<CriticRow> LoadCritic(string relative)
    {
        using var document = JsonDocument.Parse(File.ReadAllText(AnnexFiles.WaterTome1Annex("critic/" + relative)));
        int? OptInt(JsonElement row, string field) => row.TryGetProperty(field, out var v) && v.ValueKind == JsonValueKind.Number ? I(v) : null;
        return document.RootElement.EnumerateArray().Select(row => new CriticRow(
            row.GetProperty("t").GetInt32(), OptInt(row, "inuse"), OptInt(row, "phase"), OptInt(row, "draws"), OptInt(row, "count"), OptInt(row, "hz"), row.TryGetProperty("hanim", out var anim) ? U(anim) : null,
            row.TryGetProperty("events", out _), row.TryGetProperty("events", out var events) ? events.EnumerateArray().Select(e => e.GetString()!).ToList() : new List<string>(),
            row.GetProperty("orbs").EnumerateObject().ToDictionary(p => int.Parse(p.Name, CultureInfo.InvariantCulture), p => p.Value.EnumerateArray().Select(I).ToArray()))).ToList();
    }

    private static readonly Regex CriticEffect = new(@"^\('effect_3BDD8', \[0, (\d+), (-?\d+), (-?\d+), (-?\d+), (-?\d+), ", RegexOptions.Compiled);

    /// <summary>The effects of the identifier <paramref name="effect"/> of a critic line in the normal form <c>fx(effect,animation,x,y,z)</c>, in the order of the file (the order of the cases); the sounds and the other stubs are left out.</summary>
    internal static List<string> CriticEffects(CriticRow row, int effect)
        => row.Events.Select(e => CriticEffect.Match(e)).Where(m => m.Success && m.Groups[1].Value == effect.ToString(CultureInfo.InvariantCulture)).Select(m => $"fx({m.Groups[1].Value},{m.Groups[2].Value},{m.Groups[3].Value},{m.Groups[4].Value},{m.Groups[5].Value})").ToList();
}
