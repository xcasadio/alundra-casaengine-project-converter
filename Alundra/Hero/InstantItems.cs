#nullable enable
using System;
using Alundra.Entities;
using Alundra.Maps;
using Alundra.Session;

namespace Alundra.Hero;

/// <summary>
/// E20.h1 (docs/plan-e20-heros.md section 1.30.5, D-H1-1): the starts of the five instant items of ALUN_CD.EXE (France) - the herb <c>0x24</c> (<c>0x80034680</c>), the large potion <c>0x25</c> (<c>0x800346F0</c>), the magic extract <c>0x26</c>
/// (<c>0x80034760</c>), the brew <c>0x27</c> (<c>0x800347D4</c>) and the small potion <c>0x29</c> (<c>0x80034870</c>). Each takes the item (the start dispatcher hands over its id) and answers 1, always: the item is never "in use", the dispatcher
/// writes neither the item in use, nor its counter, nor its phase, and no heal writes the animation of the hero.
/// <para>
/// The order of a start, in the binary: the test (the life of the ENTITY below its maximum for the herb, the large potion and the small potion; the magic below its maximum for the extract; either for the brew), and on a failure the sound 3 and nothing else;
/// otherwise the heal body of <see cref="HeroHeals"/> (which writes the life on the entity and the magic by the stats' setter, and queues the effects), then the sound (49 the herb, 50 the large potion, 48 the extract, 48 the brew, 49 the small potion), then
/// <see cref="PlayerManager.UseItem"/> (one item less, <c>0x8004E5C4</c>). The life is read on the entity with no fall back on the stats (D-H1-2: a hero that has not pulled its life, 0 of 0, is refused), and the HUD is never snapped (D-H1-4). The effects go
/// through the queue of the effect stage (D-H1-3) and are created, and their numbers drawn, when the stage applies it.
/// </para>
/// </summary>
internal static class InstantItems
{
    private const int RefusalSoundId = 3;
    private const int HerbSoundId = 49;
    private const int LargePotionSoundId = 50;
    private const int MagicSoundId = 48;
    private const int SmallPotionSoundId = 49;

    /// <summary>The herb <c>0x24</c>, the start <c>0x80034680</c>: the life below its maximum, <see cref="HeroHeals.Herb"/>, the sound 49.</summary>
    internal static int StartHerb(EntityScriptProxy player, uint item)
        => Drink(player, item, LifeIsLow, HeroHeals.Herb, HerbSoundId);

    /// <summary>The large potion <c>0x25</c>, the start <c>0x800346F0</c>: the life below its maximum, <see cref="HeroHeals.LargePotion"/>, the sound 50.</summary>
    internal static int StartLargePotion(EntityScriptProxy player, uint item)
        => Drink(player, item, LifeIsLow, HeroHeals.LargePotion, LargePotionSoundId);

    /// <summary>The magic extract <c>0x26</c>, the start <c>0x80034760</c>: the magic below its maximum, <see cref="HeroHeals.LargeCrystal"/>, the sound 48.</summary>
    internal static int StartLargeCrystal(EntityScriptProxy player, uint item)
        => Drink(player, item, MagicIsLow, HeroHeals.LargeCrystal, MagicSoundId);

    /// <summary>The brew <c>0x27</c>, the start <c>0x800347D4</c>: the life or the magic below its maximum, <see cref="HeroHeals.Brew"/>, the sound 48.</summary>
    internal static int StartBrew(EntityScriptProxy player, uint item)
        => Drink(player, item, static (hero, state) => LifeIsLow(hero, state) || MagicIsLow(hero, state), HeroHeals.Brew, MagicSoundId);

    /// <summary>The small potion <c>0x29</c>, the start <c>0x80034870</c>: the life below its maximum, <see cref="HeroHeals.SmallPotion"/>, the sound 49.</summary>
    internal static int StartSmallPotion(EntityScriptProxy player, uint item)
        => Drink(player, item, LifeIsLow, HeroHeals.SmallPotion, SmallPotionSoundId);

    /// <summary>The life of the entity below its maximum, on the signed words (no fall back on the stats).</summary>
    private static bool LifeIsLow(EntityScriptProxy hero, GameState state) => hero.Hp < hero.HpMax;

    /// <summary>The magic of the stats below its maximum.</summary>
    private static bool MagicIsLow(EntityScriptProxy hero, GameState state) => state.PlayerStats.Mp < state.PlayerStats.MpMax;

    private static int Drink(EntityScriptProxy player, uint item, Func<EntityScriptProxy, GameState, bool> canDrink, Action<IEntityWorldContext, GameState, EntityScriptProxy> heal, int soundId)
    {
        if (player.ScriptHost is not { } host)
        {
            return 1; // a bare entity with no host: nothing to test, nothing to consume
        }

        var state = host.GameState;
        if (!canDrink(player, state))
        {
            host.SoundPlayer?.PlaySfx(RefusalSoundId);
            return 1;
        }

        if (host is not IEntityWorldContext world)
        {
            return 1; // a host with no world (a bench of the oracle): nothing to create the effects in, nothing consumed
        }

        heal(world, state, player);
        host.SoundPlayer?.PlaySfx(soundId);
        PlayerManager.UseItem(state, unchecked((int)item));
        return 1;
    }
}
