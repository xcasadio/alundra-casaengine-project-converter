using System.Linq;
using Alundra.Events;

namespace Alundra.Tests.Arcs;

internal static class ShipIntroPrograms
{
    internal const int ProgressionStart = 688;

    internal static void WriteProgressionBody(int[] codes)
    {
        int[] gate =
        [
            0x00,
            0x33, 93, 3, 94, 3, 95, 3, 96, 3, 0x4B,
            0x33, 97, 3, 98, 3, 99, 3, 100, 3, 0x4B,
            0x33, 101, 3, 101, 3, 101, 3, 101, 3, 0x4B,
            0x05, 102, 3, 0xFF,
        ];
        gate.CopyTo(codes, ProgressionStart);
    }

    // Opcode fixtures from docs/intro-programs-389.txt; unrelated entries are test sentinels.
    internal static EventProgramDocument Create(int map, bool includeAmbientBody = false)
    {
        var codes = Enumerable.Repeat(0xFF, 1676).ToArray();
        int[] mapIntro =
        [
            0x30, 92, 3, 98, 0, 0x38, 17, 0, 183, 1, 0x38, 55, 0, 187, 1, 0x67, 6, 0x10,
            0x64, 128, 36, 3, 104, 3, 0, 0, 0x00,
            0x64, 128, 188, 1, 152, 3, 80, 0,
            0x37, 60, 0x37, 60, 0x37, 60, 0x37, 60, 0x37, 60, 0x37, 60, 0x00, 0x00,
            0x8B, 6, 10, 0, 0, 64, 0, 48, 0, 0x37, 60, 0x37, 60, 0x37, 60, 0x00,
            0x05, 232, 131, 0x67, 11, 0x00,
            0x2D, 7, 0x37, 60, 0x37, 60, 0x00,
            0x2D, 8, 0x37, 60, 0x37, 60, 0x00,
            0x2D, 9, 0x37, 60, 0x37, 60, 0x00, 0x00, 0x00, 0x36, 92, 3, 0x11, 0xFF,
        ];
        mapIntro.CopyTo(codes, 300);
        WriteProgressionBody(codes);
        codes[400] = codes[401] = 0x00;
        codes[132] = codes[228] = 0x17; // A:133 and A:138 both clear gravity before End.

        new[]
        {
            0xAC, 128, 0, 0, 0xBD, 46, 1, 0x31, 92, 3, 26, 0, 0x64, 128, 79, 2, 72, 2, 246, 1,
            0x62, 128, 0, 64, 0x63, 128, 0, 1, 0x1A, 12, 0x2D, 7, 0x00, 0x05, 200, 0, 0x1A, 10, 0xFF,
        }.CopyTo(codes, 136);
        new[]
        {
            0xAC, 128, 0, 0, 0x31, 92, 3, 26, 0, 0x64, 128, 88, 1, 72, 2, 102, 1, 0x62, 128, 0, 64,
            0x63, 128, 0, 1, 0x1A, 12, 0x00, 0x00, 0x00, 0x1A, 10, 0xFF,
        }.CopyTo(codes, 176);
        new[] { 0xAC, 128, 0, 0, 0x1A, 10, 0xFF }.CopyTo(codes, 212);
        new[] { 0xAC, 128, 0, 0, 0x1A, 10, 0xFF }.CopyTo(codes, 220);

        new[] { 0x1A, 0, 0x31, 92, 3, 15, 0, 0x64, 128, 52, 2, 120, 1, 160, 0, 0x1A, 1, 0xFF }.CopyTo(codes, 232);
        new[] { 0x1A, 0, 0x31, 92, 3, 15, 0, 0x64, 128, 212, 1, 64, 3, 128, 0, 0x09, 0, 0xFF }.CopyTo(codes, 252);
        new[] { 0x1A, 1, 0xFF }.CopyTo(codes, 272);
        new[] { 0x1A, 1, 0xFF }.CopyTo(codes, 276);
        new[] { 0x1A, 5, 0x31, 92, 3, 7, 0, 0x2E, 128, 0xFF }.CopyTo(codes, 280);
        new[] { 0x1A, 9, 0xFF }.CopyTo(codes, 292);
        new[] { 0x1A, 9, 0xFF }.CopyTo(codes, 296);

        new[] { 0x00, 0x1E, 180, 0, 0x0A, 0x49, 0xFF }.CopyTo(codes, 1504);
        new[] { 0x00, 0x1E, 192, 0, 0x0A, 0x49, 0xFF }.CopyTo(codes, 1512);
        new[] { 0x27, 0x0D, 133, 0, 0x05, 94, 3, 0xFF }.CopyTo(codes, 1660);
        new[] { 0x27, 0x0D, 155, 0, 0x05, 96, 3, 0xFF }.CopyTo(codes, 1668);

        int[] blockZone =
        [
            0x00, 0x3B, 15, 21, 32, 40, 25, 30, 0x03, 8, 0, 0x02, 43, 0, 0x00, 0x00,
            0x30, 5, 128, 240, 255, 0x55, 17, 37, 1, 0, 0x55, 18, 37, 1, 0, 0x00,
            0x54, 17, 38, 1, 0, 0x54, 18, 38, 1, 0, 0x54, 19, 38, 1, 0, 0x05, 5, 128, 0x49,
            0x00, 0x00, 0x00, 0x31, 5, 128, 202, 255, 0x54, 17, 37, 1, 0, 0x54, 18, 37, 1, 0,
            0x00, 0x55, 17, 38, 1, 0, 0x55, 18, 38, 1, 0, 0x55, 19, 38, 1, 0, 0x06, 5, 128, 0x49,
            0x00, 0x00, 0x00, 0x00, 0xFF,
        ];
        blockZone.CopyTo(codes, 772);

        new[]
        {
            0xBD, 44, 1, 0x37, 120, 0x00, 0xBD, 44, 1, 0x37, 10, 0x00, 0xBD, 44, 1, 0x37, 240, 0x00,
            0xBD, 44, 1, 0x37, 120, 0x00, 0xBD, 44, 1, 0x37, 120, 0x00, 0xBD, 44, 1, 0x37, 50, 0x00,
            0xBD, 44, 1, 0x37, 120, 0x00, 0x49, 0x00, 0x00, 0x00, 0x00, 0xFF,
        }.CopyTo(codes, 724);

        new[]
        {
            0x30, 92, 3, 67, 0, 0x09, 8, 0xBD, 45, 1, 0x00, 0x1B, 128, 3, 0x07, 128, 0, 51, 0, 59, 32, 32,
            0x04, 244, 255, 0x00, 0x1A, 11, 0x62, 128, 0, 64, 0x63, 128, 0, 1, 0x1B, 0, 0, 0x00,
            0x37, 60, 0x00, 0x00, 0x1B, 127, 255, 0x07, 128, 0, 51, 0, 59, 30, 30, 0x04, 244, 255,
            0x00, 0x1B, 0, 0, 0xBD, 45, 1, 0x1A, 12, 0xFF,
        }.CopyTo(codes, 868);
        new[]
        {
            0x30, 92, 3, 67, 0, 0x09, 24, 0xBD, 45, 1, 0x00, 0x1B, 128, 3, 0x07, 128, 0, 51, 0, 59, 23, 23,
            0x04, 244, 255, 0x00, 0x1A, 11, 0x62, 128, 0, 64, 0x63, 128, 0, 1, 0x1B, 0, 0, 0x00,
            0x37, 60, 0x00, 0x00, 0x1B, 127, 255, 0x07, 128, 0, 51, 0, 59, 21, 21, 0x04, 244, 255,
            0x00, 0x1B, 0, 0, 0xBD, 45, 1, 0x1A, 12, 0xFF,
        }.CopyTo(codes, 936);
        new[]
        {
            0x09, 8, 0xBD, 45, 1, 0x00, 0x1B, 128, 3, 0x07, 128, 0, 51, 0, 59, 64, 64, 0x04, 244, 255,
            0x00, 0x1A, 11, 0x62, 128, 0, 64, 0x63, 128, 0, 1, 0x1B, 0, 0, 0x00, 0x37, 60, 0x00, 0x00,
            0x1B, 127, 255, 0x07, 128, 0, 51, 0, 59, 62, 62, 0x04, 244, 255, 0x00, 0x1B, 0, 0, 0x1A, 12, 0xFF,
        }.CopyTo(codes, 1004);
        new[]
        {
            0x09, 24, 0xBD, 45, 1, 0x00, 0x1B, 128, 3, 0x07, 128, 0, 51, 0, 59, 64, 64, 0x04, 244, 255,
            0x00, 0x1A, 11, 0x62, 128, 0, 64, 0x63, 128, 0, 1, 0x1B, 0, 0, 0x00, 0x37, 60, 0x00, 0x00,
            0x1B, 127, 255, 0x07, 128, 0, 51, 0, 59, 62, 62, 0x04, 244, 255, 0x00, 0x1B, 0, 0, 0x1A, 12, 0xFF,
        }.CopyTo(codes, 1064);

        int[] cameraBlock =
        [
            0x67, 128, 0x5B, 128, 1, 66, 0x00, 0x07, 128, 18, 18, 0, 59, 20, 60, 0x04, 247, 255,
            0x1A, 0, 0x00, 0x1B, 64, 255, 0x00, 0x07, 128, 15, 21, 32, 41, 11, 11, 0x04, 247, 255,
            0x1B, 0, 0, 0x19, 0xFF,
        ];
        cameraBlock.CopyTo(codes, 1124);

        int[] sailor11 =
        [
            0x30, 92, 3, 173, 0, 0x36, 232, 131, 0x09, 8, 0x37, 15, 0x09, 24, 0x37, 15,
            0x09, 0, 0x37, 15, 0x09, 16, 0x37, 15, 0x00, 0x17, 0x09, 8, 0x1A, 1, 0x1F, 24, 0,
            0x5B, 128, 0, 65, 0x00, 0x00, 0x00, 0x00, 0x1A, 2, 0x1B, 0, 255,
            0x00, 0x07, 128, 18, 18, 36, 36, 12, 12, 0x04, 247, 255, 0x16, 0x5B, 128, 0, 64, 0x37, 8,
            0x17, 0x5B, 128, 1, 67, 0x1F, 24, 0, 0x5B, 128, 1, 64, 0x1F, 32, 0, 0x1A, 2, 0x1B, 0, 255,
            0x00, 0x07, 128, 19, 19, 38, 38, 9, 9, 0x04, 247, 255, 0x16, 0x5B, 128, 0, 64, 0x37, 8,
            0x5B, 128, 1, 66, 0x1F, 24, 0, 0x5B, 128, 1, 64, 0x1F, 16, 0, 0x5B, 128, 1, 66, 0x1F, 48, 0,
            0x5B, 128, 0, 65, 0x5A, 15, 64, 0x37, 60, 0x5B, 128, 1, 64, 0x1F, 16, 0, 0x05, 234, 131,
            0x5B, 128, 1, 67, 0x1F, 168, 0, 0x1A, 0, 0x37, 15, 0x5B, 128, 0, 64, 0x5B, 12, 0, 65,
            0x37, 60, 0x00, 0x5B, 128, 1, 65, 0x05, 233, 131, 0x00, 0x1E, 0, 1, 0x0A, 0x02, 251, 255,
            0x00, 0x00, 0x00, 0x00, 0xFF,
        ];
        sailor11.CopyTo(codes, 1168);

        // C:140's entry and walking branch; the inactive dialogue wait is genuine, its unused body is omitted.
        new[] { 0x30, 92, 3, 9, 0, 0x02, 72, 0, 0x00, 0x36, 12, 128 }.CopyTo(codes, 1356);
        int[] sailor12Walk =
        [
            0x36, 233, 131, 0x67, 12, 0x5B, 128, 1, 64, 0x1F, 16, 0, 0x5B, 128, 1, 66, 0x1F, 120, 0,
            0x5B, 128, 1, 64, 0x1F, 16, 0, 0x5B, 128, 1, 66, 0x1F, 24, 0,
            0x5B, 128, 1, 64, 0x1F, 96, 0, 0x5B, 128, 1, 67, 0x1E, 120, 0,
            0x5B, 128, 1, 64, 0x1F, 48, 0, 0x5B, 128, 1, 66, 0x1F, 72, 0,
            0x5B, 128, 0, 64, 0x2D, 18, 0x02, 121, 255, 0xFF,
        ];
        sailor12Walk.CopyTo(codes, 1433);

        int[] hatch =
        [
            0x36, 234, 131, 0x5B, 128, 6, 64, 0x1F, 16, 0, 0x5B, 128, 6, 67, 0x1F, 48, 0,
            0x5B, 128, 6, 65, 0x1F, 16, 0, 0x5B, 128, 5, 65, 0xBD, 61, 0,
            0x85, 0, 23, 1, 2, 18, 37, 0x37, 8, 0x85, 0, 26, 1, 2, 18, 37, 0x37, 15,
            0x64, 128, 12, 0, 56, 1, 0, 0, 0x00, 0x85, 0, 26, 1, 2, 18, 37, 0x37, 4,
            0x85, 0, 23, 1, 2, 18, 37, 0x37, 4, 0x85, 0, 20, 1, 2, 18, 37, 0x2E, 128, 0xFF,
        ];
        hatch.CopyTo(codes, 1520);

        int[] cabin =
        [
            0x67, 128, 0x17, 0x5B, 128, 1, 64, 0x1E, 48, 0, 0x1A, 0, 0x1B, 0, 255,
            0x00, 0x70, 0x04, 254, 255, 0x05, 92, 3, 0x67, 129, 0x2E, 128, 0xFF,
        ];
        cabin.CopyTo(codes, 1608);

        var tickTable = new int[19];
        tickTable[1] = 400;
        tickTable[5] = 772;
        new[] { 868, 936, 1004, 1064 }.CopyTo(tickTable, 6);
        tickTable[10] = 1124;
        tickTable[11] = 1168;
        tickTable[12] = 1356;
        tickTable[13] = 1504;
        tickTable[14] = 1512;
        tickTable[15] = 1520;
        tickTable[17] = 400;
        tickTable[18] = 1608;
        var loadTable = new int[19];
        loadTable[5] = 132;
        new[] { 136, 176, 212, 220 }.CopyTo(loadTable, 6);
        loadTable[10] = 228;
        new[] { 232, 252, 272, 276, 280, 292, 296 }.CopyTo(loadTable, 11);
        var interactTable = new int[19];
        interactTable[1] = interactTable[5] = interactTable[10] = interactTable[11] = interactTable[15] = interactTable[18] = 400;
        interactTable[6] = interactTable[7] = interactTable[8] = interactTable[9] = 400;
        interactTable[13] = 1660;
        interactTable[14] = 1668;
        return new EventProgramDocument
        {
            MapIndex = map,
            EventCodesATable = loadTable,
            EventCodesBTable = [0, 300, 400, 0, 0, 0, ProgressionStart, includeAmbientBody ? 724 : 401],
            EventCodesCTable = tickTable,
            EventCodesFTable = interactTable,
            Codes = codes,
        };
    }
}
