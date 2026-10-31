"""counts.py - E20.h4f1 T0 (a) and (b): the counts the plan asks for, read in the five vector files and in the world keys. Nothing here comes from the DLL.
usage: python -I counts.py VECDIR PREP_DRIVER_JSON KEYDIR CRITICDIR OUT_AIMED_JSON
PREP_DRIVER_JSON is written by the patched copy of vec_water1.py made by instrument_vec.py (the status / type / +0x290 of the cells 1..63 poked for each driver vector id)."""
import json
import os
import sys
from collections import Counter

VEC, PREP, KEYS, CRIT, OUTA = sys.argv[1:6]
ENT0, STRIDE = 0x80127D30, 0x294
M32 = 0xFFFFFFFF


def s32(x):
    x &= M32
    return x - (1 << 32) if x & 0x80000000 else x


def load(f):
    return json.load(open(os.path.join(VEC, f)))['vectors']


def mask_class(mask, n):
    """the plan, T0 (b): the bit i of the mask is for the i-th creation attempted by the call"""
    if n == 0:
        return 'none attempted (compared whatever the mask)'
    full = (1 << n) - 1
    m = mask & full
    if m == full:
        return 'all created (compared, ordinary reservoir)'
    k = 0
    while (m >> k) & 1:
        k += 1
    if m == (1 << k) - 1:
        return 'k created then refused (compared, reservoir full but k cells)'
    return 'other mask (binary_only: a real reservoir does not refuse one then accept another)'


def n_effects(v):
    return sum(1 for j in v.get('journal', []) if j[1] == 'effect_3BDD8')


def is_cmp(cls):
    return not cls.startswith('other')


print('== vector files')
drv = load('vec_water1_driver_80035790.json')
can = load('vec_cancel_water_80034C54.json')
hl1 = load('vec_heal_water_80032F84.json')
hl2 = load('vec_heal_full_80033274.json')
c75 = load('vec_c75_8007BD8C.json')
for name, vs in (('driver', drv), ('cancel', can), ('heal 0x80032F84', hl1), ('heal_full 0x80033274', hl2), ('C75', c75)):
    bo = sum(1 for v in vs if v['binary_only'])
    print('  %-22s %5d vectors, %4d binary_only, %4d comparable (before the mask rules)' % (name, len(vs), bo, len(vs) - bo))

print('\n== driver: by argument of the pilot (0x2D water 1, 0x2E water 2), comparable = not binary_only')
byarg = Counter((v['args'][0], v['binary_only']) for v in drv)
for a in (0x2D, 0x2E):
    print('  arg 0x%X: %d vectors, %d binary_only, %d comparable' % (a, byarg[(a, False)] + byarg[(a, True)], byarg[(a, True)], byarg[(a, False)]))
prep = json.load(open(PREP))
assert len(prep) == len(drv)
print('\n== driver, by phase of the case, comparable vectors of each argument')
ph = Counter((v['case']['phase'], v['args'][0]) for v in drv if not v['binary_only'])
for k in sorted(ph):
    print('  phase %d arg 0x%X: %d' % (k[0], k[1], ph[k]))


def guard_fails(c):
    return not (c['slope'] != 4 and (c['anim'] - 0x32) in (0, 1))


print('\n== driver: guard failed (phases 0 and 1: slope 4, or the animation not 0x32/0x33), comparable, by object in use [0x80127164]')
g = Counter()
for v in drv:
    c = v['case']
    if v['binary_only'] or c['phase'] not in (0, 1) or not guard_fails(c):
        continue
    g[(v['args'][0], c['inuse'])] += 1
for k in sorted(g):
    print('  arg 0x%X, object in use 0x%X: %d' % (k[0], k[1], g[k]))
tot = sum(g.values())
print('  total comparable guard-failed %d; with the object in use 0x2B or 0: %d (of the argument 0x2D: %d)' % (tot, sum(n for (a, i), n in g.items() if i in (0x2B, 0)), sum(n for (a, i), n in g.items() if i in (0x2B, 0) and a == 0x2D)))
print('  (the objects in use 0x2D and 0x2E are the two the dispatcher sends to 0x80034C54)')

