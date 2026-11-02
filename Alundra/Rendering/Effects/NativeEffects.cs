#nullable enable

using System;
using Alundra.Rng;
using Alundra.Audio;
using Alundra.Entities;

namespace Alundra.Rendering.Effects;

/// <summary>
/// The effects the binary's native code creates on the effect reservoir (E19.g G3d, docs/plan-e19-opcodes.md section 1.2o.6, parent ADR-0048). Pure functions of the reservoir and of a
/// position, so that the other native callers (the chests and the pickups, E14) reuse them: nothing here reads the world.
/// </summary>
public static class NativeEffects
{
    /// <summary>The sound effect of the life vessel (<c>PlaySoundEffect(0x31)</c>, <c>0x800333AC</c>).</summary>
    public const int LifeVesselSfx = 0x31;

    /// <summary>The sound effect of the magic seed (<c>PlaySoundEffect(0x36)</c>, <c>0x8003382C</c>).</summary>
    public const int MagicSeedSfx = 0x36;

    /// <summary>The sound effect of the full heal of the water tome 2 (<c>PlaySoundEffect(0x30)</c>, <c>0x800359B4</c>, E20.h4f2); <c>InstantItems</c> holds a private duplicate of the same value (the extract and the brew), accepted (D-H4F2-3).</summary>
    public const int FullHealSfx = 0x30;

    /// <summary>The global effect of the vessel (bank 0, sprite 14, animation 0): 18 frames, 27 ticks, ends with <c>Destroy</c>.</summary>
    private const int LifeVesselEffect = 14;

    /// <summary>The ring: entries 0, 4, 8, ... of the 32-direction tables of the binary (<c>0x80023654 + 8j</c> and <c>0x80023694 + 8j</c>), a 96 x 64 pixel ellipse.</summary>
    private static readonly int[] RingOffsetX = { 0, -543, -768, -543, 0, 543, 768, 543 };

    private static readonly int[] RingOffsetY = { 512, 362, 0, -362, -512, -362, 0, 362 };

    /// <summary>
    /// The effects of <c>IncreaseHpMaxAndCreateEffect</c> (<c>0x800333AC</c>) after its life and its sound: eight ring effects, then four sparks, all of the global effect 14 at the hero
    /// (<paramref name="heroX"/>, <paramref name="heroY"/>, <paramref name="heroZ"/>, 16.16) with z + 0x100000. A created ring slot is moved 16 pixels out on the ellipse and pulled back by its forces
    /// (it converges to the hero on the 16th update); a created spark draws two numbers from <see cref="GameRandom"/> for its horizontal forces and rises with a z force of 0x40000. A full reservoir
    /// creates fewer slots and draws fewer numbers (no number for a slot that was not created). Everything wraps in 32 bits. E20.e0d (D-E0D-10): the body is shared with the magic seed (<c>0x8003382C</c>, the twin of the vessel but for 13 instructions),
    /// which differs here by the animation only: <paramref name="animation"/> is 0 for the vessel, 2 for the seed.
    /// </summary>
    public static void CreateLifeVesselEffects(EffectReservoir reservoir, int heroX, int heroY, int heroZ, int animation = 0)
    {
        unchecked
        {
            var z = heroZ + 0x100000;

            for (var j = 0; j < RingOffsetX.Length; j++)
            {
                var ring = reservoir.Create(false, LifeVesselEffect, animation, heroX, heroY, z);
                if (ring != null)
                {
                    ring.X += RingOffsetX[j] << 13;
                    ring.Y += RingOffsetY[j] << 13;
                    ring.ForceX = -(RingOffsetX[j] << 9);
                    ring.ForceY = -(RingOffsetY[j] << 9);
                    ring.ForceZ = 0;
                }
            }

            for (var k = 0; k < 4; k++)
            {
                var spark = reservoir.Create(false, LifeVesselEffect, animation, heroX, heroY, z);
                if (spark != null)
                {
                    var r1 = (uint)GameRandom.Next();
                    var r2 = (uint)GameRandom.Next();
                    spark.ForceX = (int)(((ulong)r1 * 0x20001) >> 32) - 0x10000;
                    spark.ForceY = (int)(((ulong)r2 * 0x30001) >> 32) - 0x18000;
                    spark.ForceZ = 0x40000;
                }
            }
        }
    }

    /// <summary>
    /// E20.e0c T1 (D-E0C-8, D-E0C-10): the glow of the herb and of the medium heart (<c>0x80032E50</c>, <c>0x80032EEC</c>): one global effect 14 of animation 0 at the hero (<paramref name="x"/>, <paramref name="y"/>, <paramref name="z"/>
    /// in the binary's frame of Z, so the DLL's <c>PosZ + 1</c>, ADR-0026) with z + 0x100000, its z force 0x20000. No number is drawn. A full reservoir creates nothing.
    /// </summary>
    public static void CreateHealGlow(EffectReservoir reservoir, int x, int y, int z)
    {
        var glow = reservoir.Create(false, LifeVesselEffect, 0, x, y, unchecked(z + 0x100000));
        if (glow != null)
        {
            glow.ForceZ = 0x20000;
        }
    }

