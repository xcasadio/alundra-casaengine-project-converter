"""dust_probe.py - read-only probe of CreatePlayerAnimationEffects (0x8002FB14) on a COPY of the E20.d run oracle (oracle/base).

For each scenario: runs the real code of ALUN_CD.EXE (France) in the MIPS emulator, replaces the dummy effect stub by a pool of distinct zeroed slots
(so the forces the native code writes after 0x8003BDD8 are readable), and prints per tick: state, forces, counter +0x1C, the sounds, the effects
created (id, position, slot forces +0x54/+0x58/+0x5C), the number of generator draws of the tick (the LCG stepped forward from the word before).
Nothing is written outside this folder.  usage: python -I dust_probe.py [scenario ...]
"""
import os
import sys

HERE = os.path.dirname(os.path.abspath(__file__))
sys.path.insert(0, r'C:\Users\casad\AppData\Roaming\Python\Python314\site-packages')   # capstone lives in the user site (python -I ignores it)
BASE = os.path.join(HERE, 'oracle', 'base')
sys.path.insert(0, os.path.join(BASE, 'tools'))
sys.path.insert(0, BASE)
import rworld as R
import c1world as C
from machine import M32, s32

A_ = 0x7D2B89DD
C_ = 0xE06A02E7
POOL0 = 0x801F0000
CREATED = []


def lcg(x):
    return (x * A_ + C_) & M32


def install_pool(m):
    nxt = [POOL0]
    del CREATED[:]

    def f(mm):
        sp = mm.r[29]
        args = [mm.r[4], mm.r[5], mm.r[6], mm.r[7]] + [mm.peek(sp + 0x10 + 4 * i) for i in range(6)]
        slot = nxt[0]
        nxt[0] += 0x100
        mm.zero(slot, 0x100)
        mm.poke(slot + 0x3C, args[3])
        mm.poke(slot + 0x40, args[4])
        mm.poke(slot + 0x44, args[5])
        CREATED.append(dict(tick=mm.tick_no, slot=slot, args=[x & M32 for x in args], rng=mm.peek(C.RNG), hero_state=mm.peek(R.HERO + 0x88), hero_fc=mm.peek(R.HERO + 0x1C),
                            hero_fx=mm.peeks(R.HERO + 0xC4), hero_fy=mm.peeks(R.HERO + 0xC8), hero_b0=mm.peeks(R.HERO + 0xB0), hero_face=mm.peeks(R.HERO + 0x98), hero_slope=mm.peeks(R.HERO + 0x18C)))
        mm.journal.append((mm.tick_no, 'effect_3BDD8', [x & M32 for x in args]))
        mm.r[2] = slot
    m.hooks[0x8003BDD8] = f


def draws(a, b, limit=40):
    x = a
    for n in range(limit + 1):
        if x == b:
            return n
        x = lcg(x)
    return -1


def run_scenario(spec, show=None):
    spec = dict(spec)
    spec['setup'] = install_pool
    res = R.run_r(spec)
    m = res['machine']
    rows = [res['pre']] + res['rows']
    by_tick = {}
    for c in CREATED:
        by_tick.setdefault(c['tick'], []).append(c)
    lines = ['# %s: %s' % (spec['name'], spec.get('desc', ''))]
    prev_rng = res['pre']['rng']
    for r in rows[1:]:
        t = r['tick']
        h = r['hero']
        d = draws(prev_rng, r['rng'])
        prev_rng = r['rng']
        ev = []
        for it in r['journal']:
            if it[0] == 'sound':
                ev.append('snd%d' % it[1][0])
        for c in by_tick.get(t, []):
            sl = c['slot']
            fx, fy, fz = m.peeks(sl + 0x54), m.peeks(sl + 0x58), m.peeks(sl + 0x5C)
            px, py, pz = m.peeks(sl + 0x3C), m.peeks(sl + 0x40), m.peeks(sl + 0x44)
            ev.append('FX%d@(%d,%d,%d)[F=%d,%d,%d] callctx(state=%02X fc=%d b0=%d face=%d slope=%d hfx=%d hfy=%d)' % (
                s32(c['args'][1]), px, py, pz, fx, fy, fz, c['hero_state'] & 0xFF, c['hero_fc'], c['hero_b0'], c['hero_face'], c['hero_slope'], c['hero_fx'], c['hero_fy']))
        if show is None or show(t, ev, d):
            lines.append('t%3d %s>%s fc=%-3d slope=%d fx=%7d fy=%7d fz=%7d b0=%d draws=%d  %s' % (
                t, '%02X' % (h['anim_target'] & 0xFF), '%02X' % (h['anim_cur'] & 0xFF), h['cnt1c'], h['slope'], h['force_x'], h['force_y'], h['force_z'], h['b0_complete'], d, ' '.join(ev)))
    return res, lines


def interesting(t, ev, d):
    return bool(ev) or d != 0


