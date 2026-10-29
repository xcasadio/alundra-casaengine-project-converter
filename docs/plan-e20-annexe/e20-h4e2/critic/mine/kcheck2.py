import json, sys
from kv import load
P = 65536.0
def show(name, tgt='1', extra=None):
    k = load(name); rows = k['rows']
    print("===", name, k['meta']['targets'])
    pushes = [(r['t'], r['push']) for r in rows if r['push']]
    print(" first push ticks:", [(t, p) for t, p in pushes[:3]], "n pushes", len(pushes), "last", pushes[-1][0] if pushes else None)
    hits = [(r['t'], r['hits']) for r in rows if r['hits']]
    print(" hit ticks:", [t for t, h in hits][:12], "n", len(hits))
    if tgt in rows[0]['ents'] or True:
        pos = []
        for r in rows:
            e = r['ents'].get(tgt)
            if e and e['type'] != 24: pos.append((r['t'], e['x']/P, e['y']/P, e['status'], e['hp']))
        for p in pos:
            if p[0] in (33, 34, 35, 36, 37, 45, 46):
                print("  tgt", p)
    return rows
rows = show('wind2_one_far_fix_pf')
rows = show('wind2_in_box_fix_pf')
pull = [(r['t']) for r in rows if r['push']]
print(" in_box push ticks (first 3):", pull[:3], "-> first push tick", pull[0] if pull else None)
for r in rows:
    if r['t'] in (34, 59, 185, 186):
        print(" t", r['t'], "push", r['push'], "tgt", {i: (e['x']/P, e['y']/P, e['hp'], e['c1d0'], e['c1cc']) for i, e in r['ents'].items() if e['type'] != 24}, "queries", r['queries'])
