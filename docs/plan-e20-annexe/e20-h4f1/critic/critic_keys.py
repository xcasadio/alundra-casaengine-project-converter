"""critic: extra scenarios (never produced by the discoverer) on the discoverer's bench copy (w/h4o), python -B.  usage: python -B critic_keys.py OUT NAME x y [ticks]"""
import sys, os, json
HERE=os.path.dirname(os.path.abspath(__file__))
sys.path.insert(0, os.path.join(HERE,'w','h4o'))
import water1_lib as L
out, name, x, y = sys.argv[1], sys.argv[2], int(sys.argv[3]), int(sys.argv[4])
ticks = int(sys.argv[5]) if len(sys.argv)>5 else 420
os.makedirs(out, exist_ok=True)
res = L.run(ticks=ticks, herohp=(4,12), hero=(x,y), pf=True) if 'pf' in L.run.__code__.co_varnames else L.run(ticks=ticks, herohp=(4,12), hero=(x,y))
rows=res['rows']
# compact timeline
def orbs(r): return {i:e for i,e in r['ents'].items() if i!=0 and e.get('type')==19}
prev={}
free=None
for r in rows:
    t=r['t']
    if t>1 and r['inuse']==0 and prev.get('inuse',1)!=0 and free is None: free=t
    for i,e in orbs(r).items():
        if prev.get(('s',i))!=e['status']:
            print(f"t={t} slot {i} status {e['status']} dur(w290)={e['w290']} x={e['x']/65536:.1f}px y={e['y']/65536:.1f}px")
        prev[('s',i)]=e['status']
    prev['inuse']=r['inuse']
    # forget slots no more present
    for i in [k for k in prev if isinstance(k,tuple) and k[1] not in orbs(r)]: prev.pop(i)
print(name,'hero',(x,y),'item freed at',free)
json.dump([{'t':r['t'],'inuse':r['inuse'],'phase':r['phase'],'orbs':{str(i):[e['status'],e['w290'],e['x'],e['y']] for i,e in orbs(r).items()}} for r in rows], open(os.path.join(out,name+'.json'),'w'))
