#nullable enable
using System;
using System.Collections.Generic;
using System.Linq;
using Alundra.Entities;

namespace Alundra.Tests.Ai.Items;

/// <summary>
/// E20.h4f1 T1 bis: the comparison of a run of the DLL (<see cref="WaterTome1Run"/>) with a key (<see cref="WaterTome1Key"/>), tick by tick, field by field; every difference is a line of text (an empty list is equality). The DLL's Z is the binary's minus 1 (ADR-0026: the rest height is 0 for the DLL, 1 in the keys). The columns compared (docs/plan-e20-heros.md section 1.31.9, T1 bis, D-H4F1-12):
/// <list type="bullet">
/// <item><description>the hero: the animation asked, the current animation (read at the END of the frame), X, Y, Z, <c>ForceX/Y</c> and the life (the keys of an interruption compare neither the forces nor the life: R-EL-6, the bench pokes the animation and does not enter by the block of injury); the item: in use, phase, counter, the heal counter, the magic;</description></item>
/// <item><description>per orb: the status, the type, the flags, X, Y, Z, the forces, the animation asked (at the hook of the bench), the direction asked, the end of the animation, the words <c>+0x274</c>, <c>+0x27C</c> and <c>+0x280</c> to <c>+0x290</c>, the word <c>+0xCC/+0xD0</c> read at the end of the tick, after its consumption (<c>cc</c>/<c>d0</c>, zero in every key; revision 3.1),
/// <c>FinalForceX/Y</c> against <c>dc</c>/<c>e0</c> (R-EL-8: never <c>AdjustedForceX/Y</c>), <c>ForceAdjusted</c>, the ground, the slope, the two counters, the blocker, the box of the hit pass and the attack; and from the tick after the birth, but not for an entity at the status 4 of the tick, the current animation, the current direction and the row, read at the END of the frame and compared with the key
/// at the SAME line (D-H4F1-12 (2): the one-tick lag of D-E19-13 is the key's own). NEVER <c>id</c> but for the relation "same entity", <c>count</c> (P17 reads it), the word <c>+0x278</c> (<c>b278_slot</c> is null on every orb row of the keys: it is compared through X, Y and <c>dc</c>/<c>e0</c>) or the hit points of a block (D-H4D2-11).</description></item>
/// <item><description>per block: the status, the type, X, Y, Z, the two counters and the touch;</description></item>
/// <item><description>the generator: its state at the head of the tick, its state after the frame (<c>rng2</c>) and its steps in the frame (the key's draws plus the step of the end of the frame); the events of the line t: the effects 26 and the sounds of the line, the effects 5, 8, 9 and 14 as the new slots of the reservoir at the line t + 1 (their number by identifier, the places of the 9 and the 14 taken back by their force),
/// and the blocks hit.</description></item>
/// </list>
/// </summary>
internal static class WaterTome1Compare
{
    /// <summary>
    /// What of a key is compared: the last line, the interruption (the hero is poorer from that line, R-EL-6, and never has a life), the line where the DLL's orbs are the destroyed ones of the line before (the lock keys, D-H4F1-12 (4)), and the release made once
    /// (<paramref name="ReleasedOnce"/>, D-H4F1-9): the DLL of production writes one more -1 to the word <c>+0x290</c> of an orb at its release, so from the first line where the key's word of that orb is 0 (the line of the release) the word is the key's less one; no other column changes. Not set for a key that already has the corrected release (<c>_circfix</c>).
    /// E20.h4f2 (D-H4F2-8 to D-H4F2-11): <paramref name="HeroSkippedAt"/> is the line T of a lock key, where the hero's columns are not compared (the item still is) and <paramref name="AnimSkipUntil"/> the first line from which his animation is (T + k, k measured, 1 on the eight keys: the default 0 compares it from T + 1);
    /// <paramref name="Rings"/> reads the effects 14 of a line that plays the sound 48 as the eight rings of the full heal (<see cref="RingPlaces"/>).
    /// </summary>
    internal sealed record Options(int? Last = null, int? Hurt = null, int? OrbsSkippedAt = null, bool ReleasedOnce = false, int? HeroSkippedAt = null, int AnimSkipUntil = 0, bool Rings = false);

