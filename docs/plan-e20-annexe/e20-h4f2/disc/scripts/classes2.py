"""classes2.py - h4f2 T0 (a) preview: the classes of the water-2 vectors that the plan of h4f1 asks T0 to count: per file the comparable / binary-only vectors, the classes of the effect mask (no creation attempted, all created, k created then
refused, other), the vectors of the pilot whose guard fails with the object in use 0x2B or 0, the vectors of the phase 2 whose first orb found by the sweep has the status 0 or 4.
usage: python -B scripts/classes2.py VECDIR   (from the h4f2 folder)"""
import json
import os
import sys
from collections import Counter

VEC = sys.argv[1]
M = 0xFFFFFFFF
ENT0, STRIDE = 0x80127D30, 0x294


def mask_class(v):
    attempts = sum(1 for j in v.get('journal', []) if j[1] == 'effect_3BDD8')
    mask = v.get('effect_mask', M)
    if attempts == 0:
        return 'no creation attempted', 0
    bits = [(mask >> i) & 1 for i in range(attempts)]
    k = 0
    while k < attempts and bits[k]:
        k += 1
    if k == attempts:
        return 'all created', attempts
    if not any(bits[k:]):
        return 'k created then refused (k=%d of %d)' % (k, attempts) if False else 'k created then refused', attempts
    return 'other (a refusal then a creation)', attempts


def reads_map(v):
    mem = {}
    for a, n, val in v['reads']:
        for i in range(n):
            mem[a + i] = (val >> (8 * i)) & 0xFF
    return mem


def rd(mem, a):
    return sum(mem[a + i] << (8 * i) for i in range(4))


def s32(x):
    x &= M
    return x - (1 << 32) if x & 0x80000000 else x


for fn in ('vec_water2_driver_80035790.json', 'vec_water2_cancel_80034C54.json', 'vec_water2_heal_full_80033274.json'):
    vecs = json.load(open(os.path.join(VEC, fn)))['vectors']
    comp = [v for v in vecs if not v.get('binary_only')]
    print('== %s : %d vectors, %d binary_only, %d comparable' % (fn, len(vecs), len(vecs) - len(comp), len(comp)))
    c = Counter()
    for v in comp:
        cl, att = mask_class(v)
        c[cl] += 1
    for k, n in sorted(c.items()):
        print('   effect-mask class of the comparable vectors: %-40s %5d' % (k, n))
    cb = Counter()
    for v in vecs:
        if v.get('binary_only'):
            cl, att = mask_class(v)
            cb[cl] += 1
    print('   (the binary_only ones, by class: %s)' % dict(cb))
    if 'driver' in fn:
        byphase = Counter()
        byphase_b = Counter()
        guardfail_other = Counter()
        first_orb_status = Counter()
        heal_vectors = Counter()
        for v in vecs:
            case = v['case']
            ph = case['phase']
            phk = ph if ph in (0, 1, 2) else 'other'
            (byphase_b if v.get('binary_only') else byphase)[phk] += 1
        for v in comp:
            case = v['case']
            ph = case['phase']
            if ph in (0, 1):
                failed = case['slope'] == 4 or case['anim'] not in (0x32, 0x33)
                if failed:
                    guardfail_other['inuse=%#x' % case['inuse']] += 1
                elif ph == 1 and case['heal'] == 29:
                    cl, att = mask_class(v)
                    heal_vectors[cl] += 1
            if ph == 2 and case['anim'] != 0x34 and case['count'] > 0:
                mem = reads_map(v)
                first = None
                for i in range(1, case['count'] + 1):
                    a = ENT0 + STRIDE * i
                    if a + 0x68 in mem and rd(mem, a + 0x68) == 0x13 and (a + 0x290) in mem and s32(rd(mem, a + 0x290)) > 0:
                        first = i
                        break
                if first is not None:
                    first_orb_status[v['slot_status'][str(first)]] += 1
                else:
                    first_orb_status['no orb found (answer 1)'] += 1
        print('   comparable by phase:', dict(byphase), '| binary_only by phase:', dict(byphase_b))
        print('   comparable vectors of the phases 0 and 1 whose guard fails, by object in use:', dict(guardfail_other))
        print('   comparable vectors of the phase 1 at the heal (counter 29) with the guard passed, by effect-mask class:', dict(heal_vectors))
        print('   phase 2 (animation != 0x34, count > 0), status of the first orb the sweep finds (0 free, 1, 2 normal, 3 deactivated, 4 to destroy):', dict(first_orb_status))
