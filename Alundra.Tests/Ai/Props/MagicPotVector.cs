#nullable enable
using System;
using System.Collections.Generic;
using System.Globalization;
using System.IO;
using System.Linq;
using System.Text.Json;
using Alundra.Ai.Props;
using Alundra.Entities;
using Alundra.Rendering.Effects;
using Alundra.Tests.Hero;
using Alundra.Tests.Support;

namespace Alundra.Tests.Ai.Props;

/// <summary>
/// E20.h3d T1, phase A: one vector of A20 (<c>0x800619DC</c>) or of C74 (<c>0x8007BB9C</c>) that the oracle made from the real code of the binary (<c>goldens_pot.json</c>, 25 + 25 vectors, and <c>goldens_pot_extra.json</c>, 4, in
/// <c>docs/plan-e20-annexe/e20-h3e/h3e0b/keys/h3d/</c>), laid out on entities made by hand. The vector names the words by the address of the machine: the pot's are its <c>self</c> plus the offset, the hero's are those of the first slot of the run (<see cref="HeroAddress"/>), the
/// generator is <see cref="RandomWord"/>, the effect's are <see cref="EffectAddress"/> plus the offset. A word the real code did not read is posed with a sentinel, so that a stray write shows. The Z of the DLL is the binary's minus one raw unit (ADR-0026): a Z read from the vector is laid out one lower, and
/// the Z the real code wrote or journaled is compared one higher; the rest word is a Z and shifts with it.
/// </summary>
internal sealed class MagicPotVector
{
    /// <summary>The address of the hero in the machine's run (slot 0): the value of the pot's <c>+0x12C</c> that means "the hero's support is X" is read against <see cref="Self"/>; the hero's words are this plus the offset (<c>H+0x12C</c> of the vectors is <c>0x80127E5C</c>).</summary>
    internal const uint HeroAddress = 0x80127D30;

    internal const uint Stride = 0x294;

    internal const uint RandomWord = 0x80098708;

    internal const uint EffectAddress = 0x801E8000;

    internal const byte FreeByte = 0xA3;

    internal const int FreeWord = 0x3A5A5A5A;

    internal const int FreeAnimation = 0x5A5A;

    internal const ulong FreeSeed = 0x2468ACE1;

    private readonly JsonElement _vector;

    internal MagicPotVector(string file, int index, JsonElement vector)
    {
        File = file;
        Index = index;
        _vector = vector;
    }

    internal string File { get; }

    internal int Index { get; }

    internal string Function => _vector.GetProperty("fn").GetString()!;

    internal string Label => _vector.TryGetProperty("label", out var label) ? label.GetString()! : "-";

    internal uint Self => Hex(_vector.GetProperty("self").GetString()!);

    /// <summary>The words the real code read, and the words it wrote (by address), as the vector gives them.</summary>
    private uint? Read(uint address) => Lookup("reads", address);

    private uint? Wrote(uint address) => Lookup("writes", address);

    private uint? Lookup(string section, uint address)
        => _vector.GetProperty(section).TryGetProperty(address.ToString("X8", CultureInfo.InvariantCulture), out var value) ? value.GetUInt32() : null;

    internal uint? PotRead(uint offset) => Read(Self + offset);

    internal uint? PotWrote(uint offset) => Wrote(Self + offset);

    internal uint? HeroRead(uint offset) => Read(HeroAddress + offset);

    internal uint? HeroWrote(uint offset) => Wrote(HeroAddress + offset);

    internal uint? EffectWrote(uint offset) => Wrote(EffectAddress + offset);

    internal uint? RandomRead => Read(RandomWord);

    internal uint? RandomWrote => Wrote(RandomWord);

    /// <summary>The effects the real code created: (map table, effect, animation, x, y, z) as journaled.</summary>
    internal IReadOnlyList<(uint MapTable, uint Effect, uint Animation, int X, int Y, int Z)> Effects
        => _vector.GetProperty("journal").EnumerateArray().Select(e => (e[1].GetUInt32(), e[2].GetUInt32(), e[3].GetUInt32(), unchecked((int)e[4].GetUInt32()), unchecked((int)e[5].GetUInt32()), unchecked((int)e[6].GetUInt32()))).ToArray();

