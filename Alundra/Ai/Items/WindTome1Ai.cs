#nullable enable
using System;
using Alundra.Entities;

namespace Alundra.Ai.Items;

/// <summary>
/// E20.h4e1 (docs/plan-e20-heros.md section 1.31.7): the wind tome 1, the item <c>0x31</c>. SKELETON of the tests-first commit: nothing is done yet.
/// </summary>
internal static class WindTome1Ai
{
    /// <summary>The table <c>0x800235E0</c>: skeleton.</summary>
    internal static readonly ushort[] Table = new ushort[9];

    /// <summary>The setting of Q-H4E1-1 (B): the production value.</summary>
    internal const bool ProductionStrikeDuringPose = true;

    /// <summary>The pilot <c>0x80035EB0</c>: skeleton.</summary>
    internal static int Drive(EntityScriptProxy hero) => 0;

    /// <summary>The pilot with the count of the query and the settings given: skeleton.</summary>
    internal static int Drive(EntityScriptProxy hero, int count, bool strikeDuringPose = ProductionStrikeDuringPose, bool inclusiveBound = Alundra.Combat.TargetQuery.InclusiveBound, int sortThreshold = Alundra.Combat.TargetQuery.SortThreshold) => 0;

    /// <summary>The cancellation of the item <c>0x31</c> (<c>0x800351A0</c>): neutral.</summary>
    internal static void Cancel(EntityScriptProxy hero)
    {
    }
}
