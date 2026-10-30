"""binfacts2.py - h4f2 discovery (read-only): the binary facts of the water tome 2 read straight in ALUN_CD.EXE (France), no model.
usage (from the h4f2 folder): python -B scripts/binfacts2.py
prints: the jump table of the cancel dispatcher 0x800233EC (items 0x1F..0x32), the table of the tracks 0x80023365, the two birth tables, the derived birth words of every orb of the water 2,
the radius / angle schedule of each orb (closed form), and the instruction words of the items-dependent part of the driver."""
import sys
sys.path.insert(0, 'w/tools')
import exelib as E


def s32(v):
    v &= 0xFFFFFFFF
    return v - (1 << 32) if v & 0x80000000 else v


print("== cancel dispatcher table 0x800233EC (item 0x1F + index -> target)")
tab = {}
for i in range(0x14):
    t = E.u32(0x800233EC + 4 * i)
    tab[i] = t
    print("  item 0x%02X idx %2d -> 0x%08X" % (0x1F + i, i, t))
print("  items sent to 0x80035148 (jal 0x80034C54):", [hex(0x1F + i) for i in tab if tab[i] == 0x80035148])

print("== track byte 0x80023365 + item (0x2B..0x32):", [E.u8(0x80023365 + k) for k in range(0x2B, 0x33)])

print("== pilot-table selection in the driver (0x800357F8..0x80035810): cmp item,0x2D -> 0x80023544 else 0x8002357C")
for a in (0x800357F8, 0x800357FC, 0x80035800, 0x80035804, 0x80035808, 0x8003580C, 0x80035810):
    print("  %08X %08X" % (a, E.u32(a)))


def u16(a):
    return E.DATA[E.off(a)] | (E.DATA[E.off(a) + 1] << 8)


def table(base):
    out = []
    k = 0
    while True:
        a = base + 14 * k
        t = u16(a)
        if t == 0xFFFF:
            out.append(('sentinel', t))
            break
        out.append((t, E.s16(a + 2), E.s16(a + 4), E.s16(a + 6), E.s16(a + 8), E.s16(a + 10), E.s16(a + 12)))
        k += 1
    return out


def c_rem(v, m):
    q = abs(v) // m
    q = q if v >= 0 else -q
    return v - q * m


for name, base in (("eau1", 0x80023544), ("eau2", 0x8002357C)):
    print("== table", name, hex(base))
    t = table(base)
    for r in t:
        print("  ", r)
    print("   birth words (counter c = tick of the table; world tick S = c + 2):")
    for r in t:
        if r[0] == 'sentinel':
            continue
        c, p0, p1, p2, p3, base_a, dur = r
        ang = c_rem(base_a + p3 * c, 256)
        life = dur - c
        print("   S=%3d c=%3d p0=%d p1=%d p2=%d +0x280=p3=%d +0x28C=%d +0x290=%d  (releases at the tick c+life+2 = %d)" % (c + 2, c, p0, p1, p2, p3, ang, life, c + life + 2))


print("== closed form of the radius / angle of each orb of the water 2 (C75 0x8007BD8C, Circle never held)")
for (c, p0, p1, p2, p3, base_a, dur) in table(0x8002357C)[:-1]:
    r, mode = 0, 1
    ang = c_rem(base_a + p3 * c, 256)
    rs = []
    life = dur - c
    for k in range(1, life):
        # one tick of the orbit (life > 0 after the decrement)
        tgt = p1 if mode else p0
        if tgt < r:
            r -= p2
            still = tgt < r
        else:
            r += p2 + (64 if r < p0 else 0)
            still = r < tgt
        if not still:
            r = tgt
            mode ^= 1
        ang = (ang + p3) & 255
        rs.append((k, r, ang))
    first = rs[0]
    peak = max(x[1] for x in rs)
    # first tick the radius reaches p1 and the first tick it is back to p0 (if ever)
    reach = next((x[0] for x in rs if x[1] == p1), None)
    low = [x[0] for x in rs if x[1] == p0 and x[0] > (reach or 0)]
    print("  c=%3d (S=%3d): orbit ticks %d (first r=%d ang=%d); r reaches p1=%d at orbit tick %s (world tick %s); max r=%d (X semi-axis %.1f px, Y %.1f px); back at p0 at orbit tick %s"
          % (c, c + 2, len(rs), first[1], first[2], p1, reach, (c + 2 + reach) if reach else None, peak, 3 * 256 * peak / 65536.0, 2 * 256 * peak / 65536.0, low[0] if low else None))

print("== sentinel of the eau 2 table at", hex(0x8002357C + 14 * 6), "word", hex(u16(0x8002357C + 14 * 6)))
print("== the byte after the sentinel record (the next table starts 0x800235E0 = wind 1):", hex(E.u32(0x800235E0)))
