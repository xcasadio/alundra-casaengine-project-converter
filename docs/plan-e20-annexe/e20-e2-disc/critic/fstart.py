import sys
sys.path.insert(0, r'.')
from bx import *
import struct
def func_start(a):
    # walk back to the nearest 'addiu sp, sp, -N' (27bdXXXX with negative imm) preceded by jr ra/nop
    x = a & ~3
    while x > a - 0x2000:
        w = u32(x)
        if (w >> 16) == 0x27bd and (w & 0x8000):
            return x
        x -= 4
    return None
for a in (0x800663B8, 0x80067BC4, 0x8006A1B0, 0x8006B4B0):
    print(hex(a), 'in function starting', hex(func_start(a)))
