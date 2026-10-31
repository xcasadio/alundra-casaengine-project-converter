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
/// E20.h4e2 T1 bis: a world key of the wind tome 2, the rows of the real code of <c>ALUN_CD.EXE</c> in the MIPS machine with the slot index words written and the generator stepped after each frame (R-EL-1, R-EL-2): the 69 keys of the discovery
/// (<c>docs/plan-e20-annexe/e20-h4e2/disc/keys/</c>, replayed twice by T0). A row is the state at the END of a tick: the hero, the item in use, the case of the pointer, the generator at the head of the tick (<c>rng0</c>) and before its frame-end step (<c>rng1</c>), the draws of the tick,
/// the entities by case (the tornado of the sprite 24 and the blocks of the sprite 25), the pushes C65 wrote (the case and the two words), the effects and sounds, the forces of the effects created and the targets hit. The words the plan never compares (<c>id</c> but for the relation "same entity", <c>count</c>, <c>ident</c>,
/// the hit points, the queries, the directions, the cases of the pointer's identity) are not read as columns. The class of every key (D-H4E2-12) and its <c>tc</c> are in <see cref="Classes"/>.
/// </summary>
internal sealed class WindTome2Key
{
    private WindTome2Key(string name, Meta meta, IReadOnlyList<Row> rows)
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

    /// <summary>One block of the scenario: the pixel, the class A bit (true but for the keys that say <c>flags_or</c> 0) and the raw flags to set and to clear.</summary>
    internal sealed record Target(int X, int Y, bool ClassA, uint Set, uint Clear);

    internal sealed record Meta(int Ticks, uint Seed, int? Hurt, int HeroX, int HeroY, uint HeroDirection, string Cells, int ExtraBlocks, IReadOnlyList<Target> Targets, IReadOnlyDictionary<int, int[]> Remove);

    internal sealed record KeyHero(uint AnimT, uint AnimC, int X, int Y, int Z);

    internal sealed record KeyItem(int Counter, int InUse, int Phase);

    /// <summary>One entity of a row: the tornado (type 24) holds every field; a block (type 25) has no <c>Fz</c>, <c>FinZ</c>, attack, end of animation or box (zeros, <c>Hb</c> null).</summary>
    internal sealed record KeyEntity(int Slot, int Id, int Type, int Status, uint Flags, int X, int Y, int Z, int Fx, int Fy, int Fz, int FinX, int FinY, int FinZ, int Adjusted, int Ground, int C1cc, int C1d0, int AtkAttr, int AtkPow, int AnimEnd, IReadOnlyList<int>? Hb);

    internal sealed record Row(int Tick, KeyHero Hero, KeyItem Item, int Mp, int? PointerSlot, uint Rng0, uint Rng1, int Draws, IReadOnlyDictionary<int, KeyEntity> Ents, IReadOnlyList<string> Events, IReadOnlyList<(int X, int Y, int Z)> EffectForces,
        IReadOnlyDictionary<int, (int X, int Y)> Push, IReadOnlyList<int> Hits);

    /// <summary>The key <paramref name="name"/> (<c>cast_pf</c>, <c>one_far_fix_pf</c>, ...: without the <c>wind2_</c> prefix).</summary>
    internal static WindTome2Key Load(string name)
    {
        using var document = JsonDocument.Parse(File.ReadAllText(AnnexFiles.WindTome2Annex("disc/keys/wind2_" + name + ".json")));
        var root = document.RootElement;
        var rows = new List<Row>();
        foreach (var row in root.GetProperty("rows").EnumerateArray())
        {
            var hero = row.GetProperty("hero");
            var item = row.GetProperty("item");
            var push = new Dictionary<int, (int, int)>();
            foreach (var p in row.GetProperty("push").EnumerateObject())
            {
                push[int.Parse(p.Name, CultureInfo.InvariantCulture)] = (I(p.Value[0]), I(p.Value[1]));
            }

            rows.Add(new Row(
                row.GetProperty("t").GetInt32(),
                new KeyHero(U(hero.GetProperty("anim_t")), U(hero.GetProperty("anim_c")), I(hero.GetProperty("x")), I(hero.GetProperty("y")), I(hero.GetProperty("z"))),
                new KeyItem(I(item.GetProperty("counter")), I(item.GetProperty("inuse")), I(item.GetProperty("phase"))),
                I(item.GetProperty("mp")),
                row.GetProperty("ptr_slot").ValueKind == JsonValueKind.Number ? row.GetProperty("ptr_slot").GetInt32() : null,
                U(row.GetProperty("rng0")),
                U(row.GetProperty("rng1")),
                row.GetProperty("draws").GetInt32(),
                row.GetProperty("ents").EnumerateObject().ToDictionary(p => int.Parse(p.Name, CultureInfo.InvariantCulture), p => Entity(int.Parse(p.Name, CultureInfo.InvariantCulture), p.Value)),
                row.GetProperty("events").EnumerateArray().Select(e => Normal(e.GetString()!)).Order(StringComparer.Ordinal).ToList(),
                row.GetProperty("fxforce").EnumerateArray().Select(f => (I(f[0]), I(f[1]), I(f[2]))).ToList(),
                push,
                row.GetProperty("hits").EnumerateArray().Select(h => h.GetInt32()).ToList()));
        }

        return new WindTome2Key(name, ReadMeta(root.GetProperty("meta")), rows);
    }

