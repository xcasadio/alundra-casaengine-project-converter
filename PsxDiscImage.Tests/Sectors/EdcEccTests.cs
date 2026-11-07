using PsxDiscImage.Sectors;
using Xunit;

namespace PsxDiscImage.Tests.Sectors;

public class EdcEccTests
{
    private static readonly byte[] Form1Sub = [1, 2, (byte)XaSubmode.Data, 0];
    private static readonly byte[] Form2Sub = [1, 3, (byte)(XaSubmode.Audio | XaSubmode.Form2 | XaSubmode.RealTime), 1];

    // Deterministic content: user data byte i = (i * 7 + 3) & 0xFF, fixed subheader (both copies equal).
    private static byte[] BuildSector(bool form2, int lba = 1000, byte mode = 2)
    {
        var sector = new byte[SectorSizes.Raw];
        sector[0] = 0x00;
        for (int i = 1; i < 11; i++)
        {
            sector[i] = 0xFF;
        }

        sector[11] = 0x00;
        Msf.FromLba(lba).ToBcd(sector.AsSpan(SectorSizes.HeaderMsfOffset, 3));
        sector[SectorSizes.HeaderModeOffset] = mode;
        byte[] sub = form2 ? Form2Sub : Form1Sub;
        sub.CopyTo(sector, SectorSizes.SubHeaderOffset);
        sub.CopyTo(sector, SectorSizes.SubHeaderCopyOffset);
        int length = form2 ? SectorSizes.Form2UserData : SectorSizes.UserData;
        for (int i = 0; i < length; i++)
        {
            sector[SectorSizes.Mode2DataOffset + i] = (byte)((i * 7 + 3) & 0xFF);
        }

        return sector;
    }

    private static byte[] Completed(bool form2, int lba = 1000)
    {
        byte[] sector = BuildSector(form2, lba);
        EdcEcc.Compute(sector);
        return sector;
    }

    private static uint ReadEdc(byte[] sector, int offset) => BitConverter.ToUInt32(sector, offset);

    [Fact]
    public void Form1_Completed_By_Compute_Checks_Good()
    {
        SectorCheck check = EdcEcc.Check(Completed(false));
        Assert.Equal(new SectorCheck(EdcResult.Good, EccResult.Good), check);
    }

    [Fact]
    public void Form2_Completed_By_Compute_Checks_Good_With_No_Ecc()
    {
        SectorCheck check = EdcEcc.Check(Completed(true));
        Assert.Equal(new SectorCheck(EdcResult.Good, EccResult.NotApplicable), check);
    }

    [Fact]
    public void Form1_Edc_Matches_Independent_Python_Vector()
    {
        // Independent value: edc(data) of ai-agent/tasks/psx-disc-image/edc_count.py (a separate Python implementation),
        // over subheader 01 02 08 00 x2 then 2048 bytes (i * 7 + 3) & 0xFF. Command (from the repository root):
        //   python -I <script that loads ai-agent/tasks/psx-disc-image/edc_count.py with importlib.util.spec_from_file_location
        //   and prints hex(edc(bytes([1,2,8,0]*2) + bytes((i*7+3)&0xFF for i in range(2048))))>
        // No external vector exists for the ECC: its external proof is task T5.2 on real discs.
        byte[] sector = Completed(false);
        Assert.Equal(0x6BFFA8C9u, ReadEdc(sector, 2072));
    }

    [Fact]
    public void Form2_Edc_Matches_Independent_Python_Vector()
    {
        // Same method, subheader 01 03 64 01 x2 then 2324 bytes (i * 7 + 3) & 0xFF; Python printed 0xa27919a.
        byte[] sector = Completed(true);
        Assert.Equal(0x0A27919Au, ReadEdc(sector, 2348));
    }

    // Representative positions: sync/header excluded where they are not covered (see the dedicated tests).
    public static TheoryData<int> Form1CoveredPositions() =>
    [
        16, 17, 18, 19, 20, 23, 24, 25, 1000, 2070, 2071,   // subheader and user data
        2072, 2073, 2074, 2075,                              // EDC
        2076, 2077, 2150, 2200, 2247,                        // P parity
        2248, 2249, 2300, 2339, 2351,                        // Q parity
    ];

    [Theory]
    [MemberData(nameof(Form1CoveredPositions))]
    public void Form1_Any_Single_Bit_Flip_Is_Detected(int position)
    {
        foreach (int bit in new[] { 0, 3, 7 })
        {
            byte[] sector = Completed(false);
            sector[position] ^= (byte)(1 << bit);
            SectorCheck check = EdcEcc.Check(sector);
            bool inEdcRange = position is >= 16 and < 2076;
            bool inEccRange = position >= 16;
            // A subheader flip that changes the form or makes the copies differ changes the kind: not checked.
            if (position is >= 16 and < 24)
            {
                Assert.True(
                    check.Edc != EdcResult.Good || check.Ecc != EccResult.Good,
                    $"flip at {position} bit {bit} went unnoticed");
                continue;
            }

            if (inEdcRange)
            {
                Assert.Equal(EdcResult.Bad, check.Edc);
            }
            else
            {
                Assert.Equal(EdcResult.Good, check.Edc); // parity bytes are not covered by the EDC
            }

            Assert.True(inEccRange);
            Assert.Equal(EccResult.Bad, check.Ecc);
        }
    }

