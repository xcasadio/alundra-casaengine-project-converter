import sys
from m10lib import *
md = MapData(10)
HX = int(sys.argv[1])
m, STATS, blk = build(md, HX, 440, 'right', events=False)
pad = W.Pad(); hold = G.HOLD['right']
prev = None
t3 = None
for t in range(1, 340):
    h = hold if t <= 3 else 0
    if t == 4: h |= G.CIRCLE
    if t == 50: h |= G.SQUARE
    frame(m, pad, h, t, run_events=False)
    for i in range(1, 12):
        e = W.ent(i)
        if m.peeks(e + 0x68) == 2 and m.peeks(e + 0x10) == 3 and t3 is None: t3 = t
    hp = m.peeks(HERO + 0x14)
    words = [m.peeks(HERO + o) for o in range(0, 0x294, 4)]
    if prev is not None and t3 and t >= t3 + 18 and t <= t3 + 40:
        diff = [(hex(4 * i), prev[i], words[i]) for i in range(len(words)) if words[i] != prev[i] and 4 * i not in (0x114, 0x118, 0x11C)]
        if diff and (hp != 10 or True):
            print('t%d K+%d hp %d diff %s' % (t, t - t3, hp, diff[:14]))
    prev = words
