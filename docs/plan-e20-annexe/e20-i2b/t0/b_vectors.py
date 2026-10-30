"""b_vectors.py - E20.i2b T0 (b): the 32 words of the slide tables read in ALUN_CD.EXE (France), the 37 vectors of 0x800366FC without the map clamp, and the
vectors that kill each mutant of T2.  Read-only: reads the EXE and vec/*.json, writes only to stdout.   usage: python -B b_vectors.py   (from any directory)

Model of 0x800366FC (disassembly in out/b_disasm_800366FC.txt):
    idx  = word(+0x188) & 0xF                  sh = signed byte [[0x800E4334] + 8]  (srav takes the low 5 bits)
    adjX = ((word(+0xC4) + slide_x[idx]) >> sh) + word(+0xCC)        +0xCC, +0xD0 written 0
    adjY = ((word(+0xC8) + slide_y[idx]) >> sh) + word(+0xD0)        outputs +0xDC / +0xE0
    then the clamp to the map (+0x108/+0x10C ; +0xFC/+0x100) raises +0x13C: the vectors whose +0x13C is not written are the 37 'without clamp'.
"""
import json, os, struct, sys
HERE = os.path.dirname(os.path.abspath(__file__))
sys.path.insert(0, os.path.join(HERE, 'h'))
import exelib

M32 = 0xFFFFFFFF
def s32(v): v &= M32; return v - (1 << 32) if v & 0x80000000 else v

# ---- (b) 1: the 32 words, read in the EXE ----
SX, SY = 0x80028B94, 0x80028BD4
print('== the 32 words of the slide tables, read in ALUN_CD.EXE (SHA-1 a705f8dab665645af5dfaf8fb348c7926b5caa58) ==')
print('%-4s %-10s %-10s %-12s | %-10s %-10s %-12s' % ('idx', 'addr X', 'raw X', 'X (int32)', 'addr Y', 'raw Y', 'Y (int32)'))
words = {'x': [], 'y': []}
for i in range(16):
    ax, ay = SX + 4 * i, SY + 4 * i
    rx, ry = exelib.u32(ax), exelib.u32(ay)
    words['x'].append(s32(rx)); words['y'].append(s32(ry))
    print('%-4d 0x%08X 0x%08X %-12d | 0x%08X 0x%08X %-12d' % (i, ax, rx, s32(rx), ay, ry, s32(ry)))
T = json.load(open(os.path.join(HERE, 'vec', 'tables.json')))
print('tables.json slide_x == the EXE words:', T['slide_x']['values'] == words['x'], '; slide_y:', T['slide_y']['values'] == words['y'])
print('X nonzero idx', [i for i, v in enumerate(words['x']) if v], '; Y nonzero idx', [i for i, v in enumerate(words['y']) if v])
assert T['slide_x']['values'] == words['x'] and T['slide_y']['values'] == words['y']

# ---- the model and the vectors ----
V = json.load(open(os.path.join(HERE, 'vec', 'vec_push_800366FC.json')))['vectors']
assert len(V) == 200
IDS37 = [12, 14, 15, 22, 27, 29, 30, 33, 37, 41, 44, 45, 48, 49, 51, 56, 58, 60, 66, 71, 78, 85, 101, 102, 126, 127, 135, 140, 154, 167, 171, 174, 176, 180, 186, 192, 194]

def decode(v):
    b = int(v['entity_base'], 16)
    rd = {}
    for a, n, val in v['reads']:
        rd[(a, n)] = val
    def w(off): return s32(rd[(b + off, 4)])
    return dict(id=v['id'], idx=w(0x188) & 0xF, fx=w(0xC4), fy=w(0xC8), px=w(0xCC), py=w(0xD0), sb=v['shift_byte'],
                wr={a: val for a, n, val in v['writes']}, base=b)

def model(d, mut=None):
    """returns (adjX, adjY, pushX_after, pushY_after) of the real function, or of a named mutant (a one-line change)."""
    idx = d['idx'] & (7 if mut == 'idx3bits' else 0xF)
    sb = d['sb'] - 256 if d['sb'] & 0x80 else d['sb']
    sh = sb & 31
    tx, ty = words['x'][idx], words['y'][idx]
    if mut == 'tables_xy_swapped': tx, ty = ty, tx
    px, py = d['px'], d['py']
    if mut == 'push_xy_swapped': px, py = py, px
    def sar(v): return s32(v) >> sh
    def shr(v): return (v & M32) >> sh                       # logical shift
    if mut == 'push_shifted':
        ax, ay = s32(sar(d['fx'] + tx + px)), s32(sar(d['fy'] + ty + py))
    elif mut == 'table_after_shift':
        ax, ay = s32(sar(d['fx']) + tx + px), s32(sar(d['fy']) + ty + py)
    elif mut == 'logical_shift':
        ax, ay = s32(shr(d['fx'] + tx) + px), s32(shr(d['fy'] + ty) + py)
    else:
        ax, ay = s32(sar(d['fx'] + tx) + px), s32(sar(d['fy'] + ty) + py)
    ax, ay = s32(ax), s32(ay)
    qx, qy = (px, py) if mut == 'push_not_zeroed' else (0, 0)
    return ax, ay, qx, qy

