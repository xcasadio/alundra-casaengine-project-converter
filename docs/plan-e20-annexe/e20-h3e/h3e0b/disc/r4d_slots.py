"""r4d_slots.py - who is the second bomb of (r4d): the slot, the status and the count word around its birth, in both phases of the oracle.
A reading copy of r2-main/m10_reload_nopick.py, mode noreload. usage: python -B r4d_slots.py BENCH"""
import os
import sys

BENCH = sys.argv[1]
os.chdir(BENCH)
sys.path.insert(0, BENCH)
from m10run import *  # noqa: E402,F401,F403

HX = 156
WALKS = [(60, 'left', 40)]
COUNT = 0x80134360


def state(m):
    row = []
    for i in range(1, 32):
        e = W.ent(i)
        st = m.peeks(e + 0x10)
        if st:
            row.append("%d:s%d/f20=%d/t68=%d/p0c=%#x" % (i, st, m.peeks(e + 0x20), m.peeks(e + 0x68), m.peek(e + 0x0C) & 0xFFFFFFFF))
    return row


def one_pass(R, label):
    R.rows = []
    R.t3 = None
    R.bomb = None
    R.child = None
    R.t = 0
    walks = list(WALKS)
    tmax = None
    for t in range(1, 3000):
        before = R.m.peek(COUNT)
        r = R.step(pad_hold(t, 'right', walks=walks))
        if t <= 8 or (R.t3 is not None and t <= R.t3 + 1 and t >= R.t3 - 2):
            bslot = (R.bomb - HERO) // 0x294 if R.bomb else None
            print("%s t%d count %d -> %d bomb slot %s bst %s bz %.2f bcar %s t3 %s" % (label, t, before, R.m.peek(COUNT), bslot, r['bst'], r['bz'], r['bcar'], R.t3))
            print("   ", " ".join(state(R.m)))
        if tmax is None and R.t3 is not None:
            tmax = R.t3 + 150
        if tmax is not None and t >= tmax:
            break


R = Run(HX, 440, 'right', flags=(215, 712), events=True)
one_pass(R, "P1")
print("--- end of phase 1:", " ".join(state(R.m)))
one_pass(R, "P2")
