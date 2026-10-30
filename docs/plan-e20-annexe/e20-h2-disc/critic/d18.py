import sys
sys.path.insert(0, '.')
from lib import *
pr(0x8002BB60, 0x8002BBD0)
print('-----')
pr(0x8002BC60, 0x8002BCD0)
print('--- readers of 0x7164 (lw/sw with base lui 0x8012 and offset 0x7164)')
for a in range(BASE, END, 4):
    x=w(a)
    if (x>>26) in (0x23,0x2B) and (x&0xFFFF)==0x7164:
        # check a preceding lui 0x8012 within 6 instrs
        ok=False
        for k in range(1,8):
            y=w(a-4*k)
            if (y>>26)==0x0F and (y&0xFFFF)==0x8012 and ((y>>16)&31)==((x>>21)&31): ok=True;break
        if ok: print('%s at %08x in %08x'%('lw' if (x>>26)==0x23 else 'sw',a,func_of(a)))
