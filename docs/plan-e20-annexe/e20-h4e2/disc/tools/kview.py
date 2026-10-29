import json,sys
d=json.load(open(sys.argv[1]))
a=int(sys.argv[2]); b=int(sys.argv[3])
print(d['scenario'],d['meta'],'targets',d['target_slots'],'decoy',d['decoy_slot'])
for r in d['rows']:
    if r['t']<a or r['t']>b: continue
    es=[]
    for k,e in r['ents'].items():
        if e['type']==24: es.append('TOR%s:st%d'%(k,e['status']))
        elif 'hp' in e and e['type']==25 and e['hp']>=100 and abs(e['x']-6553600)<400*65536 and (e['x']>0): es.append('s%s(%.2f,%.2f)st%d'%(k,e['x']/65536,e['y']/65536,e['status']))
    print(r['t'],'hero',hex(r['hero']['anim_t']),'hp',r['hero']['hp'],'item',r['item'],'ptr',r['ptr_slot'],'cnt',r['count'],'draws',r['draws'],'push',r['push'],'q',[(q['n'],q['cands'][:4]) for q in r['queries']],'hits',r['hits'],' '.join(es[:6]),'ev',r['events'][:2])
