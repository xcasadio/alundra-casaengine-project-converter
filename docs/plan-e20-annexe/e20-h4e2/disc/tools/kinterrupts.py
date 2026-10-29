import json,glob,re,sys
rows=[]
for f in sorted(glob.glob('keys/wind2_hurt*_pf.json'),key=lambda p:int(re.search(r'hurt(\d+)',p).group(1))):
    d=json.load(open(f)); T=d['meta']['hurt']
    R=d['rows']
    freed=next((r['t'] for r in R if r['item']['inuse']==0 and r['t']>1),None)
    # first tick where inuse==0
    eff=[(r['t'],sum(1 for e in r['events'] if e.startswith('fx(')),r['draws']) for r in R if any(e.startswith('fx(id=18') for e in r['events'])]
    tor=[(r['t'],i,e['status']) for r in R for i,e in r['ents'].items() if e['type']==24]
    # tornado life
    births=[t for (t,i,s) in tor if s==2][:1]
    deaths=[t for (t,i,s) in tor if s==4][:1]
    th=[r for r in R if r['t']==T][0]
    ph=[(r['t'],r['item']['phase'],r['hero']['anim_t']) for r in R if r['t'] in (T-1,T,T+1)]
    print('hurt%-4d freed@%s fx(id=18) ticks=%s status3/4 first tick=%s tor_first2=%s ph/anim(T-1,T,T+1)=%s phaseT=%d ptr_slot=%s mp=%d'%(T,freed,eff,deaths,births,ph,th['item']['phase'],th['ptr_slot'],th['item']['mp']))