    /// <summary>
    /// E20.e0c T1: one spark of the hearts and the potions (<c>0x80033000-0x800330C8</c> and its copies): a global effect 14 of the animation <paramref name="animation"/> at the hero with z + 0x100000. ONLY IF it was created, two
    /// numbers <c>r1</c>, <c>r2</c> are drawn from <see cref="GameRandom"/> and give its forces: <c>hi(r1 * 0x20001) - 0x10000</c> and <c>hi(r2 * 0x30001) - 0x18000</c> (unsigned products), the z force being
    /// <paramref name="forceZ"/>. A full reservoir creates nothing and draws nothing.
    /// </summary>
    public static void CreateHealSpark(EffectReservoir reservoir, int x, int y, int z, int animation, int forceZ)
    {
        unchecked
        {
            var spark = reservoir.Create(false, LifeVesselEffect, animation, x, y, z + 0x100000);
            if (spark == null)
            {
                return;
            }

            var r1 = (uint)GameRandom.Next();
            var r2 = (uint)GameRandom.Next();
            spark.ForceZ = forceZ;
            spark.ForceX = (int)(((ulong)r1 * 0x20001) >> 32) - 0x10000;
            spark.ForceY = (int)(((ulong)r2 * 0x30001) >> 32) - 0x18000;
        }
    }

    /// <summary>
    /// E20.e0c T1: ring number <paramref name="index"/> (0 to 7) of the big potion, the crystal and the brew (<c>0x800332C8-0x80033378</c> and its copies): a global effect 14 of the animation <paramref name="animation"/> at the hero
    /// with z + 0x80000, moved by the entry <c>4 index</c> of the two 32-direction tables times 2048 (a 24 x 16 pixel ellipse) and flying, with a z force of 0x30000, along the entry <c>(8 + 4 index) mod 32</c> times 448. A ring that was
    /// not created (a full reservoir) skips its own writes only. No number is drawn.
    /// </summary>
    public static void CreateHealRing(EffectReservoir reservoir, int x, int y, int z, int index, int animation)
    {
        unchecked
        {
            var ring = reservoir.Create(false, LifeVesselEffect, animation, x, y, z + 0x80000);
            if (ring == null)
            {
                return;
            }

            ring.X += BurstTableX[4 * index] << 11;
            ring.Y += BurstTableY[4 * index] << 11;
            var fly = (8 + 4 * index) & 31;
            ring.ForceZ = 0x30000;
            ring.ForceX = BurstTableX[fly] * 448;
            ring.ForceY = BurstTableY[fly] * 448;
        }
    }

    /// <summary>
    /// E20.e (docs/plan-e20-heros.md section 1.27, S-E1; <c>0x8003A974</c>): the effect of a cut cell, <c>CreateEffectEntity(0, effect, 0, x, y, z)</c>: the global table (never the map's), animation 0, at the centre of the cell
    /// (<paramref name="x"/>, <paramref name="y"/>) and at <paramref name="z"/> = the cell's height byte shifted by 20, WITHOUT the +0x80000 of the band test (the decompilation adds it, the binary does not). No number is drawn and no
    /// sound is played; a full reservoir creates nothing. The slot is handed to <see cref="CreatedForTests"/>.
    /// </summary>
    public static void CreateTileCutEffect(EffectReservoir reservoir, int effect, int x, int y, int z)
    {
        var slot = reservoir.Create(false, effect, 0, x, y, z);
        if (slot != null)
        {
            CreatedForTests?.Invoke(slot);
        }
    }

    /// <summary>The global effect of the cancellation of the wind tome 2 (<c>0x80034EC4</c>: <c>CreateEffectEntity(0, 0x12, 0, X, Y, Z + r2)</c>), bank 0, effect 18.</summary>
    public const int TornadoCancelEffect = 0x12;

    /// <summary>The number of effects a tornado gives when it is cancelled (<c>0x80034EC4</c>: the loop counts to 16).</summary>
    public const int TornadoCancelEffectCount = 16;

