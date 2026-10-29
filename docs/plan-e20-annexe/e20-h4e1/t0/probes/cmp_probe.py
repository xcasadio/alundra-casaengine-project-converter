"""cmp_probe.py - E20.h4e1 T0: compares the rows written by the throwaway probe tests (H4e1T0ProbeTests, DLL) with the expected values read in the remade keys (t0/expected.json), probe by probe (P1 to P11).
usage: python -B cmp_probe.py EXPECTED_JSON PROBE_OUT_DIR   (prints PASS/FAIL per clause; exit code 0 iff no FAIL)
DLL entity row (rows.jsonl 'ents', birth order): [type, slot, status, x, y, z, fx, fy, fz, flags, anim_t, animend, ground, c1d0, floor, adjusted]
key entity row (expected.json 'fields'): type, slot, status, x, y, z (DLL = key - 1, ADR-0026), fx, fy, fz, flags, anim_t, animend, ground, c1d0"""
import json
import os
import sys

EXP = json.load(open(sys.argv[1]))
OUT = sys.argv[2]
FAILS = []
CLAUSES = []
NAMES = EXP['fields']


def check(name, ok, detail=''):
    CLAUSES.append((name, ok, detail))
    if not ok:
        FAILS.append(name)
    print(('PASS ' if ok else 'FAIL ') + name + ((' :: ' + detail) if detail else ''))


def rows(name):
    return [json.loads(l) for l in open(os.path.join(OUT, name + '.rows.jsonl')) if l.strip()]


def csv(name, ext):
    return [l.strip().split(',') for l in open(os.path.join(OUT, name + '.' + ext)) if l.strip()]


def dents(rs):
    """per DLL entity (birth order): tick -> row"""
    out = []
    for r in rs:
        for i, e in enumerate(r['ents']):
            while len(out) <= i:
                out.append({})
            out[i][r['t']] = e
    return out


def kents(sc):
    """per key entity of the type 22 (birth order): tick -> row"""
    return [{int(t): v for t, v in e['ticks'].items()} for e in EXP['scenarios'][sc]['ents'] if e['ticks'][str(e['birth'])][0] == 22]


def first(d, pred):
    for t in sorted(d):
        if pred(d[t]):
            return t
    return None


def births(d):
    return [min(e) for e in d]


# DLL column -> key column
MAP = {0: 0, 1: 1, 2: 2, 3: 3, 4: 4, 5: 5, 6: 6, 7: 7, 8: 8, 9: 9, 10: 10, 11: 11, 12: 12, 13: 13}


def whole_rows(sc, key_sc=None, birth_ground=False):
    D = dents(rows(sc))
    K = kents(key_sc or sc)
    diffs = []
    n = 0
    for i in range(min(len(D), len(K))):
        for t, kr in K[i].items():
            e = D[i].get(t)
            if e is None:
                diffs.append((i, t, 'missing'))
                continue
            n += 1
            for dc in MAP:
                if birth_ground and dc == 12 and t == min(K[i]) and kr[2] == 4:
                    continue
                kv = kr[dc] - 1 if dc == 5 else kr[dc]
                if e[dc] != kv:
                    diffs.append((i, t, NAMES[dc], e[dc], kv))
                    break
    return D, K, n, diffs


# ------------------------------------------------------------------ cast (P1, P3, P4, P8, P9, P11)
D, K, n, diffs = whole_rows('cast')
S = [42, 52, 62, 72, 82, 92, 102]
check('cast: seven strikes of the type 22 born (key and DLL)', len(D) == len(K) == 7, 'dll %d key %d' % (len(D), len(K)))
check('P1 births at 42, 52, ..., 102 in the slots 1, 2, 3, 4, 1, 2, 3', births(D) == S and [d[min(d)][1] for d in D] == [1, 2, 3, 4, 1, 2, 3], '%s %s' % (births(D), [d[min(d)][1] for d in D]))
z = [D[0][t][5] for t in range(42, 47)]
check('P1 Z of the first strike over the fall = the key - 1: 7831553, 7241729, 6619137, 5963777, 5275649', z == [7831553, 7241729, 6619137, 5963777, 5275649] and all(D[0][t][5] == K[0][t][5] - 1 for t in K[0]), str(z))
check('P1 every strike: first on the ground at S+11 with Z 0, ForceZ -557056 at S', all(first(d, lambda r: r[12] == 1) == s + 11 and d[s + 11][5] == 0 and d[s][8] == -557056 for d, s in zip(D, S)),
      str([first(d, lambda r: r[12] == 1) for d in D]))
