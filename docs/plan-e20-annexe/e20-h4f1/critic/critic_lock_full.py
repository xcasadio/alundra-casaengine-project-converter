"""critic: cancel with the orb in the TOP slot (62 decoys) at the head of tick T; python -B critic_lock_full.py OUT T"""
import sys, os, json
HERE=os.path.dirname(os.path.abspath(__file__))
sys.path.insert(0, os.path.join(HERE,'w','h4o'))
import water1_lib as L
T=int(sys.argv[2])
def hook(m,t):
    if t==T:
        m.tick_no=t; m.call(0x800350C0)
res=L.run(ticks=T+30, herohp=(4,12), targets=[(1100,900)]*62, hook=hook)
def orbs(r): return {i:e for i,e in r['ents'].items() if i!=0 and e.get('type')==19}
out=[]
for r in res['rows']:
    out.append(dict(t=r['t'],inuse=r['inuse'],count=r['count'],events=[str(x) for x in r['journal'] if 'sound' not in str(x)],orbs={str(i):[e['status'],e['w290']] for i,e in orbs(r).items()}))
os.makedirs(sys.argv[1],exist_ok=True)
json.dump(out,open(os.path.join(sys.argv[1],f'lockfull{T}.json'),'w'))
for r in out:
    if T-1<=r['t']<=T+1: print(r)
