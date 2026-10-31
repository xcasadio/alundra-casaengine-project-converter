"""key_facts.py - E20.h4e2 T0 (c): the facts the predictions of the probes P2 to P22 are written from, read in the 69 remade keys (disc/keys/); none comes from the DLL. usage: python -B key_facts.py KEYDIR > key_facts.txt"""
import json, os, sys
K = sys.argv[1]


def L(n):
    return json.load(open(os.path.join(K, n + '.json')))


def row(d, t):
    return d['rows'][t - 1]


def tor(r):
    for k, e in r['ents'].items():
        if e['type'] == 24:
            return k, e
    return None, None


def tgt(r):
    return {k: e for k, e in r['ents'].items() if e['type'] != 24}


out = []
P = out.append
d = L('wind2_cast_pf')
k, e = tor(row(d, 34))
P('P2 cast: tick 34 tornado slot %s status %d type %d binary z %d (DLL %d) x %d y %d flags 0x%X atk (%s,%s) id %d; tick 33 tornado: %s' % (k, e['status'], e['type'], e['z'], e['z'] - 1, e['x'], e['y'], e['flags'], e['atk_attr'], e['atk_pow'], e['id'], tor(row(d, 33))[0]))
P('P2 cast: hero z binary %d at 34; ptr_slot %s ident %s at 34' % (row(d, 34)['hero']['z'], row(d, 34)['ptr_slot'], row(d, 34)['ident']))
P('P20/P21 cast: draws per tick (sum) %d; rng0 at 34 %d at 35 %d' % (sum(r['draws'] for r in d['rows']), row(d, 34)['rng0'], row(d, 35)['rng0']))
for t in (212, 213, 214, 215, 216, 240, 241, 242, 243):
    r = row(d, t)
    k, e = tor(r)
    P('P8 cast t=%d: tornado %s ; hero anim_t %d phase %d inuse %d counter %d count %d ident %s ptr_slot %s' % (t, None if e is None else (k, e['status'], e['animend']), r['hero']['anim_t'], r['item']['phase'], r['item']['inuse'], r['item']['counter'], r['count'], r['ident'], r['ptr_slot']))
d = L('wind2_one_far_fix_pf')
for t in (34, 35, 36, 37):
    r = row(d, t)
    P('P3/P5 one_far_fix t=%d: push %s ; target %s' % (t, r['push'], {k: (e['x'], e['y'], e['finx'], e['finy'], e['adjx'], e['adjy'], e['adj13c']) for k, e in tgt(r).items()}))
for n in ('dx320', 'dx321', 'dy240', 'dy241'):
    d = L('wind2_%s_fix_pf' % n)
    ts = [r['t'] for r in d['rows'] if r['push']]
    P('P6 %s_fix: first/last tick with a push %s %s ; count %d ; meta targets %s' % (n, ts[0] if ts else None, ts[-1] if ts else None, len(ts), d['meta']['targets']))
for n in ('skip_then_pick', 'skip_then_pick_rev'):
    d = L('wind2_%s_fix_pf' % n)
    P('P6 %s_fix: targets %s ; t=35 push %s ; t=36 push %s' % (n, d['meta']['targets'], row(d, 35)['push'], row(d, 36)['push']))
d = L('wind2_in_box_fix_pf')
P('P7 in_box_fix: ticks with a hit %s ; first tick with a push %s ; target c1d0 at 34..36 %s' % ([r['t'] for r in d['rows'] if r['hits']], next(r['t'] for r in d['rows'] if r['push']), [tgt(row(d, t))['1']['c1d0'] for t in (34, 35, 36)]))
# the hit box of the tornado: large until 174, small 174-176 (the 'hb' column of the tornado)
hbs = {}
for r in d['rows']:
    k, e = tor(r)
    if e:
        hbs.setdefault(tuple(e['hb']), []).append(r['t'])