    /// <summary>
    /// E20.h4e2 (docs/plan-e20-heros.md section 1.31.8, D-H4E2-6): one of the 16 effects of the cancellation of a tornado of the wind tome 2 (<c>0x80034EC4</c>). Two numbers are drawn FIRST, in this order, whether the effect can be created or not: <c>r1</c> below 32 and <c>r2</c> below
    /// <c>0x600001</c> (0 to 96 pixels); the effect 18 of the animation 0 is created by <paramref name="create"/> (the creation of the caller: <c>EffectStage.CreateNow</c> in production, an immediate creation, never a queued one: the draws and the effects must be read at the return of the cancellation)
    /// at the raw position (<paramref name="x"/>, <paramref name="y"/>) of the tornado and at <paramref name="z"/> + <c>r2</c>, <paramref name="z"/> being the tornado's Z in the binary's frame (<c>PosZ + 1</c>, ADR-0026). ONLY IF it was created, a third number <c>r3</c> below <c>0x10001</c> is drawn and gives its forces:
    /// <c>OffsetXList[r1] &lt;&lt; 9</c>, <c>OffsetYList[r1] &lt;&lt; 9</c> and <c>r3 - 0x8000</c>. A refused creation (a full reservoir) draws two numbers and writes nothing. No sound is played. The slot is handed to <see cref="CreatedForTests"/> once its forces are written.
    /// </summary>
    public static EffectSlot? CreateTornadoCancelEffect(Func<bool, int, int, int, int, int, EffectSlot?> create, int x, int y, int z)
    {
        unchecked
        {
            var r1 = (int)(((ulong)(uint)GameRandom.Next() * 0x20) >> 32);
            var r2 = (int)(((ulong)(uint)GameRandom.Next() * 0x600001) >> 32);
            var slot = create(false, TornadoCancelEffect, 0, x, y, z + r2);
            if (slot == null)
            {
                return null;
            }

            var r3 = (int)(((ulong)(uint)GameRandom.Next() * 0x10001) >> 32);
            slot.ForceX = AnimationTables.OffsetXList[r1] << 9;
            slot.ForceY = AnimationTables.OffsetYList[r1] << 9;
            slot.ForceZ = r3 - 0x8000;
            CreatedForTests?.Invoke(slot);
            return slot;
        }
    }

    /// <summary>The global effect of the charge: the hold spark and the 16 effects of the burst (<c>0x8003BDD8(0, 0x10, 0, x, y, z + 0x100000)</c>, bank 0, effect 16: 7 frames, 14 ticks, ends with <c>Destroy</c>).</summary>
    public const int ChargeEffect = 0x10;

    /// <summary>The sound of the hold spark when <c>+0x1C &amp; 7</c> is 0 (<c>0x8002F634</c>); the other ticks of the cadence play <see cref="ChargeSparkOddSfx"/>.</summary>
    public const int ChargeSparkEvenSfx = 0x1AD;

    /// <summary>The sound of the hold spark when <c>+0x1C &amp; 7</c> is not 0 (<c>0x8002F638</c>).</summary>
    public const int ChargeSparkOddSfx = 0x1AC;

    /// <summary>The number of effects of the burst of a released charge (<c>0x8002EC48</c>: the loop counts to 16).</summary>
    public const int ChargeBurstCount = 16;

    /// <summary>The 32-direction table <c>0x80023654</c> (halfwords): the x of the burst ring and, read 24 entries on, the x of the force; 768 times the cosine.</summary>
    private static readonly short[] BurstTableX =
    {
        0, -150, -294, -422, -543, -639, -710, -753, -768, -753, -710, -639, -543, -422, -294, -150,
        0, 150, 294, 422, 543, 639, 710, 753, 768, 753, 710, 639, 543, 422, 294, 150,
    };

    /// <summary>The 32-direction table <c>0x80023694</c> (halfwords): the y of the burst ring and, read 24 entries on, the y of the force; 512 times the sine.</summary>
    private static readonly short[] BurstTableY =
    {
        512, 502, 473, 426, 362, 284, 196, 100, 0, -100, -196, -284, -362, -426, -473, -502,
        -512, -502, -473, -426, -362, -284, -196, -100, 0, 100, 196, 284, 362, 426, 473, 502,
    };

    /// <summary>
    /// E20.f1a test seam, per thread: told each effect of the charge (the hold spark, the effects of the burst) once it is created and its fields are written, before the update of its tick (the stage applies the queued
    /// operation, then updates the reservoir): the place to read the identifier, the position and the forces the binary's <c>0x8003BDD8</c> and the code after it leave, the oracle's "fields at the end of the logic".
    /// </summary>
    [System.ThreadStatic]
    internal static System.Action<EffectSlot>? CreatedForTests;

    /// <summary>
    /// The hold spark of a full charge (<c>UpdatePlayerWeaponEffect</c>, <c>0x8002F5EC-0x8002F71C</c>), at the tick where the charge counter is 60 and <c>+0x1C &amp; 3</c> is 0: a global effect 16 at the hero
    /// (<paramref name="heroX"/>, <paramref name="heroY"/>, <paramref name="heroZ"/> in the binary's frame of Z, so the DLL's <c>PosZ + 1</c>, ADR-0026) with z + 0x100000. ONLY IF it was created: the sound
    /// (<see cref="ChargeSparkEvenSfx"/> when <paramref name="frameCounter"/> &amp; 7 is 0, else <see cref="ChargeSparkOddSfx"/>), then two numbers <c>r1</c>, <c>r2</c> from <see cref="GameRandom"/> (the state is left on
    /// <c>r2</c>), <c>jx = hi(r1 * 0x60001) - 0x30000</c>, <c>jy = hi(r2 * 0x40001) - 0x20000</c> (unsigned products), x += 20 jx, y += 20 jy, forces = the hero's forces minus (jx, jy). A full reservoir creates
    /// nothing: no sound, no number drawn. Queued by the hero on the stage, so the sound and the draws happen when the stage applies the operation, after the sounds of the tick (ADR-0048 deviation 2, plan section 1.9).
    /// </summary>
    public static void CreateChargeSpark(EffectReservoir reservoir, int heroX, int heroY, int heroZ, int heroForceX, int heroForceY, int frameCounter, ISoundPlayer? soundPlayer)
    {
        unchecked
        {
            var spark = reservoir.Create(false, ChargeEffect, 0, heroX, heroY, heroZ + 0x100000);
            if (spark == null)
            {
                return;
            }

            soundPlayer?.PlaySfx((frameCounter & 7) == 0 ? ChargeSparkEvenSfx : ChargeSparkOddSfx);
            var r1 = (uint)GameRandom.Next();
            var r2 = (uint)GameRandom.Next();
            var jitterX = (int)(((ulong)r1 * 0x60001) >> 32) - 0x30000;
            var jitterY = (int)(((ulong)r2 * 0x40001) >> 32) - 0x20000;
            spark.X += 20 * jitterX;
            spark.Y += 20 * jitterY;
            spark.ForceX = heroForceX - jitterX;
            spark.ForceY = heroForceY - jitterY;
            CreatedForTests?.Invoke(spark);
        }
    }

