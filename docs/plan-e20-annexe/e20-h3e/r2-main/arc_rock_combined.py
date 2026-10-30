"""arc_rock_combined.py - the two rock arcs of E20.h3e2 exactly as the plan writes them, in one run each (no combination of separate runs):
(h1) departure 300, PV 10, Left held ticks 320-326; (s1) departure 324, PV 5; both with the seed 0x12345678 set at K and the per-frame step on.
Records the heal, the pickup status, the bush cells cut and every entity born. usage (from the bench of h3e-r2-m14): python -B <this> """
import os
import sys

BENCH = sys.argv[1]
os.chdir(BENCH)
sys.path.insert(0, BENCH)
import r2lib as L  # noqa: E402
from r2lib import *  # noqa: E402,F401,F403
import r2_rock as RK  # noqa: E402

cells, by = mapcells(14)
bush = sorted(c for c, t in by.items() if t['Walkability'] & 2)
for name, x, hp0, walk in [('h1', 300, 10, [(320, 326, 'left')]), ('s1', 324, 5, [])]:
    seen = {}
    state = {}
    hp = []

    def post(m):
        state['known'] = live_slots(m)
        state['cells'] = {c: m.peek(W.TILES + 0x604 + c[1] * W.ROW + c[0] * 8) & 0xFFFF for c in bush}

    def tick(m, t):
        for i in range(1, 64):
            e = W.ent(i)
            if (m.peeks(e + 0x10) or m.peek(e + 0x68)) and i not in state['known']:
                state['known'].add(i)
                seen[t] = seen.get(t, []) + [(i, m.peeks(e + 0x68), m.peeks(e + 0x10), m.peeks(e + 0x274), round(m.peeks(e + 0x114) / 65536, 2), round(m.peeks(e + 0x118) / 65536, 2), round(m.peeks(e + 0x11C) / 65536, 2))]
        now = {c: m.peek(W.TILES + 0x604 + c[1] * W.ROW + c[0] * 8) & 0xFFFF for c in bush}
        ch = [c for c in bush if now[c] != state['cells'][c]]
        if ch:
            seen.setdefault('cut', []).append((t, ch))
            state['cells'] = now

    ev = RK.run(x, out=lambda l: None, post_world=post, after_tick=tick, walk=walk, pf=True, seed_k=0x12345678, hp0=hp0)
    K = ev['K']
    rel = lambda v: v if v is None else ('K%+d' % (v - K) if isinstance(v, int) else v)
    print('%s departure %d hp0 %d walk %s seed at K 12345678 pf on: K=t%d heal %s picked %s' % (name, x, hp0, walk, K, ev.get('heal'), ev['picked']))
    print('%s events %s' % (name, {k: v for k, v in ev.items() if k not in ('lines',)}))
    print('%s born and cut (tick: [(slot, type, status, kind, x, y, z)]) %s' % (name, {('K%+d' % (k - K) if isinstance(k, int) else k): v for k, v in sorted(seen.items(), key=lambda kv: (str(type(kv[0])), str(kv[0])))}))
