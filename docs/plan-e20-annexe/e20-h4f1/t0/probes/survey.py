"""survey.py - E20.h4f1 T0 (c): for every key, the first tick where a column of the DLL run differs from the key (the key's z is the DLL z + 1, ADR-0026; hero z the same; the key's dc/e0 are compared to FinalForceX/Y, R-EL-8; cc/d0 to the PreviousAdjustedForce words at the end of the tick; the ids and the hit boxes' Z are not compared).
usage: python -I survey.py PROBE_OUT KEYDIR [--cols] > survey.txt"""
import json
import os
import sys
from collections import OrderedDict

OUT, KEYS = sys.argv[1:3]
ORB_COLS = OrderedDict([('status', 'status'), ('flags', 'flags'), ('x', 'x'), ('y', 'y'), ('z', 'z'), ('fx', 'fx'), ('fy', 'fy'), ('fz', 'fz'), ('anim_t', 'anim_t'), ('anim_c', 'anim_c'), ('b274', 'b274'), ('w280', 'w280'), ('w284', 'w284'),
                        ('w288', 'w288'), ('w28c', 'w28c'), ('w290', 'w290'), ('cc', 'cc'), ('d0', 'd0'), ('dc', 'finx'), ('e0', 'finy'), ('c1cc', 'c1cc'), ('c1d0', 'c1d0'), ('slope', 'slope'), ('adj13c', 'adj13c'), ('ground', 'ground'),
                        ('atk_attr', 'atk_attr'), ('atk_pow', 'atk_pow')])


def keyfile(name):
    if name == 'cast_seedB':
        return os.path.join(KEYS, 'water1_cast_pf_seedB.json')
    return os.path.join(KEYS, 'water1_%s_pf.json' % name)


def conv(col, v):
    return v + 1 if col == 'z' else v


def cmp_key(name):
    k = json.load(open(keyfile(name)))
    d = json.load(open(os.path.join(OUT, name + '.json')))
    krows = {r['t']: r for r in k['rows']}
    drows = {r['t']: r for r in d['rows']}
    first = OrderedDict()
    n = 0
    for t in sorted(krows):
        kr, dr = krows[t], drows.get(t)
        if dr is None:
            first.setdefault('(missing row)', t)
            break
        # hero
        for c, dc in (('anim_t', 'anim_t'), ('x', 'x'), ('y', 'y'), ('fx', 'fx'), ('fy', 'fy'), ('hp', 'hp')):
            if kr['hero'][c] != dr['hero'][dc]:
                first.setdefault('hero.' + c, t)
        if kr['hero']['z'] != dr['hero']['z'] + 1:
            first.setdefault('hero.z', t)
        for c in ('inuse', 'phase', 'counter', 'heal', 'mp'):
            if kr['item'][c] != dr['item'][c]:
                first.setdefault('item.' + c, t)
        if kr['count'] != dr['count']:
            first.setdefault('count', t)
        if kr['rng0'] != dr['rng0']:
            first.setdefault('rng0', t)
        # the draws: key draws = steps head -> end; the DLL draws = steps head -> after the frame - 1
        # orbs
        kents = {s: e for s, e in kr['ents'].items() if e.get('type') == 19}
        dents = {s: e for s, e in dr['ents'].items() if e.get('type') == 19}
        if set(kents) != set(dents):
            first.setdefault('orb slots', t)
        for s in kents:
            if s not in dents:
                continue
            for kc, dc in ORB_COLS.items():
                if kc == 'z':
                    if kents[s][kc] != dents[s][dc] + 1:
                        first.setdefault('orb.' + kc, t)
                elif kents[s].get(kc) != dents[s].get(dc):
                    first.setdefault('orb.' + kc, t)
        # targets (type 25)
        ktg = {s: e for s, e in kr['ents'].items() if e.get('type') == 25}
        dtg = {s: e for s, e in dr['ents'].items() if e.get('type') == 25}
        for s in ktg:
            if s not in dtg:
                first.setdefault('target slot', t)
                continue
            for c in ('status', 'x', 'y', 'hp', 'c1cc', 'c1d0'):
                if ktg[s].get(c) != dtg[s].get(c):
                    first.setdefault('tgt.' + c, t)
        # events: the fx of the effects 14 / 26 and the sounds
        def norm_k(ev):
            out = []
            for e in ev:
                if e.startswith('fx(id=14') or e.startswith('fx(id=26') or e.startswith('snd('):
                    out.append(e)
            return sorted(out)

        def norm_d(ev):
            out = []
            for e in ev:
                if e.startswith('fx(14,') or e.startswith('fx(26,'):
                    a = e[3:-1].split(',')
                    out.append('fx(id=%s,a2=%s,x=%s,y=%s,z=%d)' % (a[0], a[1], a[2], a[3], int(a[4]) + 0))
                elif e.startswith('snd('):
                    out.append(e)
            return sorted(out)

        kn = norm_k(kr['events'])
        dn = norm_d(dr['events'])
        if kn != dn:
            first.setdefault('events', t)
    return first


names = sorted(f[7:-8] if f.endswith('_pf.json') else f for f in os.listdir(KEYS) if f.startswith('water1_') and f.endswith('.json'))
# the discovery names: water1_<name>_pf.json (and water1_cast_pf_seedB.json)
names = []
for f in sorted(os.listdir(KEYS)):
    if not f.startswith('water1_') or not f.endswith('.json'):
        continue
    if f == 'water1_cast_pf_seedB.json':
        names.append('cast_seedB')
    elif f.endswith('_pf.json'):
        names.append(f[len('water1_'):-len('_pf.json')])
for name in names:
    if not os.path.exists(os.path.join(OUT, name + '.json')):
        print('%-40s NO OUTPUT' % name)
        continue
    first = cmp_key(name)
    print('%-40s %s' % (name, 'EQUAL on every compared column' if not first else '; '.join('%s@%d' % (c, t) for c, t in first.items())))
