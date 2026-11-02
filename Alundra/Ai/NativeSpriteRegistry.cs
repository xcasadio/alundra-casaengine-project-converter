#nullable enable
using System;
using System.Collections.Generic;
using System.Linq;
using Alundra.Maps;
using Alundra.Session;
using Alundra.Events;
using Alundra.Ai.Enemies;
using Alundra.Ai.Items;
using Alundra.Ai.Objects;
using Alundra.Ai.Projectiles;
using Alundra.Ai.Props;
using Alundra.Entities;

namespace Alundra.Ai;

/// <summary>
/// A native sprite handler (D-E14-1, docs/plan-e14-ia-native.md section 1.1a): the port of one entry of the
/// original's per-slot function tables (<c>g_entityEventFunctionsByType</c>, master table 0x80098F4C), shaped like
/// the save book's handlers: the entity whose picked event it is, the world context and the game state.
/// </summary>
internal delegate void NativeSpriteHandler(EntityScriptProxy entity, IEntityWorldContext context, GameState state);

/// <summary>
/// E14.a0 (D-E14-1, docs/plan-e14-ia-native.md section 1.1a): the registry of the native sprite handlers, keyed by
/// (program slot, sprite program code), each entry restricted to the sprite types it is registered for - the original's
/// table is per slot and code (the binary entry), and the same code is shared by different sprite types whose AI is not
/// ported yet, so a handler runs only for the types listed (the save book's <see cref="SaveBook.TryMatch"/> is
/// the one precedent). <see cref="EventProgramRunner.RunSpriteEvent"/> consults it after the save book and
/// E0/E1 (both stay outside the registry); an absent key or a type not listed is a counted no-op with one debug trace
/// per key. In production it holds the handlers of the Beannoid (E14.a1b) with E14.a1c, of the Muruta, with E20.f3c, the C61 of the sword wave, with E20.e0c, the A255 and C255 of the pickup objects, with E20.e0d, the F255 of the chest, with E20.f4, the C94 of the charged arrow, with E20.f5, the E17 of the normal arrows with E20.g5a, the C76 of the pushable pillar with E20.g1a, the C23 of the seven liftable object types and, with E20.g2b, the E2 of the ten breakable object types and, with E20.f6b, the C60 and E9 of the six ball types and, with E20.h3a, the D30 and E12 of the bomb and the E19 of its lid, with E20.g2c2, the C70 and E20 of the torch and the D34 of the brambles and, with E20.g2c3, the A19 and C71 of the drop of water and, with E20.h4c1, the E3 of the rocks of the earth tome 1 and, with E20.h4c2, the E13 of the rocks of the earth tome 2 and, with E20.h4d1, the E28 of the column of the fire tome 2 and, with E20.h4d2, the C63 of the ball of the fire tome 1 and, with E20.h4f1, the C75 of the orbs of the water tome 1 and, with E20.h3d, the A20 and C74 of the magic pot (<see cref="CreateForProduction"/>).
/// </summary>
internal sealed class NativeSpriteRegistry
{
    private readonly Dictionary<(int Slot, int Code), Entry> _entries = new();

