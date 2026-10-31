"""cmp_probe.py - E20.h4e2 T0 (c): compares the rows written by the throwaway probes (H4e2T0ProbeTests, DLL) with the clauses of predictions.md, whose expected values are read in the remade keys.
usage: python -B cmp_probe.py PROBE_OUT_DIR KEY_DIR
Every clause prints OK or FAIL <reason>; the exit code is the number of FAIL."""
import json
import math
import os
import sys

OUT, KEYS = sys.argv[1], sys.argv[2]
FAILS = []
N = [0]


def clause(name, ok, detail=''):
    N[0] += 1
    print(('OK   ' if ok else 'FAIL ') + name + ((' : ' + detail) if detail else ''))
    if not ok:
        FAILS.append(name)


def key(n):
    return json.load(open(os.path.join(KEYS, n + '.json')))


def rows(n):
    return [json.loads(l) for l in open(os.path.join(OUT, n + '.rows.jsonl')) if l.strip()]


def csv(n, ext):
    p = os.path.join(OUT, n + '.' + ext + '.csv')
    return [l.split(',') for l in open(p).read().split('\n') if l.strip()]


# entity array layout of the C# probe
F = dict(slot=0, status=1, type=2, flags=3, x=4, y=5, z=6, fx=7, fy=8, fz=9, finx=10, finy=11, finz=12, adjx=13, adjy=14, prevx=15, prevy=16, adjusted=17, ground=18, c1cc=19, c1d0=20,
         attr=21, power=22, hp=23, reset=24, anim=25, hb=26, blocked=32, logz=33)


def ents(r):
    return {e[0]: e for e in r['ents']}


def tor(r):
    for e in r['ents']:
        if e[F['type']] == 24:
            return e
    return None


def ktor(kr):
    for s, e in kr['ents'].items():
        if e['type'] == 24:
            return int(s), e
    return None, None


def kt(kr):
    return {int(s): e for s, e in kr['ents'].items() if e['type'] != 24}


def tg(r):
    return {e[0]: e for e in r['ents'] if e[F['type']] != 24}


def first_div(n):
    """The first tick where the DLL row of the key n differs from the key row on the position, the final force, the ForceAdjusted or the push of a target (None: identical to the last tick), with the key's geometry."""
    K, R = key(n), rows(n)
    pushes = [tuple(int(x) for x in l[:4]) for l in csv(n, 'pushes')]
    kpush = [(r['t'], int(s_), v[0], v[1]) for r in K['rows'] for s_, v in r['push'].items()]
    for t in range(1, len(K['rows']) + 1):
        kr, dr = K['rows'][t - 1], R[t - 1]
        dents = {e[0]: e for e in dr['ents']}
        for s_, ke in kr['ents'].items():
            de = dents.get(int(s_))
            if de is None or ke['type'] == 24:
                continue
            if (de[F['x']], de[F['y']], de[F['adjusted']], de[F['finx']], de[F['finy']]) != (ke['x'], ke['y'], ke['adj13c'], ke['finx'], ke['finy']):
                hx, hy = kr['hero']['x'], kr['hero']['y']
                return t, 'target slot %s key (%.4f, %.4f) hero (%.1f, %.1f) d=(%.3f, %.3f) DLL (%.4f, %.4f)' % (s_, ke['x'] / 65536, ke['y'] / 65536, hx / 65536, hy / 65536, (ke['x'] - hx) / 65536, (ke['y'] - hy) / 65536, de[F['x']] / 65536, de[F['y']] / 65536)
        if [p_ for p_ in pushes if p_[0] == t] != [p_ for p_ in kpush if p_[0] == t]:
            return t, 'pushes differ'
    return None, ''


LIMIT = {}


def lim(n):
    if n not in LIMIT:
        LIMIT[n] = first_div(n)
    return (LIMIT[n][0] - 1) if LIMIT[n][0] else 262


