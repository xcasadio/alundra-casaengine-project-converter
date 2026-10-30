"""c_pickup.py OUT - critic: the pickup envelope of the medium heart (global sprite 115, item 0x55) lying on the ground (z 80 = the plateau of the rock approach, cell height byte 5) against the standing hero (hp 5, standing at (327, 408), pad 0)
on the REAL cells of the map 14, the 11 'ordinary play' bytes at 0 (as drive_final_uninit).  Item offsets (dx, dy, dz) from the hero; result = tick of the status 4 / hp.
usage: python -B c_pickup.py OUT"""
import sys, os
sys.path.insert(0, os.path.join(os.path.dirname(os.path.abspath(__file__)), '..', 'bench'))
import r2lib as L
from r2lib import *
import r2_rock as RK
ORD = [0x80152F08 + i for i in range(4)] + [0x801ECA3C + i for i in range(4)] + [0x801EBBCA + i for i in range(2)] + [0x801EBB40]
HX, HY, HZ = 327, 408, 80
def trial(dx, dy, dz=0, ticks=40):
    cells, by = mapcells(14)
    m, STATS = G.make(0x23, hero_px=(HX, HY), cells=cells, hero_dir=G.DIRS['left'], indices=(1, 2, 115), hp=5)
    m.poke(HERO + 0x11C, (cells(HX // 24, HY // 16)[0] << 20) + 1)
    m.poke(HERO + 0x14, 5)
    for a in ORD:
        m.poke8(a, 0)
    it = G.spawn_global(m, 115, HX + dx, HY + dy, ((HZ + dz) << 16) + 1)
    pad = W.Pad()
    res = None
    for t in range(1, ticks + 1):
        m.tick_no = t
        W.tick(m, pad, 0, check_pad=False)
        st = m.peeks(it + 0x10)
        if st in (0, 4) and res is None:
            res = (t, st, m.peeks(HERO + 0x14))
    return res, m.peeks(it + 0x11C) / 65536, m.peeks(HERO + 0x14)
out = []
for dx in list(range(0, 31, 1)):
    out.append('item at hero%+d, dy 0, dz 0 : %s' % (-dx, trial(-dx, 0)))
for dy in range(-24, 25, 2):
    out.append('item at hero dx 0, dy %+d, dz 0 : %s' % (dy, trial(0, dy)))
for dz in (-32, -16, -8, 0, 8, 16, 24, 32, 48):
    out.append('item at hero dx 0, dy 0, dz %+d : %s' % (dz, trial(0, 0, dz)))
open(sys.argv[1], 'w', encoding='utf-8', newline='\n').write('\n'.join(out) + '\n')
print('\n'.join(out))
