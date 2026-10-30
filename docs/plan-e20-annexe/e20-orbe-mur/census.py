"""Census of the world keys of E20.h4f1 and E20.h4f2 where an orb meets the decor (Q-ORBE-MUR, answer B of the author, R-EL-9). For each key: tc, the first line t where an
orb realized another step than the one it asked (the word +0xDC/+0xE0, the clamp to the map included in that word); tm, the last line where an orb (type 19) is alive
(status 2); rel, the first line where the item is free; the last line, its life and magic points. Reads the slots line by line, a recycled slot counts as a new orb.
usage: python census.py <annex root> <output file>"""
import glob
import json
import os
import sys

root, out = sys.argv[1], sys.argv[2]
lines = ['key tc tm rel last hp mp']
for slice_name, pats in (('h4f1', ['e20-h4f1/disc/keys/*.json', 'e20-h4f1/critic/**/*.json']), ('h4f2', ['e20-h4f2/disc/keys/*.json', 'e20-h4f2/critic/**/*.json'])):
    files = sorted({f for p in pats for f in glob.glob(os.path.join(root, p), recursive=True)})
    n = hit = 0
    for f in files:
        try:
            k = json.load(open(f, encoding='utf-8'))
        except Exception:
            continue
        if not isinstance(k, dict) or 'rows' not in k or not k['rows'] or 'item' not in k['rows'][0]:
            continue
        n += 1
        prev, tc, tm, rel = {}, None, None, None
        for r in k['rows']:
            alive = {}
            for s, e in r.get('ents', {}).items():
                if e.get('type') != 19 or 'dc' not in e:
                    continue
                alive[s] = e
                if e['status'] == 2:
                    tm = r['t']
                p = prev.get(s)
                if p and p['status'] == 2 and e['status'] == 2 and (e['x'] - p['x'], e['y'] - p['y']) != (e['dc'], e['e0']):
                    if tc is None or r['t'] < tc:
                        tc = r['t']
            prev = alive
            if rel is None and r['t'] > 5 and r['item']['inuse'] == 0:
                rel = r['t']
        if tc is not None:
            hit += 1
            last = k['rows'][-1]
            lines.append('%s/%s %d %d %s %d %d %d' % (slice_name, os.path.basename(f), tc, tm, rel, last['t'], last['hero']['hp'], last['item']['mp']))
    lines.append('%s: %d keys read, %d with a contact' % (slice_name, n, hit))
open(out, 'w', encoding='utf-8', newline='\n').write('\n'.join(lines) + '\n')
print('\n'.join(lines))
