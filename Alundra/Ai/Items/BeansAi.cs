#nullable enable
using System;
using System.Collections.Generic;
using Alundra.Entities;
using Alundra.Events;
using Alundra.Hero;
using Alundra.Maps;

namespace Alundra.Ai.Items;

/// <summary>
/// E20.h3c phase A (docs/plan-e20-heros.md section 1.30.4a, D-H3C-1 to D-H3C-4): the beans in the hands, the item <c>0x1F</c> and the sprite type 1 of the global page: the start <c>0x80034224</c>, the driver <c>0x80035204</c>, the cancellation <c>0x80034ACC</c>, and the native handlers C73
/// (<c>0x8007BB30</c>, slot C) and E21 (<c>0x8007F7CC</c>, slot E). No production path calls them yet (the entries <c>0x1F</c> of the three seams of the item in use and the enrolment in <see cref="NativeSpriteRegistry.CreateForProduction"/> are the phase B); the tests install them by the seams of
/// <see cref="PlayerManager"/> and by <see cref="Register"/>. The model is <see cref="BombAi"/>, with three differences: the beans have no limit of entities in the world and no fuse, and their handlers are not the bomb's (no spark, no bounce, no draw of the generator).
/// <list type="bullet">
/// <item><description>The start: refused with the sound 3 (the answer 1) when the hero already holds something (<c>+0x2C</c>), stands on the slope 4 (<c>+0x18C</c>) or has an item in use; nothing reads the magic points or the inventory. Otherwise a bean is born at the hero by the interface (<c>SpawnWarpEntity</c>, the global page, index 1); a full table gives no entity and the answer 1 with no sound. The bean is put in the hands (<see cref="PlayerManager.PutInHands"/>: the two links, the offset, the lift animation 5 on the ground or <c>0x0B</c> in the air) and the answer 0 puts the item in use.</description></item>
/// <item><description>The driver: 1 ("finished") when the hero holds nothing or something that is not of the type 1; 0 while the bean is held, except on the slope 4 where the cancellation runs and the answer is 1. There is no timer: the beans can be held for ever.</description></item>
/// <item><description>The cancellation: nothing without a bean in the hands, or when the bean already has a code of throw (<c>+0x24</c>; the decompilation tests <c>+0x20</c>, the binary <c>+0x24</c>). Otherwise the hero's link is cleared, the global effect 8 appears at the bean (one raw unit above its Z, ADR-0026) and the bean is destroyed with the single-argument destruction (<c>0x8003A774</c>).</description></item>
/// <item><description>C73, each tick of the status Normal: a carried bean (<c>+0x28</c>) with no code of throw asks for the animation 0; with a code it asks for the flight animation 2, clears the code, lets go of both links and gets <see cref="EntityFlags.DeactivateOnImpact"/> (the flags are handed to the controller; <c>Collidable</c> is NOT cleared, unlike C23). A free bean on the ground (<c>+0x144</c>) goes to the status Deactivated (3). No bounce, no spark, no draw.</description></item>
/// <item><description>E21, each tick of the status Deactivated: when the entity the bean rests on (<c>+0x12C</c>, <see cref="EntityScriptProxy.RidingEntity"/>) is a magic pot (the sprite type <see cref="PotSpriteType"/>) whose animation asked (<c>+0x88</c>) is 0, the pot is woken (its animation asked becomes 1) and the bean is destroyed with the single-argument destruction (no effect); then, in every case, the path of E12 of the bomb: <c>DestroyEntity(e, -1)</c> (the break effect 8 of the sheet) when the animation asked is 1 and its end is 1, otherwise the animation asked becomes 1 and the flags become <c>(flags | 0x40) &amp; ~0x30</c>.</description></item>
/// </list>
/// </summary>
internal static class BeansAi
{
    /// <summary>The sprite type of the beans: 1 (the global page).</summary>
    internal static readonly int[] SpriteTypes = { 1 };