def scenarios():
    S = {}
    CEN = (624, 480)
    S['sprint'] = dict(name='P-sprint', desc='Triangle + Right from (100,100), 70 ticks: preparation 0x29, run 0x03', hero_px=(100, 100), n=70, pad=[(1, R.TRI | R.RIGHT)])
    S['stop'] = dict(name='P-stop', desc='Triangle + Right until tick 60 then released: the slide 0x2A', hero_px=(100, 100), n=90, pad=[(1, R.TRI | R.RIGHT), (61, 0)])
    S['walk'] = dict(name='P-walk', desc='Right only 40 ticks (flat dry ground, slope 0)', hero_px=(100, 100), n=40, pad=[(1, R.RIGHT)])
    S['jump'] = dict(name='P-jump', desc='Cross at tick 1, 40 ticks, standing still: the landing', hero_px=CEN, n=40, pad=[(1, R.CRO), (2, 0)])
    S['jumpwalk'] = dict(name='P-jumpwalk', desc='Right held, Cross at tick 5 (edge), 50 ticks: take-off while walking, the landing', hero_px=CEN, n=50, pad=[(1, R.RIGHT), (5, R.RIGHT | R.CRO), (6, R.RIGHT)])
    S['tackle'] = dict(name='P-tackle', desc='Triangle + Right, Square at tick 40 (the tackle 0x04), 80 ticks', hero_px=(100, 100), n=80, pad=[(1, R.TRI | R.RIGHT), (40, R.TRI | R.RIGHT | R.SQU), (41, R.TRI | R.RIGHT)])
    S['shallow'] = dict(name='P-shallow', desc='whole field walkability 0x18 (shallow water), Triangle + Right 60 ticks', hero_px=(100, 100), n=60, pad=[(1, R.TRI | R.RIGHT)],
                        layout=R.Layout().rect(0, 0, 51, 59, wk=0x18))
    S['shallowwalk'] = dict(name='P-shallowwalk', desc='whole field walkability 0x18 (shallow water), Right only 40 ticks (walk sound by slope)', hero_px=(100, 100), n=40, pad=[(1, R.RIGHT)],
                            layout=R.Layout().rect(0, 0, 51, 59, wk=0x18))
    S['shallowjump'] = dict(name='P-shallowjump', desc='shallow water, Cross at tick 1: the landing in water', hero_px=CEN, n=40, pad=[(1, R.CRO), (2, 0)], layout=R.Layout().rect(0, 0, 51, 59, wk=0x18))
    S['ice'] = dict(name='P-ice', desc='ice (walkability 0x20), Triangle + Right 1-60 then released', hero_px=(100, 100), n=100, pad=[(1, R.TRI | R.RIGHT), (61, 0)], layout=R.Layout().rect(0, 0, 51, 59, wk=0x20))
    S['deep'] = dict(name='P-deep', desc='all deep water (word 0x800), swim boots, Triangle + Right 70 ticks (swim dash 0x28)', hero_px=CEN, n=70, pad=[(1, R.RIGHT), (20, R.RIGHT | R.TRI), (21, R.RIGHT)],
                     layout=R.Layout().rect(0, 0, 51, 59, word=0x800), inv='b1b')
    for sl, word in ((1, 0x200), (2, 0x400), (3, 0x600)):
        lay = R.Layout().rect(0, 0, 51, 59, word=word)
        S['s%dwalk' % sl] = dict(name='P-s%dwalk' % sl, desc='ground property -> hero slope %d (word 0x%X), Right only 40 ticks' % (sl, word), hero_px=(100, 100), n=40, pad=[(1, R.RIGHT)], layout=lay)
        S['s%drun' % sl] = dict(name='P-s%drun' % sl, desc='hero slope %d, Triangle + Right 70 ticks then released' % sl, hero_px=(100, 100), n=100, pad=[(1, R.TRI | R.RIGHT), (71, 0)], layout=lay)
        S['s%djump' % sl] = dict(name='P-s%djump' % sl, desc='hero slope %d, Cross at tick 1: the landing' % sl, hero_px=CEN, n=40, pad=[(1, R.CRO), (2, 0)], layout=lay)
    S['drop2'] = dict(name='P-drop2', desc='ground 32 px high for x < 336, 0 beyond; Triangle + Right from (100,100), 130 ticks (the run goes over the ledge)', hero_px=(100, 100), n=130, pad=[(1, R.TRI | R.RIGHT)], layout=R.Layout().rect(0, 0, 13, 59, hb=2))
    S['prep-diag'] =dict(name='P-prep-diag', desc='Triangle + Up + Right (a diagonal: the preparation never ends), 70 ticks', hero_px=CEN, n=70, pad=[(1, R.TRI | R.UP | R.RIGHT)])
    return S


if __name__ == '__main__':
    S = scenarios()
    names = sys.argv[1:] or list(S)
    out_path = os.path.join(HERE, 'out_probe_%s.txt' % ('all' if len(sys.argv) == 1 else '_'.join(sys.argv[1:])[:40]))
    with open(out_path, 'w', encoding='utf-8') as f:
        for n in names:
            res, lines = run_scenario(S[n], show=interesting)
            f.write('\n'.join(lines) + '\n\n')
            print('\n'.join(lines))
            print()
