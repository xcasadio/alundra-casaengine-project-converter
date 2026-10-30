"""c_vec95.py - CRITIC of the h3e reading: own vectors of the REAL opcode 0x95 (Script_149_095 @ 0x800407C0, ALUN_CD.EXE France) against an OWN model written from the disassembly read by the critic.

Differences from the discovery's vec95.py (so that it is not the same experiment run twice):
  * own generator: operands, masks, flags, positions and sizes drawn from three families (near the rectangle with the boundary values computed from the critic's own formula, fully random 32-bit words,
    and the wrap-around extremes 0x7FFFFFFF / 0x80000000), the type index over 0..15 (the table 0x80098FA4 is read from the binary for every index, also the ones beyond the 12 bytes of the DLL), up to 11 slots, and
    the last-slot word [0x80134360] drawn independently of the number of slots written (slots after it must be ignored; -1 must answer 0);
  * own model (signed compares done with Python integers, no shared code);
  * own mutant list (29 mutations of the model, including the loop bound, the unsigned status compare and the per-axis combination);
  * a SECOND interpreter: the first 600 vectors are replayed on mips.Cpu (interp2.py, written separately from emu.py) and must give the same Result as the first one.

usage: python -B c_vec95.py N SEED        vectors vs model
       python -B c_vec95.py mut N SEED    mutants of the model
"""
import sys
import random
import h3_game as G
from h3_game import *

PROG, PCCELL, STATE, ATTR = 0x801F0000, 0x801F0100, 0x801F0200, 0x801F4000
LASTIDX = 0x80134360
M32 = 0xFFFFFFFF


def s32(v):
    v &= M32
    return v - (1 << 32) if v & 0x80000000 else v


def model(op, tab, last, ents, mut=None):
    """own model.  tab = the 16 bytes at 0x80098FA4; last = signed [0x80134360]; ents = list of dicts (slot order from 0)."""
    unit_x = 24 if mut != 'unit_x_16' else 16
    ox = s32((op[1] * unit_x) << 16)
    oy = s32((op[2] * 16) << 16)
    oz = s32((op[3] * 16) << 16)
    sx = s32((op[4] * unit_x) << 16)
    sy = s32((op[5] * 16) << 16)
    mask = op[7] | (op[8] << 8)
    if mut == 'mask_hi_ignored':
        mask &= 0xFF
    if mask == 0:
        return 0
    want = tab[op[9]]
    if last < 0:
        return 0
    n = last + 1
    if mut == 'loop_excl_last':
        n = last
    if mut == 'loop_all':
        n = len(ents)
    for i in range(0, min(n, len(ents))):
        e = ents[i]
        st = s32(e['st'])
        if mut == 'status_2_3_signed':
            ok_status = st in (2, 3)
        elif mut == 'status_1_2':
            ok_status = ((e['st'] - 1) & M32) < 2
        elif mut == 'status_any':
            ok_status = True
        elif mut == 'status_2_only':
            ok_status = st == 2
        else:
            ok_status = ((e['st'] - 2) & M32) < 2
        if not ok_status:
            continue
        if e['blk'] != 0 and mut != 'blocked_ignored':
            continue
        if e['box'] == 0 and mut != 'framebox_ignored':
            continue
        if e['atk'] == 0 and mut != 'atkptr_ignored':
            continue
        attr = e['attr'] if e['atk'] else 0
        if attr == 0 and mut != 'zero_attr_ok':
            continue
        if mut == 'flags_all_bits':
            if (e['fl'] & mask) != mask:
                continue
        elif mut == 'flags_ignored':
            pass
        elif (e['fl'] & mask) == 0:
            continue
        if mut == 'nib_3bits':
            if (attr & 7) != (want & 7):
                continue
        elif mut == 'nib_whole':
            if attr != want:
                continue
        elif mut == 'nib_ignored':
            pass
        elif (attr & 0xF) != want:
            continue
        bx, by, bz = s32(e['hx']), s32(e['hy']), s32(e['hz'])
        bw, bd, bh = s32(e['w']), s32(e['d']), s32(e['h'])
        # X
        d = s32(bx - ox)
        if mut == 'x_le':
            okx = (d >= 0 and d <= sx) or (d < 0 and s32(ox - bx) < s32(bw + 1))
        elif mut == 'x_neg_plus0':
            okx = d < sx if d >= 0 else s32(ox - bx) < s32(bw)
        elif mut == 'x_pos_only':
            okx = 0 <= d < sx
        elif mut == 'x_neg_unbounded':
            okx = d < sx
        else:
            okx = d < sx if d >= 0 else s32(ox - bx) < s32(bw + 1)
        if not okx:
            continue
        # Y
        d = s32(by - oy)
        syy = sy if mut != 'y_size_minus1' else sy - 1
        if mut == 'y_neg_plus0':
            oky = d < syy if d >= 0 else s32(oy - by) < bd
        elif mut == 'y_neg_uses_w':
            oky = d < syy if d >= 0 else s32(oy - by) < s32(bw + 1)
        else:
            oky = d < syy if d >= 0 else s32(oy - by) < s32(bd + 1)
        if not oky:
            continue
        # Z (size = the X size)
        d = s32(bz - oz)
        zs = sx if mut != 'z_size_is_y' else sy
        if mut == 'z_ignored':
            okz = True
        elif mut == 'z_neg_plus0':
            okz = d < zs if d >= 0 else s32(oz - bz) < bh
        elif mut == 'z_neg_uses_d':
            okz = d < zs if d >= 0 else s32(oz - bz) < s32(bd + 1)
        elif mut == 'z_unsigned_compare':
            okz = (d & M32) < zs if d >= 0 else s32(oz - bz) < s32(bh + 1)
        else:
            okz = d < zs if d >= 0 else s32(oz - bz) < s32(bh + 1)
        if not okz:
            continue
        return 1
    return 0


