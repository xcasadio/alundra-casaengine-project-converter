import sys
from m10lib import *
md = MapData(10)
m, STATS, blk = build(md, 156, 440, 'right', events=True)
pad = W.Pad()
calls = []
orig = m.exec1
seen = set()
def wrapped(pc, w):
    br = orig(pc, w)
    if br is not None and br[0] == 'j':
        op = w >> 26
        if op == 3 or (op == 0 and (w & 63) == 9):
            calls.append((m.tick_no, pc, br[1]))
    for k in list(m.uninit_reads):
        if k not in seen:
            seen.add(k)
            print('t%d uninit pc=%08x addr=%08x size=%d ; last calls: %s' % (m.tick_no, k[0], k[1], k[2], [(hex(a), hex(b)) for (_, a, b) in calls[-10:]]))
            print('   regs a0..a3', [hex(x) for x in m.r[4:8]], 'ra', hex(m.r[31]))
    return br
m.exec1 = wrapped
hold = G.HOLD['right']
for t in range(1, 330):
    h = hold if t <= 3 else 0
    if t == 4: h |= G.CIRCLE
    if t == 50: h |= G.SQUARE
    frame(m, pad, h, t)
    if t == 307:
        # entities alive
        print('slots', [(i, m.peeks(W.ent(i)+0x10), m.peeks(W.ent(i)+0x68), hex(m.peek(W.ent(i)+0x64))) for i in range(0, 16) if m.peeks(W.ent(i)+0x10)])
