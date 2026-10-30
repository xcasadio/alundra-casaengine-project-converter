#nullable enable
using System.Collections.Generic;
using Alundra.Entities;

namespace Alundra.Hero;

/// <summary>
/// E20.h2 phase A skeleton (docs/plan-e20-heros.md section 1.30.6): the sand cape, item <c>0x20</c>. Answers 1 and does nothing, so that the tests of T1 are red before the code.
/// </summary>
internal static class SandCape
{
    internal static int Start(EntityScriptProxy player) => 1;

    internal static int Start(EntityScriptProxy player, IReadOnlyList<EntityScriptProxy> entities, int count) => 1;

    internal static bool IsBlockedByEntity(EntityScriptProxy hero, IReadOnlyList<EntityScriptProxy> entities, int count) => false;

    internal static int Drive(EntityScriptProxy player) => 1;
}
