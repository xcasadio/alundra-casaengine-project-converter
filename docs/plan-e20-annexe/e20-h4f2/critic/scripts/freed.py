import json, glob, os, sys, re
kd=sys.argv[1]
out=[]
for f in sorted(glob.glob(os.path.join(kd,'*.json'))):
    d=json.load(open(f)); rows=d['rows']; name=os.path.basename(f)[7:-8]
    freed=None; born=[]; fx26=0; fx14=0; snds=[]; heal=None; fixed_by=None
    last=None; prevhp=None; draws=[]; nstart=0
    for i,r in enumerate(rows):
        it=r['item']
        if last is not None and last!=0 and it['inuse']==0 and freed is None: freed=r['t']
        if last==0 and it['inuse']!=0: nstart+=1
        last=it['inuse']
        for e in r['events']:
            if e.startswith('fx(id=26'): fx26+=1
            if e.startswith('fx(id=14'): fx14+=1
            m=re.match(r'snd\((\d+)\)',e)
            if m: snds.append((r['t'],int(m.group(1))))
        if r['draws']: draws.append((r['t'],r['draws']))
        if prevhp is not None and r['hero']['hp']!=prevhp and heal is None and r['hero']['hp']>prevhp: heal=(r['t'],prevhp,r['hero']['hp'])
        prevhp=r['hero']['hp']
    nb=sum(1 for _ in set((s,e['id']) for r in rows for s,e in r['ents'].items() if e['type']==19))
    out.append((name,freed,nb,fx26,fx14,heal,[s for s in snds if s[1] not in (0,)] ,sum(x[1] for x in draws),nstart))
for o in out: print(o)