    private static Meta ReadMeta(JsonElement meta)
    {
        var targets = new List<Target>();
        foreach (var t in meta.GetProperty("targets").EnumerateArray())
        {
            if (t.ValueKind == JsonValueKind.Array)
            {
                targets.Add(new Target(t[0].GetInt32(), t[1].GetInt32(), true, 0, 0));
                continue;
            }

            targets.Add(new Target(t.GetProperty("x").GetInt32(), t.GetProperty("y").GetInt32(), !t.TryGetProperty("flags_or", out var or) || or.GetInt64() != 0, t.TryGetProperty("set", out var set) ? (uint)set.GetInt64() : 0, t.TryGetProperty("clear", out var clear) ? (uint)clear.GetInt64() : 0));
        }

        var remove = new Dictionary<int, int[]>();
        foreach (var p in meta.GetProperty("remove").EnumerateObject())
        {
            remove[int.Parse(p.Name, CultureInfo.InvariantCulture)] = p.Value.EnumerateArray().Select(v => v.GetInt32()).ToArray();
        }

        var hero = meta.GetProperty("hero");
        return new Meta(meta.GetProperty("ticks").GetInt32(), U(meta.GetProperty("seed")), meta.GetProperty("hurt").ValueKind == JsonValueKind.Number ? meta.GetProperty("hurt").GetInt32() : null, hero[0].GetInt32(), hero[1].GetInt32(), U(meta.GetProperty("hero_dir")),
            meta.GetProperty("cells").GetString()!, meta.GetProperty("extra_blocks").GetInt32(), targets, remove);
    }

    private static KeyEntity Entity(int slot, JsonElement e)
    {
        int Opt(string name) => e.TryGetProperty(name, out var v) && v.ValueKind == JsonValueKind.Number ? I(v) : 0;
        return new KeyEntity(slot, I(e.GetProperty("id")), I(e.GetProperty("type")), I(e.GetProperty("status")), U(e.GetProperty("flags")), I(e.GetProperty("x")), I(e.GetProperty("y")), I(e.GetProperty("z")), I(e.GetProperty("fx")), I(e.GetProperty("fy")), Opt("fz"),
            I(e.GetProperty("finx")), I(e.GetProperty("finy")), Opt("finz"), I(e.GetProperty("adj13c")), I(e.GetProperty("ground")), I(e.GetProperty("c1cc")), I(e.GetProperty("c1d0")), Opt("atk_attr"), Opt("atk_pow"), Opt("animend"),
            e.TryGetProperty("hb", out var hb) ? hb.EnumerateArray().Select(v => I(v)).ToList() : null);
    }

    private static readonly Regex Spark = new(@"^fx\(id=(-?\d+),a2=(-?\d+),x=(-?\d+),y=(-?\d+),z=(-?\d+)\)$", RegexOptions.Compiled);

    /// <summary>An event of the oracle (<c>fx(id=9,a2=0,x=..,y=..,z=..)</c>, <c>snd(23)</c>) in the normal form the DLL's run writes too: <c>fx(effect,animation,x,y,z)</c>, <c>snd(n)</c>.</summary>
    private static string Normal(string text)
    {
        var m = Spark.Match(text);
        return m.Success ? $"fx({m.Groups[1].Value},{m.Groups[2].Value},{m.Groups[3].Value},{m.Groups[4].Value},{m.Groups[5].Value})" : text;
    }

    private static int I(JsonElement element) => unchecked((int)element.GetInt64());

    private static uint U(JsonElement element) => unchecked((uint)element.GetInt64());

