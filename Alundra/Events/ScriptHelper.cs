using Alundra.Ai;
using Alundra.Entities;

namespace Alundra.Events;

/// <summary>
/// Event-program slot constants, ported from
/// alundra-datas-analyser/AlundraTools/AlundraEngine/Gameplay/Scripts/ScriptHelper.cs (only the
/// constants used by the entity event status machine - the rest of the original helper belongs to the
/// bytecode interpreter, a later chantier). Slots A/C/D/E/F map 1:1 to
/// <see cref="EntityScriptProxy.ProgramIndexes"/> / <see cref="EntityScriptProxy.SpriteProgramIndexes"/>
/// index 0/2/3/4/5 - the mapper (<c>EntityRecordMapper</c>) already relies on that A..F = 0..5 layout.
/// </summary>
public static class ScriptHelper
{
    /// <summary>No program should run this frame - not a valid array index into ProgramIndexes.</summary>
    public const int ProgramUnknown = -1;

    public const int ProgramALoad = 0;
    public const int ProgramBMap = 1;
    public const int ProgramCTick = 2;
    public const int ProgramDTouch = 3;
    public const int ProgramEDeactivate = 4;
    public const int ProgramFInteract = 5;

    /// <summary>
    /// ScriptHelper.DirectionTable (alundra-datas-analyser AlundraTools/AlundraEngine/Gameplay/Scripts/
    /// ScriptHelper.cs:223-241): a 16x16 octant-angle lookup. E14.a0b T4: the decompilation's address comment (0x80028b34) is WRONG - that
    /// address holds the 32-byte quarter-turn table (<see cref="EnemyHelpers.QuarterTurnTable"/>); this table is the 256 halfwords at
    /// 0x80022488 of ALUN_CD.EXE (France), read by the routine 0x8002E814, whose thresholds are the words at 0x80022688 (<see cref="DivTable"/>), as the
    /// E14.a0b oracle shows (10,000 states). Indexed
    /// <c>[y * 16 + x]</c> by <see cref="GetDirectionToTarget"/> after normalizing x/y into 0..15 via
    /// <see cref="DivTable"/> - the "distance to a single quadrant octant index" table.
    /// </summary>
    private static readonly short[] DirectionTable =
    {
        0x0, 0x0, 0x0, 0x0, 0x0, 0x0, 0x0, 0x0, 0x0, 0x0, 0x0, 0x0, 0x0, 0x0, 0x0, 0x0,
        0x8, 0x4, 0x2, 0x2, 0x1, 0x1, 0x1, 0x1, 0x1, 0x1, 0x1, 0x0, 0x0, 0x0, 0x0, 0x0,
        0x8, 0x6, 0x4, 0x3, 0x2, 0x2, 0x2, 0x1, 0x1, 0x1, 0x1, 0x1, 0x1, 0x1, 0x1, 0x1,
        0x8, 0x6, 0x5, 0x4, 0x3, 0x3, 0x2, 0x2, 0x2, 0x2, 0x1, 0x1, 0x1, 0x1, 0x1, 0x1,
        0x8, 0x7, 0x6, 0x5, 0x4, 0x3, 0x3, 0x3, 0x2, 0x2, 0x2, 0x2, 0x2, 0x2, 0x1, 0x1,
        0x8, 0x7, 0x6, 0x5, 0x5, 0x4, 0x4, 0x3, 0x3, 0x3, 0x2, 0x2, 0x2, 0x2, 0x2, 0x2,
        0x8, 0x7, 0x6, 0x6, 0x5, 0x4, 0x4, 0x4, 0x3, 0x3, 0x3, 0x3, 0x2, 0x2, 0x2, 0x2,
        0x8, 0x7, 0x7, 0x6, 0x5, 0x5, 0x4, 0x4, 0x4, 0x3, 0x3, 0x3, 0x3, 0x3, 0x2, 0x2,
        0x8, 0x7, 0x7, 0x6, 0x6, 0x5, 0x5, 0x4, 0x4, 0x4, 0x3, 0x3, 0x3, 0x3, 0x3, 0x2,
        0x8, 0x7, 0x7, 0x6, 0x6, 0x5, 0x5, 0x5, 0x4, 0x4, 0x4, 0x3, 0x3, 0x3, 0x3, 0x3,
        0x8, 0x7, 0x7, 0x7, 0x6, 0x6, 0x5, 0x5, 0x5, 0x4, 0x4, 0x4, 0x4, 0x3, 0x3, 0x3,
        0x8, 0x8, 0x7, 0x7, 0x6, 0x6, 0x5, 0x5, 0x5, 0x5, 0x4, 0x4, 0x4, 0x4, 0x3, 0x3,
        0x8, 0x8, 0x7, 0x7, 0x6, 0x6, 0x6, 0x5, 0x5, 0x5, 0x4, 0x4, 0x4, 0x4, 0x4, 0x3,
        0x8, 0x8, 0x7, 0x7, 0x6, 0x6, 0x6, 0x5, 0x5, 0x5, 0x5, 0x4, 0x4, 0x4, 0x4, 0x4,
        0x8, 0x8, 0x7, 0x7, 0x7, 0x6, 0x6, 0x6, 0x5, 0x5, 0x5, 0x5, 0x4, 0x4, 0x4, 0x4,
        0x8, 0x8, 0x7, 0x7, 0x7, 0x6, 0x6, 0x6, 0x6, 0x5, 0x5, 0x5, 0x5, 0x4, 0x4, 0x4,
    };

