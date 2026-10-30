"""Entities of the extracted maps that hold the sand cape (32) or the aqua cape (40): chests (SpriteTableIndex 30, field Contents)
and placed pickups whose global sprite index is 30 + item (62 and 70).  Also strings that mention a cape or sand.  Read-only."""
import sys, os, re, json
sys.path.insert(0, os.path.dirname(os.path.abspath(__file__)))
import corpus

names = corpus.names()
print("== entities with Contents 32/40, or SpriteTableIndex 62/70")
for mid in corpus.map_ids():
    d = corpus.load_map(mid)
    si = d.get('SpriteInfo')
    if not si:
        continue
    ents = (si.get('Entities') or {}).get('Entities') or []
    for k, e in enumerate(ents):
        if not e:
            continue
        c = e.get('Contents')
        t = e.get('SpriteTableIndex')
        if c in (32, 40) or t in (62, 70):
            print("map %d (%s) ent#%d type=%s contents=%s pos=(%s,%s,h%s) enabled=%s dir=%s progs A..F=%s" % (
                mid, names.get(mid), k, t, c, e.get('XPos'), e.get('YPos'), e.get('Height'), e.get('IsEnabled'), e.get('SpriteDirection'),
                [e.get('EventCodes%s_%sIndex' % (x, n)) for x, n in zip('ABCDEF', ('Load', 'Map', 'Tick', 'Touch', 'Deactivate', 'Interact'))]))

print()
print("== map Strings mentioning a cape / sand (cape, sable, sand, voile? only cape/sable/sand)")
pat = re.compile(r'cape|sable|sand|ensabl|enfou|dune|desert|désert', re.I)
for mid in corpus.map_ids():
    d = corpus.load_map(mid)
    ss = d.get('Strings') or []
    for k, s in enumerate(ss):
        if isinstance(s, str) and pat.search(s):
            print("map %d (%s) str#%d: %s" % (mid, names.get(mid), k, s.replace('\n', ' ')[:400]))