    /// <summary>The first line where, in the key, a target (not the tornado) at the status 2 realises another step than (<c>finx</c>, <c>finy</c>) of that line, the smallest of the key; null when none does. (D-H4E2-12, the same rule as <c>t0b/contact.py</c>.)</summary>
    internal int? ContactTick()
    {
        var first = new Dictionary<int, int>();
        var previous = new Dictionary<int, (int X, int Y)>();
        foreach (var row in Rows)
        {
            foreach (var (slot, e) in row.Ents)
            {
                if (e.Type == 24)
                {
                    continue;
                }

                if (previous.TryGetValue(slot, out var p) && !first.ContainsKey(slot) && e.Status == 2 && (e.X - p.X, e.Y - p.Y) != (e.FinX, e.FinY))
                {
                    first[slot] = row.Tick;
                }

                previous[slot] = (e.X, e.Y);
            }
        }

        return first.Count == 0 ? null : first.Values.Min();
    }

    // ------------------------------------------------------------------------------------------------------------------------------------------------------------------------
    // D-H4E2-12 (docs/plan-e20-heros.md section 1.31.8, revision 1.3): the class of every key and its tc.
    // ------------------------------------------------------------------------------------------------------------------------------------------------------------------------

    /// <summary>
    /// E: exact to the last line. B: exact to the line <c>tc - 1</c>, then bounded (the targets' X, Y, final forces, <c>ForceAdjusted</c>, the value of each push and the position of the effects 9 leave the comparison, X and Y are bounded by 8 raw units plus the pushes). R: the ring, exact to <c>tc - 1</c>, then only the hero, the item, the pointer,
    /// the set of the entities, the whole tornado and, for the targets, the status, the type, the flags, Z, the forces, the ground and <c>+0x1CC</c>.
    /// </summary>
    internal enum KeyClass
    {
        E,
        B,
        R,
    }

    /// <summary>The class of a key, its <c>tc</c> (null when the key has none) and the six keys whose X and <c>ForceAdjusted</c> stay exact in the class B (the walls and the step, P17: the comparison of (w4)).</summary>
    internal sealed record ClassOf(KeyClass Class, int? Tc, bool Strict);

    /// <summary>The 68 keys compared, by name; <c>topslot_bin_pf</c> is not compared (the exclusive bound, D-E20-54).</summary>
    internal static readonly IReadOnlyDictionary<string, ClassOf> Classes = BuildClasses();

    private static Dictionary<string, ClassOf> BuildClasses()
    {
        var all = new Dictionary<string, ClassOf>();

        void Both(string family, KeyClass cls, int? tcDec, int? tcFix, bool strict = false)
        {
            all[family + "_dec_pf"] = new ClassOf(cls, tcDec, strict);
            all[family + "_fix_pf"] = new ClassOf(cls, tcFix, strict);
        }

        foreach (var name in new[] { "cast_pf", "cast_pf_seedB", "cast_pf_south", "full_table_pf", "one_free_slot_pf", "not_class_a_pf" })
        {
            all[name] = new ClassOf(KeyClass.E, null, false);
        }

        foreach (var tick in new[] { 10, 33, 34, 35, 36, 100, 190, 212, 213, 214, 215, 216, 230 })
        {
            all[$"hurt{tick}_pf"] = new ClassOf(KeyClass.E, null, false);
        }

        Both("dx321", KeyClass.E, null, null);
        Both("dy241", KeyClass.E, null, null);
        Both("vanish60", KeyClass.E, null, null);
        Both("edge_west", KeyClass.E, 204, 204);
        Both("edge_south", KeyClass.E, 200, 200);

        Both("dx320", KeyClass.B, 188, 188);
        Both("dy240", KeyClass.B, 201, 201);
        Both("edge_east", KeyClass.B, 188, 188);
        Both("edge_north", KeyClass.B, 207, 207);
        Both("in_box", KeyClass.B, 192, 192);
        Both("one_far", KeyClass.B, 205, 205);
        Both("one_far_south", KeyClass.B, 193, 193);
        Both("skip_then_pick", KeyClass.B, 204, 204);
        Both("skip_then_pick_rev", KeyClass.B, 204, 204);
        Both("three", KeyClass.B, 203, 196);
        Both("tie2", KeyClass.B, 191, 192);
        Both("two_wrong_order", KeyClass.B, 199, 184);
        Both("water_cols6_8", KeyClass.B, 205, 205);
        Both("wall_col5_block", KeyClass.B, 36, 36, strict: true);
        Both("wall_col5_enemylike", KeyClass.B, 36, 36, strict: true);
        Both("step_col5", KeyClass.B, 36, 36, strict: true);
        all["not_class_a_plus_class_a_pf"] = new ClassOf(KeyClass.B, 193, false);
        all["topslot_fix_pf"] = new ClassOf(KeyClass.B, 205, false);
        all["topslot_qfix_pf"] = new ClassOf(KeyClass.B, 205, false);

        Both("ring8", KeyClass.R, 104, 104);
        Both("ring8_ties", KeyClass.R, 101, 101);
        return all;
    }
}
