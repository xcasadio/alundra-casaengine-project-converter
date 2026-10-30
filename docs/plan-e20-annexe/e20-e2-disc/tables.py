import sys
sys.path.insert(0, r'C:\Users\casad\scratchpad_dummy')
import os
os.chdir(os.path.dirname(os.path.abspath(__file__)))
sys.path.insert(0, os.path.dirname(os.path.abspath(__file__)))
from bx import *

def jt(base, n, first_state):
    byt = {}
    for i in range(n):
        t = u32(base + 4 * i)
        byt.setdefault(t, []).append(first_state + i)
    return byt

print("== table 0x800228AC (state-4, 0x48 entries) ==")
for t, st in sorted(jt(0x800228AC, 0x48, 4).items()):
    print("  %08x: states %s" % (t, ["0x%02x" % s for s in st]))
print("== table 0x800229CC (state-1, 0x2A entries) ==")
for t, st in sorted(jt(0x800229CC, 0x2A, 1).items()):
    print("  %08x: states %s" % (t, ["0x%02x" % s for s in st]))
print("== table 0x80022A74 (state-2, 0x4A entries) ==")
for t, st in sorted(jt(0x80022A74, 0x4A, 2).items()):
    print("  %08x: states %s" % (t, ["0x%02x" % s for s in st]))

def hw(base, n):
    return [s16(base + 2 * i) for i in range(n)]

print("== halfword tables ==")
for name, base, n in [("0x800227F4 walk sound by slope", 0x800227F4, 8),
                      ("0x80022804 landing sound by slope", 0x80022804, 8),
                      ("0x80022814 sprint sound by slope", 0x80022814, 8)]:
    print(name, hw(base, n))
print("0x80022824..0x80022864 (land dust parameters) 32 halfwords:", hw(0x80022824, 32))
print("0x80022864..0x800228A4 (water/slope dust parameters) 32 halfwords:", hw(0x80022864, 32))
print("bytes 0x800228A4:", [u8(0x800228A4 + i) for i in range(8)])
