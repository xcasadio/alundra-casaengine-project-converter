#nullable enable
using System;
using System.Collections.Generic;
using System.Linq;
using Alundra.Entities;

namespace Alundra.Tests.Ai.Items;

/// <summary>
/// E20.h4e2 T1 bis: the comparison of a run of the DLL (<see cref="WindTome2Run"/>) with a key (<see cref="WindTome2Key"/>), tick by tick, field by field, every key BY ITS CLASS of D-H4E2-12 (<see cref="WindTome2Key.Classes"/>); every difference is a line of text (an empty list is equality). The DLL's Z is the binary's minus 1 (ADR-0026).
/// <list type="bullet">
/// <item><description>Class E: every column exact at every line. Class B: every column exact to the line <c>tc - 1</c>; from <c>tc</c>, for the TARGETS only, X, Y, <c>FinalForceX/Y</c>, <c>ForceAdjusted</c>, the value of each push and the position of the effects 9 leave the comparison (X and Y stay bounded, per target and per axis, by 8 raw units plus the sum of the absolute values of
/// the key's pushes on that target and axis from <c>tc</c> to the line compared); the hero, the item, the pointer, the generator, the whole tornado, the target's status, type, flags, Z, forces, ground, <c>+0x1CC</c> and <c>+0x1D0</c>, the tick and the case of each push, the tick of each touch and the number of the effects 9 per tick stay exact. The six keys of the walls and the step are STRICT (P17, (w4)):
/// X and <c>ForceAdjusted</c> of the targets stay exact. Class R (the ring): exact to the line <c>tc - 1</c>; from <c>tc</c> only the hero, the item, the pointer, the set of the living entities, the whole tornado and, for the targets, the status, the type, the flags, Z, the forces, the ground and <c>+0x1CC</c>.</description></item>
/// <item><description>The columns: the hero (the animation asked and the current one, X, Y, Z), the item (in use, phase, counter) and the magic, the case of the pointer, the generator (the state at the head of the tick and the steps in the frame), and per entity the status, the type, the flags, X, Y, Z, the forces, <c>FinalForceX/Y</c> read at the end of the tick (R-EL-8: never <c>AdjustedForceX/Y</c>) and, on the
/// tornado alone the key's <c>finz</c> (read as <see cref="EntityScriptProxy.TickForceZ"/>: the DLL's <c>FinalForceZ</c> is 0 once the tornado has landed, measured at every tick of every key, where the binary keeps -(Gravity &lt;&lt; 8) in its word; <c>TickForceZ</c> is the DLL's member for the force of the tick as the binary's passes read it before the landing resets it, E19.d2c2 F2b: a deviation from the plan's literal column, see the results),
/// <c>ForceAdjusted</c>, the ground, the two counters <c>+0x1CC</c> and <c>+0x1D0</c>, the hit boxes, the attack, the end of the animation; the pushes C65 wrote; the touches; the events (the effects 9 and 18, the sound 23) and the forces of the effects 18. NEVER <c>id</c>, <c>count</c> or <c>ident</c> (the relation "same entity" replaces them) or the hit points of the blocks (D-H4D2-11).</description></item>
/// </list>
/// </summary>
internal static class WindTome2Compare
{
    private const int Slack = 8;

    /// <summary>Everything, every line of the key, by the class and the <c>tc</c> of <paramref name="cls"/>.</summary>
    internal static List<string> Everything(WindTome2Key key, WindTome2Run run, WindTome2Key.ClassOf cls)
    {
        var wrong = new List<string>();
        var tc = cls.Tc ?? int.MaxValue;
        var sumX = new Dictionary<int, long>();
        var sumY = new Dictionary<int, long>();
        for (var tick = 1; tick <= key.LastTick; tick++)
        {
            var k = key.At(tick);
            var relaxed = cls.Class != WindTome2Key.KeyClass.E && tick >= tc;
            var ring = cls.Class == WindTome2Key.KeyClass.R && relaxed;
            if (relaxed)
            {
                foreach (var (slot, push) in k.Push)
                {
                    sumX[slot] = sumX.GetValueOrDefault(slot) + Math.Abs((long)push.X);
                    sumY[slot] = sumY.GetValueOrDefault(slot) + Math.Abs((long)push.Y);
                }
            }

            HeroAndItem(wrong, k, run, tick);
            if (!ring)
            {
                Generator(wrong, k, run, tick);
                Pushes(wrong, k, run, tick, valuesToo: !relaxed);
                Events(wrong, k, run, tick, sparkPlaceToo: !relaxed);
            }

            Entities(wrong, key, run, tick, cls, relaxed, ring, sumX, sumY);
        }

        return wrong;
    }

