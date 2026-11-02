"""counts.py - E20.h4f2 T0 (a): the per-file counts of the comparable vectors by class (the rules of h4f1 T0 (b), revisions 2 and 3), and, per world key, the ticks where an orb lives, the keys where an orb is born, the keys where the
heal of the phase 1 takes place and the keys where a C75 runs. Nothing here comes from the DLL: the data are the filed vectors and keys.
usage: python -I counts.py VEC_H4F2 VEC_H4F1 KEYS_H4F2 CRIT_XA
The mask class of a vector (h4f1 counts.py): n = creations attempted in the journal (the entries 'effect_3BDD8'); the bit i of the mask is for the i-th creation; 'none attempted' is compared whatever the mask,
'all created' and 'k created then refused' are compared, any other mask is a binary_only (a real reservoir does not refuse one creation then accept another)."""
import json
import os
import sys
from collections import Counter

VEC2, VEC1, KEYS, XA = sys.argv[1:5]
M32 = 0xFFFFFFFF
ENT0, STRIDE = 0x80127D30, 0x294


def s32(x):
    x &= M32
    return x - (1 << 32) if x & 0x80000000 else x


def load(d, f):
    return json.load(open(os.path.join(d, f)))['vectors']


def mask_class(v):
    n = sum(1 for j in v.get('journal', []) if j[1] == 'effect_3BDD8')
    if n == 0:
        return 'none attempted'
    mask = v.get('effect_mask', M32) & ((1 << n) - 1)
    full = (1 << n) - 1
    if mask == full:
        return 'all created'
    k = 0
    while (mask >> k) & 1:
        k += 1
    if mask == (1 << k) - 1:
        return 'k created then refused'
    return 'other'


def reads_map(v):
    mem = {}
    for a, n, val in v['reads']:
        for i in range(n):
            mem[a + i] = (val >> (8 * i)) & 0xFF
    return mem


def rd(mem, a):
    return sum(mem[a + i] << (8 * i) for i in range(4))


def report(title, vs, driver=False):
    comp = [v for v in vs if not v.get('binary_only')]
    cc = Counter(mask_class(v) for v in comp)
    ok = len(comp) - cc['other']
    print('%-58s %5d vectors, %4d binary_only, %5d comparable; mask classes %s; playable after the mask rule: %d' % (title, len(vs), len(vs) - len(comp), len(comp), dict(sorted(cc.items())), ok))
    if not driver:
        return ok, None, None, None
    gf = Counter()
    heal = Counter()
    p2 = Counter()
    for v in comp:
        c = v['case']
        if c['phase'] in (0, 1) and (c['slope'] == 4 or c['anim'] not in (0x32, 0x33)):
            gf[c['inuse']] += 1
        elif c['phase'] == 1 and c['heal'] == 29:
            heal[mask_class(v)] += 1
        if c['phase'] == 2 and c['anim'] != 0x34 and c['count'] > 0:
            mem = reads_map(v)
            first = None
            for i in range(1, c['count'] + 1):
                a = ENT0 + STRIDE * i
                if a + 0x68 in mem and rd(mem, a + 0x68) == 0x13 and (a + 0x290) in mem and s32(rd(mem, a + 0x290)) > 0:
                    first = i
                    break
            p2['no orb found' if first is None else 'status %s' % v['slot_status'][str(first)]] += 1
    print('    guard failed (phases 0 and 1), comparable, by object in use: %s; with 0x2B or 0: %d' % (dict(sorted((hex(k), n) for k, n in gf.items())), gf[0x2B] + gf[0]))
    print('    phase 1 at the heal tick (counter 29), guard passed, by mask class: %s' % dict(sorted(heal.items())))
    print('    phase 2 (animation != 0x34, count > 0), first orb the sweep finds: %s; status 0 or 4: %d' % (dict(sorted(p2.items())), p2['status 0'] + p2['status 4']))
    return ok, gf[0x2B] + gf[0], p2['status 0'] + p2['status 4'], heal['other']


