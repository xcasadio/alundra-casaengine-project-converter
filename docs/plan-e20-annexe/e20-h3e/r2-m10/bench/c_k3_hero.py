"""k_rock_throw.py - h3e reading, arc 1b: the bomb THROWN by the hero against the rock of the map 10 (or 14) on the REAL cell field of the map, REAL MovePlayer (Circle: the start, Square: the throw), REAL C62, and the REAL opcode 0x95
called after every tick on the operands of the map program (k_rock95.py).  The hero stands at (HX, HY) on the ground of the cell, faces EAST (the pad of the scenarios of the reading: Right held for the ticks 1 to 3, Circle at tick 4, Square at
tick SQ = 50).  The bomb is item 0x23 on the Circle (G.make(0x23)).
usage: python -B k_rock_throw.py MAP HX HY [SQ] [dir]    (dir: right | left | up | down; the pad direction held for the ticks 1-3)"""
import sys, json, os
import h3_game as G
from h3_game import *
import k_rock95 as R
sys.path.insert(0, os.path.join(os.path.dirname(os.path.abspath(__file__)), '..', 'h3critic', 'run'))
from my_maps import DATA

QUIET = 'quiet' in sys.argv
mapid, HX, HY = int(sys.argv[1]), int(sys.argv[2]), int(sys.argv[3])
SQ = int(sys.argv[4]) if len(sys.argv) > 4 and sys.argv[4].isdigit() else 50
DIR = sys.argv[-1] if sys.argv[-1] in ('right', 'left', 'up', 'down') else 'right'
d = json.load(open(DATA + 'map_%d.json' % mapid, encoding='utf-8-sig'))
by = {(t['TileX'], t['TileY']): t for t in d['Map']['MapTiles'] if t}


def cells(col, row):
    t = by.get((col, row))
    if not t:
        return (0, 0, 0, 0)
    return (t['Height'], t['Slope'], t['Walkability'], t['GroundProperty'])


m, STATS = G.make(0x23, hero_px=(HX, HY), cells=cells, hero_dir=G.DIRS[DIR], indices=(1, 2))
hz = cells(HX // 24, HY // 16)[0] << 20
m.poke(HERO + 0x11C, hz + 1)
op = R.OPERANDS[mapid]
for i, v in enumerate(op + [0xFF]):
    m.poke8(R.PROG + i, v)
m.poke(R.PCCELL, R.PROG)
m.zero(R.STATE, 0x40)
hold = G.HOLD[DIR]
pad = W.Pad()
bomb = None
t3 = None
first95 = None
pos3 = None
if not QUIET: print('map %d, hero at (%d, %d, z %.0f) facing %s, throw at tick %d ; rectangle of 0x95: origin (%d, %d, %d) size %d x %d ; cells of the rock: %s' % (
    mapid, HX, HY, hz / 65536, DIR, SQ, op[1] * 24, op[2] * 16, op[3] * 16, op[4] * 24, op[5] * 16, 'gp16 wk1 (the 0x1001 words)'))
prev = None
hp0 = m.peeks(HERO + 0x14)
hurt_at = None
for t in range(1, SQ + 330):
    h = 0
    if t <= 3: h |= hold
    if t == 4: h |= G.CIRCLE
    if t == SQ: h |= G.SQUARE
    m.tick_no = t
    W.tick(m, pad, h, check_pad=False)
    if hurt_at is None and m.peeks(HERO + 0x14) != hp0:
        hurt_at = t
    if bomb is None:
        for i in range(1, 8):
            e = W.ent(i)
            if m.peeks(e + 0x68) == 2 and m.peeks(e + 0x10):
                bomb = e
                if not QUIET: print('t%03d the bomb is born: slot %d' % (t, i))
    if bomb:
        st, ta, gr = m.peeks(bomb + 0x10), m.peeks(bomb + 0x88), m.peeks(bomb + 0x144)
        res = R.call95(m, bomb) if m.peeks(bomb + 0x10) else 0
        cur = (st, ta, res, m.peeks(bomb + 0x28) != 0)
        if (not QUIET) and (cur != prev or (t - (t3 or 10 ** 9)) in (17, 18)):
            print('t%03d bomb st=%d ta=%d carried=%d ground=%d fuse=%d pos=(%.2f, %.2f, %.2f) 0x95=%d%s' % (t, st, ta, 1 if cur[3] else 0, gr, m.peeks(bomb + 0x274), m.peeks(bomb + 0x114) / 65536, m.peeks(bomb + 0x118) / 65536, m.peeks(bomb + 0x11C) / 65536, res,
                  ('  <-- K+%d' % (t - t3)) if t3 else ''))
            prev = cur
        if st == 3 and t3 is None:
            t3 = t
            pos3 = (m.peeks(bomb + 0x114) / 65536, m.peeks(bomb + 0x118) / 65536)
        if res == 1 and first95 is None:
            first95 = t
        if st == 0 and t3:
            if not QUIET: print('t%03d the bomb slot is free' % t)
            break
rest = (m.peeks(bomb + 0x114) / 65536, m.peeks(bomb + 0x118) / 65536) if bomb and m.peeks(bomb + 0x10) else None
print('hero (%d, %d) %s: bomb at (%s) status 3 at t%s (throw at %d: %s) ; 0x95 first true after tick t%s (= K+%s, seen by the program at K+%s)' % (HX, HY, DIR, ('%.2f, %.2f' % pos3) if pos3 else '-', t3, SQ, 'ON CONTACT' if (t3 and t3 < SQ + 80) else 'full fuse', first95, (first95 - t3) if t3 and first95 else None, (first95 - t3 + 1) if t3 and first95 else None))

print('   hero hp %d -> %d, first change at t%s (= K+%s)' % (hp0, m.peeks(HERO + 0x14), hurt_at, (hurt_at - t3) if (hurt_at and t3) else None))
