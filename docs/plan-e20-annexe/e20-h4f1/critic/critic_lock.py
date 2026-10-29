"""critic: the locked-branch cancel (0x80031BFC -> 0x800350C0) emulated at the head of tick T on the discoverer's bench copy; python -B critic_lock.py OUT T [ticks]"""
import sys, os, json
HERE=os.path.dirname(os.path.abspath(__file__))
sys.path.insert(0, os.path.join(HERE,'w','h4o'))
import water1_lib as L
T=int(sys.argv[2]); ticks=int(sys.argv[3]) if len(sys.argv)>3 else 420
def hook(m,t):
    if t==T:
        m.tick_no=t
        m.call(0x800350C0)
res=L.run(ticks=ticks, herohp=(4,12), hook=hook)
def orbs(r): return {i:e for i,e in r['ents'].items() if i!=0 and e.get('type')==19}
out=[]
for r in res['rows']:
    out.append(dict(t=r['t'],inuse=r['inuse'],phase=r['phase'],draws=r['draws'],events=[str(x) for x in r['journal']],orbs={str(i):[e['status'],e['w290'],e['x'],e['y'],e['z']] for i,e in orbs(r).items()}))
os.makedirs(sys.argv[1],exist_ok=True)
json.dump(out,open(os.path.join(sys.argv[1],f'lock{T}.json'),'w'))
for r in out:
    if T-1<=r['t']<=T+2 or r['events'] and r['t']>T-2 and r['t']<T+5: print(r['t'],'inuse',r['inuse'],'phase',r['phase'],'draws',r['draws'],'orbs',r['orbs'],r['events'])
print('last row orbs',out[-1]['orbs'],'inuse',out[-1]['inuse'])
