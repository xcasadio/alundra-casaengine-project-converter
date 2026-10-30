"""cape_oracle.py - T2 sand cape (item 0x20): scenarios replayed on the emulated ALUN_CD.EXE (France) with the D1 world of the copied E14.a oracle.

Real code run by the machine: the tick passes of 0x8003B388 (MovePlayer 0x80031B50 included, so TryUseItem 0x8002ED64, the dispatcher 0x8003499C, the start
0x80034320, the driver 0x80035260 through 0x8003634C, the cancel 0x800350C0, the state handlers 0x800324B8/0x8003251C/0x80032680), the animation pass 0x80038AB4 over
the hero's real bank (bank.py), the physics pass 0x80038364, the real pad routine.  Stubs (journalled, no effect): sound 0x800490FC, effects, spawn, the effects pass
0x80038E84 and the hit pass 0x80039300 (so NO damage is replayed here).
The world is the D1 flat field with every cell given walkability 0x18 and ground property 6 (the sand cells of the real maps: gp&0xE == 6, walkability 24; census in
gp_census.py).  Nothing in this file knows an expected value: it prints what the machine does.

usage (from this folder):  python -I runw.py cape_oracle.py [outdir]
"""
import os
import sys
import json

HERE = os.path.dirname(os.path.abspath(__file__))
sys.path.insert(0, HERE)
from machine import Machine, s32, M32
import world as W

ITEM_USE = 0x80127164     # [0x80127164] item in use
ITEM_CNT = 0x8012715C     # [0x8012715C] counter
ITEM_PHASE = 0x80127160   # [0x80127160] phase
BOOTS = 0x80127000
HERO = W.ENT0
F = dict(W.F)
F.update(dict(slope=0x18C, slope_prev=0x190, vramor=0x180, finalx=0xE4, finaly=0xE8, finalz=0xEC, ground=0x144, animflags=0xB4, carried=0x2C, hurtctr=0x1CC))

CIRCLE, CROSS, SQUARE, TRIANGLE = W.CIRCLE, W.CROSS, W.SQUARE, W.TRIANGLE
RIGHT, LEFT, UP, DOWN = W.RIGHT, W.LEFT, W.UP, W.DOWN


def u32(m, a):
    return m.peek(a) & M32


def build(sand=True, boots_item=None, start=(100, 100), extra_items=(), gp=6, wk=0x18, direction=24, cape=True):
    m = Machine()
    W.build_world(m, cells=(lambda c, r: (0, 0, wk, gp)) if sand else None)
    W.init_bss(m)
    W.load_balance(m, 0)
    kit = W.init_stats(m)                      # the new-game kit, real code
    if cape:
        m.call(0x8004E530, 0x20)               # AddItem(32), real code
        m.call(0x8004E4D8, 0x20)               # SetCurrentItemId(32): the Circle item
    for it in ((boots_item,) if boots_item else ()) + tuple(extra_items):
        m.call(0x8004E530, it)
    info = W.place_hero(m, start[0], start[1], direction=direction)
    W.init_pad2(m)
    m.poke(0x80098708, 0x12345678)
    m.uninit_reads.clear()
    m.calls.clear()
    m.journal.clear()
    return m, dict(kit=kit, bank=info['stats'])


def snap(m, t, hold):
    P = HERO
    d = dict(tick=t, hold=hold)
    for name in ('anim_target', 'anim_cur', 'dir_target', 'dir_cur', 'forcex', 'forcey', 'finalx', 'finaly', 'posx', 'posy', 'posz', 'ground', 'slope', 'vramor', 'animflags', 'carried', 'hurtctr'):
        off = {'anim_target': F['anim_target'], 'anim_cur': F['anim_cur'], 'dir_target': F['dir_target'], 'dir_cur': F['dir_cur'], 'forcex': F['forcex'], 'forcey': F['forcey'],
               'finalx': F['finalx'], 'finaly': F['finaly'], 'posx': F['posx'], 'posy': F['posy'], 'posz': F['posz'], 'ground': F['ground'], 'slope': F['slope'],
               'vramor': F['vramor'], 'animflags': F['animflags'], 'carried': F['carried'], 'hurtctr': F['hurtctr']}[name]
        d[name] = m.peeks(P + off)
    d['item'] = u32(m, ITEM_USE)
    d['cnt'] = m.peeks(ITEM_CNT)
    d['phase'] = m.peeks(ITEM_PHASE)
    d['boots'] = m.peeks(BOOTS)
    return d