MUTS = ['unit_x_16', 'mask_hi_ignored', 'loop_excl_last', 'loop_all', 'status_2_3_signed', 'status_1_2', 'status_any', 'status_2_only', 'blocked_ignored', 'framebox_ignored', 'atkptr_ignored',
        'zero_attr_ok', 'flags_all_bits', 'flags_ignored', 'nib_3bits', 'nib_whole', 'nib_ignored', 'x_le', 'x_neg_plus0', 'x_pos_only', 'x_neg_unbounded', 'y_size_minus1', 'y_neg_plus0',
        'y_neg_uses_w', 'z_size_is_y', 'z_ignored', 'z_neg_plus0', 'z_neg_uses_d', 'z_unsigned_compare']


def rnd_entity(rng, i, op, want_nib, rx, ry, rz, sx, sy, family):
    st = rng.choice([2, 2, 3, 3, 3, 0, 1, 4, 5, 6, 0xFFFFFFFF, 0x80000002, 0x80000003, 0x00000102])
    blk = rng.choice([0, 0, 0, 0, 0x80127D30, 0x1])
    box = rng.choice([0, 0x80120000, 0x80120000, 0x80120000, 0x1])
    atk = rng.choice([0, ATTR + 4 * i, ATTR + 4 * i, ATTR + 4 * i])
    attr = rng.choice([0x04, 0x14, 0x84, 0xF4, 0x03, 0x00, 0x06, 0x0A, 0x01, 0x81, 0x07, 0x0C, rng.randrange(0, 256), (want_nib & 0xF) | (rng.randrange(0, 16) << 4), (want_nib & 0xF) or 0x10])
    fl = rng.choice([0x808, 0x8, 0x800, 0x1, 0x13234E, 0x03118C, 0x100, rng.randrange(0, 1 << 32), 0x80000000, 0x10808])
    if rng.random() < 0.55:        # passes every filter, the geometry decides
        st = rng.choice([2, 3])
        blk = 0
        box = rng.choice([0x80120000, 0x1])
        atk = ATTR + 4 * i
        attr = ((rng.randrange(0, 16) << 4) | (want_nib & 0xF)) or 0x10
        mask = op[7] | (op[8] << 8)
        if mask:
            lowbit = mask & -mask
            fl = (fl | lowbit) & M32
    w = rng.choice([8, 16, 21, 28, 44, 48, rng.randrange(1, 70), 1, 0])
    d = rng.choice([6, 8, 15, 20, 28, 32, rng.randrange(1, 40), 1, 0])
    h = rng.choice([4, 11, 16, 19, 27, 31, rng.randrange(1, 50), 1, 0])
    wr, dr, hr = (w << 16) - rng.choice([0, 0, 1]), (d << 16) - rng.choice([0, 0, 1]), (h << 16) - rng.choice([0, 0, 1])
    if family == 0:                       # near the rectangle: boundaries from my own formula
        def around(org_px, size_px, own_px):
            cands = [org_px - own_px - 2, org_px - own_px - 1, org_px - own_px, org_px - own_px + 1, org_px - 1, org_px, org_px + 1, org_px + size_px - 2, org_px + size_px - 1, org_px + size_px,
                     org_px + size_px + 1, org_px + rng.randrange(-80, size_px + 80)]
            return rng.choice(cands) << 16
        hx = around(rx, sx, w)
        hy = around(ry, sy, d)
        hz = around(rz, sx, h)
        if rng.random() < 0.3:            # raw boundary: positive side size-2 .. size+1 raw units
            ax = rng.choice('xyz')
            delta = rng.choice([-2, -1, 0, 1])
            if ax == 'x':
                hx = (rx + sx) * 65536 + delta
            elif ax == 'y':
                hy = (ry + sy) * 65536 + delta
            else:
                hz = (rz + sx) * 65536 + delta
        if rng.random() < 0.3:            # raw boundary of the negative side: own raw size-1 .. +2
            ax = rng.choice('xyz')
            delta = rng.choice([-2, -1, 0, 1, 2])
            if ax == 'x':
                hx = rx * 65536 - wr + delta
            elif ax == 'y':
                hy = ry * 65536 - dr + delta
            else:
                hz = rz * 65536 - hr + delta
        if rng.random() < 0.5:
            hx += rng.choice([0, 0, rng.randrange(0, 65536)])
            hy += rng.choice([0, 0, rng.randrange(0, 65536)])
            hz += rng.choice([0, 0, rng.randrange(0, 65536)])
    elif family == 1:                     # fully random 32-bit words
        hx, hy, hz = rng.randrange(0, 1 << 32), rng.randrange(0, 1 << 32), rng.randrange(0, 1 << 32)
        wr, dr, hr = rng.randrange(0, 1 << 32), rng.randrange(0, 1 << 32), rng.randrange(0, 1 << 32)
    else:                                 # wrap-around extremes
        ext = [0x7FFFFFFF, 0x80000000, 0x80000001, 0xFFFFFFFF, 0, 1, 0x7FFFFFF0]
        hx, hy, hz = rng.choice(ext), rng.choice(ext), rng.choice(ext)
        wr, dr, hr = rng.choice(ext), rng.choice(ext), rng.choice(ext)
    return dict(st=st, blk=blk, fl=fl, box=box, atk=atk, attr=attr, hx=hx & M32, hy=hy & M32, hz=hz & M32, w=wr & M32, d=dr & M32, h=hr & M32)


