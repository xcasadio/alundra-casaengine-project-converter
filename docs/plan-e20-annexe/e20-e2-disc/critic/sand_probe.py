"""sand_probe.py - measures the sand branch (states 0x23, 0x24) of CreatePlayerAnimationEffects on the emulator copy by poking the state and a force before tick 1 (the states are reachable in the game only with the sand cape, E20.h2)."""
import os, sys
HERE = os.path.dirname(os.path.abspath(__file__))
sys.path.insert(0, HERE)
import dust_probe as D
import rworld as R
from machine import s32

def make(state, fx):
    def setup(m):
        D.install_pool(m)
        m.poke(R.HERO + 0x88, state)
        m.poke(R.HERO + 0xC4, fx & 0xFFFFFFFF)
    return setup

for state in (0x23, 0x24):
    spec = dict(name='P-sand-%02X' % state, desc='state poked to 0x%02X with ForceX 100000 before tick 1, 17 ticks, nothing held' % state, hero_px=(624, 480), n=17, pad=[(1, 0)])
    spec['setup'] = make(state, 100000)
    res = R.run_r(spec)
    m = res['machine']
    prev = res['pre']['rng']
    print('#', spec['desc'])
    for r in res['rows']:
        evs = [c for c in D.CREATED if c['tick'] == r['tick']]
        d = D.draws(prev, r['rng']); prev = r['rng']
        for c in evs:
            sl = c['slot']
            print('t%2d state(call)=%02X fc=%d draws=%d FX%d args(x,y,z)=(%d,%d,%d) slot: pos=(%d,%d,%d) F=(%d,%d,%d)' % (
                r['tick'], c['hero_state'] & 0xFF, c['hero_fc'], d, s32(c['args'][1]), s32(c['args'][3]), s32(c['args'][4]), s32(c['args'][5]),
                m.peeks(sl + 0x3C), m.peeks(sl + 0x40), m.peeks(sl + 0x44), m.peeks(sl + 0x54), m.peeks(sl + 0x58), m.peeks(sl + 0x5C)))
