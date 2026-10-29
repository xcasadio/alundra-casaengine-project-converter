import json,sys
MAP=r"D:/development/repo/alundra-casaengine-project-converter/data-extracted/data/map_alundra.json"
d=json.load(open(MAP,encoding='utf-8-sig'))
recs={}
for x in d['SpriteInfo']['SpriteRecords']:
    if x: recs[x['Header']['Sector5Id']]=x
print(sorted(recs)[:40], len(recs))
r=recs[int(sys.argv[1])]
def show(o,ind=0,maxd=3):
    if isinstance(o,dict):
        for k,v in o.items():
            if isinstance(v,(dict,list)) and ind<maxd:
                print(' '*ind+k+':'); show(v,ind+2,maxd)
            else:
                s=json.dumps(v); print(' '*ind+k+': '+(s if len(s)<200 else s[:200]+'...'))
    elif isinstance(o,list):
        print(' '*ind+'[list len %d]'%len(o))
        for i,v in enumerate(o[:3]):
            print(' '*ind+'- item %d'%i); show(v,ind+2,maxd)
show(r,0,2)
