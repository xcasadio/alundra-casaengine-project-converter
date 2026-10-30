import sys
sys.path.insert(0, '.')
from lib import *
TARGET=0x80127164
# constant tracking in sliding window: reg -> (value, addr_set)
def s16v(x): x&=0xFFFF; return x-0x10000 if x&0x8000 else x
hits=[]
const={}
for a in range(BASE, END, 4):
    x=w(a); op=x>>26; rs=(x>>21)&31; rt=(x>>16)&31; imm=x&0xFFFF
    # access?
    if op in (0x20,0x21,0x23,0x24,0x25,0x28,0x29,0x2B,0x22,0x26,0x2A,0x2E):
        if rs in const:
            ea=(const[rs][0]+s16v(imm))&0xFFFFFFFF
            if ea==TARGET: hits.append((a,'ld' if op<0x28 else 'st',func_of(a)))
    # update constants
    if op==0x0F: const[rt]=(imm<<16,a)
    elif op==0x09 and rs in const: const[rt]=((const[rs][0]+s16v(imm))&0xFFFFFFFF,a)  # addiu
    elif op==0x0D and rs in const: const[rt]=(const[rs][0]|imm,a)
    else:
        # invalidate written regs (approx)
        if op in (0x23,0x24,0x25,0x20,0x21,0x0C,0x0A,0x0B,0x08): const.pop(rt,None)
        elif op==0:
            rd=(x>>11)&31
            const.pop(rd,None)
    # drop stale entries
    for k in list(const):
        if a-const[k][1]>40: const.pop(k)
for h in hits: print('%08x %s in %08x'%h)
print(len(hits))
