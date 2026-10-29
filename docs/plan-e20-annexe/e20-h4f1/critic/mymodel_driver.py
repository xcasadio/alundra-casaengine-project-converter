# Critic's own model of the pilot 0x80035790 (phases 0/1/2, no guard-cancel side effects), from my reading of the listing; replayed on the discoverer's driver vectors.
import json, sys
from myexe import *
from mymodel_c75 import Mem, s32v, M
HERO=0x80127D30
T={0x2D:0x80023544, 0x2E:0x8002357C}
def model(m, item, spawn_ptr):
    m.log=[]; ret=None
    ph=s32v(m.r(0x80127160,4)); 
    def guard():
        slope=s32v(m.r(HERO+0x18C,4)); anim=s32v(m.r(HERO+0x88,4))
        return not (slope!=4 and anim-0x32 in (0,1))   # True = cancelled (returns 1)
    if ph==0:
        if guard(): return 'guard'
        base=T[item] if item==0x2D else 0x8002357C
        s1=base; cnt=s32v(m.r(0x8012715C,4)); 
        tick=u16(s1)
        if not (cnt<tick):
            while True:
                if cnt==tick:
                    p=spawn_ptr
                    if p:
                        p0,p1,p2,p3,bs,du=[s16(s1+2+2*i) for i in range(6)]
                        m.wr(p+0x70,4,0xFE); m.wr(p+0x274,4,p0&M); m.wr(p+0x278,4,p1&M); m.wr(p+0x27C,4,p2&M)
                        m.wr(p+0x288,4,0); m.wr(p+0x280,4,p3&M); m.wr(p+0x284,4,1)
                        v=bs+p3*cnt
                        rem=abs(v)%256*(1 if v>=0 else -1)
                        m.wr(p+0x28C,4,rem&M); m.wr(p+0x290,4,(du-cnt)&M)
                s1+=14; tick=u16(s1)
                if cnt<tick: break
            tick=u16(s1)
        else:
            tick=u16(s1)
        if tick!=0xFFFF: return 0
        m.wr(0x80127118,4,0); m.wr(0x80127160,4,(ph+1)&M); return 0
    if ph==1:
        if guard(): return 'guard'
        h=(s32v(m.r(0x80127118,4))+1)&M; m.wr(0x80127118,4,h)
        if s32v(h)==30:
            return 'heal30'   # heal + effects: out of this model's writes (compared by the sound/heal elsewhere)
        if s32v(h)<60: return 0
        m.wr(HERO+0x88,4,0x34); m.wr(0x80127160,4,(ph+1)&M); return 0
    if ph==2:
        if s32v(m.r(HERO+0x88,4))==0x34: return 0
        cnt=s32v(m.r(0x80134360,4))
        if cnt<=0: return 1
        for i in range(1,cnt+1):
            e=HERO+0x294*i
            if s32v(m.r(e+0x68,4))==0x13 and s32v(m.r(e+0x290,4))>0: return 0
        return 1
    return 0
d=json.load(open(sys.argv[1]))
n=bad=skipped=0
for v in d['vectors']:
    if v.get('binary_only'): continue
    item=v['args'][0]
    m=Mem(v['reads'])
    sp=v['stub_spawn_ret'].get('19',0) if v.get('stub_spawn_ret') else 0
    # spawn stub: only when the case asks for it
    sp = sp if v['case'].get('spawn') else 0
    try: r=model(m,item,sp)
    except KeyError as ex:
        bad+=1; print('UNLISTED',v['id'],ex); continue
    if r in ('guard','heal30'): skipped+=1; continue
    n+=1
    exp={(a,sz):val for a,sz,val in v['writes']}
    # compare only the addresses my model writes, plus the return
    got={}
    for a,sz,val in m.log: got[(a,sz)]=val
    modelled=set(got)|{(0x80127118,4),(0x80127160,4),(HERO+0x88,4)}
    expf={k:x for k,x in exp.items() if k in modelled or (spawn:=v['stub_spawn_ret'].get('19',0)) and 0 or k[0] in modelled}
    ok = (r==v['ret']) and all(exp.get(k)==val for k,val in got.items()) and all(k in got for k in exp if k[0] in (0x80127118,0x80127160,HERO+0x88) or (v['stub_spawn_ret'].get('19') and v['stub_spawn_ret']['19']<=k[0]<v['stub_spawn_ret']['19']+0x294))
    if not ok:
        bad+=1
        if bad<6: print('MISMATCH',v['id'],v['case'],'model ret',r,'vec ret',v['ret'],'got',{hex(a):x for (a,s),x in got.items()},'exp',{hex(a):x for (a,s),x in exp.items()})
print('driver vectors compared',n,'mismatches',bad,'skipped (guard cancel / heal tick)',skipped)
