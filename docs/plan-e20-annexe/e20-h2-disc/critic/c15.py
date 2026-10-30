import json
P='D:/development/repo/alundra-casaengine-project-converter/data-extracted/data/'
d=json.load(open(P+'map_19.json',encoding='utf-8'))
T={(t['TileX'],t['TileY']):t for t in d['Map']['MapTiles']}
cur=[k for k,t in T.items() if ((t['GroundProperty']<<8)&0xE00)>>9==3 and (t['Flags']>>16)&0xC0]
print('current cells:',min(cur),max(cur),len(cur))
print('around preset:',[k for k in cur if abs(k[0]-46)<=2 and abs(k[1]-30)<=2])
best=None
for (x,y),t in T.items():
    R=4
    good=True
    for dx in range(-R,R+1):
        for dy in range(-R,R+1):
            q=T.get((x+dx,y+dy))
            if not q or ((q['GroundProperty']<<8)&0xE00)>>9!=3 or q['Height']!=2 or (q['Slope']&3) or (q['Flags']>>16)&0xC0: good=False;break
        if not good: break
    if good:
        dist=abs(x-46)+abs(y-30)
        if best is None or dist<best[0]: best=(dist,x,y)
print('nearest 9x9 flat current-free sand block centre (dist,x,y):',best)
