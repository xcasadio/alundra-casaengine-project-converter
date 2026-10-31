#nullable enable
using System;
using System.Collections.Generic;
using Alundra.Entities;
using Alundra.Events;
using Alundra.Maps;
using Alundra.Rendering.Effects;

namespace Alundra.Ai.Items;

/// <summary>E20.h4e2 T1 SKELETON (replaced by the code of the second commit): the wind tome 2, C65 and the cancellation.</summary>
internal static class WindTome2Ai
{
    internal static readonly int[] SpriteTypes = Array.Empty<int>();

    internal static readonly IReadOnlyList<(int Slot, int Code)> Keys = Array.Empty<(int, int)>();

    internal static void TornadoTick(EntityScriptProxy tornado, IEntityWorldContext context) => throw new NotImplementedException();

    internal static void TornadoTick(EntityScriptProxy tornado, IReadOnlyList<EntityScriptProxy> entities, int count, bool inclusiveBound = true, int sortThreshold = 2) => throw new NotImplementedException();

    internal static void Cancel(EntityScriptProxy hero) => throw new NotImplementedException();

    internal static void Cancel(EntityScriptProxy hero, IReadOnlyList<EntityScriptProxy> entities, int count, Func<bool, int, int, int, int, int, EffectSlot?> create) => throw new NotImplementedException();

    internal static IDisposable Register(NativeSpriteRegistry registry) => throw new NotImplementedException();
}
