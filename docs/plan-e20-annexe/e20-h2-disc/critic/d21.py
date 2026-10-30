import sys
sys.path.insert(0, '.')
from lib import *
for t in (0x8003295c,):
    cs=callers(t)
    print(hex(t),[ '%08x(in %08x)'%(c,func_of(c)) for c in cs])
# also jumps (j) to it
for a in range(BASE,END,4):
    x=w(a)
    if (x>>26)==2 and jaltgt(x)==0x8003295c: print('j at %08x'%a)
