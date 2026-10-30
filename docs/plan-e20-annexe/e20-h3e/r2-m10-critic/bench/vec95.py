"""vec95.py - h3e reading: vectors of the REAL opcode 0x95 (Script_149_095 @ 0x800407C0 of ALUN_CD.EXE, France) against a model written for this reading from the DISASSEMBLY (not from the DLL), and mutants of the model.

World of a vector: the hero slot and up to 7 other slots (the loop of the binary is over the slots 0..[0x80134360]), each with a random state: status +0x10, the blocked pointer +0x20, the flags +0x6C, the frame box
pointer +0x1D4, the attack pointer +0x1C8 (it points at a scratch byte, the attribute), the stored hit box (+0x1FC x, +0x200 y, +0x204 z, +0x214 width, +0x218 depth, +0x21C height; raw 16.16).  Operand bytes of the
program: [0x95, x, y, z, wx, hy, u, maskLo, maskHi, typeIdx].  The real handler is called as the runner calls it (a0 = self, a1 = owner, a2 = pointer to the cell that holds the program pointer, a3 = the state;
Result = state + 0x2C).  Everything the handler writes is compared too (the RAM of the entity slots and the scratch must be unchanged except Result).

usage: python -B vec95.py N SEED             vectors vs the model: counts, differences, the coverage of the instructions of 0x800407C0..0x800409A4
       python -B vec95.py mut N SEED         the mutants of the model against the same vectors: killed / survived
"""
import sys
import random
import h3_game as G
from h3_game import *

PROG, PCCELL, STATE, ATTR = 0x801F0000, 0x801F0100, 0x801F0200, 0x801F4000
LASTIDX = 0x80134360
NIB = [1, 2, 3, 4, 5, 5, 6, 7, 0x58, 0xD1, 0x03, 0x80]          # 0x80098FA4 + idx : read from the binary below (checked)
M32 = 0xFFFFFFFF
OPERANDS_FOR = {10: [0x95, 9, 26, 0, 3, 3, 2, 8, 8, 3], 14: [0x95, 8, 24, 5, 3, 3, 2, 8, 8, 3]}


def s32(v):
    v &= M32
    return v - (1 << 32) if v & 0x80000000 else v


def model(op, ents, mut=None):
    """the model written from the disassembly.  op = the 10 operand bytes, ents = list of dict (slot order), returns Result (0/1).  mut = the name of a mutation or None."""
    x0 = (op[1] * 3) << 19
    y0 = op[2] << 20
    z0 = op[3] << 20
    sx = (op[4] * 3) << 19
    sy_m1 = (op[5] << 20) - 1
    mask = op[7] | (op[8] << 8)
    if mut == 'unit24_to_16':
        x0 = (op[1] * 2) << 19
    if mut == 'unit16_to_24y':
        y0 = (op[2] * 3) << 19
    if mut == 'mask_ignored':
        mask = 0xFFFF
    if mask == 0 and mut != 'zero_mask_not_special':
        return 0
    nib = NIB[op[9]] if op[9] < len(NIB) else None
    for e in ents:
        st = e['st']
        if mut == 'status_1_2':
            if not ((st - 1) & M32) < 2:
                continue
        elif mut == 'status_any':
            pass
        else:
            if not ((st - 2) & M32) < 2:
                continue
        if e['blk'] != 0 and mut != 'blocked_ignored':
            continue
        if e['box'] == 0 and mut != 'framebox_ignored':
            continue
        if e['atk'] == 0 and mut != 'attackptr_ignored':
            continue
        attr = e['attr'] if e['atk'] else 0
        if attr == 0 and mut != 'zero_attr_ok':
            continue
        if mut == 'mask_eq':
            if (e['fl'] & mask) != mask:
                continue
        elif (e['fl'] & mask) == 0:
            continue
        if mut == 'nibble_7':
            if (attr & 7) != nib:
                continue
        elif mut == 'nibble_full':
            if attr != nib:
                continue
        elif mut == 'nibble_nomask':
            pass
        else:
            if (attr & 0xF) != nib:
                continue
        # X
        d = s32(e['hx'] - x0)
        if mut == 'x_signed_lt_to_le':
            ok = (d >= 0 and d <= sx) or (d < 0 and (x0 - e['hx']) < e['w'] + 1)
        elif d >= 0:
            ok = d < sx
        else:
            ok = s32(x0 - e['hx']) < s32(e['w'] + (0 if mut == 'neg_no_plus1_x' else 1))
        if mut == 'x_only_pos':
            ok = d >= 0 and d < sx
        if not ok:
            continue
        # Y
        d = s32(e['hy'] - y0)
        syy = sy_m1 + 1
        if mut == 'y_size_minus1':
            syy = sy_m1
        if d >= 0:
            ok = d < syy
        else:
            ok = s32(y0 - e['hy']) < s32(e['d'] + (0 if mut == 'neg_no_plus1_y' else 1))
        if not ok:
            continue
        # Z: the Z size is the X size
        d = s32(e['hz'] - z0)
        zs = sx if mut != 'z_uses_sy' else syy
        if d >= 0:
            ok = d < zs
        else:
            ok = s32(z0 - e['hz']) < s32(e['h'] + (0 if mut == 'neg_no_plus1_z' else 1))
        if mut == 'z_ignored':
            ok = True
        if not ok:
            continue
        return 1
    return 0


