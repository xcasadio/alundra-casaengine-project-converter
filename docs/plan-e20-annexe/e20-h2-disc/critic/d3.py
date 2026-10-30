import sys
sys.path.insert(0, '.')
from lib import *
for name, base in (('start',0x8002339C),('cancel',0x800233EC),('driver',0x800235F4)):
    print(name)
    for i in range(20):
        print('  obj 0x%02x -> %08x' % (0x1F+i, u32(base+4*i)))
print('--- dispatcher')
pr(0x8003499C, 0x80034AB0)
print('--- 80034a0c')
pr(0x80034A0C, 0x80034A30)