    /// <summary>
    /// D-H4F2-9, the places of the eight rings of the full heal: <c>CreateHealRing</c> adds <c>BurstTableX[4i] &lt;&lt; 11</c> and <c>BurstTableY[4i] &lt;&lt; 11</c> to the place of the creation, which the key's journal does not (it lists the eight effects 14 at the hero's place). <c>Tx</c> and <c>Ty</c> are the entries 0, 4, ..., 28 of the two 32-direction tables of the executable
    /// (<c>0x80023654</c> and <c>0x80023694</c>, written by T0 from the binary, <c>BurstTableX/Y</c> being private).
    /// </summary>
    private static readonly int[] Tx = { 0, -543, -768, -543, 0, 543, 768, 543 };

    private static readonly int[] Ty = { 512, 362, 0, -362, -512, -362, 0, 362 };

    /// <summary>The effects 14 of a key line in the form the reservoir shows them, the i-th shifted by the ring i (D-H4F2-9); the animation and the Z are the key's.</summary>
    internal static List<string> RingPlaces(IEnumerable<string> keyEffects14)
    {
        var rings = new List<string>();
        var i = 0;
        foreach (var e in keyEffects14)
        {
            var f = e[3..^1].Split(',');
            rings.Add($"fx({f[0]},{f[1]},{int.Parse(f[2], System.Globalization.CultureInfo.InvariantCulture) + (Tx[i] << 11)},{int.Parse(f[3], System.Globalization.CultureInfo.InvariantCulture) + (Ty[i] << 11)},{f[4]})");
            i++;
        }

        return rings;
    }

    /// <summary>The word <c>+0x290</c> the DLL is expected to hold: the key's, less one from the line of the release of the orb (the first line of this entity where the key's word is 0) when the release is made once.</summary>
    private static int Expected290(WaterTome1Key key, int tick, int slot, WaterTome1Key.KeyEntity k, Options options)
    {
        if (!options.ReleasedOnce || k.Type != WaterTome1Run.Orb)
        {
            return k.W290;
        }

        for (var t = tick; t >= 1 && key.At(t).Ents.TryGetValue(slot, out var e) && e.Id == k.Id; t--)
        {
            if (e.W290 == 0)
            {
                return k.W290 - 1;
            }
        }

        return k.W290;
    }

    /// <summary>The tick of birth of an entity in the key: the slot was free at the tick before (absent, or in the status 4 that frees it for the tick after), or held another entity.</summary>
    private static bool IsBirth(WaterTome1Key key, int tick, int slot)
        => tick == 1 || !key.At(tick - 1).Ents.TryGetValue(slot, out var before) || before.Status == 4 || before.Id != key.At(tick).Ents[slot].Id;

    /// <summary>Everything, the lines 1 to <see cref="Options.Last"/> (default: the last of the key).</summary>
    internal static List<string> Everything(WaterTome1Key key, WaterTome1Run run, Options? options = null)
    {
        options ??= new Options();
        var last = options.Last ?? key.LastTick;
        var wrong = new List<string>();
        for (var tick = 1; tick <= last; tick++)
        {
            HeroAndItem(wrong, key, run, tick, options);
            Generator(wrong, key, run, tick);
            Entities(wrong, key, run, tick, options);
            Events(wrong, key, run, tick, options);
        }

        return wrong;
    }

