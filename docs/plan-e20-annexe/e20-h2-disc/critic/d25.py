import sys
sys.path.insert(0, '.')
from lib import *
T=0x8004E428
cs=callers(T)
print(len(cs),'callers')
for c in cs:
    # constant a0 in the delay slot or preceding 6 instrs
    val=None
    cand=[c+4]+[c-4*k for k in range(1,8)]
    for a in cand:
        x=w(a); op=x>>26; rt=(x>>16)&31; rs=(x>>21)&31
        if op==9 and rt==4 and rs==0: val=x&0xFFFF; break
        if op==0 and (x&0x3F)==0x21 and ((x>>11)&31)==4: val='reg'; break
        if is_br(x) and a!=c+4: break
    print('%08x in %08x a0=%s'%(c,func_of(c),val))
