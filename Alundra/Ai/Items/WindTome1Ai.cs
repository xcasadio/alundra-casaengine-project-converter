#nullable enable
using Alundra.Combat;
using Alundra.Entities;
using Alundra.Hero;
using Alundra.Maps;

namespace Alundra.Ai.Items;

/// <summary>
/// E20.h4e1 (docs/plan-e20-heros.md section 1.31.7, D-H4E1-1 to D-H4E1-7): the wind tome 1, the item <c>0x31</c>: the pilot <c>0x80035EB0</c> (the table of the pilots <c>0x800235F4</c>, entry <c>0x8003644C</c> of the wrapper) and the cancellation <c>0x800351A0</c>. The strike of the sprite 22 has no handler of its own (E1 in line, A0, C0, D0: the sprite lives its 37 ticks
/// and dies by its programs), so this class registers NO key of the registry (D-H4E1-1). In the phase A the class is inert in production: the entries <c>0x31</c> of the three seams of the item in use stay the stubs of h0a (the tests install the pilot and the cancellation themselves); the phase B wires them.
/// <list type="bullet">
/// <item><description>The pilot (0: still in use; 1: finished or cancelled by the guard), called every tick of the item, the counter being 0 at its first call, the tick after the start (the wrapper <c>0x8003634C</c> increments it after the pilot and frees the item on a non-zero answer). Phase 0, with no test of the animation: the last target is cleared, the phase is 1 and the phase 1 runs in the same call.
/// Phase 1: the guard of the slope (<see cref="PlayerManager.TomeSlopeGuard"/>, non-zero: the answer, the guard has cancelled the item); then the GATE (the animation must be <c>0x33</c>; the setting <c>strikeDuringPose</c>, Q-H4E1-1 B, lets the pose <c>0x32</c> strike too, which makes the strike of the counter 30, the tick 32, no longer lost); then the counter (below the first entry of
/// <see cref="Table"/>: nothing); the table is walked up to the entry whose tick EXCEEDS the counter and a strike is made when the entry before it is EQUAL to the counter (every ten ticks from 30 to 100); at the sentinel (the counter is 100 or more) the hero goes to <see cref="PlayerManager.TomeEndAnimationId"/> and the phase 2, in the same call as the strike of the counter 100. The answer is 0. Phase 2, with no guard: 0 while the animation is
/// <c>0x34</c>, 1 otherwise. Any other phase, negative included, answers 0 and writes nothing. The hero is not moved and no sound is played.</description></item>
/// <item><description>The strike (D-H4E1-5, D-H4E1-6): the query of the spells (<see cref="TargetQuery.Find"/>, the hero, the mask <see cref="EntityFlags.ClassA"/>, the attack type 11) lists the enemies, nearest first. For each result in order: higher than the hero by more than <c>0x500000</c> (80 px, signed, strict): the next; the last target (the NUMBER of the case,
/// <see cref="EntityScriptProxy.ItemLastTargetSlot"/>: an entity born in the same case is skipped as the old one is): the next; the first result left decides, and only it: its key under <c>0x6401</c> (<see cref="TargetQuery.DistanceKey"/>, SIGNED: at the corner dx = dy = -32 768 px the key is 2^31 and the target is kept) makes it the target, otherwise the search stops (D8). With a target the strike is
/// born by the interface (the sprite 22 of the global page) at the target's X and Y and 128 px above its Z, the last target is the target's case (even if the birth fails), and a newborn receives the Z force <c>0xFFF80000</c>. Without a target: two draws BEFORE the birth, X below <c>0xC00001</c> then Y below <c>0x800001</c>, the strike is born at the hero's place plus the draws minus (<c>0x600000</c>, <c>0x400000</c>), 128 px above the
/// hero's Z; the last target is cleared; a newborn whose floor is not below it (<c>PosZ &lt;= FloorHeight</c>, which the original reads in the word <c>+0x144</c> its creation wrote: the point is inside the ground) is destroyed at once (no effect, no sound), otherwise it receives the force. <c>IsOnGround</c> is never read for that decision (the DLL writes it at no birth).</description></item>
/// <item><description>The cancellation <c>0x800351A0</c> of the item <c>0x31</c> does nothing: the strikes already born go on, the item is freed by the general cancellation (<see cref="PlayerManager.CancelItemMode"/>); the body is named and empty.</description></item>
/// </list>
/// The settings of the keys of the plan's table (D-H4E1-7) are parameters of the overload <see cref="Drive(EntityScriptProxy, int, bool, bool, int)"/>: the production calls <see cref="Drive(EntityScriptProxy)"/>, which gives the values of production; nothing is made mutable.
/// </summary>
internal static class WindTome1Ai
{
    /// <summary>The sprite type of the strikes: 22 (<c>0x16</c>, of the global page).</summary>
    internal const int StrikeSprite = 22;

