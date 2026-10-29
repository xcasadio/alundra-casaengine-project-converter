import sys, math, struct
sys.path.insert(0, 'w/tools')
import exelib as E
def u16(a): return struct.unpack_from('<H', E.DATA, E.off(a))[0]
def tab(base, n, rec=14):
    out = []
    for i in range(n):
        a = base + i*rec
        out.append((u16(a), E.s16(a+2), E.s16(a+4), E.s16(a+6), E.s16(a+8), E.s16(a+10), E.s16(a+12)))
    return out
print("TABLE eau1 0x80023544 (tick,p0,p1,p2,p3,base,dur) x3 + sentinel")
for r in tab(0x80023544, 4): print(r)
print("TABLE eau2 0x8002357C x6 + sentinel")
for r in tab(0x8002357C, 7): print(r)
print("gap bytes 0x800235B4..? (end of eau2 sentinel=0x800235D6) next table 0x800235E0 = vent1")
sin = [E.s16(0x800204F0 + 2*i) for i in range(256)]
cos = [E.s16(0x800206F0 + 2*i) for i in range(256)]
print("sin[0..8]", sin[:9], "sin[64]", sin[64], "sin[128]", sin[128], "sin[192]", sin[192])
print("cos[0..8]", cos[:9], "cos[64]", cos[64], "cos[128]", cos[128], "cos[192]", cos[192])
exp_s = [round(256*math.sin(2*math.pi*k/256)) for k in range(256)]
exp_c = [round(256*math.cos(2*math.pi*k/256)) for k in range(256)]
print("sin==round(256 sin):", sin == exp_s, "diffs", sum(1 for a,b in zip(sin,exp_s) if a!=b))
print("cos==round(256 cos):", cos == exp_c, "diffs", sum(1 for a,b in zip(cos,exp_c) if a!=b))
print("cos[k]==sin[(k+64)&255]:", all(cos[k]==sin[(k+64)&255] for k in range(256)))
print("sin==-sin symm:", all(sin[k]==-sin[(k+128)&255] for k in range(256)))
# direction force tables
tx = [E.s16(0x80023654 + 2*i) for i in range(32)]
ty = [E.s16(0x80023694 + 2*i) for i in range(32)]
print("TAB_X", tx); print("TAB_Y", ty)
print("tab_x<<8 max", max(tx)<<8, "tab_y<<8", max(ty)<<8)
import math
tr_s = [int(256*math.sin(2*math.pi*k/256)) for k in range(256)]
tr_c = [int(256*math.cos(2*math.pi*k/256)) for k in range(256)]
print("sin==trunc:", sin==tr_s, sum(1 for a,b in zip(sin,tr_s) if a!=b))
print("cos==trunc:", cos==tr_c, sum(1 for a,b in zip(cos,tr_c) if a!=b))
for name,f in (('floor',lambda v: math.floor(v)),('ceil',lambda v: math.ceil(v))):
    s2=[f(256*math.sin(2*math.pi*k/256)) for k in range(256)]
    print(name, sum(1 for a,b in zip(sin,s2) if a!=b))
print([ (k, sin[k], 256*math.sin(2*math.pi*k/256)) for k in (1,2,3,10,31,32,33,63)])
print("sin sum", sum(sin), "|max|", max(abs(v) for v in sin))
