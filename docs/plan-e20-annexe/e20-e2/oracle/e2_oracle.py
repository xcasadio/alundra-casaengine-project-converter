"""e2_oracle.py - E20.e2 T0 (c): replay of the E20.d run groups G1 to G10 and the E20.i swim groups W1 to W10 on the REAL code of ALUN_CD.EXE (France), with the effect
reservoir of the dust probe (a pool of distinct zeroed slots, so the forces the native code writes after CreateEffect 0x8003BDD8 are readable) and a log PER TICK:
the sounds, the effects created (id, x, y, z, the slot forces +0x54/+0x58/+0x5C, the slot index), the generator word before and after the tick, the number of draws.
NEW FILE.  Nothing in base/ (the E20.d harness, copied unchanged) is edited: the run functions of rscen.py and sscen.py are replaced here by a wrapper that adds the pool and
writes <out>/<group>/<name>.dust.txt; the standard traces (.txt/.json) are NOT written (a md5 of each trace text is kept in trace-md5.txt, to be compared with the E20.d outputs).
usage:  python -B -I e2_oracle.py <outdir> [G1 .. G10 W1 .. W10]        (no group: all twenty)
"""
import hashlib
import os
import sys

HERE = os.path.dirname(os.path.abspath(__file__))
sys.path.insert(0, r'C:\Users\casad\AppData\Roaming\Python\Python314\site-packages')   # capstone lives in the user site (python -I ignores it)
BASE = os.path.join(HERE, 'base')
sys.path.insert(0, os.path.join(BASE, 'tools'))
sys.path.insert(0, BASE)
sys.path.insert(0, HERE)
import dust_probe as D
import rworld as R
import rscen as RS
import sscen as SS
from machine import M32, s32

OUT = [None]
MD5 = []
CAP = [None]            # reservoir capacity of the pool (None = unlimited; 0 = every CreateEffect answers 0, the full reservoir)


def pool_setup(prev, cap=None):
    def setup(m):
        if prev:
            prev(m)
        D.install_pool(m)
        if cap is not None:
            orig = m.hooks[0x8003BDD8]

            def f(mm):
                if len(D.CREATED) >= cap:               # the full reservoir: 0 and no draw (CreateEffect 0x8003BDD8)
                    mm.journal.append((mm.tick_no, 'effect_refused', [mm.r[4] & M32, mm.r[5] & M32, mm.r[6] & M32, mm.r[7] & M32]))
                    mm.r[2] = 0
                    return
                orig(mm)
            m.hooks[0x8003BDD8] = f
    return setup


def tick_lines(res):
    m = res['machine']
    by_tick = {}
    for c in D.CREATED:
        by_tick.setdefault(c['tick'], []).append(c)
    lines = []
    prev_rng = res['pre']['rng']
    for r in res['rows']:
        t = r['tick']
        h = r['hero']
        d = D.draws(prev_rng, r['rng'])
        ev = []
        for it in r['journal']:
            if it[0] == 'sound':
                ev.append('snd%d' % it[1][0])
            elif it[0] == 'effect_refused':
                ev.append('REFUSED(id=%d)' % s32(it[1][1]))
        for c in by_tick.get(t, []):
            sl = c['slot']
            idx = (sl - D.POOL0) // 0x100
            ev.append('FX%d#%d@(%d,%d,%d)[F=%d,%d,%d] ctx(state=%02X fc=%d b0=%d face=%d slope=%d hfx=%d hfy=%d)' % (
                s32(c['args'][1]), idx, m.peeks(sl + 0x3C), m.peeks(sl + 0x40), m.peeks(sl + 0x44), m.peeks(sl + 0x54), m.peeks(sl + 0x58), m.peeks(sl + 0x5C),
                c['hero_state'] & 0xFF, c['hero_fc'], c['hero_b0'], c['hero_face'], c['hero_slope'], c['hero_fx'], c['hero_fy']))
        lines.append('t%3d %-5s %02X>%02X fc=%-3d b0=%d face=%d sl=%d F=(%d,%d,%d) rng %08X>%08X d=%d %s' % (
            t, R.hold_str(r['hold']), h['anim_target'] & 0xFF, h['anim_cur'] & 0xFF, h['cnt1c'], h['b0_complete'], h['facing'], h['slope'], h['force_x'], h['force_y'], h['force_z'],
            prev_rng, r['rng'], d, ' '.join(ev)))
        prev_rng = r['rng']
    return lines


def run_logged(spec, sub=''):
    spec = dict(spec)
    spec['setup'] = pool_setup(spec.get('setup'), CAP[0])
    res = R.run_r(spec)
    head = ['# %s: %s' % (spec['name'], spec.get('desc', '')), '# start rng %08X; one line per tick; FX<id>#<slot>@(x,y,z of the slot)[forces +0x54,+0x58,+0x5C]; ctx = the hero at the call' % res['pre']['rng']]
    d = os.path.join(OUT[0], sub) if sub else OUT[0]
    os.makedirs(d, exist_ok=True)
    with open(os.path.join(d, spec['name'] + '.dust.txt'), 'w', encoding='utf-8', newline='\n') as f:
        f.write('\n'.join(head + tick_lines(res)) + '\n')
    txt = R.trace_text(res, with_targets=bool(res['rows'] and res['rows'][0]['targets']))
    MD5.append('%s/%s %s' % (sub, spec['name'], hashlib.md5(txt.encode('utf-8')).hexdigest()))
    return res


RS.run = lambda spec, sub='', quiet=False: run_logged(spec, sub)
SS.run = lambda spec, sub='': run_logged(spec, sub)
SS.RS.run = RS.run


def main(argv):
    OUT[0] = os.path.abspath(argv[0])
    os.makedirs(OUT[0], exist_ok=True)
    groups = argv[1:] or list(RS.GROUPS) + list(SS.GROUPS)
    for g in groups:
        (RS.GROUPS.get(g) or SS.GROUPS[g])()
        del RS.LOG[:]
        del SS.LOG[:]
    with open(os.path.join(OUT[0], 'trace-md5-%s.txt' % '_'.join(groups)), 'w', encoding='utf-8', newline='\n') as f:
        f.write('\n'.join(sorted(MD5)) + '\n')


if __name__ == '__main__':
    main(sys.argv[1:])
