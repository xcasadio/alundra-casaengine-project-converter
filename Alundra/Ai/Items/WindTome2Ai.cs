#nullable enable
using System;
using System.Collections.Generic;
using Alundra.Combat;
using Alundra.Entities;
using Alundra.Events;
using Alundra.Hero;
using Alundra.Maps;
using Alundra.Rendering.Effects;

namespace Alundra.Ai.Items;

/// <summary>
/// E20.h4e2 (docs/plan-e20-heros.md section 1.31.8, D-H4E2-1 to D-H4E2-12): the wind tome 2, the item <c>0x32</c>: the native handler C65 (<c>0x8007AF20</c>, slot C) for the sprite type 24, the tornado, and the cancellation <c>0x80034EC4</c>. The pilot <c>0x80036218</c> (<see cref="Drive"/>, written in the phase A2 of the slice) is called by the seam of the tests only: the entries <c>0x32</c> of
/// the three seams of the item in use and the key of C65 in <see cref="NativeSpriteRegistry.CreateForProduction"/> its phase B: in the phases A1 and A2 this class is inert in production (the tests install the key themselves). The program A254 of the sprite 24 is empty and its E1 is in line in <see cref="EventProgramRunner"/>
/// (<c>DestroyEntity(self, -1)</c>): neither is registered. The second tornado, the sprite 154, has the same keys but nothing in the game makes it be born: it is not registered (D-H4E2-9).
/// <list type="bullet">
/// <item><description>C65, each tick of a tornado from the tick after its birth (<see cref="TornadoTick(EntityScriptProxy, IReadOnlyList{EntityScriptProxy}, int, bool, int)"/>): the query of the spells (<see cref="TargetQuery.Find"/>, the tornado, the mask <see cref="EntityFlags.ClassA"/>, the type the low nibble of the attribute byte of its attack, 11) lists the enemies, nearest first.
/// For each result in order: the raw differences <c>dx</c> and <c>dy</c> (the target minus the tornado, 16.16, 32 bits), their absolute values by <c>negu</c> (<c>|int.MinValue|</c> stays negative), compared SIGNED and strict: <c>|dx|</c> above <c>0x1400000</c> (320 px) or <c>|dy|</c> above <c>0xF00000</c> (240 px): the next candidate (no stop). The FIRST candidate in the window
/// decides, and only it: its direction <c>d</c> (<see cref="ScriptHelper.GetDirectionToTarget"/>, 0 south, 8 west, 16 north, 24 east) gives <c>idx = (d + 0x14) &amp; 31</c>, and on the TARGET (<see cref="EntityScriptProxy.PreviousAdjustedForceX"/> and <c>Y</c>, <c>+0xCC</c> and <c>+0xD0</c>) the push <c>(cos256[8 idx] * 3) &lt;&lt; 8</c> and <c>sin256[8 idx] &lt;&lt; 9</c>:
/// assignments, never a sum, for this tick (3 px at most on X, 2 on Y, clockwise on the screen towards the tornado). The physics of the same tick consumes it (E20.i2b). No number is drawn.</description></item>
/// <item><description>The cancellation <c>0x80034EC4</c>, called with the item still in use (only when it is <c>0x32</c>: the dispatcher of the binary): the slots 1 to the count INCLUDED are looked at in order; each entity of the type 24 at the status <see cref="EntityStatus.Normal"/> goes to the status <see cref="EntityStatus.Deactivated"/> and loses its blocker (the E1 in line of the
/// runner then destroys it, at the same tick), then gives 16 effects (<see cref="NativeEffects.CreateTornadoCancelEffect"/>, 48 draws when none is refused, 32 when the reservoir is full) at its raw place. The hero and the item are not touched (the item is freed by <see cref="PlayerManager.CancelItemMode"/>).</description></item>
/// </list>
/// The settings of the query and the count are parameters of the overloads (D-H4E2-8, D-H4D2-10): the production calls the shorter ones, which give the values of production; nothing is made mutable.
/// </summary>
internal static class WindTome2Ai
{
    /// <summary>The sprite type of the tornado: 24 (<c>0x18</c>, of the global page).</summary>
    internal static readonly int[] SpriteTypes = { 24 };

    /// <summary>The program code of C65 in slot C.</summary>
    internal const int TornadoCode = 65;