    /// <summary>
    /// The burst of a released charge (<c>PlayerTryAttack</c>, <c>0x8002EB6C-0x8002EC48</c>): 16 global effects 16 at the hero (<paramref name="heroX"/>, <paramref name="heroY"/>, <paramref name="heroZ"/> in the binary's
    /// frame of Z) with z + 0x100000, in this order, no number drawn. Effect <c>i</c>, if created, is moved by (<c>BurstTableX[2i]</c>, <c>BurstTableY[2i]</c>) times 3072 and given the forces
    /// (<c>BurstTableX[k]</c>, <c>BurstTableY[k]</c>) times 448, <c>k = (2i + 24) &amp; 31</c> (the ring is 96 x 64 pixels and the effects fly outwards). One that was not created (a full reservoir) skips its own writes
    /// only (<c>0x8002EBBC</c>), the others are not shifted.
    /// </summary>
    public static void CreateChargeBurst(EffectReservoir reservoir, int heroX, int heroY, int heroZ)
    {
        unchecked
        {
            for (var i = 0; i < ChargeBurstCount; i++)
            {
                var slot = reservoir.Create(false, ChargeEffect, 0, heroX, heroY, heroZ + 0x100000);
                if (slot == null)
                {
                    continue;
                }

                var force = (2 * i + 24) & 31;
                slot.X += BurstTableX[2 * i] * 3072;
                slot.Y += BurstTableY[2 * i] * 3072;
                slot.ForceX = BurstTableX[force] * 448;
                slot.ForceY = BurstTableY[force] * 448;
                CreatedForTests?.Invoke(slot);
            }
        }
    }

    /// <summary>
    /// E20.d1 T2: the effect of the bounce of the run (<c>0x80032018-0x80032068</c>, state 0x03 curtailed by the mover): one global effect 9 at the hero (<paramref name="heroX"/>, <paramref name="heroY"/>,
    /// <paramref name="heroZ"/> in the binary's frame of Z, so the DLL's <c>PosZ + 1</c>, ADR-0026) with z + 0x100000 (16 pixels up): <c>0x8003BDD8(0, 9, 0, x, y, z + 0x100000)</c>. Nothing else: no force written by the caller and
    /// no number drawn (the effect's own program runs on the stage).
    /// </summary>
    public static void CreateSprintBounce(EffectReservoir reservoir, int heroX, int heroY, int heroZ)
    {
        var slot = reservoir.Create(false, HitSparkEffect, 0, heroX, heroY, unchecked(heroZ + 0x100000));
        if (slot != null)
        {
            CreatedForTests?.Invoke(slot);
        }
    }

    /// <summary>
    /// E14.a1b (D-E14-9, ADR-0060): the break effect <c>DestroyEntity</c> (<c>0x8003A59C</c>) creates for a non-zero effect <paramref name="fx"/> (<c>0x8003A5F8-0x8003A618</c>): <c>0x8003BE74(0, fx, 0, e ; 1, 0, 0, 0)</c>, a global
    /// effect of animation 0 attached to <paramref name="anchor"/> (mode 1), starting at its position (X, Y, and the binary's Z, <see cref="IEffectAnchor.PosZ"/>), its depth key one above the anchor's, no offset, no sound and
    /// no number drawn. The lowest free slot, nothing when the reservoir is full (the destruction goes on all the same). The anchor is the snapshot of <see cref="FrozenEffectAnchor"/>, taken by the caller at the destruction.
    /// </summary>
    public static EffectSlot? CreateBreakEffect(EffectReservoir reservoir, int fx, IEffectAnchor anchor)
        => reservoir.CreateAttached(false, fx, 0, anchor, BreakEffectDepthOffset, 0, 0, 0);