print('\n== driver, phase 2: the first orb the sweep finds (cells 1..count INCLUDED, type 0x13, +0x290 > 0 signed, the status NOT tested) and its status')
res = Counter()
bad_cross = 0
for v in drv:
    c = v['case']
    if c['phase'] != 2:
        continue
    cnt = c['count']
    if c['anim'] == 0x34:
        k = 'animation 0x34 (returns 0 before the sweep)'
    elif cnt <= 0:
        k = 'count <= 0 (returns 1)'
    else:
        found = None
        last = min(cnt, 63)
        for i in range(1, last + 1):
            _, st, ty, w = prep[v['id']][i - 1]
            if ty == 0x13 and s32(w) > 0:
                found = (i, st)
                last = i
                break
        nreads = sum(1 for a, s, x in v['reads'] if ENT0 + STRIDE <= a < ENT0 + 64 * STRIDE and (a - ENT0) % STRIDE in (0x68, 0x290))
        exp = 0
        for i in range(1, last + 1):
            exp += 1
            if prep[v['id']][i - 1][2] == 0x13:
                exp += 1
        if exp != nreads:
            bad_cross += 1
        if found is None:
            k = 'no orb found (returns 1)'
        else:
            k = 'first orb found, status %d' % found[1]
    res[(k, v['args'][0], v['binary_only'])] += 1
for k in sorted(res):
    print('  %-48s arg 0x%X binary_only=%-5s : %d' % (k[0], k[1], k[2], res[k]))
st04 = sum(n for (k, a, b), n in res.items() if k.endswith('status 0') or k.endswith('status 4'))
st04c = sum(n for (k, a, b), n in res.items() if (k.endswith('status 0') or k.endswith('status 4')) and not b)
st04c2d = sum(n for (k, a, b), n in res.items() if (k.endswith('status 0') or k.endswith('status 4')) and not b and a == 0x2D)
print('  => phase-2 vectors whose first orb found has the status 0 or 4: %d (comparable %d, of the argument 0x2D %d); entity-read cross-check failures: %d' % (st04, st04c, st04c2d, bad_cross))

print('\n== effect_mask classes (n = creations attempted in the journal; the bit i is for the i-th creation)')
for name, vs, only in (('driver (all)', drv, None), ('driver 0x2D', drv, 0x2D), ('driver 0x2E', drv, 0x2E), ('heal 0x80032F84', hl1, None), ('heal_full 0x80033274', hl2, None)):
    cc = Counter()
    for v in vs:
        if only is not None and v['args'][0] != only:
            continue
        mask = v.get('effect_mask', 0xFFFFFFFF)
        cls = mask_class(mask, n_effects(v))
        cc[(cls, v['binary_only'])] += 1
    print('  %s' % name)
    comp = 0
    for k in sorted(cc):
        print('     %-90s binary_only(flag)=%-5s : %d' % (k[0], k[1], cc[k]))
        if not k[1] and is_cmp(k[0]):
            comp += cc[k]
    print('     => comparable after the mask rule: %d' % comp)

print('\n== cancel: comparable %d' % sum(1 for v in can if not v['binary_only']))

print('\n== C75: kinds, comparable')
kc = Counter((v['kind'], v['binary_only']) for v in c75)
for k in sorted(kc):
    print('  %-14s binary_only=%-5s : %d' % (k[0], k[1], kc[k]))
print('  comparable: %d' % sum(1 for v in c75 if not v['binary_only']))

