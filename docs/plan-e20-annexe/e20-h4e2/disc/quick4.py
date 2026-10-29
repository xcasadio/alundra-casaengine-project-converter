import sys,time
sys.path.insert(0,r"C:/Users/casad/AppData/Local/Temp/claude/D--development-repo-alundra-casaengine-project-converter/b00d1a72-420d-4acc-ab34-0c25fbdad3a1/scratchpad/t2-next/h4e2/h4o")
import wind2_lib as L
T=int(sys.argv[1]); n=int(sys.argv[2])
res=L.run(ticks=T+n,hurt=T)
print('uninit',len(res['uninit']))
for r in res['rows']:
    if r['t']<T-1: continue
    tor=[(i,x['status'],x['type'],x['c20']) for i,x in r['ents'].items() if i and x['type']==24]
    print(r['t'],'hero',hex(r['hero_anim_t']),'inuse',hex(r['inuse']),'ph',r['phase'],'cnt',r['counter'],'ptr',r['ptr_slot'],'id',r['ident'],'count',r['count'],'tor',tor,'draws',r['draws'],'ev',len(r['journal']),'fx',len(r['fxforce']))
    if r['t']==T+1 or r['t']==T:
        for (nme,a),f in zip([j for j in r['journal'] if j[0].startswith('effect')],r['fxforce']):
            print('    ',L.jfmt(nme,a),f)
