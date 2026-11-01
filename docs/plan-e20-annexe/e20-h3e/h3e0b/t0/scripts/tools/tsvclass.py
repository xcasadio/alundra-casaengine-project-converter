"""tsvclass.py OLD NEW : classify the cell differences of two per-tick keys (m10 dep_*.tsv) by the model of h3e0b.
Model: t < Knew : new == old except the bomb status at the birth tick (N: 1 -> 2) ; t >= Knew : new == old[t+1] (M, the fuse is one tick shorter)
 and the pad-driven columns (hero, money) of a key whose pad is posed on absolute ticks (A) : new == old[t]. Anything else is UNCLASSIFIED."""
import sys
def load(p):
    L=[l.rstrip('\r\n') for l in open(p,encoding='utf-8')]
    hdr=L[0]; cols=L[1].split('\t'); rows={}
    for l in L[2:]:
        if not l.strip(): continue
        c=l.split('\t'); rows[int(c[0])]=c
    return hdr,cols,rows
def kof(hdr):
    import re
    return int(re.search(r'K=(\d+)',hdr).group(1))
def classify(old,new):
    ho,co,ro=load(old); hn,cn,rn=load(new)
    assert co==cn
    Ko,Kn=kof(ho),kof(hn)
    out={'N':[], 'M':0,'A':[],'same':0,'UNCL':[]}
    hero=[i for i,c in enumerate(co) if c in('hx','hy','hz','hp','hanim','htarg')]
    mon=co.index('money')
    for t in sorted(rn):
        n=rn[t]; o=ro.get(t); o1=ro.get(t+1)
        for i,c in enumerate(co):
            if i==0: continue
            if o is not None and n[i]==o[i] and (o1 is None or n[i]==o1[i] or t<Kn):
                out['same']+=1; continue
            if c=='bst' and t==4 and o and o[i]=='1' and n[i]=='2': out['N'].append((t,c,'1->2')); continue
            if t>=Kn and o1 is not None and n[i]==o1[i]: out['M']+=1; continue
            if o is not None and n[i]==o[i]: 
                # equal to the absolute-tick value but not to the shifted one
                out['A'].append((t,c)); continue
            out['UNCL'].append((t,c,o[i] if o else None,n[i]))
    return Ko,Kn,len(ro),len(rn),out
if __name__=='__main__':
    Ko,Kn,no,nn,out=classify(sys.argv[1],sys.argv[2])
    print('Kold',Ko,'Knew',Kn,'rows old',no,'new',nn,'N',len(out['N']),'M cells',out['M'],'A cells',len(out['A']),'UNCL',len(out['UNCL']))
    if out['A']:
        ts=[a[0] for a in out['A']]; cs=sorted(set(a[1] for a in out['A']))
        print(' A ticks',min(ts),'..',max(ts),'cols',cs)
    for u in out['UNCL'][:20]: print(' UNCL',u)

def a_detail(old,new):
    Ko,Kn,no,nn,out=classify(old,new)
    by={}
    for t,c in out['A']: by.setdefault(c,[]).append(t)
    return {c:(min(v),max(v),len(v)) for c,v in sorted(by.items())}
