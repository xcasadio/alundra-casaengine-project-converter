"""c_block_blast.py - critic: does the BLOCK of the record 14 (global sprite 25, (228, 408), z 144 once the program C[14] gave it gravity) react to the bomb of the rock arc?
A bomb posed at (274, 408, 80) by the real SpawnWarpEntity (fuse 2: status 3 at the tick 4), the block born before it, the hero far (400, 408), the per-frame step on.  Everything the block does is printed (status, animation, life, flags, position, touch pointer), plus the draws and sounds per tick.
usage: python -B c_block_blast.py OUT"""
import sys, os
sys.path.insert(0, os.path.join(os.path.dirname(os.path.abspath(__file__)), '..', 'bench'))
import r2lib as L
from r2lib import *
out = []
def run(bomb_x, grav):
    m, cells = make_world(14, (420, 408), 'down', indices=(1, 2, 25) + LOOT)
    blk = spawn_page(m, 0, 25, 228, 408, 144)
    b = spawn_page(m, 0, 2, bomb_x, 408, 80)
    m.poke(b + 0x274, 2)
    pad = W.Pad()
    out.append('SETUP block %#x type %d pos (228, 408, 144) flags %#x ; bomb at (%s, 408, 80) fuse 2 ; hero (420, 408)' % (blk, m.peeks(blk + 0x68), m.peek(blk + 0x6C) & 0xFFFF, bomb_x))
    prev = None
    for t in range(1, 70):
        m.tick_no = t
        j0 = len(m.journal)
        rng0 = m.peek(RNG)
        if grav:
            m.poke(blk + 0x6C, (m.peek(blk + 0x6C) | 0x100) & ~1)
        W.tick(m, pad, 0, check_pad=False)
        rng1 = m.peek(RNG)
        snd, fx, fx2 = snd_fx(m, j0)
        s = (m.peeks(blk + 0x10), m.peeks(blk + 0x14), m.peeks(blk + 0x88), m.peek(blk + 0x224), round(m.peeks(blk + 0x114) / 65536, 2), round(m.peeks(blk + 0x118) / 65536, 2), round(m.peeks(blk + 0x11C) / 65536, 2), m.peeks(blk + 0x1D0))
        bs = m.peeks(b + 0x10)
        if s != prev or snd or fx or rng0 != rng1:
            out.append('t%02d block(st,hp,anim,touch,x,y,z,prot)=%s bomb st=%d draws=%d snd=%s fx=%s' % (t, s, bs, draws(rng0, rng1), snd, [f[0] for f in fx]))
        prev = s
        m.poke(RNG, step(rng1))
    out.append('')
run(274, True)
run(274.6562, True)
open(sys.argv[1], 'w', encoding='utf-8', newline='\n').write('\n'.join(out) + '\n')
print('\n'.join(out))
