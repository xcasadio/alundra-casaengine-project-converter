"""cmp_probe.py - E20.h4f1 T0 (c): the clauses of P1 to P25 (predictions.md, written before the probes) checked on the rows the throwaway probe test wrote (H4f1T0ProbeTests.cs.txt). A clause is PASS or FAIL; a MEASURE is a value the plan asks to consign.
usage: python -I cmp_probe.py PROBE_OUT KEYDIR CRITICDIR T0DIR > cmp_probe.out"""
import json
import os
import sys

OUT, KEYS, CRIT, T0 = sys.argv[1:5]
RES = []


def load(path):
    return json.load(open(path))


def dll(name):
    d = load(os.path.join(OUT, name + '.json'))
    return {r['t']: r for r in d['rows']}, d


def key(name):
    f = 'water1_cast_pf_seedB.json' if name == 'cast_seedB' else 'water1_%s_pf.json' % name
    k = load(os.path.join(KEYS, f))
    return {r['t']: r for r in k['rows']}, k


def clause(pid, text, ok, detail=''):
    RES.append((pid, ok))
    print('%-4s %s  %s%s' % (pid, 'PASS' if ok else 'FAIL', text, ('  [%s]' % detail) if detail else ''))


def measure(pid, text):
    print('%-4s MEASURE %s' % (pid, text))


def orbs(r):
    return {s: e for s, e in r['ents'].items() if e['type'] == 19}


def steps(a, b, limit=64):
    s = a
    for k in range(limit + 1):
        if s == b:
            return k
        s = (s * 0x7D2B89DD + 0xE06A02E7) & 0xFFFFFFFF
    return -1


D, DD = dll('cast')
K, KK = key('cast')

# ---- P1
p1 = open(os.path.join(OUT, 'p1.txt')).read()
clause('P1', 'the catalog: prefab 19 exists, A 254, C 75, E 0, break effect 8, born flags 0x32034', 'prefab 19: True' in p1 and 'A(load)=254 C(tick)=75' in p1 and 'flags=0x32034 breakEffect=8 A=254 C=75' in p1)
ok = all(not orbs(D[t]) for t in range(1, 42))
births = {}
for slot, S in ((1, 42), (2, 62), (3, 82)):
    e = D[S]['ents'].get(str(slot))
    prev = D[S - 1]['ents'].get(str(slot))
    ok2 = e is not None and prev is None and e['status'] == 2 and e['z'] == 524289 and e['flags'] == 204852 and e['x'] == 6553600 and e['y'] == 6553600 and e['w288'] == 0
    ok2 = ok2 and (e['b274'], e['b278'], e['b27c'], e['w280'], e['w284']) == (1024, 3072, 16, 7, 1) and (e['w28c'], e['w290']) == ({1: 24, 2: 249, 3: 218}[slot], {1: 300, 2: 280, 3: 260}[slot])
    births[slot] = ok2
clause('P1', 'no orb before 42; born at 42, 62, 82 in the cases 1, 2, 3, status 2, PosZ 524289, flags, X/Y, the eight words, radius 0 (no step at S)', ok and all(births.values()), str(births))

# ---- P2
e = D[43]['ents']['1']
clause('P2', 'S+1: radius 80, angle 31, duration 299, X/Y, PosZ 524288, AdjustedForce (42240, 29600), PreviousAdjustedForce consumed to 0, Force 0',
       (e['w288'], e['w28c'], e['w290'], e['x'], e['y'], e['z'], e['adjx'], e['adjy'], e['cc'], e['d0'], e['fx'], e['fy']) == (80, 31, 299, 6595840, 6583200, 524288, 42240, 29600, 0, 0, 0, 0))