print('== the h4f2 files (replayed at the starting HEAD)')
d2 = load(VEC2, 'vec_water2_driver_80035790.json')
r_d2 = report('driver 0x80035790, argument 0x2E', d2, True)
c2 = load(VEC2, 'vec_water2_cancel_80034C54.json')
r_c2 = report('cancel 0x80034C54', c2)
h2 = load(VEC2, 'vec_water2_heal_full_80033274.json')
r_h2 = report('heal_full 0x80033274', h2)
print('\n== the h4f1 files, the vectors of the argument 0x2E (the driver) and the whole cancel and full-heal files')
d1 = [v for v in load(VEC1, 'vec_water1_driver_80035790.json') if v['args'][0] == 0x2E]
r_d1 = report('driver 0x80035790, argument 0x2E (h4f1 file)', d1)
c1 = load(VEC1, 'vec_cancel_water_80034C54.json')
r_c1 = report('cancel 0x80034C54 (h4f1 file)', c1)
h1 = load(VEC1, 'vec_heal_full_80033274.json')
r_h1 = report('heal_full 0x80033274 (h4f1 file)', h1)
print('\n(the h4f1 driver vectors carry no slot_status: the classes of their guard and phase 2 are in e20-h4f1/t0/counts.txt, argument 0x2E: guard failed with 0x2B or 0: 194 + 206 = 400; phase 2 first orb status 0 or 4: 9 + 8 = 17)')
print('totals of the opening instruction: guard failed with 0x2B or 0 in the h4f2 file: %d (plan 2 213); phase 2 status 0 or 4: %d (plan 123)' % (r_d2[1], r_d2[2]))

print('\n== world keys: per key the rows where an orb (type 19) lives, the births, the heal of the phase 1, the C75 runs')


def rows_of(f):
    d = json.load(open(f))
    out = []
    for r in d['rows']:
        out.append((r['t'], {int(i): (e['status'], (e.get('w288'), e.get('w28c'), e['w290'], e['x'], e['y'], e['z'])) for i, e in r['ents'].items() if e.get('type') == 19}, r))
    return out


def ranges(ticks):
    out = []
    for t in ticks:
        if out and out[-1][1] == t - 1:
            out[-1][1] = t
        else:
            out.append([t, t])
    return ','.join('%d' % a if a == b else '%d-%d' % (a, b) for a, b in out)


files = [(f[7:-8] if f.startswith('water2_') else f, os.path.join(KEYS, f)) for f in sorted(os.listdir(KEYS)) if f.endswith('.json') and f.startswith('water2_')]
files += [(f[:-5], os.path.join(XA, f)) for f in sorted(os.listdir(XA)) if f.endswith('.json')]
no_orb, born, heal_keys, c75_keys, none_c75 = [], [], [], [], []
sample = json.load(open(files[0][1]))['rows'][0]
print('(a row holds the keys: %s)' % sorted(sample.keys()))
for name, f in files:
    rows = rows_of(f)
    prev = {}
    ticks, alive, births = [], set(), []
    heals = []
    lastpv = None
    for t, orbs, r in rows:
        for i, (st, state) in orbs.items():
            alive.add(t)
            if i not in prev:
                births.append((t, i))
            if i in prev and prev[i][0] == 2 and prev[i][1] != state:
                ticks.append(t)
        prev = dict(orbs)
    print('  %-44s orb rows %s | births %s | C75 runs at %d ticks' % (name, ranges(sorted(alive)) or '-', ','.join('%d:%d' % b for b in births) or '-', len(set(ticks))))
    (born if births else no_orb).append(name)
    (c75_keys if ticks else none_c75).append(name)
print('\nkeys %d; where an orb is born: %d; with no birth: %s' % (len(files), len(born), no_orb))
print('keys where a C75 runs: %d; with no C75 run: %s' % (len(c75_keys), none_c75))