    private static void HeroAndItem(List<string> wrong, WaterTome1Key key, WaterTome1Run run, int tick, Options options)
    {
        var k = key.At(tick);
        var h = run.Hero[tick];
        if ((h.ItemInUse, h.Phase, h.Counter, h.HealCounter, h.Mp) != ((uint)k.Item.InUse, k.Item.Phase, k.Item.Counter, k.Item.Heal, k.Item.Mp))
        {
            wrong.Add($"t{tick}: item {h.ItemInUse:X} phase {h.Phase} counter {h.Counter} heal {h.HealCounter} magic {h.Mp} (key {k.Item.InUse:X} phase {k.Item.Phase} counter {k.Item.Counter} heal {k.Item.Heal} magic {k.Item.Mp})");
        }

        if (options.HeroSkippedAt == tick)
        {
            return; // D-H4F2-8: at the line T of a lock key the item is compared and no column of the hero.
        }

        var animationSkipped = options.HeroSkippedAt is { } lockAt && tick > lockAt && tick < options.AnimSkipUntil;
        if (animationSkipped ? (h.PosX, h.PosY, h.PosZ + 1) != (k.Hero.X, k.Hero.Y, k.Hero.Z) : (h.TargetAnimation, h.AnimationAtEnd, h.PosX, h.PosY, h.PosZ + 1) != (k.Hero.AnimT, k.Hero.AnimC, k.Hero.X, k.Hero.Y, k.Hero.Z))
        {
            wrong.Add($"t{tick}: hero animation {h.TargetAnimation}/{h.AnimationAtEnd} at ({h.PosX}, {h.PosY}, {h.PosZ + 1}) (key {k.Hero.AnimT}/{k.Hero.AnimC} at ({k.Hero.X}, {k.Hero.Y}, {k.Hero.Z}))");
        }

        if (options.Hurt is not { } hurt)
        {
            if ((h.ForceX, h.ForceY, h.Hp) != (k.Hero.Fx, k.Hero.Fy, k.Hero.Hp))
            {
                wrong.Add($"t{tick}: hero forces ({h.ForceX}, {h.ForceY}) life {h.Hp} (key ({k.Hero.Fx}, {k.Hero.Fy}) life {k.Hero.Hp})");
            }
        }
        else if (tick < hurt && (h.ForceX, h.ForceY) != (k.Hero.Fx, k.Hero.Fy))
        {
            wrong.Add($"t{tick}: hero forces ({h.ForceX}, {h.ForceY}) (key ({k.Hero.Fx}, {k.Hero.Fy}))");
        }
    }

    /// <summary>The generator at the head of the tick, after the frame, and its steps in the frame (one tick a frame).</summary>
    private static void Generator(List<string> wrong, WaterTome1Key key, WaterTome1Run run, int tick)
    {
        var k = key.At(tick);
        if (run.StateAtHead[tick] != k.Rng0)
        {
            wrong.Add($"t{tick}: generator {run.StateAtHead[tick]} at the head (key {k.Rng0})");
        }

        if (run.StateAfter[tick] != k.Rng2)
        {
            wrong.Add($"t{tick}: generator {run.StateAfter[tick]} after the frame (key {k.Rng2})");
        }

        var draws = WaterTome1Run.Steps(k.Rng0, k.Rng1);
        if (run.FrameSteps[tick] != draws + 1)
        {
            wrong.Add($"t{tick}: {run.FrameSteps[tick]} steps of the generator (key {draws} draws + 1)");
        }

        if (draws != k.Draws)
        {
            wrong.Add($"t{tick}: the key's own draws {k.Draws} are not the steps from rng0 to rng1");
        }
    }

