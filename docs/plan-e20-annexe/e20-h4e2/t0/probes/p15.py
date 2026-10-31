"""p15.py - E20.h4e2 T0 P15: a real Beannoid (native AI, sprite type 0x100 + 79 = 335) with and without the tornado: the position difference per tick equals the pushes (the first push at the tick 35). usage: python -B p15.py PROBE_OUT_DIR"""
import json, sys
OUT = sys.argv[1]
for (px, py) in [(160, 100), (150, 100), (100, 150), (100, 175), (200, 100)]:
    C = [json.loads(l) for l in open('%s/beannoid_%d_%d_cast.rows.jsonl' % (OUT, px, py)) if l.strip()]
    W = [json.loads(l) for l in open('%s/beannoid_%d_%d_witness.rows.jsonl' % (OUT, px, py)) if l.strip()]
    pushes = [l.split(',') for l in open('%s/beannoid_%d_%d_cast.pushes.csv' % (OUT, px, py)) if l.strip()]

    def pos(R, t):
        e = [e for e in R[t - 1]['ents'] if e[2] != 24]
        return (e[0][4], e[0][5])
    steps = [(pos(W, t)[0] - pos(W, t - 1)[0], pos(W, t)[1] - pos(W, t - 1)[1]) for t in range(35, 41)]
    diff = [(pos(C, t)[0] - pos(W, t)[0], pos(C, t)[1] - pos(W, t)[1]) for t in range(34, 41)]
    inc = [(diff[i][0] - diff[i - 1][0], diff[i][1] - diff[i - 1][1]) for i in range(1, len(diff))]
    pushed = [(int(p[2]), int(p[3])) for p in pushes if 35 <= int(p[0]) <= 40]
    print('Beannoid at (%d, %d): witness own steps per tick 35..40 %s ; cast minus witness at 34..40 %s ; its increase per tick %s ; pushes written %s ; equal: %s' % (px, py, steps, diff, inc, pushed, inc == pushed))
