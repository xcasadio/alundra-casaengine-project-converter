#nullable enable
using System;
using System.Collections.Generic;
using System.Linq;
using Alundra.Entities;

namespace Alundra.Tests.Ai.Items;

/// <summary>
/// E20.h4e1 T1: the comparison of a run of the DLL (<see cref="WindTome1Run"/>) with a key (<see cref="WindTome1Key"/>), tick by tick, field by field, with NO tolerance (R-EL-5 is without object: the strikes fall on the ground and meet no wall); every difference is a line of text (an empty list is equality).
/// The DLL's Z is the binary's minus 1 (the rest height is 0 for the DLL, 1 in the keys: the comparison adds 1 to the DLL's Z, ADR-0026). The columns compared: the hero (animation asked, current animation, X, Y, Z), the item (in use, phase, counter, last target), the magic, the generator and, per entity, the status, the type, X, Y, Z, the two counters,
/// the touch and, for a strike, the flags, the forces, the animation asked, the end of the animation and the ground, and the events (the effects of the hit pass and the sounds) and the blocks hit. NEVER <c>id</c> (the relation "same entity" replaces it), <c>b4</c>, <c>box</c>, <c>curatk</c>, <c>cnt1c</c>, <c>hp</c>. The hit points of a block are not compared: the block of the sprite 25
/// of the DLL's bench has no damage pass (the key's <c>resolved</c> is the oracle's own stub of it); the touches that cause the damage (the counters, the touch, the hits, the sparks) are. The word <c>+0x144</c> of a newborn the key destroys at its birth (the status 4 in the row of its birth tick) is not compared: the DLL never writes
/// <c>IsOnGround</c> at the birth (D-H4E1-5: the pilot reads <c>PosZ &lt;= FloorHeight</c>); the destruction itself (the status 4 of that row) is. The fraction of the raw X of a block (<c>xraw</c> of the key, 0xFFFF in <c>edge_east160_frac</c>) cannot be held by a block of the bench (the engine pulls the position of an entity from its float root at each tick: the whole pixel), so the X of that key that is the block's raw X (the block, and the strike born on it) is compared
/// minus its own fraction, exactly (<c>blockXFraction</c>: the key's raw X to its fraction); the decision the fraction is for (the floor of the difference, 160 px) is replayed by the vectors of (d1), which carry the raw words (critic section 4).
/// </summary>
internal static class WindTome1Compare
{
    /// <summary>The tick of birth of an entity in the key: the slot was free at the tick before (absent, or in the status 4 that frees it for the tick after), or held another entity.</summary>
    private static bool IsBirth(WindTome1Key key, int tick, int slot)
        => tick == 1 || !key.At(tick - 1).Ents.TryGetValue(slot, out var before) || before.Status == 4 || before.Id != key.At(tick).Ents[slot].Id;

    /// <summary>The entities: the same set of slots at every tick, the relation "same entity" from a tick to the next, and every field the key holds.</summary>
    internal static List<string> Entities(WindTome1Key key, WindTome1Run run, int from, int to, IReadOnlyDictionary<int, int>? blockXFraction = null)
    {
        var wrong = new List<string>();
        for (var tick = from; tick <= to; tick++)
        {
            var expected = key.At(tick).Ents;
            var actual = run.Entities[tick];
            if (!expected.Keys.Order().SequenceEqual(actual.Keys.Order()))
            {
                wrong.Add($"t{tick}: slots {string.Join(",", actual.Keys.Order())} (key {string.Join(",", expected.Keys.Order())})");
                continue;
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
                if (tick > from && key.At(tick - 1).Ents.TryGetValue(slot, out var before) && run.Entities[tick - 1].TryGetValue(slot, out var dllBefore) && before.Status != 4)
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
                Check("x", r.PosX, k.X - (blockXFraction != null && blockXFraction.TryGetValue(k.X, out var fraction) ? fraction : 0));
                Check("y", r.PosY, k.Y);
                Check("z+1", r.PosZ + 1, k.Z);
                Check("counter 1CC", r.DamagedCounter, k.C1cc);
                Check("counter 1D0", r.CollisionCounter, k.C1d0);
                Check("touched by", r.TouchedBy, k.Touch);
                if (k.Type != WindTome1Run.Strike)
                {
                    continue;
                }

                Check("flags", r.Flags, k.Flags);
                Check("fx", r.ForceX, k.Fx);
                Check("fy", r.ForceY, k.Fy);
                Check("fz", r.ForceZ, k.Fz);
                Check("animation asked", r.TargetAnimation, k.AnimT);
                Check("end of animation", r.AnimationEnd, k.AnimEnd);
                if (!(IsBirth(key, tick, slot) && k.Status == 4))
                {
                    Check("ground", r.Ground, k.Ground);
                }
            }
        }

        return wrong;
    }