    /// <summary>The animation asked (<c>+0x88</c>) the vector reads; the real code reads it in every C74 vector.</summary>
    internal uint Animation => PotRead(0x88) ?? throw new InvalidOperationException($"{Label}: the animation asked is not read");

    internal static int I(uint word) => unchecked((int)word);

    private static uint Hex(string text) => uint.Parse(text, NumberStyles.HexNumber, CultureInfo.InvariantCulture);

    /// <summary>The entities laid out for this vector.</summary>
    internal sealed record Layout(EntityScriptProxy Pot, EntityScriptProxy Hero, EntityScriptProxy Other, PickupHost Host, int[] InitialRest);

    /// <summary>
    /// The pot, the hero and a third entity (what the hero's support is when it is neither nothing nor the pot) laid out: the pot's animation asked, Z (one lower), counter, position and rest word, and the hero's <c>ForceZ</c>,
    /// from the words the real code read; the hero's support from <c>H+0x12C</c> (0 nothing, the pot's own address the pot, any other value the third entity). The host holds the hero and an effect stage with room.
    /// </summary>
    internal Layout Build(bool withStage = true)
    {
        var pot = CarryBench.Make("pot");
        pot.SpriteType = MagicPotAi.SpriteType;
        var hero = CarryBench.Make("hero");
        hero.SpriteType = 0;
        hero.IsPlayer = true;
        var other = CarryBench.Make("other");

        pot.TargetAnimationId = PotRead(0x88) ?? FreeAnimation;
        pot.FrameCounter = I(PotRead(0x1C) ?? unchecked((uint)FreeWord));
        pot.PosX = I(PotRead(0x114) ?? unchecked((uint)FreeWord));
        pot.PosY = I(PotRead(0x118) ?? unchecked((uint)FreeWord));
        pot.PosZ = PotRead(0x11C) is { } z ? unchecked(I(z) - 1) : FreeWord;
        pot.ForceZ = FreeWord;
        var rest = PotRead(0x274);
        for (var i = 0; i < 4; i++)
        {
            pot.Bytes[i] = rest is { } r ? unchecked((byte)((r - 1) >> (8 * i))) : FreeByte;
        }

        hero.ForceZ = I(HeroRead(0xB8) ?? unchecked((uint)FreeWord));
        hero.RidingEntity = HeroRead(0x12C) switch
        {
            0u => null,
            { } address when address == Self => pot.LogicContextEntity,
            _ => other.LogicContextEntity,
        };

        var host = new PickupHost { Hero = hero, Stage = withStage ? new EffectStage() : null };
        return new Layout(pot, hero, other, host, pot.Bytes.Take(4).Select(b => (int)b).ToArray());
    }

    internal static uint RestOf(EntityScriptProxy pot) => (uint)(pot.Bytes[0] | (pot.Bytes[1] << 8) | (pot.Bytes[2] << 16) | (pot.Bytes[3] << 24));

    internal static IReadOnlyList<MagicPotVector> Load(string relative)
    {
        using var document = JsonDocument.Parse(System.IO.File.ReadAllText(AnnexFiles.WaterDropAnnex(relative)));
        return document.RootElement.GetProperty("vectors").EnumerateArray().Select((e, i) => new MagicPotVector(relative, i, e.Clone())).ToArray();
    }

    internal const string GoldensFile = "e20-h3e/h3e0b/keys/h3d/goldens_pot.json";

    internal const string ExtraFile = "e20-h3e/h3e0b/keys/h3d/goldens_pot_extra.json";

    internal static IReadOnlyList<MagicPotVector> Goldens() => Load(GoldensFile);

    internal static IReadOnlyList<MagicPotVector> Extra() => Load(ExtraFile);
}