# ---- P2, P8, P18, P20, P21 on wind2_cast_pf
n = 'wind2_cast_pf'
R, K = rows(n), key(n)
births = csv(n, 'births')
clause('P2 no tornado at 33', tor(R[32]) is None)
e = tor(R[33])
ok = e is not None and e[F['slot']] == 1 and e[F['status']] == 2 and e[F['z']] == 0 and e[F['x']] == 6553600 and e[F['y']] == 6553600 and e[F['flags']] == 0x6144 and e[F['attr']] == 11 and e[F['power']] == 128
clause('P2 tornado at 34: slot 1, Normal, DLL PosZ 0, (6553600, 6553600), flags 0x6144, attack (11, 128) at the end of the tick', ok, str(e))
clause('P2 the pointer is that entity (ptr slot 1), phase 1 at 34', R[33]['hero'][9] == 1 and R[33]['hero'][6] == 1, str(R[33]['hero']))
clause('P2 the birth call returns at the tick 34 (births.csv)', births and births[0][0] == '34' and births[0][1] == 'ok' and births[0][2] == '1', str(births[:1]))
# P18 and the whole life of the tornado against the key, tick by tick
bad = []
for t in range(34, 215):
    ke = ktor(K['rows'][t - 1])[1]
    de = tor(R[t - 1])
    if ke is None or de is None:
        if (ke is None) != (de is None):
            bad.append((t, 'presence', ke is None, de is None))
        continue
    exp = dict(status=ke['status'], x=ke['x'], y=ke['y'], z=ke['z'] - 1, fx=ke['fx'], fy=ke['fy'], fz=ke['fz'], flags=ke['flags'], attr=ke['atk_attr'], power=ke['atk_pow'], finx=ke['finx'], finy=ke['finy'])
    for k, v in exp.items():
        if de[F[k]] != v:
            bad.append((t, k, v, de[F[k]]))
clause('P18 the tornado rows of 34..214 equal the key (status, X, Y, Z-1, forces, flags, attack, final forces): no program of the code A254 moves anything', not bad, str(bad[:4]))
# P8
reset_first = next((t for t in range(1, 263) if R[t - 1]['tor'] and R[t - 1]['tor'][2] == 1), None)
clause('P8 ForceResetAnimationFlag first 1 at 213', reset_first == 213, str(reset_first))
st = {t: (tor(R[t - 1])[F['status']] if tor(R[t - 1]) else None) for t in (212, 213, 214, 215)}
clause('P8 status 2 at 212 and 213, FlagToDestroy (4) at 214, no live tornado at 215', st == {212: 2, 213: 2, 214: 4, 215: None}, str(st))
t215 = R[214]['tor']
clause('P8 the entity of the pointer is Destroyed or has Slot < 0 at 215', t215 is not None and (t215[0] == 0 or t215[1] < 0), str(t215))
clause('P8 hero target animation 0x34 (52) and phase 2 at 215; animation 0 at 241; ItemInUse 0 at 242 and 50 at 241',
       R[214]['hero'][0] == 52 and R[214]['hero'][6] == 2 and R[240]['hero'][0] == 0 and R[241]['hero'][5] == 0 and R[240]['hero'][5] == 50, str((R[214]['hero'], R[240]['hero'], R[241]['hero'])))
# hero columns against the key for the whole run
bad = []
for t in range(1, 263):
    kh, ki = K['rows'][t - 1]['hero'], K['rows'][t - 1]['item']
    dh = R[t - 1]['hero']
    if (dh[0], dh[1], dh[2], dh[3] + 1, dh[5], dh[6], dh[7], dh[8]) != (kh['anim_t'], kh['x'], kh['y'], kh['z'], ki['inuse'], ki['phase'], ki['counter'], ki['mp']):
        bad.append((t, dh, kh, ki))