# ---- P3
for name in ('walk_east', 'walk_south_west', 'walk_north_into_wall'):
    R, _ = dll(name)
    # the pushes written by the handler, against the relation with the values of the END of the previous tick
    import_sin = None
    bad = 0
    n = 0
    sin = None
    # the tables: read the DLL value back from the push itself is circular; use trunc(256 sin) written by the plan
    import math
    sin = [int(256 * math.sin(2 * math.pi * k / 256)) for k in range(256)]
    cos = [sin[(k + 64) & 255] for k in range(256)]
    for t in sorted(R):
        for slot, px, py, ang, r in R[t]['pushes']:
            if ang < 0:
                continue
            prev = D if False else R.get(t - 1)
            if prev is None or str(slot) not in prev['ents']:
                continue
            o = prev['ents'][str(slot)]
            h = prev['hero']
            ex = (h['x'] + 3 * sin[ang] * r + h['fx'] - o['x']) & 0xFFFFFFFF
            ey = (h['y'] + 2 * cos[ang] * r + h['fy'] - o['y']) & 0xFFFFFFFF
            n += 1
            if ((px & 0xFFFFFFFF) != ex) or ((py & 0xFFFFFFFF) != ey):
                bad += 1
    clause('P3', '%s: the push of every orbit tick equals the relation with the hero of the end of the previous tick (%d pushes)' % (name, n), bad == 0 and n > 100, 'bad=%d' % bad)

# ---- P4
h = D[112]['hero']
fx = [x for t in (112, 113) for x in D[t]['new_fx'] if x[0] == 14]
heroX, heroY = D[112]['hero']['x'], D[112]['hero']['y']
ok_fx = len(fx) == 4 and all(x[1] == 0 and (x[2] - x[5], x[3] - x[6], x[4] - x[7]) == (heroX, heroY, 1048577) for x in fx)
snd = [e for t in range(1, 421) for e in D[t]['events'] if e == 'snd(49)']
clause('P4', 'the heal at 112: Hp 4 -> 10, the sound 49 once, four effects 14 animation 0 at the hero, binary Z 1048577 (seen at the end of 113 after one update: position minus force)',
       D[111]['hero']['hp'] == 4 and h['hp'] == 10 and len(snd) == 1 and 'snd(49)' in D[112]['events'] and ok_fx, 'effects=%d' % len(fx))
clause('P4', 'the generator after the frame 112 equals the key rng2; the head of every tick equals the key rng0 (so the 8 draws of the heal are the DLL\'s)', D[112]['rng_after'] == K[112]['rng2'] and all(D[t]['rng0'] == K[t]['rng0'] for t in K))
clause('P4', 'the heal counter 29 at 111, 30 at 112, 60 at 142', (D[111]['item']['heal'], D[112]['item']['heal'], D[142]['item']['heal']) == (29, 30, 60))

# ---- P5
ok = True
for slot in ('1', '2', '3'):
    e = D[342]['ents'][slot]
    ok = ok and e['flags'] == 205108 and e['fz'] == 622592
ev = [D[342]['ents'][s] for s in ('1', '2', '3')]
ok_push = [(e['b274'], e['b278']) for e in ev] == [(181760, 50176), (-139008, 92672), (192768, -25600)]
clause('P5', 'the lift at 342: flags 0x32134, ForceZ 622592, the three pushes', ok and ok_push)
clause('P5', 'three draws at 342 (a random direction each)', steps(D[342]['rng0'], D[342]['rng_after']) - 1 == 3 and K[342]['draws'] == 3)
r2, _ = dll('tgt_drop_near')
clause('P5', 'tgt_drop_near: no draw at 342 (an aimed drop)', steps(r2[342]['rng0'], r2[342]['rng_after']) - 1 == 0)
notes = DD['notes']
measure('P5', 'controller at the lift: ' + notes[0])
clause('P5', 'the controller gravity is the map\'s after ResyncControllerFromFlags and 0 before it', False,
       'MEASURED 0 before and 0 after (ApplyGravitySettingsToController zeroes Settings.Gravity and MaxFallSpeed), WalkabilityMask 64 before and after; the flight (ForceZ, Z, landings) equals the key with and without the resync call (run with H4F1_NORESYNC=1: same survey)')

# ---- P6
e1, e2, e3 = D[381]['ents']['1'], D[381]['ents']['2'], D[381]['ents']['3']
clause('P6', 'the orbs 1 and 3 land at 381 (PosZ 0, on the ground), the orb 2 hit the west edge at 380 (x 589824, ForceAdjusted 1) and dies at 381',
       (e1['z'], e1['ground'], e3['z'], e3['ground']) == (0, 1, 0, 1) and D[380]['ents']['2']['adj13c'] == 1 and D[380]['ents']['2']['x'] == 589824 and e2['status'] == 4)
brk = [(t, x[2:5]) for t in range(375, 390) for x in D[t]['new_fx'] if x[0] == 8]
clause('P6', 'the in-line E1 gives the break effect 8 at each death; the cases are free at 383', len(brk) == 3 and not orbs(D[383]), str(brk))