# P3
check('P3 +0xAC (ForceResetAnimationFlag) first 1 at S+36', all(first(d, lambda r: r[11] == 1) == s + 36 for d, s in zip(D, S)), str([first(d, lambda r: r[11] == 1) for d in D]))
check('P3 status 4 at S+37', all(first(d, lambda r: r[2] == 4) == s + 37 for d, s in zip(D, S)), str([first(d, lambda r: r[2] == 4) for d in D]))
check('P3 Destroyed (status 0) with Slot < 0 at S+38', all(first(d, lambda r: r[2] == 0 and r[1] < 0) == s + 38 for d, s in zip(D, S)), str([first(d, lambda r: r[2] == 0 and r[1] < 0) for d in D]))
check('P3 the slot 1 is taken again at the tick 82 (the case freed at 79 + the recycling)', D[4][82][1] == 1 and D[0][80][2] == 0, 'slot %s' % D[4][82][1])
# P4
check('P4 at the end of the birth tick: status 2; (X, Y) constant from S to S+10 (the fall is on Z only)', all(d[s][2] == 2 and all((d[t][3], d[t][4]) == (d[s][3], d[s][4]) for t in range(s, s + 11)) for d, s in zip(D, S)), '')
# P8
check('P8 landing Z 0 (the ground), like the key (Z 1 - 1), for the seven strikes of the flat field', all(d[s + 11][5] == 0 for d, s in zip(D, S)))
# P9 / P7 on the flat field
sp = csv('cast', 'spawns.csv')
check('P7/P9 flat field: at each return PosZ 8388609 > FloorHeight 0 (test 0), IsOnGround 0, ForceAdjusted 0', all(r[5] == '8388609' and r[6] == '0' and r[7] == '0' and r[8] == '0' for r in sp), str(sp[0]))
# P11
for sc_, key_ in (('cast', 'cast'), ('one_near_dec', 'one_near_dec'), ('cast_gateoff', 'cast_gateoff')):
    gen = csv(sc_, 'gen.csv')
    kx = EXP['scenarios'][key_]
    last = max(int(t) for t, _, _ in gen)
    bad = [(int(t), int(s), int(n_)) for t, s, n_ in gen if int(t) < last and (int(s) != kx['rng0'][str(int(t) + 1)] or int(n_) != kx['draws'][t] + 1)]
    check('P11 %s: the state after each frame t = rng0(t+1) and the steps = draws(t) + 1 at t = 1..%d' % (sc_, last - 1), not bad, 'bad (t, state, steps): %s' % bad[:5])
    kt = sum(kx['draws'][str(t)] + 1 for t in range(1, last))
    dt = sum(int(n_) for t, _, n_ in gen if int(t) < last)
    check('P11 %s: total steps %d (draws %d + %d frames)' % (sc_, kt, sum(kx['draws'][str(t)] for t in range(1, last)), last - 1), dt == kt, 'dll %d key %d' % (dt, kt))
print('INFO cast: %d rows compared with the key, %d differ; first %s' % (n, len(diffs), diffs[:4]))
check('cast: every strike row of every tick equals the key row (Z minus 1)', not diffs and n > 0, 'rows %d, diffs %d' % (n, len(diffs)))

# ------------------------------------------------------------------ P2
D2, K2, n2, d2 = whole_rows('one_near_dec')
ro = rows('one_near_dec')
c = [r['targets'][0][2] for r in ro]
t25 = [t + 1 for t, v in enumerate(c) if v == 25]
check('P2 target block: FrameCollisionTickCounter 25 at the ticks 51, 76, 101 (S+9, then +25), 24 the tick after', t25 == [51, 76, 101] and all(c[t] == 24 for t in (51, 76, 101)), str(t25))
gen = csv('one_near_dec', 'gen.csv')
kx = EXP['scenarios']['one_near_dec']
check('P2 nine draws at a touch tick: steps 10 at 51, 76, 101 (= the key)', all(int([g for g in gen if g[0] == str(t)][0][2]) == 10 == kx['draws'][str(t)] + 1 for t in (51, 76, 101)), str([kx['draws'][str(t)] for t in (51, 76, 101)]))
sp = csv('one_near_dec', 'spawns.csv')
check('P2/P8 the first strike is on the target (140, 100) (branch target), lands at S+11 with Z 0, not on the block', sp[0][1] == 'target' and sp[0][3] == str(140 << 16) and sp[0][4] == str(100 << 16) and D2[0][53][5] == 0 and D2[0][53][12] == 1, str(sp[0]))
check('P2 one_near_dec: every strike row equals the key row', not d2 and n2 > 0, 'rows %d diffs %s' % (n2, d2[:3]))

# ------------------------------------------------------------------ P5
for sc_ in ('edge_west_x20', 'edge_north_y10'):
    Dd, Kk, nn, df = whole_rows(sc_)
    ev = [i for i, k in enumerate(Kk) if k[min(k)][3] == 196608 or k[min(k)][4] == 131072]
    ok_adj = all((Dd[i][min(Dd[i])][15] == 1) == (i in ev) for i in range(len(Dd)))
    check('P5 %s: the births outside the grid are at X 3.0 px (196608) / Y 2.0 px (131072) at the birth tick, ForceAdjusted 1 for them and only them (%d of 7)' % (sc_, len(ev)), not df and ev and ok_adj,
          'diffs %s adjusted ok %s edge births %s' % (df[:3], ok_adj, ev))

