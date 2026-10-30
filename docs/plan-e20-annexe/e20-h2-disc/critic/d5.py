import sys
sys.path.insert(0, '.')
from lib import *
print('table 0x80022D3C idx 0x1e..0x26')
for i in range(0x1e, 0x27):
    print('  state 0x%02x -> %08x' % (i, u32(0x80022D3C+4*i)))
pr(0x800324B8, 0x80032560)
print('----')
pr(0x8003251C, 0x80032560)
print('---- 0x21')
pr(0x80032680, 0x800326A0)
print('---- 253c')
pr(0x8003253C, 0x80032560)
pr(0x800325E0, 0x80032600)
