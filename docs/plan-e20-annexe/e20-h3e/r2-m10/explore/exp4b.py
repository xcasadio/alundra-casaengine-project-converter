import sys
from m10lib import *
import k_rock95 as R
md = MapData(10)
spawn_block = int(sys.argv[1]) if len(sys.argv) > 1 else 1
m, STATS, blk = build(md, 156, 440, 'right', events=False, spawn_block=bool(spawn_block))
op = R.OPERANDS[10]
for i, v in enumerate(op + [0xFF]):
    m.poke8(R.PROG + i, v)
m.poke(R.PCCELL, R.PROG)
m.zero(R.STATE, 0x40)
pad = W.Pad()
hold = G.HOLD['right']
bomb = None; t3 = None
for t in range(1, 340):
    h = hold if t <= 3 else 0
    if t == 4: h |= G.CIRCLE
    if t == 50: h |= G.SQUARE
    frame(m, pad, h, t, run_events=False)
    if bomb is None:
        for i in range(1, 12):
            e = W.ent(i)
            if m.peeks(e + 0x68) == 2 and m.peeks(e + 0x10): bomb = e
    if bomb:
        if m.peeks(bomb + 0x10) == 3 and t3 is None: t3 = t
        if t3 and 255 <= t <= 275:
            atk_before = m.peek(bomb + 0x1C8)
            r_bomb = R.call95(m, bomb)
            print('  atk before call', hex(atk_before), 'after', hex(m.peek(bomb + 0x1C8)), 'status', m.peeks(bomb+0x10))
            r_blk = None
            if blk:
                m.poke(R.PCCELL, R.PROG); m.zero(R.STATE, 0x40)
                m.poke(R.STATE + 0x2C, 0xDEAD)
                m.call(0x800407C0, blk, blk, R.PCCELL, R.STATE)
                r_blk = m.peek(R.STATE + 0x2C)
            print('t%d K+%d bomb flags %#x box1d4 %d atk %#x stored box %s status %d : 0x95(a0=bomb)=%d 0x95(a0=block)=%s program Result=%d' % (t, t - t3, m.peek(bomb + 0x6C), m.peeks(bomb + 0x1D4), m.peek(bomb + 0x1C8), [m.peeks(bomb + o) // 65536 for o in (0x1FC, 0x200, 0x204, 0x214, 0x218, 0x21C)], m.peeks(bomb + 0x10), r_bomb, r_blk, m.peeks(blk + 0x260) if blk else -1))
