import json
P='D:/development/repo/alundra-casaengine-project-converter/data-extracted/data/'
presets=[(402,9,16,1),(450,20,46,2),(19,46,30,2),(26,7,34,1),(406,12,10,1)]
for mid,c,r,h in presets:
    d=json.load(open(P+'map_%d.json'%mid,encoding='utf-8'))
    T={(t['TileX'],t['TileY']):t for t in d['Map']['MapTiles']}
    ok=True; cur=0; hs=set(); desc=[]
    for dx in (-1,0,1):
        for dy in (-1,0,1):
            t=T[(c+dx,r+dy)]
            pr=((t['GroundProperty']<<8)&0xE00)>>9
            b2=(t['Flags']>>16)&0xFF
            if pr!=3 or (t['Slope']&3)!=0: ok=False
            if b2&0xC0: cur+=1
            hs.add(t['Height'])
    print(mid,(c,r,h),'3x3 all flat sand:',ok,'heights',hs,'cells with current:',cur,'centre height',T[(c,r)]['Height'])
