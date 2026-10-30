#nullable enable
using System.Collections.Generic;
using Alundra.Entities;
using Alundra.Hero;
using Alundra.Tests.Support;

namespace Alundra.Tests.Hero;

/// <summary>
/// E20.h2 T1: the montage of the direct tests of the sand cape (<see cref="SandCape"/>), the hero and the entities of the oracle's unit script (<c>docs/plan-e20-annexe/e20-h2-disc/oracle/cape_units.py</c>): the hero's modified position
/// (5898240, 6094848, 1) and box (1376255, 983039, 2097151) in 16.16, the cape in use, the state <c>0x22</c>, on the ground, slope 3, the forces nil; an entity of box 100 x 100 x 100 of status 2, collidable, in the slot 1.
/// The sounds go to a recorder, the host is the bare <see cref="ContactHost"/> (no world: the entities are handed to the overloads that take them).
/// </summary>
internal sealed class SandCapeRig
{
    internal const int HeroPosX = 5898240;
    internal const int HeroPosY = 6094848;
    internal const int HeroPosZ = 1;
    internal const int HeroBoxX = 1376255;
    internal const int HeroBoxY = 983039;
    internal const int HeroBoxZ = 2097151;
    internal const int EntityBox = 100;
    internal const int RefusalSound = 3;

    internal ContactHost Host { get; } = new();

    internal RecordingSoundPlayer Sounds { get; } = new();

    internal EntityScriptProxy Hero { get; }

    internal SandCapeRig(uint state = 0x22, uint itemInUse = 0x20, int slope = 3, int onGround = 1)
    {
        Host.SoundPlayer = Sounds;
        Hero = new EntityScriptProxy
        {
            Slot = 0,
            Status = EntityStatus.Normal,
            TargetAnimationId = state,
            ItemInUse = itemInUse,
            Slope_18c = slope,
            IsOnGround = onGround,
            PosX = HeroPosX,
            PosY = HeroPosY,
            PosZ = HeroPosZ,
            Width = HeroBoxX,
            Height = HeroBoxY,
            Depth = HeroBoxZ,
            ScriptHost = Host,
        };
    }

    /// <summary>An entity of the oracle's script: slot 1, status 2, the flag <c>0x80</c>, box 100, its modified position offset from the hero's by (<paramref name="dx"/>, <paramref name="dy"/>, <paramref name="dz"/>).</summary>
    internal EntityScriptProxy Entity(int slot = 1, int dx = 0, int dy = 0, int dz = 0)
        => new()
        {
            Slot = slot,
            Status = EntityStatus.Normal,
            Flags = EntityFlags.Collidable,
            HitAnimByte = 0,
            Width = EntityBox,
            Height = EntityBox,
            Depth = EntityBox,
            PosX = Hero.PosX + Hero.ModX + dx,
            PosY = Hero.PosY + Hero.ModY + dy,
            PosZ = Hero.PosZ + Hero.ModZ + dz,
        };

    /// <summary>The exit (the second branch of the start) over <paramref name="entities"/> (slots 0 to <paramref name="count"/>, the hero first as the world lists it).</summary>
    internal int Exit(IReadOnlyList<EntityScriptProxy> entities, int count) => SandCape.Start(Hero, entities, count);

    /// <summary>The exit with no other entity.</summary>
    internal int Exit() => SandCape.Start(Hero, new[] { Hero }, 0);
}
