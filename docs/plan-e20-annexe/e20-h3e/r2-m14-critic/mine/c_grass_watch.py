"""c_grass_watch.py OUT - critic: the grass arc (bomb (684, 696), K = 5, seed posed at K, per-frame step) with the REAL placements spawned (r2_grass --others), every live entity watched each tick:
status, life, target animation, touch pointer (+0x224), position.  Prints the CHANGES of any entity other than the bomb and the hero, from the tick 5 to the tick 5 + 40, to see whether the explosion touches / wakes / kills any other entity.
usage: python -B c_grass_watch.py OUT"""
import sys, os
sys.path.insert(0, os.path.join(os.path.dirname(os.path.abspath(__file__)), '..', 'bench'))
import r2lib as L
from r2lib import *
import r2_grass as GR
out = []
for hero, seed in (((780, 696), 0x12345679), ((756, 696), 0x12345679)):
    state = {}
    def after_tick(m, t, state=state):
        for i in range(1, 64):
            e = W.ent(i)
            ty = m.peeks(e + 0x68)
            if not (m.peeks(e + 0x10) or ty):
                continue
            s = (ty, m.peeks(e + 0x10), m.peeks(e + 0x14), m.peeks(e + 0x88), m.peek(e + 0x224), round(m.peeks(e + 0x114) / 65536, 2), round(m.peeks(e + 0x118) / 65536, 2))
            if state.get(i) != s and t >= 5:
                out.append('t%02d (K%+d) slot%2d type %3d st=%d hp=%d anim=%d touch=%#x pos=(%.2f, %.2f)%s' % (t, t - 5, i, s[0], s[1], s[2], s[3], s[4], s[5], s[6], '' if i in state else '  [first seen]'))
            state[i] = s
    out.append('=== hero %s seed %08X, real placements spawned' % (hero, seed))
    r = GR.run(hero, (684, 696), seed=seed, N=45, others=True, out=lambda l: None, after_tick=after_tick)
    out.append('hurt %s hp_end %d cuts %s' % (r['hurt'], r['hp_end'], sorted(c for _, c in r['cuts'])))
open(sys.argv[1], 'w', encoding='utf-8', newline='\n').write('\n'.join(out) + '\n')
print('\n'.join(out))