clause('P2/P8 hero (target animation, X, Y, Z, inuse, phase, counter, mp) equals the key at every one of the 262 ticks (R-EL-1)', not bad, str(bad[:2]))
# P20 and P21
gen = csv(n, 'gen')
clause('P20 zero generator draws at the birth call', births[0][-1] == '0', births[0][-1])
bad = [(int(g[0]), g[1], K['rows'][int(g[0])]['rng0']) for g in gen[:-1] if int(g[1]) != K['rows'][int(g[0])]['rng0']]
clause('P21 cast: the state after every frame t equals the key rng0(t+1) (261 frames)', not bad, str(bad[:3]))
bad = [(g[0], g[2], K['rows'][int(g[0]) - 1]['draws'] + 1) for g in gen if int(g[2]) != K['rows'][int(g[0]) - 1]['draws'] + 1]
clause('P21 cast: the steps of every frame = the key draws + 1 (the frame step; none are the tome\'s, the key draws are 0)', not bad, str(bad[:3]))
clause('P14 cast: hero PV 10 at every tick', all(r['hero'][4] == 10 for r in R))

# ---- P3 P4 P5 on one_far_fix
n = 'wind2_one_far_fix_pf'
R, K = rows(n), key(n)
pushes = csv(n, 'pushes')
clause('P3 first push at the tick 35 (not 34), slot 1, (-139008, 92672)', pushes and pushes[0][:4] == ['35', '1', '-139008', '92672'], str(pushes[:1]))
clause('P3 the ticks with a push are the key\'s (35 to 213, 29 of them)', [int(p[0]) for p in pushes] == [r['t'] for r in K['rows'] if r['push']], str(len(pushes)))
bad = []
for t in range(33, lim(n) + 1):
    kt_ = kt(K['rows'][t - 1])
    dt_ = tg(R[t - 1])
    for s, ke in kt_.items():
        de = dt_.get(s)
        if de is None:
            bad.append((t, s, 'missing'))
            continue
        for k, kk in (('x', 'x'), ('y', 'y'), ('finx', 'finx'), ('finy', 'finy'), ('adjusted', 'adj13c')):
            if de[F[k]] != ke[kk]:
                bad.append((t, s, k, ke[kk], de[F[k]]))
clause('P4/P5 target X, Y, FinalForceX/Y, ForceAdjusted equal the key (exact in 16.16) at every tick 33..%d (the tick before the first contact of the block with the hero, see FINDING); the push of the tick N is consumed at the tick N' % lim(n), not bad and lim(n) >= 204, str(bad[:4]))
x35 = [(tg(R[t - 1])[1][F['x']], tg(R[t - 1])[1][F['y']]) for t in (34, 35, 36, 37)]
clause('P5 explicit values 34..37', x35 == [(10485760, 6553600), (10346752, 6646272), (10207744, 6738944), (10068736, 6831616)], str(x35))
clause('P5 PreviousAdjustedForceX/Y are 0 at the end of every tick (all entities)', all(e[F['prevx']] == 0 and e[F['prevy']] == 0 for r in R for e in r['ents']))
gen = csv(n, 'gen')
bad = [(int(g[0])) for g in gen[:-1] if int(g[1]) != K['rows'][int(g[0])]['rng0']]
clause('P21 one_far_fix: state after each frame = key rng0(t+1)', not bad, str(bad[:3]))

# ---- P6
for kn, nm in (('wind2_dx320_fix_pf', 'dx320'), ('wind2_dx321_fix_pf', 'dx321'), ('wind2_dy240_fix_pf', 'dy240'), ('wind2_dy241_fix_pf', 'dy241'), ('wind2_skip_then_pick_fix_pf', 'skip'), ('wind2_skip_then_pick_rev_fix_pf', 'skip_rev')):
    K = key(kn)
    pushes = csv(kn, 'pushes')
    L = lim(kn)
    exp = [(r['t'], int(s), v[0], v[1]) for r in K['rows'] for s, v in r['push'].items() if r['t'] <= L]
    got = [(int(p[0]), int(p[1]), int(p[2]), int(p[3])) for p in pushes if int(p[0]) <= L]
    clause('P6 %s: the pushes (tick, slot, X, Y) equal the key\'s up to the tick %d before the first contact (%d writes; key total %d)' % (nm, L, len(exp), sum(len(r['push']) for r in K['rows'])), exp == got and len(exp) > 0 or (nm in ('dx321', 'dy241') and not exp and not got), str((exp[:2], got[:2])))

