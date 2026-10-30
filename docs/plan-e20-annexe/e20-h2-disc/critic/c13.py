import json, glob, re, collections
P='D:/development/repo/alundra-casaengine-project-converter/data-extracted/data/'
c=collections.Counter(); per=collections.defaultdict(collections.Counter)
for fp in sorted(glob.glob(P+'map_*.json')):
    mm=re.search(r'map_(\d+)\.json$',fp)
    if not mm: continue
    mid=int(mm.group(1)); d=json.load(open(fp,encoding='utf-8'))
    for t in d['Map']['MapTiles']:
        if ((t['GroundProperty']<<8)&0xE00)>>9==3:
            c[t['Slope']&3]+=1; per[mid][t['Slope']&3]+=1
print('sand cells by (Slope&3):',dict(c))
print({k:dict(v) for k,v in per.items() if any(s!=0 for s in v)})
