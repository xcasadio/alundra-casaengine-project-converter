#nullable enable
using System;
using System.Collections.Generic;
using System.Globalization;
using System.IO;
using System.Linq;
using System.Text.Json;
using Alundra.Tests.Support;

namespace Alundra.Tests.Ai.Items;

/// <summary>
/// E20.h4e1 T1: a world key of the wind tome 1, the rows of the real code of <c>ALUN_CD.EXE</c> in the MIPS machine with the slot index words written and the generator stepped after each frame (R-EL-1, R-EL-2): the 42 keys of the discovery
/// (<c>docs/plan-e20-annexe/e20-h4e1/disc/keys/</c>, replayed twice by T0) and the 12 keys of the critic (<c>critic/critic_keys/</c>). A row is the state at the END of a tick: the hero, the item in use with the last target (the NUMBER of its case), the magic, the generator at the head of the
/// tick (<c>rng0</c>) and before its frame-end step (<c>rng1</c>), the draws of the tick, the entities by slot (the strikes of the sprite 22 and the blocks of the sprite 25), the effects created by the hit pass (<c>effect_3BDD8</c>), the sounds and the targets hit. The words the plan never compares
/// (<c>id</c> but for the relation "same entity", <c>b4</c>, <c>box</c>, <c>curatk</c>, <c>cnt1c</c>, <c>hp</c> of the blocks, the queries and the spawns the oracle journals) are not read.
/// </summary>
internal sealed class WindTome1Key
{
    private WindTome1Key(string name, Meta meta, IReadOnlyList<Row> rows)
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

    /// <summary>One block put on the bench: the pixel, the raw overrides of the Z and of the X (the key's <c>zraw</c> and <c>xraw</c>, in the binary's frame) and its class (<c>class_a</c>, true by default).</summary>
    internal sealed record Block(int X, int Y, int? ZRaw, int? XRaw, bool ClassA);

    internal sealed record Meta(int Ticks, uint Seed, int HeroX, int HeroY, uint HeroDirection, int? Hurt, bool GateOff, bool QueryFix, IReadOnlyList<Block> Targets, int[]? Decoy, (int Tick, int Target, int X, int Y)? Kill);

    internal sealed record KeyHero(uint AnimT, uint AnimC, int X, int Y, int Z);

    internal sealed record KeyItem(int Counter, int InUse, int Phase, int LastTargetSlot);

    /// <summary>One entity of a row: the strike (type 22) and the blocks (type 25) hold the same fields; <c>Touch</c> is the slot of the toucher, 0 for none.</summary>
    internal sealed record KeyEntity(int Slot, int Id, int Type, int Status, int X, int Y, int Z, int C1cc, int C1d0, int Touch, uint Flags, int Fx, int Fy, int Fz, uint AnimT, int AnimEnd, int Ground);

    internal sealed record Row(int Tick, KeyHero Hero, KeyItem Item, int Mp, uint Rng0, uint Rng1, int Draws, IReadOnlyDictionary<int, KeyEntity> Ents, IReadOnlyList<string> Effects, IReadOnlyList<int> Sounds, IReadOnlyList<int> Hits);

    /// <summary>The key <paramref name="name"/> (without the <c>wind1_</c> prefix and the <c>_pf</c> suffix, but for <c>cast_pf_seed2</c>) of the folder <paramref name="folder"/> (relative to the annex of h4e1: <c>disc/keys</c> or <c>critic/critic_keys</c>).</summary>
    internal static WindTome1Key Load(string name, string folder = "disc/keys")
    {
        var file = "wind1_" + name + (name.Contains("_pf", StringComparison.Ordinal) ? string.Empty : "_pf"); // the key of the second seed of the critic is wind1_cast_pf_seed2.
        using var document = JsonDocument.Parse(File.ReadAllText(AnnexFiles.WindTome1Annex(folder + "/" + file + ".json")));
        var root = document.RootElement;
        var rows = new List<Row>();
        foreach (var row in root.GetProperty("rows").EnumerateArray())
        {
            var hero = row.GetProperty("hero");
            var item = row.GetProperty("item");
            rows.Add(new Row(
                row.GetProperty("t").GetInt32(),
                new KeyHero(U(hero.GetProperty("anim_t")), U(hero.GetProperty("anim_c")), I(hero.GetProperty("x")), I(hero.GetProperty("y")), I(hero.GetProperty("z"))),
                new KeyItem(I(item.GetProperty("counter")), I(item.GetProperty("inuse")), I(item.GetProperty("phase")), I(item.GetProperty("last_target_slot"))),
                I(row.GetProperty("mp")),
                U(row.GetProperty("rng0")),
                U(row.GetProperty("rng1")),
                row.GetProperty("draws").GetInt32(),
                row.GetProperty("ents").EnumerateObject().ToDictionary(p => int.Parse(p.Name, CultureInfo.InvariantCulture), p => Entity(int.Parse(p.Name, CultureInfo.InvariantCulture), p.Value)),
                row.GetProperty("effects").EnumerateArray().Select(Effect).ToList(),
                row.GetProperty("sounds").EnumerateArray().Select(s => I(s)).ToList(),
                row.GetProperty("hit_targets").EnumerateArray().Select(h => h.GetInt32()).ToList()));
        }

        return new WindTome1Key(name, ReadMeta(root.GetProperty("meta")), rows);
    }

