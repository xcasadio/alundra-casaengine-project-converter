#nullable enable
using System;
using System.Collections.Generic;
using Alundra.Entities;
using Alundra.Maps;
using Alundra.Session;

namespace Alundra.Ai.Items;

/// <summary>E20.h4f1 T1 skeleton (tests first): the members of the phase A1 with no behaviour, so that the tests compile and fail.</summary>
internal static class WaterTome1Ai
{
    internal static readonly int[] SpriteTypes = Array.Empty<int>();

    internal const int OrbCode = 75;

    internal static readonly IReadOnlyList<(int Slot, int Code)> Keys = Array.Empty<(int, int)>();

    internal const int TableSentinel = 0xFFFF;

    internal readonly record struct TableEntry(int Tick, int P0, int P1, int P2, int P3, int Base, int Duration);

    internal static IReadOnlyList<TableEntry> Table { get; } = Array.Empty<TableEntry>();

    internal static void Cancel(EntityScriptProxy hero)
    {
    }

    internal static void Cancel(EntityScriptProxy hero, IReadOnlyList<EntityScriptProxy> entities, int count)
    {
    }

    internal static void OrbTick(EntityScriptProxy orb, IEntityWorldContext context, GameState state)
    {
    }

    internal static void OrbTick(EntityScriptProxy orb, EntityScriptProxy hero, IReadOnlyList<EntityScriptProxy> entities, int count, bool inclusiveBound, int sortThreshold, bool held, bool releaseOnce)
    {
    }

    internal static IDisposable Register(NativeSpriteRegistry registry) => new Nothing();

    private sealed class Nothing : IDisposable
    {
        public void Dispose()
        {
        }
    }
}
