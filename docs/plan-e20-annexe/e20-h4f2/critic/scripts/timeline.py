import json, sys
d=json.load(open(sys.argv[1])); rows=d['rows']
prev=None
print(d['scenario'], d['meta']['hero'], 'ticks', len(rows))
last_anim=None; last_inuse=None; last_phase=None; last_hp=None; last_mp=None
orbs_prev={}
for i,r in enumerate(rows):
    t=r['t']; h=r['hero']; it=r['item']
    ev=[]
    if h['anim_t']!=last_anim: ev.append('anim_t=%s'%hex(h['anim_t']) if h['anim_t'] is not None else 'anim_t=None'); last_anim=h['anim_t']
    if it['inuse']!=last_inuse: ev.append('inuse=%s'%it['inuse']); last_inuse=it['inuse']
    if it['phase']!=last_phase: ev.append('phase=%s'%it['phase']); last_phase=it['phase']
    if h['hp']!=last_hp: ev.append('hp=%s'%h['hp']); last_hp=h['hp']
    if it['mp']!=last_mp: ev.append('mp=%s'%it['mp']); last_mp=it['mp']
    cur={}
    for s,e in r['ents'].items():
        if e['type']==19:
            cur[(s,e['id'])]=e
    for k,e in cur.items():
        if k not in orbs_prev: ev.append('birth slot%s st=%s'%(k[0],e['status']))
        else:
            pe=orbs_prev[k]
            if pe['status']!=e['status']: ev.append('slot%s status %s->%s'%(k[0],pe['status'],e['status']))
            if pe['w290']>0 and e['w290']<=0 and e['status']==2: ev.append('slot%s dur<=0 (release) fz=%s flags=%s'%(k[0],e['fz'],hex(e['flags'])))
    for k in orbs_prev:
        if k not in cur: ev.append('slot%s gone'%k[0])
    orbs_prev=cur
    if r['events']: ev.append('events=%s'%r['events'])
    if r['draws']: ev.append('draws=%s'%r['draws'])
    if ev: print(t, i, '; '.join(ev))
