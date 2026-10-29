"""push_model_check.py - my own model of the force function 0x800366FC (the only consumer of +0xCC/+0xD0), written from ../lst/push_800366FC.txt, against the 200 vectors of the real code of e20-h4b/bin/vec/vec_push_800366FC.json (copied to ../push_check/).
adjX = ((ForceX +0xC4 + tabX[idx]) >> sh) + pushX ; adjY = ((ForceY +0xC8 + tabY[idx]) >> sh) + pushY ; idx = (+0x188) & 0xF ; sh = signed byte [[0x800E4334] + 8] & 31 ; the pushes are zeroed after the read ; the arrival Pos + adj is clamped
STRICTLY to [+0x108, +0xFC] on X and [+0x10C, +0x100] on Y (the clamp sets +0x13C = 1) ; the outputs are +0xDC, +0xE0.   usage: python -B push_model_check.py"""
import json,sys,os
M=0xFFFFFFFF
def s32(x):
    x&=M; return x-(1<<32) if x&0x80000000 else x
V=json.load(open(os.path.join(os.path.dirname(os.path.abspath(__file__)),'..','push_check','vec_push_800366FC.json')))['vectors']
class Mem:
    def __init__(s,vec):
        s.m={}
        for a,n,v in vec['reads']:
            for i in range(n): s.m[a+i]=(v>>(8*i))&0xFF
        s.o={}
    def g(s,a): return sum(s.m[(a+i)] << (8*i) for i in range(4))
    def gb(s,a): return s.m[a]
    def p(s,a,v):
        for i in range(4): s.o[a+i]=(v>>(8*i))&0xFF
def push_fn(S,e,tabx_base=0x80028B94,taby_base=0x80028BD4,mapw=0x800E4334):
    idx=S.g(e+0x188)&0xF
    pushx=s32(S.g(e+0xCC)); pushy=s32(S.g(e+0xD0))
    tabx=s32(S.g(tabx_base+4*idx)); taby=s32(S.g(taby_base+4*idx))
    blk=S.g(mapw); sh=S.gb(blk+8)
    shs=(sh if sh<128 else sh-256)&31
    S.p(e+0xD0,0); S.p(e+0xCC,0)
    ax=s32((s32(s32(S.g(e+0xC4))+tabx)>>shs)+pushx)
    ay=s32((s32(s32(S.g(e+0xC8))+taby)>>shs)+pushy)
    x=s32(S.g(e+0x114)); y=s32(S.g(e+0x118))
    mnx=s32(S.g(e+0x108))
    if s32(x+ax)<mnx: ax=s32(mnx-x); S.p(e+0x13C,1)
    else:
        mxx=s32(S.g(e+0xFC))                         # the maximum is read only when the minimum did not bound the arrival (0x80036780 follows the branch of 0x80036778)
        if mxx<s32(x+ax): ax=s32(mxx-x); S.p(e+0x13C,1)
    mny=s32(S.g(e+0x10C))
    if s32(y+ay)<mny: ay=s32(mny-y); S.p(e+0x13C,1)
    else:
        mxy=s32(S.g(e+0x100))
        if mxy<s32(y+ay): ay=s32(mxy-y); S.p(e+0x13C,1)
    S.p(e+0xDC,ax&M); S.p(e+0xE0,ay&M)
ok=bad=0; shifted=0; pushed=0; clamped=0
for v in V:
    S=Mem(v)
    try:
        push_fn(S,v['args'][0])
    except KeyError as ex:
        bad+=1; print('unlisted read in',v['id'],ex); continue
    real={}
    for a,n,val in v['writes']:
        if 0x801FFE00<=a<0x801FFF00: continue
        for i in range(n): real[a+i]=(val>>(8*i))&0xFF
    if S.o==real: ok+=1
    else:
        bad+=1
        if bad<4: print('MISMATCH',v['id'],{hex(a):(S.o.get(a),real.get(a)) for a in set(S.o)|set(real) if S.o.get(a)!=real.get(a)})
    sh=S.gb(S.g(0x800E4334)+8) if 0x800E4334 in [x for x,_,_ in []] else None
print('vectors',len(V),'agree',ok,'mismatch',bad)
