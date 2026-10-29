import json, sys
from kv import load
P = 65536.0
def tor(r):
    for i, e in r['ents'].items():
        if e['type'] == 24: return int(i), e
    return None, None
k = load('wind2_cast_pf'); rows = k['rows']
print("=== cast_pf")
prev = None
for r in rows:
    i, e = tor(r)
    st = (i, e['status'], e['id'], e['z'], e['x']/P, e['y']/P, e['animend']) if e else None
    if st != prev and (e is None or prev is None or st[:3] != prev[:3] or st[6] != prev[6] ):
        print("t", r['t'], "tornado", st, "phase", r['item']['phase'], "inuse", r['item']['inuse'], "cnt", r['item']['counter'], "mp", r['item']['mp'], "hero anim", r['hero']['anim_t'], r['hero']['anim_c'])
    prev = st
# item release tick
rel = [r['t'] for r in rows if r['item']['inuse'] == 0]
print("first tick inuse==0:", rel[0] if rel else None, "; hero anim by tick sample:", [(r['t'], r['hero']['anim_t']) for r in rows if r['t'] in (1, 2, 33, 34, 214, 215, 216, 240, 241, 242, 243)])
print("total draws", rows[-1]['draws'], "events any:", any(r['events'] for r in rows), "pushes any:", any(r['push'] for r in rows), "hp min", min(r['hero']['hp'] for r in rows))
# hit boxes
hb = [(r['t'], e['hb']) for r in rows for i, e in r['ents'].items() if e['type'] == 24]
print("hb sample", hb[0], hb[1], hb[-1] if hb else None)
# count the ticks with a nonzero hitbox
wide = [t for t, h in hb if h and h[0] != 0]
print("ticks with hb set:", len(wide), wide[:1], wide[-3:])
