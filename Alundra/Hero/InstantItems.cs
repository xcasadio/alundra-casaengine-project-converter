#nullable enable
using Alundra.Entities;

namespace Alundra.Hero;

/// <summary>
/// E20.h1 (docs/plan-e20-heros.md section 1.30.5): the starts of the five instant items of ALUN_CD.EXE (France) - the herb, the large potion, the magic extract, the brew and the small potion. SKELETON of the phase A: the starts answer 1
/// and do nothing; the code follows the tests.
/// </summary>
internal static class InstantItems
{
    /// <summary>The herb <c>0x24</c>, the start <c>0x80034680</c>.</summary>
    internal static int StartHerb(EntityScriptProxy player, uint item) => 1;

    /// <summary>The large potion <c>0x25</c>, the start <c>0x800346F0</c>.</summary>
    internal static int StartLargePotion(EntityScriptProxy player, uint item) => 1;

    /// <summary>The magic extract <c>0x26</c>, the start <c>0x80034760</c>.</summary>
    internal static int StartLargeCrystal(EntityScriptProxy player, uint item) => 1;

    /// <summary>The brew <c>0x27</c>, the start <c>0x800347D4</c>.</summary>
    internal static int StartBrew(EntityScriptProxy player, uint item) => 1;

    /// <summary>The small potion <c>0x29</c>, the start <c>0x80034870</c>.</summary>
    internal static int StartSmallPotion(EntityScriptProxy player, uint item) => 1;
}
