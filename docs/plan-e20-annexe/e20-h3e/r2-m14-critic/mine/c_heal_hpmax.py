"""c_heal_hpmax.py OUT - critic: what the medium heart (global sprite 115) heals as a function of the hero's maximum life (+0x18 of the hero entity; the report's value +2 is for the oracle's HpMax).
The hero stands on the flat field (300, 300), hp 1 (or 3), the heart lies at his feet; the hero's life is read before and 10 ticks after."""
import sys, os
sys.path.insert(0, os.path.join(os.path.dirname(os.path.abspath(__file__)), '..', 'bench'))
import r2lib as L
from r2lib import *
ORD = [0x80152F08 + i for i in range(4)] + [0x801ECA3C + i for i in range(4)] + [0x801EBBCA + i for i in range(2)] + [0x801EBB40]
cells, _ = mapcells('flat5')
out = []
def trial(hpmax, hp0):
    m, STATS = G.make(0x23, hero_px=(300, 300), cells=cells, hero_dir=G.DIRS['left'], indices=(1, 2, 115), hp=hp0)
    m.poke(HERO + 0x11C, (5 << 20) + 1)
    hm0 = m.peeks(HERO + 0x18)
    m.poke(HERO + 0x18, hpmax)
    m.poke(HERO + 0x14, hp0)
    for a in ORD:
        m.poke8(a, 0)
    it = G.spawn_global(m, 115, 300, 300, (5 << 20) + 1)
    pad = W.Pad()
    for t in range(1, 31):
        m.tick_no = t
        W.tick(m, pad, 0, check_pad=False)
    return hm0, m.peeks(HERO + 0x14), m.peeks(it + 0x10)
for hpmax in (4, 8, 10, 11, 12, 16, 20, 24, 40):
    hm0, hp, st = trial(hpmax, 1)
    out.append('HpMax written %2d (the oracle world had %s) : hp 1 -> %d (item status %d) : gain %d' % (hpmax, hm0, hp, st, hp - 1))
open(sys.argv[1], 'w', encoding='utf-8', newline='\n').write('\n'.join(out) + '\n')
print('\n'.join(out))