# the aimed drops: the first result of the query, its key (signed) < 0x3840, the differences
aimed = []
nores = 0
for v in c75:
    if v['binary_only'] or v['kind'] not in ('release', 'release-range'):
        continue
    rd = {a: x for a, s, x in v['reads']}
    wr = {}
    for a, s, x in v['writes']:
        wr.setdefault(a, x)
    if 0x800CC058 not in wr:
        nores += 1
        continue
    p = wr[0x800CC058]
    key = s32(wr[0x800CC158])
    a0 = v['args'][0]
    try:
        ax, ay = rd[a0 + 0x114], rd[a0 + 0x118]
        tx, ty = rd[p + 0x114], rd[p + 0x118]
    except KeyError:
        aimed.append(dict(id=v['id'], kind=v['kind'], key=key, error='positions not read'))
        continue
    dx, dy = s32(tx - ax), s32(ty - ay)
    e = dict(id=v['id'], kind=v['kind'], key=key, dx=dx, dy=dy, offset_px=v.get('offset_px'), aim=key < 0x3840)
    if key < 0x3840:
        e['w274'] = s32(wr[a0 + 0x274]) if (a0 + 0x274) in wr else None
        e['w278'] = s32(wr[a0 + 0x278]) if (a0 + 0x278) in wr else None
    aimed.append(e)
json.dump(aimed, open(OUTA, 'w'))
aim = [e for e in aimed if e.get('aim')]
minv = [e for e in aim if e['dx'] == -(1 << 31) or e['dy'] == -(1 << 31)]
err = [e for e in aimed if 'error' in e]
print('\n== C75 release vectors (comparable): %d with a first result, %d without a result (a random direction), %d position read errors' % (len(aimed), nores, len(err)))
print('  aimed (key signed < 0x3840): %d (kind release-range %d); with a difference int.MinValue on one axis: %d' % (len(aim), sum(1 for e in aim if e['kind'] == 'release-range'), len(minv)))
print('  those: %s' % [(e['id'], e['dx'], e['dy'], e['key']) for e in minv])

print('\n== world keys: the ticks where an orb lives (a C75 runs at the tick t when the same slot holds a type-19 entity of status 2 at the row t-1 and, at the row t, one whose radius / angle / duration / position moved: a cancelled orb is a status 4 row with the same words)')


def rows_of(f):
    """(t, {slot: (status, state tuple)}) of the type-19 entities; the state tuple is what a C75 pass moves (radius, angle, duration, position)"""
    d = json.load(open(f))
    if isinstance(d, dict):
        return [(r['t'], {int(i): (e['status'], (e.get('w288'), e.get('w28c'), e['w290'], e['x'], e['y'], e['z'])) for i, e in r['ents'].items() if e.get('type') == 19}) for r in d['rows']]
    out = []
    for r in d:
        out.append((r['t'], {int(i): (o[0], tuple(o[1:])) for i, o in r['orbs'].items()}))
    return out


def ranges(ticks):
    out = []
    for t in ticks:
        if out and out[-1][1] == t - 1:
            out[-1][1] = t
        else:
            out.append([t, t])
    return ','.join('%d' % a if a == b else '%d-%d' % (a, b) for a, b in out)


files = [(f[:-5], os.path.join(KEYS, f)) for f in sorted(os.listdir(KEYS)) if f.endswith('.json')]
for sub, pats in (('ckeys', ['edge_w40.json']), ('clock', ['lock200.json', 'lock342.json', 'lockfull100.json']), ('cjump', ['jump200.json'])):
    for p in pats:
        files.append(('crit:' + p[:-5], os.path.join(CRIT, sub, p)))
keys_c75 = []
for name, f in files:
    rows = rows_of(f)
    prev = {}
    ticks = []
    life = {}
    for t, orbs in rows:
        for i, (st, state) in orbs.items():
            life.setdefault(i, []).append(t)
            if i in prev and prev[i][0] == 2 and prev[i][1] != state:
                ticks.append(t)
        prev = dict(orbs)
    if ticks:
        keys_c75.append(name)
    lifes = ';'.join('slot%d:%s' % (i, ranges(sorted(set(t)))) for i, t in sorted(life.items()))
    print('  %-50s orb rows %s | C75 runs at %d distinct ticks: %s' % (name, lifes, len(set(ticks)), ranges(sorted(set(ticks)))))
print('\n  keys (50 + 5 critic) where at least one C75 runs: %d' % len(keys_c75))
print('  keys with no C75 run: %s' % [n for n, f in files if n not in keys_c75])
