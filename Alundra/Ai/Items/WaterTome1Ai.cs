#nullable enable
using System;
using System.Collections.Generic;
using Alundra.Combat;
using Alundra.Entities;
using Alundra.Events;
using Alundra.Hero;
using Alundra.Maps;
using Alundra.Rendering.Effects;
using Alundra.Session;

namespace Alundra.Ai.Items;

/// <summary>
/// E20.h4f1 (docs/plan-e20-heros.md section 1.31.9, D-H4F1-1 to D-H4F1-12): the water tome 1, the item <c>0x2D</c>: the table of the births of the pilot <c>0x80035790</c> (<see cref="Table"/>), the native handler C75 (<c>0x8007BD8C</c>, slot C) for the sprite type 19, the orb (<see cref="OrbTick(EntityScriptProxy, IEntityWorldContext, GameState)"/>),
/// and the cancellation <c>0x80034C54</c> (<see cref="Cancel(EntityScriptProxy)"/>). The pilot itself (<c>Drive</c>) is the phase A2 of the slice, the entries <c>0x2D</c> of the three seams of the item in use and the key of C75 in <see cref="NativeSpriteRegistry.CreateForProduction"/> its phase B: in the phase A1 this class is inert in production (the tests install the key themselves). The heal <c>0x80032F84</c> is
/// <see cref="HeroHeals.LargeHeart"/> (E20.e0c). The program A254 of the sprite 19 is empty and its E0 is in line in <see cref="EventProgramRunner"/>: neither is registered.
/// <list type="bullet">
/// <item><description>C75, each tick of an orb from the tick after its birth. Unless the Circle is held (the bit <c>0x20</c> of the pad, a halfword) the duration (<c>+0x290</c>, <see cref="TomeWords.ReadAiWord"/> 4) loses one; held, it is frozen (D-H4F1-10). <b>Duration above zero, the orbit</b>: the radius (<c>+0x288</c>) tends to the target of its mode
/// (<c>+0x284</c>: 0 the word <c>+0x274</c>, 1 the word <c>+0x278</c>; the steps p2 = <c>+0x27C</c>): going out, <c>r += p2</c> (and 64 more while <c>r</c> is below <c>+0x274</c>); coming back, <c>r -= p2</c>; at the arrival the radius is the target and the mode flips. The angle (<c>+0x28C</c>) advances by the step (<c>+0x280</c>) modulo 256, and the push
/// (<c>+0xCC</c> and <c>+0xD0</c>, <see cref="EntityScriptProxy.PreviousAdjustedForceX"/> and <c>Y</c>, assigned and consumed by the physics of the same tick, E20.i2b) is the ellipse 3:2 around the hero: <c>hX + 3 sin(a) r + hForceX - X</c> and <c>hY + 2 cos(a) r + hForceY - Y</c> (the tables of <see cref="SpellSineTable"/>), the Z force
/// <c>hZ - Z + 0x80000</c>. <b>Duration zero, the release</b>: the query of the spells (<see cref="TargetQuery.Find"/>, the orb, the mask <see cref="EntityFlags.ClassA"/>, the type the low nibble of the attribute byte of its attack, 9) lists the enemies, nearest first, and <b>the first result only</b> decides: when its key is below <c>0x3840</c> (120 px, compared
/// SIGNED, <see cref="TargetQuery.DistanceKey"/>) the direction is that of the raw differences (<see cref="ScriptHelper.GetDirectionToTarget"/>), otherwise (no result, or too far) one number below 32 is drawn; the velocity is <c>OffsetXList[d] &lt;&lt; 8</c> in <c>+0x274</c> and <c>OffsetYList[d] &lt;&lt; 8</c> in <c>+0x278</c>, the flags gain <c>0x2130</c> (of which only the gravity is new)
/// and the Z force is <c>0xA0000</c>. <b>Duration below zero, the flight</b>: the push is the velocity (<c>+0xCC = +0x274</c>, <c>+0xD0 = +0x278</c>), at every tick, the tick of the release included. The binary leaves the duration at 0 at the release, so that a Circle held from the next tick releases AGAIN at every tick (the defect D-W1); the corrected release (Q-H4F1-1, answer A, D-H4F1-9) writes -1 there: the orb is released once.</description></item>
/// <item><description>The cancellation <c>0x80034C54</c>, called with the item still in use (only when it is <c>0x2D</c> or <c>0x2E</c>: the dispatcher of the binary): the slots 1 to the count INCLUDED are looked at in order; each entity of the type 19 at the status <see cref="EntityStatus.Normal"/> gives the effect 26 at its raw place (the Z in the binary's frame, created at once on the effect stage and handed
/// to <see cref="NativeEffects.CreatedForTests"/>), THEN is destroyed by the one-argument destruction (<c>DestroyEntity(e)</c>: no break effect). The orbs at the status <see cref="EntityStatus.Deactivated"/> are not touched. The hero and the item are not touched (the item is freed by <see cref="PlayerManager.CancelItemMode"/>).</description></item>
/// </list>
/// The settings of the query, the count, the Circle and the corrected release are parameters of the overloads (D-H4F1-11, the precedent D-H4D2-10): the production calls the shorter ones, which give the values of production; nothing is made mutable.
/// </summary>
internal static class WaterTome1Ai
{
    /// <summary>The sprite type of the orbs: 19 (<c>0x13</c>, of the global page).</summary>
    internal static readonly int[] SpriteTypes = { 19 };