    /// <summary>The setting of Q-H4E1-1 (the answer of the author: B, the defect corrected): the production lets the strike of the counter 30 fall in the pose <c>0x32</c> (eight strikes, the first at the tick 32); false is the original's gate (seven strikes from the tick 42).</summary>
    internal const bool ProductionStrikeDuringPose = true;

    /// <summary>The table <c>0x800235E0</c> of <c>ALUN_CD.EXE</c> (France): nine <c>u16</c>, the ticks of the strikes (30 to 100 by ten) and the sentinel <c>0xFFFF</c>.</summary>
    internal static readonly ushort[] Table = { 30, 40, 50, 60, 70, 80, 90, 100, 0xFFFF };

    /// <summary>The query of the strike asks for the attack type 11 (wind).</summary>
    private const int AttackType = 11;

    /// <summary>The key under which a candidate is kept (<c>(int) key &lt; 0x6401</c>): 160 px, squared, plus one.</summary>
    private const int KeyBound = 0x6401;

    /// <summary>A candidate higher than the hero by more than 80 px (<c>0x500000</c>) is skipped.</summary>
    private const int MaxHeightAbove = 0x500000;

    /// <summary>A strike is born 128 px above the target's or the hero's Z.</summary>
    private const int BirthLift = 0x800000;

    /// <summary>The Z force of a newborn strike: -8 px per tick (<c>0xFFF80000</c>).</summary>
    private const int BirthForceZ = unchecked((int)0xFFF80000);

    /// <summary>The draws of a strike at random: X below <c>0xC00001</c> (192 px), Y below <c>0x800001</c> (128 px); the centre of the rectangle is the hero's (<c>0x600000</c>, <c>0x400000</c>).</summary>
    private const int RandomXBound = 0xC00001;

    private const int RandomYBound = 0x800001;
    private const int RandomXOrigin = 0x600000;
    private const int RandomYOrigin = 0x400000;

    private const int StillInUse = 0;
    private const int Finished = 1;

    /// <summary>
    /// The pilot <c>0x80035EB0</c> as the entry of the item runs it: the count of the query is the highest slot of the entities born (<see cref="TargetQuery.StoredCount"/>), the settings those of production. See the class.
    /// </summary>
    internal static int Drive(EntityScriptProxy hero) => Run(hero, null, ProductionStrikeDuringPose, TargetQuery.InclusiveBound, TargetQuery.SortThreshold);

    /// <summary>The pilot with the count of the query (the word <c>[0x80134360]</c> of the vectors) and the settings of the plan's table given: see the class.</summary>
    internal static int Drive(EntityScriptProxy hero, int count, bool strikeDuringPose = ProductionStrikeDuringPose, bool inclusiveBound = TargetQuery.InclusiveBound, int sortThreshold = TargetQuery.SortThreshold)
        => Run(hero, count, strikeDuringPose, inclusiveBound, sortThreshold);

