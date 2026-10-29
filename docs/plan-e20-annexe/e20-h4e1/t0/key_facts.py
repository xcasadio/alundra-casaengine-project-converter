"""key_facts.py - E20.h4e1 T0 (c): reads the expected values of the probes P1 to P11 in the REMADE keys (disc/keys/, critic/critic_keys/), never in the DLL.
usage: python -B key_facts.py KEYS_DIR CRITIC_KEYS_DIR OUT_JSON   (prints the facts; writes the expected values read by cmp_probe.py)
Per scenario: the entities by key id (birth order): per tick the row [type, slot, status, x, y, z, fx, fy, fz, flags, anim_t, animend, ground, c1d0] (z as the key gives it: the DLL's is the key minus 1, ADR-0026);
the spawns [tick, x, y, z_arg, ret]; rng0 and draws per tick; the item rows; the effects/sounds per tick."""
import json
import os
import sys

KEYS, CKEYS, OUT = sys.argv[1], sys.argv[2], sys.argv[3]
SCEN = {
    'cast': ('wind1_cast_pf', KEYS), 'cast_gateoff': ('wind1_cast_pf_gateoff', KEYS), 'one_near_dec': ('wind1_one_near_dec_pf', KEYS), 'one_near_dec_gateoff': ('wind1_one_near_dec_gateoff_pf', KEYS),
    'edge_west_x20': ('wind1_edge_west_x20_pf', KEYS), 'edge_north_y10': ('wind1_edge_north_y10_pf', KEYS), 'plateau_h64': ('wind1_plateau_h64_pf', KEYS),
    'cliff_hb2': ('wind1_cliff_hb2_pf', CKEYS), 'cliff_hb8': ('wind1_cliff_hb8_pf', CKEYS), 'cliff_hb9': ('wind1_cliff_hb9_pf', CKEYS), 'cliff_hb9_gateoff': ('wind1_cliff_hb9_gateoff_pf', CKEYS),
}
FIELDS = ['type', 'slot', 'status', 'x', 'y', 'z', 'fx', 'fy', 'fz', 'flags', 'anim_t', 'animend', 'ground', 'c1d0']
exp = {'fields': FIELDS, 'scenarios': {}}
for sc, (name, d) in SCEN.items():
    k = json.load(open(os.path.join(d, name + '.json')))
    rows = k['rows']
    ents = {}
    for r in rows:
        for slot, e in r['ents'].items():
            ents.setdefault(e['id'], {'ticks': {}})['ticks'][str(r['t'])] = [e['type'], int(slot), e['status'], e['x'], e['y'], e['z'], e['fx'], e['fy'], e['fz'], e['flags'], e['anim_t'], e['animend'], e['ground'], e['c1d0']]
    order = sorted(ents)
    elist = []
    for i in order:
        ts = sorted(int(t) for t in ents[i]['ticks'])
        elist.append({'id': i, 'birth': ts[0], 'last': ts[-1], 'slot': ents[i]['ticks'][str(ts[0])][1], 'ticks': ents[i]['ticks']})
    spawns = [[r['t'], s['args'][3], s['args'][4], s['args'][5], s['ret'], s['args'][2]] for r in rows for s in r['spawns']]
    exp['scenarios'][sc] = {
        'key': name, 'ents': elist, 'spawns': spawns, 'rng0': {str(r['t']): r['rng0'] for r in rows}, 'draws': {str(r['t']): r['draws'] for r in rows},
        'item': {str(r['t']): [r['item']['inuse'], r['item']['phase'], r['item']['counter'], r['mp']] for r in rows},
        'hero': {str(r['t']): [r['hero']['anim_t'], r['hero']['x'], r['hero']['y'], r['hero']['z']] for r in rows},
        'effects': {str(r['t']): r['effects'] for r in rows if r['effects']}, 'sounds': {str(r['t']): r['sounds'] for r in rows if r['sounds']},
        'hit_targets': {str(r['t']): r['hit_targets'] for r in rows if r['hit_targets']},
        'queries': [[r['t'], q['counter'], q['count_word'], q['n'], q['branch'], q['chosen']] for r in rows for q in r['queries']],
    }
json.dump(exp, open(OUT, 'w'), sort_keys=True)

def life(e):
    t = e['ticks']
    first = lambda f: next((int(x) for x in sorted(t, key=int) if f(t[x])), None)
    return dict(birth=e['birth'], slot=e['slot'], last=e['last'], land=first(lambda r: r[12] == 1), animend=first(lambda r: r[11] == 1), st4=first(lambda r: r[2] == 4), z_birth=t[str(e['birth'])][5],
                z_next=[t[str(e['birth'] + k)][5] for k in range(0, 4) if str(e['birth'] + k) in t], xy=(t[str(e['birth'])][3] / 65536, t[str(e['birth'])][4] / 65536), c1d0=first(lambda r: r[13] == 25), fz_birth=t[str(e['birth'])][8], status_birth=t[str(e['birth'])][2])
for sc in exp['scenarios']:
    s = exp['scenarios'][sc]
    print('==', sc, s['key'], 'entities', len(s['ents']), 'draws total', sum(s['draws'].values()))
    for e in s['ents']:
        print('  ', life(e))
    print('   spawns', [(a[0], a[4]) for a in s['spawns']])
    print('   effects', s['effects'], 'sounds', s['sounds'])
c = exp['scenarios']['cast']
print('cast z per tick of entity 1:', [(t, r[5]) for t, r in sorted(c['ents'][0]['ticks'].items(), key=lambda x: int(x[0]))[:14]])
o = exp['scenarios']['one_near_dec']
print('one_near hit_targets', {t: v for t, v in list(o['hit_targets'].items())[:6]})
for e in o['ents'][:3]:
    print('  one_near ent', e['id'], 'c1d0 first 25 at', [(t, r[13]) for t, r in sorted(e['ticks'].items(), key=lambda x: int(x[0])) if r[13]][:3])
