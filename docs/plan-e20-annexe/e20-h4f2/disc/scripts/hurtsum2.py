"""hurtsum2.py - h4f2 discovery: for each interruption / lock key, what the cancel does at the tick T (R-EL-6): the item freed, the births, the effects 26 (positions), the destroyed orbs, the heal, the sound"""
import json, sys, os
kd = sys.argv[1]
names = sys.argv[2:]
for n in names:
    d = json.load(open(os.path.join(kd, n + '.json')))
    rows = d['rows']; m = d['meta']
    T = m.get('hurt')
    print('==', d['scenario'], 'hurt', T, 'lock', m.get('lock'))
    prev = None
    born = []
    for r in rows:
        it = (r['item']['inuse'], r['item']['phase'])
        orbs = {k: e for k, e in r['ents'].items() if e['type'] == 19}
        if prev is None or it != prev[0]:
            print('  t%03d item inuse=%#x phase=%d counter=%d heal=%d hero anim=%#x hp=%s mp=%s' % (r['t'], it[0], it[1], r['item']['counter'], r['item']['heal'], r['hero']['anim_t'], r['hero']['hp'], r['item']['mp']))
        if prev is not None:
            for k, e in orbs.items():
                if k not in prev[1]:
                    print('  t%03d orb born slot %s' % (r['t'], k))
            for k, e in prev[1].items():
                if k not in orbs:
                    print('  t%03d orb gone slot %s (last status %d)' % (r['t'], k, e['status']))
                elif orbs[k]['status'] != e['status']:
                    print('  t%03d orb slot %s status %d -> %d' % (r['t'], k, e['status'], orbs[k]['status']))
        ev = [x for x in r['events'] if not x.startswith('attach') ]
        if ev and (T is None or True):
            fx26 = [x for x in ev if 'id=26' in x]
            other = [x for x in ev if 'id=26' not in x]
            s = ''
            if fx26: s += ' fx26 x%d first=%s' % (len(fx26), fx26[0])
            if other: s += ' others=%s' % ('; '.join(o if 'id=14' not in o else 'fx14' for o in other))
            print('  t%03d events:%s draws=%s' % (r['t'], s, r['draws']))
        prev = (it, orbs)
    print('  last row: inuse=%#x phase=%d count=%d anim=%#x orbs alive=%s' % (rows[-1]['item']['inuse'], rows[-1]['item']['phase'], rows[-1]['count'], rows[-1]['hero']['anim_t'], [k for k, e in rows[-1]['ents'].items() if e['type'] == 19]))
