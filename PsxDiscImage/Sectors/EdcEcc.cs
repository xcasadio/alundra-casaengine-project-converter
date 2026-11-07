namespace PsxDiscImage.Sectors;

/// <summary>Outcome of the EDC check of one raw sector.</summary>
public enum EdcResult
{
    /// <summary>The sector kind has no EDC check here (Mode 1, undetermined form, no sync, unknown mode).</summary>
    NotChecked,

    /// <summary>The stored EDC equals the computed one.</summary>
    Good,

    /// <summary>The stored EDC differs from the computed one.</summary>
    Bad,

    /// <summary>A Form 2 sector whose stored EDC is zero (left unset by old Sony mastering tools): not an error.</summary>
    Absent,
}

/// <summary>Outcome of the ECC (P and Q parity) check of one raw sector.</summary>
public enum EccResult
{
    /// <summary>The sector kind has no ECC check here (Mode 1, undetermined form, no sync, unknown mode).</summary>
    NotChecked,

    /// <summary>The stored P and Q parity equal the computed ones.</summary>
    Good,

    /// <summary>The stored P or Q parity differs from the computed one.</summary>
    Bad,

    /// <summary>Mode 2 Form 2 sectors carry no ECC.</summary>
    NotApplicable,
}

/// <summary>Result of <see cref="EdcEcc.Check"/>.</summary>
public readonly record struct SectorCheck(EdcResult Edc, EccResult Ecc);

/// <summary>
/// EDC and ECC (P/Q parity) of Mode 2 raw sectors (2352 bytes): computation and check, no correction. Allocation free
/// on the heap; tables are built once. Mode 1 sectors are not handled (no external proof exists for them here).
/// Sources: ECMA-130 (https://ecma-international.org/wp-content/uploads/ECMA-130_2nd_edition_june_1996.pdf);
/// algorithm adapted from iec-60908b <c>edcecc.c</c> and <c>tables.c</c> by Nicolas "Pixel" Noble (MIT), see
/// THIRD-PARTY-NOTICES.md. The tables are generated at start-up instead of copied.
/// </summary>
public static class EdcEcc
{
    private const uint EdcPolynomialReflected = 0xD8018001; // 0x8001801b, bit-reversed
    private const int GaloisPolynomial = 0x11D;

    private const int Form1EdcOffset = SectorSizes.SubHeaderOffset + 8 + SectorSizes.UserData; // 2072
    private const int Form2EdcOffset = SectorSizes.SubHeaderOffset + 8 + SectorSizes.Form2UserData; // 2348
    private const int ParityOffset = Form1EdcOffset + 4; // 2076: start of P, then Q
    private const int EccBase = SectorSizes.SyncLength; // ECC covers bytes 12..2075, parity follows
    private const int PLines = 86;
    private const int QLines = 52;

    private static readonly uint[] CrcTable = BuildCrcTable();
    private static readonly byte[] Mul2Table = BuildMul2Table();
    private static readonly byte[] Div3Table = BuildDiv3Table();

    /// <summary>
    /// Checks the EDC (Mode 2 Form 1 and Form 2) and the ECC (Mode 2 Form 1) of a raw sector. Sectors of any other
    /// kind are "not checked"; the header MSF is not examined.
    /// </summary>
    /// <exception cref="ArgumentException">The span is shorter than 2352 bytes.</exception>
    public static SectorCheck Check(ReadOnlySpan<byte> sector)
    {
        SectorKind kind = RawSector.Classify(sector, 0).Kind;
        switch (kind)
        {
            case SectorKind.Mode2Form1:
                EdcResult edc = StoredEdc(sector, Form1EdcOffset) == ComputeEdc(sector, Form1EdcOffset)
                    ? EdcResult.Good : EdcResult.Bad;
                return new SectorCheck(edc, EccMatches(sector) ? EccResult.Good : EccResult.Bad);
            case SectorKind.Mode2Form2:
                uint stored = StoredEdc(sector, Form2EdcOffset);
                EdcResult form2Edc = stored == 0 ? EdcResult.Absent
                    : stored == ComputeEdc(sector, Form2EdcOffset) ? EdcResult.Good : EdcResult.Bad;
                return new SectorCheck(form2Edc, EccResult.NotApplicable);
            default:
                return new SectorCheck(EdcResult.NotChecked, EccResult.NotChecked);
        }
    }

    /// <summary>
    /// Fills in place the EDC of a Mode 2 sector (Form 1 and Form 2) and, for Form 1, its P and Q parity. The sector
    /// must already carry sync, mode 2 and two equal subheader copies; the form comes from the Form 2 bit.
    /// </summary>
    /// <exception cref="ArgumentException">The span is shorter than 2352 bytes, or not a Mode 2 Form 1 / Form 2 sector.</exception>
    public static void Compute(Span<byte> sector)
    {
        SectorKind kind = RawSector.Classify(sector, 0).Kind;
        if (kind == SectorKind.Mode2Form2)
        {
            WriteEdc(sector, Form2EdcOffset);
        }
        else if (kind == SectorKind.Mode2Form1)
        {
            WriteEdc(sector, Form1EdcOffset);
            ComputeParity(sector);
        }
        else
        {
            throw new ArgumentException($"Only Mode 2 Form 1 and Form 2 sectors are supported, got {kind}.", nameof(sector));
        }
    }

