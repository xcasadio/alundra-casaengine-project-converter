import json, glob, os, re, collections
root = r"D:/development/repo/alundra-casaengine-project-converter/data-extracted/data"
pat = re.compile(r'^map_(\d+)\.json$')
res={}
walk=collections.Counter(); gpwalk=collections.defaultdict(collections.Counter)
for p in glob.glob(root+"/map_*.json"):
    m=pat.match(os.path.basename(p))
    if not m: continue
    mid=int(m.group(1))
    d=json.load(open(p,encoding='utf-8'))
    mp=d['Map']; W=mp['Width']; H=mp['Height']
    tiles=mp['MapTiles']
    n3=0; adj_hi=0
    prop={}
    for t in tiles:
        pr=((t['GroundProperty']<<8)&0xE00)>>9
        prop[(t['TileX'],t['TileY'])]=(pr,t['Height'])
        if pr==3:
            n3+=1
            walk[t['Walkability']]+=1
    if n3:
        # sand cells with a 4-neighbour of prop>3 at same height
        for (x,y),(pr,h) in prop.items():
            if pr==3:
                for dx,dy in ((1,0),(-1,0),(0,1),(0,-1),(1,1),(-1,-1),(1,-1),(-1,1)):
                    q=prop.get((x+dx,y+dy))
                    if q and q[0]>3 and q[1]==h:
                        adj_hi+=1; break
        res[mid]=(n3,adj_hi)
print('maps with prop-3 cells:',len(res),'total cells',sum(v[0] for v in res.values()))
print('walkability of prop-3 cells:',dict(walk))
print('cells with same-height >3 neighbour:',{k:v for k,v in sorted(res.items()) if v[1]})
json.dump(res,open('c1.json','w'))
