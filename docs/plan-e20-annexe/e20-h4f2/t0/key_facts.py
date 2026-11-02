"""key_facts.py - E20.h4f2 T0 (c): the expected values of the probes, read in the keys alone (nothing from the DLL), run BEFORE the first run of the probes.
usage: python -I key_facts.py KEYS_H4F2 CRIT_XA > key_facts.txt
Per key: the tick the item is freed (first row whose item in use is 0, as the tests of h4f1 read it), the births (tick:slot), the deaths (first row at the status 4 per slot), the draws in total, the heal rows (the sound 48), the effects 26 per row,
tc (R-EL-9: the first line where an orb at the status 2 at the line before realises another step than (dc, e0); None when none does), tm (the last line a living orb is at the status 2), the hero's life at the last line."""
import json
import os
import sys

KEYS, XA = sys.argv[1:3]
files = [(f[7:-8], os.path.join(KEYS, f)) for f in sorted(os.listdir(KEYS)) if f.startswith('water2_') and f.endswith('.json') and f != 'manifest.txt']
files += [(f[:-5], os.path.join(XA, f)) for f in sorted(os.listdir(XA)) if f.endswith('.json')]


def steps(a, b, limit=64):
    s = a
    for k in range(limit + 1):
        if s == b:
            return k
        s = (s * 0x7D2B89DD + 0xE06A02E7) & 0xFFFFFFFF
    return -1


for name, f in files:
    d = json.load(open(f))
    rows = d['rows']
    meta = d['meta']
    freed = next((r['t'] for r in rows if r['item']['inuse'] == 0), 0)
    births, deaths, seen = [], {}, {}
    tc, tm = None, None
    prev = None
    for r in rows:
        orbs = {int(i): e for i, e in r['ents'].items() if e['type'] == 19}
        for i, e in orbs.items():
            if prev is None or i not in prev or prev[i]['id'] != e['id']:
                births.append('%d:%d' % (r['t'], i))
            if e['status'] == 4 and (i, e['id']) not in deaths:
                deaths[(i, e['id'])] = r['t']
            if prev and i in prev and prev[i]['id'] == e['id'] and prev[i]['status'] == 2 and (e['x'] - prev[i]['x'], e['y'] - prev[i]['y']) != (e['dc'], e['e0']):
                tc = r['t'] if tc is None else min(tc, r['t'])
        if any(e['status'] == 2 for e in orbs.values()):
            tm = r['t']
        prev = orbs
    draws = sum(r['draws'] for r in rows)
    heal = [r['t'] for r in rows if 'snd(48)' in r['events']]
    fx26 = {r['t']: sum(1 for e in r['events'] if e.startswith('fx(id=26')) for r in rows if any(e.startswith('fx(id=26') for e in r['events'])}
    snd = {}
    for r in rows:
        for e in r['events']:
            if e.startswith('snd('):
                snd.setdefault(e, []).append(r['t'])
    print('%s | ticks %d | freed %d | births %s | deaths %s | draws %d | heal %s | fx26 %s | tc %s tm %s | hp_end %d mp_end %d | sounds %s' % (
        name, len(rows), freed, ','.join(births) or '-', ','.join('%d@%d' % (k[0], v) for k, v in sorted(deaths.items(), key=lambda kv: kv[1])) or '-', draws, heal, fx26 or '-', tc, tm,
        rows[-1]['hero']['hp'], rows[-1]['item']['mp'], {k: (v if len(v) < 6 else v[:5] + ['..']) for k, v in snd.items()}))
