#nullable enable
using Alundra.Entities;

namespace Alundra.Ai.Items;

/// <summary>
/// E20.h4d2 (docs/plan-e20-heros.md section 1.31.6, D-H4D2-3, D-E20-55): the 32-bit accessors of the tomes to the word <c>+0x274</c> of an entity, a signed word held little-endian on <see cref="EntityScriptProxy.Bytes"/> 0 to 3. They are proper to the tomes, on the model of
/// <see cref="Objects.PickupAi.ReadWord274"/> (D-E0C-13) and of the counter of the pillar (D-G5-2): <see cref="EntityScriptProxy"/> carries no accessor of its own (E14 makes its own). The ball of the fire tome 1 uses it for the wait counter, and the other tomes (the wind tome 1, h4f1) reuse it.
/// In production the values stay within 0 to 16 (the vectors of the oracle go beyond: the high bytes and the negative values are replayed).
/// </summary>
internal static class TomeWords
{
    /// <summary><c>+0x274</c> of <paramref name="entity"/>: the four bytes <see cref="EntityScriptProxy.Bytes"/> 0 to 3, the byte 0 lowest.</summary>
    internal static int Read274(EntityScriptProxy entity)
        => entity.Bytes[0] | (entity.Bytes[1] << 8) | (entity.Bytes[2] << 16) | (entity.Bytes[3] << 24);

    /// <summary>Writes the four bytes of <c>+0x274</c> of <paramref name="entity"/> (the byte 0 lowest); the bytes 4 and above are not touched.</summary>
    internal static void Write274(EntityScriptProxy entity, int value)
    {
        entity.Bytes[0] = (byte)value;
        entity.Bytes[1] = (byte)(value >> 8);
        entity.Bytes[2] = (byte)(value >> 16);
        entity.Bytes[3] = (byte)(value >> 24);
    }

    /// <summary>
    /// E20.h4f1 (D-H4F1-2): the signed 32-bit word number <paramref name="index"/> (0 to 4) of <c>+0x280</c> to <c>+0x290</c> of <paramref name="entity"/>, a pair of halfwords of <see cref="EntityScriptProxy.AIValues"/>, the low one first (<c>AIValues[2 index]</c> is the low half, <c>AIValues[2 index + 1]</c> the high one). The orb of the water tome 1 keeps its
    /// step, its mode, its radius, its angle and its duration there. Proper to the tomes (D-E20-55): <see cref="EntityScriptProxy"/> carries no accessor of its own.
    /// </summary>
    internal static int ReadAiWord(EntityScriptProxy entity, int index)
        => (entity.AIValues[2 * index] & 0xFFFF) | (entity.AIValues[2 * index + 1] << 16);

    /// <summary>Writes the word <paramref name="index"/> (0 to 4) of <c>+0x280</c> to <c>+0x290</c> as two halfwords, the low one first (see <see cref="ReadAiWord"/>).</summary>
    internal static void WriteAiWord(EntityScriptProxy entity, int index, int value)
    {
        entity.AIValues[2 * index] = unchecked((short)value);
        entity.AIValues[2 * index + 1] = unchecked((short)(value >> 16));
    }
}
