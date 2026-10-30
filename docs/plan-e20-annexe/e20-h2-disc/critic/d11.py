import sys
sys.path.insert(0, '.')
from lib import *
pr(0x8002F768, 0x8002F884)
print('table 0x80028D14')
for s in range(0x1c, 0x28):
    print('  state 0x%02x -> bytes %02x %02x' % (s, u8(0x80028D14+2*s), u8(0x80028D14+2*s+1)))
