"""crit_rect.py - critic: my own evaluation of the 0x95 rectangle (read in 0x800407C0) on the END-OF-TICK memory of EVERY entity slot, compared with the Result word of the rock program tick by tick.
rect origin (216,416,0) px, extents (72,48,72 = the x extent for z).  usage: python -B crit_rect.py HX HY DIR [allspawn=1]"""
import sys, functools
import m10run
from m10run import *
args = sys.argv[1:]
HX, HY, DIR = int(args[0]), int(args[1]), args[2]
ALL = 'allspawn=1' in args
if ALL:
    m10run.build = functools.partial(m10run.build, indices=(1, 2, 25, 100, 247, 254))
R = Run(HX, HY, DIR, flags=(215, 712), events=True, spawn_block=not ALL)
m = R.m
if ALL:
    for i, e in enumerate(R.md.entities):
        if not e: continue
        p = m.call(SPAWN_REC, 0, i, 0) & M32
        if i == 104: R.blk = p
    m.uninit_reads.clear()
SC = 65536
OX, OY, OZ = 216 * SC, 416 * SC, 0
EX, EY, EZ = 72 * SC, 48 * SC, 72 * SC
NIB = m.peek(0x80098FA7) & 0xFF
MASK = 0x0808
def ax(d, e0, s):
    return (d < e0) if d >= 0 else (-d < s + 1)
def inrect(m, e):
    st = m.peeks(e + 0x10)
    if st not in (2, 3): return False
    if m.peeks(e + 0x20) != 0: return False
    if m.peeks(e + 0x1d4) == 0: return False
    p = m.peek(e + 0x1c8)
    if p == 0: return False
    b = m.peek8(p) if hasattr(m, 'peek8') else (m.peek(p & ~3) >> (8 * (p & 3))) & 0xFF
    if b == 0: return False
    if (m.peeks(e + 0x6c) & MASK) == 0: return False
    if (b & 0xF) != NIB: return False
    x, y, z = m.peeks(e + 0x1fc), m.peeks(e + 0x200), m.peeks(e + 0x204)
    sx, sy, sz = m.peeks(e + 0x214), m.peeks(e + 0x218), m.peeks(e + 0x21c)
    return ax(x - OX, EX, sx) and ax(y - OY, EY - 1 + 1, sy) and ax(z - OZ, EX, sz)
tmax = None
prev_in = set()
first_in = None
print('t K res | slots overlapping (mine) at END of the tick')
for t in range(1, 3000):
    row = R.step(pad_hold(t, DIR))
    cur = {i for i in range(0, 64) if m.peeks(W.ent(i) + 0x10) and inrect(m, W.ent(i))}
    if R.t3 and row['K'] is not None and (row['K'] >= 12 and row['K'] <= 32):
        print('t%d K%+d res=%d ops=%s | mine now=%s  (bomb box o=(%.2f,%.2f,%.2f) s=(%.2f,%.2f,%.2f))' % (t, row['K'], row['res'], ','.join('%02X' % o for o in row['ops']), sorted(cur), 
            *(v / SC for v in (m.peeks(R.bomb + 0x1fc), m.peeks(R.bomb + 0x200), m.peeks(R.bomb + 0x204), m.peeks(R.bomb + 0x214), m.peeks(R.bomb + 0x218), m.peeks(R.bomb + 0x21c))) ) if R.bomb else '')
    if R.t3 and tmax is None:
        tmax = R.t3 + 34
    if tmax and t >= tmax: break
