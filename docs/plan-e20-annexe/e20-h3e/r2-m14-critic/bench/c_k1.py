"""c_k1.py - CRITIC of the h3e reading.  Own check of K1 (the bomb against the rock 0x95 of the maps 10 and 14).

Own model of Script_149_095 @ 0x800407C0 written from my own reading of the disassembly (see the critic report), applied to the slots read BACK from the emulated memory after each tick
(so the model does not depend on the discovery's harness for its inputs), compared tick by tick with the REAL handler called on the same memory.  Then:
  * translation invariance of the stored boxes (relative offsets of the bomb's box, identical for random bomb positions),
  * the analytic grid (all integer dx, dy) computed from the recorded relative boxes with my model -> classes of (first tick, count),
  * the real handler on a random sample of positions to confirm the analytic classes.

usage (from the critic bench, python -B):  python -B c_k1.py MAP [NSAMPLE] [SEED]
"""
import sys
import random
import h3_game as G
from h3_game import *

K = 5
SEED = 0x12345678
PROG, PCCELL, STATE = 0x801F0000, 0x801F0100, 0x801F0200
LASTIDX = 0x80134360
OPS = {10: [0x95, 9, 26, 0, 3, 3, 2, 8, 8, 3], 14: [0x95, 8, 24, 5, 3, 3, 2, 8, 8, 3]}
M32 = 0xFFFFFFFF


def s32(v):
    v &= M32
    return v - (1 << 32) if v & 0x80000000 else v


def my_model(m, op):
    """Own model: reads the slots 0..[LASTIDX] from memory.  Returns 0/1."""
    ox = (op[1] * 24) << 16
    oy = (op[2] * 16) << 16
    oz = (op[3] * 16) << 16
    sx = (op[4] * 24) << 16
    sy = (op[5] * 16) << 16
    mask = op[7] | op[8] << 8
    if mask == 0:
        return 0
    want = m.rb(0x80098FA4 + op[9])
    last = s32(m.peek(LASTIDX))
    if last < 0:
        return 0
    for i in range(0, last + 1):
        a = W.ent(i)
        st = s32(m.peek(a + 0x10))
        if st not in (2, 3):
            continue
        if m.peek(a + 0x20) != 0:
            continue
        if m.peek(a + 0x1D4) == 0:
            continue
        ap = m.peek(a + 0x1C8)
        if ap == 0:
            continue
        attr = m.rb(ap)
        if attr == 0:
            continue
        if (m.peek(a + 0x6C) & mask) == 0:
            continue
        if (attr & 0xF) != want:
            continue
        bx, by, bz = s32(m.peek(a + 0x1FC)), s32(m.peek(a + 0x200)), s32(m.peek(a + 0x204))
        bw, bd, bh = s32(m.peek(a + 0x214)), s32(m.peek(a + 0x218)), s32(m.peek(a + 0x21C))

        def axis(pos, org, size, own):
            d = s32(pos - org)
            if d >= 0:
                return d < size
            return s32(org - pos) < own + 1
        if axis(bx, ox, sx, bw) and axis(by, oy, sy, bd) and axis(bz, oz, sx, bh):
            return 1
    return 0


def build(mapid, bx, by, bz):
    op = OPS[mapid]
    zc = op[3]
    cells = None
    if zc:
        def cells(col, row):
            return (zc, 0, 0, 0)
    m, STATS = G.make(None, hero_px=(100, 100), cells=cells, indices=(1, 2))
    if zc:
        m.poke(HERO + 0x11C, (zc << 20) + 1)
    b = G.spawn_global(m, 2, bx, by, bz << 16)
    assert b
    m.poke(b + 0x274, 240)
    for i, v in enumerate(op + [0xFF]):
        m.poke8(PROG + i, v)
    m.poke(PCCELL, PROG)
    m.zero(STATE, 0x40)
    return m, b


def real95(m, b):
    m.poke(STATE + 0x2C, 0xDEAD)
    m.call(0x800407C0, b, b, PCCELL, STATE)
    return m.peek(STATE + 0x2C)


def run(mapid, bx, by, n=36):
    op = OPS[mapid]
    bz = op[3] * 16
    m, b = build(mapid, bx, by, bz)
    pad = W.Pad()
    rows = []
    mism = 0
    for t in range(1, K + n + 1):
        m.tick_no = t
        W.tick(m, pad, 0, check_pad=False)
        if t == K:
            m.poke(b + 0x10, 3)
            m.poke(0x80098708, SEED)
            continue
        if t < K:
            continue
        k = t - K
        mod = my_model(m, op)
        res = real95(m, b)
        if mod != res:
            mism += 1
        # relative box of the bomb: raw words minus the bomb's own position
        px_, py_, pz_ = s32(m.peek(b + 0x114)), s32(m.peek(b + 0x118)), s32(m.peek(b + 0x11C))
        rel = (s32(m.peek(b + 0x1FC)) - px_, s32(m.peek(b + 0x200)) - py_, s32(m.peek(b + 0x204)) - pz_, s32(m.peek(b + 0x214)), s32(m.peek(b + 0x218)), s32(m.peek(b + 0x21C)),
               1 if m.peek(b + 0x1D4) else 0)
        rows.append((k, res, mod, rel, s32(m.peek(b + 0x10))))
        if rows[-1][4] == 0:
            break
    return rows, mism


