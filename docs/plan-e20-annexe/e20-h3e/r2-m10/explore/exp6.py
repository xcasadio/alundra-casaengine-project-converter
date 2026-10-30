import sys
from m10lib import *
md = MapData(10)
m, STATS, blk = build(md, 156, 440, 'right', events=True)
pad = W.Pad()
PR = {0x800815ec, 0x800815fc, 0x8003c840, 0x80081ffc}
first_unin = {}
orig = m.exec1
def cstr(a):
    s = bytearray()
    for i in range(80):
        b = m.ram[(a + i) & 0x1FFFFFFF]
        if b == 0: break
        s.append(b)
    return s.decode('latin1')
def wrapped(pc, w):
    if pc in PR:
        print('t%d print fn %08x called, a0 string=%r a1=%08x ra=%08x' % (m.tick_no, pc, cstr(m.r[4]), m.r[5], m.r[31]))
    return orig(pc, w)
m.exec1 = wrapped
seen = set()
hold = G.HOLD['right']
for t in range(1, 330):
    h = hold if t <= 3 else 0
    if t == 4: h |= G.CIRCLE
    if t == 50: h |= G.SQUARE
    n0 = len(m.uninit_reads)
    frame(m, pad, h, t)
    for k in m.uninit_reads:
        if k not in seen:
            seen.add(k)
            print('t%d NEW uninit read pc=%08x addr=%08x size=%d' % (t, k[0], k[1], k[2]))