    /// <summary>The hero, the item, the last target and the magic, tick by tick. <paramref name="heroTo"/>: the hero (animation, place) is compared up to that tick only (an interruption leaves the hero to the injury, R-EL-6: h4e1 does not compare it after the poke).</summary>
    internal static List<string> HeroAndItem(WindTome1Key key, WindTome1Run run, int from, int to, int? heroTo = null)
    {
        var wrong = new List<string>();
        for (var tick = from; tick <= to; tick++)
        {
            var k = key.At(tick);
            var h = run.Hero[tick];
            if ((h.ItemInUse, h.Phase, h.Counter, h.Mp, h.LastTargetSlot) != ((uint)k.Item.InUse, k.Item.Phase, k.Item.Counter, k.Mp, k.Item.LastTargetSlot))
            {
                wrong.Add($"t{tick}: item {h.ItemInUse:X} phase {h.Phase} counter {h.Counter} magic {h.Mp} last target {h.LastTargetSlot} (key {k.Item.InUse:X} phase {k.Item.Phase} counter {k.Item.Counter} magic {k.Mp} last target {k.Item.LastTargetSlot})");
            }

            if (heroTo is null || tick <= heroTo)
            {
                if ((h.TargetAnimation, h.AnimationAtEnd, h.PosX, h.PosY, h.PosZ + 1) != (k.Hero.AnimT, k.Hero.AnimC, k.Hero.X, k.Hero.Y, k.Hero.Z))
                {
                    wrong.Add($"t{tick}: hero animation {h.TargetAnimation}/{h.AnimationAtEnd} at ({h.PosX}, {h.PosY}, {h.PosZ + 1}) (key {k.Hero.AnimT}/{k.Hero.AnimC} at ({k.Hero.X}, {k.Hero.Y}, {k.Hero.Z}))");
                }
            }
        }

        return wrong;
    }

    /// <summary>The generator at the head of each tick and its steps in the frame (the key's draws plus the step of the end of the frame): one tick a frame.</summary>
    internal static List<string> Generator(WindTome1Key key, WindTome1Run run, int from, int to)
    {
        var wrong = new List<string>();
        for (var tick = from; tick <= to; tick++)
        {
            var k = key.At(tick);
            if (run.StateAtHead[tick] != k.Rng0)
            {
                wrong.Add($"t{tick}: generator {run.StateAtHead[tick]} at the head (key {k.Rng0})");
            }

            if (run.FrameSteps[tick] != WindTome1Run.Steps(k.Rng0, k.Rng1) + 1)
            {
                wrong.Add($"t{tick}: {run.FrameSteps[tick]} steps of the generator (key {WindTome1Run.Steps(k.Rng0, k.Rng1)} draws + 1)");
            }

            if (WindTome1Run.Steps(k.Rng0, k.Rng1) != k.Draws)
            {
                wrong.Add($"t{tick}: the key's own draws {k.Draws} are not the steps from rng0 to rng1");
            }
        }

        return wrong;
    }

    /// <summary>The events of each tick (effects created, sounds) and the blocks hit. <paramref name="heroSoundFrom"/>: from that tick the sound 23 is the hero's injury, not the spell's (R-EL-6: the hero after the poke is not compared by h4e1; the key's oracle plays it at the poke, the DLL's state 0x31 by its own rule): it is left out on both sides.</summary>
    internal static List<string> Events(WindTome1Key key, WindTome1Run run, int from, int to, int? heroSoundFrom = null, IReadOnlyDictionary<int, int>? blockXFraction = null)
    {
        var wrong = new List<string>();
        for (var tick = from; tick <= to; tick++)
        {
            var hurtSound = heroSoundFrom is { } f && tick >= f;
            var expected = WindTome1Key.NormalEvents(key.At(tick)).Where(e => !(hurtSound && e == "snd(23)")).Select(e => WithoutFraction(e, blockXFraction)).ToList();
            var actual = run.Events[tick].Where(e => !(hurtSound && e == "snd(23)")).ToList();
            if (!expected.SequenceEqual(actual))
            {
                wrong.Add($"t{tick}: events [{string.Join("; ", actual)}] (key [{string.Join("; ", expected)}])");
            }

            var hits = key.At(tick).Hits.Order().ToList();
            if (!hits.SequenceEqual(run.Hits[tick].Order()))
            {
                wrong.Add($"t{tick}: hits [{string.Join(",", run.Hits[tick])}] (key [{string.Join(",", hits)}])");
            }
        }

        return wrong;
    }

    private static readonly System.Text.RegularExpressions.Regex Effect = new(@"^fx\(9,0,(-?\d+),(-?\d+),(-?\d+)\)$", System.Text.RegularExpressions.RegexOptions.Compiled);

    /// <summary>The spark of a hit on a block whose raw X holds a fraction the bench cannot hold: it is created at the centre of the box, one raw unit before the raw X (x - 1); the key's event is moved by the fraction.</summary>
    private static string WithoutFraction(string normalEvent, IReadOnlyDictionary<int, int>? blockXFraction)
    {
        var m = blockXFraction is null ? null : Effect.Match(normalEvent);
        if (m is { Success: true } && int.TryParse(m.Groups[1].Value, out var x) && blockXFraction!.TryGetValue(x + 1, out var fraction))
        {
            return $"fx(9,0,{x - fraction},{m.Groups[2].Value},{m.Groups[3].Value})";
        }

        return normalEvent;
    }

    /// <summary>Everything, tick <paramref name="from"/> to <paramref name="to"/>.</summary>
    internal static List<string> Everything(WindTome1Key key, WindTome1Run run, int from, int to, int? heroTo = null, int? heroSoundFrom = null, IReadOnlyDictionary<int, int>? blockXFraction = null)
    {
        var all = new List<string>();
        all.AddRange(HeroAndItem(key, run, from, to, heroTo));
        all.AddRange(Generator(key, run, from, to));
        all.AddRange(Entities(key, run, from, to, blockXFraction));
        all.AddRange(Events(key, run, from, to, heroSoundFrom, blockXFraction));
        return all;
    }

    internal static string Show(IReadOnlyList<string> wrong) => wrong.Count == 0 ? string.Empty : wrong.Count + " differences: " + Environment.NewLine + string.Join(Environment.NewLine, wrong.Take(14));
}
