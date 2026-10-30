#nullable enable
using System.Collections.Generic;
using Alundra.Entities;
using Alundra.Maps;
using Alundra.Physics;

namespace Alundra.Hero;

/// <summary>
/// E20.h2 (docs/plan-e20-heros.md section 1.30.6): the sand cape, item <c>0x20</c> of ALUN_CD.EXE (France). The start <c>0x80034320</c> has two branches, chosen by the item in use. (1) Nothing in use: the slope of the ground
/// (<see cref="EntityScriptProxy.Slope_18c"/>) must be 3 and the state under 2 (Idle or Moving); success puts the hero in the state <c>0x20</c> (the plunge) and answers 0. (2) The cape in use (the exit, <c>0x8003436C</c>-<c>0x80034520</c>): the state must be
/// <c>0x22</c>, both final forces nil, the hero on the ground (the slope is NOT tested) and no entity on its box (<see cref="IsBlockedByEntity"/>); success puts the state <c>0x21</c> and answers 0. Every failure is the sound 3 and the answer 1, the state unchanged.
/// The driver <c>0x80035260</c> answers 1 outside the states <c>0x20</c> to <c>0x24</c> (the wrapper frees the item), cancels the item and answers 1 in the air and in deep water, and answers 0 otherwise. Phase B wires them to <see cref="PlayerManager"/>: the three
/// entries of the item <c>0x20</c> (start, driver, cancellation: the default, the item freed and nothing else), the five states in <c>MovePlayer</c>, and the confinement to the sand, the walkability bit <see cref="CellsCollisionField.SandCapeWallMaskBit"/> of the hero while the cape is in use.
/// </summary>
internal static class SandCape
{
    /// <summary>The slope of the ground the plunge wants (<c>+0x18C == 3</c>: the sand).</summary>
    private const int SandSlope = 3;

    private const int DeepWaterSlope = 4;
    private const int RefusalSoundId = 3;

    /// <summary>PlayerAnimation <c>0x20</c>: the plunge under the sand (72 ticks, then <see cref="RestAnimationId"/>).</summary>
    internal const uint EnterAnimationId = 0x20;

    /// <summary>PlayerAnimation <c>0x21</c>: the rise out of the sand (72 ticks, then the Idle).</summary>
    internal const uint ExitAnimationId = 0x21;

    /// <summary>PlayerAnimation <c>0x22</c>: at rest under the sand (a loop); the only state the exit accepts.</summary>
    internal const uint RestAnimationId = 0x22;

    /// <summary>PlayerAnimation <c>0x23</c>: the walk under the sand (32 ticks a cycle, chained to itself, the sound 11).</summary>
    internal const uint WalkAnimationId = 0x23;

    /// <summary>PlayerAnimation <c>0x24</c>: the dash under the sand (16 ticks, then <see cref="RestAnimationId"/>, the sound 17).</summary>
    internal const uint DashAnimationId = 0x24;

    /// <summary>The number of states from <see cref="EnterAnimationId"/> (<c>0x20</c> to <c>0x24</c>) the driver answers 0 for.</summary>
    private const uint StateCount = 5;

    /// <summary>The flag <c>0x80</c> of an entity (collidable) the loop of the exit needs, and the bit <c>0x80</c> of its hit-pass animation byte that exempts it.</summary>
    private const int NoEntityCollisionBit = 0x80;

    /// <summary>The start over the world of the hero (the entities the host lists); a host with no world has no entity to cover the box.</summary>
    internal static int Start(EntityScriptProxy player)
    {
        var entities = (player.ScriptHost as IEntityWorldContext)?.SpawnedEntities ?? System.Array.Empty<EntityScriptProxy>();
        return Start(player, entities, Combat.TargetQuery.StoredCount(entities));
    }

