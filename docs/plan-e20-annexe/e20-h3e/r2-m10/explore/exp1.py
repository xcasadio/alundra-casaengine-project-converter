import sys
from m10lib import *
md = MapData(10)
m, STATS, blk = build(md, 156, 440, 'right', events=False)
print('block slot', hex(blk), 'status', s(m, blk+0x10), 'type', s(m, blk+0x68), 'rec', s(m, blk+0x48), 'prog idx', [s(m, blk+0x4C+4*k) for k in range(6)], 'pos', pos(m, blk), 'self', hex(m.peek(blk+0x230)))
print('native +0x70', s(m, blk+0x70), 'flags %#x' % m.peek(blk+0x6C), 'size', s(m, blk+0x1e4), s(m, blk+0x1e8), s(m, blk+0x1ec))
print('uninit', m.uninit_reads)
pad = W.Pad()
for t in range(1, 40):
    frame(m, pad, 0, t, run_events=False)
    print('t%02d blk st %d pos %s letter %d pc %#x +0x234 %#x res %d  flags %#x' % (t, s(m, blk+0x10), tuple('%.2f' % v for v in pos(m, blk)), s(m, blk+0x228), m.peek(blk+0x238), m.peek(blk+0x234), s(m, blk+0x260), m.peek(blk+0x6C)))
print('uninit', sorted(m.uninit_reads.items())[:10])
