"""r2_lid.py - h3e round 2, point (5): the lid 243 (record 24 of the map 14: global sprite 243 at (39 * 12 + 12, 22 * 8 + 8) = (480, 184), height 10 * 8 = 80 px; C[2] shifts it by (-4, -4) -> (476, 180) once the program B[6] has activated it while the flag 1786 is clear).
Zone of the lid against a bomb posed by the interface (status 3 by fuse 2 as in K4), measured as the lid's own touch pointer (+0x224 != 0, which is what the opcode 0x87 [128, 3] of its program D[1] reads): the bomb at (LX + dx, LY + dy).
usage: python -B r2_lid.py scan | arcs"""
import sys
import r2lib as L
from r2lib import *

LX, LY, LZ = 476, 180, 80


def one(dx, dy, lid_pos=(LX, LY, LZ), hero=(100, 100), ticks=40):
    m, cells = make_world(14, hero, 'down', indices=(1, 2, 243) + LOOT)
    lid = spawn_page(m, 0, 243, lid_pos[0], lid_pos[1], lid_pos[2])
    bz = lid_pos[2]
    b = spawn_page(m, 0, 2, lid_pos[0] + dx, lid_pos[1] + dy, bz)
    m.poke(b + 0x274, 2)
    pad = W.Pad()
    first = None
    for k in range(1, ticks + 1):
        m.tick_no = k
        W.tick(m, pad, 0, check_pad=False)
        if first is None and m.peek(lid + 0x224) != 0:
            first = k
    K = 4
    return (first - K) if first else None, lid, m


if __name__ == '__main__':
    mode = sys.argv[1] if len(sys.argv) > 1 else 'scan'
    r, lid, m = one(0, 0)
    print('lid slot %#x type %d status %d sizes: box width/depth/height raw (+0x214/218/21C) at start = %s ; header break effect byte; hit box raw (+0x1FC..) = %s' % (
        lid, m.peeks(lid + 0x68), m.peeks(lid + 0x10), (m.peeks(lid + 0x214), m.peeks(lid + 0x218), m.peeks(lid + 0x21C)), (m.peeks(lid + 0x1FC), m.peeks(lid + 0x200), m.peeks(lid + 0x204))))
    print('lid at (%d, %d, z %d): bomb at the lid pixel -> first touch %s' % (LX, LY, LZ, ('K+%d' % r) if r is not None else None))
    row = []
    for dx in range(-80, 81, 1):
        r, _, _ = one(dx, 0)
        row.append((dx, r))
    touched = [d for d, r in row if r is not None]
    print('X scan (dy = 0): touched for dx in [%s, %s] (count %d) ; first-touch ticks by dx: %s' % (min(touched) if touched else None, max(touched) if touched else None, len(touched), {d: r for d, r in row if r is not None and d % 5 == 0}))
    col = []
    for dy in range(-60, 61, 1):
        r, _, _ = one(0, dy)
        col.append((dy, r))
    touched = [d for d, r in col if r is not None]
    print('Y scan (dx = 0): touched for dy in [%s, %s] (count %d) ; first-touch ticks by dy: %s' % (min(touched) if touched else None, max(touched) if touched else None, len(touched), {d: r for d, r in col if r is not None and d % 5 == 0}))