def run(m, policy, n, label):
    """policy(t, prev_row) -> hold word for the tick t (1-based).  Returns rows (row 0 = state before tick 1) and the journal of sounds per tick."""
    pad = W.Pad()
    rows = [snap(m, 0, 0)]
    sounds = {}
    for t in range(1, n + 1):
        hold = policy(t, rows[-1])
        m.tick_no = t
        W.tick(m, pad, hold)
        rows.append(snap(m, t, hold))
    for j in m.journal:
        if j[1] == 'sound':
            sounds.setdefault(j[0], []).append(j[2])
    return rows, sounds


def fmt(rows, sounds):
    cols = ['tick', 'hold', 'anim_target', 'anim_cur', 'dir_target', 'item', 'cnt', 'phase', 'forcex', 'forcey', 'finalx', 'finaly', 'posx', 'posy', 'ground', 'slope', 'vramor', 'animflags', 'boots']
    out = ['\t'.join(cols + ['sounds'])]
    for r in rows:
        vals = []
        for c in cols:
            v = r[c]
            if c in ('hold', 'vramor', 'animflags'):
                vals.append('0x%X' % (v & M32))
            elif c in ('anim_target', 'anim_cur', 'item'):
                vals.append('0x%X' % (v & M32))
            else:
                vals.append(str(v))
        vals.append(','.join(str(s) for s in sounds.get(r['tick'], [])))
        out.append('\t'.join(vals))
    return '\n'.join(out) + '\n'


def segments(rows, key='anim_target'):
    """compress the trace to (first tick, last tick, value) runs of `key`"""
    segs = []
    for r in rows:
        v = r[key]
        if not segs or segs[-1][2] != v:
            segs.append([r['tick'], r['tick'], v])
        else:
            segs[-1][1] = r['tick']
    return segs


# ---- policies ------------------------------------------------------------------------------------------------------------------------------------
def pol_enter_and_wait(t, prev):
    return CIRCLE if t == 1 else 0


def make_pol_walk_then_exit(walk_ticks=48):
    state = dict(phase='enter', t0=None)

    def pol(t, prev):
        a = prev['anim_target']
        if state['phase'] == 'enter':
            state['phase'] = 'wait22'
            return CIRCLE
        if state['phase'] == 'wait22':
            if a == 0x22:
                state['phase'] = 'walk'; state['t0'] = t
                return RIGHT
            return 0
        if state['phase'] == 'walk':
            if t - state['t0'] < walk_ticks:
                return RIGHT
            state['phase'] = 'settle'
            return 0
        if state['phase'] == 'settle':
            if prev['finalx'] == 0 and prev['finaly'] == 0 and a == 0x22:
                state['phase'] = 'exit'
                return CIRCLE
            return 0
        return 0
    return pol


def make_pol_dash_then_early_exit():
    state = dict(phase='enter', t_dash=None, tries=0)

    def pol(t, prev):
        a = prev['anim_target']
        if state['phase'] == 'enter':
            state['phase'] = 'wait22'
            return CIRCLE
        if state['phase'] == 'wait22':
            if a == 0x22:
                state['phase'] = 'dash'
                return CROSS | RIGHT
            return 0
        if state['phase'] == 'dash':
            if a == 0x24:
                state['phase'] = 'press_during_dash'
                return CIRCLE            # Circle at the first tick of the dash: anim is 0x24, not 0x22: must fail
            return 0
        if state['phase'] == 'press_during_dash':
            state['phase'] = 'wait_back'
            return 0
        if state['phase'] == 'wait_back':
            # Circle every tick (edges only every other tick) until the exit works
            if a == 0x22 and prev['finalx'] != 0:
                return CIRCLE if (t % 2 == 0) else 0       # force not yet 0: must fail with sound 3
            if a == 0x22 and prev['finalx'] == 0 and prev['finaly'] == 0:
                state['phase'] = 'done'
                return CIRCLE
            return 0
        return 0
    return pol


