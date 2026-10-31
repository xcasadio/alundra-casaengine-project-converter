"""key_facts.py - E20.h4f1 T0 (c): the values the probes P1 to P25 are predicted from, read in the replayed keys (disc/keys, critic/*), never in the DLL. Written and run BEFORE the probes; its output (key_facts.txt) is what predictions.md quotes.
usage: python -I key_facts.py KEYDIR CRITICDIR"""
import json
import os
import sys

KEYS, CRIT = sys.argv[1:3]
SIN = None


def key(name):
    return json.load(open(os.path.join(KEYS, 'water1_%s_pf.json' % name)))


def rows(name):
    return {r['t']: r for r in key(name)['rows']}


def orb(r, slot):
    return r['ents'].get(str(slot))


def sline(e):
    if e is None:
        return None
    return {k: e[k] for k in ('status', 'x', 'y', 'z', 'flags', 'fx', 'fy', 'fz', 'cc', 'd0', 'dc', 'e0', 'b274', 'b27c', 'w280', 'w284', 'w288', 'w28c', 'w290', 'anim_t', 'anim_c', 'adj13c', 'ground', 'slope', 'hb', 'atk_attr', 'atk_pow', 'c1cc', 'c1d0')}


def p(*a):
    print(*a)


R = rows('cast')
p('== P1 cast_pf: births (first row with the orb), z/flags/words at the end of the birth tick')
for slot, S in ((1, 42), (2, 62), (3, 82)):
    p(' slot', slot, 'S', S, 't=S', sline(orb(R[S], slot)))
    p('   t=S-1 present:', orb(R[S - 1], slot) is not None)
p('\n== P2 cast_pf slot 1 at S+1 = 43')
p(' ', sline(orb(R[43], 1)))
p('   hero at 42/43:', R[42]['hero'], R[43]['hero'])
p('\n== P4 the heal, t = 111..113')
for t in (111, 112, 113):
    r = R[t]
    p(' t', t, 'hero hp', r['hero']['hp'], 'events', r['events'], 'draws', r['draws'], 'rng0/1/2', r['rng0'], r['rng1'], r['rng2'], 'item', r['item'])
p('\n== P5 the release, t = 341..343')
for t in (341, 342, 343):
    r = R[t]
    p(' t', t, 'draws', r['draws'], 'item', r['item'], 'events', r['events'])
    for s in (1, 2, 3):
        p('   slot', s, sline(orb(r, s)))
p('\n== P6 the landings')
for t in range(378, 384):
    r = R[t]
    p(' t', t, {s: (e['status'], e['x'], e['y'], e['z'], e['w290'], e['adj13c'], e['ground']) for s, e in r['ents'].items()}, r['events'])
p('\n== P7 hero animation 0x34 / item freed')
for t in range(140, 144):
    p(' t', t, R[t]['hero']['anim_t'], R[t]['item'])
for t in (342, 343, 344):
    p(' t', t, R[t]['item'])
p('   table_full:')
T = rows('table_full')
for t in (141, 142, 168, 169, 170):
    p('    t', t, T[t]['item'], T[t]['hero']['anim_t'])
p('\n== P8 interruptions (the row of T and T+1)')
for T_ in (43, 62, 112, 143, 300):
    H = rows('hurt%d' % T_)
    for t in (T_, T_ + 1):
        r = H[t]
        p(' hurt%d t=%d item %s anim_t %s hp %s events %s orbs %s' % (T_, t, r['item'], r['hero']['anim_t'], r['hero']['hp'], r['events'], {s: (e['status'], e['x'], e['y'], e['z']) for s, e in r['ents'].items()}))
p('\n== P9 tgt_orbit_touch t=48..51')
H = rows('tgt_orbit_touch')
for t in (48, 49, 50, 51):
    r = H[t]
    p(' t', t, 'draws', r['draws'], 'events', r['events'], 'hits', r['hits'], 'resolved', r['resolved'])
    for s, e in r['ents'].items():
        p('    slot', s, {k: e.get(k) for k in ('status', 'type', 'x', 'y', 'c1cc', 'c1d0', 'touch', 'w290')} | ({'hp': e['hp']} if 'hp' in e else {}))
p('\n== P10 walls: first contact / death per orb in the keys (status leaves 2, or the slot disappears)')
for name in ('wall_col5', 'step_hb1_col5_9', 'walk_north_into_wall'):
    K = rows(name)
    out = {}
    for t in sorted(K):
        for s, e in K[t]['ents'].items():
            if e.get('type') != 19:
                continue
            if e['adj13c'] != 0 and ('first_adj', s) not in out:
                out[('first_adj', s)] = t
            if e['status'] != 2 and ('first_notnormal', s) not in out:
                out[('first_notnormal', s)] = t
    p(' ', name, {'%s@%s' % k: v for k, v in sorted(out.items(), key=lambda kv: (kv[0][1], kv[0][0]))})
