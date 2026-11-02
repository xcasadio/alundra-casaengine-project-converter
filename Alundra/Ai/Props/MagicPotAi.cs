#nullable enable
using System.Collections.Generic;
using Alundra.Entities;
using Alundra.Events;
using Alundra.Maps;
using Alundra.Rng;

namespace Alundra.Ai.Props;

/// <summary>
/// E20.h3d phase A (docs/plan-e20-heros.md section 1.30.4b, D-H3D-1 to D-H3D-3 and D-H3D-5): the native handlers A20 (<c>0x800619DC</c>, slot A, 3 words) and C74 (<c>0x8007BB9C</c>, slot C) of the magic pot, the record 153 of the global page, the sprite type 0x199, the only type that holds them.
/// <list type="bullet">
/// <item><description>A20, at the load: the rest word <c>+0x274</c> (<c>Bytes[0..3]</c>) takes the Z of the pot (<c>+0x11C</c>). And, D-H3D-5, the pot is marked <see cref="EntityScriptProxy.HasLogicalZ"/>: a pot born by the load of a map is not marked, and the vertical step of the unmarked path lands a pot without gravity 4 px above the ground in one tick (T0, probe P2) while the binary lets it sink by half a pixel;
/// the marker is the one the interface raises for the pots it makes. It is raised here and nowhere else (the exception to D-E0K-1 is written in the ADR of the slice); it is not a creation by record.</description></item>
/// <item><description>C74, each tick, on the animation asked (<c>+0x88</c>), by the table <c>0x8002821C</c>: 1 (the awakening), on the ticks where the counter <c>+0x1C</c> is a multiple of 4, the effect 14 at the pot (its Z one raw unit above the pot's, ADR-0026) and, if it was obtained, two numbers of the generator that give its forces
/// (<c>hi(r1 * 0x30001) - 0x18000</c>, <c>hi(r2 * 0x20001) - 0x10000</c>, <c>0x20000</c>); 2 (at rest), <c>ForceZ = (rest - Z) &gt;&gt; 1</c>, and when the support of the hero (<c>H+0x12C</c>) is the pot, <c>ForceZ = -0x8000</c> and the animation 3; 3, the hero gone, the animation 2; 4 (the hold), the hero gone, <c>ForceZ</c> of the hero
/// <c>0x98000</c> and the animation 5 when his own is positive, the animation 2 otherwise; 5, <c>ForceZ = (rest - Z) &gt;&gt; 1</c>; any other animation asked, nothing. The hero is on the pot when his support is the LOGIC entity of the pot (<see cref="EntityScriptProxy.LogicContextEntity"/>), as the binary compares the pointers of the entities.</description></item>
/// </list>
/// The chains of the animations 1, 3 and 5 (22, 28 and 18 ticks) are the sheet's, not C74's. The enrolment in production is the phase B (<see cref="NativeSpriteRegistry.CreateForProduction"/>).
/// </summary>
internal static class MagicPotAi
{
    /// <summary>The sprite type of the magic pot: 0x199 (<c>0x100 + 153</c>), the type the beans test too (<see cref="Items.BeansAi.PotSpriteType"/>).</summary>
    internal const int SpriteType = 0x199;

    /// <summary>The program codes of A20 (slot A) and C74 (slot C).</summary>
    internal const int LoadCode = 20;

    internal const int TickCode = 74;

    /// <summary>The effect of the spark of the awakening (global table, animation 0).</summary>
    private const int SparkEffect = 14;

    /// <summary>The force of the pot that is pushed down by the hero standing on it (half a pixel per tick), and the force the great jump gives the hero (9.5 pixels per tick).</summary>
    private const int SinkForce = -0x8000;

    private const int GreatJumpForce = 0x98000;

    /// <summary>The animations asked: the awakening, the rest, the sinking, the hold and the return.</summary>
    private const uint Awakening = 1;

    private const uint Rest = 2;

    private const uint Sinking = 3;

    private const uint Hold = 4;

    private const uint Return = 5;

    /// <summary>The keys the class registers (the pins of the registry follow them).</summary>
    internal static readonly IReadOnlyList<(int Slot, int Code)> Keys = new[] { (ScriptHelper.ProgramALoad, LoadCode), (ScriptHelper.ProgramCTick, TickCode) };