    /// <summary>
    /// E20.f3b (D-F3-9): the effect 4 or 5 a hit that is not immune attaches to its target (<c>0x800395E8-0x80039668</c>): <c>0x8003BE74(0, id, 0, target ; 1, 0, 0, 0)</c>, the creator of the break effect with the live target as the anchor,
    /// its depth key one above the target's, no offset, no sound and no number drawn. The effect follows the target afterwards.
    /// </summary>
    public static EffectSlot? CreateHitAttachedEffect(EffectReservoir reservoir, int effect, IEffectAnchor target)
        => reservoir.CreateAttached(false, effect, 0, target, BreakEffectDepthOffset, 0, 0, 0);

    /// <summary>The depth offset of the break effect, the first of the four stack arguments of <c>0x8003BE74</c> that <c>DestroyEntity</c> writes (<c>0x8003A5F8-0x8003A618</c>; the three offsets after it are 0): one above the key of the destroyed entity.</summary>
    public const int BreakEffectDepthOffset = 1;

    /// <summary>The global effect of the explosions of the column of the fire tome 2 (<c>0x8003BDD8(0, 19, 2, x, y, z)</c>, bank 0, effect 19, animation 2; E28, <c>0x8007FB58</c>).</summary>
    public const int FireColumnBlastEffect = 19;

    /// <summary>
    /// E20.h4d1 (D-H4D1-4): one explosion of the column of the fire tome 2 (<c>0x8003BDD8(0, 19, 2, x, y, z)</c>), at (<paramref name="x"/>, <paramref name="y"/>, <paramref name="z"/>) with <paramref name="z"/> in the binary's frame of Z (the DLL's <c>PosZ + 1</c>, ADR-0026): no offset
    /// on Z, no force, no sound and no number drawn (the radius was drawn by the caller, created or not). A full reservoir creates nothing. The slot is handed to <see cref="CreatedForTests"/>.
    /// </summary>
    public static void CreateFireColumnBlast(EffectReservoir reservoir, int x, int y, int z)
    {
        var slot = reservoir.Create(false, FireColumnBlastEffect, 2, x, y, z);
        if (slot != null)
        {
            CreatedForTests?.Invoke(slot);
        }
    }

    /// <summary>The global effect of the trail of the charged arrow (<c>0x8007C128</c>: <c>0x8003BDD8(0, 0x19, +0x98, x, y, z)</c>, bank 0, effect 25: four animations, one per direction, no sound).</summary>
    public const int ChargedArrowTrailEffect = 0x19;

    /// <summary>
    /// E20.f4 (D-F4-2): the trail of the charged arrow (<c>C94</c>, <c>0x8007C0F8-0x8007C15C</c>): one global effect <see cref="ChargedArrowTrailEffect"/> of the animation <paramref name="direction"/> (the index of the direction of the arrow, <c>+0x98</c>) at (<paramref name="x"/>, <paramref name="y"/>,
    /// <paramref name="z"/> + <c>0x80000</c>) - the position of the arrow at the end of the previous tick, <paramref name="z"/> in the binary's frame of Z (<c>PosZ + 1</c>, ADR-0026) - and, ONLY IF it was created, the forces <c>(-forceX) &gt;&gt; 1</c> and <c>(-forceY) &gt;&gt; 1</c> (the negation then the
    /// arithmetic shift of the binary: <c>negu</c>, <c>sra 1</c>, so -1 stays -1), no force in Z. No number is drawn and no sound is played; a full reservoir creates nothing. The slot is handed to <see cref="CreatedForTests"/>.
    /// </summary>
    public static EffectSlot? CreateChargedArrowTrail(EffectReservoir reservoir, int direction, int x, int y, int z, int forceX, int forceY)
    {
        unchecked
        {
            var slot = reservoir.Create(false, ChargedArrowTrailEffect, direction, x, y, z + 0x80000);
            if (slot != null)
            {
                slot.ForceX = -forceX >> 1;
                slot.ForceY = -forceY >> 1;
                CreatedForTests?.Invoke(slot);
            }

            return slot;
        }
    }

    /// <summary>The global effect of the fire balls (<c>0x8007A8D4</c>, <c>0x8007EF50</c>: the sprite types 11 and 12), bank 0, effect 17.</summary>
    public const int FireBallEffect = 0x11;

    /// <summary>The global effect of the ice balls (the sprite types 10, 13, 14 and 15), bank 0, effect 18.</summary>
    public const int IceBallEffect = 0x12;

    /// <summary>The number of effects of the explosion of a ball (<c>0x8007EF84-0x8007F0BC</c>: the loop of E9 counts to 5).</summary>
    public const int BallExplosionCount = 5;

    /// <summary>The offset of Z (8 pixels) the fire effects of C60 and of the puffs of E9 have over the ball; the ice has none, the explosion has none for either.</summary>
    public const int FireBallZOffset = 0x80000;

