import sys
sys.path.insert(0, r'.')
from bx import *
for i in range(8):
    print(i, hex(u32(0x800238DC+4*i)))
pr(0x80039130, 0x80039180)
