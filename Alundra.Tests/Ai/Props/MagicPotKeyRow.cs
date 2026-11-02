#nullable enable
using System;
using System.Collections.Generic;
using System.Globalization;
using System.IO;
using System.Linq;
using System.Text.RegularExpressions;
using Alundra.Tests.Support;

namespace Alundra.Tests.Ai.Props;

/// <summary>
/// E20.h3d T1 (docs/plan-e20-heros.md section 1.30.4b): one printed row of a key of the oracle of the magic pot (<c>walk_a</c>, <c>walk_early135</c>, <c>walk_nowake</c>, <c>m144_full_hold25</c>, the seeded copies under <c>docs/plan-e20-annexe/e20-h3e/h3e0b/keys/h3d/</c>),
/// and the reader of the file. The columns are the hero's animation asked, position, <c>ForceZ</c>, ground flag and support (zero or a pointer), the pot's animation asked, Z and <c>ForceZ</c>, the pad of the tick, and what the journal of the tick holds (the sounds and the effects).
/// The reader refuses a hole: the rows of a key are one per tick.
/// </summary>
internal sealed record MagicPotKeyRow(int Tick, uint Hold, uint HeroAnimation, string X, string Y, string Z, int HeroForceZ, int Ground, bool Supported, uint PotAnimation, string PotZ, int PotForceZ, int[] Sounds, int[] Effects)
{
    private static readonly Regex Line = new(
        @"^\s*t\s*(\d+) hold=0x([0-9a-f]+) H ta=0x([0-9a-f]+) x=(-?[\d.]+) y=(-?[\d.]+) z=(-?[\d.]+) fz=(-?\d+) gnd=(\d) sup=0x([0-9a-f]+) \| P ta=(\d+) z=(-?[\d.]+) fz=(-?\d+)(?: cnt=\d+)?\s*(.*)$",
        RegexOptions.Compiled);

    private static readonly Regex Sound = new(@"\('sound', (\d+)\)", RegexOptions.Compiled);

    private static readonly Regex Effect = new(@"\('effect_3BDD8', \[\d+, (\d+)\]\)", RegexOptions.Compiled);

    /// <summary>The rows of the key at <paramref name="annexPath"/> (under <c>docs/plan-e20-annexe/</c>), by tick; the ticks are consecutive.</summary>
    internal static SortedDictionary<int, MagicPotKeyRow> Read(string annexPath)
    {
        var rows = new SortedDictionary<int, MagicPotKeyRow>();
        foreach (var text in File.ReadAllLines(AnnexFiles.WaterDropAnnex(annexPath)))
        {
            var m = Line.Match(text);
            if (!m.Success)
            {
                continue;
            }

            var tail = m.Groups[13].Value;
            var row = new MagicPotKeyRow(
                int.Parse(m.Groups[1].Value, CultureInfo.InvariantCulture),
                Convert.ToUInt32(m.Groups[2].Value, 16),
                Convert.ToUInt32(m.Groups[3].Value, 16),
                m.Groups[4].Value,
                m.Groups[5].Value,
                m.Groups[6].Value,
                int.Parse(m.Groups[7].Value, CultureInfo.InvariantCulture),
                int.Parse(m.Groups[8].Value, CultureInfo.InvariantCulture),
                Convert.ToUInt32(m.Groups[9].Value, 16) != 0,
                uint.Parse(m.Groups[10].Value, CultureInfo.InvariantCulture),
                m.Groups[11].Value,
                int.Parse(m.Groups[12].Value, CultureInfo.InvariantCulture),
                Sound.Matches(tail).Select(s => int.Parse(s.Groups[1].Value, CultureInfo.InvariantCulture)).ToArray(),
                Effect.Matches(tail).Select(s => int.Parse(s.Groups[1].Value, CultureInfo.InvariantCulture)).ToArray());
            rows.Add(row.Tick, row);
        }

        if (rows.Count == 0)
        {
            throw new InvalidOperationException($"the key {annexPath} holds no row");
        }

        var first = rows.Keys.First();
        for (var t = first; t < first + rows.Count; t++)
        {
            if (!rows.ContainsKey(t))
            {
                throw new InvalidOperationException($"the key {annexPath} has no row for the tick {t}");
            }
        }

        return rows;
    }

    /// <summary>
    /// The printed form of a raw 16.16 word, the way the oracle prints it (<c>'%.4f' % (raw / 65536)</c>): the exact value rounded half to even, the sign kept on a rounded zero. A decimal holds a 16.16 word exactly,
    /// so a tie (15.90625 to four places) rounds as the oracle's does.
    /// </summary>
    internal static string Print(int raw, int places)
    {
        var value = raw / 65536m;
        var rounded = Math.Round(Math.Abs(value), places, MidpointRounding.ToEven);
        return (value < 0 ? "-" : string.Empty) + rounded.ToString("F" + places.ToString(CultureInfo.InvariantCulture), CultureInfo.InvariantCulture);
    }

    /// <summary>The Z the key prints for a DLL word: the DLL's Z is the binary's minus one raw unit (ADR-0026), the only tolerance of these tests.</summary>
    internal static string PrintZ(int dllRaw) => Print(unchecked(dllRaw + 1), 4);

    /// <summary>The columns of this row that the sample of the DLL does not equal, one line each (empty when the row is followed).</summary>
    internal List<string> Differences(MagicPotSample s, bool compareSounds)
    {
        var list = new List<string>();

        void Check(string what, object expected, object actual)
        {
            if (!Equals(expected, actual))
            {
                list.Add($"t{Tick} {what}: key {expected}, test {actual}");
            }
        }

        Check("hero animation asked", HeroAnimation, s.HeroAnimation);
        Check("hero x", X, Print(s.HeroX, 3));
        Check("hero y", Y, Print(s.HeroY, 3));
        Check("hero z", Z, PrintZ(s.HeroZ));
        Check("hero ForceZ", HeroForceZ, s.HeroForceZ);
        Check("hero ground flag", Ground, s.HeroGround);
        Check("hero supported", Supported, s.Support != MagicPotSupport.None);
        if (Supported)
        {
            // the pointer of the key is the pot's: the support is the logic entity of the pot, nothing else.
            Check("hero support is the pot", MagicPotSupport.Pot, s.Support);
        }

        Check("pot animation asked", PotAnimation, s.PotAnimation);
        Check("pot z", PotZ, PrintZ(s.PotZ));
        Check("pot ForceZ", PotForceZ, s.PotForceZ);
        if (compareSounds)
        {
            Check("sounds of the pot (31, 86)", string.Join(",", Sounds.Where(MagicPotSample.PotSounds.Contains)), string.Join(",", s.Sounds.Where(MagicPotSample.PotSounds.Contains)));
        }

        return list;
    }
}