p('\n== P11 edges: last row of each orb (x, y, adj13c)')
for name in ('edge_west_x20', 'edge_north_y10', 'edge_east_x1235', 'edge_south_y950'):
    K = rows(name)
    last = {}
    for t in sorted(K):
        for s, e in K[t]['ents'].items():
            if e.get('type') == 19:
                last[(s, e['id'])] = (t, e['x'], e['y'], e['adj13c'], e['status'])
    p(' ', name, last)
p('\n== P12 / P13 the Circle')
for name, ticks in (('circle_tap_200', (199, 200, 201, 346, 347, 348, 349)), ('circle_hold_330_360', (372, 373, 374, 375)), ('circle_hold_343_350', (341, 342, 343, 344, 350, 396, 397)), ('circle_hold_343_350_circfix', (342, 343, 344, 380, 381, 382))):
    K = rows(name)
    for t in ticks:
        r = K[t]
        p(' ', name, 't', t, 'item', r['item'], 'draws', r['draws'], 'anim_t', r['hero']['anim_t'], 'events', r['events'], {s: (e['status'], e['fz'], e['w290'], e['ground']) for s, e in r['ents'].items() if e.get('type') == 19})
p('\n== P14 tables')
for name in ('table_full', 'table_one_free', 'table_two_free'):
    K = rows(name)
    p(' ', name, 'orbs at 100:', {s: e['type'] for s, e in K[100]['ents'].items() if e.get('type') == 19}, 'free at', next((t for t in sorted(K) if t > 1 and K[t]['item']['inuse'] == 0), None))
p('\n== P15 / P16 attack and box')
for t in (43, 65, 66, 67, 342):
    e = orb(R[t], 1)
    p(' t', t, e['anim_t'], e['anim_c'], e['atk_attr'], e['atk_pow'], e['hb'])
p('   animation 0 -> 1 ticks (slot 1,2,3):', [next(t for t in sorted(R) if orb(R[t], s) is not None and orb(R[t], s)['anim_c'] == 1) for s in (1, 2, 3)])
p('\n== P17 the count at the release ticks')
for name in ('tgt_drop_near', 'tgt_three', 'tgt_topslot'):
    K = rows(name)
    p(' ', name, [(t, K[t]['count']) for t in (341, 342, 343)])
p('\n== P19 production equalities: drop_near / three (binary = _pf) and two_wrong_order / topslot (the _qfix) differ from their binary key at')
for a, b in (('tgt_drop_near', 'tgt_drop_near_qfix'), ('tgt_three', 'tgt_three_qfix'), ('tgt_two_wrong_order', 'tgt_two_wrong_order_qfix'), ('tgt_topslot', 'tgt_topslot_qfix')):
    A, B = rows(a), rows(b)
    diff = [t for t in sorted(A) if json.dumps(A[t]['ents'], sort_keys=True) != json.dumps(B[t]['ents'], sort_keys=True) or A[t]['draws'] != B[t]['draws']]
    p(' ', a, 'vs', b, 'rows differing:', len(diff), 'first', diff[:1])
p('\n== P20 cc/d0 = 0 at every row of the keys of free orbits; dc/e0 at the ticks around 380 (cast_pf slot 2)')
bad = sum(1 for t in R for e in R[t]['ents'].values() if e.get('type') == 19 and (e['cc'] != 0 or e['d0'] != 0))
p('  rows with cc/d0 != 0 in cast_pf:', bad)
p('\n== P21 crit_edge_west_x40')
C = json.load(open(os.path.join(CRIT, 'ckeys', 'edge_w40.json')))
for r in C:
    if r['t'] in (174, 175, 176, 198, 199, 200, 222, 223, 224, 225):
        p('  t', r['t'], 'inuse', r['inuse'], 'phase', r['phase'], r['orbs'])
p('\n== P22 crit locks (rows around T)')
for f, T_ in (('lock200', 200), ('lock342', 342), ('lockfull100', 100)):
    C = json.load(open(os.path.join(CRIT, 'clock', f + '.json')))
    for r in C:
        if T_ - 1 <= r['t'] <= T_ + 1:
            p('  ', f, 't', r['t'], 'inuse', r['inuse'], 'phase', r.get('phase'), 'draws', r.get('draws'), r['orbs'], r.get('events'))
p('\n== P23 crit_jump200')
C = json.load(open(os.path.join(CRIT, 'cjump', 'jump200.json')))
for r in C:
    if r['t'] in (199, 200, 201, 202, 210, 222):
        p('  t', r['t'], 'hero z', r['hz'], 'anim', r['hanim'], r['orbs'])
p('\n== P25 cast_pf slot 2 around 380 (dc/e0), wall_col5 slot 2 up to t=73')
for t in (379, 380, 381):
    e = orb(R[t], 2)
    p('  t', t, e and {k: e[k] for k in ('status', 'x', 'y', 'dc', 'e0', 'adj13c', 'w290', 'ground')})
W_ = rows('wall_col5')
for t in (71, 72, 73, 74):
    p('  wall_col5 t', t, {s: {k: e[k] for k in ('status', 'x', 'y', 'dc', 'e0', 'adj13c', 'w290')} for s, e in W_[t]['ents'].items() if e.get('type') == 19})
