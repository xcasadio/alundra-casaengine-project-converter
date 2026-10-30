import json, glob, re, collections
P='D:/development/repo/alundra-casaengine-project-converter/data-extracted/data/'
byte2=collections.Counter(); per={}
for fp in sorted(glob.glob(P+'map_*.json')):
    mm=re.search(r'map_(\d+)\.json$',fp)
    if not mm: continue
    mid=int(mm.group(1)); d=json.load(open(fp,encoding='utf-8'))
    for t in d['Map']['MapTiles']:
        pr=((t['GroundProperty']<<8)&0xE00)>>9
        if pr==3:
            b2=(t['Flags']>>16)&0xFF
            byte2[b2]+=1
            if b2: per.setdefault(mid,collections.Counter())[b2]+=1
print('octet2 of sand cells:',{hex(k):v for k,v in byte2.items()})
for k,v in per.items(): print(k,{hex(a):b for a,b in v.items()})
# check Flags == walkability | gp<<8 | b2<<16 | height<<24 ?
d=json.load(open(P+'map_402.json',encoding='utf-8'))
t=d['Map']['MapTiles'][100]
print(t, hex(t['Flags']))
