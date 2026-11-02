#nullable enable
using System;
using System.Collections.Generic;
using System.Linq;
using System.Reflection;
using Alundra.Ai;
using Alundra.Ai.Props;
using Alundra.Entities;
using Alundra.Events;
using Alundra.Hero;
using Alundra.Maps;
using Alundra.SaveGames;
using Alundra.Session;
using Alundra.Tests.Ai.Items;
using Alundra.Tests.Support;
using Alundra.Transitions;
using Xunit;

namespace Alundra.Tests.Ai.Props;

/// <summary>What supports the hero at the end of a tick: nothing, the logic entity of the pot, or another entity.</summary>
internal enum MagicPotSupport
{
    None,
    Pot,
    Other,
}

/// <summary>The state the key prints for a tick, read from the DLL at the end of the frame of that tick (raw 16.16 words).</summary>
internal sealed record MagicPotSample(int Tick, uint HeroAnimation, int HeroX, int HeroY, int HeroZ, int HeroForceZ, int HeroGround, MagicPotSupport Support, uint PotAnimation, int PotZ, int PotForceZ, int[] Sounds, int[] Effects)
{
    /// <summary>The sounds of the pot's own sheet (the animations 3 and 5); the others of a journal are the hero's, the bean's and the dust's.</summary>
    internal static readonly int[] PotSounds = { 31, 86 };
}

/// <summary>
/// E20.h3d T1 (docs/plan-e20-heros.md section 1.30.4b): the bench of the magic pot with the REAL hero. Two builds.
/// <see cref="Synthetic"/> is the bench of the beans (<see cref="BombHandsRun"/>: the real world of map 14 emptied of its entities, a flat field at the level 0, the hero at (100, 100) facing east, the beans given and equipped on the Circle, the sounds heard), with the real pot born by the interface
/// (<see cref="WorldProxy.SpawnEntityBySpriteIndex"/>, the record 153): a pot so born is MARKED <c>HasLogicalZ</c> by the interface. <see cref="Real144"/> is the real map 144 from the very cell of the preset <c>haricots-m144</c>: the pot is the record 42 of the map, born by the LOAD of the map,
/// which is NOT marked; the bench never marks it, and no frame runs before the tick 1. The handlers of the pot are put on the registry of the run when it does not hold them yet (<see cref="Wire"/>), so that the production enrolment of the phase B does not turn these tests red: the tests of production prove the enrolment.
/// One tick is one frame; the pad of a tick is the oracle's <c>hold(t)</c> (the bits of <see cref="PadState"/> are the oracle's): a lone button is pressed for the frame, the directions are held. The state is sampled at the end of the frame, the sounds and the effects with their tick.
/// </summary>
internal sealed class MagicPotRun : IDisposable
{
    internal const uint Circle = PadState.Circle;
    internal const uint Square = PadState.Square;
    internal const uint Cross = PadState.Cross;
    internal const uint Up = PadState.Up;
    internal const uint Right = PadState.Right;

    internal const uint BeansItem = 0x1F;

    private const uint Buttons = PadState.Circle | PadState.Cross | PadState.Square;

    private readonly HashSet<(int Index, int Generation)> _seenEffects = new();

    internal readonly ArcRun Arc;

    /// <summary>The sounds the world played (the synthetic bench only; the real map's player is the test host's).</summary>
    internal readonly BombHandsRun.Sounds Heard = new();

    internal readonly SortedDictionary<int, MagicPotSample> Samples = new();

    /// <summary>The effects the stage held for the first time at the end of a tick: the tick, the identifier and the raw position.</summary>
    internal readonly List<(int Tick, int Id, int X, int Y, int Z)> Effects = new();

    internal EntityScriptProxy? Pot { get; private set; }

    private MagicPotRun(ArcRun arc) => Arc = arc;

    /// <summary>Puts (A, 20) and (C, 74) of the pot on the registry of the run when it does not hold them (the registry of production holds them from the phase B).</summary>
    internal static void Wire(ArcRun arc)
    {
        var registry = arc.Runner.NativeSprites;
        if (!registry.TryGet(ScriptHelper.ProgramALoad, MagicPotAi.LoadCode, MagicPotAi.SpriteType, out _))
        {
            MagicPotAi.Register(registry);
        }
    }