# ---- P7
clause('P7', 'cast: the hero animation 0x34 at 142, the item freed at 343', D[142]['hero']['anim_t'] == 52 and D[141]['hero']['anim_t'] == 51 and D[342]['item']['inuse'] == 45 and D[343]['item']['inuse'] == 0)
T, _ = dll('table_full')
clause('P7', 'table_full: freed at 169, not at 168', T[168]['item']['inuse'] == 45 and T[169]['item']['inuse'] == 0)

# ---- P8
for T_ in (62, 112, 143, 300, 43):
    H, _ = dll('hurt%d' % T_)
    KH, _ = key('hurt%d' % T_)
    same = all(H[t]['item'] == KH[t]['item'] and {s: (e['status'], e['x'], e['y'], e['z'] + 1) for s, e in orbs(H[t]).items()} == {s: (e['status'], e['x'], e['y'], e['z']) for s, e in orbs(KH[t]).items()} for t in KH)
    evs = all(sorted(e for e in H[t]['events'] if e.startswith('fx(26')) == sorted('fx(' + e[len('fx(id='):].replace(',a2=', ',').replace(',x=', ',').replace(',y=', ',').replace(',z=', ',') for e in KH[t]['events'] if e.startswith('fx(id=26')) for t in KH)
    snd23 = all(('snd(23)' in H[t]['events']) == ('snd(23)' in KH[t]['events']) for t in KH)
    no49 = all('snd(49)' not in H[t]['events'] for t in KH) if T_ <= 112 else True
    clause('P8', 'hurt%d: item, orbs (status, X, Y, Z), the effects 26 and the sound 23 equal the key at every tick; no sound 49 when T <= 112' % T_, same and evs and snd23 and no49)

# ---- P9
Tt, _ = dll('tgt_orbit_touch')
KT, _ = key('tgt_orbit_touch')
blk = lambda R, t: [e for e in R[t]['ents'].values() if e['type'] == 25][0]
clause('P9', 'tgt_orbit_touch: the touch at 49 (block FrameCollisionTickCounter 25), nine steps of the generator, the orb status 4 at 50',
       blk(Tt, 49)['c1d0'] == 25 and steps(Tt[49]['rng0'], Tt[49]['rng_after']) - 1 == 9 and orbs(Tt[50])['2']['status'] == 4 and orbs(Tt[49])['2']['status'] == 2)
measure('P9', 'the block Hp at 50 is %d in the bench (the key holds 4936 from the oracle\'s damage stub: D-H4D2-11, the Hp of the blocks is not compared; the plan\'s P9 does not state it)' % blk(Tt, 50)['hp'])