    /// <summary>
    /// ScriptHelper.DivTable (ScriptHelper.cs:243-274): 29 ascending power-of-two-minus-one thresholds
    /// used by <see cref="GetDirectionToTarget"/> to find the smallest right-shift that brings the
    /// larger of |x|/|y| into the 0..15 range <see cref="DirectionTable"/> is indexed by.
    /// </summary>
    private static readonly uint[] DivTable =
    {
        0x0000000f, 0x0000001f, 0x0000003f, 0x0000007f, 0x000000ff, 0x000001ff, 0x000003ff, 0x000007ff,
        0x00000fff, 0x00001fff, 0x00003fff, 0x00007fff, 0x0000ffff, 0x0001ffff, 0x0003ffff, 0x0007ffff,
        0x000fffff, 0x001fffff, 0x003fffff, 0x007fffff, 0x00ffffff, 0x01ffffff, 0x03ffffff, 0x07ffffff,
        0x0fffffff, 0x1fffffff, 0x3fffffff, 0x7fffffff, 0xffffffff,
    };

    /// <summary>
    /// Bit-for-bit port of <c>ScriptHelper.GetDirectionToTarget</c> (ScriptHelper.cs:23-86, address
    /// 0x8002E814 - see 0x27's own opcode doc in <see cref="EventProgramRunner"/> for the one
    /// caller): resolves the packed direction (0..31) from the CALLER toward a point <paramref name="x"/>/
    /// <paramref name="y"/> pixels away (typically <c>target.PosX - self.PosX</c>, raw 16.16 fixed-point -
    /// the octant classification only depends on the x:y RATIO, so operating on the 16.16-scaled deltas
    /// directly, without first shifting them down to pixels, reproduces the same direction). Only reads
    /// x/y - no entity/world state, hence a pure static helper.
    /// </summary>
    public static uint GetDirectionToTarget(int x, int y)
    {
        var flipper = 0;

        if (y < 1)
        {
            flipper = 2;
        }

        if (x < 0)
        {
            flipper++;
        }

        // The signs are read first; the magnitudes are then handled as unsigned words, as the binary does
        // (negu leaves 0x80000000 as it is, sltu / srlv / the index are all unsigned).
        var ux = x < 0 ? unchecked((uint)-x) : (uint)x;
        var uy = y < 0 ? unchecked((uint)-y) : (uint)y;

        var greatest = ux < uy ? uy : ux;

        var div = 0;
        var val = DivTable[div];
        if (val < greatest)
        {
            do
            {
                div++;
                val = DivTable[div];
            } while (val < greatest);
        }

        ux >>= div;
        uy >>= div;

        var direction = DirectionTable[(int)((uy << 4) + ux)];

        int ret;
        if (flipper == 1)
        {
            ret = 8 - direction;
        }
        else if (flipper == 2)
        {
            ret = 0x18 - direction;
        }
        else if (flipper == 3)
        {
            ret = 8 + direction;
        }
        else // flipper == 0
        {
            ret = 0x18 + direction;
        }

        return (uint)(ret & 0x1f);
    }
}
