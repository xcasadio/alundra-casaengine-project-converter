import sys,time
sys.path.insert(0,r"C:/Users/casad/AppData/Local/Temp/claude/D--development-repo-alundra-casaengine-project-converter/b00d1a72-420d-4acc-ab34-0c25fbdad3a1/scratchpad/t2-next/h4e2/h4o")
import wind2_lib as L
mode=sys.argv[1]
cells=L.cells_cols(5,5,(0,0,0x40,0))
tg=[dict(x=160,y=100)]
if mode=='slide': tg=[dict(x=160,y=100,clear=0x2000,set=0x100)]
res=L.run(ticks=70,targets=tg,cells=cells,query='dec',decoy=(900,800))
print('uninit',len(res['uninit']))
for r in res['rows']:
    if r['t']<34 or r['t']>66: continue
    e=r['ents'].get(res['targets'][0])
    print(r['t'],'push',r['push'],'T0(%.3f,%.3f z=%d fl=%x adj=%d,%d fin=%d,%d 13c=%d 1d0=%d gnd=%d)'%(e['x']/65536,e['y']/65536,e['z'],e['flags'],e['adjx'],e['adjy'],e['finx'],e['finy'],e['adj13c'],e['c1d0'],e['ground']))
