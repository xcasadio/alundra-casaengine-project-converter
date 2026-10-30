"""r2_rock_births.py - every entity born during the integrated rock key (other than the bomb and the child), and the bush cells cut: is a loot object (a heart) born by the grass near the rock?  usage: python -B r2_rock_births.py"""
import sys
import r2lib as L
from r2lib import *
import r2_rock as RK
cells, by = mapcells(14)
bush = sorted(c for c, t in by.items() if t['Walkability'] & 2)
print('bush cells within 3 tiles of the rock-approach bomb tile (11, 25) and of the hero tiles (12..14, 25):', [c for c in bush if 8 <= c[0] <= 17 and 22 <= c[1] <= 28])
SEEDS = [None, 0x12345678, 0x12345679, 0xDEADBEEF]
for seed_k, x in [(sd, xx) for sd in SEEDS for xx in (300, 308, 312, 316, 324)]:
    seen = {}
    state = {}
    def post(m):
        state['known'] = live_slots(m)
        state['cells'] = {c: m.peek(W.TILES + 0x604 + c[1] * W.ROW + c[0] * 8) & 0xFFFF for c in bush}
    def tick(m, t):
        for i in range(1, 64):
            e = W.ent(i)
            if (m.peeks(e + 0x10) or m.peek(e + 0x68)) and i not in state['known']:
                state['known'].add(i)
                seen[t] = seen.get(t, []) + [(i, m.peeks(e + 0x68), m.peeks(e + 0x10), m.peeks(e + 0x274), round(m.peeks(e + 0x114) / 65536, 1), round(m.peeks(e + 0x118) / 65536, 1), round(m.peeks(e + 0x11C) / 65536, 1))]
        now = {c: m.peek(W.TILES + 0x604 + c[1] * W.ROW + c[0] * 8) & 0xFFFF for c in bush}
        ch = [c for c in bush if now[c] != state['cells'][c]]
        if ch:
            seen.setdefault('cut', []).append((t, ch))
            state['cells'] = now
    ev = RK.run(x, out=lambda l: None, post_world=post, after_tick=tick, walk=[(320, 326, 'left')] if x <= 312 else [], pf=seed_k is not None, seed_k=seed_k)
    print('seed at K %s, per-frame step %s, departure %d: K=t%d heal %s picked %s | cells cut and entities born (tick: [(slot, type, status, kind, x, y, z)]): %s' % ('none (bench word)' if seed_k is None else '%08X' % seed_k, 'on' if seed_k is not None else 'off', x, ev['K'], ev.get('heal'), ev['picked'], {k: v for k, v in sorted(seen.items(), key=lambda kv: (str(type(kv[0])), str(kv[0])))}))
