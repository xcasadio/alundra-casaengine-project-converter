import sys
sys.path.insert(0, r'.')
from bx import *
for a in (0x800663B8, 0x80067BC4, 0x8006A1B0, 0x8006B4B0, 0x8003A968):
    print(hex(a)); pr(a-0x1c, a+0x40); print('--')
