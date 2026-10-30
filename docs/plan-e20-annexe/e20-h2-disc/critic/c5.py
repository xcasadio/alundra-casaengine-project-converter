import json, re, glob, collections
P='D:/development/repo/alundra-casaengine-project-converter/data-extracted/data/'
for fp in sorted(glob.glob(P+'map_*.json')):
    mm=re.search(r'map_(\d+)\.json$',fp)
    if not mm: continue
    mid=int(mm.group(1))
    d=json.load(open(fp,encoding='utf-8'))
    for i,e in enumerate(d['SpriteInfo']['Entities']['Entities']):
        if e and e.get("Contents") in (32,40):
            print(mid,i,{k:e[k] for k in ('Contents','SpriteTableIndex','XPos','YPos','Height','IsEnabled')})
