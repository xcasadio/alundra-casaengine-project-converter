"""mapping_scan.py - h4f1 T0 (b) preview: the DISTINCT words read / written by the water-1 vectors, by role (entity slot offset, hero offset, global, table of the image), with the counts.
usage: python -I mapping_scan.py VECDIR"""
import json
import os
import sys
from collections import defaultdict

VEC = sys.argv[1]
ENT0, STRIDE = 0x80127D30, 0x294
FILES = ['vec_water1_driver_80035790.json', 'vec_cancel_water_80034C54.json', 'vec_heal_water_80032F84.json', 'vec_heal_full_80033274.json', 'vec_c75_8007BD8C.json']


def classify(a):
    if ENT0 <= a < ENT0 + 64 * STRIDE:
        i, off = divmod(a - ENT0, STRIDE)
        return ('hero' if i == 0 else 'ent', off)
    if 0x801E8000 <= a < 0x801E8300:
        return ('effectslot', a - 0x801E8000)
    if 0x800CC058 <= a < 0x800CC258:
        return ('query-array', None)
    if 0x80098708 <= a < 0x8009870C:
        return ('rng', 0)
    if 0x80120000 <= a < 0x80130000:
        return ('global', a)
    if 0x80130000 <= a < 0x80140000:
        return ('global', a)
    if 0x80020000 <= a < 0x800CA800:
        return ('image', None)
    if 0x801E7000 <= a < 0x801E7900:
        return ('balance-sheet', None)
    return ('other', a)


for fn in FILES:
    d = json.load(open(os.path.join(VEC, fn)))['vectors']
    cnt = defaultdict(lambda: [0, 0])
    sizes = {}
    for v in d:
        seen_r, seen_w = set(), set()
        for a, n, val in v['reads']:
            c = classify(a)
            k = c if c[0] not in ('ent', 'hero') else (c[0], c[1] - (c[1] % 4))
            if k not in seen_r:
                cnt[k][0] += 1
                seen_r.add(k)
            sizes[k] = max(sizes.get(k, 0), n)
        for a, n, val in v['writes']:
            c = classify(a)
            k = c if c[0] not in ('ent', 'hero') else (c[0], c[1] - (c[1] % 4))
            if k not in seen_w:
                cnt[k][1] += 1
                seen_w.add(k)
            sizes[k] = max(sizes.get(k, 0), n)
    print('== %s (%d vectors)' % (fn, len(d)))
    for k in sorted(cnt, key=lambda x: (x[0], x[1] if x[1] is not None else -1)):
        r, w = cnt[k]
        label = k[0] if k[1] is None else '%s %s' % (k[0], hex(k[1]) if isinstance(k[1], int) else k[1])
        print('  %-26s read in %5d vectors, written in %5d vectors, max access %d bytes' % (label, r, w, sizes[k]))