    private static uint StoredEdc(ReadOnlySpan<byte> sector, int offset) =>
        (uint)(sector[offset] | (sector[offset + 1] << 8) | (sector[offset + 2] << 16) | (sector[offset + 3] << 24));

    private static uint ComputeEdc(ReadOnlySpan<byte> sector, int edcOffset)
    {
        uint edc = 0;
        for (int i = SectorSizes.SubHeaderOffset; i < edcOffset; i++)
        {
            edc = CrcTable[(edc ^ sector[i]) & 0xFF] ^ (edc >> 8);
        }

        return edc;
    }

    private static void WriteEdc(Span<byte> sector, int offset)
    {
        uint edc = ComputeEdc(sector, offset);
        sector[offset] = (byte)edc;
        sector[offset + 1] = (byte)(edc >> 8);
        sector[offset + 2] = (byte)(edc >> 16);
        sector[offset + 3] = (byte)(edc >> 24);
    }

    private static bool EccMatches(ReadOnlySpan<byte> sector)
    {
        Span<byte> copy = stackalloc byte[SectorSizes.Raw];
        sector.Slice(0, SectorSizes.Raw).CopyTo(copy);
        ComputeParity(copy);
        return copy.Slice(ParityOffset).SequenceEqual(sector.Slice(ParityOffset, SectorSizes.Raw - ParityOffset));
    }

    // The Mode 2 Form 1 ECC is computed with the four header bytes (MSF and mode) taken as zero; they are
    // zeroed for the computation and restored afterwards (edcecc.c, lines 75-84 and 255-259).
    private static void ComputeParity(Span<byte> sector)
    {
        Span<byte> header = stackalloc byte[4];
        sector.Slice(EccBase, 4).CopyTo(header);
        sector.Slice(EccBase, 4).Clear();

        Span<byte> data = sector.Slice(EccBase);

        // P: 86 columns of 24 bytes with stride 86; parity bytes at 24*86 + i and 25*86 + i.
        for (int i = 0; i < PLines; i++)
        {
            ushort ecc = 0;
            for (int j = 0; j < 24; j++)
            {
                ecc = Step(ecc, data[PLines * j + i]);
            }

            Finish(ecc, out byte low, out byte high);
            data[24 * PLines + i] = low;
            data[25 * PLines + i] = high;
        }

        // Q: 52 diagonals of 43 bytes, covering the data and P; parity bytes at 43*26*2 + i and 44*26*2 + i.
        for (int i = 0; i < QLines; i++)
        {
            ushort ecc = 0;
            for (int j = 0; j < 43; j++)
            {
                int l = ((44 * j + 43 * (i / 2)) % 1118) * 2 + (i & 1);
                ecc = Step(ecc, data[l]);
            }

            Finish(ecc, out byte low, out byte high);
            data[43 * 26 * 2 + i] = low;
            data[44 * 26 * 2 + i] = high;
        }

        header.CopyTo(sector.Slice(EccBase, 4));
    }

    private static ushort Step(ushort ecc, byte coeff) =>
        (ushort)(Mul2Table[(ecc & 0xFF) ^ coeff] | ((ecc & 0xFF00) ^ (coeff << 8)));

    private static void Finish(ushort ecc, out byte low, out byte high)
    {
        byte h = (byte)(ecc >> 8);
        byte l = Div3Table[Mul2Table[ecc & 0xFF] ^ h];
        low = l;
        high = (byte)(h ^ l);
    }

    private static uint[] BuildCrcTable()
    {
        var table = new uint[256];
        for (uint i = 0; i < 256; i++)
        {
            uint c = i;
            for (int bit = 0; bit < 8; bit++)
            {
                c = (c & 1) != 0 ? (c >> 1) ^ EdcPolynomialReflected : c >> 1;
            }

            table[i] = c;
        }

        return table;
    }

    private static byte[] BuildMul2Table()
    {
        var table = new byte[256];
        for (int x = 0; x < 256; x++)
        {
            int v = x << 1;
            table[x] = (byte)((v & 0x100) != 0 ? v ^ GaloisPolynomial : v);
        }

        return table;
    }

    // Division by 3 in GF(2^8) is the inverse of x -> 3x = 2x xor x.
    private static byte[] BuildDiv3Table()
    {
        var table = new byte[256];
        for (int x = 0; x < 256; x++)
        {
            table[Mul2Table[x] ^ x] = (byte)x;
        }

        return table;
    }
}