    private static int Run(EntityScriptProxy hero, int? count, bool strikeDuringPose, bool inclusiveBound, int sortThreshold)
    {
        var phase = hero.ItemUsePhase;
        if (phase == 0)
        {
            hero.ItemLastTargetSlot = 0;
            hero.ItemUsePhase = 1;
            phase = 1;
        }

        if (phase == 1)
        {
            var guard = PlayerManager.TomeSlopeGuard(hero);
            if (guard != 0)
            {
                return guard;
            }

            if (!strikeDuringPose && hero.TargetAnimationId != PlayerManager.TomeHoldAnimationId)
            {
                return StillInUse;
            }

            var counter = hero.ItemUseCounter;
            if (counter < Table[0])
            {
                return StillInUse;
            }

            // The entry whose tick exceeds the counter (the sentinel exceeds every counter a tome can reach; the loop stops there all the same).
            var next = 1;
            while (next < Table.Length - 1 && Table[next] <= counter)
            {
                next++;
            }

            if (Table[next] == Table[^1])
            {
                hero.TargetAnimationId = PlayerManager.TomeEndAnimationId;
                hero.ItemUsePhase = 2;
            }

            if (Table[next - 1] == counter)
            {
                Strike(hero, count, inclusiveBound, sortThreshold);
            }

            return StillInUse;
        }

        if (phase == 2)
        {
            return hero.TargetAnimationId == PlayerManager.TomeEndAnimationId ? StillInUse : Finished;
        }

        return StillInUse;
    }

    private static void Strike(EntityScriptProxy hero, int? count, bool inclusiveBound, int sortThreshold)
    {
        var world = hero.ScriptHost as IEntityWorldContext;
        var target = FindTarget(hero, world, count, inclusiveBound, sortThreshold);
        if (target is not null)
        {
            var onTarget = world?.SpawnEntityBySpriteIndex(hero, false, StrikeSprite, target.PosX, target.PosY, unchecked(target.PosZ + BirthLift), 0);

            // The last target is stored whether or not the birth succeeded.
            hero.ItemLastTargetSlot = target.Slot;
            if (onTarget is not null)
            {
                onTarget.ForceZ = BirthForceZ;
            }

            return;
        }

        // The two draws are made before the birth, X first.
        var x = EnemyHelpers.Below(RandomXBound);
        var y = EnemyHelpers.Below(RandomYBound);
        var born = world?.SpawnEntityBySpriteIndex(hero, false, StrikeSprite, unchecked(hero.PosX + x - RandomXOrigin), unchecked(hero.PosY + y - RandomYOrigin), unchecked(hero.PosZ + BirthLift), 0);
        if (born is not null)
        {
            if (born.PosZ <= born.FloorHeight)
            {
                world!.DestroyEntity(born);
            }
            else
            {
                born.ForceZ = BirthForceZ;
            }
        }

        hero.ItemLastTargetSlot = 0;
    }

    /// <summary>The target of a strike: the first result of the query not skipped, when its key is under the bound; null otherwise (nothing found, or the first one not skipped is too far: D8).</summary>
    private static EntityScriptProxy? FindTarget(EntityScriptProxy hero, IEntityWorldContext? world, int? count, bool inclusiveBound, int sortThreshold)
    {
        if (world is null)
        {
            return null;
        }

        var entities = world.SpawnedEntities;
        var found = TargetQuery.Find(entities, count ?? TargetQuery.StoredCount(entities), hero, EntityFlags.ClassA, AttackType, inclusiveBound, sortThreshold);
        foreach (var candidate in found)
        {
            if (candidate.PosZ > unchecked(hero.PosZ + MaxHeightAbove))
            {
                continue;
            }

            if (candidate.Slot == hero.ItemLastTargetSlot)
            {
                continue;
            }

            return TargetQuery.DistanceKey(hero, candidate) < KeyBound ? candidate : null;
        }

        return null;
    }

    /// <summary>The cancellation <c>0x800351A0</c> of the item <c>0x31</c>: it does nothing (the strikes already born go on); the item is freed by <see cref="PlayerManager.CancelItemMode"/>.</summary>
    internal static void Cancel(EntityScriptProxy hero)
    {
    }
}