# ---- P10 (R-EL-9)
census = {'wall_col5': (73, 130, 169), 'step_hb1_col5_9': (73, 130, 169), 'walk_north_into_wall': (127, 195, 197)}
for name, (tc_plan, tm, rel) in census.items():
    R, _ = dll(name)
    KR, _ = key(name)

    def tc_of(rows, key_mode):
        first = None
        for t in sorted(rows):
            if t < 2:
                continue
            for s, e in orbs(rows[t]).items():
                p = rows[t - 1]['ents'].get(s)
                if p is None or p['status'] != 2:
                    continue
                if key_mode:
                    step = (e['x'] - p['x'], e['y'] - p['y'])
                    if step != (e['dc'], e['e0']):
                        first = t if first is None else min(first, t)
                else:
                    if (e['dx'], e['dy']) != (e['finx'], e['finy']):
                        first = t if first is None else min(first, t)
        return first
    tc = tc_of(KR, True)
    tcD = tc_of(R, False)
    # the equality before min(tc, tcD)
    m = min(tc, tcD)
    cols = ('status', 'flags', 'x', 'y', 'fz', 'b274', 'w280', 'w284', 'w288', 'w28c', 'w290', 'cc', 'd0', 'c1cc', 'c1d0', 'adj13c', 'ground')
    bad_before = []
    for t in range(1, m):
        for s, e in orbs(KR[t]).items():
            d = orbs(R[t]).get(s)
            if d is None or any(e[c] != d[c] for c in cols) or e['z'] != d['z'] + 1 or e['dc'] != d['finx'] or e['e0'] != d['finy']:
                bad_before.append((t, s))
    clause('P10', '%s: all columns equal to the key up to min(tc, tcD) - 1 = %d' % (name, m - 1), not bad_before, str(bad_before[:3]))
    last_key = max(t for t in KR if orbs(KR[t]))
    # per orb: first ForceAdjusted line, death line in the key and in the DLL
    info = {}
    for lab, rows in (('key', KR), ('dll', R)):
        for t in sorted(rows):
            for s, e in orbs(rows[t]).items():
                eid = (s,)
                if e['adj13c'] != 0:
                    info.setdefault((lab, 'adj', s), t)
                if e['status'] != 2:
                    info.setdefault((lab, 'dead', s), t)
    tm_dll = max([t for t in R if any(e['status'] == 2 for e in orbs(R[t]).values())] or [0])
    alive_tm2 = [s for s, e in orbs(R.get(tm + 2, {'ents': {}})).items() if e['status'] == 2] if tm + 2 in R else []
    free_dll = next((t for t in sorted(R) if t > 1 and R[t]['item']['inuse'] == 0), None)
    free_key = next((t for t in sorted(KR) if t > 1 and KR[t]['item']['inuse'] == 0), None)
    lastD, lastK = max(R), max(KR)
    measure('P10', '%s: tc(key)=%s (plan %d) tcD(dll)=%s; per orb [ForceAdjusted raised / not Normal] key %s dll %s; item freed key %s dll %s; floor 169; tm=%d tm+2 alive in dll: %s' % (
        name, tc, tc_plan, tcD,
        {s: (info.get(('key', 'adj', s)), info.get(('key', 'dead', s))) for s in ('1', '2', '3') if ('key', 'dead', s) in info},
        {s: (info.get(('dll', 'adj', s)), info.get(('dll', 'dead', s))) for s in ('1', '2', '3') if ('dll', 'dead', s) in info}, free_key, free_dll, tm, alive_tm2))
    clause('P10', '%s: (a) no orb lives at the row tm + 2 = %d in the DLL' % (name, tm + 2), not alive_tm2)
    clause('P10', '%s: (b) the item is freed at rel + 1 = %d at the latest and not before 169' % (name, rel + 1), free_dll is not None and 169 <= free_dll <= rel + 1, 'freed %s' % free_dll)
    clause('P10', '%s: (c) the last row: Hp and magic equal the key' % name, (R[lastD]['hero']['hp'], R[lastD]['item']['mp']) == (KR[lastK]['hero']['hp'], KR[lastK]['item']['mp']), '%s %s' % ((R[lastD]['hero']['hp'], R[lastD]['item']['mp']), (KR[lastK]['hero']['hp'], KR[lastK]['item']['mp'])))
    clause('P10', '%s: tcD is present and within one tick of tc (R-EL-5)' % name, tcD is not None and abs(tcD - tc) <= 1, 'tc=%s tcD=%s' % (tc, tcD))

# ---- P11
expect = {'edge_west_x20': ('x', 589824, 64), 'edge_north_y10': ('y', 393216, 53), 'edge_east_x1235': ('x', 81133568, 47), 'edge_south_y950': ('y', 62455808, 69)}
for name, (axis, val, tdeath) in expect.items():
    R, _ = dll(name)
    KR, _ = key(name)
    first_dead = next(t for t in sorted(R) if any(e['status'] == 4 for e in orbs(R[t]).values()))
    e = [e for e in orbs(R[first_dead]).values() if e['status'] == 4][0]
    kd = next(t for t in sorted(KR) if any(x['status'] == 4 for x in orbs(KR[t]).values()))
    clause('P11', '%s: the first orb dies at %d (key %d) at %s = %d with ForceAdjusted 1' % (name, first_dead, kd, axis, val), first_dead == kd == tdeath and e[axis] == val and e['adj13c'] == 1)

