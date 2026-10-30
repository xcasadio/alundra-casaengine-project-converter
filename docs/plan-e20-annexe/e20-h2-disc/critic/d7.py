import sys
sys.path.insert(0, '.')
from lib import *
print('slope table 0x80022D1C')
for i in range(8):
    print('  slope %d -> %08x' % (i, u32(0x80022D1C+4*i)))
print('swim table? states 0x20..0x24 at 0x80022D3C already; look for other tables')
pr(0x80032660, 0x80032690)
print('death 0x80022FBC 0x1e..0x26')
for i in range(0x1e, 0x27):
    print('  state 0x%02x -> %08x' % (i, u32(0x80022FBC+4*i)))
