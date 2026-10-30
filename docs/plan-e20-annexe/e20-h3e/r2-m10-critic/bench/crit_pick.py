"""crit_pick.py - critic: the boxes the pickup native 0x8007C174 compares (hero/child +0x1d8..0x1e0 origins, +0x1f0..0x1f8 sizes, raw 16.16) at the ticks around the gain.  usage: python -B crit_pick.py HX HY DIR [walk=...]"""
import sys
from m10run import *
args = sys.argv[1:]
HX, HY, DIR = int(args[0]), int(args[1]), args[2]
walks = []
for a in args[3:]:
    k, v = a.split('=', 1)
    if k == 'walk':
        t0, d, n = v.split(':'); walks.append((int(t0), d, int(n)))
R = Run(HX, HY, DIR, flags=(215, 712), events=True)
m = R.m
def box(e):
    return tuple(m.peeks(e + o) for o in (0x1d8, 0x1dc, 0x1e0)), tuple(m.peeks(e + o) for o in (0x1f0, 0x1f4, 0x1f8))
mon0 = R.money()
for t in range(1, 500):
    row = R.step(pad_hold(t, DIR, walks=walks))
    if R.child is not None and row['cst']:
        c = R.child
        hb, hs = box(HERO)
        cb, cs = box(c)
        print('t%d K%+d money %d child(st %d x %.2f y %.2f z %.2f gr %s) pickupAI state27c=%d timer278=%d kind274=%d b8=%d hero(%.2f,%.2f,z %.2f)' % (t, row['K'], row['money'], row['cst'], row['cx'], row['cy'], row['cz'], row['cgr'], m.peeks(c + 0x27c), m.peeks(c + 0x278), m.peeks(c + 0x274), m.peeks(c + 0xb8), row['hx'], row['hy'], row['hz']))
        print('      hero box o=%s s=%s | child box o=%s s=%s   (/65536 px: hero o=%s s=%s child o=%s s=%s)' % (hb, hs, cb, cs, tuple('%.3f' % (v / 65536.0) for v in hb), tuple('%.3f' % (v / 65536.0) for v in hs), tuple('%.3f' % (v / 65536.0) for v in cb), tuple('%.3f' % (v / 65536.0) for v in cs)))
    if row['money'] != mon0:
        print('MONEY', mon0, '->', row['money'], 'at t', t, 'K', row['K']); break
    if R.t3 and row['K'] is not None and row['K'] > 140: break
