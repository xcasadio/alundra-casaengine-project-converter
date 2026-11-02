"""heal_keys.py - E20.h4f2 T0 (a): the keys where the heal of the phase 1 takes place (the row whose events hold the sound 48 and eight effects 14), the tick, the rise of the hero's life; the keys with no heal.
usage: python -I heal_keys.py KEYS_H4F2 CRIT_XA"""
import json, os, sys
files = []
for d in sys.argv[1:3]:
    files += [(f[:-5], os.path.join(d, f)) for f in sorted(os.listdir(d)) if f.endswith('.json')]
heal, none = [], []
for name, f in files:
    rows = json.load(open(f))['rows']
    hit = []
    for i, r in enumerate(rows):
        ev = r['events']
        s48 = sum(1 for e in ev if e == 'snd(48)')
        f14 = sum(1 for e in ev if e.startswith('fx(id=14'))
        if s48 or f14:
            prev = rows[i - 1]['hero']['hp'] if i else None
            hit.append((r['t'], s48, f14, prev, r['hero']['hp']))
    if hit:
        heal.append(name)
        print('  %-40s heal rows (t, sounds 48, effects 14, hp before, hp after): %s' % (name, hit))
    else:
        none.append(name)
print('\nkeys with the heal of the phase 1: %d; without: %d: %s' % (len(heal), len(none), none))
