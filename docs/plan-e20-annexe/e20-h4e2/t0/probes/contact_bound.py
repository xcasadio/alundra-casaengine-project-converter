"""contact_bound.py - E20.h4e2 T0 information: would the bounded comparison of D-H4E2-11 (a position within 8 raw units plus the sum of the key pushes since the contact, per axis) also cover the contact of a pulled block with the body of the hero or of another block? The contact = the first tick where a target position of the DLL differs from the key's. Per key and per target: the number of ticks after the contact where |dX| or |dY| exceeds 8 + the sum of the key |push| on that axis from the contact tick on (all slots' pushes on the target). usage: python -B contact_bound.py PROBE_OUT_DIR KEY_DIR"""
import json, os, sys
OUT, KEYS = sys.argv[1], sys.argv[2]
tot_keys = viol_keys = 0
for f in sorted(os.listdir(KEYS)):
    n = f[:-5]
    K = json.load(open(os.path.join(KEYS, f)))
    R = [json.loads(l) for l in open(os.path.join(OUT, 'all__' + n + '.rows.jsonl')) if l.strip()]
    contact = {}
    for t in range(1, len(K['rows']) + 1):
        dents = {e[0]: e for e in R[t - 1]['ents']}
        for s, ke in K['rows'][t - 1]['ents'].items():
            s = int(s)
            de = dents.get(s)
            if de is None or ke['type'] == 24 or s in contact:
                continue
            if (de[4], de[5]) != (ke['x'], ke['y']):
                contact[s] = t
    if not contact:
        continue
    tot_keys += 1
    bad = []
    for s, c in contact.items():
        cx = cy = 0
        for t in range(c, len(K['rows']) + 1):
            kr = K['rows'][t - 1]
            pv = kr['push'].get(str(s))
            if pv:
                cx += abs(pv[0])
                cy += abs(pv[1])
            ke = kr['ents'].get(str(s))
            de = {e[0]: e for e in R[t - 1]['ents']}.get(s)
            if ke is None or de is None:
                continue
            if abs(de[4] - ke['x']) > 8 + cx or abs(de[5] - ke['y']) > 8 + cy:
                bad.append((s, t, de[4] - ke['x'], de[5] - ke['y'], 8 + cx, 8 + cy))
    viol_keys += bool(bad)
    print('%-38s contact %s ; ticks beyond the bound: %d %s' % (n, contact, len(bad), bad[:1]))
print('%d keys with a contact, %d with ticks beyond the bound' % (tot_keys, viol_keys))