D = [decode(v) for v in V]
by = {d['id']: d for d in D}
nc = [d['id'] for d in D if (d['base'] + 0x13C) not in d['wr']]
nc2 = [d['id'] for d in D if d['wr'].get(d['base'] + 0x13C) != 1]
print('\n== the 200 vectors: +0x13C written (clamp) in', 200 - len(nc), '; not written in', len(nc), '==')
print('ids without clamp == the 37 of the plan:', nc == IDS37 and nc2 == IDS37)
assert nc == IDS37 and nc2 == IDS37

def check(d, mut=None):
    ax, ay, qx, qy = model(d, mut)
    b = d['base']
    return (ax == s32(d['wr'][b + 0xDC]) and ay == s32(d['wr'][b + 0xE0]) and qx == s32(d['wr'].get(b + 0xCC, d['px'])) and qy == s32(d['wr'].get(b + 0xD0, d['py'])))

ok = [i for i in IDS37 if check(by[i])]
print('the model reproduces +0xDC/+0xE0 and the zeroed push on', len(ok), 'of the 37 vectors (the real function, no mutant):', ok == IDS37)
assert ok == IDS37

print('\n== the 37 vectors without clamp (id idx sh_byte->sh  F_X F_Y  push_X push_Y  -> adjX adjY) ==')
for i in IDS37:
    d = by[i]; sb = d['sb'] - 256 if d['sb'] & 0x80 else d['sb']
    ax, ay, _, _ = model(d)
    print('id %3d idx %2d sh_byte %4d (signed %4d) sh %2d  F %11d %11d  push %11d %11d  -> %11d %11d' % (i, d['idx'], d['sb'], sb, sb & 31, d['fx'], d['fy'], d['px'], d['py'], ax, ay))

# ---- counts quoted by the plan ----
print('\n== counts quoted by the plan (T2 mutant list) ==')
c_idx8 = [i for i in IDS37 if by[i]['idx'] >= 8]
c_neg = [i for i in IDS37 if ((by[i]['sb'] - 256 if by[i]['sb'] & 0x80 else by[i]['sb']) & 31) != 0 and (by[i]['fx'] + words['x'][by[i]['idx']] < 0 or by[i]['fy'] + words['y'][by[i]['idx']] < 0)]
c_neg_f = [i for i in IDS37 if ((by[i]['sb'] - 256 if by[i]['sb'] & 0x80 else by[i]['sb']) & 31) != 0 and (by[i]['fx'] < 0 or by[i]['fy'] < 0)]
c_push2 = [i for i in IDS37 if by[i]['px'] != by[i]['py']]
print('index >= 8:', len(c_idx8), '(plan: 19)')
print('negative force (F alone) and non-zero shift:', len(c_neg_f), '(plan: 18); negative F+table and non-zero shift:', len(c_neg))
print('two different pushes:', len(c_push2), '(plan: 33)')

# ---- the mutants that the vectors can kill ----
print('\n== for each mutant of T2 that the 37 vectors can kill: the vectors that kill it (output differs from the real function) ==')
MUT = [('push_shifted', 'the push shifted with the force'), ('push_not_zeroed', 'the push not zeroed after use'), ('idx3bits', 'the table index taken on 3 bits (& 7)'),
       ('tables_xy_swapped', 'the X and Y tables swapped'), ('table_after_shift', 'the table added after the shift'), ('logical_shift', 'logical shift in place of the arithmetic one'),
       ('push_xy_swapped', 'the X and Y pushes swapped')]
for name, label in MUT:
    k = [i for i in IDS37 if not check(by[i], name)]
    print('%-20s %-52s kills %2d vectors: %s' % (name, label, len(k), k))
    assert k, name
# the equivalents of the plan (revision 1): no vector can tell them apart, by construction
print()
print('equivalents (declared by the plan, revision 1):')
signed = lambda sb: (sb - 256) if sb & 0x80 else sb
print('  sh_unsigned_byte: the low 5 bits of the byte are the same read signed or unsigned, on the 200 vectors:', all((signed(d['sb']) & 31) == (d['sb'] & 31) for d in D))
print('  sh_no_mask: equivalent by the C# language rule (the count of an int shift is masked by 31 by the language), not by a vector.')
print('shift_byte values seen in the 37 vectors:', sorted(set(by[i]['sb'] for i in IDS37)))
print('(w3), (w1a), (w1b), (w2), (w2b), (w4) mutants are killed by DLL tests, not by vectors.')
