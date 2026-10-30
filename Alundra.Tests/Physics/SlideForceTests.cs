#nullable enable
using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Text.Json;
using Xunit;
using Alundra.Physics;
using Alundra.Tests.Support;

namespace Alundra.Tests.Physics;

/// <summary>
/// E20.i2b T1 (docs/plan-e20-heros.md section 1.14.3, D-I2B-1 and D-I2B-2): the function of the forces of the binary (<c>0x800366FC</c>, without its clamp to the map) and its two tables of 16 words
/// (<c>0x80028B94</c>, <c>0x80028BD4</c>), against the 37 vectors of the real code that do not write <c>+0x13C</c> (the clamp is the work of E20.i2d) and the 32 words read in the executable by T0
/// (<c>docs/plan-e20-annexe/e20-i2b/t0/out/b_tables_vectors.txt</c>). Every word of a vector is taken from its reads and writes: F = <c>+0xC4/+0xC8</c>, the push = <c>+0xCC/+0xD0</c>, the index = <c>+0x188 &amp; 0xF</c>,
/// the shift = the byte at <c>[[0x800E4334] + 8]</c> (signed, taken with <c>&amp; 31</c>), the result = <c>+0xDC/+0xE0</c>, the push left = the writes at <c>+0xCC/+0xD0</c>.
/// </summary>
public sealed class SlideForceTests
{
    private const string VectorFile = "e20-i2b/t0/vec/vec_push_800366FC.json";

    /// <summary>The 16 words of <c>0x80028B94</c>, read in ALUN_CD.EXE (France) by T0.</summary>
    private static readonly int[] ExeTableX =
    {
        0, 0, 0, 0, -61440, -61440, -61440, -983040, 61440, 61440, 61440, 983040, 0, 0, 0, 0,
    };

    /// <summary>The 16 words of <c>0x80028BD4</c>, read in ALUN_CD.EXE (France) by T0.</summary>
    private static readonly int[] ExeTableY =
    {
        0, -40960, 40960, 0, 0, -40960, 40960, 0, 0, -40960, 40960, 0, 0, -40960, 40960, 0,
    };

    /// <summary>The vectors whose run does not write <c>+0x13C</c> (no clamp to the map): the 37 of T0 (b).</summary>
    private static readonly int[] IdsWithoutClamp =
    {
        12, 14, 15, 22, 27, 29, 30, 33, 37, 41, 44, 45, 48, 49, 51, 56, 58, 60, 66, 71, 78, 85, 101, 102, 126, 127, 135, 140, 154, 167, 171, 174, 176, 180, 186, 192, 194,
    };

    private sealed record Vector(
        int Id, bool Clamped, int ForceX, int ForceY, int PushX, int PushY, int Index, byte ShiftByte, int TableXWord, int TableYWord,
        int ExpectedX, int ExpectedY, int PushLeftX, int PushLeftY);

    private static readonly Lazy<List<Vector>> All = new(Load);

    public static TheoryData<int> WithoutClamp => new(IdsWithoutClamp);

    /// <summary>The ids of the vectors whose shift byte is negative as a signed byte (the low 5 bits are not the byte): 14, 58, 102 and the others of the 37.</summary>
    public static TheoryData<int> NegativeShiftByte => new(IdsWithoutClamp.Where(id => Of(id).ShiftByte >= 128 && (Of(id).ShiftByte & 31) != 0));

    /// <summary>The vectors whose shift is exactly 1: 71, 85, 101.</summary>
    public static TheoryData<int> ShiftOfOne => new(IdsWithoutClamp.Where(id => (sbyte)Of(id).ShiftByte == 1));

    private static Vector Of(int id) => All.Value.Single(vector => vector.Id == id);

    private static List<Vector> Load()
    {
        var path = AnnexFiles.WaterDropAnnex(VectorFile);
        using var document = JsonDocument.Parse(File.ReadAllText(path));
        var list = new List<Vector>();
        foreach (var element in document.RootElement.GetProperty("vectors").EnumerateArray())
        {
            var entity = Convert.ToInt64(element.GetProperty("entity_base").GetString(), 16);
            var reads = new Dictionary<long, long>();
            foreach (var read in element.GetProperty("reads").EnumerateArray())
            {
                reads[read[0].GetInt64()] = read[2].GetInt64();
            }

            var writes = new Dictionary<long, long>();
            foreach (var write in element.GetProperty("writes").EnumerateArray())
            {
                writes[write[0].GetInt64()] = write[2].GetInt64();
            }

            var index = (int)(reads[entity + 0x188] & 0xF);
            var header = reads[0x800E4334]; // the pointer to the header of the map; the shift is the signed byte at +8.
            var shiftByte = (byte)reads[header + 8];
            Assert.Equal(element.GetProperty("shift_byte").GetInt32(), shiftByte);
            list.Add(new Vector(
                element.GetProperty("id").GetInt32(),
                writes.ContainsKey(entity + 0x13C),
                (int)(uint)reads[entity + 0xC4], (int)(uint)reads[entity + 0xC8],
                (int)(uint)reads[entity + 0xCC], (int)(uint)reads[entity + 0xD0],
                index, shiftByte,
                (int)(uint)reads[0x80028B94 + 4 * index], (int)(uint)reads[0x80028BD4 + 4 * index],
                (int)(uint)writes[entity + 0xDC], (int)(uint)writes[entity + 0xE0],
                (int)(uint)writes[entity + 0xCC], (int)(uint)writes[entity + 0xD0]));
        }

        return list;
    }