def rand_world(rng, tab):
    mapped = rng.random() < 0.5
    op = [0x95, rng.randrange(0, 52), rng.randrange(0, 60), rng.randrange(0, 12), rng.randrange(1, 5), rng.randrange(1, 5), rng.randrange(0, 4), 0, 0, rng.choice([0, 1, 2, 3, 3, 3, 3, 4, 5, 6, 7, 8, 9, 10, 11, 12, 13, 14, 15])]
    if mapped:
        op = [0x95, 9, 26, 0, 3, 3, 2, 8, 8, 3]
    mk = rng.choice([0x0808, 0x0808, 0x0808, 0x0001, 0x0800, 0x0008, 0xFFFF, 0x0000, 0x0100, 0x8000, 0x0400, rng.randrange(0, 0x10000)])
    if not mapped:
        op[7], op[8] = mk & 0xFF, mk >> 8
    rx, ry, rz = op[1] * 24, op[2] * 16, op[3] * 16
    sx, sy = op[4] * 24, op[5] * 16
    n = rng.randrange(0, 12)
    fam = rng.choice([0, 0, 0, 0, 1, 2])
    ents = [rnd_entity(rng, i, op, tab[op[9]], rx, ry, rz, sx, sy, fam if rng.random() < 0.8 else 0) for i in range(n)]
    last = rng.choice([n - 1, n - 1, n - 1, n - 1, n - 2, -1, 0, 3, 0xFFFFFFFF])
    last = s32(last)
    return op, last, ents


