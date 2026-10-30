import json, collections
P='D:/development/repo/alundra-casaengine-project-converter/data-extracted/data/'
for mid in (4,8,18,416,314):
    d=json.load(open(P+'map_%d.json'%mid,encoding='utf-8'))
    T={(t['TileX'],t['TileY']):t for t in d['Map']['MapTiles']}
    c=collections.Counter(); ex=[]
    for (x,y),t in T.items():
        pr=((t['GroundProperty']<<8)&0xE00)>>9
        if pr!=3: continue
        for dx,dy in ((1,0),(-1,0),(0,1),(0,-1),(1,1),(-1,-1),(1,-1),(-1,1)):
            q=T.get((x+dx,y+dy))
            if q:
                p2=((q['GroundProperty']<<8)&0xE00)>>9
                if p2>3 and q['Height']==t['Height']:
                    c[(p2,q['GroundProperty'],q['Walkability'])]+=1; ex.append((x,y))
    print(mid,dict(c),ex[:3])
