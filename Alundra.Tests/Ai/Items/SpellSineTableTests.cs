#nullable enable
using System;
using System.IO;
using System.Linq;
using System.Text.Json;
using Xunit;
using Alundra.Ai.Items;
using Alundra.Tests.Support;

namespace Alundra.Tests.Ai.Items;

/// <summary>
/// E20.h4e2 T1, phase A1, test (t1) (docs/plan-e20-heros.md section 1.31.8, D-H4E2-2): the two 256-entry tables of the tomes (<see cref="SpellSineTable"/>) against the executable, word for word. The executable is read by <c>e20-h4e2/t1/dump_tables.py</c> (the two tables of <c>ALUN_CD.EXE</c> (France) at
/// <c>0x800204F0</c> and <c>0x800206F0</c>, 256 signed halfwords each, with the SHA1 of the file), which wrote <c>tables_exe.json</c>; the 32 entries C65 reads are also read back from the words the vectors of the oracle read.
/// </summary>
public sealed class SpellSineTableTests
{
    private static (short[] Sin, short[] Cos) Executable()
    {
        using var document = JsonDocument.Parse(File.ReadAllText(AnnexFiles.WindTome2Annex("t1/tables_exe.json")));
        var root = document.RootElement;
        Assert.Equal("a705f8dab665645af5dfaf8fb348c7926b5caa58", root.GetProperty("exe_sha1").GetString()); // ALUN_CD.EXE (France).
        return (root.GetProperty("sin").EnumerateArray().Select(e => e.GetInt16()).ToArray(), root.GetProperty("cos").EnumerateArray().Select(e => e.GetInt16()).ToArray());
    }

    [Fact]
    public void T1_TheSineTable_IsTheExecutables_256Words()
    {
        var (sin, _) = Executable();

        Assert.Equal(256, SpellSineTable.Sin.Length);
        Assert.Equal(sin, SpellSineTable.Sin);
        Assert.NotEqual(0, SpellSineTable.Sin[64]); // not a table of zeros: the quarter turn is 256.
    }

    [Fact]
    public void T1_TheCosineTable_IsTheExecutables_256Words_AndIsTheSineAQuarterTurnOn()
    {
        var (sin, cos) = Executable();

        Assert.Equal(256, SpellSineTable.Cos.Length);
        Assert.Equal(cos, SpellSineTable.Cos);
        for (var i = 0; i < 256; i++)
        {
            Assert.Equal(sin[(i + 64) & 255], cos[i]);
            Assert.Equal(SpellSineTable.Sin[(i + 64) & 255], SpellSineTable.Cos[i]);
        }
    }

    [Fact]
    public void T1_TheTablesAreTruncatedTowardsZero_NotRounded_AndNotComputedAtRun()
    {
        // 256 sin(2 pi i / 256) truncated: the executable's values (the table is a literal, the result must not depend on the platform's Math.Sin).
        for (var i = 0; i < 256; i++)
        {
            Assert.Equal((short)Math.Truncate(256 * Math.Sin(2 * Math.PI * i / 256)), SpellSineTable.Sin[i]);
        }

        Assert.Equal(new short[] { 0, 6, 12, 18, 25, 31, 37, 43, 49 }, SpellSineTable.Sin.Take(9).ToArray());
        Assert.Equal(256, SpellSineTable.Sin[64]);
        Assert.Equal(-256, SpellSineTable.Sin[192]);
        Assert.Equal(0, SpellSineTable.Sin[128]);
    }

    [Fact]
    public void T1_TheThirtyTwoEntriesC65Reads_AreTheMultiplesOfEight_AndTheOracleReadsTheSameWords()
    {
        short[] cos = { 256, 251, 236, 212, 181, 142, 97, 49, 0, -49, -97, -142, -181, -212, -236, -251, -256, -251, -236, -212, -181, -142, -97, -49, 0, 49, 97, 142, 181, 212, 236, 251 };
        short[] sin = { 0, 49, 97, 142, 181, 212, 236, 251, 256, 251, 236, 212, 181, 142, 97, 49, 0, -49, -97, -142, -181, -212, -236, -251, -256, -251, -236, -212, -181, -142, -97, -49 };
        Assert.Equal(cos, Enumerable.Range(0, 32).Select(i => SpellSineTable.Cos[8 * i]).ToArray());
        Assert.Equal(sin, Enumerable.Range(0, 32).Select(i => SpellSineTable.Sin[8 * i]).ToArray());

        // The words the real code read in the 3 440 vectors: every one is the entry of the table (the sine at 0x800204F0, the cosine at 0x800206F0, two bytes each).
        var sineReads = 0;
        var cosineReads = 0;
        foreach (var v in WindTome2Vectors.Tornado())
        {
            foreach (var (address, read) in v.Reads)
            {
                if (address >= WindTome2Vectors.SineTable && address < WindTome2Vectors.SineTable + 512)
                {
                    Assert.Equal((2, 0), (read.Size, (int)((address - WindTome2Vectors.SineTable) & 1)));
                    Assert.Equal(SpellSineTable.Sin[(address - WindTome2Vectors.SineTable) / 2], unchecked((short)(ushort)read.Value));
                    sineReads++;
                }
                else if (address >= WindTome2Vectors.CosineTable && address < WindTome2Vectors.CosineTable + 512)
                {
                    Assert.Equal((2, 0), (read.Size, (int)((address - WindTome2Vectors.CosineTable) & 1)));
                    Assert.Equal(SpellSineTable.Cos[(address - WindTome2Vectors.CosineTable) / 2], unchecked((short)(ushort)read.Value));
                    cosineReads++;
                }
            }
        }

        Assert.Equal(1739 + 48, sineReads); // one read per pushed candidate, the vectors without an attack included.
        Assert.Equal(sineReads, cosineReads);
    }
}
