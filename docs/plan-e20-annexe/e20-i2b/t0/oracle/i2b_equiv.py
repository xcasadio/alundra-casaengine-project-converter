"""i2b_equiv.py - E20.i2b T0 (c): the proof of equivalence of the two sides of the key of (w1b).

Oracle side (out/ctx_*_159.txt, out/key_*_159.txt, out/field_key.txt: all from the machine) against the DLL side (dll/*.txt: the THROWAWAY probe of the DLL, CarryRig on the field built from
out/field_key.txt, the shift NOT implemented).  For every compared tick of the scenes c1 (the hero, ticks 1..40) and c2 (the crate, oracle ticks 61..E = k 0..E-61; the hero too), on both sides:
  the cells under the four corners of the box 21 x 15 (offset -10,-7) at the position of the tick: (walkability, ground property, height) - equal;
  the bits that PlanForce reads (ice 0x20, water 0x08 of +0x180 / CombinedVramFlagsOR) - equal (all 0);
  the height of the terrain (+0x138 / TerrainHeight) - equal;
  no wall: the realized step equals the planned (adjusted) step and +0x13C / ForceAdjusted is 0 - equal (no wall on both sides);
  the margin to the bounds of the map (+0x108/+0x10C ; +0xFC/+0x100 of the binary, NegMod/ScreenClip of the DLL): arrival = position before the tick + the adjusted force, strictly inside on both sides.
And (B4): the DLL of today (no shift) gives, tick for tick, the displacement and the force of the oracle key 'ref' (SlideEffectId 0): the montage is the oracle's apart from the shift.
Usage: python -B -I i2b_equiv.py <oracle_out_dir> <dll_dir>     exit 1 on any difference.
"""
import os
import re
import sys

OUT = sys.argv[1]
DLL = sys.argv[2]
errors = []
lines_out = []


def say(s):
    lines_out.append(s)


def load_field():
    cells = {}
    for line in open(os.path.join(OUT, 'field_key.txt')):
        if line.startswith('row '):
            p = line.split()
            row = int(p[1])
            for col in range(52):
                c = int(p[2 + col], 16)
                cells[(col, row)] = ((c >> 24) & 255, (c >> 16) & 255, (c >> 8) & 255, c & 255)
    assert len(cells) == 52 * 60
    return cells


FIELD = load_field()
say('field_key.txt: %d cells; distinct cell values: %s' % (len(FIELD), sorted(set(FIELD.values()))))