    /// <summary>The registry of a production runner: the Beannoid's A1, C1 and D1 (<see cref="BeannoideAi"/>, E14.a1b) the Muruta's A0, C10 and D9 (<see cref="MurutaAi"/>, E14.a1c) the C61 of the sword wave (<see cref="WaveSwordAi"/>, E20.f3c) and the A255 and C255 of the pickup objects (<see cref="PickupAi"/>, E20.e0c) and the F255 of the chest (<see cref="ChestAi"/>, E20.e0d) and the C94 of the charged arrow (<see cref="ChargedArrowAi"/>, E20.f4) and the E17 of the normal arrows (<see cref="ArrowAi"/>, E20.f5) and the C76 of the pushable pillar (<see cref="PillarAi"/>, E20.g5a) and the C23 of the liftable objects (<see cref="LiftableAi"/>, E20.g1a) and the E2 of the breakable objects (<see cref="LiftableAi.RegisterBreak"/>, E20.g2b) and the C60 and E9 of the fire and ice balls (<see cref="BallAi"/>, E20.f6b) and the D30 and E12 of the bomb (<see cref="BombAi"/>, E20.h3a) and the E19 of its lid (<see cref="BombLidAi"/>, E20.h3a) and the C70 and E20 of the torch (<see cref="TorchAi"/>, E20.g2c2) and the D34 of the brambles (<see cref="BrambleAi"/>, E20.g2c2) and the A19 and C71 of the drop of water (<see cref="WaterDropAi"/>, E20.g2c3) and the E3 of the rocks of the earth tome 1 (<see cref="EarthTome1Ai"/>, E20.h4c1) and the E13 of the rocks of the earth tome 2 (<see cref="EarthTome2Ai"/>, E20.h4c2) and the E28 of the column of the fire tome 2 (<see cref="FireTome2Ai"/>, E20.h4d1) and the C63 of the ball of the fire tome 1 (<see cref="FireTome1Ai"/>, E20.h4d2) and the C73 and E21 of the beans (<see cref="BeansAi"/>, E20.h3c) and the C65 of the tornado of the wind tome 2 (<see cref="WindTome2Ai"/>, E20.h4e2) and the C75 of the orbs of the water tome 1 (<see cref="WaterTome1Ai"/>, E20.h4f1).</summary>
    internal static NativeSpriteRegistry CreateForProduction()
    {
        var registry = new NativeSpriteRegistry();
        BeannoideAi.Register(registry);
        MurutaAi.Register(registry);
        WaveSwordAi.Register(registry);
        PickupAi.Register(registry);
        ChestAi.Register(registry);
        ChargedArrowAi.Register(registry);
        ArrowAi.Register(registry);
        PillarAi.Register(registry);
        LiftableAi.Register(registry);
        LiftableAi.RegisterBreak(registry);
        LiftableAi.RegisterC4Production(registry);
        BallAi.Register(registry);
        BombAi.Register(registry);
        BombLidAi.Register(registry);
        TorchAi.Register(registry);
        BrambleAi.Register(registry);
        WaterDropAi.Register(registry);
        EarthTome1Ai.Register(registry);
        EarthTome2Ai.Register(registry);
        FireTome2Ai.Register(registry);
        FireTome1Ai.Register(registry);
        BeansAi.Register(registry);
        WindTome2Ai.Register(registry);
        WaterTome1Ai.Register(registry);
        MagicPotAi.Register(registry);
        return registry;
    }

    /// <summary>Number of registered (slot, code) keys.</summary>
    public int Count => _entries.Count;

    /// <summary>
    /// Registers <paramref name="handler"/> for (<paramref name="slot"/>, <paramref name="code"/>), for the sprite types
    /// <paramref name="spriteTypes"/> only (<see cref="EntityScriptProxy.SpriteType"/>). A key can be registered
    /// once: a second registration of the same key throws (the original has one function per table entry). Returns a
    /// disposable that removes the entry, for tests.
    /// </summary>
    public IDisposable Register(int slot, int code, IEnumerable<int> spriteTypes, NativeSpriteHandler handler)
    {
        ArgumentNullException.ThrowIfNull(spriteTypes);
        ArgumentNullException.ThrowIfNull(handler);

        var key = (slot, code);
        if (_entries.ContainsKey(key))
        {
            throw new InvalidOperationException($"A native handler is already registered for slot {slot}, code {code}.");
        }

        _entries[key] = new Entry(spriteTypes.ToHashSet(), handler);
        return new Registration(this, key);
    }

    /// <summary>The handler registered for the key and the type, or false when the key is absent or the type not listed.</summary>
    public bool TryGet(int slot, int code, int spriteType, out NativeSpriteHandler? handler)
    {
        if (_entries.TryGetValue((slot, code), out var entry) && entry.SpriteTypes.Contains(spriteType))
        {
            handler = entry.Handler;
            return true;
        }

        handler = null;
        return false;
    }

    private sealed record Entry(HashSet<int> SpriteTypes, NativeSpriteHandler Handler);

    private sealed class Registration : IDisposable
    {
        private readonly NativeSpriteRegistry _owner;
        private readonly (int Slot, int Code) _key;

        public Registration(NativeSpriteRegistry owner, (int Slot, int Code) key)
        {
            _owner = owner;
            _key = key;
        }

        public void Dispose()
        {
            _owner._entries.Remove(_key);
        }
    }
}