    /// <summary>The program code of C75 in slot C.</summary>
    internal const int OrbCode = 75;

    /// <summary>The keys this class registers (the pins of the registry follow them).</summary>
    internal static readonly IReadOnlyList<(int Slot, int Code)> Keys = new[] { (ScriptHelper.ProgramCTick, OrbCode) };

    /// <summary>The tick of the sentinel record of the table: <c>0xFFFF</c>.</summary>
    internal const int TableSentinel = 0xFFFF;

    /// <summary>One record of the table of the births of the pilot, 14 bytes in the executable (<c>0x80023544</c>): the counter of the tick of the birth, the three orbit words p0, p1, p2, the step p3, the base angle and the duration.</summary>
    internal readonly record struct TableEntry(int Tick, int P0, int P1, int P2, int P3, int Base, int Duration);

    /// <summary>The table of the water tome 1 (<c>0x80023544</c>, MEASURED by <c>e20-h4f1/t1/dump_table.py</c>): three orbs, at the counters 40, 60 and 80 (the world ticks 42, 62 and 82), 85 steps of the angle apart; the sentinel record that ends the table is <see cref="TableSentinel"/>.</summary>
    internal static IReadOnlyList<TableEntry> Table { get; } = new[]
    {
        new TableEntry(40, 1024, 3072, 16, 7, 0, 340),
        new TableEntry(60, 1024, 3072, 16, 7, 85, 340),
        new TableEntry(80, 1024, 3072, 16, 7, 170, 340),
    };

    /// <summary>The corrected release of production (Q-H4F1-1, answer A): the orb is released once.</summary>
    internal const bool ReleaseOnce = true;

    private const int OrbType = 19;

    /// <summary>The global effect of the cancellation: the effect 26, the animation 0.</summary>
    private const int CancelEffect = 26;

    /// <summary>The Circle button, the bit <c>0x20</c> of the pad.</summary>
    private const uint CircleBit = PadState.Circle;

    /// <summary>The growth of the radius below the first target (p0): 64 more than the step.</summary>
    private const int NearBonus = 64;

    /// <summary>The distance key below which the release aims: <c>0x3840</c> = 14 400 = 120 px squared.</summary>
    private const int AimKey = 0x3840;

    /// <summary>The bound of the draw of the direction of the release: the 32 directions.</summary>
    private const int DirectionBound = 32;

    /// <summary>The flags the release raises (<c>0x2130</c>, of which only the gravity bit <c>0x100</c> is new on the sprite's <c>0x32034</c>).</summary>
    private const uint ReleaseFlags = 0x2130;

    /// <summary>The Z force of the release: <c>0xA0000</c> (10 px up); the Z force of the orbit follows the hero 8 px above him: <c>0x80000</c>.</summary>
    private const int ReleaseForceZ = 0xA0000;

    private const int OrbitLift = 0x80000;