    private static void Entities(List<string> wrong, WaterTome1Key key, WaterTome1Run run, int tick, Options options)
    {
        var skipOrbs = options.OrbsSkippedAt == tick;
        var expected = key.At(tick).Ents.Where(e => !skipOrbs || e.Value.Type != WaterTome1Run.Orb).ToDictionary(e => e.Key, e => e.Value);
        var actual = run.Entities[tick].Where(e => !skipOrbs || e.Value.SpriteType != WaterTome1Run.Orb).ToDictionary(e => e.Key, e => e.Value);
        if (!expected.Keys.Order().SequenceEqual(actual.Keys.Order()))
        {
            wrong.Add($"t{tick}: slots {string.Join(",", actual.Keys.Order())} (key {string.Join(",", expected.Keys.Order())})");
            return;
        }

        foreach (var (slot, k) in expected.OrderBy(e => e.Key))
        {
            var r = actual[slot];
            void Check(string field, long got, long want)
            {
                if (got != want)
                {
                    wrong.Add($"t{tick} slot {slot} (type {k.Type}) {field}: {got} (key {want})");
                }
            }

            // The relation "same entity": the key's identity word is kept from a tick to the next exactly when the DLL's object is.
            if (tick > 1 && key.At(tick - 1).Ents.TryGetValue(slot, out var before) && run.Entities[tick - 1].TryGetValue(slot, out var dllBefore) && before.Status != 4 && !(skipOrbs || options.OrbsSkippedAt == tick - 1))
            {
                var keySame = before.Id == k.Id;
                var dllSame = ReferenceEquals(dllBefore.Entity, r.Entity);
                if (keySame != dllSame)
                {
                    wrong.Add($"t{tick} slot {slot}: same entity as the tick before: {dllSame} (key {keySame})");
                }
            }

            Check("type", r.SpriteType, k.Type);
            Check("status", (int)r.Status, k.Status);
            Check("x", r.PosX, k.X);
            Check("y", r.PosY, k.Y);
            Check("z+1", r.PosZ + 1, k.Z);
            Check("counter 1CC", r.DamagedCounter, k.C1cc);
            Check("counter 1D0", r.CollisionCounter, k.C1d0);
            if (k.Touch != r.TouchedBy)
            {
                wrong.Add($"t{tick} slot {slot} (type {k.Type}) touched by {r.TouchedBy?.ToString() ?? "none"} (key {k.Touch?.ToString() ?? "none"})");
            }

            if (!k.Full)
            {
                continue;
            }

            Check("flags", r.Flags, k.Flags);
            Check("fx", r.ForceX, k.Fx);
            Check("fy", r.ForceY, k.Fy);
            Check("fz", r.ForceZ, k.Fz);
            Check("animation asked", r.TargetAnimation, k.AnimT);
            Check("direction asked", r.TargetDirection, k.DirT);
            Check("end of animation", r.AnimationEnd, k.AnimEnd);
            Check("+0x274", r.Plus274, k.B274);
            Check("+0x27C", r.Plus27C, k.B27C);
            Check("+0x280", r.Word280, k.W280);
            Check("+0x284", r.Word284, k.W284);
            Check("+0x288", r.Word288, k.W288);
            Check("+0x28C", r.Word28C, k.W28C);
            Check("+0x290", r.Word290, Expected290(key, tick, slot, k, options));
            Check("+0xCC", r.Push0, k.Cc);
            Check("+0xD0", r.Push1, k.D0);
            Check("final x (+0xDC)", r.FinalX, k.Dc);
            Check("final y (+0xE0)", r.FinalY, k.E0);
            Check("forceAdjusted", r.Adjusted, k.Adjusted);
            Check("ground", r.Ground, k.Ground);
            Check("slope", r.Slope, k.Slope);
            Check("blocker +0x20", r.Blocked ? 1 : 0, k.C20 != 0 ? 1 : 0);
            Check("attack attribute", r.Attribute ?? -1, k.AtkAttr);
            Check("attack power", r.Power ?? -1, k.AtkPow);
            if (k.Hb is { } hb)
            {
                var box = new[] { r.Box[0], r.Box[1], r.Box[2] + 1, r.Box[3], r.Box[4], r.Box[5] };
                if (!box.SequenceEqual(hb))
                {
                    wrong.Add($"t{tick} slot {slot} (type {k.Type}) box [{string.Join(",", box)}] (key [{string.Join(",", hb)}])");
                }
            }

            if (!IsBirth(key, tick, slot) && r.Status != EntityStatus.FlagToDestroy)
            {
                // From the tick after the birth (D-H4F1-12 (2)): the DLL validates the switch of animation at the end of the frame, the binary's UpdateAnimation runs in the tick of the birth; the key's line t is compared with the DLL's end of the same frame.
                Check("animation row", r.RowAtEnd, k.Row);
                Check("current animation", r.AnimationAtEnd, k.AnimC);
                Check("current direction", r.DirectionAtEnd, k.DirC);
            }
        }
    }

