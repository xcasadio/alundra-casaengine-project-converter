import sys, json
from my_maps import DATA, programs
mid=int(sys.argv[1]); recs=[int(x) for x in sys.argv[2].split(',')]
d=json.load(open(DATA+'map_%d.json'%mid,encoding='utf-8-sig'))
ents=d['SpriteInfo']['Entities']['Entities']
for r in recs:
    e=ents[r]
    print('record',r, None if e is None else {k:v for k,v in e.items() if k not in('MemoryAddress','_10')})
if len(sys.argv)>3:
    c0,c1,r0,r1=[int(x) for x in sys.argv[3].split(',')]
    by={(t['TileX'],t['TileY']):t for t in d['Map']['MapTiles'] if t}
    print('cells (col,row): Height/Slope/Walk/Ground -> word=(gp<<8|wk)')
    for r in range(r0,r1+1):
        print('row %2d: '%r + '  '.join('%d:%s'%(c, ('H%d/S%d/W%02X/G%02X=%04X'%(by[(c,r)]['Height'],by[(c,r)]['Slope'],by[(c,r)]['Walkability'],by[(c,r)]['GroundProperty'],(by[(c,r)]['GroundProperty']<<8)|by[(c,r)]['Walkability'])) if (c,r) in by else '--') for c in range(c0,c1+1)))