def make_pol_from_moving():
    state = dict(phase='walk', t0=None)

    def pol(t, prev):
        if state['phase'] == 'walk':
            if t < 14:
                return RIGHT
            state['phase'] = 'press'
            return RIGHT | CIRCLE
        return 0
    return pol


def make_pol_press_twice():
    """Circle at tick 1 and again 20 ticks later (during 0x20): the second press is in 0x20, not 0x22"""
    def pol(t, prev):
        if t in (1, 20, 30):
            return CIRCLE
        return 0
    return pol


def pol_grass_press(t, prev):
    return CIRCLE if t == 1 else 0


def write(outdir, name, rows, sounds, extra=None):
    with open(os.path.join(outdir, name + '.trace.txt'), 'w', encoding='utf-8') as f:
        f.write('# %s: per-tick trace computed by the emulated binary (ALUN_CD.EXE France); values after the tick; tick 0 = the start state\n' % name)
        f.write('# sounds = ids of PlaySoundEffect (0x800490FC) calls during the tick\n')
        f.write('# anim_target runs: %s\n' % ['0x%X:%d-%d' % (s[2] & M32, s[0], s[1]) for s in segments(rows)])
        f.write('# anim_cur runs   : %s\n' % ['0x%X:%d-%d' % (s[2] & M32, s[0], s[1]) for s in segments(rows, 'anim_cur')])
        f.write('# item-in-use runs: %s\n' % ['0x%X:%d-%d' % (s[2] & M32, s[0], s[1]) for s in segments(rows, 'item')])
        if extra:
            f.write('# %s\n' % json.dumps(extra))
        f.write(fmt(rows, sounds))
    json.dump(dict(rows=rows, sounds={str(k): v for k, v in sounds.items()}), open(os.path.join(outdir, name + '.trace.json'), 'w'), indent=1)


def main(outdir):
    os.makedirs(outdir, exist_ok=True)
    log = []

    def scenario(name, n, policy, **kw):
        m, meta = build(**kw)
        rows, sounds = run(m, policy, n, name)
        write(outdir, name, rows, sounds, dict(meta=dict(kit=meta['kit']), build=dict((k, v) for k, v in kw.items())))
        log.append('%s: ticks %d, anim_target runs %s' % (name, n, ['0x%X:%d-%d' % (s[2] & M32, s[0], s[1]) for s in segments(rows)]))
        log.append('   item-in-use runs %s' % ['0x%X:%d-%d' % (s[2] & M32, s[0], s[1]) for s in segments(rows, 'item')])
        log.append('   sounds %s' % {k: v for k, v in sounds.items()})
        log.append('   animflags seen %s' % sorted({'0x%X' % (r['animflags'] & M32) for r in rows}))
        return m, rows, sounds

    scenario('C1_enter_wait', 220, pol_enter_and_wait)
    scenario('C2_walk_then_exit', 330, make_pol_walk_then_exit(48))
    scenario('C3_dash_then_early_exit', 330, make_pol_dash_then_early_exit())
    scenario('C4_from_moving', 130, make_pol_from_moving())
    scenario('C5_press_while_entering', 120, make_pol_press_twice())
    scenario('C6_on_grass', 6, pol_grass_press, sand=False)
    scenario('C7_walk_sand_no_boots', 330, make_pol_walk_then_exit(48))                 # same as C2 (kept for the table of speeds)
    scenario('C8_walk_sand_boots_long', 330, make_pol_walk_then_exit(48), boots_item=26)
    open(os.path.join(outdir, 'run.log'), 'w').write('\n'.join(log) + '\n')
    print('\n'.join(log))


if __name__ == '__main__':
    main(sys.argv[1] if len(sys.argv) > 1 else os.path.join(HERE, 'out_cape'))
