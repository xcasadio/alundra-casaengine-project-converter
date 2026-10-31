"""devmax.py - E20.h4e2 T0 information: per key, after the first divergence, the largest distance (pixels) between the DLL target and the key target, and the tick of the end of the life (214)."""
import json, os, sys
OUT, KEYS = sys.argv[1], sys.argv[2]
for f in sorted(os.listdir(KEYS)):
    n = f[:-5]
    K = json.load(open(os.path.join(KEYS, f)))
    R = [json.loads(l) for l in open(os.path.join(OUT, 'all__' + n + '.rows.jsonl')) if l.strip()]
    first = None
    mx = (0, 0)
    mx_t = None
    at214 = None
    for t in range(1, len(K['rows']) + 1):
        kr, dr = K['rows'][t - 1], R[t - 1]
        dents = {e[0]: e for e in dr['ents']}
        for s, ke in kr['ents'].items():
            de = dents.get(int(s))
            if de is None or ke['type'] == 24:
                continue
            dx, dy = abs(de[4] - ke['x']), abs(de[5] - ke['y'])
            if (dx or dy) and first is None:
                first = t
            if (dx, dy) > mx:
                mx, mx_t = (dx, dy), t
            if t == 214:
                at214 = (dx / 65536, dy / 65536)
    if first:
        print('%-40s first %3d  max |dx| %.3f px |dy| %.3f px (at %s); at 214 %s' % (n, first, mx[0] / 65536, mx[1] / 65536, mx_t, at214))