    public static TheoryData<int> Form2Positions() =>
    [
        16, 18, 19, 23, 24, 25, 1500, 2346, 2347,   // subheader and user data (copy at 20-23 is not covered by the EDC)
        2348, 2349, 2350, 2351,                      // EDC
    ];

    [Theory]
    [MemberData(nameof(Form2Positions))]
    public void Form2_Any_Single_Bit_Flip_Is_Detected(int position)
    {
        foreach (int bit in new[] { 0, 5, 7 })
        {
            byte[] sector = Completed(true);
            sector[position] ^= (byte)(1 << bit);
            SectorCheck check = EdcEcc.Check(sector);
            if (position is >= 16 and < 24)
            {
                // Either the copies now differ (not checked) or the EDC (which covers the first copy) fails.
                Assert.True(check.Edc != EdcResult.Good, $"flip at {position} bit {bit} went unnoticed");
                continue;
            }

            Assert.Equal(EdcResult.Bad, check.Edc);
            Assert.Equal(EccResult.NotApplicable, check.Ecc);
        }
    }

    [Fact]
    public void Form1_Flip_In_User_Data_Is_Detected_By_Both_Edc_And_Ecc()
    {
        byte[] sector = Completed(false);
        sector[500] ^= 0x10;
        Assert.Equal(new SectorCheck(EdcResult.Bad, EccResult.Bad), EdcEcc.Check(sector));
    }

    [Fact]
    public void Form2_With_Zero_Edc_Is_Absent_Not_Bad()
    {
        byte[] sector = BuildSector(true);
        Assert.Equal(new SectorCheck(EdcResult.Absent, EccResult.NotApplicable), EdcEcc.Check(sector));
    }

    [Fact]
    public void Form1_With_Zero_Edc_Is_Bad()
    {
        byte[] sector = Completed(false);
        sector.AsSpan(2072, 4).Clear();
        Assert.Equal(EdcResult.Bad, EdcEcc.Check(sector).Edc);
    }

    [Fact]
    public void Mode1_Is_Not_Checked()
    {
        byte[] sector = BuildSector(false, mode: 1);
        Assert.Equal(new SectorCheck(EdcResult.NotChecked, EccResult.NotChecked), EdcEcc.Check(sector));
        Assert.Throws<ArgumentException>(() => EdcEcc.Compute(sector));
    }

    [Fact]
    public void Undetermined_Form_Is_Not_Checked()
    {
        byte[] sector = Completed(false);
        sector[SectorSizes.SubHeaderCopyOffset + 1] ^= 1;
        Assert.Equal(SectorKind.Mode2FormUndetermined, RawSector.Classify(sector, 1000).Kind);
        Assert.Equal(new SectorCheck(EdcResult.NotChecked, EccResult.NotChecked), EdcEcc.Check(sector));
        Assert.Throws<ArgumentException>(() => EdcEcc.Compute(sector));
    }

    [Fact]
    public void NoSync_And_UnknownMode_Are_Not_Checked()
    {
        var audio = new byte[SectorSizes.Raw];
        new Random(7).NextBytes(audio);
        audio[0] = 0x55;
        Assert.Equal(new SectorCheck(EdcResult.NotChecked, EccResult.NotChecked), EdcEcc.Check(audio));

        byte[] unknown = BuildSector(false, mode: 3);
        Assert.Equal(new SectorCheck(EdcResult.NotChecked, EccResult.NotChecked), EdcEcc.Check(unknown));
    }

    [Fact]
    public void Ecc_Ignores_The_Header_Address_But_Edc_Covers_The_Subheader()
    {
        byte[] a = Completed(false, lba: 1000);
        byte[] b = Completed(false, lba: 54321);
        Assert.NotEqual(a.AsSpan(12, 3).ToArray(), b.AsSpan(12, 3).ToArray());
        Assert.True(a.AsSpan(2072).SequenceEqual(b.AsSpan(2072)), "EDC and parity must not depend on the address");

        // Changing the address after completion keeps the ECC good.
        Msf.FromLba(77).ToBcd(a.AsSpan(SectorSizes.HeaderMsfOffset, 3));
        Assert.Equal(new SectorCheck(EdcResult.Good, EccResult.Good), EdcEcc.Check(a));

        // The EDC does cover the subheader: changing the file number in both copies breaks the EDC, and the ECC too
        // (it covers the subheader as well).
        byte[] c = Completed(false);
        c[SectorSizes.SubHeaderOffset] ^= 0x40;
        c[SectorSizes.SubHeaderCopyOffset] ^= 0x40;
        Assert.Equal(SectorKind.Mode2Form1, RawSector.Classify(c, 1000).Kind);
        Assert.Equal(EdcResult.Bad, EdcEcc.Check(c).Edc);
    }

    [Fact]
    public void Compute_Restores_Header_And_Is_Idempotent()
    {
        byte[] sector = BuildSector(false, lba: 4321);
        byte[] header = sector.AsSpan(12, 4).ToArray();
        EdcEcc.Compute(sector);
        Assert.True(header.AsSpan().SequenceEqual(sector.AsSpan(12, 4)));
        byte[] again = (byte[])sector.Clone();
        EdcEcc.Compute(again);
        Assert.True(sector.AsSpan().SequenceEqual(again));
    }

    [Fact]
    public void Short_Span_Is_Rejected()
    {
        Assert.Throws<ArgumentException>(() => EdcEcc.Check(new byte[2048]));
    }
}
