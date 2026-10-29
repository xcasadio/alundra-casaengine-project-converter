# Independent check (critic): orbit recurrence and push relation from my own reading of 0x8007BD8C, against the keys.
import json, sys, math
from myexe import *
SIN=[s16(0x800204F0+2*k) for k in range(256)]
COS=[s16(0x800206F0+2*k) for k in range(256)]
import os
def load(n,d='keysA'):
    for c in (f'{d}/water1_{n}.json', f'{d}/water1_{n}_pf.json'):
        if os.path.exists(c): return json.load(open(c))
    raise FileNotFoundError(n)
def rows_of(k): return {r['t']:r for r in k['rows']}
def orbs(r):
    return {int(i):e for i,e in r['ents'].items() if e.get('type')==19}
def check_orbit(name, d='keysA', verbose=True):
    k=load(name,d); R=rows_of(k); T=sorted(R)
    bad_rec=0; n_rec=0; bad_push={'prev':0,'cur':0}; n_push=0; examples=[]
    for t in T:
        if t-1 not in R: continue
        a=orbs(R[t-1]); b=orbs(R[t])
        for i,eb in b.items():
            ea=a.get(i)
            if ea is None or ea['status']!=2 and ea['status']!=3: continue
            # prior state (w284 mode, w288 r, w28c angle, w290 dur)
            mode, r, ang, dur = ea['w284'], ea['w288'], ea['w28c'], ea['w290']
            p0,p1,p2,p3 = ea['b274'], 3072, ea['b27c'], ea['w280']
            if ea['w290']<=0: continue
            # replay one tick of C75 (my reading)
            held = None
            # Circle hold: the key holds Circle from tick 1 only (hold='circle-at-tick-1' means pressed at tick 1); use meta
            # decrement unless Circle held
            hold_fn = k['meta'].get('hold')
            # derive from the observed duration: w290 after = dur-1 unless held
            # (we compare both and report)
            tgt = p0 if mode==0 else p1
            if tgt<r:
                r2=r-p2
                ok = tgt<r2
            else:
                r2=r+p2+(64 if r<p0 else 0)
                ok = r2<tgt
            m2=mode
            if not ok: r2=tgt; m2=mode^1
            a2=(ang+p3)&255
            n_rec+=1
            if (r2,a2,m2)!=(eb['w288'],eb['w28c'],eb['w284']):
                bad_rec+=1
                if len(examples)<3: examples.append((t,i,(r2,a2,m2),(eb['w288'],eb['w28c'],eb['w284'])))
            # push relation, using orb x,y of the previous row and the hero of previous (prev) or current (cur) row
            for lab,hr in (('prev',R[t-1]['hero']),('cur',R[t]['hero'])):
                px = hr['x'] + 3*SIN[a2]*r2 + hr['fx'] - ea['x']
                py = hr['y'] + 2*COS[a2]*r2 + hr['fy'] - ea['y']
                if (px,py)!=(eb['dc'],eb['e0']): bad_push[lab]+=1
            n_push+=1
    if verbose: print(f'{name}: recurrence {n_rec-bad_rec}/{n_rec}  push prev-hero bad={bad_push["prev"]}/{n_push} cur-hero bad={bad_push["cur"]}/{n_push}', examples)
    return n_rec,bad_rec,bad_push,n_push
if __name__=='__main__':
    for n in sys.argv[1:]: check_orbit(n)