# ---- P12 / P13
R, _ = dll('circle_tap_200')
clause('P12', 'circle_tap_200: the sound 3 at 200, the item freed at 348', 'snd(3)' in R[200]['events'] and R[347]['item']['inuse'] == 45 and R[348]['item']['inuse'] == 0)
R, _ = dll('circle_hold_330_360')
clause('P12', 'circle_hold_330_360: the item freed at 374', R[373]['item']['inuse'] == 45 and R[374]['item']['inuse'] == 0)
R, _ = dll('circle_hold_343_350')
ok = all(orbs(R[t])['1']['fz'] == 622592 and steps(R[t]['rng0'], R[t]['rng_after']) - 1 == 3 for t in range(342, 351))
KR13, _ = key('circle_hold_343_350')
land = next(t for t in sorted(R) if t > 343 and any(e['ground'] == 1 for e in orbs(R[t]).values()))
dead = next(t for t in sorted(R) if t > 343 and any(e['status'] == 4 for e in orbs(R[t]).values()))
kland = next(t for t in sorted(KR13) if t > 343 and any(e['ground'] == 1 for e in orbs(KR13[t]).values()))
kdead = next(t for t in sorted(KR13) if t > 343 and any(e['status'] == 4 for e in orbs(KR13[t]).values()))
clause('P13', 'circle_hold_343_350 (ReleaseOnce false): ForceZ 622592 and three draws at every tick 342..350, the orbs on the ground at %d and dead at %d as the key (the 397 of the plan is the death row); the new cast at 343 (45, phase 0, counter 0, mp 2, animation 0x32)' % (kland, kdead),
       ok and land == kland and dead == kdead == 397 and (R[343]['item']['inuse'], R[343]['item']['phase'], R[343]['item']['counter'], R[343]['item']['mp'], R[343]['hero']['anim_t']) == (45, 0, 0, 2, 50), 'dll ground %d dead %d key ground %d dead %d' % (land, dead, kland, kdead))
R, _ = dll('circle_hold_343_350_circfix')
land = sorted({t for t in R if any(e['ground'] == 1 for e in orbs(R[t]).values())})
clause('P13', 'circle_hold_343_350_circfix (ReleaseOnce true): on the ground at 381 and 382; the new cast at 343', land[:1] == [381] and (R[343]['item']['inuse'], R[343]['item']['phase'], R[343]['item']['counter'], R[343]['item']['mp'], R[343]['hero']['anim_t']) == (45, 0, 0, 2, 50), 'ground rows %s' % land[:3])

# ---- P14
R, _ = dll('table_full')
clause('P14', 'table_full: no orb, no exception, freed at 169', all(not orbs(R[t]) for t in R) and R[169]['item']['inuse'] == 0)
R, _ = dll('table_one_free')
clause('P14', 'table_one_free: one orb, the case 63', set(orbs(R[100])) == {'63'} and R[343]['item']['inuse'] == 0)
R, _ = dll('table_two_free')
clause('P14', 'table_two_free: two orbs, the cases 62 and 63', set(orbs(R[100])) == {'62', '63'})

# ---- P15 / P16
e = D[43]['ents']['1']
clause('P15', 'attack attribute & 0xF = 9 and power 64 in the animation 0 (S+1) and 1 (342)', (e['atk_attr'] & 15, e['atk_pow'], D[342]['ents']['1']['atk_attr'] & 15, D[342]['ents']['1']['atk_pow']) == (9, 64, 9, 64))
ka = [next(t for t in sorted(K) if str(s) in K[t]['ents'] and K[t]['ents'][str(s)]['anim_t'] == 1) for s in (1, 2, 3)]
da = [next(t for t in sorted(D) if str(s) in D[t]['ents'] and D[t]['ents'][str(s)]['anim_t'] == 1) for s in (1, 2, 3)]
hb_ok = all(D[t]['ents'][str(s)]['hb'][3:] == [1572863, 1048575, 1507327] and D[t - 1]['ents'][str(s)]['hb'][3:] == [1310719, 917503, 1507327] for s, t in zip((1, 2, 3), da))
clause('P16', 'the animation 0 -> 1 at 66, 86, 106 (target animation; the current animation lags one tick in the DLL: see MEASURE) and the box 24x16x23 from then (20x14x23 before)', da == ka == [66, 86, 106] and hb_ok, 'dll %s key %s' % (da, ka))
ca = [next(t for t in sorted(D) if str(s) in D[t]['ents'] and D[t]['ents'][str(s)]['anim_c'] == 1) for s in (1, 2, 3)]
measure('P16', 'CurrentAnimationId: 4294967295 at the births S and S+1, 0 from S+2, 1 at %s (the key: 0 from S, 1 at %s); the TargetAnimationId equals the key at every tick' % (ca, ka))

# ---- P17
ok = True
for name in ('tgt_drop_near', 'tgt_three', 'tgt_topslot'):
    R, _ = dll(name)
    KR, _ = key(name)
    ok = ok and all(R[t]['count'] == KR[t]['count'] for t in (341, 342, 343))
