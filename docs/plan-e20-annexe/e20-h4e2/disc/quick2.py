import sys,time
sys.path.insert(0,r"C:/Users/casad/AppData/Local/Temp/claude/D--development-repo-alundra-casaengine-project-converter/b00d1a72-420d-4acc-ab34-0c25fbdad3a1/scratchpad/t2-next/h4e2/h4o")
import wind2_lib as L
t0=time.time()
res=L.run(ticks=250,targets=[(140,100)],query='dec',decoy=(500,300))
print('time',time.time()-t0,'targets',res['targets'],'decoy',res['decoy'],'uninit',res['uninit'][:3])
for r in res['rows']:
    if r['t']<30 or r['t']>230: continue
    e=r['ents'].get(res['targets'][0])
    tor=[ (i,x) for i,x in r['ents'].items() if x['type']==24]
    print(r['t'],'push',r['push'],'q',[(q['n'],q['cands']) for q in r['queries']],'dirs',[(d['target'],d['d']) for d in r['dirs']],'tgt',(e['x']/65536,e['y']/65536,e['adjx'],e['adjy'],e['finx'],e['finy'],e['c1d0'],e['hp']) if e else None,'tor',[(i,x['status'],x['animend']) for i,x in tor],'hits',r['hits'], 'j',[L.jfmt(n,a) for n,a in r['journal'] if not(n=='sound' and a==0)][:3])
