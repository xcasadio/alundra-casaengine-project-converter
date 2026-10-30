import sys
from m10lib import *
md = MapData(10)
m, STATS, blk = build(md, 156, 440, 'right', events=True, flags_raised=[])
pad = W.Pad()
calls = []
orig = m.exec1
def wrapped(pc, w):
    br = orig(pc, w)
    if br is not None and br[0] == 'j':
        op = w >> 26
        if op == 3 or (op == 0 and (w & 63) == 9):
            calls.append((pc, br[1]))
    return br
m.exec1 = wrapped
hold = G.HOLD['right']
for t in range(1, 60):
    h = hold if t <= 3 else 0
    try:
        frame(m, pad, h, t)
    except Exception as ex:
        print('t', t, 'EXC', ex)
        print([(hex(a), hex(b)) for a, b in calls[-14:]])
        break
