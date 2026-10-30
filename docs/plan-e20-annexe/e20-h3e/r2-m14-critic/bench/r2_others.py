"""r2_others.py - h3e round 2: do the OTHER entities of the real map 14 draw from the generator?  The real placements (all but the ones the map programs activate later: 10, 21, 22 = type 252 at flag 228, 23 = the rock's child, 24 = the lid)
are born by the real SpawnWarpEntity at their pixel; the hero stands at a written pixel and does nothing; no bomb.  Every tick: the draws of the passes (rng0 -> rng1), then the per-frame step.
Draws are attributed by rerunning with ONE placement type at a time (--only TYPE) when a draw is seen.
usage: python -B r2_others.py --hero HX HY [--ticks N] [--skip R ...] [--only IDX ...] [--all]"""
import sys
import r2lib as L
from r2lib import *

def arg(name, default=None):
    if name not in sys.argv: return default
    i = sys.argv.index(name); out = []
    for v in sys.argv[i + 1:]:
        if v.startswith('--'): break
        out.append(int(v, 0))
    return out

def run(hero, ticks=240, skip=(10, 21, 22, 23, 24), only=None, out=print, quiet=False, seed=0x12345678):
    ps = placements()
    glob = sorted({p['idx'] for p in ps if p['idx'] not in MAP_RECORD_IDX})
    m, cells = make_world(14, hero, 'down', indices=(1, 2, 25) + LOOT + tuple(glob), seed=seed)
    install_map_records(m)
    recs = [p['rec'] for p in ps if (only is None or p['idx'] in only)]
    ent = spawn_placements(m, recs, skip=skip)
    hz = m.peeks(HERO + 0x11C) / 65536
    out('SETUP hero (%d, %d, z %.1f) tile (%d, %d) ; placements spawned: %s' % (hero[0], hero[1], hz, hero[0] // 24, hero[1] // 16, sorted(ent)))
    pad = W.Pad()
    tot = 0
    rows = []
    awake = {}
    for t in range(1, ticks + 1):
        m.tick_no = t
        j0 = len(m.journal)
        rng0 = m.peek(RNG)
        W.tick(m, pad, 0, check_pad=False)
        rng1 = m.peek(RNG)
        d = draws(rng0, rng1)
        if d != 0:
            tot += d
            rows.append((t, d))
        for r, e in ent.items():
            ta = m.peeks(e + 0x88)
            if m.peeks(e + 0x68) == 335 and ta != 2 and r not in awake:
                awake[r] = (t, ta)
        m.poke(RNG, step(rng1))
    out('RESULT %d ticks: ticks with draws: %s ; total draws %d ; Beannoids no longer dormant (rec: (tick, target animation)): %s ; hero hp %d' % (ticks, rows[:40], tot, awake, m.peeks(HERO + 0x14)))
    return rows, awake

if __name__ == '__main__':
    h = arg('--hero')
    run(tuple(h), ticks=(arg('--ticks') or [240])[0], only=arg('--only'), skip=tuple(arg('--skip') or (10, 21, 22, 23, 24)) if '--all' not in sys.argv else ())