    /// <summary>The bench of the beans at the level 0: the hero at (100, 100) facing east, the native handlers of production on (the pot's wired by <see cref="Wire"/>), the beans in the hands.</summary>
    internal static MagicPotRun Synthetic(string name, bool beans = true)
    {
        var spec = new ArcSpec("E20h3d-" + name, "Overworld", "Overworld 3,1-14", Array.Empty<int>(), 8, 6, 0, 2000, RealController: true, Prefabs: true);
        var arc = new ArcRun(spec);
        var run = new MagicPotRun(arc);
        try
        {
            run.Frames(4);
            SyntheticField.Install(arc, null);
            foreach (var other in arc.Entities.Where(e => !ReferenceEquals(e, arc.Hero)).ToList())
            {
                other.Status = EntityStatus.FlagToDestroy;
            }

            arc.Proxy.RecycleDestroyedEntities();
            typeof(WorldProxy).GetField("<SoundPlayer>k__BackingField", BindingFlags.Instance | BindingFlags.NonPublic)!.SetValue(arc.Proxy, run.Heard);
            arc.Runner.NativeHandlersEnabled = true;
            Wire(arc);
            arc.Hero.TargetDirection = 24;
            arc.PlaceHero(100, 100, 0);
            run.Frames(6);
            Assert.Equal(0u, arc.Hero.TargetAnimationId);
            Assert.Equal(100 << 16, arc.Hero.PosX);
            Assert.Equal(100 << 16, arc.Hero.PosY);
            Assert.Equal(1, arc.Hero.IsOnGround);
            if (beans)
            {
                arc.Give((int)BeansItem);
                arc.SetItem((int)BeansItem);
            }

            arc.Hero.FrameCollisionTickCounter = 0;
            arc.Hero.DamagedTickCounter = 0;
            arc.Hero.HitCounter = 0;
            arc.Hero.TouchingEntity = null;
            return run;
        }
        catch
        {
            run.Dispose();
            throw;
        }
    }

    /// <summary>The real pot of the record 153 (the sprite type 0x199), born by the interface at the level 0, before the first tick.</summary>
    internal EntityScriptProxy SpawnPot(double x, double y)
    {
        var pot = Arc.Proxy.SpawnEntityBySpriteIndex(null, true, 153, (int)(x * 65536), (int)(y * 65536), 0, 0x10);
        Assert.NotNull(pot);
        Assert.Equal(MagicPotAi.SpriteType, pot!.SpriteType);
        Pot = pot;
        return pot;
    }

    /// <summary>
    /// The real map 144 from the cell of the preset (<c>haricots-m144</c>): the hero there facing north, the beans given and equipped, the native handlers of production on, the pot of the map (born by the load, not marked) found and left alone. NO frame has run: the first frame is the tick 1.
    /// </summary>
    internal static MagicPotRun Real144(string name)
    {
        Assert.True(TestSaves.TryFind("haricots-m144", out var preset));
        var p = preset!;
        var spec = new ArcSpec("E20h3d-" + name, "Magyscar Entrance", "Magyscar Entrance-144", Array.Empty<int>(), 0, 0, 0, 3000, RealController: true, Prefabs: true,
            Arrival: new ArcArrival((p.TileX * 24 + 12) << 16, (p.TileY * 16 + 8) << 16, p.TileZ << 20, GameState.ResetAnimationId, 0));
        var arc = new ArcRun(spec);
        var run = new MagicPotRun(arc);
        try
        {
            arc.Runner.NativeHandlersEnabled = true;
            Wire(arc);
            run.Pot = arc.Entities.First(e => e.SpriteType == MagicPotAi.SpriteType);
            arc.Give((int)BeansItem);
            arc.SetItem((int)BeansItem);
            arc.Hero.TargetDirection = 16;
            return run;
        }
        catch
        {
            run.Dispose();
            throw;
        }
    }

    private void Frames(int count)
    {
        for (var i = 0; i < count; i++)
        {
            Arc.HoldDirections(0);
            Arc.OneFrame();
        }
    }

    /// <summary>Plays the ticks 1 to <paramref name="lastTick"/>, one frame each, the pad of the tick t being <paramref name="hold"/>(t); the state of each tick goes to <see cref="Samples"/>.</summary>
    internal void Go(int lastTick, Func<int, uint> hold)
    {
        var pot = Pot ?? throw new InvalidOperationException("the pot is not born");
        for (var tick = 1; tick <= lastTick; tick++)
        {
            var pad = hold(tick);
            var button = pad & Buttons;
            Arc.HoldDirections(pad & ~Buttons);
            Heard.Tick = tick;
            if (button != 0)
            {
                Arc.Press(button);
            }
            else
            {
                Arc.OneFrame();
            }

            var hero = Arc.Hero;
            var riding = hero.RidingEntity;
            var support = riding == null ? MagicPotSupport.None : ReferenceEquals(riding, pot.LogicContextEntity) ? MagicPotSupport.Pot : MagicPotSupport.Other;
            var made = new List<int>();
            if (Arc.Proxy.EffectStage is { } stage)
            {
                foreach (var slot in stage.Reservoir.ActiveSlots)
                {
                    if (_seenEffects.Add((slot.Index, slot.Generation)))
                    {
                        Effects.Add((tick, slot.TargetEffect, slot.X, slot.Y, slot.Z));
                        made.Add(slot.TargetEffect);
                    }
                }
            }

            Samples[tick] = new MagicPotSample(
                tick, hero.TargetAnimationId, hero.PosX, hero.PosY, hero.PosZ, hero.ForceZ, hero.IsOnGround, support,
                pot.TargetAnimationId, pot.PosZ, pot.ForceZ,
                Heard.Played.Where(p => p.Tick == tick && p.Sfx != 0).Select(p => p.Sfx).ToArray(),
                made.ToArray());
        }

        Arc.HoldDirections(0);
    }

    public void Dispose() => Arc.Dispose();
}
