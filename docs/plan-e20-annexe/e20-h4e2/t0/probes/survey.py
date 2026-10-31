"""survey.py - E20.h4e2 T0 (c) information: for each of the 69 keys the throwaway probes ran (all__<key>.rows.jsonl), the first tick where the DLL row differs from the key row, per column family, and what the key shows there (the target's distance to the hero).
usage: python -B survey.py PROBE_OUT_DIR KEY_DIR"""
import json
import os
import sys

OUT, KEYS = sys.argv[1], sys.argv[2]
F = dict(slot=0, status=1, type=2, flags=3, x=4, y=5, z=6, fx=7, fy=8, fz=9, finx=10, finy=11, finz=12, adjx=13, adjy=14, prevx=15, prevy=16, adjusted=17, ground=18, c1cc=19, c1d0=20,
         attr=21, power=22, hp=23, reset=24, anim=25, hb=26, blocked=32, logz=33)
total_equal = 0
rows_out = []
for f in sorted(os.listdir(KEYS)):
    name = f[:-5]
    K = json.load(open(os.path.join(KEYS, f)))
    R = [json.loads(l) for l in open(os.path.join(OUT, 'all__' + name + '.rows.jsonl')) if l.strip()]
    first = {}
    for t in range(1, len(K['rows']) + 1):
        kr, dr = K['rows'][t - 1], R[t - 1]
        kh, ki = kr['hero'], kr['item']
        dh = dr['hero']
        if (dh[0], dh[1], dh[2], dh[3] + 1, dh[5], dh[6], dh[7], dh[8]) != (kh['anim_t'], kh['x'], kh['y'], kh['z'], ki['inuse'], ki['phase'], ki['counter'], ki['mp']):
            first.setdefault('hero/item', t)
        kents = {int(s): e for s, e in kr['ents'].items()}
        dents = {e[0]: e for e in dr['ents']}
        if set(kents) != set(dents):
            first.setdefault('entity set', t)
        for s, ke in kents.items():
            de = dents.get(s)
            if de is None:
                continue
            tor = ke['type'] == 24
            exp = [('status', ke['status']), ('x', ke['x']), ('y', ke['y']), ('z', ke['z'] - 1), ('fx', ke['fx']), ('fy', ke['fy']), ('flags', ke['flags']), ('c1cc', ke['c1cc']), ('c1d0', ke['c1d0'])]
            if tor:
                exp += [('attr', ke['atk_attr']), ('power', ke['atk_pow'])]
            for k, v in exp:
                if de[F[k]] != v:
                    first.setdefault(('tornado ' if tor else 'target ') + k, (t, s, de[F[k]], v))
        # pushes
        kp = {int(s): tuple(v) for s, v in kr['push'].items()}
    kpush = [(r['t'], int(s), v[0], v[1]) for r in K['rows'] for s, v in r['push'].items()]
    dpush = [tuple(int(x) for x in l.split(',')[:4]) for l in open(os.path.join(OUT, 'all__' + name + '.pushes.csv')).read().split('\n') if l.strip()]
    if kpush != dpush:
        i = next((i for i in range(min(len(kpush), len(dpush))) if kpush[i] != dpush[i]), min(len(kpush), len(dpush)))
        first['pushes'] = (i, kpush[i] if i < len(kpush) else None, dpush[i] if i < len(dpush) else None)
    kfx = sorted(ev for r in K['rows'] for ev in r['events'] if ev.startswith('fx(id=18'))
    ok = not first
    total_equal += ok
    rows_out.append((name, first))
    print('%-40s %s' % (name, 'IDENTICAL on every compared column' if ok else '; '.join('%s@%s' % (k, v if not isinstance(v, tuple) else v[0]) for k, v in sorted(first.items(), key=lambda kv: (kv[1] if isinstance(kv[1], int) else kv[1][0]))[:4])))
print('\n%d keys identical on the compared columns, %d with a first divergence' % (total_equal, len(rows_out) - total_equal))