clause('P17', 'StoredCount equals the key count at 341 to 343 (tgt_drop_near, tgt_three, tgt_topslot)', ok)

# ---- P18 and the directions (the vectors)
for line in open(os.path.join(OUT, 'p18_dir.txt')):
    line = line.rstrip()
    if line.startswith('P18 aimed') or line.startswith('P-dir aimed') or line.startswith('P24') or line.startswith('P-dir int.MinValue'):
        measure('P18', line)
txt = open(os.path.join(OUT, 'p18_dir.txt')).read()
clause('P18', 'DistanceKey(orb, first) equals the binary key of every vector with a first result (272); the direction port equals the binary direction on the 200 aimed vectors (the two int.MinValue corner vectors included)', 'mismatches 0' in txt and 'direction differences 0' in txt)

# ---- P19
for a, b in (('tgt_two_wrong_order__prod', 'tgt_two_wrong_order_qfix'), ('tgt_topslot__prod', 'tgt_topslot_qfix'), ('tgt_drop_near__prod', 'tgt_drop_near'), ('tgt_three__prod', 'tgt_three')):
    R, _ = dll(a)
    KR, _ = key(b)
    bad = 0
    for t in KR:
        ko = {s: (e['status'], e['x'], e['y'], e['z'], e['w290'], e['b274']) for s, e in orbs(KR[t]).items()}
        do = {s: (e['status'], e['x'], e['y'], e['z'] + 1, e['w290'], e['b274']) for s, e in orbs(R[t]).items()}
        if ko != do or KR[t]['rng0'] != R[t]['rng0']:
            bad += 1
    clause('P19', '%s (production settings) equals the key %s' % (a, b), bad == 0, 'rows differing %d' % bad)

# ---- P20
bad = 0
n = 0
for t in sorted(D):
    for s, e in orbs(D[t]).items():
        if e['status'] == 2 and e['adj13c'] == 0 and 43 <= t <= 341 and (t - 1) in D and s in D[t - 1]['ents']:
            n += 1
            push = [p for p in D[t]['pushes'] if p[0] == int(s)]
            if (e['fx'], e['fy']) != (0, 0) or not push or (e['adjx'], e['adjy']) != (push[0][1], push[0][2]):
                bad += 1
clause('P20', 'cast: ForceX/Y 0 and AdjustedForceX/Y = the push written during the whole free orbit (%d orb-ticks)' % n, bad == 0 and n > 800, 'bad=%d' % bad)

# ---- P21 .. P23 (critic keys)
def critic_key(sub, f):
    return {r['t']: r for r in load(os.path.join(CRIT, sub, f))}


C, _ = dll('crit_edge_w40')
KC = critic_key('ckeys', 'edge_w40.json')
bad = [t for t in KC if {s: [e['status'], e['w290'], e['x'], e['y']] for s, e in orbs(C[t]).items()} != KC[t]['orbs'] or C[t]['item']['inuse'] != KC[t]['inuse']]
dead = [next(t for t in sorted(C) if any(e['status'] == 4 and s == str(k) for s, e in orbs(C[t]).items())) for k in (1, 2, 3)]
clause('P21', 'crit_edge_west_x40: orbs die at 175, 199, 223 at x 589824; the item freed at 224 (not 223, not 225); orbs and item equal the critic key at every tick', not bad and dead == [175, 199, 223] and C[223]['item']['inuse'] == 45 and C[224]['item']['inuse'] == 0 and C[225]['item']['inuse'] == 0, 'bad ticks %s dead %s' % (bad[:3], dead))

