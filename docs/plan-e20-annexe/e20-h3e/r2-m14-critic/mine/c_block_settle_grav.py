"""c_block_settle_grav.py - critic (variant with the program C[14] flags applied each tick before the tick): the block of the record 14 (global sprite 25, pixel (228, 408), record Height 20 = 160 px) born by the real SpawnWarpEntity on the real cells, left alone: its z every tick (the program C[14] is NOT run: it sets entity flags the oracle does not play).
usage: python -B c_block_settle.py OUT"""
import sys, os
sys.path.insert(0, os.path.join(os.path.dirname(os.path.abspath(__file__)), '..', 'bench'))
import r2lib as L
from r2lib import *
out = []
for z0 in (160, 144, 200):
    m, cells = make_world(14, (400, 408), 'down', indices=(1, 2, 25) + LOOT)
    e = spawn_page(m, 0, 25, 228, 408, z0)
    GRAV = True
    pad = W.Pad()
    out.append('SETUP block born at (228, 408, z %d) ; cell (9, 25) height byte %d ; slot %#x type %d' % (z0, cells(9, 25)[0], e, m.peeks(e + 0x68)))
    prev = None
    for t in range(1, 121):
        m.tick_no = t
        m.poke(e + 0x6C, (m.peek(e + 0x6C) | 0x100) & ~1)     # the program C[14] each tick: 0x2B clear ClassA, 0x62 [128, 0, 1] set 0x0100 (Gravity)
        W.tick(m, pad, 0, check_pad=False)
        m.poke(RNG, step(m.peek(RNG)))
        s = (round(m.peeks(e + 0x114) / 65536, 3), round(m.peeks(e + 0x118) / 65536, 3), round(m.peeks(e + 0x11C) / 65536, 3), m.peeks(e + 0x10), m.peek(e + 0x6C) & 0xFFFF, m.peeks(e + 0x138) / 65536)
        if s != prev or t in (1, 120):
            out.append('t%03d pos/z/status/flags/ground %s' % (t, s))
        prev = s
open(sys.argv[1], 'w', encoding='utf-8', newline='\n').write('\n'.join(out) + '\n')
print('\n'.join(out))