def classify(rows):
    ones = [r[0] for r in rows if r[1] == 1]
    return (ones[0] if ones else None, len(ones))


def main():
    mapid = int(sys.argv[1])
    nsample = int(sys.argv[2]) if len(sys.argv) > 2 else 120
    seed = int(sys.argv[3]) if len(sys.argv) > 3 else 4242
    op = OPS[mapid]
    cx, cy = op[1] * 24 + op[4] * 12, op[2] * 16 + op[5] * 8
    rng = random.Random(seed)
    # 1. the relative stored boxes at the centre, and translation invariance on random positions
    rows0, mism0 = run(mapid, cx, cy)
    print('map %d  centre (%d,%d)  my model vs real handler at the centre: %d mismatching ticks, class %s' % (mapid, cx, cy, mism0, classify(rows0)))
    rel0 = {r[0]: r[3] for r in rows0}
    seq = sorted(set(r[3] for r in rows0))
    print('distinct relative stored boxes (raw 16.16: dx, dy, dz, w, d, h, frame box):')
    for r in rows0:
        if r[0] == 1 or r[3] != rel0.get(r[0] - 1):
            print('   from k%+d: %s  = px %s' % (r[0], r[3][:6], tuple(round(v / 65536.0, 5) for v in r[3][:6])))
    # 2. random positions: model vs real, class, relative-box invariance
    tot_mism = 0
    inv_bad = 0
    classes = {}
    for _ in range(nsample):
        dx, dy = rng.randrange(-75, 76), rng.randrange(-50, 51)
        rows, mism = run(mapid, cx + dx, cy + dy)
        tot_mism += mism
        mine = {r[0]: r[3] for r in rows if r[3][6]}
        ref = {k: v for k, v in rel0.items() if v[6]}
        if any(mine[k] != ref[k] for k in mine if k in ref) or set(mine) != set(ref):
            inv_bad += 1
        classes.setdefault(classify(rows), []).append((dx, dy))
    print('random sample %d positions: ticks where my model != real handler: %d ; positions whose relative boxes differ from the centre case: %d' % (nsample, tot_mism, inv_bad))
    for c in sorted(classes, key=lambda c: (c[0] is None, c[0] or 0)):
        pts = classes[c]
        print('   class first=%s count=%d : %d samples, |dx| max %d |dy| max %d, min |dx|-excluded...' % (c[0], c[1], len(pts), max(abs(p[0]) for p in pts), max(abs(p[1]) for p in pts)))
    # 3. analytic grid from the relative boxes (my model on the geometry only)
    print('analytic classes over the full integer grid dx -75..75 x dy -50..50 (geometry only, from the recorded relative boxes):')
    ox, oy, oz = (op[1] * 24) << 16, (op[2] * 16) << 16, (op[3] * 16) << 16
    sx, sy = (op[4] * 24) << 16, (op[5] * 16) << 16
    bzr = op[3] * 16
    grid = {}
    for dx in range(-75, 76):
        for dy in range(-50, 51):
            first, cnt = None, 0
            for k in sorted(rel0):
                rx, ry, rz, w, d, h, fb = rel0[k][:7]
                if not fb or k > 31:
                    continue
                px_ = ((cx + dx) << 16) + rx
                py_ = ((cy + dy) << 16) + ry
                pz_ = (bzr << 16) + rz
                def axis(pos, org, size, own):
                    dd = pos - org
                    return dd < size if dd >= 0 else (-dd) < own + 1
                if axis(px_, ox, sx, w) and axis(py_, oy, sy, d) and axis(pz_, oz, sx, h):
                    cnt += 1
                    if first is None:
                        first = k
            grid[(dx, dy)] = (first, cnt)
    cls = {}
    for p, c in grid.items():
        cls.setdefault(c, []).append(p)
    for c in sorted(cls, key=lambda c: (c[0] is None, c[0] or 0)):
        pts = cls[c]
        print('   first=%s count=%d : %d cells; dx range [%d,%d] dy range [%d,%d]' % (c[0], c[1], len(pts), min(p[0] for p in pts), max(p[0] for p in pts), min(p[1] for p in pts), max(p[1] for p in pts)))
    # the sampled real classes must agree with the analytic class
    bad = 0
    for c, pts in classes.items():
        for p in pts:
            if grid[p] != c:
                bad += 1
    print('sampled positions whose REAL class differs from the analytic class: %d' % bad)


if __name__ == '__main__':
    main()