    private static Meta ReadMeta(JsonElement meta)
    {
        var targets = new List<Block>();
        foreach (var t in meta.GetProperty("targets").EnumerateArray())
        {
            targets.Add(new Block(t.GetProperty("x").GetInt32(), t.GetProperty("y").GetInt32(), t.TryGetProperty("zraw", out var z) ? I(z) : null, t.TryGetProperty("xraw", out var x) ? I(x) : null, !t.TryGetProperty("class_a", out var a) || a.GetBoolean()));
        }

        int[]? decoy = meta.TryGetProperty("decoy", out var d) && d.ValueKind == JsonValueKind.Array ? d.EnumerateArray().Select(v => v.GetInt32()).ToArray() : null;
        (int, int, int, int)? kill = null;
        if (meta.TryGetProperty("kill", out var k) && k.ValueKind == JsonValueKind.Array)
        {
            kill = (k[0].GetInt32(), k[1].GetInt32(), k[2][0].GetInt32(), k[2][1].GetInt32());
        }

        var hurt = meta.TryGetProperty("hurt", out var h) && h.ValueKind == JsonValueKind.Number ? h.GetInt32() : (int?)null;
        return new Meta(meta.GetProperty("ticks").GetInt32(), U(meta.GetProperty("seed")), meta.GetProperty("hero_px")[0].GetInt32(), meta.GetProperty("hero_px")[1].GetInt32(), U(meta.GetProperty("hero_dir")), hurt, meta.GetProperty("gate_off").GetBoolean(),
            meta.GetProperty("query_fix").ValueKind == JsonValueKind.True || meta.GetProperty("query_fix").ValueKind == JsonValueKind.String, targets, decoy, kill);
    }

    private static KeyEntity Entity(int slot, JsonElement e)
        => new(slot, I(e.GetProperty("id")), I(e.GetProperty("type")), I(e.GetProperty("status")), I(e.GetProperty("x")), I(e.GetProperty("y")), I(e.GetProperty("z")), I(e.GetProperty("c1cc")), I(e.GetProperty("c1d0")), I(e.GetProperty("touch")),
            U(e.GetProperty("flags")), I(e.GetProperty("fx")), I(e.GetProperty("fy")), I(e.GetProperty("fz")), U(e.GetProperty("anim_t")), I(e.GetProperty("animend")), I(e.GetProperty("ground")));

    /// <summary>An effect journalled by the oracle (<c>["effect_3BDD8", [bank, effect, animation, x, y, z, ...]]</c>) in the normal form the DLL's run writes too: <c>fx(effect,animation,x,y,z)</c>.</summary>
    private static string Effect(JsonElement e)
    {
        var a = e[1];
        return $"fx({a[1].GetInt32()},{a[2].GetInt32()},{I(a[3])},{I(a[4])},{I(a[5])})";
    }

    private static int I(JsonElement element) => unchecked((int)element.GetInt64());

    private static uint U(JsonElement element) => unchecked((uint)element.GetInt64());

    /// <summary>The events of a row (the effects and the sounds) in the normal form, sorted.</summary>
    internal static List<string> NormalEvents(Row row)
    {
        var events = new List<string>(row.Effects);
        events.AddRange(row.Sounds.Where(s => s != 0).Select(s => $"snd({s})"));
        events.Sort(StringComparer.Ordinal);
        return events;
    }
}
