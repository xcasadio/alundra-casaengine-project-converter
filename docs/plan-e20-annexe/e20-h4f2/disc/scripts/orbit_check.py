"""orbit_check.py - h4f2 discovery (read-only): my closed-form model of the six orbs of the water 2 (w2model.orbit_series, from the table of the executable and the C75 listing) against the world keys.
For every orb of a key, from its birth tick S while it orbits (status 2, +0x290 > 0): the radius (+0x288) and the angle (+0x28C) of the key against the model, and the position against the push relation
    X_orb(t) = X_hero(t-1) + 3 * sin256[a] * r + ForceX_hero(t-1)       Y_orb(t) = Y_hero(t-1) + 2 * cos256[a] * r + ForceY_hero(t-1)       Z_orb(t) = Z_hero(t-1) + 0x80000
(the relation of the fact 12 of h4f1, valid while the orb is neither blocked nor touched ; the model of the push is checked only on the ticks before the first contact of the orb with anything: a tick after which
the orb's status or the key's touch field changed is excluded).
usage: python -B scripts/orbit_check.py KEYSDIR name ...   (from the h4f2 folder)"""
import json
import os
import sys

sys.path.insert(0, 'w/tools')
import exelib as E
import w2model as W

KD = sys.argv[1]
names = sys.argv[2:]
SIN = [E.s16(0x800204F0 + 2 * i) for i in range(256)]
COS = [E.s16(0x800206F0 + 2 * i) for i in range(256)]
M = 0xFFFFFFFF


def s32(v):
    v &= M
    return v - (1 << 32) if v & 0x80000000 else v


rows_table = []
k = 0
while W.u16(W.TABLE_WATER2 + 14 * k) != 0xFFFF:
    a = W.TABLE_WATER2 + 14 * k
    rows_table.append((W.u16(a), E.s16(a + 2), E.s16(a + 4), E.s16(a + 6), E.s16(a + 8), E.s16(a + 10), E.s16(a + 12)))
    k += 1

tot_r = tot_a = tot_x = tot_y = tot_z = tot = 0
bad = []
for n in names:
    d = json.load(open(os.path.join(KD, n + '.json')))
    rows = d['rows']
    byt = {r['t']: r for r in rows}
    # orbs: the first row an id appears with type 19
    born = {}
    for r in rows:
        for slot, e in r['ents'].items():
            if e['type'] == 19 and e['id'] not in born:
                born[e['id']] = (r['t'], slot)
    order = sorted(born.items(), key=lambda kv: kv[1][0])
    nk = 0
    cnt = dict(r=0, a=0, x=0, y=0, z=0, n=0)
    for idx, (oid, (S, slot)) in enumerate(order):
        if idx >= len(rows_table):
            break                                   # a second cast of the key (new tome): not modelled
        row = rows_table[idx]
        # the model is valid only if the orb was born at the table tick + 2
        if S != row[0] + 2:
            continue
        series = W.orbit_series(row)
        for kk, r_m, a_m in series:
            t = S + kk
            rw = byt.get(t)
            prev = byt.get(t - 1)
            if rw is None or prev is None:
                break
            e = rw['ents'].get(slot)
            if e is None or e['id'] != oid or e['status'] != 2 or e['w290'] <= 0:
                break
            cnt['n'] += 1
            if e['w288'] != r_m:
                cnt['r'] += 1
                bad.append((n, oid, t, 'r', e['w288'], r_m))
            if e['w28c'] != a_m:
                cnt['a'] += 1
                bad.append((n, oid, t, 'a', e['w28c'], a_m))
            h = prev['hero']
            if h['x'] is None:
                continue
            ex = s32(h['x'] + 3 * SIN[a_m] * r_m + h['fx'])
            ey = s32(h['y'] + 2 * COS[a_m] * r_m + h['fy'])
            ez = h['z'] + 0x80000
            if s32(e['x']) != ex:
                cnt['x'] += 1
                if len(bad) < 12:
                    bad.append((n, oid, t, 'x', e['x'], ex))
            if s32(e['y']) != ey:
                cnt['y'] += 1
                if len(bad) < 12:
                    bad.append((n, oid, t, 'y', e['y'], ey))
            if e['z'] != ez:
                cnt['z'] += 1
                if len(bad) < 12:
                    bad.append((n, oid, t, 'z', e['z'], ez))
    print('%-40s orbs modelled %d, orbit ticks %5d : radius off %d, angle off %d, X off %d, Y off %d, Z off %d' % (n, len([1 for i, (o, (S, s)) in enumerate(order) if i < len(rows_table) and S == rows_table[i][0] + 2]), cnt['n'], cnt['r'], cnt['a'], cnt['x'], cnt['y'], cnt['z']))
    tot += cnt['n']
    tot_r += cnt['r']
    tot_a += cnt['a']
    tot_x += cnt['x']
    tot_y += cnt['y']
    tot_z += cnt['z']
print('TOTAL orbit ticks %d : radius off %d, angle off %d, X off %d, Y off %d, Z off %d' % (tot, tot_r, tot_a, tot_x, tot_y, tot_z))
for b in bad[:12]:
    print('  mismatch', b)
