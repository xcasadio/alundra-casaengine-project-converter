"""k_rock95.py - h3e reading, arc 1b: the secret rock of the map 10 (and of the map 14) against the bomb, with the REAL opcode 0x95 of ALUN_CD.EXE (France), Script_149_095 @ 0x800407C0.

A bomb is born POSED by the real SpawnWarpEntity (no hands, no C62 of the hero: the shape of sc_grass_placed_pf.py of E20.h3a), at (BX, BY, BZ), and put to status 3 by the harness at the end
of tick K (K = 5, the key's tick 0).  After EVERY tick the REAL handler 0x800407C0 is called on the operand bytes of the map program, exactly as the runner 0x8004205C calls it
(a0 = self entity, a1 = owner, a2 = pointer to the cell that holds the program counter, a3 = the program state whose word +0x2C is Result; layout decoded by E20.c1b K3, k3.py).  The Result read
after the tick t is what a program of the tick t + 1 sees (the box it reads, +0x1FC.., is the one stored at the end of the previous tick: the helper 0x80038064, E20.c1b K3).

Programs: the map 10 C[75] @6418  [0x95, 9, 26, 0, 3, 3, 2, 8, 8, 3]   -> origin (216, 416, 0) px, size 72 x 48 px, Z size 72 px, mask 0x0808, type index 3 (nibble 4)
          the map 14 C[14] @494   [0x95, 8, 24, 5, 3, 3, 2, 8, 8, 3]   -> origin (192, 384, 80) px, same sizes (Z origin 5 * 16 = 80)
The harness reads nothing the binary does not write, and writes only the scratch words of the program (PROG, PCCELL, STATE).

usage (from a copy of the bench, python -B):   python -B k_rock95.py one MAP BX BY [BZ]      the per-tick table of one bomb (MAP 10 or 14)
                                                python -B k_rock95.py grid MAP               the grid of centres (first tick with Result 1, number of ticks with Result 1)
                                                python -B k_rock95.py axes MAP               the fine scans along the two axes through the centre of the rectangle
"""
import sys
import h3_game as G
from h3_game import *

K = 5
SEED = 0x12345678
PROG, PCCELL, STATE = 0x801F0000, 0x801F0100, 0x801F0200
OPERANDS = {
    10: [0x95, 9, 26, 0, 3, 3, 2, 8, 8, 3],
    14: [0x95, 8, 24, 5, 3, 3, 2, 8, 8, 3],
}


def rect(op):
    return dict(x=op[1] * 24, y=op[2] * 16, z=op[3] * 16, sx=op[4] * 24, sy=op[5] * 16, sz=op[4] * 24)


def plateau(zcells):
    def cells(col, row):
        return (zcells, 0, 0, 0)
    return cells


def build(mapid, bx, by, bz):
    op = OPERANDS[mapid]
    zc = op[3]                                                  # the bomb stands on the rectangle's own level (Z origin = zc * 16 px)
    m, STATS = G.make(None, hero_px=(100, 100), cells=plateau(zc) if zc else None, indices=(1, 2))
    if zc:
        m.poke(HERO + 0x11C, (zc << 20) + 1)                    # the hero stands on the same plateau (harness write: far from the bomb, only keeps the world quiet)
    b = G.spawn_global(m, 2, bx, by, bz << 16)
    assert b, 'the bomb was not born'
    m.poke(b + 0x274, 240)
    for i, v in enumerate(op + [0xFF]):
        m.poke8(PROG + i, v)
    m.poke(PCCELL, PROG)
    m.zero(STATE, 0x40)
    return m, b


def call95(m, b):
    m.poke(STATE + 0x2C, 0xDEAD)
    m.call(0x800407C0, b, b, PCCELL, STATE)
    return m.peek(STATE + 0x2C)


