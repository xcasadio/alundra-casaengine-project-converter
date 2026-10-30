"""e2_extra.py - E20.e2 T0 (c): the extra keys the critique of the reading lists (docs/plan-e20-annexe/e20-e2-disc, critic_e2-dust.md section 4 point 6) and the plan section 1.27c T0 (c):
  X1  the preparation (state 0x29) held on a diagonal, one per facing (0 to 3), 170 ticks (b0 = 1 to 5: the masks n = min(b0 - 1, 3))
  X2  the preparation on the water table (slopes 1, 2 and 4)
  X3  the sand states 0x23 and 0x24 in time (the state and a force poked at every tick)
  X4  the landing from every state of the table (20 states) on every slope word (0 to 7)
  X5  mode 1 (the locked branch: [0x800DC4B8] & 0x34): a run, a walk on a sloped ground, a poked landing state, a jump
  X6  the full reservoir (the pool refuses every CreateEffect, or the third one): the run, the landing, the slides, the sand, the preparation
  X7  the vertical run (up, down, left) and the vertical dive
  X8  the facing at the site (f1): the preparation held on a diagonal, the pad changed at the tick that precedes the one where a cloud is born
  X9  (E20.e2 T1) the same in a frame of two ticks of the DLL: +0x1C put back to 32 before the second tick of the frame (two clouds at the same +0x1C, the second one with the facing the first tick has just turned)
Same pool and same per-tick log as e2_oracle.py (this module imports it).  usage:  python -B -I e2_extra.py <outdir> [p22 x1 ... x9]  (all of them when no key is named)
"""
import os
import sys

HERE = os.path.dirname(os.path.abspath(__file__))
sys.path.insert(0, HERE)
import e2_oracle as E
import rworld as R

UP, RIGHT, DOWN, LEFT = R.UP, R.RIGHT, R.DOWN, R.LEFT
TRI, CIR, CRO, SQU = R.TRI, R.CIR, R.CRO, R.SQU
CEN = (624, 480)
LOCK = 0x800DC4B8                   # [0x800DC4B8] & 0x34 != 0: the locked branch of MovePlayer (0x80031BC8-0x80031BD4)
LANDING_STATES = [0x02, 0x06, 0x0A, 0x0B, 0x14, 0x15, 0x16, 0x17, 0x1F, 0x26, 0x2B, 0x2C, 0x2D, 0x2E, 0x2F, 0x30, 0x41, 0x42, 0x46, 0x4B]
DIR_VALUE = {0: 0x00, 1: 0x10, 2: 0x08, 3: 0x18}          # the facing 0 (down), 1 (up), 2 (left), 3 (right) -> the direction word of the start


def run(spec, sub, cap=None):
    E.CAP[0] = cap
    try:
        return E.run_logged(spec, sub)
    finally:
        E.CAP[0] = None


def x1():
    pads = {0: TRI | DOWN | RIGHT, 1: TRI | UP | RIGHT, 2: TRI | UP | LEFT, 3: TRI | UP | RIGHT}
    for face, pad in pads.items():
        run(dict(name='X1-prep-face%d' % face, desc='Triangle + a diagonal held 170 ticks from the facing %d (the preparation never ends: b0 grows)' % face, hero_px=CEN, direction=DIR_VALUE[face], n=170,
                 pad=[(1, pad)]), 'x1')


def x2():
    for sl, word in ((1, 0x200), (2, 0x400)):
        run(dict(name='X2-prep-slope%d' % sl, desc='ground word 0x%X (hero slope %d), Triangle + Up + Right held 170 ticks (facing 3)' % (word, sl), hero_px=CEN, n=170, pad=[(1, TRI | UP | RIGHT)],
                 layout=R.Layout().rect(0, 0, 51, 59, word=word)), 'x2')
    run(dict(name='X2-prep-slope4', desc='all deep water (word 0x800), swim boots, Triangle + Up + Right held 170 ticks', hero_px=CEN, n=170, pad=[(1, TRI | UP | RIGHT)],
             layout=R.Layout().rect(0, 0, 51, 59, word=0x800), inv='b1b'), 'x2')
    run(dict(name='X2-prep-slope3', desc='ground word 0x600 (hero slope 3), Triangle + Up + Right held 170 ticks (facing 3)', hero_px=CEN, n=170, pad=[(1, TRI | UP | RIGHT)],
             layout=R.Layout().rect(0, 0, 51, 59, word=0x600)), 'x2')


def sand_events(state, fx, n):
    def mk(st):
        def f(m, slots):
            m.poke(R.HERO + 0x88, st)
            m.poke(R.HERO + 0xC4, fx & 0xFFFFFFFF)
        return f
    return {t: mk(state) for t in range(1, n + 1)}


