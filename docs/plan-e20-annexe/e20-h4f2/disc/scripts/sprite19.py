import json, sys
d = json.load(open(r"D:/development/repo/alundra-casaengine-project-converter/data-extracted/data/map_alundra.json", encoding='utf-8-sig'))
recs = {x['Header']['Sector5Id']: x for x in d['SpriteInfo']['SpriteRecords'] if x}
r = recs[19]
print(list(r.keys()))
print(json.dumps(r['Header'], indent=None))
for k in r:
    if k != 'Header':
        v = r[k]
        s = json.dumps(v)
        print(k, len(s), s[:1500])
