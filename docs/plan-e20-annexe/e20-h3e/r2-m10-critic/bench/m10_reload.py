"""m10_reload.py - h3e-r2-m10, (b): the map RELOADED after an opening: the rock program restarts from its start and opens again.

Phase 1: the departure east (HX, 440) with the walk-away (Left held 40 ticks from tick 60) and the return (Right held 45 ticks from K+80): the rock opens, the child lands and is picked up on the ground, the program
reaches its End.  Then, mode 'reload' : the RELOAD is modelled by the harness with three real pieces of the loader : every entity slot but the hero is overwritten by the blank entity (0x294 zero bytes, the BSS template 0x80134368), the record
104 is spawned again by the REAL 0x8003A1B8, the map-event slots are re-initialised by the REAL 0x8003C510 ; the hero is put back on her arrival pixel (harness write of x, y, the tile fields and the forces) ; the flags are kept (the program
sets none).  The real map loader (the whole 0x8002D808 chain: disc, tiles, sprite pages) is NOT run : this is a composition, not an integrated reload.  Mode 'noreload' : the same second throw WITHOUT the reload.
Phase 2: the same pad script again (time axis restarted at 1).
usage: python -B m10_reload.py MODE [HX]
"""
import sys
from m10run import *

MODE = sys.argv[1]
HX = int(sys.argv[2]) if len(sys.argv) > 2 else 156
WALKS = [(60, 'left', 40)]


def one_pass(R, label, returns):
    """run one throw from the tick 1 of the phase; returns (rows, summary)"""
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
        row = R.step(pad_hold(t, 'right', walks=walks, extra=extra))
        if tmax is None and R.t3 is not None:
            tmax = R.t3 + 150
        if tmax is not None and t >= tmax:
            break
    return R.rows, summarize(R.rows, 'right')


def report(label, S, rows):
    K = S['K']
    rel = lambda t: ('t%d (K%+d)' % (t, t - K)) if (t is not None and K) else 'none'
    print('%s: K=%s ; 0x95 run returned 1 %s ; 0x8E %s ; 0x8F/0x8B %s ; 0x5B/0x5E %s ; 0x8D pass %s ; child landed %s ; money %s ; block program pc at the end %d' % (
        label, K, rel(S['p95_one']), rel(S['op8E']), rel(S['op8B']), rel(S['op5B']), rel(S['op59']), (rel(S['child_landed'][0]) + ' at (%.2f, %.2f)' % S['child_landed'][1:3]) if S['child_landed'] else 'never',
        ('%d -> %d at %s' % (S['money_up'][1], S['money_up'][2], rel(S['money_up'][0]))) if S['money_up'] else 'unchanged (%d)' % rows[-1]['money'], rows[-1]['bpc']))


R = Run(HX, 440, 'right', flags=(215, 712), events=True)
m = R.m
rows1, S1 = one_pass(R, 'phase 1', True)
report('PHASE 1 (first load)', S1, rows1)
money1 = rows1[-1]['money']
blk_old = R.blk
if MODE == 'reload':
    # ---- the modelled reload --------------------------------------------------------------------------------------------------------------------------------------------------------------------------------------
    for i in range(1, 64):
        m.zero(W.ent(i), 0x294)                                # the blank entity template (0x80134368, BSS zero) copied over every slot but the hero's
    m.zero(0x8013C688, 64 * 0x48 + 0x48)
    blk = m.call(SPAWN_REC, 0, 104, 1) & M32
    assert blk
    R.blk = blk
    m.call(EVT_INIT)
    print('reload: block respawned in slot %d (record 104, program index byte %d, pc cell %#x), map events re-initialised' % ((blk - HERO) // 0x294, m.peeks(blk + 0x4C + 8), m.peek(blk + 0x238)))
    # the hero back on her arrival pixel
    m.poke(HERO + 0x114, HX << 16); m.poke(HERO + 0x118, 440 << 16); m.poke(HERO + 0x11C, 1)
    m.poke(HERO + 0x120, HX // 24); m.poke(HERO + 0x124, 440 // 16)
    for o in (0xB8, 0xC4, 0xC8):
        m.poke(HERO + o, 0)
    m.poke(HERO + 0x88, 0); m.poke(HERO + 0x8C, G.DIRS['right']); m.poke(HERO + 0x94, G.DIRS['right'])
    rows2, S2 = one_pass(R, 'phase 2', True)
    report('PHASE 2 (after the reload)', S2, rows2)
    print('money after phase 1: %d ; after phase 2: %d' % (money1, rows2[-1]['money']))
else:
    # same second throw, no reload: the block is the old one, its program is at the End
    rows2, S2 = one_pass(R, 'phase 2', False)
    report('PHASE 2 (second throw, NO reload)', S2, rows2)
    print('0x95 ran in the program during phase 2: %s ; block pc at the end of phase 2 : %d' % (any(0x95 in r['ops'] for r in rows2), rows2[-1]['bpc']))
print('uninitialised reads: %d' % len(m.uninit_reads))