MUTS = ['unit24_to_16', 'unit16_to_24y', 'mask_ignored', 'zero_mask_not_special', 'status_1_2', 'status_any', 'blocked_ignored', 'framebox_ignored', 'attackptr_ignored', 'zero_attr_ok', 'mask_eq', 'nibble_7',
        'nibble_full', 'nibble_nomask', 'x_signed_lt_to_le', 'neg_no_plus1_x', 'x_only_pos', 'y_size_minus1', 'neg_no_plus1_y', 'z_uses_sy', 'neg_no_plus1_z', 'z_ignored']


def rand_world(rng):
    op = [0x95, rng.randrange(0, 52), rng.randrange(0, 60), rng.randrange(0, 12), rng.randrange(1, 5), rng.randrange(1, 5), rng.randrange(0, 4), 0, 0, rng.choice([0, 1, 2, 3, 3, 3, 3, 4, 5, 6, 7, 8, 9, 10, 11])]
    mk = rng.choice([0x0808, 0x0808, 0x0808, 0x0001, 0x0800, 0x0008, 0xFFFF, 0x0000, 0x0100, rng.randrange(0, 0x10000)])
    op[7], op[8] = mk & 0xFF, mk >> 8
    r_x, r_y, r_z = op[1] * 24, op[2] * 16, op[3] * 16
    sx, sy = op[4] * 24, op[5] * 16
    n = rng.randrange(1, 8)
    ents = []
    for i in range(n):
        near = rng.random() < 0.8
        e = dict(
            st=rng.choice([0, 1, 2, 2, 2, 3, 3, 4, 5, 0xFFFFFFFF]),
            blk=rng.choice([0, 0, 0, 0, 0x80127D30]),
            fl=rng.choice([0x13234E, 0x03118C, rng.randrange(0, 1 << 24), 0x8, 0x800, 0x808, 1]),
            box=rng.choice([0, 0x80120000, 0x80120000, 0x80120000]),
            atk=rng.choice([0, ATTR + 4 * i, ATTR + 4 * i, ATTR + 4 * i]),
            attr=rng.choice([0x04, 0x04, 0x14, 0x84, 0x03, 0x00, 0x06, 0x0A, 0x01, 0x81, 0x07, rng.randrange(0, 256)]),
        )
        if rng.random() < 0.6:                                         # an entity that passes every filter: the geometry decides
            e['st'] = rng.choice([2, 3])
            e['blk'] = 0
            e['box'] = 0x80120000
            e['atk'] = ATTR + 4 * i
            e['fl'] = (e['fl'] | (mk & -mk)) if mk else e['fl']          # at least the lowest bit of the mask
            nb = NIB[op[9]] if op[9] < 12 else 0
            e['attr'] = (rng.choice([0, 0x10, 0x80]) | (nb & 0xF)) or 0x04
        w = rng.choice([8, 16, 21, 28, 44, 48, rng.randrange(1, 70)])
        d = rng.choice([6, 8, 15, 20, 28, 32, rng.randrange(1, 40)])
        h = rng.choice([4, 11, 16, 19, 27, 31, rng.randrange(1, 50)])
        if near:
            cx = r_x + rng.randrange(-w - 4, sx + 5)
            cy = r_y + rng.randrange(-d - 4, sy + 5)
            cz = r_z + rng.randrange(-h - 4, sx + 5)
            if rng.random() < 0.5:                                     # boundary values
                cx = rng.choice([r_x - w - 1, r_x - w, r_x - w + 1, r_x - 1, r_x, r_x + 1, r_x + sx - 1, r_x + sx, r_x + sx + 1])
            if rng.random() < 0.5:
                cy = rng.choice([r_y - d - 1, r_y - d, r_y - d + 1, r_y - 1, r_y, r_y + 1, r_y + sy - 1, r_y + sy, r_y + sy + 1])
            if rng.random() < 0.4:
                cz = rng.choice([r_z - h - 1, r_z - h, r_z - h + 1, r_z - 1, r_z, r_z + 1, r_z + sx - 1, r_z + sx, r_z + sx + 1])
        else:
            cx, cy, cz = rng.randrange(0, 1248), rng.randrange(0, 960), rng.randrange(0, 200)
        e.update(hx=(cx << 16) + rng.choice([0, 0, 0, rng.randrange(0, 65536)]), hy=(cy << 16) + rng.choice([0, 0, 0, rng.randrange(0, 65536)]), hz=(cz << 16) + rng.choice([0, 0, 0, rng.randrange(0, 65536)]),
                 w=w << 16, d=d << 16, h=h << 16)
        if rng.random() < 0.15:                                        # RAW boundaries of the positive side (the size of the rectangle, in raw 16.16 units): d = size - 2 .. size + 1
            ax = rng.choice('xyz')
            delta = rng.choice([-2, -1, 0, 1])
            if ax == 'x':
                e['hx'] = (r_x << 16) + (sx << 16) + delta
            elif ax == 'y':
                e['hy'] = (r_y << 16) + (sy << 16) + delta
            else:
                e['hz'] = (r_z << 16) + (sx << 16) + delta
        for k in ('hx', 'hy', 'hz', 'w', 'd', 'h'):
            e[k] &= M32
        ents.append(e)
    return op, ents


