#nullable enable
using System;
using System.Collections.Generic;
using Alundra.Entities;
using Alundra.Events;
using Alundra.Maps;

namespace Alundra.Ai.Props;

/// <summary>
/// E20.h3d T1 phase A, tests first (docs/plan-e20-heros.md section 1.30.4b): the COMPILING SKELETON of the magic pot, the sprite type 0x199. The two functions exist with the signatures the tests call and do nothing, <see cref="Register"/> registers nothing,
/// so that every test of the slice is red for the right reason. The body is the next commit.
/// </summary>
internal static class MagicPotAi
{
    internal const int SpriteType = 0x199;

    internal const int LoadCode = 20;

    internal const int TickCode = 74;

    internal static readonly IReadOnlyList<(int Slot, int Code)> Keys = Array.Empty<(int Slot, int Code)>();

    internal static void Register(NativeSpriteRegistry registry)
    {
    }

    internal static void Load(EntityScriptProxy pot)
    {
    }

    internal static void Tick(EntityScriptProxy pot, IEntityWorldContext context)
    {
    }
}