P('P7 in_box_fix: tornado hb ranges: %s' % {str(h): (v[0], v[-1], len(v)) for h, v in hbs.items()})
d = L('wind2_hurt100_pf')
r = row(d, 100)
P('P9 hurt100 t=100: %d events, first 3 %s ; draws %d ; fxforce %s ; tornado %s ; item %s ; rng0 99 %d 100 %d 101 %d' % (len(r['events']), r['events'][:3], r['draws'], r['fxforce'][:3], tor(r), r['item'], row(d, 99)['rng0'], row(d, 100)['rng0'], row(d, 101)['rng0']))
P('P9 hurt100 effects: %d "fx(id=18" events ; sound events %s' % (sum(1 for ev in r['events'] if ev.startswith('fx(id=18')), [ev for ev in r['events'] if not ev.startswith('fx(')]))
P('P9 hurt100 t=101 tornado %s ; hero anim_t at 100..104 %s' % (tor(row(d, 101))[0], [row(d, t)['hero']['anim_t'] for t in range(99, 106)]))
for T in (10, 33, 34, 35, 36, 190, 212, 213, 214, 215, 216, 230):
    d = L('wind2_hurt%d_pf' % T)
    r = row(d, T)
    P('R-EL-6 hurt%d t=%d: events %d draws %d tornado %s item %s' % (T, T, len(r['events']), r['draws'], tor(r)[1] and tor(r)[1]['status'], r['item']))
for n in ('wall_col5_block', 'wall_col5_enemylike', 'step_col5'):
    for q in ('dec', 'fix'):
        d = L('wind2_%s_%s_pf' % (n, q))
        P('P17 %s_%s: target x,y,adj13c at 35..38,40: %s' % (n, q, [(t, [(e['x'], e['y'], e['adj13c']) for e in tgt(row(d, t)).values()]) for t in (35, 36, 37, 38, 40)]))
for n in ('edge_west', 'edge_east', 'edge_south', 'edge_north'):
    d = L('wind2_%s_fix_pf' % n)
    rows = [(r['t'], [(e['x'], e['y'], e['adj13c'], e['adjx'], e['finx'], e['adjy'], e['finy']) for e in tgt(r).values()]) for r in d['rows'][33:70]]
    # ticks where adjx != finx or adjy != finy (the tightened ticks)
    tight = [(t, v) for t, v in rows if any(a[3] != a[4] or a[5] != a[6] for a in v)]
    last = [(r['t'], [(e['x'], e['y'], e['adj13c']) for e in tgt(r).values()]) for r in d['rows'][-1:]]
    P('P16/P22 %s_fix: hero %s targets %s ; ticks 34..69 where adjusted != final: %s ; last row %s' % (n, d['meta']['hero'], d['meta']['targets'], [t for t, v in tight], last))
d = L('wind2_dy240_fix_pf')
rows = [(r['t'], [(e['adjx'], e['finx'], e['adjy'], e['finy']) for e in tgt(r).values()]) for r in d['rows'] if tgt(r)]
P('P22 dy240_fix: ticks where adjusted != final: %s' % [t for t, v in rows if any(a[0] != a[1] or a[2] != a[3] for a in v)])
d = L('wind2_cast_pf')
P('P14 cast: hero hp over the run %s' % sorted(set(r['hero']['hp'] for r in d['rows'])))
for n in ('three', 'ring8'):
    d = L('wind2_%s_fix_pf' % n)
    P('P14 %s_fix: hero hp %s ; push keys over the run %s' % (n, sorted(set(r['hero']['hp'] for r in d['rows'])), sorted(set(k for r in d['rows'] for k in r['push']))))
d = L('wind2_full_table_pf')
P('w8 full_table: ticks %d ; tornado ever %s ; item inuse at 33,34,35 %s ; draws sum %d' % (len(d['rows']), any(tor(r)[1] for r in d['rows']), [row(d, t)['item'] for t in (33, 34, 35)], sum(r['draws'] for r in d['rows'])))
d = L('wind2_one_free_slot_pf')
P('w8 one_free_slot: tornado slot at 34 %s ; count %s' % (tor(row(d, 34))[0], row(d, 34)['count']))
print('\n'.join(out))