    private static void HeroAndItem(List<string> wrong, WindTome2Key.Row k, WindTome2Run run, int tick)
    {
        var h = run.Hero[tick];
        if ((h.ItemInUse, h.Phase, h.Counter, h.Mp, h.PointerSlot) != ((uint)k.Item.InUse, k.Item.Phase, k.Item.Counter, k.Mp, k.PointerSlot))
        {
            wrong.Add($"t{tick}: item {h.ItemInUse:X} phase {h.Phase} counter {h.Counter} magic {h.Mp} pointer {h.PointerSlot?.ToString() ?? "none"} (key {k.Item.InUse:X} phase {k.Item.Phase} counter {k.Item.Counter} magic {k.Mp} pointer {k.PointerSlot?.ToString() ?? "none"})");
        }

        if ((h.TargetAnimation, h.AnimationAtEnd, h.PosX, h.PosY, h.PosZ + 1) != (k.Hero.AnimT, k.Hero.AnimC, k.Hero.X, k.Hero.Y, k.Hero.Z))
        {
            wrong.Add($"t{tick}: hero animation {h.TargetAnimation}/{h.AnimationAtEnd} at ({h.PosX}, {h.PosY}, {h.PosZ + 1}) (key {k.Hero.AnimT}/{k.Hero.AnimC} at ({k.Hero.X}, {k.Hero.Y}, {k.Hero.Z}))");
        }
    }

    /// <summary>The generator at the head of the tick and its steps in the frame (the key's draws plus the step of the end of the frame): one tick a frame.</summary>
    private static void Generator(List<string> wrong, WindTome2Key.Row k, WindTome2Run run, int tick)
    {
        if (run.StateAtHead[tick] != k.Rng0)
        {
            wrong.Add($"t{tick}: generator {run.StateAtHead[tick]} at the head (key {k.Rng0})");
        }

        var draws = WindTome2Run.Steps(k.Rng0, k.Rng1);
        if (run.FrameSteps[tick] != draws + 1)
        {
            wrong.Add($"t{tick}: {run.FrameSteps[tick]} steps of the generator (key {draws} draws + 1)");
        }

        if (draws != k.Draws)
        {
            wrong.Add($"t{tick}: the key's own draws {k.Draws} are not the steps from rng0 to rng1");
        }
    }

    /// <summary>The pushes C65 wrote: the case at every line; the two words only where <paramref name="valuesToo"/>.</summary>
    private static void Pushes(List<string> wrong, WindTome2Key.Row k, WindTome2Run run, int tick, bool valuesToo)
    {
        var got = run.Pushes[tick].OrderBy(p => p.Slot).ToList();
        var want = k.Push.OrderBy(p => p.Key).ToList();
        var slots = got.Select(p => p.Slot).SequenceEqual(want.Select(p => p.Key));
        if (!slots || (valuesToo && !got.Select(p => (p.X, p.Y)).SequenceEqual(want.Select(p => p.Value))))
        {
            wrong.Add($"t{tick}: pushes [{string.Join("; ", got.Select(p => $"{p.Slot}:({p.X},{p.Y})"))}] (key [{string.Join("; ", want.Select(p => $"{p.Key}:({p.Value.X},{p.Value.Y})"))}])");
        }
    }

    /// <summary>The events (effects, sounds), the forces of the effects 18 and the touches. <paramref name="sparkPlaceToo"/> false: the effects 9 are compared by number, not by position (it follows the target).</summary>
    private static void Events(List<string> wrong, WindTome2Key.Row k, WindTome2Run run, int tick, bool sparkPlaceToo)
    {
        static string Anonymous(string e) => e.StartsWith("fx(9,", StringComparison.Ordinal) ? "fx(9)" : e;
        var want = k.Events.ToList();
        var got = run.Events[tick].ToList();
        if (!sparkPlaceToo)
        {
            want = want.Select(Anonymous).Order(StringComparer.Ordinal).ToList();
            got = got.Select(Anonymous).Order(StringComparer.Ordinal).ToList();
        }

        if (!want.SequenceEqual(got))
        {
            wrong.Add($"t{tick}: events [{string.Join("; ", got)}] (key [{string.Join("; ", want)}])");
        }

        // The forces of the effects of the tick: the key lists those of the effects 9 too (the sparks of the hit pass, whose forces the bench does not read), so they are compared at the lines with no effect 9.
        if (!k.Events.Any(e => e.StartsWith("fx(9,", StringComparison.Ordinal)) && !k.EffectForces.SequenceEqual(run.EffectForces[tick]))
        {
            wrong.Add($"t{tick}: forces of the effects {run.EffectForces[tick].Count} differ from the key's {k.EffectForces.Count}");
        }

        if (!k.Hits.Order().SequenceEqual(run.Hits[tick].Order()))
        {
            wrong.Add($"t{tick}: hits [{string.Join(",", run.Hits[tick])}] (key [{string.Join(",", k.Hits)}])");
        }
    }