# ------------------------------------------------------------------ P6
Dp, Kp, npl, dp = whole_rows('plateau_h64')
land = [first(d, lambda r: r[12] == 1) for d in Dp]
zl = [d[t][5] for d, t in zip(Dp, land)]
check('P6 plateau_h64: landing ticks 48, 58, 68, 83, 88, 98, 113 (S+6 for the five on the plateau, S+11 for the two others)', land == [48, 58, 68, 83, 88, 98, 113], str(land))
check('P6 plateau_h64: Z once landed 4194304 (64 px exactly) on the plateau, 0 for the two others', zl == [4194304, 4194304, 4194304, 0, 4194304, 4194304, 0], str(zl))
check('P6 plateau_h64: every strike row equals the key row', not dp and npl > 0, 'rows %d diffs %s' % (npl, dp[:3]))

# ------------------------------------------------------------------ P7 / P9 / P10 cliffs
exp_test = {'cliff_hb9': [0, 0, 0, 1, 0, 0, 1], 'cliff_hb8': [0] * 7, 'cliff_hb2': [0] * 7}
for sc_, want in exp_test.items():
    sp = csv(sc_, 'spawns.csv')
    got = [int(r[7]) for r in sp]
    check('P7 %s: PosZ <= FloorHeight at the return of the birth = %s' % (sc_, want), got == want, str(got))
    check('P9 %s: IsOnGround 0 at every return, ForceAdjusted 0' % sc_, all(r[8] == '0' for r in sp))
sp = csv('cliff_hb9', 'spawns.csv')
check('P7 cliff_hb9: the destroyed births (72, 102) have PosZ = FloorHeight = 9437184 (0x900000, the key 9437185 - 1)', all(r[5] == r[6] == '9437184' for r in sp if r[7] == '1'), str([r for r in sp if r[7] == '1']))
sp8 = csv('cliff_hb8', 'spawns.csv')
check('P7 cliff_hb8: PosZ 8388609 above the floor 8388608 (0x800000) at the births 72 and 102 (not destroyed)', [r[5:7] for r in sp8 if r[0] in ('72', '102')] == [['8388609', '8388608'], ['8388609', '8388608']], str([r[5:7] for r in sp8 if r[0] in ('72', '102')]))
for sc_ in ('cliff_hb2', 'cliff_hb8', 'cliff_hb9', 'cliff_hb9_gateoff'):
    Dc, Kc, nc, dc_ = whole_rows(sc_, birth_ground=True)
    spc = csv(sc_, 'spawns.csv')
    kd = [1 if k[min(k)][2] == 4 and k[min(k)][12] == 1 else 0 for k in Kc]
    check('P7/P9 %s: the births the key destroys (status 4, +0x144 = 1 at the birth tick) are exactly those where PosZ <= FloorHeight at the return (%s); IsOnGround stays 0 at the return' % (sc_, kd), kd == [int(r[7]) for r in spc] and all(r[8] == '0' for r in spc), str([int(r[7]) for r in spc]))
    check('%s: every strike row (destroyed newborns included) equals the key row (the +0x144 of the destroyed newborns excepted, compared just above: the DLL never writes IsOnGround at the birth)' % sc_, not dc_ and nc > 0 and len(Dc) == len(Kc), 'rows %d diffs %s ents %d/%d' % (nc, dc_[:3], len(Dc), len(Kc)))
for sc_, ticks in (('cliff_hb9', (72, 102)), ('cliff_hb9_gateoff', (42, 82, 92))):
    Dc = dents(rows(sc_))
    st = sorted(t for d in Dc for t in d if t in d and d[t][2] == 4 and t == min(d))
    check('P10 %s: the destroyed newborns have the status 4 in the row of their birth tick (%s)' % (sc_, ticks), st == list(ticks), str(st))
    ef = csv(sc_, 'effects.csv')
    so = csv(sc_, 'sounds.csv')
    check('P10 %s: no effect and no sound in the whole run' % sc_, not ef and not so, 'effects %s sounds %s' % (ef[:2], so[:2]))
    kx = EXP['scenarios'][sc_]
    sp = csv(sc_, 'spawns.csv')
    check('P10 %s: the slots of the births = the key (a destroyed newborn\'s slot is taken again by the next birth)' % sc_, [int(r[2]) for r in sp] == [s[4] for s in kx['spawns']], str([int(r[2]) for r in sp]))
Dg = dents(rows('cliff_hb9_gateoff'))
check('P10 cliff_hb9_gateoff: the slot 2 of the birth at 42 is taken again at 52, and the slot 2 of 92 at 102', Dg[2][52][1] == 2 and Dg[7][102][1] == 2, '')

# ------------------------------------------------------------------ information
for sc_ in ('cast_gateoff',):
    Dx, Kx, nx, dx = whole_rows(sc_)
    print('INFO %s: %d rows, %d differ; births %s' % (sc_, nx, len(dx), births(Dx)))
for nm in ('cast_t2', 'cast_t3'):
    Dx = dents(rows(nm))
    print('INFO %s: births %s, last strike ends %s' % (nm, births(Dx), [first(d, lambda r: r[2] == 4) for d in Dx]))

print('\nSUMMARY: %d clauses, %d FAIL %s' % (len(CLAUSES), len(FAILS), FAILS))
sys.exit(1 if FAILS else 0)
