"""The fix planned for GetDirectionToTarget, written in Python as the C# will read, against every vector; then the mutants the plan names.
usage: python check_fix.py <folder holding lib.py> <vec_dirto_8002E814.json>"""
import json
import struct
import sys

sys.path.insert(0, sys.argv[1])
import lib  # noqa: E402

M = 0xFFFFFFFF
BASE, OFF, DATA = lib.BASE, lib.OFF, lib.DATA


def u32(a):
    return struct.unpack_from('<I', DATA, OFF + (a - BASE))[0]


def s16(a):
    return struct.unpack_from('<h', DATA, OFF + (a - BASE))[0]


def s32(x):
    x &= M
    return x - (1 << 32) if x & 0x80000000 else x


THR = [u32(0x80022688 + 4 * i) for i in range(29)]
TAB = [s16(0x80022488 + 2 * i) for i in range(256)]


def direction(x, y, mut=None):
    flipper = (2 if (y < 0 if mut == 'y-below-0' else y < 1) else 0) + (1 if x < 0 else 0)
    if mut == 'abs':
        if x == -0x80000000 or y == -0x80000000:
            raise OverflowError
    ux = ((-x) & M) if x < 0 else x
    uy = ((-y) & M) if y < 0 else y
    if mut == 'no-neg-y':
        uy = y & M
    if mut == 'signed-max':
        g = uy if s32(ux) < s32(uy) else ux
    else:
        g = uy if ux < uy else ux
    div = 0
    if mut == 'threshold-le':
        while THR[div] <= g and div < 28:
            div += 1
    else:
        while THR[div] < g:
            div += 1
    if mut == 'arith-x':
        ux = (s32(ux) >> div) & M
    else:
        ux >>= div
    if mut == 'arith-y':
        uy = (s32(uy) >> div) & M
    else:
        uy >>= div
    i = (ux * 16 + uy) if mut == 'swap' else (uy * 16 + ux)
    i = s32(i)
    if i < 0 or i >= 256:
        raise IndexError
    d = TAB[i]
    return ({1: 8 - d, 2: 0x18 - d, 3: 8 + d, 0: 0x18 + d}[flipper]) & 0x1F


rows = json.load(open(sys.argv[2], encoding='utf-8'))['rows']
for mut in (None, 'signed-max', 'arith-x', 'arith-y', 'abs', 'no-neg-y', 'threshold-le', 'swap', 'y-below-0'):
    bad = 0
    for x, y, d in rows:
        try:
            if direction(x, y, mut) != d:
                bad += 1
        except (IndexError, OverflowError):
            bad += 1
    print('%-14s mismatches %d' % (mut or 'the fix', bad))
