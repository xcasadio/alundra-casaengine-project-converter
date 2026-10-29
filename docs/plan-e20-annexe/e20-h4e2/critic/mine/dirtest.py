import sys, struct, random
sys.path.insert(0, r"C:/Users/casad/AppData/Local/Temp/claude/D--development-repo-alundra-casaengine-project-converter/b00d1a72-420d-4acc-ab34-0c25fbdad3a1/scratchpad/t2-next/h4e2-critic/base/vech")
import emu
import mdis as m
M = 0xFFFFFFFF
def u32(a): return struct.unpack_from('<I', m.D, m.off(a))[0]
def s16(a): return struct.unpack_from('<h', m.D, m.off(a))[0]
THR = []
a = 0x80022688
while True:
    v = u32(a); THR.append(v)
    if v == 0xFFFFFFFF: break
    a += 4
print("thresholds", len(THR), THR[:6], '...', hex(THR[-2]))
def s32(x): x &= M; return x - (1<<32) if x & 0x80000000 else x
def mydir(dx, dy):
    dx &= M; dy &= M
    t0 = 2 * (1 if s32(dy) < 1 else 0) + (1 if s32(dx) < 0 else 0)
    a0 = (-dx) & M if s32(dx) < 0 else dx
    a1 = (-dy) & M if s32(dy) < 0 else dy
    a3 = a1 if a0 < a1 else a0
    k = 0
    while THR[k] < a3: k += 1
    # first index i with !(THR[i] <u a3): a2=i (works also for i=0)
    a2 = k
    a0 >>= (a2 & 31); a1 >>= (a2 & 31)
    v1 = s16(0x80022488 + 2 * ((a1 << 4) + a0))
    if t0 == 1: v1 = 8 - v1
    elif t0 == 0: v1 = v1 + 0x18
    elif t0 == 2: v1 = 0x18 - v1
    elif t0 == 3: v1 = v1 + 8
    return v1 & 0x1F
# NB: 'while THR[k] < a3: k += 1' finds first i with THR[i] >= a3 -> same as binary loop result
e = emu.Emu()
rnd = random.Random(7)
cases = []
for dx in range(-300, 301, 7):
    for dy in range(-300, 301, 7):
        cases.append((dx << 16, dy << 16))
for _ in range(20000):
    sh = rnd.choice([0, 4, 8, 12, 16, 20, 24, 28])
    cases.append((rnd.getrandbits(32 - 4) & (2**28-1) if False else (rnd.randint(-(1<<sh)-1, (1<<sh)+1)), rnd.randint(-(1<<sh)-1, (1<<sh)+1)))
cases += [(0x80000000, 0), (0, 0x80000000), (0x80000000, 0x80000000), (0x7FFFFFFF, 0x7FFFFFFF), (0, 0), (1, 0), (0, 1), (-1, 0), (0, -1), (0x14000000>>4, 0)]
bad = 0
import traceback
for dx, dy in cases:
    try:
        mine = mydir(dx, dy)
    except Exception as ex:
        print("EXC", dx, dy, hex(dx&M), hex(dy&M)); bad += 1; continue
    r = e.call(0x8002E814, dx & M, dy & M) & M
    if r != mine:
        bad += 1
        if bad < 5: print("DIFF", dx, dy, r, mydir(dx, dy))
print("cases", len(cases), "mismatches", bad)
