import sys
sys.path.insert(0, '.')
from lib import *
pr(0x80039410, 0x80039460)
print('--- who reads +0xb4 byte with andi 0x40/0x80/0x10')
import re
hits=[]
for a in range(BASE, END, 4):
    x=w(a)
    # lw/lbu rt, 0xb4(rs)
    op=x>>26
    if op in (0x23,0x24) and (x&0xFFFF)==0xB4:
        # look ahead a few instrs for andi
        for k in range(1,6):
            y=w(a+4*k)
            if (y>>26)==0xC:
                hits.append((a, y&0xFFFF, func_of(a)))
                break
for h in hits: print('%08x andi 0x%x in %08x'%h)
