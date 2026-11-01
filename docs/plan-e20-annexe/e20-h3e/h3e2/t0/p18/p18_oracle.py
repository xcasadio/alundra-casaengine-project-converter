"""p18_oracle.py - the steps of the generator tick by tick on the two rock arcs of E20.h3e2, on the SEEDED bench (the same runs as arc_rock_combined.py, the same seed at K).
What the plan's P18 needs and no key prints: from the seed posed at the end of K, the number of steps at the end of each tick, the per-frame step of the bench counted (it runs after the tick).
Also the sparks (effect_3BDD8) and the hero's PV of the tick. usage (from the seeded bench): python -B p18_oracle.py <bench> """
import os
import sys

BENCH = sys.argv[1]
os.chdir(BENCH)
sys.path.insert(0, BENCH)
import r2lib as L  # noqa: E402
from r2lib import *  # noqa: E402,F401,F403
import r2_rock as RK  # noqa: E402

SEED = 0x12345678
for name, x, hp0, walk in [('h1', 300, 10, [(320, 326, 'left')]), ('s1', 324, 5, [])]:
    rows = []
    st = {'j': 0}

    def tick(m, t):
        js = m.journal[st['j']:]
        st['j'] = len(m.journal)
        fx = [(x_[2][1], round(L.s32(x_[2][3]) / 65536, 2), round(L.s32(x_[2][4]) / 65536, 2), round(L.s32(x_[2][5]) / 65536, 2)) for x_ in js if x_[1] == 'effect_3BDD8']
        rows.append((t, m.peek(RK.RNG), fx, m.peeks(RK.HERO + 0x14)))

    ev = RK.run(x, out=lambda l: None, after_tick=tick, walk=walk, pf=True, seed_k=SEED, hp0=hp0)
    K = ev['K']
    print('%s departure %d hp0 %d: K=t%d' % (name, x, hp0, K))
    prev = None
    for t, rng, fx, hp in rows:
        if t <= K or t > K + 40:
            continue
        n = L.draws(SEED, rng, lim=200)
        end = n + 1  # the per-frame step of the bench follows the tick
        line = 't%d K+%d steps_at_end %d' % (t, t - K, end)
        if prev is not None:
            line += ' (+%d)' % (end - prev)
        prev = end
        if fx:
            line += ' fx(3BDD8)=%s' % (fx,)
        line += ' hp=%d' % hp
        print(line)