    /// <summary>The program code of C73 in slot C.</summary>
    internal const int TickCode = 73;

    /// <summary>The program code of E21 in slot E.</summary>
    internal const int DeactivateCode = 21;

    /// <summary>The sprite type of the magic pot (<c>0x199</c>, the only place of the image where the constant appears is <c>0x8007F7E8</c>, in E21): read from <see cref="Props.MagicPotAi.SpriteType"/> (E20.h3d, D-H3D-1).</summary>
    internal const int PotSpriteType = Props.MagicPotAi.SpriteType;

    /// <summary>The sound of every refusal of the start (<c>0x8003453C</c>'s, the same as the frame's).</summary>
    private const int RefusalSound = 3;

    /// <summary>The ground slope of the deep water: the start is refused there and the driver cancels the item.</summary>
    private const int DeepWaterSlope = 4;

    /// <summary>The effect of the beans put out in the hands: the global effect 8 (the break effect of the sheet).</summary>
    private const int CancelEffect = 8;

    /// <summary>The animation a bean in the hands asks for, and the one it asks for once let go (the flight).</summary>
    private const uint HeldAnimation = 0;

    private const uint FlightAnimation = 2;

    /// <summary>The animation asked once the bean has landed (the break), and the one that wakes the pot.</summary>
    private const uint BreakAnimation = 1;

    /// <summary>The keys this class registers (the pins of the registry follow them).</summary>
    internal static readonly IReadOnlyList<(int Slot, int Code)> Keys = new[] { (ScriptHelper.ProgramCTick, TickCode), (ScriptHelper.ProgramEDeactivate, DeactivateCode) };

    /// <summary>Registers C73 and E21 for the type 1 only; the disposable takes the two keys off (for the tests that register them themselves on a registry of their own).</summary>
    internal static IDisposable Register(NativeSpriteRegistry registry)
    {
        var tick = registry.Register(ScriptHelper.ProgramCTick, TickCode, SpriteTypes, (entity, context, state) => Tick(entity));
        try
        {
            var deactivate = registry.Register(ScriptHelper.ProgramEDeactivate, DeactivateCode, SpriteTypes, (entity, context, state) => Deactivate(entity));
            return new Registrations(tick, deactivate);
        }
        catch
        {
            tick.Dispose();
            throw;
        }
    }

    /// <summary>The entity the hero holds when it is a bean (the type 1), otherwise null.</summary>
    private static EntityScriptProxy? BeanInTheHands(EntityScriptProxy hero)
        => hero.CarriedEntity?.GameplayProxy is EntityScriptProxy held && held.SpriteType == SpriteTypes[0] ? held : null;

    /// <summary>
    /// The start of the beans, <c>0x80034224</c>, for the Circle with the item <c>0x1F</c> equipped: see the class. The bean takes part in the tick of its birth since ADR-0121 (the apparition by the interface raises <c>JoinsBirthTick</c>; the seeded key <c>h3e0b/keys/h3c/beans_basic.txt</c> has the status 2 at the tick of the Circle). The old key, made on a bench without the slot index, showed the status 1 at that tick and 2 at the next: an artefact (O-H-4).
    /// </summary>
    internal static int Start(EntityScriptProxy hero)
    {
        var host = hero.ScriptHost;
        if (hero.CarriedEntity != null || hero.Slope_18c == DeepWaterSlope || hero.ItemInUse != 0)
        {
            host?.SoundPlayer?.PlaySfx(RefusalSound);
            return 1;
        }

        if (host is not IEntityWorldContext world)
        {
            return 1;
        }

        var bean = world.SpawnEntityBySpriteIndex(hero, false, SpriteTypes[0], hero.PosX, hero.PosY, hero.PosZ, 0);
        if (bean == null)
        {
            return 1;
        }

        PlayerManager.PutInHands(hero, bean);
        // The bean is at the hero's sub-pixel position; the root of the creation is at a whole pixel, so the root keeps the fraction (as the bomb's).
        bean.PushLogicalPositionToRoot(keepSubPixel: true);
        return 0;
    }