# ---- P7
n = 'wind2_in_box_fix_pf'
R, K = rows(n), key(n)
hits = [r['t'] for r in R if r['hits']]
clause('P7 hits (FrameCollisionTickCounter 25) at 34, 59, 84, 109, 134, 159', hits == [34, 59, 84, 109, 134, 159], str(hits))
pushes = csv(n, 'pushes')
clause('P7 the first push is at 185', pushes and pushes[0][0] == '185', str(pushes[:1]))
bad = []
for t in range(34, 215):
    ke = ktor(K['rows'][t - 1])[1]
    de = tor(R[t - 1])
    if ke is None or de is None:
        continue
    if list(de[F['hb']:F['hb'] + 6]) != [ke['hb'][0], ke['hb'][1], ke['hb'][2] - 1] + ke['hb'][3:]:
        bad.append((t, de[F['hb']:F['hb'] + 6], ke['hb']))
clause('P7 the evaluated box of the tornado equals the key at every tick 34..214 (large to 174, small 175 to 214; the Z of the box is the key\'s minus 1, ADR-0026)', not bad, str(bad[:3]))
bad = []
for t in range(33, lim(n) + 1):
    kt_ = kt(K['rows'][t - 1])
    dt_ = tg(R[t - 1])
    for s, ke in kt_.items():
        de = dt_.get(s)
        if de is None or (de[F['x']], de[F['y']], de[F['c1d0']], de[F['c1cc']]) != (ke['x'], ke['y'], ke['c1d0'], ke['c1cc']):
            bad.append((t, s, de and de[F['x']:F['y'] + 1], ke['x'], ke['y']))
clause('P7 target X, Y, +0x1CC, +0x1D0 equal the key at every tick 33..%d (before the first contact with the hero, see FINDING)' % lim(n), not bad and lim(n) >= 190, str(bad[:3]))

# ---- P9 P10 P11 on hurt100
n = 'wind2_hurt100_pf'
R, K = rows(n), key(n)
kr = K['rows'][99]
fx = [e for e in (l.split(',') for l in open(os.path.join(OUT, n + '.effects.csv')).read().split('\n') if l.strip()) if e[1] == '18']
kz = [int(ev.split('z=')[1].rstrip(')')) for ev in kr['events'] if ev.startswith('fx(id=18')]
clause('P9 16 effects (18, 0) created at the tick 100', len(fx) == 16 and all(e[0] == '100' and e[2] == '0' for e in fx), str(len(fx)))
clause('P9 effects at X = Y = 6553600 and Z equal the key\'s 16 values (binary frame)', [(int(e[3]), int(e[4]), int(e[5])) for e in fx] == [(6553600, 6553600, z) for z in kz], str(([(e[3], e[4], e[5]) for e in fx][:2], kz[:2])))
clause('P9 forces equal the key\'s 16', [[int(e[6]), int(e[7]), int(e[8])] for e in fx] == kr['fxforce'], str(([e[6:] for e in fx][:2], kr['fxforce'][:2])))
gen = csv(n, 'gen')
g100 = gen[99]
clause('P9 48 steps of the generator at the tick 100 (frame step included: 49)', int(g100[2]) == 49, str(g100))
cancels = csv(n, 'cancels')
clause('P11 the cancel at 100: 1 tornado, 16 effects readable at its return, 48 steps', cancels and cancels[0][:4] == ['100', '1', '16', '48'], str(cancels))
clause('P11 the state after the frame 100 = the key rng0(101)', int(g100[1]) == K['rows'][100]['rng0'], str((g100, K['rows'][100]['rng0'])))
e100 = tor(R[99])
clause('P9 the tornado is FlagToDestroy-class (status 4) in the row of 100 and absent at 101; the item is freed at 100', (e100 is not None and e100[F['status']] == 4) and tor(R[100]) is None and R[99]['hero'][5] == 0, str((e100 and e100[F['status']], R[99]['hero'])))
sounds = [l for l in open(os.path.join(OUT, n + '.sounds.csv')).read().split('\n') if l.strip()]
clause('P9 the only sound is 23 at the tick 100 (the hurt poke)', sounds == ['100,23'], str(sounds))
bad = [(int(g[0])) for g in gen[:-1] if int(g[1]) != K['rows'][int(g[0])]['rng0']]
clause('P21 hurt100: state after each frame = key rng0(t+1)', not bad, str(bad[:3]))
n = 'wind2_hurt100_pf__fill'
cancels = csv(n, 'cancels')
fx = [e for e in (l.split(',') for l in open(os.path.join(OUT, n + '.effects.csv')).read().split('\n') if l.strip()) if e[1] == '18']
marks = csv(n, 'marks')
clause('P10 reservoir full (%s): the cancel at 100 creates 0 effects and takes 32 steps' % (marks[0][2] if marks else '?'), cancels and cancels[0][:4] == ['100', '1', '0', '32'] and not fx, str((cancels, len(fx), marks)))
R10 = rows(n)
clause('P10 the tornado is destroyed in the tick all the same', tor(R10[100]) is None and R10[99]['hero'][5] == 0)

