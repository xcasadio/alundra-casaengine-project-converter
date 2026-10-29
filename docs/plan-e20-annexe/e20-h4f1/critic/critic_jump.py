"""critic: the hero jumps (Cross at tick T) while the orbs orbit; python -B critic_jump.py OUT T"""
import sys, os, json
HERE=os.path.dirname(os.path.abspath(__file__))
sys.path.insert(0, os.path.join(HERE,'w','h4o'))
import water1_lib as L
import world as W
T=int(sys.argv[2])
def hold(t):
    v = W.CIRCLE if t==1 else 0
    if T<=t<=T+2: v |= W.CROSS
    return v
res=L.run(ticks=T+80, herohp=(4,12), hold_fn=hold)
def orbs(r): return {i:e for i,e in r['ents'].items() if i!=0 and e.get('type')==19}
out=[]
for r in res['rows']:
    h=r['ents'].get(0,{})
    out.append(dict(t=r['t'],hz=h.get('z'),hanim=r['hero_anim_t'],orbs={str(i):[e['status'],e['z'],e['fz'],e['w290']] for i,e in orbs(r).items()}))
os.makedirs(sys.argv[1],exist_ok=True)
json.dump(out,open(os.path.join(sys.argv[1],f'jump{T}.json'),'w'))
for r in out:
    if T-1<=r['t']<=T+40 and r['t']%3==0 or r['t'] in (T,T+1,T+2): print(r['t'],'hero z',r['hz'],'anim',r['hanim'],'orb1',r['orbs'].get('1'))
