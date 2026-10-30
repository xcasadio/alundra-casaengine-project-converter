import sys
sys.path.insert(0, '.')
from lib import *
print('swim table 0x80022E7C idx 0x1c..0x26')
for i in range(0x1c, 0x27):
    print('  state 0x%02x -> %08x' % (i, u32(0x80022E7C+4*i)))