    /// <summary>The keys this class registers (the pins of the registry follow them).</summary>
    internal static readonly IReadOnlyList<(int Slot, int Code)> Keys = new[] { (ScriptHelper.ProgramCTick, TornadoCode) };

    private const int TornadoType = 24;

    /// <summary>The window of the pull: 320 px on X (<c>0x1400000</c>), 240 px on Y (<c>0xF00000</c>), raw 16.16 differences.</summary>
    private const int WindowX = 0x1400000;

    private const int WindowY = 0xF00000;

    /// <summary>The entry of the tables is <c>8 * ((direction + 0x14) &amp; 31)</c>: the 32 directions over the 256 entries, shifted by 20.</summary>
    private const int DirectionShift = 0x14;

    /// <summary>The factor of the X push (3 px per tick at most) and the shifts of the two pushes.</summary>
    private const int PushFactorX = 3;

    private const int PushShiftX = 8;
    private const int PushShiftY = 9;

    /// <summary>
    /// The pilot <c>0x80036218</c> of the item <c>0x32</c> (0: still in use; 1: finished, or cancelled by the guard, or the birth was refused); see the class. The counter is <see cref="EntityScriptProxy.ItemUseCounter"/> (not read), the phase <see cref="EntityScriptProxy.ItemUsePhase"/>, the pointer of the tornado
    /// <see cref="EntityScriptProxy.ItemSpawnedEntity"/>. Phase 0: the guard (<see cref="PlayerManager.TomeSlopeGuard"/>: non-zero, the answer), then 0 until the animation is <c>0x33</c>; then the tornado is born by the interface (<c>SpawnWarpEntity</c>, the sprite 24 of the global page, direction 0) at the hero's X, Y and Z, the pointer kept BEFORE the test of nullity
    /// (a refused birth keeps null and answers 1); the phase is 1 and the answer 0 (the phase 1 does not run in the same call: unobservable). Phase 1: the guard (non-zero: the answer 1, nothing restored); once the tornado is no longer the entity of its case (<see cref="TornadoChanged"/>) the animation is <c>0x34</c> and the phase 2, the answer 0; otherwise 0.
    /// Phase 2, with no guard: 0 while the animation is <c>0x34</c>, otherwise 1. Any other phase, negative ones included: 0, nothing written. No number is drawn, no sound is played, the hero is not moved.
    /// </summary>
    internal static int Drive(EntityScriptProxy hero)
    {
        switch (hero.ItemUsePhase)
        {
            case 0:
                return Birth(hero);
            case 1:
                return Wait(hero);
            case 2:
                return hero.TargetAnimationId == PlayerManager.TomeEndAnimationId ? 0 : 1;
            default:
                return 0;
        }
    }

    private static int Birth(EntityScriptProxy hero)
    {
        var guard = PlayerManager.TomeSlopeGuard(hero);
        if (guard != 0)
        {
            return guard;
        }

        if (hero.TargetAnimationId != PlayerManager.TomeHoldAnimationId)
        {
            return 0;
        }

        var tornado = (hero.ScriptHost as IEntityWorldContext)?.SpawnEntityBySpriteIndex(hero, false, TornadoType, hero.PosX, hero.PosY, hero.PosZ, 0);

        // The pointer is kept before the test of nullity.
        hero.ItemSpawnedEntity = tornado;
        if (tornado is null)
        {
            return 1;
        }

        hero.ItemUsePhase = 1;
        return 0;
    }

    private static int Wait(EntityScriptProxy hero)
    {
        var guard = PlayerManager.TomeSlopeGuard(hero);
        if (guard != 0)
        {
            return guard;
        }

        if (TornadoChanged(hero.ItemSpawnedEntity))
        {
            hero.TargetAnimationId = PlayerManager.TomeEndAnimationId;
            hero.ItemUsePhase = 2;
        }

        return 0;
    }

    /// <summary>
    /// The identity test of the pilot (D-H4E2-7, the rule of D-H4D2-4): the tornado kept at its birth is no longer the entity of its case once the case was recycled (<see cref="EntityStatus.Destroyed"/>, the pass of the recycling frees it the tick after its destruction) or taken off the table (<see cref="EntityScriptProxy.Slot"/> negative).
    /// An entity to destroy that is not recycled yet is still the tornado, and a missing pointer is no tornado.
    /// </summary>
    private static bool TornadoChanged(EntityScriptProxy? tornado) => tornado is null || tornado.Status == EntityStatus.Destroyed || tornado.Slot < 0;