def x3():
    for state in (0x23, 0x24):
        run(dict(name='X3-sand-%02X' % state, desc='state poked to 0x%02X and ForceX 100000 at every tick, 48 ticks, nothing held' % state, hero_px=CEN, n=48, pad=[(1, 0)], events=sand_events(state, 100000, 48)), 'x3')
        run(dict(name='X3-sand-%02X-negative' % state, desc='state poked to 0x%02X and ForceX -100000 at every tick, 48 ticks, nothing held' % state, hero_px=CEN, n=48, pad=[(1, 0)],
                 events=sand_events(state, -100000, 48)), 'x3')


def x4():
    for k in range(8):
        for st in LANDING_STATES:
            def ev(m, slots, st=st):
                m.poke(R.HERO + 0x88, st)
            run(dict(name='X4-land-s%d-%02X' % (k, st), desc='state poked to 0x%02X at tick 1, the hero on the ground of the word 0x%X (hero slope %d), nothing held, 4 ticks' % (st, 0x200 * k, k), hero_px=CEN, n=4,
                     pad=[(1, 0)], events={1: ev}, layout=R.Layout().rect(0, 0, 51, 59, word=0x200 * k)), 'x4')


def lock_events(t_on, t_off, extra=None):
    ev = {t_on: lambda m, s: m.poke(LOCK, 0x04), t_off: lambda m, s: m.poke(LOCK, 0)}
    if extra:
        ev.update(extra)
    return ev


def x5():
    run(dict(name='X5-lock-run', desc='Triangle + Right from (100,100); the lock (0x04 at [0x800DC4B8]) from tick 40 to 59, 90 ticks', hero_px=(100, 100), n=90, pad=[(1, TRI | RIGHT)], events=lock_events(40, 60)), 'x5')
    run(dict(name='X5-lock-walk-s1', desc='hero slope 1 (word 0x200), Right held; the lock from tick 20 to 39, 60 ticks', hero_px=(100, 100), n=60, pad=[(1, RIGHT)], events=lock_events(20, 40),
             layout=R.Layout().rect(0, 0, 51, 59, word=0x200)), 'x5')
    for st in (0x2C, 0x02):
        def ev(m, slots, st=st):
            m.poke(R.HERO + 0x88, st)
        e = lock_events(1, 7, {1: lambda m, s, st=st: (m.poke(LOCK, 0x04), m.poke(R.HERO + 0x88, st))})
        run(dict(name='X5-lock-landing-%02X' % st, desc='state poked to 0x%02X on the ground and the lock from tick 1 to 6, then free, 14 ticks' % st, hero_px=CEN, n=14, pad=[(1, 0)], events=e), 'x5')
    run(dict(name='X5-lock-jump', desc='Cross at tick 1 (jump), the lock from tick 8 to 29 (the hero lands, if at all, under it), 50 ticks', hero_px=CEN, n=50, pad=[(1, CRO), (2, 0)], events=lock_events(8, 30)), 'x5')
    run(dict(name='X5-lock-prep', desc='Triangle + Up + Right (the preparation) with the lock from tick 12 to 40, 60 ticks', hero_px=CEN, n=60, pad=[(1, TRI | UP | RIGHT)], events=lock_events(12, 41)), 'x5')


def x6():
    for name, cap in (('full', 0), ('two', 2)):
        run(dict(name='X6-%s-sprint' % name, desc='reservoir with %d free slots: Triangle + Right from (100,100), 70 ticks' % cap, hero_px=(100, 100), n=70, pad=[(1, TRI | RIGHT)]), 'x6', cap)
        run(dict(name='X6-%s-jump' % name, desc='reservoir with %d free slots: Cross at tick 1, 40 ticks (the landing: three clouds)' % cap, hero_px=CEN, n=40, pad=[(1, CRO), (2, 0)]), 'x6', cap)
        run(dict(name='X6-%s-stop' % name, desc='reservoir with %d free slots: Triangle + Right until tick 60 then released (the slide 0x2A), 90 ticks' % cap, hero_px=(100, 100), n=90,
                 pad=[(1, TRI | RIGHT), (61, 0)]), 'x6', cap)
        run(dict(name='X6-%s-s1run' % name, desc='reservoir with %d free slots: hero slope 1, Triangle + Right 70 ticks (the splash 6)' % cap, hero_px=(100, 100), n=100, pad=[(1, TRI | RIGHT), (71, 0)],
                 layout=R.Layout().rect(0, 0, 51, 59, word=0x200)), 'x6', cap)
        run(dict(name='X6-%s-prep' % name, desc='reservoir with %d free slots: the preparation held on a diagonal, 90 ticks' % cap, hero_px=CEN, n=90, pad=[(1, TRI | UP | RIGHT)]), 'x6', cap)
        run(dict(name='X6-%s-sand' % name, desc='reservoir with %d free slots: the sand state 0x23 poked at every tick, 24 ticks' % cap, hero_px=CEN, n=24, pad=[(1, 0)], events=sand_events(0x23, 100000, 24)), 'x6', cap)
        run(dict(name='X6-%s-dive' % name, desc='reservoir with %d free slots: deep water, the swim dash 0x28, 70 ticks' % cap, hero_px=CEN, n=70, pad=[(1, RIGHT), (20, RIGHT | TRI), (21, RIGHT)],
                 layout=R.Layout().rect(0, 0, 51, 59, word=0x800), inv='b1b'), 'x6', cap)


