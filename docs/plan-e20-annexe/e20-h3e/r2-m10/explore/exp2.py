import sys
from m10lib import *
md = MapData(10)
which = [int(x) for x in sys.argv[1].split(',')] if len(sys.argv) > 1 else None
m, STATS, blk = build(md, 156, 440, "right", events=True, event_filter=(lambda i, e: which is None or i in which), flags_raised=[int(x) for x in sys.argv[2].split(",") if x] if len(sys.argv) > 2 else [215, 712], indices=(1, 2, 25, 100, 247))
pcs = []
orig = m.exec1
def wrapped(pc, w):
    pcs.append(pc)
    if len(pcs) > 40: pcs.pop(0)
    return orig(pc, w)
m.exec1 = wrapped
pad = W.Pad()
for t in range(1, 6):
    try:
        frame(m, pad, 0, t)
    except Exception as ex:
        print('t', t, 'EXC', ex)
        print([hex(p) for p in pcs[-25:]])
        break
    print('t', t, 'items', [m.peeks(STATS+4*i) for i in range(8)])
print('uninit', sorted((hex(a), hex(b), n) for (a, b, n) in m.uninit_reads)[:10])