    /// <summary>
    /// E20.f6b (D-F6-3, D-F6-4): the trail of C60 (<c>0x8007A8A0</c>): one global effect of the animation 0, <see cref="FireBallEffect"/> or <see cref="IceBallEffect"/>, at the ball's (<paramref name="x"/>, <paramref name="y"/>, <paramref name="z"/> + <see cref="FireBallZOffset"/> for the fire only),
    /// <paramref name="z"/> being the position of the ball at the end of the previous tick in the binary's frame of Z (<c>PosZ + 1</c>, ADR-0026), and, ONLY IF it was created, the speed opposite to the forces of the ball (the three axes). No number is drawn and no sound is played; a full reservoir creates nothing.
    /// The slot is handed to <see cref="CreatedForTests"/>.
    /// </summary>
    public static EffectSlot? CreateBallTrail(EffectReservoir reservoir, bool fire, int x, int y, int z, int forceX, int forceY, int forceZ)
    {
        unchecked
        {
            var slot = reservoir.Create(false, fire ? FireBallEffect : IceBallEffect, 0, x, y, z + (fire ? FireBallZOffset : 0));
            if (slot != null)
            {
                slot.ForceX = -forceX;
                slot.ForceY = -forceY;
                slot.ForceZ = -forceZ;
                CreatedForTests?.Invoke(slot);
            }

            return slot;
        }
    }

    /// <summary>
    /// E20.f6b (D-F6-3): the five effects of the explosion of a ball (E9, the first call, <c>0x8007EF84-0x8007F0BC</c>): five global effects of the animation 0 at the ball's (<paramref name="x"/>, <paramref name="y"/>, <paramref name="z"/>), the Z of the ball with no offset (binary's frame: <c>PosZ + 1</c>). For
    /// each one that was CREATED, two numbers <c>r1</c>, <c>r2</c> are drawn from <see cref="GameRandom"/>, in this order, and give its horizontal speed: <c>hi(r1 * 0x60001) - 0x30000</c> and <c>hi(r2 * 0x40001) - 0x20000</c> (unsigned products: [-3, 3) and [-2, 2) pixels), no vertical speed. A full reservoir
    /// creates fewer effects and draws fewer numbers (none for an effect that was not created). Each slot is handed to <see cref="CreatedForTests"/> once its speed is written.
    /// </summary>
    public static void CreateBallExplosion(EffectReservoir reservoir, bool fire, int x, int y, int z)
    {
        unchecked
        {
            for (var i = 0; i < BallExplosionCount; i++)
            {
                var slot = reservoir.Create(false, fire ? FireBallEffect : IceBallEffect, 0, x, y, z);
                if (slot == null)
                {
                    continue;
                }

                var r1 = (uint)GameRandom.Next();
                var r2 = (uint)GameRandom.Next();
                slot.ForceX = (int)(((ulong)r1 * 0x60001) >> 32) - 0x30000;
                slot.ForceY = (int)(((ulong)r2 * 0x40001) >> 32) - 0x20000;
                CreatedForTests?.Invoke(slot);
            }
        }
    }

    /// <summary>
    /// E20.f6b (D-F6-3): the puff of E9 (every 8 ticks of the life of the ball, <c>0x8007F11C-0x8007F214</c>): one global effect of the animation 0 at (<paramref name="x"/>, <paramref name="y"/>, <paramref name="z"/> + <see cref="FireBallZOffset"/> for the fire only), <paramref name="z"/> in the binary's frame of Z.
    /// ONLY IF it was created, two numbers are drawn: <c>hi(r1 * 0x30001) - 0x18000</c> and <c>hi(r2 * 0x20001) - 0x10000</c> (unsigned products: [-1.5, 1.5) and [-1, 1) pixels), and the vertical speed is 0x20000 (2 pixels). A full reservoir creates nothing and draws nothing.
    /// </summary>
    public static EffectSlot? CreateBallPuff(EffectReservoir reservoir, bool fire, int x, int y, int z)
    {
        unchecked
        {
            var slot = reservoir.Create(false, fire ? FireBallEffect : IceBallEffect, 0, x, y, z + (fire ? FireBallZOffset : 0));
            if (slot != null)
            {
                var r1 = (uint)GameRandom.Next();
                var r2 = (uint)GameRandom.Next();
                slot.ForceX = (int)(((ulong)r1 * 0x30001) >> 32) - 0x18000;
                slot.ForceY = (int)(((ulong)r2 * 0x20001) >> 32) - 0x10000;
                slot.ForceZ = 0x20000;
                CreatedForTests?.Invoke(slot);
            }

            return slot;
        }
    }

    // -----------------------------------------------------------------------------------------------------------------------------------------------------------------------------
    // E20.e2 (docs/plan-e20-heros.md section 1.27c, D-E2-3): the dust of the steps of the hero (CreatePlayerAnimationEffects, 0x8002FB14). The creators below carry the bodies of the binary (T2). Each takes what the binary reads at its site and carries its own gates; the caller only queues it (EffectStage.Emit) at the tick of the call.
    // -----------------------------------------------------------------------------------------------------------------------------------------------------------------------------

    /// <summary>The global effect of the splash the steps make on the sloped grounds 1, 2 and 4 (the water) and in the dive (<c>0x8002FC4C</c>, <c>0x8003001C</c>, ...): bank 0, effect 6.</summary>
    public const int SplashEffect = 6;