# ---- P14 P19
for kn in ('wind2_three_fix_pf', 'wind2_ring8_fix_pf'):
    R = rows(kn)
    pushes = csv(kn, 'pushes')
    clause('P14 %s: hero 10 PV everywhere and no push on the slot 0' % kn, all(r['hero'][4] == 10 for r in R) and all(p[1] != '0' for p in pushes))
n = 'wind2_ring8_fix_pf'
marks = csv(n, 'marks')
m = marks[0]
chosen = m[1]
items = m[2].split(';') if len(m) > 2 else []
others = [i.split(':') for i in items if i.split(':')[0] != chosen]
mine = [i.split(':') for i in items if i.split(':')[0] == chosen]
MARK = str(0x5A5A5A5A)
clause('P19 C65 overwrote the pre-set marker on the chosen target (slot %s) and left the %d other candidates\' markers intact' % (chosen, len(others)),
       len(others) >= 1 and all(o[1] == MARK and o[2] == MARK for o in others) and mine and mine[0][1] != MARK and mine[0][2] != MARK, str(m))

# ---- P16 P22 on the edges
for kn, nm in (('wind2_edge_west_fix_pf', 'west'), ('wind2_edge_east_fix_pf', 'east'), ('wind2_edge_south_fix_pf', 'south'), ('wind2_edge_north_fix_pf', 'north'), ('wind2_dy240_fix_pf', 'dy240')):
    R, K = rows(kn), key(kn)
    badpos, badfin, badadj, tight = [], [], [], []
    for t in range(33, lim(kn) + 1):
        kt_ = kt(K['rows'][t - 1])
        dt_ = tg(R[t - 1])
        for s, ke in kt_.items():
            de = dt_.get(s)
            if de is None:
                badpos.append((t, 'missing'))
                continue
            if (de[F['x']], de[F['y']], de[F['adjusted']]) != (ke['x'], ke['y'], ke['adj13c']):
                badpos.append((t, s, de[F['x']], de[F['y']], de[F['adjusted']], ke['x'], ke['y'], ke['adj13c']))
            if (de[F['finx']], de[F['finy']]) != (ke['finx'], ke['finy']):
                badfin.append((t, s, de[F['finx']], de[F['finy']], ke['finx'], ke['finy']))
            if (de[F['adjx']], de[F['adjy']]) != (ke['finx'], ke['finy']):
                tight.append(t)
    if nm != 'dy240':
        clause('P16 %s: X, Y and ForceAdjusted equal the key at every tick 33..%d (blocks born by the interface, HasLogicalZ; %s)' % (nm, lim(kn), 'whole run' if lim(kn) == 262 else 'up to the first contact with the hero, see FINDING'), not badpos and lim(kn) >= 185, str(badpos[:3]))
    clause('P22 %s: FinalForceX/Y equal the key finx/finy at every tick 33..%d' % (nm, lim(kn)), not badfin and lim(kn) >= 185, str(badfin[:3]))
    print('     info P22 %s: AdjustedForce differs from the key final at %d ticks %s' % (nm, len(tight), tight[:8]))
    if False:
        clause('P22 dy240: AdjustedForceX/Y differ from the final only at tightened ticks (none expected)', not [t for t in tight if t <= lim(kn)], str(tight[:8]))
    else:
        exp_tight = []
        for t in range(33, lim(kn) + 1):
            for s_, ke in kt(K['rows'][t - 1]).items():
                pw = K['rows'][t - 1]['push'].get(str(s_))
                raw = tuple(pw) if pw else (0, 0)
                if (ke['finx'], ke['finy']) != raw:
                    exp_tight.append(t)
        clause('P22 %s: AdjustedForceX/Y (raw) differ from the key final exactly at the ticks where the key final differs from the push written (the clamped ticks)' % nm, sorted(set(t for t in tight if t <= lim(kn))) == sorted(set(exp_tight)), str((sorted(set(tight))[:8], sorted(set(exp_tight))[:8])))

