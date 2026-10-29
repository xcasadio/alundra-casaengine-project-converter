import json,sys,glob,os
def summ(path,maxruns=14):
    d=json.load(open(path)); R=d['rows']
    tg=d['target_slots']
    out=[]
    runs=[]; cur=None
    for r in R:
        key=None
        if r['push']:
            key=tuple((k,tuple(v)) for k,v in sorted(r['push'].items()))
        if key!=cur:
            if cur is not None: runs.append((start,r['t']-1,cur))
            cur=key; start=r['t']
    if cur is not None: runs.append((start,R[-1]['t'],cur))
    runs=[x for x in runs if x[2] is not None]
    hits=[(r['t'],r['hits']) for r in R if r['hits']]
    fin={}
    for k in tg:
        e=R[-1]['ents'].get(str(k))
        if e: fin[k]=(round(e['x']/65536,3),round(e['y']/65536,3),e['hp'])
    s=os.path.basename(path)+': pull runs=%d first=%s'%(len(runs),runs[0][0] if runs else None)
    s+=' | hits=%s'%hits[:8]
    s+=' | final=%s'%fin
    return s,runs
if __name__=='__main__':
    for p in sys.argv[1:]:
        s,runs=summ(p)
        print(s)
        for a,b,k in runs[:int(os.environ.get('RUNS','6'))]:
            print('    t%d..%d %s'%(a,b,[(sl,v) for sl,v in k]))