    /// <summary>The start with the entities and the stored count (<c>[0x80134360]</c>, the highest occupied slot) given.</summary>
    internal static int Start(EntityScriptProxy player, IReadOnlyList<EntityScriptProxy> entities, int count)
    {
        if (player.ItemInUse == 0)
        {
            if (player.Slope_18c == SandSlope && player.TargetAnimationId < 2)
            {
                player.TargetAnimationId = EnterAnimationId;
                return 0;
            }
        }
        else if (player.TargetAnimationId == RestAnimationId
                 && player.FinalForceX == 0
                 && player.FinalForceY == 0
                 && player.IsOnGround != 0
                 && !IsBlockedByEntity(player, entities, count))
        {
            player.TargetAnimationId = ExitAnimationId;
            return 0;
        }

        player.ScriptHost?.SoundPlayer?.PlaySfx(RefusalSoundId);
        return 1;
    }

    /// <summary>
    /// The loop of the exit, <c>0x800343B0</c>-<c>0x80034504</c>: the slots 1 to <paramref name="count"/> included (the hero's slot 0 never), those whose status is 2 or 3, which nothing blocks (<c>+0x20</c>), which nothing carries (<c>+0x28</c>), which hold the
    /// flag <c>0x80</c> and whose animation byte of the hit pass has no <c>0x80</c> (D-H2-7: the byte of the tick, <see cref="EntityScriptProxy.HitAnimByte"/>, never <see cref="EntityScriptProxy.AnimFlags"/>, which is a frame late); an entity counts when its box overlaps the
    /// hero's on the three axes. The overlap is on the modified position of both sides and asymmetric by axis, as <c>FindEntityCollisionCandidate</c> but without the gate of the subject (a hero under the sand has the bit <c>0x80</c> itself): the entity on the
    /// negative side is judged by its own box plus one, the other by the hero's.
    /// </summary>
    internal static bool IsBlockedByEntity(EntityScriptProxy hero, IReadOnlyList<EntityScriptProxy> entities, int count)
    {
        var heroX = hero.PosX + hero.ModX;
        var heroY = hero.PosY + hero.ModY;
        var heroZ = hero.PosZ + hero.ModZ;
        foreach (var entity in entities)
        {
            if (entity.Slot < 1 || entity.Slot > count || ReferenceEquals(entity, hero))
            {
                continue;
            }

            if (!entity.Status.IsActive()
                || entity.BlockedByEntity != null
                || entity.PlatformEntity != null
                || (entity.Flags & EntityFlags.Collidable) == 0
                || (entity.HitAnimByte & NoEntityCollisionBit) != 0)
            {
                continue;
            }

            if (Overlaps(heroX, entity.PosX + entity.ModX, hero.Width, entity.Width)
                && Overlaps(heroY, entity.PosY + entity.ModY, hero.Height, entity.Height)
                && Overlaps(heroZ, entity.PosZ + entity.ModZ, hero.Depth, entity.Depth))
            {
                return true;
            }
        }

        return false;
    }

    /// <summary>One axis: with <c>d</c> the hero's position minus the entity's, a non-negative <c>d</c> overlaps when it is under the entity's width plus one, a negative one when its opposite is under the hero's width plus one.</summary>
    private static bool Overlaps(int heroPos, int entityPos, int heroWidth, int entityWidth)
    {
        var d = heroPos - entityPos;
        return d >= 0 ? d < entityWidth + 1 : -d < heroWidth + 1;
    }

    /// <summary>
    /// The driver, <c>0x80035260</c>: outside the states <c>0x20</c> to <c>0x24</c> (unsigned) the answer is 1 and the item is left to the wrapper; in the air or on the slope 4 (deep water) the item is cancelled and the answer is 1; otherwise 0. The slope 3 is not tested.
    /// </summary>
    internal static int Drive(EntityScriptProxy player)
    {
        if (unchecked(player.TargetAnimationId - EnterAnimationId) >= StateCount)
        {
            return 1;
        }

        if (player.IsOnGround == 0 || player.Slope_18c == DeepWaterSlope)
        {
            PlayerManager.CancelItemMode(player);
            return 1;
        }

        return 0;
    }
}