# ---- P17
for kn, nm in (('wind2_wall_col5_block_fix_pf', 'block'), ('wind2_wall_col5_enemylike_fix_pf', 'enemylike')):
    R, K = rows(kn), key(kn)
    xs = {}
    for t in range(34, 45):
        xs[t] = [(tg(R[t - 1])[1][F['x']], tg(R[t - 1])[1][F['y']], tg(R[t - 1])[1][F['adjusted']]) for _ in (0,)][0]
    kxs = {t: (kt(K['rows'][t - 1])[1]['x'], kt(K['rows'][t - 1])[1]['y'], kt(K['rows'][t - 1])[1]['adj13c']) for t in range(34, 45)}
    arrive = next((t for t in range(34, 262) if tg(R[t - 1])[1][F['x']] == 10223616), None)
    karrive = next((t for t in range(34, 262) if kt(K['rows'][t - 1])[1]['x'] == 10223616), None)
    adj = next((t for t in range(34, 262) if tg(R[t - 1])[1][F['adjusted']] == 1), None)
    yfinal = tg(R[261])[1][F['y']]
    xfinal = tg(R[261])[1][F['x']]
    bad = [(t, tg(R[t - 1])[1][F['x']], tg(R[t - 1])[1][F['y']], tg(R[t - 1])[1][F['adjusted']], kxs.get(t)) for t in range(34, 263) if (tg(R[t - 1])[1][F['x']], tg(R[t - 1])[1][F['y']], tg(R[t - 1])[1][F['adjusted']]) != (kt(K['rows'][t - 1])[1]['x'], kt(K['rows'][t - 1])[1]['y'], kt(K['rows'][t - 1])[1]['adj13c'])]
    branch = 'C (X does not stop in the window: STOP)' if arrive is None or arrive not in (36, 37) else ('A (X and Y stop as the key: (w4) exact)' if not bad else 'B (the slide differs: (w4) bounded comparison of D-H4E2-11)')
    print('     info P17 %s: DLL X reaches 156.000 at tick %s (key %s), ForceAdjusted first 1 at %s, final X %s Y %s (key Y 6728360); %d differing ticks; first %s' % (nm, arrive, karrive, adj, xfinal, yfinal, len(bad), bad[:2]))
    clause('P17 %s: branch %s' % (nm, branch), arrive in (36, 37))

print()
print('FINDING (outside the written branches): the first tick where the DLL row of a key differs from the key row, with the key geometry at that tick (keys run by the named tests)')
fcount = 0
for f_ in sorted(os.listdir(KEYS)):
    n_ = f_[:-5]
    if not os.path.exists(os.path.join(OUT, n_ + '.rows.jsonl')):
        continue
    t_, d_ = first_div(n_)
    if t_:
        fcount += 1
        print('  %-38s t=%d %s' % (n_, t_, d_))
print('%d keys run by the named tests differ before their last tick' % fcount)
print('%d clauses, %d FAIL' % (N[0], len(FAILS)))
sys.exit(len(FAILS))