    /// <summary>The driver of the beans, <c>0x80035204</c>, called once per free tick while the item is in use: see the class.</summary>
    internal static int Drive(EntityScriptProxy hero)
    {
        if (BeanInTheHands(hero) == null)
        {
            return 1;
        }

        if (hero.Slope_18c != DeepWaterSlope)
        {
            return 0;
        }

        PlayerManager.CancelItemMode(hero);
        return 1;
    }

    /// <summary>The cancellation of the beans, <c>0x80034ACC</c> (the lock of the control, the deep water, the states without handler): see the class. The bean's own link is left as it is. Without a world nothing but the link can be done.</summary>
    internal static void Cancel(EntityScriptProxy hero)
    {
        if (BeanInTheHands(hero) is not { } bean || bean.Flags2 != 0)
        {
            return;
        }

        hero.CarriedEntity = null;
        if (hero.ScriptHost is not IEntityWorldContext world)
        {
            return;
        }

        var (x, y, z) = (bean.PosX, bean.PosY, unchecked(bean.PosZ + 1));
        world.EffectStage?.Emit(reservoir => reservoir.Create(false, CancelEffect, 0, x, y, z));
        world.DestroyEntity(bean);
    }

    /// <summary>C73 (<c>0x8007BB30</c>, slot C), one tick of the bean of the type 1 in the status Normal: see the class.</summary>
    internal static void Tick(EntityScriptProxy bean)
    {
        if (bean.PlatformEntity != null)
        {
            if (bean.Flags2 == 0)
            {
                bean.TargetAnimationId = HeldAnimation;
                return;
            }

            bean.TargetAnimationId = FlightAnimation;
            bean.Flags2 = 0;
            if (bean.PlatformEntity.GameplayProxy is EntityScriptProxy carrier)
            {
                carrier.CarriedEntity = null;
            }

            bean.Flags |= EntityFlags.DeactivateOnImpact;
            bean.ResyncControllerFromFlags();
            bean.PlatformEntity = null;
            return;
        }

        if (bean.IsOnGround != 0)
        {
            bean.Status = EntityStatus.Deactivated;
        }
    }

    /// <summary>
    /// E21 (<c>0x8007F7CC</c>, slot E), one tick of the bean of the type 1 in the status Deactivated: see the class. The support is compared as the logic entity of the pot (<see cref="EntityScriptProxy.RidingEntity"/> is a logic entity, as in <c>WaterDropAi</c>).
    /// The destructions are the ones of the world the bean belongs to (<see cref="EntityScriptProxy.ScriptHost"/>); an entity without a host writes its fields and destroys nothing.
    /// </summary>
    internal static void Deactivate(EntityScriptProxy bean)
    {
        if (bean.RidingEntity?.GameplayProxy is EntityScriptProxy pot && pot.SpriteType == PotSpriteType && pot.TargetAnimationId == 0)
        {
            pot.TargetAnimationId = BreakAnimation;
            (bean.ScriptHost as IEntityWorldContext)?.DestroyEntity(bean);
        }

        if (bean.TargetAnimationId == BreakAnimation && bean.ForceResetAnimationFlag == 1)
        {
            bean.ScriptHost?.DestroyEntity(bean, -1);
            return;
        }

        bean.TargetAnimationId = BreakAnimation;
        bean.Flags = (bean.Flags | 0x40u) & ~0x30u;
        bean.ResyncControllerFromFlags();
    }

    private sealed class Registrations : IDisposable
    {
        private readonly IDisposable _tick;
        private readonly IDisposable _deactivate;

        public Registrations(IDisposable tick, IDisposable deactivate)
        {
            _tick = tick;
            _deactivate = deactivate;
        }

        public void Dispose()
        {
            _tick.Dispose();
            _deactivate.Dispose();
        }
    }
}