    /// <summary>C65 as the registry runs it: the count of the query is the highest slot of the entities born (<see cref="TargetQuery.StoredCount"/>), the settings of the query those of production.</summary>
    internal static void TornadoTick(EntityScriptProxy tornado, IEntityWorldContext context)
        => TornadoTick(tornado, context.SpawnedEntities, TargetQuery.StoredCount(context.SpawnedEntities));

    /// <summary>
    /// C65 with the count of the query given (the word <c>[0x80134360]</c> of the vectors) and the settings of the query: see the class. A tornado without an attack asks the query for the type 0 (the binary reads the byte at the pointer <c>+0x1C8</c>; a null pointer has no oracle, the tornado of the sprite 24 always
    /// holds an attack in the animation 0).
    /// </summary>
    internal static void TornadoTick(EntityScriptProxy tornado, IReadOnlyList<EntityScriptProxy> entities, int count, bool inclusiveBound = TargetQuery.InclusiveBound, int sortThreshold = TargetQuery.SortThreshold)
    {
        var type = (tornado.CurrentAttack?.Attribute ?? 0) & 0xF;
        var found = TargetQuery.Find(entities, count, tornado, EntityFlags.ClassA, type, inclusiveBound, sortThreshold);
        foreach (var candidate in found)
        {
            var dx = unchecked(candidate.PosX - tornado.PosX);
            var dy = unchecked(candidate.PosY - tornado.PosY);

            // negu: the absolute value wraps (int.MinValue stays negative, so it passes the signed test below, as the binary's slt does).
            var absX = dx < 0 ? unchecked(-dx) : dx;
            var absY = dy < 0 ? unchecked(-dy) : dy;
            if (absX > WindowX || absY > WindowY)
            {
                continue;
            }

            var index = 8 * (((int)ScriptHelper.GetDirectionToTarget(dx, dy) + DirectionShift) & 31);
            candidate.PreviousAdjustedForceX = unchecked((SpellSineTable.Cos[index] * PushFactorX) << PushShiftX);
            candidate.PreviousAdjustedForceY = unchecked(SpellSineTable.Sin[index] << PushShiftY);
            return;
        }
    }

    /// <summary>The cancellation <c>0x80034EC4</c> of the item <c>0x32</c>, as the entry of the item runs it: the count is the one of the world, the effects are created at once on the effect stage (<see cref="EffectStage.CreateNow"/>, the tick of the source marked). See the class.</summary>
    internal static void Cancel(EntityScriptProxy hero)
    {
        if (hero.ScriptHost is not IEntityWorldContext world)
        {
            return;
        }

        var stage = hero.ScriptHost.EffectStage;
        Cancel(hero, world.SpawnedEntities, TargetQuery.StoredCount(world.SpawnedEntities), (mapTable, effect, animation, x, y, z) => stage?.CreateNow(mapTable, effect, animation, x, y, z));
    }

    /// <summary>
    /// The cancellation with the count (the word <c>[0x80134360]</c> of the vectors, -1 included: no slot) and the creation of the effects given. The slots 1 to <paramref name="count"/> INCLUDED are looked at, the entities by their <see cref="EntityScriptProxy.Slot"/>. The hero is not touched.
    /// </summary>
    internal static void Cancel(EntityScriptProxy hero, IReadOnlyList<EntityScriptProxy> entities, int count, Func<bool, int, int, int, int, int, EffectSlot?> create)
    {
        foreach (var entity in entities)
        {
            if (entity.Slot < 1 || entity.Slot > count || entity.SpriteType != TornadoType || entity.Status != EntityStatus.Normal)
            {
                continue;
            }

            entity.Status = EntityStatus.Deactivated;
            entity.BlockedByEntity = null;
            var z = unchecked(entity.PosZ + 1); // the binary's frame of Z (ADR-0026).
            for (var k = 0; k < NativeEffects.TornadoCancelEffectCount; k++)
            {
                NativeEffects.CreateTornadoCancelEffect(create, entity.PosX, entity.PosY, z);
            }
        }
    }

    /// <summary>Registers C65 for the type 24 alone; the disposable takes the key off (for the tests that register it themselves on a registry of their own).</summary>
    internal static IDisposable Register(NativeSpriteRegistry registry)
        => registry.Register(ScriptHelper.ProgramCTick, TornadoCode, SpriteTypes, (entity, context, state) => TornadoTick(entity, context));
}
