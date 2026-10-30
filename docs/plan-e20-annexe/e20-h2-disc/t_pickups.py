"""Placed pickups of the sand cape (global sprite 62) and the aqua cape (global sprite 70): an entity whose SpriteTableIndex is 62 / 70 AND for which the map's SpriteTable has no local override (-1).
Chests (global sprite 30) holding Contents 32 / 40.  Read-only."""
import sys, os
sys.path.insert(0, os.path.dirname(os.path.abspath(__file__)))
import corpus
names = corpus.names()
for mid in corpus.map_ids():
    d = corpus.load_map(mid)
    si = d.get('SpriteInfo')
    if not si:
        continue
    st = si.get('SpriteTable') or []
    ents = (si.get('Entities') or {}).get('Entities') or []
    for k, e in enumerate(ents):
        if not e:
            continue
        t = e.get('SpriteTableIndex')
        override = st[t] if t is not None and t < len(st) else None
        kind = None
        if t in (62, 70) and override == -1:
            kind = 'PICKUP global sprite %d (%s)' % (t, 'sand cape' if t == 62 else 'aqua cape')
        elif t == 30 and override == -1 and e.get('Contents') in (32, 40):
            kind = 'CHEST contents %d (%s)' % (e['Contents'], 'sand cape' if e['Contents'] == 32 else 'aqua cape')
        if kind:
            print("map %d (%s) ent#%d %s pos=(%s,%s,h%s) enabled=%s progs ABCDEF=%s" % (mid, names.get(mid), k, kind, e['XPos'], e['YPos'], e['Height'], e['IsEnabled'],
                  [e.get('EventCodes%s_%sIndex' % (x, n)) for x, n in zip('ABCDEF', ('Load', 'Map', 'Tick', 'Touch', 'Deactivate', 'Interact'))]))
