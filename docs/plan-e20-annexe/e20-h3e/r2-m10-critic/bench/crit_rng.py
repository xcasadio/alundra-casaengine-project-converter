"""crit_rng.py - critic: per-tick generator (0x80098708) changes in an integrated key (does anything draw?).  usage: python -B crit_rng.py HX HY DIR [walk=T0:DIR:N] [tail=N]"""
import sys
from m10run import *
RNG = 0x80098708
args = sys.argv[1:]
HX, HY, DIR = int(args[0]), int(args[1]), args[2]
walks = []; tail = 150
for a in args[3:]:
    k, v = a.split('=', 1)
    if k == 'walk':
        t0, d, n = v.split(':'); walks.append((int(t0), d, int(n)))
    elif k == 'tail':
        tail = int(v)
R = Run(HX, HY, DIR, flags=(215, 712), events=True)
m = R.m
print('seed', '%08X' % m.peek(RNG))
tmax = None
changed = []
for t in range(1, 3000):
    a = m.peek(RNG)
    row = R.step(pad_hold(t, DIR, walks=walks))
    b = m.peek(RNG)
    if a != b:
        changed.append((t, row['K'], '%08X' % a, '%08X' % b))
    if tmax is None and R.t3 is not None:
        tmax = R.t3 + tail
    if tmax is not None and t >= tmax:
        break
print('ticks run', t, 'K', R.t3, 'rng changes', len(changed))
for c in changed[:40]:
    print(c)
print('uninit', len(m.uninit_reads))