    /// <summary>
    /// The events of the line t: the effects 26 and the sounds of the line (the hook of the cancellation and the sound player), then the effects 5, 8, 9 and 14 as the new slots of the reservoir at the line t + 1 (D-H4F1-12 (3)): the number of each identifier, and the animation and place of the 9 and the 14 (the 5 and the 8 are attached to an entity in the key: only their number);
    /// and the blocks hit. An event of the key of another family is a difference.
    /// </summary>
    private static void Events(List<string> wrong, WaterTome1Key key, WaterTome1Run run, int tick, Options options)
    {
        var k = key.At(tick);
        var events = WaterTome1Key.NormalEvents(k);
        static bool Now(string e) => e.StartsWith("fx(26,", StringComparison.Ordinal) || e.StartsWith("snd(", StringComparison.Ordinal);
        var wantNow = events.Where(Now).ToList();
        var gotNow = run.Events[tick].ToList();
        if (!wantNow.SequenceEqual(gotNow))
        {
            wrong.Add($"t{tick}: events [{string.Join("; ", gotNow)}] (key [{string.Join("; ", wantNow)}])");
        }

        var wantLater = events.Where(e => !Now(e)).ToList();
        foreach (var unknown in wantLater.Where(e => !e.StartsWith("attach(", StringComparison.Ordinal) && !e.StartsWith("fx(7,", StringComparison.Ordinal) && !e.StartsWith("fx(9,", StringComparison.Ordinal) && !e.StartsWith("fx(14,", StringComparison.Ordinal)))
        {
            wrong.Add($"t{tick}: the key's event {unknown} is of no family the bench reads");
        }

        if (run.NewSlots.TryGetValue(tick + 1, out var fresh))
        {
            static string Id(string e) => e.StartsWith("attach(", StringComparison.Ordinal) ? e[7..^1] : e[3..e.IndexOf(',', StringComparison.Ordinal)];
            var wantIds = wantLater.GroupBy(Id).ToDictionary(g => g.Key, g => g.Count());
            var gotIds = fresh.GroupBy(f => f.Effect.ToString(System.Globalization.CultureInfo.InvariantCulture)).ToDictionary(g => g.Key, g => g.Count());
            if (!wantIds.OrderBy(p => p.Key).SequenceEqual(gotIds.OrderBy(p => p.Key)))
            {
                wrong.Add($"t{tick}: effects of the reservoir at t + 1 by identifier [{string.Join(", ", gotIds.OrderBy(p => p.Key).Select(p => $"{p.Key}x{p.Value}"))}] (key [{string.Join(", ", wantIds.OrderBy(p => p.Key).Select(p => $"{p.Key}x{p.Value}"))}])");
            }

            var places = wantLater.Where(e => e.StartsWith("fx(", StringComparison.Ordinal)).ToList();
            if (options.Rings && events.Contains("snd(48)"))
            {
                // D-H4F2-9: the rings of the full heal, a set (the order of the cells of the reservoir is not affirmed).
                places = places.Where(e => !e.StartsWith("fx(14,", StringComparison.Ordinal)).Concat(RingPlaces(places.Where(e => e.StartsWith("fx(14,", StringComparison.Ordinal)))).ToList();
            }

            var wantPlaces = places.Order(StringComparer.Ordinal).ToList();
            var gotPlaces = fresh.Where(f => f.Effect is 7 or 9 or 14).Select(f => f.Text).Order(StringComparer.Ordinal).ToList();
            if (!wantPlaces.SequenceEqual(gotPlaces))
            {
                wrong.Add($"t{tick}: places of the effects 7, 9 and 14 [{string.Join("; ", gotPlaces)}] (key [{string.Join("; ", wantPlaces)}])");
            }
        }

        if (!k.Hits.Order().SequenceEqual(run.Hits[tick].Order()))
        {
            wrong.Add($"t{tick}: hits [{string.Join(",", run.Hits[tick])}] (key [{string.Join(",", k.Hits)}])");
        }
    }

    internal static string Show(IReadOnlyList<string> wrong) => wrong.Count == 0 ? string.Empty : wrong.Count + " differences: " + Environment.NewLine + string.Join(Environment.NewLine, wrong.Take(14));
}
