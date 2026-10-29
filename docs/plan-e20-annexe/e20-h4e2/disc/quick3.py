import sys,time
sys.path.insert(0,r"C:/Users/casad/AppData/Local/Temp/claude/D--development-repo-alundra-casaengine-project-converter/b00d1a72-420d-4acc-ab34-0c25fbdad3a1/scratchpad/t2-next/h4e2/h4o")
import wind2_lib as L
tg=eval(sys.argv[1]); a=int(sys.argv[2]); b=int(sys.argv[3]); q=sys.argv[4] if len(sys.argv)>4 else 'dec'
res=L.run(ticks=b,targets=tg,query=q,decoy=(900,800) if q=='dec' else None)
print('targets',res['targets'],'decoy',res['decoy'],'uninit',len(res['uninit']))
for r in res['rows']:
    if r['t']<a: continue
    es=[]
    for k,s in enumerate(res['targets']):
        e=r['ents'].get(s)
        if e: es.append('T%d(%.3f,%.3f f=%d,%d adj=%d,%d fin=%d,%d 13c=%d 1d0=%d hp=%d)'%(k,e['x']/65536,e['y']/65536,e['fx'],e['fy'],e['adjx'],e['adjy'],e['finx'],e['finy'],e['adj13c'],e['c1d0'],e['hp']))
    print(r['t'],'push',r['push'],'q',[(q['n'],q['cands']) for q in r['queries']],'dirs',[(d['target'],d['d']) for d in r['dirs']],' '.join(es),'hits',r['hits'])