for f, T_ in (('lock200', 200), ('lock342', 342), ('lockfull100', 100)):
    C, CD = dll('crit_' + f)
    KC = critic_key('clock', f + '.json')
    exp_fx = []
    for ev in KC[T_]['events']:
        a = ev[ev.index('[') + 1:ev.index(']')].split(',')
        exp_fx.append('fx(%s,%s,%s,%s,%s)' % (a[1].strip(), a[2].strip(), a[3].strip(), a[4].strip(), a[5].strip()))
    got = [e for e in C[T_]['events'] if e.startswith('fx(26')]
    pos_ok = {s: [e['status'], e['w290'], e['x'], e['y'], e['z'] + 1][:len(KC[T_ - 1]['orbs'][s])] for s, e in orbs(C[T_ - 1]).items()} == {s: v for s, v in KC[T_ - 1]['orbs'].items()}
    clause('P22', '%s: the lock bit at the head of %d reaches the seam (CancelItemMode, MovePlayer locked branch) and gives the effects 26 in the order of the cases at the key positions (x%d), the orbs destroyed, the item freed at %d, no draw' % (f, T_, len(exp_fx), T_),
           got == exp_fx and C[T_ - 1]['item']['inuse'] == 45 and C[T_]['item']['inuse'] == 0 and steps(C[T_]['rng0'], C[T_]['rng_after']) - 1 == 0 and pos_ok and not orbs(C[T_ + 1]) and all(e['status'] == 4 for e in orbs(C[T_]).values()), 'got %s' % got)
    measure('P22', '%s: at the row %d the DLL holds the destroyed orbs with the status 4 (%d of them, recycled at the next row); the critic key holds none at that row (its emulation destroys at the head of the tick)' % (f, T_, len(orbs(C[T_]))))
    measure('P22', '%s cancel stack at the seam: %s' % (f, CD['cancel_stacks']))

C, CD = dll('crit_jump200')
KC = critic_key('cjump', 'jump200.json')
n = 0
bad = 0
for t in sorted(KC):
    if t < 44 or t not in C or t - 1 not in C:
        continue
    for s, e in KC[t]['orbs'].items():
        if e[0] == 2 and s in orbs(C[t]) and s in orbs(C[t - 1]):
            n += 1
            if orbs(C[t])[s]['z'] + 1 != e[1] or e[1] != KC[t]['hz'] if False else orbs(C[t])[s]['z'] + 1 != e[1]:
                bad += 1
rel = sum(1 for t in sorted(KC) if t >= 44 and '1' in KC[t]['orbs'] and '1' in KC[t - 1]['orbs'] and KC[t]['orbs']['1'][0] == 2 and KC[t]['orbs']['1'][1] == KC[t - 1]['hz'] + 0x80000)
clause('P23', 'crit_jump200: the orb Z (binary) equals the key at every orbit tick (%d orb-ticks, %d bad); the orb Z follows the hero Z of the previous tick + 0x80000 on %d of the orbit ticks of the case 1 in the key' % (n, bad, rel), bad == 0 and n > 500)

# ---- the site that frees the item at the tick 2 of hero_in_water
_, HW = dll('hero_in_water_cols3_5')
measure('site', 'hero_in_water_cols3_5: the cancel seam is reached at ' + str(HW['cancel_stacks']))

# ---- P25
e380 = D[380]['ents']['2']
e381 = D[381]['ents']['2']
clause('P25', 'cast, the orb of the case 2: FinalForceX -134272 at 380 and 381 (381 status 4), AdjustedForceX -139008, ForceAdjusted 1', (e380['finx'], e381['finx'], e380['adjx'], e380['adj13c'], e381['status']) == (-134272, -134272, -139008, 1, 4))
bad = [t for t in K if t >= 43 and any(e['dc'] != orbs(D[t]).get(s, {'finx': None})['finx'] or e['e0'] != orbs(D[t]).get(s, {'finy': None})['finy'] for s, e in orbs(K[t]).items())]
clause('P25', 'cast: FinalForceX/Y equals the key dc/e0 at every row (the lift tick included)', not bad, str(bad[:3]))
W, _ = dll('wall_col5')
KW, _ = key('wall_col5')
bad = [t for t in range(1, 73) if any(e['dc'] != orbs(W[t]).get(s, {'finx': None})['finx'] or e['e0'] != orbs(W[t]).get(s, {'finy': None})['finy'] for s, e in orbs(KW[t]).items())]
clause('P25', 'wall_col5: FinalForceX/Y equals dc/e0 on every row up to 72 (the first contact of the key is 73); HalvingStepSearch bounds no compared tick (the equality holds)', not bad, str(bad[:3]))
pa = [(t, s, e['finx'], e['adjx']) for t in sorted(W) if t >= 73 for s, e in orbs(W[t]).items() if e['status'] == 2][:3]
measure('P25', 'wall_col5 at the first contacts (t, slot, FinalForceX, AdjustedForceX): %s' % pa)

print('\nclauses: %d, PASS %d, FAIL %d' % (len(RES), sum(1 for _, ok in RES if ok), sum(1 for _, ok in RES if not ok)))
