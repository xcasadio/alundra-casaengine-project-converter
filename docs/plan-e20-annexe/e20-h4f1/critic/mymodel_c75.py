# Critic's own model of C75 (orbit + flight paths) written from my reading of the listing 0x8007BD8C; replayed on the discoverer's vectors (comparable, non release).
import json, struct, sys
from myexe import *
M=0xFFFFFFFF
def s32v(x): x&=M; return x-(1<<32) if x&0x80000000 else x
class Mem:
    def __init__(s,reads): 
        s.b={}; s.w={}
        for a,sz,v in reads:
            for i in range(sz): s.b[a+i]=(v>>(8*i))&0xFF
    def r(s,a,sz):
        v=0
        for i in range(sz):
            if a+i in s.w: x=s.w[a+i]
            elif a+i in s.b: x=s.b[a+i]
            else: raise KeyError(hex(a+i))
            v|=x<<(8*i)
        return v
    def wr(s,a,sz,v):
        for i in range(sz): s.w[a+i]=(v>>(8*i))&0xFF
        s.log.append((a,sz,v&((1<<(8*sz))-1)))
def c75_orbit_flight(m,e):
    m.log=[]
    hero=0x80127D30
    held=m.r(0x80126F28,2)&0x20
    d=lambda off: e+off
    if not held:
        m.wr(d(0x290),4,(m.r(d(0x290),4)-1)&M)
    dur=s32v(m.r(d(0x290),4))
    if dur<=0:
        if dur!=0:
            m.wr(d(0xCC),4,m.r(d(0x274),4)); m.wr(d(0xD0),4,m.r(d(0x278),4)); 
            return 'flight'
        return 'release'
    mode=m.r(d(0x284),4); r=s32v(m.r(d(0x288),4)); p0=s32v(m.r(d(0x274),4))
    tgt=s32v(m.r(d(0x274+4*mode),4)) if True else 0   # binary reads [+0x274 + 4*mode] (mode word as read)
    p2=s32v(m.r(d(0x27C),4))
    if tgt<r:
        r=r-p2; cont= tgt<r
    else:
        r=r+p2+(64 if r<p0 else 0); cont= r<tgt
    if not cont:
        r=tgt; m.wr(d(0x284),4,(mode^1)&M)
    m.wr(d(0x288),4,r&M)
    ang=(m.r(d(0x28C),4)+m.r(d(0x280),4))&0xFF
    m.wr(d(0x28C),4,ang)
    sn=s16(0x800204F0+2*ang); cs=s16(0x800206F0+2*ang)
    hx=s32v(m.r(hero+0x114,4)); hy=s32v(m.r(hero+0x118,4)); hz=s32v(m.r(hero+0x11C,4))
    fx=s32v(m.r(hero+0xC4,4)); fy=s32v(m.r(hero+0xC8,4))
    X=s32v(m.r(d(0x114),4)); Y=s32v(m.r(d(0x118),4)); Z=s32v(m.r(d(0x11C),4))
    m.wr(d(0xCC),4,(hx+3*sn*r+fx-X)&M)
    m.wr(d(0xD0),4,(hy+2*cs*r+fy-Y)&M)
    m.wr(d(0xB8),4,(hz-Z+0x80000)&M)
    return 'orbit'
if __name__=='__main__':
    d=json.load(open(sys.argv[1]))
    bad=0;n=0;rel=0
    for v in d['vectors']:
        if v.get('binary_only') or v['kind'] not in ('orbit','flight'): continue
        m=Mem(v['reads']); e=v['args'][0]
        try: k=c75_orbit_flight(m,e)
        except KeyError as ex:
            bad+=1; print('UNLISTED',v['id'],ex); continue
        if k=='release': rel+=1; continue
        n+=1
        exp={(a,sz):val for a,sz,val in v['writes']}
        got={}
        for a,sz,val in m.log: got[(a,sz)]=val
        if exp!=got:
            bad+=1
            if bad<6: print('MISMATCH',v['id'],v['kind'],k,{x:y for x,y in exp.items() if got.get(x)!=y},{x:y for x,y in got.items() if exp.get(x)!=y})
    print('orbit/flight comparable vectors',n,'mismatches',bad,'(paths that reach the release, skipped:',rel,')')
