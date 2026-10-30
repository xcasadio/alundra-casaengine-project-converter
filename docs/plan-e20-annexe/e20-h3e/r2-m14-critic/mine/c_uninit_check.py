"""c_uninit_check.py - critic: the number of uninitialised-read sites (machine.uninit_reads) of a sample of my additions, with the 'ordinary play' bytes written 0 as in drive_final_uninit."""
import sys, os
sys.path.insert(0, os.path.join(os.path.dirname(os.path.abspath(__file__)), '..', 'bench'))
import r2lib as L
from r2lib import *
import r2_rock as RK
import r2_bean as B
ORD = [0x80152F08 + i for i in range(4)] + [0x801ECA3C + i for i in range(4)] + [0x801EBBCA + i for i in range(2)] + [0x801EBB40]
holder = []
def init0(m):
    holder.append(m)
    for a in ORD:
        m.poke8(a, 0)
# rock sample with the ordinary-play init, block z 152, walk margin, scan point
RK.BLOCK = (228, 408, 152 << 16)
ev = RK.run(300, out=lambda l: None, post_world=init0)
print('rock blockz 152 x=300 : uninit sites', len(holder[-1].uninit_reads), 'picked', ev['picked'])
RK.BLOCK = (228, 408, 144 << 16)
for x, walk in ((315, []), (329, []), (312, [(320, 325, 'left')])):
    ev = RK.run(x, out=lambda l: None, post_world=init0, walk=walk)
    print('rock x=%d walk=%s : uninit sites %d picked %s' % (x, walk, len(holder[-1].uninit_reads), ev['picked']))
ev = B.run((540, 472), (540, 552), (573.5, 552), quiet=True, out=lambda l: None, nticks=60, post_world=init0)
print('bean frac edge : uninit sites', len(holder[-1].uninit_reads))
