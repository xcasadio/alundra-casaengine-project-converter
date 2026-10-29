import json, glob, os
ROOT=r"D:/development/repo/alundra-casaengine-project-converter/data-extracted/data"
hits=[];n=0
for p in sorted(glob.glob(os.path.join(ROOT,'map_*.json'))):
    name=os.path.basename(p)
    if not name[4:-5].isdigit(): continue
    d=json.load(open(p,encoding='utf-8-sig'))
    si=d.get('SpriteInfo')
    if not si: continue
    n+=1
    for j,e in enumerate(((si.get('Entities') or {}).get('Entities')) or []):
        if not e: continue
        idx=e.get('SpriteTableIndex'); sd=e.get('SpriteDirection',0)
        if idx is None: continue
        if not (sd & 0x80) and idx==19: hits.append((name,j,e.get('IsEnabled')))
print(n,'maps; static placements of global sprite 19:',hits)
