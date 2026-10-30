"""Vectors of the direction routine 0x8002E814 of ALUN_CD.EXE (France), run by the MIPS interpreter (the REAL code), and the set the current DLL port
gets wrong, computed by a Python model of the port as it stands (signed compare, arithmetic shift, an index that can go negative).

usage: python gen_dirto.py <folder holding emu.py and lib.py> <output folder>
Output: vec_dirto_8002E814.json (compact rows [x, y, direction], x and y signed), manifest.txt.
"""
import hashlib
import json
import os
import random
import struct
import sys

sys.path.insert(0, sys.argv[1])
import emu  # noqa: E402
import lib  # noqa: E402

OUT = sys.argv[2]
M = 0xFFFFFFFF


def s32(x):
    x &= M
    return x - (1 << 32) if x & 0x80000000 else x


def u32(a):
    return struct.unpack_from('<I', lib.DATA, lib.OFF + (a - lib.BASE))[0]


def s16(a):
    return struct.unpack_from('<h', lib.DATA, lib.OFF + (a - lib.BASE))[0]


THR = []
a = 0x80022688
while True:
    v = u32(a)
    THR.append(v)
    if v == M:
        break
    a += 4
assert len(THR) == 29, len(THR)


def port_as_it_stands(x, y):
    """The DLL at HEAD: None when it raises (a negative or too large index)."""
    flipper = (2 if y < 1 else 0) + (1 if x < 0 else 0)
    if x < 0:
        x = s32(-x)
    if y < 0:
        y = s32(-y)
    greatest = y if x < y else x
    div = 0
    while THR[div] < (greatest & M):
        div += 1
    x >>= div
    y >>= div
    i = s32(y * 16 + x)  # `int` in the C#: y * 16 wraps silently, no CheckForOverflowUnderflow in the projects
    if i < 0 or i >= 256:
        return None
    d = s16(0x80022488 + 2 * i)
    ret = {1: 8 - d, 2: 0x18 - d, 3: 8 + d, 0: 0x18 + d}[flipper]
    return ret & 0x1F


edges = {0, 1, -1, 15, -15, 16, -16, 17, -17, 0x7FFFFFFF, -0x7FFFFFFF, -0x80000000, 0x40000000, -0x40000000, 0x3FFFFFFF, -0x3FFFFFFF, 0x10000, -0x10000}
for t in THR:
    for d in (t, t + 1):
        v = s32(d)
        edges.add(v)
        edges.add(s32(-v))
edges = sorted(edges)
cases = [(x, y) for x in edges for y in edges]
for dx in range(-300, 301, 7):
    for dy in range(-300, 301, 7):
        cases.append((dx << 16, dy << 16))
rnd = random.Random(0xA1D2)
for _ in range(20000):
    sh = rnd.choice([0, 4, 8, 12, 16, 20, 24, 28, 31])
    cases.append((rnd.randint(-(1 << sh), (1 << sh) - 1), rnd.randint(-(1 << sh), (1 << sh) - 1)))
for _ in range(2000):
    # one component at the extreme, the other anything: the only inputs where the port can differ
    w = s32(rnd.getrandbits(32))
    cases.append((-0x80000000, w) if rnd.getrandbits(1) else (w, -0x80000000))
seen = set()
uniq = [c for c in cases if not (c in seen or seen.add(c))]

e = emu.Emu()
rows, wrong, raises, outside = [], [], [], 0
for x, y in uniq:
    r = e.call(0x8002E814, x & M, y & M) & M
    assert r < 32, (x, y, r)
    rows.append([x, y, r])
    p = port_as_it_stands(x, y)
    if p != r:
        wrong.append((x, y, r, p))
        if p is None:
            raises.append((x, y))
        if x != -0x80000000 and y != -0x80000000:
            outside += 1

os.makedirs(OUT, exist_ok=True)
path = os.path.join(OUT, 'vec_dirto_8002E814.json')
blob = json.dumps({'address': '0x8002E814', 'columns': ['x', 'y', 'direction'], 'rows': rows}, separators=(',', ':'))
open(path, 'w', encoding='utf-8', newline='\n').write(blob)
digest = hashlib.sha1(blob.encode()).hexdigest()
lines = [
    'rows %d' % len(rows),
    'thresholds %d' % len(THR),
    'with x or y == int.MinValue: %d' % sum(1 for x, y, _ in rows if x == -0x80000000 or y == -0x80000000),
    'wrong in the port as it stands: %d (raises %d, another direction %d)' % (len(wrong), len(raises), len(wrong) - len(raises)),
    'wrong outside int.MinValue: %d' % outside,
    'sha1 %s' % digest,
]
named = [(-0x80000000, 0), (0, -0x80000000), (-0x80000000, -0x80000000), (-0x80000000, 1), (1, -0x80000000), (-0x80000000, -1), (-1, -0x80000000), (-0x80000000, 0x7FFFFFFF), (0x7FFFFFFF, -0x80000000)]
for x, y in named:
    lines.append('named %d %d -> binary %d, port as it stands %s' % (x, y, e.call(0x8002E814, x & M, y & M) & M, port_as_it_stands(x, y)))
open(os.path.join(OUT, 'manifest.txt'), 'w', encoding='utf-8', newline='\n').write('\n'.join(lines) + '\n')
print('\n'.join(lines))
