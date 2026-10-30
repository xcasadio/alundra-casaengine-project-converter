import sys
sys.path.insert(0, r'.')
from bx import *
import struct
target = 0x8002FB14
res=[]
# scan the whole text for jal target
start=0x80010000; end=0x80020000+len(data)-0x800
import re
for a in range(0x80010000, 0x800F0000, 4):
    o = off(a)
    if o+4 > len(data): break
    w = struct.unpack_from('<I', data, o)[0]
    if w>>26 == 3 and ((w & 0x3FFFFFF)<<2) == (target & 0x0FFFFFFF):
        res.append(a)
print([hex(a) for a in res])
# also j (tail calls)
res=[]
for a in range(0x80010000, 0x800F0000, 4):
    o = off(a)
    if o+4 > len(data): break
    w = struct.unpack_from('<I', data, o)[0]
    if w>>26 == 2 and ((w & 0x3FFFFFF)<<2) == (target & 0x0FFFFFFF):
        res.append(a)
print('j', [hex(a) for a in res])
for a in (0x80031BDC,0x80031C3C):
    pr(a-24,a+8); print('--')