def load(m, op, last, ents):
    for i, v in enumerate(op + [0xFF]):
        m.poke8(PROG + i, v)
    m.poke(PCCELL, PROG)
    m.zero(STATE, 0x40)
    m.zero(W.ent(0), 12 * W.STRIDE)
    m.poke(LASTIDX, last & M32)
    for i, e in enumerate(ents):
        a = W.ent(i)
        m.poke(a + 0x10, e['st'])
        m.poke(a + 0x20, e['blk'])
        m.poke(a + 0x6C, e['fl'])
        m.poke(a + 0x1D4, e['box'])
        m.poke(a + 0x1C8, e['atk'])
        if e['atk']:
            m.poke8(ATTR + 4 * i, e['attr'])
        m.poke(a + 0x1FC, e['hx'])
        m.poke(a + 0x200, e['hy'])
        m.poke(a + 0x204, e['hz'])
        m.poke(a + 0x214, e['w'])
        m.poke(a + 0x218, e['d'])
        m.poke(a + 0x21C, e['h'])


def main():
    mode = 'vec'
    args = sys.argv[1:]
    if args and args[0] == 'mut':
        mode = 'mut'
        args = args[1:]
    N = int(args[0]) if args else 20000
    seed = int(args[1]) if len(args) > 1 else 7
    m, STATS = G.make(None, hero_px=(100, 100), indices=(1, 2))
    tab = [m.rb(0x80098FA4 + i) for i in range(16)]
    rng = random.Random(seed)
    worlds = [rand_world(rng, tab) for _ in range(N)]
    base = (bytes(m.ram), bytes(m.init))
    results = []
    diff = 0
    ones = 0
    bad_writes = 0
    lo = W.ENT0 & 0x1FFFFFFF
    for k, (op, last, ents) in enumerate(worlds):
        m.ram[:] = base[0]
        m.init[:] = base[1]
        load(m, op, last, ents)
        before = bytes(m.ram[lo:lo + 12 * W.STRIDE])
        if k == 0:
            m.cov = set()
        m.poke(STATE + 0x2C, 0xDEAD)
        m.call(0x800407C0, W.ent(0), W.ent(0), PCCELL, STATE)
        real = m.peek(STATE + 0x2C)
        after = bytes(m.ram[lo:lo + 12 * W.STRIDE])
        if before != after:
            bad_writes += 1
        mod = model(op, tab, last, ents)
        results.append(real)
        ones += 1 if real == 1 else 0
        if real not in (0, 1):
            print('UNEXPECTED Result', real, 'vector', k)
        if real != mod:
            diff += 1
            if diff <= 5:
                print('DIFF vector %d: real %d model %d op %s last %d ents %s' % (k, real, mod, op, last, ents))
    if mode == 'vec':
        cov = {pc for pc in m.cov if 0x800407C0 <= pc <= 0x800409A4}
        total = (0x800409A4 - 0x800407C0) // 4 + 1
        missing = sorted(a for a in range(0x800407C0, 0x800409A8, 4) if a not in cov)
        print('own vectors %d seed %d: Result 1 in %d, 0 in %d; real vs own model differences: %d; vectors where the handler wrote outside Result: %d' % (N, seed, ones, N - ones, diff, bad_writes))
        print('coverage of 0x800407C0..0x800409A4: %d of %d words; not reached: %s' % (len(cov), total, ' '.join('%08x' % a for a in missing)))
        # the second interpreter on the first vectors
        import interp2
        d2 = 0
        n2 = min(600, N)
        for k in range(n2):
            op, last, ents = worlds[k]
            m.ram[:] = base[0]
            m.init[:] = base[1]
            load(m, op, last, ents)
            m.poke(STATE + 0x2C, 0xDEAD)
            interp2.call2(m, 0x800407C0, W.ent(0), W.ent(0), PCCELL, STATE)
            if m.peek(STATE + 0x2C) != results[k]:
                d2 += 1
        print('second interpreter (mips.Cpu via interp2): %d vectors replayed, %d differ from the first interpreter' % (n2, d2))
    else:
        killed = 0
        print('own mutants of the own model against %d vectors (reference = the real results; %d are 1):' % (N, ones))
        for mu in MUTS:
            n = sum(1 for (op, last, ents), real in zip(worlds, results) if model(op, tab, last, ents, mu) != real)
            print('  %-20s %s (%d vectors differ)' % (mu, 'KILLED' if n else 'SURVIVED', n))
            killed += 1 if n else 0
        print('killed %d of %d' % (killed, len(MUTS)))


if __name__ == '__main__':
    main()
