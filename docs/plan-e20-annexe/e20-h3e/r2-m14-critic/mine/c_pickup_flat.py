"""c_pickup_flat.py OUT - critic: the pickup envelope of the medium heart (global sprite 115) on a FLAT field (all cells height byte 5, 80 px), hero standing at (300, 300) hp 5, hero facing left, pad 0, ordinary-play bytes 0.
One axis at a time (the other offset 0), plus a few diagonals.  Result: the tick at which the item reaches status 4 (None = not picked in 40 ticks)."""
import sys, os
sys.path.insert(0, os.path.join(os.path.dirname(os.path.abspath(__file__)), '..', 'bench'))
import r2lib as L
from r2lib import *
ORD = [0x80152F08 + i for i in range(4)] + [0x801ECA3C + i for i in range(4)] + [0x801EBBCA + i for i in range(2)] + [0x801EBB40]
HX, HY = 300, 300
cells, _ = mapcells('flat5')
def trial(dx, dy, facing='left'):
    m, STATS = G.make(0x23, hero_px=(HX, HY), cells=cells, hero_dir=G.DIRS[facing], indices=(1, 2, 115), hp=5)
    m.poke(HERO + 0x11C, (5 << 20) + 1)
    m.poke(HERO + 0x14, 5)
    for a in ORD:
        m.poke8(a, 0)
    it = G.spawn_global(m, 115, HX + dx, HY + dy, (5 << 20) + 1)
    pad = W.Pad()
    for t in range(1, 41):
        m.tick_no = t
        W.tick(m, pad, 0, check_pad=False)
        if m.peeks(it + 0x10) in (0, 4):
            return t
    return None
out = []
for dx in range(-24, 25):
    out.append('dx %+3d dy   0 : %s' % (dx, trial(dx, 0)))
for dy in range(-24, 25):
    out.append('dx   0 dy %+3d : %s' % (dy, trial(0, dy)))
for dx, dy in ((10, 8), (-10, 8), (10, -4), (-10, -4), (14, 10), (-14, 10), (14, -5), (-14, -5)):
    out.append('dx %+3d dy %+3d : %s' % (dx, dy, trial(dx, dy)))
open(sys.argv[1], 'w', encoding='utf-8', newline='\n').write('\n'.join(out) + '\n')
print('\n'.join(out))