def run(mapid, bx, by, bz=0, n=40, verbose=False, out=print):
    m, b = build(mapid, bx, by, bz)
    pad = W.Pad()
    rows = []
    first = None
    ones = []
    for t in range(1, K + n + 1):
        m.tick_no = t
        W.tick(m, pad, 0, check_pad=False)
        if t == K:
            m.poke(b + 0x10, 3)
            m.poke(0x80098708, SEED)
            continue
        if t < K:
            continue
        k = t - K
        res = call95(m, b)
        box = (m.peeks(b + 0x1FC) / 65536, m.peeks(b + 0x200) / 65536, m.peeks(b + 0x204) / 65536, m.peeks(b + 0x214) / 65536, m.peeks(b + 0x218) / 65536, m.peeks(b + 0x21C) / 65536)
        rows.append((k, res, 1 if m.peek(b + 0x1D4) else 0, box, m.peeks(b + 0x10), m.peeks(b + 0x88)))
        if res == 1:
            ones.append(k)
            if first is None:
                first = k
        if verbose:
            out('k%+3d result=%d frame_box=%d stored_box(x,y,z,w,d,h)=%s bomb(st,tanim)=(%d,%d)' % (k, res, rows[-1][2], tuple('%.2f' % v for v in box), rows[-1][4], rows[-1][5]))
        if rows[-1][4] == 0:
            break
    return first, ones, rows


def main():
    mode = sys.argv[1]
    mapid = int(sys.argv[2])
    r = rect(OPERANDS[mapid])
    cx, cy = r['x'] + r['sx'] // 2, r['y'] + r['sy'] // 2
    print('map %d  operands %s  rectangle origin (%d, %d, %d) px, size %d x %d px, Z size %d px, mask 0x%04X, type index %d (nibble %d)' % (
        mapid, OPERANDS[mapid][1:], r['x'], r['y'], r['z'], r['sx'], r['sy'], r['sz'], OPERANDS[mapid][7] | OPERANDS[mapid][8] << 8, OPERANDS[mapid][9], [1, 2, 3, 4, 5, 5, 6, 7][OPERANDS[mapid][9]]))
    print('rectangle centre (%d, %d)' % (cx, cy))
    bz = r['z']
    if mode == 'one':
        bx, by = int(sys.argv[3]), int(sys.argv[4])
        bz = int(sys.argv[5]) if len(sys.argv) > 5 else bz
        first, ones, rows = run(mapid, bx, by, bz, verbose=True)
        print('bomb at (%d, %d, %d): first Result 1 at k%s, Result 1 at %d ticks %s' % (bx, by, bz, '%+d' % first if first is not None else ' none', len(ones), ones))
    elif mode == 'grid':
        print('grid of bomb centres (dx, dy from the rectangle centre): first tick k with Result 1 / number of ticks with Result 1')
        for dy in range(-64, 65, 16):
            line = []
            for dx in range(-96, 97, 16):
                first, ones, rows = run(mapid, cx + dx, cy + dy, bz, n=36)
                line.append('%5s/%-2d' % ('.' if first is None else '%+d' % first, len(ones)))
            print('dy %+4d | %s' % (dy, ' '.join(line)))
        print('columns dx = -96 -80 ... +96 step 16')
    elif mode == 'edges':
        print('every pixel around the four edges of the zone: dx / dy from the centre -> first / count')
        for dx in list(range(-62, -54)) + list(range(54, 62)):
            first, ones, rows = run(mapid, cx + dx, cy, bz, n=36)
            print('  dx %+4d -> %s / %d' % (dx, '.' if first is None else '%+d' % first, len(ones)))
        for dy in list(range(-42, -34)) + list(range(34, 42)):
            first, ones, rows = run(mapid, cx, cy + dy, bz, n=36)
            print('  dy %+4d -> %s / %d' % (dy, '.' if first is None else '%+d' % first, len(ones)))
    elif mode == 'axes':
        print('X axis through the centre (dy = 0): dx -> first / count')
        for dx in range(-110, -50, 2):
            first, ones, rows = run(mapid, cx + dx, cy, bz, n=36)
            print('  dx %+4d -> %s / %d' % (dx, '.' if first is None else '%+d' % first, len(ones)))
        for dx in range(50, 112, 2):
            first, ones, rows = run(mapid, cx + dx, cy, bz, n=36)
            print('  dx %+4d -> %s / %d' % (dx, '.' if first is None else '%+d' % first, len(ones)))
        print('Y axis through the centre (dx = 0): dy -> first / count')
        for dy in range(-70, -30, 2):
            first, ones, rows = run(mapid, cx, cy + dy, bz, n=36)
            print('  dy %+4d -> %s / %d' % (dy, '.' if first is None else '%+d' % first, len(ones)))
        for dy in range(30, 72, 2):
            first, ones, rows = run(mapid, cx, cy + dy, bz, n=36)
            print('  dy %+4d -> %s / %d' % (dy, '.' if first is None else '%+d' % first, len(ones)))


if __name__ == '__main__':
    main()