    // -----------------------------------------------------------------------------------------
    // The vectors themselves: 200, of which 37 without the clamp.
    // -----------------------------------------------------------------------------------------

    [Fact]
    public void TheVectorFile_Has200Vectors_AndExactlyThe37OfT0_DoNotWriteTheClampFlag()
    {
        Assert.Equal(200, All.Value.Count);
        Assert.Equal(IdsWithoutClamp, All.Value.Where(vector => !vector.Clamped).Select(vector => vector.Id).OrderBy(id => id));
        Assert.Equal(37, IdsWithoutClamp.Length);
    }

    // -----------------------------------------------------------------------------------------
    // (f1) the function against the 37 vectors.
    // -----------------------------------------------------------------------------------------

    [Theory]
    [MemberData(nameof(WithoutClamp))]
    public void F1_TheFunction_GivesTheWordsTheBinaryWrites_ForEachOfThe37VectorsWithoutClamp(int id)
    {
        var v = Of(id);

        var result = SlideForce.Compute(v.ForceX, v.ForceY, v.PushX, v.PushY, v.Index, unchecked((sbyte)v.ShiftByte));

        Assert.Equal((v.ExpectedX, v.ExpectedY), (result.AdjustedX, result.AdjustedY));
        Assert.Equal((v.PushLeftX, v.PushLeftY), (result.RemainingPushX, result.RemainingPushY));
        Assert.Equal((0, 0), (result.RemainingPushX, result.RemainingPushY));
    }

    // -----------------------------------------------------------------------------------------
    // (f2) the tables against the executable, word by word.
    // -----------------------------------------------------------------------------------------

    [Fact]
    public void F2_TheTwoTables_AreTheThirtyTwoWordsOfTheExecutable_AndTheWordsTheVectorsRead()
    {
        Assert.Equal(ExeTableX, SlideForce.TableX);
        Assert.Equal(ExeTableY, SlideForce.TableY);

        foreach (var id in IdsWithoutClamp)
        {
            var v = Of(id);
            Assert.True(v.TableXWord == SlideForce.TableX[v.Index], $"vector {id}: the X word read at the index {v.Index}");
            Assert.True(v.TableYWord == SlideForce.TableY[v.Index], $"vector {id}: the Y word read at the index {v.Index}");
        }
    }

    // -----------------------------------------------------------------------------------------
    // (f3) the shift is the signed byte with & 31 and the push is not shifted.
    // -----------------------------------------------------------------------------------------

    [Fact]
    public void F3_AShiftOfOne_HalvesTheWalk_159744_Becomes79872()
    {
        var result = SlideForce.Compute(159744, 0, 0, 0, 0, 1);

        Assert.Equal((79872, 0), (result.AdjustedX, result.AdjustedY));
    }

    [Theory]
    [MemberData(nameof(ShiftOfOne))]
    public void F3_TheVectorsWithAShiftOfOne_HalveTheForceAndTheTable_AndAddThePushWhole(int id)
    {
        var v = Of(id);
        Assert.Equal(1, (sbyte)v.ShiftByte & 31);

        var withoutPush = SlideForce.Compute(v.ForceX, v.ForceY, 0, 0, v.Index, 1);
        var withPush = SlideForce.Compute(v.ForceX, v.ForceY, v.PushX, v.PushY, v.Index, 1);

        Assert.Equal(((v.ForceX + SlideForce.TableX[v.Index]) >> 1, (v.ForceY + SlideForce.TableY[v.Index]) >> 1), (withoutPush.AdjustedX, withoutPush.AdjustedY));
        Assert.Equal((withoutPush.AdjustedX + v.PushX, withoutPush.AdjustedY + v.PushY), (withPush.AdjustedX, withPush.AdjustedY));
        Assert.Equal((v.ExpectedX, v.ExpectedY), (withPush.AdjustedX, withPush.AdjustedY));
        Assert.True(v.PushX != 0 || v.PushY != 0, $"vector {id} carries a push");
    }

    [Theory]
    [MemberData(nameof(NegativeShiftByte))]
    public void F3_ANegativeShiftByte_IsTakenSignedWithAnd31_TheLowFiveBitsOfTheByte(int id)
    {
        var v = Of(id);
        var signed = unchecked((sbyte)v.ShiftByte);
        Assert.True(signed < 0);

        var asTheByte = SlideForce.Compute(v.ForceX, v.ForceY, v.PushX, v.PushY, v.Index, signed);
        var asItsFiveBits = SlideForce.Compute(v.ForceX, v.ForceY, v.PushX, v.PushY, v.Index, (sbyte)(v.ShiftByte & 31));

        Assert.Equal(asItsFiveBits, asTheByte);
        Assert.Equal((v.ExpectedX, v.ExpectedY), (asTheByte.AdjustedX, asTheByte.AdjustedY));
        Assert.NotEqual(0, v.ShiftByte & 31);
    }

    [Fact]
    public void F3_TheSignedByteMinus127_IsAShiftOfOne()
    {
        // 0x81 = -127 as a signed byte; & 31 gives 1.
        var result = SlideForce.Compute(159744, 0, 0, 0, 0, unchecked((sbyte)0x81));

        Assert.Equal(79872, result.AdjustedX);
    }
}
