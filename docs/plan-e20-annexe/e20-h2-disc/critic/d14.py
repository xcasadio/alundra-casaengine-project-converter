import sys
sys.path.insert(0, '.')
from lib import *
for a in range(BASE, END, 4):
    x=w(a)
    if (x>>26)==0x2B and (x&0xFFFF)==0x18C:
        print('sw 0x18c at %08x in %08x'%(a, func_of(a)))
