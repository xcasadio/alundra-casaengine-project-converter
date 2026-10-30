import json, sys
P='D:/development/repo/alundra-casaengine-project-converter/data-extracted/data/'
mid=int(sys.argv[1]); c0,c1,r0,r1=map(int,sys.argv[2:6])
d=json.load(open(P+'map_%d.json'%mid,encoding='utf-8'))
W=d['Map']['Width']
T={(t['TileX'],t['TileY']):t for t in d['Map']['MapTiles']}
print('cols',c0,'..',c1,' (S=sand h=height; .=other  digit=height)')
for r in range(r0,r1+1):
    row=''
    for c in range(c0,c1+1):
        t=T[(c,r)]
        pr=((t['GroundProperty']<<8)&0xE00)>>9
        row+=('S%d'%t['Height'] if pr==3 else ('%d%d'%(pr,t['Height']) if pr else '.%d'%t['Height']))+' '
    print('%3d '%r,row)