def x7():
    for name, d in (('up', UP), ('down', DOWN), ('left', LEFT)):
        run(dict(name='X7-run-%s' % name, desc='Triangle + %s from (624,480), 70 ticks' % name, hero_px=CEN, n=70, pad=[(1, TRI | d)]), 'x7')
        run(dict(name='X7-dive-%s' % name, desc='all deep water, swim boots: %s then Triangle at tick 20 (the swim dash 0x28), 70 ticks' % name, hero_px=CEN, n=70, pad=[(1, d), (20, d | TRI), (21, d)],
                 layout=R.Layout().rect(0, 0, 51, 59, word=0x800), inv='b1b'), 'x7')
    run(dict(name='X7-dive-right-s4', desc='all deep water, swim boots: Right then Triangle at tick 20 held to the end, 70 ticks', hero_px=CEN, n=70, pad=[(1, RIGHT), (20, RIGHT | TRI)],
             layout=R.Layout().rect(0, 0, 51, 59, word=0x800), inv='b1b'), 'x7')


def x8():
    diags = {'UR': UP | RIGHT, 'UL': UP | LEFT, 'DR': DOWN | RIGHT, 'DL': DOWN | LEFT}
    cases = [('up-to-down', 1, 'UR', 'DR'), ('right-to-left', 3, 'UR', 'UL'), ('left-to-right', 2, 'UL', 'UR'), ('down-to-up', 0, 'DR', 'UR')]
    for name, face, a, b in cases:
        for k in (31, 32):
            run(dict(name='X8-f1-%s-at%d' % (name, k), desc='facing %d, Triangle + %s held, the pad changed to Triangle + %s at tick %d (the first cloud of the preparation is born at tick 33), 40 ticks' % (face, a, b, k),
                     hero_px=CEN, direction=DIR_VALUE[face], n=40, pad=[(1, TRI | diags[a]), (k, TRI | diags[b])]), 'x8')
        run(dict(name='X8-f1-%s-control' % name, desc='facing %d, Triangle + %s held without change (control), 40 ticks' % (face, a), hero_px=CEN, direction=DIR_VALUE[face], n=40, pad=[(1, TRI | diags[a])]), 'x8')


def x9():
    """The DLL runs two ticks in a frame: the counter +0x1C is the same at both (the world's counters pass runs once per frame in the montages), the pad is the one of the frame. Here: Triangle + Up + Right held to the tick 32, Triangle + Up + Left from the tick 33
    (so the facing turns from 3 to 2 during the tick 33), and +0x1C put back to 32 before the tick 34: the cloud of the tick 33 is born with the facing 3 (words 1 to 3 of the generator), the one of the tick 34 with the facing 2 (words 4 to 6)."""
    def hold_counter(m, slots):
        m.poke(R.HERO + 0x1C, 32)
    run(dict(name='X9-f1-two-ticks-right-to-left', desc='facing 3, Triangle + UR held to the tick 32 then Triangle + UL; +0x1C put back to 32 before the tick 34 (a frame of two ticks: ticks 33 and 34 at +0x1C = 32), 40 ticks',
             hero_px=CEN, direction=DIR_VALUE[3], n=40, pad=[(1, TRI | UP | RIGHT), (33, TRI | UP | LEFT)], events={34: hold_counter}), 'x9')
    run(dict(name='X9-f1-two-ticks-control', desc='the same without the turn: Triangle + UR held, +0x1C put back to 32 before the tick 34 (control), 40 ticks',
             hero_px=CEN, direction=DIR_VALUE[3], n=40, pad=[(1, TRI | UP | RIGHT)], events={34: hold_counter}), 'x9')


def p22():
    import dust_probe as D
    for key, spec in D.scenarios().items():
        run(dict(spec), 'p')


def main(argv):
    E.OUT[0] = os.path.abspath(argv[0])
    os.makedirs(E.OUT[0], exist_ok=True)
    every = dict(p22=p22, x1=x1, x2=x2, x3=x3, x4=x4, x5=x5, x6=x6, x7=x7, x8=x8, x9=x9)
    for key in (argv[1:] or ['p22', 'x1', 'x2', 'x3', 'x4', 'x5', 'x6', 'x7', 'x8', 'x9']):
        every[key]()
    with open(os.path.join(E.OUT[0], 'trace-md5-extra.txt'), 'w', encoding='utf-8', newline='\n') as f:
        f.write('\n'.join(sorted(E.MD5)) + '\n')


if __name__ == '__main__':
    main(sys.argv[1:])
