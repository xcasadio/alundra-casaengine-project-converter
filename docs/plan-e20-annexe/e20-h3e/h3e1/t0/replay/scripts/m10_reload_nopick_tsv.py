"""m10_reload_nopick.py - E20.h3e1 revision 1.1, (r4d) and (r5) with a phase 1 WITHOUT a pickup (the walk-away of (r2a) only: the child lands,
0x8D passes, the program reaches its End), so that nothing after a gain (the message window the oracle does not model, critic C3) precedes
phase 2. A copy of r2-m10/bench/m10_reload.py with one change: phase 1 has no return walk. Mode 'reload': the same modelled reload as
m10_reload.py (the slots blanked but the hero's, record 104 spawned again by the real 0x8003A1B8, the map events re-initialised by the real
0x8003C510, the hero put back on her arrival pixel, the flags kept), then phase 2 = the walk-away AND the return (the pad of (r3b)).
Mode 'noreload': phase 2 = the reference pad replayed (time axis restarted at 1) from where the hero stands, no return, no reload.
usage: python -B <this> BENCH MODE [HX [PHASE2_TSV]]"""
import os
import sys

BENCH = sys.argv[1]
os.chdir(BENCH)
sys.path.insert(0, BENCH)
from m10run import *  # noqa: E402,F401,F403

MODE = sys.argv[2]
HX = int(sys.argv[3]) if len(sys.argv) > 3 else 156
WALKS = [(60, 'left', 40)]


def one_pass(R, returns):
    R.rows = []
    R.t3 = None
    R.bomb = None
    R.child = None
    R.t = 0
    walks = list(WALKS)
    tmax = None
    for t in range(1, 3000):
        extra = None
        if returns and R.t3 is not None:
            t_back = R.t3 + 80
            extra = (lambda tt, tb=t_back: G.HOLD['right'] if tb <= tt < tb + 45 else 0)
        R.step(pad_hold(t, 'right', walks=walks, extra=extra))
        if tmax is None and R.t3 is not None:
            tmax = R.t3 + 150
        if tmax is not None and t >= tmax:
            break
    return R.rows, summarize(R.rows, 'right')


def report(label, S, rows):
    K = S['K']
    rel = lambda t: ('t%d (K%+d)' % (t, t - K)) if (t is not None and K) else 'none'
    print('%s: K=%s ; 0x95 run returned 1 %s ; 0x8E %s ; 0x8F/0x8B %s ; 0x5B/0x5E %s ; 0x8D pass %s ; child landed %s ; money %s ; block program pc at the end %d ; hero at the end (%.2f, %.2f) PV %d' % (
        label, K, rel(S['p95_one']), rel(S['op8E']), rel(S['op8B']), rel(S['op5B']), rel(S['op59']), (rel(S['child_landed'][0]) + ' at (%.2f, %.2f)' % S['child_landed'][1:3]) if S['child_landed'] else 'never',
        ('%d -> %d at %s' % (S['money_up'][1], S['money_up'][2], rel(S['money_up'][0]))) if S['money_up'] else 'unchanged (%d)' % rows[-1]['money'], rows[-1]['bpc'], rows[-1]['hx'], rows[-1]['hy'], rows[-1]['hp']))
    print('%s: 0x95 executed in the program on ticks %s' % (label, [r['t'] for r in rows if 0x95 in r['ops']][:3] + (['...'] if sum(1 for r in rows if 0x95 in r['ops']) > 3 else [])))


R = Run(HX, 440, 'right', flags=(215, 712), events=True)
m = R.m
rows1, S1 = one_pass(R, False)
report('PHASE 1 (first load, walk-away only)', S1, rows1)
if MODE == 'reload':
    for i in range(1, 64):
        m.zero(W.ent(i), 0x294)
    m.zero(0x8013C688, 64 * 0x48 + 0x48)
    blk = m.call(SPAWN_REC, 0, 104, 1) & M32
    assert blk
    R.blk = blk
    m.call(EVT_INIT)
    print('reload: block respawned in slot %d (record 104, program index byte %d, pc cell %#x), map events re-initialised' % ((blk - HERO) // 0x294, m.peeks(blk + 0x4C + 8), m.peek(blk + 0x238)))
    m.poke(HERO + 0x114, HX << 16); m.poke(HERO + 0x118, 440 << 16); m.poke(HERO + 0x11C, 1)
    m.poke(HERO + 0x120, HX // 24); m.poke(HERO + 0x124, 440 // 16)
    for o in (0xB8, 0xC4, 0xC8):
        m.poke(HERO + o, 0)
    m.poke(HERO + 0x88, 0); m.poke(HERO + 0x8C, G.DIRS['right']); m.poke(HERO + 0x94, G.DIRS['right'])
    rows2, S2 = one_pass(R, True)
    report('PHASE 2 (after the reload, walk-away and return)', S2, rows2)
else:
    rows2, S2 = one_pass(R, False)
    report('PHASE 2 (second throw, NO reload, from where the hero stands)', S2, rows2)
print('uninitialised reads: %d' % len(m.uninit_reads))
if len(sys.argv) > 4:
    cols = ['t', 'K', 'hx', 'hy', 'hz', 'hp', 'hanim', 'htarg', 'money', 'bst', 'bx', 'by', 'bz', 'res', 'bpc', 'ops', 'cst', 'cx', 'cy', 'cz', 'cgr', 'cdir', 'sway']
    with open(sys.argv[4], 'w', newline='\n') as f:
        f.write('# phase 2 of m10_reload_nopick.py %s, hero (%d, 440) right, K=%s\n' % (MODE, HX, S2['K']))
        f.write('\t'.join(cols) + '\n')
        for r in rows2:
            def fm(v):
                if v is None:
                    return '-'
                if isinstance(v, float):
                    return '%.2f' % v
                if isinstance(v, list):
                    return ','.join('%02X' % o for o in v if o != 0x00 and o != 0x37) or '.'
                return str(v)
            f.write('\t'.join(fm(r[c]) for c in cols) + '\n')

