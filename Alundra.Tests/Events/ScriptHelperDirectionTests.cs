#nullable enable
using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Text.Json;
using Xunit;
using Alundra.Events;

namespace Alundra.Tests.Events;

/// <summary>
/// E20.h4e2a T1 (docs/plan-e20-heros.md section 1.31.7a, D-H4E2A-1): <see cref="ScriptHelper.GetDirectionToTarget"/> against the 39 277 vectors of the routine <c>0x8002E814</c> of
/// <c>ALUN_CD.EXE</c> (the real code replayed in the MIPS interpreter of the annex of h4e2, <c>docs/plan-e20-annexe/e20-h4e2a/run1/vec_dirto_8002E814.json</c>, SHA-1 56b459593012fbc91d8ba2ebed6e2e0aed39477c).
/// Compared in unsigned arithmetic after the signs, so a component of <see cref="int.MinValue"/> (a difference of 32 768 px) gives the direction of the binary and never throws.
/// </summary>
public sealed class ScriptHelperDirectionTests
{
    private const string VectorsRelative = "docs/plan-e20-annexe/e20-h4e2a/run1/vec_dirto_8002E814.json";

    private static IReadOnlyList<(int X, int Y, uint Direction)> Vectors()
    {
        var directory = new DirectoryInfo(AppContext.BaseDirectory);
        while (directory is not null)
        {
            var candidate = Path.Combine(directory.FullName, VectorsRelative);
            if (File.Exists(candidate))
            {
                using var document = JsonDocument.Parse(File.ReadAllText(candidate));
                return document.RootElement.GetProperty("rows").EnumerateArray()
                    .Select(r => (r[0].GetInt32(), r[1].GetInt32(), (uint)r[2].GetInt32())).ToList();
            }

            directory = directory.Parent;
        }

        throw new FileNotFoundException(VectorsRelative);
    }

    private static string Check(IEnumerable<(int X, int Y, uint Direction)> vectors, out int count)
    {
        var wrong = new List<string>();
        var total = 0;
        foreach (var (x, y, direction) in vectors)
        {
            total++;
            string? got;
            try
            {
                got = ScriptHelper.GetDirectionToTarget(x, y).ToString();
            }
            catch (Exception exception)
            {
                got = exception.GetType().Name;
            }

            if (got != direction.ToString())
            {
                wrong.Add($"({x}, {y}) binary {direction} port {got}");
            }
        }

        count = wrong.Count;
        return $"{wrong.Count} mismatches out of {total}: " + string.Join("; ", wrong.Take(20));
    }

    [Fact]
    public void GetDirectionToTarget_EqualsTheBinarysRoutine_OnEveryVector()
    {
        var message = Check(Vectors(), out var count);
        Assert.True(count == 0, message);
    }

    [Fact]
    public void GetDirectionToTarget_WitnessWithoutIntMinValue_EqualsTheBinarysRoutine()
    {
        var witness = Vectors().Where(v => v.X != int.MinValue && v.Y != int.MinValue).ToList();
        Assert.Equal(37046, witness.Count);
        var message = Check(witness, out var count);
        Assert.True(count == 0, message);
    }

    [Theory]
    [InlineData(int.MinValue, 0, 8u)]
    [InlineData(0, int.MinValue, 16u)]
    [InlineData(int.MinValue, int.MinValue, 12u)]
    [InlineData(int.MinValue, 1, 8u)]
    [InlineData(1, int.MinValue, 16u)]
    [InlineData(int.MinValue, -1, 8u)]
    [InlineData(-1, int.MinValue, 16u)]
    [InlineData(int.MinValue, int.MaxValue, 4u)]
    [InlineData(int.MaxValue, int.MinValue, 20u)]
    public void GetDirectionToTarget_AtIntMinValue_GivesTheBinarysDirection(int x, int y, uint expected)
    {
        Assert.Equal(expected, ScriptHelper.GetDirectionToTarget(x, y));
    }
}
