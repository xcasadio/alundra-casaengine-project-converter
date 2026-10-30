import sys
from m10run import *
RNG = 0x80098708
R = Run(156, 440, 'right', flags=(215, 712), events=True)
m = R.m
log = []
orig = m.ww
def ww(a, v):
    if (a & 0x1FFFFFFF) == (RNG & 0x1FFFFFFF):
        log.append((m.tick_no, m.cur_pc, m.r[31] & M32, m.r[4] & M32))
    return orig(a, v)
m.ww = ww
for t in range(1, 260):
    R.step(pad_hold(t, 'right'))
for l in log:
    print('tick %d pc %08x ra %08x a0 %08x' % l)
