"""freed2.py - h4f2: per key, the tick the object is freed (inuse becomes 0), the births, the deaths (status 4), the releases (ticks with draws) and the sounds, in one line"""
import json, os, sys
kd = sys.argv[1]
names = [l.split()[1][:-5] for l in open(os.path.join(kd, 'manifest.txt'))]
for n in names:
    d = json.load(open(os.path.join(kd, n + '.json')))
    rows = d['rows']
    freed = None
    prev = None
    births = []; deaths = []; seen = {}
    for r in rows:
        if r['item']['inuse'] == 0 and prev not in (None, 0) and freed is None:
            freed = r['t']
        prev = r['item']['inuse']
        for k, e in r['ents'].items():
            if e['type'] != 19:
                continue
            key = (k, e['id'])
            if key not in seen:
                seen[key] = e['status']; births.append(r['t'])
            elif seen[key] != e['status']:
                if e['status'] == 4:
                    deaths.append(r['t'])
                seen[key] = e['status']
    snd = [(r['t'], x) for r in rows for x in r['events'] if x.startswith('snd(') and x not in ('snd(400)',)]
    sndc = {}
    for t, x in snd:
        sndc.setdefault(x, []).append(t)
    draws = [(r['t'], r['draws']) for r in rows if r['draws']]
    print('%-40s freed %s | births %s | deaths %s | draws %s | sounds %s' % (n.replace('water2_', '').replace('_pf', ''), freed, births[:7], deaths[:7], draws[:12], {k: v[:5] for k, v in sndc.items()}))