    /// <summary>The words of the orb in <see cref="TomeWords.ReadAiWord"/>: <c>+0x280</c> the step of the angle, <c>+0x284</c> the mode, <c>+0x288</c> the radius, <c>+0x28C</c> the angle, <c>+0x290</c> the duration.</summary>
    private const int Step = 0;

    private const int Mode = 1;
    private const int Radius = 2;
    private const int Angle = 3;
    private const int Duration = 4;

    /// <summary>
    /// C75 as the registry runs it: the hero is the one of the world, the Circle that of the pad of the state, the count of the query is the highest slot of the entities born (<see cref="TargetQuery.StoredCount"/>), the settings of the query those of production and the release is made once (<see cref="ReleaseOnce"/>).
    /// A world without a hero does nothing (the binary always has one).
    /// </summary>
    internal static void OrbTick(EntityScriptProxy orb, IEntityWorldContext context, GameState state)
    {
        if (context.PlayerEntity is not { } hero)
        {
            return;
        }

        OrbTick(orb, hero, context.SpawnedEntities, TargetQuery.StoredCount(context.SpawnedEntities), TargetQuery.InclusiveBound, TargetQuery.SortThreshold, (state.TickPad.ButtonsHold & CircleBit) != 0, ReleaseOnce);
    }

    /// <summary>
    /// C75 with the hero, the entities and the count of the query given (the word <c>[0x80134360]</c> of the vectors), the settings of the query, the Circle (<paramref name="held"/>) and the release (<paramref name="releaseOnce"/>): see the class. An orb without an attack asks the query for the type 0 (the binary reads the byte at the pointer <c>+0x1C8</c>;
    /// a null pointer has no oracle, the orb of the sprite 19 always holds an attack in the animation 0). The hero is the entity the orb follows: its position and its forces are read, it is never written.
    /// </summary>
    internal static void OrbTick(EntityScriptProxy orb, EntityScriptProxy hero, IReadOnlyList<EntityScriptProxy> entities, int count, bool inclusiveBound, int sortThreshold, bool held, bool releaseOnce)
    {
        unchecked
        {
            if (!held)
            {
                TomeWords.WriteAiWord(orb, Duration, TomeWords.ReadAiWord(orb, Duration) - 1);
            }

            var duration = TomeWords.ReadAiWord(orb, Duration);
            if (duration > 0)
            {
                Orbit(orb, hero);
                return;
            }

            if (duration == 0)
            {
                Release(orb, entities, count, inclusiveBound, sortThreshold, releaseOnce);
            }

            // The flight (the duration below zero, and the tick of the release): the push is the velocity.
            orb.PreviousAdjustedForceX = TomeWords.Read274(orb);
            orb.PreviousAdjustedForceY = orb.DelayOrAngleOrEntityId;
        }
    }

    private static void Orbit(EntityScriptProxy orb, EntityScriptProxy hero)
    {
        unchecked
        {
            var mode = TomeWords.ReadAiWord(orb, Mode);
            var radius = TomeWords.ReadAiWord(orb, Radius);
            var near = TomeWords.Read274(orb);
            var target = mode == 0 ? near : orb.DelayOrAngleOrEntityId;
            var step = orb.ItemState;
            bool underway;
            if (target < radius)
            {
                radius -= step;
                underway = target < radius;
            }
            else
            {
                radius += step + (radius < near ? NearBonus : 0);
                underway = radius < target;
            }

            if (!underway)
            {
                radius = target;
                TomeWords.WriteAiWord(orb, Mode, mode ^ 1);
            }

            TomeWords.WriteAiWord(orb, Radius, radius);
            var angle = (TomeWords.ReadAiWord(orb, Angle) + TomeWords.ReadAiWord(orb, Step)) & 0xFF;
            TomeWords.WriteAiWord(orb, Angle, angle);
            orb.PreviousAdjustedForceX = hero.PosX + SpellSineTable.Sin[angle] * radius * 3 + hero.ForceX - orb.PosX;
            orb.PreviousAdjustedForceY = hero.PosY + SpellSineTable.Cos[angle] * radius * 2 + hero.ForceY - orb.PosY;
            orb.ForceZ = hero.PosZ - orb.PosZ + OrbitLift;
        }
    }