    /// <summary>
    /// E20.e2 test seam, per thread: told each effect of the dust of the steps (the clouds and the splashes of the run, the preparation, the slide, the dive, the sand and the landing) once it is created and its fields are written,
    /// before the update of its tick. The creators of the steps notify THIS seam and never <see cref="CreatedForTests"/>, which fourteen other benches read without a filter on the identifier (D-E2-8).
    /// </summary>
    [System.ThreadStatic]
    internal static System.Action<EffectSlot>? StepDustCreatedForTests;

    private static bool IsWaterSlope(int slope) => slope is 1 or 2 or 4;

    private static short[] DustTable(int slope) => IsWaterSlope(slope) ? Alundra.Hero.HeroStepTables.WaterDust : Alundra.Hero.HeroStepTables.GroundDust;

    private static int Hi(uint r, long k) => unchecked((int)(((ulong)r * (ulong)k) >> 32));

    /// <summary>
    /// The dust of the preparation of the run (state <c>0x29</c>, <c>0x8002FB6C-0x8002FDC4</c>, the part after the sound): <c>n = min(endCounter - 1, 3)</c> (nothing when negative); the effect (<see cref="SplashEffect"/> on the slopes 1, 2 and 4,
    /// else <paramref name="dustEffect"/>) is created when <c>mask[n] &amp; frameCounter == 0</c> (the table of the ground or of the water, <see cref="HeroStepTables"/>), at (<paramref name="x"/>, <paramref name="y"/>, <paramref name="z"/>) in the binary's
    /// frame of Z; ONLY IF created, three numbers are drawn and give its three forces from the table row of <paramref name="facing"/> (the facing at the head of the tick) and the rank <c>n</c>. A full reservoir creates nothing and draws nothing.
    /// </summary>
    public static void CreateSprintPrepareDust(EffectReservoir reservoir, int dustEffect, int slope, int frameCounter, int endCounter, int facing, int x, int y, int z)
    {
        unchecked
        {
            var n = Math.Min(endCounter - 1, 3);
            if (n < 0)
            {
                return;
            }

            var t = DustTable(slope);
            if ((t[n] & frameCounter) != 0)
            {
                return;
            }

            var slot = reservoir.Create(false, IsWaterSlope(slope) ? SplashEffect : dustEffect, 0, x, y, z);
            if (slot == null)
            {
                return;
            }

            var scale = t[4 + n];
            var face = facing & 3;
            var r1 = (uint)GameRandom.Next();
            var r2 = (uint)GameRandom.Next();
            var r3 = (uint)GameRandom.Next();
            slot.ForceX = t[9 + 2 * face] * scale + Hi(r1, t[8 + 2 * face] * scale + 1);
            slot.ForceY = t[19 + 2 * face] * scale + Hi(r2, t[18 + 2 * face] * scale + 1);
            slot.ForceZ = t[25] * scale + Hi(r3, t[24] * scale + 1);
            StepDustCreatedForTests?.Invoke(slot);
        }
    }

    /// <summary>
    /// The dust of the run (<paramref name="state"/> <c>0x03</c>), of the charge (<c>0x04</c>) and of the slide (<c>0x2A</c>) (<c>0x8002FE68-0x8002FFE4</c>, the part after the sound): one effect (<see cref="SplashEffect"/> on the slopes 1, 2 and 4,
    /// else <paramref name="dustEffect"/>) every 4 ticks on the ground and every 8 on the water (<paramref name="frameCounter"/> and the cadence mask of the table); ONLY IF created, one number is drawn: the forces are
    /// <c>(force * m) &gt;&gt; 8</c> on X and Y (m of the run, or of the charge and slide, by table and slope) and <c>FZ = base + hi(r * (range + 1))</c>.
    /// </summary>
    public static void CreateRunDust(EffectReservoir reservoir, int dustEffect, uint state, int slope, int frameCounter, int forceX, int forceY, int x, int y, int z)
    {
        unchecked
        {
            var t = DustTable(slope);
            if ((frameCounter & t[26]) != 0)
            {
                return;
            }

            var slot = reservoir.Create(false, IsWaterSlope(slope) ? SplashEffect : dustEffect, 0, x, y, z);
            if (slot == null)
            {
                return;
            }

            var m = state == 0x03 ? t[27] : t[28];
            var r1 = (uint)GameRandom.Next();
            slot.ForceX = (forceX * m) >> 8;
            slot.ForceY = (forceY * m) >> 8;
            slot.ForceZ = t[30] + Hi(r1, t[29] + 1);
            StepDustCreatedForTests?.Invoke(slot);
        }
    }

    /// <summary>
    /// The splash of the swim dash (state <c>0x28</c>, <c>0x8002FFE4-0x80030074</c>): the effect <see cref="SplashEffect"/> every 8 ticks (<paramref name="frameCounter"/> and 7), its forces the hero's negated and divided by 4 (truncated toward zero). No number is drawn.
    /// </summary>
    public static void CreateSwimDashSplash(EffectReservoir reservoir, int frameCounter, int forceX, int forceY, int x, int y, int z)
    {
        if ((frameCounter & 7) != 0)
        {
            return;
        }

        var slot = reservoir.Create(false, SplashEffect, 0, x, y, z);
        if (slot == null)
        {
            return;
        }

        slot.ForceX = -forceX / 4;
        slot.ForceY = -forceY / 4;
        StepDustCreatedForTests?.Invoke(slot);
    }