    private static void Entities(List<string> wrong, WindTome2Key key, WindTome2Run run, int tick, WindTome2Key.ClassOf cls, bool relaxed, bool ring, Dictionary<int, long> sumX, Dictionary<int, long> sumY)
    {
        var expected = key.At(tick).Ents;
        var actual = run.Entities[tick];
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
            if (tick > 1 && key.At(tick - 1).Ents.TryGetValue(slot, out var before) && run.Entities[tick - 1].TryGetValue(slot, out var dllBefore) && before.Status != 4)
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
            Check("flags", r.Flags, k.Flags);
            Check("z+1", r.PosZ + 1, k.Z);
            Check("fx", r.ForceX, k.Fx);
            Check("fy", r.ForceY, k.Fy);
            Check("ground", r.Ground, k.Ground);
            Check("counter 1CC", r.DamagedCounter, k.C1cc);
            if (k.Type == WindTome2Run.Tornado)
            {
                Check("x", r.PosX, k.X);
                Check("y", r.PosY, k.Y);
                Check("fz", r.ForceZ, k.Fz);
                Check("final x", r.FinalX, k.FinX);
                Check("final y", r.FinalY, k.FinY);
                Check("final z (TickForceZ)", r.TickForceZ, k.FinZ);
                Check("adjusted", r.Adjusted, k.Adjusted);
                Check("counter 1D0", r.CollisionCounter, k.C1d0);
                Check("attack attribute", r.AttackAttribute, k.AtkAttr);
                Check("attack power", r.AttackPower, k.AtkPow);
                Check("end of animation", r.AnimationEnd, k.AnimEnd);
                if (k.Hb is { } hb && !r.Box.SequenceEqual(new[] { hb[0], hb[1], hb[2] - 1, hb[3], hb[4], hb[5] }))
                {
                    wrong.Add($"t{tick} tornado box [{string.Join(",", r.Box)}] (key [{string.Join(",", hb)}], Z minus 1)");
                }

                continue;
            }

            if (!ring)
            {
                Check("counter 1D0", r.CollisionCounter, k.C1d0);
            }

            if (!relaxed)
            {
                Check("x", r.PosX, k.X);
                Check("y", r.PosY, k.Y);
                Check("final x", r.FinalX, k.FinX);
                Check("final y", r.FinalY, k.FinY);
                Check("adjusted", r.Adjusted, k.Adjusted);
                continue;
            }

            if (ring)
            {
                continue;
            }

            // Class B from tc: X and Y bounded by 8 raw units plus the pushes of the key on that target and axis since tc; the walls and the step keep X and ForceAdjusted exact.
            if (Math.Abs((long)r.PosX - k.X) > Slack + sumX.GetValueOrDefault(slot))
            {
                wrong.Add($"t{tick} slot {slot}: x {r.PosX} is {Math.Abs((long)r.PosX - k.X)} raw units from the key's {k.X}, beyond 8 + {sumX.GetValueOrDefault(slot)}");
            }

            if (Math.Abs((long)r.PosY - k.Y) > Slack + sumY.GetValueOrDefault(slot))
            {
                wrong.Add($"t{tick} slot {slot}: y {r.PosY} is {Math.Abs((long)r.PosY - k.Y)} raw units from the key's {k.Y}, beyond 8 + {sumY.GetValueOrDefault(slot)}");
            }

            if (cls.Strict)
            {
                Check("x (strict)", r.PosX, k.X);
                Check("adjusted (strict)", r.Adjusted, k.Adjusted);
            }
        }
    }

    internal static string Show(IReadOnlyList<string> wrong) => wrong.Count == 0 ? string.Empty : wrong.Count + " differences: " + Environment.NewLine + string.Join(Environment.NewLine, wrong.Take(14));
}