def corners_oracle(pxraw, pyraw):
    px, py = pxraw >> 16, pyraw >> 16
    out = []
    for y in (py - 7, py + 7):
        for x in (px - 10, px + 10):
            col = min(max(x // 24, 0), 51)
            row = min(max(y // 16, 0), 59)
            wk, gp, sl, hb = FIELD[(col, row)]
            out.append('%02X.%02X.%02X' % (wk, gp, hb))
    return '|'.join(out)


ORC = re.compile(r't(\d+) (\S+) status=(\d+) carrier=(\S+) F=\((-?\d+),(-?\d+)\) push=\((-?\d+),(-?\d+)\) idx188=(\S+) vram180=(\S+) floor=(-?\d+) terr=(-?\d+) xcoll=(\S+) clamp13C=(\d+) '
                 r'pos=\((-?\d+),(-?\d+),(-?\d+)\) bounds_x=\[(-?\d+),(-?\d+)\] bounds_y=\[(-?\d+),(-?\d+)\]')


def load_ctx(name):
    rows = []
    for line in open(os.path.join(OUT, name)):
        if line.startswith('#'):
            continue
        m = ORC.match(line)
        assert m, line
        g = m.groups()
        rows.append(dict(tick=int(g[0]), who=g[1], idx=int(g[8], 16), vram=int(g[9], 16), terr=int(g[11]), xcoll=int(g[12], 16), clamp=int(g[13]),
                         px=int(g[14]), py=int(g[15]), pz=int(g[16]), lox=int(g[17]), hix=int(g[18]), loy=int(g[19]), hiy=int(g[20])))
    return rows


def load_key(name):
    rows = {}
    for line in open(os.path.join(OUT, name)):
        if line.startswith('#'):
            continue
        t, ax, ay, dx, dy = map(int, line.split())
        rows[t] = (ax, ay, dx, dy)
    return rows


DLLROW = re.compile(r'(\S+) (\S+) k=(-?\d+) vram=(\S+) wall=(\d) clamp13C=(\d+) corners=(\S+) margin_x=(-?\d+)/(-?\d+) margin_y=(-?\d+)/(-?\d+) floor=(-?\d+) terr=(-?\d+) '
                    r'pos=\((-?\d+),(-?\d+),(-?\d+)\) F=\((-?\d+),(-?\d+)\) adj=\((-?\d+),(-?\d+)\) step=\((-?\d+),(-?\d+)\)(.*)')


def load_dll(name):
    rows = {}
    for line in open(os.path.join(DLL, name)):
        m = DLLROW.match(line)
        if not m:
            continue
        g = m.groups()
        tail = g[-1]
        kin = re.search(r'kin=(\d+)', tail)
        dx = re.search(r'dX=(-?\d+)', tail)
        dy = re.search(r'dY=(-?\d+)', tail)
        rows[(g[1], int(g[2]))] = dict(vram=int(g[3], 16), wall=int(g[4]), clamp=int(g[5]), corners=g[6], mxlo=int(g[7]), mxhi=int(g[8]), mylo=int(g[9]), myhi=int(g[10]),
                                       terr=int(g[12]), pos=(int(g[13]), int(g[14]), int(g[15])), adj=(int(g[18]), int(g[19])), step=(int(g[20]), int(g[21])),
                                       kin=int(kin.group(1)) if kin else None, dx=int(dx.group(1)) if dx else None, dy=int(dy.group(1)) if dy else None)
    return rows


def check(cond, msg):
    if not cond:
        errors.append(msg)
    return cond


def compare(scene, who, orows, key159, keyref, dll, kmap, first_tick, last_tick, start_pos, kin_expected):
    """orows: ctx rows of `who`; kmap(tick) -> the k of the DLL row; compared ticks first_tick..last_tick"""
    by = {r['tick']: r for r in orows}
    minm = [10 ** 18] * 4
    n = 0
    for t in range(first_tick, last_tick + 1):
        o = by[t]
        prev = by.get(t - 1)
        before = (prev['px'], prev['py']) if prev else start_pos
        d = dll[(who, kmap(t))]
        ax, ay, dx, dy = key159[t]
        # oracle side
        o_corners = corners_oracle(o['px'], o['py'])
        o_wall = 0 if (o['xcoll'] == 0 and o['clamp'] == 0 and (o['px'] - before[0]) == ax and (o['py'] - before[1]) == ay) else 1
        arr_x, arr_y = before[0] + ax, before[1] + ay
        om = (arr_x - o['lox'], o['hix'] - arr_x, arr_y - o['loy'], o['hiy'] - arr_y)
        dm = (d['mxlo'], d['mxhi'], d['mylo'], d['myhi'])
        tag = '%s %s tick %d (k %d)' % (scene, who, t, kmap(t))
        check(o_corners == d['corners'], tag + ': corners oracle %s DLL %s' % (o_corners, d['corners']))
        check((o['vram'] & 0x28) == d['vram'], tag + ': vram oracle %X DLL %X' % (o['vram'] & 0x28, d['vram']))
        check(o['vram'] & 0x28 == 0, tag + ': the oracle sees ice or water')
        check(o['terr'] == d['terr'], tag + ': terrain height oracle %d DLL %d' % (o['terr'], d['terr']))
        check(o_wall == 0 and d['wall'] == 0 and d['clamp'] == 0, tag + ': a wall or a clamp (oracle wall %d, DLL wall %d clamp %d)' % (o_wall, d['wall'], d['clamp']))
        check(all(v > 0 for v in om), tag + ': oracle margin not strictly positive %s' % (om,))
        check(all(v > 0 for v in dm), tag + ': DLL margin not strictly positive %s' % (dm,))
        check(o['idx'] == 0, tag + ': oracle +0x188 index %X' % o['idx'])
        if kin_expected is not None:
            check(d['kin'] == kin_expected, tag + ': RunOneKinematicTick calls %s (expected %s)' % (d['kin'], kin_expected))
        # B4: the DLL today equals the oracle key 'ref' (no shift)
        rax, ray, rdx, rdy = keyref[t]
        check((d['adj'][0], d['adj'][1], d['dx'], d['dy']) == (rax, ray, rdx, rdy), tag + ': DLL today (%s) differs from the key ref (%s)' % ((d['adj'], d['dx'], d['dy']), keyref[t]))
        for i in range(4):
            minm[i] = min(minm[i], om[i], dm[i])
        n += 1
    say('%s %s: %d compared ticks (%d..%d), min margins over both sides [x lo, x hi, y lo, y hi] = %s: all strictly positive %s' % (scene, who, n, first_tick, last_tick, minm, all(m > 0 for m in minm)))


for tpf in (1, 2, 3):
    d1 = load_dll('dll_probeB_c1_%d.txt' % tpf)
    say('--- ticks per frame %d ---' % tpf)
    # c1: the hero, ticks 1..40, k = tick
    c1 = load_ctx('ctx_c1_159.txt')
    compare('c1', 'hero', c1, load_key('key_c1_159.txt'), load_key('key_c1_ref.txt'), d1, lambda t: t, 1, 40, (100 * 65536, 100 * 65536), 1)
    for variant, vname in (('c2w', 'DLL crate with the words of the map 159: gravity 3, viscosity 256'), ('c2', 'DLL crate with the words of the map 10: gravity 128, viscosity 4096 (lands at k 22)')):
        d2 = load_dll('dll_probeB_%s_%d.txt' % (variant, tpf))
        say('  [%s]' % vname)
        # c2: the crate and the hero, oracle ticks 61..E, k = tick - 61
        c2 = load_ctx('ctx_c2_159.txt')
        last = max(r['tick'] for r in c2)
        crate_who = [w for w in set(r['who'] for r in c2) if w != 'hero'][0]
        key159 = load_key('key_c2_159.txt')
        keyref = load_key('key_c2_ref.txt')
        # the key ref ends earlier (landing at 83): compare the ref only where it exists
        cr = [r for r in c2 if r['who'] == crate_who]
        hr = [r for r in c2 if r['who'] == 'hero']
        first = 61
        ref_last = max(keyref)
        keyref_full = dict(keyref)
        for t in range(ref_last + 1, last + 1):
            keyref_full[t] = (98304, 0, 98304 * (t - 60), 0)     # analytic continuation of the key ref past the landing of the ref crate: adj = F = 98304, no shift
        upto = last if variant == 'c2w' else min(last, ref_last)
        compare('c2/' + variant, 'crate', cr, key159, keyref_full, d2, lambda t: t - 61, first, upto, (cr[0]['px'], cr[0]['py']), 1)
        # the hero of c2 (stands still after the throw)
        for t in range(61, last + 1):
            d = d2[('hero', t - 61)]
            check(d['kin'] == 1, 'c2 hero tick %d: RunOneKinematicTick calls %s' % (t, d['kin']))
        say('c2 hero: ticks 61..%d: one call of RunOneKinematicTick per tick on the DLL side: %s' % (last, all(d2[('hero', t - 61)]['kin'] == 1 for t in range(61, last + 1))))
        # k = -1: the crate is in the hands (not integrated)
        d = d2[('crate', -1)]
        check(d['kin'] == 0, 'c2 crate k=-1: RunOneKinematicTick calls %s' % d['kin'])
        check(d['pos'][0] == cr[0]['px'] and d['pos'][1] == cr[0]['py'], 'c2 crate k=-1 origin: DLL %s oracle %s' % (d['pos'], (cr[0]['px'], cr[0]['py'])))
        say('c2 crate k=-1 (the last tick in the hands): RunOneKinematicTick calls %d; origin DLL (%d,%d) = oracle (%d,%d)' % (d['kin'], d['pos'][0], d['pos'][1], cr[0]['px'], cr[0]['py']))

say('')
say('VERDICT: %s' % ('EQUIVALENT (0 difference)' if not errors else '%d DIFFERENCES' % len(errors)))
for e in errors[:40]:
    say('  ' + e)
print('\n'.join(lines_out))
sys.exit(1 if errors else 0)
