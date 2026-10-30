import sys
sys.path.insert(0, r'.')
from bx import *
def hw(a,n): return [s16(a+2*i) for i in range(n)]
print('walk', hw(0x800227F4,8))
print('land', hw(0x80022804,8))
print('sprint', hw(0x80022814,8))
print('ground', hw(0x80022824,32))
print('water', hw(0x80022864,32))
# jump table decode
def jt(base,n,first):
    d={}
    for i in range(n): d.setdefault(u32(base+4*i),[]).append(first+i)
    return d
for name,base,n,first in (('t1',0x800228AC,0x48,4),('t2',0x800229CC,0x2A,1),('t3',0x80022A74,0x4A,2)):
    print(name)
    for t,s in sorted(jt(base,n,first).items()): print(' ',hex(t),[hex(x) for x in s])