    /// <summary>
    /// The dust of the sand (<paramref name="state"/> <c>0x23</c> every 8 ticks, <c>0x24</c> every 4, <c>0x80030074-0x800301D4</c>): the effect <paramref name="dustEffect"/> (no test of zero), ONLY IF created three numbers are drawn:
    /// the position is moved by <c>-0xC0000 + hi(r1 * 0x180001)</c> on X and <c>-0x80000 + hi(r2 * 0x100001)</c> on Y (positions, not forces) and the force on Z is <c>0x10000 + hi(r3 * 0x10001)</c>.
    /// </summary>
    public static void CreateSandDust(EffectReservoir reservoir, int dustEffect, uint state, int frameCounter, int x, int y, int z)
    {
        unchecked
        {
            if ((frameCounter & (state == 0x23 ? 7 : 3)) != 0)
            {
                return;
            }

            var slot = reservoir.Create(false, dustEffect, 0, x, y, z);
            if (slot == null)
            {
                return;
            }

            var r1 = (uint)GameRandom.Next();
            var r2 = (uint)GameRandom.Next();
            var r3 = (uint)GameRandom.Next();
            slot.X += -0xC0000 + Hi(r1, 0x180001);
            slot.Y += -0x80000 + Hi(r2, 0x100001);
            slot.ForceZ += 0x10000 + Hi(r3, 0x10001);
            StepDustCreatedForTests?.Invoke(slot);
        }
    }

    /// <summary>
    /// The dust of the landing (<c>0x80030224-0x800303CC</c>, the part after the sound): on the slopes 1, 2 and 4 one <see cref="SplashEffect"/> without force or number; else three effects <paramref name="dustEffect"/>, each, ONLY IF created,
    /// with two numbers for its forces <c>hi(r1 * 0x30001) - 0x18000</c> and <c>hi(r2 * 0x20001) - 0x10000</c> (six numbers at most).
    /// </summary>
    public static void CreateLandingDust(EffectReservoir reservoir, int dustEffect, int slope, int x, int y, int z)
    {
        unchecked
        {
            if (IsWaterSlope(slope))
            {
                var splash = reservoir.Create(false, SplashEffect, 0, x, y, z);
                if (splash != null)
                {
                    StepDustCreatedForTests?.Invoke(splash);
                }

                return;
            }

            for (var i = 0; i < 3; i++)
            {
                var slot = reservoir.Create(false, dustEffect, 0, x, y, z);
                if (slot == null)
                {
                    continue;
                }

                var r1 = (uint)GameRandom.Next();
                var r2 = (uint)GameRandom.Next();
                slot.ForceX = Hi(r1, 0x30001) - 0x18000;
                slot.ForceY = Hi(r2, 0x20001) - 0x10000;
                StepDustCreatedForTests?.Invoke(slot);
            }
        }
    }

    /// <summary>The global effect of a hit: the spark (<c>0x8003BDD8(0, 9, 0, x, y, z)</c>, bank 0, effect 9).</summary>
    private const int HitSparkEffect = 9;

    /// <summary>The number of sparks of one hit (<c>0x800391A8</c>, the loop of <c>0x80039188</c> counts down from 3).</summary>
    public const int HitSparkCount = 3;

    /// <summary>
    /// The sparks of a hit (<c>0x80039188</c>, called by the hit pass <c>0x80039300</c> at <c>0x80039740</c>): three global effects 9 at the centre of the overlap (<paramref name="centreX"/>, <paramref name="centreY"/>,
    /// <paramref name="centreZ"/>, 16.16, no offset). For each one that was created, three numbers are drawn from <see cref="GameRandom"/> in a row (<c>x' = x * 0x7D2B89DD + 0xE06A02E7</c>) and give its three forces,
    /// all with the same formula (<c>high word of r * 0x20001, minus 0x10000</c>, <c>0x80039290</c>, <c>0x800392A4</c>, <c>0x800392BC</c>): unlike the vessel's sparks, the three axes use <c>0x20001</c> and there is no
    /// vertical lift. A full reservoir creates fewer sparks and draws fewer numbers (none for a slot that was not created).
    /// </summary>
    public static void CreateHitSparks(EffectReservoir reservoir, int centreX, int centreY, int centreZ)
    {
        unchecked
        {
            for (var i = 0; i < HitSparkCount; i++)
            {
                var spark = reservoir.Create(false, HitSparkEffect, 0, centreX, centreY, centreZ);
                if (spark != null)
                {
                    var r1 = (uint)GameRandom.Next();
                    var r2 = (uint)GameRandom.Next();
                    var r3 = (uint)GameRandom.Next();
                    spark.ForceX = (int)(((ulong)r1 * 0x20001) >> 32) - 0x10000;
                    spark.ForceY = (int)(((ulong)r2 * 0x20001) >> 32) - 0x10000;
                    spark.ForceZ = (int)(((ulong)r3 * 0x20001) >> 32) - 0x10000;
                }
            }
        }
    }
}