def load(m, op, ents):
    for i, v in enumerate(op + [0xFF]):
        m.poke8(PROG + i, v)
    m.poke(PCCELL, PROG)
    m.zero(STATE, 0x40)
    m.zero(W.ent(0), 8 * W.STRIDE)
    m.poke(LASTIDX, len(ents) - 1)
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
    seed = int(args[1]) if len(args) > 1 else 95
    m, STATS = G.make(None, hero_px=(100, 100), indices=(1, 2))
    nib_real = [m.rb(0x80098FA4 + i) for i in range(12)]
    assert nib_real == NIB, nib_real
    rng = random.Random(seed)
    worlds = [rand_world(rng) for _ in range(N)]
    base = (bytes(m.ram), bytes(m.init))
    results = []
    diff = 0
    ones = 0
    cov = set()
    bad_writes = 0
    for k, (op, ents) in enumerate(worlds):
        m.ram[:] = base[0]
        m.init[:] = base[1]
        load(m, op, ents)
        before = bytes(m.ram[(W.ENT0 & 0x1FFFFFFF):(W.ENT0 & 0x1FFFFFFF) + 8 * W.STRIDE])
        m.cov = set() if k == 0 else m.cov
        m.poke(STATE + 0x2C, 0xDEAD)
        m.call(0x800407C0, W.ent(0), W.ent(0), PCCELL, STATE)
        real = m.peek(STATE + 0x2C)
        after = bytes(m.ram[(W.ENT0 & 0x1FFFFFFF):(W.ENT0 & 0x1FFFFFFF) + 8 * W.STRIDE])
        if before != after:
            bad_writes += 1
        mod = model(op, ents)
        results.append(real)
        ones += real
        if real != mod:
            diff += 1
            if diff <= 5:
                print('DIFF vector %d: real %d model %d op %s ents %s' % (k, real, mod, op, ents))
    if mode == 'vec':
        cov = {pc for pc in m.cov if 0x800407C0 <= pc <= 0x800409A4}
        total = len([i for i in range((0x800409A4 - 0x800407C0) // 4 + 1)])
        print('vectors %d seed %d: Result 1 in %d, Result 0 in %d; differences real vs model: %d; vectors where the handler wrote outside Result: %d' % (N, seed, ones, N - ones, diff, bad_writes))
        print('coverage of the instructions of 0x800407C0..0x800409A4 (%d words): %d' % (total, len(cov)))
        missing = sorted(a for a in range(0x800407C0, 0x800409A8, 4) if a not in cov)
        print('not reached: %s' % ' '.join('%08x' % a for a in missing))
    else:
        killed = 0
        print('mutants of the model against %d vectors (the real results are the reference; %d are 1):' % (N, ones))
        for mu in MUTS:
            n = 0
            for (op, ents), real in zip(worlds, results):
                if model(op, ents, mu) != real:
                    n += 1
            print('  %-24s %s (%d vectors differ)' % (mu, 'KILLED' if n else 'SURVIVED', n))
            killed += 1 if n else 0
        print('killed %d of %d' % (killed, len(MUTS)))


if __name__ == '__main__':
    main()
