"""E20.h1 T0 (d): compares the rows of the throwaway probes (H1_OUT/A, H1_OUT/B) with expected.json (read from the keys BEFORE the run). usage: python -B cmp_probe.py EXPECTED.json PROBEDIR"""
import json, os, sys, glob
exp = json.load(open(sys.argv[1]))
root = sys.argv[2]
fails = 0
clauses = 0
def check(ok, msg):
    global fails, clauses
    clauses += 1
    if not ok:
        fails += 1
        print('FAIL', msg)
def rows(variant, name):
    return [json.loads(l) for l in open(os.path.join(root, variant, name + '.rows.jsonl')) if l.strip()]
def frames(variant, name):
    out = {}
    for l in open(os.path.join(root, variant, name + '.frames.txt')):
        if not l.strip():
            continue
        t, st, steps, eff = l.rstrip('\n').split(';')
        out[int(t)] = (int(st), int(steps), [e for e in eff.split('|') if e])
    return out
names = sorted(n for n in exp if os.path.exists(os.path.join(root, 'A', n + '.rows.jsonl')))
print('keys probed:', len(names))
for n in names:
    E = exp[n]['ticks']
    ra, fa, rb, fb = rows('A', n), frames('A', n), rows('B', n), frames('B', n)
    for t_s, e in E.items():
        t = int(t_s)
        # P1 variant A: state after the frame = rng2(t) = rng0(t+1); steps = draws + 1
        st, steps, _ = fa[t]
        check(st == e['rng2'], '%s P1 t=%d state %d != rng2 %d' % (n, t, st, e['rng2']))
        check(steps == e['draws'] + 1, '%s P1 t=%d steps %d != draws+1 %d' % (n, t, steps, e['draws'] + 1))
        # P4 variant A: the mirror; the cross-checks of life, magic, count, sounds
        r = ra[t - 1]
        check(r['hpmax'] == e['hpmax'] and r['stats_hpmax'] == e['hpmax'], '%s P4 t=%d hpmax entity %d stats %d key %d' % (n, t, r['hpmax'], r['stats_hpmax'], e['hpmax']))
        check(r['hp'] == e['hp'] and r['stats_hp'] == e['hp'], '%s P4 t=%d hp entity %d stats %d key %d' % (n, t, r['hp'], r['stats_hp'], e['hp']))
        check(r['mp'] == e['mp'] and r['mpmax'] == e['mpmax'], '%s t=%d mp %d/%d key %d/%d' % (n, t, r['mp'], r['mpmax'], e['mp'], e['mpmax']))
        check(r['count'] == e['count'], '%s t=%d count %d key %d' % (n, t, r['count'], e['count']))
        want = list(e['sounds'])
        check(r['sounds'] == want, '%s t=%d sounds %s key %s' % (n, t, r['sounds'], e['sounds']))
        # P2 / P3 variant B: the effects at creation
        rbt = rb[t - 1]
        got = [tuple(int(x) for x in g.strip('[]').split(',')) for g in [('[' + c + ']') for c in [''] ][:0]]
        got = []
        for g in rbt['now']:
            got.append(tuple(g))
        wantfx = [(f['anim'], f['cx'], f['cy'], f['cz'], f['fx'], f['fy'], f['fz']) for f in e['effects']]
        check([tuple(g) for g in got] == wantfx, '%s P2/P3 t=%d effects %s key %s' % (n, t, got[:2], wantfx[:2]))
        # P1 on variant B too
        stb, stepsb, _ = fb[t]
        check(stb == e['rng2'] and stepsb == e['draws'] + 1, '%s P1(B) t=%d state/steps' % (n, t))
print('clauses', clauses, 'FAIL', fails)
sys.exit(1 if fails else 0)