    private static readonly int[] SpriteTypes = { SpriteType };

    /// <summary>Registers A20 and C74 for the type <see cref="SpriteType"/> only.</summary>
    internal static void Register(NativeSpriteRegistry registry)
    {
        registry.Register(ScriptHelper.ProgramALoad, LoadCode, SpriteTypes, (entity, context, state) => Load(entity));
        registry.Register(ScriptHelper.ProgramCTick, TickCode, SpriteTypes, (entity, context, state) => Tick(entity, context));
    }

    /// <summary>The rest word <c>+0x274</c>: the Z the pot comes back to.</summary>
    private static int RestZ(EntityScriptProxy pot) => pot.Bytes[0] | (pot.Bytes[1] << 8) | (pot.Bytes[2] << 16) | (pot.Bytes[3] << 24);

    /// <summary>A20 (<c>0x800619DC</c>): the rest word takes the Z of the pot, and the pot is marked (D-H3D-5) unless its C program is a map program (the pots of the map 60). Nothing else is written.</summary>
    internal static void Load(EntityScriptProxy pot)
    {
        var z = pot.PosZ;
        pot.Bytes[0] = (byte)z;
        pot.Bytes[1] = (byte)(z >> 8);
        pot.Bytes[2] = (byte)(z >> 16);
        pot.Bytes[3] = (byte)(z >> 24);
        // D-H3D-5: the marker serves the pot that C74 drives. A pot under a map program (the map 60, C index 1, 4, 10) is out of the slice and stays unmarked.
        if ((pot.ProgramIndexes[ScriptHelper.ProgramCTick] & 0x7f) == 0)
        {
            pot.HasLogicalZ = true;
        }
    }

    /// <summary>One tick of C74 (<c>0x8007BB9C</c>) for <paramref name="pot"/>: see the class. The hero's <c>ForceZ</c> is written in the pass of the programs, before the physics of the tick (D-H3D-3).</summary>
    internal static void Tick(EntityScriptProxy pot, IEntityWorldContext context)
    {
        var hero = context.PlayerEntity;
        var heroOnPot = hero != null && ReferenceEquals(hero.RidingEntity, pot.LogicContextEntity);
        switch (pot.TargetAnimationId)
        {
            case Awakening:
                if ((pot.FrameCounter & 3) == 0)
                {
                    MakeSpark(pot, context);
                }

                break;
            case Rest:
                pot.ForceZ = unchecked(RestZ(pot) - pot.PosZ) >> 1;
                if (heroOnPot)
                {
                    pot.ForceZ = SinkForce;
                    pot.TargetAnimationId = Sinking;
                }

                break;
            case Sinking:
                if (!heroOnPot)
                {
                    pot.TargetAnimationId = Rest;
                }

                break;
            case Hold:
                if (!heroOnPot)
                {
                    if (hero != null && hero.ForceZ > 0)
                    {
                        hero.ForceZ = GreatJumpForce;
                        pot.TargetAnimationId = Return;
                    }
                    else
                    {
                        pot.TargetAnimationId = Rest;
                    }
                }

                break;
            case Return:
                pot.ForceZ = unchecked(RestZ(pot) - pot.PosZ) >> 1;
                break;
        }
    }

    /// <summary>
    /// The spark of the awakening (<c>CreateEffectEntity(0, 14, 0, x, y, z)</c>), made at once by the stage (D-H3D-2, as the spark of the bomb). With an effect obtained, two draws give its forces; a full reservoir or a world without a stage draws nothing.
    /// </summary>
    private static void MakeSpark(EntityScriptProxy pot, IEntityWorldContext context)
    {
        var spark = context.EffectStage?.CreateNow(false, SparkEffect, 0, pot.PosX, pot.PosY, unchecked(pot.PosZ + 1));
        if (spark == null)
        {
            return;
        }

        var r1 = (uint)GameRandom.Next();
        var r2 = (uint)GameRandom.Next();
        spark.ForceX = unchecked((int)(((ulong)r1 * 0x30001) >> 32) - 0x18000);
        spark.ForceY = unchecked((int)(((ulong)r2 * 0x20001) >> 32) - 0x10000);
        spark.ForceZ = 0x20000;
    }
}