    private static void Release(EntityScriptProxy orb, IReadOnlyList<EntityScriptProxy> entities, int count, bool inclusiveBound, int sortThreshold, bool releaseOnce)
    {
        var type = (orb.CurrentAttack?.Attribute ?? 0) & 0xF;
        var found = TargetQuery.Find(entities, count, orb, EntityFlags.ClassA, type, inclusiveBound, sortThreshold);

        // The first result only decides (0x8007BF28-0x8007BF3C): its key, compared SIGNED, then the direction of the raw differences.
        int direction;
        if (found.Count > 0 && TargetQuery.DistanceKey(orb, found[0]) < AimKey)
        {
            direction = (int)ScriptHelper.GetDirectionToTarget(unchecked(found[0].PosX - orb.PosX), unchecked(found[0].PosY - orb.PosY));
        }
        else
        {
            direction = EnemyHelpers.Below(DirectionBound);
        }

        TomeWords.Write274(orb, AnimationTables.OffsetXList[direction] << 8);
        orb.DelayOrAngleOrEntityId = AnimationTables.OffsetYList[direction] << 8;
        orb.Flags |= ReleaseFlags;
        orb.ResyncControllerFromFlags(); // by assurance, as the neighbours: it has no observable effect on this entity (D-H4F1-12 (1)).
        orb.ForceZ = ReleaseForceZ;
        if (releaseOnce)
        {
            TomeWords.WriteAiWord(orb, Duration, -1);
        }
    }

    /// <summary>The pilot <c>0x80035790</c> (skeleton of the tests first, E20.h4f1 T1 bis): answers 0 and does nothing.</summary>
    internal static int Drive(EntityScriptProxy hero) => 0;

    /// <summary>The pilot with the entities and the count given (skeleton of the tests first).</summary>
    internal static int Drive(EntityScriptProxy hero, IReadOnlyList<EntityScriptProxy> entities, int count) => 0;

    /// <summary>The cancellation <c>0x80034C54</c> of the items <c>0x2D</c> and <c>0x2E</c>, as the entry of the item runs it: the count is the one of the world, the effects are created at once on the effect stage. See the class.</summary>
    internal static void Cancel(EntityScriptProxy hero)
    {
        if (hero.ScriptHost is not IEntityWorldContext world)
        {
            return;
        }

        Cancel(hero, world.SpawnedEntities, TargetQuery.StoredCount(world.SpawnedEntities));
    }

    /// <summary>
    /// The cancellation with the entities and the count given (the word <c>[0x80134360]</c> of the vectors, -1 included: no slot). The slots 1 to <paramref name="count"/> INCLUDED are looked at, the entities by their <see cref="EntityScriptProxy.Slot"/>; the effect is created at once by <see cref="EffectStage.CreateNow"/>
    /// (a queued effect would exist only when the stage plays its file) and handed to <see cref="NativeEffects.CreatedForTests"/>. The hero is not touched.
    /// </summary>
    internal static void Cancel(EntityScriptProxy hero, IReadOnlyList<EntityScriptProxy> entities, int count)
    {
        if (hero.ScriptHost is not IEntityWorldContext world)
        {
            return;
        }

        var stage = hero.ScriptHost.EffectStage;
        foreach (var entity in entities)
        {
            if (entity.Slot < 1 || entity.Slot > count || entity.SpriteType != OrbType || entity.Status != EntityStatus.Normal)
            {
                continue;
            }

            var made = stage?.CreateNow(false, CancelEffect, 0, entity.PosX, entity.PosY, unchecked(entity.PosZ + 1)); // the binary's frame of Z (ADR-0026).
            if (made is not null)
            {
                NativeEffects.CreatedForTests?.Invoke(made);
            }

            world.DestroyEntity(entity);
        }
    }

    /// <summary>Registers C75 for the type 19 alone; the disposable takes the key off (for the tests that register it themselves on a registry of their own).</summary>
    internal static IDisposable Register(NativeSpriteRegistry registry)
        => registry.Register(ScriptHelper.ProgramCTick, OrbCode, SpriteTypes, OrbTick);
}
