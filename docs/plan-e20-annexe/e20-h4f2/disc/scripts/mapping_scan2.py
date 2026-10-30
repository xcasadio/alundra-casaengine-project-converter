"""mapping_scan2.py - h4f2: the DISTINCT words read / written by the water-2 vectors (item 0x2E driver, cancel, full heal), by role (entity slot offset, hero offset, global, table of the image), with the counts.
usage: python -I mapping_scan.py VECDIR"""
import json
import os
import sys
from collections import defaultdict

VEC = sys.argv[1]
ENT0, STRIDE = 0x80127D30, 0x294
FILES = ['vec_water2_driver_80035790.json', 'vec_water2_cancel_80034C54.json', 'vec_water2_heal_full_80033274.json']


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


# the image (tables of the executable) addresses read, grouped by 16-byte region
print('== image regions read (all three files)')
reg = defaultdict(int)
for fn in FILES:
    for v in json.load(open(os.path.join(VEC, fn)))['vectors']:
        for a, n, val in v['reads']:
            if classify(a)[0] == 'image':
                reg[a & ~0xF] += 1
for a in sorted(reg):
    print('  %08X..%08X read in %d reads' % (a, a + 15, reg[a]))
